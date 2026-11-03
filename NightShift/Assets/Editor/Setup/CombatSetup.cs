using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// CONTRATO: el conversor (NightShiftFPSConverter.Polish) llama Apply en Nivel_Start (isMenu = true)
// y en cada nivel jugable (isMenu = false) con la escena ya abierta. Debe poder correrse varias veces
// sin duplicar nada. No guarda la escena (lo hace el conversor).
//
// Qué hace en el objeto "Player":
//  1. Cámara a 1.7 m, near clip 0.05, CameraRecoil; FPS_PlayerController con los valores del GDD.
//  2. Pistola = el revólver que ya está en la mano (Revolver_FPS): Weapon + WeaponViewmodel + MuzzleFlash.
//  3. Niveles jugables: escopeta y rifle (modelos Synty) como hijos de la cámara, ocultos hasta recogerlos.
//     En el menú se borran (solo hay pistola).
//  4. WeaponManager, MeleeAttack e ImpactEffects en el Player.
public static class CombatSetup
{
    const float CameraHeight = 1.7f;
    const string PistolName = "Revolver_FPS";
    const string ShotgunName = "VM_Escopeta";
    const string RifleName = "VM_Rifle";
    public const float RifleViewScale = 0.8f; // el modelo tapaba casi un tercio de la pantalla

    // Dónde queda la boca del cañón, en coordenadas de la cámara (x derecha, y arriba, z adelante).
    // Abajo a la derecha de la vista, con el cañón paralelo a la mirada.
    static readonly Vector3 ShotgunMuzzle = new Vector3(0.17f, -0.14f, 0.88f);
    static readonly Vector3 RifleMuzzle = new Vector3(0.18f, -0.13f, 1.05f);
    static readonly Vector3 PistolMuzzle = new Vector3(0.20f, -0.17f, 0.50f);
    static readonly Vector3 RevolverMuzzleTarget = new Vector3(0.15f, -0.11f, 0.62f);   // solo si no hay revólver en la escena

    public static void Apply(Scene scene, bool isMenu)
    {
        var player = FindInScene(scene, "Player");
        if (!player) { Debug.LogWarning($"[CombatSetup] No hay Player en {scene.name}"); return; }
        var cam = player.GetComponentInChildren<Camera>(true);
        if (!cam) { Debug.LogWarning($"[CombatSetup] El Player de {scene.name} no tiene cámara"); return; }
        Transform camT = cam.transform;

        // --- 1. Cámara y movimiento ---
        camT.localPosition = new Vector3(0f, CameraHeight, 0f);
        cam.nearClipPlane = 0.05f;
        cam.fieldOfView = Camera.HorizontalToVerticalFieldOfView(90f, 16f / 9f);
        var recoil = GetOrAdd<CameraRecoil>(camT.gameObject);
        SetupController(player, camT, recoil);

        // Luz tenue de corto alcance en la cámara: ilumina el arma en mano en escenarios oscuros.
        var vmLight = camT.Find("Luz_Arma");
        if (!vmLight) { vmLight = new GameObject("Luz_Arma").transform; vmLight.SetParent(camT, false); }
        vmLight.localPosition = new Vector3(0.05f, 0.25f, 0.15f);
        var vl = GetOrAdd<Light>(vmLight.gameObject);
        vl.type = LightType.Point; vl.range = 1.4f; vl.intensity = 2.2f;
        vl.color = new Color(1f, 0.92f, 0.82f); vl.shadows = LightShadows.None;

        // --- 2. Pistola (revólver en mano) ---
        var revolver = camT.GetComponentsInChildren<Revolver_Controller>(true).FirstOrDefault();
        var flashTemplate = revolver ? FindDeep(revolver.transform, "Muzzle_Flash") : null;
        var weapons = new Weapon[3];
        weapons[0] = revolver
            ? SetupRevolver(revolver, camT, isMenu)
            : SetupModelWeapon(camT, PistolName, "SM_Wep_Revolver_01", WeaponData.Pistola(), PistolMuzzle, null);

        // --- 3. Escopeta y rifle ---
        if (isMenu)
        {
            RemoveChild(camT, ShotgunName);
            RemoveChild(camT, RifleName);
        }
        else
        {
            weapons[1] = SetupModelWeapon(camT, ShotgunName, "SM_Wep_Shotgun_01", WeaponData.Escopeta(), ShotgunMuzzle, flashTemplate);
            weapons[2] = SetupModelWeapon(camT, RifleName, "SM_Wep_AssaultRifle_01", WeaponData.Rifle(), RifleMuzzle, flashTemplate);
        }

        // --- 3b. Cámara del arma: el arma en mano se dibuja encima de todo y no atraviesa paredes.
        SetupViewmodelCamera(cam, camT);

        // --- 4. Componentes del Player ---
        var impacts = GetOrAdd<ImpactEffects>(player);
        if (revolver)
        {
            impacts.bloodPrefab = revolver.bloodEffectPrefab;
            impacts.smokePrefab = revolver.smokeEffectPrefab;
        }
        impacts.poolSize = 10;

        var manager = GetOrAdd<WeaponManager>(player);
        manager.weapons = weapons;
        manager.playerCamera = cam;
        manager.recoil = recoil;
        manager.impacts = impacts;
        manager.switchTime = 0.5f;
        manager.isMenu = isMenu;

        var melee = GetOrAdd<MeleeAttack>(player);
        melee.aim = camT;
        melee.impacts = impacts;
        melee.damage = 40f;
        melee.range = 1.5f;
        melee.cooldown = 0.8f;

        // FPS_Weapon ya no lee input; se deja apuntando al revólver por compatibilidad (prueba automática).
        var legacy = player.GetComponent<FPS_Weapon>();
        if (legacy) legacy.revolver = revolver;

        foreach (var c in new Object[] { recoil, impacts, manager, melee, cam, camT, legacy })
            if (c) EditorUtility.SetDirty(c);
        Debug.Log($"[CombatSetup] {scene.name}: armas = {string.Join(", ", weapons.Where(w => w).Select(w => w.name))}");
    }

    // GDD §5 y §15. Se asignan siempre porque la escena guarda los valores viejos (3.5 / 6 m/s, ±80°).
    static void SetupController(GameObject player, Transform camT, CameraRecoil recoil)
    {
        var pc = GetOrAdd<FPS_PlayerController>(player);
        pc.cameraPivot = camT;
        pc.recoil = recoil;
        pc.walkSpeed = 6f;
        pc.sprintSpeed = 9f;
        pc.cameraHeight = CameraHeight;
        pc.fieldOfView = 90f;
        pc.zoomFieldOfView = 75f;
        pc.nearClip = 0.05f;
        pc.minPitch = -85f;
        pc.maxPitch = 85f;
        EditorUtility.SetDirty(pc);
    }

    // La pistola es el revólver que ya estaba en la mano: se reutilizan su animación, sonido y boca del cañón.
    static Weapon SetupRevolver(Revolver_Controller revolver, Transform camT, bool isMenu)
    {
        var go = revolver.gameObject;
        go.name = PistolName;
        go.SetActive(true);
        revolver.aimOrigin = camT;
        revolver.isMenu = isMenu;
        revolver.laserEnabled = false;
        var line = go.GetComponent<LineRenderer>();
        if (line) line.enabled = false;
        if (revolver.hitDot) revolver.hitDot.gameObject.SetActive(false);
        PrepareViewmodel(go);

        // Posición en pantalla para el FOV del GDD (90° horizontal ≈ 59° vertical): el cañón queda a la derecha
        // y un poco abajo de la mira, con la empuñadura visible. Se recalcula cada vez (idempotente).
        Transform muzzleT = revolver.muzzleTransform ? revolver.muzzleTransform : go.transform;
        Vector3 muzzleInCam = camT.InverseTransformPoint(muzzleT.position);
        go.transform.localPosition += RevolverMuzzleTarget - muzzleInCam;

        var vm = GetOrAdd<WeaponViewmodel>(go);
        vm.animator = revolver.revolver_Mesh;
        vm.shootState = "Anim_Revolver_Shoot";
        vm.shotAudio = revolver.sFX_Shoot;

        var weapon = GetOrAdd<Weapon>(go);
        weapon.data = WeaponData.Pistola();
        weapon.viewmodel = vm;
        weapon.muzzle = revolver.muzzleTransform ? revolver.muzzleTransform : go.transform;
        // El fogonazo del revólver viene en su animación: aquí solo se agrega la luz.
        weapon.muzzleFlash = SetupMuzzleFlash(weapon.muzzle, null, 1f);

        EditorUtility.SetDirty(revolver);
        EditorUtility.SetDirty(vm);
        EditorUtility.SetDirty(weapon);
        return weapon;
    }

    // Escopeta y rifle (o la pistola si no hay revólver): un objeto raíz bajo la cámara con el modelo Synty dentro.
    static Weapon SetupModelWeapon(Transform camT, string name, string prefabName, WeaponData data, Vector3 muzzleInCamera, Transform flashTemplate)
    {
        var rootT = camT.Find(name);
        if (!rootT)
        {
            var prefab = LoadPrefab(prefabName);
            if (!prefab) { Debug.LogWarning($"[CombatSetup] No se encontró el prefab {prefabName}"); return null; }
            rootT = new GameObject(name).transform;
            rootT.SetParent(camT, false);

            var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab, rootT);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.name = "Model";
        }
        var go = rootT.gameObject;
        var modelT = rootT.Find("Model");
        if (modelT)
        {
            modelT.localPosition = Vector3.zero;
            modelT.localRotation = Quaternion.identity;   // los modelos Synty apuntan a +Z, igual que la cámara
            modelT.localScale = Vector3.one;
        }
        rootT.localRotation = Quaternion.identity;
        rootT.localScale = Vector3.one * (data.type == WeaponType.Rifle ? RifleViewScale : 1f);
        PrepareViewmodel(go);

        // Boca del cañón: frente del modelo, un poco arriba del centro (donde va el cañón).
        Bounds b = LocalBounds(rootT);
        Vector3 muzzleLocal = new Vector3(b.center.x, b.center.y + b.extents.y * 0.35f, b.max.z);
        rootT.localPosition = muzzleInCamera - muzzleLocal;   // el cañón queda en muzzleInCamera

        var muzzle = rootT.Find("Muzzle");
        if (!muzzle)
        {
            muzzle = new GameObject("Muzzle").transform;
            muzzle.SetParent(rootT, false);
        }
        muzzle.localPosition = muzzleLocal;
        muzzle.localRotation = Quaternion.identity;

        var vm = GetOrAdd<WeaponViewmodel>(go);
        var weapon = GetOrAdd<Weapon>(go);
        weapon.data = data;
        weapon.viewmodel = vm;
        weapon.muzzle = muzzle;
        weapon.muzzleFlash = SetupMuzzleFlash(muzzle, flashTemplate, data.type == WeaponType.Escopeta ? 2f : 1.5f);

        // Oculta hasta que el jugador la recoja (WeaponManager muestra solo el arma equipada).
        go.SetActive(data.type == WeaponType.Pistola);
        EditorUtility.SetDirty(vm);
        EditorUtility.SetDirty(weapon);
        EditorUtility.SetDirty(go);
        return weapon;
    }

    // Luz naranja en la boca del cañón y, si hay plantilla, una copia del fogonazo del revólver.
    static MuzzleFlash SetupMuzzleFlash(Transform muzzle, Transform flashTemplate, float flashScale)
    {
        var flash = GetOrAdd<MuzzleFlash>(muzzle.gameObject);

        var lightT = muzzle.Find("Flash_Light");
        if (!lightT)
        {
            lightT = new GameObject("Flash_Light", typeof(Light)).transform;
            lightT.SetParent(muzzle, false);
        }
        lightT.localPosition = new Vector3(0f, 0f, 0.05f);
        var light = lightT.GetComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(1f, 0.72f, 0.38f);
        light.range = 6f;
        light.intensity = 4f;
        light.shadows = LightShadows.None;
        light.enabled = false;
        flash.flashLight = light;

        if (flashTemplate && !muzzle.Find("Flash_Mesh"))
        {
            var copy = Object.Instantiate(flashTemplate.gameObject, muzzle);
            copy.name = "Flash_Mesh";
            copy.transform.localPosition = new Vector3(0f, 0f, 0.06f);
            copy.transform.localRotation = flashTemplate.localRotation;
            copy.transform.localScale = flashTemplate.localScale * flashScale;
            foreach (var r in copy.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.Off;
            copy.SetActive(false);
        }
        var mesh = muzzle.Find("Flash_Mesh");
        flash.flashObject = mesh ? mesh.gameObject : null;

        EditorUtility.SetDirty(flash);
        EditorUtility.SetDirty(light);
        return flash;
    }

    // El arma en mano no debe tener física (se caería o empujaría al jugador) ni proyectar sombras.
    static void SetupViewmodelCamera(Camera cam, Transform camT)
    {
        int gun = LayerMask.NameToLayer("Gun");
        foreach (var w in camT.GetComponentsInChildren<Weapon>(true))
            foreach (var t in w.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = gun;
        foreach (var r in camT.GetComponentsInChildren<Revolver_Controller>(true))
            foreach (var t in r.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = gun;

        cam.cullingMask &= ~(1 << gun);

        var t2 = camT.Find("Camara_Arma");
        if (!t2) { t2 = new GameObject("Camara_Arma").transform; t2.SetParent(camT, false); }
        t2.localPosition = Vector3.zero;
        t2.localRotation = Quaternion.identity;
        var vm = GetOrAdd<Camera>(t2.gameObject);
        vm.clearFlags = CameraClearFlags.Depth;
        vm.cullingMask = 1 << gun;
        vm.depth = cam.depth + 1f;
        vm.nearClipPlane = 0.02f;
        vm.farClipPlane = 5f;
        vm.fieldOfView = cam.fieldOfView;
        vm.allowHDR = cam.allowHDR;
        vm.useOcclusionCulling = false;
        GetOrAdd<ViewmodelCamera>(t2.gameObject).main = cam;

        // Rendimiento: lejos no hay nada que justifique dibujar más allá de la niebla y los edificios.
        cam.farClipPlane = Mathf.Min(cam.farClipPlane, 250f);
    }

    static void PrepareViewmodel(GameObject go)
    {
        foreach (var col in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(col);
        foreach (var rb in go.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(rb);
        foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.Off;
    }

    // Caja que envuelve las mallas del modelo, en coordenadas locales de "root".
    static Bounds LocalBounds(Transform root)
    {
        var bounds = new Bounds(Vector3.zero, Vector3.zero);
        bool first = true;
        foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
        {
            // Solo el modelo del arma: se ignora el fogonazo que cuelga de la boca del cañón.
            if (!mf.sharedMesh || mf.GetComponentInParent<MuzzleFlash>(true)) continue;
            Bounds mb = mf.sharedMesh.bounds;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                Vector3 p = root.InverseTransformPoint(mf.transform.TransformPoint(corner));
                if (first) { bounds = new Bounds(p, Vector3.zero); first = false; }
                else bounds.Encapsulate(p);
            }
        }
        return bounds;
    }

    static GameObject LoadPrefab(string name)
    {
        foreach (var guid in AssetDatabase.FindAssets(name + " t:Prefab"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (Path.GetFileNameWithoutExtension(path) == name) return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }
        return null;
    }

    static void RemoveChild(Transform parent, string name)
    {
        var t = parent.Find(name);
        if (t) Object.DestroyImmediate(t.gameObject);
    }

    static Transform FindDeep(Transform root, string name) =>
        root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);

    static T GetOrAdd<T>(GameObject go) where T : Component
    {
        var c = go.GetComponent<T>();
        return c ? c : go.AddComponent<T>();
    }

    static GameObject FindInScene(Scene scene, string name)
    {
        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.name == name) return root;
            var t = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == name);
            if (t) return t.gameObject;
        }
        return null;
    }
}

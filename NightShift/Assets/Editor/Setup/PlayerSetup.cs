using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

// Área jugador-ia. El conversor (NightShiftFPSConverter.Polish) llama Apply en Nivel_Start (isMenu = true)
// y en cada nivel jugable (isMenu = false) con la escena ya abierta.
// - Player: PlayerHealth, PlayerDeathCamera, PlayerInventory y PlayerInteractor (tecla E).
// - Niveles: crea los objetos en los marcadores Marker_* (botiquines, chalecos, munición, armas, llaves,
//   tarjeta, puerta con tarjeta, generadores), el PickupFactory (botín de zombies) y conecta la barricada.
// Es idempotente: los objetos creados son hijos del marcador con un nombre fijo y se reemplazan al repetir.
// No guarda la escena (lo hace el conversor).
public static class PlayerSetup
{
    public static void Apply(Scene scene, bool isMenu)
    {
        var controller = FindInScene<FPS_PlayerController>(scene);
        if (controller) SetupPlayer(controller, isMenu);
        else Debug.LogWarning("[PlayerSetup] No hay Player (FPS_PlayerController) en " + scene.name);

        // En el menú 3D solo hace falta el jugador (sin daño real) y la tecla E.
        if (!isMenu)
        {
            SetupFactory(scene);
            SetupBarricades(scene, controller);
            int created = SetupMarkers(scene);
            Debug.Log($"[PlayerSetup] {scene.name}: {created} objetos creados en marcadores.");
        }
        EditorSceneManager.MarkSceneDirty(scene);
    }

    // ---------------------------------------------------------------- Jugador

    static void SetupPlayer(FPS_PlayerController controller, bool isMenu)
    {
        var go = controller.gameObject;

        var health = GetOrAdd<PlayerHealth>(go);
        health.damageEnabled = !isMenu;

        var deathCam = GetOrAdd<PlayerDeathCamera>(go);
        deathCam.cameraPivot = controller.cameraPivot;

        GetOrAdd<PlayerInventory>(go);

        var interactor = GetOrAdd<PlayerInteractor>(go);
        interactor.cameraPivot = controller.cameraPivot;

        foreach (var c in new Component[] { health, deathCam, interactor }) EditorUtility.SetDirty(c);
    }

    // ---------------------------------------------------------------- Botín de zombies

    static void SetupFactory(Scene scene)
    {
        var go = FindRoot(scene, "Pickups_Factory");
        if (!go)
        {
            go = new GameObject("Pickups_Factory");
            SceneManager.MoveGameObjectToScene(go, scene);
        }
        var factory = GetOrAdd<PickupFactory>(go);
        factory.medkitModel = Models.Medkit;
        factory.armorModel = Models.Armor;
        factory.ammoPistolModel = Models.Ammo(WeaponType.Pistola);
        factory.ammoShotgunModel = Models.Ammo(WeaponType.Escopeta);
        factory.ammoRifleModel = Models.Ammo(WeaponType.Rifle);
        EditorUtility.SetDirty(factory);
    }

    // ---------------------------------------------------------------- Barricada (Nivel 1)

    static void SetupBarricades(Scene scene, FPS_PlayerController controller)
    {
        foreach (var hb in FindAllInScene<Object_Hitbox>(scene))
        {
            if (controller) hb.playerPos = controller.transform;
            if (string.IsNullOrEmpty(hb.radioSpeaker)) hb.radioSpeaker = "Dra. Sosa";
            EditorUtility.SetDirty(hb);
        }
    }

    // ---------------------------------------------------------------- Marcadores

    static int SetupMarkers(Scene scene)
    {
        // Se copia la lista antes de crear hijos para no modificar lo que se recorre.
        var markers = scene.GetRootGameObjects()
            .SelectMany(r => r.GetComponentsInChildren<Transform>(true))
            .Where(t => t.name.StartsWith("Marker_"))
            .ToList();

        int count = 0;
        foreach (var m in markers)
        {
            string n = m.name;
            if (n.StartsWith("Marker_Medkit")) MakePickup(m, PickupKind.Botiquin, WeaponType.Pistola);
            else if (n.StartsWith("Marker_Armor")) MakePickup(m, PickupKind.Chaleco, WeaponType.Pistola);
            else if (n.StartsWith("Marker_Ammo_") && TryWeapon(n, out var ammo)) MakePickup(m, PickupKind.Municion, ammo);
            else if (n.StartsWith("Marker_Weapon_") && TryWeapon(n, out var weapon)) MakeWeapon(m, weapon);
            else if (n.StartsWith("Marker_Keycard_")) MakeKeycard(m, ColorFrom(n, "Marker_Keycard_"));
            else if (n.StartsWith("Marker_Keys")) MakeCarKeys(m);
            else if (n.StartsWith("Marker_Door_"))
            {
                // La reja debe tocar las barreras de concreto del puente: con 12 quedaban huecos de 1.6 m a los lados.
                if (scene.name == "Nivel_2") m.localScale = new Vector3(15f, m.localScale.y, m.localScale.z);
                MakeDoor(m, ColorFrom(n, "Marker_Door_"));
                if (scene.name == "Nivel_2") MakePerimeterFence(m);
            }
            else if (n.StartsWith("Marker_Generator")) MakeGenerator(m);
            else continue;
            count++;
        }
        return count;
    }

    static void MakePickup(Transform marker, PickupKind kind, WeaponType ammo)
    {
        var go = ReplaceChild(marker, "Pickup_" + kind);
        var pickup = go.AddComponent<Pickup>(); // agrega SphereCollider y Rigidbody (RequireComponent)
        pickup.kind = kind;
        pickup.ammoType = ammo;
        pickup.visualPrefab = kind == PickupKind.Botiquin ? Models.Medkit
                            : kind == PickupKind.Chaleco ? Models.Armor
                            : Models.Ammo(ammo);

        var col = go.GetComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius = 0.7f;
        col.center = Vector3.up * 0.4f;
        var rb = go.GetComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
    }

    static void MakeWeapon(Transform marker, WeaponType type)
    {
        var go = ReplaceChild(marker, "Item_Arma_" + type);
        var item = go.AddComponent<WeaponPickup>();
        item.type = type;
        item.visualPrefab = Models.Weapon(type);
        AddUseTrigger(go, new Vector3(1f, 0.5f, 0.5f));
    }

    static void MakeKeycard(Transform marker, string color)
    {
        var go = ReplaceChild(marker, "Item_Tarjeta_" + color);
        var card = go.AddComponent<Keycard>();
        card.color = color;
        card.visualPrefab = Models.Find("SM_Prop_Keycard_01", "SM_Item_Keycard_01", "SM_Prop_KeyCard_01");
        AddUseTrigger(go, new Vector3(0.6f, 0.6f, 0.6f));
    }

    static void MakeCarKeys(Transform marker)
    {
        var go = ReplaceChild(marker, "Item_Llaves_Auto");
        var keys = go.AddComponent<CarKeys>();
        keys.visualPrefab = Models.Find("SM_Prop_Keys_01", "SM_Item_Keys_01", "SM_Item_Car_Keys_01");
        AddUseTrigger(go, new Vector3(0.6f, 0.6f, 0.6f));
    }

    // Collider trigger para que el raycast de la tecla E lo encuentre sin estorbar al caminar.
    static void AddUseTrigger(GameObject go, Vector3 size)
    {
        var box = go.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.center = Vector3.up * 0.4f;
        box.size = size;
    }

    // Puerta de seguridad: hoja de 1.3 × 2.3 m que se desliza a un lado, con franja del color de la tarjeta
    // y NavMeshObstacle con carve (los zombies no pasan hasta que se abre).
    // Cerca eléctrica que sigue la reja a ambos lados del puente: sin ella se rodeaba por la montaña (sur) y por la playa (norte).
    static void MakePerimeterFence(Transform doorMarker)
    {
        foreach (var go in doorMarker.gameObject.scene.GetRootGameObjects().Where(g => g.name.StartsWith("Cerca_Perimetral")).ToArray())
            Object.DestroyImmediate(go);
        FenceSegment(doorMarker, "Cerca_Perimetral_Sur", -8.4f, -290f);
        FenceSegment(doorMarker, "Cerca_Perimetral_Norte", 10.4f, 135f);
    }

    static void FenceSegment(Transform doorMarker, string name, float z1, float z2)
    {
        const float top = 8f, bottom = -2f;
        var fence = GameObject.CreatePrimitive(PrimitiveType.Cube); // conserva su BoxCollider (sólido)
        fence.name = name;
        SceneManager.MoveGameObjectToScene(fence, doorMarker.gameObject.scene);
        fence.transform.position = new Vector3(doorMarker.position.x, (top + bottom) * 0.5f, (z1 + z2) * 0.5f);
        fence.transform.localScale = new Vector3(0.25f, top - bottom, Mathf.Abs(z1 - z2));
        fence.GetComponent<Renderer>().sharedMaterial = FenceMaterial();

        var obstacle = fence.AddComponent<NavMeshObstacle>();
        obstacle.shape = NavMeshObstacleShape.Box;
        obstacle.center = Vector3.zero;
        obstacle.size = Vector3.one;
        obstacle.carving = true;
    }

    static Material FenceMaterial()
    {
        const string path = "Assets/Materials/M_Cerca.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat) return mat;
        if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");
        mat = new Material(Shader.Find("Standard")) { color = new Color(0.16f, 0.17f, 0.19f) };
        mat.SetFloat("_Glossiness", 0.25f);
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    static void MakeDoor(Transform marker, string color)
    {
        var go = ReplaceChild(marker, "Puerta_" + color);
        var door = go.AddComponent<Door>();
        door.id = "puerta_" + color;
        door.requiredKey = color;
        door.mode = Door.OpenMode.Slide;
        door.slideOffset = new Vector3(1.35f, 0f, 0f);
        door.tintPanel = true;

        var panel = GameObject.CreatePrimitive(PrimitiveType.Cube); // conserva su BoxCollider (sólido)
        panel.name = "Hoja";
        panel.transform.SetParent(go.transform, false);
        panel.transform.localPosition = new Vector3(0f, 1.15f, 0f);
        panel.transform.localScale = new Vector3(1.3f, 2.3f, 0.12f);
        door.panel = panel.transform;

        // Franja (en unidades locales de la hoja: atraviesa todo el grosor para verse por ambos lados).
        var stripe = PickupVisuals.CreatePrimitive(PrimitiveType.Cube, panel.transform,
            new Vector3(0f, 0.15f, 0f), new Vector3(1.001f, 0.06f, 1.1f), Color.white);
        stripe.name = "Franja";
        door.accent = stripe.GetComponent<Renderer>();

        var obstacle = panel.AddComponent<NavMeshObstacle>();
        obstacle.shape = NavMeshObstacleShape.Box;
        obstacle.center = Vector3.zero;
        obstacle.size = Vector3.one; // en espacio local: coincide con la hoja escalada
        obstacle.carving = true;
    }

    static void MakeGenerator(Transform marker)
    {
        var go = ReplaceChild(marker, "Generador");
        var gen = go.AddComponent<Generator>();

        var model = Models.Find("SM_Prop_Generator_01");
        if (model) PrefabUtility.InstantiatePrefab(model, go.transform);
        else PickupVisuals.CreatePrimitive(PrimitiveType.Cube, go.transform, new Vector3(0f, 0.5f, 0f),
                                           new Vector3(1.2f, 1f, 0.8f), Color.gray);

        // Collider que envuelve el modelo, para el raycast de la tecla E.
        Bounds b = PickupVisuals.LocalBounds(go.transform);
        if (b.size == Vector3.zero) b = new Bounds(Vector3.up * 0.5f, Vector3.one);
        var box = go.AddComponent<BoxCollider>();
        box.center = b.center;
        box.size = b.size;

        // Foco de estado arriba del generador: rojo apagado, verde encendido.
        var lampPos = new Vector3(b.center.x, b.max.y + 0.08f, b.center.z);
        var lamp = PickupVisuals.CreatePrimitive(PrimitiveType.Sphere, go.transform, lampPos, Vector3.one * 0.14f, gen.offColor);
        lamp.name = "Foco";
        gen.statusLamp = lamp.GetComponent<Renderer>();
        var light = PickupVisuals.AddGlow(go.transform, gen.offColor, 4f, 1f);
        light.transform.localPosition = lampPos + Vector3.up * 0.1f;
        gen.statusLight = light;
    }

    // ---------------------------------------------------------------- Modelos Synty

    // Busca los prefabs por nombre exacto; si no existe ninguno devuelve null y el objeto usa primitivas.
    static class Models
    {
        public static GameObject Medkit => Find("SM_Prop_MedKit_01", "SM_Item_MedKit_01", "SM_Prop_MedicalBox_01", "SM_Item_Pills_01");
        public static GameObject Armor => Find("SM_Prop_Vest_01", "SM_Item_Vest_01", "SM_Chr_Attach_RiotCop_Male_Helmet_01");

        public static GameObject Ammo(WeaponType w)
        {
            switch (w)
            {
                case WeaponType.Escopeta: return Find("SM_Item_Ammo_12G_01", "SM_Prop_Ammo_Box_01");
                case WeaponType.Rifle: return Find("SM_Item_Ammo_556_01", "SM_Item_Ammo_Crate_01");
                default: return Find("SM_Item_Ammo_9mm_01", "SM_Prop_Ammo_Box_01");
            }
        }

        public static GameObject Weapon(WeaponType w)
        {
            switch (w)
            {
                case WeaponType.Escopeta: return Find("SM_Wep_Shotgun_01");
                case WeaponType.Rifle: return Find("SM_Wep_AssaultRifle_01", "SM_Wep_Rifle_01");
                default: return Find("SM_Wep_Pistol_01");
            }
        }

        public static GameObject Find(params string[] names)
        {
            foreach (var name in names)
            {
                foreach (var guid in AssetDatabase.FindAssets(name + " t:Prefab"))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (Path.GetFileNameWithoutExtension(path) == name)
                        return AssetDatabase.LoadAssetAtPath<GameObject>(path);
                }
            }
            return null;
        }
    }

    // ---------------------------------------------------------------- Utilidades

    // "Marker_Ammo_Escopeta_2" → Escopeta.
    static bool TryWeapon(string markerName, out WeaponType type)
    {
        foreach (WeaponType w in System.Enum.GetValues(typeof(WeaponType)))
        {
            if (markerName.Contains("_" + w))
            {
                type = w;
                return true;
            }
        }
        type = WeaponType.Pistola;
        Debug.LogWarning("[PlayerSetup] Marcador sin arma reconocida: " + markerName);
        return false;
    }

    // "Marker_Door_Roja" → "roja" (el mismo id que guarda la tarjeta en PlayerInventory).
    static string ColorFrom(string markerName, string prefix)
    {
        string rest = markerName.Substring(prefix.Length);
        int cut = rest.IndexOf('_');
        if (cut >= 0) rest = rest.Substring(0, cut);
        return rest.ToLowerInvariant();
    }

    // Borra el hijo con ese nombre (si existe de una corrida anterior) y crea uno nuevo en el marcador.
    static GameObject ReplaceChild(Transform parent, string name)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            var child = parent.GetChild(i);
            if (child.name == name) Object.DestroyImmediate(child.gameObject);
        }
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.layer = parent.gameObject.layer;
        return go;
    }

    static T GetOrAdd<T>(GameObject go) where T : Component
    {
        var c = go.GetComponent<T>();
        return c ? c : go.AddComponent<T>();
    }

    static T FindInScene<T>(Scene scene) where T : Component => FindAllInScene<T>(scene).FirstOrDefault();

    static IEnumerable<T> FindAllInScene<T>(Scene scene) where T : Component =>
        scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<T>(true));

    static GameObject FindRoot(Scene scene, string name) =>
        scene.GetRootGameObjects().FirstOrDefault(r => r.name == name);
}

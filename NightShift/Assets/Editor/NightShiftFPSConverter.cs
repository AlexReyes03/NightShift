using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Convierte las escenas de VR (XR Origin) a primera persona para PC.
// Menú: NightShift/Convert Scenes To First Person
// Batch: Unity -batchmode -projectPath NightShift -executeMethod NightShiftFPSConverter.ConvertAll -quit
//
// Por escena:
//  1. Crea "Player" (CharacterController + FPS_PlayerController + FPS_Weapon) donde estaba el XR Origin.
//  2. Mueve la Main Camera al Player (altura 1.6 m) y conserva la Esfera_Invertida (fundido a negro).
//  3. Toma un Revolver_1 como arma en mano (viewmodel) y dispara desde el centro de la cámara.
//  4. Borra el XR Origin, el XR Interaction Manager y cualquier componente de XR.
//  5. Agrega el HUD (mira + menú de pausa) y pasa el HUD de la partida a pantalla.
public static class NightShiftFPSConverter
{
    const string StartScene = "Assets/Scenes/Nivel_Start.unity";
    const string GameScene = "Assets/Scenes/Nivel_Game.unity";

    const float EyeHeight = 1.6f;
    const float FpsShotCooldown = 0.2f; // VR: 0.35 s con dos revólveres
    static readonly Vector3 ViewmodelMuzzleOffset = new Vector3(0.20f, -0.17f, 0.50f);

    [MenuItem("NightShift/Convert Scenes To First Person")]
    public static void ConvertAll()
    {
        try
        {
            ConvertScene(StartScene, isMenu: true);
            ConvertScene(GameScene, isMenu: false);
            // Niveles 2 y 3 (los crea NightShiftLevelBuilder ya con Player): solo reciben HUD y sistemas.
            foreach (var extra in new[] { "Assets/Scenes/Nivel_2.unity", "Assets/Scenes/Nivel_3.unity" })
                if (System.IO.File.Exists(extra)) ConvertScene(extra, isMenu: false);
            // Solo se crea si no existe: reconstruirla en la misma sesión que las otras escenas
            // la dejaba con la fuente por defecto de TMP (LiberationSans) en el build.
            // Para regenerarla a propósito: NightShift → Build Title Scene.
            if (!System.IO.File.Exists("Assets/Scenes/Nivel_Title.unity"))
                NightShiftUIBuilder.BuildTitleScene();
            Debug.Log("[NightShiftFPS] Conversión terminada.");
        }
        catch (Exception e)
        {
            Debug.LogError("[NightShiftFPS] Error en la conversión: " + e);
            if (Application.isBatchMode) EditorApplication.Exit(1);
            throw;
        }
    }

    static void ConvertScene(string path, bool isMenu)
    {
        var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        Debug.Log($"[NightShiftFPS] Convirtiendo {path}");

        if (FindInScene(scene, "Player") != null && FindInScene(scene, "XR Origin (XR Rig)") == null)
        {
            Debug.Log($"[NightShiftFPS] {path} ya estaba convertida; solo se limpian restos de XR y se repara el arma.");
            StripXR(scene);
            foreach (var g in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Revolver_Controller>(true)))
                if (g.aimOrigin) StripPhysics(g);
            Polish(scene, isMenu);
            EditorSceneManager.SaveScene(scene);
            return;
        }

        var xrOrigin = FindInScene(scene, "XR Origin (XR Rig)");
        if (xrOrigin == null) throw new Exception($"No se encontró 'XR Origin (XR Rig)' en {path}");
        var camT = xrOrigin.GetComponentsInChildren<Camera>(true).Select(c => c.transform)
                           .FirstOrDefault(t => t.name == "Main Camera");
        if (camT == null) throw new Exception($"No se encontró la Main Camera dentro del XR Origin en {path}");

        UnpackIfPrefab(xrOrigin);

        // --- 1. Player ---
        Vector3 spawn = xrOrigin.transform.position;
        float yaw = xrOrigin.transform.eulerAngles.y;
        var player = new GameObject("Player");
        SceneManager.MoveGameObjectToScene(player, scene);
        player.transform.SetPositionAndRotation(spawn + Vector3.up * 0.05f, Quaternion.Euler(0f, yaw, 0f));
        player.tag = "Player";

        var cc = player.AddComponent<CharacterController>();
        cc.height = 1.8f;
        cc.radius = 0.35f;
        cc.center = new Vector3(0f, 0.9f, 0f);
        cc.stepOffset = 0.4f;
        cc.slopeLimit = 50f;
        cc.skinWidth = 0.04f;

        // --- 2. Cámara ---
        camT.SetParent(player.transform, false);
        camT.localPosition = new Vector3(0f, EyeHeight, 0f);
        camT.localRotation = Quaternion.identity;
        camT.localScale = Vector3.one;
        var cam = camT.GetComponent<Camera>();
        cam.nearClipPlane = 0.03f;
        cam.fieldOfView = 70f;
        camT.tag = "MainCamera";

        // Hijos de la cámara que solo tienen sentido en VR.
        foreach (Transform child in camT.Cast<Transform>().ToList())
        {
            if (child.name.Contains("TunnelingVignette") || child.name.Contains("Character_POLYGON_VR"))
            {
                Debug.Log($"[NightShiftFPS]   borrando {child.name}");
                UnityEngine.Object.DestroyImmediate(child.gameObject);
            }
        }

        // --- 3. Revólver en mano ---
        var revolvers = scene.GetRootGameObjects()
            .SelectMany(r => r.GetComponentsInChildren<Revolver_Controller>(true))
            .OrderBy(r => r.name, StringComparer.Ordinal)
            .ToList();
        if (revolvers.Count == 0) throw new Exception($"No hay Revolver_Controller en {path}");
        var gun = revolvers[0];
        UnpackIfPrefab(gun.gameObject);
        MakeViewmodel(gun, camT, isMenu);

        // El resto de revólveres se quedan como utilería (sin lógica de disparo).
        foreach (var other in revolvers.Skip(1))
        {
            if (isMenu)
            {
                // En el menú había uno por mano; ya no hace falta el segundo.
                UnityEngine.Object.DestroyImmediate(other.gameObject);
                continue;
            }
            var go = other.gameObject;
            UnityEngine.Object.DestroyImmediate(other);
            var lr = go.GetComponent<LineRenderer>();
            if (lr) UnityEngine.Object.DestroyImmediate(lr);
            var rb = go.GetComponent<Rigidbody>();
            if (rb) rb.isKinematic = true;
        }

        var controller = player.AddComponent<FPS_PlayerController>();
        controller.cameraPivot = camT;
        var weapon = player.AddComponent<FPS_Weapon>();
        weapon.revolver = gun;

        // --- 4. Quitar XR ---
        UnityEngine.Object.DestroyImmediate(xrOrigin);
        var xrManager = FindInScene(scene, "XR Interaction Manager");
        if (xrManager) UnityEngine.Object.DestroyImmediate(xrManager);
        StripXR(scene);

        // La barricada manda a los zombies hacia el jugador cuando cae.
        foreach (var hb in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Object_Hitbox>(true)))
        {
            hb.playerPos = player.transform;
            EditorUtility.SetDirty(hb);
        }

        // --- 5. UI ---
        foreach (var canvas in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Canvas>(true)))
        {
            if (canvas.renderMode == RenderMode.WorldSpace) canvas.worldCamera = cam;
            if (!canvas.GetComponent<GraphicRaycaster>()) canvas.gameObject.AddComponent<GraphicRaycaster>();
        }

        if (isMenu) UpdateMenuInstructions(scene);
        else ConvertGameHUD(scene);

        Polish(scene, isMenu);

        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new Exception($"No se pudo guardar {path}");
        Debug.Log($"[NightShiftFPS] {path} guardada. Spawn {spawn}, yaw {yaw:0.0}, arma {gun.name}");
    }

    static void MakeViewmodel(Revolver_Controller gun, Transform camT, bool isMenu)
    {
        var t = gun.transform;
        Transform muzzle = gun.muzzleTransform ? gun.muzzleTransform : t;

        // Rotación: que el cañón apunte hacia donde mira la cámara.
        Quaternion muzzleLocal = Quaternion.Inverse(t.rotation) * muzzle.rotation;
        t.SetParent(camT, true);
        t.rotation = camT.rotation * Quaternion.Inverse(muzzleLocal);
        // Posición: el cañón queda abajo a la derecha de la vista.
        Vector3 muzzleOffset = muzzle.position - t.position;
        t.position = camT.TransformPoint(ViewmodelMuzzleOffset) - muzzleOffset;
        t.name = "Revolver_FPS";

        StripPhysics(gun);
        foreach (var r in gun.GetComponentsInChildren<Renderer>(true))
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        gun.aimOrigin = camT;
        gun.isMenu = isMenu;
        gun.laserEnabled = false;
        var lr = gun.GetComponent<LineRenderer>();
        if (lr) lr.enabled = false;
        if (gun.hitDot) gun.hitDot.gameObject.SetActive(false);
        EditorUtility.SetDirty(gun);
    }

    // ---------- Pulido después de jugar la versión de PC ----------

    static void Polish(Scene scene, bool isMenu)
    {
        // HUD con el estilo del juego (se reconstruye cada vez: mira + pausa con opciones).
        NightShiftUIBuilder.CreateGameplayHUD();
        var hud = FindInScene(scene, "FPS_HUD");
        if (hud) EnsureHint(hud, isMenu ? "Dispara 6 veces al <b>Target</b> que tienes enfrente para desbloquear la puerta." : null);
        else Debug.LogWarning("[NightShiftFPS] No hay FPS_HUD en " + scene.path);

        if (isMenu) PolishControlsSign(scene);
        else CenterGameMessage(scene);

        // Sistemas de cada área (ramas mejoras/*). Cada uno agrega y conecta sus componentes.
        CombatSetup.Apply(scene, isMenu);
        PlayerSetup.Apply(scene, isMenu);
        FlowSetup.Apply(scene, isMenu);
        AudioSetup.Apply(scene, isMenu);
        BossSetup.Apply(scene, isMenu);
        ZombieAnimatorSetup.Apply();
        LevelColliderSetup.Apply(scene);

        // En VR se jugaba con un revólver en cada mano; en PC hay uno solo.
        // Para mantener la potencia de fuego parecida, el arma en mano dispara más rápido.
        foreach (var gun in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Revolver_Controller>(true)))
        {
            if (!gun.aimOrigin) continue;
            gun.shotCooldown = FpsShotCooldown;
            EditorUtility.SetDirty(gun);
        }
        EditorSceneManager.MarkSceneDirty(scene);
    }

    // Texto de ayuda abajo al centro (HUD_Hint).
    static void EnsureHint(GameObject hud, string startMessage)
    {
        var canvas = hud.GetComponentInChildren<Canvas>(true);
        Transform parent = canvas ? canvas.transform : hud.transform;
        var existing = parent.Find("Hint_Panel");
        if (existing) UnityEngine.Object.DestroyImmediate(existing.gameObject);

        var panel = new GameObject("Hint_Panel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(parent, false);
        var prt = (RectTransform)panel.transform;
        prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 0f);
        prt.pivot = new Vector2(0.5f, 0f);
        prt.anchoredPosition = new Vector2(0f, 70f);
        prt.sizeDelta = new Vector2(1300f, 90f);
        var img = panel.GetComponent<Image>();
        img.color = new Color(0.04f, 0.05f, 0.06f, 0.82f);
        img.raycastTarget = false;
        // El panel se ve solo cuando hay texto: CanvasGroup que sigue la opacidad del texto.
        var group = panel.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.alpha = 0f; // HUD_Hint lo muestra cuando hay mensaje

        var textGo = new GameObject("Txt_Hint", typeof(RectTransform));
        textGo.transform.SetParent(panel.transform, false);
        var trt = (RectTransform)textGo.transform;
        trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
        trt.offsetMin = new Vector2(24, 8); trt.offsetMax = new Vector2(-24, -8);
        var tmp = textGo.AddComponent<TextMeshProUGUI>();
        var font = NightShiftUIBuilder.GetBodyFont();
        if (font) tmp.font = font;
        tmp.fontSize = 34;
        tmp.enableAutoSizing = true; tmp.fontSizeMin = 20; tmp.fontSizeMax = 34;
        tmp.color = new Color(0.925f, 0.937f, 0.945f);
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.richText = true;
        tmp.raycastTarget = false;
        tmp.text = "";

        var hint = panel.AddComponent<HUD_Hint>();
        hint.text = tmp;
        hint.startMessage = startMessage;
        EditorUtility.SetDirty(hint);
    }

    // Letrero "CONTROLES" del menú: fuera el control de Meta Quest y los textos en columna.
    static void PolishControlsSign(Scene scene)
    {
        var sign = FindInScene(scene, "Canvas_Controls");
        if (!sign) { Debug.LogWarning("[NightShiftFPS] No se encontró Canvas_Controls"); return; }
        var img = sign.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Img_Controls");
        if (img) img.gameObject.SetActive(false);

        TMP_Text Get(string n) => sign.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault(t => t.name == n);
        var aim = Get("Txt_Instructions_1");
        var goal = Get("Txt_Instructions_1 (1)");
        var move = Get("Txt_Instructions_1 (2)");
        TMP_FontAsset font = goal ? goal.font : null;
        Material mat = goal ? goal.fontSharedMaterial : null;

        void Row(TMP_Text t, float y, float h, string text, float maxSize)
        {
            if (!t) return;
            var rt = t.rectTransform;
            rt.anchoredPosition = new Vector2(0f, y);
            rt.sizeDelta = new Vector2(700f, h);
            if (font) { t.font = font; if (mat) t.fontSharedMaterial = mat; }
            t.text = text;
            t.richText = true;
            t.alignment = TextAlignmentOptions.Center;
            t.enableAutoSizing = true;
            t.fontSizeMin = 14f;
            t.fontSizeMax = maxSize;
            EditorUtility.SetDirty(t);
        }
        Row(aim, 20f, 80f, "<b>RATÓN</b>: apuntar con la mira   ·   <b>CLIC IZQUIERDO</b>: disparar\n<b>R</b>: recargar  ·  <b>E</b>: usar  ·  <b>V</b>: golpe  ·  <b>1/2/3</b>: armas", 34f);
        Row(move, -55f, 60f, "<b>WASD</b>: caminar  ·  <b>SHIFT</b>: correr  ·  <b>ESPACIO</b>: saltar  ·  <b>ESC</b>: pausa", 28f);
        Row(goal, -130f, 70f, "Dispara 6 veces al <b>Target</b> que tienes enfrente y después a la puerta de <b>SALIDA</b>.", 28f);
    }

    // El mensaje "Sobrevive durante 2 minutos" tiene una animación que mueve anchoredPosition.y de -433 a 89:
    // con el ancla arriba quedaba fuera de pantalla; con el ancla al centro sube desde abajo hasta el centro.
    static void CenterGameMessage(Scene scene)
    {
        var mgr = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Zombies_Manager>(true)).FirstOrDefault();
        if (!mgr || !mgr.txt_Message_1) return;
        var rt = mgr.txt_Message_1.GetComponent<RectTransform>();
        if (!rt) return;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(1400f, 80f);
        EditorUtility.SetDirty(rt);
    }

    // El arma en mano no debe tener física: si conserva el Rigidbody se cae por gravedad.
    // Primero se quitan los componentes de XR (XRGrabInteractable exige un Rigidbody y bloquea su borrado).
    static void StripPhysics(Revolver_Controller gun)
    {
        foreach (var c in gun.GetComponentsInChildren<Component>(true))
            if (c != null && IsXRComponent(c)) UnityEngine.Object.DestroyImmediate(c);
        foreach (var rb in gun.GetComponentsInChildren<Rigidbody>(true)) UnityEngine.Object.DestroyImmediate(rb);
        foreach (var col in gun.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(col);
        int left = gun.GetComponentsInChildren<Rigidbody>(true).Length;
        if (left > 0) Debug.LogError($"[NightShiftFPS] {gun.name} todavía tiene {left} Rigidbody");
        EditorUtility.SetDirty(gun.gameObject);
    }

    // Quita todo componente cuyo tipo venga de paquetes de XR (y los scripts faltantes).
    static void StripXR(Scene scene)
    {
        var all = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true))
                       .Select(t => t.gameObject).ToList();
        int removed = 0;
        for (int pass = 0; pass < 4; pass++)
        {
            bool any = false;
            foreach (var go in all)
            {
                if (!go) continue;
                foreach (var c in go.GetComponents<Component>())
                {
                    if (c == null || !IsXRComponent(c)) continue;
                    try
                    {
                        UnityEngine.Object.DestroyImmediate(c);
                        removed++; any = true;
                    }
                    catch (Exception) { /* otro componente depende de este; se reintenta en la siguiente vuelta */ }
                }
            }
            if (!any) break;
        }
        int missing = 0;
        foreach (var go in all) if (go) missing += GameObjectUtility.RemoveMonoBehavioursWithMissingScript(go);

        // Objetos que solo existían para VR.
        foreach (var go in all)
        {
            if (!go) continue;
            if (go.name == "XR Interaction Manager" || go.name == "XR Device Simulator") UnityEngine.Object.DestroyImmediate(go);
        }
        Debug.Log($"[NightShiftFPS]   componentes XR quitados: {removed}, scripts faltantes quitados: {missing}");
    }

    static bool IsXRComponent(Component c)
    {
        var type = c.GetType();
        string ns = type.Namespace ?? "";
        string asm = type.Assembly.GetName().Name ?? "";
        if (type.Name == "HideHandOnGrab") return true;
        return ns.StartsWith("UnityEngine.XR") || ns.StartsWith("Unity.XR") || ns.Contains(".XR.")
               || ns.EndsWith(".XR") || asm.StartsWith("Unity.XR") || asm.Contains("XR.Interaction");
    }

    static void UpdateMenuInstructions(Scene scene)
    {
        var replacements = new (string contains, string text)[]
        {
            ("GATILLO LATERAL", "Usa el <b>RATÓN</b> para apuntar con la mira y el <b>CLIC IZQUIERDO</b> para disparar."),
            ("GATILLO TRASERO", "Dispara varias veces al <b>Target</b> que tienes en frente para desbloquear la puerta."),
            ("dos manos", "Camina con <b>WASD</b>, corre con <b>SHIFT</b>, salta con <b>ESPACIO</b> y pausa con <b>ESC</b>."),
        };
        foreach (var tmp in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<TMP_Text>(true)))
        {
            foreach (var (contains, text) in replacements)
            {
                if (tmp.text != null && tmp.text.Contains(contains))
                {
                    Undo.RecordObject(tmp, "Instrucciones FPS");
                    tmp.text = text;
                    tmp.richText = true;
                    EditorUtility.SetDirty(tmp);
                }
            }
        }
    }

    // El HUD de la partida estaba flotando frente al casco; ahora va en pantalla.
    static void ConvertGameHUD(Scene scene)
    {
        var mgr = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Zombies_Manager>(true)).FirstOrDefault();
        if (mgr == null || mgr.txt_Time == null) { Debug.LogWarning("[NightShiftFPS] No se encontró el HUD de Zombies_Manager"); return; }

        var canvas = mgr.txt_Time.GetComponentInParent<Canvas>(true);
        if (canvas == null) return;
        var ct = canvas.transform as RectTransform;
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
        ct.localScale = Vector3.one;
        var scaler = canvas.GetComponent<CanvasScaler>() ?? canvas.gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        void TopCenter(TMP_Text txt, float y, float size)
        {
            if (!txt) return;
            var rt = txt.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition3D = new Vector3(0f, y, 0f);
            rt.localRotation = Quaternion.identity;
            rt.localScale = Vector3.one;
            rt.sizeDelta = new Vector2(1400f, size * 1.4f);
            txt.fontSize = size;
            txt.enableAutoSizing = false;
            txt.alignment = TextAlignmentOptions.Center;
            EditorUtility.SetDirty(txt);
        }

        TMP_Text message = mgr.txt_Message_1 ? mgr.txt_Message_1.GetComponentInChildren<TMP_Text>(true) : null;
        TopCenter(mgr.txt_Time, -30f, 72f);
        TopCenter(message, -120f, 40f);

        // Cualquier otro hijo directo se reacomoda en escala 1 para que no salga gigante.
        foreach (Transform child in ct)
        {
            if (child == mgr.txt_Time.transform || (message && child == message.transform)) continue;
            child.localScale = Vector3.one;
            child.localRotation = Quaternion.identity;
        }
        EditorUtility.SetDirty(canvas);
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

    static void UnpackIfPrefab(GameObject go)
    {
        if (!PrefabUtility.IsPartOfPrefabInstance(go)) return;
        var root = PrefabUtility.GetOutermostPrefabInstanceRoot(go);
        if (root) PrefabUtility.UnpackPrefabInstance(root, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
    }
}

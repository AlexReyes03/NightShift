using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

// CONTRATO: el conversor (NightShiftFPSConverter.Polish) llama Apply en Nivel_Start (isMenu = true)
// y en cada nivel jugable (isMenu = false) con la escena ya abierta. Debe poder correrse varias veces
// sin duplicar nada. No guarda la escena (lo hace el conversor).
//
// Área del jefe (solo Nivel_3). Construye la arena del Paciente Cero a partir de los marcadores:
//   Marker_Boss_Spawn → jefe (dormido) + BossArenaTrigger
//   Marker_Barrel_*   → barriles explosivos
//   Marker_Pillar_*   → BossPillar + collider (para el aturdimiento de la embestida)
// Todo lo generado vive bajo el objeto raíz "Boss_Arena", que se borra y se vuelve a crear en
// cada ejecución (así es idempotente). Los pilares solo reciben componentes si les faltan.
public static class BossSetup
{
    const string LevelName = "Nivel_3";
    const string ArenaRootName = "Boss_Arena";

    const string BossPrefabPath = "Assets/Prefabs/Zombie_0.prefab"; // traje de biohazard: sujeto de Helix
    const string BarrelPrefabPath = "Assets/Models/PolygonApocalypse/Prefabs/Props/SM_Prop_Barrel_Warning_01.prefab";
    const string ExplosionFxPath = "Assets/Models/PolygonParticleFX/Prefabs/FX_Explosion_01.prefab";
    const string AcidFxPath = "Assets/Models/PolygonParticleFX/Prefabs/FX_Poison_Green_01.prefab";

    const float BossScale = 2.5f;        // zombie de 1.8 m → ~4.5 m (GDD: "masa de 3 m" + brazos)
    const float ArenaTriggerRadius = 12f;
    const float PillarRadius = 0.8f;
    const float PillarHeight = 4f;

    static readonly Color Toxic = new Color32(0x2E, 0xCC, 0x71, 0xFF);          // verde tóxico del GDD
    static readonly Color BossTint = new Color(0.62f, 0.72f, 0.62f, 1f);         // verde grisáceo

    public static void Apply(Scene scene, bool isMenu)
    {
        if (isMenu || scene.name != LevelName) return;

        Transform spawn = FindInScene(scene, "Marker_Boss_Spawn");
        if (!spawn)
        {
            Debug.LogWarning("[BossSetup] No hay Marker_Boss_Spawn en " + scene.path + ": no se crea la arena del jefe.");
            return;
        }

        // Idempotencia: se reconstruye la arena completa.
        Transform old = FindInScene(scene, ArenaRootName);
        if (old) Object.DestroyImmediate(old.gameObject);

        var arena = new GameObject(ArenaRootName);
        SceneManager.MoveGameObjectToScene(arena, scene);

        BossController boss = BuildBoss(scene, arena.transform, spawn);
        if (boss)
        {
            boss.acidPoolTemplate = BuildAcidTemplate(scene, arena.transform);
            BuildArenaTrigger(arena.transform, spawn, boss);
        }

        BuildBarrels(scene, arena.transform);
        SetupPillars(scene);

        Debug.Log("[BossSetup] Arena del Paciente Cero lista en " + scene.name + ".");
    }

    // ------------------------------------------------------------------ Jefe

    static BossController BuildBoss(Scene scene, Transform parent, Transform spawn)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BossPrefabPath);
        if (!prefab)
        {
            Debug.LogWarning("[BossSetup] No se encontró " + BossPrefabPath);
            return null;
        }

        // Se desempaqueta para poder quitar la IA de zombie normal sin overrides raros.
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        go.name = "Paciente_Cero";
        go.transform.SetParent(parent, false);
        go.transform.SetPositionAndRotation(spawn.position, spawn.rotation);
        go.transform.localScale = Vector3.one * BossScale;

        // Sonidos del zombie original: se reutilizan como rugidos del jefe.
        var zombie = go.GetComponent<Zombie_Controller>();
        AudioSource voice = zombie ? zombie.sFX_Normal : null;
        AudioSource deathVoice = zombie ? zombie.sFX_Die : null;

        // Hitboxes de zombie → BossHitbox (cabeza ×2, cuerpo ×1).
        foreach (var hb in go.GetComponentsInChildren<Zombie_Hitbox>(true))
        {
            bool isHead = hb.name.Contains("Head") || hb.multiplier > 1f;
            var bh = hb.gameObject.AddComponent<BossHitbox>();
            bh.isHead = isHead;
            bh.multiplier = isHead ? 2f : 1f;
            Object.DestroyImmediate(hb);
        }
        // La IA del zombie normal competiría con la del jefe.
        if (zombie) Object.DestroyImmediate(zombie);

        // El objeto "Hit" (tag Zombie_Hit) es el golpe del zombie normal; el jefe aplica su propio daño.
        foreach (var t in go.GetComponentsInChildren<Transform>(true))
            if (t != go.transform && t.CompareTag("Zombie_Hit")) { Object.DestroyImmediate(t.gameObject); break; }

        var animator = go.GetComponent<Animator>();
        if (animator) animator.applyRootMotion = false;

        var agent = go.GetComponent<NavMeshAgent>();
        if (!agent) agent = go.AddComponent<NavMeshAgent>();
        agent.stoppingDistance = 2.5f;
        agent.angularSpeed = 240f;
        agent.acceleration = 12f;

        var boss = go.AddComponent<BossController>();
        boss.animator = animator;
        boss.voice = voice;
        boss.deathVoice = deathVoice;
        boss.modelHeight = 1.8f * BossScale;

        TintBoss(go);
        boss.tubes = BuildTubes(go);
        boss.telegraphLight = BuildTelegraphLight(go.transform);

        EditorUtility.SetDirty(go);
        return boss;
    }

    // Tinte verde grisáceo con MaterialPropertyBlock (no modifica los materiales compartidos).
    // Los zombies usan el shader de Synty: se aclara su emisión y se pone "sangre" verdosa.
    static void TintBoss(GameObject go)
    {
        var block = new MaterialPropertyBlock();
        foreach (var rend in go.GetComponentsInChildren<Renderer>(true))
        {
            rend.GetPropertyBlock(block);
            block.SetColor("_BaseColor", BossTint);
            block.SetColor("_Color", BossTint);
            block.SetColor("_EmissiveColor", Toxic * 0.08f);
            block.SetColor("_BloodColor", new Color(0.25f, 0.45f, 0.2f, 1f));
            block.SetFloat("_BloodAmount", 0.6f);
            rend.SetPropertyBlock(block);
        }
    }

    // Tubos de HX-9 incrustados en la espalda (cilindros con material emisivo verde).
    static BossTube[] BuildTubes(GameObject boss)
    {
        Transform chest = FindChild(boss.transform, "Spine_03") ?? FindChild(boss.transform, "Spine_02")
                          ?? FindChild(boss.transform, "Spine_01") ?? boss.transform;

        Material tubeMat = null;
        var tubes = new List<BossTube>();
        Transform root = boss.transform;

        // (desplazamiento respecto al pecho a escala humana, inclinación); se multiplica por BossScale
        var layout = new (Vector3 offset, Vector3 euler)[]
        {
            (new Vector3(-0.14f,  0.10f, -0.18f), new Vector3(-20f, 0f,  25f)),
            (new Vector3( 0.14f,  0.10f, -0.18f), new Vector3(-20f, 0f, -25f)),
            (new Vector3(-0.08f, -0.12f, -0.20f), new Vector3(-35f, 0f,  10f)),
            (new Vector3( 0.08f, -0.12f, -0.20f), new Vector3(-35f, 0f, -10f)),
        };

        for (int i = 0; i < layout.Length; i++)
        {
            var tube = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            tube.name = "Tubo_HX9_" + (i + 1);
            Object.DestroyImmediate(tube.GetComponent<Collider>()); // decorativo: no bloquea balas
            tube.layer = boss.layer;

            var rend = tube.GetComponent<Renderer>();
            if (!tubeMat) tubeMat = MakeEmissive(rend.sharedMaterial, "M_Tubo_HX9", Toxic * 0.6f, Toxic * 1.2f);
            if (tubeMat) rend.sharedMaterial = tubeMat;

            // Se coloca en coordenadas de mundo y luego se emparenta al hueso (conserva el mundo).
            tube.transform.position = chest.position + root.rotation * (layout[i].offset * BossScale);
            tube.transform.rotation = root.rotation * Quaternion.Euler(layout[i].euler);
            tube.transform.localScale = new Vector3(0.08f, 0.25f, 0.08f) * BossScale; // ~1.25 m de largo
            tube.transform.SetParent(chest, true);

            tubes.Add(tube.AddComponent<BossTube>());
        }

        // Una luz verde en el pecho (la controla el primer tubo).
        var lightGo = new GameObject("Luz_HX9");
        lightGo.transform.SetParent(chest, false);
        lightGo.transform.position = chest.position - root.forward * (0.3f * BossScale);
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = Toxic;
        light.range = 5f;
        light.intensity = 2f;
        light.shadows = LightShadows.None;
        if (tubes.Count > 0) tubes[0].tubeLight = light;

        return tubes.ToArray();
    }

    // Luz roja que se enciende durante la carga de la embestida (telegrafía).
    static Light BuildTelegraphLight(Transform boss)
    {
        var go = new GameObject("Luz_Telegrafia");
        go.transform.SetParent(boss, false);
        go.transform.position = boss.position + Vector3.up * 3f + boss.forward * 1f;
        var light = go.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color32(0xC0, 0x39, 0x2B, 0xFF);
        light.range = 10f;
        light.intensity = 8f;
        light.shadows = LightShadows.None;
        light.enabled = false;
        return light;
    }

    // ------------------------------------------------------------------ Charco de ácido (plantilla)

    static AcidPool BuildAcidTemplate(Scene scene, Transform parent)
    {
        var root = new GameObject("AcidPool_Plantilla");
        root.transform.SetParent(parent, false);

        var puddle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        puddle.name = "Charco";
        Object.DestroyImmediate(puddle.GetComponent<Collider>()); // el daño se calcula por distancia
        puddle.transform.SetParent(root.transform, false);
        puddle.transform.localScale = new Vector3(4f, 0.02f, 4f); // diámetro 4 m = radio 2 m
        var rend = puddle.GetComponent<Renderer>();
        var mat = MakeEmissive(rend.sharedMaterial, "M_Acido_HX9", Toxic * 0.5f, Toxic * 0.8f);
        if (mat) rend.sharedMaterial = mat;

        var fxPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(AcidFxPath);
        if (fxPrefab)
        {
            var fx = (GameObject)PrefabUtility.InstantiatePrefab(fxPrefab, scene);
            fx.transform.SetParent(root.transform, false);
            fx.transform.localPosition = Vector3.zero;
        }

        var pool = root.AddComponent<AcidPool>();
        pool.radius = 2f;
        root.SetActive(false); // plantilla: el jefe instancia copias
        return pool;
    }

    // ------------------------------------------------------------------ Zona de la arena

    static void BuildArenaTrigger(Transform parent, Transform spawn, BossController boss)
    {
        var go = new GameObject("Boss_Arena_Trigger");
        go.transform.SetParent(parent, false);
        go.transform.position = spawn.position;
        var trigger = go.AddComponent<BossArenaTrigger>();
        trigger.boss = boss;
        trigger.radius = ArenaTriggerRadius;
    }

    // ------------------------------------------------------------------ Barriles

    static void BuildBarrels(Scene scene, Transform parent)
    {
        List<Transform> markers = FindAllWithPrefix(scene, "Marker_Barrel_");
        if (markers.Count == 0) return;

        var barrelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BarrelPrefabPath);
        var fxPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ExplosionFxPath);
        if (!barrelPrefab) Debug.LogWarning("[BossSetup] No se encontró " + BarrelPrefabPath + ", se usa un cilindro.");

        var group = new GameObject("Barriles").transform;
        group.SetParent(parent, false);

        foreach (var marker in markers)
        {
            var go = new GameObject("Barril_Explosivo_" + marker.name.Substring("Marker_Barrel_".Length));
            go.transform.SetParent(group, false);
            go.transform.SetPositionAndRotation(marker.position, marker.rotation);

            GameObject model;
            if (barrelPrefab) model = (GameObject)PrefabUtility.InstantiatePrefab(barrelPrefab, scene);
            else
            {
                model = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                model.transform.localScale = new Vector3(0.6f, 0.45f, 0.6f);
            }
            model.name = "Modelo";
            model.transform.SetParent(go.transform, false);
            model.transform.localPosition = barrelPrefab ? Vector3.zero : Vector3.up * 0.45f;

            // Necesita collider para recibir disparos.
            if (!model.GetComponentInChildren<Collider>())
            {
                var cap = model.AddComponent<CapsuleCollider>();
                cap.center = Vector3.up * 0.5f;
                cap.radius = 0.35f;
                cap.height = 1f;
            }

            var barrel = go.AddComponent<ExplosiveBarrel>();
            barrel.model = model;
            barrel.explosionFxPrefab = fxPrefab;
        }
    }

    // ------------------------------------------------------------------ Pilares

    static Material PillarMaterial(bool stripe)
    {
        string path = stripe ? "Assets/Materials/M_Pilar_Franja.mat" : "Assets/Materials/M_Pilar.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat) return mat;
        if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");
        mat = new Material(Shader.Find("Standard"));
        mat.color = stripe ? new Color(0.25f, 0.85f, 0.45f) : new Color(0.38f, 0.39f, 0.41f);
        mat.SetFloat("_Glossiness", 0.15f);
        if (stripe)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", new Color(0.1f, 0.5f, 0.25f));
        }
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    static void SetupPillars(Scene scene)
    {
        foreach (var marker in FindAllWithPrefix(scene, "Marker_Pillar_"))
        {
            var go = marker.gameObject;
            if (!go.GetComponent<BossPillar>()) go.AddComponent<BossPillar>();

            // Pilar visible: el jugador debe poder verlo para usarlo contra la embestida (GDD §13).
            var visual = go.transform.Find("Pilar_Visual");
            if (!visual)
            {
                var cyl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Object.DestroyImmediate(cyl.GetComponent<Collider>());
                cyl.name = "Pilar_Visual";
                cyl.transform.SetParent(go.transform, false);
                visual = cyl.transform;

                var stripe = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Object.DestroyImmediate(stripe.GetComponent<Collider>());
                stripe.name = "Franja";
                stripe.transform.SetParent(visual, false);
                stripe.transform.localPosition = new Vector3(0f, 0.25f, 0f);
                stripe.transform.localScale = new Vector3(1.03f, 0.04f, 1.03f);
            }
            // Los marcadores quedan a la altura del piso, o medio pilar arriba si traían altura.
            float baseY = -go.transform.position.y;
            visual.localPosition = new Vector3(0f, baseY + PillarHeight * 0.5f, 0f);
            visual.localScale = new Vector3(PillarRadius * 2f, PillarHeight * 0.5f, PillarRadius * 2f);
            visual.GetComponent<Renderer>().sharedMaterial = PillarMaterial(false);
            visual.Find("Franja").GetComponent<Renderer>().sharedMaterial = PillarMaterial(true);

            // Si el marcador es un objeto vacío, se le da un cuerpo para que el jefe choque con él.
            if (!go.GetComponentInChildren<Collider>())
            {
                var cap = go.AddComponent<CapsuleCollider>();
                cap.center = Vector3.up * (PillarHeight * 0.5f);
                cap.radius = PillarRadius;
                cap.height = PillarHeight;

                if (!go.GetComponent<NavMeshObstacle>())
                {
                    var obstacle = go.AddComponent<NavMeshObstacle>();
                    obstacle.shape = NavMeshObstacleShape.Capsule;
                    obstacle.center = cap.center;
                    obstacle.radius = PillarRadius;
                    obstacle.height = PillarHeight;
                    obstacle.carving = true;
                }
            }
            EditorUtility.SetDirty(go);
        }
    }

    // ------------------------------------------------------------------ Utilidades

    // Copia del material por defecto (URP Lit) con emisión; se guarda dentro de la escena.
    static Material MakeEmissive(Material source, string name, Color baseColor, Color emission)
    {
        if (!source) return null;
        var mat = new Material(source) { name = name };
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", baseColor);
        if (mat.HasProperty("_EmissionColor"))
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emission);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        return mat;
    }

    static Transform FindInScene(Scene scene, string name)
    {
        foreach (var root in scene.GetRootGameObjects())
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
        return null;
    }

    static List<Transform> FindAllWithPrefix(Scene scene, string prefix)
    {
        var list = new List<Transform>();
        foreach (var root in scene.GetRootGameObjects())
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name.StartsWith(prefix)) list.Add(t);
        list.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        return list;
    }

    static Transform FindChild(Transform root, string name)
    {
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
            if (t.name == name) return t;
        return null;
    }
}

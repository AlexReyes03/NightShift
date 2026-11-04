using System.Collections.Generic;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

// Acabado de los tres niveles: zonas elevadas con rampa, límites visibles, luces de guía, auto de escape,
// troncos con su colisión en el lugar correcto y NavMesh a la medida del jugador.
// Idempotente: borra lo que creó antes (raíz "Acabado") y vuelve a generarlo.
// Batch: -executeMethod LevelPolishSetup.ApplyAll
public static class LevelPolishSetup
{
    const string RootName = "Acabado";
    const string ContainerPath = "Assets/Models/PolygonApocalypse/Prefabs/Props/SM_Prop_Shipping_Container_02.prefab";
    const string CarPath = "Assets/Models/PolygonApocalypse/Prefabs/Vehicles/SM_Veh_Car_Medium_01.prefab";
    const float PostHeight = 2.8f;
    const float RampLength = 7.5f;
    const float RampWidth = 3f;

    // Lo que no cuenta como estorbo al buscar dónde colocar algo.
    static readonly string[] GroundNames = { "plane", "ground", "road", "street", "floor", "terrain", "pavement", "sidewalk", "dirt", "rubble", "bridge", "motorway" };

    [MenuItem("NightShift/Levels/Apply Level Polish")]
    public static void ApplyAll()
    {
        int failures = 0;
        failures += Run("Assets/Scenes/Nivel_Game.unity", Nivel1);
        failures += Run("Assets/Scenes/Nivel_2.unity", Nivel2);
        failures += Run("Assets/Scenes/Nivel_3.unity", Nivel3);
        Debug.Log($"[LevelPolish] Terminado con {failures} avisos.");
        if (Application.isBatchMode) EditorApplication.Exit(0);
    }

    static int warnings;

    static int Run(string path, System.Action<Scene, Transform> build)
    {
        warnings = 0;
        var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        foreach (var old in scene.GetRootGameObjects().Where(g => g.name == RootName).ToArray())
            Object.DestroyImmediate(old);
        var rootGo = new GameObject(RootName);
        SceneManager.MoveGameObjectToScene(rootGo, scene);
        build(scene, rootGo.transform);
        LevelColliderSetup.Apply(scene);
        FixPillarColliders();
        foreach (var mgr in Object.FindObjectsByType<Zombies_Manager>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            mgr.minSpawnDistance = 20f;
            EditorUtility.SetDirty(mgr);
        }
        foreach (var boss in Object.FindObjectsByType<BossController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            boss.pillarCheckRadius = 0.5f;
            EditorUtility.SetDirty(boss);
        }
        var rifle = FindTransform(scene, "VM_Rifle");
        if (rifle) rifle.localScale = Vector3.one * CombatSetup.RifleViewScale;
        Rebake(scene);
        FixSpawnPoints(scene);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return warnings;
    }

    // ------------------------------------------------------------------ Por nivel

    static void Nivel1(Scene scene, Transform root)
    {
        // El jugador defiende desde un corral de unos 11 × 7 m: aquí las medidas se fijan a mano.
        PlaceCar(root, new Vector3(-2.6f, 0f, -4.2f), 90f);
        var exit = FindTransform(scene, "Marker_Exit");
        if (exit) exit.position = new Vector3(-2.6f, exit.position.y, -2.2f); // junto a la puerta del auto

        // Tarima de tiro con escalones: se ve por encima de la barricada, pero deja al jugador expuesto.
        var mat = FenceMaterial();
        var stage = new GameObject("Tarima_Tiro").transform;
        stage.SetParent(root);
        stage.position = new Vector3(1.2f, 0f, -3.6f);
        for (int i = 0; i < 3; i++)
        {
            float h = 0.38f * (i + 1);
            var step = Cube(stage, "Escalon_" + i, new Vector3(0.35f + i * 0.7f, h * 0.5f, 0f), new Vector3(0.7f, h, 2.8f), mat);
            MarkStatic(step);
        }
        var top = Cube(stage, "Plataforma", new Vector3(2.8f, 0.57f, 0f), new Vector3(1.4f, 1.14f, 2.8f), mat);
        MarkStatic(top);
        Move(scene, "Marker_Ammo_Pistola_2", stage.TransformPoint(new Vector3(2.8f, 1.2f, 0f)));

        // Chaleco y botiquín se apartan del auto y de la tarima.
        Move(scene, "Marker_Armor_1", new Vector3(3f, 0f, 1f));
        Move(scene, "Marker_Medkit_1", new Vector3(-5f, 0f, 1f));

        // El checkpoint inicial quedaba encima del jugador y se activaba al cargar.
        var cp = FindTransform(scene, "Marker_Checkpoint_1");
        if (cp) cp.position = new Vector3(0f, cp.position.y, 7f);
    }

    static void Nivel2(Scene scene, Transform root)
    {
        var east = MakePost(root, "Azotea_Estacionamiento", Marker(scene, "Marker_Keycard_Roja") + new Vector3(-6f, 0f, -8f), 22f);
        Move(scene, "Marker_Ammo_Rifle_1", east);
        var middle = MakePost(root, "Azotea_Avenida", new Vector3(0f, 0f, -60f), 25f);
        Move(scene, "Marker_Ammo_Rifle_3", middle);

        VisiblePerimeter(scene, root);
        GuideLights(scene, root);

        // De noche, pero legible: las fachadas y los objetivos deben distinguirse lejos de las luces.
        RenderSettings.ambientLight = new Color(0.21f, 0.24f, 0.36f);
        RenderSettings.fogColor = new Color(0.07f, 0.08f, 0.14f);
        RenderSettings.fogDensity = 0.012f;
    }

    static void Nivel3(Scene scene, Transform root)
    {
        // Zona del jefe: se quitan carpas y mesas que atravesaba, y hay dos andamios para esquivar.
        ClearAround(Marker(scene, "Marker_Boss_Spawn"), 4.5f);
        var a = MakePost(root, "Andamio_Oeste", new Vector3(100f, 0f, -96f), 34f);
        Move(scene, "Marker_Ammo_Rifle_2", a);
        var b = MakePost(root, "Andamio_Sur", new Vector3(104f, 0f, -118f), 30f);
        Move(scene, "Marker_Medkit_2", b);

        VisiblePerimeter(scene, root);
    }

    // ------------------------------------------------------------------ Puesto elevado

    // Contenedor con techo caminable y rampa. Regresa el punto sobre el techo, o null si no cupo.
    static Vector3? MakePost(Transform root, string name, Vector3 desired, float searchRadius)
    {
        var footprint = new Vector2(MeasureContainerLength() + RampLength + 1f, 5f);
        var place = Spot(desired, footprint, searchRadius, out float yaw);
        if (!place.HasValue) return null;

        var parent = new GameObject(name).transform;
        parent.SetParent(root);
        parent.SetPositionAndRotation(place.Value, Quaternion.identity); // se mide sin giro; se gira al terminar

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ContainerPath);
        float topWidth = 3f, topLength = 6f;
        if (prefab)
        {
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            inst.transform.localRotation = Quaternion.identity;
            inst.transform.localPosition = Vector3.zero;
            var b = BoundsOf(inst);
            // El lado largo del contenedor va en el eje de la rampa.
            if (b.size.x < b.size.z) { inst.transform.localRotation = Quaternion.Euler(0f, 90f, 0f); b = BoundsOf(inst); }
            float scale = PostHeight / Mathf.Max(0.1f, b.size.y);
            inst.transform.localScale *= scale;
            b = BoundsOf(inst);
            topLength = Mathf.Max(b.size.x, b.size.z);
            topWidth = Mathf.Min(b.size.x, b.size.z);
            // El conjunto contenedor + rampa queda centrado en el lugar elegido.
            Vector3 containerCenter = parent.TransformPoint(new Vector3(-RampLength * 0.5f, 0f, 0f));
            inst.transform.position += containerCenter - new Vector3(b.center.x, b.min.y, b.center.z);
            MarkStatic(inst);
        }
        else
        {
            Debug.LogWarning("[LevelPolish] No está " + ContainerPath);
            warnings++;
        }

        // Cuerpo sólido del contenedor, sin depender de la malla, y techo plano para caminar.
        var body = new GameObject("Cuerpo").AddComponent<BoxCollider>();
        body.transform.SetParent(parent, false);
        body.center = new Vector3(-RampLength * 0.5f, PostHeight * 0.5f, 0f);
        body.size = new Vector3(topLength, PostHeight, topWidth);
        MarkStatic(body.gameObject);

        // Rampa con barandales, pegada a un extremo del contenedor.
        var mat = FenceMaterial();
        float slope = Mathf.Atan2(PostHeight, RampLength);
        float hyp = Mathf.Sqrt(PostHeight * PostHeight + RampLength * RampLength);
        // Grosor de 0.4 m: la cara de arriba va de 0 a la altura del techo.
        Vector3 rampCenter = new Vector3(topLength * 0.5f, PostHeight * 0.5f - 0.2f / Mathf.Cos(slope), 0f);
        var ramp = Cube(parent, "Rampa", rampCenter, new Vector3(hyp, 0.4f, RampWidth), mat);
        ramp.transform.localRotation = Quaternion.Euler(0f, 0f, -slope * Mathf.Rad2Deg);
        MarkStatic(ramp);
        foreach (float side in new[] { -1f, 1f })
        {
            var rail = Cube(parent, "Barandal", rampCenter + new Vector3(0f, 0.55f, side * (RampWidth * 0.5f - 0.05f)), new Vector3(hyp, 0.08f, 0.08f), mat);
            rail.transform.localRotation = ramp.transform.localRotation;
            Object.DestroyImmediate(rail.GetComponent<Collider>());
            var topRail = Cube(parent, "Barandal_Techo", new Vector3(-RampLength * 0.5f, PostHeight + 0.55f, side * (topWidth * 0.5f - 0.05f)), new Vector3(topLength, 0.08f, 0.08f), mat);
            Object.DestroyImmediate(topRail.GetComponent<Collider>());
        }

        // Costados de la rampa cerrados: por debajo no cabe el jugador y se quedaría atorado.
        foreach (float side in new[] { -1f, 1f })
        {
            var skirt = new GameObject("Costado").AddComponent<BoxCollider>();
            skirt.transform.SetParent(parent, false);
            skirt.center = new Vector3(topLength * 0.5f, 0.9f, side * (RampWidth * 0.5f + 0.05f));
            skirt.size = new Vector3(RampLength + 0.6f, 1.8f, 0.1f);
            MarkStatic(skirt.gameObject);
        }

        // Luz que lo hace ver desde lejos.
        var light = new GameObject("Luz").AddComponent<Light>();
        light.transform.SetParent(parent, false);
        light.transform.localPosition = new Vector3(-RampLength * 0.5f, PostHeight + 2.5f, 0f);
        light.type = LightType.Point;
        light.color = new Color(1f, 0.72f, 0.4f);
        light.range = 12f;
        light.intensity = 2.2f;
        light.shadows = LightShadows.None;

        // Enlace de navegación: garantiza que los zombies suban, aunque el horneado no una la rampa con el techo.
        var link = parent.gameObject.AddComponent<NavMeshLink>();
        link.startPoint = new Vector3(topLength * 0.5f + RampLength * 0.5f + 0.8f, 0f, 0f);
        link.endPoint = new Vector3(-RampLength * 0.5f + topLength * 0.25f, PostHeight, 0f);
        link.width = RampWidth - 1f;
        link.bidirectional = true;

        parent.rotation = Quaternion.Euler(0f, yaw, 0f);
        Debug.Log($"[LevelPolish] {name} en {place.Value} con giro {yaw}.");
        return parent.TransformPoint(new Vector3(-RampLength * 0.5f - topLength * 0.2f, PostHeight + 0.05f, 0f));
    }

    static float MeasureContainerLength()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ContainerPath);
        if (!prefab) return 6f;
        var inst = Object.Instantiate(prefab);
        var b = BoundsOf(inst);
        Object.DestroyImmediate(inst);
        return Mathf.Max(b.size.x, b.size.z) * PostHeight / Mathf.Max(0.1f, b.size.y);
    }

    static void PlaceCar(Transform root, Vector3 pos, float yaw)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CarPath);
        if (!prefab) { Debug.LogWarning("[LevelPolish] No está " + CarPath); warnings++; return; }
        var car = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root);
        car.name = "Auto_Escape";
        car.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
        var b = BoundsOf(car);
        car.transform.position += Vector3.up * (pos.y - b.min.y);
        b = BoundsOf(car);
        var box = car.AddComponent<BoxCollider>();
        box.center = car.transform.InverseTransformPoint(b.center);
        Vector3 s = car.transform.lossyScale;
        Vector3 local = Quaternion.Inverse(car.transform.rotation) * b.size;
        box.size = new Vector3(Mathf.Abs(local.x / s.x), Mathf.Abs(local.y / s.y), Mathf.Abs(local.z / s.z));
        MarkStatic(car);
    }

    // Busca en espiral un lugar plano y libre, cerca de lo pedido. size = (largo en x local, ancho en z local).
    static Vector3? Spot(Vector3 desired, Vector2 size, float searchRadius, out float yaw)
    {
        yaw = 0f;
        for (float r = 0f; r <= searchRadius; r += 2f)
        {
            int samples = r == 0f ? 1 : Mathf.Max(8, Mathf.CeilToInt(r * 1.5f));
            for (int i = 0; i < samples; i++)
            {
                float a = i * Mathf.PI * 2f / samples;
                var c = new Vector3(desired.x + Mathf.Cos(a) * r, 0f, desired.z + Mathf.Sin(a) * r);
                foreach (float y in new[] { 0f, 90f, 180f, 270f })
                {
                    if (Fits(c, size, y, out float groundY))
                    {
                        yaw = y;
                        return new Vector3(c.x, groundY, c.z);
                    }
                }
            }
        }
        Debug.LogWarning($"[LevelPolish] Sin lugar libre cerca de {desired}, huella {size}. Estorban: " +
            string.Join(", ", blockers.OrderByDescending(k => k.Value).Take(10).Select(k => k.Key + "×" + k.Value)));
        blockers.Clear();
        warnings++;
        return null;
    }

    static readonly Dictionary<string, int> blockers = new Dictionary<string, int>();
    static void Note(string n) { blockers.TryGetValue(n, out int v); blockers[n] = v + 1; }

    static bool Fits(Vector3 c, Vector2 size, float yaw, out float groundY)
    {
        groundY = 0f;
        var rot = Quaternion.Euler(0f, yaw, 0f);
        float hx = size.x * 0.5f, hz = size.y * 0.5f;
        var heights = new List<float>();
        foreach (var off in new[] { Vector3.zero, new Vector3(hx, 0, hz), new Vector3(-hx, 0, hz), new Vector3(hx, 0, -hz), new Vector3(-hx, 0, -hz) })
        {
            Vector3 p = c + rot * off;
            if (!Physics.Raycast(new Vector3(p.x, 30f, p.z), Vector3.down, out var hit, 60f, ~0, QueryTriggerInteraction.Ignore)) return false;
            if (!IsGround(hit.collider)) { Note("suelo:" + hit.collider.name); return false; }
            heights.Add(hit.point.y);
        }
        if (heights.Max() - heights.Min() > 0.35f) return false;
        groundY = heights.Max();

        Vector3 center = new Vector3(c.x, groundY + 2.2f, c.z);
        foreach (var col in Physics.OverlapBox(center, new Vector3(hx + 0.8f, 2f, hz + 0.8f), rot, ~0, QueryTriggerInteraction.Ignore))
            if (!IsGround(col)) { Note(col.name); return false; }

        // Debe estar sobre terreno ya caminable para no crear islas.
        return NavMesh.SamplePosition(new Vector3(c.x, groundY, c.z), out _, 1.5f, NavMesh.AllAreas);
    }

    static bool IsGround(Collider c)
    {
        string n = c.name.ToLowerInvariant();
        return c is TerrainCollider || GroundNames.Any(n.Contains);
    }

    // ------------------------------------------------------------------ Límites y luces

    // Los muros invisibles de "Limites" ahora se ven: cerca alta con una franja de aviso.
    static void VisiblePerimeter(Scene scene, Transform root)
    {
        var limits = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Limites");
        if (!limits) { Debug.LogWarning($"[LevelPolish] {scene.name} sin Limites"); warnings++; return; }

        var parent = new GameObject("Perimetro_Visible").transform;
        parent.SetParent(root);
        var mat = FenceMaterial();
        var stripe = StripeMaterial();
        foreach (var box in limits.GetComponentsInChildren<BoxCollider>())
        {
            Vector3 c = box.bounds.center, s = box.bounds.size;
            const float top = 5f, bottom = -8f;
            var wall = Cube(parent, "Cerca_" + box.name, new Vector3(c.x, (top + bottom) * 0.5f, c.z),
                new Vector3(Mathf.Max(s.x, 0.25f), top - bottom, Mathf.Max(s.z, 0.25f)), mat);
            Object.DestroyImmediate(wall.GetComponent<Collider>());
            var band = Cube(parent, "Franja_" + box.name, new Vector3(c.x, top - 0.4f, c.z),
                new Vector3(s.x + 0.1f, 0.35f, s.z + 0.1f), stripe);
            Object.DestroyImmediate(band.GetComponent<Collider>());
        }
    }

    // Faroles cada 34 m por la ruta del objetivo: dan lectura al camino sin aclarar todo el nivel.
    static void GuideLights(Scene scene, Transform root)
    {
        var player = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Player");
        if (!player) return;
        var stops = new List<Vector3> { player.transform.position, Marker(scene, "Marker_Weapon_Rifle"), Marker(scene, "Marker_Generator_1"),
            Marker(scene, "Marker_Generator_2"), Marker(scene, "Marker_Keycard_Roja"), Marker(scene, "Marker_Generator_3"), Marker(scene, "Marker_Door_Roja") };
        var parent = new GameObject("Luces_Ruta").transform;
        parent.SetParent(root);
        var path = new NavMeshPath();
        float acc = 0f;
        int count = 0;
        for (int i = 0; i + 1 < stops.Count && count < 12; i++)
        {
            if (!NavMesh.SamplePosition(stops[i], out var a, 5f, NavMesh.AllAreas)) continue;
            if (!NavMesh.SamplePosition(stops[i + 1], out var b, 5f, NavMesh.AllAreas)) continue;
            if (!NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path)) continue;
            for (int k = 0; k + 1 < path.corners.Length && count < 12; k++)
            {
                Vector3 p = path.corners[k], q = path.corners[k + 1];
                float len = Vector3.Distance(p, q);
                while (acc + len >= 34f && count < 12)
                {
                    p = Vector3.MoveTowards(p, q, 34f - acc);
                    len = Vector3.Distance(p, q);
                    acc = 0f;
                    var go = new GameObject("Luz_Ruta_" + count++);
                    go.transform.SetParent(parent);
                    go.transform.position = p + Vector3.up * 4.5f;
                    var l = go.AddComponent<Light>();
                    l.type = LightType.Point;
                    l.color = new Color(1f, 0.74f, 0.48f);
                    l.range = 15f;
                    l.intensity = 2.4f;
                    l.shadows = LightShadows.None;
                }
                acc += len;
            }
        }
        Debug.Log($"[LevelPolish] {scene.name}: {count} luces de ruta.");
    }

    // ------------------------------------------------------------------ Correcciones de escena

    // Quita props pequeños que el jefe atravesaría al despertar. Nunca edificios ni el suelo.
    static void ClearAround(Vector3 center, float radius)
    {
        var area = new Bounds(center + Vector3.up * 2f, new Vector3(radius * 2f, 4f, radius * 2f));
        int n = 0;
        foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (!r.bounds.Intersects(area) || r.GetComponentInParent<BossPillar>() || r.GetComponentInParent<Pickup>()) continue;
            string lower = r.name.ToLowerInvariant();
            if (GroundNames.Any(lower.Contains) || lower.Contains("bld")) continue;
            Vector3 s = r.bounds.size;
            if (Mathf.Max(s.x, s.z) > 12f) continue;
            r.gameObject.SetActive(false);
            n++;
        }
        Debug.Log($"[LevelPolish] Props quitados junto al jefe: {n}.");
    }

    // El collider debe empezar donde empieza el pilar visible.
    static void FixPillarColliders()
    {
        foreach (var pillar in Object.FindObjectsByType<BossPillar>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var cap = pillar.GetComponent<CapsuleCollider>();
            var visual = pillar.transform.Find("Pilar_Visual");
            if (cap && visual) cap.center = new Vector3(0f, visual.localPosition.y, 0f);
        }
    }

    // ------------------------------------------------------------------ NavMesh

    // Solo vuelve a hornear el Nivel 3, sin regenerar el acabado. Batch: -executeMethod LevelPolishSetup.RebakeNivel3
    public static void RebakeNivel3()
    {
        var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Nivel_3.unity");
        Rebake(scene);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }

    static void Rebake(Scene scene)
    {
        var surface = Object.FindFirstObjectByType<NavMeshSurface>();
        if (!surface) { Debug.LogWarning($"[LevelPolish] {scene.name} sin NavMeshSurface"); warnings++; return; }

        // Puertas y barricada se abren en juego: su hueco debe existir en el NavMesh y su obstáculo lo tapa.
        var temporary = new List<GameObject>();
        temporary.AddRange(Object.FindObjectsByType<Door>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Select(d => d.gameObject));
        temporary.AddRange(Object.FindObjectsByType<Object_Hitbox>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Select(o => o.gameObject));
        // Troncos y postes son obstáculos pequeños: no deben recortar el NavMesh ni cerrar pasos.
        foreach (var cap in Object.FindObjectsByType<CapsuleCollider>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            if (cap.name.StartsWith("Col_")) temporary.Add(cap.gameObject);
        foreach (var g in temporary) g.SetActive(false);
        var settings = surface.GetBuildSettings();
        // Sin horneado bajo el piso: ahí los puntos de aparición caían en islas sin salida.
        if (surface.collectObjects == CollectObjects.Volume)
        {
            surface.center = new Vector3(surface.center.x, 29f, surface.center.z);
            surface.size = new Vector3(surface.size.x, 60f, surface.size.z);
        }
        surface.BuildNavMesh();
        foreach (var g in temporary) g.SetActive(true);

        string folder = "Assets/Scenes/" + scene.name;
        if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/Scenes", scene.name);
        string path = folder + "/NavMesh_Acabado.asset";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(surface.navMeshData, path);
        EditorUtility.SetDirty(surface);
        Debug.Log($"[LevelPolish] {scene.name}: NavMesh en {path}, radio {settings.agentRadius}.");
    }

    // Un zombie que aparece en una isla sin salida nunca llega y deja el objetivo sin cumplir:
    // cada punto de aparición debe tener camino completo hasta el inicio del jugador.
    static void FixSpawnPoints(Scene scene)
    {
        var player = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Player");
        if (!player || !NavMesh.SamplePosition(player.transform.position, out var start, 3f, NavMesh.AllAreas)) return;
        var path = new NavMeshPath();
        bool Connected(Vector3 p, out Vector3 snapped)
        {
            snapped = p;
            if (!NavMesh.SamplePosition(p, out var h, 3f, NavMesh.AllAreas)) return false;
            snapped = h.position;
            return NavMesh.CalculatePath(start.position, h.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete;
        }
        foreach (var r in scene.GetRootGameObjects())
            foreach (var t in r.GetComponentsInChildren<Transform>(true))
            {
                if (!t.name.StartsWith("Marker_Spawn") || Connected(t.position, out _)) continue;
                bool moved = false;
                for (float radius = 2f; radius <= 30f && !moved; radius += 2f)
                    for (int i = 0; i < 16 && !moved; i++)
                    {
                        float a = i * Mathf.PI / 8f;
                        if (!Connected(t.position + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius, out var q)) continue;
                        Debug.Log($"[LevelPolish] {scene.name}: {t.name} movido de {t.position} a {q} (no tenía camino).");
                        t.position = q;
                        moved = true;
                    }
                if (!moved) { Debug.LogWarning($"[LevelPolish] {scene.name}: {t.name} sin lugar con camino"); warnings++; }
            }
    }

    // ------------------------------------------------------------------ Utilidades

    static Vector3 Marker(Scene scene, string name)
    {
        var t = FindTransform(scene, name);
        if (t) return t.position;
        Debug.LogWarning($"[LevelPolish] {scene.name} sin {name}");
        warnings++;
        return Vector3.zero;
    }

    static void Move(Scene scene, string name, Vector3? to)
    {
        var t = FindTransform(scene, name);
        if (t && to.HasValue) t.position = to.Value;
    }

    static Transform FindTransform(Scene scene, string name)
    {
        foreach (var r in scene.GetRootGameObjects())
            foreach (var t in r.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
        return null;
    }

    static Bounds BoundsOf(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.one);
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    static GameObject Cube(Transform parent, string name, Vector3 localPos, Vector3 size, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }

    static void MarkStatic(GameObject go)
    {
        foreach (var t in go.GetComponentsInChildren<Transform>(true))
            GameObjectUtility.SetStaticEditorFlags(t.gameObject,
                GameObjectUtility.GetStaticEditorFlags(t.gameObject) | StaticEditorFlags.NavigationStatic);
    }

    static Material FenceMaterial()
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/M_Cerca.mat");
        if (mat) return mat;
        mat = new Material(Shader.Find("Standard")) { color = new Color(0.22f, 0.23f, 0.25f) };
        AssetDatabase.CreateAsset(mat, "Assets/Materials/M_Cerca.mat");
        return mat;
    }

    static Material StripeMaterial()
    {
        const string path = "Assets/Materials/M_Franja_Aviso.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat) return mat;
        mat = new Material(Shader.Find("Standard")) { color = new Color(0.75f, 0.22f, 0.17f) };
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", new Color(0.75f, 0.22f, 0.17f) * 0.8f);
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }
}

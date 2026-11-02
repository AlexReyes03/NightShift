using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

// Construye los niveles 2 y 3 a partir de la ciudad de demo de POLYGON Apocalypse (Synty) y agrega
// los marcadores (Marker_*) que usan los sistemas de juego en los tres niveles.
//
//   NightShift → Levels → Build Nivel 2 (Distrito Central)
//   NightShift → Levels → Build Nivel 3 (Planta Helix)
//   NightShift → Levels → Add Markers Nivel 1
//
// Pasos por nivel: copiar la ciudad → quitar lo que queda fuera de la zona jugable → noche →
// colisionadores → muros invisibles → NavMesh → jugador → marcadores → guardar.
public static class NightShiftLevelBuilder
{
    const string CityDemo = "Assets/Models/PolygonApocalypse/Scenes/Demo_City_Standard.unity";
    const string GameScene = "Assets/Scenes/Nivel_Game.unity";
    const string PlayerPrefab = "Assets/Prefabs/Player_FPS.prefab";
    const string NightSkybox = "Assets/Materials/Skybox/Skybox_1.mat";

    // Zona jugable: rectángulo en XZ (centro y medio tamaño).
    struct Region { public Vector2 center, half; public Region(float cx, float cz, float hx, float hz) { center = new Vector2(cx, cz); half = new Vector2(hx, hz); } }

    // Marcador: nombre, posición XZ y (opcional) giro y escala (la reja del puente usa escala para ser un portón ancho).
    struct M
    {
        public string name; public Vector3 pos; public float yaw; public Vector3 scale;
        public M(string n, float x, float z, float yaw = 0f, Vector3? scale = null) { name = n; pos = new Vector3(x, 0, z); this.yaw = yaw; this.scale = scale ?? Vector3.one; }
    }

    // ------------------------------------------------------------------ Nivel 2
    [MenuItem("NightShift/Levels/Build Nivel 2 (Distrito Central)")]
    public static void BuildNivel2()
    {
        var region = new Region(5f, -42f, 145f, 142f);
        var markers = new List<M>
        {
            new M("Marker_Generator_1", 95, -78), new M("Marker_Generator_2", 47, 47), new M("Marker_Generator_3", -39, -71),
            // Salida: la reja del puente (requiere la tarjeta roja del estacionamiento norte) y, detrás, el puente.
            new M("Marker_Keycard_Roja", 52, 52),
            new M("Marker_Door_Roja", -112, 1, yaw: 90f, scale: new Vector3(12f, 1.4f, 1f)),
            new M("Marker_Exit", -128, 1),
            new M("Marker_Checkpoint_1", 40, -60), new M("Marker_Checkpoint_2", -60, 0),
            new M("Marker_Weapon_Rifle", 6, -138),
            new M("Marker_Medkit_1", 90, -88), new M("Marker_Medkit_2", 40, 40), new M("Marker_Medkit_3", -45, -60),
            new M("Marker_Armor_1", 2, -100), new M("Marker_Armor_2", -80, 2),
            new M("Marker_Ammo_Pistola_1", 10, -130), new M("Marker_Ammo_Pistola_2", 60, -30),
            new M("Marker_Ammo_Escopeta_1", 100, -80), new M("Marker_Ammo_Escopeta_2", -30, -50),
            new M("Marker_Ammo_Rifle_1", 45, 35), new M("Marker_Ammo_Rifle_2", -90, 5), new M("Marker_Ammo_Rifle_3", 0, -60),
            new M("Marker_Spawn_1", 130, -60), new M("Marker_Spawn_2", 130, -130), new M("Marker_Spawn_3", 80, 70),
            new M("Marker_Spawn_4", 0, 80), new M("Marker_Spawn_5", -60, -100), new M("Marker_Spawn_6", -100, -40),
            new M("Marker_Spawn_7", 20, -20), new M("Marker_Spawn_8", 70, -150),
        };
        Build("Nivel_2", region, new Vector3(0, 0, -145), 0f, markers,
            lights: new[] { (new Vector3(95, 3, -78), new Color(1f, 0.35f, 0.25f)), (new Vector3(47, 3, 47), new Color(1f, 0.35f, 0.25f)),
                            (new Vector3(-39, 3, -71), new Color(1f, 0.35f, 0.25f)), (new Vector3(-118, 4, 1), new Color(1f, 0.75f, 0.45f)),
                            (new Vector3(0, 4, -145), new Color(1f, 0.7f, 0.4f)) });
    }

    // ------------------------------------------------------------------ Nivel 3
    [MenuItem("NightShift/Levels/Build Nivel 3 (Laboratorio Helix)")]
    public static void BuildNivel3()
    {
        // La obra en construcción junto a la planta: cráter amplio con camiones, carpas y grúa (arena del jefe).
        var region = new Region(112f, -110f, 30f, 40f);
        var markers = new List<M>
        {
            new M("Marker_Boss_Spawn", 121, -95),
            new M("Marker_Pillar_1", 106.6f, -98.1f), new M("Marker_Pillar_2", 125.3f, -103.1f),
            new M("Marker_Pillar_3", 102.5f, -109.4f), new M("Marker_Pillar_4", 117.2f, -98.8f),
            new M("Marker_Barrel_1", 112, -90), new M("Marker_Barrel_2", 128, -92), new M("Marker_Barrel_3", 100, -104),
            new M("Marker_Barrel_4", 120, -115), new M("Marker_Barrel_5", 110, -105), new M("Marker_Barrel_6", 134, -106),
            new M("Marker_Checkpoint_1", 92, -128), new M("Marker_Checkpoint_2", 104, -115),
            new M("Marker_Medkit_1", 88, -120), new M("Marker_Medkit_2", 135, -80),
            new M("Marker_Armor_1", 95, -135),
            new M("Marker_Ammo_Rifle_1", 100, -125), new M("Marker_Ammo_Rifle_2", 130, -85),
            new M("Marker_Ammo_Escopeta_1", 90, -110), new M("Marker_Ammo_Pistola_1", 96, -140),
            new M("Marker_Spawn_1", 86, -80), new M("Marker_Spawn_2", 138, -75), new M("Marker_Spawn_3", 138, -135),
            new M("Marker_Spawn_4", 86, -145), new M("Marker_Spawn_5", 110, -72),
        };
        Build("Nivel_3", region, new Vector3(90, 0, -132), 45f, markers,
            lights: new[] { (new Vector3(121, 5, -95), new Color(0.18f, 0.8f, 0.44f)), (new Vector3(108, 5, -100), new Color(0.18f, 0.8f, 0.44f)),
                            (new Vector3(128, 5, -104), new Color(0.18f, 0.8f, 0.44f)), (new Vector3(90, 4, -132), new Color(1f, 0.25f, 0.2f)),
                            (new Vector3(110, 4, -120), new Color(1f, 0.7f, 0.4f)) });
    }

    // ------------------------------------------------------------------ Nivel 1 (solo marcadores)
    [MenuItem("NightShift/Levels/Add Markers Nivel 1")]
    public static void AddMarkersNivel1()
    {
        var scene = EditorSceneManager.OpenScene(GameScene, OpenSceneMode.Single);
        var root = ResetMarkersRoot(scene);

        // Spawns y objetivos de la barricada: los que ya usaba Zombies_Manager.
        var mgr = Object.FindFirstObjectByType<Zombies_Manager>();
        if (mgr)
        {
            for (int i = 0; i < mgr.spawnPoints.Length; i++)
                if (mgr.spawnPoints[i]) Place(root, $"Marker_Spawn_{i + 1}", mgr.spawnPoints[i].position, snap: false);
            for (int i = 0; i < mgr.targets.Length; i++)
                if (mgr.targets[i]) Place(root, $"Marker_Target_{i + 1}", mgr.targets[i].position, snap: false);
        }
        var list = new List<M>
        {
            // Tras las oleadas: llaves del auto dentro de la tienda de enfrente, escopeta junto a ellas (GDD: escopeta al final del nivel 1)
            new M("Marker_Keys", -3.6f, 16.4f), new M("Marker_Weapon_Escopeta", 7.3f, 16.2f),
            new M("Marker_Exit", -12.3f, -0.8f), // junto a la camioneta (el auto de escape)
           
            new M("Marker_Checkpoint_1", 0f, -1f), new M("Marker_Checkpoint_2", 0f, 12f),
            new M("Marker_Ammo_Pistola_1", -5.6f, -1.3f), new M("Marker_Ammo_Pistola_2", 5.6f, -1.3f),
            new M("Marker_Medkit_1", -10f, -3f), new M("Marker_Armor_1", 10f, -3f),
        };
        var player1 = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Player");
        reachFrom = player1 ? player1.transform.position : (Vector3?)null;
        foreach (var m in list) Place(root, m.name, m.pos, snap: true);
        reachFrom = null;
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"[LevelBuilder] Marcadores del Nivel 1: {root.childCount}");
    }

    // =================================================================== Construcción
    static void Build(string name, Region region, Vector3 start, float yaw, List<M> markers, (Vector3, Color)[] lights)
    {
        EnsurePlayerPrefab();
        string path = $"Assets/Scenes/{name}.unity";
        if (File.Exists(path)) AssetDatabase.DeleteAsset(path);
        if (!AssetDatabase.CopyAsset(CityDemo, path)) { Debug.LogError("[LevelBuilder] No se pudo copiar la ciudad"); return; }
        var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);

        int removed = CullOutside(scene, region, 45f);
        MakeNight(lights);
        int cols = AddColliders(scene, region);
        AddBoundaryWalls(scene, region);
        BakeNavMesh(scene, name, region);
        var player = PlacePlayer(scene, start, yaw);

        var root = ResetMarkersRoot(scene);
        reachFrom = player.transform.position;
        foreach (var m in markers) Place(root, m.name, m.pos, snap: true, m.yaw, m.scale);
        reachFrom = null;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AddToBuildSettings(path);
        Debug.Log($"[LevelBuilder] {name}: quitados {removed} objetos, {cols} colisionadores, jugador en {player.transform.position}, {markers.Count} marcadores");
    }

    // Quita los objetos (raíz de prefab) que quedan totalmente fuera de la zona jugable + margen de vista.
    static int CullOutside(Scene scene, Region r, float margin)
    {
        var area = new Bounds(new Vector3(r.center.x, 0, r.center.y), new Vector3((r.half.x + margin) * 2, 2000, (r.half.y + margin) * 2));
        var groups = new Dictionary<GameObject, Bounds>();
        foreach (var rend in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var go = PrefabUtility.GetOutermostPrefabInstanceRoot(rend.gameObject) ?? rend.gameObject;
            if (groups.TryGetValue(go, out var b)) { b.Encapsulate(rend.bounds); groups[go] = b; }
            else groups[go] = rend.bounds;
        }
        int n = 0;
        foreach (var kv in groups)
        {
            if (!kv.Key) continue;
            string lower = kv.Key.name.ToLowerInvariant();
            bool sky = lower.Contains("cloud") || lower.Contains("skydome") || lower.Contains("sky_");
            if (sky || !kv.Value.Intersects(area)) { Object.DestroyImmediate(kv.Key); n++; }
        }
        // Cámaras y listeners de la demo.
        foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Object.DestroyImmediate(c.gameObject);
        foreach (var l in Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (l) Object.DestroyImmediate(l);
        return n;
    }

    // Noche: cielo de Nivel_Game, luna fría, niebla y luces puntuales en los objetivos.
    static void MakeNight((Vector3, Color)[] lights)
    {
        Lightmapping.lightingDataAsset = null;   // la iluminación horneada de la demo es de día
        var sky = AssetDatabase.LoadAssetAtPath<Material>(NightSkybox);
        if (sky) RenderSettings.skybox = sky;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.10f, 0.12f, 0.20f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.04f, 0.05f, 0.10f);
        RenderSettings.fogDensity = 0.018f;
        foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (l.type == LightType.Directional)
            {
                l.color = new Color(0.55f, 0.65f, 0.95f);
                l.intensity = 0.35f;
                l.shadows = LightShadows.Soft;
                l.transform.rotation = Quaternion.Euler(55f, -30f, 0f);
            }
            else l.intensity *= 1.2f;
            l.lightmapBakeType = LightmapBakeType.Realtime;
        }
        var parent = new GameObject("Luces_Nivel").transform;
        int i = 0;
        foreach (var (pos, color) in lights)
        {
            var go = new GameObject($"Luz_{i++}");
            go.transform.SetParent(parent);
            go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.color = color; l.range = 16f; l.intensity = 3f;
            l.shadows = LightShadows.None;
        }
    }

    // Colisionadores de malla para edificios, suelo y props grandes (las prefabs de Synty no los traen).
    static int AddColliders(Scene scene, Region r)
    {
        var area = new Bounds(new Vector3(r.center.x, 0, r.center.y), new Vector3(r.half.x * 2 + 20, 2000, r.half.y * 2 + 20));
        string[] skip = { "tree", "bush", "grass", "flower", "plant", "leaves", "fern", "ivy", "vine", "cloud", "wire", "cable", "decal", "puddle", "leaf" };
        int n = 0;
        foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            var rend = mf.GetComponent<MeshRenderer>();
            if (!rend || !mf.sharedMesh || mf.GetComponent<Collider>()) continue;
            if (!rend.bounds.Intersects(area)) continue;
            var size = rend.bounds.size;
            if (Mathf.Max(size.x, size.y, size.z) < 0.6f) continue;
            string lower = mf.name.ToLowerInvariant();
            if (skip.Any(lower.Contains)) continue;
            var mc = mf.gameObject.AddComponent<MeshCollider>();
            mc.sharedMesh = mf.sharedMesh;
            GameObjectUtility.SetStaticEditorFlags(mf.gameObject, GameObjectUtility.GetStaticEditorFlags(mf.gameObject) | StaticEditorFlags.NavigationStatic);
            n++;
        }
        return n;
    }

    // Muros invisibles en el borde de la zona jugable.
    static void AddBoundaryWalls(Scene scene, Region r)
    {
        var parent = new GameObject("Limites").transform;
        void Wall(string n, Vector3 c, Vector3 s)
        {
            var go = new GameObject(n);
            go.transform.SetParent(parent);
            go.transform.position = c;
            go.AddComponent<BoxCollider>().size = s;
        }
        float cx = r.center.x, cz = r.center.y, hx = r.half.x, hz = r.half.y;
        Wall("Norte", new Vector3(cx, 10, cz + hz), new Vector3(hx * 2, 60, 1));
        Wall("Sur", new Vector3(cx, 10, cz - hz), new Vector3(hx * 2, 60, 1));
        Wall("Este", new Vector3(cx + hx, 10, cz), new Vector3(1, 60, hz * 2));
        Wall("Oeste", new Vector3(cx - hx, 10, cz), new Vector3(1, 60, hz * 2));
    }

    static void BakeNavMesh(Scene scene, string name, Region r)
    {
        foreach (var s in Object.FindObjectsByType<NavMeshSurface>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Object.DestroyImmediate(s.gameObject);
        var go = new GameObject("NavMesh");
        go.transform.position = new Vector3(r.center.x, 0, r.center.y);
        var surface = go.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.Volume;
        surface.center = new Vector3(0, 10, 0);
        surface.size = new Vector3(r.half.x * 2, 80, r.half.y * 2);
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        surface.BuildNavMesh();
        string folder = $"Assets/Scenes/{name}";
        Directory.CreateDirectory(folder);
        string asset = $"{folder}/NavMesh.asset";
        if (File.Exists(asset)) AssetDatabase.DeleteAsset(asset);
        AssetDatabase.CreateAsset(surface.navMeshData, asset);
        surface.navMeshData = AssetDatabase.LoadAssetAtPath<NavMeshData>(asset);
        surface.AddData();
        EditorUtility.SetDirty(surface);
    }

    // El jugador se crea a partir de una prefab del Player de Nivel_Game (cámara, arma, esfera de fundido).
    static void EnsurePlayerPrefab()
    {
        if (File.Exists(PlayerPrefab)) return;
        var scene = EditorSceneManager.OpenScene(GameScene, OpenSceneMode.Single);
        var player = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Player");
        if (!player) throw new System.Exception("Nivel_Game no tiene Player");
        Directory.CreateDirectory(Path.GetDirectoryName(PlayerPrefab));
        PrefabUtility.SaveAsPrefabAsset(player, PlayerPrefab);
    }

    static GameObject PlacePlayer(Scene scene, Vector3 start, float yaw)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefab);
        var player = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        PrefabUtility.UnpackPrefabInstance(player, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        player.name = "Player";
        player.transform.SetPositionAndRotation(Snap(start) + Vector3.up * 0.1f, Quaternion.Euler(0, yaw, 0));
        return player;
    }

    static Transform ResetMarkersRoot(Scene scene)
    {
        foreach (var g in scene.GetRootGameObjects()) if (g.name == "Markers") Object.DestroyImmediate(g);
        return new GameObject("Markers").transform;
    }

    static void Place(Transform root, string name, Vector3 pos, bool snap, float yaw = 0f, Vector3? scale = null)
    {
        var go = new GameObject(name);
        go.transform.SetParent(root);
        go.transform.position = snap ? Snap(pos) : pos;
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        go.transform.localScale = scale ?? Vector3.one;
    }

    // Inicio del jugador: los marcadores se colocan donde se puede llegar caminando desde aquí.
    static Vector3? reachFrom;

    // Ajusta un punto XZ al NavMesh. Si hay inicio del jugador, busca en anillos (hasta 45 m) el punto más
    // cercano al que se llega caminando desde él (path completo), para que ningún objetivo quede inalcanzable.
    static Vector3 Snap(Vector3 p)
    {
        if (reachFrom.HasValue && NavMesh.SamplePosition(reachFrom.Value, out var start, 3f, NavMesh.AllAreas))
        {
            var path = new NavMeshPath();
            for (float radius = 0f; radius <= 45f; radius += 2.5f)
            {
                int samples = radius == 0f ? 1 : 16;
                Vector3? best = null; float bestD = float.MaxValue;
                for (int i = 0; i < samples; i++)
                {
                    float a = i * Mathf.PI * 2f / samples;
                    var c = new Vector3(p.x + Mathf.Cos(a) * radius, 1f, p.z + Mathf.Sin(a) * radius);
                    if (!NavMesh.SamplePosition(c, out var h, 2f, NavMesh.AllAreas)) continue;
                    if (!NavMesh.CalculatePath(start.position, h.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) continue;
                    float d = Vector3.Distance(new Vector3(h.position.x, 0, h.position.z), new Vector3(p.x, 0, p.z));
                    if (d < bestD) { bestD = d; best = h.position; }
                }
                if (best.HasValue)
                {
                    if (bestD > 3f) Debug.Log($"[LevelBuilder] Marcador movido {bestD:0} m para que sea alcanzable: {p} → {best.Value}");
                    return best.Value;
                }
            }
            Debug.LogWarning($"[LevelBuilder] Ningún punto alcanzable cerca de {p}");
        }
        // Se busca desde el nivel de la calle (y ≈ 1) para no caer sobre techos.
        var probe = new Vector3(p.x, 1f, p.z);
        if (NavMesh.SamplePosition(probe, out var nh, 12f, NavMesh.AllAreas)) return nh.position;
        Debug.LogWarning($"[LevelBuilder] Sin NavMesh cerca de {p}");
        return probe;
    }

    static void AddToBuildSettings(string path)
    {
        var scenes = EditorBuildSettings.scenes.ToList();
        if (scenes.Any(s => s.path == path)) return;
        scenes.Add(new EditorBuildSettingsScene(path, true));
        // Orden: Title, Start, Game, Nivel_2, Nivel_3.
        string[] order = { "Nivel_Title", "Nivel_Start", "Nivel_Game", "Nivel_2", "Nivel_3" };
        EditorBuildSettings.scenes = scenes.OrderBy(s => { int i = System.Array.IndexOf(order, Path.GetFileNameWithoutExtension(s.path)); return i < 0 ? 99 : i; }).ToArray();
    }
}

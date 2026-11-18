using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Verificación del proyecto convertido (también sirve desde batch):
//   -executeMethod NightShiftVerify.Run  (-screenshotDir <carpeta>)
// 1. Cambia el target a PC (Standalone) y ajusta nombre/identificador.
// 2. Busca scripts faltantes en escenas y prefabs.
// 3. Guarda una captura de cada escena del build desde la Main Camera.
public static class NightShiftVerify
{
    [MenuItem("NightShift/Verify Project")]
    public static void Run()
    {
        ConfigureStandalone();
        int missing = CountMissingScripts();
        string dir = GetArg("-screenshotDir") ?? Path.Combine(Path.GetTempPath(), "NightShiftShots");
        Directory.CreateDirectory(dir);
        foreach (var s in EditorBuildSettings.scenes.Where(s => s.enabled))
            Screenshot(s.path, dir);
        Debug.Log($"[NightShiftVerify] OK. Scripts faltantes: {missing}. Capturas en {dir}");
    }

    // Compila el juego para PC. Batch: -executeMethod NightShiftVerify.BuildPlayer -buildOut <ruta>
    [MenuItem("NightShift/Build Player (PC)")]
    public static void BuildPlayer()
    {
        ConfigureStandalone();
        bool win = EditorUserBuildSettings.activeBuildTarget == BuildTarget.StandaloneWindows64;
        string outPath = GetArg("-buildOut") ?? Path.Combine("Builds", win ? "NightShift/NightShift.exe" : "NightShift.app");
        var options = new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
            locationPathName = outPath,
            target = EditorUserBuildSettings.activeBuildTarget,
            options = BuildOptions.None,
        };
        var report = UnityEditor.BuildPipeline.BuildPlayer(options);
        var s = report.summary;
        Debug.Log($"[NightShiftVerify] Build {s.result}: {outPath}, {s.totalErrors} errores, {s.totalSize / (1024 * 1024)} MB, {s.totalTime}");
        if (Application.isBatchMode && s.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(1);
    }

    // Vuelve a hornear el NavMesh del Nivel 2 con el radio actual del agente (0.45 m: el jugador mide 0.35 m;
    // con 0.2 m salían pasillos por donde el jugador no cabe). La reja se apaga para que no quede
    // horneada como pared: en juego la bloquea su NavMeshObstacle, que se quita al abrirla.
    [MenuItem("NightShift/Rebake Nivel 2")]
    public static void RebakeNivel2()
    {
        var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Nivel_2.unity");
        var doors = Object.FindObjectsByType<Door>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        foreach (var d in doors) d.gameObject.SetActive(false);
        var surface = Object.FindFirstObjectByType<Unity.AI.Navigation.NavMeshSurface>();
        surface.BuildNavMesh();
        foreach (var d in doors) d.gameObject.SetActive(true);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
        Debug.Log("[Rebake] Nivel_2 listo, radio " + surface.GetBuildSettings().agentRadius);
    }

    // ¿Se puede llegar caminando a cada objetivo? Calcula caminos por el NavMesh desde donde aparece el jugador
    // hasta cada marcador importante de cada nivel. Batch: -executeMethod NightShiftVerify.CheckReachability
    [MenuItem("NightShift/Check Reachability")]
    // Cada rampa debe tener NavMesh encima y ninguno debajo, o los zombies la atravesarían.
    // Batch: -executeMethod NightShiftVerify.CheckRamps
    public static void CheckRamps()
    {
        int problems = 0;
        foreach (var name in new[] { "Nivel_2", "Nivel_3" })
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene($"Assets/Scenes/{name}.unity");
            foreach (var ramp in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.name == "Rampa"))
                foreach (var along in new[] { -2.5f, -1f, 0f, 1f })
                {
                    Vector3 top = ramp.position + ramp.right * along + ramp.up * 0.2f;
                    bool over = UnityEngine.AI.NavMesh.SamplePosition(top, out _, 0.5f, UnityEngine.AI.NavMesh.AllAreas);
                    bool under = UnityEngine.AI.NavMesh.SamplePosition(new Vector3(top.x, 0f, top.z), out _, 0.5f, UnityEngine.AI.NavMesh.AllAreas);
                    if (!over || under) problems++;
                    Debug.Log($"[Ramp] {name} {ramp.parent.name} a {along} m: encima {over}, debajo {under}");
                }
        }
        Debug.Log($"[Ramp] Resultado: {problems} problemas");
        EditorApplication.Exit(problems == 0 ? 0 : 1);
    }

    public static void CheckReachability()
    {
        string[] levels = { "Assets/Scenes/Nivel_Game.unity", "Assets/Scenes/Nivel_2.unity", "Assets/Scenes/Nivel_3.unity" };
        string[] important = { "Marker_Keys", "Marker_Exit", "Marker_Generator", "Marker_Keycard", "Marker_Door", "Marker_Weapon",
                               "Marker_Checkpoint", "Marker_Boss_Spawn", "Marker_Medkit", "Marker_Armor", "Marker_Ammo" };
        foreach (var path in levels)
        {
            if (!File.Exists(path)) continue;
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var player = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Player");
            if (!player) { Debug.LogError($"[Reach] {path}: sin Player"); continue; }
            if (!UnityEngine.AI.NavMesh.SamplePosition(player.transform.position, out var startHit, 3f, UnityEngine.AI.NavMesh.AllAreas))
            { Debug.LogError($"[Reach] {path}: el jugador no está sobre el NavMesh ({player.transform.position})"); continue; }
            var navPath = new UnityEngine.AI.NavMeshPath();
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                                    .Where(t => important.Any(t.name.StartsWith)).OrderBy(t => t.name))
            {
                string status;
                // Una puerta se usa desde enfrente: se prueba 3 m delante y detrás de la hoja.
                Vector3 probe = t.position;
                if (t.name.StartsWith("Marker_Door"))
                    foreach (var side in new[] { t.forward * 3f, -t.forward * 3f, t.right * 3f, -t.right * 3f })
                        if (UnityEngine.AI.NavMesh.SamplePosition(t.position + side, out var sh, 2.5f, UnityEngine.AI.NavMesh.AllAreas)
                            && UnityEngine.AI.NavMesh.CalculatePath(startHit.position, sh.position, UnityEngine.AI.NavMesh.AllAreas, navPath)
                            && navPath.status == UnityEngine.AI.NavMeshPathStatus.PathComplete) { probe = sh.position; break; }
                // La salida del Nivel 2 está sobre el puente: su marcador queda abajo, en el suelo.
                if (t.name == "Marker_Exit" && path.Contains("Nivel_2")) probe = new Vector3(-125.5f, 6f, 1f);
                if (!UnityEngine.AI.NavMesh.SamplePosition(probe, out var goal, 2.5f, UnityEngine.AI.NavMesh.AllAreas))
                    status = "SIN NAVMESH CERCA";
                else
                {
                    UnityEngine.AI.NavMesh.CalculatePath(startHit.position, goal.position, UnityEngine.AI.NavMesh.AllAreas, navPath);
                    float len = 0f;
                    for (int i = 1; i < navPath.corners.Length; i++) len += Vector3.Distance(navPath.corners[i - 1], navPath.corners[i]);
                    status = navPath.status == UnityEngine.AI.NavMeshPathStatus.PathComplete ? $"ok ({len:0} m)" : $"NO ALCANZABLE ({navPath.status})";
                }
                Debug.Log($"[Reach] {Path.GetFileNameWithoutExtension(path)} {t.name} {t.position} → {status}");
            }
        }
    }

    // ¿Cada spawner tiene camino al jugador o a la barricada? Un zombie sin camino se queda quieto y bloquea "sala cerrada".
    // Revisa los spawnPoints de Zombies_Manager y los Marker_Spawn_*; los marcadores sin usar solo avisan.
    // No ve los NavMeshObstacle (reja, barricada): esos solo recortan el NavMesh en juego.
    // Batch: -executeMethod NightShiftVerify.CheckSpawnerReachability  (código de salida 0 = todos llegan, 1 = alguno no)
    [MenuItem("NightShift/Check Spawner Reachability")]
    public static void CheckSpawnerReachability()
    {
        string[] levels = { "Assets/Scenes/Nivel_Game.unity", "Assets/Scenes/Nivel_2.unity", "Assets/Scenes/Nivel_3.unity" };
        int total = 0, failures = 0;
        foreach (var path in levels)
        {
            string level = Path.GetFileNameWithoutExtension(path);
            if (!File.Exists(path)) { Debug.LogError($"[Spawn] {path}: no existe"); failures++; continue; }
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var player = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Player");
            if (!player) { Debug.LogError($"[Spawn] {level}: sin Player"); failures++; continue; }
            var manager = Object.FindFirstObjectByType<Zombies_Manager>(FindObjectsInactive.Include);
            if (!manager) { Debug.LogError($"[Spawn] {level}: sin Zombies_Manager"); failures++; continue; }

            var used = (manager.spawnPoints ?? new Transform[0]).Where(t => t).Distinct().ToList();
            var markers = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                                .Where(t => t.name.StartsWith("Marker_Spawn") && !used.Contains(t)).ToList();
            if (used.Count == 0) { Debug.LogError($"[Spawn] {level}: Zombies_Manager no tiene spawnPoints"); failures++; }

            // Metas válidas: el jugador y, si hay, los puntos de la barricada (Nivel 1).
            var goals = new System.Collections.Generic.List<(string name, Vector3 pos)> { ("jugador", player.transform.position) };
            foreach (var t in manager.targets ?? new Transform[0])
                if (t) goals.Add(("barricada " + t.name, t.position));

            var navPath = new UnityEngine.AI.NavMeshPath();
            foreach (var t in used.Concat(markers).OrderBy(t => t.name))
            {
                bool isUsed = used.Contains(t);
                total++;
                string status = "SIN CAMINO";
                bool ok = false;
                // Mismo radio con el que Zombies_Manager pega a los zombies al NavMesh.
                if (!UnityEngine.AI.NavMesh.SamplePosition(t.position, out var start, 3f, UnityEngine.AI.NavMesh.AllAreas))
                    status = "SIN NAVMESH CERCA";
                else
                    foreach (var goal in goals)
                    {
                        if (!UnityEngine.AI.NavMesh.SamplePosition(goal.pos, out var end, 3f, UnityEngine.AI.NavMesh.AllAreas)) continue;
                        UnityEngine.AI.NavMesh.CalculatePath(start.position, end.position, UnityEngine.AI.NavMesh.AllAreas, navPath);
                        if (navPath.status != UnityEngine.AI.NavMeshPathStatus.PathComplete) continue;
                        float len = 0f;
                        for (int i = 1; i < navPath.corners.Length; i++) len += Vector3.Distance(navPath.corners[i - 1], navPath.corners[i]);
                        status = $"ok → {goal.name} ({len:0} m)";
                        ok = true;
                        break;
                    }

                string line = $"[Spawn] {level} {t.name} {t.position}{(isUsed ? "" : " (sin usar)")} → {status}";
                if (ok) Debug.Log(line);
                else if (isUsed) { Debug.LogError(line); failures++; }
                else Debug.LogWarning(line);
            }
        }
        if (total == 0) failures++;
        Debug.Log($"[Spawn] Resultado: {total} spawners revisados, {failures} problemas");
        if (Application.isBatchMode) EditorApplication.Exit(failures == 0 ? 0 : 1);
    }

    // Juega la campaña con NightShift_BotPlay dentro del editor. El bot cierra el editor al terminar.
    // Batch: -executeMethod NightShiftVerify.RunBot -nightshiftBot <carpeta>  (sin -quit)
    public static void RunBot()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Nivel_Title.unity", OpenSceneMode.Single);
        EditorApplication.EnterPlaymode();
    }

    // Mapa de alcance: vista aérea con cada punto del NavMesh en verde (se llega desde el inicio) o rojo (no se llega).
    // Batch: -executeMethod NightShiftVerify.ReachMap -scene <ruta> -rect cx,cz,tamaño -screenshotDir <carpeta>
    public static void ReachMap()
    {
        string scenePath = GetArg("-scene");
        var r = GetArg("-rect").Split(',').Select(v => float.Parse(v, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
        string dir = GetArg("-screenshotDir") ?? Path.GetTempPath();
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        var player = scene.GetRootGameObjects().First(g => g.name == "Player");
        UnityEngine.AI.NavMesh.SamplePosition(player.transform.position, out var start, 3f, UnityEngine.AI.NavMesh.AllAreas);

        const int N = 200;
        float cx = r[0], cz = r[1], size = r[2], step = size / N;
        var tex = new Texture2D(N, N, TextureFormat.RGB24, false);
        var navPath = new UnityEngine.AI.NavMeshPath();
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                var p = new Vector3(cx - size / 2 + (x + 0.5f) * step, 1f, cz - size / 2 + (y + 0.5f) * step);
                Color c = Color.black;
                if (UnityEngine.AI.NavMesh.SamplePosition(p, out var h, step * 0.7f, UnityEngine.AI.NavMesh.AllAreas))
                {
                    UnityEngine.AI.NavMesh.CalculatePath(start.position, h.position, UnityEngine.AI.NavMesh.AllAreas, navPath);
                    c = navPath.status == UnityEngine.AI.NavMeshPathStatus.PathComplete ? new Color(0.2f, 0.8f, 0.3f) : new Color(0.85f, 0.15f, 0.15f);
                }
                tex.SetPixel(x, y, c);
            }
        tex.Apply();
        File.WriteAllBytes(Path.Combine(dir, Path.GetFileNameWithoutExtension(scenePath) + "_reach.png"), tex.EncodeToPNG());
        Debug.Log("[Reach] mapa guardado");
    }

    // Captura de cada arma en mano, vista desde la cámara del jugador con el FOV del juego (16:9).
    // Batch: -executeMethod NightShiftVerify.ViewmodelShots -screenshotDir <carpeta>
    public static void ViewmodelShots()
    {
        string dir = GetArg("-screenshotDir") ?? Path.GetTempPath();
        EditorSceneManager.OpenScene("Assets/Scenes/Nivel_Game.unity", OpenSceneMode.Single);
        var cam = Camera.main;
        var pc = Object.FindFirstObjectByType<FPS_PlayerController>();
        cam.fieldOfView = Camera.HorizontalToVerticalFieldOfView(pc ? pc.fieldOfView : 90f, 16f / 9f);
        foreach (var r in cam.GetComponentsInChildren<Renderer>(true))
            if (r.name.Contains("Esfera") || (r.transform.parent && r.transform.parent.name.Contains("Esfera"))) r.enabled = false;
        foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None)) c.enabled = false;
        var weapons = cam.GetComponentsInChildren<Weapon>(true);
        foreach (var w in weapons)
        {
            foreach (var o in weapons) o.gameObject.SetActive(o == w);
            Capture(cam, Path.Combine(dir, "vm_" + w.name + ".png"));
        }
    }

    static void ConfigureStandalone()
    {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneOSX &&
            EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64)
        {
            var target = Application.platform == RuntimePlatform.WindowsEditor
                ? BuildTarget.StandaloneWindows64 : BuildTarget.StandaloneOSX;
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, target);
        }
        PlayerSettings.companyName = "NightShift Studio";
        PlayerSettings.productName = "NightShift";
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone, "com.UTEZ.NightShift");
        PlayerSettings.defaultIsNativeResolution = true;
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        AssetDatabase.SaveAssets();
        Debug.Log($"[NightShiftVerify] Target: {EditorUserBuildSettings.activeBuildTarget}");
    }

    static int CountMissingScripts()
    {
        int total = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!go) continue;
            int n = go.GetComponentsInChildren<Transform>(true)
                      .Sum(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject));
            if (n > 0) { Debug.LogWarning($"[NightShiftVerify] {n} scripts faltantes en {path}"); total += n; }
        }
        foreach (var s in EditorBuildSettings.scenes)
        {
            var scene = EditorSceneManager.OpenScene(s.path, OpenSceneMode.Single);
            int n = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true))
                         .Sum(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject));
            if (n > 0) Debug.LogWarning($"[NightShiftVerify] {n} scripts faltantes en {s.path}");
            total += n;

            // Textos de la UI de NightShift que quedaron con la fuente por defecto de TMP.
            var defaultFont = TMPro.TMP_Settings.defaultFontAsset;
            foreach (var tmp in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<TMPro.TMP_Text>(true)))
            {
                bool ours = tmp.GetComponentInParent<Pause_Menu>(true) || tmp.GetComponentInParent<Canvas>(true)?.name == "Canvas_Title"
                            || s.path.EndsWith("Nivel_Title.unity");
                if (ours && (tmp.font == null || tmp.font == defaultFont))
                    Debug.LogError($"[NightShiftVerify] '{tmp.name}' en {s.path} usa la fuente por defecto en lugar de Creepster/Irish Grover");
            }
        }
        return total;
    }

    static void Screenshot(string scenePath, string dir)
    {
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        var cam = Camera.main ? Camera.main : Object.FindFirstObjectByType<Camera>();
        if (!cam) { Debug.LogWarning($"[NightShiftVerify] {scenePath} no tiene cámara"); return; }

        // Los canvas en pantalla no se dibujan en un RenderTexture; se pasan a "Screen Space - Camera" solo para la captura.
        foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (!c.isRootCanvas || c.renderMode != RenderMode.ScreenSpaceOverlay) continue;
            c.renderMode = RenderMode.ScreenSpaceCamera;
            c.worldCamera = cam;
            c.planeDistance = cam.nearClipPlane + 0.05f;
        }
        // Las esferas de fundido arrancan en negro; se ocultan para ver la escena.
        foreach (var r in cam.GetComponentsInChildren<Renderer>(true))
            if (r.name.Contains("Esfera") || r.transform.parent && r.transform.parent.name.Contains("Esfera")) r.enabled = false;

        string baseName = Path.GetFileNameWithoutExtension(scenePath);
        Capture(cam, Path.Combine(dir, baseName + ".png"));

        // Letreros del menú: una foto extra mirando a cada uno.
        foreach (var signName in new[] { "Canvas_Controls", "Canvas_Instructions" })
        {
            var sign = GameObject.Find(signName);
            if (!sign) continue;
            cam.transform.LookAt(sign.transform.position);
            Capture(cam, Path.Combine(dir, baseName + "_" + signName + ".png"));
        }
        // No se guarda la escena: los cambios de arriba son solo para la foto.
    }

    static void Capture(Camera cam, string file)
    {
        Canvas.ForceUpdateCanvases();
        const int W = 1600, H = 900;
        var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
        var prev = cam.targetTexture;
        cam.targetTexture = rt;
        cam.Render();
        cam.Render(); // segunda pasada para UI recién reconstruida
        RenderTexture.active = rt;
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
        tex.Apply();
        cam.targetTexture = prev;
        RenderTexture.active = null;
        File.WriteAllBytes(file, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        rt.Release();
        Debug.Log($"[NightShiftVerify] Captura {file}");
    }

    static string GetArg(string name)
    {
        var args = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++) if (args[i] == name) return args[i + 1];
        return null;
    }
}

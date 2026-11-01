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

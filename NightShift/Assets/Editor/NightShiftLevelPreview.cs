using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Herramienta de apoyo para diseñar niveles: vista aérea ortográfica y de perspectiva de una escena,
// con los límites de sus renderers. Batch: -executeMethod NightShiftLevelPreview.Run -scene <ruta> -out <carpeta>
public static class NightShiftLevelPreview
{
    public static void Run()
    {
        var args = System.Environment.GetCommandLineArgs();
        string Arg(string n) { int i = System.Array.IndexOf(args, n); return i >= 0 && i + 1 < args.Length ? args[i + 1] : null; }
        Capture(Arg("-scene"), Arg("-out") ?? Path.GetTempPath(), Arg("-cut"), Arg("-rect"));
    }

    // rect = "cx,cz,tamaño" para hacer zoom a una zona (vista aérea).
    public static void Capture(string scenePath, string outDir, string cutHeight = null, string rect = null)
    {
        EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        var rends = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => r.enabled && !(r is ParticleSystemRenderer)).ToArray();
        var b = rends[0].bounds;
        foreach (var r in rends) b.Encapsulate(r.bounds);
        Debug.Log($"[Preview] {scenePath} bounds center {b.center} size {b.size} renderers {rends.Length}");

        var go = new GameObject("PreviewCam");
        var cam = go.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        cam.orthographic = true;
        float top = cutHeight != null ? float.Parse(cutHeight, System.Globalization.CultureInfo.InvariantCulture) : b.max.y + 5f;
        cam.transform.position = new Vector3(b.center.x, top, b.center.z);
        cam.transform.rotation = Quaternion.Euler(90, 0, 0);
        cam.orthographicSize = Mathf.Max(b.size.x, b.size.z) * 0.5f * 1.05f;
        if (rect != null)
        {
            var v = rect.Split(',');
            float F(string x) => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture);
            cam.transform.position = new Vector3(F(v[0]), top, F(v[1]));
            cam.orthographicSize = F(v[2]) * 0.5f;
        }
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = top - b.min.y + 10f;
        Save(cam, Path.Combine(outDir, Path.GetFileNameWithoutExtension(scenePath) + "_top.png"), 1600, 1600);
        Debug.Log($"[Preview] top: ortho {cam.orthographicSize} centro {cam.transform.position}");

        cam.orthographic = false;
        cam.fieldOfView = 60;
        cam.transform.position = b.center + new Vector3(-b.size.x * 0.6f, b.size.y * 0.8f + 10, -b.size.z * 0.6f);
        cam.transform.LookAt(b.center);
        cam.farClipPlane = 2000;
        Save(cam, Path.Combine(outDir, Path.GetFileNameWithoutExtension(scenePath) + "_persp.png"), 1600, 900);
        Object.DestroyImmediate(go);
    }

    // Vistas en perspectiva desde varios puntos: -views "x,y,z,tx,ty,tz;..." (batch: RunViews)
    public static void RunViews()
    {
        var args = System.Environment.GetCommandLineArgs();
        string Arg(string n) { int i = System.Array.IndexOf(args, n); return i >= 0 && i + 1 < args.Length ? args[i + 1] : null; }
        EditorSceneManager.OpenScene(Arg("-scene"), OpenSceneMode.Single);
        var go = new GameObject("PreviewCam");
        var cam = go.AddComponent<Camera>();
        cam.fieldOfView = 70; cam.farClipPlane = 1500;
        int k = 0;
        foreach (var view in Arg("-views").Split(';'))
        {
            var v = view.Split(',');
            float F(int i) => float.Parse(v[i], System.Globalization.CultureInfo.InvariantCulture);
            cam.transform.position = new Vector3(F(0), F(1), F(2));
            cam.transform.LookAt(new Vector3(F(3), F(4), F(5)));
            Save(cam, Path.Combine(Arg("-out"), $"view_{k++}.png"), 1280, 720);
        }
        Object.DestroyImmediate(go);
    }

    static void Save(Camera cam, string file, int w, int h)
    {
        var rt = new RenderTexture(w, h, 24);
        cam.targetTexture = rt; cam.Render();
        RenderTexture.active = rt;
        var t = new Texture2D(w, h, TextureFormat.RGB24, false);
        t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply();
        File.WriteAllBytes(file, t.EncodeToPNG());
        RenderTexture.active = null; cam.targetTexture = null; rt.Release();
        Object.DestroyImmediate(t);
    }
}

using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

// Medición de FPS. Solo se activa con:  -nightshiftPerf <carpeta>
// En cada nivel lanza todas las oleadas (tope de 20 zombies), recorre los puntos de interés y mide 25 s
// sin VSync. Reporta FPS promedio, 1 % más bajo y peor cuadro. Cuenta cuadros desde el juego: complementa
// al Profiler de Unity, que necesita un build de desarrollo. Los resultados valen para el equipo donde corre.
public class NightShift_PerfTest : MonoBehaviour
{
    string outDir;
    readonly System.Text.StringBuilder report = new System.Text.StringBuilder();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        var args = System.Environment.GetCommandLineArgs();
        int i = System.Array.IndexOf(args, "-nightshiftPerf");
        if (i < 0) return;
        var go = new GameObject("NightShift_PerfTest");
        DontDestroyOnLoad(go);
        go.AddComponent<NightShift_PerfTest>().outDir = i + 1 < args.Length ? args[i + 1] : Application.persistentDataPath;
    }

    void Start() { Directory.CreateDirectory(outDir); StartCoroutine(Run()); }

    void Log(string s) { Debug.Log("[PERF] " + s); report.AppendLine(s); }

    IEnumerator Run()
    {
        Log($"Equipo: {SystemInfo.deviceModel} · {SystemInfo.processorType} · {SystemInfo.graphicsDeviceName} · RAM {SystemInfo.systemMemorySize} MB · {SystemInfo.operatingSystem}");
        foreach (var scene in new[] { "Nivel_Game", "Nivel_2", "Nivel_3" })
        {
            SceneManager.LoadScene(scene);
            yield return new WaitForSecondsRealtime(4f);
            int quality = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-nightshiftQuality");
            if (quality >= 0 && int.TryParse(System.Environment.GetCommandLineArgs()[quality + 1], out int level)) QualitySettings.SetQualityLevel(level, true);
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            Log($"--- {scene} · {Screen.width}x{Screen.height} · calidad {QualitySettings.names[QualitySettings.GetQualityLevel()]}");
            yield return Measure();
        }
        File.WriteAllText(Path.Combine(outDir, "perf_report.txt"), report.ToString());
        Application.Quit(0);
    }

    IEnumerator Measure()
    {
        var hp = PlayerHealth.Instance;
        if (hp) hp.damageEnabled = false;

        var zombies = FindFirstObjectByType<Zombies_Manager>();
        if (zombies) for (int w = 0; w < zombies.TotalWaves; w++) zombies.StartWave(w);
        var boss = FindFirstObjectByType<BossController>();
        if (boss) boss.Activate();

        var points = new List<Vector3> { hp ? hp.transform.position : Vector3.zero };
        points.AddRange(FindObjectsByType<Interactable>(FindObjectsSortMode.None).Select(i => i.transform.position + Vector3.up * 0.2f).Take(4));
        if (boss) points.Add(boss.transform.position - boss.transform.forward * 10f);

        yield return new WaitForSecondsRealtime(8f); // deja que aparezcan

        var frames = new List<float>(4096);
        int maxAlive = 0, next = 0;
        float end = Time.realtimeSinceStartup + 25f, nextMove = 0f;
        while (Time.realtimeSinceStartup < end)
        {
            frames.Add(Time.unscaledDeltaTime);
            if (zombies) maxAlive = Mathf.Max(maxAlive, zombies.AliveCount);
            if (Time.realtimeSinceStartup >= nextMove && hp)
            {
                nextMove = Time.realtimeSinceStartup + 25f / points.Count;
                var cc = hp.GetComponent<CharacterController>();
                if (cc) cc.enabled = false;
                hp.transform.position = points[next++ % points.Count];
                if (cc) cc.enabled = true;
            }
            yield return null;
        }

        frames.Sort();
        int count = frames.Count;
        float avg = count / frames.Sum();
        float low1 = 1f / frames.Skip(Mathf.FloorToInt(count * 0.99f)).Average();
        Log($"Cuadros {count}, zombies activos (máx) {maxAlive}: promedio {avg:0} FPS, 1 % más bajo {low1:0} FPS, peor cuadro {frames[count - 1] * 1000f:0} ms");
    }
}

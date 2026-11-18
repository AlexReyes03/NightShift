using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

// Prueba automática de punta a punta. Solo se activa si el juego se abre con
//   -nightshiftSmoke <carpeta_de_salida>
// Recorre: Nivel_Title -> Nivel_Start (dispara a Ready x6 y a Start) -> Nivel_Game
// (dispara a zombies), guarda capturas y un reporte, y cierra el juego.
public class NightShift_SmokeTest : MonoBehaviour
{
    string outDir;
    int errors;
    int shotsOnZombies;
    System.Text.StringBuilder report = new System.Text.StringBuilder();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        var args = System.Environment.GetCommandLineArgs();
        int i = System.Array.IndexOf(args, "-nightshiftSmoke");
        if (i < 0) return;
        var go = new GameObject("NightShift_SmokeTest");
        DontDestroyOnLoad(go);
        var t = go.AddComponent<NightShift_SmokeTest>();
        t.outDir = i + 1 < args.Length ? args[i + 1] : Application.persistentDataPath;
    }

    void Awake()
    {
        Application.logMessageReceived += OnLog;
    }

    void Start()
    {
        Directory.CreateDirectory(outDir);
        StartCoroutine(Run());
    }

    void OnLog(string msg, string stack, LogType type)
    {
        if (type == LogType.Exception || type == LogType.Error)
        {
            errors++;
            Log($"!! {type}: {msg}\n{stack}");
        }
    }

    void Log(string s)
    {
        string line = $"[{Time.realtimeSinceStartup,7:0.0}s] {s}";
        Debug.Log("[SMOKE] " + line);
        report.AppendLine(line);
    }

    IEnumerator Shot(string name)
    {
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(Path.Combine(outDir, name + ".png"));
        Log("captura " + name);
        yield return null;
    }

    IEnumerator Run()
    {
        Log("escena inicial: " + SceneManager.GetActiveScene().name);
        yield return new WaitForSeconds(1.5f);
        yield return Shot("1_title");

        var title = FindFirstObjectByType<Menu_Title>();
        if (!title) { Log("FALLA: no hay Menu_Title"); yield return Finish(); yield break; }
        title.Play();
        yield return WaitScene("Nivel_Start");
        yield return new WaitForSeconds(2f);

        var player = FindFirstObjectByType<FPS_PlayerController>();
        var weapon = FindFirstObjectByType<FPS_Weapon>();
        Log($"Nivel_Start: player={(player ? "ok" : "FALTA")}, weapon={(weapon && weapon.revolver ? "ok" : "FALTA")}, cursor={Cursor.lockState}");
        LogViewmodel(weapon);
        yield return Shot("2_start");

        var ready = GameObject.FindGameObjectsWithTag("Ready").FirstOrDefault(g => g.activeInHierarchy);
        if (ready && player && weapon)
        {
            var target = ready.GetComponent<Collider>() ? ready.GetComponent<Collider>().bounds.center : ready.transform.position;
            for (int k = 0; k < 6; k++)
            {
                player.LookAt(target);
                yield return new WaitForSeconds(0.45f);
                weapon.revolver.PullTrigger();
            }
            Log("6 disparos a Ready");
        }
        else Log("FALLA: no se encontró el objetivo Ready activo");

        yield return new WaitForSeconds(1f);
        yield return Shot("3_start_unlocked");
        var start = GameObject.FindGameObjectsWithTag("Start").FirstOrDefault(g => g.activeInHierarchy);
        if (start && player && weapon)
        {
            var c = start.GetComponent<Collider>();
            var target = c ? c.bounds.center : start.transform.position;
            player.LookAt(target);
            yield return new WaitForSeconds(0.5f);
            weapon.revolver.PullTrigger();
            Log("disparo a Start");
        }
        else Log("FALLA: el objetivo Start no apareció");

        float t0 = Time.time;
        while (SceneManager.GetActiveScene().name != "Nivel_Game" && Time.time - t0 < 10f) yield return null;
        if (SceneManager.GetActiveScene().name != "Nivel_Game")
        {
            Log("FALLA: no se cargó Nivel_Game desde el menú; se carga directo para seguir probando");
            SceneManager.LoadScene("Nivel_Game");
            yield return WaitScene("Nivel_Game");
        }
        Log("Nivel_Game cargado");
        yield return new WaitForSeconds(4f);
        yield return Shot("4_game");

        player = FindFirstObjectByType<FPS_PlayerController>();
        weapon = FindFirstObjectByType<FPS_Weapon>();
        // Esperar a que los zombies se acerquen (arrancan a moverse a los 5 s) y dispararles.
        float until = Time.time + 25f;
        while (Time.time < until && player && weapon)
        {
            var z = FindObjectsByType<Zombie_Controller>(FindObjectsSortMode.None)
                .Where(x => x.isActiveAndEnabled && x.GetComponentInChildren<Collider>() && x.GetComponentInChildren<Collider>().enabled)
                .OrderBy(x => Vector3.Distance(x.transform.position, player.transform.position))
                .FirstOrDefault();
            if (z)
            {
                var col = z.GetComponentsInChildren<Collider>().Where(cc => cc.enabled).OrderByDescending(cc => cc.bounds.center.y).First();
                player.LookAt(col.bounds.center);
                yield return null;
                weapon.revolver.PullTrigger();
                shotsOnZombies++;
            }
            yield return new WaitForSeconds(0.4f);
        }
        Log($"disparos a zombies: {shotsOnZombies}, zombies abatidos: {Zombie_Controller.Kills}");
        LogViewmodel(weapon);
        yield return Shot("5_game_combat");

        // Pausa
        var pause = FindFirstObjectByType<Pause_Menu>();
        if (pause)
        {
            pause.SetPaused(true);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Shot("6_pause");
            Log($"pausa: timeScale={Time.timeScale}");
            pause.SetPaused(false);
        }
        else Log("FALLA: no hay Pause_Menu");

        yield return Finish();
    }

    void LogViewmodel(FPS_Weapon weapon)
    {
        if (!weapon || !weapon.revolver) return;
        var cam = Camera.main;
        var t = weapon.revolver.transform;
        Vector3 local = cam ? cam.transform.InverseTransformPoint(t.position) : Vector3.zero;
        var rends = t.GetComponentsInChildren<Renderer>(true);
        string r = string.Join(", ", rends.Take(4).Select(x => $"{x.name}(en={x.enabled},act={x.gameObject.activeInHierarchy},vis={x.isVisible},layer={x.gameObject.layer})"));
        Log($"viewmodel: activo={t.gameObject.activeInHierarchy}, posLocalCam={local}, escala={t.lossyScale}, padre={t.parent?.name}, " +
            $"cullingMask={(cam ? cam.cullingMask : 0)}, near={(cam ? cam.nearClipPlane : 0)}, renderers={rends.Length}: {r}");
    }

    IEnumerator WaitScene(string name)
    {
        float t0 = Time.realtimeSinceStartup;
        while (SceneManager.GetActiveScene().name != name && Time.realtimeSinceStartup - t0 < 15f) yield return null;
        Log($"escena {SceneManager.GetActiveScene().name}");
    }

    IEnumerator Finish()
    {
        yield return new WaitForSecondsRealtime(1f);
        Log($"FIN. errores/excepciones: {errors}");
        File.WriteAllText(Path.Combine(outDir, "smoke_report.txt"), report.ToString());
        Application.Quit(errors == 0 ? 0 : 2);
    }
}

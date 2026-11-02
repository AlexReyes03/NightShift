using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

// Prueba automática del juego completo. Solo se activa con:  -nightshiftFull <carpeta>
// Título → tutorial → Nivel 1 (incluye morir y reintentar desde checkpoint) → Nivel 2 → Nivel 3 (jefe)
// → pantalla de victoria final → menú. Usa las mismas APIs que el juego (Interact, TakeDamage,
// ContinueToNextLevel...) y "teletransporta" al jugador para no depender de apuntar a mano.
// Guarda capturas y full_report.txt; cierra con código 0 si no hubo errores ni excepciones.
public class NightShift_FullRunTest : MonoBehaviour
{
    string outDir;
    int errors, shot;
    readonly System.Text.StringBuilder report = new System.Text.StringBuilder();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        var args = System.Environment.GetCommandLineArgs();
        int i = System.Array.IndexOf(args, "-nightshiftFull");
        if (i < 0) return;
        var go = new GameObject("NightShift_FullRunTest");
        DontDestroyOnLoad(go);
        go.AddComponent<NightShift_FullRunTest>().outDir = i + 1 < args.Length ? args[i + 1] : Application.persistentDataPath;
    }

    void Awake() => Application.logMessageReceived += OnLog;
    void Start() { Directory.CreateDirectory(outDir); StartCoroutine(Run()); }

    void OnLog(string msg, string stack, LogType type)
    {
        if (type == LogType.Exception || type == LogType.Error) { errors++; Log($"!! {type}: {msg}\n{stack}"); }
    }

    void Log(string s)
    {
        string line = $"[{Time.realtimeSinceStartup,7:0.0}s] {s}";
        Debug.Log("[FULL] " + line);
        report.AppendLine(line);
    }

    IEnumerator Shot(string name)
    {
        yield return new WaitForEndOfFrame();
        string file = $"{++shot:00}_{name}.png";
        ScreenCapture.CaptureScreenshot(Path.Combine(outDir, file));
        Log("captura " + file);
        yield return new WaitForSecondsRealtime(0.2f);
    }

    // ------------------------------------------------------------------ guion

    IEnumerator Run()
    {
        yield return new WaitForSecondsRealtime(1.5f);
        yield return Shot("titulo");
        var title = FindFirstObjectByType<Menu_Title>();
        if (!title) { Log("FALLA: no hay Menu_Title"); yield return Finish(); yield break; }
        title.Play(); // partida nueva con la dificultad actual (sin diálogo)

        yield return WaitScene("Nivel_Start");
        yield return new WaitForSecondsRealtime(2f);
        yield return Shot("tutorial");
        // El tutorial ya lo cubre la prueba corta; aquí se pasa directo al Nivel 1.
        SceneManager.LoadScene("Nivel_Game");

        yield return PlayLevel("Nivel_Game", testDefeat: true);
        yield return PlayLevel("Nivel_2", testDefeat: false);
        yield return PlayLevel("Nivel_3", testDefeat: false);

        // Victoria del juego: debe estar la pantalla final; se vuelve al menú.
        yield return new WaitForSecondsRealtime(1f);
        yield return Shot("victoria_juego");
        var end = FindFirstObjectByType<EndGameController>();
        if (end) end.GoToMenu(); else Log("FALLA: no hay EndGameController al final");
        yield return WaitScene("Nivel_Title");
        yield return new WaitForSecondsRealtime(1.5f);
        yield return Shot("titulo_con_continuar");
        Log($"Continuar visible: {(title = FindFirstObjectByType<Menu_Title>()) && title.continueButton && title.continueButton.activeSelf}");
        yield return Finish();
    }

    IEnumerator PlayLevel(string scene, bool testDefeat)
    {
        yield return WaitScene(scene);
        yield return new WaitForSecondsRealtime(3f);
        var director = LevelDirector.Instance;
        if (!director) { Log($"FALLA: {scene} sin LevelDirector"); yield break; }
        Log($"{scene}: {director.levelTitle} — {director.levelSubtitle}, pasos {director.steps.Count}");
        yield return Shot(scene + "_inicio");

        if (testDefeat) yield return TestDefeatAndRetry();

        float timeout = Time.realtimeSinceStartup + 150f;
        int lastStep = -1;
        Time.timeScale = 4f; // acelera oleadas y temporizadores
        while (!director.Completed && Time.realtimeSinceStartup < timeout)
        {
            KeepPlayerAlive();
            if (director.CurrentStep != lastStep)
            {
                lastStep = director.CurrentStep;
                Time.timeScale = 1f;
                yield return new WaitForSecondsRealtime(0.6f);
                yield return Shot($"{scene}_paso{lastStep}_{director.steps[lastStep].kind}");
                Log($"{scene} paso {lastStep}: {director.steps[lastStep].kind} — \"{director.ObjectiveText}\"");
                Time.timeScale = 4f;
            }
            yield return DriveStep(director.steps[director.CurrentStep]);
            yield return null;
        }
        Time.timeScale = 1f;
        if (!director.Completed) { Log($"FALLA: {scene} no se completó (paso {director.CurrentStep}: \"{director.ObjectiveText}\")"); yield break; }

        yield return new WaitForSecondsRealtime(2.5f);
        yield return Shot(scene + "_completado");
        var stats = GameStats.Instance;
        if (stats) Log($"{scene} stats: tiempo {stats.Elapsed:0}s, bajas {stats.Kills}, precisión {stats.Accuracy:P0}");
        var end = FindFirstObjectByType<EndGameController>();
        if (end && !director.IsFinalLevel) end.ContinueToNextLevel();
    }

    // Muere a propósito, revisa la pantalla de derrota y reintenta desde el checkpoint.
    IEnumerator TestDefeatAndRetry()
    {
        var hp = PlayerHealth.Instance;
        if (!hp) { Log("FALLA: no hay PlayerHealth"); yield break; }
        hp.TakeDamage(30f, hp.transform.position + hp.transform.forward * 2f);
        yield return new WaitForSecondsRealtime(0.4f);
        yield return Shot("danio_recibido");
        hp.TakeDamage(500f, hp.transform.position + hp.transform.forward * 2f);
        yield return new WaitForSecondsRealtime(3f);
        yield return Shot("derrota");
        Log($"Derrota: IsDead={hp.IsDead}");
        var end = FindFirstObjectByType<EndGameController>();
        if (!end) { Log("FALLA: no hay EndGameController"); yield break; }
        end.RetryFromCheckpoint();
        yield return new WaitForSecondsRealtime(2f);
        Log($"Reintento: vida {PlayerHealth.Instance.Health}, IsDead={PlayerHealth.Instance.IsDead}, timeScale={Time.timeScale}");
        yield return Shot("reintento_checkpoint");
    }

    // Lo que haría un jugador para cumplir cada tipo de paso.
    IEnumerator DriveStep(ObjectiveStep step)
    {
        switch (step.kind)
        {
            case StepKind.SobrevivirOleadas:
            case StepKind.Resistir:
                KillSomeZombies();
                break;
            case StepKind.Recolectar:
                KillSomeZombies();
                var item = FindInteractable(step.eventId);
                if (item)
                {
                    Teleport(item.transform.position - item.transform.forward * 1.2f);
                    yield return new WaitForSeconds(0.3f);
                    item.Interact(FindFirstObjectByType<PlayerInteractor>());
                    Log($"Interact: {item.GetType().Name} ({step.eventId})");
                    yield return new WaitForSeconds(0.5f);
                }
                else
                {
                    // Objetos que se recogen al pasar encima (llaves de respaldo).
                    var pick = FindObjectsByType<ObjectivePickup>(FindObjectsSortMode.None).FirstOrDefault(p => p.isActiveAndEnabled);
                    if (pick) { Teleport(pick.transform.position); yield return new WaitForSeconds(0.5f); }
                }
                break;
            case StepKind.LlegarA:
                var exit = FindFirstObjectByType<ExitZone>();
                if (exit)
                {
                    Teleport(exit.transform.position);
                    yield return new WaitForSecondsRealtime(0.5f);
                    var hpT = PlayerHealth.Instance ? PlayerHealth.Instance.transform : null;
                    var ctrl = FindFirstObjectByType<FPS_PlayerController>();
                    Log($"Salida: exit {exit.transform.position} | PlayerHealth en {(hpT ? hpT.name + " " + hpT.position : "null")} | " +
                        $"controller en {(ctrl ? ctrl.name + " " + ctrl.transform.position : "null")} | dentro={PlayerZone.PlayerWithin(exit.GetComponent<Collider>())} " +
                        $"inside={exit.PlayerInside} bounds={exit.GetComponent<Collider>().bounds}");
                }
                else Log("FALLA: no hay ExitZone activa");
                break;
            case StepKind.DerrotarJefe:
                KillSomeZombies();
                break;
        }
        if (step.kind == StepKind.DerrotarJefe) yield return FightBoss();
    }

    bool bossShots;
    IEnumerator FightBoss()
    {
        var boss = FindFirstObjectByType<BossController>();
        if (!boss || boss.IsDead) yield break;
        if (!boss.IsActive)
        {
            Teleport(boss.transform.position - boss.transform.forward * 8f);
            yield return new WaitForSeconds(0.5f);
            boss.Activate();
            Time.timeScale = 1f;
            yield return new WaitForSecondsRealtime(2.5f);
            yield return Shot("jefe_fase1");
        }
        // Baja la vida por fases para ver cada una.
        boss.ApplyDamage(boss.MaxHealth * 0.45f, false);
        yield return new WaitForSecondsRealtime(1.5f);
        if (!bossShots) { bossShots = true; yield return Shot("jefe_fase2"); }
        boss.ApplyDamage(boss.MaxHealth * 0.4f, true);
        yield return new WaitForSecondsRealtime(1.5f);
        yield return Shot("jefe_fase3");
        boss.ApplyDamage(boss.MaxHealth, true);
        yield return new WaitForSecondsRealtime(2f);
        yield return Shot("jefe_cinematica");
        yield return new WaitForSecondsRealtime(4f);
    }

    // ------------------------------------------------------------------ utilidades

    void KillSomeZombies()
    {
        foreach (var z in FindObjectsByType<Zombie_Controller>(FindObjectsSortMode.None))
            if (z.isActiveAndEnabled && !z.IsDead) z.TakeDamage(9999f, z.transform.position, Vector3.up);
    }

    void KeepPlayerAlive()
    {
        var hp = PlayerHealth.Instance;
        if (hp && !hp.IsDead && hp.Health < 40f) hp.Restore(100f, hp.Armor);
    }

    Interactable FindInteractable(string eventId)
    {
        var all = FindObjectsByType<Interactable>(FindObjectsSortMode.None).Where(i => i.isActiveAndEnabled);
        string id = (eventId ?? "").ToLowerInvariant();
        if (id.Contains("generador")) return all.OfType<Generator>().FirstOrDefault(g => !g.IsOn);
        if (id.Contains("llaves")) return all.OfType<CarKeys>().FirstOrDefault();
        if (id.Contains("tarjeta")) return all.OfType<Keycard>().FirstOrDefault();
        if (id.Contains("puerta")) return all.OfType<Door>().FirstOrDefault(d => !d.IsOpen);
        return null;
    }

    void Teleport(Vector3 pos)
    {
        var hp = PlayerHealth.Instance;
        if (!hp) return;
        var cc = hp.GetComponent<CharacterController>();
        if (cc) cc.enabled = false;
        hp.transform.position = pos + Vector3.up * 0.2f;
        if (cc) cc.enabled = true;
    }

    IEnumerator WaitScene(string name)
    {
        float t0 = Time.realtimeSinceStartup;
        while (SceneManager.GetActiveScene().name != name && Time.realtimeSinceStartup - t0 < 30f) yield return null;
        Log($"escena {SceneManager.GetActiveScene().name}" + (SceneManager.GetActiveScene().name != name ? $" (se esperaba {name})" : ""));
    }

    IEnumerator Finish()
    {
        Time.timeScale = 1f;
        yield return new WaitForSecondsRealtime(1f);
        Log($"FIN. errores/excepciones: {errors}");
        File.WriteAllText(Path.Combine(outDir, "full_report.txt"), report.ToString());
        Application.Quit(errors == 0 ? 0 : 2);
    }
}

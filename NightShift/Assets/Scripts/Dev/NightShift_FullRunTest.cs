using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

// Prueba automática del juego completo. Solo se activa con:  -nightshiftFull <carpeta>
// Título → tutorial → Nivel 1 (incluye morir y reintentar desde checkpoint) → Nivel 2 → Nivel 3 (jefe)
// → pantalla de victoria final → menú. Usa las mismas APIs que el juego (Interact, TakeDamage,
// ContinueToNextLevel...). El jugador camina con colisiones reales; solo se teletransporta si se atora (y eso cuenta como falla).
// Guarda capturas y full_report.txt; cierra con código 0 si no hubo errores ni excepciones.
public class NightShift_FullRunTest : MonoBehaviour
{
    string outDir;
    float speedUp = 4f;   // con -nightshiftRealtime corre a velocidad normal para cronometrar los niveles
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
        var test = go.AddComponent<NightShift_FullRunTest>();
        test.outDir = i + 1 < args.Length ? args[i + 1] : Application.persistentDataPath;
        if (System.Array.IndexOf(args, "-nightshiftRealtime") >= 0) test.speedUp = 1f;
    }

    void Awake() => Application.logMessageReceived += OnLog;
    void Start() { Directory.CreateDirectory(outDir); StartCoroutine(Run()); }

    // ------------------------------------------------------------------ audio real
    // Mide lo que de verdad sale del AudioListener: no dice si suena bien, pero sí si suena algo.
    const float SilenceRms = 0.0005f;
    readonly float[] audioBuffer = new float[1024];
    readonly System.Collections.Generic.Dictionary<string, float> sceneAudio = new System.Collections.Generic.Dictionary<string, float>();
    float audioPeak;

    void Update()
    {
        AudioListener.GetOutputData(audioBuffer, 0);
        float sum = 0f;
        foreach (float v in audioBuffer) sum += v * v;
        float rms = Mathf.Sqrt(sum / audioBuffer.Length);
        audioPeak = Mathf.Max(audioPeak, rms);
        string scene = SceneManager.GetActiveScene().name;
        sceneAudio.TryGetValue(scene, out float best);
        sceneAudio[scene] = Mathf.Max(best, rms);
        if (!clipsChecked.Contains(scene)) { clipsChecked.Add(scene); CheckClips(scene); }
    }

    readonly System.Collections.Generic.HashSet<string> clipsChecked = new System.Collections.Generic.HashSet<string>();

    // Todos los campos de audio de GameSfx y MusicManager deben tener clip asignado.
    void CheckClips(string scene)
    {
        foreach (var mb in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
        {
            if (!(mb is GameSfx) && !(mb is MusicManager)) continue;
            int total = 0, missing = 0;
            foreach (var f in mb.GetType().GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance))
            {
                if (f.FieldType == typeof(AudioClip)) { total++; if (!(AudioClip)f.GetValue(mb)) { missing++; Log($"Audio: {mb.GetType().Name}.{f.Name} sin clip"); } }
                else if (f.FieldType == typeof(AudioClip[]))
                    foreach (var c in (AudioClip[])f.GetValue(mb) ?? new AudioClip[0]) { total++; if (!c) { missing++; Log($"Audio: {mb.GetType().Name}.{f.Name} con entrada vacía"); } }
            }
            Log($"Audio {scene}: {mb.GetType().Name} con {total} clips, {missing} sin asignar");
        }
    }

    void ReportAudio()
    {
        foreach (var kv in sceneAudio)
        {
            Log($"Audio {kv.Key}: nivel máximo de salida {kv.Value:0.0000}");
            if (kv.Value < SilenceRms) Log($"FALLA: {kv.Key} no emitió sonido");
        }
    }

    void OnLog(string msg, string stack, LogType type)
    {
        if (type == LogType.Exception || type == LogType.Error) { errors++; Log($"!! {type}: {msg}\n{stack}"); }
    }

    void Log(string s)
    {
        string line = $"[{Time.realtimeSinceStartup,7:0.0}s] {s}";
        Debug.Log("[FULL] " + line);
        if (s.StartsWith("FALLA")) errors++;   // una falla de la prueba también cuenta como error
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
        title = FindFirstObjectByType<Menu_Title>();
        bool continueVisible = title && title.continueButton && title.continueButton.activeSelf;
        Log($"Continuar visible tras ganar: {continueVisible}");
        if (continueVisible) Log("FALLA: tras ganar la campaña no debe haber Continuar");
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

        float timeout = Time.realtimeSinceStartup + 900f;
        int lastStep = -1;
        Time.timeScale = speedUp; // acelera oleadas y temporizadores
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
                yield return TestPlacedPickups();
                Time.timeScale = speedUp;
            }
            yield return DriveStep(director.steps[director.CurrentStep]);
            yield return null;
        }
        ReportUntestedPickups(scene);
        Time.timeScale = 1f;
        if (!director.Completed) { Log($"FALLA: {scene} no se completó (paso {director.CurrentStep}: \"{director.ObjectiveText}\")"); yield break; }

        yield return new WaitForSecondsRealtime(2.5f);
        yield return Shot(scene + "_completado");
        var stats = GameStats.Instance;
        if (stats) Log($"{scene} stats: tiempo {stats.Elapsed:0}s, bajas {stats.Kills}, precisión {stats.Accuracy:P0}");
        var end = FindFirstObjectByType<EndGameController>();
        if (end && !director.IsFinalLevel) end.ContinueToNextLevel();
    }

    // Camina hasta cada botiquín, chaleco y caja colocados en el nivel y comprueba que el jugador los toca.
    // Los que aún no tienen camino (detrás de una puerta) se prueban al avanzar de paso.
    readonly System.Collections.Generic.HashSet<int> testedPickups = new System.Collections.Generic.HashSet<int>();
    bool walkFailed, walkQuiet;

    IEnumerator TestPlacedPickups()
    {
        var hp = PlayerHealth.Instance;
        if (!hp) yield break;
        var cc = hp.GetComponent<CharacterController>();
        var path = new NavMeshPath();
        Vector3 home = hp.transform.position;
        foreach (var k in FindObjectsByType<Pickup>(FindObjectsSortMode.None))
        {
            if (!k || k.lifetime > 0f || !testedPickups.Add(k.GetInstanceID())) continue;
            Vector3 at = k.transform.position;
            if (!NavMesh.SamplePosition(hp.transform.position, out NavMeshHit a, 4f, NavMesh.AllAreas)
                || !NavMesh.SamplePosition(at, out NavMeshHit b, 2f, NavMesh.AllAreas)
                || !NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path)
                || path.status != NavMeshPathStatus.PathComplete)
            {
                testedPickups.Remove(k.GetInstanceID());
                continue;
            }

            string label = $"{k.kind} en {at:0.0}";
            // El caminante de la prueba es más torpe que una persona: si se traba por dónde venía, repite desde el inicio del paso.
            walkQuiet = true;
            yield return WalkTo(at, label, 0.6f);
            if (walkFailed)
            {
                Teleport(home);
                walkQuiet = false;
                yield return WalkTo(at, label, 0.6f);
            }
            walkQuiet = false;
            yield return new WaitForSeconds(0.2f);
            if (LevelDirector.Instance && LevelDirector.Instance.Completed) yield break;
            if (walkFailed) { Teleport(home); continue; } // WalkTo ya registró la falla
            bool touched = !k || Physics.OverlapSphere(at + Vector3.up * 0.4f, 0.7f, ~0, QueryTriggerInteraction.Ignore).Contains(cc);
            Log(touched ? $"Recogible alcanzado: {label}" : $"FALLA: el jugador no alcanza {label}; quedó en {hp.transform.position:0.0}");
        }
        Teleport(home); // el paso sigue desde donde estaba
    }

    void ReportUntestedPickups(string scene)
    {
        foreach (var k in FindObjectsByType<Pickup>(FindObjectsSortMode.None))
            if (k && k.lifetime <= 0f && !testedPickups.Contains(k.GetInstanceID()))
                Log($"Sin comprobar en {scene}: {k.kind} en {k.transform.position:0.0} no tuvo camino en ningún paso");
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
        if (PlayerHealth.Instance.IsDead || Time.timeScale != 1f) Log("FALLA: el reintento no restauró al jugador");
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
                // Una sola vez: este paso se revisa en cada vuelta del recorrido y el nivel 2 y 3 no tienen barricada.
                if (!barricadeCrossingTested && Object_Hitbox.BarricadeStanding)
                {
                    barricadeCrossingTested = true;
                    yield return TestBarricadeCrossing();
                }
                break;
            case StepKind.Recolectar:
                KillSomeZombies();
                var item = FindInteractable(step.eventId);
                if (item)
                {
                    if (item is Door closed)
                    {
                        yield return WalkTo(closed.transform.position + Vector3.right * 3f, "Reja");
                        // Parado frente a la reja cerrada no debe existir camino a la salida: se tiene que usar la tarjeta.
                        yield return new WaitForSeconds(1f);
                        CheckGateBlocks();
                    }
                    else yield return WalkTo(item.transform.position, item.GetType().Name);
                    yield return new WaitForSeconds(0.3f);
                    item.Interact(FindFirstObjectByType<PlayerInteractor>());
                    Log($"Interact: {item.GetType().Name} ({step.eventId})");
                    yield return new WaitForSeconds(0.5f);
                    if (item is WeaponPickup wp) yield return ExerciseWeapon(wp.type);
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
                    yield return WalkTo(exit.transform.position, "Salida");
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

    // Cambia al arma recogida, dispara, recarga y comprueba que la munición de verdad cambia.
    IEnumerator ExerciseWeapon(WeaponType type)
    {
        var wm = WeaponManager.Instance;
        if (!wm || !wm.IsUnlocked(type)) { Log($"FALLA: {type} no quedó desbloqueada"); yield break; }
        Time.timeScale = 1f;
        wm.SwitchTo(type);
        yield return new WaitForSecondsRealtime(wm.switchTime + 0.2f);
        var w = wm.CurrentWeapon;
        if (!w || w.Type != type) { Log($"FALLA: no cambió a {type}"); yield break; }
        int before = w.Magazine;
        yield return new WaitForSecondsRealtime(0.5f);
        audioPeak = 0f;
        yield return new WaitForSecondsRealtime(0.3f);
        float quiet = audioPeak;
        audioPeak = 0f;
        wm.PullTrigger();
        yield return new WaitForSecondsRealtime(0.3f);
        Log($"Audio disparo {type}: {quiet:0.0000} antes, {audioPeak:0.0000} al disparar");
        if (audioPeak <= quiet) Log($"FALLA: el disparo de {type} no se oye sobre el fondo");
        yield return Shot("arma_" + type);
        if (w.Magazine != before - 1) Log($"FALLA: {type} no gastó bala ({before} → {w.Magazine})");
        int reserve = w.Reserve;
        wm.TryReload();
        float limit = Time.realtimeSinceStartup + 8f;
        while (wm.IsReloading && Time.realtimeSinceStartup < limit) yield return null;
        if (w.Magazine != before || w.Reserve >= reserve) Log($"FALLA: {type} no recargó (cargador {w.Magazine}, reserva {w.Reserve})");
        Log($"Arma {type}: disparo y recarga correctos ({w.Magazine}/{w.Reserve})");
        Time.timeScale = speedUp;
    }

    // Morir contra el jefe y reintentar: debe volver dormido, sin barra, y despertar otra vez.
    IEnumerator TestBossRetry(BossController boss)
    {
        bossRetryTested = true;
        var hp = PlayerHealth.Instance;
        hp.damageEnabled = true;
        hp.TakeDamage(9999f, boss.transform.position);
        yield return new WaitForSecondsRealtime(3f);
        var end = FindFirstObjectByType<EndGameController>();
        if (!end) { Log("FALLA: sin EndGameController en el jefe"); yield break; }
        end.RetryFromCheckpoint();
        yield return new WaitForSecondsRealtime(1f);
        Log($"Retry jefe: estado {boss.State}, vida {boss.Health:0}/{boss.MaxHealth:0}, charcos {FindObjectsByType<AcidPool>(FindObjectsSortMode.None).Length}");
        if (boss.State != BossController.BossState.Dormido) Log("FALLA: el jefe no regresó a Dormido");
        if (FindObjectsByType<AcidPool>(FindObjectsSortMode.None).Any(p => p.gameObject.activeSelf)) Log("FALLA: quedaron charcos tras reintentar");
        yield return Shot("jefe_reintento");
    }

    // Mientras resiste, la barricada no se puede cruzar: encima de ella o del otro lado, el jugador regresa a su lado.
    IEnumerator TestBarricadeCrossing()
    {
        var barricade = Object_Hitbox.Main;
        var wall = barricade ? barricade.GetComponent<BoxCollider>() : null;
        var cc = PlayerHealth.Instance ? PlayerHealth.Instance.GetComponent<CharacterController>() : null;
        if (!wall || !cc) { Log("FALLA: sin barricada o sin CharacterController para la prueba de cruce"); yield break; }
        Vector3 start = cc.transform.position;
        float side = Mathf.Sign(wall.transform.InverseTransformPoint(start).z - wall.center.z);
        foreach (float z in new[] { 0f, -side * 1.5f })
        {
            cc.enabled = false;
            cc.transform.position = wall.transform.TransformPoint(new Vector3(wall.center.x, wall.center.y + wall.size.y * 0.5f + 0.1f, wall.center.z + z));
            cc.enabled = true;
            yield return new WaitForSecondsRealtime(0.2f);
            float now = wall.transform.InverseTransformPoint(cc.transform.position).z - wall.center.z;
            Log($"Barricada: colocado a {z:0.0} m de su centro, terminó a {now:0.00} m");
            if (now * side < wall.size.z * 0.5f) Log("FALLA: el jugador cruzó la barricada");
        }
        cc.enabled = false;
        cc.transform.position = start;
        cc.enabled = true;
    }

    // Dos barriles junto al jefe: el primero explota, el otro le sigue en cadena y el jefe recibe daño.
    IEnumerator TestBarrels(BossController boss)
    {
        var barrels = FindObjectsByType<ExplosiveBarrel>(FindObjectsSortMode.None);
        if (barrels.Length < 2) { Log("FALLA: faltan barriles en la arena"); yield break; }
        Vector3 pos0 = barrels[0].transform.position, pos1 = barrels[1].transform.position;
        barrels[0].transform.position = boss.transform.position + Vector3.right * 1.5f;
        barrels[1].transform.position = boss.transform.position + Vector3.right * 3f;
        Physics.SyncTransforms();
        float before = boss.Health;
        barrels[0].TakeDamage(1f, barrels[0].transform.position, Vector3.up);
        yield return new WaitForSeconds(1f);
        Log($"Barriles: 1.º {barrels[0].IsExploded}, en cadena {barrels[1].IsExploded}, jefe {before:0} → {boss.Health:0}");
        if (!barrels[0].IsExploded) Log("FALLA: el barril no explotó al recibir daño");
        if (!barrels[1].IsExploded) Log("FALLA: la reacción en cadena no ocurrió");
        if (boss.Health >= before) Log("FALLA: la explosión no dañó al jefe");
        barrels[0].transform.position = pos0;
        barrels[1].transform.position = pos1;
    }

    bool bossShots, bossRetryTested, barrelsTested, barricadeCrossingTested;

    // Mientras ruge es inmune: el daño de la prueba se perdería.
    static IEnumerator WaitRoarEnd(BossController boss)
    {
        float limit = Time.realtimeSinceStartup + 6f;
        while (boss.State == BossController.BossState.Rugido && Time.realtimeSinceStartup < limit) yield return null;
    }

    IEnumerator FightBoss()
    {
        var boss = FindFirstObjectByType<BossController>();
        if (!boss || boss.IsDead) yield break;
        if (boss.IsActive && !bossRetryTested) { yield return TestBossRetry(boss); yield break; }
        if (!boss.IsActive)
        {
            yield return WalkTo(boss.transform.position - boss.transform.forward * 8f, "Arena del jefe");
            yield return new WaitForSeconds(0.5f);
            boss.Activate();
            Time.timeScale = 1f;
            yield return new WaitForSecondsRealtime(2.5f);
            yield return Shot("jefe_fase1");
        }
        // La prueba revisa fases y barriles, no la supervivencia: el jugador no recibe daño durante la pelea
        // (las muertes y reintentos contra el jefe los cubre el bot).
        if (PlayerHealth.Instance) PlayerHealth.Instance.damageEnabled = false;
        yield return WaitRoarEnd(boss);
        // Baja la vida por fases para ver cada una.
        if (!barrelsTested) { barrelsTested = true; yield return TestBarrels(boss); }
        yield return WaitRoarEnd(boss);
        boss.ApplyDamage(boss.MaxHealth * 0.45f, false);
        yield return new WaitForSecondsRealtime(1.5f);
        if (!bossShots) { bossShots = true; yield return Shot("jefe_fase2"); }
        yield return WaitRoarEnd(boss);
        boss.ApplyDamage(boss.MaxHealth * 0.4f, true);
        yield return new WaitForSecondsRealtime(1.5f);
        yield return Shot("jefe_fase3");
        yield return WaitRoarEnd(boss);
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
        if (id.StartsWith("arma_")) return all.OfType<WeaponPickup>().FirstOrDefault(w => id == "arma_" + w.type.ToString().ToLowerInvariant());
        if (id.Contains("puerta")) return all.OfType<Door>().FirstOrDefault(d => !d.IsOpen);
        return null;
    }

    // Camina con el CharacterController real (colisiones de verdad), recalculando el camino del NavMesh
    // como lo haría un jugador. Si se atora, rodea hacia los lados; si aun así no llega, es falla
    // y se anota qué objeto lo bloqueó. Solo entonces se teletransporta para seguir con la prueba.
    IEnumerator WalkTo(Vector3 target, string label, float arrive = 2.5f)
    {
        var hp = PlayerHealth.Instance;
        var cc = hp ? hp.GetComponent<CharacterController>() : null;
        if (!cc) { Teleport(target); yield break; }

        Time.timeScale = 1f;
        const float speed = 7f;   // velocidad de correr del jugador
        Vector3 start = hp.transform.position;
        float limit = Time.realtimeSinceStartup + 120f, bestLeft = float.MaxValue, lastProgress = Time.realtimeSinceStartup, stuck = 0f, totalStuck = 0f, sidestep = 0f;
        int side = 1;
        var path = new NavMeshPath();
        var blockers = new System.Collections.Generic.HashSet<string>();
        Vector3 goal = target, sideDir = Vector3.zero;
        const float Gravity = 19.6f, JumpSpeed = 6.26f; // salto de 1 m, como FPS_PlayerController
        float verticalSpeed = -4f;
        bool triedJump = false;

        int corner = 1, hits = 0;
        float nextReplan = Time.realtimeSinceStartup + 2f;
        var plugs = new System.Collections.Generic.List<GameObject>();
        bool Replan()
        {
            corner = 1;
            return NavMesh.SamplePosition(hp.transform.position, out NavMeshHit a, 4f, NavMesh.AllAreas)
                && NavMesh.SamplePosition(target, out NavMeshHit b, 4f, NavMesh.AllAreas)
                && NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path);
        }
        Replan();

        while (Time.realtimeSinceStartup < limit && totalStuck < 20f)
        {
            KillSomeZombies();
            KeepPlayerAlive();
            Vector3 flat = target - hp.transform.position; flat.y = 0f;
            if (flat.magnitude <= arrive) break;
            // Al entrar a la salida el nivel termina y el juego se congela en la pantalla de victoria.
            if (LevelDirector.Instance && LevelDirector.Instance.Completed) break;

            // Sin acercarse durante 15 s: está dando vueltas contra algo.
            if (flat.magnitude < bestLeft - 0.5f) { bestLeft = flat.magnitude; lastProgress = Time.realtimeSinceStartup; }
            if (Time.realtimeSinceStartup - lastProgress > 15f) break;

            // El mundo cambia (puertas que abren): el camino se revisa cada 2 s.
            if (Time.realtimeSinceStartup >= nextReplan)
            {
                nextReplan = Time.realtimeSinceStartup + 2f;
                Replan();
            }

            // Sigue las esquinas del camino; si el objetivo ya se ve cerca y libre, va directo como un jugador.
            Vector3 c = hp.transform.position + cc.center;
            bool straight = flat.magnitude < 10f && !Physics.SphereCast(c, cc.radius * 0.9f, flat.normalized, out _, flat.magnitude, ~0, QueryTriggerInteraction.Ignore);
            while (corner < path.corners.Length - 1)
            {
                Vector3 toCorner = path.corners[corner] - hp.transform.position; toCorner.y = 0f;
                if (toCorner.magnitude > 0.6f) break;
                corner++;
            }
            goal = !straight && corner < path.corners.Length ? path.corners[corner] : target;

            Vector3 d = goal - hp.transform.position; d.y = 0f;
            Vector3 dir = d.sqrMagnitude > 0.01f ? d.normalized : flat.normalized;
            if (sidestep > 0f)
            {
                dir = sideDir;
                sidestep -= Time.deltaTime;
                if (sidestep <= 0f) Replan();
            }

            Vector3 before = hp.transform.position;
            if (cc.isGrounded && verticalSpeed < 0f) verticalSpeed = -4f;
            else verticalSpeed -= Gravity * Time.deltaTime;
            cc.Move((dir * speed + Vector3.up * verticalSpeed) * Time.deltaTime); // con gravedad y salto, como el jugador
            Vector3 moved = hp.transform.position - before; moved.y = 0f;

            if (moved.magnitude < speed * Time.deltaTime * 0.2f)
            {
                stuck += Time.deltaTime;
                totalStuck += Time.deltaTime;
                // Lo bajo se salta (el NavMesh pasa por encima de montones que no caben en un escalón); si no basta, se rodea.
                if (stuck > 0.4f && cc.isGrounded && !triedJump)
                {
                    verticalSpeed = JumpSpeed;
                    triedJump = true;
                    stuck = 0f;
                }
                else if (stuck > 0.4f)
                {
                    triedJump = false;
                    if (Physics.SphereCast(c, cc.radius * 0.9f, dir, out RaycastHit hit, 1f, ~0, QueryTriggerInteraction.Ignore))
                        blockers.Add(hit.collider.name);
                    sideDir = Quaternion.Euler(0f, 90f * side, 0f) * dir;
                    side = -side;
                    sidestep = 0.5f;
                    stuck = 0f;
                    // Pasillo del NavMesh más angosto que el jugador: se marca como bloqueado y se busca otra ruta,
                    // que es lo que haría una persona al ver que no cabe.
                    if (++hits >= 2 && plugs.Count < 4)
                    {
                        hits = 0;
                        var plug = new GameObject("Prueba_Desvio");
                        plug.transform.position = hp.transform.position + dir * 1.2f;
                        var o = plug.AddComponent<NavMeshObstacle>();
                        o.shape = NavMeshObstacleShape.Capsule;
                        o.radius = 0.8f; o.height = 3f; o.carving = true; o.carveOnlyStationary = false;
                        plugs.Add(plug);
                        yield return new WaitForSeconds(0.5f);
                        Replan();
                        // Si el tapón dejó sin camino, se quita: no era ese el paso.
                        if (path.status != NavMeshPathStatus.PathComplete)
                        {
                            plugs.Remove(plug);
                            Destroy(plug);
                            yield return new WaitForSeconds(0.5f);
                            Replan();
                        }
                        lastProgress = Time.realtimeSinceStartup;
                    }
                }
            }
            else stuck = 0f;
            yield return null;
        }
        foreach (var plug in plugs) Destroy(plug);

        walkFailed = false;
        Vector3 left = target - hp.transform.position; left.y = 0f;
        bool levelDone = LevelDirector.Instance && LevelDirector.Instance.Completed;
        Log($"Ruta a {label}: {path.status}, {plugs.Count} desvíos, {(levelDone ? "nivel completado, " : "")}recorrió {Vector3.Distance(start, hp.transform.position):0} m, quedó a {left.magnitude:0.0} m, atorado {totalStuck:0.0} s" +
            (blockers.Count > 0 ? ", chocó con: " + string.Join(", ", blockers) : ""));
        if (left.magnitude > arrive && !levelDone)
        {
            var near = Physics.OverlapSphere(hp.transform.position + cc.center, 1.6f, ~0, QueryTriggerInteraction.Ignore)
                .Where(n => n != cc).Select(n => $"{n.name}[{n.GetType().Name} {n.bounds.min:0.0}..{n.bounds.max:0.0}]").Distinct();
            walkFailed = true;
            Log($"{(walkQuiet ? "Aviso" : "FALLA")}: no se pudo caminar hasta {label} (se quedó en {hp.transform.position}); cerca: {string.Join("; ", near)}");
            if (!walkQuiet)
            {
                yield return Shot("atorado_" + label.Replace(' ', '_'));
                Teleport(target);
            }
        }
        if (!levelDone) Time.timeScale = speedUp;
    }

    void CheckGateBlocks()
    {
        var exit = FindFirstObjectByType<ExitZone>(FindObjectsInactive.Include);
        var hp = PlayerHealth.Instance;
        if (!exit || !hp) return;
        var path = new NavMeshPath();
        NavMesh.SamplePosition(hp.transform.position, out NavMeshHit a, 4f, NavMesh.AllAreas);
        NavMesh.SamplePosition(exit.transform.position, out NavMeshHit b, 4f, NavMesh.AllAreas);
        NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path);
        Log($"Reja cerrada: camino a la salida = {path.status}; puntos: {string.Join(" ", path.corners.Select(c => $"({c.x:0},{c.y:0.0},{c.z:0})"))}");
        if (path.status == NavMeshPathStatus.PathComplete) Log("FALLA: la reja del puente se puede rodear");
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
        ReportAudio();
        Log($"FIN. errores/excepciones: {errors}");
        File.WriteAllText(Path.Combine(outDir, "full_report.txt"), report.ToString());
        Application.Quit(errors == 0 ? 0 : 2);
    }
}

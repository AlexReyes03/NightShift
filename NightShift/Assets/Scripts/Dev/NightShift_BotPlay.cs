using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Bot que JUEGA la campaña con entrada simulada. Solo se activa con:  -nightshiftBot <carpeta>
// Opcionales: -nightshiftBotDifficulty Facil|Normal|Dificil  -nightshiftBotSeed n  -nightshiftBotSpeed n
//             -nightshiftBotMaxRetries n (8)  -nightshiftBotMaxMinutes n (60)  -nightshiftBotAimError grados (1)
//             -nightshiftBotAimSpeed gradosPorSegundo (260)  -nightshiftBotAccuracy 0-1 (0.6; 0 = sin ajuste)
//             -nightshiftBotNoForcedDeaths (no se deja matar para probar la derrota)
//
// A diferencia de NightShift_FullRunTest, aquí no hay atajos: nada de TakeDamage, ApplyDamage, Interact, curar,
// teletransportar ni matar por código. Todo pasa por un Keyboard y un Mouse virtuales (InputSystem.QueueStateEvent)
// y por los botones reales de las pantallas (Button.onClick.Invoke). Lo que se mide está en bot_report.txt.
// Un bot NO sustituye a personas: no juzga comodidad, orientación, dificultad sentida ni diversión.
// La escena solo se lee; lo único que el bot agrega al mundo son obstáculos de NavMesh temporales al rodear un atasco.
[DefaultExecutionOrder(-1000)]   // MakeCurrent antes de que los scripts del juego lean Keyboard.current / Mouse.current
public class NightShift_BotPlay : MonoBehaviour
{
    // ------------------------------------------------------------------ Configuración

    string outDir;
    DifficultyMode difficulty = DifficultyMode.Normal;
    int seed = 12345;
    float speed = 1f;
    int maxRetries = 8;
    float maxMinutes = 60f;
    float aimErrorDeg = 1f;       // sigma del error angular. 1° ≈ 60 % contra un torso de 30 cm a 12 m
    float aimSpeedDeg = 260f;     // velocidad máxima de la mirada, como una muñeca humana
    float targetAccuracy = 0.6f;  // GDD §18
    bool forcedDeaths = true;

    const float LevelLimitSeconds = 30f * 60f;  // tiempo de juego por nivel
    const float StuckSeconds = 15f;
    const float FrozenZombieSeconds = 20f;
    const float BossNoDamageSeconds = 180f;
    const float AimGain = 14f;

    // ------------------------------------------------------------------ Estadísticas por nivel

    class LevelStats
    {
        public string name;
        public float realStart, gameStart, duration, realDuration;
        public bool completed;
        public string endNote = "";
        public int deaths, forcedDeaths, retries;
        public readonly int[] shots = new int[3], weaponHits = new int[3], startAmmo = new int[3], gained = new int[3], refunded = new int[3];
        public readonly int[] endMag = new int[3], endReserve = new int[3], maxAmmo = new int[3];
        public readonly bool[] unlocked = new bool[3];
        public int hits, headHits, kills, headKills;
        public readonly int[] killsByType = new int[4];
        public readonly int[] killsByWeapon = new int[3];
        public float barricadeMin = float.MaxValue;
        public int meleeSwings, meleeHits, jumps, reloads, switches, ePresses, stuck, gensNoRifle, frozen, fallas, errors, dryFires;
        public readonly Dictionary<string, int> pickups = new Dictionary<string, int>();
        public readonly Dictionary<string, int> interacted = new Dictionary<string, int>();
        public float zoomSeconds, noAmmoSeconds;
        public long fpsFrames;
        public float fpsTime, fpsMin = float.MaxValue;
        public string gameStatsLine = "";
        public bool hadBoss;
        public int charges, stuns, pillarHits, summons, pools, phaseChanges, maxPhase = 1;
        public float bossFirstActive = -1f, bossSeconds;
        public readonly List<string> notes = new List<string>();
    }

    readonly List<LevelStats> levels = new List<LevelStats>();
    LevelStats cur;
    readonly List<string> fallaLines = new List<string>();
    readonly Dictionary<string, int> errorLines = new Dictionary<string, int>();
    int fallas, errors, shotCounter, logLines;
    readonly StringBuilder eventLog = new StringBuilder();
    float runStart, nextFlush, heartbeat;
    bool abort, finishing, campaignWon, finished;
    string abortReason = "";

    // ------------------------------------------------------------------ Entrada simulada

    Keyboard vKeyboard;
    Mouse vMouse;
    readonly HashSet<Key> held = new HashSet<Key>();   // se debe volver a pedir cada cuadro; lo no pedido se suelta
    readonly HashSet<Key> taps = new HashSet<Key>();   // presionada un solo cuadro
    Vector2 pendingDelta;
    bool leftHold, rightHold, leftTap, leftDownLast;  // leftDownLast: un clic nuevo necesita soltar antes
    readonly List<InputDevice> disabledDevices = new List<InputDevice>();
    InputSettings.BackgroundBehavior oldBackground;
#if UNITY_EDITOR
    InputSettings.EditorInputBehaviorInPlayMode oldEditorBehavior;
#endif

    // ------------------------------------------------------------------ Estado del cerebro

    System.Random rng;
    PlayerHealth hp;
    WeaponManager wm;
    FPS_PlayerController pc;
    CharacterController cc;
    MeleeAttack melee;
    Camera cam;
    Transform player;
    float dt;

    readonly List<Zombie_Controller> alive = new List<Zombie_Controller>();
    readonly List<Pickup> pickups = new List<Pickup>();
    readonly List<AcidPool> acid = new List<AcidPool>();
    readonly List<BossPillar> pillars = new List<BossPillar>();
    BossController boss;
    float nextScan, nextTargetPick;

    class ZTrack { public Vector3 pos; public float since; public bool flagged; }
    readonly Dictionary<int, ZTrack> zTracks = new Dictionary<int, ZTrack>();
    readonly HashSet<int> seenPools = new HashSet<int>();

    // Objetivo vigente
    int lastStep = -1;
    StepKind stepKind;
    Interactable objectiveItem;
    Vector3? objectiveGoal;
    bool wantHunt;
    string objectiveLabel = "";
    float idleSince;
    bool idleFlagged;

    // Blanco
    Zombie_Controller tz;
    BossController tb;
    Collider tHead, tBody;
    bool targetLOS, wantHead;
    bool holdFire;   // se está acercando para comprobar el golpe: no lo mata a tiros antes de llegar
    float tDist, reactionUntil, nextErrorResample, burstUntil, burstPause;
    Vector2 aimOffset;
    float errScale = 1f;
    int windowShots, windowHits;

    // Andar
    readonly NavMeshPath path = new NavMeshPath();
    string walkLabel = "";
    Vector3 walkGoal, walkAnchor, prevPos, sideDir;
    float walkClock, lastProgressClock, bestLeft, pathLeft, nextReplan, microStuck, sidestep;
    int corner = 1, side = 1, microCount;
    bool hasPath;
    readonly HashSet<string> partialLogged = new HashSet<string>();
    readonly HashSet<string> blockers = new HashSet<string>();
    readonly List<GameObject> plugs = new List<GameObject>();
    Vector3? lookPoint;

    // Interactuar
    Interactable interactItem;
    float interactTimer, nextNavGoal, nextEPress, nextJitter;
    Vector3 navGoal;
    bool itemFlagged, interactLook, interactHasGoal;
    Vector3 interactPoint;
    string lastPrompt;

    // Recoger
    Pickup pickupGoal;
    float pickupStart;
    readonly HashSet<int> pickupBlacklist = new HashSet<int>();

    // Combate y acciones
    WeaponType keySwitchTo;
    bool keySwitchPending;
    float nextSwitch, nextReload, strafeUntil, nextJumpTry, jumpCheckUntil, jumpY;
    int strafeSide = 1;
    bool jumpPending;
    bool passive, bossDeathTested, naturalDeathSeen, forcedDeathDone, restartDone, pendingDeathForced;
    float passiveSince;
    bool suppressAmmo, ammoBaseline;
    readonly int[] lastAmmo = new int[3];

    // Jefe
    BossController.BossState lastBossState;
    int lastBossPhase = 1;
    float lastBossHealth, lastBossDamage;
    bool bossWasActive, bossNoDamageFlagged, bossArenaFlagged;
    float bossNearSince = -1f;

    // Reflexión: otro cambio agrega estas propiedades a LevelDirector; si aún no están, se usa la búsqueda propia.
    static MemberInfo hasTargetMember, targetPosMember;
    static bool directorMembersResolved;

    // ------------------------------------------------------------------ Activación

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        var args = System.Environment.GetCommandLineArgs();
        int i = System.Array.IndexOf(args, "-nightshiftBot");
        if (i < 0) return;
        var go = new GameObject("NightShift_BotPlay");
        DontDestroyOnLoad(go);
        var bot = go.AddComponent<NightShift_BotPlay>();
        bot.outDir = i + 1 < args.Length && !args[i + 1].StartsWith("-") ? args[i + 1] : Application.persistentDataPath;
        bot.ReadArgs(args);
    }

    void ReadArgs(string[] args)
    {
        string d = Arg(args, "-nightshiftBotDifficulty");
        if (d != null && !System.Enum.TryParse(d, true, out difficulty)) { difficulty = DifficultyMode.Normal; Debug.LogWarning("[BOT] dificultad no reconocida: " + d); }
        seed = (int)ArgF(args, "-nightshiftBotSeed", seed);
        speed = Mathf.Max(0.1f, ArgF(args, "-nightshiftBotSpeed", speed));
        maxRetries = (int)ArgF(args, "-nightshiftBotMaxRetries", maxRetries);
        maxMinutes = ArgF(args, "-nightshiftBotMaxMinutes", maxMinutes);
        aimErrorDeg = ArgF(args, "-nightshiftBotAimError", aimErrorDeg);
        aimSpeedDeg = ArgF(args, "-nightshiftBotAimSpeed", aimSpeedDeg);
        targetAccuracy = ArgF(args, "-nightshiftBotAccuracy", targetAccuracy);
        if (System.Array.IndexOf(args, "-nightshiftBotNoForcedDeaths") >= 0) forcedDeaths = false;
    }

    static string Arg(string[] args, string name)
    {
        int i = System.Array.IndexOf(args, name);
        return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
    }

    static float ArgF(string[] args, string name, float fallback)
    {
        string s = Arg(args, name);
        return s != null && float.TryParse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float v) ? v : fallback;
    }

    void Awake()
    {
        Application.logMessageReceived += OnLog;
        Application.quitting += WriteReport;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void Start()
    {
        Directory.CreateDirectory(outDir);
        rng = new System.Random(seed);
        Random.InitState(seed);
        runStart = heartbeat = Time.realtimeSinceStartup;
        nextFlush = runStart + 60f;
        Application.runInBackground = true;
        if (Application.isBatchMode) Application.targetFrameRate = 60;   // sin vsync en batch
        SetupInput();
        Subscribe();
        Log($"Bot iniciado: dificultad {difficulty}, semilla {seed}, velocidad {speed}, error de puntería {aimErrorDeg}°, reintentos {maxRetries}, límite {maxMinutes} min");
        StartCoroutine(Run());
    }

    void OnDestroy()
    {
        Application.logMessageReceived -= OnLog;
        Application.quitting -= WriteReport;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        Unsubscribe();
        TeardownInput();
    }

    void OnSceneLoaded(Scene s, LoadSceneMode m)
    {
        Subscribe();        // por si alguien llama GameEvents.Clear al cargar
        lastPrompt = null;
    }

    // ------------------------------------------------------------------ Dispositivos virtuales

    void SetupInput()
    {
        // Sin esto el Input System reinicia y desactiva los dispositivos cuando la ventana pierde el foco.
        oldBackground = InputSystem.settings.backgroundBehavior;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
        oldEditorBehavior = InputSystem.settings.editorInputBehaviorInPlayMode;
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
        // Un teclado o ratón físico que recibe datos pasa a ser "current"; se apagan para que nadie interfiera.
        foreach (var d in InputSystem.devices.ToArray())
            if ((d is Keyboard || d is Mouse) && d.enabled) { InputSystem.DisableDevice(d); disabledDevices.Add(d); }
        vKeyboard = InputSystem.AddDevice<Keyboard>("NightShiftBot_Keyboard");
        vMouse = InputSystem.AddDevice<Mouse>("NightShiftBot_Mouse");
        vKeyboard.MakeCurrent();
        vMouse.MakeCurrent();
    }

    void TeardownInput()
    {
        if (vKeyboard != null && vKeyboard.added) InputSystem.RemoveDevice(vKeyboard);
        if (vMouse != null && vMouse.added) InputSystem.RemoveDevice(vMouse);
        vKeyboard = null; vMouse = null;
        foreach (var d in disabledDevices) if (d != null && d.added) InputSystem.EnableDevice(d);
        disabledDevices.Clear();
        if (InputSystem.settings == null) return;
        InputSystem.settings.backgroundBehavior = oldBackground;
#if UNITY_EDITOR
        InputSystem.settings.editorInputBehaviorInPlayMode = oldEditorBehavior;
#endif
    }

    void Update()
    {
        if (vKeyboard != null) vKeyboard.MakeCurrent();
        if (vMouse != null) vMouse.MakeCurrent();

        // El juego devuelve timeScale a 1 al reanudar o reintentar; 0 significa pausa y se respeta.
        if (!Mathf.Approximately(speed, 1f) && Time.timeScale > 0f && !finishing) Time.timeScale = speed;

        float now = Time.realtimeSinceStartup;
        if (cur != null && Time.timeScale > 0f && Time.unscaledDeltaTime > 0f)
        {
            cur.fpsFrames++;
            cur.fpsTime += Time.unscaledDeltaTime;
            float fps = 1f / Time.unscaledDeltaTime;
            if (fps < cur.fpsMin && cur.fpsFrames > 30) cur.fpsMin = fps;
        }
        if (now >= nextFlush) { nextFlush = now + 60f; WriteReport(); }

        if (finishing) return;
        if (now - runStart > maxMinutes * 60f)
        {
            Falla($"límite global de {maxMinutes:0} min alcanzado");
            abortReason = "límite global";
            StopAllCoroutines();
            StartCoroutine(Finish());
        }
        else if (now - heartbeat > 120f)
        {
            // Una excepción dentro del guion mata su corrutina: sin esto el bot se quedaría una hora sin hacer nada.
            Falla("el guion del bot dejó de avanzar (120 s sin latido)");
            abortReason = "guion detenido";
            StopAllCoroutines();
            StartCoroutine(Finish());
        }
    }

    // Qué animaciones se reprodujeron de verdad y si los avisos del HUD llegaron a encimarse.
    readonly SortedSet<string> seenClips = new SortedSet<string>();
    float nextVisualSample;
    int overlappedNotices;
    GameHUD sampledHud;

    string rampScene = "";
    Transform[] ramps = new Transform[0];
    int zombiesUnderRamp, zombiesOnRamp;

    void SampleVisuals()
    {
        if (Time.unscaledTime < nextVisualSample) return;
        nextVisualSample = Time.unscaledTime + 0.1f;
        if (!sampledHud) sampledHud = FindAnyObjectByType<GameHUD>();
        if (sampledHud && sampledHud.AvisosEncimados) overlappedNotices++;
        string sceneName = SceneManager.GetActiveScene().name;
        if (sceneName != rampScene)
        {
            rampScene = sceneName;
            ramps = FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.name == "Rampa").ToArray();
        }
        foreach (var z in FindObjectsByType<Zombie_Controller>(FindObjectsSortMode.None))
        {
            AddClip("zombie", z.GetComponentInChildren<Animator>());
            CheckZombieOnRamp(z.transform.position);
        }
        foreach (var b in FindObjectsByType<BossController>(FindObjectsSortMode.None)) AddClip("jefe", b.GetComponentInChildren<Animator>());
    }

    // En coordenadas locales de la rampa el cubo mide 1: abajo del cubo es atravesarla, arriba es subirla.
    void CheckZombieOnRamp(Vector3 position)
    {
        foreach (var ramp in ramps)
        {
            if (!ramp) continue;
            Vector3 local = ramp.InverseTransformPoint(position);
            if (Mathf.Abs(local.x) > 0.45f || Mathf.Abs(local.z) > 0.45f) continue;
            if (local.y < -0.5f) zombiesUnderRamp++;
            else zombiesOnRamp++;
        }
    }

    void AddClip(string who, Animator a)
    {
        if (!a || !a.isActiveAndEnabled) return;
        var info = a.GetCurrentAnimatorClipInfo(0);
        if (info.Length > 0 && info[0].clip) seenClips.Add(who + ":" + info[0].clip.name);
    }

    void LateUpdate()
    {
        SampleVisuals();
        // Se encola aquí y se procesa al inicio del siguiente cuadro; por eso wasPressedThisFrame funciona con un toque.
        if (vKeyboard != null && vMouse != null && vKeyboard.added && vMouse.added)
        {
            var kb = default(KeyboardState);
            foreach (var k in held) kb.Press(k);
            foreach (var k in taps) kb.Press(k);
            InputSystem.QueueStateEvent(vKeyboard, kb);

            // El delta se acumula dentro de la actualización y Mouse lo reinicia en la siguiente: hay que mandarlo cada cuadro.
            var ms = new MouseState { delta = pendingDelta }
                .WithButton(MouseButton.Left, leftHold || leftTap)
                .WithButton(MouseButton.Right, rightHold);
            InputSystem.QueueStateEvent(vMouse, ms);
        }
        leftDownLast = leftHold || leftTap;
        held.Clear();
        taps.Clear();
        pendingDelta = Vector2.zero;
        leftHold = rightHold = leftTap = false;
    }

    void Hold(params Key[] keys) { foreach (var k in keys) held.Add(k); }
    void Tap(Key k) => taps.Add(k);

    // ------------------------------------------------------------------ Registro

    void OnLog(string msg, string stack, LogType type)
    {
        if (type != LogType.Exception && type != LogType.Error && type != LogType.Assert) return;
        errors++;
        if (cur != null) cur.errors++;
        string first = (stack ?? "").Split('\n')[0];
        string key = $"{type}: {msg}" + (first.Length > 0 ? $" @ {first}" : "");
        errorLines.TryGetValue(key, out int n);
        errorLines[key] = n + 1;
    }

    void Log(string s)
    {
        string line = $"[{Time.realtimeSinceStartup - runStart,7:0.0}s] {s}";
        if (logLines++ < 5000) { eventLog.AppendLine(line); Debug.Log("[BOT] " + line); }
    }

    void Falla(string s)
    {
        fallas++;
        if (cur != null) cur.fallas++;
        string scene = cur != null ? cur.name : SceneManager.GetActiveScene().name;
        string line = $"[{scene}] {s}";
        fallaLines.Add(line);
        Log("FALLA: " + line);
    }

    void Note(string s)
    {
        if (cur != null) cur.notes.Add(s);
        Log("NOTA: " + s);
    }

    void Beat() => heartbeat = Time.realtimeSinceStartup;

    IEnumerator Shot(string name)
    {
        // WaitForEndOfFrame no llega en modo batch: ahí no se capturan pantallas.
        if (Application.isBatchMode || shotCounter >= 80) yield break;
        string file = $"{++shotCounter:00}_{name.Replace(' ', '_')}.png";
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(Path.Combine(outDir, file));
        Log("captura " + file);
    }

    void ShotAsync(string name) => StartCoroutine(Shot(name));

    // ------------------------------------------------------------------ Eventos del juego

    void Subscribe()
    {
        Unsubscribe();
        GameEvents.ShotFired += OnShotFired;
        GameEvents.ShotHit += OnShotHit;
        GameEvents.ZombieKilled += OnZombieKilled;
        GameEvents.PlayerDied += OnPlayerDied;
        GameEvents.MeleeSwung += OnMelee;
        GameEvents.ReloadStateChanged += OnReload;
        GameEvents.WeaponChanged += OnWeaponChanged;
        GameEvents.DryFire += OnDryFire;
        GameEvents.PickupCollected += OnPickup;
        GameEvents.Interacted += OnInteracted;
        GameEvents.InteractPrompt += OnPrompt;
        GameEvents.AmmoChanged += OnAmmo;
        GameEvents.CheckpointReached += OnCheckpoint;
    }

    void Unsubscribe()
    {
        GameEvents.ShotFired -= OnShotFired;
        GameEvents.ShotHit -= OnShotHit;
        GameEvents.ZombieKilled -= OnZombieKilled;
        GameEvents.PlayerDied -= OnPlayerDied;
        GameEvents.MeleeSwung -= OnMelee;
        GameEvents.ReloadStateChanged -= OnReload;
        GameEvents.WeaponChanged -= OnWeaponChanged;
        GameEvents.DryFire -= OnDryFire;
        GameEvents.PickupCollected -= OnPickup;
        GameEvents.Interacted -= OnInteracted;
        GameEvents.InteractPrompt -= OnPrompt;
        GameEvents.AmmoChanged -= OnAmmo;
        GameEvents.CheckpointReached -= OnCheckpoint;
    }

    void OnShotFired(WeaponType w)
    {
        if (cur != null) cur.shots[(int)w]++;
        windowShots++;
        nextErrorResample = 0f;   // cada disparo tiene su propio error de puntería
    }

    void OnShotHit(bool head)
    {
        windowHits++;
        if (cur == null) return;
        cur.hits++;
        if (head) cur.headHits++;
        if (wm) cur.weaponHits[(int)wm.Current]++;
    }

    void OnZombieKilled(ZombieType t, bool head)
    {
        if (cur == null) return;
        cur.kills++;
        if (head) cur.headKills++;
        cur.killsByType[(int)t]++;
        if (wm) cur.killsByWeapon[(int)wm.Current]++;
    }

    void OnPlayerDied()
    {
        if (cur == null) return;
        cur.deaths++;
        pendingDeathForced = passive;
        if (passive) cur.forcedDeaths++; else naturalDeathSeen = true;
        if (boss && (boss.IsActive || cur.hadBoss && cur.bossFirstActive >= 0f)) bossDeathTested = true;
        Log($"el jugador murió ({(passive ? "se dejó matar para probar la derrota" : "en combate")}) en {(player ? player.position.ToString("0.0") : "?")}");
    }

    void OnMelee(bool hit)
    {
        if (cur == null) return;
        cur.meleeSwings++;
        if (hit) cur.meleeHits++;
    }

    void OnReload(WeaponType w, bool on) { if (on && cur != null) cur.reloads++; }
    // Solo cuenta lo pedido con 1/2/3; recoger un arma también la equipa, pero eso lo hace el juego.
    void OnWeaponChanged(WeaponType w)
    {
        if (cur == null || !keySwitchPending || w != keySwitchTo) return;
        keySwitchPending = false;
        cur.switches++;
    }
    void OnDryFire(WeaponType w) { if (cur != null) cur.dryFires++; }
    void OnPrompt(string s) => lastPrompt = s;
    void OnCheckpoint(string id) => Log("checkpoint: " + id);

    void OnPickup(string kind)
    {
        if (cur == null) return;
        cur.pickups.TryGetValue(kind, out int n);
        cur.pickups[kind] = n + 1;
        Log("recogido: " + kind);
    }

    void OnInteracted(string id)
    {
        if (cur == null) return;
        cur.interacted.TryGetValue(id, out int n);
        cur.interacted[id] = n + 1;
        if (id == "generador" && wm && !wm.IsUnlocked(WeaponType.Rifle)) cur.gensNoRifle++;
        Log("usado con E: " + id);
    }

    void OnAmmo(WeaponType w, int mag, int reserve)
    {
        int i = (int)w, total = mag + reserve;
        if (cur != null && ammoBaseline && !suppressAmmo && total > lastAmmo[i]) cur.gained[i] += total - lastAmmo[i];
        if (!suppressAmmo) lastAmmo[i] = total;
    }

    void BaselineAmmo(bool asStart)
    {
        if (!wm) return;
        for (int i = 0; i < 3; i++)
        {
            var w = wm.GetWeapon((WeaponType)i);
            int total = w ? w.Magazine + w.Reserve : 0;
            if (asStart && cur != null) cur.startAmmo[i] = total;
            else if (cur != null && total > lastAmmo[i]) cur.refunded[i] += total - lastAmmo[i];
            lastAmmo[i] = total;
        }
        ammoBaseline = true;
    }

    // ------------------------------------------------------------------ Guion de la campaña

    IEnumerator Run()
    {
        yield return new WaitForSecondsRealtime(1.5f);
        yield return Shot("titulo");
        yield return NewGameFromTitle("nueva_partida");
        if (!abort) yield return Tutorial();
        if (!abort)
            foreach (var scene in SaveSystem.LevelScenes)
            {
                yield return PlayLevel(scene);
                if (abort) break;
            }
        if (!abort) yield return FinalMenus();
        yield return Finish();
    }

    void Abort(string reason)
    {
        abort = true;
        abortReason = reason;
    }

    // Título: botón NUEVA PARTIDA y luego el botón de la dificultad en el diálogo.
    IEnumerator NewGameFromTitle(string shotName)
    {
        Beat();
        var b = FindButton(null, "NewGame", "NUEVA PARTIDA");
        if (!b) { Falla("no se encontró el botón NUEVA PARTIDA"); Abort("sin botón de título"); yield break; }
        Click(b, "NUEVA PARTIDA");
        yield return new WaitForSecondsRealtime(0.5f);
        yield return Shot(shotName);
        var mode = FindButtonNamed("Btn_" + difficulty) ?? FindButton(null, null, Difficulty.DisplayName(difficulty));
        if (!mode) { Falla($"el diálogo no tiene el botón de {difficulty}"); Abort("sin diálogo de dificultad"); yield break; }
        Click(mode, difficulty.ToString());
        yield return new WaitForSecondsRealtime(0.2f);
        if (Difficulty.Current != difficulty) Falla($"la dificultad quedó en {Difficulty.Current}, se pidió {difficulty}");
    }

    // Tutorial: comprueba que la entrada simulada llega, dispara a los objetivos Ready y a la puerta Start.
    IEnumerator Tutorial()
    {
        yield return WaitScene("Nivel_Start");
        if (abort) yield break;
        yield return new WaitForSecondsRealtime(2f);
        BeginLevel("Nivel_Start");
        yield return Shot("tutorial");
        yield return InputCheck();
        if (abort) { CloseLevel("entrada simulada no llegó"); yield break; }

        BaselineAmmo(true);
        int doorAttempts = 0;
        float limit = Time.realtimeSinceStartup + 180f;
        GameObject aimTarget = null;
        float nextFind = 0f;
        bool startSeen = false;
        while (SceneManager.GetActiveScene().name == "Nivel_Start" && Time.realtimeSinceStartup < limit)
        {
            Beat();
            if (AcquireRefs() && FPS_PlayerController.InputEnabled)
            {
                dt = Mathf.Min(Time.deltaTime, 0.1f);
                if (Time.realtimeSinceStartup >= nextFind)
                {
                    nextFind = Time.realtimeSinceStartup + 0.25f;
                    aimTarget = FindMenuTarget("Ready");
                    if (!aimTarget)
                    {
                        aimTarget = FindMenuTarget("Start");
                        if (aimTarget && !startSeen) { startSeen = true; Log("tutorial: puerta Start disponible"); ShotAsync("tutorial_puerta"); }
                    }
                }
                if (aimTarget)
                {
                    var col = aimTarget.GetComponent<Collider>();
                    Vector3 point = col ? col.bounds.center : aimTarget.transform.position;
                    Vector3 eye = cam.transform.position;
                    Vector3 dir = (point - eye).normalized;
                    AimDirection(dir);
                    bool clear = FirstHit(eye, dir, 200f, out RaycastHit hit)
                                 && (hit.collider.gameObject == aimTarget || hit.collider.transform.IsChildOf(aimTarget.transform));
                    var w = wm.CurrentWeapon;
                    if (!clear)
                    {
                        // Algo tapa el blanco: se acerca como lo haría una persona.
                        Vector3 flat = point - player.position; flat.y = 0f;
                        if (flat.magnitude > 2f) ApplyMove(flat, false);
                    }
                    else if (w && w.Magazine <= 0) { if (Time.time >= nextReload) { nextReload = Time.time + 1f; Tap(Key.R); } }
                    else if (w && w.IsReadyToFire && !wm.IsReloading && !wm.IsSwitching && !leftDownLast && Vector3.Angle(cam.transform.forward, dir) < 1.5f)
                    {
                        leftTap = true;
                        if (startSeen) doorAttempts++;
                    }
                }
            }
            yield return null;
        }
        Log($"tutorial: {cur.shots[0]} disparos, {doorAttempts} a la puerta");
        if (SceneManager.GetActiveScene().name == "Nivel_Start")
        {
            Falla("el tutorial no llevó a Nivel_Game en 180 s; se carga el nivel para seguir midiendo");
            CloseLevel("tutorial sin terminar");
            SceneManager.LoadScene("Nivel_Game");
        }
        else
        {
            cur.notes.Add("Los objetivos del tutorial no cuentan como aciertos: la precisión de aquí no es dato de balance.");
            CloseLevel("tutorial superado disparando a los objetivos");
        }
    }

    GameObject FindMenuTarget(string tag)
    {
        GameObject best = null;
        float bestD = float.MaxValue;
        foreach (var g in GameObject.FindGameObjectsWithTag(tag))
        {
            var c = g.GetComponent<Collider>();
            if (!g.activeInHierarchy || (c && !c.enabled)) continue;
            float d = Vector3.Distance(g.transform.position, player.position);
            if (d < bestD) { bestD = d; best = g; }
        }
        return best;
    }

    // Si la entrada simulada no llega al juego, el resto de la corrida no valdría nada: se detecta aquí.
    IEnumerator InputCheck()
    {
        if (!AcquireRefs()) { Falla("el tutorial no tiene jugador"); Abort("sin jugador"); yield break; }
        if (Keyboard.current != vKeyboard || Mouse.current != vMouse) Falla("el teclado o el ratón virtual no quedaron como current");
        yield return new WaitForSecondsRealtime(0.3f);

        Vector3 a = player.position;
        yield return HoldKeys(0.7f, Key.W);
        float forward = Flat(player.position - a).magnitude;
        a = player.position;
        yield return HoldKeys(0.7f, Key.S);
        float back = Flat(player.position - a).magnitude;

        float yaw0 = player.eulerAngles.y, frames = 0f;
        float t = Time.realtimeSinceStartup + 0.4f;
        while (Time.realtimeSinceStartup < t) { pendingDelta = new Vector2(10f, 0f); frames++; yield return null; }
        yield return null;
        float yawDelta = Mathf.Abs(Mathf.DeltaAngle(yaw0, player.eulerAngles.y));
        float expected = frames * 10f * pc.mouseSensitivity * GameSettings.Sensitivity;

        a = player.position;
        yield return HoldKeys(0.8f, Key.W, Key.LeftShift);
        float sprint = Flat(player.position - a).magnitude / (0.8f * Mathf.Max(0.1f, Time.timeScale));
        yield return HoldKeys(0.8f, Key.S);

        float y0 = player.position.y, peak = y0;
        Tap(Key.Space);
        t = Time.realtimeSinceStartup + 0.7f;
        while (Time.realtimeSinceStartup < t) { peak = Mathf.Max(peak, player.position.y); yield return null; }

        Log($"entrada simulada: W {forward:0.0} m, S {back:0.0} m, giro {yawDelta:0.0}° (esperado ≈{expected:0.0}°), Shift+W {sprint:0.0} m/s, salto {peak - y0:0.00} m");
        if (forward < 0.5f && back < 0.5f || yawDelta < expected * 0.3f)
        {
            Falla("la entrada simulada no llega al jugador (no se mueve o no gira); se detiene la corrida");
            Abort("entrada simulada sin efecto");
            yield break;
        }
        if (peak - y0 > 0.3f) cur.jumps++; else Falla("Espacio no hizo saltar en el tutorial");
    }

    IEnumerator HoldKeys(float seconds, params Key[] keys)
    {
        float t = Time.realtimeSinceStartup + seconds;
        while (Time.realtimeSinceStartup < t) { Hold(keys); yield return null; }
    }

    IEnumerator PlayLevel(string scene)
    {
        yield return WaitScene(scene);
        if (abort) yield break;
        yield return new WaitForSecondsRealtime(1f);
        BeginLevel(scene);
        AcquireRefs();
        BaselineAmmo(true);
        Log($"== {scene} ==");
        yield return Shot(scene + "_inicio");

        bool pauseDone = scene != SaveSystem.LevelScenes[0];
        while (true)
        {
            Beat();
            var director = LevelDirector.Instance;
            if (!director) { yield return null; continue; }
            if (director.Completed) break;

            var health = PlayerHealth.Instance;
            if (health && health.IsDead)
            {
                yield return HandleDeath();
                if (abort) { CloseLevel(abortReason); yield break; }
                continue;
            }
            if (Time.time - cur.gameStart > LevelLimitSeconds)
            {
                Falla($"el nivel no terminó en {LevelLimitSeconds / 60f:0} min de juego (paso {director.CurrentStep}: \"{director.ObjectiveText}\")");
                ShotAsync(scene + "_sin_terminar");
                Abort("límite de tiempo del nivel");
                CloseLevel(abortReason);
                yield break;
            }
            if (!pauseDone && Time.time - cur.gameStart > 12f)
            {
                pauseDone = true;
                yield return PauseTest();
                continue;
            }
            if (!restartDone && ShouldRestartNow(scene))
            {
                restartDone = true;
                yield return RestartFromPause(scene);
                if (abort) { CloseLevel(abortReason); yield break; }
                continue;
            }

            try { Tick(); }
            catch (System.Exception e)
            {
                Debug.LogException(e);   // OnLog lo cuenta como error; el bot sigue jugando
            }
            yield return null;
        }

        // Nivel completado
        CheckLevelCoverage(scene);
        Log($"{scene} completado en {Time.time - cur.gameStart:0} s");
        cur.completed = true;
        bool final = LevelDirector.Instance && LevelDirector.Instance.IsFinalLevel;
        yield return WaitEndScreen();
        yield return Shot(scene + (final ? "_victoria_final" : "_completado"));
        CloseLevel(final ? "campaña ganada" : "completado");
        if (final) { campaignWon = true; yield break; }

        var cont = FindEndButton("CONTINUAR");
        if (!cont) { Falla("la pantalla de nivel completado no tiene CONTINUAR"); Abort("sin botón Continuar"); yield break; }
        Click(cont, "CONTINUAR");
    }

    bool ShouldRestartNow(string scene)
    {
        if (scene != SaveSystem.LevelScenes[SaveSystem.LevelScenes.Length - 1]) return false;
        var z = Zombies_Manager.Instance;
        return (z && z.IsWaveCleared(0)) || Time.time - cur.gameStart > 240f;
    }

    void CheckLevelCoverage(string scene)
    {
        if (cur.jumps == 0) Falla("no se consiguió ningún salto en este nivel");
        if (!cur.hadBoss) return;
        if (cur.maxPhase < 3) Falla($"el jefe murió sin pasar por las 3 fases (llegó a la {cur.maxPhase})");
        if (cur.maxPhase >= 2 && cur.summons == 0) Falla("el jefe pasó por la fase 2 sin invocar corredores");
        if (cur.maxPhase >= 3 && cur.pools == 0) Falla("el jefe pasó por la fase 3 sin crear charcos de ácido");
        if (cur.charges == 0) Falla("el jefe nunca embistió durante toda la pelea");
        if (cur.stuns == 0) Note("SIN EVIDENCIA: el jefe no chocó con ningún pilar en esta corrida");
    }

    // ------------------------------------------------------------------ Derrota y reintento (botones reales)

    IEnumerator HandleDeath()
    {
        bool forced = pendingDeathForced;
        passive = false;
        pendingDeathForced = false;
        if (forced) forcedDeathDone = true;
        walkLabel = "";

        Button retry = null;
        float limit = Time.realtimeSinceStartup + 10f;
        while (Time.realtimeSinceStartup < limit && !(retry = FindEndButton("REINTENTAR")) && !FindEndButton("REINICIAR"))
            yield return null;
        Beat();
        yield return new WaitForSecondsRealtime(0.6f);
        yield return Shot($"derrota_{cur.name}_{cur.deaths}");
        retry = FindEndButton("REINTENTAR");

        if (!forced && cur.retries >= maxRetries)
        {
            Falla($"{maxRetries} reintentos agotados en este nivel; el bot deja de reintentar");
            Abort("reintentos agotados");
            yield break;
        }
        if (!retry)
        {
            var restart = FindEndButton("REINICIAR");
            if (!restart) { Falla("la pantalla de derrota no apareció o no tiene botones"); Abort("sin pantalla de derrota"); yield break; }
            Falla("la derrota no ofrece reintentar desde checkpoint; se usa Reiniciar nivel");
            Click(restart, "REINICIAR NIVEL");
            yield return new WaitForSecondsRealtime(2f);
            AcquireRefs();
            BaselineAmmo(false);
            yield break;
        }

        if (!forced) cur.retries++;
        var bossNow = FindFirstObjectByType<BossController>();
        bool hadRifle = wm && wm.IsUnlocked(WeaponType.Rifle);
        suppressAmmo = true;
        Click(retry, "REINTENTAR DESDE CHECKPOINT");
        yield return new WaitForSecondsRealtime(0.5f);
        suppressAmmo = false;
        AcquireRefs();
        BaselineAmmo(false);
        ResetWorldTracking();

        var h = PlayerHealth.Instance;
        Log($"reintento {cur.retries}/{maxRetries}: vida {(h ? h.Health : -1f):0}, timeScale {Time.timeScale}, posición {(h ? h.transform.position.ToString("0.0") : "?")}");
        if (!h || h.IsDead || !FPS_PlayerController.InputEnabled || Time.timeScale <= 0f) Falla("el reintento no devolvió el control al jugador");
        if (hadRifle && wm && !wm.IsUnlocked(WeaponType.Rifle)) Falla("el reintento quitó el rifle recogido después del checkpoint");
        if (bossNow && !bossNow.IsDead)
        {
            Log($"jefe tras reintentar: {bossNow.State}, vida {bossNow.Health:0}/{bossNow.MaxHealth:0}, fase {bossNow.Phase}");
            if (bossNow.State != BossController.BossState.Dormido) Falla("el jefe no regresó a Dormido al reintentar");
            if (FindObjectsByType<AcidPool>(FindObjectsSortMode.None).Length > 0) Falla("quedaron charcos de ácido tras reintentar");
            bossWasActive = false;
        }
        yield return Shot("reintento");
    }

    Button FindEndButton(string label)
    {
        var screen = FindFirstObjectByType<EndScreen>();
        return screen ? FindButton(screen.transform, null, label) : null;
    }

    IEnumerator WaitEndScreen()
    {
        float limit = Time.realtimeSinceStartup + 15f;
        while (Time.realtimeSinceStartup < limit && !FindFirstObjectByType<EndScreen>()) { Beat(); yield return null; }
        if (!FindFirstObjectByType<EndScreen>()) Falla("no apareció la pantalla de fin de nivel");
        yield return new WaitForSecondsRealtime(1f);
    }

    // ------------------------------------------------------------------ Pausa

    IEnumerator EscAndWaitPaused(bool wantPaused)
    {
        Tap(Key.Escape);
        float limit = Time.realtimeSinceStartup + 3f;
        while (Time.realtimeSinceStartup < limit && (Time.timeScale <= 0f) != wantPaused) yield return null;
        if ((Time.timeScale <= 0f) != wantPaused) Falla($"Esc no {(wantPaused ? "pausó" : "reanudó")} el juego (timeScale {Time.timeScale})");
    }

    IEnumerator PauseTest()
    {
        var pause = FindFirstObjectByType<Pause_Menu>();
        if (!pause) { Falla("no hay Pause_Menu"); yield break; }
        Log("prueba de pausa: Esc y botón CONTINUAR");
        yield return EscAndWaitPaused(true);
        yield return new WaitForSecondsRealtime(0.3f);
        yield return Shot("pausa");
        if (FPS_PlayerController.InputEnabled) Falla("la pausa no bloqueó el control del jugador");
        if (pause.panel && !pause.panel.activeInHierarchy) Falla("Esc no mostró el panel de pausa");
        var cont = pause.panel ? FindButton(pause.panel.transform, "Resume", "CONTINUAR") : null;
        if (cont) Click(cont, "CONTINUAR (pausa)");
        else { Falla("la pausa no tiene botón CONTINUAR"); yield return EscAndWaitPaused(false); }
        yield return new WaitForSecondsRealtime(0.4f);
        if (Time.timeScale <= 0f || !FPS_PlayerController.InputEnabled) Falla("CONTINUAR no reanudó el juego");

        Log("prueba de pausa: Esc para pausar y Esc para reanudar");
        yield return EscAndWaitPaused(true);
        yield return new WaitForSecondsRealtime(0.3f);
        yield return EscAndWaitPaused(false);
        yield return new WaitForSecondsRealtime(0.2f);
        if (!FPS_PlayerController.InputEnabled) Falla("reanudar con Esc no devolvió el control");
    }

    // Reiniciar desde la pausa: el nivel vuelve a empezar y se juega otra vez. Cada intento se reporta por separado.
    IEnumerator RestartFromPause(string scene)
    {
        var pause = FindFirstObjectByType<Pause_Menu>();
        var oldDirector = LevelDirector.Instance;
        if (!pause) { Falla("no hay Pause_Menu para reiniciar"); yield break; }
        Log("prueba de Reiniciar desde pausa");
        yield return EscAndWaitPaused(true);
        yield return new WaitForSecondsRealtime(0.3f);
        var b = pause.panel ? FindButton(pause.panel.transform, "Restart", "REINICIAR") : null;
        if (!b) { Falla("la pausa no tiene botón REINICIAR NIVEL"); yield return EscAndWaitPaused(false); yield break; }
        yield return Shot("pausa_reiniciar");
        string statsBefore = cur.name;
        bool hadRifle = wm && wm.IsUnlocked(WeaponType.Rifle);
        cur.notes.Add("Intento interrumpido a propósito con Reiniciar desde la pausa.");
        CloseLevel("reiniciado desde la pausa");
        Click(b, "REINICIAR NIVEL (pausa)");

        float limit = Time.realtimeSinceStartup + 20f;
        while (Time.realtimeSinceStartup < limit && (!LevelDirector.Instance || LevelDirector.Instance == oldDirector)) { Beat(); yield return null; }
        yield return new WaitForSecondsRealtime(1.5f);
        BeginLevel(scene + " (tras reiniciar)");
        if (!LevelDirector.Instance || LevelDirector.Instance == oldDirector)
        {
            Falla("Reiniciar desde la pausa no recargó el nivel");
            Abort("reinicio sin efecto");
            yield break;
        }
        AcquireRefs();
        BaselineAmmo(true);
        Log($"reinició {statsBefore}: paso {LevelDirector.Instance.CurrentStep}, timeScale {Time.timeScale}, vida {(hp ? hp.Health : -1f):0}, zombies {(Zombies_Manager.Instance ? Zombies_Manager.Instance.AliveCount : -1)}");
        if (LevelDirector.Instance.CurrentStep != 0) Falla("el nivel reiniciado no volvió al primer objetivo");
        if (Time.timeScale <= 0f || !FPS_PlayerController.InputEnabled) Falla("el nivel reiniciado quedó congelado");
        if (hp && hp.Health < hp.maxHealth) Falla("el nivel reiniciado no restauró la vida");
        if (hadRifle && wm && !wm.IsUnlocked(WeaponType.Rifle)) Falla("el nivel reiniciado perdió el rifle del arsenal guardado");
    }

    // Final: menú desde la victoria, Continuar oculto y volver al menú desde la pausa.
    IEnumerator FinalMenus()
    {
        var toMenu = FindEndButton("MENU PRINCIPAL");
        if (!toMenu) { Falla("la victoria final no tiene MENÚ PRINCIPAL"); yield break; }
        Click(toMenu, "MENÚ PRINCIPAL (victoria)");
        yield return WaitScene(SaveSystem.TitleScene);
        if (abort) yield break;
        yield return new WaitForSecondsRealtime(1f);
        yield return Shot("titulo_tras_ganar");
        var title = FindFirstObjectByType<Menu_Title>();
        if (title && title.continueButton && title.continueButton.activeSelf) Falla("tras ganar la campaña no debe haber Continuar");

        // Nivel_Start tiene Pause_Menu y no gasta tiempo: basta para probar "volver al menú" desde la pausa.
        yield return NewGameFromTitle("nueva_partida_2");
        if (abort) yield break;
        yield return WaitScene("Nivel_Start");
        if (abort) yield break;
        yield return new WaitForSecondsRealtime(2f);
        var pause = FindFirstObjectByType<Pause_Menu>();
        if (!pause) { Falla("el tutorial no tiene Pause_Menu; no se probó volver al menú desde la pausa"); yield break; }
        yield return EscAndWaitPaused(true);
        yield return new WaitForSecondsRealtime(0.3f);
        var b = pause.panel ? FindButton(pause.panel.transform, "GoToTitle", "MENU PRINCIPAL") : null;
        if (!b) { Falla("la pausa no tiene MENÚ PRINCIPAL"); yield break; }
        Click(b, "MENÚ PRINCIPAL (pausa)");
        yield return WaitScene(SaveSystem.TitleScene);
        yield return new WaitForSecondsRealtime(1f);
        if (Time.timeScale <= 0f) Falla("volver al menú dejó el juego congelado");
        yield return Shot("titulo_desde_pausa");
    }

    // ------------------------------------------------------------------ Botones

    void Click(Button b, string label)
    {
        Log("botón: " + label);
        b.onClick.Invoke();
    }

    Button FindButtonNamed(string name)
    {
        foreach (var b in FindObjectsByType<Button>(FindObjectsSortMode.None))
            if (b.name == name && b.IsActive() && b.interactable) return b;
        return null;
    }

    // Busca un botón activo por el método que llama (persistente) o por su texto, sin distinguir acentos.
    static Button FindButton(Transform root, string method, string label)
    {
        var all = root ? root.GetComponentsInChildren<Button>(false) : FindObjectsByType<Button>(FindObjectsSortMode.None);
        string wanted = Plain(label);
        foreach (var b in all)
        {
            if (!b.IsActive() || !b.interactable) continue;
            if (method != null)
                for (int i = 0; i < b.onClick.GetPersistentEventCount(); i++)
                    if (b.onClick.GetPersistentMethodName(i) == method) return b;
            var t = b.GetComponentInChildren<TMP_Text>(true);
            if (t && !string.IsNullOrEmpty(wanted) && Plain(t.text).Contains(wanted)) return b;
        }
        return null;
    }

    static string Plain(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        return s.ToUpperInvariant().Replace('Á', 'A').Replace('É', 'E').Replace('Í', 'I').Replace('Ó', 'O').Replace('Ú', 'U');
    }

    IEnumerator WaitScene(string name)
    {
        float t0 = Time.realtimeSinceStartup;
        while (SceneManager.GetActiveScene().name != name && Time.realtimeSinceStartup - t0 < 30f) { Beat(); yield return null; }
        Log("escena " + SceneManager.GetActiveScene().name);
        if (SceneManager.GetActiveScene().name != name)
        {
            Falla($"no se cargó {name} (sigue en {SceneManager.GetActiveScene().name})");
            Abort("escena no cargada");
        }
    }

    // ------------------------------------------------------------------ Inicio y cierre de un nivel

    void BeginLevel(string name)
    {
        cur = new LevelStats { name = name, realStart = Time.realtimeSinceStartup, gameStart = Time.time };
        levels.Add(cur);
        windowShots = 0; windowHits = 0;
        lastStep = -1;
        ammoBaseline = false;
        passive = false;
        tz = null; tb = null; targetLOS = false;
        boss = null;
        objectiveItem = null; objectiveGoal = null; interactItem = null; pickupGoal = null;
        walkLabel = "";
        pickupBlacklist.Clear();
        partialLogged.Clear();
        pillars.Clear();
        seenPools.Clear();
        ResetWorldTracking();
        bossWasActive = false; bossNoDamageFlagged = false; bossArenaFlagged = false; bossNearSince = -1f; lastBossPhase = 1;
        nextJumpTry = Time.time + 8f;
        idleSince = Time.time; idleFlagged = false;
    }

    void ResetWorldTracking()
    {
        zTracks.Clear();
        alive.Clear();
        microStuck = 0f; sidestep = 0f;
        bossNearSince = -1f;
        if (player) prevPos = player.position;
    }

    void CloseLevel(string note)
    {
        if (cur == null) return;
        cur.endNote = note;
        cur.duration = Time.time - cur.gameStart;
        cur.realDuration = Time.realtimeSinceStartup - cur.realStart;
        var manager = WeaponManager.Instance;
        if (manager)
            for (int i = 0; i < 3; i++)
            {
                var w = manager.GetWeapon((WeaponType)i);
                cur.unlocked[i] = manager.IsUnlocked((WeaponType)i);
                if (!w) continue;
                cur.endMag[i] = w.Magazine;
                cur.endReserve[i] = w.Reserve;
                cur.maxAmmo[i] = w.FullMagazine + w.data.maxReserve;
            }
        var s = GameStats.Instance;
        if (s) cur.gameStatsLine = $"tiempo {s.Elapsed:0} s, bajas {s.Kills}, disparos {s.Shots}, aciertos {s.Hits}, precisión {s.Accuracy:P0}, cabeza {s.Headshots}, muertes {s.Deaths}";
        foreach (var p in plugs) if (p) Destroy(p);
        plugs.Clear();
        cur = null;
        ammoBaseline = false;
        WriteReport();
    }

    bool AcquireRefs()
    {
        hp = PlayerHealth.Instance;
        wm = WeaponManager.Instance;
        if (!hp || !wm) return false;
        player = hp.transform;
        pc = hp.GetComponent<FPS_PlayerController>();
        if (!pc) pc = FindFirstObjectByType<FPS_PlayerController>();
        cc = hp.GetComponent<CharacterController>();
        melee = hp.GetComponent<MeleeAttack>();
        cam = wm.playerCamera ? wm.playerCamera : Camera.main;
        return pc && cc && cam;
    }

    // ------------------------------------------------------------------ Cerebro: un cuadro de juego

    void Tick()
    {
        if (!AcquireRefs() || !FPS_PlayerController.InputEnabled) return;
        dt = Mathf.Min(Time.deltaTime, 0.1f);
        if (dt <= 0f) return;

        lookPoint = null;
        interactLook = false;
        holdFire = false;
        Scan();
        TrackBoss();
        TrackJump();
        UpdatePassive();
        if (Time.time >= nextTargetPick) { nextTargetPick = Time.time + 0.12f; SelectTarget(); }
        UpdateTargetDistance();
        if (AllWeaponsEmpty()) cur.noAmmoSeconds += dt;
        if (AllWeaponsEmpty() && Time.time >= nextEmptyLog) { nextEmptyLog = Time.time + 10f; LogEmptyState(); }

        if (passive)
        {
            // Se deja matar: quieto y sin disparar, pero el daño es el real del juego.
            if (tz || tb) AimDirection((TargetPoint() - cam.transform.position).normalized);
            prevPos = player.position;
            return;
        }

        if (Object_Hitbox.Main)
        {
            float barricade = Object_Hitbox.Main.Health;
            if (barricade <= 0f && cur.barricadeMin > 0f) Log("la barricada cayó");
            cur.barricadeMin = Mathf.Min(cur.barricadeMin, barricade);
        }

        DecideMove();
        DecideAimAndFire();
        ManageWeapons();
        UseMelee();
        PressEIfPrompted();
        TryJump();
        prevPos = player.position;
    }

    // ------------------------------------------------------------------ Lectura del mundo (4 veces por segundo)

    void Scan()
    {
        if (Time.time < nextScan) return;
        nextScan = Time.time + 0.25f;

        alive.Clear();
        foreach (var z in FindObjectsByType<Zombie_Controller>(FindObjectsSortMode.None))
            if (z.isActiveAndEnabled && !z.IsDead) alive.Add(z);
        TrackFrozenZombies();

        pickups.Clear();
        pickups.AddRange(FindObjectsByType<Pickup>(FindObjectsSortMode.None));

        acid.Clear();
        foreach (var a in FindObjectsByType<AcidPool>(FindObjectsSortMode.None))
        {
            acid.Add(a);
            if (seenPools.Add(a.GetInstanceID()))
            {
                cur.pools++;
                Log($"jefe: charco de ácido en {a.transform.position:0.0}");
                if (cur.pools == 1) ShotAsync("jefe_charco");
            }
        }

        if (!boss) boss = FindFirstObjectByType<BossController>();
        if (boss && pillars.Count == 0) pillars.AddRange(FindObjectsByType<BossPillar>(FindObjectsSortMode.None));

        ResolveObjective();
        PickPickupGoal();
        AdaptAccuracy();
    }

    void TrackFrozenZombies()
    {
        foreach (var z in alive)
        {
            int id = z.GetInstanceID();
            Vector3 p = z.transform.position;
            if (!zTracks.TryGetValue(id, out var t)) { zTracks[id] = new ZTrack { pos = p, since = Time.time }; continue; }

            var s = z.CurrentState;
            // Golpear es estar quieto con motivo: al jugador en alcance o a la barricada desde su punto.
            bool busy = s == Zombie_Controller.State.Attack || s == Zombie_Controller.State.Charge
                        || (s == Zombie_Controller.State.Siege && z.target && Vector3.Distance(p, z.target.position) < 3.5f);
            if (busy || (p - t.pos).sqrMagnitude > 0.36f)
            {
                t.pos = p; t.since = Time.time; t.flagged = false;
                continue;
            }
            if (!t.flagged && Time.time - t.since > FrozenZombieSeconds)
            {
                t.flagged = true;
                cur.frozen++;
                float d = player ? Vector3.Distance(p, player.position) : -1f;
                Falla($"zombie {z.type} vivo sin moverse más de {FrozenZombieSeconds:0} s en {p:0.0}, estado {s}, a {d:0} m del jugador");
                if (cur.frozen <= 3) ShotAsync("zombie_quieto");
            }
        }
    }

    // ------------------------------------------------------------------ Objetivo vigente

    void ResolveObjective()
    {
        objectiveItem = null;
        objectiveGoal = null;
        wantHunt = false;
        objectiveLabel = "";
        var d = LevelDirector.Instance;
        if (!d || d.CurrentStep >= d.steps.Count) return;

        var step = d.steps[d.CurrentStep];
        stepKind = step.kind;
        if (d.CurrentStep != lastStep)
        {
            lastStep = d.CurrentStep;
            Log($"paso {lastStep} ({step.kind}): \"{d.ObjectiveText}\"");
            ShotAsync($"{cur.name}_paso{lastStep}");
            idleSince = Time.time; idleFlagged = false;
            itemFlagged = false;
        }

        switch (step.kind)
        {
            case StepKind.SobrevivirOleadas:
            case StepKind.Resistir:
                wantHunt = true;
                break;
            case StepKind.Recolectar:
                if (d.CountOf(step.eventId) >= step.amount) { wantHunt = true; break; }   // solo faltan los infectados de la oleada
                objectiveItem = FindInteractable(step.eventId);
                if (objectiveItem) { objectiveLabel = objectiveItem.GetType().Name; break; }
                var pick = FindObjectsByType<ObjectivePickup>(FindObjectsSortMode.None).FirstOrDefault(o => o.isActiveAndEnabled && o.id == step.eventId);
                if (pick) { objectiveGoal = pick.transform.position; objectiveLabel = "objetivo " + step.eventId; }
                break;
            case StepKind.LlegarA:
                var exit = d.exitZone ? d.exitZone : FindFirstObjectByType<ExitZone>();
                if (exit)
                {
                    var c = exit.GetComponent<Collider>();
                    objectiveGoal = c ? c.bounds.center : exit.transform.position;
                    objectiveLabel = "salida";
                }
                break;
            case StepKind.DerrotarJefe:
                wantHunt = true;
                if (boss && !boss.IsDead && !boss.IsActive) { objectiveGoal = boss.transform.position; objectiveLabel = "arena del jefe"; }
                break;
        }

        bool hasHint = TryDirectorTarget(out Vector3 hint);
        if (hasHint && !objectiveItem && !objectiveGoal.HasValue && !wantHunt) { objectiveGoal = hint; objectiveLabel = "objetivo de LevelDirector"; }

        // Sin nada que perseguir durante mucho tiempo: el paso no ofrece ninguna pista jugable.
        bool busy = objectiveItem || objectiveGoal.HasValue || alive.Count > 0;
        bool waiting = step.kind == StepKind.SobrevivirOleadas || step.kind == StepKind.Resistir || wantHunt;
        if (busy || waiting) idleSince = Time.time;
        else if (!idleFlagged && Time.time - idleSince > 30f)
        {
            idleFlagged = true;
            Falla($"el paso {d.CurrentStep} ({step.kind}, {step.eventId}) no tiene ningún objeto ni meta alcanzable");
        }
    }

    Interactable FindInteractable(string eventId)
    {
        string id = (eventId ?? "").ToLowerInvariant();
        Interactable best = null;
        float bestD = float.MaxValue;
        foreach (var it in FindObjectsByType<Interactable>(FindObjectsSortMode.None))
        {
            if (!it.isActiveAndEnabled) continue;
            bool match = (id.Contains("generador") && it is Generator g && !g.IsOn)
                      || (id.Contains("llaves") && it is CarKeys)
                      || (id.Contains("tarjeta") && it is Keycard)
                      || (id.Contains("puerta") && it is Door door && !door.IsOpen && !string.IsNullOrEmpty(door.requiredKey))
                      || (id.StartsWith("arma_") && it is WeaponPickup w && id == "arma_" + w.type.ToString().ToLowerInvariant());
            if (!match) continue;
            float d = Vector3.Distance(it.transform.position, player.position);
            if (d < bestD) { bestD = d; best = it; }
        }
        return best;
    }

    // HasObjectiveTarget / ObjectiveTargetPosition de LevelDirector, si ya existen (propiedad o campo).
    static bool TryDirectorTarget(out Vector3 position)
    {
        position = Vector3.zero;
        var d = LevelDirector.Instance;
        if (!d) return false;
        if (!directorMembersResolved)
        {
            directorMembersResolved = true;
            var flags = BindingFlags.Public | BindingFlags.Instance;
            hasTargetMember = (MemberInfo)typeof(LevelDirector).GetProperty("HasObjectiveTarget", flags) ?? typeof(LevelDirector).GetField("HasObjectiveTarget", flags);
            targetPosMember = (MemberInfo)typeof(LevelDirector).GetProperty("ObjectiveTargetPosition", flags) ?? typeof(LevelDirector).GetField("ObjectiveTargetPosition", flags);
        }
        if (hasTargetMember == null || targetPosMember == null) return false;
        if (!(ReadMember(hasTargetMember, d) is bool has) || !has) return false;
        if (!(ReadMember(targetPosMember, d) is Vector3 p)) return false;
        position = p;
        return true;
    }

    static object ReadMember(MemberInfo m, object o) => m is PropertyInfo prop ? prop.GetValue(o) : ((FieldInfo)m).GetValue(o);

    // ------------------------------------------------------------------ Elegir blanco

    void SelectTarget()
    {
        var oldZ = tz; var oldB = tb;
        Vector3 eye = cam.transform.position;
        bool bossFight = stepKind == StepKind.DerrotarJefe && boss && boss.IsActive;

        Zombie_Controller bestVisible = null, nearest = null;
        float bestVisibleD = float.MaxValue, nearestD = float.MaxValue;
        foreach (var z in alive)
        {
            if (!z || z.IsDead || !z.isActiveAndEnabled) continue;
            float d = Vector3.Distance(z.transform.position, player.position);
            if (d < nearestD) { nearestD = d; nearest = z; }
            if (d >= bestVisibleD || d > 100f) continue;
            if (CanSee(z, BodyPoint(z), eye)) { bestVisibleD = d; bestVisible = z; }
        }
        // No cambia de blanco por poco: una persona termina con el que ya está apuntando.
        if (tz && !tz.IsDead && tz.isActiveAndEnabled && tz != bestVisible && bestVisible)
        {
            float d = Vector3.Distance(tz.transform.position, player.position);
            if (d < bestVisibleD + 4f && CanSee(tz, BodyPoint(tz), eye)) { bestVisible = tz; bestVisibleD = d; }
        }

        tz = null; tb = null; targetLOS = false;
        if (bossFight)
        {
            Vector3 bp = BossBodyPoint(boss);
            bool bossVisible = CanSeeBoss(boss, bp, eye);
            // Radio de la Dra. Sosa: primero los corredores, luego él.
            if (bestVisible && bestVisibleD < 12f) { tz = bestVisible; targetLOS = true; }
            else if (bossVisible) { tb = boss; targetLOS = boss.State != BossController.BossState.Dormido; }
            else if (bestVisible) { tz = bestVisible; targetLOS = true; }
            else tb = boss;
        }
        else if (bestVisible) { tz = bestVisible; targetLOS = true; }
        else if (nearest) tz = nearest;

        if (tz != oldZ || tb != oldB)
        {
            reactionUntil = Time.time + Mathf.Lerp(0.15f, 0.35f, (float)rng.NextDouble());
            nextErrorResample = 0f;
            burstUntil = 0f;
            CacheTargetColliders();
        }
    }

    void UpdateTargetDistance()
    {
        if (tz && (tz.IsDead || !tz.isActiveAndEnabled)) { tz = null; targetLOS = false; nextTargetPick = 0f; }
        if (tb && !tb.IsActive) { tb = null; targetLOS = false; nextTargetPick = 0f; }
        Vector3 t = tz ? tz.transform.position : tb ? tb.transform.position : player.position;
        tDist = tz || tb ? Flat(t - player.position).magnitude : float.MaxValue;
    }

    void CacheTargetColliders()
    {
        tHead = null; tBody = null;
        if (tz)
        {
            foreach (var hb in tz.GetComponentsInChildren<Zombie_Hitbox>())
            {
                var c = hb.GetComponent<Collider>();
                if (!c) continue;
                if (hb.IsHead) tHead = c;
                else if (!tBody || Volume(c) > Volume(tBody)) tBody = c;
            }
        }
        else if (tb)
        {
            foreach (var hb in tb.GetComponentsInChildren<BossHitbox>())
            {
                var c = hb.GetComponent<Collider>();
                if (!c) continue;
                if (hb.isHead) tHead = c;
                else if (!tBody || Volume(c) > Volume(tBody)) tBody = c;
            }
        }
    }

    static float Volume(Collider c) { var s = c.bounds.size; return s.x * s.y * s.z; }

    Vector3 BodyPoint(Zombie_Controller z)
    {
        if (z == tz && tBody && tBody.enabled) return tBody.bounds.center;
        float height = z.agent ? z.agent.height * z.transform.lossyScale.y : 1.8f;
        return z.transform.position + Vector3.up * height * 0.6f;
    }

    Vector3 BossBodyPoint(BossController b)
    {
        if (b == tb && tBody && tBody.enabled) return tBody.bounds.center;
        return b.transform.position + Vector3.up * b.modelHeight * 0.55f;
    }

    Vector3 TargetPoint()
    {
        Collider c = wantHead && tHead && tHead.enabled ? tHead : tBody && tBody.enabled ? tBody : null;
        if (c) return c.bounds.center;
        if (tz) return BodyPoint(tz);
        if (tb) return BossBodyPoint(tb);
        return cam.transform.position + cam.transform.forward * 10f;
    }

    bool CanSee(Zombie_Controller z, Vector3 point, Vector3 eye)
    {
        Vector3 to = point - eye;
        float len = to.magnitude;
        if (len < 0.01f) return true;
        if (!FirstHit(eye, to / len, len + 1f, out RaycastHit h)) return false;
        return h.collider.GetComponentInParent<Zombie_Controller>() == z;
    }

    bool CanSeeBoss(BossController b, Vector3 point, Vector3 eye)
    {
        Vector3 to = point - eye;
        float len = to.magnitude;
        if (len < 0.01f) return true;
        if (!FirstHit(eye, to / len, len + 2f, out RaycastHit h)) return false;
        return h.collider.GetComponentInParent<BossController>() == b;
    }

    // El mismo filtro que Weapon.FindTarget: se ignoran el jugador y la barricada (se dispara por encima de ella).
    readonly RaycastHit[] rayBuffer = new RaycastHit[32];
    bool FirstHit(Vector3 origin, Vector3 dir, float range, out RaycastHit best)
    {
        best = default;
        var w = wm ? wm.CurrentWeapon : null;
        LayerMask mask = w ? w.hitMask : (LayerMask)Physics.DefaultRaycastLayers;
        int n = Physics.RaycastNonAlloc(origin, dir, rayBuffer, range, mask, QueryTriggerInteraction.Ignore);
        float bestD = float.MaxValue;
        for (int i = 0; i < n; i++)
        {
            var h = rayBuffer[i];
            if (h.distance >= bestD) continue;
            if (h.collider.GetComponentInParent<Object_Hitbox>() || h.collider.GetComponentInParent<FPS_PlayerController>()) continue;
            best = h; bestD = h.distance;
        }
        return bestD < float.MaxValue;
    }

    // ------------------------------------------------------------------ Mover

    void DecideMove()
    {
        bool barricade = Object_Hitbox.BarricadeStanding;

        if (FleeAcid()) return;
        if (stepKind == StepKind.DerrotarJefe && boss && !boss.IsDead && boss.IsActive)
        {
            bool charging = boss.State == BossController.BossState.CargaEmbestida || boss.State == BossController.BossState.Embestida;
            if (pickupGoal && !charging && (hp.Health < 45f || AllWeaponsEmpty()))
            {
                // Como una persona: con poca vida o sin balas va por el botiquín o la caja y sigue esquivando la embestida.
                Vector3 g = pickupGoal.transform.position;
                if (Time.time - pickupStart <= 25f) { WalkPath(g, 0.25f, "recogible " + pickupGoal.kind); return; }
                pickupBlacklist.Add(pickupGoal.GetInstanceID());
                pickupGoal = null;
            }
            else if (!charging) pickupGoal = null;
            BossMove();
            return;
        }
        if (MeleeApproach()) return;

        if ((tz || tb) && targetLOS && tDist < 3.5f && !barricade) { Retreat(TargetFlatPos()); return; }

        bool critical = hp.Health < 45f || AllWeaponsEmpty();
        if (pickupGoal && (tDist > 8f || critical))
        {
            Vector3 g = pickupGoal.transform.position;
            if (Time.time - pickupStart > 25f) { Note($"se descarta {pickupGoal.kind} en {g:0.0} tras 25 s, jugador en {player.position:0.0}"); pickupBlacklist.Add(pickupGoal.GetInstanceID()); pickupGoal = null; }
            else { WalkPath(g, 0.25f, "recogible " + pickupGoal.kind); return; }
        }

        if ((tz || tb) && targetLOS && tDist <= 12f)
        {
            if (!barricade) Strafe();
            return;
        }

        if (objectiveItem) { DoInteract(objectiveItem); return; }
        if (objectiveGoal.HasValue) { WalkPath(objectiveGoal.Value, 0.5f, objectiveLabel); return; }
        if (wantHunt && (tz || tb) && !targetLOS) WalkPath(TargetFlatPos(), 3f, "buscar infectados", true);
    }

    Vector3 TargetFlatPos() => tz ? tz.transform.position : tb ? tb.transform.position : player.position;

    bool FleeAcid()
    {
        foreach (var a in acid)
        {
            if (!a) continue;
            Vector3 away = Flat(player.position - a.transform.position);
            if (away.magnitude > a.radius + 1f) continue;
            ApplyMove(SafeDir(away.sqrMagnitude > 0.01f ? away : player.right), false);
            return true;
        }
        return false;
    }

    void Retreat(Vector3 from)
    {
        Vector3 away = Flat(player.position - from);
        ApplyMove(SafeDir(away.sqrMagnitude > 0.01f ? away : -player.forward), false);
    }

    void Strafe()
    {
        if (Time.time >= strafeUntil)
        {
            strafeUntil = Time.time + Mathf.Lerp(1.2f, 2.8f, (float)rng.NextDouble());
            strafeSide = rng.Next(2) == 0 ? -1 : 1;
        }
        Vector3 to = Flat(TargetFlatPos() - player.position);
        Vector3 s = Vector3.Cross(Vector3.up, to.sqrMagnitude > 0.01f ? to.normalized : player.forward) * strafeSide;
        ApplyMove(SafeDir(s), false);
    }

    // Si la dirección choca con el borde del NavMesh, prueba girándola.
    Vector3 SafeDir(Vector3 dir)
    {
        dir = Flat(dir).normalized;
        if (!NavMesh.SamplePosition(player.position, out NavMeshHit here, 2f, NavMesh.AllAreas)) return dir;
        foreach (float a in new[] { 0f, 45f, -45f, 90f, -90f, 135f, -135f, 180f })
        {
            Vector3 d = Quaternion.Euler(0f, a, 0f) * dir;
            if (!NavMesh.Raycast(here.position, here.position + d * 2.5f, out _, NavMesh.AllAreas)) return d;
        }
        return dir;
    }

    void ApplyMove(Vector3 dir, bool sprint)
    {
        dir = Flat(dir);
        if (dir.sqrMagnitude < 0.0001f) return;
        dir.Normalize();
        float f = Vector3.Dot(dir, player.forward), r = Vector3.Dot(dir, player.right);
        if (f > 0.38f) Hold(Key.W);
        if (f < -0.38f) Hold(Key.S);
        if (r > 0.38f) Hold(Key.D);
        if (r < -0.38f) Hold(Key.A);
        if (sprint && f > 0.5f) Hold(Key.LeftShift);
    }

    // Camina por el NavMesh con el CharacterController real, usando solo WASD. Detecta atascos y rodea.
    void WalkPath(Vector3 goal, float arrive, string label, bool movingGoal = false)
    {
        Vector3 p = player.position;
        if (label != walkLabel || (!movingGoal && (goal - walkGoal).sqrMagnitude > 4f)) ResetWalk(label, goal);
        walkGoal = goal;
        Vector3 flat = Flat(goal - p);
        if (flat.magnitude <= arrive) return;

        walkClock += dt;
        if (Time.time >= nextReplan) Replan(goal, label);

        // Al buscar infectados tras la barricada o la reja, el final de una ruta parcial es lo más cerca que se puede estar.
        if (movingGoal && hasPath && path.status == NavMeshPathStatus.PathPartial
            && Flat(path.corners[path.corners.Length - 1] - p).magnitude < 1.5f) return;

        if (pathLeft < bestLeft - 0.5f) { bestLeft = pathLeft; lastProgressClock = walkClock; }
        if (movingGoal && (p - walkAnchor).sqrMagnitude > 9f) { walkAnchor = p; lastProgressClock = walkClock; }
        if (walkClock - lastProgressClock > StuckSeconds) OnStuck(label, flat);

        Vector3 next = goal;
        Vector3 c = p + cc.center;
        bool straight = flat.magnitude < 8f && !Physics.SphereCast(c, cc.radius * 0.9f, flat.normalized, out _, flat.magnitude, ~0, QueryTriggerInteraction.Ignore);
        if (!straight && hasPath)
        {
            while (corner < path.corners.Length - 1 && Flat(path.corners[corner] - p).magnitude < 0.7f) corner++;
            if (corner < path.corners.Length) next = path.corners[corner];
        }

        Vector3 dir = Flat(next - p);
        if (dir.sqrMagnitude < 0.01f) dir = flat;
        if (sidestep > 0f) { dir = sideDir; sidestep -= dt; if (sidestep <= 0f) nextReplan = 0f; }

        bool free = !(tz || tb) || !targetLOS;
        ApplyMove(dir, free && pathLeft > 6f && sidestep <= 0f);
        if (free) lookPoint = new Vector3(next.x, cam.transform.position.y, next.z);

        // Atoramiento pequeño: empuja y no avanza. Se rodea de lado y, a veces, saltando.
        float moved = Flat(p - prevPos).magnitude;
        if (moved < pc.walkSpeed * dt * 0.2f)
        {
            microStuck += dt;
            if (microStuck > 0.5f)
            {
                if (Physics.SphereCast(c, cc.radius * 0.9f, dir.normalized, out RaycastHit hit, 1f, ~0, QueryTriggerInteraction.Ignore)) blockers.Add(hit.collider.name);
                sideDir = Quaternion.Euler(0f, 90f * side, 0f) * dir.normalized;
                side = -side;
                sidestep = 0.5f;
                microStuck = 0f;
                if (++microCount % 3 == 0) Tap(Key.Space);
            }
        }
        else microStuck = 0f;
    }

    void ResetWalk(string label, Vector3 goal)
    {
        walkLabel = label;
        walkGoal = goal;
        walkAnchor = player.position;
        walkClock = 0f;
        lastProgressClock = 0f;
        bestLeft = float.MaxValue;
        pathLeft = float.MaxValue;
        nextReplan = 0f;
        corner = 1;
        blockers.Clear();
    }

    void Replan(Vector3 goal, string label)
    {
        nextReplan = Time.time + 1f;
        corner = 1;
        hasPath = NavMesh.SamplePosition(player.position, out NavMeshHit a, 4f, NavMesh.AllAreas)
                  && NavMesh.SamplePosition(goal, out NavMeshHit b, 4f, NavMesh.AllAreas)
                  && NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path)
                  && path.status != NavMeshPathStatus.PathInvalid && path.corners.Length > 0;
        if (!hasPath) { pathLeft = Flat(goal - player.position).magnitude; return; }

        pathLeft = 0f;
        for (int i = 1; i < path.corners.Length; i++) pathLeft += Vector3.Distance(path.corners[i - 1], path.corners[i]);
        if (path.status == NavMeshPathStatus.PathPartial)
        {
            // Lo que falta en línea recta cuenta: la distancia de una ruta parcial no llega a la meta.
            pathLeft += Vector3.Distance(path.corners[path.corners.Length - 1], goal);
            if (partialLogged.Add(label)) Note($"camino parcial hacia {label} desde {player.position:0.0}");
        }
    }

    void OnStuck(string label, Vector3 flat)
    {
        cur.stuck++;
        lastProgressClock = walkClock;
        var around = string.Join(", ", blockers.Take(6));
        Falla($"atasco: {StuckSeconds:0} s sin avanzar hacia {label} {walkGoal:0.0} en {player.position:0.0}, faltan {pathLeft:0} m" + (around.Length > 0 ? $", chocó con: {around}" : ""));
        if (cur.stuck <= 6) ShotAsync("atasco_" + cur.stuck);

        if (pickupGoal && label.StartsWith("recogible")) { pickupBlacklist.Add(pickupGoal.GetInstanceID()); pickupGoal = null; }

        // Rodear: se marca el punto como bloqueado para que el NavMesh busque otra ruta, y se retrocede.
        plugs.RemoveAll(o => !o);
        if (plugs.Count < 4)
        {
            var plug = new GameObject("Bot_Desvio");
            plug.transform.position = player.position + flat.normalized * 1.2f;
            var o = plug.AddComponent<NavMeshObstacle>();
            o.shape = NavMeshObstacleShape.Capsule;
            o.radius = 0.8f; o.height = 3f; o.carving = true; o.carveOnlyStationary = false;
            plugs.Add(plug);
            Destroy(plug, 20f);
        }
        sideDir = Quaternion.Euler(0f, 150f * side, 0f) * flat.normalized;
        side = -side;
        sidestep = 1.5f;
        Tap(Key.Space);
        nextReplan = Time.time + 0.5f;
        bestLeft = float.MaxValue;
    }

    // ------------------------------------------------------------------ Interactuar con E (mirar y presionar, nada directo)

    void DoInteract(Interactable it)
    {
        if (it != interactItem)
        {
            interactItem = it;
            interactTimer = 0f;
            itemFlagged = false;
            nextNavGoal = 0f;
            interactHasGoal = false;
        }
        Bounds b = BoundsOf(it);
        Vector3 nearFlat = b.ClosestPoint(player.position);
        float flatDist = Flat(nearFlat - player.position).magnitude;

        // Si ya llegó al punto de la ruta se queda ahí y mira el objeto: la tecla E alcanza 2.5 m.
        bool atNavGoal = interactHasGoal && Flat(navGoal - player.position).magnitude <= 0.4f && flatDist <= 2.2f;
        if (flatDist > 1.7f && !atNavGoal)
        {
            if (Time.time >= nextNavGoal) { nextNavGoal = Time.time + 1.5f; navGoal = NavGoalFor(b); interactHasGoal = true; }
            WalkPath(navGoal, 0.4f, objectiveLabel);
            return;
        }

        // Ya está cerca: barre la mirada sobre el objeto hasta que aparezca el texto [E] (PressEIfPrompted presiona).
        interactTimer += dt;
        if (atNavGoal && sidestep <= 0f) ApplyMove(Flat(nearFlat - player.position), false); // se arrima: los ojos también cuentan en los 2.5 m
        Vector3 eye = cam.transform.position;
        interactPoint = Vector3.Lerp(b.ClosestPoint(eye), b.center, Mathf.PingPong(interactTimer * 0.6f, 1f));
        interactLook = true;
        if (interactTimer > 8f && Time.time >= nextJitter)
        {
            nextJitter = Time.time + 3f;
            sideDir = Quaternion.Euler(0f, 90f * side, 0f) * Flat(b.center - player.position).normalized;
            side = -side;
            sidestep = 0.5f;
        }
        if (sidestep > 0f) { ApplyMove(sideDir, false); sidestep -= dt; }
        if (interactTimer > 30f && !itemFlagged)
        {
            itemFlagged = true;
            Falla($"30 s frente a {it.GetType().Name} en {it.transform.position:0.0} sin poder usarlo con E (texto: \"{lastPrompt}\")");
            ShotAsync("sin_interaccion");
        }
    }

    static Bounds BoundsOf(Interactable it)
    {
        var cols = it.GetComponentsInChildren<Collider>();
        if (cols.Length == 0) return new Bounds(it.transform.position + Vector3.up * 0.5f, Vector3.one * 0.6f);
        Bounds b = cols[0].bounds;
        for (int i = 1; i < cols.Length; i++) b.Encapsulate(cols[i].bounds);
        return b;
    }

    // Punto del NavMesh desde donde alcanzar el objeto: el de ruta completa más corta.
    Vector3 NavGoalFor(Bounds b)
    {
        Vector3 best = b.center;
        float bestLen = float.MaxValue;
        if (!NavMesh.SamplePosition(player.position, out NavMeshHit from, 4f, NavMesh.AllAreas)) return best;
        float r = Mathf.Max(b.extents.x, b.extents.z) + 1.2f;
        var probe = new NavMeshPath();
        for (int i = -1; i < 8; i++)
        {
            Vector3 q = i < 0 ? b.ClosestPoint(player.position) : b.center + Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward * r;
            if (!NavMesh.SamplePosition(q, out NavMeshHit to, 2.5f, NavMesh.AllAreas)) continue;
            // Debe quedar al alcance de la tecla E: en objetos anchos (la reja) no sirve un punto al costado.
            if (Flat(b.ClosestPoint(to.position) - to.position).magnitude > 1.6f) continue;
            if (!NavMesh.CalculatePath(from.position, to.position, NavMesh.AllAreas, probe) || probe.status != NavMeshPathStatus.PathComplete) continue;
            float len = 0f;
            for (int k = 1; k < probe.corners.Length; k++) len += Vector3.Distance(probe.corners[k - 1], probe.corners[k]);
            if (len < bestLen) { bestLen = len; best = to.position; }
        }
        return best;
    }

    void PressEIfPrompted()
    {
        if (string.IsNullOrEmpty(lastPrompt) || !lastPrompt.Contains("[E]") || Time.time < nextEPress) return;
        nextEPress = Time.time + 0.6f;
        Tap(Key.E);
        cur.ePresses++;
        Log($"E: \"{lastPrompt}\"");
    }

    // ------------------------------------------------------------------ Recoger consumibles (se recogen al pisarlos)

    // Sin balas: deja constancia de qué cajas hay y si se puede llegar a ellas (para diagnosticar atorones).
    float nextEmptyLog;
    void LogEmptyState()
    {
        bool onMesh = NavMesh.SamplePosition(player.position, out NavMeshHit from, 4f, NavMesh.AllAreas);
        var sb = new System.Text.StringBuilder($"sin balas en {player.position:0.0}, navmesh {(onMesh ? from.position.ToString("0.0") : "no")}, meta {(pickupGoal ? pickupGoal.name : "ninguna")}, vivos {(Zombies_Manager.Instance ? Zombies_Manager.Instance.AliveCount : -1)}, cajas:");
        var probe = new NavMeshPath();
        foreach (var z in FindObjectsByType<Zombie_Controller>(FindObjectsSortMode.None))
            if (!z.IsDead) sb.Append($" zombie {z.type}@{z.transform.position:0.0} camino {(z.agent && z.agent.enabled ? z.agent.pathStatus.ToString() : "sin agente")};");
        foreach (var k in pickups)
        {
            if (!k) continue;
            bool sampled = NavMesh.SamplePosition(k.transform.position, out NavMeshHit to, 1.5f, NavMesh.AllAreas);
            bool path = onMesh && sampled && NavMesh.CalculatePath(from.position, to.position, NavMesh.AllAreas, probe);
            sb.Append($" {k.kind}@{k.transform.position:0.0} {(path ? probe.status.ToString() : "sin ruta")} lista negra {pickupBlacklist.Contains(k.GetInstanceID())};");
        }
        Log(sb.ToString());
    }

    void PickPickupGoal()
    {
        if (pickupGoal && !WantsPickup(pickupGoal)) pickupGoal = null;
        if (pickupGoal) return;

        Pickup best = null;
        float bestLen = float.MaxValue;
        var probe = new NavMeshPath();
        if (!NavMesh.SamplePosition(player.position, out NavMeshHit from, 4f, NavMesh.AllAreas)) return;
        foreach (var k in pickups)
        {
            if (!k || pickupBlacklist.Contains(k.GetInstanceID()) || !WantsPickup(k)) continue;
            float range = Critical(k) ? 45f : 14f;
            if (Vector3.Distance(k.transform.position, player.position) > range) continue;
            if (!NavMesh.SamplePosition(k.transform.position, out NavMeshHit to, 1.5f, NavMesh.AllAreas)) continue;
            if (!NavMesh.CalculatePath(from.position, to.position, NavMesh.AllAreas, probe) || probe.status != NavMeshPathStatus.PathComplete) continue;
            float len = 0f;
            for (int i = 1; i < probe.corners.Length; i++) len += Vector3.Distance(probe.corners[i - 1], probe.corners[i]);
            if (len > range * 1.5f || len >= bestLen) continue;
            bestLen = len; best = k;
        }
        if (best) { pickupGoal = best; pickupStart = Time.time; }
    }

    bool WantsPickup(Pickup k)
    {
        switch (k.kind)
        {
            case PickupKind.Botiquin: return hp.Health < hp.maxHealth - 5f;
            case PickupKind.Chaleco: return hp.Armor < hp.maxArmor - 5f;
            default:
                var w = wm.GetWeapon(k.ammoType);
                return w && w.Reserve < w.data.maxReserve;
        }
    }

    bool Critical(Pickup k)
    {
        if (k.kind == PickupKind.Botiquin) return hp.Health < 50f;
        if (k.kind == PickupKind.Municion)
        {
            var w = wm.GetWeapon(k.ammoType);
            return w && wm.IsUnlocked(k.ammoType) && w.Magazine + w.Reserve < w.FullMagazine;
        }
        return false;
    }

    // ------------------------------------------------------------------ Puntería y disparo

    // Mueve la mirada con delta de ratón: velocidad limitada y sin saltos, igual para el cuerpo (yaw) y la cámara (pitch).
    void AimDirection(Vector3 desired)
    {
        Vector3 f = cam.transform.forward;
        Vector3 ff = Flat(f), df = Flat(desired);
        if (ff.sqrMagnitude < 0.0001f || df.sqrMagnitude < 0.0001f) return;

        float yawErr = Vector3.SignedAngle(ff, df, Vector3.up);
        float pitchErr = -Mathf.Asin(Mathf.Clamp(desired.normalized.y, -1f, 1f)) * Mathf.Rad2Deg + Mathf.Asin(Mathf.Clamp(f.y, -1f, 1f)) * Mathf.Rad2Deg;

        float step = Mathf.Max(dt, 0.001f);
        float k = 1f - Mathf.Exp(-AimGain * step);
        float limit = aimSpeedDeg * step;
        float dy = Mathf.Clamp(yawErr * k, -limit, limit);
        float dp = Mathf.Clamp(pitchErr * k, -limit, limit);

        float degPerPx = Mathf.Max(0.0001f, pc.mouseSensitivity * GameSettings.Sensitivity);
        float pxY = -dp / degPerPx;
        if (GameSettings.InvertY) pxY = -pxY;
        pendingDelta += new Vector2(dy / degPerPx, pxY);
    }

    void DecideAimAndFire()
    {
        Vector3 eye = cam.transform.position;
        bool enemyClose = (tz || tb) && targetLOS && tDist < 6f;

        if (interactLook && !enemyClose) { AimDirection((interactPoint - eye).normalized); return; }

        if ((tz || tb) && targetLOS)
        {
            if (Time.time >= nextErrorResample)
            {
                nextErrorResample = Time.time + 0.35f;
                float sigma = aimErrorDeg * errScale;
                aimOffset = new Vector2(Gauss() * sigma, Gauss() * sigma);
                bool stunned = tb && tb.State == BossController.BossState.Aturdido;
                wantHead = rng.NextDouble() < (stunned ? 0.7 : 0.18);
            }
            Vector3 dir = (TargetPoint() - eye).normalized;
            Vector3 aim = Quaternion.AngleAxis(aimOffset.x, cam.transform.up) * Quaternion.AngleAxis(aimOffset.y, cam.transform.right) * dir;
            AimDirection(aim);
            Fire(aim);
            return;
        }

        if (tz || tb)
        {
            Vector3 t = TargetFlatPos() + Vector3.up * 1.2f;
            if (lookPoint.HasValue && Flat(t - eye).magnitude > 25f) AimDirection((lookPoint.Value - eye).normalized);
            else AimDirection((t - eye).normalized);
            return;
        }
        if (lookPoint.HasValue) AimDirection((lookPoint.Value - eye).normalized);
    }

    void Fire(Vector3 aim)
    {
        var w = wm.CurrentWeapon;
        if (!w) return;
        bool rifle = w.data.automatic;
        if (rifle && tDist > 14f) { rightHold = true; cur.zoomSeconds += dt; }

        if (holdFire || Time.time < reactionUntil || wm.IsReloading || wm.IsSwitching || w.Magazine <= 0 || tDist > w.data.range) return;
        float off = Vector3.Angle(cam.transform.forward, aim);

        if (rifle)
        {
            // Ráfagas cortas con clic mantenido: el rifle es automático.
            if (Time.time < burstPause) return;
            if (Time.time >= burstUntil)
            {
                if (off > 2.5f) return;
                burstUntil = Time.time + Mathf.Lerp(0.35f, 0.9f, (float)rng.NextDouble());
            }
            leftHold = true;
            if (Time.time + dt >= burstUntil) burstPause = burstUntil + Mathf.Lerp(0.12f, 0.3f, (float)rng.NextDouble());
            return;
        }
        if (off < 1.2f && w.IsReadyToFire && !leftDownLast) leftTap = true;
    }

    // Busca acercarse a ~60 % (GDD §18) mirando los últimos disparos: la precisión queda cerca de la del GDD y
    // los datos de munición son comparables. El factor final se escribe en el reporte.
    void AdaptAccuracy()
    {
        if (targetAccuracy <= 0f || windowShots < 12) return;
        float acc = Mathf.Clamp01((float)windowHits / windowShots);
        if (acc > targetAccuracy + 0.05f) errScale = Mathf.Min(errScale * 1.15f, 4f);
        else if (acc < targetAccuracy - 0.05f) errScale = Mathf.Max(errScale / 1.15f, 0.2f);
        windowShots = 0; windowHits = 0;
    }

    float Gauss()
    {
        double u1 = 1.0 - rng.NextDouble(), u2 = rng.NextDouble();
        float g = (float)(System.Math.Sqrt(-2.0 * System.Math.Log(u1)) * System.Math.Cos(2.0 * System.Math.PI * u2));
        return Mathf.Clamp(g, -3f, 3f);
    }

    // ------------------------------------------------------------------ Armas

    bool HasAmmo(WeaponType t)
    {
        var w = wm.GetWeapon(t);
        return w && wm.IsUnlocked(t) && w.Magazine + w.Reserve > 0;
    }

    bool AllWeaponsEmpty() => !HasAmmo(WeaponType.Pistola) && !HasAmmo(WeaponType.Escopeta) && !HasAmmo(WeaponType.Rifle);

    WeaponType ChooseWeapon()
    {
        bool hasP = HasAmmo(WeaponType.Pistola), hasS = HasAmmo(WeaponType.Escopeta), hasR = HasAmmo(WeaponType.Rifle);
        bool big = tb || (tz && tz.type == ZombieType.Tanque);
        float d = tDist;
        if (hasS && d <= (big ? 8f : 11f)) return WeaponType.Escopeta; // de cerca rinde más y reparte el uso de las armas
        if (hasR)
        {
            var r = wm.GetWeapon(WeaponType.Rifle);
            if (big || d > 18f || !hasP || r.Magazine + r.Reserve > 0.3f * r.FullMagazine + 20) return WeaponType.Rifle;
        }
        if (hasP) return WeaponType.Pistola;
        if (hasR) return WeaponType.Rifle;
        if (hasS && d <= 18f) return WeaponType.Escopeta;
        return wm.Current;
    }

    void ManageWeapons()
    {
        var w = wm.CurrentWeapon;
        if (!w) return;
        bool fighting = (tz || tb) && targetLOS;

        if (fighting && !wm.IsSwitching && Time.time >= nextSwitch)
        {
            var want = ChooseWeapon();
            if (want != wm.Current && wm.IsUnlocked(want))
            {
                nextSwitch = Time.time + 1.2f;
                keySwitchTo = want;
                keySwitchPending = true;
                Tap(want == WeaponType.Pistola ? Key.Digit1 : want == WeaponType.Escopeta ? Key.Digit2 : Key.Digit3);
                return;
            }
        }

        if (wm.IsReloading || wm.IsSwitching || Time.time < nextReload || !w.CanReload) return;
        bool empty = w.Magazine <= 0;
        bool topUp = !fighting && w.Magazine < w.FullMagazine * 0.5f;
        if (empty || topUp)
        {
            nextReload = Time.time + 1f;
            Tap(Key.R);
        }
    }

    // ------------------------------------------------------------------ Golpe (V)

    void UseMelee()
    {
        if (!(tz || tb) || !melee || !melee.IsReady) return;
        var w = wm.CurrentWeapon;
        bool noBullets = !w || w.Magazine <= 0;
        bool needsProof = cur.meleeHits == 0;
        // 1.5 m de alcance medidos desde la cámara: por la altura, en el suelo son unos 1.4 m. El jefe es más ancho.
        if (tDist <= (tb ? 3f : 1.4f) && (noBullets || wm.IsReloading || (needsProof && !tb) || AllWeaponsEmpty())) Tap(Key.V);
    }

    // Sin balas se va a golpes; además una vez por nivel se acerca a un zombie común para comprobar que el golpe conecta.
    bool MeleeApproach()
    {
        if (!tz || tz.type == ZombieType.Tanque || Object_Hitbox.BarricadeStanding) return false;
        bool proof = cur.meleeHits == 0 && hp.Health > 55f && tDist < 10f && targetLOS;
        // Como una persona: sin balas va por la caja que tenga a la mano; solo se lanza a golpes contra quien ve y no hay caja.
        bool forced = AllWeaponsEmpty() && targetLOS && (!pickupGoal || tDist < 3f);
        if (!proof && !forced) return false;
        holdFire = proof && !forced;
        if (tDist > 1.0f) ApplyMove(Flat(tz.transform.position - player.position), false);
        return true;
    }

    // ------------------------------------------------------------------ Salto (Espacio)

    void TryJump()
    {
        if (cur.jumps > 0 || jumpPending || Time.time < nextJumpTry || !cc.isGrounded) return;
        if ((tz || tb) && targetLOS && tDist < 6f) return;
        nextJumpTry = Time.time + 6f;
        jumpPending = true;
        jumpY = player.position.y;
        jumpCheckUntil = Time.time + 0.7f;
        Tap(Key.Space);
    }

    void TrackJump()
    {
        if (!jumpPending) return;
        if (player.position.y - jumpY > 0.3f)
        {
            jumpPending = false;
            cur.jumps++;
            Log($"salto comprobado en {player.position:0.0}");
        }
        else if (Time.time > jumpCheckUntil) jumpPending = false;
    }

    // ------------------------------------------------------------------ Dejarse matar para probar la derrota

    void UpdatePassive()
    {
        if (passive)
        {
            if (Time.time - passiveSince > 90f)
            {
                passive = false;
                Note("SIN EVIDENCIA: estuvo 90 s quieto sin que nadie lo matara");
                forcedDeathDone = true;
                bossDeathTested = true;
            }
            return;
        }
        if (!forcedDeaths) return;
        var d = LevelDirector.Instance;
        // Nivel 2, ya con un generador activo: prueba el reintento con un arma recogida después del checkpoint.
        bool generatorDeath = !forcedDeathDone && !naturalDeathSeen && d && d.CountOf("generador") >= 1 && alive.Count >= 3;
        // Jefe en fase 2 o más: prueba que vuelve a dormir, sin barra y que la arena lo despierta otra vez.
        bool bossDeath = !bossDeathTested && boss && boss.IsActive && boss.Phase >= 2;
        if (generatorDeath || bossDeath)
        {
            passive = true;
            passiveSince = Time.time;
            Log(bossDeath ? "se deja matar por el jefe para probar el reintento" : "se deja matar en el Nivel 2 para probar el reintento");
        }
    }

    // ------------------------------------------------------------------ Jefe: registro y pelea real

    void TrackBoss()
    {
        if (!boss) return;
        var s = boss.State;
        cur.hadBoss = true;
        bool active = boss.IsActive;

        if (active && !bossWasActive)
        {
            if (cur.bossFirstActive < 0f) cur.bossFirstActive = Time.time;
            lastBossDamage = Time.time;
            lastBossHealth = boss.Health;
            bossNoDamageFlagged = false;
            lastBossState = s;
            Log($"jefe despierto: {boss.Health:0}/{boss.MaxHealth:0}, fase {boss.Phase}, a {Vector3.Distance(player.position, boss.transform.position):0} m");
            ShotAsync("jefe_despierto");
        }
        bossWasActive = active;

        // Dormido al alcance de la arena en su paso: el disparador debió despertarlo.
        if (!active && !boss.IsDead && stepKind == StepKind.DerrotarJefe)
        {
            var trigger = FindFirstObjectByType<BossArenaTrigger>();
            float d = trigger ? Flat(trigger.transform.position - player.position).magnitude : float.MaxValue;
            if (trigger && d < trigger.radius - 1f)
            {
                if (bossNearSince < 0f) bossNearSince = Time.time;
                if (!bossArenaFlagged && Time.time - bossNearSince > 10f)
                {
                    bossArenaFlagged = true;
                    Falla("el jugador está dentro de la arena y el jefe no despierta");
                }
            }
            else bossNearSince = -1f;
        }

        if (!active) return;
        cur.bossSeconds += dt;

        if (s != lastBossState)
        {
            if (s == BossController.BossState.Embestida)
            {
                cur.charges++;
                Log($"jefe: embestida #{cur.charges} a {Vector3.Distance(player.position, boss.transform.position):0} m");
                if (cur.charges == 1) ShotAsync("jefe_embestida");
            }
            else if (s == BossController.BossState.Aturdido)
            {
                cur.stuns++;
                if (lastBossState == BossController.BossState.Embestida) cur.pillarHits++;
                Log($"jefe: aturdido #{cur.stuns} (venía de {lastBossState})");
                if (cur.stuns == 1) ShotAsync("jefe_aturdido");
            }
            else if (s == BossController.BossState.Invoca)
            {
                cur.summons++;
                Log($"jefe: invocación #{cur.summons}");
                if (cur.summons == 1) ShotAsync("jefe_invoca");
            }
            lastBossState = s;
        }

        if (boss.Phase != lastBossPhase)
        {
            cur.phaseChanges++;
            cur.maxPhase = Mathf.Max(cur.maxPhase, boss.Phase);
            Log($"jefe: fase {lastBossPhase} → {boss.Phase} con {boss.Health:0}/{boss.MaxHealth:0}, {Time.time - cur.bossFirstActive:0} s de pelea");
            ShotAsync("jefe_fase" + boss.Phase);
            lastBossPhase = boss.Phase;
        }

        if (boss.Health < lastBossHealth - 0.01f) { lastBossDamage = Time.time; bossNoDamageFlagged = false; }
        lastBossHealth = boss.Health;
        if (!bossNoDamageFlagged && Time.time - lastBossDamage > BossNoDamageSeconds)
        {
            bossNoDamageFlagged = true;
            Falla($"el jefe lleva {BossNoDamageSeconds / 60f:0} min sin recibir daño (estado {s}, vida {boss.Health:0}, a {Vector3.Distance(player.position, boss.transform.position):0} m)");
            ShotAsync("jefe_sin_danio");
        }
    }

    void BossMove()
    {
        var s = boss.State;
        Vector3 toBoss = Flat(boss.transform.position - player.position);
        float d = toBoss.magnitude;

        // Los corredores que ya están encima van primero.
        if (tz && targetLOS && tDist < 3.5f) { Retreat(tz.transform.position); return; }

        // En posición tras el pilar: quieto, porque la embestida toma su dirección al arrancar y debe rozarlo.
        Vector3 bait = Vector3.zero;
        bool baiting = cur.stuns < 2 && TryPillarBait(out bait);
        bool inPosition = baiting && Flat(bait - player.position).magnitude < 2f;
        if (inPosition && (s == BossController.BossState.CargaEmbestida || s == BossController.BossState.Embestida)) return;

        if (s == BossController.BossState.CargaEmbestida || s == BossController.BossState.Embestida)
        {
            // Telegrafía: sin pilar de por medio, esquiva de lado.
            Vector3 lateral = Vector3.Cross(Vector3.up, toBoss.normalized) * strafeSide;
            ApplyMove(SafeDir(lateral), false);
            return;
        }
        if (s == BossController.BossState.PreparaGolpe || d < 5.5f) { Retreat(boss.transform.position); return; }
        if (s == BossController.BossState.Aturdido)
        {
            if (d > 15f) WalkPath(boss.transform.position, 12f, "jefe aturdido", true);
            return;
        }
        if (s == BossController.BossState.Persigue && baiting)
        {
            WalkPath(bait, 1f, "cebo de pilar", true);
            return;
        }
        if (d > 18f) { WalkPath(boss.transform.position, 14f, "acercarse al jefe", true); return; }
        if (d < 9f) { Retreat(boss.transform.position); return; }
        if ((tz || tb) && targetLOS) Strafe();
        else WalkPath(boss.transform.position, 10f, "buscar al jefe", true);
    }

    // Se coloca casi detrás de un pilar, de modo que la línea hacia el jefe pase rozándolo: queda línea de vista para que
    // embista (BossController.HasLineOfSight) y la embestida pasa a menos de pillarCheckRadius. Es lo que aconseja la radio.
    bool TryPillarBait(out Vector3 spot)
    {
        spot = Vector3.zero;
        float best = float.MaxValue;
        foreach (var pillar in pillars)
        {
            if (!pillar) continue;
            var c = pillar.GetComponentInChildren<Collider>();
            Vector3 pc0 = c ? c.bounds.center : pillar.transform.position;
            float half = c ? Mathf.Max(c.bounds.extents.x, c.bounds.extents.z) : 0.8f;
            Vector3 fromBoss = Flat(pc0 - boss.transform.position);
            float dist = fromBoss.magnitude;
            if (dist < 4f || dist > 16f) continue;
            Vector3 dir = fromBoss / dist;
            Vector3 side2 = Vector3.Cross(Vector3.up, dir);
            foreach (int sign in new[] { 1, -1 })
            {
                // La línea converge hacia el jefe: para rozar el pilar a "graze" hay que abrirse más en el punto del jugador.
                float graze = Mathf.Min(0.4f, boss.pillarCheckRadius * 0.5f);
                float offset = (half + graze) * (dist + 4f) / dist;
                Vector3 q = pc0 + dir * 4f + side2 * (sign * offset);
                float dq = Flat(q - boss.transform.position).magnitude;
                if (dq < boss.chargeMinRange + 1f || dq > boss.chargeMaxRange - 1f) continue;
                if (!NavMesh.SamplePosition(q, out NavMeshHit hit, 1f, NavMesh.AllAreas)) continue;
                float cost = Flat(hit.position - player.position).magnitude;
                if (cost < best) { best = cost; spot = hit.position; }
            }
        }
        return best < float.MaxValue;
    }

    // ------------------------------------------------------------------ Fin y reporte

    IEnumerator Finish()
    {
        if (finishing) yield break;
        finishing = true;
        Time.timeScale = 1f;
        if (cur != null) CloseLevel(abortReason.Length > 0 ? abortReason : "sin terminar");
        CheckCampaignCoverage();
        yield return new WaitForSecondsRealtime(1f);
        finished = true;
        WriteReport();
        int code = fallas + errors == 0 ? 0 : 2;
        Log($"FIN. {fallas} fallas, {errors} errores");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.Exit(code);
#else
        Application.Quit(code);
#endif
    }

    void CheckCampaignCoverage()
    {
        if (!campaignWon)
        {
            Falla("la campaña no llegó a la victoria" + (abortReason.Length > 0 ? $" ({abortReason})" : ""));
            return;
        }
        int[] hits = new int[3];
        foreach (var l in levels) for (int i = 0; i < 3; i++) hits[i] += l.weaponHits[i];
        for (int i = 0; i < 3; i++)
            if (hits[i] == 0) Falla($"{(WeaponType)i}: ningún disparo acertó en toda la campaña");
        if (levels.Sum(l => l.meleeHits) == 0) Falla("el golpe V nunca conectó con un enemigo");
        if (levels.Sum(l => l.reloads) == 0) Falla("no hubo ninguna recarga");
        if (levels.Sum(l => l.switches) == 0) Falla("no hubo ningún cambio de arma");
        if (levels.Sum(l => l.ePresses) == 0) Falla("la tecla E nunca se usó");
    }

    static int Count(Dictionary<string, int> d, string k) => d.TryGetValue(k, out int n) ? n : 0;
    static string Pct(float v) => $"{Mathf.RoundToInt(v * 100f)} %";

    void WriteReport()
    {
        if (string.IsNullOrEmpty(outDir)) return;
        var r = new StringBuilder();
        r.AppendLine("NIGHT SHIFT · REPORTE DEL BOT DE PRUEBA");
        r.AppendLine("AVISO: un bot NO sustituye a personas. Demuestra que las mecánicas funcionan con entrada simulada y da datos de balance");
        r.AppendLine("de un jugador artificial; no mide comodidad, orientación, dificultad sentida ni diversión. La prueba con jugadores sigue pendiente.");
        r.AppendLine();
        r.AppendLine($"Estado: {(finished ? "terminada" : finishing ? "cerrando" : "en curso")}{(abortReason.Length > 0 ? $" · motivo de cierre: {abortReason}" : "")}");
        r.AppendLine($"Campaña ganada: {(campaignWon ? "sí" : "no")}");
        r.AppendLine($"Dificultad {difficulty} · semilla {seed} · velocidad ×{speed} · tiempo real {Time.realtimeSinceStartup - runStart:0} s");
        r.AppendLine($"Plataforma {Application.platform} · batch {Application.isBatchMode} · {SystemInfo.graphicsDeviceName} · {Screen.width}x{Screen.height}");
        r.AppendLine($"Puntería: sigma {aimErrorDeg}° × factor final {errScale:0.00}, velocidad máx. {aimSpeedDeg}°/s, precisión buscada {Pct(targetAccuracy)} (GDD §18)");
        r.AppendLine("Duraciones en tiempo de juego. Con velocidad distinta de 1, los FPS y el tiempo real no son comparables.");
        r.AppendLine();

        foreach (var l in levels) AppendLevel(r, l);

        r.AppendLine("=== Cobertura de mecánicas (toda la corrida) ===");
        int[] sh = new int[3], ht = new int[3], kw = new int[3];
        foreach (var l in levels) for (int i = 0; i < 3; i++) { sh[i] += l.shots[i]; ht[i] += l.weaponHits[i]; kw[i] += l.killsByWeapon[i]; }
        for (int i = 0; i < 3; i++) r.AppendLine($"Disparo con {(WeaponType)i}: {sh[i]} disparos, {ht[i]} aciertos, {kw[i]} bajas");
        r.AppendLine($"Golpe V: {levels.Sum(l => l.meleeSwings)} golpes, {levels.Sum(l => l.meleeHits)} conectaron");
        r.AppendLine($"Salto: {levels.Sum(l => l.jumps)} · Recargas: {levels.Sum(l => l.reloads)} · Cambios de arma: {levels.Sum(l => l.switches)} · Tecla E: {levels.Sum(l => l.ePresses)} · Zoom del rifle: {levels.Sum(l => l.zoomSeconds):0} s");
        r.AppendLine($"Recogidos: botiquín {levels.Sum(l => Count(l.pickups, "botiquin"))}, chaleco {levels.Sum(l => Count(l.pickups, "chaleco"))}, munición {levels.Sum(l => Count(l.pickups, "municion"))}, arma {levels.Sum(l => Count(l.pickups, "arma"))}, tarjeta {levels.Sum(l => Count(l.pickups, "tarjeta"))}, llaves {levels.Sum(l => Count(l.pickups, "llaves"))}");
        r.AppendLine($"Muertes: {levels.Sum(l => l.deaths)} ({levels.Sum(l => l.forcedDeaths)} a propósito) · Reintentos: {levels.Sum(l => l.retries)}");
        r.AppendLine($"Jefe: {levels.Sum(l => l.charges)} embestidas, {levels.Sum(l => l.pillarHits)} choques con pilar, {levels.Sum(l => l.stuns)} aturdidos, {levels.Sum(l => l.summons)} invocaciones, {levels.Sum(l => l.pools)} charcos, {levels.Sum(l => l.phaseChanges)} cambios de fase");
        r.AppendLine();

        r.AppendLine($"Animaciones vistas: {string.Join(", ", seenClips)}");
        r.AppendLine($"Muestras con avisos del HUD encimados: {overlappedNotices}");
        r.AppendLine($"Muestras de zombies sobre una rampa: {zombiesOnRamp} · debajo de una rampa: {zombiesUnderRamp}");
        r.AppendLine();

        r.AppendLine($"=== Fallas ({fallas}) ===");
        foreach (var f in fallaLines) r.AppendLine("FALLA " + f);
        r.AppendLine();
        r.AppendLine($"=== Errores y excepciones del log ({errors}) ===");
        foreach (var e in errorLines.OrderByDescending(e => e.Value).Take(40)) r.AppendLine($"×{e.Value} {e.Key}");
        r.AppendLine();
        r.AppendLine($"RESULTADO: {fallas} fallas, {errors} errores");

        try
        {
            File.WriteAllText(Path.Combine(outDir, "bot_report.txt"), r.ToString());
            File.WriteAllText(Path.Combine(outDir, "bot_log.txt"), eventLog.ToString());
        }
        catch (IOException e) { Debug.LogWarning("[BOT] no se pudo escribir el reporte: " + e.Message); }
    }

    void AppendLevel(StringBuilder r, LevelStats l)
    {
        bool open = l == cur;
        float dur = open ? Time.time - l.gameStart : l.duration;
        int totalShots = l.shots.Sum();
        r.AppendLine($"=== {l.name} ===");
        r.AppendLine($"Resultado: {(open ? "en curso" : l.endNote)}{(l.completed ? " [completado]" : "")}");
        r.AppendLine($"Duración: {GameStats.FormatTime(dur)} ({dur:0} s)");
        r.AppendLine($"Muertes: {l.deaths} ({l.forcedDeaths} a propósito) · Reintentos usados: {l.retries}/{maxRetries}");
        r.AppendLine($"Disparos: {totalShots} · Aciertos: {l.hits} · Precisión: {(totalShots > 0 ? Pct(Mathf.Clamp01((float)l.hits / totalShots)) : "n/d")}");
        r.AppendLine($"Bajas: {l.kills} (caminante {l.killsByType[0]}, corredor {l.killsByType[1]}, tanque {l.killsByType[2]}, jefe {l.killsByType[3]})");
        r.AppendLine($"Disparos a la cabeza: {l.headHits} impactos · Bajas con el último impacto en la cabeza: {l.headKills}");
        for (int i = 0; i < 3; i++)
        {
            int avail = l.startAmmo[i] + l.gained[i] + l.refunded[i];
            if (l.shots[i] == 0 && avail == 0 && !l.unlocked[i]) continue;
            string use = totalShots > 0 ? Pct((float)l.shots[i] / totalShots) : "0 %";
            string consumption = avail > 0 ? Pct(Mathf.Clamp01((float)l.shots[i] / avail)) : "n/d";
            string end = l.maxAmmo[i] > 0 ? Pct((float)(l.endMag[i] + l.endReserve[i]) / l.maxAmmo[i]) : "n/d";
            r.AppendLine($"  {(WeaponType)i}: uso {use}, {l.shots[i]} disparos, {l.weaponHits[i]} aciertos, {l.killsByWeapon[i]} bajas, consumo {consumption} de {avail} balas (inicio {l.startAmmo[i]}, recibidas {l.gained[i]}, por checkpoint {l.refunded[i]}), al terminar {l.endMag[i]}+{l.endReserve[i]} = {end} del máximo");
        }
        r.AppendLine($"Sin munición en ningún arma: {l.noAmmoSeconds:0} s · Gatillo en vacío: {l.dryFires}");
        r.AppendLine($"Golpes V: {l.meleeSwings} ({l.meleeHits} conectaron) · Saltos: {l.jumps} · Recargas: {l.reloads} · Cambios de arma: {l.switches} · E: {l.ePresses} · Zoom: {l.zoomSeconds:0} s");
        r.AppendLine($"Recogidos: {(l.pickups.Count > 0 ? string.Join(", ", l.pickups.Select(p => $"{p.Key} {p.Value}")) : "nada")} · Usados: {(l.interacted.Count > 0 ? string.Join(", ", l.interacted.Select(p => $"{p.Key} {p.Value}")) : "nada")}");
        r.AppendLine($"Generadores activados sin rifle: {l.gensNoRifle} · Atascos: {l.stuck} · Zombies vivos sin moverse >{FrozenZombieSeconds:0} s: {l.frozen}");
        r.AppendLine($"FPS promedio: {(l.fpsTime > 0f ? (l.fpsFrames / l.fpsTime).ToString("0") : "n/d")} · FPS mínimo de un cuadro: {(l.fpsMin < float.MaxValue ? l.fpsMin.ToString("0") : "n/d")}");
        if (l.barricadeMin < float.MaxValue) r.AppendLine($"Barricada: vida mínima {l.barricadeMin:0}");
        r.AppendLine($"Fallas: {l.fallas} · Errores del log: {l.errors}");
        if (l.hadBoss)
            r.AppendLine($"Jefe: {l.bossSeconds:0} s de pelea, fase máx. {l.maxPhase}, {l.charges} embestidas, {l.pillarHits} choques con pilar, {l.stuns} aturdidos, {l.summons} invocaciones, {l.pools} charcos, {l.phaseChanges} cambios de fase");
        if (l.gameStatsLine.Length > 0) r.AppendLine($"GameStats del juego: {l.gameStatsLine}");
        foreach (var n in l.notes.Take(30)) r.AppendLine("Nota: " + n);
        r.AppendLine();
    }

    static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
}

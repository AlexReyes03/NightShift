using UnityEngine;
using UnityEngine.SceneManagement;

// Música por contexto (GDD §22). Hay UNO solo en todo el juego: sobrevive a los cambios de
// escena (DontDestroyOnLoad) y si una escena trae otro, el nuevo se destruye.
//
// Contextos:
//   Menú        → en las escenas de menú (Nivel_Title, Nivel_Start).
//   Exploración → al entrar a un nivel.
//   Combate     → cuando hay ≥ 3 zombies persiguiendo al jugador (ChasingCountChanged),
//                 con histéresis: sólo regresa a exploración si bajan a ≤ 1 durante unos segundos.
//   Jefe        → mientras la barra del jefe está visible (BossHealthChanged). Son 3 capas
//                 sincronizadas; cada fase del jefe activa una capa más.
//   Victoria / Derrota → al terminar la partida (GameEnded / PlayerDied). No se repiten.
//
// Los cambios se hacen por crossfade: cada fuente tiene un volumen "objetivo" y en Update se
// acerca a él poco a poco. El volumen general lo controla AudioListener.volume (GameSettings);
// la mezcla de aquí se multiplica por GameSettings.MusicVolume (deslizador MÚSICA).
public class MusicManager : MonoBehaviour
{
    public enum MusicContext { Ninguna, Menu, Exploracion, Combate, Jefe, Victoria, Derrota }

    public static MusicManager Instance { get; private set; }

    [Header("Pistas")]
    public AudioClip menuClip;
    public AudioClip explorationClip;
    public AudioClip combatClip;
    [Tooltip("Capas de la pista del jefe (fase 1, 2 y 3). Deben durar lo mismo.")]
    public AudioClip[] bossLayers = new AudioClip[3];
    public AudioClip victoryClip;
    public AudioClip defeatClip;

    [Header("Escenas de menú (suena la pista de menú)")]
    public string[] menuScenes = { "Nivel_Title", "Nivel_Start" };

    [Header("Mezcla")]
    [Range(0f, 1f)] public float musicVolume = 0.45f;
    [Tooltip("Segundos que tarda el crossfade entre pistas.")]
    public float crossfadeTime = 2f;
    [Tooltip("En pausa la música baja a este porcentaje.")]
    [Range(0f, 1f)] public float pausedVolumeFactor = 0.4f;

    [Header("Combate (GDD: ≥ 3 enemigos en estado Persigue)")]
    public int combatEnterCount = 3;
    public int combatExitCount = 1;
    [Tooltip("Segundos con pocos perseguidores antes de volver a exploración (evita que parpadee).")]
    public float combatExitDelay = 4f;

    public MusicContext Current { get; private set; } = MusicContext.Ninguna;

    // Dos fuentes para el crossfade entre pistas sencillas + una por capa del jefe.
    AudioSource[] main = new AudioSource[2];
    int activeMain;
    AudioSource[] boss = new AudioSource[3];

    int chasingCount;
    float calmTimer;
    int bossPhase;          // 0 = sin jefe
    bool gameEnded;         // tras victoria/derrota ya no cambia la música hasta la siguiente escena
    int handledSceneHandle = -1;
    bool resubscribePending;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            // Ya hay uno vivo que viene de otra escena: éste sobra.
            Destroy(gameObject);
            return;
        }
        Instance = this;
        transform.SetParent(null);  // DontDestroyOnLoad sólo funciona con objetos raíz
        DontDestroyOnLoad(gameObject);

        for (int i = 0; i < main.Length; i++) main[i] = CreateSource();
        for (int i = 0; i < boss.Length; i++) boss[i] = CreateSource();

        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDestroy()
    {
        if (Instance != this) return;
        Instance = null;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        Unsubscribe();
    }

    void Start()
    {
        // Primera escena del juego, por si su sceneLoaded llegó antes de que nos suscribiéramos.
        if (Instance == this && handledSceneHandle == -1) EnterScene(SceneManager.GetActiveScene());
    }

    AudioSource CreateSource()
    {
        var s = gameObject.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.loop = true;
        s.volume = 0f;
        s.spatialBlend = 0f;           // 2D
        s.ignoreListenerPause = true;  // la música sigue (más baja) en el menú de pausa
        s.priority = 0;                // la música nunca se corta por falta de voces
        return s;
    }

    // ---------------------------------------------------------------- escenas y eventos

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single) EnterScene(scene);
    }

    void EnterScene(Scene scene)
    {
        handledSceneHandle = scene.handle;

        chasingCount = 0;
        calmTimer = 0f;
        bossPhase = 0;
        gameEnded = false;
        SetContext(System.Array.IndexOf(menuScenes, scene.name) >= 0 ? MusicContext.Menu : MusicContext.Exploracion);

        // GameEvents.Clear() puede llamarse al cargar la escena y borraría nuestras suscripciones.
        // Por eso nos volvemos a suscribir en el primer Update de la escena (ya pasaron Awake/OnEnable).
        Resubscribe();
        resubscribePending = true;
    }

    void Subscribe()
    {
        GameEvents.ChasingCountChanged += OnChasingCountChanged;
        GameEvents.BossHealthChanged += OnBossHealthChanged;
        GameEvents.GameEnded += OnGameEnded;
        GameEvents.PlayerDied += OnPlayerDied;
        GameEvents.PlayerRespawned += OnRespawned;
    }

    void Unsubscribe()
    {
        GameEvents.ChasingCountChanged -= OnChasingCountChanged;
        GameEvents.BossHealthChanged -= OnBossHealthChanged;
        GameEvents.GameEnded -= OnGameEnded;
        GameEvents.PlayerDied -= OnPlayerDied;
        GameEvents.PlayerRespawned -= OnRespawned;
    }

    // Quitar antes de agregar: nunca queda suscrito dos veces.
    void Resubscribe()
    {
        Unsubscribe();
        Subscribe();
    }

    void OnChasingCountChanged(int count) => chasingCount = count;

    // Reintento desde checkpoint: la música vuelve a la normalidad.
    void OnRespawned()
    {
        gameEnded = false; calmTimer = 0f; chasingCount = 0; bossPhase = 0;
        SetContext(MusicContext.Exploracion);
    }

    void OnBossHealthChanged(float t, int phase)
    {
        if (gameEnded) return;
        if (t < 0f)
        {
            // La barra se ocultó: el jefe ya no está en pelea.
            bossPhase = 0;
            if (Current == MusicContext.Jefe) SetContext(MusicContext.Exploracion);
            return;
        }
        bossPhase = Mathf.Clamp(phase, 1, boss.Length);
        SetContext(MusicContext.Jefe);
    }

    void OnGameEnded(bool victory)
    {
        gameEnded = true;
        SetContext(victory ? MusicContext.Victoria : MusicContext.Derrota);
    }

    void OnPlayerDied()
    {
        gameEnded = true;
        SetContext(MusicContext.Derrota);
    }

    // ---------------------------------------------------------------- lógica de contexto

    void Update()
    {
        if (Instance != this) return;  // copia sobrante que se está destruyendo

        if (resubscribePending)
        {
            resubscribePending = false;
            Resubscribe();
        }

        // Exploración ↔ combate con histéresis (no aplica en menú, jefe ni fin de partida).
        if (!gameEnded)
        {
            if (Current == MusicContext.Exploracion && chasingCount >= combatEnterCount)
            {
                calmTimer = 0f;
                SetContext(MusicContext.Combate);
            }
            else if (Current == MusicContext.Combate)
            {
                calmTimer = chasingCount <= combatExitCount ? calmTimer + Time.unscaledDeltaTime : 0f;
                if (calmTimer >= combatExitDelay) SetContext(MusicContext.Exploracion);
            }
        }

        UpdateVolumes();
    }

    // Mueve el volumen de cada fuente hacia su objetivo (crossfade lineal).
    void UpdateVolumes()
    {
        float mix = musicVolume * GameSettings.MusicVolume * (AudioListener.pause && !gameEnded ? pausedVolumeFactor : 1f);
        float step = (crossfadeTime > 0f ? 1f / crossfadeTime : 100f) * musicVolume * Time.unscaledDeltaTime;

        bool bossActive = Current == MusicContext.Jefe;
        for (int i = 0; i < main.Length; i++)
        {
            float target = (!bossActive && i == activeMain) ? mix : 0f;
            Fade(main[i], target, step, true);
        }
        for (int i = 0; i < boss.Length; i++)
        {
            float target = (bossActive && i < bossPhase) ? mix : 0f;
            // Durante la pelea las capas calladas siguen sonando (a volumen 0) para no perder el compás.
            Fade(boss[i], target, step, !bossActive);
        }
    }

    static void Fade(AudioSource s, float target, float step, bool stopWhenSilent)
    {
        s.volume = Mathf.MoveTowards(s.volume, target, step);
        // Una fuente que ya se apagó por completo se detiene para no gastar CPU.
        if (stopWhenSilent && s.volume <= 0f && target <= 0f && s.isPlaying) s.Stop();
    }

    // Cambia la pista. Público por si otro sistema quiere forzar un contexto (p. ej. una cinemática).
    public void SetContext(MusicContext context)
    {
        if (context == Current && context != MusicContext.Jefe) return;
        Current = context;

        if (context == MusicContext.Jefe)
        {
            StartBossLayers();
            return;
        }

        AudioClip clip = ClipFor(context);
        bool loop = context != MusicContext.Victoria && context != MusicContext.Derrota;

        AudioSource current = main[activeMain];
        if (clip != null && current.clip == clip && current.isPlaying)
            return;  // ya suena esa pista (p. ej. de Menú en Nivel_Title a Menú en Nivel_Start)

        // La otra fuente toma la nueva pista desde el inicio; la actual se desvanece en UpdateVolumes.
        activeMain = 1 - activeMain;
        AudioSource next = main[activeMain];
        next.Stop();
        next.clip = clip;
        next.loop = loop;
        next.volume = 0f;
        if (clip != null) next.Play();
        // Los stings de victoria/derrota entran de golpe, sin esperar el crossfade.
        if (!loop) next.volume = musicVolume * GameSettings.MusicVolume;
    }

    AudioClip ClipFor(MusicContext c)
    {
        switch (c)
        {
            case MusicContext.Menu: return menuClip;
            case MusicContext.Exploracion: return explorationClip;
            case MusicContext.Combate: return combatClip;
            case MusicContext.Victoria: return victoryClip;
            case MusicContext.Derrota: return defeatClip;
            default: return null;
        }
    }

    // Las 3 capas arrancan en el mismo instante de audio (PlayScheduled) para que vayan al compás;
    // luego sólo cambia su volumen según la fase.
    void StartBossLayers()
    {
        if (boss[0].isPlaying) return;
        double startAt = AudioSettings.dspTime + 0.1;
        for (int i = 0; i < boss.Length; i++)
        {
            AudioClip clip = bossLayers != null && i < bossLayers.Length ? bossLayers[i] : null;
            boss[i].clip = clip;
            boss[i].loop = true;
            boss[i].volume = 0f;
            if (clip != null) boss[i].PlayScheduled(startAt);
        }
    }
}

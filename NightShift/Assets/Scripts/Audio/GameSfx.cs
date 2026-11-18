using System.Collections;
using UnityEngine;

// Efectos de sonido del juego (GDD §22) disparados por el bus GameEvents.
// Ningún sistema de juego tiene que conocer este script: sólo levantan sus eventos y aquí se
// decide qué suena. Los clips los asigna AudioSetup desde Assets/Audio/CC0.
//
// Para no crear basura en cada disparo se usa un POOL de AudioSources:
//   - pool 2D: sonidos "del jugador" (su arma, sus pasos, recoger objetos, daño recibido).
//   - pool 3D: sonidos con posición en el mundo (gritos de zombies, impactos en pared, explosiones).
// Cada sonido toma la siguiente fuente libre; si todas están ocupadas reutiliza la más antigua.
public class GameSfx : MonoBehaviour
{
    public static GameSfx Instance { get; private set; }

    [Header("Armas (índice = WeaponType: Pistola, Escopeta, Rifle)")]
    public AudioClip[] shotClips = new AudioClip[3];
    public AudioClip[] reloadClips = new AudioClip[3];
    public AudioClip dryFireClip;
    public AudioClip meleeSwingClip;
    public AudioClip meleeHitClip;

    [Header("Golpes")]
    public AudioClip[] fleshHitClips;
    public AudioClip[] wallHitClips;
    public AudioClip headshotClip;
    public AudioClip[] playerHurtClips;

    [Header("Objetos")]
    public AudioClip pickupAmmoClip;
    public AudioClip pickupMedkitClip;
    public AudioClip pickupArmorClip;
    public AudioClip pickupKeyClip;
    public AudioClip pickupWeaponClip;
    public AudioClip doorClip;
    public AudioClip metalDoorClip;
    public AudioClip generatorClip;
    public AudioClip explosionClip;
    public AudioClip checkpointClip;
    public AudioClip waveClip;

    [Header("Zombies (3D)")]
    public AudioClip[] zombieAlertClips;
    public AudioClip[] zombieAttackClips;
    public AudioClip[] bossRoarClips;
    [Tooltip("Pitch por tipo (Caminante, Corredor, Tanque, Jefe): la misma voz suena distinta según el zombie.")]
    public float[] zombiePitch = { 1f, 1.15f, 0.75f, 0.85f };
    [Tooltip("Tiempo mínimo entre dos gritos de alerta, para que 12 zombies no griten a la vez.")]
    public float alertCooldown = 0.6f;

    [Header("Radio y menús")]
    public AudioClip radioStaticClip;
    [Tooltip("Segundos de estática que se oyen al llegar un mensaje de radio.")]
    public float radioStaticLength = 0.7f;
    public AudioClip[] extractionRadioClips;  // se reproducen en orden al empezar la extracción (Nivel 1)
    [Tooltip("Si el texto del objetivo o el id de un ObjectiveEvent contiene alguna de estas palabras (sin acentos), empieza la extracción.")]
    public string[] extractionKeywords = { "extraccion", "helicoptero" };
    public AudioClip pauseClip;
    public AudioClip resumeClip;

    [Header("Pool")]
    public int pool2DSize = 10;
    public int pool3DSize = 12;
    [Tooltip("Distancia a la que un sonido 3D deja de oírse.")]
    public float maxDistance3D = 35f;
    [Tooltip("Alcance del rayo que busca dónde pegó la bala para el sonido de impacto en pared.")]
    public float wallHitRange = 60f;

    AudioSource[] pool2D;
    AudioSource[] pool3D;
    int next2D, next3D;
    AudioSource radioSource;   // fuente propia: la estática se corta con SetScheduledEndTime
    AudioSource uiSource;      // ignora la pausa del AudioListener (sonido de pausa)

    float lastAlertTime = -10f;
    bool wasPaused;
    bool extractionPlayed;

    void Awake()
    {
        Instance = this;
        pool2D = CreatePool("SFX_2D", pool2DSize, false);
        pool3D = CreatePool("SFX_3D", pool3DSize, true);
        radioSource = CreatePool("SFX_Radio", 1, false)[0];
        uiSource = CreatePool("SFX_UI", 1, false)[0];
        uiSource.ignoreListenerPause = true;
    }

    // Nos suscribimos en Start (y no en OnEnable) porque Start corre después de todos los
    // Awake/OnEnable de la escena: si alguien llama GameEvents.Clear() al cargar, no nos borra.
    void Start() => Subscribe();

    void OnDestroy()
    {
        Unsubscribe();
        if (Instance == this) Instance = null;
    }

    AudioSource[] CreatePool(string name, int size, bool spatial)
    {
        var holder = new GameObject(name).transform;
        holder.SetParent(transform, false);
        var pool = new AudioSource[size];
        for (int i = 0; i < size; i++)
        {
            var go = new GameObject($"{name}_{i}");
            go.transform.SetParent(holder, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = spatial ? 1f : 0f;
            if (spatial)
            {
                s.rolloffMode = AudioRolloffMode.Logarithmic;
                s.minDistance = 2f;
                s.maxDistance = maxDistance3D;
                s.dopplerLevel = 0f;
            }
            pool[i] = s;
        }
        return pool;
    }

    void Subscribe()
    {
        Unsubscribe();  // por si acaso: nunca dos veces
        GameEvents.ShotFired += OnShotFired;
        GameEvents.DryFire += OnDryFire;
        GameEvents.ReloadStateChanged += OnReload;
        GameEvents.MeleeSwung += OnMelee;
        GameEvents.ShotHit += OnShotHit;
        GameEvents.PlayerDamaged += OnPlayerDamaged;
        GameEvents.PlayerDied += OnPlayerDied;
        GameEvents.PickupCollected += OnPickup;
        GameEvents.Interacted += OnInteracted;
        GameEvents.ObjectiveEvent += OnObjectiveEvent;
        GameEvents.ObjectiveChanged += OnObjectiveChanged;
        GameEvents.ZombieAlerted += OnZombieAlerted;
        GameEvents.ZombieAttacked += OnZombieAttacked;
        GameEvents.CheckpointReached += OnCheckpoint;
        GameEvents.WaveStarted += OnWaveStarted;
        GameEvents.RadioMessage += OnRadioMessage;
    }

    void Unsubscribe()
    {
        GameEvents.ShotFired -= OnShotFired;
        GameEvents.DryFire -= OnDryFire;
        GameEvents.ReloadStateChanged -= OnReload;
        GameEvents.MeleeSwung -= OnMelee;
        GameEvents.ShotHit -= OnShotHit;
        GameEvents.PlayerDamaged -= OnPlayerDamaged;
        GameEvents.PlayerDied -= OnPlayerDied;
        GameEvents.PickupCollected -= OnPickup;
        GameEvents.Interacted -= OnInteracted;
        GameEvents.ObjectiveEvent -= OnObjectiveEvent;
        GameEvents.ObjectiveChanged -= OnObjectiveChanged;
        GameEvents.ZombieAlerted -= OnZombieAlerted;
        GameEvents.ZombieAttacked -= OnZombieAttacked;
        GameEvents.CheckpointReached -= OnCheckpoint;
        GameEvents.WaveStarted -= OnWaveStarted;
        GameEvents.RadioMessage -= OnRadioMessage;
    }

    // ---------------------------------------------------------------- reproducción

    // Sonido 2D (pegado al jugador). pitchJitter da variación para que no suene repetitivo.
    public void Play2D(AudioClip clip, float volume = 1f, float pitch = 1f, float pitchJitter = 0.04f)
    {
        if (clip == null) return;
        AudioSource s = Take(pool2D, ref next2D);
        s.clip = clip;
        s.volume = volume * GameSettings.SfxVolume;
        s.pitch = pitch + Random.Range(-pitchJitter, pitchJitter);
        s.Play();
    }

    // Sonido 3D en un punto del mundo (AudioSource espacial).
    public void PlayAt(AudioClip clip, Vector3 position, float volume = 1f, float pitch = 1f, float pitchJitter = 0.05f)
    {
        if (clip == null) return;
        AudioSource s = Take(pool3D, ref next3D);
        s.transform.position = position;
        s.clip = clip;
        s.volume = volume * GameSettings.SfxVolume;
        s.pitch = pitch + Random.Range(-pitchJitter, pitchJitter);
        s.Play();
    }

    // API para otros sistemas (p. ej. el barril del Nivel 3): explosión 3D.
    public static void PlayExplosion(Vector3 position)
    {
        if (Instance) Instance.PlayAt(Instance.explosionClip, position, 1f, 1f, 0.08f);
    }

    // Primera fuente libre; si no hay, la siguiente en turno (la más antigua).
    static AudioSource Take(AudioSource[] pool, ref int next)
    {
        for (int i = 0; i < pool.Length; i++)
        {
            int k = (next + i) % pool.Length;
            if (!pool[k].isPlaying)
            {
                next = (k + 1) % pool.Length;
                return pool[k];
            }
        }
        AudioSource oldest = pool[next];
        next = (next + 1) % pool.Length;
        oldest.Stop();
        return oldest;
    }

    static AudioClip Pick(AudioClip[] clips)
    {
        if (clips == null || clips.Length == 0) return null;
        return clips[Random.Range(0, clips.Length)];
    }

    static AudioClip ByWeapon(AudioClip[] clips, WeaponType w)
    {
        int i = (int)w;
        if (clips == null || clips.Length == 0) return null;
        return clips[Mathf.Clamp(i, 0, clips.Length - 1)];
    }

    // Normaliza ids de eventos: minúsculas y sin acentos ("Extracción" → "extraccion").
    static string Norm(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        return s.ToLowerInvariant().Replace('á', 'a').Replace('é', 'e').Replace('í', 'i').Replace('ó', 'o').Replace('ú', 'u');
    }

    // ---------------------------------------------------------------- armas y golpes

    void OnShotFired(WeaponType w)
    {
        Play2D(ByWeapon(shotClips, w), 0.9f);
        PlayWallImpact();
    }

    // No hay evento de "bala pegó en pared", así que lanzamos el mismo rayo que la mira
    // (centro de la cámara). Si pega en algo que no es un zombie, suena el impacto en ese punto.
    void PlayWallImpact()
    {
        Camera cam = Camera.main;
        if (cam == null || wallHitClips == null || wallHitClips.Length == 0) return;
        if (Physics.Raycast(cam.transform.position, cam.transform.forward, out RaycastHit hit, wallHitRange, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.collider.GetComponentInParent<Zombie_Controller>() != null
                || hit.collider.GetComponentInParent<BossController>() != null) return;  // ese lo cubre ShotHit
            PlayAt(Pick(wallHitClips), hit.point, 0.7f);
        }
    }

    void OnDryFire(WeaponType w) => Play2D(dryFireClip, 0.8f);

    void OnReload(WeaponType w, bool reloading)
    {
        if (reloading) Play2D(ByWeapon(reloadClips, w), 0.8f, 1f, 0f);
    }

    void OnMelee(bool hit)
    {
        Play2D(meleeSwingClip, 0.7f, 1f, 0.1f);
        if (hit) Play2D(meleeHitClip, 0.9f);
    }

    void OnShotHit(bool headshot)
    {
        Play2D(Pick(fleshHitClips), 0.8f);
        // Headshot: sonido distintivo además del impacto (GDD §22).
        if (headshot) Play2D(headshotClip, 0.6f, 1.1f);
    }

    void OnPlayerDamaged(Vector3 from, float amount)
    {
        // Más daño, más fuerte (golpes pequeños no tapan todo lo demás).
        float vol = Mathf.Lerp(0.5f, 1f, Mathf.Clamp01(amount / 30f));
        Play2D(Pick(playerHurtClips), vol, 0.9f, 0.08f);
    }

    void OnPlayerDied() => Play2D(Pick(playerHurtClips), 1f, 0.6f, 0f);

    // ---------------------------------------------------------------- objetos y nivel

    void OnPickup(string kind)
    {
        string k = Norm(kind);
        AudioClip clip;
        if (k.Contains("botiquin") || k.Contains("medkit") || k.Contains("vida")) clip = pickupMedkitClip;
        else if (k.Contains("chaleco") || k.Contains("armadura") || k.Contains("armor")) clip = pickupArmorClip;
        else if (k.Contains("llave") || k.Contains("tarjeta") || k.Contains("key")) clip = pickupKeyClip;
        else if (k.Contains("arma") || k.Contains("weapon")) clip = pickupWeaponClip;
        else clip = pickupAmmoClip;  // "municion" y cualquier otro
        Play2D(clip, 0.8f);
    }

    void OnInteracted(string id)
    {
        string k = Norm(id);
        if (k.Contains("puerta") || k.Contains("door"))
        {
            bool metal = k.Contains("roja") || k.Contains("metal") || k.Contains("lab") || k.Contains("bunker");
            Play2D(metal ? metalDoorClip : doorClip, 0.9f);
        }
        else if (k.Contains("generador")) Play2D(generatorClip, 0.9f, 1f, 0f);
        else if (k.Contains("barril")) Play2D(explosionClip, 1f);
    }

    void OnObjectiveEvent(string id) => CheckExtraction(id);
    void OnObjectiveChanged(string text) => CheckExtraction(text);

    void CheckExtraction(string text)
    {
        string k = Norm(text);
        foreach (string word in extractionKeywords)
        {
            if (!string.IsNullOrEmpty(word) && k.Contains(word))
            {
                PlayExtractionRadio();
                return;
            }
        }
    }

    // Nivel 1: al empezar la fase de extracción suenan las voces de radio del paquete de audio
    // (el jugador pide extracción y el helicóptero responde). Sólo una vez por nivel.
    void PlayExtractionRadio()
    {
        if (extractionPlayed || extractionRadioClips == null || extractionRadioClips.Length == 0) return;
        extractionPlayed = true;
        StartCoroutine(PlaySequence(extractionRadioClips));
    }

    IEnumerator PlaySequence(AudioClip[] clips)
    {
        foreach (AudioClip clip in clips)
        {
            if (clip == null) continue;
            Play2D(clip, 1f, 1f, 0f);
            yield return new WaitForSeconds(clip.length + 0.3f);
        }
    }

    void OnCheckpoint(string id) => Play2D(checkpointClip, 0.7f, 1f, 0f);

    void OnWaveStarted(int wave, int total) => Play2D(waveClip, 0.6f, 1f, 0f);

    // Mensaje de la Dra. Sosa (GDD: texto con efecto de estática de radio): ráfaga corta de estática.
    void OnRadioMessage(string who, string text)
    {
        if (radioStaticClip == null) return;
        radioSource.Stop();
        radioSource.clip = radioStaticClip;
        radioSource.volume = 0.5f * GameSettings.SfxVolume;
        // Empezamos en un punto al azar del clip para que cada ráfaga suene distinta.
        float maxStart = Mathf.Max(0f, radioStaticClip.length - radioStaticLength);
        radioSource.time = Random.Range(0f, maxStart);
        // Programada (no Play) para poder fijar exactamente cuándo termina la ráfaga.
        double now = AudioSettings.dspTime;
        radioSource.PlayScheduled(now);
        radioSource.SetScheduledEndTime(now + radioStaticLength);
    }

    // ---------------------------------------------------------------- zombies (3D)

    float PitchFor(ZombieType t)
    {
        int i = (int)t;
        return zombiePitch != null && i < zombiePitch.Length ? zombiePitch[i] : 1f;
    }

    void OnZombieAlerted(ZombieType type, Vector3 position)
    {
        if (type == ZombieType.Jefe)
        {
            PlayAt(Pick(bossRoarClips), position, 1f, PitchFor(type));
            return;
        }
        if (Time.time - lastAlertTime < alertCooldown) return;
        lastAlertTime = Time.time;
        PlayAt(Pick(zombieAlertClips), position, 0.9f, PitchFor(type), 0.08f);
    }

    void OnZombieAttacked(ZombieType type, Vector3 position)
    {
        AudioClip clip = type == ZombieType.Jefe ? Pick(bossRoarClips) : Pick(zombieAttackClips);
        PlayAt(clip, position, 0.9f, PitchFor(type), 0.08f);
    }

    // ---------------------------------------------------------------- pausa

    // No hay evento de pausa, así que lo detectamos aquí. AudioListener.pause no sirve para esto:
    // las pantallas de fin también lo activan, y ahí no debe sonar el clip de pausa.
    void Update()
    {
        bool paused = Pause_Menu.IsPaused;
        if (paused == wasPaused) return;
        wasPaused = paused;
        AudioClip clip = paused ? pauseClip : resumeClip;
        if (clip) uiSource.PlayOneShot(clip, 0.6f * GameSettings.SfxVolume);
    }
}

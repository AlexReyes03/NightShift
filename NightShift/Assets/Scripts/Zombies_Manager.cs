using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.AI;

// Oleadas y spawners (GDD §5 y §19).
//  - Pool de zombies: se crean bajo demanda hasta maxActive (20) y se reutilizan; nunca hay más de 20 activos.
//  - Oleadas definidas por nivel (WaveDefinition: tipo, cantidad, intervalo). Las inicia el LevelDirector.
//  - Una oleada eliminada queda "agotada" y no se repite (ni al reintentar desde un checkpoint).
//  - En el Nivel 1 los zombies van a la barricada (targets); si cae, van por el jugador.
public class Zombies_Manager : MonoBehaviour
{
    public static Zombies_Manager Instance { get; private set; }

    [Header("Jugador")]
    public Animator esfera_Invertida;           // fundido de entrada (hija de la cámara)

    [Header("Pool")]
    public GameObject[] zombiePrefabs;          // Prefabs/Zombie_0..10 (solo cambia el modelo; el tipo lo da Configure)
    public Transform[] spawnPoints;             // Marker_Spawn_* (o los "Spawn" del Nivel 1)
    public Transform[] targets;                 // puntos de la barricada (solo Nivel 1)
    [Min(1)] public int maxActive = 20;         // límite del GDD por rendimiento
    [Tooltip("Más cerca que esto (metros) solo se aparece fuera de la vista del jugador, si hay otro punto válido.")]
    public float minSpawnDistance = 20f;
    [Tooltip("Elegir al azar entre los N spawners más cercanos al jugador (0 = entre todos).")]
    public int nearestSpawnChoices = 3;

    [Header("Oleadas del nivel")]
    public List<WaveDefinition> waves = new List<WaveDefinition>();

    [Header("Nivel 1 (objetos de la escena original)")]
    public AudioSource radio_Success;           // suena al terminar la resistencia
    public AudioSource radio_Fail;              // suena cuando cae la barricada
    public GameObject barrincada;               // barricada (Object_Hitbox)
    public GameObject final;                    // efecto que se activa al llegar el helicóptero
    // El HUD nuevo (GameHUD) reemplaza a estos textos; se conservan porque el conversor los usa para ubicar el canvas viejo.
    public GameObject txt_Message_1;
    public TMP_Text txt_Time;

    // Se lanza cuando una oleada queda eliminada (índice base 0).
    public event Action<int> WaveCleared;

    enum WaveState { NotStarted, Running, Cleared }

    readonly Stack<Zombie_Controller> pool = new Stack<Zombie_Controller>();
    readonly List<Zombie_Controller> active = new List<Zombie_Controller>();
    readonly Dictionary<Zombie_Controller, int> waveOf = new Dictionary<Zombie_Controller, int>();

    WaveState[] waveState;
    bool[] waveSpawning;       // la oleada todavía tiene zombies por aparecer
    bool[] stopEndless;        // pedir que una oleada de resistencia deje de reponer
    Coroutine[] waveRoutines;
    readonly Dictionary<Zombie_Controller, Coroutine> recycleRoutines = new Dictionary<Zombie_Controller, Coroutine>();

    const float HiddenSpawnMinDistance = 6f;    // aun fuera de la vista, nunca encima del jugador
    static readonly RaycastHit[] viewHits = new RaycastHit[16];

    Transform playerTarget;
    bool barricadeDown;
    int targetIndex;
    int prefabIndex;
    int created;

    public int TotalWaves => waves.Count;

    // Zombies vivos en escena (los que están muriendo no cuentan).
    public int AliveCount
    {
        get
        {
            int n = 0;
            foreach (var z in active) if (z && !z.IsDead) n++;
            return n;
        }
    }

    void Awake()
    {
        Instance = this;
        int n = waves.Count;
        waveState = new WaveState[n];
        waveSpawning = new bool[n];
        stopEndless = new bool[n];
        waveRoutines = new Coroutine[n];
    }

    void OnDestroy() { if (Instance == this) Instance = null; }

    void Start()
    {
        if (esfera_Invertida) esfera_Invertida.Play("Anim_Sphere_Start");

        // Los zombies persiguen la cámara del jugador (a la altura de la cabeza, como el Zombie_Controller original).
        if (Camera.main) playerTarget = Camera.main.transform;

        // Sin barricada (Niveles 2 y 3) los zombies van directo por el jugador.
        barricadeDown = barrincada == null || targets == null || targets.Length == 0;

        PrewarmPool();
    }

    // Crear un zombie a media oleada se nota como un tirón: el pool se llena al cargar el nivel.
    void PrewarmPool()
    {
        Vector3 position = PickSpawnPosition();
        if (NavMesh.SamplePosition(position, out NavMeshHit hit, 3f, NavMesh.AllAreas)) position = hit.position;
        var made = new List<Zombie_Controller>();
        while (created < maxActive)
        {
            Zombie_Controller z = TakeFromPool(position);
            if (!z) break;
            made.Add(z);
        }
        foreach (var z in made) pool.Push(z);
    }

    void Update()
    {
        // Una oleada termina cuando ya aparecieron todos sus zombies y no queda ninguno vivo.
        for (int i = 0; i < waves.Count; i++)
        {
            if (waveState[i] != WaveState.Running || waveSpawning[i]) continue;
            if (AliveInWave(i) > 0) continue;
            waveState[i] = WaveState.Cleared;
            WaveCleared?.Invoke(i);
        }
        UpdateEmergencyAmmo();
    }

    // Quedarse sin balas con zombies vivos no debe atorar la partida: si casi no queda munición en ninguna
    // arma, aparece una caja de pistola cerca del jugador, una a la vez y cada 25 s como máximo.
    const float EmergencyAmmoInterval = 25f;
    const int EmergencyAmmoFloor = 6;
    float emergencyTimer;
    Pickup emergencyDrop;
    bool emergencyAnnounced;

    void UpdateEmergencyAmmo()
    {
        emergencyTimer += Time.deltaTime;
        if (emergencyTimer < EmergencyAmmoInterval || emergencyDrop || AliveCount == 0) return;
        var weapons = WeaponManager.Instance;
        if (!weapons || !playerTarget || TotalAmmo(weapons) >= EmergencyAmmoFloor) return;

        emergencyTimer = 0f;
        emergencyDrop = PickupFactory.Spawn(PickupKind.Municion, WeaponType.Pistola, PickupFactory.PointNearPlayer(PlayerHealth.Instance ? PlayerHealth.Instance.transform : playerTarget));
        if (emergencyAnnounced) return;
        emergencyAnnounced = true;
        GameEvents.RaiseRadioMessage("Dra. Sosa", "Te estás quedando sin balas, Marco. Busca la caja de munición junto a ti.");
    }

    static int TotalAmmo(WeaponManager weapons)
    {
        int total = 0;
        foreach (WeaponType type in Enum.GetValues(typeof(WeaponType)))
        {
            Weapon w = weapons.GetWeapon(type);
            if (w && weapons.IsUnlocked(type)) total += w.Magazine + w.Reserve;
        }
        return total;
    }

    // ------------------------------------------------------------------ Oleadas

    public bool IsWaveCleared(int i) => i >= 0 && i < waves.Count && waveState[i] == WaveState.Cleared;
    public bool IsWaveRunning(int i) => i >= 0 && i < waves.Count && waveState[i] == WaveState.Running;

    // Inicia una oleada. No hace nada si no existe, ya está en curso o ya se agotó.
    public bool StartWave(int i)
    {
        if (i < 0 || i >= waves.Count || waveState[i] != WaveState.NotStarted) return false;

        waveState[i] = WaveState.Running;
        waveSpawning[i] = true;
        stopEndless[i] = false;
        waveRoutines[i] = StartCoroutine(RunWave(i));
        GameEvents.RaiseWaveStarted(i + 1, waves.Count);
        return true;
    }

    IEnumerator RunWave(int i)
    {
        WaveDefinition wave = waves[i];
        List<ZombieType> list = wave.BuildSpawnList();
        var wait = new WaitForSeconds(Mathf.Max(0.1f, wave.spawnInterval));

        foreach (ZombieType type in list)
        {
            // Respeta el límite de 20: espera a que se libere un lugar del pool.
            while (active.Count >= maxActive || (pool.Count == 0 && created >= maxActive)) yield return null;
            Spawn(type, PickSpawnPosition(), i);
            yield return wait;
        }

        // Resistencia: mantiene la misma cantidad de zombies vivos hasta que el LevelDirector la detenga.
        if (wave.endless && list.Count > 0)
        {
            while (!stopEndless[i])
            {
                if (AliveInWave(i) < list.Count && active.Count < maxActive)
                    Spawn(list[UnityEngine.Random.Range(0, list.Count)], PickSpawnPosition(), i);
                yield return wait;
            }
        }

        waveSpawning[i] = false;
        waveRoutines[i] = null;
    }

    // Termina una oleada de resistencia. Con killSurvivors los zombies restantes caen (no cuentan como bajas).
    public void StopEndlessWave(int i, bool killSurvivors)
    {
        if (i < 0 || i >= waves.Count) return;
        stopEndless[i] = true;
        if (!killSurvivors) return;

        foreach (var z in active.ToArray())
        {
            if (!z || z.IsDead || !waveOf.TryGetValue(z, out int w) || w != i) continue;
            z.End_Die();
            recycleRoutines[z] = StartCoroutine(RecycleLater(z, 3f));
        }
    }

    public int AliveInWave(int i)
    {
        int n = 0;
        foreach (var z in active)
            if (z && !z.IsDead && waveOf.TryGetValue(z, out int w) && w == i) n++;
        return n;
    }

    // ------------------------------------------------------------------ Aparición y pool

    // CONTRATO: aparece un zombie de un tipo en una posición (lo usa el jefe para invocar corredores).
    // Devuelve null si ya hay 20 activos.
    public Zombie_Controller SpawnAt(ZombieType type, Vector3 position) => Spawn(type, position, -1);

    Zombie_Controller Spawn(ZombieType type, Vector3 position, int wave)
    {
        // Pegar el punto al NavMesh para que el agente no falle al activarse.
        if (NavMesh.SamplePosition(position, out NavMeshHit hit, 3f, NavMesh.AllAreas)) position = hit.position;

        Zombie_Controller z = TakeFromPool(position);
        if (!z) return null;

        Quaternion rot = transform.rotation;
        if (playerTarget)
        {
            Vector3 look = playerTarget.position - position; look.y = 0f;
            if (look.sqrMagnitude > 0.01f) rot = Quaternion.LookRotation(look);
        }
        z.transform.SetPositionAndRotation(position, rot);
        z.zombies_Manager = this;
        z.target = PickTarget();
        z.Configure(type);   // vida, velocidad y daño según el tipo (y la dificultad)

        // Activar primero: el NavMeshAgent solo se coloca en el NavMesh cuando el objeto está activo.
        z.gameObject.SetActive(true);
        z.ResetZombie();
        if (z.agent && z.agent.enabled) z.agent.Warp(position);

        active.Add(z);
        waveOf[z] = wave;
        return z;
    }

    // Saca un zombie inactivo del pool; si no hay y no se llegó al límite, crea uno nuevo.
    Zombie_Controller TakeFromPool(Vector3 position)
    {
        if (pool.Count > 0) return pool.Pop();
        if (created >= maxActive || zombiePrefabs == null || zombiePrefabs.Length == 0) return null;

        GameObject prefab = zombiePrefabs[prefabIndex % zombiePrefabs.Length];
        prefabIndex++;
        if (!prefab) return null;

        GameObject go = Instantiate(prefab, position, Quaternion.identity);
        go.SetActive(false);
        created++;
        var z = go.GetComponent<Zombie_Controller>();
        if (!z) { Debug.LogError($"[Zombies_Manager] {prefab.name} no tiene Zombie_Controller"); Destroy(go); return null; }
        return z;
    }

    // CONTRATO: lo llama el Zombie_Controller unos segundos después de morir.
    public void RecycleZombie(Zombie_Controller z)
    {
        if (!z || !active.Remove(z)) return;   // ya estaba en el pool (evita meterlo dos veces)
        waveOf.Remove(z);
        z.gameObject.SetActive(false);
        pool.Push(z);
    }

    IEnumerator RecycleLater(Zombie_Controller z, float seconds)
    {
        yield return new WaitForSeconds(seconds);
        recycleRoutines.Remove(z);
        RecycleZombie(z);
    }

    // Spawner cercano al jugador, sin aparecer a la vista y encima de él. Siempre devuelve un punto (no frena oleadas):
    //  1) los que están a minSpawnDistance o más; 2) si no hay, los cercanos fuera de la vista; 3) si no, el más lejano.
    // El zombie encerrado vuelve a entrar por un punto de aparición normal.
    public void RelocateTrapped(Zombie_Controller z)
    {
        if (z && z.agent && z.agent.enabled) z.agent.Warp(PickSpawnPosition());
    }

    // Un zombie sin camino hacia el jugador regresa a un punto de aparición desde donde sí lo hay.
    // Si no hay ninguno (el jugador está sobre un auto o una caja) se queda donde está: moverlo no serviría.
    public bool RelocateToReachable(Zombie_Controller z, Vector3 playerFeet)
    {
        if (!z || !z.agent || !z.agent.enabled) return false;
        if (!NavMesh.SamplePosition(playerFeet, out NavMeshHit goal, 2f, NavMesh.AllAreas)) return false;
        var path = new NavMeshPath();
        for (int i = 0; i < 6; i++)
        {
            if (!NavMesh.SamplePosition(PickSpawnPosition(), out NavMeshHit from, 3f, NavMesh.AllAreas)) continue;
            if (!NavMesh.CalculatePath(from.position, goal.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) continue;
            return z.agent.Warp(from.position);
        }
        return false;
    }

    Vector3 PickSpawnPosition()
    {
        var points = new List<Transform>();
        if (spawnPoints != null) foreach (var p in spawnPoints) if (p) points.Add(p);
        if (points.Count == 0) return transform.position;
        if (!playerTarget) return points[UnityEngine.Random.Range(0, points.Count)].position;

        Vector3 player = playerTarget.position;
        var valid = points.FindAll(p => Vector3.Distance(p.position, player) >= minSpawnDistance);
        if (valid.Count == 0)
            valid = points.FindAll(p => Vector3.Distance(p.position, player) >= HiddenSpawnMinDistance && !InPlayerView(p.position));
        if (valid.Count == 0) return FarthestFrom(points, player);
        points = valid;
        points.Sort((a, b) => Vector3.Distance(a.position, player).CompareTo(Vector3.Distance(b.position, player)));

        int choices = nearestSpawnChoices > 0 ? Mathf.Min(nearestSpawnChoices, points.Count) : points.Count;
        return points[UnityEngine.Random.Range(0, choices)].position;
    }

    static Vector3 FarthestFrom(List<Transform> points, Vector3 from)
    {
        Transform farthest = points[0];
        foreach (var p in points)
            if (Vector3.Distance(p.position, from) > Vector3.Distance(farthest.position, from)) farthest = p;
        return farthest.position;
    }

    // ¿El jugador vería aparecer un zombie aquí? Dentro del encuadre y sin nada que lo tape (el propio jugador no cuenta).
    bool InPlayerView(Vector3 point)
    {
        // Se usa la cámara guardada: Camera.main es null durante la cinemática del jefe.
        Camera cam = playerTarget.GetComponent<Camera>();
        if (!cam) return true;

        Vector3 chest = point + Vector3.up * 1.2f;
        Vector3 viewport = cam.WorldToViewportPoint(chest);
        if (viewport.z <= 0f || viewport.x < 0f || viewport.x > 1f || viewport.y < 0f || viewport.y > 1f) return false;

        Vector3 origin = playerTarget.position;
        Vector3 toPoint = chest - origin;
        int n = Physics.RaycastNonAlloc(origin, toPoint.normalized, viewHits, toPoint.magnitude, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
            if (!viewHits[i].collider.transform.IsChildOf(playerTarget.root)) return false;
        return true;
    }

    // Nivel 1: se reparten alrededor de la barricada; si ya cayó (o no hay), van por el jugador.
    Transform PickTarget()
    {
        if (barricadeDown || targets == null || targets.Length == 0) return playerTarget;
        Transform t = targets[targetIndex % targets.Length];
        targetIndex++;
        return t ? t : playerTarget;
    }

    // ------------------------------------------------------------------ Checkpoints

    // Oleadas agotadas (para el checkpoint).
    public bool[] GetClearedWaves()
    {
        var result = new bool[waves.Count];
        for (int i = 0; i < waves.Count; i++) result[i] = waveState[i] == WaveState.Cleared;
        return result;
    }

    // Checkpoint con la barricada de nuevo en pie: los zombies que aparezcan van otra vez a la barricada.
    public void ResetBarricadeTargets()
    {
        barricadeDown = barrincada == null || targets == null || targets.Length == 0;
    }

    // Al reintentar: se quitan los zombies y las oleadas a medias vuelven a empezar desde cero.
    // Las agotadas (antes del checkpoint o después) se quedan agotadas: los spawners no se repiten.
    public void ResetForCheckpoint(bool[] clearedAtCheckpoint)
    {
        // Un reciclaje pendiente podría llevarse a un zombie ya reutilizado.
        foreach (var routine in recycleRoutines.Values)
            if (routine != null) StopCoroutine(routine);
        recycleRoutines.Clear();

        for (int i = 0; i < waves.Count; i++)
        {
            if (waveRoutines[i] != null) { StopCoroutine(waveRoutines[i]); waveRoutines[i] = null; }
            waveSpawning[i] = false;
            bool cleared = waveState[i] == WaveState.Cleared
                           || (clearedAtCheckpoint != null && i < clearedAtCheckpoint.Length && clearedAtCheckpoint[i]);
            waveState[i] = cleared ? WaveState.Cleared : WaveState.NotStarted;
        }
        foreach (var z in active.ToArray()) RecycleZombie(z);
        Zombie_Controller.NotifyChasingCount(); // la música de combate no espera al siguiente cambio
    }

    // ------------------------------------------------------------------ Nivel 1: barricada y helicóptero

    // Lo llama Object_Hitbox cuando la barricada se destruye: ya no es derrota, los zombies van por el jugador.
    public void End_Fail()
    {
        if (barricadeDown) return;
        barricadeDown = true;
        if (radio_Fail && radio_Fail.clip) radio_Fail.PlayOneShot(radio_Fail.clip, GameSettings.SfxVolume);

        foreach (var z in active)
            if (z && !z.IsDead) z.target = playerTarget;

        GameEvents.RaiseRadioMessage("Dra. Sosa", "¡La barricada cayó! Vienen por ti, Marco. No dejes de moverte.");
    }

    // Llega el helicóptero (fin de la resistencia del Nivel 1).
    public void PlayExtractionEffects()
    {
        if (final) final.SetActive(true);
        if (radio_Success && radio_Success.clip) radio_Success.PlayOneShot(radio_Success.clip, GameSettings.SfxVolume);
    }
}

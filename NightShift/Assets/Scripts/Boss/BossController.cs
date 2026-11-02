using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Jefe final: Paciente Cero (GDD §11, §13 y §20).
//
// Máquina de estados propia (enum + switch), distinta de la de los zombies normales:
//
//   Dormido ──Activate()──► Rugido ──► Persigue ─┬─► CargaEmbestida (rugido + 1 s) ──► Embestida ─┬─► Aturdido (choca con pilar, 3 s)
//                                                │                                                └─► Recupera
//                                                ├─► PreparaGolpe (brazos arriba 0.8 s) ──► golpe de área ──► Recupera
//                                                └─► Invoca (solo fase 2, cada 20 s)
//   Cualquier estado ──vida 0──► Muerto (cinemática de 5 s)
//
// Fases por porcentaje de vida (nunca regresa a una fase anterior):
//   F1 100–60 %: embestida y golpe de área.
//   F2  60–25 %: además invoca 6 corredores cada 20 s; embestida más rápida.
//   F3  25–0 %: se regenera 5 HP/s y revienta tubos que crean charcos de ácido.
//
// Recibe daño por IDamageable (raycast de las armas) o por sus BossHitbox (la cabeza vale ×2).
[RequireComponent(typeof(NavMeshAgent))]
public class BossController : MonoBehaviour, IDamageable
{
    public enum BossState { Dormido, Rugido, Persigue, CargaEmbestida, Embestida, Aturdido, PreparaGolpe, Recupera, Invoca, Muerto }

    [Header("Vida (GDD §13)")]
    public float baseHealth = 4000f;  // el rifle hace 315 de daño/s: con menos, las fases apenas se verían
    [Tooltip("Lo asigna el integrador según la dificultad (Difficulty.EnemyHealthMultiplier).")]
    public float healthMultiplier = 1f;
    [Range(0f, 1f)] public float phase2Threshold = 0.60f;
    [Range(0f, 1f)] public float phase3Threshold = 0.25f;

    [Header("Movimiento")]
    public float chaseSpeed = 3.2f;
    public float chaseSpeedPhase3 = 4f;
    public float turnSpeed = 5f;              // giro manual mientras carga o golpea
    public float repathInterval = 0.25f;     // GDD §20: SetDestination cada 0.25 s
    public float decisionInterval = 0.2f;    // cada cuánto decide qué ataque usar

    [Header("Embestida (40 de daño, rugido + 1 s de carga)")]
    public float chargeWindup = 1f;
    public float chargeDamage = 40f;
    public float chargeSpeed = 12f;          // fase 1
    public float chargeSpeedFast = 17f;      // fases 2 y 3 (GDD: embestida más rápida)
    public float chargeMaxDistance = 16f;
    public float chargeMinRange = 6f;        // solo embiste si el jugador está lejos
    public float chargeMaxRange = 22f;
    public float chargeCooldown = 6f;
    public float chargeHitRadius = 2.2f;     // distancia a la que atropella al jugador
    public float pillarCheckRadius = 1.2f;   // detección de pilares delante del jefe
    public float stunDuration = 3f;

    [Header("Golpe de área (30 de daño a menos de 4 m)")]
    public float slamWindup = 0.8f;
    public float slamDamage = 30f;
    public float slamRadius = 4f;
    public float slamTriggerRange = 3.5f;    // distancia a la que decide golpear
    public float slamCooldown = 3f;
    public float recoveryTime = 1f;

    [Header("Fase 2: invocación de corredores")]
    public float summonInterval = 20f;
    public int summonCount = 6;
    public float summonRadius = 4f;
    public float summonScreamTime = 1.2f;    // telegrafía: grito agudo

    [Header("Fase 3: regeneración y charcos de ácido")]
    public float regenPerSecond = 5f;
    public float acidInterval = 7f;
    public float acidTelegraphTime = 1f;     // los tubos brillan verde antes de reventar
    public AcidPool acidPoolTemplate;        // plantilla inactiva en la escena (la crea BossSetup)

    [Header("Rugido al activarse o cambiar de fase")]
    public float roarDuration = 1.5f;

    [Header("Referencias (las asigna BossSetup)")]
    public Animator animator;                // parámetros: Speed (float), Attack, Die, Idle (triggers)
    public BossTube[] tubes;                 // tubos de HX-9 (brillan como telegrafía)
    public Light telegraphLight;             // luz roja al cargar la embestida
    public AudioSource voice;                // rugidos (se reproduce con pitch grave)
    public AudioSource deathVoice;

    [Header("Cinemática de muerte (GDD §13: cámara fija 5 s)")]
    public float deathCinematicDuration = 5f;
    public float modelHeight = 4.5f;         // alto aproximado del jefe escalado (para encuadrar)

    [Header("Radio de la Dra. Sosa")]
    public string radioSpeaker = "Dra. Sosa";
    [TextArea] public string radioPhase2 = "¡Está llamando a los demás! Acaba con los corredores antes de volver con él.";
    [TextArea] public string radioPhase3 = "¡Se está regenerando! No dejes de disparar y usa los barriles explosivos.";
    [TextArea] public string radioStunned = "¡Chocó con el pilar! Está aturdido, dispárale a la cabeza.";

    // ---------------- Estado público (lo lee el HUD, el flujo y la prueba automática)
    public BossState State => state;
    public int Phase => phase;
    public float Health => health;
    public float MaxHealth => maxHealth;
    public bool IsDead => state == BossState.Muerto;
    public bool IsActive => state != BossState.Dormido && state != BossState.Muerto;

    BossState state = BossState.Dormido;
    int phase = 1;
    float maxHealth;
    float health;
    bool lastHitWasHead;
    bool tookDamage;           // si ya recibió daño, no se recalcula la vida máxima
    bool pendingPhaseRoar;     // cambió de fase: ruge en cuanto termine el ataque actual
    bool stunHintShown;

    NavMeshAgent agent;
    Transform target;

    float stateTimer;          // tiempo dentro del estado actual
    float decisionTimer;
    float repathTimer;
    float lastChargeTime = -999f;
    float lastSlamTime = -999f;
    float summonTimer;
    float hudTimer;

    // Embestida
    Vector3 chargeDir;
    float chargeTraveled;
    bool chargeHitPlayer;
    float blockedTime;

    // Ácido
    float acidTimer;
    bool acidPending;
    Vector3 acidPosition;

    // Animación (velocidad calculada por desplazamiento, sirve también para agent.Move)
    Vector3 lastPosition;

    readonly List<Zombie_Controller> minions = new List<Zombie_Controller>();
    Vector3 homePosition;
    static readonly Collider[] overlapBuffer = new Collider[32];

    // =====================================================================
    // Ciclo de vida
    // =====================================================================

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        if (!animator) animator = GetComponentInChildren<Animator>();
        // El NavMeshAgent mueve al jefe; la animación no debe desplazarlo (root motion se escalaría ×2.5).
        if (animator) animator.applyRootMotion = false;
        if (telegraphLight) telegraphLight.enabled = false;

        RecalculateMaxHealth();
        lastPosition = transform.position;
        homePosition = transform.position;
    }

    void OnEnable() { GameEvents.PlayerDied += OnPlayerDied; }
    void OnDisable() { GameEvents.PlayerDied -= OnPlayerDied; }

    void Start()
    {
        // Mientras duerme no se mueve.
        if (AgentReady()) agent.isStopped = true;
    }

    void RecalculateMaxHealth()
    {
        maxHealth = Mathf.Max(1f, baseHealth * Mathf.Max(0.01f, healthMultiplier));
        health = maxHealth;
    }

    // Inicia el combate. Lo llama BossArenaTrigger o el sistema de flujo del nivel.
    public void Activate()
    {
        if (state != BossState.Dormido) return;
        // La vida del jefe sigue el modo de dificultad elegido (GDD §19).
        healthMultiplier = Difficulty.EnemyHealthMultiplier;
        if (!tookDamage) RecalculateMaxHealth();

        FindTarget();
        summonTimer = 0f;
        acidTimer = 0f;
        GameEvents.RaiseZombieAlerted(ZombieType.Jefe, transform.position);
        RaiseHealth();
        EnterState(BossState.Rugido);
    }

    void Update()
    {
        UpdateAnimatorSpeed();
        if (state == BossState.Dormido || state == BossState.Muerto) return;

        float dt = Time.deltaTime;
        if (dt <= 0f) return; // juego en pausa (Time.timeScale = 0)

        if (!target) FindTarget();
        stateTimer += dt;

        UpdatePhaseMechanics(dt);

        switch (state)
        {
            case BossState.Rugido:         TickRoar(); break;
            case BossState.Persigue:       TickChase(dt); break;
            case BossState.CargaEmbestida: TickChargeWindup(dt); break;
            case BossState.Embestida:      TickCharge(dt); break;
            case BossState.Aturdido:       TickStunned(); break;
            case BossState.PreparaGolpe:   TickSlamWindup(dt); break;
            case BossState.Recupera:       TickRecover(dt); break;
            case BossState.Invoca:         TickSummon(); break;
        }
    }

    // =====================================================================
    // Máquina de estados
    // =====================================================================

    void EnterState(BossState next)
    {
        state = next;
        stateTimer = 0f;

        switch (next)
        {
            case BossState.Rugido:
                StopAgent();
                SetTrigger("Idle");
                PlayVoice(0.55f);
                SetTubesGlow(0.6f);
                break;

            case BossState.Persigue:
                SetTelegraph(false);
                SetTubesGlow(phase == 3 ? 0.35f : 0f);
                ResumeAgent(phase == 3 ? chaseSpeedPhase3 : chaseSpeed);
                decisionTimer = 0f;
                repathTimer = 0f;
                break;

            case BossState.CargaEmbestida:
                // Telegrafía: rugido + luz roja + tubos brillando durante 1 s.
                StopAgent();
                PlayVoice(0.5f);
                SetTelegraph(true);
                SetTubesGlow(1f);
                GameEvents.RaiseZombieAttacked(ZombieType.Jefe, transform.position);
                break;

            case BossState.Embestida:
                CameraRecoil.ShakeCamera(0.8f);
                StopAgent();
                if (AgentReady()) agent.ResetPath();
                chargeDir = FlatDirectionToTarget();
                transform.rotation = Quaternion.LookRotation(chargeDir);
                chargeTraveled = 0f;
                chargeHitPlayer = false;
                blockedTime = 0f;
                lastChargeTime = Time.time;
                break;

            case BossState.Aturdido:
                StopAgent();
                SetTelegraph(false);
                SetTubesGlow(0f);
                SetTrigger("Idle");
                if (!stunHintShown)
                {
                    stunHintShown = true;
                    GameEvents.RaiseRadioMessage(radioSpeaker, radioStunned);
                }
                break;

            case BossState.PreparaGolpe:
                // Telegrafía: levanta los brazos 0.8 s (animación de ataque).
                StopAgent();
                SetTrigger("Attack");
                SetTubesGlow(0.8f);
                GameEvents.RaiseZombieAttacked(ZombieType.Jefe, transform.position);
                break;

            case BossState.Recupera:
                StopAgent();
                SetTelegraph(false);
                SetTubesGlow(phase == 3 ? 0.35f : 0f);
                break;

            case BossState.Invoca:
                // Telegrafía: grito agudo.
                StopAgent();
                SetTrigger("Idle");
                PlayVoice(1.4f);
                GameEvents.RaiseZombieAlerted(ZombieType.Jefe, transform.position);
                break;
        }
    }

    void TickRoar()
    {
        if (stateTimer >= roarDuration) EnterState(BossState.Persigue);
    }

    void TickChase(float dt)
    {
        if (!target) return;

        repathTimer -= dt;
        if (repathTimer <= 0f)
        {
            repathTimer = repathInterval;
            if (AgentReady()) agent.SetDestination(target.position);
        }

        decisionTimer -= dt;
        if (decisionTimer > 0f) return;
        decisionTimer = decisionInterval;

        float dist = FlatDistanceToTarget();

        if (pendingPhaseRoar)
        {
            pendingPhaseRoar = false;
            EnterState(BossState.Rugido);
        }
        else if (phase == 2 && summonTimer >= summonInterval)
        {
            EnterState(BossState.Invoca);
        }
        else if (dist <= slamTriggerRange && Time.time >= lastSlamTime + slamCooldown)
        {
            EnterState(BossState.PreparaGolpe);
        }
        else if (dist >= chargeMinRange && dist <= chargeMaxRange
                 && Time.time >= lastChargeTime + chargeCooldown
                 && HasLineOfSight())
        {
            EnterState(BossState.CargaEmbestida);
        }
    }

    void TickChargeWindup(float dt)
    {
        FaceTarget(dt);
        if (stateTimer >= chargeWindup) EnterState(BossState.Embestida);
    }

    void TickCharge(float dt)
    {
        float speed = phase >= 2 ? chargeSpeedFast : chargeSpeed;
        Vector3 before = transform.position;
        Vector3 step = chargeDir * speed * dt;

        // agent.Move avanza en línea recta respetando los bordes del NavMesh (paredes).
        if (AgentReady()) agent.Move(step);
        else transform.position += step;

        float moved = (transform.position - before).magnitude;
        chargeTraveled += moved;

        // ¿Atropelló al jugador? (una sola vez por embestida)
        if (!chargeHitPlayer && target && FlatDistanceToTarget() <= chargeHitRadius)
        {
            chargeHitPlayer = true;
            DamagePlayer(chargeDamage);
        }

        // ¿Chocó con un pilar? → aturdido 3 s (ventana de daño del GDD).
        if (HitPillarAhead())
        {
            EnterState(BossState.Aturdido);
            return;
        }

        // ¿Se quedó atorado contra una pared (avanza mucho menos de lo esperado)?
        if (moved < step.magnitude * 0.3f) blockedTime += dt; else blockedTime = 0f;

        if (chargeTraveled >= chargeMaxDistance || blockedTime > 0.15f)
            EnterState(BossState.Recupera);
    }

    void TickStunned()
    {
        if (stateTimer >= stunDuration) EnterState(BossState.Persigue);
    }

    void TickSlamWindup(float dt)
    {
        FaceTarget(dt);
        if (stateTimer < slamWindup) return;

        lastSlamTime = Time.time;
        if (target && FlatDistanceToTarget() < slamRadius) DamagePlayer(slamDamage);
        EnterState(BossState.Recupera);
    }

    void TickRecover(float dt)
    {
        FaceTarget(dt);
        if (stateTimer >= recoveryTime) EnterState(BossState.Persigue);
    }

    void TickSummon()
    {
        if (stateTimer < summonScreamTime) return;
        SpawnMinions();
        summonTimer = 0f;
        EnterState(BossState.Persigue);
    }

    // =====================================================================
    // Mecánicas por fase (corren en paralelo a la FSM)
    // =====================================================================

    void UpdatePhaseMechanics(float dt)
    {
        if (phase == 2) summonTimer += dt;

        if (phase == 3)
        {
            // Regeneración: tope en el umbral de la fase 3 para que no "escape" a la fase 2.
            float cap = maxHealth * phase3Threshold;
            if (health < cap)
            {
                health = Mathf.Min(cap, health + regenPerSecond * dt);
                hudTimer -= dt;
                if (hudTimer <= 0f) { hudTimer = 0.25f; RaiseHealth(); }
            }

            UpdateAcid(dt);
        }
    }

    void UpdateAcid(float dt)
    {
        acidTimer += dt;

        if (!acidPending && acidTimer >= acidInterval)
        {
            // Telegrafía: los tubos brillan verde y se marca dónde caerá (donde está el jugador ahora).
            acidPending = true;
            acidTimer = 0f;
            acidPosition = target ? target.position : transform.position;
            SetTubesGlow(1f);
        }
        else if (acidPending && acidTimer >= acidTelegraphTime)
        {
            acidPending = false;
            acidTimer = 0f;
            SpawnAcidPool(acidPosition);
            if (state == BossState.Persigue) SetTubesGlow(0.35f);
        }
    }

    void SpawnAcidPool(Vector3 position)
    {
        if (!acidPoolTemplate) return;
        if (NavMesh.SamplePosition(position, out NavMeshHit hit, 3f, NavMesh.AllAreas)) position = hit.position;

        AcidPool pool = Instantiate(acidPoolTemplate, position + Vector3.up * 0.03f, Quaternion.identity);
        pool.gameObject.SetActive(true);
    }

    void SpawnMinions()
    {
        var manager = FindFirstObjectByType<Zombies_Manager>();
        if (!manager)
        {
            Debug.LogWarning("[BossController] No hay Zombies_Manager en la escena: no se pueden invocar corredores.");
            return;
        }

        minions.RemoveAll(z => !z || z.IsDead);
        for (int i = 0; i < summonCount; i++)
        {
            // Repartidos en círculo alrededor del jefe, sobre el NavMesh.
            float angle = i * 360f / summonCount;
            Vector3 pos = transform.position + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * summonRadius;
            if (NavMesh.SamplePosition(pos, out NavMeshHit hit, 3f, NavMesh.AllAreas)) pos = hit.position;

            Zombie_Controller z = manager.SpawnAt(ZombieType.Corredor, pos);
            if (z) minions.Add(z);
        }
    }

    // =====================================================================
    // Daño recibido
    // =====================================================================

    // IDamageable: daño genérico (raycast al cuerpo, explosiones...).
    public void TakeDamage(float amount, Vector3 hitPoint, Vector3 hitNormal) => ApplyDamage(amount, false);

    // Punto único de entrada del daño. headshot lo indica BossHitbox de la cabeza.
    public void ApplyDamage(float amount, bool headshot)
    {
        if (state == BossState.Muerto || amount <= 0f) return;
        if (state == BossState.Dormido) { Activate(); return; } // si le disparan antes de entrar a la arena
        if (state == BossState.Rugido) return; // inmune mientras ruge: cada fase se alcanza a ver

        tookDamage = true;
        lastHitWasHead = headshot;
        health = Mathf.Max(0f, health - amount);

        if (health <= 0f) { Die(); return; }

        UpdatePhase();
        RaiseHealth();
    }

    void UpdatePhase()
    {
        float t = health / maxHealth;
        int newPhase = t <= phase3Threshold ? 3 : (t <= phase2Threshold ? 2 : 1);
        if (newPhase <= phase) return; // las fases solo avanzan

        phase = Mathf.Min(phase + 1, newPhase); // una por impacto, nunca se salta una fase
        pendingPhaseRoar = true;

        if (phase == 2)
        {
            summonTimer = summonInterval; // invoca en cuanto termine el rugido
            GameEvents.RaiseRadioMessage(radioSpeaker, radioPhase2);
        }
        else if (phase == 3)
        {
            acidTimer = acidInterval; // el primer charco sale enseguida
            GameEvents.RaiseRadioMessage(radioSpeaker, radioPhase3);
        }
    }

    void RaiseHealth() => GameEvents.RaiseBossHealthChanged(health / maxHealth, phase);

    // =====================================================================
    // Muerte y cinemática
    // =====================================================================

    void Die()
    {
        state = BossState.Muerto;
        stateTimer = 0f;
        acidPending = false;

        StopAgent();
        if (agent) agent.enabled = false;
        SetTelegraph(false);
        SetTubesGlow(0f);
        SetTrigger("Die");
        if (deathVoice && deathVoice.clip) deathVoice.PlayOneShot(deathVoice.clip, GameSettings.SfxVolume);
        else PlayVoice(0.4f);

        // Las balas ya no deben chocar con el cadáver.
        foreach (var col in GetComponentsInChildren<Collider>()) col.enabled = false;

        // Los corredores invocados mueren con él (el jugador no queda peleando durante la cinemática).
        foreach (var z in minions)
            if (z && z.isActiveAndEnabled && !z.IsDead) z.End_Die();
        minions.Clear();

        // Durante la cinemática el jugador no controla nada: nada debe poder matarlo.
        if (PlayerHealth.Instance) PlayerHealth.Instance.damageEnabled = false;
        DestroyAcidPools();

        GameEvents.RaiseBossHealthChanged(0f, phase);
        GameEvents.RaiseZombieKilled(ZombieType.Jefe, lastHitWasHead);

        StartCoroutine(DeathSequence());
    }

    IEnumerator DeathSequence()
    {
        yield return BossDeathCinematic.Play(transform, deathCinematicDuration, modelHeight);
        GameEvents.RaiseBossHealthChanged(-1f, 0); // oculta la barra del jefe
        GameEvents.RaiseObjectiveEvent("jefe_derrotado");
    }

    void DestroyAcidPools()
    {
        foreach (var p in FindObjectsByType<AcidPool>(FindObjectsSortMode.None))
            if (p.gameObject.activeSelf) Destroy(p.gameObject);
    }

    // Reintento desde checkpoint: el jefe regresa a su lugar con la vida del inicio de su fase actual
    // y vuelve a despertar cuando el jugador entra de nuevo a la arena.
    public void OnRetry()
    {
        if (state == BossState.Muerto) return;
        minions.Clear();
        DestroyAcidPools();
        state = BossState.Dormido;
        acidPending = false;
        pendingPhaseRoar = false;
        SetTelegraph(false);
        SetTubesGlow(0f);
        float top = phase >= 3 ? phase3Threshold : (phase == 2 ? phase2Threshold : 1f);
        health = maxHealth * top;
        if (agent && agent.enabled) agent.Warp(homePosition); else transform.position = homePosition;
        StopAgent();
        GameEvents.RaiseBossHealthChanged(-1f, 0);
        var trigger = FindFirstObjectByType<BossArenaTrigger>();
        if (trigger) trigger.Rearm();
    }

    void OnPlayerDied()
    {
        // El jugador murió: el jefe deja de atacar (el flujo del nivel decide qué sigue).
        if (state == BossState.Muerto) return;
        StopAgent();
        SetTelegraph(false);
        state = BossState.Dormido;
        SetTrigger("Idle");
    }

    // =====================================================================
    // Utilidades
    // =====================================================================

    void FindTarget()
    {
        if (PlayerHealth.Instance) { target = PlayerHealth.Instance.transform; return; }
        var player = FindFirstObjectByType<FPS_PlayerController>();
        if (player) { target = player.transform; return; }
        if (Camera.main) target = Camera.main.transform;
    }

    void DamagePlayer(float amount)
    {
        var ph = PlayerHealth.Instance;
        if (ph && !ph.IsDead) ph.TakeDamage(amount * Difficulty.EnemyDamageMultiplier, transform.position);
    }

    bool AgentReady() => agent && agent.enabled && agent.isOnNavMesh;

    void StopAgent()
    {
        if (!AgentReady()) return;
        agent.isStopped = true;
        agent.velocity = Vector3.zero;
        agent.updateRotation = false; // mientras ataca, el jefe gira por código (FaceTarget)
    }

    void ResumeAgent(float speed)
    {
        if (!AgentReady()) return;
        agent.speed = speed;
        agent.updateRotation = true;
        agent.isStopped = false;
    }

    float FlatDistanceToTarget()
    {
        if (!target) return float.MaxValue;
        Vector3 d = target.position - transform.position;
        d.y = 0f;
        return d.magnitude;
    }

    Vector3 FlatDirectionToTarget()
    {
        if (!target) return transform.forward;
        Vector3 d = target.position - transform.position;
        d.y = 0f;
        return d.sqrMagnitude > 0.001f ? d.normalized : transform.forward;
    }

    void FaceTarget(float dt)
    {
        Vector3 dir = FlatDirectionToTarget();
        Quaternion look = Quaternion.LookRotation(dir);
        transform.rotation = Quaternion.Slerp(transform.rotation, look, dt * turnSpeed);
    }

    // Línea de visión del pecho del jefe al pecho del jugador, ignorando los colliders del jefe y del jugador.
    bool HasLineOfSight()
    {
        if (!target) return false;
        Vector3 from = transform.position + Vector3.up * (modelHeight * 0.6f);
        Vector3 to = target.position + Vector3.up * 1.2f;
        Vector3 dir = to - from;

        RaycastHit[] hits = Physics.RaycastAll(from, dir.normalized, dir.magnitude, ~0, QueryTriggerInteraction.Ignore);
        foreach (var h in hits)
        {
            if (h.transform.IsChildOf(transform) || h.transform.IsChildOf(target)) continue;
            return false; // algo se interpone (pared, pilar...)
        }
        return true;
    }

    // Busca un BossPillar justo delante del jefe.
    bool HitPillarAhead()
    {
        Vector3 center = transform.position + chargeDir * (agent ? agent.radius * transform.lossyScale.x : 0.6f)
                         + Vector3.up * 1f;
        int count = Physics.OverlapSphereNonAlloc(center, pillarCheckRadius, overlapBuffer, ~0, QueryTriggerInteraction.Collide);
        for (int i = 0; i < count; i++)
        {
            if (!overlapBuffer[i].GetComponentInParent<BossPillar>()) continue;
            // Solo cuenta un pilar que de verdad esté adelante, no a un lado ni atrás.
            Vector3 toPillar = overlapBuffer[i].bounds.center - transform.position;
            toPillar.y = 0f;
            if (Vector3.Dot(toPillar.normalized, chargeDir) > 0.5f) return true;
        }
        return false;
    }

    void UpdateAnimatorSpeed()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;
        // Velocidad real (incluye agent.Move de la embestida), dividida entre la escala para que
        // el blend tree de caminar/correr de los zombies se vea proporcionado.
        float speed = (transform.position - lastPosition).magnitude / dt;
        lastPosition = transform.position;
        if (animator) animator.SetFloat("Speed", speed / Mathf.Max(0.01f, transform.localScale.x));
    }

    void SetTrigger(string name)
    {
        if (animator) animator.SetTrigger(name);
    }

    void PlayVoice(float pitch)
    {
        if (!voice || !voice.clip) return;
        voice.pitch = pitch;
        voice.PlayOneShot(voice.clip, GameSettings.SfxVolume);
    }

    void SetTelegraph(bool on)
    {
        if (telegraphLight) telegraphLight.enabled = on;
    }

    void SetTubesGlow(float amount)
    {
        if (tubes == null) return;
        foreach (var t in tubes) if (t) t.SetGlow(amount);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.3f, 0.2f, 0.8f);
        Gizmos.DrawWireSphere(transform.position, slamRadius);
        Gizmos.color = new Color(0.2f, 0.8f, 0.4f, 0.5f);
        Gizmos.DrawWireSphere(transform.position, chargeMinRange);
        Gizmos.DrawWireSphere(transform.position, chargeMaxRange);
    }
}

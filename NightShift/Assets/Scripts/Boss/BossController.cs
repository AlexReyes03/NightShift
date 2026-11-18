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
//   F3  25–0 %: se regenera 5 HP/s; sus tubos brillan y cae un charco de ácido donde estaba el jugador.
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
    public float pillarCheckRadius = 0.5f;   // detección de pilares delante del jefe (el Nivel 3 guarda su propio valor)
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
    public Animator animator;                // parámetros: Speed, MoveSpeed (float), Attack, Die, Idle (triggers)
    public BossTube[] tubes;                 // tubos de HX-9 (brillan como telegrafía)
    public Light telegraphLight;             // luz roja al cargar la embestida
    public AudioSource voice;                // rugidos (se reproduce con pitch grave)
    public AudioSource deathVoice;

    [Header("Cinemática de muerte (GDD §13: 5 s, la cámara se acerca y sigue la caída)")]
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

    static readonly Color BossTint = new Color(0.62f, 0.72f, 0.62f, 1f);
    const float VoiceMaxDistance = 70f;
    const float StunSwaySpeed = 9f;
    const float StunSwayDegrees = 9f;
    const float VisibilityLightRange = 9f;
    const float VisibilityLightIntensity = 2.5f;
    Quaternion modelRestRotation = Quaternion.identity;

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
    Coroutine rearmRoutine;
    const float RetryGraceSeconds = 3f; // al reintentar cerca de la arena, tiempo antes de que pueda despertar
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
        if (animator) modelRestRotation = animator.transform.localRotation;
        CreateVisibilityLight();
        ApplyBossTint();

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
        UpdateAmmoSupply(dt);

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
        ResetModelTilt();
        bool leavingPose = HasOwnClip(state);
        state = next;
        if (leavingPose && !HasOwnClip(next)) CrossFade(IdleClipState);
        stateTimer = 0f;

        switch (next)
        {
            case BossState.Rugido:
                StopAgent();
                SetTrigger("Attack"); // levanta los brazos al rugir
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
                CrossFade("Boss_Embestida");
                chargeTraveled = 0f;
                chargeHitPlayer = false;
                blockedTime = 0f;
                lastChargeTime = Time.time;
                break;

            case BossState.Aturdido:
                StopAgent();
                SetTelegraph(false);
                SetTubesGlow(0f);
                CrossFade("Boss_Aturdido");
                if (!stunHintShown)
                {
                    stunHintShown = true;
                    GameEvents.RaiseRadioMessage(radioSpeaker, radioStunned);
                }
                break;

            case BossState.PreparaGolpe:
                // Telegrafía: levanta los brazos 0.8 s con su propio golpe.
                StopAgent();
                CrossFade("Boss_Golpe");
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
                SetTrigger("Attack"); // levanta los brazos para llamar a los corredores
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
        if (stateTimer >= stunDuration) { EnterState(BossState.Persigue); return; }
        // El clip de aturdido lleva el cuerpo; el tambaleo extra se va calmando.
        if (!animator || animator.transform == transform) return;
        float calm = 1f - stateTimer / stunDuration;
        animator.transform.localRotation = modelRestRotation * Quaternion.Euler(
            Mathf.Sin(stateTimer * StunSwaySpeed) * StunSwayDegrees * calm,
            0f,
            Mathf.Cos(stateTimer * StunSwaySpeed * 0.7f) * StunSwayDegrees * calm);
    }

    void ResetModelTilt()
    {
        if (animator && animator.transform != transform) animator.transform.localRotation = modelRestRotation;
    }

    // Verde grisáceo del GDD. Debe aplicarse al jugar: el MaterialPropertyBlock no se guarda en la escena.
    void ApplyBossTint()
    {
        var block = new MaterialPropertyBlock();
        foreach (var rend in GetComponentsInChildren<Renderer>(true))
        {
            rend.GetPropertyBlock(block);
            block.SetColor("_BaseColor", BossTint);
            block.SetColor("_Color", BossTint);
            rend.SetPropertyBlock(block);
        }
    }

    // El jefe viene de un prefab sin audio: la voz usa los rugidos de GameSfx, con el tono de cada momento.
    void EnsureVoice()
    {
        if (voice && voice.clip) return;
        if (!voice)
        {
            voice = gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.spatialBlend = 1f;
            voice.maxDistance = VoiceMaxDistance;
        }
        var sfx = GameSfx.Instance;
        if (sfx && sfx.bossRoarClips != null && sfx.bossRoarClips.Length > 0) voice.clip = sfx.bossRoarClips[0];
    }

    // El traje verde se perdía en la iluminación verde del laboratorio: una luz neutra lo despega del fondo.
    void CreateVisibilityLight()
    {
        var go = new GameObject("Luz_Visibilidad");
        go.transform.SetParent(transform, false);
        go.transform.position = transform.position + Vector3.up * (modelHeight * 0.7f);
        var bodyLight = go.AddComponent<Light>();
        bodyLight.type = LightType.Point;
        bodyLight.color = new Color(1f, 0.93f, 0.82f);
        bodyLight.range = VisibilityLightRange;
        bodyLight.intensity = VisibilityLightIntensity;
        bodyLight.shadows = LightShadows.None;
        bodyLight.renderMode = LightRenderMode.ForcePixel;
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
        ResetModelTilt();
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
        // Si el jugador cayó en el mismo instante (un barril), la cinemática espera al reintento:
        // apaga los Canvas y dejaría oculta la pantalla de derrota.
        while (PlayerHealth.Instance && PlayerHealth.Instance.IsDead) yield return null;

        yield return BossDeathCinematic.Play(transform, deathCinematicDuration, modelHeight);
        // Die() lo apagó para la cinemática; pueden quedar oleadas por jugar.
        if (PlayerHealth.Instance) PlayerHealth.Instance.damageEnabled = true;
        GameEvents.RaiseBossHealthChanged(-1f, 0); // oculta la barra del jefe
        // LevelDirector cuenta el evento aunque su paso no esté activo: DerrotarJefe se cumple al llegar.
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
        ResetModelTilt();
        minions.Clear();
        DestroyAcidPools();
        state = BossState.Dormido;
        acidPending = false;
        pendingPhaseRoar = false;
        SetTelegraph(false);
        SetTubesGlow(0f);
        float top = phase >= 3 ? phase3Threshold : (phase == 2 ? phase2Threshold : 1f);
        health = maxHealth * top;
        ResupplyOnRetry();
        if (agent && agent.enabled) agent.Warp(homePosition); else transform.position = homePosition;
        StopAgent();
        GameEvents.RaiseBossHealthChanged(-1f, 0);
        var trigger = FindFirstObjectByType<BossArenaTrigger>();
        if (trigger)
        {
            if (rearmRoutine != null) StopCoroutine(rearmRoutine);
            rearmRoutine = StartCoroutine(RearmAfterGrace(trigger));
        }
    }

    // La pelea nunca debe quedar imposible por falta de balas: con la pistola casi no se le hace daño al jefe.
    const int RifleAmmoFloor = 30;
    const float SupplyInterval = 12f;
    float supplyTimer;
    Pickup supplyDrop;

    static int RifleAmmoLeft()
    {
        var wm = WeaponManager.Instance;
        var rifle = wm ? wm.GetWeapon(WeaponType.Rifle) : null;
        return rifle ? rifle.Magazine + rifle.Reserve : int.MaxValue;
    }

    // Con poco rifle, cada 12 s cae una caja cerca del jugador (la Dra. Sosa manda suministro).
    void UpdateAmmoSupply(float dt)
    {
        if (state == BossState.Dormido || state == BossState.Muerto || !target) return;
        supplyTimer += dt;
        if (supplyTimer < SupplyInterval || supplyDrop || RifleAmmoLeft() >= RifleAmmoFloor) return;
        for (int i = 0; i < 6; i++)
        {
            Vector2 ring = Random.insideUnitCircle.normalized * Random.Range(3f, 7f);
            Vector3 candidate = target.position + new Vector3(ring.x, 0f, ring.y);
            if (!UnityEngine.AI.NavMesh.SamplePosition(candidate, out var hit, 2f, UnityEngine.AI.NavMesh.AllAreas)) continue;
            supplyDrop = PickupFactory.Spawn(PickupKind.Municion, WeaponType.Rifle, hit.position);
            supplyTimer = 0f;
            return;
        }
    }

    // Reintentar con el cargador vacío no serviría de nada: se repone lo mínimo para volver a intentarlo.
    void ResupplyOnRetry()
    {
        supplyTimer = 0f;
        int missing = RifleAmmoFloor * 2 - RifleAmmoLeft();
        if (missing > 0 && WeaponManager.Instance) WeaponManager.Instance.AddAmmo(WeaponType.Rifle, missing);
    }

    // El checkpoint puede quedar dentro de la arena: el jugador tiene unos segundos antes de que despierte.
    IEnumerator RearmAfterGrace(BossArenaTrigger trigger)
    {
        yield return new WaitForSeconds(RetryGraceSeconds);
        rearmRoutine = null;
        if (state == BossState.Dormido) trigger.Rearm();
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
        // El trigger pudo quedar armado si ya estaba en Idle: haría Caminar → Idle → Caminar al primer paso.
        if (animator) animator.ResetTrigger("Idle");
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

    // Busca un BossPillar justo delante del jefe. Revisa casi toda su altura (cápsula vertical), no solo un punto:
    // el collider del pilar 2 empieza a 1.58 m del suelo y una esfera de 0.5 m a 1 m de altura no lo alcanzaría.
    bool HitPillarAhead()
    {
        Vector3 front = transform.position + chargeDir * (agent ? agent.radius * transform.lossyScale.x : 0.6f);
        Vector3 bottom = front + Vector3.up * pillarCheckRadius;
        Vector3 top = front + Vector3.up * Mathf.Max(pillarCheckRadius, modelHeight * 0.8f);
        int count = Physics.OverlapCapsuleNonAlloc(bottom, top, pillarCheckRadius, overlapBuffer, ~0, QueryTriggerInteraction.Collide);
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
        // Velocidad real (incluye agent.Move de la embestida), dividida entre la escala. Speed decide entre
        // quieto y caminar; MoveSpeed acelera el clip de caminar para que el jefe no patine.
        float speed = (transform.position - lastPosition).magnitude / dt;
        lastPosition = transform.position;
        if (!animator) return;
        float scale = Mathf.Max(0.01f, transform.localScale.x);
        animator.SetFloat("Speed", speed / scale);
        animator.SetFloat("MoveSpeed", Mathf.Max(0.5f, speed / scale / 2f));
    }

    const string IdleClipState = "Anim_Zombie_Idle_1";

    // Embestida, aturdido y golpe tienen clip propio; al salir de ellos se regresa a quieto.
    static bool HasOwnClip(BossState s) => s == BossState.Embestida || s == BossState.Aturdido || s == BossState.PreparaGolpe;

    void CrossFade(string animatorState)
    {
        if (animator) animator.CrossFadeInFixedTime(animatorState, 0.15f, 0);
    }

    void SetTrigger(string name)
    {
        if (animator) animator.SetTrigger(name);
    }

    void PlayVoice(float pitch)
    {
        EnsureVoice();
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

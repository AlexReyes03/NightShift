using System.Collections;
using UnityEngine;
using UnityEngine.AI;

// IA de los zombies (GDD §12 "Enemigos" y §20 "Inteligencia Artificial").
// Máquina de estados con enum + switch:
//   Idle → (detecta al jugador o recibe daño) → Persigue → (en alcance) → Ataca
//   Persigue → (lo pierde de vista 5 s) → Busca (va a la última posición conocida, espera 3 s) → Idle
//   Cualquiera → Muere (vida ≤ 0)
// Extra del Nivel 1: Asedio = caminar al punto de la barricada (target) y golpearla mientras siga en pie.
// Tipos (Configure): Caminante, Corredor (zigzag) y Tanque (no deja de perseguir, más grande y rojizo).
[RequireComponent(typeof(NavMeshAgent))]
public class Zombie_Controller : MonoBehaviour
{
    public enum State { Idle, Siege, Chase, Attack, Search, Charge, Dead }

    // Valores de un tipo de zombie (tabla del GDD §12).
    [System.Serializable]
    public struct Stats
    {
        public float maxHealth;
        public float speed;            // m/s
        public float damage;           // por golpe al jugador
        public float attackRange;      // m
        public float detectionRadius;  // m
        public float attackCooldown;   // s entre golpes
    }

    [Header("Refs")]
    [Tooltip("Punto de la barricada (Marker_Target_*) que asigna Zombies_Manager. Vacío = no hay barricada: va por el jugador.")]
    public Transform target;
    public Animator animator;              // parámetros: "Speed" (float), "Attack" y "Die" (triggers)
    public NavMeshAgent agent;

    [Header("Tipo (GDD §12)")]
    public ZombieType type = ZombieType.Caminante;
    public Stats walker = new Stats { maxHealth = 60f, speed = 2f, damage = 10f, attackRange = 1.5f, detectionRadius = 15f, attackCooldown = 1.2f };
    public Stats runner = new Stats { maxHealth = 35f, speed = 6f, damage = 15f, attackRange = 1.5f, detectionRadius = 15f, attackCooldown = 1f };
    public Stats tank = new Stats { maxHealth = 400f, speed = 1.8f, damage = 35f, attackRange = 2f, detectionRadius = 15f, attackCooldown = 2f };

    [Header("IA (GDD §20)")]
    public float tickInterval = 0.2f;        // cada cuánto piensa (cerca del jugador)
    public float farDistance = 40f;          // más lejos de esto...
    public float farTickInterval = 1f;       // ...piensa una vez por segundo
    public float loseSightDistance = 25f;
    public float loseSightTime = 5f;
    public float searchWaitTime = 3f;
    public float hitDelay = 0.8f;            // el daño llega cuando la mano golpea, no al empezar la animación
    public float wakeUpDelay = 1.5f;         // al aparecer espera un momento antes de moverse
    public float zigzagInterval = 0.5f;      // Corredor
    public float zigzagAmplitude = 1.5f;
    public float turnSpeed = 8f;

    [Header("Embestida del Tanque (GDD §20)")]
    public float chargeMinDistance = 6f;
    public float chargeMaxDistance = 10f;
    public float chargeSpeedMultiplier = 4f;   // 1.8 m/s × 4 ≈ 7 m/s
    public float chargeMaxDuration = 1.6f;
    public float chargeCooldown = 6f;
    float chargeUntil, nextChargeTime;
    bool chargeHit;
    Vector3 chargeTarget;

    [Header("Golpes y botín")]
    public float knockbackDuration = 0.25f;
    [Range(0f, 1f)] public float walkerAmmoDropChance = 0.2f; // "ocasionalmente suelta munición de pistola"
    public float deathDelay = 3f;            // tiempo de la animación de muerte antes de volver al pool

    [Header("Audio")]
    public AudioSource sFX_Normal;
    public AudioSource sFX_Die;

    public Zombies_Manager zombies_Manager;

    // Zombies abatidos en la partida (lo usa la prueba automática).
    public static int Kills;
    // Zombies persiguiendo o atacando al jugador (para la música de combate).
    static int chasingCount;

    public bool IsDead => state == State.Dead;
    public State CurrentState => state;

    State state = State.Idle;
    Stats stats;
    float health;
    Transform player;
    bool provoked;              // el jugador le hizo daño (o es un tanque que ya lo vio): no lo suelta
    bool lastHitHeadshot;
    bool countedAsChaser;
    const float BarricadeStrikeDelay = 0.5f;
    float barricadeStrikeAt;    // momento en que el golpe en curso daña la barricada (0 = ninguno)
    bool faceGoal;              // girar hacia el objetivo mientras está quieto golpeando
    Vector3 lastKnownPlayerPos;
    float normalVoiceVolume = 1f;
    float lostTimer, searchUntil, searchDeadline, wakeTime;
    float nextTickTime, nextAttackTime, nextPathCheck, nextZigzag;
    float currentTick;
    bool pathOk;
    float zigzagOffset;
    Vector3 knockVelocity;
    float knockUntil;
    Vector3 baseScale;
    Renderer[] renderers;
    NavMeshPath path;

    static readonly int SpeedParam = Animator.StringToHash("Speed");
    static readonly int MoveSpeedParam = Animator.StringToHash("MoveSpeed");
    static readonly int AttackParam = Animator.StringToHash("Attack");
    static readonly int DieParam = Animator.StringToHash("Die");

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { Kills = 0; chasingCount = 0; }

    // Avisa el conteo actual. Lo usa Zombies_Manager al reintentar, porque OnDisable baja el conteo sin evento.
    public static void NotifyChasingCount() => GameEvents.RaiseChasingCountChanged(chasingCount);

    void Awake()
    {
        if (!agent) agent = GetComponent<NavMeshAgent>();
        if (!animator) animator = GetComponentInChildren<Animator>();
        renderers = GetComponentsInChildren<Renderer>(true);
        if (sFX_Normal) normalVoiceVolume = sFX_Normal.volume;
        // El NavMeshAgent mueve al zombie; la animación no debe desplazarlo.
        if (animator) animator.applyRootMotion = false;
        baseScale = transform.localScale;
        path = new NavMeshPath();
        currentTick = tickInterval;
        wakeTime = Time.time + wakeUpDelay;
        ApplyType();
    }

    void OnDisable()
    {
        // Al desactivarse (pool o cambio de escena) deja de contar como perseguidor.
        // No se lanza el evento: en un cambio de escena los que escuchan ya podrían no existir.
        // Al reintentar lo lanza Zombies_Manager con NotifyChasingCount, cuando ya recicló a todos.
        if (countedAsChaser) { countedAsChaser = false; chasingCount--; }
    }

    // ---------------------------------------------------------------- Tipos

    // Cambia el tipo: vida, velocidad, daño y aspecto (GDD §12).
    public virtual void Configure(ZombieType t)
    {
        type = t;
        ApplyType();
    }

    Stats StatsFor(ZombieType t)
    {
        switch (t)
        {
            case ZombieType.Corredor: return runner;
            case ZombieType.Tanque:
            case ZombieType.Jefe: return tank;   // el jefe tiene su propia IA; por si acaso usa la del tanque
            default: return walker;
        }
    }

    void ApplyType()
    {
        stats = StatsFor(type);
        health = stats.maxHealth * Difficulty.EnemyHealthMultiplier; // GDD §19: modos Fácil / Normal / Difícil
        if (agent)
        {
            agent.speed = stats.speed;
            agent.stoppingDistance = stats.attackRange * 0.8f;
            // Menor número = más prioridad: los demás zombies le abren paso al tanque ("empuja a otros").
            agent.avoidancePriority = type == ZombieType.Tanque ? 10 : type == ZombieType.Corredor ? 40 : 50;
        }
        ApplyLook();
    }

    // Diferencia visual sin crear materiales: escala y colores con MaterialPropertyBlock.
    // El shader de los zombies Synty usa _BloodColor y _EmissiveColor (ojos); _BaseColor se ignora si el shader no la tiene.
    void ApplyLook()
    {
        float scale = type == ZombieType.Tanque ? 1.3f : type == ZombieType.Corredor ? 0.95f : 1f;
        transform.localScale = baseScale * scale;

        var block = new MaterialPropertyBlock(); // vacío = material original (Caminante)
        if (type == ZombieType.Tanque)
        {
            block.SetColor("_BloodColor", new Color(0.25f, 0.02f, 0.02f));
            block.SetColor("_EmissiveColor", new Color(1.5f, 0.1f, 0.05f));
            block.SetColor("_BaseColor", new Color(0.8f, 0.55f, 0.55f));
        }
        else if (type == ZombieType.Corredor)
        {
            block.SetColor("_BloodColor", new Color(0.2f, 0.35f, 0.1f));
            block.SetColor("_EmissiveColor", new Color(0.3f, 1.2f, 0.45f));
            block.SetColor("_BaseColor", new Color(0.75f, 0.9f, 0.75f));
        }
        foreach (var r in renderers) if (r) r.SetPropertyBlock(block);
    }

    // ---------------------------------------------------------------- Ciclo

    void Update()
    {
        if (IsDead) return;

        if (Time.time < knockUntil) ApplyKnockback();

        if (animator && animator.enabled && agent)
            SetLocomotion(agent.velocity.magnitude);

        if (faceGoal) FaceTowards(GoalPosition);

        if (Time.time >= wakeTime && Time.time >= nextTickTime)
        {
            nextTickTime = Time.time + currentTick;
            TickAI();
        }
    }

    // Speed decide quieto, caminar o correr; MoveSpeed ajusta la cadencia para que no patine.
    void SetLocomotion(float speed)
    {
        animator.SetFloat(SpeedParam, speed);
        animator.SetFloat(MoveSpeedParam, Mathf.Max(0.5f, speed / 2f));
    }

    // Si ya está en el clip de ataque lo reinicia con una mezcla corta, sin salto de pose;
    // así el trigger tampoco queda armado para después.
    void PlayAttack()
    {
        if (!animator) return;
        AnimatorStateInfo info = animator.GetCurrentAnimatorStateInfo(0);
        if (info.IsTag("Attack")) animator.CrossFade(info.fullPathHash, 0.1f, 0, 0f);
        else animator.SetTrigger(AttackParam);
    }

    // Red de seguridad: un zombie encerrado dejaría sin cumplir "elimina a los restantes" y la partida no avanzaría.
    // Si lleva 20 s casi en el mismo lugar sin poder atacar, regresa a otro punto de aparición.
    const float TrappedSeconds = 20f;
    Vector3 trappedAnchor;
    float trappedSince;

    // También cuenta el que se mueve pero no tiene camino: separado del jugador por una pared, lo sigue de un lado
    // a otro sin llegar nunca, y la regla de los 20 s en el mismo lugar no lo detecta.
    const float NoPathSeconds = 10f;
    float noPathSince;
    float nextNoPathCheck;

    void CheckTrapped(float dist)
    {
        bool waitingOnPurpose = HasBarricadeGoal || !PlayerAlive || state == State.Attack || dist <= stats.attackRange + 0.5f;
        if (waitingOnPurpose) noPathSince = Time.time;
        else if (Time.time >= nextNoPathCheck)
        {
            nextNoPathCheck = Time.time + 1f;
            if (PathToPlayerComplete()) noPathSince = Time.time;
            else if (Time.time - noPathSince >= NoPathSeconds && zombies_Manager && AgentReady)
            {
                noPathSince = Time.time;
                if (zombies_Manager.RelocateToReachable(this, player.position))
                {
                    trappedAnchor = transform.position;
                    trappedSince = Time.time;
                    provoked = true;
                    StartChase();
                    return;
                }
            }
        }

        if (waitingOnPurpose || (transform.position - trappedAnchor).sqrMagnitude > 4f)
        {
            trappedAnchor = transform.position;
            trappedSince = Time.time;
            return;
        }
        if (Time.time - trappedSince < TrappedSeconds || !zombies_Manager || !AgentReady) return;
        trappedSince = Time.time;
        zombies_Manager.RelocateTrapped(this);
        trappedAnchor = transform.position;
        provoked = true;
        StartChase();
    }

    void TickAI()
    {
        if (Time.time < knockUntil) return; // mientras lo empujan no decide nada
        if (!player) ResolvePlayer();
        if (sFX_Normal && !sFX_Normal.isPlaying) { sFX_Normal.volume = normalVoiceVolume * GameSettings.SfxVolume; sFX_Normal.Play(); }

        float dist = PlayerAlive ? Vector3.Distance(transform.position, player.position) : float.MaxValue;
        UpdateLod(dist);
        CheckTrapped(dist);

        switch (state)
        {
            case State.Idle:
            case State.Siege: UpdateIdle(dist); break;
            case State.Chase: UpdateChase(dist); break;
            case State.Attack: UpdateAttack(dist); break;
            case State.Search: UpdateSearch(dist); break;
            case State.Charge: UpdateCharge(dist); break;
        }
    }

    // ---------------------------------------------------------------- Estados

    // Idle / Asedio: si detecta al jugador lo persigue; si no, va a la barricada (Nivel 1) o se queda quieto.
    void UpdateIdle(float dist)
    {
        if (WantsPlayer(dist)) { StartChase(); return; }

        if (!HasBarricadeGoal)
        {
            SetState(State.Idle);
            Stop();
            return;
        }

        SetState(State.Siege);
        float d = Vector3.Distance(transform.position, target.position);
        bool arrived = d <= stats.attackRange + 0.3f || (d < 3f && ReachedDestination());
        if (!arrived) { MoveTo(target.position); return; }

        // Junto a la barricada: se detiene y la golpea. El daño se aplica a la mitad del golpe; Object_Hitbox
        // cuenta uno solo por zombie aunque además choque la mano (collider "Zombie_Hit").
        Stop();
        faceGoal = true;
        if (barricadeStrikeAt > 0f && Time.time >= barricadeStrikeAt)
        {
            barricadeStrikeAt = 0f;
            if (Object_Hitbox.Main) Object_Hitbox.Main.StrikeFrom(this);
        }
        if (Time.time >= nextAttackTime)
        {
            nextAttackTime = Time.time + stats.attackCooldown;
            barricadeStrikeAt = Time.time + BarricadeStrikeDelay;
            PlayAttack();
        }
    }

    void StartChase()
    {
        bool wasHunting = state == State.Chase || state == State.Attack;
        SetState(State.Chase);
        lostTimer = 0f;
        if (player) lastKnownPlayerPos = player.position; // siempre hay una última posición válida
        if (type == ZombieType.Tanque) provoked = true; // el tanque ignora Busca: persigue hasta morir
        if (!wasHunting) GameEvents.RaiseZombieAlerted(type, transform.position);
    }

    void UpdateChase(float dist)
    {
        if (!PlayerAlive) { GiveUp(); return; }
        if (HasBarricadeGoal) { SetState(State.Idle); return; } // regresa a golpear la barricada

        if (dist <= stats.attackRange)
        {
            SetState(State.Attack);
            UpdateAttack(dist);
            return;
        }

        if (CanCharge(dist)) { StartCharge(); return; }

        // ¿Lo perdió? (lejos o sin camino durante 5 s). Si recibió daño, o si es Tanque, no lo suelta.
        // GDD §20: el Tanque no lo suelta nunca; a los demás solo los mantiene pegados el haber recibido daño.
        bool lost = !provoked && type != ZombieType.Tanque
                    && (dist > loseSightDistance || !PathToPlayerComplete());
        if (lost)
        {
            lostTimer += currentTick;
            if (lostTimer >= loseSightTime) { StartSearch(); return; }
        }
        else
        {
            lostTimer = 0f;
            lastKnownPlayerPos = player.position;
        }

        MoveTo(ChaseDestination(dist));
    }

    void UpdateAttack(float dist)
    {
        if (!PlayerAlive) { GiveUp(); return; }

        if (dist > stats.attackRange + 0.4f) // se alejó: vuelve a perseguir
        {
            SetState(State.Chase);
            MoveTo(player.position);
            return;
        }

        Stop();
        faceGoal = true;
        lastKnownPlayerPos = player.position;
        if (Time.time < nextAttackTime) return;

        nextAttackTime = Time.time + stats.attackCooldown;
        PlayAttack();
        GameEvents.RaiseZombieAttacked(type, transform.position);
        StartCoroutine(HitPlayerAfterDelay());
    }

    // El daño llega en el "frame de impacto" de la animación, y solo si el jugador sigue al alcance.
    IEnumerator HitPlayerAfterDelay()
    {
        yield return new WaitForSeconds(hitDelay);
        if (IsDead || !PlayerAlive || !PlayerHealth.Instance) yield break;
        if (Vector3.Distance(transform.position, player.position) <= stats.attackRange + 0.5f)
            PlayerHealth.Instance.TakeDamage(stats.damage * Difficulty.EnemyDamageMultiplier, transform.position);
    }

    // ---- Embiste (solo Tanque): a 6–10 m con línea directa corre hacia donde estaba el jugador.
    bool CanCharge(float dist)
    {
        if (type != ZombieType.Tanque || Time.time < nextChargeTime) return false;
        if (dist < chargeMinDistance || dist > chargeMaxDistance) return false;
        Vector3 eye = transform.position + Vector3.up * 1.2f;
        Vector3 to = (player.position + Vector3.up * 1f) - eye;
        // Línea recta: nada entre el tanque y el jugador (se ignoran triggers).
        return !Physics.Raycast(eye, to.normalized, out var hit, to.magnitude, ~0, QueryTriggerInteraction.Ignore)
               || hit.collider.transform.IsChildOf(player);
    }

    void StartCharge()
    {
        SetState(State.Charge);
        chargeHit = false;
        chargeTarget = player.position + (player.position - transform.position).normalized * 2f; // se pasa de largo
        chargeUntil = Time.time + chargeMaxDuration;
        nextChargeTime = Time.time + chargeCooldown;
        if (agent && agent.enabled) agent.speed = stats.speed * chargeSpeedMultiplier;
        PlayAttack();
        GameEvents.RaiseZombieAttacked(type, transform.position);
        MoveTo(chargeTarget);
    }

    void UpdateCharge(float dist)
    {
        if (!PlayerAlive) { EndCharge(); GiveUp(); return; }
        // Golpe único si lo alcanza durante la embestida.
        if (!chargeHit && dist <= stats.attackRange + 0.6f && PlayerHealth.Instance)
        {
            chargeHit = true;
            PlayerHealth.Instance.TakeDamage(stats.damage * Difficulty.EnemyDamageMultiplier, transform.position);
        }
        if (Time.time >= chargeUntil || ReachedDestination()) { EndCharge(); SetState(State.Chase); }
    }

    void EndCharge()
    {
        if (agent && agent.enabled) agent.speed = stats.speed;
    }

    void StartSearch()
    {
        SetState(State.Search);
        provoked = false;
        searchUntil = -1f; // todavía no llega a la última posición conocida
        searchDeadline = Time.time + 10f; // por si el camino está bloqueado: nunca se queda atorado
        MoveTo(lastKnownPlayerPos);
    }

    void UpdateSearch(float dist)
    {
        // En Busca solo lo recupera si de verdad lo detecta (radio y camino libre).
        if (PlayerAlive && !HasBarricadeGoal && dist <= stats.detectionRadius && PathToPlayerComplete()) { StartChase(); return; }

        if (searchUntil < 0f)
        {
            if (ReachedDestination() || Time.time >= searchDeadline) { Stop(); searchUntil = Time.time + searchWaitTime; }
        }
        else if (Time.time >= searchUntil)
        {
            SetState(State.Idle); // en el Nivel 1 regresa a la barricada en el siguiente tick
        }
    }

    // El jugador murió o desapareció.
    void GiveUp()
    {
        provoked = false;
        SetState(State.Idle);
        Stop();
    }

    void SetState(State newState)
    {
        if (state == newState) return;
        state = newState;
        faceGoal = false;
        // También cuenta el asedio a la barricada: la música de combate debe sonar durante la defensa.
        SetChasing(state == State.Chase || state == State.Attack || state == State.Charge || state == State.Siege);
    }

    void SetChasing(bool value)
    {
        if (countedAsChaser == value) return;
        countedAsChaser = value;
        chasingCount += value ? 1 : -1;
        GameEvents.RaiseChasingCountChanged(chasingCount);
    }

    // ---------------------------------------------------------------- Decisiones

    bool PlayerAlive => player && player.gameObject.activeInHierarchy
                        && !(PlayerHealth.Instance && PlayerHealth.Instance.IsDead);

    bool TargetIsPlayer => target && player && (target == player || target.IsChildOf(player));

    // Nivel 1: tiene punto de barricada y la barricada sigue en pie.
    bool HasBarricadeGoal => target && !TargetIsPlayer && Object_Hitbox.BarricadeStanding;

    // Va por el jugador sin importar la distancia: le disparó, cayó la barricada o se lo asignaron como objetivo.
    bool ForcedOnPlayer => provoked || TargetIsPlayer || (target && !Object_Hitbox.BarricadeStanding);

    bool WantsPlayer(float dist)
    {
        if (!PlayerAlive) return false;
        // Nivel 1 (GDD §6 y §10): mientras la barricada siga en pie, su objetivo es la barricada, no el jugador.
        // Así el jugador puede defenderla desde atrás; cuando cae, todos van por él (ForcedOnPlayer).
        if (HasBarricadeGoal) return false;
        if (ForcedOnPlayer) return true;
        // Lo detecta si está dentro del radio Y hay un camino completo por el NavMesh hasta él.
        return dist <= stats.detectionRadius && PathToPlayerComplete();
    }

    // Revisar el camino cuesta, así que se recalcula como máximo dos veces por segundo.
    bool PathToPlayerComplete()
    {
        if (Time.time < nextPathCheck) return pathOk;
        nextPathCheck = Time.time + 0.5f;
        pathOk = false;
        if (!AgentReady || !player) return false;

        if (NavMesh.SamplePosition(player.position, out NavMeshHit hit, 2f, NavMesh.AllAreas)
            && agent.CalculatePath(hit.position, path))
            pathOk = path.status == NavMeshPathStatus.PathComplete;
        return pathOk;
    }

    // El corredor no va en línea recta: cada 0.5 s elige un desvío lateral (zigzag).
    Vector3 ChaseDestination(float dist)
    {
        if (type != ZombieType.Corredor || dist < 4f) return player.position;

        if (Time.time >= nextZigzag)
        {
            nextZigzag = Time.time + zigzagInterval;
            zigzagOffset = (Random.value < 0.5f ? -1f : 1f) * zigzagAmplitude;
        }
        Vector3 toPlayer = player.position - transform.position;
        toPlayer.y = 0f;
        Vector3 forward = toPlayer.normalized;
        Vector3 side = Vector3.Cross(Vector3.up, forward);
        return transform.position + forward * Mathf.Min(dist, 5f) + side * zigzagOffset;
    }

    // Optimización del GDD §20: lejos del jugador piensa una vez por segundo
    // y, si además no se ve en cámara, apaga el Animator.
    void UpdateLod(float dist)
    {
        bool far = dist > farDistance && dist < float.MaxValue;
        currentTick = far ? farTickInterval : tickInterval;
        if (animator) animator.enabled = !far || IsVisible();
    }

    bool IsVisible()
    {
        foreach (var r in renderers) if (r && r.isVisible) return true;
        return false;
    }

    void ResolvePlayer()
    {
        if (PlayerHealth.Instance) { player = PlayerHealth.Instance.transform; return; }
        var tagged = GameObject.FindWithTag("Player");
        if (tagged) player = tagged.transform;
    }

    Vector3 GoalPosition => state == State.Siege && target ? target.position
                          : player ? player.position : transform.position + transform.forward;

    // ---------------------------------------------------------------- Movimiento

    bool AgentReady => agent && agent.enabled && agent.isOnNavMesh;

    void MoveTo(Vector3 position)
    {
        if (!AgentReady) return;
        agent.isStopped = false;
        agent.SetDestination(position);
    }

    void Stop()
    {
        if (!AgentReady) return;
        agent.isStopped = true;
        agent.velocity = Vector3.zero;
    }

    bool ReachedDestination()
    {
        return AgentReady && !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.3f;
    }

    void FaceTowards(Vector3 point)
    {
        Vector3 to = point - transform.position;
        to.y = 0f;
        if (to.sqrMagnitude < 0.01f) return;
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), Time.deltaTime * turnSpeed);
    }

    // Empuje del golpe cuerpo a cuerpo (GDD §5). "force" es la velocidad inicial del empuje en m/s.
    public virtual void Knockback(Vector3 direction, float force)
    {
        if (IsDead || !AgentReady) return;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.0001f) return;

        float resistance = type == ZombieType.Tanque ? 0.3f : 1f; // al tanque casi no se le mueve
        knockVelocity = direction.normalized * force * resistance;
        knockUntil = Time.time + knockbackDuration;
        Stop();
        Provoke();
    }

    void ApplyKnockback()
    {
        if (!AgentReady) return;
        agent.Move(knockVelocity * Time.deltaTime); // Move respeta los bordes del NavMesh
        knockVelocity = Vector3.Lerp(knockVelocity, Vector3.zero, Time.deltaTime * 6f);
    }

    // ---------------------------------------------------------------- Daño y muerte

    // IDamageable / cuerpo a cuerpo / explosiones (no cuenta como headshot).
    public void TakeDamage(float amount, Vector3 hitPoint, Vector3 hitNormal)
    {
        TakeDamage(amount, hitPoint, hitNormal, false);
    }

    // Lo llama Zombie_Hitbox indicando si fue en la cabeza.
    public void TakeDamage(float amount, Vector3 hitPoint, Vector3 hitNormal, bool headshot)
    {
        if (IsDead) return;
        lastHitHeadshot = headshot;
        health -= amount;
        if (health <= 0f) { Die(); return; }
        Provoke();
    }

    // Recibir daño hace que persiga al jugador aunque esté lejos. Con la barricada en pie sigue golpeándola
    // (entrar a Persigue solo lo regresaría en el siguiente tick y repetiría la alerta), pero ya queda
    // provocado para cuando caiga.
    void Provoke()
    {
        provoked = true;
        if (!player) ResolvePlayer();
        if (HasBarricadeGoal) return;
        if (PlayerAlive && state != State.Chase && state != State.Attack && state != State.Charge) StartChase();
    }

    public void Die()
    {
        if (IsDead) return;
        SetState(State.Dead);
        Kills++;
        GameEvents.RaiseZombieKilled(type, lastHitHeadshot);

        if (sFX_Normal) sFX_Normal.Stop();
        if (sFX_Die && sFX_Die.clip) sFX_Die.PlayOneShot(sFX_Die.clip, GameSettings.SfxVolume);
        DisableBody();
        DropLoot();
        StartCoroutine(BackToPoolAfterDeath());
    }

    // Barrido del helicóptero o muerte del jefe: cae sin contar como baja ni soltar botín.
    // No vuelve solo al pool: quien lo llama decide (StopEndlessWave lo recicla a los 3 s).
    public void End_Die()
    {
        if (IsDead) return;
        SetState(State.Dead);
        if (sFX_Normal) sFX_Normal.Stop();
        if (sFX_Die && sFX_Die.clip) sFX_Die.PlayOneShot(sFX_Die.clip, GameSettings.SfxVolume);
        DisableBody();
    }

    void DisableBody()
    {
        StopAllCoroutines(); // cancela un golpe pendiente
        faceGoal = false;
        if (agent)
        {
            if (AgentReady) agent.isStopped = true;
            agent.enabled = false;
        }
        if (animator)
        {
            animator.enabled = true;
            animator.SetTrigger(DieParam);
        }
        foreach (var col in GetComponentsInChildren<Collider>()) col.enabled = false;
    }

    // Recompensas del GDD §12: el caminante a veces suelta munición de pistola, el tanque un botiquín.
    void DropLoot()
    {
        if (type == ZombieType.Tanque)
            PickupFactory.Spawn(PickupKind.Botiquin, WeaponType.Pistola, ReachableDropPoint());
        else if (type == ZombieType.Caminante && Random.value < walkerAmmoDropChance)
            PickupFactory.Spawn(PickupKind.Municion, WeaponType.Pistola, ReachableDropPoint());
    }

    // El botín debe poder recogerse: si muere donde el jugador no llega (al otro lado de la barricada),
    // cae cerca del jugador en vez de perderse.
    Vector3 ReachableDropPoint()
    {
        if (!player) ResolvePlayer();
        if (!player) return transform.position;
        if (!NavMesh.SamplePosition(player.position, out var from, 3f, NavMesh.AllAreas)) return transform.position;
        var path = new NavMeshPath();
        // Con la barricada en pie el NavMesh sí pasa, pero el jugador no: su botín cae de este lado.
        if (!Object_Hitbox.BarricadeStanding && PickupFactory.IsGroundLevel(transform.position, from.position) && NavMesh.CalculatePath(from.position, transform.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete)
            return transform.position;
        return PickupFactory.PointNearPlayer(player);
    }

    IEnumerator BackToPoolAfterDeath()
    {
        yield return new WaitForSeconds(deathDelay);
        if (zombies_Manager) zombies_Manager.RecycleZombie(this);
        else Destroy(gameObject, 2f); // sin pool (colocado a mano o invocado): se destruye a los 5 s
    }

    // Lo llama Zombies_Manager al sacarlo del pool (después de activarlo y colocarlo).
    public void ResetZombie()
    {
        StopAllCoroutines();
        ApplyType(); // vida, velocidad y aspecto del tipo actual
        barricadeStrikeAt = 0f;

        SetState(State.Idle);
        provoked = false;
        lastHitHeadshot = false;
        faceGoal = false;
        lostTimer = 0f;
        knockUntil = 0f;
        nextAttackTime = 0f;
        nextTickTime = 0f;
        nextPathCheck = 0f;
        wakeTime = Time.time + wakeUpDelay;
        noPathSince = Time.time;

        foreach (var col in GetComponentsInChildren<Collider>(true)) col.enabled = true;
        if (animator)
        {
            animator.enabled = true;
            animator.Rebind();
        }

        if (agent)
        {
            agent.enabled = true;
            // Si el punto de aparición no quedó justo sobre el NavMesh, lo acomoda en el punto más cercano.
            if (!agent.isOnNavMesh && NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 3f, NavMesh.AllAreas))
                agent.Warp(hit.position);
            if (agent.isOnNavMesh)
            {
                agent.ResetPath();
                agent.isStopped = false;
            }
            else Debug.LogWarning($"[Zombie] {name} apareció fuera del NavMesh en {transform.position}", this);
        }
    }
}

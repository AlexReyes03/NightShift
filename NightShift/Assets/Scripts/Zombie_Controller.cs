using System.Collections;
using UnityEngine;
using UnityEngine.AI;

public class Zombie_Controller : MonoBehaviour
{
    public enum State { Idle, Chase, Attack, Dead }
    [Header("Refs")]
    public Transform target;                // Si está vacío, usa Camera.main
    public Animator animator;               // Parámetros: "Speed" (float), "Attack" (trigger), "Die" (trigger)
    public NavMeshAgent agent;
    public Transform losOrigin;             // Origen de ray para línea de visión (ej. cabeza)

    [Header("Stats")]
    public float maxHealth = 100f;
    public float sightRange = 15f;
    public float attackRange = 1.6f;
    public float damage = 20f;
    public float attackCooldown = 1.2f;
    public LayerMask obstacleMask = ~0;     // Obstáculos que bloquean visión

    [Header("Tuning")]
    public float turnSpeed = 8f;            // Qué tan rápido mira al jugador
    public bool destroyOnDeath = true;
    public float destroyDelay = 5f;

    State state = State.Idle;
    float health;
    float lastAttackTime = -999f;
    bool isDead;

    [Header("Audio")]
    public AudioSource sFX_Normal;
    public AudioSource sFX_Die;


    public Zombies_Manager zombies_Manager;

    // Zombies abatidos en la partida (lo usa la prueba automática).
    public static int Kills;

    // CONTRATO (lo completa la rama mejoras/jugador-ia; GDD §12).  Mantener estas firmas públicas.
    public ZombieType type = ZombieType.Caminante;
    public bool IsDead => isDead;
    public virtual void Configure(ZombieType t) { type = t; }        // vida, velocidad y daño según el tipo
    public virtual void Knockback(Vector3 direction, float force) { } // empuje del golpe cuerpo a cuerpo

    void Awake()
    {
        if (!agent) agent = GetComponent<NavMeshAgent>();
        if (!animator) animator = GetComponentInChildren<Animator>();
        if (!losOrigin) losOrigin = transform; // por si no asignan
        health = maxHealth;
    }

    void Start()
    {
        if (!target && Camera.main) target = Camera.main.transform;
        if (agent) agent.stoppingDistance = Mathf.Max(0.1f, attackRange * 0.8f);
        
        StartCoroutine(Delay_Start());
    }

    IEnumerator Delay_Start()
    {
        yield return new WaitForSeconds(5f);
        InvokeRepeating(nameof(TickAI), 0.1f, 0.1f); // 10 Hz
    }

    void Update()
    {
        //Debug.Log("ESTADO: " + state);

        // Actualiza parámetro de movimiento para animaciones (BlendTree Idle/Walk/Run)
        if (animator && agent)
            animator.SetFloat("Speed", agent.velocity.magnitude);
        
        if (!isDead && target)
        {
            Vector3 to = (new Vector3(target.position.x, transform.position.y, target.position.z) - transform.position);
            if (to.sqrMagnitude > 0.01f)
            {
                var rot = Quaternion.LookRotation(to.normalized);
                transform.rotation = Quaternion.Slerp(transform.rotation, rot, Time.deltaTime * turnSpeed);
            }
        }
    }

    void TickAI()
    {
        //Debug.Log("Tick IA");
        if (!isDead && !sFX_Normal.isPlaying)
        {
            sFX_Normal.Play();
        }

        if (isDead || !target) { SetState(State.Idle); animator.SetTrigger("Idle"); return; }

        float dist = Vector3.Distance(transform.position, target.position);
        bool hasLOS = HasLineOfSight();

        if (dist <= attackRange + 0.1f && hasLOS)
        {
            SetState(State.Attack);
            TryAttack();
        }
        else if (dist <= sightRange && hasLOS)
        {
            SetState(State.Chase);
            if (agent && agent.enabled && agent.isOnNavMesh) agent.SetDestination(target.position);
        }
        else
        {
            SetState(State.Idle);
            if (agent && agent.enabled && agent.isOnNavMesh) agent.isStopped = true;
        }
    }

    bool HasLineOfSight()
    {
        if (!target) return false;

        Vector3 origin = losOrigin ? losOrigin.position : transform.position + Vector3.up * 1.6f;
        Vector3 dir = target.position - origin;
        float dist = dir.magnitude;

        // Evita golpear al propio zombie y al target aunque estén en el mask
        int finalMask = obstacleMask;
        finalMask &= ~(1 << gameObject.layer);
        finalMask &= ~(1 << target.gameObject.layer);

        // Pequeño offset para no empezar dentro de nuestros colliders
        Vector3 start = origin + dir.normalized * 0.05f;

        if (Physics.Raycast(start, dir.normalized, out RaycastHit hit, dist, finalMask, QueryTriggerInteraction.Ignore))
        {
            // Si golpeamos algo (que no somos nosotros ni el target), no hay LOS
            // Nota: si usas hijos con capas distintas, también puedes validar:
            // if (hit.collider.transform.IsChildOf(target)) return true;
            // if (hit.collider.transform.IsChildOf(transform)) { /* opcional: hacer otro ray */ }
            return false;
        }
        return true;
    }


    void SetState(State newState)
    {
        if (state == newState) return;
        state = newState;

        if (agent && agent.enabled && agent.isOnNavMesh)
        {
            if (state == State.Idle) agent.isStopped = true;
            if (state == State.Chase) agent.isStopped = false;
            if (state == State.Attack) agent.isStopped = true;
        }
    }

    void TryAttack()
    {
        if (Time.time < lastAttackTime + attackCooldown) return;
        lastAttackTime = Time.time;


        if (animator) animator.SetTrigger("Attack");
    }


    // Llamado por los hitboxes (ZombieHitbox)
    public void TakeDamage(float amount, Vector3 hitPoint, Vector3 hitNormal)
    {
        if (isDead) return;
        health -= amount;
        if (health <= 0f)
        {
            Die();
        }
    }

    public void ResetZombie()
    {
        health = maxHealth;
        isDead = false;
        if (agent)
        {
            agent.enabled = true;
            if (agent.isOnNavMesh) agent.isStopped = false;
        }
        foreach (var col in GetComponentsInChildren<Collider>())
            col.enabled = true;
        if (animator) animator.Rebind(); // resetea el animator
    }

    public void Die()
    {
        isDead = true;
        Kills++;
        SetState(State.Dead);

        sFX_Die.PlayOneShot(sFX_Die.clip);

        if (agent) { if (agent.enabled && agent.isOnNavMesh) agent.isStopped = true; agent.enabled = false; }
        if (animator) animator.SetTrigger("Die");

        foreach (var col in GetComponentsInChildren<Collider>())
            col.enabled = false;

        // en vez de Destroy → devolvemos al manager
        Invoke(nameof(BackToPool), 3f); // espera un poco la animación de muerte
    }

    public void End_Die()
    {
        isDead = true;
        SetState(State.Dead);
        sFX_Normal.Stop();

        sFX_Die.PlayOneShot(sFX_Die.clip);

        if (agent) { if (agent.enabled && agent.isOnNavMesh) agent.isStopped = true; agent.enabled = false; }
        if (animator) animator.SetTrigger("Die");

        foreach (var col in GetComponentsInChildren<Collider>())
            col.enabled = false;
    }

    void BackToPool()
    {
        if (zombies_Manager != null)
            zombies_Manager.RecycleZombie(this);
    }
}

using UnityEngine;
using UnityEngine.UI;

// La barricada del Nivel 1. Los zombies van a sus puntos (Marker_Target_*) y la golpean:
// cada golpe es el collider con tag "Zombie_Hit" de la mano del zombie (lo activa la animación de ataque).
// Ya NO termina la partida (la derrota es vida = 0, GDD §6). Al caer avisa por eventos
// y los zombies dejan la barricada para perseguir al jugador (Zombie_Controller revisa BarricadeStanding).
public class Object_Hitbox : MonoBehaviour, IDamageable
{
    // ¿Queda alguna barricada en pie en la escena? La consultan los zombies.
    static int standingCount;
    public static bool BarricadeStanding => standingCount > 0;

    public float maxHealth = 100f;
    public float multiplier = 1f;
    public float zombieHitDamage = 2f;      // daño por cada golpe de un zombie
    public float hitCooldownPerZombie = 2.5f; // un mismo zombie no puede dañarla más seguido (una animación = un golpe)
    readonly System.Collections.Generic.Dictionary<int, float> lastHitTime = new System.Collections.Generic.Dictionary<int, float>();
    GameObject healthBarInstance;
    bool passageOpen;
    public GameObject destroyedPrefab;

    [Header("Barra de vida")]
    public bool showHealthBar = true;
    public GameObject healthBarPrefab;      // Canvas_Vida.prefab (un Slider)
    public Vector3 healthBarOffset = new Vector3(0, 2f, 0);

    [Header("Al caer")]
    public string radioSpeaker = "Dra. Sosa";
    [TextArea] public string radioMessage = "¡La barricada cayó! Vienen por ti, Marco. ¡No dejes que te rodeen!";

    [Tooltip("Referencia al jugador (la asigna el conversor).")]
    public Transform playerPos;

    float currentHealth;
    bool destroyed;
    Slider healthSlider;

    public bool IsDestroyed => destroyed;
    public float Health => destroyed ? 0f : currentHealth;

    // La barricada de la escena (para checkpoints).
    public static Object_Hitbox Main { get; private set; }

    // El jugador alcanza 1.4 m; con 2.5 m de collider no puede subirse. Los disparos lo ignoran.
    const float BlockingHeight = 2.5f;

    void RaiseBlockingCollider()
    {
        var box = GetComponent<BoxCollider>();
        if (!box) return;
        float bottom = box.center.y - box.size.y * 0.5f;
        box.size = new Vector3(box.size.x, BlockingHeight - bottom, box.size.z);
        box.center = new Vector3(box.center.x, bottom + box.size.y * 0.5f, box.center.z);
    }

    void Awake()
    {
        Main = this;
        currentHealth = maxHealth;
        RaiseBlockingCollider();
        InitializeHealthBar();
    }

    void OnEnable() { if (!destroyed) standingCount++; }
    void OnDisable() { if (!destroyed) standingCount--; }

    // Al entrar en Play se limpia el contador (por si el dominio no se recarga entre partidas).
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetCount() => standingCount = 0;

    // Respaldo del collider alto: si por cualquier motivo el jugador queda encima o del otro lado
    // mientras resiste, regresa a su lado.
    const float BarricadeOverlapTolerance = 0.05f;
    const float BarricadeClearance = 0.01f;
    BoxCollider wall;
    CharacterController playerController;
    float playerSide;

    void KeepPlayerBehind()
    {
        if (destroyed || passageOpen || !PlayerHealth.Instance) return;
        if (!wall) wall = GetComponent<BoxCollider>();
        if (!playerController) playerController = PlayerHealth.Instance.GetComponent<CharacterController>();
        if (!wall || !playerController) return;

        Transform player = playerController.transform;
        float offset = wall.transform.InverseTransformPoint(player.position).z - wall.center.z;
        if (playerSide == 0f) playerSide = offset < 0f ? -1f : 1f; // el lado donde aparece

        float contact = wall.size.z * 0.5f + playerController.radius;
        if (offset * playerSide >= contact - BarricadeOverlapTolerance) return;

        Vector3 local = wall.transform.InverseTransformPoint(player.position);
        local.z = wall.center.z + playerSide * (contact + BarricadeClearance);
        playerController.enabled = false;
        player.position = wall.transform.TransformPoint(local);
        playerController.enabled = true;
    }

    // En pausa y en las pantallas de fin la barra se cruzaría con los botones.
    void LateUpdate()
    {
        KeepPlayerBehind();
        if (healthBarInstance && !destroyed && !passageOpen)
            healthBarInstance.SetActive(Time.timeScale > 0f);
    }

    void InitializeHealthBar()
    {
        if (!showHealthBar || !healthBarPrefab) return;
        var bar = Instantiate(healthBarPrefab, transform.position + healthBarOffset, Quaternion.identity, transform);
        healthBarInstance = bar;
        healthSlider = bar.GetComponentInChildren<Slider>();
        if (healthSlider)
        {
            healthSlider.maxValue = maxHealth;
            healthSlider.value = currentHealth;
        }
    }

    void OnCollisionEnter(Collision collision)
    {
        if (!collision.gameObject.CompareTag("Zombie_Hit")) return;
        // La mano del zombie puede chocar varias veces en un solo golpe: se cuenta una vez por zombie.
        var zombie = collision.gameObject.GetComponentInParent<Zombie_Controller>();
        int key = zombie ? zombie.GetInstanceID() : collision.gameObject.GetInstanceID();
        Strike(key, collision.GetContact(0).point, collision.GetContact(0).normal);
    }

    // Lo llama el zombie al golpear: su mano no siempre alcanza el collider desde donde se detiene.
    public void StrikeFrom(Zombie_Controller zombie)
    {
        if (!zombie) return;
        Vector3 from = zombie.transform.position + Vector3.up;
        Strike(zombie.GetInstanceID(), from, (from - transform.position).normalized);
    }

    void Strike(int key, Vector3 point, Vector3 normal)
    {
        if (lastHitTime.TryGetValue(key, out float last) && Time.time - last < hitCooldownPerZombie) return;
        lastHitTime[key] = Time.time;
        TakeDamage(zombieHitDamage * Difficulty.EnemyDamageMultiplier, point, normal);
    }

    public void TakeDamage(float amount, Vector3 hitPoint, Vector3 hitNormal)
    {
        if (destroyed) return;
        currentHealth -= amount * multiplier;
        if (healthSlider) healthSlider.value = Mathf.Max(0f, currentHealth);
        if (currentHealth <= 0f) Die();
    }

    void Die()
    {
        // Deja de contar como barricada en pie (OnDisable ya no la vuelve a descontar).
        destroyed = true;
        standingCount--;

        GameEvents.RaiseObjectiveEvent("barricada_caida");
        if (Zombies_Manager.Instance) Zombies_Manager.Instance.End_Fail();
        else GameEvents.RaiseRadioMessage(radioSpeaker, radioMessage);

        if (destroyedPrefab) Instantiate(destroyedPrefab, transform.position, transform.rotation);
        Collapse();
    }

    // Fin de la resistencia: el jugador ya puede cruzarla (su collider ya no estorba para ir por las llaves).
    public void OpenPassage()
    {
        passageOpen = true;
        foreach (var c in GetComponentsInChildren<Collider>(true)) c.enabled = false;
        foreach (var o in GetComponentsInChildren<UnityEngine.AI.NavMeshObstacle>(true)) o.enabled = false;
        if (healthBarInstance) healthBarInstance.SetActive(false);
    }

    // Checkpoint: la barricada se levanta otra vez con la vida guardada.
    public void Restore(float health)
    {
        currentHealth = Mathf.Clamp(health, 1f, maxHealth);
        lastHitTime.Clear();
        if (destroyed)
        {
            destroyed = false;
            standingCount++;
            foreach (var r in GetComponentsInChildren<Renderer>(true)) r.enabled = true;
            if (!passageOpen) foreach (var c in GetComponentsInChildren<Collider>(true)) c.enabled = true;
            foreach (var o in GetComponentsInChildren<UnityEngine.AI.NavMeshObstacle>(true)) o.enabled = true;
            if (healthBarInstance && !passageOpen) healthBarInstance.SetActive(true);
            if (healthSlider) healthSlider.gameObject.SetActive(true);
        }
        if (healthSlider) healthSlider.value = currentHealth;
    }

    // Se esconde en lugar de destruirse: Zombies_Manager guarda una referencia a la barricada
    // y la usa al terminar la partida. Sin colliders ni obstáculo, los zombies pasan por donde estaba.
    void Collapse()
    {
        foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = false;
        foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
        foreach (var o in GetComponentsInChildren<UnityEngine.AI.NavMeshObstacle>()) o.enabled = false;
        if (healthSlider) healthSlider.gameObject.SetActive(false);
        if (healthBarInstance) healthBarInstance.SetActive(false); // la barra completa (fondo incluido)
    }
}

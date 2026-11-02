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
    public float zombieHitDamage = 5f;      // daño por cada golpe de un zombie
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

    void Awake()
    {
        Main = this;
        currentHealth = maxHealth;
        InitializeHealthBar();
    }

    void OnEnable() { if (!destroyed) standingCount++; }
    void OnDisable() { if (!destroyed) standingCount--; }

    // Al entrar en Play se limpia el contador (por si el dominio no se recarga entre partidas).
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetCount() => standingCount = 0;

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
        if (lastHitTime.TryGetValue(key, out float last) && Time.time - last < hitCooldownPerZombie) return;
        lastHitTime[key] = Time.time;
        TakeDamage(zombieHitDamage, collision.GetContact(0).point, collision.GetContact(0).normal);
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

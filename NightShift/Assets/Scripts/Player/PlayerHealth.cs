using UnityEngine;

// Vida y armadura del jugador (GDD §5 "Sistema de vida y armadura" y §6 "¿Cómo pierde?").
// - Vida máxima 100. Sin regeneración: solo se recupera con botiquines.
// - Armadura hasta 50 (chalecos). Mientras haya armadura, absorbe el 50 % de cada golpe.
// - Al llegar a 0 de vida: evento PlayerDied (una sola vez), se bloquea el input y la cámara cae al suelo.
//   La pantalla de derrota la muestra el área de flujo/HUD escuchando GameEvents.PlayerDied.
// Va en el objeto Player. Las firmas públicas son el CONTRATO que usan otros sistemas.
public class PlayerHealth : MonoBehaviour, IDamageable
{
    public static PlayerHealth Instance { get; private set; }

    [Header("Valores del GDD")]
    public float maxHealth = 100f;
    public float maxArmor = 50f;
    [Range(0f, 1f)] public float armorAbsorption = 0.5f; // parte del daño que se come la armadura

    [Header("Nivel")]
    [Tooltip("En el menú 3D (Nivel_Start) el jugador no recibe daño.")]
    public bool damageEnabled = true;

    public float Health { get; protected set; } = 100f;
    public float Armor { get; protected set; }
    public bool IsDead { get; protected set; }

    PlayerDeathCamera deathCamera;

    protected virtual void Awake()
    {
        Instance = this;
        Health = maxHealth;
        Armor = 0f;
        deathCamera = GetComponent<PlayerDeathCamera>();
        if (!deathCamera) deathCamera = gameObject.AddComponent<PlayerDeathCamera>();
    }

    void Start()
    {
        // Estado inicial para el HUD (todos los OnEnable ya se ejecutaron).
        RaiseStats();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void LateUpdate()
    {
        // El menú de pausa vuelve a activar el input al reanudar: si estamos muertos lo mantenemos apagado.
        if (IsDead) FPS_PlayerController.InputEnabled = false;
    }

    // Daño desde una posición (para el indicador direccional del HUD).
    public virtual void TakeDamage(float amount, Vector3 sourcePosition)
    {
        if (IsDead || !damageEnabled || amount <= 0f) return;

        // La armadura absorbe la mitad del golpe hasta que se agota.
        float absorbed = Mathf.Min(Armor, amount * armorAbsorption);
        if (absorbed > 0f)
        {
            Armor -= absorbed;
            GameEvents.RaiseArmorChanged(Armor, maxArmor);
        }

        Health = Mathf.Max(0f, Health - (amount - absorbed));
        GameEvents.RaiseHealthChanged(Health, maxHealth);
        GameEvents.RaisePlayerDamaged(sourcePosition, amount);

        if (Health <= 0f) Die();
    }

    // IDamageable (barriles, explosiones...).
    public void TakeDamage(float amount, Vector3 hitPoint, Vector3 hitNormal) => TakeDamage(amount, hitPoint);

    // Botiquín. Devuelve false si ya estaba al máximo: el objeto no se consume (GDD §17).
    public virtual bool Heal(float amount)
    {
        if (IsDead || amount <= 0f || Health >= maxHealth) return false;
        Health = Mathf.Min(maxHealth, Health + amount);
        GameEvents.RaiseHealthChanged(Health, maxHealth);
        return true;
    }

    // Chaleco. Devuelve false si la armadura ya estaba al máximo.
    public virtual bool AddArmor(float amount)
    {
        if (IsDead || amount <= 0f || Armor >= maxArmor) return false;
        Armor = Mathf.Min(maxArmor, Armor + amount);
        GameEvents.RaiseArmorChanged(Armor, maxArmor);
        return true;
    }

    // Checkpoints: "Reintentar" restaura los valores, revive al jugador y le devuelve el control.
    public virtual void Restore(float health, float armor)
    {
        Health = Mathf.Clamp(health, 1f, maxHealth);
        Armor = Mathf.Clamp(armor, 0f, maxArmor);
        bool wasDead = IsDead;
        IsDead = false;
        if (wasDead)
        {
            deathCamera.ResetPose();
            FPS_PlayerController.InputEnabled = true;
        }
        RaiseStats();
    }

    void Die()
    {
        if (IsDead) return; // PlayerDied se lanza una sola vez
        IsDead = true;
        FPS_PlayerController.InputEnabled = false;
        deathCamera.Play();
        GameEvents.RaisePlayerDied();
    }

    void RaiseStats()
    {
        GameEvents.RaiseHealthChanged(Health, maxHealth);
        GameEvents.RaiseArmorChanged(Armor, maxArmor);
    }
}

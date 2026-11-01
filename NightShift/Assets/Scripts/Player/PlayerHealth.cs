using UnityEngine;

// CONTRATO (lo implementa la rama mejoras/jugador-ia). GDD §5: vida 100, armadura hasta 50 que absorbe el 50 %.
// Va en el objeto Player. Mantener estas firmas públicas: otros sistemas las usan.
public class PlayerHealth : MonoBehaviour, IDamageable
{
    public static PlayerHealth Instance { get; private set; }

    public float maxHealth = 100f;
    public float maxArmor = 50f;
    public float Health { get; protected set; } = 100f;
    public float Armor { get; protected set; }
    public bool IsDead { get; protected set; }

    protected virtual void Awake() { Instance = this; Health = maxHealth; }

    // Daño desde una posición (para el indicador direccional).
    public virtual void TakeDamage(float amount, Vector3 sourcePosition) { }

    // IDamageable
    public void TakeDamage(float amount, Vector3 hitPoint, Vector3 hitNormal) => TakeDamage(amount, hitPoint);

    // Devuelven false si ya estaba al máximo (el objeto no se consume, GDD §17).
    public virtual bool Heal(float amount) => false;
    public virtual bool AddArmor(float amount) => false;

    // Checkpoints.
    public virtual void Restore(float health, float armor) { Health = health; Armor = armor; IsDead = false; }
}

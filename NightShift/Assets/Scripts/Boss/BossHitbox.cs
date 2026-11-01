using UnityEngine;

// Collider de una parte del cuerpo del jefe (equivalente a Zombie_Hitbox, pero para BossController).
// Las armas lo encuentran por IDamageable y el daño se multiplica: cabeza ×2, cuerpo ×1.
public class BossHitbox : MonoBehaviour, IDamageable
{
    public float multiplier = 1f;
    public bool isHead;               // cuenta como disparo a la cabeza (ZombieKilled headshot)
    public BossController owner;

    void Awake()
    {
        if (!owner) owner = GetComponentInParent<BossController>();
    }

    public void TakeDamage(float amount, Vector3 hitPoint, Vector3 hitNormal)
    {
        if (owner) owner.ApplyDamage(amount * multiplier, isHead);
    }
}

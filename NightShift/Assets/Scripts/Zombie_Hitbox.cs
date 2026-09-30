using UnityEngine;

public class Zombie_Hitbox : MonoBehaviour, IDamageable
{
    public float multiplier = 1f; // 2.5f para cabeza, 1f torso, etc.
    public Zombie_Controller owner;

    void Awake() { if (!owner) owner = GetComponentInParent<Zombie_Controller>(); }

    public void TakeDamage(float amount, Vector3 hitPoint, Vector3 hitNormal)
    {
        if (!owner) return;
        owner.TakeDamage(amount * multiplier, hitPoint, hitNormal);
    }
}

using UnityEngine;

// Va en cada collider de una parte del cuerpo del zombie (cabeza, torso...).
// Multiplica el daño y se lo pasa a su Zombie_Controller indicando si fue a la cabeza.
// En los prefabs Zombie_0..10 la cabeza ("Head", SphereCollider r = 0.18) tiene multiplier 1.5 y el torso 1.
public class Zombie_Hitbox : MonoBehaviour, IDamageable
{
    public float multiplier = 1f; // > 1 = cabeza
    public Zombie_Controller owner;

    // Cualquier hitbox con multiplicador mayor a 1 se considera la cabeza (cuenta como headshot).
    public bool IsHead => multiplier > 1f;

    void Awake() { if (!owner) owner = GetComponentInParent<Zombie_Controller>(); }

    public void TakeDamage(float amount, Vector3 hitPoint, Vector3 hitNormal)
    {
        if (!owner) return;
        owner.TakeDamage(amount * multiplier, hitPoint, hitNormal, IsHead);
    }
}

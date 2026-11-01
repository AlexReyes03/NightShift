using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Golpe cuerpo a cuerpo con la culata (GDD §5): tecla V, 40 de daño en un cono de 1.5 m,
// empuja a los zombies hacia atrás, cooldown de 0.8 s. Se puede usar mientras se recarga o se cambia de arma.
// Va en el objeto Player.
public class MeleeAttack : MonoBehaviour
{
    [Header("GDD §5")]
    public float damage = 40f;
    public float range = 1.5f;
    public float coneAngle = 100f;        // apertura total del cono frente a la cámara
    public float cooldown = 0.8f;
    public float knockbackForce = 6f;

    [Header("Referencias")]
    public Transform aim;                 // la cámara
    public ImpactEffects impacts;
    public LayerMask hitMask = Physics.DefaultRaycastLayers;

    float nextSwingTime;
    static readonly Collider[] overlap = new Collider[32];
    readonly HashSet<Zombie_Controller> struck = new HashSet<Zombie_Controller>();
    readonly HashSet<IDamageable> struckOthers = new HashSet<IDamageable>();

    public bool IsReady => Time.time >= nextSwingTime;

    void Awake()
    {
        if (!aim && Camera.main) aim = Camera.main.transform;
    }

    void Update()
    {
        if (!FPS_PlayerController.InputEnabled) return;
        var kb = Keyboard.current;
        if (kb != null && kb.vKey.wasPressedThisFrame) Swing();
    }

    public void Swing()
    {
        if (!IsReady || !aim) return;
        nextSwingTime = Time.time + cooldown;

        // Animación: empujar el arma que está en la mano.
        var manager = WeaponManager.Instance;
        if (manager && manager.CurrentWeapon && manager.CurrentWeapon.viewmodel)
            manager.CurrentWeapon.viewmodel.PlayMelee();

        // Todos los colliders a 1.5 m; se quedan los que están dentro del cono de la mirada.
        bool hitAny = false;
        struck.Clear();
        struckOthers.Clear();
        int count = Physics.OverlapSphereNonAlloc(aim.position, range, overlap, hitMask, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            var col = overlap[i];
            Vector3 toTarget = col.bounds.center - aim.position;
            if (Vector3.Angle(aim.forward, toTarget) > coneAngle * 0.5f) continue;

            // Un zombie tiene varios colliders: solo se le pega una vez por golpe.
            var zombie = col.GetComponentInParent<Zombie_Controller>();
            if (zombie)
            {
                if (zombie.IsDead || !struck.Add(zombie)) continue;
                HitResolver.Apply(col, col.bounds.center, -toTarget.normalized, damage, impacts, canHeadshot: false);

                Vector3 push = zombie.transform.position - transform.position;
                push.y = 0f;
                zombie.Knockback(push.normalized, knockbackForce);
                hitAny = true;
                continue;
            }

            // Otros dañables (jefe, barriles): también una vez por golpe. La barricada no.
            var target = col.GetComponentInParent<IDamageable>();
            if (target == null || target is Object_Hitbox || !struckOthers.Add(target)) continue;
            HitResolver.Apply(col, col.bounds.center, -toTarget.normalized, damage, impacts, canHeadshot: false);
            hitAny = true;
        }

        GameEvents.RaiseMeleeSwung(hitAny);
    }
}

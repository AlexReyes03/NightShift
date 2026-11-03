using System.Collections.Generic;
using UnityEngine;

// Barril explosivo de la arena del jefe (GDD §9, §10 y §13).
// - Explota al recibir cualquier daño (IDamageable: disparos, golpe cuerpo a cuerpo u otra explosión).
// - 100 de daño en un radio de 4 m al jugador, a los zombies y al jefe (completo en el centro,
//   edgeDamageFactor en el borde), empuja zombies y objetos con Rigidbody.
// - Los barriles cercanos explotan en cadena.
// - Reaparece a los 40 s.
public class ExplosiveBarrel : MonoBehaviour, IDamageable
{
    [Header("Explosión")]
    public float damage = 100f;
    public float radius = 4f;
    [Range(0f, 1f)] public float edgeDamageFactor = 0.5f; // daño en el borde del radio
    public float explosionForce = 700f;                    // para Rigidbody
    public float zombieKnockback = 8f;
    public float chainDelay = 0.15f;                       // retraso de la reacción en cadena

    [Header("Reaparición (GDD §13: cada 40 s)")]
    public float respawnTime = 40f;

    [Header("Visual y sonido")]
    public GameObject model;                  // hijo con el modelo y sus colliders
    public GameObject explosionFxPrefab;      // FX_Explosion_01 de PolygonParticleFX
    public float fxLifetime = 4f;
    public AudioClip explosionClip;           // opcional
    public Color tint = new Color32(0xC0, 0x39, 0x2B, 0xFF); // rojo del GDD

    bool exploded;
    public bool IsExploded => exploded;

    static readonly Collider[] overlapBuffer = new Collider[64];

    void Awake()
    {
        if (!model && transform.childCount > 0) model = transform.GetChild(0).gameObject;
        ApplyTint();
    }

    // Tinte rojo sin crear materiales nuevos (MaterialPropertyBlock).
    void ApplyTint()
    {
        if (!model) return;
        var block = new MaterialPropertyBlock();
        foreach (var rend in model.GetComponentsInChildren<Renderer>(true))
        {
            rend.GetPropertyBlock(block);
            block.SetColor("_BaseColor", tint); // modelos con shader tipo Lit
            block.SetColor("_Color", tint);     // shaders tipo Standard
            rend.SetPropertyBlock(block);
        }
    }

    // IDamageable
    public void TakeDamage(float amount, Vector3 hitPoint, Vector3 hitNormal) => Explode();

    public void ExplodeDelayed(float delay)
    {
        if (exploded || IsInvoking(nameof(Explode))) return;
        Invoke(nameof(Explode), delay);
    }

    public void Explode()
    {
        if (exploded) return;
        exploded = true;
        CancelInvoke(nameof(Explode));

        Vector3 center = transform.position + Vector3.up * 0.6f;

        // Se esconde el modelo (y sus colliders) hasta que reaparezca.
        if (model) model.SetActive(false);

        if (explosionFxPrefab)
        {
            GameObject fx = Instantiate(explosionFxPrefab, center, Quaternion.identity);
            Destroy(fx, fxLifetime);
        }
        // Sonido: el clip propio si se asignó; si no, el de la librería de efectos del juego.
        if (explosionClip) AudioSource.PlayClipAtPoint(explosionClip, center);
        else GameSfx.PlayExplosion(center);
        CameraRecoil.ShakeCamera(0.6f);

        DealDamage(center);

        if (respawnTime > 0f) Invoke(nameof(Respawn), respawnTime);
    }

    void Respawn()
    {
        exploded = false;
        if (model) model.SetActive(true);
    }

    // Daño completo en el centro, edgeDamageFactor en el borde.
    float DamageAt(float distance) => damage * Mathf.Lerp(1f, edgeDamageFactor, Mathf.Clamp01(distance / radius));

    void DealDamage(Vector3 center)
    {
        // Jugador: por distancia a su pecho (no depende de su collider).
        var player = PlayerHealth.Instance;
        if (player && !player.IsDead)
        {
            float d = Vector3.Distance(center, player.transform.position + Vector3.up);
            if (d <= radius) player.TakeDamage(DamageAt(d), transform.position);
        }

        // Zombies, jefe y otros barriles: se junta la distancia mínima de cada uno para no
        // dañarlo varias veces (un zombie tiene varios colliders/hitboxes).
        var zombies = new Dictionary<Zombie_Controller, float>();
        var bosses = new Dictionary<BossController, float>();
        var barrels = new HashSet<ExplosiveBarrel>();
        var bodies = new HashSet<Rigidbody>();

        int count = Physics.OverlapSphereNonAlloc(center, radius, overlapBuffer, ~0, QueryTriggerInteraction.Collide);
        for (int i = 0; i < count; i++)
        {
            Collider col = overlapBuffer[i];
            float d = Vector3.Distance(center, col.bounds.ClosestPoint(center));

            var zombie = col.GetComponentInParent<Zombie_Controller>();
            if (zombie && !zombie.IsDead) KeepMin(zombies, zombie, d);

            var boss = col.GetComponentInParent<BossController>();
            if (boss && !boss.IsDead) KeepMin(bosses, boss, d);

            var barrel = col.GetComponentInParent<ExplosiveBarrel>();
            if (barrel && barrel != this && !barrel.IsExploded) barrels.Add(barrel);

            if (col.attachedRigidbody && !col.attachedRigidbody.isKinematic) bodies.Add(col.attachedRigidbody);
        }

        foreach (var pair in zombies)
        {
            Zombie_Controller z = pair.Key;
            z.TakeDamage(DamageAt(pair.Value), z.transform.position, Vector3.up);
            if (!z.IsDead)
            {
                Vector3 dir = z.transform.position - center;
                dir.y = 0f;
                z.Knockback(dir.sqrMagnitude > 0.01f ? dir.normalized : Vector3.forward, zombieKnockback);
            }
        }

        foreach (var pair in bosses) pair.Key.ApplyDamage(DamageAt(pair.Value), false);
        foreach (var barrel in barrels) barrel.ExplodeDelayed(chainDelay);
        foreach (var body in bodies) body.AddExplosionForce(explosionForce, center, radius, 1f);
    }

    static void KeepMin<T>(Dictionary<T, float> map, T key, float distance)
    {
        if (!map.TryGetValue(key, out float current) || distance < current) map[key] = distance;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.75f, 0.22f, 0.17f, 0.8f);
        Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.6f, radius);
    }
}

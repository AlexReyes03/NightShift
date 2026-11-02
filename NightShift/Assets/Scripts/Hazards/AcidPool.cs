using UnityEngine;

// Charco de ácido HX-9 (GDD §13, fase 3 del jefe): 8 de daño por segundo al jugador que lo pisa
// y se evapora a los 10 s (se encoge en el último tramo).
// El daño se aplica en "ticks" de 0.5 s para no mandar un evento de daño en cada frame.
public class AcidPool : MonoBehaviour
{
    public float damagePerSecond = 8f;
    public float lifetime = 10f;
    public float radius = 2f;            // radio a escala 1 (se ajusta al encogerse)
    public float tickInterval = 0.5f;
    public float maxHeightDifference = 1.5f;
    public float evaporateTime = 1.5f;   // últimos segundos en los que se encoge

    float age;
    float tickTimer;
    Vector3 baseScale;

    void OnEnable()
    {
        age = 0f;
        tickTimer = 0f;
        baseScale = transform.localScale;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return; // pausa

        age += dt;
        if (age >= lifetime)
        {
            Destroy(gameObject);
            return;
        }

        // Evaporación: se encoge en X/Z al final de su vida.
        float shrink = Mathf.Clamp01((lifetime - age) / evaporateTime);
        transform.localScale = new Vector3(baseScale.x * shrink, baseScale.y, baseScale.z * shrink);

        tickTimer += dt;
        if (tickTimer < tickInterval) return;
        tickTimer -= tickInterval;

        var player = PlayerHealth.Instance;
        if (player && !player.IsDead && IsInside(player.transform.position, radius * shrink))
            player.TakeDamage(damagePerSecond * tickInterval * Difficulty.EnemyDamageMultiplier, transform.position);
    }

    bool IsInside(Vector3 pos, float r)
    {
        Vector3 d = pos - transform.position;
        if (Mathf.Abs(d.y) > maxHeightDifference) return false;
        d.y = 0f;
        return d.sqrMagnitude <= r * r;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.18f, 0.8f, 0.44f, 0.8f);
        Gizmos.DrawWireSphere(transform.position, radius);
    }
}

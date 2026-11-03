using UnityEngine;

// Aplica el daño de un impacto (disparo o culatazo) y muestra la partícula correspondiente.
// Lo usan Weapon y MeleeAttack para que las reglas de daño estén en un solo lugar.
public static class HitResolver
{
    // GDD §5: daño crítico ×2 a la cabeza.
    public const float HeadshotMultiplier = 2f;

    // Respaldo si un zombie no tiene collider de cabeza: a partir de qué fracción de su altura es "cabeza".
    public const float HeadHeightRatio = 0.85f;

    public struct Result
    {
        public bool hitEnemy;   // le pegó a un zombie o al jefe (cuenta para la precisión; un barril no)
        public bool headshot;   // fue a la cabeza
    }

    public static Result Apply(Collider col, Vector3 point, Vector3 normal, float damage, ImpactEffects fx, bool canHeadshot)
    {
        var result = new Result();

        // Zombies comunes: reglas del GDD (crítico ×2 a la cabeza). Si el collider tiene otro IDamageable
        // propio (por ejemplo BossHitbox del jefe), se respeta ese componente y se usa la rama genérica.
        var target = col.GetComponentInParent<IDamageable>();
        var zombie = col.GetComponentInParent<Zombie_Controller>();
        if (zombie && (target == null || target is Zombie_Hitbox))
        {
            if (zombie.IsDead) return result;
            var hitbox = target as Zombie_Hitbox;
            result.hitEnemy = true;
            result.headshot = canHeadshot && IsHead(col, hitbox, zombie, point);
            float finalDamage = damage * (result.headshot ? HeadshotMultiplier : 1f);

            if (hitbox && hitbox.multiplier > 0f)
            {
                // El hitbox multiplica por su propio "multiplier" (la cabeza del prefab trae 1.5).
                // Se divide antes para que el daño final sea exactamente el del GDD (base o ×2).
                hitbox.TakeDamage(finalDamage / hitbox.multiplier, point, normal);
            }
            else
            {
                // Collider del zombie sin hitbox (por ejemplo el brazo de ataque).
                zombie.TakeDamage(finalDamage, point, normal);
            }

            if (fx) fx.PlayBlood(point, normal);
            return result;
        }

        // Cualquier otro objetivo dañable (jefe: BossHitbox, barriles: ExplosiveBarrel...).
        // Su propio componente aplica sus multiplicadores; aquí solo se pasa el daño base.
        // La barricada no recibe fuego del jugador.
        if (target != null && !(target is Object_Hitbox))
        {
            target.TakeDamage(damage, point, normal);
            result.hitEnemy = !(target is ExplosiveBarrel);
            result.headshot = result.hitEnemy && canHeadshot
                              && (col.name.Contains("Head") || (target is BossHitbox bossPart && bossPart.isHead));
        }

        // Sangre para el jefe (componentes "Boss..."), humo para todo lo demás.
        bool isBoss = target != null && target.GetType().Name.StartsWith("Boss");
        if (fx)
        {
            if (isBoss) fx.PlayBlood(point, normal);
            else fx.PlaySmoke(point, normal);
        }
        return result;
    }

    // ¿El impacto fue en la cabeza?
    static bool IsHead(Collider collider, Zombie_Hitbox hitbox, Zombie_Controller zombie, Vector3 point)
    {
        // Los prefabs Zombie_* tienen un collider "Head" cuyo hitbox tiene multiplier > 1.
        if (hitbox && hitbox.multiplier > 1f) return true;
        if (collider.name.Contains("Head")) return true;
        if (HasHeadHitbox(zombie)) return false;

        // Respaldo: sin collider de cabeza se decide por la altura del impacto sobre los pies.
        float height = zombie.agent ? zombie.agent.height * zombie.transform.lossyScale.y : 1.8f;
        float relative = (point.y - zombie.transform.position.y) / Mathf.Max(0.1f, height);
        return relative >= HeadHeightRatio;
    }

    static bool HasHeadHitbox(Zombie_Controller zombie)
    {
        foreach (var hb in zombie.GetComponentsInChildren<Zombie_Hitbox>())
            if (hb.multiplier > 1f) return true;
        return false;
    }

    // Menú 3D (Nivel_Start): disparar a los objetivos "Ready" y a la puerta "Start".
    public static void TriggerMenuTarget(Collider col)
    {
        if (col.CompareTag("Ready"))
        {
            var ready = col.GetComponent<Menu_Ready>();
            if (ready) ready.GetReady();
        }
        else if (col.CompareTag("Start"))
        {
            var start = col.GetComponent<Menu_Start>();
            if (start) start.StartGame();
        }
    }
}

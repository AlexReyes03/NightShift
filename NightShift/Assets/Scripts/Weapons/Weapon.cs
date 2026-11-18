using UnityEngine;

// Un arma del jugador: sus datos (WeaponData), la munición que lleva y el disparo por Raycast.
// Va en la raíz de su modelo en primera persona (hijo de la cámara).
// No lee el teclado ni el ratón: WeaponManager decide cuándo dispara y cuándo recarga.
public class Weapon : MonoBehaviour
{
    public WeaponData data = WeaponData.Pistola();

    [Header("Referencias")]
    public WeaponViewmodel viewmodel;   // animación del modelo en mano
    public MuzzleFlash muzzleFlash;     // flash de boca
    public Transform muzzle;            // boca del cañón (solo para efectos; el rayo sale de la cámara)

    [Header("Raycast")]
    public LayerMask hitMask = Physics.DefaultRaycastLayers;

    public int Magazine { get; private set; }   // balas en el arma (cargador + recámara)
    public int Reserve { get; private set; }    // balas de reserva

    float nextShotTime;

    public WeaponType Type => data.type;

    // Lleno = cargador + 1 en la recámara (15+1, 6+1, 30+1).
    public int FullMagazine => data.magazineSize + 1;

    // Si al recargar queda una bala en la recámara cabe una más; con el arma vacía solo entra el cargador.
    public int ReloadCapacity => Magazine > 0 ? data.magazineSize + 1 : data.magazineSize;

    // GDD §5: no se recarga si la reserva es 0 o el arma está llena.
    public bool CanReload => Reserve > 0 && Magazine < ReloadCapacity;

    // Respeta la cadencia del arma.
    public bool IsReadyToFire => Time.time >= nextShotTime;

    public void SetAmmo(int magazine, int reserve)
    {
        Magazine = Mathf.Clamp(magazine, 0, FullMagazine);
        Reserve = Mathf.Clamp(reserve, 0, data.maxReserve);
    }

    // Al obtener el arma: cargador lleno y la reserva inicial (sumada a la que ya hubiera recogido).
    public void GiveStartingAmmo() => SetAmmo(FullMagazine, Reserve + data.startReserve);

    // Suma a la reserva sin pasar del máximo. Devuelve false si ya estaba llena.
    public bool AddReserve(int amount)
    {
        if (amount <= 0 || Reserve >= data.maxReserve) return false;
        Reserve = Mathf.Min(data.maxReserve, Reserve + amount);
        return true;
    }

    // Se llama al terminar la animación de recarga: pasa balas de la reserva al cargador.
    public void FinishReload()
    {
        int take = Mathf.Min(ReloadCapacity - Magazine, Reserve);
        Magazine += take;
        Reserve -= take;
    }

    // Dispara una vez. "aim" es la cámara: el rayo sale del centro de la pantalla (donde está la mira).
    public void Fire(Transform aim, bool isMenu, ImpactEffects impacts)
    {
        nextShotTime = Time.time + 1f / Mathf.Max(0.1f, data.fireRate);
        Magazine--;

        bool hitEnemy = false, headshot = false;
        for (int i = 0; i < data.pellets; i++)
        {
            Vector3 dir = SpreadDirection(aim, data.spreadAngle);
            if (!FindTarget(aim.position, dir, out RaycastHit hit)) continue;

            var result = HitResolver.Apply(hit.collider, hit.point, hit.normal, data.damage, impacts, canHeadshot: true);
            hitEnemy |= result.hitEnemy;
            headshot |= result.headshot;

            if (isMenu) HitResolver.TriggerMenuTarget(hit.collider);
        }

        if (viewmodel) viewmodel.PlayShot(data.viewKick);
        if (muzzleFlash) muzzleFlash.Flash();

        GameEvents.RaiseShotFired(data.type);
        if (hitEnemy) GameEvents.RaiseShotHit(headshot);
    }

    // Sin orden garantizado: si se llenara, el impacto más cercano podría quedar fuera (cada zombie trae varios colliders).
    static readonly RaycastHit[] hitBuffer = new RaycastHit[64];

    // Primer impacto válido del rayo. Se ignoran el propio jugador y la barricada del Nivel 1:
    // su collider grande sirve para recibir los golpes de los zombies, pero el jugador dispara por encima de ella.
    bool FindTarget(Vector3 origin, Vector3 dir, out RaycastHit best)
    {
        best = default;
        int n = Physics.RaycastNonAlloc(origin, dir, hitBuffer, data.range, hitMask, QueryTriggerInteraction.Ignore);
        float bestDist = float.MaxValue;
        for (int i = 0; i < n; i++)
        {
            var h = hitBuffer[i];
            if (h.distance >= bestDist) continue;
            if (h.collider.GetComponentInParent<Object_Hitbox>()) continue;
            if (h.collider.GetComponentInParent<FPS_PlayerController>()) continue;
            best = h; bestDist = h.distance;
        }
        return bestDist < float.MaxValue;
    }

    // Dirección dentro de un cono de "angle" grados alrededor del centro de la mira.
    static Vector3 SpreadDirection(Transform aim, float angle)
    {
        if (angle <= 0f) return aim.forward;
        Vector2 offset = Random.insideUnitCircle * Mathf.Tan(angle * Mathf.Deg2Rad);
        return (aim.forward + aim.right * offset.x + aim.up * offset.y).normalized;
    }
}

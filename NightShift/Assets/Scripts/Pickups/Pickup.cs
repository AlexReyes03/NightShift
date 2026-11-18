using UnityEngine;

// Tipos de consumibles del GDD §17 que se recogen al tocarlos.
public enum PickupKind { Botiquin, Chaleco, Municion }

// Objeto que se recoge al pasar encima (GDD §17): botiquín, chaleco o caja de munición.
// Regla del GDD: si el jugador ya tiene el máximo de ese recurso, NO se consume y se queda en el escenario.
// Detecta al jugador con un trigger; el Rigidbody cinemático asegura que Unity mande los eventos de trigger
// aunque el CharacterController esté quieto dentro de él.
[RequireComponent(typeof(SphereCollider))]
[RequireComponent(typeof(Rigidbody))]
public class Pickup : MonoBehaviour
{
    public PickupKind kind = PickupKind.Botiquin;
    public WeaponType ammoType = WeaponType.Pistola;   // solo para Municion
    [Tooltip("0 = valor del GDD (botiquín +25, chaleco +25, munición +24 / +12 / +60).")]
    public int amount;

    [Header("Visual")]
    public GameObject visualPrefab;      // modelo Synty (lo asigna el Setup); si falta se usan primitivas
    public float visualSize = 0.45f;
    [Tooltip("Segundos antes de desaparecer. 0 = se queda (los que sueltan los zombies sí desaparecen).")]
    public float lifetime;

    const float RetryInterval = 0.5f;    // cada cuánto reintenta si el jugador sigue encima
    float nextTry;
    bool warned;                         // ya se avisó "vida al máximo" en este contacto

    void Awake()
    {
        var col = GetComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius = 0.7f;
        col.center = Vector3.up * 0.4f;

        var rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
    }

    void Start()
    {
        var visual = PickupVisuals.BuildFloating(transform, visualPrefab, visualSize, GlowColor);
        if (!visualPrefab) BuildFallback(visual);
        if (lifetime > 0f) Destroy(gameObject, lifetime);
    }

    // Valor por defecto según el GDD §17.
    public int Amount
    {
        get
        {
            if (amount > 0) return amount;
            if (kind != PickupKind.Municion) return 25;
            switch (ammoType)
            {
                case WeaponType.Escopeta: return 12;
                case WeaponType.Rifle: return 60;
                default: return 24;
            }
        }
    }

    void OnTriggerEnter(Collider other)
    {
        warned = false;
        TryCollect(other);
    }

    // Si estaba al máximo y el jugador se queda encima, reintenta (por si recibe daño ahí mismo).
    void OnTriggerStay(Collider other)
    {
        if (Time.time >= nextTry) TryCollect(other);
    }

    void TryCollect(Collider other)
    {
        nextTry = Time.time + RetryInterval;
        var health = other.GetComponentInParent<PlayerHealth>();
        if (!health || health.IsDead) return; // solo el jugador (no los zombies ni sus golpes)

        if (Apply(health))
        {
            GameEvents.RaisePickupCollected(KindId);
            Destroy(gameObject);
        }
        else if (!warned)
        {
            warned = true;
            HUD_Hint.Show(FullMessage, 1.5f);
        }
    }

    bool Apply(PlayerHealth health)
    {
        switch (kind)
        {
            case PickupKind.Botiquin: return health.Heal(Amount);
            case PickupKind.Chaleco: return health.AddArmor(Amount);
            default: return WeaponManager.Instance && WeaponManager.Instance.AddAmmo(ammoType, Mathf.Max(1, Mathf.RoundToInt(Amount * Difficulty.AmmoMultiplier)));
        }
    }

    // Id para GameEvents.PickupCollected (lo usan el HUD y el audio).
    string KindId => kind == PickupKind.Botiquin ? "botiquin" : kind == PickupKind.Chaleco ? "chaleco" : "municion";

    string FullMessage => kind == PickupKind.Botiquin ? "Vida al máximo"
                        : kind == PickupKind.Chaleco ? "Armadura al máximo"
                        : "Munición llena";

    Color GlowColor => kind == PickupKind.Botiquin ? new Color(0.18f, 0.8f, 0.44f)   // verde
                     : kind == PickupKind.Chaleco ? new Color(0.3f, 0.55f, 1f)       // azul
                     : new Color(1f, 0.78f, 0.3f);                                   // ámbar

    // Primitivas de respaldo si no hay modelo Synty.
    void BuildFallback(Transform visual)
    {
        switch (kind)
        {
            case PickupKind.Botiquin:
                PickupVisuals.CreatePrimitive(PrimitiveType.Cube, visual, Vector3.zero, new Vector3(0.4f, 0.25f, 0.3f), Color.white);
                PickupVisuals.CreatePrimitive(PrimitiveType.Cube, visual, new Vector3(0, 0, -0.151f), new Vector3(0.22f, 0.06f, 0.01f), new Color(0.75f, 0.22f, 0.17f));
                PickupVisuals.CreatePrimitive(PrimitiveType.Cube, visual, new Vector3(0, 0, -0.151f), new Vector3(0.06f, 0.2f, 0.01f), new Color(0.75f, 0.22f, 0.17f));
                break;
            case PickupKind.Chaleco:
                PickupVisuals.CreatePrimitive(PrimitiveType.Cube, visual, Vector3.zero, new Vector3(0.4f, 0.5f, 0.12f), new Color(0.15f, 0.22f, 0.35f));
                break;
            default:
                PickupVisuals.CreatePrimitive(PrimitiveType.Cube, visual, Vector3.zero, new Vector3(0.32f, 0.18f, 0.2f), new Color(0.3f, 0.33f, 0.2f));
                PickupVisuals.CreatePrimitive(PrimitiveType.Cube, visual, new Vector3(0, 0.091f, 0), new Vector3(0.33f, 0.01f, 0.08f), GlowColor);
                break;
        }
    }

    // Para ubicarlo en la vista de escena (el modelo se crea al iniciar el juego).
    void OnDrawGizmos()
    {
        Gizmos.color = GlowColor;
        Gizmos.DrawWireCube(transform.position + Vector3.up * 0.4f, Vector3.one * visualSize);
    }
}

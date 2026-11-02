using UnityEngine;

// Retícula dinámica (GDD §16): las cuatro marcas se separan al caminar, más al correr y con cada disparo,
// y vuelven a cerrarse al estar quieto. Va en el objeto "Crosshair" del HUD (lo agrega NightShiftUIBuilder).
public class CrosshairSpread : MonoBehaviour
{
    public float walkSpread = 5f;      // pixeles extra al caminar
    public float sprintSpread = 11f;   // al correr
    public float shotKick = 7f;        // por disparo
    public float maxSpread = 22f;
    public float closeSpeed = 10f;     // qué tan rápido se cierra

    // Marcas y su dirección hacia afuera.
    static readonly (string name, Vector2 dir)[] Ticks =
    {
        ("Arriba", Vector2.up), ("Abajo", Vector2.down), ("Izq", Vector2.left), ("Der", Vector2.right),
    };

    RectTransform[] parts;
    Vector2[] basePos, dirs;
    float spread, shotSpread;
    FPS_PlayerController player;

    void Awake()
    {
        var list = new System.Collections.Generic.List<RectTransform>();
        var bases = new System.Collections.Generic.List<Vector2>();
        var ds = new System.Collections.Generic.List<Vector2>();
        foreach (var (name, dir) in Ticks)
            foreach (var suffix in new[] { "", "_Sombra" })
            {
                var t = transform.Find(name + suffix) as RectTransform;
                if (!t) continue;
                list.Add(t); bases.Add(t.anchoredPosition); ds.Add(dir);
            }
        parts = list.ToArray(); basePos = bases.ToArray(); dirs = ds.ToArray();
    }

    void OnEnable()
    {
        GameEvents.ShotFired += OnShot;
        GameEvents.PlayerDied += Hide;
        GameEvents.GameEnded += OnGameEnded;
    }

    void OnDisable()
    {
        GameEvents.ShotFired -= OnShot;
        GameEvents.PlayerDied -= Hide;
        GameEvents.GameEnded -= OnGameEnded;
    }

    // En las pantallas de derrota y victoria la mira no debe verse encima de los botones.
    void OnGameEnded(bool victory) { levelEnded = victory; Hide(); }
    void Hide() => SetVisible(false);

    bool hidden, levelEnded;
    void SetVisible(bool on)
    {
        hidden = !on;
        foreach (var g in GetComponentsInChildren<UnityEngine.UI.Graphic>(true)) g.enabled = on;
    }

    void OnShot(WeaponType w) => shotSpread = Mathf.Min(maxSpread, shotSpread + shotKick * (w == WeaponType.Escopeta ? 1.6f : 1f));

    void Update()
    {
        // Reintento desde checkpoint: el jugador revive y la mira vuelve.
        if (hidden && !levelEnded && PlayerHealth.Instance && !PlayerHealth.Instance.IsDead) SetVisible(true);
        if (!player) player = FindFirstObjectByType<FPS_PlayerController>();
        float move = player && player.IsSprinting ? sprintSpread : player && player.IsMoving ? walkSpread : 0f;
        if (player && player.IsAiming) move *= 0.3f; // apuntando con el rifle la retícula se cierra

        float dt = Time.unscaledDeltaTime;
        shotSpread = Mathf.MoveTowards(shotSpread, 0f, closeSpeed * 2f * dt);
        float target = Mathf.Min(maxSpread, move + shotSpread);
        spread = Mathf.Lerp(spread, target, 1f - Mathf.Exp(-closeSpeed * dt));

        for (int i = 0; i < parts.Length; i++)
            if (parts[i]) parts[i].anchoredPosition = basePos[i] + dirs[i] * spread;
    }
}

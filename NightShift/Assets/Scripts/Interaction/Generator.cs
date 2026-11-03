using UnityEngine;

// Generador del Nivel 2 (GDD §10: activar 3 generadores para dar corriente a la reja del puente).
// Se bloquea hasta tener el rifle: cada uno atrae una oleada y activarlos antes las acumularía.
// Con E se enciende una sola vez: cambia la luz de rojo a verde y avisa al sistema de objetivos.
// El conteo de generadores (1/3, 2/3...) lo lleva LevelDirector escuchando ObjectiveEvent("generador").
public class Generator : Interactable
{
    public string id = "generador";
    public Light statusLight;               // luz que cambia al encender
    public Renderer statusLamp;             // foco pequeño que cambia de color
    public Color offColor = new Color(0.75f, 0.22f, 0.17f);   // rojo #C0392B
    public Color onColor = new Color(0.18f, 0.8f, 0.44f);     // verde tóxico #2ECC71
    public float onIntensity = 3f;
    public AudioSource humSound;             // opcional: zumbido al encender

    public bool IsOn { get; private set; }

    public override string Prompt => IsOn ? null : HasRifle ? "[E] Activar generador" : "Consigue el rifle primero";

    // Si el arsenal no tiene rifle en esta escena no se bloquea: el objetivo nunca debe quedar atorado.
    static bool HasRifle
    {
        get
        {
            var manager = WeaponManager.Instance;
            if (!manager || !manager.GetWeapon(WeaponType.Rifle) || manager.IsUnlocked(WeaponType.Rifle)) return true;
            return LevelDirector.Instance && LevelDirector.Instance.CountOf("arma_rifle") > 0;
        }
    }

    void Start() => ApplyColor(offColor, statusLight ? statusLight.intensity : 1f);

    public override void Interact(PlayerInteractor player)
    {
        if (IsOn || !HasRifle) return; // no se reactiva
        IsOn = true;
        ApplyColor(onColor, onIntensity);
        if (humSound) humSound.Play();

        GameEvents.RaiseInteracted(id);
        GameEvents.RaiseObjectiveEvent("generador");
    }

    void ApplyColor(Color color, float intensity)
    {
        if (statusLight)
        {
            statusLight.color = color;
            statusLight.intensity = intensity;
        }
        if (statusLamp) PickupVisuals.Tint(statusLamp, color, true);
    }
}

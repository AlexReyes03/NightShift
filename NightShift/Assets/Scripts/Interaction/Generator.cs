using UnityEngine;

// Generador del Nivel 2 (GDD §10: activar 3 generadores para abrir la reja del túnel).
// Con E se enciende una sola vez: cambia la luz de rojo a verde y avisa al sistema de objetivos.
// El conteo de generadores (1/3, 2/3...) lo lleva el área de flujo escuchando ObjectiveEvent("generador").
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

    public override string Prompt => IsOn ? null : "[E] Activar generador";

    void Start() => ApplyColor(offColor, statusLight ? statusLight.intensity : 1f);

    public override void Interact(PlayerInteractor player)
    {
        if (IsOn) return; // no se reactiva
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

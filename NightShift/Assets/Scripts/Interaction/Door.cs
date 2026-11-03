using System.Collections;
using UnityEngine;
using UnityEngine.AI;

// Puerta que se abre con E (GDD §5 "Interactuar" y §20: las puertas cerradas usan NavMeshObstacle con carve).
// Puede pedir una tarjeta ("roja", "azul"): sin ella muestra "Requiere tarjeta roja".
// La reja eléctrica (tarjeta roja, GDD §10) además necesita los 3 generadores encendidos.
// Se abre girando sobre su bisagra o deslizándose; al abrir se apaga el obstáculo para que los zombies pasen.
public class Door : Interactable
{
    public enum OpenMode { Rotate, Slide }

    public string id = "puerta";
    [Tooltip("Color de la tarjeta necesaria (\"roja\"). Vacío = puerta normal.")]
    public string requiredKey = "";
    public Transform panel;                      // la hoja que se mueve (si está vacío, este objeto)
    public OpenMode mode = OpenMode.Slide;
    public float openAngle = 95f;                // Rotate: grados sobre el eje Y
    public Vector3 slideOffset = new Vector3(1.4f, 0f, 0f); // Slide: desplazamiento local
    public float openTime = 1f;
    public Color panelColor = new Color(0.35f, 0.37f, 0.4f);
    public bool tintPanel;                       // true si la hoja es una primitiva creada por el Setup
    public Renderer accent;                      // franja del color de la tarjeta (opcional)
    public AudioSource openSound;

    public bool IsOpen { get; private set; }
    bool moving;

    const string ElectricKey = "roja";
    const int GeneratorsNeeded = 3;

    public override string Prompt
    {
        get
        {
            if (IsOpen || moving) return null;
            if (!HasPower) return $"Sin corriente ({Mathf.Min(GeneratorsOn, GeneratorsNeeded)}/{GeneratorsNeeded} generadores)";
            if (!HasKey) return "Requiere tarjeta " + requiredKey;
            return "[E] Abrir puerta";
        }
    }

    bool HasKey => string.IsNullOrEmpty(requiredKey)
                   || (PlayerInventory.Instance && PlayerInventory.Instance.HasKey(requiredKey));

    // El LevelDirector cuenta los generadores desde el inicio del nivel; reintentar no los apaga.
    int GeneratorsOn => LevelDirector.Instance ? LevelDirector.Instance.CountOf("generador") : GeneratorsNeeded;
    bool HasPower => requiredKey != ElectricKey || GeneratorsOn >= GeneratorsNeeded;

    void Start()
    {
        if (!panel) panel = transform;
        // Los colores se aplican al iniciar porque los MaterialPropertyBlock no se guardan en la escena.
        if (tintPanel) PickupVisuals.Tint(panel.GetComponent<Renderer>(), panelColor);
        if (accent) PickupVisuals.Tint(accent, AccentColor, true);
    }

    Color AccentColor => requiredKey == "azul" ? new Color(0.25f, 0.5f, 1f)
                       : requiredKey == "roja" ? new Color(0.75f, 0.22f, 0.17f)
                       : new Color(1f, 0.78f, 0.3f);

    public override void Interact(PlayerInteractor player)
    {
        if (IsOpen || moving || !HasKey || !HasPower) return;
        StartCoroutine(Open());
    }

    IEnumerator Open()
    {
        moving = true;
        // El obstáculo se quita al empezar a abrir para que el NavMesh se reconstruya en ese hueco.
        foreach (var obstacle in GetComponentsInChildren<NavMeshObstacle>()) obstacle.enabled = false;
        if (openSound) openSound.Play();
        GameEvents.RaiseInteracted(id);
        if (!string.IsNullOrEmpty(requiredKey)) GameEvents.RaiseObjectiveEvent("puerta_" + requiredKey);

        Vector3 fromPos = panel.localPosition;
        Quaternion fromRot = panel.localRotation;
        Vector3 toPos = mode == OpenMode.Slide ? fromPos + slideOffset : fromPos;
        Quaternion toRot = mode == OpenMode.Rotate ? fromRot * Quaternion.Euler(0f, openAngle, 0f) : fromRot;

        for (float t = 0f; t < openTime; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / openTime);
            panel.localPosition = Vector3.Lerp(fromPos, toPos, k);
            panel.localRotation = Quaternion.Slerp(fromRot, toRot, k);
            yield return null;
        }
        panel.localPosition = toPos;
        panel.localRotation = toRot;
        moving = false;
        IsOpen = true;
    }
}

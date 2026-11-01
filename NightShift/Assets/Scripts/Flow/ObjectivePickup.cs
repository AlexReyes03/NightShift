using UnityEngine;

// Objeto de objetivo que se recoge al pasar encima (p. ej. las llaves del auto del Nivel 1).
// Avisa con ObjectiveEvent(id) para que el LevelDirector cuente el progreso.
// FlowSetup solo lo crea si en el marcador no hay ya un objeto puesto por otra área.
[RequireComponent(typeof(Collider))]
public class ObjectivePickup : MonoBehaviour
{
    public string id = "llaves_auto";
    public string pickupKind = "llave";            // para GameEvents.PickupCollected (sonido)
    [TextArea] public string message = "Tienes las <b>llaves del auto</b>.";

    [Header("Animación")]
    public Transform visual;                       // modelo que gira y flota
    public float spinSpeed = 90f;
    public float bobHeight = 0.12f;

    Vector3 visualStart;

    void Reset() => GetComponent<Collider>().isTrigger = true;

    void Start()
    {
        if (visual) visualStart = visual.localPosition;
    }

    void Update()
    {
        if (!visual) return;
        visual.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
        visual.localPosition = visualStart + Vector3.up * (Mathf.Sin(Time.time * 2f) * bobHeight);
    }

    void OnTriggerEnter(Collider other)
    {
        if (!PlayerZone.IsPlayer(other)) return;
        GameEvents.RaiseObjectiveEvent(id);
        GameEvents.RaisePickupCollected(pickupKind);
        if (!string.IsNullOrEmpty(message)) HUD_Hint.Show(message, 3f);
        gameObject.SetActive(false);
    }
}

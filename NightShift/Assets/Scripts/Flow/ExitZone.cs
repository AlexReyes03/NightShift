using UnityEngine;

// Zona de salida / extracción (Marker_Exit). El LevelDirector la enciende cuando toca llegar a ella
// y revisa PlayerInside. También avisa con ObjectiveEvent("salida") (por si audio u otros quieren reaccionar).
[RequireComponent(typeof(Collider))]
public class ExitZone : MonoBehaviour
{
    public const string EventId = "salida";

    [Tooltip("Luz o señal que se enciende cuando la salida es el objetivo actual.")]
    public GameObject beacon;

    public bool PlayerInside { get; private set; }

    void Reset() => GetComponent<Collider>().isTrigger = true;

    void Start() => SetHighlighted(false);

    public void SetHighlighted(bool on)
    {
        if (beacon) beacon.SetActive(on);
    }

    void OnTriggerEnter(Collider other)
    {
        if (!PlayerZone.IsPlayer(other)) return;
        Enter();
    }

    // Respaldo por límites (ver PlayerZone.PlayerWithin).
    void Update()
    {
        // Se recalcula siempre: tras reintentar, el teletransporte puede no disparar OnTriggerExit.
        bool within = PlayerZone.PlayerWithin(GetComponent<Collider>());
        if (within) Enter();
        else PlayerInside = false;
    }

    void Enter()
    {
        if (PlayerInside) return;
        PlayerInside = true;
        GameEvents.RaiseObjectiveEvent(EventId);
    }

    void OnTriggerExit(Collider other)
    {
        if (PlayerZone.IsPlayer(other)) PlayerInside = false;
    }
}

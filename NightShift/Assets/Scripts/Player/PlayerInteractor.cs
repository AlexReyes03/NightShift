using UnityEngine;
using UnityEngine.InputSystem;

// Tecla E para usar objetos (GDD §5 "Interactuar"): raycast desde el centro de la cámara a menos de 2.5 m.
// Si lo que se mira tiene un Interactable, se muestra su texto con GameEvents.RaiseInteractPrompt
// y se oculta al dejar de mirarlo.
public class PlayerInteractor : MonoBehaviour
{
    public Transform cameraPivot;     // la Main Camera
    public float range = 2.5f;
    public LayerMask mask = ~0;

    // Varios impactos por si el rayo cruza triggers (zonas de checkpoint, etc.) antes del objeto.
    readonly RaycastHit[] hits = new RaycastHit[8];
    Interactable current;
    string shownPrompt;

    public PlayerInventory Inventory { get; private set; }

    void Awake()
    {
        Inventory = GetComponent<PlayerInventory>();
        if (!Inventory) Inventory = gameObject.AddComponent<PlayerInventory>();

        if (!cameraPivot)
        {
            var controller = GetComponent<FPS_PlayerController>();
            if (controller) cameraPivot = controller.cameraPivot;
        }
        if (!cameraPivot && Camera.main) cameraPivot = Camera.main.transform;
    }

    // Si se apaga mientras había un texto en pantalla, lo oculta.
    void OnDisable()
    {
        if (shownPrompt != null) ShowPrompt(null);
    }

    void Update()
    {
        bool canInteract = FPS_PlayerController.InputEnabled && cameraPivot
                           && !(PlayerHealth.Instance && PlayerHealth.Instance.IsDead);

        current = canInteract ? FindTarget() : null;

        var kb = Keyboard.current;
        if (current && kb != null && kb.eKey.wasPressedThisFrame && !string.IsNullOrEmpty(current.Prompt))
            current.Interact(this);

        // Después de usarlo el texto puede cambiar (puerta abierta, generador encendido...).
        ShowPrompt(current ? current.Prompt : null);
    }

    // Lo más cercano en la mira: si un objeto sólido sin Interactable está antes, lo tapa.
    Interactable FindTarget()
    {
        int count = Physics.RaycastNonAlloc(cameraPivot.position, cameraPivot.forward, hits, range, mask,
                                            QueryTriggerInteraction.Collide);
        Interactable best = null;
        float bestDist = float.MaxValue;
        float blockDist = float.MaxValue;

        for (int i = 0; i < count; i++)
        {
            var col = hits[i].collider;
            if (col.transform.IsChildOf(transform)) continue; // el propio jugador

            var item = col.GetComponentInParent<Interactable>();
            if (item && item.isActiveAndEnabled)
            {
                if (hits[i].distance < bestDist) { best = item; bestDist = hits[i].distance; }
            }
            else if (!col.isTrigger && hits[i].distance < blockDist)
            {
                blockDist = hits[i].distance;
            }
        }
        return bestDist < blockDist ? best : null;
    }

    // Solo avisa al HUD cuando el texto cambia.
    void ShowPrompt(string text)
    {
        if (string.IsNullOrEmpty(text)) text = null;
        if (text == shownPrompt) return;
        shownPrompt = text;
        GameEvents.RaiseInteractPrompt(text);
    }
}

using UnityEngine;

// Base de las llaves que se recogen con E (tarjeta de acceso, llaves del auto).
// Las guarda en PlayerInventory, avisa por eventos y desaparece. El modelo se arma al iniciar (flota y brilla).
public abstract class KeyItem : Interactable
{
    public GameObject visualPrefab;     // modelo opcional; si no, primitivas de color
    public float visualSize = 0.3f;

    protected abstract string KeyId { get; }        // id en el inventario ("roja", "llaves_auto")
    protected abstract string DisplayName { get; }  // para el texto "[E] Recoger ..."
    protected abstract string ObjectiveId { get; }  // ObjectiveEvent al recogerla
    protected abstract string PickupId { get; }     // PickupCollected ("tarjeta", "llaves")
    protected abstract Color ItemColor { get; }
    protected abstract void BuildFallback(Transform visual);

    bool taken;

    public override string Prompt => taken ? null : "[E] Recoger " + DisplayName;

    void Start()
    {
        var visual = PickupVisuals.BuildFloating(transform, visualPrefab, visualSize, ItemColor);
        if (!visualPrefab) BuildFallback(visual);
    }

    public override void Interact(PlayerInteractor player)
    {
        if (taken) return;
        taken = true;
        player.Inventory.AddKey(KeyId);
        GameEvents.RaisePickupCollected(PickupId);
        GameEvents.RaiseObjectiveEvent(ObjectiveId);
        HUD_Hint.Show("Recogiste " + DisplayName, 2f);
        Destroy(gameObject);
    }
}

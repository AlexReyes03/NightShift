using UnityEngine;

// Arma tirada en el nivel (GDD §17: "se agrega al arsenal permanentemente"). Se recoge con E.
// Llama a WeaponManager.Unlock (área de combate) y avisa: PickupCollected("arma") y ObjectiveEvent("arma_escopeta").
public class WeaponPickup : Interactable
{
    public WeaponType type = WeaponType.Escopeta;
    public GameObject visualPrefab;     // modelo Synty del arma (lo asigna el Setup)
    public float visualSize = 0.9f;

    bool taken;

    public override string Prompt => taken ? null : "[E] Recoger " + type.ToString().ToLowerInvariant();

    void Start()
    {
        var visual = PickupVisuals.BuildFloating(transform, visualPrefab, visualSize, new Color(1f, 0.85f, 0.6f));
        if (!visualPrefab)
            PickupVisuals.CreatePrimitive(PrimitiveType.Cube, visual, Vector3.zero, new Vector3(0.9f, 0.12f, 0.08f), new Color(0.2f, 0.2f, 0.22f));
    }

    public override void Interact(PlayerInteractor player)
    {
        if (taken) return;
        taken = true;
        if (WeaponManager.Instance) WeaponManager.Instance.Unlock(type, true);
        GameEvents.RaisePickupCollected("arma");
        GameEvents.RaiseObjectiveEvent("arma_" + type.ToString().ToLowerInvariant());
        Destroy(gameObject);
    }
}

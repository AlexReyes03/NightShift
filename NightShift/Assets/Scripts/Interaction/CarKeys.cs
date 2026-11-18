using UnityEngine;

// Llaves del auto del Nivel 1 (GDD §6: obtener las llaves y llegar al estacionamiento).
public class CarKeys : KeyItem
{
    public const string Id = "llaves_auto";

    protected override string KeyId => Id;
    protected override string DisplayName => "llaves del auto";
    protected override string ObjectiveId => Id;
    protected override string PickupId => "llaves";
    protected override Color ItemColor => new Color(1f, 0.82f, 0.35f);

    protected override void BuildFallback(Transform visual)
    {
        // Llavero: argolla, dos llaves y el control del auto.
        var gold = new Color(0.85f, 0.7f, 0.3f);
        PickupVisuals.CreatePrimitive(PrimitiveType.Cylinder, visual, Vector3.zero, new Vector3(0.08f, 0.005f, 0.08f), gold)
            .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        PickupVisuals.CreatePrimitive(PrimitiveType.Cube, visual, new Vector3(0.03f, -0.08f, 0f), new Vector3(0.025f, 0.12f, 0.006f), gold);
        PickupVisuals.CreatePrimitive(PrimitiveType.Cube, visual, new Vector3(-0.04f, -0.07f, 0f), new Vector3(0.05f, 0.09f, 0.025f), new Color(0.1f, 0.1f, 0.1f));
    }
}

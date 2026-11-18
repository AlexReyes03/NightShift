using UnityEngine;

// Tarjeta de acceso (GDD §17): abre las puertas del mismo color (Door.requiredKey).
public class Keycard : KeyItem
{
    public string color = "roja";

    protected override string KeyId => color;
    protected override string DisplayName => "tarjeta " + color;
    protected override string ObjectiveId => "tarjeta_" + color;
    protected override string PickupId => "tarjeta";
    protected override Color ItemColor => color == "azul" ? new Color(0.25f, 0.5f, 1f) : new Color(0.75f, 0.22f, 0.17f);

    protected override void BuildFallback(Transform visual)
    {
        // Tarjeta plana de color con una franja blanca.
        PickupVisuals.CreatePrimitive(PrimitiveType.Cube, visual, Vector3.zero, new Vector3(0.26f, 0.17f, 0.015f), ItemColor);
        PickupVisuals.CreatePrimitive(PrimitiveType.Cube, visual, new Vector3(0f, 0.04f, -0.009f), new Vector3(0.26f, 0.03f, 0.002f), Color.white);
    }
}

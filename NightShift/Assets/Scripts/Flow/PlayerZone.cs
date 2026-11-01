using UnityEngine;

// Utilidad compartida por los triggers del flujo: ¿el collider es del jugador?
public static class PlayerZone
{
    public static bool IsPlayer(Collider other) =>
        other && (other.CompareTag("Player") || other.GetComponentInParent<FPS_PlayerController>() != null);
}

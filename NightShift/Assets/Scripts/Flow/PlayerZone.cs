using UnityEngine;

// Utilidad compartida por los triggers del flujo: ¿el collider es del jugador?
public static class PlayerZone
{
    public static bool IsPlayer(Collider other) =>
        other && (other.CompareTag("Player") || other.GetComponentInParent<FPS_PlayerController>() != null);

    // Respaldo del trigger: ¿el jugador está dentro de los límites del collider?
    // (OnTriggerEnter no se dispara si el jugador aparece ya adentro, p. ej. al reaparecer en un checkpoint).
    public static bool PlayerWithin(Collider zone)
    {
        var hp = PlayerHealth.Instance;
        if (!zone || !hp) return false;
        Vector3 p = hp.transform.position + Vector3.up * 0.9f;
        return zone.bounds.Contains(p) || zone.bounds.Contains(hp.transform.position + Vector3.up * 0.1f);
    }
}

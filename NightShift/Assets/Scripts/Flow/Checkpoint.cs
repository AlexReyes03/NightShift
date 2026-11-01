using UnityEngine;

// Trigger de checkpoint (lo crea FlowSetup en cada Marker_Checkpoint_*). Se activa una sola vez.
[RequireComponent(typeof(Collider))]
public class Checkpoint : MonoBehaviour
{
    public string id = "checkpoint";

    bool reached;

    void Reset() => GetComponent<Collider>().isTrigger = true;

    void OnTriggerEnter(Collider other)
    {
        if (reached || !PlayerZone.IsPlayer(other)) return;
        if (PlayerHealth.Instance && PlayerHealth.Instance.IsDead) return;
        reached = true;
        if (LevelDirector.Instance) LevelDirector.Instance.ReachCheckpoint(id);
    }
}


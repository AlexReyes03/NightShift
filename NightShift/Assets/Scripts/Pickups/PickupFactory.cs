using UnityEngine;
using UnityEngine.AI;

// Crea objetos recogibles en tiempo de juego (lo que sueltan los zombies, GDD §12 "Recompensa").
// Guarda los modelos Synty que asigna PlayerSetup; si no existe en la escena, Spawn usa primitivas.
public class PickupFactory : MonoBehaviour
{
    public static PickupFactory Instance { get; private set; }

    [Header("Modelos (opcionales)")]
    public GameObject medkitModel;
    public GameObject armorModel;
    public GameObject ammoPistolModel;
    public GameObject ammoShotgunModel;
    public GameObject ammoRifleModel;

    [Tooltip("Segundos que dura en el suelo lo que suelta un zombie.")]
    public float dropLifetime = 30f;

    void Awake() { Instance = this; }
    void OnDestroy() { if (Instance == this) Instance = null; }

    // Crea un objeto en el suelo. Funciona aunque no haya PickupFactory en la escena.
    public static Pickup Spawn(PickupKind kind, WeaponType ammoType, Vector3 position)
    {
        var go = new GameObject("Drop_" + kind);
        go.transform.position = position;
        var pickup = go.AddComponent<Pickup>(); // agrega también su SphereCollider y Rigidbody
        pickup.kind = kind;
        pickup.ammoType = ammoType;
        // Start (que construye el modelo) corre después, así que el prefab se asigna a tiempo.
        if (Instance)
        {
            pickup.visualPrefab = Instance.ModelFor(kind, ammoType);
            pickup.lifetime = Instance.dropLifetime;
        }
        else pickup.lifetime = 30f;
        return pickup;
    }

    // Punto cercano al jugador que puede alcanzar a pie y sin nada de por medio (ni la barricada).
    public static Vector3 PointNearPlayer(Transform player)
    {
        if (!NavMesh.SamplePosition(player.position, out var from, 3f, NavMesh.AllAreas)) return player.position;
        var path = new NavMeshPath();
        for (int i = 0; i < 8; i++)
        {
            Vector2 ring = Random.insideUnitCircle.normalized * Random.Range(1.5f, 3.5f);
            Vector3 candidate = from.position + new Vector3(ring.x, 0f, ring.y);
            if (NavMesh.SamplePosition(candidate, out var hit, 1.5f, NavMesh.AllAreas)
                && NavMesh.CalculatePath(from.position, hit.position, NavMesh.AllAreas, path)
                && path.status == NavMeshPathStatus.PathComplete
                && !Physics.Linecast(player.position + Vector3.up, hit.position + Vector3.up * 0.5f, ~0, QueryTriggerInteraction.Ignore)
                && !Physics.CheckSphere(hit.position + Vector3.up * 0.8f, 0.6f, ~0, QueryTriggerInteraction.Ignore)) // no pegada a un obstáculo
                return hit.position;
        }
        return player.position; // sin sitio libre: a sus pies, se recoge de inmediato
    }

    public GameObject ModelFor(PickupKind kind, WeaponType ammoType)
    {
        if (kind == PickupKind.Botiquin) return medkitModel;
        if (kind == PickupKind.Chaleco) return armorModel;
        switch (ammoType)
        {
            case WeaponType.Escopeta: return ammoShotgunModel;
            case WeaponType.Rifle: return ammoRifleModel;
            default: return ammoPistolModel;
        }
    }
}

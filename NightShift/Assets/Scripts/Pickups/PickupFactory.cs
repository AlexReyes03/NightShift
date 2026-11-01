using UnityEngine;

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

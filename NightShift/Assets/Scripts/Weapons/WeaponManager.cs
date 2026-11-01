using UnityEngine;

// CONTRATO (lo implementa la rama mejoras/combate). GDD §5: pistola, escopeta, rifle; recarga, cambio, cuerpo a cuerpo.
// Va en el objeto Player. Mantener estas firmas públicas: otros sistemas las usan.
public class WeaponManager : MonoBehaviour
{
    public static WeaponManager Instance { get; private set; }

    protected virtual void Awake() { Instance = this; }

    public virtual bool IsUnlocked(WeaponType type) => type == WeaponType.Pistola;

    // Agrega el arma al arsenal (recoger arma). Devuelve false si ya la tenía.
    public virtual bool Unlock(WeaponType type, bool equip = true) => false;

    // Suma munición a la reserva. Devuelve false si la reserva ya estaba llena (no se consume la caja).
    public virtual bool AddAmmo(WeaponType type, int amount) => false;

    // Estado para checkpoints: armas desbloqueadas y munición (cargador y reserva por arma).
    [System.Serializable]
    public struct State
    {
        public bool[] unlocked;
        public int[] magazine;
        public int[] reserve;
        public int current;
    }

    public virtual State GetState() => default;
    public virtual void SetState(State s) { }
}

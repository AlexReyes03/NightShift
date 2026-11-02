using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

// Arsenal del jugador (GDD §5): disparo, recarga y cambio de arma. Va en el objeto Player.
// Lee el input (clic izquierdo, R, 1/2/3, rueda del ratón) y le dice a cada Weapon qué hacer.
// El golpe cuerpo a cuerpo está aparte (MeleeAttack) porque funciona aunque se esté recargando o cambiando.
//
// CONTRATO: otros sistemas usan Instance, IsUnlocked, Unlock, AddAmmo y GetState/SetState. No cambiar firmas.
public class WeaponManager : MonoBehaviour
{
    public static WeaponManager Instance { get; private set; }

    [Header("Armas (índice = WeaponType: 0 Pistola, 1 Escopeta, 2 Rifle)")]
    public Weapon[] weapons = new Weapon[3];

    [Header("Referencias")]
    public Camera playerCamera;          // el rayo sale del centro de esta cámara
    public CameraRecoil recoil;
    public ImpactEffects impacts;

    [Header("GDD §5")]
    public float switchTime = 0.5f;      // duración del cambio de arma (mitad bajar, mitad subir)
    public bool isMenu;                  // Nivel_Start: solo pistola y activa los objetivos del menú

    readonly bool[] unlocked = new bool[3];
    WeaponType current = WeaponType.Pistola;
    Coroutine action;                    // recarga o cambio en curso
    bool reloading, switching;
    bool dryFireLatched;                 // evita repetir el "clic" en vacío mientras se mantiene el botón

    public WeaponType Current => current;
    public Weapon CurrentWeapon => GetWeapon(current);
    public bool IsReloading => reloading;
    public bool IsSwitching => switching;

    public Weapon GetWeapon(WeaponType type)
    {
        int i = (int)type;
        return weapons != null && i < weapons.Length ? weapons[i] : null;
    }

    protected virtual void Awake()
    {
        Instance = this;
        if (!playerCamera) playerCamera = GetComponentInChildren<Camera>();

        // Al inicio solo se tiene la pistola, con su cargador lleno y la reserva inicial.
        foreach (var w in weapons) if (w) w.SetAmmo(0, 0);
        unlocked[(int)WeaponType.Pistola] = true;
        var pistol = GetWeapon(WeaponType.Pistola);
        if (pistol) pistol.GiveStartingAmmo();
    }

    void Start()
    {
        ShowOnly(current);
        RaiseAll();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // ---------------------------------------------------------------- Input

    void Update()
    {
        if (!FPS_PlayerController.InputEnabled) return;   // pausa
        var kb = Keyboard.current;
        var mouse = Mouse.current;
        if (kb == null || mouse == null) return;

        // Cambio de arma: 1 / 2 / 3 o rueda del ratón.
        if (kb.digit1Key.wasPressedThisFrame) SwitchTo(WeaponType.Pistola);
        if (kb.digit2Key.wasPressedThisFrame) SwitchTo(WeaponType.Escopeta);
        if (kb.digit3Key.wasPressedThisFrame) SwitchTo(WeaponType.Rifle);
        float scroll = mouse.scroll.ReadValue().y;
        if (scroll < 0f) Cycle(+1);       // rueda hacia abajo: siguiente arma
        else if (scroll > 0f) Cycle(-1);  // rueda hacia arriba: anterior

        if (kb.rKey.wasPressedThisFrame) TryReload();

        // Disparo: un clic por disparo, o mantener presionado en armas automáticas (rifle).
        bool pressed = mouse.leftButton.wasPressedThisFrame;
        bool held = mouse.leftButton.isPressed;
        if (!held) dryFireLatched = false;
        var weapon = CurrentWeapon;
        if (weapon && (weapon.data.automatic ? held : pressed)) TryFire();
    }

    // Disparo desde código (Revolver_Controller.PullTrigger, prueba automática).
    public void PullTrigger()
    {
        dryFireLatched = false;
        TryFire();
    }

    // ---------------------------------------------------------------- Disparo

    void TryFire()
    {
        var w = CurrentWeapon;
        // No se dispara durante la recarga ni durante el cambio de arma; se respeta la cadencia.
        if (!w || reloading || switching || !w.IsReadyToFire || !playerCamera) return;

        // Tutorial: nunca se queda sin balas (solo disparando se avanza y ahí no hay cajas de munición).
        if (isMenu && w.Magazine <= 0 && w.Reserve <= 0) w.GiveStartingAmmo();

        if (w.Magazine <= 0)
        {
            // Gatillo en vacío: avisa (sonido de "clic") y recarga sola si hay reserva.
            if (dryFireLatched) return;
            dryFireLatched = true;
            GameEvents.RaiseDryFire(current);
            TryReload();
            return;
        }

        w.Fire(playerCamera.transform, isMenu, impacts);
        if (recoil) recoil.AddRecoil(w.data.recoilPitch, w.data.recoilYaw, w.data.shake);
        RaiseAmmo(current);
    }

    // ---------------------------------------------------------------- Recarga

    public bool TryReload()
    {
        var w = CurrentWeapon;
        if (!w || reloading || switching || !w.CanReload) return false;
        action = StartCoroutine(ReloadRoutine(w));
        return true;
    }

    IEnumerator ReloadRoutine(Weapon w)
    {
        reloading = true;
        GameEvents.RaiseReloadStateChanged(w.Type, true);

        // Animación: el arma baja y vuelve a subir durante todo el tiempo de recarga.
        float duration = w.data.reloadTime;
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            if (w.viewmodel) w.viewmodel.SetLowered(Mathf.Sin(Mathf.PI * t / duration) * w.viewmodel.reloadDip);
            yield return null;
        }
        if (w.viewmodel) w.viewmodel.SetLowered(0f);

        w.FinishReload();
        reloading = false;
        action = null;
        GameEvents.RaiseReloadStateChanged(w.Type, false);
        RaiseAmmo(w.Type);
    }

    // Cancela la recarga sin dar las balas (por ejemplo al cambiar de arma).
    void CancelReload()
    {
        if (!reloading) return;
        if (action != null) StopCoroutine(action);
        action = null;
        reloading = false;
        var w = CurrentWeapon;
        if (w && w.viewmodel) w.viewmodel.SetLowered(0f);
        GameEvents.RaiseReloadStateChanged(current, false);
    }

    // ---------------------------------------------------------------- Cambio de arma

    public void SwitchTo(WeaponType type)
    {
        if (switching || type == current || !IsUnlocked(type) || !GetWeapon(type)) return;
        CancelReload();
        action = StartCoroutine(SwitchRoutine(type));
    }

    // Busca la siguiente arma desbloqueada en la dirección indicada (+1 / −1).
    void Cycle(int direction)
    {
        for (int step = 1; step < 3; step++)
        {
            var type = (WeaponType)(((int)current + direction * step + 3) % 3);
            if (IsUnlocked(type) && GetWeapon(type))
            {
                SwitchTo(type);
                return;
            }
        }
    }

    IEnumerator SwitchRoutine(WeaponType type)
    {
        switching = true;
        float half = switchTime * 0.5f;

        // 1) Bajar el arma actual.
        var oldWeapon = CurrentWeapon;
        yield return AnimateLowered(oldWeapon, 0f, 1f, half);
        if (oldWeapon) oldWeapon.gameObject.SetActive(false);

        // 2) Cambiar de modelo y avisar al HUD.
        current = type;
        var newWeapon = CurrentWeapon;
        newWeapon.gameObject.SetActive(true);
        if (newWeapon.viewmodel) newWeapon.viewmodel.SetLowered(1f);
        GameEvents.RaiseWeaponChanged(current);
        RaiseAmmo(current);

        // 3) Subir la nueva.
        yield return AnimateLowered(newWeapon, 1f, 0f, half);
        switching = false;
        action = null;
    }

    static IEnumerator AnimateLowered(Weapon w, float from, float to, float duration)
    {
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            if (w && w.viewmodel) w.viewmodel.SetLowered(Mathf.Lerp(from, to, t / duration));
            yield return null;
        }
        if (w && w.viewmodel) w.viewmodel.SetLowered(to);
    }

    // Muestra solo el modelo del arma equipada (sin animación).
    void ShowOnly(WeaponType type)
    {
        for (int i = 0; i < weapons.Length; i++)
        {
            if (!weapons[i]) continue;
            weapons[i].gameObject.SetActive(i == (int)type);
            if (weapons[i].viewmodel) weapons[i].viewmodel.SetLowered(0f);
        }
    }

    // ---------------------------------------------------------------- Contrato

    public virtual bool IsUnlocked(WeaponType type) => unlocked[(int)type];

    // Agrega el arma al arsenal (recoger arma). Devuelve false si ya la tenía (o si no existe en este nivel).
    public virtual bool Unlock(WeaponType type, bool equip = true)
    {
        var w = GetWeapon(type);
        if (isMenu || !w || unlocked[(int)type]) return false;

        unlocked[(int)type] = true;
        w.GiveStartingAmmo();
        GameEvents.RaiseWeaponUnlocked();
        RaiseAmmo(type);
        if (equip) SwitchTo(type);
        return true;
    }

    // Suma munición a la reserva. Devuelve false si la reserva ya estaba llena (no se consume la caja).
    public virtual bool AddAmmo(WeaponType type, int amount)
    {
        var w = GetWeapon(type);
        if (!w || !w.AddReserve(amount)) return false;
        RaiseAmmo(type);
        return true;
    }

    // Estado para checkpoints y para pasar de un nivel a otro: armas desbloqueadas y munición.
    [System.Serializable]
    public struct State
    {
        public bool[] unlocked;
        public int[] magazine;
        public int[] reserve;
        public int current;
    }

    public virtual State GetState()
    {
        var s = new State { unlocked = new bool[3], magazine = new int[3], reserve = new int[3], current = (int)current };
        for (int i = 0; i < 3; i++)
        {
            s.unlocked[i] = unlocked[i];
            var w = GetWeapon((WeaponType)i);
            s.magazine[i] = w ? w.Magazine : 0;
            s.reserve[i] = w ? w.Reserve : 0;
        }
        return s;
    }

    public virtual void SetState(State s)
    {
        if (s.unlocked == null || s.magazine == null || s.reserve == null) return;   // estado vacío: se ignora

        // Se interrumpe cualquier recarga o cambio en curso.
        if (action != null) StopCoroutine(action);
        action = null;
        if (reloading) GameEvents.RaiseReloadStateChanged(current, false);
        reloading = switching = false;

        for (int i = 0; i < 3; i++)
        {
            var w = GetWeapon((WeaponType)i);
            bool has = i < s.unlocked.Length && s.unlocked[i] && w && !isMenu;
            unlocked[i] = has || i == (int)WeaponType.Pistola;   // la pistola siempre está
            if (w) w.SetAmmo(i < s.magazine.Length ? s.magazine[i] : 0, i < s.reserve.Length ? s.reserve[i] : 0);
        }

        var wanted = (WeaponType)Mathf.Clamp(s.current, 0, 2);
        current = IsUnlocked(wanted) && GetWeapon(wanted) ? wanted : WeaponType.Pistola;
        ShowOnly(current);
        RaiseAll();
    }

    // ---------------------------------------------------------------- Eventos

    void RaiseAmmo(WeaponType type)
    {
        var w = GetWeapon(type);
        if (w) GameEvents.RaiseAmmoChanged(type, w.Magazine, w.Reserve);
    }

    // Estado completo para el HUD (al iniciar el nivel y al cargar un checkpoint).
    // La munición del arma equipada va al final para que sea la última que reciba el HUD.
    void RaiseAll()
    {
        for (int i = 0; i < 3; i++)
            if (unlocked[i] && i != (int)current) RaiseAmmo((WeaponType)i);
        GameEvents.RaiseWeaponChanged(current);
        RaiseAmmo(current);
    }
}

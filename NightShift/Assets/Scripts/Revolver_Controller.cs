using UnityEngine;

// Revólver en mano = la pistola del GDD.
// La lógica de disparo ahora vive en Weapon / WeaponManager (munición, cadencia, recarga, daño).
// Este componente se queda en el modelo "Revolver_FPS" para guardar sus referencias
// (animación, sonido, boca del cañón, partículas), que CombatSetup reutiliza al configurar la pistola.
public class Revolver_Controller : MonoBehaviour
{
    [Header("Modelo")]
    public Animator revolver_Mesh;          // anima el gatillo, el martillo, el tambor y el fogonazo
    public AudioSource sFX_Shoot;           // sonido de disparo (respaldo; el área de audio usa eventos)
    public Transform muzzleTransform;       // boca del cañón

    [Header("Primera persona")]
    public Transform aimOrigin;             // la cámara: el rayo sale del centro de la pantalla
    public bool isMenu;                     // Nivel_Start: los disparos activan los objetivos del menú

    [Header("Partículas de impacto (las usa ImpactEffects)")]
    public GameObject bloodEffectPrefab;
    public GameObject smokeEffectPrefab;

    [Header("Ya no se usan (el conversor todavía los asigna)")]
    public float shotCooldown = 0.35f;      // la cadencia ahora está en WeaponData (3 disparos/s)
    public bool laserEnabled;
    public Transform hitDot;

    // Disparar desde código (la prueba automática). Pasa por WeaponManager para gastar munición y respetar la cadencia.
    public void PullTrigger()
    {
        if (WeaponManager.Instance) WeaponManager.Instance.PullTrigger();
    }
}

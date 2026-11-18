using UnityEngine;

// Animación por código del arma en primera persona (no necesita clips):
//  - bajar/subir el arma al cambiar de arma y al recargar (SetLowered),
//  - golpe hacia atrás al disparar (PlayShot),
//  - empuje hacia adelante con la culata (PlayMelee).
// Todo se calcula como desplazamiento sobre la pose de reposo que tiene el objeto al iniciar.
public class WeaponViewmodel : MonoBehaviour
{
    [Header("Efectos del disparo (opcionales)")]
    public Animator animator;           // revólver: Animator "Revolver_Mesh"
    public string shootState = "";      // revólver: "Anim_Revolver_Shoot"
    public AudioSource shotAudio;       // sonido de respaldo (el área de audio usa GameEvents.ShotFired)

    [Header("Arma abajo (cambio de arma y recarga)")]
    public Vector3 loweredOffset = new Vector3(0f, -0.28f, -0.05f);
    public Vector3 loweredRotation = new Vector3(35f, 0f, -10f);
    [Range(0f, 1f)] public float reloadDip = 0.45f;   // cuánto se baja durante la recarga

    [Header("Retroceso visual")]
    public float kickDistance = 0.05f;   // metros hacia atrás
    public float kickAngle = 6f;         // grados hacia arriba
    public float kickRecovery = 14f;     // qué tan rápido regresa

    [Header("Culatazo")]
    public Vector3 meleeOffset = new Vector3(-0.08f, 0.05f, 0.2f);
    public Vector3 meleeRotation = new Vector3(-15f, -30f, 25f);
    public float meleeDuration = 0.35f;

    Vector3 restPosition;
    Quaternion restRotation;
    float lowered;          // 0 = en posición, 1 = completamente abajo
    float kick;             // retroceso actual (decae solo)
    float meleeElapsed = float.MaxValue;

    void Awake()
    {
        restPosition = transform.localPosition;
        restRotation = transform.localRotation;
    }

    public void SetLowered(float amount) => lowered = Mathf.Clamp01(amount);

    public void PlayShot(float strength)
    {
        kick = Mathf.Min(kick + strength, 2f);
        if (animator && !string.IsNullOrEmpty(shootState)) animator.Play(shootState, 0, 0f);
        if (shotAudio && shotAudio.clip) shotAudio.PlayOneShot(shotAudio.clip);
    }

    public void PlayMelee() => meleeElapsed = 0f;

    void Update()
    {
        float dt = Time.deltaTime;

        // El retroceso se recupera de forma exponencial (igual a cualquier FPS).
        kick = Mathf.Lerp(kick, 0f, 1f - Mathf.Exp(-kickRecovery * dt));

        // El culatazo sube y baja en forma de "campana" durante meleeDuration.
        float melee = 0f;
        if (meleeElapsed < meleeDuration)
        {
            meleeElapsed += dt;
            melee = Mathf.Sin(Mathf.PI * Mathf.Clamp01(meleeElapsed / meleeDuration));
        }

        Vector3 position = restPosition
                         + loweredOffset * lowered
                         + meleeOffset * melee
                         + Vector3.back * (kickDistance * kick);
        Vector3 euler = loweredRotation * lowered
                      + meleeRotation * melee
                      + Vector3.left * (kickAngle * kick);

        transform.localPosition = position;
        transform.localRotation = restRotation * Quaternion.Euler(euler);
    }
}

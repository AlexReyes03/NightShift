using UnityEngine;

// Pasos del jugador (GDD §22 "Pasos: del jugador según superficie").
// Va en el Player (junto al CharacterController). Mide cuánto avanza en el suelo y cada
// "zancada" reproduce un paso: al correr la zancada se cubre en menos tiempo, así que los
// pasos suenan más rápido y un poco más fuerte.
// Superficie: rayo hacia abajo; si el objeto o su PhysicsMaterial se llama "metal" (o tiene
// el tag "Metal") suenan pasos metálicos, si no, los de la superficie por defecto del nivel.
[RequireComponent(typeof(CharacterController))]
public class PlayerFootsteps : MonoBehaviour
{
    public enum Surface { Concreto, Metal }

    public AudioClip[] concreteSteps;
    public AudioClip[] metalSteps;
    [Tooltip("Superficie si el suelo no indica otra (AudioSetup pone Metal en el búnker).")]
    public Surface defaultSurface = Surface.Concreto;

    [Header("Ritmo")]
    [Tooltip("Velocidad de caminar del FPS_PlayerController (m/s).")]
    public float walkSpeed = 3.5f;
    [Tooltip("Velocidad de correr del FPS_PlayerController (m/s).")]
    public float sprintSpeed = 6f;
    [Tooltip("Metros entre pasos al caminar y al correr.")]
    public float walkStride = 1.6f;
    public float sprintStride = 2.1f;
    [Range(0f, 1f)] public float walkVolume = 0.35f;
    [Range(0f, 1f)] public float sprintVolume = 0.55f;

    CharacterController controller;
    AudioSource source;
    float distance;        // metros recorridos desde el último paso
    float airTime;
    int lastIndex = -1;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;  // son del propio jugador: 2D
    }

    void Update()
    {
        if (!controller.isGrounded)
        {
            airTime += Time.deltaTime;
            return;
        }

        // Aterrizaje después de un salto o caída: un paso más fuerte.
        if (airTime > 0.3f) Step(sprintVolume + 0.15f);
        airTime = 0f;

        Vector3 v = controller.velocity;
        float speed = new Vector3(v.x, 0f, v.z).magnitude;
        if (speed < 0.5f)
        {
            // Quieto: el siguiente paso suena en cuanto vuelva a moverse.
            distance = walkStride * 0.8f;
            return;
        }

        // 0 = caminando, 1 = corriendo
        float run = Mathf.InverseLerp(walkSpeed, sprintSpeed, speed);
        float stride = Mathf.Lerp(walkStride, sprintStride, run);

        distance += speed * Time.deltaTime;
        if (distance >= stride)
        {
            distance = 0f;
            Step(Mathf.Lerp(walkVolume, sprintVolume, run));
        }
    }

    void Step(float volume)
    {
        AudioClip[] clips = CurrentSurface() == Surface.Metal ? metalSteps : concreteSteps;
        if (clips == null || clips.Length == 0) return;

        // Elegimos uno al azar sin repetir el anterior para que no suene "metralleta".
        int i = Random.Range(0, clips.Length);
        if (clips.Length > 1 && i == lastIndex) i = (i + 1) % clips.Length;
        lastIndex = i;

        source.pitch = Random.Range(0.92f, 1.08f);
        source.PlayOneShot(clips[i], volume * GameSettings.SfxVolume);
    }

    Surface CurrentSurface()
    {
        Vector3 origin = transform.position + Vector3.up * 0.3f;
        if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 1.5f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (IsMetal(hit.collider)) return Surface.Metal;
        }
        return defaultSurface;
    }

    static bool IsMetal(Collider c)
    {
        if (c.tag == "Metal") return true;  // comparación de texto: no falla si el tag no existe
        if (c.sharedMaterial != null && c.sharedMaterial.name.ToLowerInvariant().Contains("metal")) return true;
        return c.gameObject.name.ToLowerInvariant().Contains("metal");
    }
}

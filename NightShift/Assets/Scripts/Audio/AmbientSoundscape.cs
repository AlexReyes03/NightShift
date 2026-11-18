using UnityEngine;

// Ambiente sonoro del nivel (GDD §22 "Ambiente: zumbido de luces, goteo, alarmas lejanas,
// gemidos de zombies en 3D que anticipan enemigos fuera de vista").
// - loopClip: cama de fondo continua (opcional; Nivel_Game ya trae la suya en la escena).
// - randomClips: sonidos sueltos cada cierto tiempo en un punto al azar ALREDEDOR del jugador,
//   en 3D, a varios metros: se oyen "por allá" sin que haya nada a la vista.
public class AmbientSoundscape : MonoBehaviour
{
    public AudioClip loopClip;
    [Range(0f, 1f)] public float loopVolume = 0.25f;

    public AudioClip[] randomClips;
    [Range(0f, 1f)] public float randomVolume = 0.6f;
    [Tooltip("Segundos mínimos y máximos entre sonidos sueltos.")]
    public float minInterval = 8f;
    public float maxInterval = 18f;
    [Tooltip("Distancia al jugador a la que suenan (metros).")]
    public float minDistance = 8f;
    public float maxDistance = 20f;

    // Fuentes con Play On Awake que ya vienen en las escenas y también obedecen a EFECTOS.
    static readonly string[] SceneSources = { "Environment", "Radio_Start" };

    AudioSource loopSource;
    AudioSource oneShotSource;
    float nextTime;

    void Awake()
    {
        BindSceneSources();

        if (loopClip)
        {
            loopSource = gameObject.AddComponent<AudioSource>();
            loopSource.clip = loopClip;
            loopSource.loop = true;
            SfxVolumeBinder.Bind(loopSource, loopVolume);
            loopSource.spatialBlend = 0f;
            loopSource.playOnAwake = false;
            loopSource.Play();
        }

        // Fuente 3D en un objeto hijo que movemos a cada punto al azar.
        var go = new GameObject("Ambiente_3D");
        go.transform.SetParent(transform, false);
        oneShotSource = go.AddComponent<AudioSource>();
        oneShotSource.playOnAwake = false;
        oneShotSource.spatialBlend = 1f;
        oneShotSource.rolloffMode = AudioRolloffMode.Linear;
        oneShotSource.minDistance = 3f;
        oneShotSource.maxDistance = maxDistance + 15f;
        oneShotSource.dopplerLevel = 0f;
        SfxVolumeBinder.Bind(oneShotSource, 1f);

        ScheduleNext();
    }

    // El volumen que trae la escena se conserva como base.
    static void BindSceneSources()
    {
        foreach (var source in FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (System.Array.IndexOf(SceneSources, source.gameObject.name) >= 0)
                SfxVolumeBinder.Bind(source, source.volume);
    }

    void ScheduleNext() => nextTime = Time.time + Random.Range(minInterval, maxInterval);

    void Update()
    {
        if (randomClips == null || randomClips.Length == 0 || Time.time < nextTime) return;
        ScheduleNext();

        Camera cam = Camera.main;
        if (cam == null) return;

        // Punto al azar en un anillo alrededor de quien escucha.
        Vector2 dir = Random.insideUnitCircle.normalized;
        float dist = Random.Range(minDistance, maxDistance);
        Vector3 pos = cam.transform.position + new Vector3(dir.x, 0f, dir.y) * dist;

        oneShotSource.transform.position = pos;
        oneShotSource.pitch = Random.Range(0.85f, 1.1f);
        oneShotSource.PlayOneShot(randomClips[Random.Range(0, randomClips.Length)], randomVolume);
    }
}

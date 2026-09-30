using UnityEngine;
using System.Collections;

public class FlickeringLight : MonoBehaviour
{
    [Header("Configuración del Parpadeo")]
    public Light spotlight;
    public float minIntensity = 0f;
    public float maxIntensity = 3f;
    public float minFlickerSpeed = 0.05f;
    public float maxFlickerSpeed = 0.2f;

    [Header("Patrones de Fallo")]
    public bool enableRandomFlickers = true;
    public float chanceOfRandomFlicker = 0.1f;
    public float randomFlickerDuration = 0.1f;

    private float targetIntensity;
    private float flickerTimer;
    private float randomFlickerTimer = 0f;
    private float originalIntensity;

    void Start()
    {
        if (spotlight == null)
            spotlight = GetComponent<Light>();

        originalIntensity = spotlight.intensity;
        SetNewTarget();
    }

    void Update()
    {
        // Parpadeo normal
        flickerTimer -= Time.deltaTime;
        if (flickerTimer <= 0f)
        {
            spotlight.intensity = targetIntensity;
            SetNewTarget();
        }

        // Parpadeos aleatorios más dramáticos
        if (enableRandomFlickers && randomFlickerTimer <= 0f)
        {
            if (Random.Range(0f, 1f) < chanceOfRandomFlicker)
            {
                StartCoroutine(RandomFlicker());
            }
            randomFlickerTimer = Random.Range(1f, 3f);
        }
        else
        {
            randomFlickerTimer -= Time.deltaTime;
        }
    }

    void SetNewTarget()
    {
        targetIntensity = Random.Range(minIntensity, maxIntensity);
        flickerTimer = Random.Range(minFlickerSpeed, maxFlickerSpeed);
    }

    IEnumerator RandomFlicker()
    {
        float original = spotlight.intensity;

        // Apagado rápido
        spotlight.intensity = 0f;
        yield return new WaitForSeconds(Random.Range(0.05f, 0.1f));

        // Encendido
        spotlight.intensity = originalIntensity;
        yield return new WaitForSeconds(Random.Range(0.05f, 0.1f));

        // Posible segundo apagado
        if (Random.Range(0f, 1f) > 0.5f)
        {
            spotlight.intensity = 0f;
            yield return new WaitForSeconds(Random.Range(0.1f, 0.3f));
            spotlight.intensity = originalIntensity;
        }
    }
}
using UnityEngine;

// Tubo de HX-9 incrustado en el jefe. Brilla verde (emisión) y "late" de tamaño como telegrafía:
// al cargar la embestida, al levantar los brazos y antes de reventar en charcos de ácido (fase 3).
public class BossTube : MonoBehaviour
{
    public Color glowColor = new Color32(0x2E, 0xCC, 0x71, 0xFF); // verde tóxico del GDD
    public float baseIntensity = 1.2f;    // brillo en reposo
    public float maxIntensity = 6f;       // brillo máximo de la telegrafía
    public float pulseScale = 0.25f;      // cuánto crece al latir
    public float pulseSpeed = 18f;
    public Light tubeLight;               // luz verde opcional
    public float lightIntensity = 2f;

    Material material;
    Vector3 baseScale;
    float glow;        // brillo actual 0–1
    float targetGlow;  // brillo pedido por el jefe

    void Awake()
    {
        baseScale = transform.localScale;
        var rend = GetComponent<Renderer>();
        if (rend)
        {
            // Copia propia del material (solo hay unos pocos tubos) para animar su emisión.
            material = rend.material;
            material.EnableKeyword("_EMISSION");
        }
        Apply(0f);
    }

    // 0 = reposo, 1 = brillo máximo.
    public void SetGlow(float amount) => targetGlow = Mathf.Clamp01(amount);

    void Update()
    {
        glow = Mathf.MoveTowards(glow, targetGlow, Time.deltaTime * 4f);
        float pulse = glow * (Mathf.Sin(Time.time * pulseSpeed) * 0.5f + 0.5f);
        transform.localScale = baseScale * (1f + pulse * pulseScale);
        Apply(glow);
    }

    void Apply(float g)
    {
        float intensity = Mathf.Lerp(baseIntensity, maxIntensity, g);
        if (material) material.SetColor("_EmissionColor", glowColor * intensity);
        if (tubeLight) tubeLight.intensity = lightIntensity * Mathf.Lerp(0.5f, 2f, g);
    }

    void OnDestroy()
    {
        if (material) Destroy(material);
    }
}

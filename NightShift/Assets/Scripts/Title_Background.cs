using UnityEngine;

// Fondo del menú principal: acercamiento lento y un parpadeo de luz roja (luces de emergencia).
public class Title_Background : MonoBehaviour
{
    public RectTransform image;           // imagen de fondo
    public CanvasGroup emergencyLight;    // capa roja que parpadea
    public float zoomAmount = 0.06f;
    public float zoomPeriod = 30f;
    public float drift = 25f;

    void Update()
    {
        float t = Time.unscaledTime;
        if (image)
        {
            float s = 1.04f + zoomAmount * (0.5f + 0.5f * Mathf.Sin(t * Mathf.PI * 2f / zoomPeriod));
            image.localScale = new Vector3(s, s, 1f);
            image.anchoredPosition = new Vector2(Mathf.Sin(t * 0.07f) * drift, Mathf.Cos(t * 0.05f) * drift * 0.5f);
        }
        if (emergencyLight)
        {
            // Pulso lento con un apagón breve de vez en cuando.
            float pulse = 0.5f + 0.5f * Mathf.Sin(t * 1.6f);
            float flicker = Mathf.PerlinNoise(t * 3f, 0.37f) > 0.82f ? 0.2f : 1f;
            emergencyLight.alpha = Mathf.Lerp(0.05f, 0.22f, pulse) * flicker;
        }
    }
}

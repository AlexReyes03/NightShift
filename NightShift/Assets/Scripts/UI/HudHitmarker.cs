using UnityEngine;
using UnityEngine.UI;

// Hitmarker (GDD §16): cuatro marcas diagonales rojas alrededor de la mira al acertar un disparo.
// En un disparo a la cabeza se ve más grande. Se desvanece en `duration` segundos.
public class HudHitmarker : MonoBehaviour
{
    public float duration = 0.25f;
    public float headshotScale = 1.6f;
    public Color color = UIFactory.Red;

    CanvasGroup group;
    float timer;
    float scale = 1f;

    // Crea las marcas dentro de `parent` (centro de la pantalla).
    public static HudHitmarker Create(Transform parent)
    {
        var rt = UIFactory.Place(UIFactory.CreateRect("Hitmarker", parent), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(60f, 60f));
        var hm = rt.gameObject.AddComponent<HudHitmarker>();
        hm.group = rt.gameObject.AddComponent<CanvasGroup>();
        hm.group.alpha = 0f;
        hm.group.blocksRaycasts = false;

        // Una marca por esquina, girada 45°, separada del centro para no tapar la mira.
        Vector2[] corners = { new Vector2(1, 1), new Vector2(-1, 1), new Vector2(1, -1), new Vector2(-1, -1) };
        foreach (var c in corners)
        {
            Image line = UIFactory.CreateImage("Marca", rt, hm.color);
            var lrt = UIFactory.Place(line.rectTransform, new Vector2(0.5f, 0.5f), c * 13f, new Vector2(12f, 3f));
            lrt.localRotation = Quaternion.Euler(0f, 0f, c.x * c.y > 0 ? 45f : -45f);
        }
        return hm;
    }

    public void Show(bool headshot)
    {
        timer = duration;
        scale = headshot ? headshotScale : 1f;
    }

    void Update()
    {
        if (timer <= 0f) { group.alpha = 0f; return; }
        timer -= Time.unscaledDeltaTime;
        float t = Mathf.Clamp01(timer / duration);
        group.alpha = t;
        // Pequeño "golpe": empieza un poco más grande y se cierra.
        transform.localScale = Vector3.one * scale * Mathf.Lerp(1f, 1.25f, t);
    }
}

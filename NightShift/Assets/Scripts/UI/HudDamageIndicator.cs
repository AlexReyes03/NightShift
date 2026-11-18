using UnityEngine;
using UnityEngine.UI;

// Indicador direccional de daño (GDD §16): viñeta roja en el borde de la pantalla que apunta hacia
// el atacante durante 0.5 s. Hay una viñeta por borde (arriba = enfrente, abajo = detrás, izquierda, derecha)
// y cada una se enciende según qué tanto apunta el atacante hacia ese lado.
public class HudDamageIndicator : MonoBehaviour
{
    public float duration = 0.5f;
    [Range(0f, 1f)] public float minimumAlpha = 0.15f;   // un poco en todos los bordes para que siempre se note

    Image top, bottom, left, right;
    float timer;
    float aTop, aBottom, aLeft, aRight;   // intensidad del último golpe

    public static HudDamageIndicator Create(Transform parent, Color color)
    {
        var rt = UIFactory.Stretch(UIFactory.CreateRect("IndicadorDanio", parent));
        var di = rt.gameObject.AddComponent<HudDamageIndicator>();
        // El degradado es opaco en la parte de abajo del sprite; se gira para que lo opaco quede en cada borde.
        di.bottom = di.Edge(rt, color, new Vector2(0.5f, 0f), new Vector2(0f, 110f), new Vector2(2400f, 220f), 0f);
        di.top = di.Edge(rt, color, new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(2400f, 220f), 180f);
        di.left = di.Edge(rt, color, new Vector2(0f, 0.5f), new Vector2(110f, 0f), new Vector2(1600f, 220f), -90f);
        di.right = di.Edge(rt, color, new Vector2(1f, 0.5f), new Vector2(-110f, 0f), new Vector2(1600f, 220f), 90f);
        di.Apply(0f);
        return di;
    }

    Image Edge(RectTransform parent, Color color, Vector2 anchor, Vector2 pos, Vector2 size, float rotation)
    {
        Image img = UIFactory.CreateImage("Borde", parent, color);
        img.sprite = UIFactory.EdgeGradient();
        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);   // girar sobre el centro para que no se salga de la pantalla
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        rt.localRotation = Quaternion.Euler(0f, 0f, rotation);
        return img;
    }

    // `source` es la posición del atacante en el mundo.
    public void Flash(Vector3 source)
    {
        Camera cam = Camera.main;
        Vector3 local = cam ? cam.transform.InverseTransformDirection(source - cam.transform.position) : Vector3.zero;
        var dir = new Vector2(local.x, local.z);   // en el plano: x = derecha, y = enfrente

        if (dir.sqrMagnitude < 0.0001f)
        {
            aTop = aBottom = aLeft = aRight = 1f;   // sin dirección conocida: todos los bordes
        }
        else
        {
            dir.Normalize();
            aTop = Mathf.Max(minimumAlpha, Vector2.Dot(dir, Vector2.up));
            aBottom = Mathf.Max(minimumAlpha, Vector2.Dot(dir, Vector2.down));
            aRight = Mathf.Max(minimumAlpha, Vector2.Dot(dir, Vector2.right));
            aLeft = Mathf.Max(minimumAlpha, Vector2.Dot(dir, Vector2.left));
        }
        timer = duration;
    }

    void Update()
    {
        if (timer <= 0f) return;
        timer -= Time.deltaTime;
        Apply(Mathf.Clamp01(timer / duration));
    }

    void Apply(float t)
    {
        SetAlpha(top, aTop * t);
        SetAlpha(bottom, aBottom * t);
        SetAlpha(left, aLeft * t);
        SetAlpha(right, aRight * t);
    }

    static void SetAlpha(Image img, float a)
    {
        var c = img.color;
        c.a = a * 0.85f;
        img.color = c;
    }
}

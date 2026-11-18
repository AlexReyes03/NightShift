using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Piezas de UI creadas por código en runtime (HUD, pantallas de fin, diálogo de nueva partida).
// Estilo del GDD §21: Bebas Neue / Barlow Condensed, rojo #C0392B, paneles oscuros semitransparentes.
public static class UIFactory
{
    public static readonly Color Red = Hex("#C0392B");
    public static readonly Color Toxic = Hex("#2ECC71");
    public static readonly Color White = Hex("#ECEFF1");
    public static readonly Color Grey = Hex("#9AA3AB");
    public static readonly Color Panel = new Color(10f / 255f, 13f / 255f, 16f / 255f, 0.88f);

    public static Color Hex(string hex) { ColorUtility.TryParseHtmlString(hex, out var c); return c; }
    public static Color WithAlpha(Color c, float a) { c.a = a; return c; }

    public static RectTransform CreateRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = 5; // UI
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        return rt;
    }

    // Coloca un rect con ancla y pivote en el mismo punto (0..1), desplazamiento y tamaño en píxeles de referencia.
    public static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 position, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = anchor;
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
        return rt;
    }

    public static RectTransform Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return rt;
    }

    public static Image CreateImage(string name, Transform parent, Color color)
    {
        var img = CreateRect(name, parent).gameObject.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;   // el HUD nunca bloquea clics
        return img;
    }

    public static TextMeshProUGUI CreateText(string name, Transform parent, string text, TMP_FontAsset font, float size,
        Color color, TextAlignmentOptions align)
    {
        var tmp = CreateRect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
        if (font) tmp.font = font;
        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = align;
        tmp.richText = true;
        tmp.raycastTarget = false;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        tmp.overflowMode = TextOverflowModes.Overflow;
        return tmp;
    }

    // Barra horizontal: fondo + relleno. El relleno se escala con SetBar (anchorMax.x), sin necesitar sprites.
    public static RectTransform CreateBar(string name, Transform parent, Color back, Color fill, out Image fillImage)
    {
        var bg = CreateImage(name, parent, back);
        fillImage = CreateImage("Relleno", bg.transform, fill);
        var frt = fillImage.rectTransform;
        frt.anchorMin = Vector2.zero;
        frt.anchorMax = Vector2.one;
        frt.pivot = new Vector2(0f, 0.5f);
        frt.offsetMin = frt.offsetMax = Vector2.zero;
        return bg.rectTransform;
    }

    public static void SetBar(Image fill, float t)
    {
        if (!fill) return;
        var rt = fill.rectTransform;
        rt.anchorMax = new Vector2(Mathf.Clamp01(t), 1f);
        rt.offsetMax = Vector2.zero;
    }

    // Botón de menú: panel oscuro con borde rojo a la izquierda; se ilumina en rojo al pasar el ratón.
    public static Button CreateButton(string name, Transform parent, string label, TMP_FontAsset font, Vector2 size, UnityAction onClick)
    {
        var img = CreateImage(name, parent, WithAlpha(Color.black, 0.55f));
        img.raycastTarget = true;
        img.rectTransform.sizeDelta = size;

        var accent = CreateImage("Acento", img.transform, Red);
        Place(accent.rectTransform, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(6f, size.y));

        var txt = CreateText("Texto", img.transform, label, font, size.y * 0.55f, White, TextAlignmentOptions.Center);
        Stretch(txt.rectTransform);
        txt.characterSpacing = 4f;

        var button = img.gameObject.AddComponent<Button>();
        button.targetGraphic = img;
        var colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 0.45f, 0.4f, 1f);   // tiñe el panel hacia el rojo
        colors.pressedColor = Red;
        colors.selectedColor = Color.white;
        colors.colorMultiplier = 1.6f;
        colors.fadeDuration = 0.08f;
        button.colors = colors;
        if (onClick != null) button.onClick.AddListener(onClick);

        // Mismos sonidos que los botones de la escena (hover, confirmar, cancelar).
        var template = Object.FindFirstObjectByType<UIButtonSound>(FindObjectsInactive.Include);
        if (template)
        {
            var sound = img.gameObject.AddComponent<UIButtonSound>();
            sound.hoverClip = template.hoverClip;
            sound.confirmClip = template.confirmClip;
            sound.cancelClip = template.cancelClip;
            sound.isCancel = label.Contains("CANCELAR");
        }
        return button;
    }

    // Columna vertical para listas de botones o renglones.
    public static RectTransform CreateColumn(string name, Transform parent, float spacing)
    {
        var rt = CreateRect(name, parent);
        var layout = rt.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = spacing;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = false;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
        return rt;
    }

    // Degradado de opaco (borde) a transparente (centro), para la viñeta del daño.
    // Se genera una vez por código para no depender de imágenes.
    static Sprite edgeGradient;
    public static Sprite EdgeGradient()
    {
        if (edgeGradient) return edgeGradient;
        const int h = 64;
        var tex = new Texture2D(1, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < h; y++)
        {
            float a = 1f - y / (h - 1f);
            tex.SetPixel(0, y, new Color(1f, 1f, 1f, a * a));   // y = 0 es el borde de la pantalla
        }
        tex.Apply();
        edgeGradient = Sprite.Create(tex, new Rect(0, 0, 1, h), new Vector2(0.5f, 0.5f));
        return edgeGradient;
    }

    // Ruido en blanco y negro para la estática de la radio.
    static Texture2D noise;
    public static Texture2D Noise()
    {
        if (noise) return noise;
        const int size = 128;
        noise = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Point };
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float v = Random.value;
                noise.SetPixel(x, y, new Color(v, v, v, 1f));
            }
        noise.Apply();
        return noise;
    }
}

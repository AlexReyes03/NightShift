using TMPro;
using UnityEngine;

// Marcador del objetivo pendiente: rombo con los metros que faltan. Si el objetivo queda detrás o fuera
// de la zona útil de la pantalla, se pega al borde de esa zona y una flecha indica hacia dónde girar.
// La zona útil deja libres los paneles del HUD. Lo crea GameHUD; todo se dibuja con Image, sin sprites.
public class ObjectiveMarker : MonoBehaviour
{
    const float SideMargin = 80f, TopMargin = 200f, BottomMargin = 260f;   // unidades del Canvas
    const float TargetHeight = 1f;       // apunta a la altura del pecho, no al suelo
    const float HideDistance = 2.5f;     // ya encima del objetivo manda el aviso de interacción
    const float FadeRadius = 140f;       // cerca de la mira se atenúa para no estorbar al apuntar
    const float FadedAlpha = 0.35f;

    static readonly Vector2 LabelBelow = new Vector2(0f, -40f);
    static readonly Vector2 LabelAbove = new Vector2(0f, 40f);

    RectTransform canvasRect, content, arrow, labelBox;
    CanvasGroup group;
    TextMeshProUGUI distanceText;
    Camera cam;
    int shownMeters = -1;

    public static ObjectiveMarker Create(RectTransform canvasRect, TMP_FontAsset font)
    {
        var rt = UIFactory.Stretch(UIFactory.CreateRect("MarcadorObjetivo", canvasRect));
        rt.gameObject.AddComponent<Canvas>(); // Canvas propio: moverlo cada cuadro no reconstruye todo el HUD
        var marker = rt.gameObject.AddComponent<ObjectiveMarker>();
        marker.canvasRect = canvasRect;

        marker.content = UIFactory.Place(UIFactory.CreateRect("Contenido", rt), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(60f, 60f));
        marker.group = marker.content.gameObject.AddComponent<CanvasGroup>();
        marker.group.blocksRaycasts = false;

        // Rombo: contorno oscuro, verde del HUD y centro oscuro, para leerse sobre cualquier fondo.
        Diamond("Rombo_Sombra", marker.content, UIFactory.Panel, 34f);
        Diamond("Rombo", marker.content, UIFactory.Toxic, 28f);
        Diamond("Rombo_Centro", marker.content, UIFactory.Panel, 16f);

        // Flecha: gira alrededor del rombo; sus barras forman un "^" que apunta hacia afuera.
        marker.arrow = UIFactory.Place(UIFactory.CreateRect("Flecha", marker.content), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(60f, 60f));
        ArrowBar("Sombra_Izq", marker.arrow, UIFactory.Panel, -6f, 45f, 24f, 10f);
        ArrowBar("Sombra_Der", marker.arrow, UIFactory.Panel, 6f, -45f, 24f, 10f);
        ArrowBar("Izq", marker.arrow, UIFactory.Toxic, -6f, 45f, 20f, 6f);
        ArrowBar("Der", marker.arrow, UIFactory.Toxic, 6f, -45f, 20f, 6f);

        // Metros, con el mismo panel y acento que el resto del HUD.
        var box = UIFactory.CreateImage("Distancia", marker.content, UIFactory.Panel);
        marker.labelBox = UIFactory.Place(box.rectTransform, new Vector2(0.5f, 0.5f), LabelBelow, new Vector2(84f, 30f));
        var accent = UIFactory.CreateImage("Acento", box.transform, UIFactory.Toxic);
        UIFactory.Place(accent.rectTransform, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(4f, 30f));
        marker.distanceText = UIFactory.CreateText("Texto", box.transform, "", font, 26f, UIFactory.White, TextAlignmentOptions.Center);
        UIFactory.Stretch(marker.distanceText.rectTransform);
        marker.distanceText.textWrappingMode = TextWrappingModes.NoWrap;
        marker.distanceText.characterSpacing = 2f;

        marker.content.gameObject.SetActive(false);
        return marker;
    }

    static void Diamond(string name, RectTransform parent, Color color, float size)
    {
        var img = UIFactory.CreateImage(name, parent, color);
        UIFactory.Place(img.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size));
        img.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
    }

    static void ArrowBar(string name, RectTransform parent, Color color, float x, float angle, float length, float thickness)
    {
        var img = UIFactory.CreateImage(name, parent, color);
        UIFactory.Place(img.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(x, 30f), new Vector2(length, thickness));
        img.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
    }

    // En LateUpdate: la cámara ya se movió en este cuadro y el marcador no tiembla.
    void LateUpdate()
    {
        if (!cam) cam = Camera.main;
        var director = LevelDirector.Instance;
        if (!ShouldShow(director))
        {
            SetVisible(false);
            return;
        }

        Vector3 target = director.ObjectiveTargetPosition + Vector3.up * TargetHeight;
        float distance = Vector3.Distance(cam.transform.position, target);
        if (distance < HideDistance)
        {
            SetVisible(false);
            return;
        }
        SetVisible(true);

        int meters = Mathf.RoundToInt(distance);
        if (meters != shownMeters)
        {
            shownMeters = meters;
            distanceText.SetText("{0} m", meters);
        }
        Place(target);
    }

    bool ShouldShow(LevelDirector director)
    {
        if (!director || director.Completed || !director.HasObjectiveTarget) return false;
        if (Pause_Menu.IsPaused) return false;
        // La cinemática del jefe apaga la cámara principal.
        if (!cam || !cam.isActiveAndEnabled) return false;
        var player = PlayerHealth.Instance;
        return !player || !player.IsDead;
    }

    void Place(Vector3 target)
    {
        Vector2 size = canvasRect.rect.size;
        float maxX = size.x * 0.5f - SideMargin;
        float maxY = size.y * 0.5f - TopMargin;
        float minY = BottomMargin - size.y * 0.5f;

        // Primero, dónde cae en la pantalla (relativo al centro, en unidades del Canvas).
        Vector3 viewport = cam.WorldToViewportPoint(target);
        Vector2 position = new Vector2((viewport.x - 0.5f) * size.x, (viewport.y - 0.5f) * size.y);
        bool inside = viewport.z > 0f && Mathf.Abs(position.x) <= maxX && position.y <= maxY && position.y >= minY;

        if (inside)
        {
            arrow.gameObject.SetActive(false);
            labelBox.anchoredPosition = LabelBelow;
            // Atenuado solo si está visible cerca de la mira.
            group.alpha = Mathf.Lerp(FadedAlpha, 1f, position.magnitude / FadeRadius);
        }
        else
        {
            // Dirección en el plano de la cámara. Detrás, usa z para que justo atrás apunte hacia abajo.
            Vector3 local = cam.transform.InverseTransformPoint(target);
            Vector2 dir = local.z > 0f ? new Vector2(local.x, local.y) : new Vector2(local.x, local.z * 0.5f);
            if (dir.sqrMagnitude < 0.0001f) dir = Vector2.down;
            dir.Normalize();

            // Hasta dónde llega esa dirección dentro de la zona útil.
            float reachX = Mathf.Abs(dir.x) > 0.0001f ? maxX / Mathf.Abs(dir.x) : float.MaxValue;
            float reachY = dir.y > 0.0001f ? maxY / dir.y : dir.y < -0.0001f ? minY / dir.y : float.MaxValue;
            position = dir * Mathf.Min(reachX, reachY);

            arrow.gameObject.SetActive(true);
            arrow.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f);
            // Si la flecha apunta hacia abajo, los metros van arriba para no taparla.
            labelBox.anchoredPosition = dir.y < -0.5f ? LabelAbove : LabelBelow;
            group.alpha = 1f;
        }
        content.anchoredPosition = position;
    }

    void SetVisible(bool on)
    {
        if (content.gameObject.activeSelf != on) content.gameObject.SetActive(on);
    }
}

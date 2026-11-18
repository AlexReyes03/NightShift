using System.Collections;
using TMPro;
using UnityEngine;

// Texto de ayuda en pantalla (abajo al centro). Lo crea NightShiftFPSConverter dentro de FPS_HUD.
// Uso: HUD_Hint.Show("mensaje", segundos);
public class HUD_Hint : MonoBehaviour
{
    public TMP_Text text;
    public float fadeTime = 0.35f;

    [Header("Mensaje al empezar la escena (opcional)")]
    [TextArea] public string startMessage;
    public float startDelay = 1.5f;
    public float startSeconds = 5f;

    static HUD_Hint instance;
    Coroutine running;
    CanvasGroup group;

    void Awake()
    {
        instance = this;
        group = GetComponent<CanvasGroup>();
        // Más angosto para no tapar la vida ni la munición.
        ((RectTransform)transform).sizeDelta = new Vector2(1080f, 90f);
        SetAlpha(0f);
    }

    // Si hay CanvasGroup se desvanece todo el panel (fondo + texto); si no, solo el texto.
    void SetAlpha(float a)
    {
        if (group) group.alpha = a;
        else if (text) text.alpha = a;
    }

    IEnumerator Start()
    {
        if (string.IsNullOrEmpty(startMessage)) yield break;
        yield return new WaitForSeconds(startDelay);
        Show(startMessage, startSeconds);
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    public static void Show(string message, float seconds = 4f)
    {
        if (!instance || !instance.text) return;
        if (instance.running != null) instance.StopCoroutine(instance.running);
        instance.running = instance.StartCoroutine(instance.Run(message, seconds));
    }

    IEnumerator Run(string message, float seconds)
    {
        text.text = message;
        for (float t = 0; t < fadeTime; t += Time.unscaledDeltaTime) { SetAlpha(t / fadeTime); yield return null; }
        SetAlpha(1f);
        yield return new WaitForSecondsRealtime(seconds);
        for (float t = 0; t < fadeTime; t += Time.unscaledDeltaTime) { SetAlpha(1f - t / fadeTime); yield return null; }
        SetAlpha(0f);
        running = null;
    }
}

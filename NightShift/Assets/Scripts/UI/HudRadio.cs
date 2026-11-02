using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Caja de radio de la Dra. Sosa (GDD §8 y §22): texto que se escribe letra por letra con estática de radio.
// Los mensajes se encolan para que no se pisen.
public class HudRadio : MonoBehaviour
{
    public float charsPerSecond = 45f;
    public float minSeconds = 3f;
    public float secondsPerChar = 0.045f;

    TextMeshProUGUI header, body;
    RawImage staticNoise;
    CanvasGroup group;
    readonly Queue<(string who, string text)> queue = new Queue<(string, string)>();
    bool playing;
    float staticBoost;   // estática fuerte al abrir el canal

    public static HudRadio Create(Transform parent, TMP_FontAsset title, TMP_FontAsset bodyFont, Color accent)
    {
        // Arriba a la derecha, lejos de la mira y del arma.
        var panel = UIFactory.CreateImage("Radio", parent, UIFactory.Panel);
        var rt = UIFactory.Place(panel.rectTransform, new Vector2(1f, 1f), new Vector2(-40f, -40f), new Vector2(560f, 170f));
        var radio = rt.gameObject.AddComponent<HudRadio>();
        radio.group = rt.gameObject.AddComponent<CanvasGroup>();
        radio.group.alpha = 0f;
        radio.group.blocksRaycasts = false;

        var bar = UIFactory.CreateImage("Acento", rt, accent);
        UIFactory.Place(bar.rectTransform, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(5f, 170f));

        radio.staticNoise = UIFactory.CreateRect("Estatica", rt).gameObject.AddComponent<RawImage>();
        UIFactory.Stretch(radio.staticNoise.rectTransform);
        radio.staticNoise.texture = UIFactory.Noise();
        radio.staticNoise.raycastTarget = false;

        radio.header = UIFactory.CreateText("Quien", rt, "", title, 28f, accent, TextAlignmentOptions.TopLeft);
        UIFactory.Place(radio.header.rectTransform, new Vector2(0f, 1f), new Vector2(22f, -12f), new Vector2(520f, 34f));
        radio.header.characterSpacing = 4f;

        radio.body = UIFactory.CreateText("Mensaje", rt, "", bodyFont, 26f, UIFactory.White, TextAlignmentOptions.TopLeft);
        UIFactory.Place(radio.body.rectTransform, new Vector2(0f, 1f), new Vector2(22f, -50f), new Vector2(520f, 112f));
        radio.body.enableAutoSizing = true;
        radio.body.fontSizeMin = 18f;
        radio.body.fontSizeMax = 26f;
        return radio;
    }

    public void ClearQueue() => queue.Clear();

    public void Enqueue(string who, string text)
    {
        if (string.IsNullOrEmpty(text)) return;
        queue.Enqueue((who, text));
        if (!playing) StartCoroutine(Play());
    }

    IEnumerator Play()
    {
        playing = true;
        while (queue.Count > 0)
        {
            var (who, text) = queue.Dequeue();
            header.text = $"RADIO · {who?.ToUpperInvariant()}";
            body.text = text;
            body.maxVisibleCharacters = 0;
            staticBoost = 1f;

            for (float a = 0f; a < 1f; a += Time.deltaTime * 6f) { group.alpha = a; yield return null; }
            group.alpha = 1f;

            // Escritura letra por letra.
            body.ForceMeshUpdate();
            int total = body.textInfo.characterCount;
            for (float shown = 0f; shown < total; shown += Time.deltaTime * charsPerSecond)
            {
                body.maxVisibleCharacters = (int)shown;
                yield return null;
            }
            body.maxVisibleCharacters = 99999;

            yield return new WaitForSeconds(Mathf.Max(minSeconds, text.Length * secondsPerChar));

            staticBoost = 0.6f;
            for (float a = 1f; a > 0f; a -= Time.deltaTime * 4f) { group.alpha = a; yield return null; }
            group.alpha = 0f;
            yield return new WaitForSeconds(0.3f);
        }
        playing = false;
    }

    void Update()
    {
        if (!staticNoise || group.alpha <= 0f) return;
        // Estática: el ruido salta a otra posición cada cuadro y su intensidad parpadea.
        staticNoise.uvRect = new Rect(Random.value, Random.value, 2.5f, 1f);
        staticBoost = Mathf.MoveTowards(staticBoost, 0f, Time.deltaTime * 2.5f);
        float flicker = Random.Range(0.05f, 0.11f) + staticBoost * 0.35f;
        staticNoise.color = new Color(1f, 1f, 1f, flicker);
        // De vez en cuando el texto "se corta" como una señal débil.
        body.alpha = Random.value < 0.03f ? 0.55f : 1f;
    }
}

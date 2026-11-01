using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Pantallas de fin (GDD §16): derrota, victoria del nivel y victoria del juego.
// Solo dibuja; qué hace cada botón lo decide EndGameController. Se construye por código y funciona
// con el juego en pausa (usa tiempo sin escala).
public class EndScreen : MonoBehaviour
{
    [Header("Fuentes (las asigna FlowSetup)")]
    public TMP_FontAsset titleFont;
    public TMP_FontAsset bodyFont;

    [Header("Colores (GDD §21)")]
    public Color accent = new Color(0.753f, 0.224f, 0.169f);   // #C0392B
    public Color toxic = new Color(0.180f, 0.800f, 0.443f);    // #2ECC71
    public Color white = new Color(0.925f, 0.937f, 0.945f);
    public Color grey = new Color(0.604f, 0.639f, 0.671f);

    CanvasGroup group;
    Image tint;
    TextMeshProUGUI title, subtitle;
    Image titleBar;
    RectTransform statsColumn, buttonsColumn;
    bool built, opening;

    void Awake()
    {
        EnsureBuilt();
        if (!opening) Hide();   // empieza oculta (salvo que se active justo para mostrarse)
    }

    // ------------------------------------------------------------------ Pantallas

    public void ShowDefeat(GameStats stats, bool canRetry, UnityAction retry, UnityAction restart, UnityAction menu)
    {
        Open("HAS MUERTO", "Marco Reyes no sobrevivió al turno de noche.", accent, new Color(0.25f, 0f, 0f, 0.85f));
        AddLevelStats(stats);
        if (canRetry) AddButton("REINTENTAR DESDE CHECKPOINT", retry);
        AddButton("REINICIAR NIVEL", restart);
        AddButton("MENÚ PRINCIPAL", menu);
    }

    public void ShowLevelVictory(string levelName, GameStats stats, UnityAction next, UnityAction menu)
    {
        Open("NIVEL COMPLETADO", levelName, toxic, new Color(0.02f, 0.05f, 0.04f, 0.88f));
        AddLevelStats(stats);
        AddButton("CONTINUAR", next);
        AddButton("MENÚ PRINCIPAL", menu);
    }

    public void ShowGameVictory(SaveData totals, UnityAction menu)
    {
        Open("HAS SOBREVIVIDO",
             "El Laboratorio Helix arde. El Paciente Cero ha caído y Valle Gris tiene una oportunidad.",
             toxic, new Color(0.02f, 0.05f, 0.04f, 0.92f));
        if (totals != null)
        {
            AddStat("TIEMPO TOTAL", GameStats.FormatTime(totals.totalTime));
            AddStat("BAJAS", totals.totalKills.ToString());
            float acc = totals.totalShots > 0 ? Mathf.Clamp01((float)totals.totalHits / totals.totalShots) : 0f;
            AddStat("PRECISIÓN", $"{Mathf.RoundToInt(acc * 100f)} %");
            AddStat("DISPAROS A LA CABEZA", totals.totalHeadshots.ToString());
            AddStat("DIFICULTAD", Difficulty.DisplayName((DifficultyMode)totals.difficulty));
        }
        AddButton("MENÚ PRINCIPAL", menu);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    // ------------------------------------------------------------------ Contenido

    void Open(string titleText, string sub, Color titleColor, Color background)
    {
        opening = true;
        EnsureBuilt();
        gameObject.SetActive(true);
        opening = false;
        Clear(statsColumn);
        Clear(buttonsColumn);
        title.text = titleText;
        title.color = titleColor == toxic ? white : titleColor;
        titleBar.color = titleColor;
        subtitle.text = sub;
        tint.color = background;
        StartCoroutine(FadeIn());
    }

    void AddLevelStats(GameStats stats)
    {
        if (!stats) return;
        AddStat("TIEMPO", GameStats.FormatTime(stats.Elapsed));
        AddStat("BAJAS", stats.Kills.ToString());
        AddStat("PRECISIÓN", $"{Mathf.RoundToInt(stats.Accuracy * 100f)} %");
        AddStat("DISPAROS A LA CABEZA", stats.Headshots.ToString());
    }

    // Renglón "ETIQUETA ............ valor".
    void AddStat(string label, string value)
    {
        var row = UIFactory.CreateRect("Stat_" + label, statsColumn);
        row.sizeDelta = new Vector2(620f, 44f);
        var l = UIFactory.CreateText("Etiqueta", row, label, titleFont, 32f, grey, TextAlignmentOptions.Left);
        UIFactory.Stretch(l.rectTransform);
        l.characterSpacing = 4f;
        var v = UIFactory.CreateText("Valor", row, value, titleFont, 38f, white, TextAlignmentOptions.Right);
        UIFactory.Stretch(v.rectTransform);
    }

    void AddButton(string label, UnityAction action)
    {
        UIFactory.CreateButton("Btn_" + label, buttonsColumn, label, titleFont, new Vector2(560f, 68f), action);
    }

    static void Clear(Transform t)
    {
        for (int i = t.childCount - 1; i >= 0; i--)
        {
            var child = t.GetChild(i).gameObject;
            child.SetActive(false);   // Destroy ocurre al final del cuadro; inactivo ya no cuenta en el layout
            Destroy(child);
        }
    }

    IEnumerator FadeIn()
    {
        for (float a = 0f; a < 1f; a += Time.unscaledDeltaTime * 2.5f) { group.alpha = a; yield return null; }
        group.alpha = 1f;
    }

    // ------------------------------------------------------------------ Construcción

    void EnsureBuilt()
    {
        if (built) return;
        built = true;
        var root = UIFactory.Stretch((RectTransform)transform);
        group = gameObject.AddComponent<CanvasGroup>();

        tint = UIFactory.CreateImage("Fondo", root, Color.black);
        tint.raycastTarget = true;   // bloquea clics al juego mientras está abierta
        UIFactory.Stretch(tint.rectTransform);

        title = UIFactory.CreateText("Titulo", root, "", titleFont, 150f, white, TextAlignmentOptions.Center);
        UIFactory.Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 360f), new Vector2(1400f, 170f));
        title.characterSpacing = 10f;
        titleBar = UIFactory.CreateImage("Barra", root, accent);
        UIFactory.Place(titleBar.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 270f), new Vector2(160f, 8f));
        subtitle = UIFactory.CreateText("Subtitulo", root, "", bodyFont, 34f, grey, TextAlignmentOptions.Center);
        UIFactory.Place(subtitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 215f), new Vector2(1200f, 80f));

        statsColumn = UIFactory.CreateColumn("Estadisticas", root, 6f);
        UIFactory.Place(statsColumn, new Vector2(0.5f, 0.5f), new Vector2(0f, 60f), new Vector2(620f, 250f));

        buttonsColumn = UIFactory.CreateColumn("Botones", root, 14f);
        UIFactory.Place(buttonsColumn, new Vector2(0.5f, 0.5f), new Vector2(0f, -250f), new Vector2(560f, 260f));
    }
}

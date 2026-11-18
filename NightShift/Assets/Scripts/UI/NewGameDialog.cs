using System;
using TMPro;
using UnityEngine;

// Diálogo de "Nueva partida" del menú principal (GDD §19 y §24):
//  - elige la dificultad (Fácil / Normal / Difícil);
//  - si ya hay progreso guardado, avisa que se va a borrar (una sola ranura).
// Se construye por código encima del menú; Cancelar (o Esc) lo cierra sin hacer nada.
public class NewGameDialog : MonoBehaviour
{
    const string ModesHelp = "Elige la dificultad. Fácil: más munición y enemigos más débiles. Difícil: menos munición y enemigos más letales.";

    Action<DifficultyMode> onConfirm;

    public static NewGameDialog Show(Transform canvas, TMP_FontAsset titleFont, TMP_FontAsset bodyFont,
        bool hasProgress, Action<DifficultyMode> onConfirm)
    {
        var root = UIFactory.Stretch(UIFactory.CreateRect("Dialogo_NuevaPartida", canvas));
        root.SetAsLastSibling();   // encima del resto del menú
        var dialog = root.gameObject.AddComponent<NewGameDialog>();
        dialog.onConfirm = onConfirm;
        GamepadMenus.ModalRoot = root;   // con control, la selección se queda en el diálogo

        var bg = UIFactory.CreateImage("Fondo", root, new Color(0f, 0f, 0f, 0.85f));
        bg.raycastTarget = true;   // bloquea los botones del menú de atrás
        UIFactory.Stretch(bg.rectTransform);

        var panel = UIFactory.CreateImage("Panel", root, UIFactory.Panel);
        UIFactory.Place(panel.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 640f));
        var p = panel.transform;

        var title = UIFactory.CreateText("Titulo", p, "NUEVA PARTIDA", titleFont, 84f, UIFactory.White, TextAlignmentOptions.Center);
        UIFactory.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(700f, 90f));
        title.characterSpacing = 8f;
        var bar = UIFactory.CreateImage("Barra", p, UIFactory.Red);
        UIFactory.Place(bar.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -126f), new Vector2(120f, 6f));

        string info = hasProgress
            ? $"<color=#{ColorUtility.ToHtmlStringRGB(UIFactory.Red)}>Se borrará el progreso guardado.</color>\n{ModesHelp}"
            : ModesHelp;
        var text = UIFactory.CreateText("Info", p, info, bodyFont, 28f, UIFactory.Grey, TextAlignmentOptions.Center);
        UIFactory.Place(text.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -146f), new Vector2(680f, 110f));

        var column = UIFactory.CreateColumn("Botones", p, 12f);
        UIFactory.Place(column, new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(560f, 310f));
        foreach (DifficultyMode mode in new[] { DifficultyMode.Facil, DifficultyMode.Normal, DifficultyMode.Dificil })
            AddMode(dialog, column, titleFont, mode, Difficulty.DisplayName(mode));
        UIFactory.CreateButton("Btn_Cancelar", column, "CANCELAR", titleFont, new Vector2(560f, 64f), dialog.Close);
        return dialog;
    }

    static void AddMode(NewGameDialog dialog, Transform column, TMP_FontAsset font, DifficultyMode mode, string label)
    {
        UIFactory.CreateButton("Btn_" + mode, column, label, font, new Vector2(560f, 64f), () => dialog.Confirm(mode));
    }

    void Confirm(DifficultyMode mode)
    {
        var callback = onConfirm;
        Close();
        callback?.Invoke(mode);
    }

    public void Close() => Destroy(gameObject);
}

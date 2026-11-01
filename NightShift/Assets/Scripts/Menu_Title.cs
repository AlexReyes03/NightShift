using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Menú principal (Nivel_Title): Nueva partida, Continuar (si hay guardado), Opciones, Créditos y Salir.
public class Menu_Title : MonoBehaviour
{
    public string firstScene = "Nivel_Start";

    [Header("Continuar (GDD §16 y §24)")]
    [Tooltip("Botón CONTINUAR: solo se muestra si hay progreso guardado.")]
    public GameObject continueButton;

    NewGameDialog newGameDialog;

    [Header("Paneles")]
    public GameObject mainPanel;
    public GameObject optionsPanel;
    public GameObject creditsPanel;

    void Start()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        FPS_PlayerController.LockCursor(false);
        ShowMain();
        if (continueButton) continueButton.SetActive(SaveSystem.HasProgress);
    }

    void Update()
    {
        // Esc regresa al menú desde Opciones o Créditos.
        var kb = Keyboard.current;
        if (kb != null && kb.escapeKey.wasPressedThisFrame)
        {
            if (newGameDialog) newGameDialog.Close();
            else ShowMain();
        }
    }

    // Botón NUEVA PARTIDA: pide la dificultad y, si hay progreso, avisa que se borrará.
    public void NewGame()
    {
        if (newGameDialog) return;
        var canvas = mainPanel ? mainPanel.GetComponentInParent<Canvas>() : FindFirstObjectByType<Canvas>();
        if (!canvas) { Play(); return; }

        // Mismas fuentes que el menú: la de los botones (Bebas) para títulos y otra distinta (Barlow) para texto.
        var button = canvas.GetComponentInChildren<UnityEngine.UI.Button>(true);
        var buttonText = button ? button.GetComponentInChildren<TMP_Text>(true) : null;
        TMP_FontAsset title = buttonText ? buttonText.font : null;
        TMP_FontAsset body = title;
        foreach (var t in canvas.GetComponentsInChildren<TMP_Text>(true))
            if (t.font && t.font != title) { body = t.font; break; }

        newGameDialog = NewGameDialog.Show(canvas.transform, title, body, SaveSystem.HasProgress, StartNewGame);
    }

    // Empieza una partida nueva con la dificultad actual (lo usa también la prueba automática).
    public void Play() => StartNewGame(Difficulty.Current);

    void StartNewGame(DifficultyMode mode)
    {
        SaveSystem.NewGame(mode);
        SceneManager.LoadScene(firstScene);
    }

    // Botón CONTINUAR: carga el nivel más alto alcanzado con la dificultad guardada.
    public void Continue()
    {
        if (!SaveSystem.HasProgress) { NewGame(); return; }
        SaveSystem.ApplySavedDifficulty();
        CheckpointSystem.Clear();
        SceneManager.LoadScene(SaveSystem.ContinueScene);
    }

    public void ShowMain() => Show(mainPanel);
    public void ShowOptions() => Show(optionsPanel);
    public void ShowCredits() => Show(creditsPanel);

    void Show(GameObject panel)
    {
        if (mainPanel) mainPanel.SetActive(panel == mainPanel);
        if (optionsPanel) optionsPanel.SetActive(panel == optionsPanel);
        if (creditsPanel) creditsPanel.SetActive(panel == creditsPanel);
    }

    public void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}

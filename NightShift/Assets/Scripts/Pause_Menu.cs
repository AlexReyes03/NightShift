using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Esc o Start pausa / reanuda; B también regresa dentro del menú (GDD §16: Continuar, Reiniciar nivel, Opciones, Volver al menú).
public class Pause_Menu : MonoBehaviour
{
    public GameObject panel;          // fondo de la pausa
    public GameObject buttonsGroup;   // botones principales de la pausa
    public GameObject optionsPanel;   // panel de opciones dentro de la pausa
    public string titleScene = "Nivel_Title";

    // Solo el menú de pausa: las pantallas de fin también congelan el juego, pero sin esto activo.
    public static bool IsPaused { get; private set; }

    bool paused;
    bool inputBeforePause = true;

    void Start()
    {
        if (panel && !paused) panel.SetActive(false);
    }

    void Update()
    {
        if (GameInput.PauseToggle || (paused && GameInput.PadBack))
        {
            // Si están abiertas las opciones, Esc regresa a los botones de pausa.
            if (paused && optionsPanel && optionsPanel.activeSelf) ShowButtons();
            else SetPaused(!paused);
        }

        // Si el jugador hizo clic fuera de la ventana y perdió el cursor, recuperarlo.
        var mouse = Mouse.current;
        if (!paused && mouse != null && mouse.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked)
            FPS_PlayerController.LockCursor(true);
    }

    // Al perder el foco (Alt-Tab) se pausa solo. Este componente está apagado en las pantallas de fin
    // y en la cinemática del jefe, pero Unity puede avisar igual: por eso se revisa isActiveAndEnabled.
    void OnApplicationFocus(bool hasFocus)
    {
        if (hasFocus || paused || !isActiveAndEnabled || IsAutomatedRun()) return;
        SetPaused(true);
    }

    // Las pruebas automáticas corren sin foco y no deben quedarse congeladas.
    static bool IsAutomatedRun()
    {
        if (Application.isBatchMode) return true;
        foreach (string arg in System.Environment.GetCommandLineArgs())
            if (arg.StartsWith("-nightshift", System.StringComparison.Ordinal)) return true;
        return false;
    }

    public void SetPaused(bool value)
    {
        if (value && !paused) inputBeforePause = FPS_PlayerController.InputEnabled;
        if (!value && paused) GameInput.IgnoreButtonsThisFrame();
        paused = value;
        IsPaused = value;
        Time.timeScale = paused ? 0f : 1f;
        AudioListener.pause = paused;
        // Al reanudar el input vuelve a como estaba antes de la pausa.
        FPS_PlayerController.InputEnabled = !paused && inputBeforePause;
        FPS_PlayerController.LockCursor(!paused);
        if (panel) panel.SetActive(paused);
        if (paused) ShowButtons();
    }

    public void Resume() => SetPaused(false);

    public void Restart()
    {
        SetPaused(false);
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void ShowOptions()
    {
        if (buttonsGroup) buttonsGroup.SetActive(false);
        if (optionsPanel) optionsPanel.SetActive(true);
        SetTitleVisible(false); // el título quedaría asomado detrás del panel
    }

    public void ShowButtons()
    {
        if (optionsPanel) optionsPanel.SetActive(false);
        if (buttonsGroup) buttonsGroup.SetActive(true);
        SetTitleVisible(true);
    }

    void SetTitleVisible(bool on)
    {
        var title = panel ? panel.transform.Find("Titulo") : null;
        if (title) title.gameObject.SetActive(on);
    }

    public void GoToTitle()
    {
        SetPaused(false);
        FPS_PlayerController.LockCursor(false);
        SceneManager.LoadScene(titleScene);
    }

    public void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void OnDestroy()
    {
        // Nunca dejar el juego congelado al cambiar de escena.
        Time.timeScale = 1f;
        AudioListener.pause = false;
        IsPaused = false;
    }
}

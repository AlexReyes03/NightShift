using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Esc pausa / reanuda. El panel tiene botones Reanudar, Menú principal y Salir.
public class Pause_Menu : MonoBehaviour
{
    public GameObject panel;
    public string titleScene = "Nivel_Title";

    bool paused;

    void Start()
    {
        if (panel) panel.SetActive(false);
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb != null && kb.escapeKey.wasPressedThisFrame)
            SetPaused(!paused);

        // Si el jugador hizo clic fuera de la ventana y perdió el cursor, recuperarlo.
        var mouse = Mouse.current;
        if (!paused && mouse != null && mouse.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked)
            FPS_PlayerController.LockCursor(true);
    }

    public void SetPaused(bool value)
    {
        paused = value;
        Time.timeScale = paused ? 0f : 1f;
        AudioListener.pause = paused;
        FPS_PlayerController.InputEnabled = !paused;
        FPS_PlayerController.LockCursor(!paused);
        if (panel) panel.SetActive(paused);
    }

    public void Resume() => SetPaused(false);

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
    }
}

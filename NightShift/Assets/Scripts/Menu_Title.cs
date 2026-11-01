using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Menú principal (Nivel_Title): Nueva partida, Opciones, Créditos y Salir.
public class Menu_Title : MonoBehaviour
{
    public string firstScene = "Nivel_Start";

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
    }

    void Update()
    {
        // Esc regresa al menú desde Opciones o Créditos.
        var kb = Keyboard.current;
        if (kb != null && kb.escapeKey.wasPressedThisFrame) ShowMain();
    }

    public void Play() => SceneManager.LoadScene(firstScene);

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

using UnityEngine;
using UnityEngine.SceneManagement;

// Pantalla de inicio (Nivel_Title): logo de NightShift Studio con botones Jugar y Salir.
public class Menu_Title : MonoBehaviour
{
    public string firstScene = "Nivel_Start";

    void Start()
    {
        Time.timeScale = 1f;
        FPS_PlayerController.LockCursor(false);
    }

    public void Play() => SceneManager.LoadScene(firstScene);

    public void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}

using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Victoria y derrota (GDD §6 y §16). Decide QUÉ pasa; EndScreen solo dibuja la pantalla.
//  - Derrota (PlayerDied): pequeña pausa para ver la muerte, luego "HAS MUERTO" con
//    Reintentar desde checkpoint / Reiniciar nivel / Menú principal.
//  - Victoria del nivel (LevelDirector.LevelCompleted): estadísticas + Continuar / Menú principal.
//  - Victoria del juego (último nivel): pantalla final con las estadísticas de toda la partida.
// Mientras se muestra una pantalla: juego en pausa (timeScale 0), cursor libre y sin input de juego.
public class EndGameController : MonoBehaviour
{
    public EndScreen screen;
    public LevelDirector director;
    [Tooltip("Segundos (reales) entre la muerte y la pantalla de derrota.")]
    public float defeatDelay = 1.5f;

    bool showing;

    void Awake()
    {
        if (!director) director = FindFirstObjectByType<LevelDirector>();
        if (!screen) screen = FindFirstObjectByType<EndScreen>(FindObjectsInactive.Include);
    }

    void OnEnable()
    {
        GameEvents.PlayerDied += OnPlayerDied;
        if (director) director.LevelCompleted += OnLevelCompleted;
    }

    void OnDisable()
    {
        GameEvents.PlayerDied -= OnPlayerDied;
        if (director) director.LevelCompleted -= OnLevelCompleted;
    }

    // ------------------------------------------------------------------ Derrota

    void OnPlayerDied()
    {
        if (showing) return;
        StartCoroutine(DefeatRoutine());
    }

    IEnumerator DefeatRoutine()
    {
        showing = true;
        FPS_PlayerController.InputEnabled = false;
        AllowPause(false);   // que Esc no reanude el juego durante la animación de muerte
        GameEvents.RaiseGameEnded(false);
        yield return new WaitForSecondsRealtime(defeatDelay);

        Freeze(true);
        if (screen) screen.ShowDefeat(GameStats.Instance, CheckpointSystem.HasCheckpoint, RetryFromCheckpoint, RestartLevel, GoToMenu);
    }

    // ------------------------------------------------------------------ Victoria

    void OnLevelCompleted()
    {
        if (showing) return;
        showing = true;
        GameEvents.RaiseGameEnded(true);
        Freeze(true);
        if (!screen) return;

        if (director && director.IsFinalLevel)
            screen.ShowGameVictory(SaveSystem.Data, GoToMenu);
        else
            screen.ShowLevelVictory(director ? $"{director.levelTitle} · {director.levelSubtitle}" : "",
                                    GameStats.Instance, ContinueToNextLevel, GoToMenu);
    }

    // ------------------------------------------------------------------ Botones

    public void RetryFromCheckpoint()
    {
        if (screen) screen.Hide();
        Freeze(false);
        showing = false;
        if (director) director.RetryFromCheckpoint();
        GameEvents.RaisePlayerRespawned();
    }

    public void RestartLevel()
    {
        CheckpointSystem.Clear();
        Load(SceneManager.GetActiveScene().name);
    }

    public void ContinueToNextLevel()
    {
        string next = SaveSystem.NextLevel(SceneManager.GetActiveScene().name);
        Load(string.IsNullOrEmpty(next) ? SaveSystem.TitleScene : next);
    }

    public void GoToMenu()
    {
        FPS_PlayerController.LockCursor(false);
        Load(SaveSystem.TitleScene);
    }

    void Load(string scene)
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        SceneManager.LoadScene(scene);
    }

    // Congela o reanuda el juego. La pausa (Esc) se apaga mientras hay una pantalla de fin.
    void Freeze(bool frozen)
    {
        Time.timeScale = frozen ? 0f : 1f;
        AudioListener.pause = frozen; // silencia el mundo; la música y los botones ignoran esta pausa
        FPS_PlayerController.InputEnabled = !frozen;
        FPS_PlayerController.LockCursor(!frozen);
        AllowPause(!frozen);
    }

    static void AllowPause(bool allowed)
    {
        var pause = FindFirstObjectByType<Pause_Menu>();
        if (pause) pause.enabled = allowed;
    }
}

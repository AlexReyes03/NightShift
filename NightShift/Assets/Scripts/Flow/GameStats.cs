using UnityEngine;

// Estadísticas del nivel (GDD §6 y §23: tiempo, bajas, precisión). Las muestran el HUD y las pantallas de fin.
// Solo escucha eventos: no depende de las armas ni de los zombies.
public class GameStats : MonoBehaviour
{
    public static GameStats Instance { get; private set; }

    public float Elapsed { get; private set; }   // segundos jugados (la pausa no cuenta: timeScale = 0)
    public int Kills { get; private set; }
    public int Shots { get; private set; }
    public int Hits { get; private set; }
    public int Headshots { get; private set; }    // disparos que dieron en la cabeza
    public int Deaths { get; private set; }

    bool running = true;

    // Aciertos / disparos, de 0 a 1. Se limita a 1 por si un arma de perdigones reporta varios aciertos.
    public float Accuracy => Shots > 0 ? Mathf.Clamp01((float)Hits / Shots) : 0f;

    void Awake() { Instance = this; }

    void OnDestroy() { if (Instance == this) Instance = null; }

    void OnEnable()
    {
        GameEvents.ShotFired += OnShotFired;
        GameEvents.ShotHit += OnShotHit;
        GameEvents.ZombieKilled += OnZombieKilled;
        GameEvents.PlayerDied += OnPlayerDied;
    }

    void OnDisable()
    {
        GameEvents.ShotFired -= OnShotFired;
        GameEvents.ShotHit -= OnShotHit;
        GameEvents.ZombieKilled -= OnZombieKilled;
        GameEvents.PlayerDied -= OnPlayerDied;
    }

    void Update()
    {
        if (running) Elapsed += Time.deltaTime;
    }

    // El LevelDirector detiene el reloj al ganar.
    public void StopClock() => running = false;
    public void ResumeClock() => running = true;

    void OnShotFired(WeaponType w) => Shots++;
    void OnPlayerDied() => Deaths++;
    void OnZombieKilled(ZombieType t, bool headshot) => Kills++;

    void OnShotHit(bool headshot)
    {
        Hits++;
        if (headshot) Headshots++;
    }

    // "m:ss" para el tiempo.
    public static string FormatTime(float seconds)
    {
        int s = Mathf.Max(0, Mathf.FloorToInt(seconds));
        return $"{s / 60}:{s % 60:00}";
    }
}

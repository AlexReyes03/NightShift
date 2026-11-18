using UnityEngine;

// Modos de dificultad del GDD §19. Se eligen al iniciar una partida nueva y se guardan en PlayerPrefs.
//
// | Modo    | Vida de enemigos | Daño de enemigos | Munición en el nivel |
// | Fácil   | ×0.75            | ×0.75            | ×1.5                 |
// | Normal  | ×1.0             | ×1.0             | ×1.0                 |
// | Difícil | ×1.25            | ×1.5             | ×0.75                |
//
// Este script solo guarda el modo y da los multiplicadores. Quien los aplica:
//  - Zombie_Controller.Configure  → EnemyHealthMultiplier y EnemyDamageMultiplier.
//  - Recogibles de munición       → AmmoMultiplier.
public enum DifficultyMode { Facil = 0, Normal = 1, Dificil = 2 }

public static class Difficulty
{
    const string PrefKey = "ns_difficulty";

    // Modo actual (Normal si nunca se eligió).
    public static DifficultyMode Current
    {
        get => (DifficultyMode)Mathf.Clamp(PlayerPrefs.GetInt(PrefKey, (int)DifficultyMode.Normal), 0, 2);
        set { PlayerPrefs.SetInt(PrefKey, (int)value); PlayerPrefs.Save(); }
    }

    public static float EnemyHealthMultiplier => Current switch
    {
        DifficultyMode.Facil => 0.75f,
        DifficultyMode.Dificil => 1.25f,
        _ => 1f,
    };

    public static float EnemyDamageMultiplier => Current switch
    {
        DifficultyMode.Facil => 0.75f,
        DifficultyMode.Dificil => 1.5f,
        _ => 1f,
    };

    public static float AmmoMultiplier => Current switch
    {
        DifficultyMode.Facil => 1.5f,
        DifficultyMode.Dificil => 0.75f,
        _ => 1f,
    };

    // Texto para la UI.
    public static string DisplayName(DifficultyMode mode) => mode switch
    {
        DifficultyMode.Facil => "FÁCIL",
        DifficultyMode.Dificil => "DIFÍCIL",
        _ => "NORMAL",
    };
}

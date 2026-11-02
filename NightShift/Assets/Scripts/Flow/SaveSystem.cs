using System;
using System.IO;
using UnityEngine;

// Guardado del progreso (GDD §24): una sola ranura en JSON dentro de Application.persistentDataPath.
// Las opciones (volumen, sensibilidad...) van aparte en PlayerPrefs (GameSettings).
//
// ¿Qué se guarda?  nivel más alto alcanzado, dificultad, armas/munición con las que se terminó el último
//                  nivel (para empezar el siguiente con ellas) y estadísticas acumuladas de la partida.
// ¿Cuándo?         al entrar a un nivel (se desbloquea) y al completarlo (autoguardado).
[Serializable]
public class SaveData
{
    public bool finished;                    // ya se ganó la campaña: no hay nada que continuar
    public int highestLevel = -1;            // índice en SaveSystem.LevelScenes (-1 = sin progreso)
    public int difficulty = (int)DifficultyMode.Normal;

    // Armas con las que se empieza el nivel highestLevel (las que tenía al terminar el anterior).
    public bool hasWeapons;
    public WeaponManager.State weapons;

    // Estadísticas acumuladas de los niveles completados (pantalla de victoria final).
    public float totalTime;
    public int totalKills;
    public int totalShots;
    public int totalHits;
    public int totalHeadshots;
}

public static class SaveSystem
{
    // Orden de los niveles jugables. Nivel_Start (tutorial) no cuenta como nivel guardable.
    public static readonly string[] LevelScenes = { "Nivel_Game", "Nivel_2", "Nivel_3" };

    public const string TitleScene = "Nivel_Title";

    static SaveData cache;

    static string FilePath => Path.Combine(Application.persistentDataPath, "nightshift_save.json");

    // Datos actuales (se leen del disco la primera vez).
    public static SaveData Data
    {
        get
        {
            if (cache == null) cache = Load();
            return cache;
        }
    }

    // Hay partida para "Continuar" (y "Nueva partida" debe pedir confirmación).
    public static bool HasProgress => Data.highestLevel >= 0 && !Data.finished;

    // Escena que carga "Continuar".
    public static string ContinueScene =>
        HasProgress ? LevelScenes[Mathf.Clamp(Data.highestLevel, 0, LevelScenes.Length - 1)] : LevelScenes[0];

    public static int LevelIndex(string sceneName) => Array.IndexOf(LevelScenes, sceneName);

    // Escena del siguiente nivel, o null si es el último (victoria del juego).
    public static string NextLevel(string sceneName)
    {
        int i = LevelIndex(sceneName);
        return (i >= 0 && i + 1 < LevelScenes.Length) ? LevelScenes[i + 1] : null;
    }

    // Al entrar a un nivel: queda desbloqueado para "Continuar".
    public static void MarkLevelReached(string sceneName)
    {
        int i = LevelIndex(sceneName);
        if (i < 0 || i <= Data.highestLevel) return;
        Data.highestLevel = i;
        Data.difficulty = (int)Difficulty.Current;
        Save();
    }

    // Al completar un nivel: desbloquea el siguiente, guarda las armas y suma las estadísticas.
    public static void CompleteLevel(string sceneName, GameStats stats)
    {
        int i = LevelIndex(sceneName);
        if (i < 0) return;

        Data.highestLevel = Mathf.Max(Data.highestLevel, Mathf.Min(i + 1, LevelScenes.Length - 1));
        if (i == LevelScenes.Length - 1) Data.finished = true;
        Data.difficulty = (int)Difficulty.Current;

        if (WeaponManager.Instance)
        {
            Data.weapons = WeaponManager.Instance.GetState();
            Data.hasWeapons = Data.weapons.unlocked != null && Data.weapons.unlocked.Length > 0;
        }

        if (stats)
        {
            Data.totalTime += stats.Elapsed;
            Data.totalKills += stats.Kills;
            Data.totalShots += stats.Shots;
            Data.totalHits += stats.Hits;
            Data.totalHeadshots += stats.Headshots;
        }
        Save();
    }

    // Nueva partida: borra el progreso (las opciones de PlayerPrefs se conservan).
    public static void NewGame(DifficultyMode mode)
    {
        Difficulty.Current = mode;
        cache = new SaveData { difficulty = (int)mode };
        CheckpointSystem.Clear();
        Save();
    }

    // "Continuar": recupera la dificultad con la que se jugaba.
    public static void ApplySavedDifficulty() => Difficulty.Current = (DifficultyMode)Mathf.Clamp(Data.difficulty, 0, 2);

    public static void Save()
    {
        try
        {
            File.WriteAllText(FilePath, JsonUtility.ToJson(Data, true));
        }
        catch (Exception e)
        {
            // Sin permisos de escritura el juego sigue funcionando, solo no se guarda.
            Debug.LogWarning("[SaveSystem] No se pudo guardar: " + e.Message);
        }
    }

    static SaveData Load()
    {
        try
        {
            if (File.Exists(FilePath))
                return JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath)) ?? new SaveData();
        }
        catch (Exception e)
        {
            // Archivo dañado: se empieza de cero en lugar de romper el menú.
            Debug.LogWarning("[SaveSystem] Guardado ilegible, se ignora: " + e.Message);
        }
        return new SaveData();
    }
}

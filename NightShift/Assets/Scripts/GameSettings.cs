using UnityEngine;

// Opciones del jugador guardadas en PlayerPrefs (GDD §24: "PlayerPrefs para opciones").
// Se aplican solas al arrancar el juego y cada vez que cambian.
public static class GameSettings
{
    const string KeySensitivity = "opt_sensitivity";
    const string KeyInvertY = "opt_invert_y";
    const string KeyVolume = "opt_volume";
    const string KeyFullscreen = "opt_fullscreen";
    const string KeyQuality = "opt_quality";
    const string KeyHeadBob = "opt_head_bob";
    const string KeyMusic = "opt_music";
    const string KeySfx = "opt_sfx";

    public static readonly string[] QualityNames = { "BAJA", "MEDIA", "ALTA" };

    // Multiplicador de la sensibilidad base del FPS_PlayerController (0.2 – 3).
    public static float Sensitivity
    {
        get => PlayerPrefs.GetFloat(KeySensitivity, 1f);
        set { PlayerPrefs.SetFloat(KeySensitivity, Mathf.Clamp(value, 0.2f, 3f)); PlayerPrefs.Save(); }
    }

    public static bool InvertY
    {
        get => PlayerPrefs.GetInt(KeyInvertY, 0) == 1;
        set { PlayerPrefs.SetInt(KeyInvertY, value ? 1 : 0); PlayerPrefs.Save(); }
    }

    // Balanceo de la cámara al caminar (GDD §15: desactivable por accesibilidad).
    public static bool HeadBob
    {
        get => PlayerPrefs.GetInt(KeyHeadBob, 1) == 1;
        set { PlayerPrefs.SetInt(KeyHeadBob, value ? 1 : 0); PlayerPrefs.Save(); }
    }

    // Volumen general (0 – 1).
    public static float Volume
    {
        get => PlayerPrefs.GetFloat(KeyVolume, 0.8f);
        set { PlayerPrefs.SetFloat(KeyVolume, Mathf.Clamp01(value)); PlayerPrefs.Save(); ApplyAudio(); }
    }

    // Volumen de la música y de los efectos (GDD §16: general / música / efectos), 0 – 1.
    public static float MusicVolume
    {
        get => PlayerPrefs.GetFloat(KeyMusic, 1f);
        set { PlayerPrefs.SetFloat(KeyMusic, Mathf.Clamp01(value)); PlayerPrefs.Save(); }
    }

    public static float SfxVolume
    {
        get => PlayerPrefs.GetFloat(KeySfx, 1f);
        set { PlayerPrefs.SetFloat(KeySfx, Mathf.Clamp01(value)); PlayerPrefs.Save(); }
    }

    public static bool Fullscreen
    {
        get => PlayerPrefs.GetInt(KeyFullscreen, Screen.fullScreen ? 1 : 0) == 1;
        set { PlayerPrefs.SetInt(KeyFullscreen, value ? 1 : 0); PlayerPrefs.Save(); ApplyScreen(); }
    }

    // 0 = Baja, 1 = Media (por defecto, para llegar a 60 FPS en una PC de gama media), 2 = Alta. Se traduce a los niveles de QualitySettings del proyecto.
    public static int Quality
    {
        get => Mathf.Clamp(PlayerPrefs.GetInt(KeyQuality, 1), 0, 2);
        set { PlayerPrefs.SetInt(KeyQuality, Mathf.Clamp(value, 0, 2)); PlayerPrefs.Save(); ApplyQuality(); }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void ApplyOnStart()
    {
        ApplyAudio();
        ApplyQuality();
        if (PlayerPrefs.HasKey(KeyFullscreen)) ApplyScreen();
    }

    static void ApplyAudio() => AudioListener.volume = Volume;

    static void ApplyScreen()
    {
        if (Application.isEditor) return;
        Screen.fullScreenMode = Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
    }

    static void ApplyQuality()
    {
        int levels = QualitySettings.names.Length;
        if (levels == 0) return;
        // Baja → primer nivel, Media → nivel central, Alta → último nivel.
        int index = Quality == 0 ? 0 : Quality == 1 ? levels / 2 : levels - 1;
        QualitySettings.SetQualityLevel(index, true);
    }
}

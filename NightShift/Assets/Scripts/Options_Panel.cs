using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Panel de opciones (menú principal y pausa). Lee y escribe GameSettings.
public class Options_Panel : MonoBehaviour
{
    public Slider sensitivity;
    public TMP_Text sensitivityValue;
    public Toggle invertY;
    public Toggle headBob;
    public Slider music;
    public TMP_Text musicValue;
    public Slider sfx;
    public TMP_Text sfxValue;
    public Slider volume;
    public TMP_Text volumeValue;
    public Toggle fullscreen;
    public TMP_Text qualityLabel;

    bool loading;

    void OnEnable()
    {
        loading = true;
        if (sensitivity) { sensitivity.minValue = 0.2f; sensitivity.maxValue = 3f; sensitivity.value = GameSettings.Sensitivity; }
        if (invertY) invertY.isOn = GameSettings.InvertY;
        if (headBob) headBob.isOn = GameSettings.HeadBob;
        if (music) { music.minValue = 0f; music.maxValue = 1f; music.value = GameSettings.MusicVolume; }
        if (sfx) { sfx.minValue = 0f; sfx.maxValue = 1f; sfx.value = GameSettings.SfxVolume; }
        if (volume) { volume.minValue = 0f; volume.maxValue = 1f; volume.value = GameSettings.Volume; }
        if (fullscreen) fullscreen.isOn = GameSettings.Fullscreen;
        loading = false;
        Refresh();
    }

    public void OnSensitivity(float v) { if (!loading) GameSettings.Sensitivity = v; Refresh(); }
    public void OnInvertY(bool v) { if (!loading) GameSettings.InvertY = v; }
    public void OnHeadBob(bool v) { if (!loading) GameSettings.HeadBob = v; }
    public void OnMusic(float v) { if (!loading) GameSettings.MusicVolume = v; Refresh(); }
    public void OnSfx(float v) { if (!loading) GameSettings.SfxVolume = v; Refresh(); }
    public void OnVolume(float v) { if (!loading) GameSettings.Volume = v; Refresh(); }
    public void OnFullscreen(bool v) { if (!loading) GameSettings.Fullscreen = v; }

    public void NextQuality()
    {
        GameSettings.Quality = (GameSettings.Quality + 1) % GameSettings.QualityNames.Length;
        Refresh();
    }

    void Refresh()
    {
        if (sensitivityValue) sensitivityValue.text = GameSettings.Sensitivity.ToString("0.0") + "x";
        if (volumeValue) volumeValue.text = Mathf.RoundToInt(GameSettings.Volume * 100f) + "%";
        if (musicValue) musicValue.text = Mathf.RoundToInt(GameSettings.MusicVolume * 100f) + "%";
        if (sfxValue) sfxValue.text = Mathf.RoundToInt(GameSettings.SfxVolume * 100f) + "%";
        if (qualityLabel) qualityLabel.text = "CALIDAD: " + GameSettings.QualityNames[GameSettings.Quality];
    }
}

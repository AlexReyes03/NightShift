using UnityEngine;

// Mantiene el volumen de una fuente de sonido ligado al deslizador EFECTOS: base × GameSettings.SfxVolume.
// Se aplica cada cuadro para que el cambio se oiga en vivo, también con el juego en pausa.
public class SfxVolumeBinder : MonoBehaviour
{
    AudioSource source;
    float baseVolume;

    // baseVolume es el volumen de la fuente con EFECTOS al 100 %.
    public static SfxVolumeBinder Bind(AudioSource source, float baseVolume)
    {
        var binder = source.gameObject.AddComponent<SfxVolumeBinder>();
        binder.source = source;
        binder.baseVolume = baseVolume;
        binder.Apply();
        return binder;
    }

    void Update() => Apply();

    void Apply()
    {
        if (source) source.volume = baseVolume * GameSettings.SfxVolume;
    }
}

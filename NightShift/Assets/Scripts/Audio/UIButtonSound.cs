using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Sonidos de menú (GDD §22 "Menús: hover, confirmar, cancelar"): se agrega a cada Button.
// - Al pasar el ratón encima suena "hover".
// - Al hacer clic suena "confirmar", o "cancelar" si el botón es de regresar/cerrar.
// AudioSetup lo agrega a todos los botones de las escenas y le asigna los clips.
[RequireComponent(typeof(Button))]
public class UIButtonSound : MonoBehaviour, IPointerEnterHandler, ISelectHandler
{
    public AudioClip hoverClip;
    public AudioClip confirmClip;
    public AudioClip cancelClip;
    [Tooltip("Si está activo, al hacer clic suena 'cancelar' en lugar de 'confirmar' (botones Volver / Cerrar).")]
    public bool isCancel;
    [Range(0f, 1f)] public float volume = 0.6f;

    Button button;

    void Awake()
    {
        button = GetComponent<Button>();
        // Listener en tiempo de ejecución: no se guarda en la escena, así no se duplica.
        button.onClick.AddListener(OnClick);
    }

    void OnDestroy()
    {
        if (button) button.onClick.RemoveListener(OnClick);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (button && button.interactable) UIAudio.Play(hoverClip, volume * 0.6f);
    }

    // Con control, moverse a un botón equivale a pasar el ratón encima.
    public void OnSelect(BaseEventData eventData)
    {
        if (GameInput.UsingGamepad && button && button.interactable) UIAudio.Play(hoverClip, volume * 0.6f);
    }

    void OnClick() => UIAudio.Play(isCancel ? cancelClip : confirmClip, volume);
}

// Reproductor 2D único para la UI. Se crea solo la primera vez que se usa y sobrevive a los
// cambios de escena: así el clic de "Nueva partida" se escucha completo aunque cargue otra escena.
// ignoreListenerPause = true para que suene también en el menú de pausa (AudioListener.pause).
public static class UIAudio
{
    static AudioSource source;

    public static void Play(AudioClip clip, float volume = 1f)
    {
        if (clip == null) return;
        if (source == null)
        {
            var go = new GameObject("UI_Audio");
            Object.DontDestroyOnLoad(go);
            source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;          // 2D
            source.ignoreListenerPause = true; // suena en pausa
        }
        source.PlayOneShot(clip, volume * GameSettings.SfxVolume);
    }
}

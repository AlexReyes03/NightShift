using UnityEngine;

// Base de todo lo que se usa con la tecla E (GDD §5 "Interactuar"): generadores, puertas, tarjetas, llaves, armas.
// PlayerInteractor busca este componente en lo que mira la cámara (en el collider o en sus padres).
public abstract class Interactable : MonoBehaviour
{
    // Texto que se muestra al mirarlo, por ejemplo "[E] Activar generador".
    // null o vacío = ya no se puede usar (no se muestra nada).
    public abstract string Prompt { get; }

    // Se llama al presionar E mientras se mira el objeto.
    public abstract void Interact(PlayerInteractor player);
}

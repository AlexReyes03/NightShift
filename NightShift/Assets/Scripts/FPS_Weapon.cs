using UnityEngine;
using UnityEngine.InputSystem;

// Dispara el revólver con el clic izquierdo. El disparo sale del centro de la
// cámara (Revolver_Controller.aimOrigin), así que pega donde está la mira.
public class FPS_Weapon : MonoBehaviour
{
    public Revolver_Controller revolver;

    void Awake()
    {
        if (!revolver) revolver = GetComponentInChildren<Revolver_Controller>();
    }

    void Update()
    {
        if (!revolver || !FPS_PlayerController.InputEnabled) return;
        var mouse = Mouse.current;
        if (mouse != null && mouse.leftButton.wasPressedThisFrame)
            revolver.PullTrigger();
    }
}

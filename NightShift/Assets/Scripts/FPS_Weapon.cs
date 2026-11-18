using UnityEngine;

// OBSOLETO: antes leía el clic izquierdo y disparaba el revólver.
// Ahora el input de las armas lo lee WeaponManager (pistola, escopeta, rifle).
// Se conserva sin lógica porque la prueba automática (NightShift_SmokeTest) busca FPS_Weapon.revolver
// y llama revolver.PullTrigger(), que a su vez dispara por WeaponManager.
public class FPS_Weapon : MonoBehaviour
{
    public Revolver_Controller revolver;

    void Awake()
    {
        if (!revolver) revolver = GetComponentInChildren<Revolver_Controller>(true);
    }
}

using UnityEngine;

// Segunda cámara que dibuja solo el arma en mano (capa "Gun") encima de todo:
// así el arma nunca atraviesa paredes. Copia el FOV de la cámara principal por el zoom del rifle.
[RequireComponent(typeof(Camera))]
public class ViewmodelCamera : MonoBehaviour
{
    public Camera main;
    Camera own;

    void Awake() => own = GetComponent<Camera>();

    void LateUpdate()
    {
        if (main) own.fieldOfView = main.fieldOfView;
    }
}

using UnityEngine;

public class Menu_Rotate : MonoBehaviour
{
    [Header("Configuración Suave")]
    [SerializeField] private float velocidadRotacion = 30f;
    [SerializeField] private float suavizado = 2f;

    private float anguloObjetivo = 0f;

    void Update()
    {
        // Incrementar ángulo objetivo
        anguloObjetivo += velocidadRotacion * Time.deltaTime;

        // Rotación suave interpolada
        Quaternion rotacionObjetivo = Quaternion.Euler(anguloObjetivo, 0, 0);
        transform.localRotation = Quaternion.Lerp(transform.rotation, rotacionObjetivo, suavizado * Time.deltaTime);
    }
}
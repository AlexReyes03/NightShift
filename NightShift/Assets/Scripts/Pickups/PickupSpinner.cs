using UnityEngine;

// Giro y flote del modelo de un objeto recogible, para que el jugador lo note.
// Va en el hijo visual (no en el objeto con el collider).
public class PickupSpinner : MonoBehaviour
{
    public float degreesPerSecond = 90f;
    public float bobHeight = 0.08f;     // cuánto sube y baja
    public float bobSpeed = 2f;

    Vector3 basePos;
    float phase;

    void Start()
    {
        basePos = transform.localPosition;
        phase = Random.value * Mathf.PI * 2f; // para que no floten todos al mismo ritmo
    }

    void Update()
    {
        transform.Rotate(0f, degreesPerSecond * Time.deltaTime, 0f, Space.World);
        transform.localPosition = basePos + Vector3.up * (Mathf.Sin(Time.time * bobSpeed + phase) * bobHeight);
    }
}

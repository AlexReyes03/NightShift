using System.Collections;
using UnityEngine;

// Animación simple de muerte: la cámara baja casi al suelo y se ladea, como si el jugador cayera.
// La usa PlayerHealth. Se anima con tiempo real (unscaled) por si la pantalla de derrota pausa el juego.
public class PlayerDeathCamera : MonoBehaviour
{
    public Transform cameraPivot;        // la Main Camera (si está vacío la toma de FPS_PlayerController)
    public float groundHeight = 0.35f;   // altura final de la cámara (local)
    public float rollAngle = 75f;        // inclinación lateral al caer
    public float duration = 0.9f;

    Vector3 startLocalPos;
    Quaternion startLocalRot;
    bool hasPose;
    Coroutine running;

    void Awake()
    {
        if (!cameraPivot)
        {
            var controller = GetComponent<FPS_PlayerController>();
            if (controller) cameraPivot = controller.cameraPivot;
        }
        if (!cameraPivot && Camera.main) cameraPivot = Camera.main.transform;
    }

    public void Play()
    {
        if (!cameraPivot) return;
        startLocalPos = cameraPivot.localPosition;
        startLocalRot = cameraPivot.localRotation;
        hasPose = true;
        if (running != null) StopCoroutine(running);
        running = StartCoroutine(Fall());
    }

    // Regresa la cámara a donde estaba (reintentar desde checkpoint).
    public void ResetPose()
    {
        if (running != null) StopCoroutine(running);
        running = null;
        if (!cameraPivot || !hasPose) return;
        cameraPivot.localPosition = startLocalPos;
        cameraPivot.localRotation = Quaternion.identity;
    }

    IEnumerator Fall()
    {
        Vector3 endPos = new Vector3(startLocalPos.x, groundHeight, startLocalPos.z);
        Quaternion endRot = Quaternion.Euler(-10f, 0f, rollAngle);

        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            // Ease-in: empieza lento y acelera, como una caída.
            float k = t / duration;
            k *= k;
            cameraPivot.localPosition = Vector3.Lerp(startLocalPos, endPos, k);
            cameraPivot.localRotation = Quaternion.Slerp(startLocalRot, endRot, k);
            yield return null;
        }
        cameraPivot.localPosition = endPos;
        cameraPivot.localRotation = endRot;
        running = null;
    }
}

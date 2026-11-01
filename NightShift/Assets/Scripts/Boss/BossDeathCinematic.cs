using System.Collections;
using UnityEngine;

// Cinemática de muerte del jefe (GDD §13: "cámara fija de 5 s").
// Crea una cámara temporal que encuadra al jefe mientras cae, con un acercamiento lento,
// bloquea el control del jugador y al terminar restaura todo.
// Se usa una Camera simple con interpolación (sin Cinemachine) para que sea fácil de explicar.
public static class BossDeathCinematic
{
    public static IEnumerator Play(Transform subject, float duration, float subjectHeight)
    {
        FPS_PlayerController.InputEnabled = false;

        Camera main = Camera.main;
        var go = new GameObject("Camara_Cinematica_Jefe");
        var cam = go.AddComponent<Camera>();
        if (main)
        {
            cam.CopyFrom(main);          // mismo FOV, planos de recorte, etc.
            cam.depth = main.depth + 10f;
            main.enabled = false;        // el AudioListener sigue en el objeto de la cámara principal
        }

        // Encuadre: del lado donde estaba el jugador, girado 35° para ver al jefe de tres cuartos.
        Vector3 basePos = subject.position;
        Vector3 side = main ? main.transform.position - basePos : -subject.forward;
        side.y = 0f;
        side = side.sqrMagnitude > 0.01f ? side.normalized : -subject.forward;
        side = Quaternion.Euler(0f, 35f, 0f) * side;

        Vector3 startPos = basePos + side * (subjectHeight * 2.2f) + Vector3.up * (subjectHeight * 0.9f);
        Vector3 endPos   = basePos + side * (subjectHeight * 1.5f) + Vector3.up * (subjectHeight * 0.45f);

        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime; // respeta la pausa (Time.timeScale = 0)
            float k = Mathf.SmoothStep(0f, 1f, t / duration);
            go.transform.position = Vector3.Lerp(startPos, endPos, k);
            // La mirada baja junto con el cuerpo que cae.
            float lookHeight = Mathf.Lerp(subjectHeight * 0.6f, subjectHeight * 0.15f, k);
            go.transform.LookAt(subject.position + Vector3.up * lookHeight);
            yield return null;
        }

        Object.Destroy(go);
        if (main) main.enabled = true;
        FPS_PlayerController.InputEnabled = true;
    }
}

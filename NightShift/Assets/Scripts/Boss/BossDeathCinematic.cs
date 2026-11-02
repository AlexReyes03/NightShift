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
        // Sin pausa durante la cinemática: su menú está en un Canvas oculto y el juego parecería congelado.
        var pause = Object.FindFirstObjectByType<Pause_Menu>();
        if (pause) pause.enabled = false;

        // Sin arma en mano ni HUD encima de la cinemática.
        var hiddenCams = new System.Collections.Generic.List<Camera>();
        if (main)
            foreach (var c in main.GetComponentsInChildren<Camera>())
                if (c != main && c.enabled) { c.enabled = false; hiddenCams.Add(c); }
        var hiddenCanvases = new System.Collections.Generic.List<Canvas>();
        foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            if (c.enabled && c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay) { c.enabled = false; hiddenCanvases.Add(c); }

        // Encuadre: del lado donde estaba el jugador, girado 35° para ver al jefe de tres cuartos.
        Vector3 basePos = subject.position;
        Vector3 side = main ? main.transform.position - basePos : -subject.forward;
        side.y = 0f;
        side = side.sqrMagnitude > 0.01f ? side.normalized : -subject.forward;
        side = Quaternion.Euler(0f, 35f, 0f) * side;

        // Se prueban 8 ángulos y se usa el primero sin obstáculos entre la cámara y el jefe.
        Vector3 chest = basePos + Vector3.up * (subjectHeight * 0.5f);
        Vector3 startPos = Vector3.zero, endPos = Vector3.zero;
        for (int i = 0; i < 8; i++)
        {
            Vector3 dir = Quaternion.Euler(0f, 45f * i, 0f) * side;
            startPos = basePos + dir * (subjectHeight * 2.2f) + Vector3.up * (subjectHeight * 0.9f);
            endPos   = basePos + dir * (subjectHeight * 1.5f) + Vector3.up * (subjectHeight * 0.45f);
            if (!Physics.Linecast(chest, startPos, ~0, QueryTriggerInteraction.Ignore)
                && !Physics.Linecast(chest, endPos, ~0, QueryTriggerInteraction.Ignore)) break;
        }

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
        if (pause) pause.enabled = true;
        foreach (var c in hiddenCams) if (c) c.enabled = true;
        foreach (var c in hiddenCanvases) if (c) c.enabled = true;
        FPS_PlayerController.InputEnabled = true;
    }
}

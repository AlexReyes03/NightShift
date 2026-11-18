using UnityEngine;

// Zona de la arena del jefe. Cuando el jugador entra en el radio, despierta al Paciente Cero
// y la Dra. Sosa avisa por radio. Se dispara una vez (Rearm la prepara de nuevo al reintentar).
// Se revisa por distancia (no por OnTriggerEnter) para no depender de rigidbodies ni capas.
public class BossArenaTrigger : MonoBehaviour
{
    public BossController boss;
    public float radius = 12f;
    public bool sendRadio = true;
    public string radioSpeaker = "Dra. Sosa";
    [TextArea] public string radioText = "Marco, esa cosa es el Paciente Cero, el primer sujeto del HX-9. Usa los pilares: si embiste y choca, quedará aturdido.";

    bool fired;

    void Update()
    {
        if (fired || !boss) return;
        // El jefe solo despierta cuando le toca al objetivo del nivel (después de las oleadas).
        var director = LevelDirector.Instance;
        if (director && director.CurrentStep < director.steps.Count && director.steps[director.CurrentStep].kind != StepKind.DerrotarJefe) return;

        Transform player = PlayerHealth.Instance ? PlayerHealth.Instance.transform : null;
        if (!player && Camera.main) player = Camera.main.transform;
        if (!player) return;

        Vector3 d = player.position - transform.position;
        d.y = 0f;
        if (d.sqrMagnitude <= radius * radius) Fire();
    }

    public void Rearm() => fired = false;

    // También la puede llamar el flujo del nivel para empezar el combate a mano.
    public void Fire()
    {
        if (fired) return;
        fired = true;
        if (sendRadio) GameEvents.RaiseRadioMessage(radioSpeaker, radioText);
        if (boss) boss.Activate();
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.75f, 0.22f, 0.17f, 0.8f);
        Gizmos.DrawWireSphere(transform.position, radius);
    }
}

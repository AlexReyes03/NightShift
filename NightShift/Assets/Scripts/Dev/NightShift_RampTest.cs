using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

// Prueba de las rampas. Solo se activa con:  -nightshiftRampTest <carpeta>
// En cada rampa del Nivel 3 deja al jugador a media subida y un zombie al pie: debe subir por ella, no pasar por debajo.
public class NightShift_RampTest : MonoBehaviour
{
    string outDir;
    readonly System.Text.StringBuilder report = new System.Text.StringBuilder();
    int failures;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        var args = System.Environment.GetCommandLineArgs();
        int i = System.Array.IndexOf(args, "-nightshiftRampTest");
        if (i < 0) return;
        var go = new GameObject("NightShift_RampTest");
        DontDestroyOnLoad(go);
        go.AddComponent<NightShift_RampTest>().outDir = i + 1 < args.Length ? args[i + 1] : Application.persistentDataPath;
    }

    void Start() { Directory.CreateDirectory(outDir); StartCoroutine(Run()); }

    void Log(string s) { Debug.Log("[RAMP] " + s); report.AppendLine(s); }

    void Check(bool ok, string s) { if (!ok) failures++; Log((ok ? "OK    " : "FALLA ") + s); }

    IEnumerator Run()
    {
        SceneManager.LoadScene("Nivel_3");
        yield return new WaitForSeconds(3f);
        int count = FindRamps().Length;
        Check(count == 2, $"rampas en el Nivel 3: {count}");
        for (int i = 0; i < count; i++)
        {
            SceneManager.LoadScene("Nivel_3");
            yield return new WaitForSeconds(3f);
            yield return TestRamp(FindRamps()[i]);
        }
        Log($"RESULTADO: {failures} fallas");
        File.WriteAllText(Path.Combine(outDir, "ramp_report.txt"), report.ToString());
        Application.Quit(failures == 0 ? 0 : 1);
    }

    static Transform[] FindRamps() => FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.name == "Rampa").OrderBy(t => t.parent.name).ToArray();

    IEnumerator TestRamp(Transform ramp)
    {
        // El lado bajo se deduce de la inclinación: a lo largo de ramp.right sube o baja.
        Vector3 down = ramp.right.y > 0f ? -ramp.right : ramp.right;
        Vector3 mid = ramp.position + ramp.up * 0.2f;
        NavMesh.SamplePosition(mid, out NavMeshHit onRamp, 0.8f, NavMesh.AllAreas);
        NavMesh.SamplePosition(ramp.position + new Vector3(down.x, 0f, down.z).normalized * 7f, out NavMeshHit foot, 4f, NavMesh.AllAreas);

        Transform feet = PlayerHealth.Instance.transform;
        var cc = feet.GetComponent<CharacterController>();
        cc.enabled = false;
        feet.position = onRamp.position + Vector3.up * 0.1f;
        cc.enabled = true;
        Physics.SyncTransforms();

        var zombie = FindFirstObjectByType<Zombies_Manager>().SpawnAt(ZombieType.Caminante, foot.position);
        Log($"{ramp.parent.name}: jugador en {feet.position:0.0}, zombie en {zombie.transform.position:0.0}");

        int over = 0, under = 0;
        float start = Time.time, arrived = -1f;
        while (Time.time - start < 40f && arrived < 0f && zombie && !zombie.IsDead && !PlayerHealth.Instance.IsDead)
        {
            Vector3 local = ramp.InverseTransformPoint(zombie.transform.position);
            if (Mathf.Abs(local.x) <= 0.45f && Mathf.Abs(local.z) <= 0.45f)
            {
                if (local.y < -0.5f) under++; else over++;
            }
            if (Vector3.Distance(zombie.transform.position, feet.position) <= zombie.walker.attackRange + 0.5f) arrived = Time.time - start;
            yield return null;
        }
        Check(under == 0, $"{ramp.parent.name}: cuadros debajo de la rampa: {under}");
        Check(over > 0, $"{ramp.parent.name}: cuadros sobre la rampa: {over}");
        Check(arrived >= 0f, $"{ramp.parent.name}: llegó hasta el jugador ({arrived:0.0} s), altura del zombie {zombie.transform.position.y:0.0}, del jugador {feet.position.y:0.0}");
    }
}

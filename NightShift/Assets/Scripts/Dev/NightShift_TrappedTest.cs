using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

// Prueba de regresión. Solo se activa con:  -nightshiftTrappedTest <carpeta>
// Repite lo que atoró al bot en el Nivel 2: jugador sin balas pegado a un edificio y el último zombie sin camino hacia él.
// Comprueba que el zombie vuelve a tener camino y llega, y que la caja de emergencia cae donde se puede recoger.
public class NightShift_TrappedTest : MonoBehaviour
{
    string outDir;
    readonly System.Text.StringBuilder report = new System.Text.StringBuilder();
    int failures;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        var args = System.Environment.GetCommandLineArgs();
        int i = System.Array.IndexOf(args, "-nightshiftTrappedTest");
        if (i < 0) return;
        var go = new GameObject("NightShift_TrappedTest");
        DontDestroyOnLoad(go);
        go.AddComponent<NightShift_TrappedTest>().outDir = i + 1 < args.Length ? args[i + 1] : Application.persistentDataPath;
    }

    void Start() { Directory.CreateDirectory(outDir); StartCoroutine(Run()); }

    void Log(string s) { Debug.Log("[TRAPPED] " + s); report.AppendLine(s); }

    void Check(bool ok, string s) { if (!ok) failures++; Log((ok ? "OK    " : "FALLA ") + s); }

    IEnumerator Run()
    {
        SceneManager.LoadScene("Nivel_2");
        yield return new WaitForSeconds(3f);

        Transform feet = PlayerHealth.Instance.transform;
        var cc = feet.GetComponent<CharacterController>();
        cc.enabled = false;
        feet.position = new Vector3(4.5f, 0.3f, 71.6f);
        cc.enabled = true;
        Physics.SyncTransforms();
        yield return null;

        // La causa de la caja inalcanzable: medir desde la cámara encuentra el piso de arriba; desde los pies, el suelo.
        int fromCamera = Enumerable.Range(0, 200).Count(_ => PickupFactory.PointNearPlayer(Camera.main.transform).y > 2f);
        int fromFeet = Enumerable.Range(0, 200).Count(_ => PickupFactory.PointNearPlayer(feet).y > 2f);
        Log($"Puntos en el piso superior, de 200: desde la cámara {fromCamera}, desde los pies {fromFeet}");
        Check(fromFeet == 0, "desde los pies ninguna caja cae en el piso superior");

        var weapons = WeaponManager.Instance;
        foreach (WeaponType type in System.Enum.GetValues(typeof(WeaponType)))
        {
            var w = weapons.GetWeapon(type);
            if (w) w.SetAmmo(0, 0);
        }

        var manager = FindFirstObjectByType<Zombies_Manager>();
        var zombie = manager.SpawnAt(ZombieType.Caminante, new Vector3(4.5f, 3.3f, 75f));
        yield return new WaitForSeconds(2f);
        bool startedCut = !NavMesh.SamplePosition(feet.position, out NavMeshHit goal, 2f, NavMesh.AllAreas) || !HasPath(zombie.transform.position, goal.position);
        Log($"Zombie en {zombie.transform.position:0.0}, jugador en {feet.position:0.0}");
        Check(startedCut, "el zombie empieza sin camino hacia el jugador");

        float start = Time.time, reconnected = -1f, arrived = -1f;
        bool dropChecked = false;
        float nextLog = 0f;
        while (Time.time - start < 240f && (arrived < 0f || !dropChecked))
        {
            if (!zombie || zombie.IsDead || PlayerHealth.Instance.IsDead) break;
            NavMesh.SamplePosition(feet.position, out goal, 2f, NavMesh.AllAreas);
            if (Time.time >= nextLog)
            {
                nextLog = Time.time + 20f;
                Log($"t={Time.time - start:0} s: zombie en {zombie.transform.position:0.0}, a {Vector3.Distance(zombie.transform.position, feet.position):0.0} m, velocidad {zombie.agent.velocity.magnitude:0.0}, camino {zombie.agent.pathStatus}");
            }
            if (reconnected < 0f && HasPath(zombie.transform.position, goal.position))
            {
                reconnected = Time.time - start;
                Log($"Camino recuperado a los {reconnected:0.0} s, zombie en {zombie.transform.position:0.0}");
            }
            if (arrived < 0f && Vector3.Distance(zombie.transform.position, feet.position) <= zombie.walker.attackRange + 0.5f && reconnected >= 0f)
                arrived = Time.time - start;
            var drop = FindObjectsByType<Pickup>(FindObjectsSortMode.None).FirstOrDefault(p => p.name == "Drop_Municion");
            if (drop && !dropChecked)
            {
                dropChecked = true;
                Vector3 p = drop.transform.position;
                bool ground = Mathf.Abs(p.y - feet.position.y) < 1f;
                bool reachable = NavMesh.SamplePosition(p, out NavMeshHit dh, 1.5f, NavMesh.AllAreas) && HasPath(goal.position, dh.position);
                Check(ground && reachable, $"caja de emergencia en {p:0.0}: a nivel del suelo {ground}, con camino {reachable}");
            }
            yield return null;
        }
        Check(reconnected >= 0f, $"el zombie recupera el camino ({reconnected:0.0} s)");
        Check(arrived >= 0f, $"el zombie llega hasta el jugador ({arrived:0.0} s)");
        Check(dropChecked, "apareció la caja de emergencia");
        Log($"RESULTADO: {failures} fallas");
        File.WriteAllText(Path.Combine(outDir, "trapped_report.txt"), report.ToString());
        Application.Quit(failures == 0 ? 0 : 1);
    }

    static bool HasPath(Vector3 from, Vector3 to)
    {
        var path = new NavMeshPath();
        return NavMesh.SamplePosition(from, out NavMeshHit a, 1.5f, NavMesh.AllAreas)
            && NavMesh.CalculatePath(a.position, to, NavMesh.AllAreas, path)
            && path.status == NavMeshPathStatus.PathComplete;
    }
}

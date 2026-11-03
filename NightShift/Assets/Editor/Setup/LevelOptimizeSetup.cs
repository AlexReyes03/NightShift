using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine.AI;
using UnityEditor.SceneManagement;
using UnityEngine;

// Optimización de los Niveles 2 y 3 (rúbrica: exceso de luces y físicas).
//  - Objetos sueltos (autos, botes, costales...): BoxCollider orientado en lugar de MeshCollider.
//    Quedan con malla el piso, los edificios, lo que se pisa o tiene huecos (rampas, escaleras, andamios, rejas)
//    y todo objeto cuya caja cubra zona caminable del NavMesh: taparía un paso, como el de una barrera rota.
//  - Una sola luz direccional: el Nivel 2 tenía dos idénticas y calculaba las sombras dos veces.
// El NavMesh ya horneado no cambia. Idempotente.
public static class LevelOptimizeSetup
{
    static readonly string[] Levels = { "Assets/Scenes/Nivel_Game.unity", "Assets/Scenes/Nivel_2.unity", "Assets/Scenes/Nivel_3.unity" };

    static readonly string[] Keep = { "ramp", "stair", "scaffold", "fence", "gate", "arch", "walkway", "bridge", "ladder",
        "barricade", "barrier", "broken", "rubble", "junk", "tent", "wall", "bld_", "env_", "ground", "sidewalk", "road", "pile", "trash" };

    public static void Apply()
    {
        foreach (var path in new[] { Levels[1], Levels[2] })
        {
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            int boxes = 0, keptWalkable = 0;
            long saved = 0;
            foreach (var mc in Object.FindObjectsByType<MeshCollider>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var mesh = mc.sharedMesh;
                var rend = mc.GetComponent<Renderer>();
                if (!mesh || !rend || mc.isTrigger) continue;
                string lower = mc.name.ToLowerInvariant();
                if (!(lower.StartsWith("sm_prop_") || lower.StartsWith("sm_veh_"))) continue;
                if (Keep.Any(k => lower.Contains(k))) continue;
                if (rend.bounds.size.magnitude >= 8f) continue;
                if (mc.GetComponent<MonoBehaviour>() || mc.GetComponentInParent<Rigidbody>()) continue;

                if (CoversWalkable(mc.transform, mesh.bounds)) { keptWalkable++; continue; }

                var box = mc.gameObject.AddComponent<BoxCollider>();
                box.center = mesh.bounds.center;
                box.size = mesh.bounds.size;
                box.sharedMaterial = mc.sharedMaterial;
                saved += mesh.triangles.Length / 3;
                Object.DestroyImmediate(mc);
                boxes++;
            }

            var dirs = Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(l => l.type == LightType.Directional).ToArray();
            int removed = 0;
            for (int i = 1; i < dirs.Length; i++)
            {
                bool same = Quaternion.Angle(dirs[0].transform.rotation, dirs[i].transform.rotation) < 0.1f && dirs[0].color == dirs[i].color;
                if (!same) continue;
                dirs[0].intensity += dirs[i].intensity; // misma luz en total
                Object.DestroyImmediate(dirs[i].gameObject);
                removed++;
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[LevelOptimize] {scene.name}: {boxes} colliders simplificados, {saved} triángulos menos, {keptWalkable} conservados por cubrir zona caminable, {removed} luces duplicadas quitadas, direccional {dirs[0].intensity:F2}");
        }
    }

    // La malla se revisa en una rejilla dentro de su caja: si hay NavMesh cerca, ahí se camina.
    static bool CoversWalkable(Transform t, Bounds local)
    {
        const int N = 6;
        for (int x = 0; x <= N; x++)
        for (int y = 0; y <= N; y++)
        for (int z = 0; z <= N; z++)
        {
            var p = local.min + Vector3.Scale(local.size, new Vector3(x, y, z) / N);
            if (NavMesh.SamplePosition(t.TransformPoint(p), out _, 0.3f, NavMesh.AllAreas)) return true;
        }
        return false;
    }

    public static void Report()
    {
        var sb = new StringBuilder();
        foreach (var path in Levels)
        {
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var mcs = Object.FindObjectsByType<MeshCollider>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            sb.AppendLine($"== {scene.name}: {mcs.Length} MeshCollider");
            var buckets = new SortedDictionary<int, int>();
            var names = new Dictionary<string, (int n, long tris, float max)>();
            long totalTris = 0;
            foreach (var mc in mcs)
            {
                var r = mc.GetComponent<Renderer>();
                float size = r ? r.bounds.size.magnitude : -1f;
                int b = size < 0 ? -1 : size < 1 ? 1 : size < 2 ? 2 : size < 4 ? 4 : size < 8 ? 8 : size < 16 ? 16 : 99;
                buckets[b] = buckets.TryGetValue(b, out var c) ? c + 1 : 1;
                long tris = mc.sharedMesh ? mc.sharedMesh.triangles.Length / 3 : 0;
                totalTris += tris;
                string key = System.Text.RegularExpressions.Regex.Replace(mc.name, @"\s*\(\d+\)$", "");
                names.TryGetValue(key, out var v);
                names[key] = (v.n + 1, v.tris + tris, Mathf.Max(v.max, size));
            }
            sb.AppendLine("diagonal (m) -> cantidad: " + string.Join(", ", buckets.Select(kv => $"<{kv.Key}:{kv.Value}")));
            sb.AppendLine($"triángulos de colisión: {totalTris}");
            foreach (var kv in names.OrderByDescending(k => k.Value.tris).Take(25))
                sb.AppendLine($"  {kv.Key}: n={kv.Value.n} tris={kv.Value.tris} diagMax={kv.Value.max:F1}");
            var lights = Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            sb.AppendLine($"luces: {lights.Length}, activas {lights.Count(l => l.isActiveAndEnabled)}");
            foreach (var l in lights)
                sb.AppendLine($"  {l.name} {l.type} rango={l.range:F1} int={l.intensity:F1} sombras={l.shadows} activa={l.isActiveAndEnabled} pos={l.transform.position:F0}");
        }
        System.IO.File.WriteAllText(System.Environment.GetEnvironmentVariable("NS_OUT") + "/optimize_report.txt", sb.ToString());
    }
}

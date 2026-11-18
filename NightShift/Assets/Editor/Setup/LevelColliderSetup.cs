using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

// Colisiones de troncos y postes. El constructor de niveles los omitía: su filtro por nombre busca "tree",
// y eso también descartaba todo lo que dice "street" (faroles y postes). No se usa MeshCollider en las copas:
// el jugador choca solo con el tronco, como se espera. El NavMesh no cambia: son obstáculos pequeños.
// Idempotente: solo agrega a lo que no tiene collider.
public static class LevelColliderSetup
{

    public static void Apply(Scene scene)
    {
        int n = 0;
        foreach (var old in Object.FindObjectsByType<CapsuleCollider>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (old.gameObject.scene == scene && old.name.StartsWith("Col_")) Object.DestroyImmediate(old.gameObject);

        foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (mf.gameObject.scene != scene || !mf.sharedMesh) continue;
            var rend = mf.GetComponent<MeshRenderer>();
            if (!rend || mf.GetComponentInParent<Weapon>() || mf.GetComponent<Collider>()) continue;

            string lower = mf.name.ToLowerInvariant();
            bool isStreet = lower.Contains("street");
            bool isTree = lower.Contains("tree") && !isStreet;
            if (!isStreet && !isTree) continue;

            Bounds b = rend.bounds;
            if (b.size.y < 2.5f) continue;                 // piso, señales bajas, arbustos
            if (isStreet && Mathf.Max(b.size.x, b.size.z) > 8f) continue; // tramos de calle

            // Una cápsula por tronco: los vértices de la base se agrupan en celdas de 1.5 m.
            foreach (var foot in Trunks(mf, b))
            {
                var cap = new GameObject("Col_" + mf.name).AddComponent<CapsuleCollider>();
                cap.transform.SetParent(mf.transform, true);
                cap.transform.position = foot;
                cap.transform.rotation = Quaternion.identity;
                Vector3 s = cap.transform.lossyScale;
                float sx = Mathf.Max(0.01f, Mathf.Abs(s.x)), sy = Mathf.Max(0.01f, Mathf.Abs(s.y));
                cap.direction = 1;
                cap.radius = (isTree ? 0.4f : 0.2f) / sx;
                cap.height = Mathf.Min(b.size.y, 4f) / sy;
                cap.center = Vector3.up * (cap.height * 0.5f);
                n++;
            }
        }
        Debug.Log($"[LevelColliderSetup] {scene.name}: {n} colisiones de troncos y postes.");
    }

    static List<Vector3> Trunks(MeshFilter mf, Bounds b)
    {
        var result = new List<Vector3>();
        var verts = mf.sharedMesh.vertices;
        if (verts == null || verts.Length == 0)
        {
            result.Add(new Vector3(mf.transform.position.x, b.min.y, mf.transform.position.z));
            return result;
        }
        var cells = new Dictionary<Vector2Int, List<Vector3>>();
        foreach (var v in verts)
        {
            Vector3 w = mf.transform.TransformPoint(v);
            if (w.y > b.min.y + 0.6f) continue;
            var key = new Vector2Int(Mathf.FloorToInt(w.x / 1.5f), Mathf.FloorToInt(w.z / 1.5f));
            if (!cells.TryGetValue(key, out var list)) cells[key] = list = new List<Vector3>();
            list.Add(w);
        }
        foreach (var list in cells.Values)
        {
            float x = 0f, z = 0f;
            foreach (var w in list) { x += w.x; z += w.z; }
            var foot = new Vector3(x / list.Count, b.min.y, z / list.Count);
            bool near = false;
            foreach (var r in result) if ((r - foot).sqrMagnitude < 1.2f * 1.2f) near = true;
            if (!near) result.Add(foot);
            if (result.Count >= 6) break;
        }
        return result;
    }
}

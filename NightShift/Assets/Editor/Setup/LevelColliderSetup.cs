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

            var cap = new GameObject("Col_" + mf.name).AddComponent<CapsuleCollider>();
            cap.transform.SetParent(mf.transform, true);
            cap.transform.position = new Vector3(b.center.x, b.min.y, b.center.z);
            cap.transform.rotation = Quaternion.identity;
            Vector3 s = cap.transform.lossyScale;
            float sx = Mathf.Max(0.01f, Mathf.Abs(s.x)), sy = Mathf.Max(0.01f, Mathf.Abs(s.y));
            cap.direction = 1;
            cap.radius = (isTree ? 0.4f : 0.2f) / sx;
            cap.height = Mathf.Min(b.size.y, 4f) / sy;
            cap.center = Vector3.up * (cap.height * 0.5f);
            n++;
        }
        Debug.Log($"[LevelColliderSetup] {scene.name}: {n} colisiones de troncos y postes.");
    }
}

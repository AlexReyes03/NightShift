using UnityEngine;

// Partículas de impacto: sangre al pegarle a un zombie, humo al pegarle a cualquier otra cosa.
// Usa un pool (se crean al inicio y se reutilizan en orden) para no hacer Instantiate en cada disparo.
// Los prefabs son los mismos que usaba el revólver (CombatSetup los copia de Revolver_Controller).
public class ImpactEffects : MonoBehaviour
{
    public GameObject bloodPrefab;
    public GameObject smokePrefab;
    [Tooltip("Partículas de cada tipo; la escopeta lanza 8 perdigones a la vez.")]
    public int poolSize = 10;

    ParticleSystem[] bloodPool;
    ParticleSystem[] smokePool;
    int bloodIndex, smokeIndex;

    void Awake()
    {
        bloodPool = CreatePool(bloodPrefab);
        smokePool = CreatePool(smokePrefab);
    }

    public void PlayBlood(Vector3 point, Vector3 normal) => Play(bloodPool, ref bloodIndex, point, normal);
    public void PlaySmoke(Vector3 point, Vector3 normal) => Play(smokePool, ref smokeIndex, point, normal);

    ParticleSystem[] CreatePool(GameObject prefab)
    {
        var pool = new ParticleSystem[prefab ? poolSize : 0];
        for (int i = 0; i < pool.Length; i++)
        {
            var go = Instantiate(prefab);
            go.SetActive(false);
            pool[i] = go.GetComponent<ParticleSystem>();
        }
        return pool;
    }

    static void Play(ParticleSystem[] pool, ref int index, Vector3 point, Vector3 normal)
    {
        if (pool == null || pool.Length == 0) return;
        var ps = pool[index];
        index = (index + 1) % pool.Length;
        if (!ps) return;

        ps.transform.SetPositionAndRotation(point, Quaternion.LookRotation(normal));
        ps.gameObject.SetActive(true);
        ps.Clear();
        ps.Play();
    }
}

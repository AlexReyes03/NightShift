using UnityEngine;
using System.Collections.Generic;
using System.Collections;
using TMPro;

public class Zombies_Manager : MonoBehaviour
{
    [Header("Player")]
    public Animator esfera_Invertida;

    [Header("Pool Settings")]
    public GameObject[] zombiePrefabs; // varios prefabs de zombies
    public Transform[] spawnPoints;     // posiciones de respawn
    public Transform[] targets;         // varios targets (ej: 5 puntos)
    private int poolSize = 12;

    [Header("Game Settings")]
    public float matchDuration = 60f; // en segundos
    private float matchTimer;

    private Queue<Zombie_Controller> pool = new Queue<Zombie_Controller>();
    private List<Zombie_Controller> activeZombies = new List<Zombie_Controller>();
    private bool matchEnded = false;

    private int targetIndex = 0; // índice secuencial para los targets
    private int auxIndex = 0;

    [Header("SFX")]
    public AudioSource radio_Success;
    public AudioSource radio_Fail;

    public GameObject barrincada;
    private bool fail = false;

    [Header("VFX")]
    public GameObject final;

    [Header("UI")]
    public GameObject txt_Message_1;
    public TMP_Text txt_Time;

    void Start()
    {
        esfera_Invertida.Play("Anim_Sphere_Start");

        matchTimer = matchDuration;
        auxIndex = 0;

        // Pre-instanciar zombies desde prefabs variados
        for (int i = 0; i < poolSize; i++)
        {
            if (auxIndex >= zombiePrefabs.Length) auxIndex = 0;
            GameObject prefab = zombiePrefabs[auxIndex];
            GameObject z = Instantiate(prefab);
            var controller = z.GetComponent<Zombie_Controller>();
            controller.zombies_Manager = this;
            z.SetActive(false);
            pool.Enqueue(controller);
            auxIndex++;
        }

        // Activar varios al inicio
        StartCoroutine(SpawnRoutine());
        txt_Message_1.SetActive(true);
        txt_Time.gameObject.SetActive(true);
    }

    IEnumerator SpawnRoutine()
    {
        for (int i = 0; i < poolSize; i++)
        {
            SpawnZombie();
            yield return new WaitForSeconds(Random.Range(0.5f, 1.2f));
        }
    }

    void Update()
    {
        if (fail) return;
        if (matchEnded) return;
        matchTimer -= Time.deltaTime;

        // Formatear el tiempo como minutos:segundos
        int minutes = Mathf.FloorToInt(matchTimer / 60f);
        int seconds = Mathf.FloorToInt(matchTimer % 60f);
        txt_Time.text = string.Format("{0:0}:{1:00}", minutes, seconds);

        if (matchTimer <= 0f)
        {
            txt_Time.text = "0:00";
            EndMatch();
            matchEnded = true;
        }
    }

    public void SpawnZombie()
    {
        if (pool.Count == 0) return;

        Zombie_Controller z = pool.Dequeue();
        Transform spawn = spawnPoints[Random.Range(0, spawnPoints.Length)];
        z.transform.position = spawn.position;
        z.transform.rotation = spawn.rotation;

        // Asignar target secuencial
        if (targets.Length > 0)
        {
            z.target = targets[targetIndex];
            targetIndex = (targetIndex + 1) % targets.Length; // ciclar 0..4
        }

        // Activar primero: el NavMeshAgent solo se coloca en el NavMesh cuando el objeto está activo.
        z.gameObject.SetActive(true);
        z.ResetZombie();
        activeZombies.Add(z);
    }

    // CONTRATO (lo completa la rama mejoras/flujo-hud): aparece un zombie de un tipo en una posición (lo usa el jefe).
    public Zombie_Controller SpawnAt(ZombieType type, Vector3 position) { return null; }

    public void RecycleZombie(Zombie_Controller z)
    {
        z.gameObject.SetActive(false);
        activeZombies.Remove(z);
        pool.Enqueue(z);

        // Respawn inmediato opcional
        SpawnZombie();
    }

    public void End_Fail()
    {
        radio_Fail.PlayOneShot(radio_Fail.clip);
        Debug.Log("Has perdido");
        fail = true;
        StartCoroutine(GoToMenu());
    }

    IEnumerator GoToMenu()
    {
        yield return new WaitForSeconds(3f);
        esfera_Invertida.Play("Anim_Sphere_End");
        yield return new WaitForSeconds(3.5f);
        UnityEngine.SceneManagement.SceneManager.LoadScene("Nivel_Start");
    }

    private void EndMatch()
    {

        final.SetActive(true);
        radio_Success.PlayOneShot(radio_Success.clip);

        Debug.Log("Fin de la partida");
        barrincada.GetComponent<BoxCollider>().enabled = false;

        foreach (var z in activeZombies)
            z.gameObject.GetComponent<Zombie_Controller>().End_Die();

        StartCoroutine(GoToMenu());
    }
}

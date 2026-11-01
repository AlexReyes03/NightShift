using UnityEngine;
using UnityEngine.UI;

public class Object_Hitbox : MonoBehaviour, IDamageable
{
    public float maxHealth = 100f;
    public float multiplier = 1f;
    public GameObject destroyedPrefab;

    [Header("Health Bar Settings")]
    public bool showHealthBar = true;
    public GameObject healthBarPrefab; // Prefab de la barra de vida
    public Vector3 healthBarOffset = new Vector3(0, 2f, 0); // Posición sobre el objeto

    private float currentHealth;
    private Slider healthSlider;
    private GameObject healthBarInstance;

    public GameObject[] targets;
    public Transform playerPos;

    public Zombies_Manager zombies_Manager;

    void Awake()
    {
        currentHealth = maxHealth;
        InitializeHealthBar();
    }

    void InitializeHealthBar()
    {
        if (showHealthBar && healthBarPrefab != null)
        {
            // Instanciar la barra de vida
            healthBarInstance = Instantiate(healthBarPrefab, transform.position + healthBarOffset, Quaternion.identity);
            healthBarInstance.transform.SetParent(transform); // Hacerla hija del objeto

            // Obtener referencia al Slider
            healthSlider = healthBarInstance.GetComponentInChildren<Slider>();

            if (healthSlider != null)
            {
                healthSlider.maxValue = maxHealth;
                healthSlider.value = currentHealth;
            }

            // Ocultar si está al máximo
            if (currentHealth >= maxHealth)
            {
                healthBarInstance.SetActive(true);
            }
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        //Debug.Log("Collision detected with " + collision.gameObject.name);
        if (collision.gameObject.CompareTag("Zombie_Hit"))
        {
            //Debug.Log("Hit by Zombie");
            TakeDamage(15f, collision.contacts[0].point, collision.contacts[0].normal);
        }
    }

    public void TakeDamage(float amount, Vector3 hitPoint, Vector3 hitNormal)
    {
        currentHealth -= amount * multiplier;

        // Actualizar barra de vida
        UpdateHealthBar();

        if (currentHealth <= 0f)
        {
            Die();
        }
    }

    void UpdateHealthBar()
    {
        if (healthSlider != null)
        {
            healthSlider.value = currentHealth;

            // Mostrar la barra cuando recibe daño
            if (healthBarInstance != null && !healthBarInstance.activeInHierarchy)
            {
                healthBarInstance.SetActive(true);
            }
        }
    }

    void Die()
    {
        zombies_Manager.End_Fail();

        if (destroyedPrefab)
        {
            Instantiate(destroyedPrefab, transform.position, transform.rotation);
        }

        Destroy(gameObject);

        for (int i = 0; i < targets.Length; i++)
        {
            targets[i].transform.position = new Vector3(playerPos.position.x, playerPos.position.y, playerPos.position.z);
        }

    }

    // Para que la barra de vida siempre mire hacia la cámara
    //void LateUpdate()
    //{
    //    if (healthBarInstance != null)
    //    {
    //        healthBarInstance.transform.LookAt(healthBarInstance.transform.position + Camera.main.transform.rotation * Vector3.forward,
    //                                         Camera.main.transform.rotation * Vector3.up);
    //    }
    //}
}
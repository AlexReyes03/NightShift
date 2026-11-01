using UnityEngine;

// Retroceso y sacudida de la cámara (GDD §15). Va en la Main Camera del jugador.
// No mueve la cámara directamente: calcula una rotación extra (Offset) que FPS_PlayerController
// suma a la rotación de la mirada. Así el retroceso no pelea con el ratón.
//  - Retroceso: cada disparo sube la mira unos grados y regresa sola al centro.
//  - Sacudida: ruido corto que decae en décimas de segundo (más fuerte en la escopeta y al recibir daño).
public class CameraRecoil : MonoBehaviour
{
    public static CameraRecoil Instance { get; private set; }

    [Header("Retroceso")]
    public float snappiness = 20f;     // qué tan rápido sube la mira al disparar
    public float returnSpeed = 7f;     // qué tan rápido regresa al centro
    public float maxRecoil = 12f;      // grados máximos acumulados (ráfagas del rifle)

    [Header("Sacudida")]
    public float shakeMaxAngle = 2.5f;  // grados con sacudida = 1
    public float shakeFrequency = 30f;  // velocidad del ruido
    public float shakeDecay = 5f;       // cuánto baja por segundo
    public float damageShake = 0.5f;    // al recibir daño

    public Quaternion Offset { get; private set; } = Quaternion.identity;

    Vector3 targetRecoil;   // hacia dónde va el retroceso (x = pitch, y = yaw)
    Vector3 currentRecoil;  // valor suavizado que se aplica
    float shake;            // 0–1
    float seed;

    void Awake()
    {
        Instance = this;
        seed = Random.value * 100f;
    }

    void OnEnable() => GameEvents.PlayerDamaged += OnPlayerDamaged;
    void OnDisable() => GameEvents.PlayerDamaged -= OnPlayerDamaged;

    void OnPlayerDamaged(Vector3 from, float amount) => Shake(damageShake);

    // Lo llama WeaponManager en cada disparo con los valores del arma.
    public void AddRecoil(float pitch, float yaw, float shakeAmount)
    {
        targetRecoil.x = Mathf.Max(targetRecoil.x - pitch, -maxRecoil);  // x negativo = mirar hacia arriba
        targetRecoil.y += Random.Range(-yaw, yaw);
        Shake(shakeAmount);
    }

    public void Shake(float amount) => shake = Mathf.Clamp01(shake + amount);

    // Para otros sistemas (embestida del jefe, explosiones): CameraRecoil.ShakeCamera(0.8f).
    public static void ShakeCamera(float amount)
    {
        if (Instance) Instance.Shake(amount);
    }

    void Update()
    {
        float dt = Time.deltaTime;

        // Suavizado exponencial: no depende de los FPS.
        targetRecoil = Vector3.Lerp(targetRecoil, Vector3.zero, 1f - Mathf.Exp(-returnSpeed * dt));
        currentRecoil = Vector3.Lerp(currentRecoil, targetRecoil, 1f - Mathf.Exp(-snappiness * dt));

        shake = Mathf.Max(0f, shake - shakeDecay * dt);
        float t = Time.time * shakeFrequency;
        Vector3 noise = new Vector3(Noise(seed, t), Noise(seed + 10f, t), Noise(seed + 20f, t));

        Offset = Quaternion.Euler(currentRecoil + noise * (shake * shakeMaxAngle));
    }

    // Ruido de Perlin en el rango −1…1.
    static float Noise(float s, float t) => Mathf.PerlinNoise(s, t) * 2f - 1f;
}

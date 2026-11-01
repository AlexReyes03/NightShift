using UnityEngine;

// Flash de boca: enciende una luz (y opcionalmente un modelo del fogonazo) durante unos milisegundos.
// En el revólver el fogonazo ya viene en su animación, así que solo usa la luz.
public class MuzzleFlash : MonoBehaviour
{
    public GameObject flashObject;   // modelo del fogonazo (opcional)
    public Light flashLight;         // luz puntual naranja
    public float duration = 0.05f;

    float timeLeft;

    void Awake() => Show(false);

    public void Flash()
    {
        timeLeft = duration;
        Show(true);
        // Giro aleatorio alrededor del cañón (forward de este objeto) para que no se vea igual en cada disparo.
        if (flashObject)
            flashObject.transform.RotateAround(flashObject.transform.position, transform.forward, Random.Range(0f, 360f));
    }

    void Update()
    {
        if (timeLeft <= 0f) return;
        timeLeft -= Time.deltaTime;
        if (timeLeft <= 0f) Show(false);
    }

    void Show(bool on)
    {
        if (flashObject) flashObject.SetActive(on);
        if (flashLight) flashLight.enabled = on;
    }
}

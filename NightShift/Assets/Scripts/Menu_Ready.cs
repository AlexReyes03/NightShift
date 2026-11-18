using UnityEngine;

public class Menu_Ready : MonoBehaviour
{
    public GameObject ready_Container;
    public GameObject start;
    public GameObject spline_Direction_Door;
    private int count = 0;
    public void GetReady()
    {
        if (count > 4)
        {
            ready_Container.SetActive(false);
            start.SetActive(true);
            spline_Direction_Door.SetActive(true);
            HUD_Hint.Show("¡Puerta desbloqueada! Gira a tu DERECHA y dispara a la puerta de SALIDA.", 8f);
        }
        else
        {
            HUD_Hint.Show($"Target {count + 1} / 6", 1.5f);
        }
        count++;
    }
}

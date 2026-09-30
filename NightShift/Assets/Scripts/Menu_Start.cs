using System.Collections;
using UnityEngine;

public class Menu_Start : MonoBehaviour
{
    public GameObject start_Container;
    public Animator esfera_Invertida;
    public void StartGame()
    {
        StartCoroutine(WaitAndLoadScene());
    }

    IEnumerator WaitAndLoadScene()
    {
        start_Container.transform.GetChild(0).GetComponent<BoxCollider>().enabled = false;
        start_Container.transform.GetChild(1).gameObject.SetActive(false);
        esfera_Invertida.Play("Anim_Sphere_End");
        yield return new WaitForSeconds(3.5f);
        UnityEngine.SceneManagement.SceneManager.LoadScene("Nivel_Game");
    }
}

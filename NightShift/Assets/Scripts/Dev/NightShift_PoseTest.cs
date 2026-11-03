using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

// Hoja de poses con el Animator real del juego: cada fila es un estado, cada columna un momento del clip.
// Uso: -nightshiftPoses carpeta
public class NightShift_PoseTest : MonoBehaviour
{
    static readonly string[] States = { "Anim_Zombie_Walking_1", "Anim_Zombie_Run", "Boss_Embestida", "Boss_Aturdido", "Boss_Golpe" };
    string outDir;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        var args = System.Environment.GetCommandLineArgs();
        int i = System.Array.IndexOf(args, "-nightshiftPoses");
        if (i < 0) return;
        var go = new GameObject("PoseTest");
        DontDestroyOnLoad(go);
        go.AddComponent<NightShift_PoseTest>().outDir = i + 1 < args.Length ? args[i + 1] : Application.persistentDataPath;
    }

    IEnumerator Start()
    {
        yield return SceneManager.LoadSceneAsync("Nivel_3");
        yield return null;
        var boss = FindAnyObjectByType<BossController>(FindObjectsInactive.Include);
        var go = Instantiate(boss.gameObject);
        foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>(true)) mb.enabled = false;
        foreach (var ag in go.GetComponentsInChildren<NavMeshAgent>(true)) ag.enabled = false;
        go.SetActive(true);
        go.transform.SetPositionAndRotation(new Vector3(0f, 500f, 0f), Quaternion.identity);
        var anim = go.GetComponentInChildren<Animator>(true);
        anim.applyRootMotion = false;

        var lightGo = new GameObject("L").AddComponent<Light>();
        lightGo.type = LightType.Directional;
        lightGo.intensity = 1.5f;
        lightGo.transform.rotation = Quaternion.Euler(40f, 150f, 0f);
        RenderSettings.fog = false;

        const int cols = 8, cw = 240, ch = 300;
        var cam = new GameObject("C").AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.25f, 0.3f, 0.35f);
        cam.nearClipPlane = 0.1f;
        var rt = new RenderTexture(cw, ch, 24);
        cam.targetTexture = rt;
        var sheet = new Texture2D(cols * cw, States.Length * ch, TextureFormat.RGB24, false);
        float sc = go.transform.lossyScale.y;

        for (int r = 0; r < States.Length; r++)
        {
            bool exists = anim.HasState(0, Animator.StringToHash(States[r]));
            Debug.Log($"[POSE] {States[r]} existe={exists}");
            for (int c = 0; c < cols; c++)
            {
                anim.Play(States[r], 0, (float)c / cols);
                anim.Update(0f);
                yield return new WaitForEndOfFrame();
                anim.Play(States[r], 0, (float)c / cols);
                anim.Update(0f);
                cam.transform.position = go.transform.position + new Vector3(2.4f * sc, 1.1f * sc, 1.7f * sc);
                cam.transform.LookAt(go.transform.position + Vector3.up * 0.9f * sc);
                cam.Render();
                RenderTexture.active = rt;
                sheet.ReadPixels(new Rect(0, 0, cw, ch), c * cw, (States.Length - 1 - r) * ch);
            }
        }
        RenderTexture.active = null;
        sheet.Apply();
        Directory.CreateDirectory(outDir);
        File.WriteAllBytes(Path.Combine(outDir, "poses.png"), sheet.EncodeToPNG());
        Application.Quit();
    }
}

using System.Collections;
using System.IO;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Prueba de los controles con un control virtual. Solo se activa con:  -nightshiftGamepadTest <carpeta>
// Comprueba que cada botón haga su acción y que los menús se naveguen. No juzga la comodidad al apuntar.
public class NightShift_GamepadTest : MonoBehaviour
{
    class Probe : Interactable
    {
        public int uses;
        public override string Prompt => "[E] Probar";
        public override void Interact(PlayerInteractor player) => uses++;
    }

    string outDir;
    readonly System.Text.StringBuilder report = new System.Text.StringBuilder();
    int failures;
    Gamepad pad;
    GamepadState state;
    string lastPrompt;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        var args = System.Environment.GetCommandLineArgs();
        int i = System.Array.IndexOf(args, "-nightshiftGamepadTest");
        if (i < 0) return;
        var go = new GameObject("NightShift_GamepadTest");
        DontDestroyOnLoad(go);
        go.AddComponent<NightShift_GamepadTest>().outDir = i + 1 < args.Length ? args[i + 1] : Application.persistentDataPath;
    }

    void Start()
    {
        Directory.CreateDirectory(outDir);
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        // Sin gráficos corre a miles de cuadros por segundo: 4 cuadros no alcanzan para un paso de física.
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 60;
        pad = InputSystem.AddDevice<Gamepad>("Control virtual");
        pad.MakeCurrent();
        StartCoroutine(Run());
    }

    void Log(string s) { Debug.Log("[PAD] " + s); report.AppendLine(s); }
    void Check(bool ok, string s) { if (!ok) failures++; Log((ok ? "OK    " : "FALLA ") + s); }

    void Send() => InputSystem.QueueStateEvent(pad, state);
    IEnumerator Frames(int n = 4) { for (int i = 0; i < n; i++) yield return null; }

    IEnumerator Hold(GamepadButton button)
    {
        state = state.WithButton(button, true);
        Send();
        yield return Frames();
    }

    IEnumerator Release(GamepadButton button)
    {
        state = state.WithButton(button, false);
        Send();
        yield return Frames();
    }

    IEnumerator Tap(GamepadButton button)
    {
        yield return Hold(button);
        yield return Release(button);
    }

    static GameObject Selected => EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
    static string Name(GameObject go) => go ? go.name : "ninguno";

    IEnumerator Run()
    {
        GameEvents.InteractPrompt += p => lastPrompt = p;
        yield return TestMenu();
        yield return TestGame();
        Log($"RESULTADO: {failures} fallas");
        File.WriteAllText(Path.Combine(outDir, "gamepad_report.txt"), report.ToString());
        Application.Quit(failures == 0 ? 0 : 1);
    }

    IEnumerator TestMenu()
    {
        Log("--- Menú principal");
        SceneManager.LoadScene("Nivel_Title");
        yield return new WaitForSeconds(2f);
        var strip = FindObjectsByType<TMP_Text>(FindObjectsSortMode.None).FirstOrDefault(t => t.text.StartsWith("WASD"));
        Check(strip, "texto de controles con teclado antes de tocar el control");

        yield return Tap(GamepadButton.DpadDown);
        yield return Frames();
        Check(GameInput.UsingGamepad, "usar el control lo marca como dispositivo activo");
        Check(strip && strip.text.StartsWith("PALANCAS"), "el texto cambia a los botones del control: " + (strip ? strip.text : ""));
        var first = Selected;
        Check(first && first.GetComponent<Selectable>(), "hay un botón seleccionado: " + Name(first));

        yield return Tap(GamepadButton.DpadDown);
        yield return Frames();
        Check(Selected != first && Selected, $"la cruz mueve la selección: {Name(first)} → {Name(Selected)}");

        yield return Shot("menu");
        var title = FindFirstObjectByType<Menu_Title>();
        var newGame = FindObjectsByType<Button>(FindObjectsSortMode.None).FirstOrDefault(b =>
            b.GetComponentInChildren<TMP_Text>() && b.GetComponentInChildren<TMP_Text>().text.ToUpperInvariant().Contains("NUEVA"));
        Check(newGame, "existe el botón de nueva partida");
        if (newGame) EventSystem.current.SetSelectedGameObject(newGame.gameObject);
        yield return Frames();
        yield return Tap(GamepadButton.South);
        yield return new WaitForSeconds(0.3f);
        var dialog = FindFirstObjectByType<NewGameDialog>();
        Check(dialog, "A presiona el botón y abre el diálogo");
        if (dialog)
        {
            Check(Selected && Selected.transform.IsChildOf(dialog.transform), "la selección entra al diálogo: " + Name(Selected));
            bool stayed = true;
            for (int i = 0; i < 6; i++)
            {
                yield return Tap(GamepadButton.DpadDown);
                yield return Frames();
                stayed &= Selected && Selected.transform.IsChildOf(dialog.transform);
            }
            Check(stayed, "la selección no se sale del diálogo");
            yield return Shot("dialogo");
            yield return Tap(GamepadButton.East);
            yield return new WaitForSeconds(0.2f);
            Check(!FindFirstObjectByType<NewGameDialog>(), "B cierra el diálogo");
            Check(Selected && Selected.GetComponent<Selectable>(), "la selección regresa al menú: " + Name(Selected));
        }
        if (title)
        {
            title.ShowOptions();
            yield return Frames();
            Log("primer control de Opciones: " + Name(Selected));
            var slider = Selected ? Selected.GetComponent<Slider>() : null;
            if (slider)
            {
                float before = slider.value;
                yield return Tap(GamepadButton.DpadRight);
                yield return Frames();
                Check(slider.value != before, $"la cruz ajusta la barra: {before:0.00} → {slider.value:0.00}");
                slider.value = before;
                var option = Selected;
                yield return Tap(GamepadButton.DpadDown);
                yield return Frames();
                Check(Selected != option, $"la cruz baja en Opciones: {Name(option)} → {Name(Selected)}");
                yield return Shot("opciones");
            }
            yield return Tap(GamepadButton.East);
            yield return Frames();
            Check(title.mainPanel.activeSelf, "B regresa de Opciones al menú");
        }
    }

    IEnumerator TestGame()
    {
        Log("--- Nivel 1");
        SceneManager.LoadScene("Nivel_Game");
        yield return new WaitForSeconds(3f);
        for (float t = 0f; t < 20f && !FPS_PlayerController.InputEnabled; t += Time.deltaTime) yield return null;
        var player = FindFirstObjectByType<FPS_PlayerController>();
        var weapons = WeaponManager.Instance;
        Check(player && weapons, "jugador y armas en la escena");
        if (!player || !weapons) yield break;
        weapons.Unlock(WeaponType.Escopeta, false);
        weapons.Unlock(WeaponType.Rifle, false);

        // Movimiento
        // El punto de inicio puede tener algo enfrente: se mide en las cuatro direcciones.
        float walked = 0f, half = 0f;
        for (int i = 0; i < 4; i++)
        {
            player.transform.Rotate(0f, 90f, 0f);
            Vector3 from = player.transform.position;
            state.leftStick = Vector2.up; Send();
            yield return new WaitForSeconds(0.5f);
            walked = Mathf.Max(walked, Vector3.Distance(from, player.transform.position) / 0.5f);
            state.leftStick = Vector2.zero; Send();
            yield return Frames();
            player.transform.Rotate(0f, 180f, 0f);
            from = player.transform.position;
            state.leftStick = new Vector2(0f, 0.5f); Send();
            yield return new WaitForSeconds(0.5f);
            half = Mathf.Max(half, Vector3.Distance(from, player.transform.position) / 0.5f);
            state.leftStick = Vector2.zero; Send();
            yield return Frames();
            player.transform.Rotate(0f, 180f, 0f);
        }
        Check(walked > player.walkSpeed * 0.8f, $"palanca izquierda camina: {walked:0.0} m/s (máximo {player.walkSpeed})");
        Check(half > walked * 0.25f && half < walked * 0.75f, $"a media palanca va más lento: {half:0.0} m/s");
        state.leftStick = Vector2.up; Send();
        yield return Frames();
        Check(!player.IsSprinting, "sin L3 no corre");
        yield return Tap(GamepadButton.LeftStick);
        Check(player.IsSprinting, "L3 corre, sin mantenerlo");
        state.leftStick = Vector2.zero; Send();
        yield return Frames();
        Check(!player.IsSprinting, "al soltar la palanca deja de correr");
        state.leftStick = Vector2.up; Send();
        yield return Frames();
        Check(!player.IsSprinting, "al volver a caminar no corre hasta presionar L3 otra vez");
        state.leftStick = Vector2.zero; Send();
        yield return Frames();

        // Mirada
        float yaw0 = player.transform.eulerAngles.y;
        float start = Time.time;
        state.rightStick = Vector2.right; Send();
        yield return new WaitForSeconds(0.5f);
        state.rightStick = Vector2.zero; Send();
        float elapsed = Time.time - start;
        yield return Frames();
        float turned = Mathf.DeltaAngle(yaw0, player.transform.eulerAngles.y);
        float expected = GameInput.StickYawSpeed * GameSettings.Sensitivity * elapsed;
        Check(turned > expected * 0.7f && turned < expected * 1.3f, $"palanca derecha gira: {turned:0}° (esperado ≈{expected:0}°)");
        float pitch0 = NormalizeAngle(player.cameraPivot.localEulerAngles.x);
        state.rightStick = Vector2.up; Send();
        yield return new WaitForSeconds(0.2f);
        state.rightStick = Vector2.zero; Send();
        yield return Frames();
        float pitch1 = NormalizeAngle(player.cameraPivot.localEulerAngles.x);
        bool lookedUp = GameSettings.InvertY ? pitch1 > pitch0 : pitch1 < pitch0;
        Check(lookedUp, $"palanca arriba mira hacia arriba: {pitch0:0}° → {pitch1:0}°");
        state.rightStick = Vector2.zero; Send();

        // Salto
        yield return new WaitForSeconds(0.2f);
        float y0 = player.transform.position.y, top = y0;
        yield return Tap(GamepadButton.South);
        for (float t = 0f; t < 0.5f; t += Time.deltaTime) { top = Mathf.Max(top, player.transform.position.y); yield return null; }
        Check(top - y0 > 0.3f, $"A salta: {top - y0:0.00} m");
        yield return new WaitForSeconds(0.6f);

        // Armas
        weapons.SwitchTo(WeaponType.Pistola);
        yield return new WaitForSeconds(0.7f);
        yield return Tap(GamepadButton.RightShoulder);
        yield return new WaitForSeconds(0.7f);
        Check(weapons.Current == WeaponType.Escopeta, "R1 cambia a la siguiente arma: " + weapons.Current);
        yield return Tap(GamepadButton.LeftShoulder);
        yield return new WaitForSeconds(0.7f);
        Check(weapons.Current == WeaponType.Pistola, "L1 regresa a la anterior: " + weapons.Current);

        var pistol = weapons.CurrentWeapon;
        int m0 = pistol.Magazine;
        state.rightTrigger = 1f; Send();
        yield return Frames();
        state.rightTrigger = 0f; Send();
        yield return Frames();
        Check(pistol.Magazine == m0 - 1, $"R2 dispara: {m0} → {pistol.Magazine}");

        yield return new WaitForSeconds(0.5f);
        yield return Tap(GamepadButton.West);
        Check(weapons.IsReloading, "X recarga");
        yield return new WaitForSeconds(pistol.data.reloadTime + 0.2f);
        Check(pistol.Magazine > m0 - 1 || pistol.Reserve == 0, "la recarga termina: " + pistol.Magazine);

        weapons.SwitchTo(WeaponType.Rifle);
        yield return new WaitForSeconds(0.7f);
        var rifle = weapons.CurrentWeapon;
        int r0 = rifle.Magazine;
        state.rightTrigger = 1f; Send();
        yield return new WaitForSeconds(0.6f);
        state.rightTrigger = 0f; Send();
        yield return Frames();
        Check(rifle.Magazine < r0 - 1, $"mantener R2 dispara en automático con el rifle: {r0} → {rifle.Magazine}");
        state.leftTrigger = 1f; Send();
        yield return Frames();
        Check(player.IsAiming, "L2 hace zoom con el rifle");
        state.leftTrigger = 0f; Send();
        yield return Frames();
        Check(!player.IsAiming, "soltar L2 quita el zoom");

        var melee = player.GetComponentInChildren<MeleeAttack>();
        Check(melee, "existe el golpe");
        if (melee)
        {
            yield return new WaitForSeconds(1.5f);
            yield return Tap(GamepadButton.East);
            Check(!melee.IsReady, "B da un golpe");
        }

        // Usar un objeto
        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.transform.localScale = Vector3.one * 0.6f;
        cube.transform.position = player.cameraPivot.position + player.cameraPivot.forward * 0.8f;
        var probe = cube.AddComponent<Probe>();
        yield return Frames();
        Check(lastPrompt == "[Y] Probar", "el aviso muestra el botón del control: " + lastPrompt);
        yield return Tap(GamepadButton.North);
        Check(probe.uses == 1, "Y usa el objeto");
        Destroy(cube);
        yield return Frames();

        // Pausa
        var pause = FindFirstObjectByType<Pause_Menu>();
        Check(pause, "existe el menú de pausa");
        if (!pause) yield break;
        var hint = FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(t => t.text.Contains("PARA CONTINUAR"));
        Check(hint && hint.text.StartsWith("START"), "aviso de pausa: " + (hint ? hint.text : "no hay"));
        yield return Tap(GamepadButton.Start);
        Check(Pause_Menu.IsPaused, "Start pausa");
        yield return Frames();
        var sel = Selected;
        Check(sel, "la pausa selecciona un botón: " + Name(sel));
        yield return Tap(GamepadButton.DpadDown);
        yield return Frames();
        Check(Selected != sel, $"la cruz navega la pausa: {Name(sel)} → {Name(Selected)}");

        yield return Shot("pausa");
        bool meleeReady = melee && melee.IsReady;
        yield return new WaitForSeconds(0f);
        yield return Tap(GamepadButton.East);
        Check(!Pause_Menu.IsPaused, "B reanuda");
        if (melee && meleeReady) Check(melee.IsReady, "la B que reanuda no da un golpe");

        yield return Tap(GamepadButton.Start);
        yield return Frames();
        var resume = FindObjectsByType<Button>(FindObjectsSortMode.None).FirstOrDefault(b =>
            b.GetComponentInChildren<TMP_Text>() && b.GetComponentInChildren<TMP_Text>().text.ToUpperInvariant().Contains("CONTINUAR"));
        Check(resume, "existe el botón CONTINUAR");
        if (resume) EventSystem.current.SetSelectedGameObject(resume.gameObject);
        yield return Frames();
        float y1 = player.transform.position.y, top1 = y1;
        yield return Hold(GamepadButton.South);
        Check(!Pause_Menu.IsPaused, "A en CONTINUAR reanuda");
        for (float t = 0f; t < 0.4f; t += Time.deltaTime) { top1 = Mathf.Max(top1, player.transform.position.y); yield return null; }
        Check(top1 - y1 < 0.2f, $"la A que reanuda no hace saltar: {top1 - y1:0.00} m");
        yield return Release(GamepadButton.South);

        // Regreso al teclado
        var kb = InputSystem.AddDevice<Keyboard>("Teclado virtual");
        kb.MakeCurrent();
        InputSystem.QueueStateEvent(kb, new KeyboardState(Key.Z));
        yield return Frames();
        InputSystem.QueueStateEvent(kb, new KeyboardState());
        yield return Frames();
        Check(!GameInput.UsingGamepad && GameInput.FormatPrompt("[E] Abrir") == "[E] Abrir", "tocar el teclado regresa los avisos a [E]");
        Check(hint && hint.text.StartsWith("ESC"), "y el aviso de pausa a ESC");
        InputSystem.RemoveDevice(kb);
    }

    IEnumerator Shot(string name)
    {
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(Path.Combine(outDir, name + ".png"));
        yield return Frames();
    }

    static float NormalizeAngle(float a) => a > 180f ? a - 360f : a;
}

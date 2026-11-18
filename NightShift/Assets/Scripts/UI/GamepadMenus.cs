using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Apoyo para jugar con control, activo en todas las escenas:
//  - detecta si el jugador usa el control o el teclado y el ratón;
//  - en los menús mantiene un botón seleccionado y visible (el módulo de UI necesita uno para navegar);
//  - cambia los textos que explican los controles.
public class GamepadMenus : MonoBehaviour
{
    // Mientras exista (diálogo abierto), la selección no puede salir de aquí.
    public static Transform ModalRoot;

    readonly Dictionary<TMP_Text, string> originalTexts = new Dictionary<TMP_Text, string>();
    bool textsDirty = true;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        var go = new GameObject("GamepadMenus");
        DontDestroyOnLoad(go);
        go.AddComponent<GamepadMenus>();
    }

    void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;
    void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        originalTexts.Clear();
        textsDirty = true;
    }

    void Update()
    {
        UpdateActiveDevice();
        if (textsDirty) ApplyControlTexts();
        if (GameInput.UsingGamepad && Cursor.lockState != CursorLockMode.Locked) KeepSelection();
    }

    void UpdateActiveDevice()
    {
        bool using_ = GameInput.UsingGamepad;
        var pad = Gamepad.current;
        if (pad != null)
            foreach (var control in pad.allControls)
                if (control is ButtonControl button && button.isPressed) { using_ = true; break; }

        var kb = Keyboard.current;
        var mouse = Mouse.current;
        if ((kb != null && kb.anyKey.isPressed)
            || (mouse != null && (mouse.delta.ReadValue().sqrMagnitude > 4f || mouse.leftButton.isPressed)))
            using_ = false;

        if (using_ == GameInput.UsingGamepad) return;
        GameInput.UsingGamepad = using_;
        textsDirty = true;
        if (!using_ && EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
    }

    void KeepSelection()
    {
        var system = EventSystem.current;
        if (!system) return;

        var all = Selectable.allSelectablesArray;
        foreach (var s in all)
        {
            // Por defecto, un botón seleccionado se ve igual que uno normal.
            var colors = s.colors;
            if (colors.selectedColor != colors.highlightedColor)
            {
                colors.selectedColor = colors.highlightedColor;
                s.colors = colors;
            }
            // Los menús se construyeron para ratón, con la navegación apagada.
            if (s.navigation.mode == Navigation.Mode.None)
            {
                var navigation = s.navigation;
                navigation.mode = Navigation.Mode.Automatic;
                s.navigation = navigation;
            }
        }

        var current = system.currentSelectedGameObject;
        var selectable = current ? current.GetComponent<Selectable>() : null;
        bool insideModal = !ModalRoot || (current && current.transform.IsChildOf(ModalRoot));
        if (selectable && selectable.isActiveAndEnabled && selectable.IsInteractable() && insideModal) return;

        // El primero en orden de lectura: de arriba abajo y de izquierda a derecha.
        Selectable best = null;
        foreach (var s in all)
        {
            if (!s.IsInteractable() || (ModalRoot && !s.transform.IsChildOf(ModalRoot))) continue;
            if (!best || IsBefore(s.transform.position, best.transform.position)) best = s;
        }
        if (best) system.SetSelectedGameObject(best.gameObject);
    }

    static bool IsBefore(Vector3 a, Vector3 b) =>
        Mathf.Abs(a.y - b.y) > 1f ? a.y > b.y : a.x < b.x;

    void ApplyControlTexts()
    {
        textsDirty = false;
        foreach (var text in FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!originalTexts.TryGetValue(text, out string original))
            {
                if (GamepadVersion(text.text) == null) continue;
                original = text.text;
                originalTexts[text] = original;
            }
            text.text = GameInput.UsingGamepad ? GamepadVersion(original) : original;
        }
    }

    static string GamepadVersion(string keyboardText)
    {
        if (keyboardText.Contains("ESC PARA CONTINUAR")) return "START PARA CONTINUAR";
        if (keyboardText.StartsWith("WASD  MOVERSE"))
            return "PALANCAS  MOVERSE Y APUNTAR  ·  R2  DISPARAR  ·  X  RECARGAR  ·  Y  USAR  ·  B  GOLPE  ·  L1-R1  ARMAS  ·  L3  CORRER  ·  A  SALTAR  ·  START  PAUSA";
        if (keyboardText.StartsWith("<b>WASD</b>"))
            return "<b>PALANCA IZQ.</b>: caminar  ·  <b>L3</b>: correr  ·  <b>A</b>: saltar  ·  <b>START</b>: pausa";
        if (keyboardText.StartsWith("<b>RATÓN</b>"))
            return "<b>PALANCA DER.</b>: apuntar con la mira   ·   <b>R2</b>: disparar\n<b>X</b>: recargar   ·   <b>Y</b>: usar   ·   <b>B</b>: golpe   ·   <b>L1/R1</b>: armas";
        return null;
    }
}

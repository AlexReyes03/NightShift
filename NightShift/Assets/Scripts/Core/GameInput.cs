using UnityEngine;
using UnityEngine.InputSystem;

// Lectura única de los controles del jugador: teclado y ratón, o un control de juego.
//   Palanca izq.: caminar   ·  L3: correr       ·  A: saltar
//   Palanca der.: apuntar   ·  R2: disparar     ·  L2: zoom del rifle
//   X: recargar  ·  Y: usar  ·  B: golpe  ·  L1 / R1: arma anterior / siguiente  ·  Start: pausa
// En los menús, el módulo de UI de Unity atiende la cruz, las palancas y A; B regresa (Pause_Menu y Menu_Title).
public static class GameInput
{
    // Grados por segundo con la palanca al tope y sensibilidad 1. El ratón no los usa: su delta ya es por cuadro.
    public const float StickYawSpeed = 200f;
    public const float StickPitchSpeed = 130f;
    public const float StickAimFactor = 0.6f;   // más lento con el zoom del rifle

    // Último dispositivo que usó el jugador: decide qué textos de controles se muestran.
    public static bool UsingGamepad { get; internal set; }

    static int ignoredFrame = -1;
    static Gamepad Pad => Gamepad.current;
    static Keyboard Kb => Keyboard.current;
    static Mouse Ms => Mouse.current;

    // La A y la B que cierran la pausa no deben contar además como salto o golpe.
    public static void IgnoreButtonsThisFrame() => ignoredFrame = Time.frameCount;

    static bool Tap(UnityEngine.InputSystem.Controls.ButtonControl button) =>
        button.wasPressedThisFrame && Time.frameCount != ignoredFrame;

    public static Vector2 Move
    {
        get
        {
            Vector2 input = Pad != null ? Pad.leftStick.ReadValue() : Vector2.zero;
            if (Kb != null)
            {
                if (Kb.wKey.isPressed || Kb.upArrowKey.isPressed) input.y += 1;
                if (Kb.sKey.isPressed || Kb.downArrowKey.isPressed) input.y -= 1;
                if (Kb.dKey.isPressed || Kb.rightArrowKey.isPressed) input.x += 1;
                if (Kb.aKey.isPressed || Kb.leftArrowKey.isPressed) input.x -= 1;
            }
            return Vector2.ClampMagnitude(input, 1f);
        }
    }

    // Grados que debe girar la mirada en este cuadro, antes de la sensibilidad del jugador.
    // La curva cuadrática da precisión con poco recorrido de la palanca.
    public static Vector2 StickLook(float deltaTime, bool aiming)
    {
        if (Pad == null) return Vector2.zero;
        Vector2 stick = Pad.rightStick.ReadValue();
        stick *= stick.magnitude;
        float factor = deltaTime * (aiming ? StickAimFactor : 1f);
        return new Vector2(stick.x * StickYawSpeed, stick.y * StickPitchSpeed) * factor;
    }

    public static Vector2 MouseDelta => Ms != null ? Ms.delta.ReadValue() : Vector2.zero;
    public static float MouseScroll => Ms != null ? Ms.scroll.ReadValue().y : 0f;

    public static bool SprintKey => Kb != null && Kb.leftShiftKey.isPressed;
    public static bool SprintStickPressed => Pad != null && Pad.leftStickButton.wasPressedThisFrame;
    public static bool Jump => (Kb != null && Kb.spaceKey.wasPressedThisFrame) || (Pad != null && Tap(Pad.buttonSouth));
    public static bool Aim => (Ms != null && Ms.rightButton.isPressed) || (Pad != null && Pad.leftTrigger.isPressed);
    public static bool FirePressed => (Ms != null && Ms.leftButton.wasPressedThisFrame) || (Pad != null && Pad.rightTrigger.wasPressedThisFrame);
    public static bool FireHeld => (Ms != null && Ms.leftButton.isPressed) || (Pad != null && Pad.rightTrigger.isPressed);
    public static bool Reload => (Kb != null && Kb.rKey.wasPressedThisFrame) || (Pad != null && Pad.buttonWest.wasPressedThisFrame);
    public static bool Melee => (Kb != null && Kb.vKey.wasPressedThisFrame) || (Pad != null && Tap(Pad.buttonEast));
    public static bool Interact => (Kb != null && Kb.eKey.wasPressedThisFrame) || (Pad != null && Pad.buttonNorth.wasPressedThisFrame);
    public static bool NextWeapon => Pad != null && Pad.rightShoulder.wasPressedThisFrame;
    public static bool PreviousWeapon => Pad != null && Pad.leftShoulder.wasPressedThisFrame;

    public static bool PauseToggle => (Kb != null && Kb.escapeKey.wasPressedThisFrame) || (Pad != null && Pad.startButton.wasPressedThisFrame);
    public static bool MenuBack => (Kb != null && Kb.escapeKey.wasPressedThisFrame) || (Pad != null && Pad.buttonEast.wasPressedThisFrame);
    public static bool PadBack => Pad != null && Pad.buttonEast.wasPressedThisFrame;

    // "[E] Abrir puerta" → "[Y] Abrir puerta" si se está jugando con control.
    public static string FormatPrompt(string prompt) =>
        UsingGamepad && !string.IsNullOrEmpty(prompt) ? prompt.Replace("[E]", "[Y]") : prompt;
}

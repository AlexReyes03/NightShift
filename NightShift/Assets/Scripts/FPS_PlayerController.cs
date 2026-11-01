using UnityEngine;
using UnityEngine.InputSystem;

// Jugador en primera persona: WASD para caminar, ratón para mirar,
// Shift para correr, Espacio para saltar.
[RequireComponent(typeof(CharacterController))]
public class FPS_PlayerController : MonoBehaviour
{
    [Header("Referencias")]
    public Transform cameraPivot;           // La Main Camera (hija de este objeto)

    [Header("Movimiento")]
    public float walkSpeed = 3.5f;
    public float sprintSpeed = 6f;
    public float jumpHeight = 1.0f;
    public float gravity = -19.6f;

    [Header("Cámara")]
    public float mouseSensitivity = 0.12f;  // grados por pixel de movimiento del ratón
    public float minPitch = -80f;
    public float maxPitch = 80f;

    CharacterController controller;
    float pitch;
    float verticalVelocity;

    // Pause_Menu lo apaga mientras el juego está en pausa.
    public static bool InputEnabled = true;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        if (!cameraPivot && Camera.main) cameraPivot = Camera.main.transform;
        InputEnabled = true;
    }

    void Start()
    {
        LockCursor(true);
        if (cameraPivot) pitch = NormalizeAngle(cameraPivot.localEulerAngles.x);
    }

    void Update()
    {
        var kb = Keyboard.current;
        var mouse = Mouse.current;
        if (kb == null || mouse == null) return;

        if (InputEnabled)
        {
            // --- Mirar ---
            // Sensibilidad base × multiplicador de Opciones; el eje Y se puede invertir.
            Vector2 delta = mouse.delta.ReadValue() * (mouseSensitivity * GameSettings.Sensitivity);
            if (GameSettings.InvertY) delta.y = -delta.y;
            transform.Rotate(0f, delta.x, 0f);
            pitch = Mathf.Clamp(pitch - delta.y, minPitch, maxPitch);
            if (cameraPivot) cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        // --- Caminar ---
        Vector2 input = Vector2.zero;
        if (InputEnabled)
        {
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) input.y += 1;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) input.y -= 1;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) input.x += 1;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) input.x -= 1;
        }
        input = Vector2.ClampMagnitude(input, 1f);

        float speed = kb.leftShiftKey.isPressed ? sprintSpeed : walkSpeed;
        Vector3 move = (transform.right * input.x + transform.forward * input.y) * speed;

        // --- Gravedad y salto ---
        if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
        if (InputEnabled && controller.isGrounded && kb.spaceKey.wasPressedThisFrame)
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
        verticalVelocity += gravity * Time.deltaTime;
        move.y = verticalVelocity;

        controller.Move(move * Time.deltaTime);
    }

    // Gira al jugador (yaw) y a la cámara (pitch) para mirar un punto del mundo.
    public void LookAt(Vector3 worldPoint)
    {
        Vector3 from = cameraPivot ? cameraPivot.position : transform.position;
        Vector3 dir = worldPoint - from;
        if (dir.sqrMagnitude < 0.0001f) return;
        float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        float flat = new Vector2(dir.x, dir.z).magnitude;
        pitch = Mathf.Clamp(-Mathf.Atan2(dir.y, flat) * Mathf.Rad2Deg, minPitch, maxPitch);
        if (cameraPivot) cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    public static void LockCursor(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    static float NormalizeAngle(float a) => a > 180f ? a - 360f : a;
}

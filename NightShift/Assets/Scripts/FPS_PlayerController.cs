using UnityEngine;
using UnityEngine.InputSystem;

// Jugador en primera persona (GDD §5 movimiento y §15 cámara):
//  - WASD para caminar (6 m/s), Shift para correr (9 m/s, no hacia atrás), Espacio para saltar, gravedad propia.
//  - Ratón para mirar: el cuerpo gira en horizontal y la cámara en vertical (límite ±85°).
//  - Cámara a 1.7 m, FOV 90°, near clip 0.05, head bob desactivable y zoom del rifle (FOV 75°) con clic derecho.
[RequireComponent(typeof(CharacterController))]
public class FPS_PlayerController : MonoBehaviour
{
    [Header("Referencias")]
    public Transform cameraPivot;           // la Main Camera (hija de este objeto)
    public CameraRecoil recoil;             // retroceso y sacudida (en la cámara)

    [Header("Movimiento (GDD §5)")]
    public float walkSpeed = 6f;
    public float sprintSpeed = 9f;
    public float jumpHeight = 1.0f;
    public float gravity = -19.6f;

    [Header("Cámara (GDD §15)")]
    public float cameraHeight = 1.7f;
    [Tooltip("FOV horizontal en grados (se convierte al vertical que usa Unity según la pantalla).")]
    public float fieldOfView = 90f;
    public float zoomFieldOfView = 75f;     // rifle con clic derecho
    public float zoomSpeed = 12f;
    public float nearClip = 0.05f;          // para que el arma en mano no se corte
    public float mouseSensitivity = 0.12f;  // grados por pixel de movimiento del ratón
    public float minPitch = -85f;
    public float maxPitch = 85f;

    [Header("Head bob (se apaga en Opciones)")]
    public float bobAmplitude = 0.035f;     // metros
    public float bobFrequency = 10f;        // velocidad del balanceo al caminar
    public float bobSprintMultiplier = 1.4f;

    // Pause_Menu lo apaga mientras el juego está en pausa.
    public static bool InputEnabled = true;

    // Estado para otros sistemas (retícula del HUD, sonidos de pasos...).
    public bool IsMoving { get; private set; }
    public bool IsSprinting { get; private set; }
    public bool IsAiming { get; private set; }

    CharacterController controller;
    Camera cam;
    float pitch;
    float verticalVelocity;
    float bobPhase;
    Vector3 bobOffset;
    float currentFov;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        if (!cameraPivot && Camera.main) cameraPivot = Camera.main.transform;
        if (cameraPivot)
        {
            cam = cameraPivot.GetComponent<Camera>();
            if (!recoil) recoil = cameraPivot.GetComponent<CameraRecoil>();
        }
        if (cam) cam.nearClipPlane = nearClip;
        currentFov = fieldOfView;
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

        if (InputEnabled) Look(mouse);
        Move(kb);
        // Al morir, la cámara la controla PlayerDeathCamera (si no, regresaría a estar de pie).
        if (!(PlayerHealth.Instance && PlayerHealth.Instance.IsDead)) UpdateCamera(mouse);
    }

    // --- Mirar ---
    // El delta del ratón ya es "pixeles en este frame", por eso no se multiplica por deltaTime.
    void Look(Mouse mouse)
    {
        Vector2 delta = mouse.delta.ReadValue() * (mouseSensitivity * GameSettings.Sensitivity);
        if (GameSettings.InvertY) delta.y = -delta.y;
        transform.Rotate(0f, delta.x, 0f);
        pitch = Mathf.Clamp(pitch - delta.y, minPitch, maxPitch);
    }

    // --- Caminar, correr, saltar y gravedad ---
    void Move(Keyboard kb)
    {
        Vector2 input = Vector2.zero;
        if (InputEnabled)
        {
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) input.y += 1;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) input.y -= 1;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) input.x += 1;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) input.x -= 1;
        }
        input = Vector2.ClampMagnitude(input, 1f);

        // GDD: no se puede correr hacia atrás (solo si se avanza hacia adelante).
        IsSprinting = InputEnabled && kb.leftShiftKey.isPressed && input.y > 0f;
        IsMoving = input.sqrMagnitude > 0.01f && controller.isGrounded;
        float speed = IsSprinting ? sprintSpeed : walkSpeed;
        Vector3 move = (transform.right * input.x + transform.forward * input.y) * speed;

        if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;  // pegado al suelo
        if (InputEnabled && controller.isGrounded && kb.spaceKey.wasPressedThisFrame)
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);              // v = √(2·g·h)
        verticalVelocity += gravity * Time.deltaTime;
        move.y = verticalVelocity;

        controller.Move(move * Time.deltaTime);
    }

    // --- Posición, rotación y FOV de la cámara ---
    void UpdateCamera(Mouse mouse)
    {
        if (!cameraPivot) return;
        float dt = Time.deltaTime;

        // Head bob: sube y baja dos veces por cada balanceo lateral (como los pasos).
        Vector3 targetBob = Vector3.zero;
        if (GameSettings.HeadBob && IsMoving)
        {
            float mult = IsSprinting ? bobSprintMultiplier : 1f;
            bobPhase += dt * bobFrequency * mult;
            float amp = bobAmplitude * mult;
            targetBob = new Vector3(Mathf.Cos(bobPhase * 0.5f) * amp * 0.5f, Mathf.Sin(bobPhase) * amp, 0f);
        }
        bobOffset = Vector3.Lerp(bobOffset, targetBob, 1f - Mathf.Exp(-10f * dt));
        cameraPivot.localPosition = new Vector3(0f, cameraHeight, 0f) + bobOffset;

        // Mirada del ratón + retroceso/sacudida de las armas.
        Quaternion kick = recoil ? recoil.Offset : Quaternion.identity;
        cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f) * kick;

        // Zoom: solo con el rifle equipado y manteniendo clic derecho.
        var weapons = WeaponManager.Instance;
        IsAiming = InputEnabled && mouse.rightButton.isPressed && weapons
                   && weapons.Current == WeaponType.Rifle && !weapons.IsSwitching;
        float targetFov = IsAiming ? zoomFieldOfView : fieldOfView;
        currentFov = Mathf.Lerp(currentFov, targetFov, 1f - Mathf.Exp(-zoomSpeed * dt));
        // El GDD da el FOV horizontal; Unity usa el vertical, que depende de la proporción de la pantalla.
        if (cam) cam.fieldOfView = Camera.HorizontalToVerticalFieldOfView(currentFov, cam.aspect);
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

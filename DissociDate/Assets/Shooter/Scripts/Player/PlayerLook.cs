using UnityEngine;
using UnityEngine.InputSystem;

// Fix #2: corre antes que PlayerMovement
[DefaultExecutionOrder(-10)]
public class PlayerLook : MonoBehaviour
{
    [Header("References")]
    public Camera playerCamera;

    [Tooltip("Opcional. Cámara de armas. Compartirá el mismo FOV que la principal.")]
    [SerializeField] private Camera weaponCamera;

    [Header("Look")]
    [Tooltip("Grados de rotación por unidad de input. Valores típicos: 0.08 – 0.25.")]
    public float sensitivity = 0.15f;

    [Tooltip("Tiempo de suavizado en SEGUNDOS. 0 = sin suavizado (recomendado para FPS).")]
    [Range(0f, 0.5f)]
    public float smoothingTime = 0f;

    [Tooltip("Invertir eje Y.")]
    public bool invertY = false;

    [Tooltip("Bloquear el cursor al iniciar y al recuperar foco.")]
    public bool lockCursorOnAwake = true;

    [Tooltip("Magnitud mínima de look para considerar que el jugador 'está mirando'.")]
    [SerializeField, Range(0f, 2f)]
    private float lookThreshold = 0.5f;

    [Header("Field of View")]
    [Tooltip("FOV base compartido por ambas cámaras.")]
    [SerializeField] private float Fov = 50f;

    // --- Look ---
    private Vector2 lookAngles;      // rotación acumulada en grados (pitch en y, yaw en x)
    private Vector2 smoothedDelta;   // delta filtrado por frame
    private Vector2 lookInput;       // input del frame (lo setea OnLook)

    // --- FOV ---
    private float currentFovValue;

    /// <summary>True si el input de este frame supera el umbral configurado.</summary>
    public bool IsLooking => lookInput.sqrMagnitude >= lookThreshold * lookThreshold;

    /// <summary>
    /// Delta de look aplicado a la cámara este frame, en GRADOS.
    /// Útil para Sway y otros sistemas que quieran acoplarse a la velocidad real de cámara
    /// (independiente de mouse/gamepad/remapeos/deadzones).
    /// </summary>
    public Vector2 LookDelta => smoothedDelta;

    /// <summary>Velocidad angular de cámara en grados/segundo.</summary>
    public Vector2 LookAngularVelocityDegPerSec =>
        Time.deltaTime > 1e-6f ? smoothedDelta / Time.deltaTime : Vector2.zero;

    /// <summary>API única de FOV: aplica el mismo valor a ambas cámaras.</summary>
    public float currentFov
    {
        get => currentFovValue;
        set
        {
            // Evita escribir fieldOfView cada frame cuando el FOV ya está estable.
            if (Mathf.Approximately(currentFovValue, value)) return;

            currentFovValue = value;
            if (playerCamera != null) playerCamera.fieldOfView = value;
            if (weaponCamera != null) weaponCamera.fieldOfView = value;
        }
    }

    private void Awake()
    {
        if (lockCursorOnAwake)
            Cursor.lockState = CursorLockMode.Locked;

        currentFov = Fov;
    }

    // Fix #3: si hacés Alt+Tab y volvés, el cursor queda re-bloqueado.
    private void OnApplicationFocus(bool hasFocus)
    {
        if (hasFocus && lockCursorOnAwake)
            Cursor.lockState = CursorLockMode.Locked;
    }

    // Único punto de entrada de look: mouse + gamepad por el mismo camino.
    public void OnLook(InputValue value)
    {
        lookInput = value.Get<Vector2>();
        if (invertY) lookInput.y = -lookInput.y;
    }

    private void Update()
    {
        HandleLook(lookInput);
    }

    private void HandleLook(Vector2 delta)
    {
        Vector2 targetVelocity = delta * sensitivity;

        if (smoothingTime > 0.0001f)
        {
            float t = 1f - Mathf.Exp(-Time.deltaTime / smoothingTime);
            smoothedDelta = Vector2.Lerp(smoothedDelta, targetVelocity, t);
        }
        else
        {
            smoothedDelta = targetVelocity;
        }

        lookAngles += smoothedDelta;
        lookAngles.y = Mathf.Clamp(lookAngles.y, -90f, 90f);

        if (playerCamera != null)
            playerCamera.transform.localRotation =
                Quaternion.AngleAxis(-lookAngles.y, Vector3.right);

        transform.localRotation = Quaternion.AngleAxis(lookAngles.x, Vector3.up);
    }
}
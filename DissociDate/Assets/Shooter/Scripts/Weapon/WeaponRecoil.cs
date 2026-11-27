using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Recoil + Sway del arma. Escucha el evento onGunShootingStart del
/// WeaponController (mismo patrón que GunGlowManager).
/// Requerido por WeaponController (ver RequireComponent allí).
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(WeaponController))]
public class WeaponRecoil : MonoBehaviour
{
    [Header("Recoil Feel")]
    [Tooltip("Cuánto retrocede el arma por unidad de recoilForce (local Z).")]
    [SerializeField] private float recoilKickbackScale = 0.02f;

    [Tooltip("Cuántos grados de pitch por unidad de recoilForce.")]
    [SerializeField] private float recoilPitchScale = 1f;

    [Tooltip("Aleatoriedad horizontal del recoil (grados por unidad de recoilForce).")]
    [SerializeField] private float recoilYawRandomness = 0.15f;

    [Tooltip("Velocidad de retorno del recoil a la posición de reposo.")]
    [SerializeField] private float recoilReturnSpeed = 12f;

    [Header("Sway (look)")]
    [Tooltip("Sensibilidad del sway al delta de mouse.")]
    [SerializeField] private float swayAmount = 0.02f;

    [Tooltip("Grados máximos de sway rotacional.")]
    [SerializeField] private float swayMaxRotation = 4f;

    [Tooltip("Desplazamiento máximo del sway posicional (unidades).")]
    [SerializeField] private float swayMaxPosition = 0.03f;

    [Tooltip("Velocidad de suavizado del sway.")]
    [SerializeField] private float swaySmoothing = 8f;

    [Tooltip("Velocidad de retorno del sway a reposo.")]
    [SerializeField] private float swayReturnSpeed = 6f;

    [Header("Idle Sway (respiración)")]
    [SerializeField] private bool enableIdleSway = true;
    [SerializeField] private float idleSwayPositionAmplitude = 0.003f;
    [SerializeField] private float idleSwayRotationAmplitude = 0.4f;
    [SerializeField] private float idleSwaySpeed = 1.5f;

    private WeaponController weaponController;

    private Vector3 baseLocalPosition;
    private Quaternion baseLocalRotation;

    // --- Recoil ---
    private Vector3 recoilPositionOffset;
    private float recoilPitch;
    private float recoilYaw;

    // --- Sway ---
    private Vector2 targetSway;
    private Vector2 smoothedSway;

    private void Awake()
    {
        weaponController = GetComponent<WeaponController>();
        baseLocalPosition = transform.localPosition;
        baseLocalRotation = transform.localRotation;
    }

    private void OnEnable()
    {
        // Reseteo ANTES de re-capturar (por si reactivan a mitad de un kick).
        recoilPositionOffset = Vector3.zero;
        recoilPitch = 0f;
        recoilYaw = 0f;
        targetSway = Vector2.zero;
        smoothedSway = Vector2.zero;
        transform.localPosition = baseLocalPosition;
        transform.localRotation = baseLocalRotation;

        if (weaponController != null)
            weaponController.onGunShootingStart += OnGunShootingStart;
    }

    private void OnDisable()
    {
        if (weaponController != null)
            weaponController.onGunShootingStart -= OnGunShootingStart;
    }

    // Escucha el disparo, igual que GunGlowManager.
    private void OnGunShootingStart()
    {
        float force = weaponController != null && weaponController.weapon != null
            ? weaponController.weapon.recoilForce
            : 1f;

        recoilPositionOffset -= Vector3.forward * (force * recoilKickbackScale);
        recoilPitch -= force * recoilPitchScale;
        recoilYaw += Random.Range(-force, force) * recoilYawRandomness;
    }

    private void LateUpdate()
    {
        float dt = Time.deltaTime;
        UpdateRecoil(dt);
        UpdateSway(dt);
        ApplyTransform();
    }

    private void UpdateRecoil(float dt)
    {
        float t = 1f - Mathf.Exp(-recoilReturnSpeed * dt);
        recoilPositionOffset = Vector3.Lerp(recoilPositionOffset, Vector3.zero, t);
        recoilPitch = Mathf.Lerp(recoilPitch, 0f, t);
        recoilYaw = Mathf.Lerp(recoilYaw, 0f, t);
    }

    private void UpdateSway(float dt)
    {
        // Input de mouse → target de sway (clamp a 1).
        if (Mouse.current != null)
        {
            Vector2 delta = Mouse.current.delta.ReadValue() * swayAmount;
            targetSway += delta;
            targetSway = Vector2.ClampMagnitude(targetSway, 1f);
        }

        // Retorno a reposo (framerate independent).
        float tReturn = 1f - Mathf.Exp(-swayReturnSpeed * dt);
        targetSway = Vector2.Lerp(targetSway, Vector2.zero, tReturn);

        // Suavizado del valor mostrado.
        float tSmooth = 1f - Mathf.Exp(-swaySmoothing * dt);
        smoothedSway = Vector2.Lerp(smoothedSway, targetSway, tSmooth);
    }

    private void ApplyTransform()
    {
        // Sway posicional (opuesto al movimiento de vista).
        Vector3 swayPosition = new Vector3(
            -smoothedSway.x * swayMaxPosition,
            -smoothedSway.y * swayMaxPosition,
            0f);

        // Sway rotacional.
        float swayRotX = smoothedSway.y * swayMaxRotation;
        float swayRotY = -smoothedSway.x * swayMaxRotation;

        // Idle breathing (senoidal, sin estado).
        if (enableIdleSway)
        {
            float time = Time.time * idleSwaySpeed;
            swayPosition.x += Mathf.Cos(time * 0.5f) * idleSwayPositionAmplitude;
            swayPosition.y += Mathf.Sin(time) * idleSwayPositionAmplitude;
            swayRotX += Mathf.Sin(time * 0.5f) * idleSwayRotationAmplitude;
            swayRotY += Mathf.Cos(time * 0.7f) * idleSwayRotationAmplitude;
        }

        transform.localPosition = baseLocalPosition + recoilPositionOffset + swayPosition;
        transform.localRotation = baseLocalRotation * Quaternion.Euler(
            recoilPitch + swayRotX,
            recoilYaw + swayRotY,
            0f);
    }
}
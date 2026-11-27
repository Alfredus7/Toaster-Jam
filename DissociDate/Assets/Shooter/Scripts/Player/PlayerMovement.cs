using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(PlayerInput))]
public class PlayerMovement : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerLook playerLook;

    [Header("General")]
    public float gravityScale = -20f;

    [Header("Movement")]
    [Tooltip("Velocidad base: caminar = baseSpeed, correr = baseSpeed * RunMultiplier.")]
    public float baseSpeed = 5f;
    [SerializeField] float groundAcceleration = 80f;
    [SerializeField] float airAcceleration = 20f;
    [SerializeField] float momentumDeceleration = 25f;

    // Correr es el doble de caminar. Cambia este valor aquí si quieres otra proporción.
    private const float RunMultiplier = 2f;

    // Propiedades derivadas (no aparecen en el Inspector)
    public float walkSpeed => baseSpeed;
    public float runSpeed => baseSpeed * RunMultiplier;

    [Header("Jump")]
    public float jumpHeight = 2f;
    [SerializeField, Range(0f, 1f)] float jumpCutMultiplier = 0.5f;
    [SerializeField] float coyoteTime = 0.1f;
    [SerializeField] float jumpBufferTime = 0.1f;

    [Header("Dash")]
    public float dashSpeed = 30f;
    public float dashDuration = 0.2f;
    public int maxDashCharges = 3;
    public float dashRechargeTime = 1.2f;
    [SerializeField, Range(0f, 1f)] float dashExitSpeedMultiplier = 0.7f;
    [Tooltip("Si está activo, el dash ignora la gravedad y vuela horizontal.")]
    [SerializeField] private bool disableGravityDuringDash = true;

    [Header("Dash FOV")]
    [SerializeField] private float dashFovIncrease = 10f;
    [SerializeField] private float fovEnterTime = 0.06f;
    [SerializeField] private float fovExitTime = 0.18f;

    public int CurrentDashCharges => currentDashCharges;
    public int MaxDashCharges => maxDashCharges;
    public event System.Action<int, int> DashChargesChanged;

    private CharacterController characterController;

    // Input
    private Vector2 moveVector;
    private bool isSprinting;

    // Movement
    private Vector3 horizontalVelocity;
    private float verticalVelocity;
    private bool isJumping;

    // Timers
    private float coyoteTimer;
    private float jumpBufferTimer;
    private float momentumTimer;

    // Dash
    private bool isDashing;
    private int currentDashCharges;
    private int queuedRecharges;
    private float nextRechargeTime;

    // FOV
    private float baseFov, currentFov, targetFov, fovVelocity;

    private bool lastIsMoving;

    // Estado para UI (evento)
    private MovementState lastMovementState = MovementState.Idle;

    private float CurrentSpeed => isSprinting ? runSpeed : walkSpeed;

    public Vector3 Velocity => characterController != null
        ? characterController.velocity
        : Vector3.zero;

    public MovementState State
    {
        get
        {
            if (isDashing) return MovementState.Dashing;
            float horizSpeed = new Vector3(horizontalVelocity.x, 0f, horizontalVelocity.z).magnitude;
            if (horizSpeed < 0.1f) return MovementState.Idle;
            if (characterController == null || !characterController.isGrounded)
                return MovementState.Airborne;
            return isSprinting ? MovementState.Sprinting : MovementState.Walking;
        }
    }

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        currentDashCharges = maxDashCharges;
    }

    private void Start()
    {
        DashChargesChanged?.Invoke(currentDashCharges, maxDashCharges);
        if (playerLook != null)
            baseFov = currentFov = targetFov = playerLook.currentFov;

        // Emitimos el estado inicial para que cualquier UI arranque sincronizada.
        lastMovementState = State;
        EventManager.current?.PlayerStateChangedEvent.Invoke(lastMovementState);
    }

    private void Update()
    {
        UpdateTimers();
        UpdateFov();
        Move();
        UpdateMovementState();
        CheckMovement();
    }

    // ==========================================
    // INPUT
    // ==========================================
    public void OnMove(InputValue v) => moveVector = v.Get<Vector2>();
    public void OnSprint(InputValue v) => isSprinting = v.isPressed;

    public void OnJump(InputValue v)
    {
        if (v.isPressed)
        {
            jumpBufferTimer = jumpBufferTime;
        }
        else if (isJumping && verticalVelocity > 0f)
        {
            verticalVelocity *= jumpCutMultiplier;
            isJumping = false;
        }
    }

    public void OnDash(InputValue v)
    {
        if (v.isPressed && currentDashCharges > 0 && !isDashing)
            StartCoroutine(PerformDash());
    }

    // ==========================================
    // TIMERS
    // ==========================================
    private void UpdateTimers()
    {
        coyoteTimer = characterController.isGrounded
            ? coyoteTime
            : coyoteTimer - Time.deltaTime;

        if (jumpBufferTimer > 0f) jumpBufferTimer -= Time.deltaTime;
        if (momentumTimer > 0f) momentumTimer -= Time.deltaTime;

        if (!isDashing && queuedRecharges > 0 && Time.time >= nextRechargeTime)
        {
            queuedRecharges--;
            currentDashCharges = Mathf.Min(currentDashCharges + 1, maxDashCharges);
            nextRechargeTime = Time.time + dashRechargeTime;
            DashChargesChanged?.Invoke(currentDashCharges, maxDashCharges);
        }
    }

    // ==========================================
    // FOV
    // ==========================================
    private void UpdateFov()
    {
        if (playerLook == null) return;
        float smoothTime = targetFov >= currentFov ? fovEnterTime : fovExitTime;
        currentFov = Mathf.SmoothDamp(currentFov, targetFov, ref fovVelocity, smoothTime);
        playerLook.currentFov = currentFov;
    }

    // ==========================================
    // MOVIMIENTO
    // ==========================================
    private void Move()
    {
        bool grounded = characterController.isGrounded;

        if (isDashing && disableGravityDuringDash)
        {
            verticalVelocity = 0f;
        }
        else
        {
            Vector3 targetHoriz = transform.TransformDirection(GetInputDirection()) * CurrentSpeed;

            float accel;
            if (!grounded)
            {
                accel = airAcceleration;
            }
            else
            {
                float targetMag = targetHoriz.magnitude;
                float threshold = targetMag + 0.5f;

                accel = (momentumTimer > 0f ||
                         horizontalVelocity.sqrMagnitude > threshold * threshold)
                    ? momentumDeceleration
                    : groundAcceleration;
            }

            horizontalVelocity = Vector3.MoveTowards(
                horizontalVelocity, targetHoriz, accel * Time.deltaTime);

            if (jumpBufferTimer > 0f && coyoteTimer > 0f && !isJumping)
            {
                verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravityScale);
                isJumping = true;
                jumpBufferTimer = 0f;
                coyoteTimer = 0f;
            }

            if (grounded && verticalVelocity < 0f)
                verticalVelocity = -2f;
            verticalVelocity += gravityScale * Time.deltaTime;
            if (verticalVelocity <= 0f) isJumping = false;
        }

        characterController.Move(
            new Vector3(horizontalVelocity.x, verticalVelocity, horizontalVelocity.z) * Time.deltaTime);
    }

    private Vector3 GetInputDirection()
    {
        Vector3 dir = new Vector3(moveVector.x, 0f, moveVector.y);
        return Vector3.ClampMagnitude(dir, 1f);
    }

    // ==========================================
    // DASH
    // ==========================================
    private IEnumerator PerformDash()
    {
        isDashing = true;
        currentDashCharges--;
        DashChargesChanged?.Invoke(currentDashCharges, maxDashCharges);

        if (playerLook != null) targetFov = baseFov + dashFovIncrease;

        queuedRecharges++;
        if (queuedRecharges == 1) nextRechargeTime = Time.time + dashRechargeTime;

        horizontalVelocity = transform.forward * dashSpeed;

        yield return new WaitForSeconds(dashDuration);

        isDashing = false;
        momentumTimer = 0.15f;
        horizontalVelocity *= dashExitSpeedMultiplier;

        if (playerLook != null) targetFov = baseFov;
    }

    // ==========================================
    // ESTADO → EVENTO
    // ==========================================
    private void UpdateMovementState()
    {
        MovementState state = State;
        if (state == lastMovementState) return;

        lastMovementState = state;
        EventManager.current?.PlayerStateChangedEvent.Invoke(state);
    }

    public void CheckMovement()
    {
        bool looking = playerLook != null && playerLook.IsLooking;
        bool moving = looking || moveVector.sqrMagnitude > 0.01f;

        if (moving == lastIsMoving) return;
        lastIsMoving = moving;
        EventManager.current?.PlayerMovementEvent.Invoke(moving);
    }
}

public enum MovementState
{
    Idle,
    Walking,
    Sprinting,
    Airborne,
    Dashing
}
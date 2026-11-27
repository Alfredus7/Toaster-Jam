using UnityEngine;

public class Crosshair_UI : MonoBehaviour
{
    [Header("Tamaños por estado (sizeDelta en píxeles)")]
    public float idleSize     = 40f;
    public float walkSize     = 60f;
    public float sprintSize   = 90f;
    public float airborneSize = 80f;
    public float dashSize     = 140f;

    [Header("Velocidad de transición")]
    [Tooltip("Cuánto más rápido abre que cierra. 1 = misma velocidad. 2.5 = abre 2.5x más rápido.")]
    [Range(1f, 8f)] public float expandSpeedMultiplier = 2.5f;

    [Tooltip("Velocidad base (1/seg) de la interpolación exponencial. 8 ≈ converge en ~0.4s.")]
    [Range(0.5f, 30f)] public float baseSpeed = 8f;

    private RectTransform crosshairRT;
    private float currentSize;
    private float targetSize;

    private void Awake()
    {
        crosshairRT = GetComponent<RectTransform>();
        currentSize = idleSize;
        targetSize = idleSize;
        crosshairRT.sizeDelta = new Vector2(currentSize, currentSize);
    }

    private void OnEnable()
    {
        if (EventManager.current == null)
        {
            Debug.LogError("[Crosshair_UI] No hay EventManager en la escena.", this);
            return;
        }
        EventManager.current.PlayerStateChangedEvent.AddListener(OnPlayerStateChanged);
    }

    private void OnDisable()
    {
        if (EventManager.current == null) return;
        EventManager.current.PlayerStateChangedEvent.RemoveListener(OnPlayerStateChanged);
    }

    // El evento solo fija el TAMAÑO OBJETIVO. La interpolación la hace Update().
    private void OnPlayerStateChanged(MovementState state)
    {
        targetSize = GetSizeForState(state);
    }

    private float GetSizeForState(MovementState state)
    {
        switch (state)
        {
            case MovementState.Dashing:   return dashSize;
            case MovementState.Sprinting: return sprintSize;
            case MovementState.Airborne:  return airborneSize;
            case MovementState.Walking:   return walkSize;
            case MovementState.Idle:      return idleSize;
            default:                      return idleSize;
        }
    }

    private void Update()
    {
        // Abre rápido, cierra lento → feedback de "perdí precisión YA, recupero despacio".
        float speed = targetSize > currentSize ? baseSpeed * expandSpeedMultiplier : baseSpeed;

        // Interpolación exponencial frame-rate independent.
        currentSize = Mathf.Lerp(currentSize, targetSize, 1f - Mathf.Exp(-speed * Time.deltaTime));

        crosshairRT.sizeDelta = new Vector2(currentSize, currentSize);
    }
}
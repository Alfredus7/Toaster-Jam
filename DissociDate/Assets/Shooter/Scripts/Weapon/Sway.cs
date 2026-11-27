using UnityEngine;

public class Sway : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Se auto-detecta en el padre si está vacío.")]
    [SerializeField] private PlayerLook playerLook;

    [Header("Sway Settings")]
    [Tooltip("Intensidad del balanceo. Unidades: grados por (grado/seg de giro de cámara). Rango típico: 0.005 – 0.03.")]
    [SerializeField] private float swayStrength = 0.015f;

    [Tooltip("Máximo ángulo de desvío (grados). Evita que se dispare con movimientos bruscos.")]
    [SerializeField] private float maxSway = 2f;

    [Tooltip("Qué tan rápido vuelve a su sitio. Más alto = más ágil/seco.")]
    [SerializeField] private float smooth = 12f;

    private Quaternion origin;
    private Vector2 swayOffset;

    private void Awake()
    {
        if (playerLook == null)
            playerLook = GetComponentInParent<PlayerLook>();

        origin = transform.localRotation;
    }

    private void Update()
    {
        if (playerLook == null) return;

        // 1) Velocidad angular real de cámara (deg/sec). Device-agnostic:
        //    respeta gamepad, remapeos, deadzones y sensibilidades.
        Vector2 velocity = playerLook.LookAngularVelocityDegPerSec;

        // 2) Objetivo: proporcional a la velocidad, con tope
        Vector2 target = Vector2.ClampMagnitude(velocity * swayStrength, maxSway);

        // 3) Suavizado framerate-independent
        float t = 1f - Mathf.Exp(-smooth * Time.deltaTime);
        swayOffset = Vector2.Lerp(swayOffset, target, t);

        // 4) Aplicar rotación sobre el origen
        transform.localRotation = origin
            * Quaternion.AngleAxis(-swayOffset.x, Vector3.up)
            * Quaternion.AngleAxis(swayOffset.y, Vector3.right);
    }

    /// <summary>Por si re-parentás el arma o reseteás la pose.</summary>
    public void ResetOrigin() => origin = transform.localRotation;
}
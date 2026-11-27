using UnityEngine;

[DisallowMultipleComponent]
public class ItemFloatSpin : MonoBehaviour
{
    [Header("Bob (sube/baja)")]
    [SerializeField] private bool bob = true;
    [SerializeField] private float bobAmplitude = 0.15f;
    [Tooltip("Ciclos completos por segundo. 1 = un ciclo por segundo.")]
    [SerializeField] private float bobFrequency = 1f;
    [Tooltip("Eje LOCAL de oscilación.")]
    [SerializeField] private Vector3 bobAxis = Vector3.up;

    [Header("Spin (rotación 360)")]
    [SerializeField] private bool spin = true;
    [Tooltip("Grados por segundo. 90 = una vuelta cada 4 segundos.")]
    [SerializeField] private float spinDegreesPerSec = 90f;
    [Tooltip("Eje LOCAL de rotación. X por defecto (Doom-style).")]
    [SerializeField] private Vector3 spinAxis = Vector3.right;
    private bool randomPhase = true;

    private Vector3 startLocalPos;
    private Quaternion startLocalRot;
    private float phase;

    private void Awake()
    {
        startLocalPos = transform.localPosition;
        startLocalRot = transform.localRotation;
    }

    private void OnEnable()
    {
        // Re-randomiza en cada enable (pool-friendly).
        phase = randomPhase ? Random.value * Mathf.PI * 2f : 0f;
    }

    private void Update()
    {
        float t = Time.time + phase;

        if (bob)
        {
            float offset = Mathf.Sin(t * bobFrequency * Mathf.PI * 2f) * bobAmplitude;
            transform.localPosition = startLocalPos + bobAxis.normalized * offset;
        }

        if (spin)
        {
            float angle = Mathf.Repeat(t * spinDegreesPerSec, 360f);
            transform.localRotation = startLocalRot * Quaternion.AngleAxis(angle, spinAxis.normalized);
        }
    }
}
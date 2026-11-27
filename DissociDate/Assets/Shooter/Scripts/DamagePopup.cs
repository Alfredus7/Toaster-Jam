using TMPro;
using UnityEngine;

public class DamagePopup : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] TMP_Text textMesh;

    [Header("Movimiento")]
    [SerializeField] float lifetime = 1f;
    [SerializeField] float riseSpeed = 1.5f;
    [SerializeField] float horizontalJitter = 0.35f;

    [Header("Animación (curvas 0→1)")]
    [SerializeField] AnimationCurve scaleCurve = AnimationCurve.EaseInOut(0f, 0.4f, 0.2f, 1f);
    [SerializeField] AnimationCurve fadeCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);

    [Header("Colores")]
    [SerializeField] Color normalColor = Color.white;
    [SerializeField] Color critColor = new Color(1f, 0.35f, 0.1f);

    [Header("Anti-Solape (acumulación)")]
    [SerializeField] float pulseScale = 1.25f;
    [SerializeField] float pulseDuration = 0.1f;

    float timer;
    float totalLifetime;
    Vector3 moveDir;
    Transform camTransform;

    float accumulatedDamage;
    bool accumulatedCrit;
    float pulseTimer;
    bool initialized;

    public bool IsAlive => initialized && timer < totalLifetime;

    void Awake()
    {
        // Auto-resolver el TMP_Text si no se asignó en el inspector
        if (textMesh == null) textMesh = GetComponent<TMP_Text>();
        if (textMesh == null) textMesh = GetComponentInChildren<TMP_Text>();

        camTransform = Camera.main != null ? Camera.main.transform : null;
    }

    public void Setup(float amount, bool isCrit = false)
    {
        timer = 0f;
        initialized = true;
        pulseTimer = 0f;  // reset (importante si se reutiliza con pooling)

        totalLifetime = lifetime * Random.Range(0.85f, 1.15f);

        float jx = Random.Range(-horizontalJitter, horizontalJitter);
        float jz = Random.Range(-horizontalJitter, horizontalJitter);
        float rise = riseSpeed * Random.Range(0.8f, 1.2f);
        moveDir = new Vector3(jx, rise, jz);

        accumulatedDamage = amount;
        accumulatedCrit = isCrit;

        // Alpha inicial: si hay curva de fade usamos su valor en t=0;
        // si no, el alpha por defecto del color de texto.
        float initialAlpha = (fadeCurve != null && fadeCurve.length > 0)
            ? fadeCurve.Evaluate(0f)
            : (accumulatedCrit ? critColor.a : normalColor.a);

        RefreshText(alphaToApply: initialAlpha);
    }

    public void AddDamage(float amount, bool isCrit)
    {
        if (!initialized) return;
        accumulatedDamage += amount;
        accumulatedCrit |= isCrit;
        pulseTimer = pulseDuration;
        RefreshText(alphaToApply: textMesh != null ? textMesh.color.a : 1f);
    }

    /// <summary>
    /// Reescribe texto y color. Si <paramref name="alphaToApply"/> es &gt;= 0,
    /// se usa ese alpha; si es &lt; 0, se preserva el alpha actual del textMesh.
    /// Una sola escritura a textMesh.color por llamada.
    /// </summary>
    void RefreshText(float alphaToApply = -1f)
    {
        if (textMesh == null) return;

        textMesh.text = Mathf.RoundToInt(accumulatedDamage).ToString();

        Color c = accumulatedCrit ? critColor : normalColor;
        c.a = alphaToApply >= 0f ? alphaToApply : textMesh.color.a;
        textMesh.color = c;
    }

    void LateUpdate()
    {
        if (!initialized) return;   // popup sin Setup no hace nada

        timer += Time.deltaTime;
        float t = timer / totalLifetime;
        if (t >= 1f) { Destroy(gameObject); return; }

        // Movimiento
        transform.position += moveDir * Time.deltaTime;

        // Billboard.
        // Nota: TMP se lee desde el -Z local; por eso el forward apunta
        // en la dirección popup→cámara invertida (patrón estándar TMP).
        // Si alguna vez ves texto espejado, este es el primer sospechoso.
        if (camTransform != null)
        {
            transform.rotation = Quaternion.LookRotation(transform.position - camTransform.position);
        }
        else
        {
            // Fallback: si el popup se instanciő antes de que Camera.main exista,
            // intentamos resolverla una vez (barato, solo cuando es null).
            camTransform = Camera.main != null ? Camera.main.transform : null;
        }

        // Escala base
        float scale = 1f;
        if (scaleCurve != null && scaleCurve.length > 0)
            scale = scaleCurve.Evaluate(t);

        // Pulso al acumular
        if (pulseTimer > 0f)
        {
            pulseTimer -= Time.deltaTime;
            float pt = Mathf.Clamp01(1f - (pulseTimer / pulseDuration));
            scale *= 1f + (pulseScale - 1f) * Mathf.Sin(pt * Mathf.PI);
        }
        transform.localScale = Vector3.one * scale;

        // Fade
        if (textMesh != null && fadeCurve != null && fadeCurve.length > 0)
        {
            var c = textMesh.color;
            c.a = fadeCurve.Evaluate(t);
            textMesh.color = c;
        }
    }
}
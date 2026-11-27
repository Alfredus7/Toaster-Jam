using UnityEngine;
using UnityEngine.Events;

[DisallowMultipleComponent]
public class EnemyHealth : MonoBehaviour, IDamageable
{
    [Header("Vida")]
    [Tooltip("Vida máxima")]
    [SerializeField] float maxHealth = 50f;
    [SerializeField] bool destroyOnDeath = true;

    [Header("Crítico")]
    [Range(0f, 1f)]
    [Tooltip("Probabilidad (0-1) de que un impacto sea crítico")]
    public float criticalChance = 0.15f;
    [Tooltip("Multiplicador aplicado cuando el impacto es crítico")]
    public float criticalMultiplier = 2f;

    [Header("Multiplicador de daño recibido")]
    public float damageMultiplier = 1f;

    [Header("Damage Feedback")]
    [SerializeField] GameObject damagePopupPrefab;
    [SerializeField] float popupVerticalOffset = 1.5f;
    [Tooltip("Radio del offset aleatorio para separar popups que nacen juntos")]
    [SerializeField] float popupSpawnRadius = 0.35f;
    [Tooltip("Ventana de tiempo para acumular golpes rápidos")]
    [SerializeField] float accumulateWindow = 0.15f;

    [Header("Muerte")]
    [SerializeField] GameObject deathEffectPrefab;
    [SerializeField] float deathFxLifetime = 2f;
    [SerializeField] UnityEvent onDeath;

    [Header("Estado")]
    [SerializeField] bool startInvincible = false;

    // ---- IDamageable ----
    public float Vida => currentHealth;
    public bool IsDead => m_IsDead;

    // ---- Compatibilidad con nombres anteriores ----
    public float currentHealth { get; private set; }
    public float CurrentHealth => currentHealth;
    public float MaxHealth => maxHealth;
    public bool IsAlive => !m_IsDead && currentHealth > 0f;
    public bool invincible { get; set; }

    /// <summary>Se dispara justo antes de destruir/desactivar al enemigo (lo usa PlayerUIManager).</summary>
    public event System.Action<EnemyHealth> Died;

    bool m_IsDead;
    DamagePopup activePopup;
    float popupSpawnTime = -999f;

    void Awake()
    {
        currentHealth = maxHealth;
        invincible = startInvincible;
    }

    // ---- Punto de entrada genérico (multiplicador + crítico) ----
    public void InflictDamage(float damage, GameObject damageSource, Vector3? hitPoint = null)
    {
        // Guard temprano: evita tirar Random y calcular crítico para un enemigo
        // ya muerto o invencible.
        if (m_IsDead || invincible) return;

        float totalDamage = damage * damageMultiplier;
        bool isCrit = false;

        if (criticalChance > 0f && Random.value < criticalChance)
        {
            isCrit = true;
            totalDamage *= criticalMultiplier;
        }

        TakeDamage(totalDamage, damageSource, isCrit, hitPoint);
    }

    // ---- Punto de entrada "preciso" (crit ya resuelto) ----
    public void TakeDamage(float damage, GameObject damageSource,
                           bool isCrit = false, Vector3? hitPoint = null)
    {
        if (invincible || m_IsDead) return;

        currentHealth = Mathf.Clamp(currentHealth - damage, 0f, maxHealth);

        SpawnDamagePopup(damage, isCrit, hitPoint);

        if (EventManager.current != null)
            EventManager.current.DamageEnemyEvent.Invoke(currentHealth <= 0f);

        if (currentHealth <= 0f) HandleDeath();
    }

    void SpawnDamagePopup(float damage, bool isCrit, Vector3? hitPoint)
    {
        if (damagePopupPrefab == null) return;

        // Acumula golpes rápidos en el mismo popup
        if (activePopup != null
            && activePopup.IsAlive
            && Time.time - popupSpawnTime < accumulateWindow)
        {
            activePopup.AddDamage(damage, isCrit);
            return;
        }

        Vector3 basePos = hitPoint ?? (transform.position + Vector3.up * popupVerticalOffset);

        Vector3 randomOff = Random.insideUnitSphere * popupSpawnRadius;
        randomOff.y = Mathf.Abs(randomOff.y);

        GameObject popupObj = Instantiate(damagePopupPrefab, basePos + randomOff, Quaternion.identity);

        activePopup = popupObj.GetComponent<DamagePopup>();
        popupSpawnTime = Time.time;

        if (activePopup != null)
            activePopup.Setup(damage, isCrit);
    }

    public void Kill()
    {
        if (m_IsDead) return;
        currentHealth = 0f;

        if (EventManager.current != null)
            EventManager.current.DamageEnemyEvent.Invoke(true);

        HandleDeath();
    }

    void HandleDeath()
    {
        // Evita doble ejecución (Kill + TakeDamage, o daño que excede la vida).
        if (m_IsDead) return;
        m_IsDead = true;

        Died?.Invoke(this);   // antes de destruir/desactivar
        onDeath?.Invoke();

        if (deathEffectPrefab != null)
        {
            GameObject fx = Instantiate(deathEffectPrefab, transform.position, Quaternion.identity);
            Destroy(fx, deathFxLifetime);
        }

        if (destroyOnDeath)
        {
            Destroy(gameObject);
        }
        else
        {
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
            enabled = false;
        }
    }
}
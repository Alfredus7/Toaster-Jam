using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(Collider))]
public class Projectile : MonoBehaviour
{
    [Header("Impacto")]
    [SerializeField] private float impactLifetime = 2f;
    [SerializeField, Tooltip("Separación del VFX respecto a paredes/superficies (hacia afuera, siguiendo la normal).")]
    private float impactSurfaceOffset = 0.1f;
    [SerializeField, Tooltip("Separación del VFX en objetivos con IDamageable. Retrocede por la trayectoria del proyectil para que no quede dentro del collider.")]
    private float impactEntityOffset = 0.35f;

    [Header("Debug")]
    [SerializeField] private bool debugLogs = false;

    // Datos copiados de IWeaponStats al inicializar
    private Vector3 direction;
    private float speed;
    private float damage;
    private GameObject owner;
    private LayerMask hittableLayers;
    private GameObject impactPrefab;

    private Rigidbody rb;
    private bool hasHit;
    private bool initialized;
    private Vector3 previousPosition;
    private Vector3 inheritedVelocity;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        GetComponent<Collider>().isTrigger = true;

        if (debugLogs) Debug.Log($"[Projectile] Awake en {name}");
    }

    // ==========================================
    // INICIALIZACIÓN (jugador y enemigos usan la misma)
    // ==========================================

    /// <summary>
    /// Inicializa el proyectil con las stats de quien dispara (Weapon, RangedEnemy...).
    /// </summary>
    public void Initialize(IProjectileStats stats, Vector3 dir, GameObject owner,
                           Vector3 inheritedVelocity = default)
    {
        direction = dir.sqrMagnitude > 0.0001f ? dir.normalized : transform.forward;
        speed = stats.ProjectileSpeed;
        damage = stats.Damage;
        hittableLayers = stats.HittableLayers;
        impactPrefab = stats.ImpactPrefab;

        this.owner = owner;
        this.inheritedVelocity = inheritedVelocity;

        rb.isKinematic = true;
        rb.useGravity = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

        transform.rotation = Quaternion.LookRotation(direction);
        previousPosition = rb.position;
        initialized = true;

        Destroy(gameObject, stats.ProjectileLifetime);

        if (debugLogs)
            Debug.Log($"[Projectile] Init: dir={direction}, speed={speed}, dmg={damage}, owner={(owner != null ? owner.name : "null")}");
    }

    // ==========================================
    // MOVIMIENTO
    // ==========================================

    private void FixedUpdate()
    {
        if (hasHit || !initialized) return;

        previousPosition = rb.position;
        Vector3 velocity = direction * speed + inheritedVelocity;
        rb.MovePosition(rb.position + velocity * Time.fixedDeltaTime);
    }

    // ==========================================
    // IMPACTO
    // ==========================================

    private void OnTriggerEnter(Collider other)
    {
        if (hasHit || !initialized) return;

        if (owner != null &&
            (other.gameObject == owner || other.transform.IsChildOf(owner.transform)))
        {
            if (debugLogs) Debug.Log($"[Projectile] ignorando al dueño ({other.name})");
            return;
        }

        if (((1 << other.gameObject.layer) & hittableLayers) == 0)
            return;

        if (debugLogs)
            Debug.Log($"[Projectile] impactó '{other.name}' (capa: {LayerMask.LayerToName(other.gameObject.layer)})");

        hasHit = true;
        HandleHit(other);
    }

    private void HandleHit(Collider other)
    {
        Vector3 point;
        Vector3 normal;

        Vector3 displacement = transform.position - previousPosition;
        float distance = displacement.magnitude;

        // Punto real de entrada: raycast desde el frame anterior
        if (distance > 0.0001f &&
            Physics.Raycast(
                previousPosition,
                displacement.normalized,
                out RaycastHit hit,
                distance + 0.05f,
                hittableLayers,
                QueryTriggerInteraction.Collide))
        {
            point = hit.point;
            normal = hit.normal;
        }
        else
        {
            // ClosestPoint no funciona con MeshCollider no convexo.
            point = (other is MeshCollider mc && !mc.convex)
                ? transform.position
                : other.ClosestPoint(previousPosition);

            normal = (previousPosition - point).normalized;
            if (normal.sqrMagnitude < 0.0001f) normal = -direction;
        }

        IDamageable damageable = other.GetComponentInParent<IDamageable>();

        SpawnImpact(point, normal, damageable != null);

        if (damageable != null && !damageable.IsDead)
            damageable.InflictDamage(damage, owner, point);

        Destroy(gameObject);
    }

    private void SpawnImpact(Vector3 point, Vector3 normal, bool hitEntity)
    {
        if (impactPrefab == null) return;

        Vector3 spawnPos = hitEntity
            // Objetivos: retrocede por la trayectoria, queda siempre por fuera del collider.
            ? point - direction * impactEntityOffset
            // Paredes: hacia afuera de la superficie, siguiendo la normal.
            : point + normal * impactSurfaceOffset;

        GameObject fx = Instantiate(
            impactPrefab,
            spawnPos,
            Quaternion.LookRotation(normal));

        Destroy(fx, impactLifetime);
    }
}
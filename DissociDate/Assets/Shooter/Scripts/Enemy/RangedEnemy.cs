using UnityEngine;

/// <summary>
/// Enemigo a distancia. Los stats comunes (FireRange, FireRate, Damage, proyectil...)
/// vienen de EnemyBase; aquí solo hay lo propio del tirador.
/// </summary>
public class RangedEnemy : EnemyBase, IProjectileStats
{
    [Header("Tirador")]
    [SerializeField] float minShootRange = 4f;
    [Tooltip("Tiempo de apuntado antes del primer disparo.")]
    [SerializeField] float aimTime = 0.4f;
    [SerializeField] float inaccuracyDegrees = 2f;
    [SerializeField] Transform muzzle;
    [SerializeField] LayerMask lineOfSightMask = 1;

    [Header("Proyectil")]
    [SerializeField] GameObject projectilePrefab;
    [SerializeField] float projectileSpeed = 20f;
    [SerializeField] float projectileLifetime = 5f;

    // ── IProjectileStats ──
    GameObject IProjectileStats.ProjectilePrefab => projectilePrefab;
    float IProjectileStats.ProjectileSpeed => projectileSpeed;
    float IProjectileStats.ProjectileLifetime => projectileLifetime;

    // Histéresis: una vez atacando, tolera un poco más de distancia antes de soltar al jugador.
    const float AttackExitMargin = 2f;

    Vector3 AimOrigin => muzzle != null ? muzzle.position : transform.position + Vector3.up * 1.5f;
    Vector3 AimTarget => player.position + Vector3.up * 1f;

    // ───────────── Decisión de atacar ─────────────
    protected override bool CanAttack(float dist) =>
        player != null
        && dist >= minShootRange
        && dist <= FireRange
        && HasLineOfSight();

    protected override void OnAttackStart() => nextAttackTime = Time.time + aimTime;

    protected override void UpdateAttacking()
    {
        if (player == null) { ReturnToChasing(); return; }

        float dist = DistanceToPlayer();

        // Fuera de rango, sin visión o demasiado cerca → vuelve a Chasing (que se encarga de acercarse / retroceder).
        if (dist > FireRange + AttackExitMargin || dist < minShootRange || !HasLineOfSight())
        {
            ReturnToChasing();
            return;
        }

        FacePlayer(Time.deltaTime * 8f);

        if (!AttackReady) return;

        FireProjectile();
        ConsumeAttack();
    }

    // ───────────── Movimiento ─────────────
    protected override void HandleChaseMovement(float dist)
    {
        if (dist < minShootRange)
        {
            Vector3 away = transform.position - player.position;
            away.y = 0f;
            if (away.sqrMagnitude < 0.001f) away = -transform.forward;

            agent.isStopped = false;
            agent.SetDestination(transform.position + away.normalized * (minShootRange + 1f));
            return;
        }

        base.HandleChaseMovement(dist);
    }

    // ───────────── Disparo ─────────────
    bool HasLineOfSight()
    {
        if (player == null) return false;
        return !Physics.Linecast(AimOrigin, AimTarget, lineOfSightMask, QueryTriggerInteraction.Ignore);
    }

    void FireProjectile()
    {
        if (projectilePrefab == null)
        {
            Debug.LogError($"[{name}] projectilePrefab es NULL. Asignalo en el inspector.", this);
            return;
        }

        Vector3 spawnPos = AimOrigin;
        Vector3 dir = (AimTarget - spawnPos).normalized;

        if (inaccuracyDegrees > 0f)
        {
            dir = Quaternion.Euler(
                Random.Range(-inaccuracyDegrees, inaccuracyDegrees),
                Random.Range(-inaccuracyDegrees, inaccuracyDegrees),
                0f) * dir;
        }

        GameObject go = Instantiate(projectilePrefab, spawnPos, Quaternion.LookRotation(dir));

        if (go.TryGetComponent<Projectile>(out var proj))
            proj.Initialize(this, dir, gameObject);
        else
            Debug.LogError($"[{name}] El prefab '{projectilePrefab.name}' no tiene el componente 'Projectile'.", this);
    }

    // ───────────── Gizmos ─────────────
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, minShootRange);

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, FireRange);

        Vector3 origin = AimOrigin;
        Gizmos.color = Color.magenta;
        Gizmos.DrawSphere(origin, 0.08f);

        if (player != null)
        {
            Vector3 target = AimTarget;
            bool los = !Physics.Linecast(origin, target, lineOfSightMask, QueryTriggerInteraction.Ignore);
            Gizmos.color = los ? Color.green : Color.red;
            Gizmos.DrawLine(origin, target);
            Gizmos.DrawWireSphere(target, 0.2f);
        }
    }
}
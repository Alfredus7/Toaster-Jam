using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Sway))]
[RequireComponent(typeof(WeaponRecoil))]
public class WeaponController : MonoBehaviour
{
    public Weapon weapon;

    [Header("References")]
    public Transform weaponMuzzle;

    public int currentAmmo { get; private set; }
    public GameObject owner { set; get; }

    public event System.Action onGunShootingStart;

    private float lastTimeShoot = Mathf.NegativeInfinity;
    private Transform cameraPlayerTransform;
    private bool isDrawing;
    private bool attackHeld;
    private PlayerMovement playerMovement;

    [Header("Tracer")]
    [SerializeField] private float tracerForwardOffset = 0.5f;

    [Header("Impact")]
    [SerializeField] private float impactLifetime = 2f;
    [SerializeField, Tooltip("Separación del VFX respecto a la superficie impactada (hacia afuera). Evita que se genere dentro de la pared o el enemigo.")]
    private float impactSurfaceOffset = 0.03f;

    // ==========================================
    // LIFECYCLE
    // ==========================================

    private void Awake()
    {
        playerMovement = GetComponentInParent<PlayerMovement>();
        if (weapon != null)
            currentAmmo = weapon.maxAmmo;

        ResolveCamera(); // cachea Camera.main una sola vez
    }

    /// <summary>Inyectá la cámara desde el player al equipar el arma.</summary>
    public void SetCamera(Transform cam) => cameraPlayerTransform = cam;

    /// <summary>Resuelve la cámara la primera vez. Devuelve null si no hay.</summary>
    private Transform ResolveCamera()
    {
        if (cameraPlayerTransform != null) return cameraPlayerTransform;
        if (Camera.main != null) cameraPlayerTransform = Camera.main.transform;
        return cameraPlayerTransform;
    }

    private void OnEnable()
    {
        if (weapon == null) return;

        isDrawing = true;
        StartCoroutine(Draw(weapon.drawTime));
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        isDrawing = false;
        attackHeld = false;
    }

    public void Initialize(Weapon w, int ammo = -1)
    {
        weapon = w;
        currentAmmo = (ammo >= 0)
            ? Mathf.Clamp(ammo, 0, w.maxAmmo)
            : w.maxAmmo;
    }

    public void SetAmmo(int newAmmo)
    {
        if (weapon == null) return;
        currentAmmo = Mathf.Clamp(newAmmo, 0, weapon.maxAmmo);
    }

    // ==========================================
    // INPUT
    // ==========================================

    public void OnAttack(InputValue value)
    {
        attackHeld = value.isPressed;

        if (isDrawing || weapon == null) return;
        if (value.isPressed && weapon.shotType == ShotType.Manual)
            TryShoot();
    }

    private void Update()
    {
        if (!isDrawing && attackHeld && weapon != null && weapon.shotType == ShotType.Automatic)
            TryShoot();
    }

    // ==========================================
    // DRAW
    // ==========================================

    private IEnumerator Draw(float time)
    {
        float wait = Mathf.Max(0f, time - 0.15f);
        if (wait > 0f)
            yield return new WaitForSeconds(wait);

        isDrawing = false;
    }

    // ==========================================
    // DISPARO
    // ==========================================

    private void TryShoot()
    {
        Transform cam = ResolveCamera();
        if (cam == null)
        {
            Debug.LogWarning("[WeaponController] No hay cámara asignada. Llamá SetCamera() al equipar.", this);
            return;
        }

        if (lastTimeShoot + weapon.fireRate >= Time.time) return;
        if (currentAmmo < 1) return;

        HandleShoot();
        currentAmmo -= 1;

        EventManager.current?.UpdateBulletsEvent.Invoke(currentAmmo, weapon.maxAmmo);
    }

    private void HandleShoot()
    {
        // A partir de acá weapon != null garantizado por los callers.
        onGunShootingStart?.Invoke();
        SpawnMuzzleFlash();

        switch (weapon.bulletType)
        {
            case BulletType.Normal: ShootNormal(); break;
            case BulletType.Penetration: ShootPenetration(); break;
            case BulletType.Shotgun: ShootPerdigon(); break;
            case BulletType.Projectile: ShootProjectile(); break;
        }

        lastTimeShoot = Time.time;
    }

    // ---------------- NORMAL ----------------
    private void ShootNormal()
    {
        Vector3 endPoint = cameraPlayerTransform.position + cameraPlayerTransform.forward * weapon.fireRange;

        if (Physics.SphereCast(
                cameraPlayerTransform.position,
                weapon.bulletSize,
                cameraPlayerTransform.forward,
                out RaycastHit hit,
                weapon.fireRange,
                weapon.hittableLayers)
            && hit.collider.gameObject != owner)
        {
            endPoint = GetHitPoint(hit);
            SpawnImpact(hit);
            ApplyDamage(hit);
        }

        SpawnTracer(endPoint);
    }

    // ---------------- PENETRATION ----------------
    private void ShootPenetration()
    {
        RaycastHit[] hits = Physics.SphereCastAll(
            cameraPlayerTransform.position,
            weapon.bulletSize,
            cameraPlayerTransform.forward,
            weapon.fireRange,
            weapon.hittableLayers);

        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        Vector3 endPoint = cameraPlayerTransform.position + cameraPlayerTransform.forward * weapon.fireRange;
        int pierced = 0;

        foreach (var hit in hits)
        {
            if (hit.collider.gameObject == owner) continue;

            SpawnImpact(hit);
            ApplyDamage(hit);
            endPoint = GetHitPoint(hit);

            pierced++;
            if (pierced >= weapon.maxPenetrations) break;
        }

        SpawnTracer(endPoint);
    }

    // ---------------- Perdigon ----------------
    private void ShootPerdigon()
    {
        float coneRadius = Mathf.Tan(weapon.spreadAngle * Mathf.Deg2Rad);
        int pellets = Mathf.Max(1, weapon.pelletCount);

        // Ángulo áureo: distribuye los puntos de forma uniforme sin solaparse.
        const float GoldenAngle = 137.507764f;
        float rotOffset = Random.Range(0f, 360f);

        for (int i = 0; i < pellets; i++)
        {
            Vector2 rnd;

            if (i == 0)
            {
                // Perdigón 0 SIEMPRE al centro (dirección de mira exacta).
                rnd = Vector2.zero;
            }
            else
            {
                // Espiral de Vogel: puntos equidistantes dentro del cono.
                float t = i / (float)(pellets - 1);        // 0..1
                float r = coneRadius * Mathf.Sqrt(t);      // uniforme en área
                float theta = (rotOffset + i * GoldenAngle) * Mathf.Deg2Rad;

                rnd = new Vector2(Mathf.Cos(theta), Mathf.Sin(theta)) * r;

                // Jitter pequeño: evita el look robótico sin pisar otros perdigones.
                float spacing = coneRadius / Mathf.Sqrt(pellets - 1);
                rnd += Random.insideUnitCircle * (spacing * 0.25f);

                // Nunca dejar un perdigón fuera del cono.
                rnd = Vector2.ClampMagnitude(rnd, coneRadius);
            }

            Vector3 dir = (cameraPlayerTransform.forward
                        + cameraPlayerTransform.right * rnd.x
                        + cameraPlayerTransform.up * rnd.y).normalized;

            Vector3 endPoint = cameraPlayerTransform.position + dir * weapon.fireRange;

            if (Physics.SphereCast(
                    cameraPlayerTransform.position,
                    weapon.bulletSize,
                    dir,
                    out RaycastHit hit,
                    weapon.fireRange,
                    weapon.hittableLayers)
                && hit.collider.gameObject != owner)
            {
                endPoint = GetHitPoint(hit);
                SpawnImpact(hit);
                ApplyDamage(hit);
            }

            SpawnTracer(endPoint);
        }
    }

    // ---------------- PROJECTILE ----------------
    private void ShootProjectile()
    {
        if (weapon.projectilePrefab == null)
        {
            Debug.LogWarning("[WeaponController] projectilePrefab no asignado en " + weapon.name, this);
            return;
        }

        Vector3 spawnPos = weaponMuzzle != null ? weaponMuzzle.position : transform.position;

        Vector3 fallback = cameraPlayerTransform.position
                         + cameraPlayerTransform.forward * weapon.fireRange;

        Vector3 aimPoint = Physics.Raycast(
                cameraPlayerTransform.position,
                cameraPlayerTransform.forward,
                out RaycastHit aimHit,
                weapon.fireRange,
                weapon.hittableLayers,
                QueryTriggerInteraction.Ignore)
            ? aimHit.point
            : fallback;

        Vector3 dir = (aimPoint - spawnPos);
        if (dir.sqrMagnitude < 0.0001f)
            dir = cameraPlayerTransform.forward;
        dir.Normalize();

        if (Vector3.Dot(dir, cameraPlayerTransform.forward) < 0f)
            dir = cameraPlayerTransform.forward;

        GameObject proj = Instantiate(
            weapon.projectilePrefab,
            spawnPos,
            Quaternion.LookRotation(dir));

        Vector3 inheritedVelocity = playerMovement != null
            ? playerMovement.Velocity
            : Vector3.zero;
        if (proj.TryGetComponent(out Projectile projectile))
        {
            projectile.Initialize(weapon, dir, owner, inheritedVelocity);
        }
    }

    // ==========================================
    // HELPERS
    // ==========================================

    private void SpawnMuzzleFlash()
    {
        if (weapon.flashEffectPrefab == null || weaponMuzzle == null) return;

        GameObject flashClone = Instantiate(
            weapon.flashEffectPrefab,
            weaponMuzzle.position,
            weaponMuzzle.rotation,
            weaponMuzzle
        );
        Destroy(flashClone, 1f);
    }

    /// <summary>
    /// Punto de impacto válido. Si el SphereCast empezó DENTRO del collider
    /// (distance == 0), Unity devuelve hit.point = (0,0,0); en ese caso usamos
    /// el punto más cercano del collider a la cámara.
    /// </summary>
    private Vector3 GetHitPoint(RaycastHit hit)
    {
        if (hit.distance > 0f) return hit.point;

        // ClosestPoint no funciona con MeshCollider no convexo.
        if (hit.collider is MeshCollider mc && !mc.convex)
            return cameraPlayerTransform.position;

        return hit.collider.ClosestPoint(cameraPlayerTransform.position);
    }

    private void SpawnImpact(RaycastHit hit)
    {
        if (weapon.impactPrefab == null) return;

        Vector3 point = GetHitPoint(hit);
        Vector3 normal = hit.normal.sqrMagnitude > 0.0001f
            ? hit.normal
            : -cameraPlayerTransform.forward;

        // Se separa del punto de contacto, hacia afuera de la superficie.
        GameObject fx = Instantiate(
            weapon.impactPrefab,
            point + normal * impactSurfaceOffset,
            Quaternion.LookRotation(normal));

        Destroy(fx, impactLifetime);
    }

    private void ApplyDamage(RaycastHit hit)
    {
        IDamageable damageable = hit.collider.GetComponentInParent<IDamageable>();
        if (damageable == null) return;

        damageable.InflictDamage(weapon.damage, owner, GetHitPoint(hit));
    }

    private void SpawnTracer(Vector3 end)
    {
        // weapon != null garantizado por los callers.
        if (weapon.tracerPrefab == null) return;

        Vector3 origin = weaponMuzzle != null ? weaponMuzzle.position : transform.position;
        Vector3 toEnd = end - origin;
        float dist = toEnd.magnitude;

        Vector3 start = dist > tracerForwardOffset
            ? origin + toEnd / dist * tracerForwardOffset
            : origin;

        BulletTracer t = Instantiate(weapon.tracerPrefab);
        t.Init(start, end);
    }
}
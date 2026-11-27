using UnityEngine;
using UnityEngine.Serialization;

public enum BulletType
{
    Normal,
    Penetration,
    Shotgun,
    Projectile
}

public enum ShotType
{
    Manual,
    Automatic
}

[CreateAssetMenu(fileName = "Weapon", menuName = "ScriptableObjects/Weapon", order = 1)]
public class Weapon : Item, IProjectileStats
{
    public GameObject equippedPrefab;

    [Header("Shoot Parameters")]
    [Tooltip("Layers contra las que interactúa este item (hitscan, proyectiles, etc.).")]
    public LayerMask hittableLayers = 1;
    public float fireRange = 200;
    [Tooltip("Segundos entre disparos. 0.1 = SMG, 0.6 = pistola, 1.5 = cerrojo.")]
    [Min(0.01f)] public float fireRate = 0.6f;
    [Tooltip("Daño del disparo. Se escala por los multiplicadores del WeaponController.")]
    public float damage = 10f;

    [Header("Sounds & Visuals")]
    public GameObject flashEffectPrefab;
    [Tooltip("VFX que se instancia en el punto de impacto (explosión, flash, chispas).")]
    [FormerlySerializedAs("bulletHolePrefab")]
    public GameObject impactPrefab;

    // ── Exclusivo del jugador ──
    [Header("Player only")]
    public int maxAmmo = 8;
    [Tooltip("Fuerza del retroceso por disparo. Se escala por los multiplicadores del WeaponController.")]
    public float recoilForce = 4f;
    public ShotType shotType;

    [Header("Weapon Parameters")]
    public float drawTime = 0.5f;
    public float hideTime = 0.5f;

    [Tooltip("Prefab con BulletTracer. Se usa en Normal, Penetration y Shotgun (no en Projectile).")]
    public BulletTracer tracerPrefab;

    [Header("Bullet Type")]
    public BulletType bulletType = BulletType.Normal;
    public float bulletSize = 0.15f;
    [Min(1)] public int maxPenetrations = 3;
    [Min(1)] public int pelletCount = 8;
    [Range(0f, 45f)] public float spreadAngle = 10f;

    // Solo para BulletType.Projectile (contrato IProjectileStats)
    public GameObject projectilePrefab;
    public float projectileSpeed = 50f;
    public float projectileLifetime = 5f;

    // ── IWeaponStats (implementación explícita: los campos serializados no cambian) ──
    LayerMask IWeaponStats.HittableLayers => hittableLayers;
    float IWeaponStats.FireRange => fireRange;
    float IWeaponStats.FireRate => fireRate;
    float IWeaponStats.Damage => damage;
    GameObject IWeaponStats.ImpactPrefab => impactPrefab;

    // ── IProjectileStats ──
    GameObject IProjectileStats.ProjectilePrefab => projectilePrefab;
    float IProjectileStats.ProjectileSpeed => projectileSpeed;
    float IProjectileStats.ProjectileLifetime => projectileLifetime;

    // Unity no ejecuta constructores de ScriptableObject de forma fiable.
    // Usamos OnEnable para inicializar valores por defecto.
    private void OnEnable()
    {
        itemType = ItemType.Weapon;
    }

#if UNITY_EDITOR
    private void Reset()
    {
        itemType = ItemType.Weapon;
    }
#endif
}

/// <summary>
/// Contrato con las estadísticas de arma que comparten el jugador (Weapon) y los
/// enemigos (EnemyBase). Los datos de proyectil NO van aquí: los define quien
/// dispara (Weapon y RangedEnemy) y se los pasa a Projectile.Initialize.
/// </summary>
public interface IWeaponStats
{
    LayerMask HittableLayers { get; }
    float FireRange { get; }
    float FireRate { get; }          // segundos entre disparos
    float Damage { get; }
    GameObject ImpactPrefab { get; }
}

/// <summary>
/// Stats de un arma que dispara Projectile. Extiende IWeaponStats, así que
/// Projectile.Initialize solo necesita este único contrato.
/// Lo implementan Weapon (jugador) y RangedEnemy. Los melee y EnemyBase no.
/// </summary>
public interface IProjectileStats : IWeaponStats
{
    GameObject ProjectilePrefab { get; }
    float ProjectileSpeed { get; }
    float ProjectileLifetime { get; }
}
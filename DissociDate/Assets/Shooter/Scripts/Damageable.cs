using UnityEngine;

/// <summary>
/// Contrato para cualquier cosa que pueda recibir daño.
/// </summary>
public interface IDamageable
{
    float Vida { get; }        // Vida actual
    bool IsDead { get; }

    /// <summary>
    /// Aplica daño (aplica multiplicador y tirada de crítico).
    /// </summary>
    void InflictDamage(float damage, GameObject damageSource, Vector3? hitPoint = null);
}
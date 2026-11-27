using UnityEngine;

namespace TheDeveloperTrain.SciFiGuns
{
    /// <summary>
    /// Indicador de recarga: al disparar el glow cae al mínimo y se recarga
    /// al máximo. El pico de brillo coincide con la siguiente oportunidad de disparo.
    /// </summary>
    public class GunGlowManager : MonoBehaviour
    {
        private WeaponController gun;
        [Tooltip("The particle systems for the gun, if any")]
        public ParticleSystem Particle;
        [Header("Material")]
        [Tooltip("-1 = AUTO: primer material con _EmissionColor no negra (recomendado).\n" +
                 "0..N-1 = índice explícito del slot del Renderer.\n" +
                 "Usá el Context Menu 'Debug: Log Material Slots' para saber qué índice es.")]
        [SerializeField] private int materialIndex = -1;

        [Header("Glow Range")]
        [Tooltip("Brillo cuando el arma ACABA de disparar (apagada).")]
        [SerializeField] private float glowMinIntensity = 0.02f;

        [Tooltip("Brillo cuando el arma está LISTA para disparar (encendida).")]
        [SerializeField] private float glowMaxIntensity = 3f;

        [Tooltip("Curva de la recarga. Lineal para predecible, EaseOut para 'snappy' al arranque.")]
        [SerializeField] private AnimationCurve glowScaling = AnimationCurve.Linear(0f, 0f, 1f, 1f);

        [Header("Recharge Timing")]
        [Tooltip("Tiempo total de recarga. <= 0 = usar weapon.fireRate. " +
                 "Recomendado 0.4–0.6 para consistencia entre todas las armas.")]
        [SerializeField] private float rechargeTimeOverride = 0.5f;



        [Tooltip("Multiplicador sobre fireRate si rechargeTimeOverride <= 0. " +
                 "Para armas automáticas usá 3–5.")]
        [SerializeField, Min(0.01f)] private float rechargeTimeMultiplier = 1f;

        [SerializeField] private bool startReady = true;

        private float rechargeTimer;
        private float cachedRechargeTime;

        private Color glowColor;
        private Material material;

        private void Start()
        {
            Initialize();
        }

        [ContextMenu("Reinitialize")]
        private void Initialize()
        {
            if (gun != null)
                gun.onGunShootingStart -= OnGunShootingStart;

            gun = GetComponentInParent<WeaponController>();
            if (gun == null)
            {
                Debug.LogError($"[GunGlowManager] No hay WeaponController en el padre de '{name}'.", this);
                enabled = false;
                return;
            }

            Renderer rend = GetComponent<Renderer>();
            if (rend == null)
            {
                Debug.LogError(
                    $"[GunGlowManager] '{name}' no tiene Renderer. Poné este componente en el " +
                    $"mismo GameObject que el MeshRenderer del arma.", this);
                enabled = false;
                return;
            }

            Material[] mats = rend.materials;
            if (mats.Length == 0)
            {
                Debug.LogError($"[GunGlowManager] '{rend.name}' no tiene materiales.", this);
                enabled = false;
                return;
            }

            int resolvedIndex = ResolveMaterialIndex(mats);
            if (resolvedIndex < 0)
            {
                enabled = false;
                return;
            }

            material = mats[resolvedIndex];
            glowColor = material.GetColor("_EmissionColor");
            material.EnableKeyword("_EMISSION");

            if (glowColor.maxColorComponent < 0.01f)
            {
                Debug.LogWarning(
                    $"[GunGlowManager] '{material.name}' (slot {resolvedIndex}) tiene _EmissionColor " +
                    $"en negro. Usando blanco como base.", this);
                glowColor = Color.white;
            }

            gun.onGunShootingStart += OnGunShootingStart;

            cachedRechargeTime = ResolveRechargeTime();
            rechargeTimer = startReady ? cachedRechargeTime : 0f;

            ApplyGlowAt(rechargeTimer);
        }

        private int ResolveMaterialIndex(Material[] mats)
        {
            if (materialIndex >= 0 && materialIndex < mats.Length)
            {
                if (mats[materialIndex].HasProperty("_EmissionColor"))
                    return materialIndex;

                Debug.LogWarning(
                    $"[GunGlowManager] '{name}' materialIndex={materialIndex} " +
                    $"('{mats[materialIndex].name}') no tiene '_EmissionColor'. Auto-detectando...", this);
            }
            else if (materialIndex >= mats.Length)
            {
                Debug.LogWarning(
                    $"[GunGlowManager] '{name}' materialIndex={materialIndex} fuera de rango " +
                    $"(tiene {mats.Length} materiales). Auto-detectando...", this);
            }

            int firstWithEmission = -1;
            for (int i = 0; i < mats.Length; i++)
            {
                if (!mats[i].HasProperty("_EmissionColor")) continue;

                if (firstWithEmission < 0)
                    firstWithEmission = i;

                Color c = mats[i].GetColor("_EmissionColor");
                if (c.maxColorComponent >= 0.01f)
                    return i;
            }

            if (firstWithEmission >= 0)
            {
                Debug.LogWarning(
                    $"[GunGlowManager] '{name}' ningún material tiene _EmissionColor no negra. " +
                    $"Usando slot {firstWithEmission} como base (blanco).", this);
                return firstWithEmission;
            }

            Debug.LogError(
                $"[GunGlowManager] '{name}' ningún material tiene '_EmissionColor'. " +
                $"Revisá qué property usa el shader.", this);
            return -1;
        }

        private void OnGunShootingStart()
        {
            rechargeTimer = 0f;
                if (Particle != null) Particle.Play();
            ApplyGlowAt(0f);
        }

        private void Update()
        {
            rechargeTimer += Time.deltaTime;
            ApplyGlowAt(rechargeTimer);
        }

        private void ApplyGlowAt(float elapsed)
        {
            float t = Mathf.Clamp01(elapsed / cachedRechargeTime);
            float curveT = glowScaling.Evaluate(t);
            float intensity = Mathf.Lerp(glowMinIntensity, glowMaxIntensity, curveT);
            material.SetColor("_EmissionColor", glowColor * intensity);
        }

        private float ResolveRechargeTime()
        {
            float baseTime = rechargeTimeOverride > 0f
                ? rechargeTimeOverride
                : (gun.weapon != null ? gun.weapon.fireRate : 0.5f);

            return Mathf.Max(0.05f, baseTime * rechargeTimeMultiplier);
        }

        private void OnDestroy()
        {
            if (gun != null)
                gun.onGunShootingStart -= OnGunShootingStart;
        }

        // ==========================================
        // DEBUG
        // ==========================================

        [ContextMenu("Debug: Log Material Slots")]
        private void DebugMaterialSlots()
        {
            Renderer rend = GetComponent<Renderer>();
            if (rend == null)
            {
                Debug.LogError($"[GunGlowManager] No hay Renderer en '{name}'.", this);
                return;
            }

            Material[] mats = rend.materials;
            Debug.Log($"=== '{name}' → Renderer '{rend.name}' ({mats.Length} materials) ===", rend);

            for (int i = 0; i < mats.Length; i++)
            {
                Material m = mats[i];
                if (m.HasProperty("_EmissionColor"))
                {
                    Color c = m.GetColor("_EmissionColor");
                    Debug.Log($"  [{i}] '{m.name}' — _EmissionColor={c} (max={c.maxColorComponent:F3})", rend);
                }
                else
                {
                    Debug.Log($"  [{i}] '{m.name}' — SIN '_EmissionColor'", rend);
                }
            }
        }
    }
}
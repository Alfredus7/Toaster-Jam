using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Base de todos los enemigos. Aquí viven:
///  - los stats de arma (IWeaponStats) que heredan todas las variantes,
///  - el ciclo de vida: Dormant → Spawning → Falling → Waking → Chasing ⇄ Attacking,
///  - helpers comunes (distancia, mirar al jugador, cooldown de ataque).
/// Las subclases solo deciden CUÁNDO atacan (CanAttack) y CÓMO (OnAttackStart / UpdateAttacking).
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
public abstract class EnemyBase : MonoBehaviour, IWeaponStats
{
    protected enum State { Dormant, Spawning, Falling, Waking, Chasing, Attacking }

    // ─────────────────────────── Inspector ───────────────────────────
    [Header("Objetivo")]
    [Tooltip("Si se deja vacío, busca el objeto con tag 'Player'.")]
    [SerializeField] protected Transform player;

    [Header("Arma")]
    [Tooltip("Capas que el ataque puede impactar (jugador + entorno). Excluí la capa de enemigos.")]
    [SerializeField] protected LayerMask hittableLayers = ~0;
    [Tooltip("Rango del ataque: a esta distancia o menos el enemigo puede atacar.")]
    [SerializeField] protected float fireRange = 2f;
    [Tooltip("Segundos entre un ataque y el siguiente.")]
    [SerializeField] protected float fireRate = 1f;
    [SerializeField] protected float damage = 10f;
    [SerializeField] protected GameObject impactPrefab;

    [Header("Spawn")]
    [Tooltip("Segundos desde el spawn (o Deploy) hasta empezar a caer.")]
    [SerializeField] protected float spawnDelay = 0f;
    [Tooltip("Si true, arranca dormido (sobre la nave) hasta que EnemyShip llame a Deploy(). " +
             "Para un enemigo de prueba suelto en la escena, dejalo en FALSE.")]
    [SerializeField] protected bool startDormant = false;
    [Tooltip("Capas que cuentan como suelo. Excluí la capa del propio enemigo y del jugador.")]
    [SerializeField] protected LayerMask groundMask = ~0;
    [Tooltip("Distancia del rayo hacia abajo (desde el pivote) para detectar el suelo. " +
             "Debe ser MAYOR que la altura del pivote sobre el suelo cuando el enemigo se apoya.")]
    [SerializeField] protected float groundRayDistance = 2f;

    [Header("Persecución")]
    [SerializeField] protected float stopDistance = 1.5f;
    [SerializeField] protected float maxChaseRange = 50f;

    [Header("Debug")]
    [Tooltip("Loguea cada cambio de estado y los problemas de configuración.")]
    [SerializeField] protected bool debugStates = false;

    // ─────────────────────────── IWeaponStats ───────────────────────────
    // Virtuales: una variante puede sobrescribirlos (p. ej. daño escalado por oleada).
    public virtual LayerMask HittableLayers => hittableLayers;
    public virtual float FireRange => fireRange;
    public virtual float FireRate => fireRate;
    public virtual float Damage => damage;
    public virtual GameObject ImpactPrefab => impactPrefab;

    // ─────────────────────────── Estado interno ───────────────────────────
    const float WakeUpDelay = 1f;
    const float MaxFallTime = 8f;
    const float RepathInterval = 0.2f;

    protected NavMeshAgent agent;
    protected Rigidbody rb;
    protected State state;

    /// <summary>Momento (Time.time) a partir del cual puede volver a atacar.</summary>
    protected float nextAttackTime;

    float timer;
    float repathTimer;
    float fallTime;
    float stillTime;
    float lastFallY;

    public bool IsDormant => state == State.Dormant;

    protected bool AttackReady => Time.time >= nextAttackTime;
    protected void ConsumeAttack() => nextAttackTime = Time.time + FireRate;

    // ─────────────────────────── Ciclo de vida ───────────────────────────
    protected virtual void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        rb = GetComponent<Rigidbody>();

        TryResolvePlayer();

        // Quieto, sin gravedad, IA apagada hasta aterrizar.
        agent.enabled = false;

        if (rb != null)
        {
            rb.isKinematic = true;
            rb.useGravity = false;
            rb.detectCollisions = !startDormant;
        }

        SetState(startDormant ? State.Dormant : State.Spawning);
        timer = spawnDelay;
    }

    /// <summary>Chequeo de configuración: avisa de lo que impediría que el enemigo reaccione.</summary>
    protected virtual void Start()
    {
        if (player == null)
            Debug.LogWarning($"[{name}] No hay jugador: asigná 'player' o poné el tag 'Player' al jugador.", this);

        if (startDormant)
            Debug.LogWarning($"[{name}] startDormant = true: quedará inmóvil hasta que una EnemyShip llame a Deploy(). " +
                             "Si es un enemigo de prueba, desmarcalo.", this);

        if (rb == null)
            Debug.Log($"[{name}] Sin Rigidbody: no caerá, se activará directamente sobre el NavMesh.", this);
    }

    public void SetSpawnDelay(float delay)
    {
        spawnDelay = Mathf.Max(0f, delay);
        if (state == State.Spawning) timer = spawnDelay;
    }

    /// <summary>La EnemyShip lo llama para soltar al enemigo.</summary>
    public void Deploy()
    {
        if (state != State.Dormant) return;

        if (rb != null) rb.detectCollisions = true;
        if (transform.parent != null) transform.SetParent(null, true);

        timer = spawnDelay;
        SetState(State.Spawning);
    }

    protected virtual void Update()
    {
        switch (state)
        {
            case State.Spawning: UpdateSpawning(); break;
            case State.Falling: CheckLanding(); break;
            case State.Waking: UpdateWaking(); break;
            case State.Chasing: UpdateChasing(); break;
            case State.Attacking: UpdateAttacking(); break;
        }
    }

    // ─────────────────────────── Spawning / Falling ───────────────────────────
    void UpdateSpawning()
    {
        timer -= Time.deltaTime;
        if (timer > 0f) return;

        // Sin Rigidbody no hay caída posible: aterriza donde está.
        if (rb == null)
        {
            Land(transform.position);
            return;
        }

        rb.isKinematic = false;
        rb.useGravity = true;

        fallTime = 0f;
        stillTime = 0f;
        lastFallY = transform.position.y;
        SetState(State.Falling);
    }

    void CheckLanding()
    {
        fallTime += Time.deltaTime;

        Vector3 origin = transform.position + Vector3.up * 0.1f;
        if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit,
                            groundRayDistance, groundMask, QueryTriggerInteraction.Ignore))
        {
            Land(hit.point);
            return;
        }

        // Respaldo: si dejó de caer (quedó apoyado en algo) y el rayo no vio suelo,
        // aterriza igualmente en vez de quedarse en Falling para siempre.
        float y = transform.position.y;
        stillTime = Mathf.Abs(y - lastFallY) < 0.002f ? stillTime + Time.deltaTime : 0f;
        lastFallY = y;

        if ((fallTime > 0.3f && stillTime > 0.25f) || fallTime > MaxFallTime)
        {
            Debug.LogWarning($"[{name}] El rayo de suelo no detectó nada (groundMask / groundRayDistance). " +
                             "Aterrizando en la posición actual.", this);
            Land(transform.position);
        }
    }

    void Land(Vector3 groundPoint)
    {
        if (NavMesh.SamplePosition(groundPoint, out NavMeshHit navHit, 3f, NavMesh.AllAreas))
            transform.position = navHit.position;
        else
            Debug.LogError($"[{name}] No hay NavMesh cerca de {groundPoint}. ¿Bakeaste el NavMesh en esta zona?", this);

        if (rb != null)
        {
            rb.isKinematic = true;
            rb.useGravity = false;
        }

        agent.enabled = true;
        agent.Warp(transform.position);
        agent.stoppingDistance = stopDistance;
        agent.updateRotation = true;
        if (agent.isOnNavMesh) agent.isStopped = true;

        timer = WakeUpDelay;
        SetState(State.Waking);
    }

    // ─────────────────────────── Waking ───────────────────────────
    void UpdateWaking()
    {
        timer -= Time.deltaTime;
        if (timer > 0f) return;

        if (!agent.isOnNavMesh) ReturnToNavMesh();

        if (agent.isOnNavMesh)
            agent.isStopped = false;
        else
            Debug.LogError($"[{name}] El agente no está sobre el NavMesh: no podrá moverse.", this);

        SetState(State.Chasing);
        OnAwakened();
    }

    // ─────────────────────────── Chasing ───────────────────────────
    void UpdateChasing()
    {
        if (!TryResolvePlayer() || !agent.isOnNavMesh) return;

        float dist = DistanceToPlayer();

        if (CanAttack(dist))
        {
            agent.isStopped = true;
            SetState(State.Attacking);
            OnAttackStart();
            return;
        }

        repathTimer -= Time.deltaTime;
        if (repathTimer > 0f) return;
        repathTimer = RepathInterval;

        HandleChaseMovement(dist);
    }

    // ─────────────────────────── Hooks para subclases ───────────────────────────
    /// <summary>Por defecto ataca cuando el jugador está dentro de FireRange.</summary>
    protected virtual bool CanAttack(float distanceToPlayer) => distanceToPlayer <= FireRange;
    protected virtual void OnAttackStart() { }
    protected virtual void UpdateAttacking() { }
    protected virtual void OnAttackEnd() { }
    protected virtual void OnAwakened() { }

    protected virtual void HandleChaseMovement(float dist)
    {
        if (dist <= maxChaseRange)
        {
            agent.isStopped = false;
            agent.SetDestination(player.position);
        }
        else agent.isStopped = true;
    }

    protected void ReturnToChasing()
    {
        OnAttackEnd();
        SetState(State.Chasing);
        if (agent.isOnNavMesh) agent.isStopped = false;
    }

    // ─────────────────────────── Helpers ───────────────────────────
    protected float DistanceToPlayer() =>
        player != null ? Vector3.Distance(transform.position, player.position) : float.MaxValue;

    protected void FacePlayer(float t)
    {
        if (player == null) return;
        Vector3 dir = player.position - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.001f) return;
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), t);
    }

    bool TryResolvePlayer()
    {
        if (player != null) return true;
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
        return player != null;
    }

    void ReturnToNavMesh()
    {
        if (NavMesh.SamplePosition(transform.position, out NavMeshHit navHit, 3f, NavMesh.AllAreas))
            agent.Warp(navHit.position);
    }

    void SetState(State next)
    {
        if (debugStates && state != next)
            Debug.Log($"[{name}] {state} → {next}", this);
        state = next;
    }
}
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class EnemySwim : MonoBehaviour
{
    private enum SwimState
    {
        Wander,
        Chase
    }

    [Tooltip("Layers that block sight and wandering. Bit 3 is the Obstacle layer.")]
    [SerializeField] private LayerMask obstacleLayer = 1 << 3;

    [Tooltip("World units. Matches RechercheGlow.viewRadius (currently 4) but is not read from the shader. Pending a measured recognition distance.")]
    [SerializeField] private float effectiveVisibilityRadius = 4f;

    [Tooltip("World units. Initial detection range is 0.8 x effective visibility radius.")]
    [SerializeField] private float detectionRadius = 3.2f;

    [Tooltip("Unitless. Lose range is detection radius multiplied by this. Initial 1.15.")]
    [SerializeField] private float loseRadiusMultiplier = 1.15f;

    [Tooltip("World units per second. Playtest lowered this from 1.1 x V to 0.7 x the MC swim speed of 4, so the player can swim away.")]
    [SerializeField] private float chaseSpeed = 2.8f;

    [Tooltip("World units per second. Initial wander speed is 0.4 x the MC swim speed of 4.")]
    [SerializeField] private float wanderSpeed = 1.6f;

    [Tooltip("World units around the spawn point.")]
    [SerializeField] private float wanderRadius = 3f;

    [Tooltip("Seconds. Shortest pause after reaching a wander point.")]
    [SerializeField] private float minimumWait = 0.5f;

    [Tooltip("Seconds. Longest pause after reaching a wander point.")]
    [SerializeField] private float maximumWait = 1.5f;

    [Tooltip("World units. Close enough to a wander point to stop and wait.")]
    [SerializeField] private float arriveDistance = 0.15f;

    [Tooltip("Seconds of almost no movement before a new wander point is chosen.")]
    [SerializeField] private float stuckDuration = 0.6f;

    [Tooltip("World units per second. Movement slower than this counts as stuck.")]
    [SerializeField] private float stuckSpeed = 0.15f;

    [Tooltip("Seconds. Chase ends when the line of sight stays blocked for this long.")]
    [SerializeField] private float lostSightDelay = 0.4f;

    [Tooltip("World units per second. Used only when the player has no McPlaceholderSwim.")]
    [SerializeField] private float fallbackPlayerSpeed = 4f;

    private Rigidbody2D body;
    private Collider2D bodyCollider;
    private Transform player;
    private Collider2D playerCollider;
    private Vector2 home;
    private Vector2 wanderTarget;
    private SwimState state;
    private float waitRemaining;
    private float stuckTimer;
    private float blockedSightTimer;
    private bool waiting;
    private Vector2 previousPosition;

    public bool IsChasing => state == SwimState.Chase;
    public float EffectiveVisibilityRadius => effectiveVisibilityRadius;
    public float DetectionRadius => detectionRadius;
    public float LoseRadius => detectionRadius * loseRadiusMultiplier;
    public float ChaseSpeed => chaseSpeed;
    public float WanderSpeed => wanderSpeed;
    public Vector2 Home => home;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        bodyCollider = GetComponent<Collider2D>();
        home = body.position;
        wanderTarget = home;
        previousPosition = home;
    }

    private void Start()
    {
        FindPlayer();
        ChooseWanderTarget();
    }

    private void FixedUpdate()
    {
        FindPlayer();
        UpdateState();

        Vector2 velocity = Vector2.zero;
        if (state == SwimState.Chase)
        {
            velocity = ChaseVelocity();
        }
        else if (waiting)
        {
            waitRemaining -= Time.fixedDeltaTime;
            if (waitRemaining <= 0f)
            {
                waiting = false;
                ChooseWanderTarget();
            }
        }
        else
        {
            velocity = WanderVelocity();
        }

        body.linearVelocity = velocity;
        TrackStuck(velocity);
        previousPosition = body.position;
    }

    private void FindPlayer()
    {
        if (player != null)
            return;

        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject == null)
            return;

        player = playerObject.transform;
        playerCollider = playerObject.GetComponentInChildren<Collider2D>();
    }

    private void UpdateState()
    {
        if (player == null)
        {
            if (state == SwimState.Chase)
                BeginWander();
            return;
        }

        Vector2 playerPoint = PlayerPoint();
        float distance = Vector2.Distance(body.position, playerPoint);
        bool sightClear = HasClearSight(body.position, playerPoint);

        if (state == SwimState.Wander)
        {
            if (distance <= detectionRadius && sightClear)
                state = SwimState.Chase;
            return;
        }

        if (distance > LoseRadius)
        {
            BeginWander();
            return;
        }

        if (sightClear)
        {
            blockedSightTimer = 0f;
            return;
        }

        blockedSightTimer += Time.fixedDeltaTime;
        if (blockedSightTimer >= lostSightDelay)
            BeginWander();
    }

    private Vector2 ChaseVelocity()
    {
        Vector2 playerPoint = PlayerPoint();
        float distance = Vector2.Distance(body.position, playerPoint);
        if (distance <= StopDistance())
            return Vector2.zero;

        return Direction(body.position, playerPoint) * chaseSpeed;
    }

    private Vector2 WanderVelocity()
    {
        if (!HasClearSight(body.position, wanderTarget))
        {
            ChooseWanderTarget();
            return Vector2.zero;
        }

        float distance = Vector2.Distance(body.position, wanderTarget);
        if (distance <= arriveDistance)
        {
            waiting = true;
            waitRemaining = Random.Range(minimumWait, maximumWait);
            return Vector2.zero;
        }

        return Direction(body.position, wanderTarget) * wanderSpeed;
    }

    private void TrackStuck(Vector2 commandedVelocity)
    {
        if (state != SwimState.Wander || waiting)
        {
            stuckTimer = 0f;
            return;
        }

        float moved = Vector2.Distance(body.position, previousPosition);
        bool barelyMoved = moved <= stuckSpeed * Time.fixedDeltaTime;
        if (commandedVelocity.sqrMagnitude > 0f && barelyMoved)
            stuckTimer += Time.fixedDeltaTime;
        else
            stuckTimer = 0f;

        if (stuckTimer >= stuckDuration)
        {
            stuckTimer = 0f;
            ChooseWanderTarget();
        }
    }

    private void BeginWander()
    {
        state = SwimState.Wander;
        blockedSightTimer = 0f;
        stuckTimer = 0f;
        waiting = false;
        ChooseWanderTarget();
    }

    private void ChooseWanderTarget()
    {
        Vector2 size = bodyCollider.bounds.size;
        for (int attempt = 0; attempt < 8; attempt++)
        {
            Vector2 offset = Random.insideUnitCircle * wanderRadius;
            Vector2 candidate = home + offset;
            if (Physics2D.OverlapBox(candidate, size, 0f, obstacleLayer) != null)
                continue;
            if (!HasClearSight(body.position, candidate))
                continue;

            wanderTarget = candidate;
            return;
        }
    }

    private bool HasClearSight(Vector2 from, Vector2 to)
    {
        return Physics2D.Linecast(from, to, obstacleLayer).collider == null;
    }

    private Vector2 PlayerPoint()
    {
        if (playerCollider != null)
            return playerCollider.bounds.center;
        return player.position;
    }

    private float StopDistance()
    {
        float enemyRadius = bodyCollider.bounds.extents.magnitude;
        float playerRadius = playerCollider != null ? playerCollider.bounds.extents.magnitude : 0.25f;
        return enemyRadius + playerRadius;
    }

    private static Vector2 Direction(Vector2 from, Vector2 to)
    {
        Vector2 delta = to - from;
        if (delta.sqrMagnitude < 0.0001f)
            return Vector2.zero;
        return delta.normalized;
    }

    public float PlayerSwimSpeed()
    {
        if (player == null)
            FindPlayer();
        McPlaceholderSwim swim = player != null ? player.GetComponent<McPlaceholderSwim>() : null;
        return swim != null ? swim.SwimSpeed : fallbackPlayerSpeed;
    }

    private void OnDrawGizmos()
    {
        Vector3 center = Application.isPlaying ? (Vector3)home : transform.position;
        Gizmos.color = new Color(0.2f, 0.8f, 0.4f, 0.9f);
        Gizmos.DrawWireSphere(center, wanderRadius);
        Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.9f);
        Gizmos.DrawWireSphere(transform.position, detectionRadius);
        Gizmos.color = new Color(1f, 0.35f, 0.2f, 0.9f);
        Gizmos.DrawWireSphere(transform.position, LoseRadius);
    }
}

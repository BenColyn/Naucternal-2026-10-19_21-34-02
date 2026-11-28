using UnityEngine;

public class EnemySpawner : MonoBehaviour
{
    [SerializeField] private EnemySwim enemyPrefab;
    [SerializeField] private Transform playerSpawn;

    [Tooltip("Inclusive minimum. Each map instance rolls once between minimum and maximum.")]
    [SerializeField] private int minimumCount = 4;

    [Tooltip("Inclusive maximum. Random.Range on integers excludes the upper bound, so 5 is stored as the max roll.")]
    [SerializeField] private int maximumCount = 5;

    [Tooltip("How many spawn positions are tried for one enemy before giving up.")]
    [SerializeField] private int maxAttemptsPerEnemy = 20;

    [Tooltip("World units kept clear around the player spawn.")]
    [SerializeField] private float safeRadius = 2f;

    [Tooltip("World units. Shrinks the obstacle bounds into open water: about one wall thickness plus half an enemy.")]
    [SerializeField] private float boundaryInset = 1.25f;

    [Tooltip("Obstacle layer. Used when the room has wall colliders.")]
    [SerializeField] private LayerMask obstacleLayer = 1 << 3;

    [Tooltip("World units. Used only when this room has no Obstacle colliders.")]
    [SerializeField] private Vector2 fallbackCenter;

    [Tooltip("World units. Width and height of the fallback spawn area.")]
    [SerializeField] private Vector2 fallbackSize = new Vector2(14f, 8f);

    private bool spawned;
    private Bounds waterBounds;
    private bool hasWaterBounds;

    public int LastSpawnedCount { get; private set; }

    private void Start()
    {
        SpawnEnemies();
    }

    public void SpawnEnemies()
    {
        if (spawned || enemyPrefab == null)
            return;

        spawned = true;
        Physics2D.SyncTransforms();

        int requested = Random.Range(minimumCount, maximumCount + 1);
        Vector2 enemySize = EnemySize();
        hasWaterBounds = TryGetWaterBounds(enemySize, out waterBounds);
        if (!hasWaterBounds)
            waterBounds = new Bounds(fallbackCenter, fallbackSize);

        Vector2 safeCenter = playerSpawn != null ? (Vector2)playerSpawn.position : (Vector2)transform.position;
        int spawnedCount = 0;
        for (int index = 0; index < requested; index++)
        {
            if (!TrySpawnOne(enemySize, safeCenter))
                break;
            spawnedCount++;
        }

        LastSpawnedCount = spawnedCount;
        if (spawnedCount < requested)
        {
            Debug.LogWarning(
                "EnemySpawner: requested " + requested + " enemies, spawned " + spawnedCount + ". Not enough open water.");
        }

        LogBalance();
    }

    private bool TrySpawnOne(Vector2 enemySize, Vector2 safeCenter)
    {
        for (int attempt = 0; attempt < maxAttemptsPerEnemy; attempt++)
        {
            Vector2 point = RandomPoint();
            if (Vector2.Distance(point, safeCenter) < safeRadius)
                continue;
            if (IsOccupied(point, enemySize))
                continue;

            Instantiate(enemyPrefab, point, Quaternion.identity);
            return true;
        }

        return false;
    }

    private Vector2 RandomPoint()
    {
        Vector3 extents = waterBounds.extents;
        return (Vector2)waterBounds.center + new Vector2(
            Random.Range(-extents.x, extents.x),
            Random.Range(-extents.y, extents.y));
    }

    private bool IsOccupied(Vector2 point, Vector2 enemySize)
    {
        Collider2D[] hits = Physics2D.OverlapBoxAll(point, enemySize, 0f);
        foreach (Collider2D hit in hits)
        {
            if (!hit.isTrigger)
                return true;
        }

        return false;
    }

    private bool TryGetWaterBounds(Vector2 enemySize, out Bounds water)
    {
        bool found = false;
        Bounds walls = new Bounds();
        Collider2D[] colliders = GetComponentsInChildren<Collider2D>(true);
        foreach (Collider2D collider in colliders)
        {
            if (collider.isTrigger)
                continue;
            if ((obstacleLayer.value & (1 << collider.gameObject.layer)) == 0)
                continue;

            if (!found)
            {
                walls = collider.bounds;
                found = true;
            }
            else
            {
                walls.Encapsulate(collider.bounds);
            }
        }

        if (!found)
        {
            water = default;
            return false;
        }

        float inset = boundaryInset + Mathf.Max(enemySize.x, enemySize.y) * 0.5f;
        Vector3 size = walls.size - new Vector3(inset * 2f, inset * 2f, 0f);
        if (size.x <= enemySize.x || size.y <= enemySize.y)
        {
            water = default;
            return false;
        }

        water = new Bounds(walls.center, size);
        return true;
    }

    private Vector2 EnemySize()
    {
        BoxCollider2D collider = enemyPrefab.GetComponent<BoxCollider2D>();
        Vector3 scale = enemyPrefab.transform.lossyScale;
        if (collider == null)
            return Vector2.Scale(Vector2.one, scale);
        return Vector2.Scale(collider.size, scale);
    }

    private void LogBalance()
    {
        float playerSpeed = 4f;
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject != null)
        {
            McPlaceholderSwim swim = playerObject.GetComponent<McPlaceholderSwim>();
            if (swim != null)
                playerSpeed = swim.SwimSpeed;
        }

        float visibility = enemyPrefab.EffectiveVisibilityRadius;
        float closingSpeed = enemyPrefab.ChaseSpeed + playerSpeed;
        float reactionSeconds = closingSpeed > 0.01f ? enemyPrefab.DetectionRadius / closingSpeed : 0f;
        Debug.Log(
            "Enemy balance: V=" + playerSpeed + " units/s, R=" + visibility
            + " units (pending measurement), head-on reaction ≈ " + reactionSeconds.ToString("0.00") + " s.");
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.3f, 0.7f, 1f, 0.9f);
        if (hasWaterBounds)
            Gizmos.DrawWireCube(waterBounds.center, waterBounds.size);
        else
            Gizmos.DrawWireCube(fallbackCenter, fallbackSize);

        if (playerSpawn == null)
            return;

        Gizmos.color = new Color(0.4f, 1f, 0.7f, 0.9f);
        Gizmos.DrawWireSphere(playerSpawn.position, safeRadius);
    }
}

using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class EnemyAiCheck
{
    public static void Run()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var roomPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Structures/Tutorial/RoomMovement.prefab");
        var mcPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Player/MC.prefab");
        var room = (GameObject)PrefabUtility.InstantiatePrefab(roomPrefab);
        var mc = (GameObject)PrefabUtility.InstantiatePrefab(mcPrefab);
        mc.transform.position = Vector3.zero;
        Physics2D.SyncTransforms();

        int wallCount = 0;
        foreach (Collider2D collider in room.GetComponentsInChildren<Collider2D>())
        {
            if (!collider.isTrigger && collider.gameObject.layer == 3)
                wallCount++;
        }

        if (wallCount < 5)
            throw new InvalidOperationException("Expected at least 5 obstacle wall colliders, found " + wallCount);

        EnemySpawner spawner = room.GetComponent<EnemySpawner>();
        if (spawner == null)
            throw new InvalidOperationException("RoomMovement is missing EnemySpawner.");

        spawner.SpawnEnemies();
        EnemySwim[] enemies = UnityEngine.Object.FindObjectsByType<EnemySwim>(FindObjectsSortMode.None);
        if (enemies.Length < 4 || enemies.Length > 5)
            throw new InvalidOperationException("Spawned " + enemies.Length + " enemies, expected 4 or 5.");

        foreach (EnemySwim enemy in enemies)
        {
            Collider2D collider = enemy.GetComponent<Collider2D>();
            if (Vector2.Distance(enemy.transform.position, Vector2.zero) < 2f)
                throw new InvalidOperationException("Enemy spawned inside the player safe zone.");

            Collider2D[] hits = Physics2D.OverlapBoxAll((Vector2)enemy.transform.position, collider.bounds.size * 0.9f, 0f);
            foreach (Collider2D hit in hits)
            {
                if (hit == collider || hit.isTrigger)
                    continue;
                if (hit.gameObject.layer == 3)
                    throw new InvalidOperationException("Enemy spawned inside a wall at " + enemy.transform.position);
            }
        }

        EnemySwim sample = enemies[0];
        MethodInfo awake = typeof(EnemySwim).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic);
        foreach (EnemySwim enemy in enemies)
            awake.Invoke(enemy, null);

        Rigidbody2D body = sample.GetComponent<Rigidbody2D>();
        MethodInfo tick = typeof(EnemySwim).GetMethod("FixedUpdate", BindingFlags.Instance | BindingFlags.NonPublic);

        body.position = Vector2.zero;
        mc.transform.position = new Vector3(0f, 10f, 0f);
        Physics2D.SyncTransforms();
        tick.Invoke(sample, null);
        if (sample.IsChasing)
            throw new InvalidOperationException("Enemy chased the player through the ceiling.");

        mc.transform.position = (Vector3)body.position + new Vector3(2f, 0f, 0f);
        Physics2D.SyncTransforms();
        tick.Invoke(sample, null);
        if (!sample.IsChasing)
            throw new InvalidOperationException("Enemy did not chase a visible player.");
        if (body.linearVelocity.sqrMagnitude < 1f)
            throw new InvalidOperationException("Chase velocity was " + body.linearVelocity);

        mc.transform.position = (Vector3)body.position + new Vector3(0.2f, 0f, 0f);
        Physics2D.SyncTransforms();
        tick.Invoke(sample, null);
        if (!sample.IsChasing || body.linearVelocity.sqrMagnitude > 0.01f)
            throw new InvalidOperationException("Enemy did not stop beside the player. Velocity " + body.linearVelocity);

        mc.transform.position = (Vector3)body.position + new Vector3(10f, 0f, 0f);
        Physics2D.SyncTransforms();
        tick.Invoke(sample, null);
        if (sample.IsChasing)
            throw new InvalidOperationException("Enemy kept chasing after the player left lose radius.");

        Debug.Log("Enemy AI checks passed. Spawned " + enemies.Length + " enemies.");
    }
}

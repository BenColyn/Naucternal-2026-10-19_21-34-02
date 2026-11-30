using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NewRoomType", menuName = "Dungeon/Room Type")]
public class RoomTypeSO : ScriptableObject
{
    [Header("Identität & Prefab")]
    public string roomTypeName = "Normal Room";
    public RoomType category = RoomType.Normal;
    public Color gizmoColor = new Color(0.2f, 0.5f, 1f, 1f);
    public List<GameObject> roomPrefabs = new List<GameObject>();

    [Header("Größe auf dem Grid")]
    [Min(1)] public Vector2Int minSize = new Vector2Int(2, 2);
    [Min(1)] public Vector2Int maxSize = new Vector2Int(4, 4);

    [Header("Generierungs-Regeln")]
    [Min(0f)] public float spawnWeight = 10f; // Höher = wird häufiger gezogen
    [Min(0)] public int minDistanceFromStart = 0; // z. B. Schatzräume erst ab Distanz 3
    public int maxInstances = -1; // -1 = unbegrenzt, sonst z. B. max. 1 pro Dungeon
    public bool allowInGridWalk = true; // False für spezielle Räume, die gezielt gesetzt werden

    public Vector2Int GetRandomSize()
    {
        int w = Random.Range(minSize.x, maxSize.x + 1);
        int h = Random.Range(minSize.y, maxSize.y + 1);
        return new Vector2Int(w, h);
    }

    public GameObject GetRandomPrefab()
    {
        if (roomPrefabs == null || roomPrefabs.Count == 0) return null;
        return roomPrefabs[Random.Range(0, roomPrefabs.Count)];
    }
}
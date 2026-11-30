using System.Collections.Generic;
using UnityEngine;

public class DungeonManager : MonoBehaviour
{
    public int targetRoomCount = 10;
    private List<RoomNode> dungeonGraph;
    [SerializeField] private List<RoomTypeSO> roomTypes = new List<RoomTypeSO>();
    [SerializeField] private RoomTypeSO bossRoomType;

    void Start()
    {
        BuildAndVisualiseDungeon();
    }

    public void BuildAndVisualiseDungeon()
    {
        GridWalkDungeonGenerator generator = new GridWalkDungeonGenerator();
        dungeonGraph = generator.GenerateGridDungeon(targetRoomCount, roomTypes, bossRoomType);
    }

    private void OnDrawGizmos()
    {
        if (dungeonGraph == null) return;

        // 1. Verbindungen direkt von Mitte zu Mitte zeichnen
        Gizmos.color = Color.gray;
        foreach (var node in dungeonGraph)
        {
            foreach (var neighbor in node.connectedRooms)
            {
                Gizmos.DrawLine(node.gridPosition, neighbor.gridPosition);
            }
        }

        // 2. Räume zentriert zeichnen (nutzt ScriptableObject-Farbe & Prefab-Status)
        foreach (var node in dungeonGraph)
        {
            DrawRoomGizmo(node);
        }
    }

    private Color GetRoomGizmoColor(RoomNode node)
    {
        if (node.prefabToSpawn != null)
        {
            return node.roomProfile != null ? node.roomProfile.gizmoColor : Color.cyan;
        }

        if (node.roomProfile != null)
        {
            return node.roomProfile.gizmoColor;
        }

        return node.type switch
        {
            RoomType.Start => Color.green,
            RoomType.Boss => Color.red,
            RoomType.Treasure => Color.yellow,
            _ => Color.blue
        };
    }

    private void DrawRoomGizmo(RoomNode node)
    {
        Gizmos.color = GetRoomGizmoColor(node);

        Vector3 center = new Vector3(node.gridPosition.x, node.gridPosition.y, 0f);
        Vector3 cubeSize = new Vector3(node.size.x, node.size.y, 0.1f);

        if (node.prefabToSpawn != null)
        {
            Gizmos.DrawWireCube(center, cubeSize);
        }
        else
        {
            Gizmos.DrawCube(center, cubeSize);
        }
    }
}
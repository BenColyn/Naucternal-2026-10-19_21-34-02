using System.Collections.Generic;
using UnityEngine;

public class GridWalkDungeonGenerator
{
    private HashSet<Vector2Int> occupiedCells = new HashSet<Vector2Int>();

    public List<RoomNode> GenerateGridDungeon(int targetRoomCount, List<RoomTypeSO> roomTypes, RoomTypeSO bossRoomType)
    {
        List<RoomNode> allNodes = new List<RoomNode>();
        occupiedCells.Clear();
        List<RoomNode> beginRoom = new List<RoomNode>();
        Dictionary<RoomTypeSO, int> spawnedCounts = new Dictionary<RoomTypeSO, int>();

        if (roomTypes == null || roomTypes.Count == 0)
        {
            Debug.LogWarning("Keine RoomTypeSO-Assets in roomTypes zugewiesen!");
        }

        // 1. Start-Raum im Zentrum (0,0) platzieren
        Vector2 currentGridPos = Vector2.zero;
        RoomNode startRoom = new RoomNode("Start_Room", RoomType.Start, new Vector2Int(3, 3));
        startRoom.gridPosition = currentGridPos;
        startRoom.distanceFromStart = 0;

        MarkAreaAsOccupied(currentGridPos, startRoom.size);
        allNodes.Add(startRoom);
        beginRoom.Add(startRoom);

        // 2. Der Grid-Walk (ohne Loop-Schleife)
        int attempts = 0;
        int maxAttempts = Mathf.Max(2000, targetRoomCount * 80);

        while (allNodes.Count < targetRoomCount && attempts < maxAttempts && beginRoom.Count > 0)
        {
            attempts++;

            RoomNode activeRoom = beginRoom[Random.Range(0, beginRoom.Count)];

            Vector2[] directions = { Vector2.down, Vector2.left, Vector2.right };
            Vector2 randomDir = directions[Random.Range(0, directions.Length)];

            int nextDepth = activeRoom.distanceFromStart + 1;
            RoomTypeSO chosenType = PickRoomTypeForWalk(roomTypes, spawnedCounts, nextDepth);
            if (chosenType == null)
                continue;

            Vector2Int roomSize = chosenType.GetRandomSize();
            currentGridPos = activeRoom.gridPosition;

            float distanceX = (activeRoom.size.x / 2f) + (roomSize.x / 2f) + 2f;
            float distanceY = (activeRoom.size.y / 2f) + (roomSize.y / 2f) + 2f;
            float stepDist = (randomDir.x != 0) ? distanceX : distanceY;
            Vector2 nextGridPos = currentGridPos + (randomDir * stepDist);

            if (IsAreaFree(nextGridPos, roomSize))
            {
                RoomNode newRoom = new RoomNode("Room_" + allNodes.Count, chosenType.category, roomSize);
                newRoom.gridPosition = nextGridPos;
                newRoom.distanceFromStart = nextDepth;
                newRoom.roomProfile = chosenType;
                newRoom.prefabToSpawn = chosenType.GetRandomPrefab();

                activeRoom.ConnectTo(newRoom);
                MarkAreaAsOccupied(nextGridPos, roomSize);
                allNodes.Add(newRoom);
                beginRoom.Add(newRoom);

                if (!spawnedCounts.ContainsKey(chosenType))
                    spawnedCounts[chosenType] = 0;
                spawnedCounts[chosenType]++;
            }
            else
            {
                bool hasAnyFreeNeighbor =
                    IsAreaFree(currentGridPos + directions[0] * distanceY, roomSize) ||
                    IsAreaFree(currentGridPos + directions[1] * distanceX, roomSize) ||
                    IsAreaFree(currentGridPos + directions[2] * distanceX, roomSize);

                if (!hasAnyFreeNeighbor)
                {
                    beginRoom.Remove(activeRoom);
                }
            }
        }

        ApplyBossCondition(allNodes, startRoom, bossRoomType);
        Debug.Log($"Grid-Walk beendet! Räume platziert: {allNodes.Count}");
        return allNodes;
    }

    private bool IsAreaFree(Vector2 centerPos, Vector2Int size)
    {
        Vector2 lowerLeftFloat = centerPos - new Vector2(size.x / 2f, size.y / 2f);
        Vector2Int lowerLeft = new Vector2Int(Mathf.RoundToInt(lowerLeftFloat.x), Mathf.RoundToInt(lowerLeftFloat.y));

        for (int x = 0; x < size.x + 1; x++)
        {
            for (int y = 0; y < size.y + 1; y++)
            {
                if (occupiedCells.Contains(lowerLeft + new Vector2Int(x, y))) return false;
            }
        }
        return true;
    }

    private void MarkAreaAsOccupied(Vector2 centerPos, Vector2Int size)
    {
        Vector2 lowerLeftFloat = centerPos - new Vector2(size.x / 2f, size.y / 2f);
        Vector2Int lowerLeft = new Vector2Int(Mathf.RoundToInt(lowerLeftFloat.x), Mathf.RoundToInt(lowerLeftFloat.y));

        for (int x = 0; x < size.x + 1; x++)
        {
            for (int y = 0; y < size.y + 1; y++)
            {
                occupiedCells.Add(lowerLeft + new Vector2Int(x, y));
            }
        }
    }

    private void ApplyBossCondition(List<RoomNode> nodes, RoomNode startNode, RoomTypeSO bossRoomType)
    {
        Queue<RoomNode> queue = new Queue<RoomNode>();
        foreach (var node in nodes) node.distanceFromStart = -1;

        startNode.distanceFromStart = 0;
        queue.Enqueue(startNode);
        RoomNode farthestNode = startNode;

        while (queue.Count > 0)
        {
            RoomNode current = queue.Dequeue();
            if (current.distanceFromStart > farthestNode.distanceFromStart)
            {
                farthestNode = current;
            }

            foreach (var neighbor in current.connectedRooms)
            {
                if (neighbor.distanceFromStart == -1)
                {
                    neighbor.distanceFromStart = current.distanceFromStart + 1;
                    queue.Enqueue(neighbor);
                }
            }
        }

        // Sicherheitshalber nicht den Startraum zum Boss machen, falls es nur 1 Raum gibt
        if (farthestNode == startNode) return;

        if (bossRoomType != null)
        {
            farthestNode.roomProfile = bossRoomType;
            farthestNode.type = bossRoomType.category;
            farthestNode.size = bossRoomType.GetRandomSize();
            farthestNode.prefabToSpawn = bossRoomType.GetRandomPrefab();
        }
        else
        {
            // Fallback, falls kein Boss-SO übergeben wurde
            farthestNode.roomProfile = null;
            farthestNode.prefabToSpawn = null;
            farthestNode.type = RoomType.Boss;
            farthestNode.size = new Vector2Int(5, 5);
        }
    }

    private RoomTypeSO PickRoomTypeForWalk(
        List<RoomTypeSO> availableTypes,
        Dictionary<RoomTypeSO, int> spawnedCounts,
        int currentDepth)
    {
        if (availableTypes == null || availableTypes.Count == 0)
            return null;

        List<RoomTypeSO> validCandidates = new List<RoomTypeSO>();
        float totalWeight = 0f;

        foreach (var typeSO in availableTypes)
        {
            //Alle Bedingungen prüfen, ob der Raumtyp für den Generator genutzt werden kann
            if (typeSO == null || !typeSO.allowInGridWalk || typeSO.spawnWeight <= 0f)
                continue;

            if (currentDepth < typeSO.minDistanceFromStart)
                continue;

            int currentCount = spawnedCounts.ContainsKey(typeSO) ? spawnedCounts[typeSO] : 0;
            if (typeSO.maxInstances >= 0 && currentCount >= typeSO.maxInstances)
                continue;

            validCandidates.Add(typeSO);
            totalWeight += typeSO.spawnWeight;
        }
        
        if (validCandidates.Count == 0 || totalWeight <= 0f)
            return null;
        // Zufällige Auswahl basierend auf Teilwahrscheinlichkeiten (spawnWeight)
        float roll = Random.Range(0f, totalWeight);
        float cumulative = 0f;

        foreach (var candidate in validCandidates)
        {
            cumulative += candidate.spawnWeight;
            if (roll <= cumulative)
                return candidate;
        }

        return validCandidates[validCandidates.Count - 1];
    }
}
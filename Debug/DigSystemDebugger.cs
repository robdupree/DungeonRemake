// DigSystemDebugger.cs - GEFIXTE VERSION
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using DK.Tasks;
using DK;

public class DigSystemDebugger : MonoBehaviour
{
    [Header("Debug Target")]
    [Tooltip("Klicke auf ein markiertes Tile um es zu debuggen")]
    public bool debugOnClick = true;

    [Header("Auto Debug")]
    [Tooltip("Debugge automatisch alle markierten Tiles")]
    public bool autoDebugAll = false;

    public Camera debugCamera;

    void Update()
    {
        if (debugOnClick && Input.GetMouseButtonDown(0))
        {
            DebugTileUnderMouse();
        }
    }

    void DebugTileUnderMouse()
    {
        if (debugCamera == null) debugCamera = Camera.main;

        Ray ray = debugCamera.ScreenPointToRay(Input.mousePosition);
        if (Physics.Raycast(ray, out RaycastHit hit))
        {
            Vector3Int tilePos = Vector3Int.FloorToInt(hit.point);

            Vector3Int[] candidates = new Vector3Int[]
            {
                tilePos,
                new Vector3Int(Mathf.RoundToInt(hit.point.x), Mathf.RoundToInt(hit.point.y), 0),
                new Vector3Int(Mathf.FloorToInt(hit.point.x), Mathf.FloorToInt(hit.point.y), 0),
                new Vector3Int(Mathf.CeilToInt(hit.point.x), Mathf.CeilToInt(hit.point.y), 0),
            };

            foreach (var candidate in candidates)
            {
                if (DigManager.Instance.tileMap.ContainsKey(candidate))
                {
                    DebugSpecificTile(candidate);
                    return;
                }
            }

            Debug.LogWarning($"[DigDebugger] Kein Tile gefunden bei {hit.point}. Teste nächstgelegenes Tile.");
            DebugNearestMarkedTile(hit.point);
        }
    }

    Vector3Int FindNearestMarkedTile(Vector3 worldPos)
    {
        Vector3Int nearestTile = Vector3Int.zero;
        float nearestDistance = float.MaxValue;

        foreach (var kvp in DigManager.Instance.tileMap)
        {
            if (kvp.Value.State == TileState.Wall_Marked)
            {
                Vector3 tileWorldPos = new Vector3(kvp.Key.x + 0.5f, 0, kvp.Key.y + 0.5f);
                float distance = Vector3.Distance(worldPos, tileWorldPos);

                if (distance < nearestDistance)
                {
                    nearestDistance = distance;
                    nearestTile = kvp.Key;
                }
            }
        }

        return nearestTile;
    }

    void DebugNearestMarkedTile(Vector3 worldPos)
    {
        Vector3Int nearestTile = FindNearestMarkedTile(worldPos);
        if (nearestTile != Vector3Int.zero)
        {
            Debug.Log($"[DigDebugger] Debugge nächstgelegenes markiertes Tile: {nearestTile}");
            DebugSpecificTile(nearestTile);
        }
        else
        {
            Debug.LogWarning("[DigDebugger] Keine markierten Tiles gefunden!");
        }
    }

    [ContextMenu("Debug All Marked Tiles")]
    public void DebugAllMarkedTiles()
    {
        Debug.Log("========== VOLLSTÄNDIGE DIG-SYSTEM DIAGNOSE ==========");

        var markedTiles = DigManager.Instance.tileMap
            .Where(kvp => kvp.Value.State == TileState.Wall_Marked)
            .ToList();

        Debug.Log($"Gefunden: {markedTiles.Count} markierte Tiles");

        int tilesWithTasks = 0;
        int tilesWithoutTasks = 0;
        int validTasks = 0;
        int invalidTasks = 0;

        foreach (var kvp in markedTiles)
        {
            Vector3Int pos = kvp.Key;
            var result = DebugSpecificTile(pos, false);

            if (result.HasTasks)
            {
                tilesWithTasks++;
                if (result.TasksAreValid) validTasks++;
                else invalidTasks++;
            }
            else
            {
                tilesWithoutTasks++;
            }
        }

        Debug.Log($"========== ZUSAMMENFASSUNG ==========");
        Debug.Log($"Markierte Tiles: {markedTiles.Count}");
        Debug.Log($"  - Mit Tasks: {tilesWithTasks} (Valid: {validTasks}, Invalid: {invalidTasks})");
        Debug.Log($"  - Ohne Tasks: {tilesWithoutTasks}");
        Debug.Log($"========================================");
    }

    public DebugResult DebugSpecificTile(Vector3Int pos, bool verbose = true)
    {
        var result = new DebugResult();

        if (verbose) Debug.Log($"========== DEBUG TILE {pos} ==========");

        // SCHRITT 1: Tile existiert?
        if (!DigManager.Instance.tileMap.TryGetValue(pos, out var tileData))
        {
            if (verbose) Debug.LogError($"❌ Tile {pos} existiert NICHT in DigManager.tileMap!");
            return result;
        }
        result.TileExists = true;

        if (verbose) Debug.Log($"✅ Tile existiert: State = {tileData.State}");

        // SCHRITT 2: Ist markiert?
        if (tileData.State != TileState.Wall_Marked)
        {
            if (verbose) Debug.LogWarning($"⚠️ Tile ist nicht markiert (State: {tileData.State})");
            return result;
        }
        result.IsMarked = true;

        // SCHRITT 3: Hat Adjacent Floor/Room?
        result.AdjacentTiles = AnalyzeAdjacentTiles(pos, verbose);
        result.HasAdjacentFloor = result.AdjacentTiles.Any(t => t.IsWalkable);

        if (verbose)
        {
            if (result.HasAdjacentFloor)
            {
                var walkableNeighbors = result.AdjacentTiles.Where(t => t.IsWalkable).ToList();
                Debug.Log($"✅ Hat {walkableNeighbors.Count} begehbare Nachbarn: " +
                         string.Join(", ", walkableNeighbors.Select(t => $"{t.Direction}({t.State})")));
            }
            else
            {
                Debug.LogWarning($"❌ Keine begehbaren Nachbarn gefunden!");
            }
        }

        // SCHRITT 4: Hat verfügbare Richtungen?
        var availableDirections = tileData.GetAvailableDirections();
        result.AvailableDirections = availableDirections.Count;

        if (verbose) Debug.Log($"Verfügbare Grab-Richtungen: {availableDirections.Count}");

        // SCHRITT 5: Existieren Tasks?
        var tasks = TaskManager.Instance.openTasks
            .Where(t => t.type == DigManager.Instance.digTaskType &&
                       t.location == new Vector2Int(pos.x, pos.y) &&
                       !t.isCompleted)
            .ToList();

        result.HasTasks = tasks.Count > 0;
        result.TaskCount = tasks.Count;

        if (verbose)
        {
            if (tasks.Count > 0)
            {
                Debug.Log($"✅ Hat {tasks.Count} Tasks");
                foreach (var task in tasks)
                {
                    Debug.Log($"  Task: Assigned={task.isAssigned}, Completed={task.isCompleted}, Progress={task.progress}");
                }
            }
            else
            {
                Debug.LogWarning($"❌ Keine Tasks gefunden für Tile {pos}!");
            }
        }

        // SCHRITT 6: Sind Tasks valid (TaskAssigner Sicht)?
        if (tasks.Count > 0)
        {
            result.TasksAreValid = SimulateTaskAssignerValidation(tasks.First(), verbose);
        }

        // SCHRITT 7: Sind Imps verfügbar?
        var availableImps = Object.FindObjectsByType<UnitAI>(FindObjectsSortMode.None)
            .Where(imp => imp.IsAvailable())
            .ToList();

        result.AvailableImps = availableImps.Count;

        if (verbose)
        {
            Debug.Log($"Verfügbare Imps: {availableImps.Count}");
            if (availableImps.Count > 0)
            {
                var nearestImp = availableImps
                    .OrderBy(imp => Vector3.Distance(imp.transform.position, new Vector3(pos.x, 0, pos.y)))
                    .First();
                var distance = Vector3.Distance(nearestImp.transform.position, new Vector3(pos.x, 0, pos.y));
                Debug.Log($"  Nähester Imp: {nearestImp.name} (Distanz: {distance:F1}m)");
            }
        }

        // DIAGNOSE
        if (verbose)
        {
            Debug.Log($"========== DIAGNOSE für {pos} ==========");
            if (!result.HasAdjacentFloor)
            {
                Debug.LogError($"🚨 PROBLEM: Tile hat keine begehbaren Nachbarn!");
                Debug.LogError($"   LÖSUNG: Baue einen Raum oder grabe einen Floor neben diesem Tile.");
            }
            else if (!result.HasTasks)
            {
                Debug.LogError($"🚨 PROBLEM: Tile hat begehbare Nachbarn aber keine Tasks!");
                Debug.LogError($"   LÖSUNG: DigManager.AddDigTask() wurde nicht aufgerufen oder fehlgeschlagen.");
            }
            else if (!result.TasksAreValid)
            {
                Debug.LogError($"🚨 PROBLEM: Tasks existieren aber TaskAssigner lehnt sie ab!");
                Debug.LogError($"   LÖSUNG: TaskAssigner.IsDigTaskValidAndAvailable() hat einen Bug.");
            }
            else if (result.AvailableImps == 0)
            {
                Debug.LogError($"🚨 PROBLEM: Tasks sind valid aber keine Imps verfügbar!");
                Debug.LogError($"   LÖSUNG: Spawne mehr Imps oder warte bis welche frei werden.");
            }
            else
            {
                Debug.Log($"✅ Tile scheint in Ordnung zu sein! Tasks sollten zugewiesen werden.");
            }
            Debug.Log($"=====================================");
        }

        return result;
    }

    List<AdjacentTileInfo> AnalyzeAdjacentTiles(Vector3Int pos, bool verbose)
    {
        var result = new List<AdjacentTileInfo>();
        var dirs = new[] {
            (Vector3Int.right, "RECHTS"),
            (Vector3Int.left, "LINKS"),
            (Vector3Int.up, "OBEN"),
            (Vector3Int.down, "UNTEN")
        };

        foreach (var (dir, name) in dirs)
        {
            var neighborPos = pos + dir;
            var info = new AdjacentTileInfo
            {
                Direction = name,
                Position = neighborPos
            };

            if (DigManager.Instance.tileMap.TryGetValue(neighborPos, out var neighborData))
            {
                info.Exists = true;
                info.State = neighborData.State;
                info.IsWalkable = IsWalkableTileState(neighborData.State);
            }
            else
            {
                info.Exists = false;
            }

            result.Add(info);

            if (verbose)
            {
                if (info.Exists)
                {
                    string walkableStatus = info.IsWalkable ? "✅ WALKABLE" : "❌ NOT WALKABLE";
                    Debug.Log($"  {name}: {info.State} {walkableStatus}");
                }
                else
                {
                    Debug.Log($"  {name}: KEIN TILE");
                }
            }
        }

        return result;
    }

    bool IsWalkableTileState(TileState state)
    {
        return state switch
        {
            TileState.Floor_Dug => true,
            TileState.Floor_Neutral => true,
            TileState.Floor_Conquered => true,
            TileState.Room_Treasury => true,
            TileState.Room_Lair => true,
            TileState.Room_Training => true,
            TileState.Room_Portal_Neutral => true,
            TileState.Room_Temple_Neutral => true,
            TileState.Room_Library_Neutral => true,
            TileState.Room_Armory_Neutral => true,
            TileState.Room_Portal_Player => true,
            TileState.Room_Temple_Player => true,
            TileState.Room_Library_Player => true,
            TileState.Room_Armory_Player => true,
            _ => false
        };
    }

    bool SimulateTaskAssignerValidation(Task task, bool verbose)
    {
        var pos = new Vector3Int(task.location.x, task.location.y, 0);

        if (!DigManager.Instance.tileMap.TryGetValue(pos, out var data))
        {
            if (verbose) Debug.LogWarning($"TaskAssigner würde Task ablehnen: Tile existiert nicht");
            return false;
        }

        if (data.State != TileState.Wall_Marked && data.State != TileState.Wall_BeingDug)
        {
            if (verbose) Debug.LogWarning($"TaskAssigner würde Task ablehnen: Falscher State ({data.State})");
            return false;
        }

        bool hasAdjacentWalkable = AnalyzeAdjacentTiles(pos, false).Any(t => t.IsWalkable);
        if (!hasAdjacentWalkable)
        {
            if (verbose) Debug.LogWarning($"TaskAssigner würde Task ablehnen: Keine begehbaren Nachbarn");
            return false;
        }

        if (verbose) Debug.Log($"✅ TaskAssigner würde Task akzeptieren");
        return true;
    }

    [ContextMenu("Force Create Tasks for All Marked Tiles")]
    public void ForceCreateTasksForAllMarkedTiles()
    {
        Debug.Log("========== FORCE CREATE TASKS ==========");

        int tilesFixed = 0;

        foreach (var kvp in DigManager.Instance.tileMap)
        {
            var pos = kvp.Key;
            var data = kvp.Value;

            if (data.State == TileState.Wall_Marked)
            {
                var existingTasks = TaskManager.Instance.openTasks
                    .Where(t => t.type == DigManager.Instance.digTaskType &&
                               t.location == new Vector2Int(pos.x, pos.y) &&
                               !t.isCompleted)
                    .Count();

                if (existingTasks == 0)
                {
                    var result = DebugSpecificTile(pos, false);
                    if (result.HasAdjacentFloor)
                    {
                        var availableDirections = data.GetAvailableDirections().Count;
                        var totalSlots = Mathf.Max(1, availableDirections * 3);

                        for (int i = 0; i < totalSlots; i++)
                        {
                            TaskManager.Instance.openTasks.Add(new Task
                            {
                                type = DigManager.Instance.digTaskType,
                                location = new Vector2Int(pos.x, pos.y),
                                isAssigned = false,
                                isCompleted = false,
                                progress = 0f
                            });
                        }

                        Debug.Log($"🔧 Force-created {totalSlots} tasks for tile {pos}");
                        tilesFixed++;
                    }
                }
            }
        }

        Debug.Log($"✅ {tilesFixed} Tiles mit Tasks versorgt");

        if (tilesFixed > 0)
        {
            var taskAssigner = FindFirstObjectByType<TaskAssigner>();
            if (taskAssigner != null)
            {
                taskAssigner.TriggerImmediateAssignment();
                Debug.Log("🔧 TaskAssigner getriggert");
            }
        }

        Debug.Log("========================================");
    }

    [ContextMenu("Debug Room Adjacent Logic")]
    public void DebugRoomAdjacentLogic()
    {
        Debug.Log("========== ROOM ADJACENT LOGIC TEST ==========");

        var roomTiles = DigManager.Instance.tileMap
            .Where(kvp => IsRoomTile(kvp.Value.State))
            .ToList();

        Debug.Log($"Gefunden: {roomTiles.Count} Room-Tiles");

        foreach (var roomTile in roomTiles)
        {
            Debug.Log($"Room {roomTile.Key} ({roomTile.Value.State}):");

            var dirs = new[] { Vector3Int.right, Vector3Int.left, Vector3Int.up, Vector3Int.down };
            foreach (var dir in dirs)
            {
                var adjacentPos = roomTile.Key + dir;
                if (DigManager.Instance.tileMap.TryGetValue(adjacentPos, out var adjacentData))
                {
                    if (adjacentData.State == TileState.Wall_Marked)
                    {
                        Debug.Log($"  Angrenzende markierte Wand: {adjacentPos}");

                        var tasks = TaskManager.Instance.openTasks
                            .Where(t => t.type == DigManager.Instance.digTaskType &&
                                       t.location == new Vector2Int(adjacentPos.x, adjacentPos.y) &&
                                       !t.isCompleted)
                            .Count();

                        Debug.Log($"    Tasks für diese Wand: {tasks}");

                        if (tasks == 0)
                        {
                            Debug.LogWarning($"    🚨 PROBLEM: Markierte Wand neben Room hat keine Tasks!");
                        }
                    }
                }
            }
        }

        Debug.Log("==============================================");
    }

    bool IsRoomTile(TileState state)
    {
        return state switch
        {
            TileState.Room_Treasury => true,
            TileState.Room_Lair => true,
            TileState.Room_Training => true,
            TileState.Room_Portal_Neutral => true,
            TileState.Room_Temple_Neutral => true,
            TileState.Room_Library_Neutral => true,
            TileState.Room_Armory_Neutral => true,
            TileState.Room_Portal_Player => true,
            TileState.Room_Temple_Player => true,
            TileState.Room_Library_Player => true,
            TileState.Room_Armory_Player => true,
            _ => false
        };
    }

    // Debug Result Classes
    public class DebugResult
    {
        public bool TileExists = false;
        public bool IsMarked = false;
        public bool HasAdjacentFloor = false;
        public bool HasTasks = false;
        public bool TasksAreValid = false;
        public int TaskCount = 0;
        public int AvailableDirections = 0;
        public int AvailableImps = 0;
        public List<AdjacentTileInfo> AdjacentTiles = new List<AdjacentTileInfo>();
    }

    public class AdjacentTileInfo
    {
        public string Direction;
        public Vector3Int Position;
        public bool Exists;
        public TileState State;
        public bool IsWalkable;
    }
}
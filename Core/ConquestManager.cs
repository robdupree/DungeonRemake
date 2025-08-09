using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Tilemaps;
using DK.Tasks;
using DK;

public class ConquestManager : MonoBehaviour
{
    public static ConquestManager Instance;

    [Header("Original Conquest System")]
    [Tooltip("Sekunden zum Erobern (wird aktuell nicht mehr verwendet)")]
    public float timeToConquer = 1f;

    [Tooltip("Tilemap für Conquest")]
    public Tilemap tilemap;

    [Tooltip("Floor-Tile für eroberte Felder")]
    public TileBase floorTile;

    [Tooltip("TaskType-Asset für Conquer-Tasks")]
    public TaskType conquerTaskType;

    [Header("Asset Conquest System")]
    [Tooltip("TaskType für Asset-Eroberung (Portal, Tempel etc.)")]
    public TaskType assetConquestTaskType;

    [Tooltip("Light Pillar Prefab für Assets")]
    public GameObject lightPillarPrefab;

    [Tooltip("Intervall für Asset-Prüfungen in Sekunden")]
    public float assetCheckInterval = 2f;

    // Original System
    private Dictionary<Vector3Int, GameObject> reservations = new();
    private static readonly Vector3Int[] CardinalDirs =
        { Vector3Int.right, Vector3Int.left, Vector3Int.up, Vector3Int.down };

    // Asset-Management
    private List<ConquerableAsset> registeredAssets = new List<ConquerableAsset>();
    private float lastAssetCheck = 0f;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        InvokeRepeating(nameof(ScanForConquerTasksExtended), 0f, 0.5f);
    }

    /// <summary>
    /// Erweiterte Task-Erstellung inklusive Asset-Prüfung
    /// </summary>
    void ScanForConquerTasksExtended()
    {
        // Original Tile-basierte Eroberung
        ScanForConquerTasks();

        // Asset-basierte Eroberung
        if (Time.time - lastAssetCheck > assetCheckInterval)
        {
            lastAssetCheck = Time.time;
            ScanForAssetConquestTasks();
        }
    }

    /// <summary>
    /// VERBESSERTE Tile-basierte Eroberung - unterstützt jetzt auch Rooms als Adjacent
    /// </summary>
    void ScanForConquerTasks()
    {
        var candidates = DigManager.Instance.tileMap
            .Where(kv => kv.Value.State == TileState.Floor_Neutral)
            .Select(kv => kv.Key)
            .Where(pos => HasAdjacentPlayerTerritory(pos))
            .ToList();

        foreach (var pos in candidates)
        {
            if (reservations.ContainsKey(pos))
                continue;

            if (TaskManager.Instance.openTasks.Any(t =>
                t.type == conquerTaskType && t.location == new Vector2Int(pos.x, pos.y)))
                continue;

            TaskManager.Instance.openTasks.Add(new Task
            {
                type = conquerTaskType,
                location = new Vector2Int(pos.x, pos.y),
                isAssigned = false,
                isCompleted = false,
                progress = 0f
            });

            Debug.Log($"[ConquestManager] Created Conquer-Task at {pos}");
        }
    }

    /// <summary>
    /// Erweiterte Adjacent-Prüfung die auch Rooms berücksichtigt
    /// </summary>
    bool HasAdjacentPlayerTerritory(Vector3Int pos)
    {
        return CardinalDirs.Any(d =>
        {
            var adj = pos + d;
            if (!DigManager.Instance.tileMap.TryGetValue(adj, out var dt))
                return false;

            // ERWEITERT: Player-Territorium umfasst jetzt auch Player-Rooms
            return dt.State == TileState.Floor_Dug ||
                   dt.State == TileState.Floor_Conquered ||
                   IsPlayerRoom(dt.State);
        });
    }

    /// <summary>
    /// Prüft ob es ein Player-Room ist
    /// </summary>
    bool IsPlayerRoom(TileState state)
    {
        return state switch
        {
            TileState.Room_Treasury => true,
            TileState.Room_Lair => true,
            TileState.Room_Training => true,
            TileState.Room_Portal_Player => true,
            TileState.Room_Temple_Player => true,
            TileState.Room_Library_Player => true,
            TileState.Room_Armory_Player => true,
            _ => false
        };
    }

    /// <summary>
    /// VERBESSERTE Asset-Eroberung mit besserer Task-Verwaltung
    /// </summary>
    void ScanForAssetConquestTasks()
    {
        if (assetConquestTaskType == null) return;

        foreach (var asset in registeredAssets.ToArray())
        {
            if (asset == null)
            {
                registeredAssets.Remove(asset);
                continue;
            }

            if (!asset.IsConquerable()) continue;

            // VERBESSERTE Task-Prüfung
            bool hasExistingTask = TaskManager.Instance.openTasks.Any(t =>
                t.type == assetConquestTaskType &&
                !t.isCompleted &&
                !t.isAssigned &&
                Vector3.Distance(new Vector3(t.location.x, 0, t.location.y), asset.transform.position) < 3f);

            if (hasExistingTask) continue;

            // VERBESSERTE Position für Asset Tasks
            var assetPos = asset.transform.position;
            TaskManager.Instance.openTasks.Add(new Task
            {
                type = assetConquestTaskType,
                location = new Vector2Int(Mathf.RoundToInt(assetPos.x), Mathf.RoundToInt(assetPos.z)),
                isAssigned = false,
                isCompleted = false,
                progress = 0f
            });

            Debug.Log($"[ConquestManager] Asset-Eroberungs-Task erstellt für: {asset.assetName} at {assetPos}");
        }
    }

    public bool TryReserveTile(GameObject imp, out Vector3Int pos)
    {
        pos = default;
        var ownPos = imp.transform.position;
        var free = DigManager.Instance.tileMap
            .Where(kv => kv.Value.State == TileState.Floor_Neutral && !reservations.ContainsKey(kv.Key))
            .Select(kv => kv.Key)
            .Where(p => HasAdjacentPlayerTerritory(p))
            .OrderBy(p => Vector3.Distance(ownPos, tilemap.GetCellCenterWorld(p)))
            .ToList();

        if (free.Count == 0)
            return false;

        pos = free[0];
        reservations[pos] = imp;
        Debug.Log($"[ConquestManager] {imp.name} reserviert Tile {pos} für Eroberung");
        return true;
    }

    public void FinishReservation(Vector3Int pos)
    {
        reservations.Remove(pos);
    }

    /// <summary>
    /// Konvertiert einen TileState zur entsprechenden Player-Version
    /// </summary>
    public TileState ConvertToPlayerState(TileState neutralState)
    {
        return neutralState switch
        {
            TileState.Floor_Neutral => TileState.Floor_Conquered,
            TileState.Room_Portal_Neutral => TileState.Room_Portal_Player,
            TileState.Room_Temple_Neutral => TileState.Room_Temple_Player,
            TileState.Room_Library_Neutral => TileState.Room_Library_Player,
            TileState.Room_Armory_Neutral => TileState.Room_Armory_Player,
            _ => neutralState
        };
    }

    /// <summary>
    /// Gibt das entsprechende Player-Tile für einen State zurück
    /// </summary>
    public TileBase GetPlayerTileForState(TileState playerState)
    {
        return playerState switch
        {
            TileState.Floor_Conquered => floorTile,
            TileState.Room_Portal_Player => floorTile,
            TileState.Room_Temple_Player => floorTile,
            TileState.Room_Library_Player => floorTile,
            TileState.Room_Armory_Player => floorTile,
            _ => floorTile
        };
    }

    /// <summary>
    /// Registriert ein eroberbares Asset
    /// </summary>
    public void RegisterAsset(ConquerableAsset asset)
    {
        if (!registeredAssets.Contains(asset))
        {
            registeredAssets.Add(asset);
            Debug.Log($"[ConquestManager] Asset registriert: {asset.assetName}");
        }
    }

    /// <summary>
    /// Entfernt ein Asset aus der Registrierung
    /// </summary>
    public void UnregisterAsset(ConquerableAsset asset)
    {
        registeredAssets.Remove(asset);
        Debug.Log($"[ConquestManager] Asset entfernt: {asset.assetName}");
    }

    /// <summary>
    /// Gibt das Light Pillar Prefab zurück
    /// </summary>
    public GameObject GetLightPillarPrefab()
    {
        return lightPillarPrefab;
    }

    /// <summary>
    /// Versucht eine Asset-Eroberung zu starten
    /// </summary>
    public bool TryStartAssetConquest(Vector3 impPosition, GameObject imp, out DK.Tasks.AssetConquestTask conquestTask)
    {
        conquestTask = null;

        // Finde nähestes eroberbares Asset
        ConquerableAsset nearestAsset = null;
        float nearestDistance = float.MaxValue;

        foreach (var asset in registeredAssets)
        {
            if (asset == null || !asset.IsConquerable()) continue;

            float distance = Vector3.Distance(impPosition, asset.transform.position);
            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearestAsset = asset;
            }
        }

        if (nearestAsset == null) return false;

        // Versuche Eroberung zu starten
        if (nearestAsset.TryStartConquest(imp, out Vector3 assignedPosition))
        {
            conquestTask = new DK.Tasks.AssetConquestTask(nearestAsset, assignedPosition);
            Debug.Log($"[ConquestManager] Asset-Eroberung gestartet: {nearestAsset.assetName}");
            return true;
        }

        return false;
    }

    /// <summary>
    /// Debugging: Zeigt alle eroberbaren Assets
    /// </summary>
    [ContextMenu("Debug Conquerable Assets")]
    public void DebugConquerableAssets()
    {
        Debug.Log($"[ConquestManager] Registrierte Assets: {registeredAssets.Count}");

        foreach (var asset in registeredAssets)
        {
            if (asset == null) continue;

            string status = asset.IsConquerable() ? "EROBERBAR" : "NICHT EROBERBAR";
            Debug.Log($"- {asset.assetName}: {asset.currentFaction}, {status}, Eroberer: {asset.GetConquerorCount()}/{asset.maxConquerors}");
        }
    }

    [ContextMenu("Debug Neutral Tile Conquest")]
    public void DebugNeutralTileConquest()
    {
        Debug.Log("========== NEUTRAL TILE CONQUEST DEBUG ==========");

        var neutralTiles = DigManager.Instance.tileMap
            .Where(kv => kv.Value.State == TileState.Floor_Neutral)
            .ToList();

        Debug.Log($"Neutral Tiles gefunden: {neutralTiles.Count}");

        int conquerable = 0;
        int reserved = 0;
        int withTasks = 0;

        foreach (var tile in neutralTiles)
        {
            var pos = tile.Key;
            bool hasAdjacent = HasAdjacentPlayerTerritory(pos);
            bool isReserved = reservations.ContainsKey(pos);
            bool hasTask = TaskManager.Instance.openTasks.Any(t =>
                t.type == conquerTaskType &&
                t.location == new Vector2Int(pos.x, pos.y) &&
                !t.isCompleted);

            if (hasAdjacent) conquerable++;
            if (isReserved) reserved++;
            if (hasTask) withTasks++;

            // Debug problematische Tiles
            if (hasAdjacent && !hasTask && !isReserved)
            {
                Debug.LogWarning($"  PROBLEM: Tile {pos} eroberbar aber keine Task! Adjacent check:");

                // Zeige welche Adjacent Tiles es gibt
                foreach (var dir in CardinalDirs)
                {
                    var adjPos = pos + dir;
                    if (DigManager.Instance.tileMap.TryGetValue(adjPos, out var adjData))
                    {
                        bool isPlayerTerritory = adjData.State == TileState.Floor_Dug ||
                                               adjData.State == TileState.Floor_Conquered ||
                                               IsPlayerRoom(adjData.State);

                        if (isPlayerTerritory)
                        {
                            Debug.Log($"    Adjacent Player Territory: {adjPos} ({adjData.State})");
                        }
                    }
                }
            }
        }

        Debug.Log($"STATISTIKEN:");
        Debug.Log($"  - Eroberbar (adjacent): {conquerable}");
        Debug.Log($"  - Reserviert: {reserved}");
        Debug.Log($"  - Mit Tasks: {withTasks}");
        Debug.Log($"  - Problematisch (eroberbar ohne Task): {conquerable - withTasks - reserved}");
        Debug.Log("===============================================");
    }

    [ContextMenu("Debug Asset Conquest Status")]
    public void DebugAssetConquestStatus()
    {
        Debug.Log("========== ASSET CONQUEST DEBUG ==========");

        Debug.Log($"Registrierte Assets: {registeredAssets.Count}");

        foreach (var asset in registeredAssets)
        {
            if (asset == null) continue;

            bool isConquerable = asset.IsConquerable();
            int conquerorCount = asset.GetConquerorCount();
            string status = isConquerable ? "EROBERBAR" : "NICHT EROBERBAR";

            Debug.Log($"- {asset.assetName}:");
            Debug.Log($"  Faction: {asset.currentFaction}");
            Debug.Log($"  Status: {status}");
            Debug.Log($"  Eroberer: {conquerorCount}/{asset.maxConquerors}");
            Debug.Log($"  Position: {asset.transform.position}");
        }

        // Asset Tasks zählen
        var assetTasks = TaskManager.Instance.openTasks
            .Where(t => t.type == assetConquestTaskType && !t.isCompleted)
            .ToList();

        Debug.Log($"\nAsset Conquest Tasks: {assetTasks.Count}");
        foreach (var task in assetTasks)
        {
            Debug.Log($"  Task at {task.location}, Assigned: {task.isAssigned}");
        }

        Debug.Log("========================================");
    }

    [ContextMenu("Fix Missing Neutral Tile Tasks")]
    public void FixMissingNeutralTileTasks()
    {
        Debug.Log("========== FIX MISSING NEUTRAL TILE TASKS ==========");

        int tasksCreated = 0;

        var neutralTiles = DigManager.Instance.tileMap
            .Where(kv => kv.Value.State == TileState.Floor_Neutral)
            .Where(kv => HasAdjacentPlayerTerritory(kv.Key))
            .Where(kv => !reservations.ContainsKey(kv.Key))
            .ToList();

        foreach (var tile in neutralTiles)
        {
            var pos = tile.Key;

            // Prüfe ob Task bereits existiert
            bool hasTask = TaskManager.Instance.openTasks.Any(t =>
                t.type == conquerTaskType &&
                t.location == new Vector2Int(pos.x, pos.y) &&
                !t.isCompleted);

            if (!hasTask)
            {
                TaskManager.Instance.openTasks.Add(new Task
                {
                    type = conquerTaskType,
                    location = new Vector2Int(pos.x, pos.y),
                    isAssigned = false,
                    isCompleted = false,
                    progress = 0f
                });

                tasksCreated++;
                Debug.Log($"🔧 Task erstellt für Neutral Tile {pos}");
            }
        }

        Debug.Log($"✅ {tasksCreated} Tasks für Neutral Tiles erstellt");

        if (tasksCreated > 0)
        {
            // TaskAssigner triggern
            var taskAssigner = FindFirstObjectByType<TaskAssigner>();
            if (taskAssigner != null)
            {
                taskAssigner.TriggerImmediateAssignment();
                Debug.Log("🔧 TaskAssigner getriggert");
            }
        }

        Debug.Log("===================================================");
    }
}
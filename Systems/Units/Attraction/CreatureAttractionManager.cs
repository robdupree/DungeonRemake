// CreatureAttractionManager.cs - COMPLETE mit NavMesh-Support
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class CreatureAttractionManager : MonoBehaviour
{
    public static CreatureAttractionManager Instance;

    [Header("Creature Definitions")]
    public CreatureDefinition[] allCreatures;

    [Header("Portal Settings")]
    public Transform[] portals;
    public float baseCheckInterval = 10f;

    [Header("Debug")]
    public bool enableDebugLogs = true;

    private Dictionary<CreatureType, List<GameObject>> spawnedCreatures = new();

    void Awake()
    {
        Instance = this;
        InitializeCreatureTracking();
        AutoFindPortals();
    }

    void AutoFindPortals()
    {
        GameObject[] foundPortals = GameObject.FindGameObjectsWithTag("Portal");

        if (foundPortals.Length > 0)
        {
            portals = new Transform[foundPortals.Length];
            for (int i = 0; i < foundPortals.Length; i++)
            {
                portals[i] = foundPortals[i].transform;

                // Stelle sicher dass Portal einen CreaturePortalHandler hat
                var portalHandler = foundPortals[i].GetComponent<CreaturePortalHandler>();
                if (portalHandler == null)
                {
                    foundPortals[i].AddComponent<CreaturePortalHandler>();
                    Debug.Log($"[CreatureAttraction] CreaturePortalHandler zu Portal {foundPortals[i].name} hinzugefügt");
                }
            }
            Debug.Log($"[CreatureAttraction] {foundPortals.Length} Portale automatisch gefunden");
        }
        else
        {
            Debug.LogWarning("[CreatureAttraction] KEINE PORTALE gefunden! Prüfe 'Portal' Tag");
            portals = new Transform[0];
        }
    }

    void Start()
    {
        InvokeRepeating(nameof(CheckForCreatureAttraction), baseCheckInterval, baseCheckInterval);
    }

    void InitializeCreatureTracking()
    {
        spawnedCreatures.Clear();
        foreach (var creature in allCreatures)
        {
            if (creature != null && !spawnedCreatures.ContainsKey(creature.creatureType))
            {
                spawnedCreatures[creature.creatureType] = new List<GameObject>();
            }
        }
    }

    void CheckForCreatureAttraction()
    {
        if (enableDebugLogs)
        {
            Debug.Log($"[CreatureAttraction] Checking creature attraction... Controlled portals: {GetControlledPortalCount()}");
        }

        foreach (var creatureDef in allCreatures)
        {
            if (creatureDef != null && ShouldCheckCreature(creatureDef))
            {
                CheckCreatureRequirements(creatureDef);
            }
        }
    }

    bool ShouldCheckCreature(CreatureDefinition creature)
    {
        CleanupDestroyedCreatures(creature.creatureType);
        int currentCount = spawnedCreatures[creature.creatureType].Count;

        if (currentCount >= creature.maxInstances)
        {
            if (enableDebugLogs)
            {
                Debug.Log($"[CreatureAttraction] {creature.creatureName}: Max instances reached ({currentCount}/{creature.maxInstances})");
            }
            return false;
        }

        // Portal-Kreaturen nur wenn Portal verfügbar ist
        if (creature.requirements.spawnMethod == SpawnMethod.Portal)
        {
            int controlledPortals = GetControlledPortalCount();
            if (controlledPortals == 0)
            {
                if (enableDebugLogs)
                {
                    Debug.Log($"[CreatureAttraction] {creature.creatureName}: Keine kontrollierten Portale verfügbar");
                }
                return false;
            }
        }

        bool shouldSpawn = Random.value < creature.spawnChance;
        if (enableDebugLogs && shouldSpawn)
        {
            Debug.Log($"[CreatureAttraction] {creature.creatureName}: Spawn-Check passed ({creature.spawnChance * 100:F1}% chance)");
        }

        return shouldSpawn;
    }

    void CheckCreatureRequirements(CreatureDefinition creature)
    {
        if (!AreRequirementsMet(creature.requirements))
        {
            if (enableDebugLogs)
            {
                Debug.Log($"[CreatureAttraction] {creature.creatureName}: Requirements not met");
            }
            return;
        }

        SpawnCreature(creature);
    }

    bool AreRequirementsMet(CreatureRequirement requirements)
    {
        // PORTAL-ANFORDERUNGEN
        if (requirements.requiresPortal || requirements.spawnMethod == SpawnMethod.Portal)
        {
            int controlledPortals = GetControlledPortalCount();
            int minRequired = Mathf.Max(requirements.minControlledPortals, 1);

            if (controlledPortals < minRequired)
            {
                LogDebug($"Portal requirement not met: {controlledPortals}/{minRequired} controlled portals");
                return false;
            }
        }

        // RAUM-ANFORDERUNGEN
        foreach (var roomReq in requirements.roomRequirements)
        {
            if (!IsRoomRequirementMet(roomReq))
            {
                LogDebug($"Room requirement not met: {roomReq.roomType}, min size: {roomReq.minSize}");
                return false;
            }
        }

        // KREATUR-ANFORDERUNGEN
        foreach (var requiredCreature in requirements.requiredCreaturesPresent)
        {
            if (!IsCreaturePresent(requiredCreature))
            {
                LogDebug($"Required creature not present: {requiredCreature}");
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Portal-Kontrolle-Prüfung - PUBLIC für externe Zugriffe
    /// </summary>
    public int GetControlledPortalCount()
    {
        if (portals == null) return 0;

        int controlledCount = 0;
        foreach (var portal in portals)
        {
            if (portal == null) continue;

            var portalHandler = portal.GetComponent<CreaturePortalHandler>();
            if (portalHandler != null && portalHandler.IsAvailableForSpawning())
            {
                controlledCount++;
                LogDebug($"Portal {portal.name} ist kontrolliert und verfügbar");
            }
            else if (portalHandler == null)
            {
                LogDebug($"Portal {portal.name} hat keinen CreaturePortalHandler!");
            }
            else
            {
                LogDebug($"Portal {portal.name} nicht verfügbar für Spawning");
            }
        }

        LogDebug($"Kontrollierte Portale: {controlledCount}/{portals.Length}");
        return controlledCount;
    }

    /// <summary>
    /// Creature-Spawning mit Portal-Integration
    /// </summary>
    void SpawnCreature(CreatureDefinition creature)
    {
        if (creature.prefab == null)
        {
            Debug.LogError($"[CreatureAttraction] {creature.creatureName} hat kein Prefab!");
            return;
        }

        // Für Portal-Spawns: Verwende Portal-System
        if (creature.requirements.spawnMethod == SpawnMethod.Portal)
        {
            SpawnCreatureViaPortal(creature);
        }
        else
        {
            // Andere Spawn-Methoden
            SpawnCreatureDirectly(creature);
        }
    }

    /// <summary>
    /// Spawnt Kreatur über Portal-System
    /// </summary>
    void SpawnCreatureViaPortal(CreatureDefinition creature)
    {
        var availablePortals = GetAvailablePortals();
        if (availablePortals.Count == 0)
        {
            Debug.LogWarning($"[CreatureAttraction] Keine verfügbaren Portale für {creature.creatureName}");
            return;
        }

        // Wähle zufälliges verfügbares Portal
        var selectedPortal = availablePortals[Random.Range(0, availablePortals.Count)];
        var portalHandler = selectedPortal.GetComponent<CreaturePortalHandler>();

        if (portalHandler != null)
        {
            // WICHTIG: Verwende Portal's Spawn-System
            GameObject spawnedCreature = portalHandler.SpawnCreatureAtPortal(creature.prefab);

            if (spawnedCreature != null)
            {
                // Kreatur zur Tracking-Liste hinzufügen
                RegisterSpawnedCreature(spawnedCreature, creature.creatureType);
                LogDebug($"{creature.creatureName} über Portal {selectedPortal.name} gespawnt");
            }
        }
        else
        {
            Debug.LogError($"[CreatureAttraction] Portal {selectedPortal.name} hat keinen Handler!");
        }
    }

    /// <summary>
    /// Spawnt Kreatur direkt (für Nicht-Portal Spawns) - MIT NavMesh-Setup
    /// </summary>
    void SpawnCreatureDirectly(CreatureDefinition creature)
    {
        Vector3 spawnPosition = GetSpawnPosition(creature);

        if (spawnPosition != Vector3.zero)
        {
            GameObject spawned = Instantiate(creature.prefab, spawnPosition, Quaternion.identity);

            // KRITISCH: NavMesh-Setup für gespawnte Kreatur
            StartCoroutine(SetupSpawnedCreatureNavMesh(spawned, creature));

            // Registriere bei Tracking
            RegisterSpawnedCreature(spawned, creature.creatureType);

            LogDebug($"{creature.creatureName} direkt gespawnt bei {spawnPosition}");

            // WICHTIG: Auch direkte Spawns bei ArrivalManager registrieren
            if (CreatureArrivalManager.Instance != null)
            {
                CreatureArrivalManager.Instance.RegisterNewCreature(spawned);
            }
        }
    }

    /// <summary>
    /// NEUE COROUTINE: NavMesh-Setup für gespawnte Kreaturen
    /// </summary>
    IEnumerator SetupSpawnedCreatureNavMesh(GameObject creature, CreatureDefinition creatureDef)
    {
        if (creature == null) yield break;

        var unitAI = creature.GetComponent<DK.UnitAI>();
        var navAgent = creature.GetComponent<UnityEngine.AI.NavMeshAgent>();

        if (unitAI == null)
        {
            Debug.LogError($"[CreatureAttraction] {creature.name} hat kein UnitAI Component!");
            yield break;
        }

        if (navAgent == null)
        {
            Debug.LogError($"[CreatureAttraction] {creature.name} hat kein NavMeshAgent Component!");
            yield break;
        }

        Debug.Log($"[CreatureAttraction] Setup NavMesh für {creature.name}...");

        // Schritt 1: Warte einen Frame für Unity-Initialisierung
        yield return null;

        // Schritt 2: Prüfe NavMesh-Status
        int retryCount = 0;
        while (retryCount < 10)
        {
            if (navAgent.isOnNavMesh)
            {
                Debug.Log($"[CreatureAttraction] ✅ {creature.name} erfolgreich auf NavMesh platziert");
                break;
            }

            // Versuche NavMesh-Position zu finden
            if (UnityEngine.AI.NavMesh.SamplePosition(creature.transform.position, out UnityEngine.AI.NavMeshHit hit, 3f, UnityEngine.AI.NavMesh.AllAreas))
            {
                creature.transform.position = hit.position;
                Debug.Log($"[CreatureAttraction] {creature.name} auf NavMesh-Position {hit.position} verschoben");

                yield return new WaitForSeconds(0.1f);

                if (navAgent.isOnNavMesh)
                {
                    break;
                }
            }

            retryCount++;
            yield return new WaitForSeconds(0.2f);
        }

        // Schritt 3: NavMeshAgent aktivieren und konfigurieren
        if (navAgent.isOnNavMesh)
        {
            navAgent.enabled = true;
            navAgent.isStopped = false;

            // Basis-Konfiguration für Kreaturen
            navAgent.speed = 3.5f;
            navAgent.acceleration = 8f;
            navAgent.angularSpeed = 120f;
            navAgent.stoppingDistance = 0.5f;

            Debug.Log($"[CreatureAttraction] ✅ NavMeshAgent für {creature.name} konfiguriert");
        }
        else
        {
            Debug.LogError($"[CreatureAttraction] ❌ Konnte {creature.name} nicht auf NavMesh platzieren!");

            // Fallback: Teleportiere zu einem sicheren Spawn-Punkt
            Vector3 safeSpawn = FindSafeSpawnPoint();
            if (safeSpawn != Vector3.zero)
            {
                creature.transform.position = safeSpawn;
                Debug.LogWarning($"[CreatureAttraction] {creature.name} zu sicherem Spawn-Punkt teleportiert: {safeSpawn}");
            }
        }
    }

    /// <summary>
    /// HILFSMETHODE: Findet sicheren NavMesh-Spawn-Punkt
    /// </summary>
    Vector3 FindSafeSpawnPoint()
    {
        // Versuche Spawn-Punkte um das Dungeonherz herum
        if (CreatureArrivalManager.Instance?.dungeonHeart != null)
        {
            Vector3 heartPos = CreatureArrivalManager.Instance.dungeonHeart.position;

            for (int i = 0; i < 8; i++)
            {
                float angle = i * 45f * Mathf.Deg2Rad;
                Vector3 testPos = heartPos + new Vector3(Mathf.Cos(angle) * 5f, 0f, Mathf.Sin(angle) * 5f);

                if (UnityEngine.AI.NavMesh.SamplePosition(testPos, out UnityEngine.AI.NavMeshHit hit, 2f, UnityEngine.AI.NavMesh.AllAreas))
                {
                    return hit.position;
                }
            }
        }

        // Fallback: Suche in DigManager für begehbare Tiles
        if (DigManager.Instance?.tileMap != null)
        {
            var walkableTiles = DigManager.Instance.tileMap
                .Where(kvp => kvp.Value.State == TileState.Floor_Dug || kvp.Value.State == TileState.Floor_Conquered)
                .Select(kvp => kvp.Key)
                .Take(10)
                .ToList();

            foreach (var tilePos in walkableTiles)
            {
                if (DigManager.Instance?.tileController?.tilemap != null)
                {
                    Vector3 worldPos = DigManager.Instance.tileController.tilemap.GetCellCenterWorld(tilePos);

                    if (UnityEngine.AI.NavMesh.SamplePosition(worldPos, out UnityEngine.AI.NavMeshHit hit, 2f, UnityEngine.AI.NavMesh.AllAreas))
                    {
                        return hit.position;
                    }
                }
            }
        }

        return Vector3.zero;
    }

    /// <summary>
    /// Gibt verfügbare Portale zurück
    /// </summary>
    List<Transform> GetAvailablePortals()
    {
        var availablePortals = new List<Transform>();

        if (portals == null) return availablePortals;

        foreach (var portal in portals)
        {
            if (portal == null) continue;

            var portalHandler = portal.GetComponent<CreaturePortalHandler>();
            if (portalHandler != null && portalHandler.IsAvailableForSpawning())
            {
                availablePortals.Add(portal);
            }
        }

        return availablePortals;
    }

    // ALLE BESTEHENDEN HILFSMETHODEN BLEIBEN UNVERÄNDERT
    bool IsRoomRequirementMet(RoomRequirement roomReq)
    {
        var rooms = FindRoomsOfType(roomReq.roomType);

        foreach (var room in rooms)
        {
            int roomSize = GetRoomSize(room);

            if (roomReq.isExactSize)
            {
                var dimensions = GetRoomDimensions(room);
                if (dimensions.x == roomReq.exactDimensions.x &&
                    dimensions.y == roomReq.exactDimensions.y)
                {
                    return true;
                }
            }
            else if (roomSize >= roomReq.minSize)
            {
                return true;
            }
        }

        return false;
    }

    List<List<Vector3Int>> FindRoomsOfType(TileState roomType)
    {
        var rooms = new List<List<Vector3Int>>();
        var visitedTiles = new HashSet<Vector3Int>();

        if (DigManager.Instance?.tileMap == null) return rooms;

        foreach (var kvp in DigManager.Instance.tileMap)
        {
            var pos = kvp.Key;
            var data = kvp.Value;

            if (data.State == roomType && !visitedTiles.Contains(pos))
            {
                var room = FloodFillRoom(pos, roomType, visitedTiles);
                if (room.Count > 0)
                {
                    rooms.Add(room);
                }
            }
        }

        return rooms;
    }

    List<Vector3Int> FloodFillRoom(Vector3Int startPos, TileState roomType, HashSet<Vector3Int> visited)
    {
        var room = new List<Vector3Int>();
        var queue = new Queue<Vector3Int>();
        queue.Enqueue(startPos);

        var directions = new Vector3Int[]
        {
            Vector3Int.right, Vector3Int.left, Vector3Int.up, Vector3Int.down
        };

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();

            if (visited.Contains(current))
                continue;

            if (!DigManager.Instance.tileMap.TryGetValue(current, out var data) ||
                data.State != roomType)
                continue;

            visited.Add(current);
            room.Add(current);

            foreach (var dir in directions)
            {
                var neighbor = current + dir;
                if (!visited.Contains(neighbor))
                {
                    queue.Enqueue(neighbor);
                }
            }
        }

        return room;
    }

    int GetRoomSize(List<Vector3Int> room)
    {
        return room.Count;
    }

    Vector2Int GetRoomDimensions(List<Vector3Int> room)
    {
        if (room.Count == 0) return Vector2Int.zero;

        int minX = room.Min(pos => pos.x);
        int maxX = room.Max(pos => pos.x);
        int minY = room.Min(pos => pos.y);
        int maxY = room.Max(pos => pos.y);

        return new Vector2Int(maxX - minX + 1, maxY - minY + 1);
    }

    bool IsCreaturePresent(CreatureType creatureType)
    {
        CleanupDestroyedCreatures(creatureType);
        return spawnedCreatures.ContainsKey(creatureType) && spawnedCreatures[creatureType].Count > 0;
    }

    Vector3 GetSpawnPosition(CreatureDefinition creature)
    {
        switch (creature.requirements.spawnMethod)
        {
            case SpawnMethod.Portal:
                return GetPortalSpawnPosition();
            case SpawnMethod.Prison:
                return GetRoomSpawnPosition(TileState.Room_Prison);
            case SpawnMethod.TortureChamber:
                return GetRoomSpawnPosition(TileState.Room_TortureChamber);
            case SpawnMethod.Temple:
                return GetRoomSpawnPosition(TileState.Room_Temple);
            case SpawnMethod.Graveyard:
                return GetRoomSpawnPosition(TileState.Room_Graveyard);
            case SpawnMethod.Training:
                return GetRoomSpawnPosition(TileState.Room_Training);
            case SpawnMethod.Wilderness:
                return GetWildernessSpawnPosition();
            case SpawnMethod.Summoning:
                return GetRoomSpawnPosition(TileState.Room_Library);
            default:
                return GetPortalSpawnPosition();
        }
    }

    Vector3 GetPortalSpawnPosition()
    {
        var availablePortals = GetAvailablePortals();
        if (availablePortals.Count > 0)
        {
            var portal = availablePortals[Random.Range(0, availablePortals.Count)];
            return portal.position;
        }
        return Vector3.zero;
    }

    Vector3 GetRoomSpawnPosition(TileState roomType)
    {
        var rooms = FindRoomsOfType(roomType);
        if (rooms.Count > 0)
        {
            var room = rooms[Random.Range(0, rooms.Count)];
            if (room.Count > 0)
            {
                var randomTile = room[Random.Range(0, room.Count)];
                return DigManager.Instance.tileController.tilemap.GetCellCenterWorld(randomTile);
            }
        }
        return Vector3.zero;
    }

    Vector3 GetWildernessSpawnPosition()
    {
        var floorTiles = DigManager.Instance.tileMap
            .Where(kvp => kvp.Value.State == TileState.Floor_Dug || kvp.Value.State == TileState.Floor_Neutral)
            .Select(kvp => kvp.Key)
            .ToList();

        if (floorTiles.Count > 0)
        {
            var randomTile = floorTiles[Random.Range(0, floorTiles.Count)];
            return DigManager.Instance.tileController.tilemap.GetCellCenterWorld(randomTile);
        }

        return GetPortalSpawnPosition(); // Fallback
    }

    void CleanupDestroyedCreatures(CreatureType creatureType)
    {
        if (spawnedCreatures.ContainsKey(creatureType))
        {
            spawnedCreatures[creatureType].RemoveAll(creature => creature == null);
        }
    }

    void LogDebug(string message)
    {
        if (enableDebugLogs)
        {
            Debug.Log($"[CreatureAttraction] {message}");
        }
    }

    // PUBLIC API für externe Integration
    public void TriggerCreatureAttractionCheck()
    {
        Debug.Log("[CreatureAttraction] Manual creature check triggered");
        CheckForCreatureAttraction();
    }

    public bool CheckRequirements(CreatureRequirement requirements)
    {
        return AreRequirementsMet(requirements);
    }

    public int GetCreatureCount(CreatureType creatureType)
    {
        CleanupDestroyedCreatures(creatureType);
        return spawnedCreatures.ContainsKey(creatureType) ? spawnedCreatures[creatureType].Count : 0;
    }

    /// <summary>
    /// Registriert gespawnte Kreatur für Tracking
    /// </summary>
    public void RegisterSpawnedCreature(GameObject creature, CreatureType creatureType)
    {
        if (creature == null) return;

        if (!spawnedCreatures.ContainsKey(creatureType))
        {
            spawnedCreatures[creatureType] = new List<GameObject>();
        }

        spawnedCreatures[creatureType].Add(creature);
        LogDebug($"Registered spawned creature: {creature.name} ({creatureType})");
    }

    // === DEBUG METHODEN FÜR NAVMESH-PROBLEME ===

    [ContextMenu("🔍 Debug NavMesh Status")]
    public void DebugNavMeshStatus()
    {
        Debug.Log("========== NAVMESH STATUS DEBUG ==========");

        var allCreatures = FindObjectsByType<DK.UnitAI>(FindObjectsSortMode.None);
        Debug.Log($"Gefundene Kreaturen: {allCreatures.Length}");

        foreach (var creature in allCreatures)
        {
            var navAgent = creature.GetComponent<UnityEngine.AI.NavMeshAgent>();
            if (navAgent != null)
            {
                Debug.Log($"{creature.name}:");
                Debug.Log($"  - NavMesh isOnNavMesh: {navAgent.isOnNavMesh}");
                Debug.Log($"  - NavMesh enabled: {navAgent.enabled}");
                Debug.Log($"  - NavMesh isStopped: {navAgent.isStopped}");
                Debug.Log($"  - Position: {creature.transform.position}");

                if (navAgent.isOnNavMesh)
                {
                    Debug.Log($"  - ✅ NavMesh OK");
                }
                else
                {
                    Debug.LogWarning($"  - ❌ NavMesh PROBLEM!");

                    // Versuche Fix
                    if (UnityEngine.AI.NavMesh.SamplePosition(creature.transform.position, out UnityEngine.AI.NavMeshHit hit, 5f, UnityEngine.AI.NavMesh.AllAreas))
                    {
                        Debug.Log($"  - 🔧 Mögliche Fix-Position: {hit.position}");
                    }
                }
            }
            else
            {
                Debug.LogError($"{creature.name}: KEIN NavMeshAgent!");
            }
        }
        Debug.Log("=========================================");
    }

    [ContextMenu("🚨 Fix All Creature NavMesh")]
    public void FixAllCreatureNavMesh()
    {
        var allCreatures = FindObjectsByType<DK.UnitAI>(FindObjectsSortMode.None);
        Debug.Log($"Fixe NavMesh für {allCreatures.Length} Kreaturen...");

        foreach (var creature in allCreatures)
        {
            var navAgent = creature.GetComponent<UnityEngine.AI.NavMeshAgent>();
            if (navAgent != null && !navAgent.isOnNavMesh)
            {
                if (UnityEngine.AI.NavMesh.SamplePosition(creature.transform.position, out UnityEngine.AI.NavMeshHit hit, 5f, UnityEngine.AI.NavMesh.AllAreas))
                {
                    creature.transform.position = hit.position;
                    Debug.Log($"✅ {creature.name} auf NavMesh repositioniert");
                }
            }
        }
    }

    // BESTEHENDE DEBUG METHODEN
    [ContextMenu("🔍 Debug Portal Status")]
    public void DebugPortalStatus()
    {
        Debug.Log("========== PORTAL STATUS DEBUG ==========");
        Debug.Log($"Total Portals Found: {portals?.Length ?? 0}");

        if (portals != null)
        {
            foreach (var portal in portals)
            {
                if (portal == null) continue;

                var handler = portal.GetComponent<CreaturePortalHandler>();
                if (handler != null)
                {
                    Debug.Log($"Portal: {portal.name}");
                    Debug.Log($"  - Controlled: {handler.isControlledByPlayer}");
                    Debug.Log($"  - Available: {handler.IsAvailableForSpawning()}");
                    Debug.Log($"  - Position: {portal.position}");
                }
                else
                {
                    Debug.LogWarning($"Portal {portal.name} has NO CreaturePortalHandler!");
                }
            }
        }

        Debug.Log($"Controlled Portals: {GetControlledPortalCount()}");
        Debug.Log("========================================");
    }

    [ContextMenu("🧪 Test Fledermaus Spawn")]
    public void TestFledermausSpawn()
    {
        Debug.Log("========== FLEDERMAUS SPAWN TEST ==========");

        var fledermausDef = allCreatures?.FirstOrDefault(c => c.creatureType == CreatureType.Fledermaus);
        if (fledermausDef == null)
        {
            Debug.LogError("Fledermaus Definition nicht gefunden!");
            return;
        }

        Debug.Log($"Fledermaus Requirements:");
        Debug.Log($"  - Requires Portal: {fledermausDef.requirements.requiresPortal}");
        Debug.Log($"  - Min Portals: {fledermausDef.requirements.minControlledPortals}");
        Debug.Log($"  - Spawn Method: {fledermausDef.requirements.spawnMethod}");

        int controlledPortals = GetControlledPortalCount();
        Debug.Log($"Controlled Portals: {controlledPortals}");

        bool requirementsMet = AreRequirementsMet(fledermausDef.requirements);
        Debug.Log($"Requirements Met: {requirementsMet}");

        if (requirementsMet && fledermausDef.prefab != null)
        {
            Debug.Log("🚀 FORCE SPAWNING FLEDERMAUS FOR TEST");
            SpawnCreature(fledermausDef);
        }
        else if (fledermausDef.prefab == null)
        {
            Debug.LogError("Fledermaus Prefab ist NULL!");
        }

        Debug.Log("=================");
    }

    // === SPEZIELLE SPAWN-EVENTS ===
    public void OnCreatureDiedInPrison(GameObject creature)
    {
        var ghoulDef = allCreatures?.FirstOrDefault(c => c.creatureType == CreatureType.Ghoul);
        if (ghoulDef != null)
        {
            SpawnCreature(ghoulDef);
            LogDebug($"Ghoul spawned from prison death of {creature.name}");
        }
    }

    public void OnCreatureDiedInTorture(GameObject creature)
    {
        var bansheeDef = allCreatures?.FirstOrDefault(c => c.creatureType == CreatureType.Banshee);
        if (bansheeDef != null)
        {
            SpawnCreature(bansheeDef);
            LogDebug($"Banshee spawned from torture death of {creature.name}");
        }
    }

    public void OnCreatureSacrificed(CreatureType[] sacrificedCreatures)
    {
        foreach (var creatureDef in allCreatures)
        {
            if (creatureDef.requirements.spawnMethod == SpawnMethod.Temple &&
                creatureDef.requirements.requiredCreaturesSacrifice != null &&
                creatureDef.requirements.requiredCreaturesSacrifice.SequenceEqual(sacrificedCreatures))
            {
                SpawnCreature(creatureDef);
                LogDebug($"Sacrificial spawn: {creatureDef.creatureName} from {string.Join(", ", sacrificedCreatures)}");
                break;
            }
        }
    }

    public void OnCreatureEvolved(CreatureType originalType, int level)
    {
        // Evolution von Tengu zu Wyvern
        if (originalType == CreatureType.Tengu && level >= 8)
        {
            var wyvernDef = allCreatures?.FirstOrDefault(c => c.creatureType == CreatureType.Wyvern);
            if (wyvernDef != null)
            {
                SpawnCreature(wyvernDef);
                LogDebug($"Wyvern evolved from Level {level} Tengu");
            }
        }

        // Evolution von Schildkämpfer zu Champion
        if (originalType == CreatureType.Schildkämpfer && level >= 10)
        {
            var championDef = allCreatures?.FirstOrDefault(c => c.creatureType == CreatureType.Champion);
            if (championDef != null && IsCreaturePresent(CreatureType.Schildkämpfer))
            {
                SpawnCreature(championDef);
                LogDebug($"Champion evolved from Level {level} Schildkämpfer");
            }
        }
    }

    public void OnMagicalSummoning(CreatureType[] requiredCreatures)
    {
        // Prüfe ob Aboleth beschworen werden kann (Mentalist + Orakel)
        if (requiredCreatures.Contains(CreatureType.Mentalist) &&
            requiredCreatures.Contains(CreatureType.Orakel))
        {
            var abolethDef = allCreatures?.FirstOrDefault(c => c.creatureType == CreatureType.Aboleth);
            if (abolethDef != null)
            {
                SpawnCreature(abolethDef);
                LogDebug("Aboleth magically summoned by Mentalist + Orakel");
            }
        }
    }

    // === UTILITY METHODEN ===
    public CreatureDefinition GetCreatureDefinition(CreatureType creatureType)
    {
        return allCreatures?.FirstOrDefault(c => c.creatureType == creatureType);
    }

    public bool CanCreatureSpawn(CreatureType creatureType)
    {
        var creatureDef = GetCreatureDefinition(creatureType);
        return creatureDef != null && CheckRequirements(creatureDef.requirements);
    }

    public List<CreatureDefinition> GetSpawnableCreatures()
    {
        return allCreatures?.Where(c => c != null && CheckRequirements(c.requirements)).ToList() ?? new List<CreatureDefinition>();
    }

    public List<CreatureDefinition> GetCreaturesBySpawnMethod(SpawnMethod spawnMethod)
    {
        return allCreatures?.Where(c => c != null && c.requirements.spawnMethod == spawnMethod).ToList() ?? new List<CreatureDefinition>();
    }

    // === WEITERE DEBUG METHODEN ===
    [ContextMenu("🔍 Debug Room Sizes")]
    public void DebugRoomSizes()
    {
        Debug.Log("========== ROOM SIZES DEBUG ==========");
        foreach (TileState roomType in System.Enum.GetValues(typeof(TileState)))
        {
            if (roomType.ToString().StartsWith("Room_"))
            {
                var rooms = FindRoomsOfType(roomType);
                Debug.Log($"{roomType}: {rooms.Count} rooms found");

                foreach (var room in rooms)
                {
                    var size = GetRoomSize(room);
                    var dimensions = GetRoomDimensions(room);
                    Debug.Log($"  - Size: {size} tiles, Dimensions: {dimensions.x}x{dimensions.y}");
                }
            }
        }
        Debug.Log("=====================================");
    }

    [ContextMenu("🚨 Force Fix Fledermaus Spawn Method")]
    public void ForceFixFledermausSpawnMethod()
    {
        var fledermausDef = allCreatures?.FirstOrDefault(c => c.creatureType == CreatureType.Fledermaus);
        if (fledermausDef != null)
        {
            Debug.Log($"Fledermaus Spawn Method VORHER: {fledermausDef.requirements.spawnMethod}");
            Debug.Log($"Fledermaus Requires Portal VORHER: {fledermausDef.requirements.requiresPortal}");

            // Force Fix
            fledermausDef.requirements.spawnMethod = SpawnMethod.Portal;
            fledermausDef.requirements.requiresPortal = true;

            Debug.Log($"Fledermaus Spawn Method NACHHER: {fledermausDef.requirements.spawnMethod}");
            Debug.Log($"Fledermaus Requires Portal NACHHER: {fledermausDef.requirements.requiresPortal}");
            Debug.Log("✅ Fledermaus Spawn Method GEFIXT!");
        }
        else
        {
            Debug.LogError("Fledermaus Definition nicht gefunden!");
        }
    }

    [ContextMenu("🔍 Debug Fledermaus Spawn Method")]
    public void DebugFledermausSpawnMethod()
    {
        Debug.Log("========== FLEDERMAUS SPAWN METHOD DEBUG ==========");

        var fledermausDef = allCreatures?.FirstOrDefault(c => c.creatureType == CreatureType.Fledermaus);
        if (fledermausDef != null)
        {
            Debug.Log($"Fledermaus Definition gefunden: {fledermausDef.creatureName}");
            Debug.Log($"Spawn Method: {fledermausDef.requirements.spawnMethod}");
            Debug.Log($"Requires Portal: {fledermausDef.requirements.requiresPortal}");
            Debug.Log($"Min Controlled Portals: {fledermausDef.requirements.minControlledPortals}");
            Debug.Log($"Prefab: {(fledermausDef.prefab != null ? "OK" : "NULL")}");

            // Teste Requirements
            bool canSpawn = CheckRequirements(fledermausDef.requirements);
            Debug.Log($"Can Spawn: {canSpawn}");

            if (fledermausDef.requirements.spawnMethod != SpawnMethod.Portal)
            {
                Debug.LogError("❌ PROBLEM: Fledermaus hat NICHT SpawnMethod.Portal!");
                Debug.LogError("Das ist der Grund warum sie nicht über Portal gespawnt wird!");
            }
            else
            {
                Debug.Log("✅ Spawn Method ist korrekt auf Portal gesetzt");
            }
        }
        else
        {
            Debug.LogError("❌ Fledermaus Definition NICHT GEFUNDEN!");
            Debug.LogError("Prüfe ob CreatureDefinition Assets korrekt zugewiesen sind!");
        }

        Debug.Log("================================================");
    }

    [ContextMenu("🧪 Test Manual Fledermaus Spawn")]
    public void TestManualFledermausSpawn()
    {
        Debug.Log("========== MANUAL FLEDERMAUS SPAWN TEST ==========");

        var fledermausDef = allCreatures?.FirstOrDefault(c => c.creatureType == CreatureType.Fledermaus);
        if (fledermausDef != null && fledermausDef.prefab != null)
        {
            Debug.Log("Spawne Fledermaus manuell via Portal-System...");

            // Force Portal Spawn
            if (fledermausDef.requirements.spawnMethod != SpawnMethod.Portal)
            {
                Debug.LogWarning("Spawn Method ist nicht Portal - fixe temporär...");
                fledermausDef.requirements.spawnMethod = SpawnMethod.Portal;
            }

            SpawnCreatureViaPortal(fledermausDef);
            Debug.Log("Manual Spawn durchgeführt!");
        }
        else
        {
            Debug.LogError("Fledermaus Definition oder Prefab fehlt!");
        }

        Debug.Log("===============================================");
    }
}
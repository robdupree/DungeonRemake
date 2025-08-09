using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Tilemaps;
using DK; // Für UnitAI-Zugriff
#if UNITY_EDITOR
using UnityEditor;
#endif

public class ProceduralDungeonGenerator : MonoBehaviour
{
    [Header("Tilemap Setup")]
    public Tilemap tilemap;

    [Tooltip("Tunnel Rule Tile - nur für Dungeonherz-Bereich")]
    public TileBase floorTile;

    [Tooltip("Earth Rule Tile - für leere Bereiche ohne Räume")]
    public TileBase voidTile;

    [Header("Neutral Tile Configuration")]
    [Tooltip("Neutral Ground Rule Tile - für alle Räume und Gänge außer Dungeonherz")]
    public TileBase neutralTile;

    [Header("Resource Tiles")]
    [Tooltip("Gold Wall Tile - für Gold-Bereiche")]
    public TileBase goldWallTile;

    [Tooltip("Jewel Vein Tile - für Jewel-Bereiche")]
    public TileBase jewelVeinTile;

    [Header("Dungeon Parameters")]
    [Range(10, 100)]
    public int dungeonWidth = 50;
    [Range(10, 100)]
    public int dungeonHeight = 50;

    [Header("Starter Chunk Settings")]
    [Tooltip("Nutze einen einfachen Starter Chunk anstatt eines komplexen Dungeons")]
    public bool useStarterChunk = true;

    [Tooltip("Portal Prefab für den Starter Chunk")]
    public GameObject portalPrefab;

    [Tooltip("Maximale Distanz zwischen Portal und Dungeonherz")]
    [Range(6, 25)]
    public int maxPortalDistance = 6;

    [Tooltip("Minimale Distanz zwischen Portal und Dungeonherz")]
    [Range(6, 15)]
    public int minPortalDistance = 3;

    [Header("Room Generation (für normale Chunks)")]
    [Range(5, 20)]
    public int minRoomCount = 8;
    [Range(10, 30)]
    public int maxRoomCount = 15;
    [Range(4, 12)]
    public int minRoomSize = 6;
    [Range(8, 20)]
    public int maxRoomSize = 12;
    [Range(1, 5)]
    public int minRoomBuffer = 1;
    [Range(2, 8)]
    public int maxRoomBuffer = 3;

    [Header("Corridor Settings")]
    [Range(1, 3)]
    public int corridorWidth = 2;

    [Header("Dungeon Heart")]
    public GameObject dungeonHeartPrefab;
    public bool generateHeartRoom = true;
    public Transform objectParent;

    [Header("Heart Room Configuration")]
    [Tooltip("Größe des Dungeonherz-Raums")]
    [Range(3, 9)]
    public int heartRoomSize = 5;

    [Tooltip("Zusätzlicher Bereich um das Dungeonherz herum als Floor")]
    [Range(0, 5)]
    public int heartAreaExpansion = 0;

    [Header("Portal Configuration")]
    [Tooltip("Größe des Portal-Bereichs")]
    [Range(2, 6)]
    public int portalAreaSize = 3;

    [Header("Gold Resources (Starter Chunk)")]
    [Tooltip("Spawne Goldressourcen im Starter Chunk")]
    public bool spawnGoldResources = true;

    [Tooltip("Minimale Anzahl von Gold-Bereichen")]
    [Range(1, 5)]
    public int minGoldAreas = 1;

    [Tooltip("Maximale Anzahl von Gold-Bereichen")]
    [Range(1, 8)]
    public int maxGoldAreas = 3;

    [Tooltip("Minimale Größe eines Gold-Bereichs")]
    [Range(2, 8)]
    public int minGoldAreaSize = 3;

    [Tooltip("Maximale Größe eines Gold-Bereichs")]
    [Range(3, 12)]
    public int maxGoldAreaSize = 6;

    [Tooltip("Minimale Distanz zwischen Gold-Bereichen")]
    [Range(3, 10)]
    public int minGoldAreaDistance = 5;

    [Tooltip("Wahrscheinlichkeit für Gold vs. Jewel Veins (0=nur Jewels, 1=nur Gold)")]
    [Range(0f, 1f)]
    public float goldVsJewelRatio = 0.7f;

    [Header("Imp Spawning")]
    [Tooltip("Imp Prefab das im Dungeonherz-Raum gespawnt werden soll")]
    public GameObject impPrefab;

    [Tooltip("Anzahl der Imps die im Dungeonherz-Raum gespawnt werden")]
    [Range(1, 6)]
    public int impSpawnCount = 3;

    [Tooltip("Spawne Imps automatisch im Dungeonherz-Raum")]
    public bool autoSpawnImps = true;

    [Header("Camera Settings")]
    [Tooltip("Hauptkamera die beim Initial-Chunk auf das Dungeonherz ausgerichtet werden soll")]
    public Camera mainCamera;

    [Tooltip("Positioniert die Kamera automatisch beim Initial-Chunk")]
    public bool autoPositionCamera = true;

    [Tooltip("Höhe der Kamera über dem Dungeonherz")]
    public float cameraHeight = 35f;

    [Tooltip("X-Rotation der Kamera (Vogelperspektive)")]
    public float cameraXRotation = 54f;

    [Tooltip("Y-Rotation der Kamera")]
    public float cameraYRotation = 45f;

    [Header("Grid Settings")]
    public bool useXZYSwizzle = true;
    public float objectHeightOffset = 0.5f;

    [Header("Active Chunk Visualization")]
    public bool showActiveChunk = true;
    public Color activeChunkColor = Color.yellow;
    public Color starterChunkColor = Color.green;

    // Private variables
    private GameObject currentDungeonHeart;
    private GameObject currentPortal;
    private List<GameObject> spawnedImps = new List<GameObject>();
    private TileType[,] dungeonGrid;
    private List<Room> rooms = new List<Room>();
    private List<GoldArea> goldAreas = new List<GoldArea>();
    private System.Random random;
    private Room heartRoom;
    private Vector2Int portalPosition;
    private bool isStarterChunk = false;

    // Chunk-based tracking
    private Vector2Int activeChunkPosition = Vector2Int.zero;
    private HashSet<Vector2Int> generatedChunks = new HashSet<Vector2Int>();

    enum TileType { Void, Floor }

    [System.Serializable]
    public struct Room
    {
        public int x, y, width, height;
        public Vector2Int center;
        public bool isHeartRoom;

        public Room(int x, int y, int width, int height, bool isHeartRoom = false)
        {
            this.x = x;
            this.y = y;
            this.width = width;
            this.height = height;
            this.center = new Vector2Int(x + width / 2, y + height / 2);
            this.isHeartRoom = isHeartRoom;
        }

        public bool Overlaps(Room other, int buffer)
        {
            return x < other.x + other.width + buffer &&
                   x + width + buffer > other.x &&
                   y < other.y + other.height + buffer &&
                   y + height + buffer > other.y;
        }
    }

    [System.Serializable]
    public struct GoldArea
    {
        public Vector2Int center;
        public int width, height;
        public bool isGold; // true = Gold, false = Jewel Vein

        public GoldArea(Vector2Int center, int width, int height, bool isGold)
        {
            this.center = center;
            this.width = width;
            this.height = height;
            this.isGold = isGold;
        }

        public bool ContainsPosition(Vector2Int position)
        {
            int halfWidth = width / 2;
            int halfHeight = height / 2;

            return position.x >= center.x - halfWidth &&
                   position.x < center.x - halfWidth + width &&
                   position.y >= center.y - halfHeight &&
                   position.y < center.y - halfHeight + height;
        }

        public bool OverlapsWith(GoldArea other, int buffer)
        {
            int thisMinX = center.x - width / 2 - buffer;
            int thisMaxX = center.x - width / 2 + width + buffer;
            int thisMinY = center.y - height / 2 - buffer;
            int thisMaxY = center.y - height / 2 + height + buffer;

            int otherMinX = other.center.x - other.width / 2;
            int otherMaxX = other.center.x - other.width / 2 + other.width;
            int otherMinY = other.center.y - other.height / 2;
            int otherMaxY = other.center.y - other.height / 2 + other.height;

            return !(thisMaxX <= otherMinX || thisMinX >= otherMaxX ||
                     thisMaxY <= otherMinY || thisMinY >= otherMaxY);
        }

        public bool OverlapsWithRoom(Room room, int buffer)
        {
            int goldMinX = center.x - width / 2 - buffer;
            int goldMaxX = center.x - width / 2 + width + buffer;
            int goldMinY = center.y - height / 2 - buffer;
            int goldMaxY = center.y - height / 2 + height + buffer;

            return !(goldMaxX <= room.x || goldMinX >= room.x + room.width ||
                     goldMaxY <= room.y || goldMinY >= room.y + room.height);
        }
    }

    [ContextMenu("Generate New Dungeon")]
    public void GenerateDungeon()
    {
        Debug.Log("=== STARTING INITIAL DUNGEON GENERATION ===");

        random = new System.Random();

        // Reset chunk tracking
        activeChunkPosition = Vector2Int.zero;
        generatedChunks.Clear();
        generatedChunks.Add(activeChunkPosition);
        goldAreas.Clear();

        InitializeDungeon();

        if (useStarterChunk)
        {
            GenerateStarterChunk();
            isStarterChunk = true;
        }
        else
        {
            GenerateRooms();
            ConnectRooms();
            isStarterChunk = false;
        }

        ApplyTiles();

        // Gold-Tiles nach der normalen Tile-Anwendung setzen
        if (useStarterChunk && isStarterChunk && spawnGoldResources)
        {
            ApplyGoldTiles();
        }

        SpawnObjects();

        // Imps spawnen nur beim Starter-Chunk
        if (useStarterChunk && isStarterChunk && autoSpawnImps)
        {
            SpawnImpsInHeartRoom();
        }

        // Kamera positionieren nur beim Initial-Chunk
        if (useStarterChunk && isStarterChunk && autoPositionCamera)
        {
            PositionCameraOnDungeonHeart();
        }

        // ORIGINALE DigManager Integration (unverändert)
        IntegrateWithDigManager();

        Debug.Log($"=== INITIAL CHUNK GENERATED ({(useStarterChunk ? "STARTER" : "NORMAL")}) AT CHUNK {activeChunkPosition} ===");
    }

    private void GenerateStarterChunk()
    {
        Debug.Log("[ProceduralDungeonGenerator] Generiere Starter Chunk...");

        // Gesamten Chunk mit Erde füllen
        for (int x = 0; x < dungeonWidth; x++)
        {
            for (int y = 0; y < dungeonHeight; y++)
            {
                dungeonGrid[x, y] = TileType.Void; // Erde
            }
        }

        // Dungeonherz-Position (zentral, aber etwas versetzt)
        Vector2Int heartCenter = new Vector2Int(
            dungeonWidth / 2 + random.Next(-3, 4),
            dungeonHeight / 2 + random.Next(-3, 4)
        );

        // Heart Room erstellen
        int heartStartX = heartCenter.x - heartRoomSize / 2;
        int heartStartY = heartCenter.y - heartRoomSize / 2;

        heartRoom = new Room(heartStartX, heartStartY, heartRoomSize, heartRoomSize, true);
        rooms.Add(heartRoom);

        // Heart Room als Floor markieren
        CarveRoom(heartRoom);

        // Portal-Position finden (in der Nähe des Herzens, aber nicht verbunden)
        Vector2Int portalCenter = FindPortalPosition(heartCenter);
        portalPosition = portalCenter;

        // Portal-Bereich als Floor markieren
        int portalStartX = portalCenter.x - portalAreaSize / 2;
        int portalStartY = portalCenter.y - portalAreaSize / 2;

        for (int x = portalStartX; x < portalStartX + portalAreaSize; x++)
        {
            for (int y = portalStartY; y < portalStartY + portalAreaSize; y++)
            {
                if (x >= 0 && x < dungeonWidth && y >= 0 && y < dungeonHeight)
                {
                    dungeonGrid[x, y] = TileType.Floor;
                }
            }
        }

        // Gold-Bereiche im Starter Chunk generieren
        if (spawnGoldResources)
        {
            GenerateGoldAreas();
        }

        Debug.Log($"[ProceduralDungeonGenerator] Starter Chunk generiert - Heart: {heartCenter}, Portal: {portalCenter}, Gold Areas: {goldAreas.Count}");
    }

    private Vector2Int FindPortalPosition(Vector2Int heartCenter)
    {
        // Versuche verschiedene Positionen in der Nähe des Herzens zu finden
        for (int attempt = 0; attempt < 50; attempt++)
        {
            // Zufällige Richtung um das Herz herum
            float angle = random.Next(0, 360) * Mathf.Deg2Rad;
            int distance = random.Next(minPortalDistance, maxPortalDistance + 1);

            int portalX = heartCenter.x + Mathf.RoundToInt(Mathf.Cos(angle) * distance);
            int portalY = heartCenter.y + Mathf.RoundToInt(Mathf.Sin(angle) * distance);

            // Stelle sicher, dass das Portal im Chunk bleibt
            int margin = portalAreaSize / 2 + 1;
            if (portalX >= margin && portalX < dungeonWidth - margin &&
                portalY >= margin && portalY < dungeonHeight - margin)
            {
                Vector2Int portalPos = new Vector2Int(portalX, portalY);

                // Überprüfe, dass Portal nicht mit Heart Room überlappt
                if (!IsPositionInRoom(portalPos, heartRoom, portalAreaSize))
                {
                    return portalPos;
                }
            }
        }

        // Fallback: Platziere Portal in einer Ecke
        Debug.LogWarning("[ProceduralDungeonGenerator] Fallback Portal Position verwendet");
        return new Vector2Int(dungeonWidth / 4, dungeonHeight / 4);
    }

    private void GenerateGoldAreas()
    {
        Debug.Log("[ProceduralDungeonGenerator] Generiere Gold-Bereiche...");

        int goldAreaCount = random.Next(minGoldAreas, maxGoldAreas + 1);
        int attempts = 0;
        int maxAttempts = goldAreaCount * 50;

        while (goldAreas.Count < goldAreaCount && attempts < maxAttempts)
        {
            attempts++;

            // Zufällige Position für Gold-Bereich
            int margin = maxGoldAreaSize / 2 + 2;
            Vector2Int goldCenter = new Vector2Int(
                random.Next(margin, dungeonWidth - margin),
                random.Next(margin, dungeonHeight - margin)
            );

            // Zufällige Größe
            int goldWidth = random.Next(minGoldAreaSize, maxGoldAreaSize + 1);
            int goldHeight = random.Next(minGoldAreaSize, maxGoldAreaSize + 1);

            // Gold oder Jewel?
            bool isGold = random.NextDouble() < goldVsJewelRatio;

            GoldArea newGoldArea = new GoldArea(goldCenter, goldWidth, goldHeight, isGold);

            // Prüfe Kollisionen mit bestehenden Strukturen
            if (IsGoldAreaPositionValid(newGoldArea))
            {
                goldAreas.Add(newGoldArea);
                Debug.Log($"[ProceduralDungeonGenerator] {(isGold ? "Gold" : "Jewel")} Bereich {goldAreas.Count} erstellt: " +
                         $"Center {goldCenter}, Size {goldWidth}x{goldHeight}");
            }
        }

        Debug.Log($"[ProceduralDungeonGenerator] {goldAreas.Count} Gold-Bereiche nach {attempts} Versuchen generiert");
    }

    private bool IsGoldAreaPositionValid(GoldArea goldArea)
    {
        // 1. Prüfe Kollision mit Heart Room
        if (goldArea.OverlapsWithRoom(heartRoom, 2))
        {
            return false;
        }

        // 2. Prüfe Kollision mit Portal-Bereich
        Vector2Int portalMin = new Vector2Int(
            portalPosition.x - portalAreaSize / 2,
            portalPosition.y - portalAreaSize / 2
        );
        Vector2Int portalMax = new Vector2Int(
            portalPosition.x + portalAreaSize / 2,
            portalPosition.y + portalAreaSize / 2
        );

        Room portalRoom = new Room(portalMin.x, portalMin.y, portalAreaSize, portalAreaSize);
        if (goldArea.OverlapsWithRoom(portalRoom, 2))
        {
            return false;
        }

        // 3. Prüfe Kollision mit anderen Gold-Bereichen
        foreach (GoldArea existingArea in goldAreas)
        {
            if (goldArea.OverlapsWith(existingArea, minGoldAreaDistance))
            {
                return false;
            }
        }

        // 4. Stelle sicher, dass Gold-Bereich im Chunk bleibt
        int halfWidth = goldArea.width / 2;
        int halfHeight = goldArea.height / 2;

        if (goldArea.center.x - halfWidth < 1 ||
            goldArea.center.x + halfWidth >= dungeonWidth - 1 ||
            goldArea.center.y - halfHeight < 1 ||
            goldArea.center.y + halfHeight >= dungeonHeight - 1)
        {
            return false;
        }

        return true;
    }

    private bool IsPositionInRoom(Vector2Int position, Room room, int areaSize)
    {
        int halfSize = areaSize / 2;

        // Erweiterte Bounding Box für das Portal
        int portalMinX = position.x - halfSize;
        int portalMaxX = position.x + halfSize;
        int portalMinY = position.y - halfSize;
        int portalMaxY = position.y + halfSize;

        // Prüfe Überlappung mit Room
        return !(portalMaxX < room.x || portalMinX >= room.x + room.width ||
                 portalMaxY < room.y || portalMinY >= room.y + room.height);
    }

    private void SpawnObjects()
    {
        SpawnHeart();

        if (useStarterChunk && isStarterChunk)
        {
            SpawnPortal();
        }
    }

    private void SpawnPortal()
    {
        if (portalPrefab == null)
        {
            Debug.LogWarning("[ProceduralDungeonGenerator] Portal Prefab ist nicht gesetzt!");
            return;
        }

        if (currentPortal != null)
        {
#if UNITY_EDITOR
            DestroyImmediate(currentPortal);
#else
            Destroy(currentPortal);
#endif
        }

        Vector3 pos = tilemap.CellToWorld(new Vector3Int(portalPosition.x, portalPosition.y, 0));

        if (useXZYSwizzle)
            pos = new Vector3(pos.x + 0.5f, objectHeightOffset, pos.z + 0.5f);
        else
            pos = new Vector3(pos.x + 0.5f, pos.y + objectHeightOffset, pos.z + 0.5f);

#if UNITY_EDITOR
        currentPortal = (GameObject)PrefabUtility.InstantiatePrefab(portalPrefab, objectParent);
        currentPortal.transform.position = pos;
#else
        currentPortal = Instantiate(portalPrefab, pos, Quaternion.identity, objectParent);
#endif
        currentPortal.name = "Portal";

        Debug.Log($"[ProceduralDungeonGenerator] Portal gespawnt at {portalPosition}");
    }

    private void PositionCameraOnDungeonHeart()
    {
        if (mainCamera == null)
        {
            mainCamera = Camera.main;
            if (mainCamera == null)
            {
                mainCamera = FindObjectOfType<Camera>();
            }

            if (mainCamera == null)
            {
                Debug.LogWarning("[ProceduralDungeonGenerator] Keine Kamera gefunden für Auto-Positionierung!");
                return;
            }
        }

        if (!heartRoom.isHeartRoom)
        {
            Debug.LogWarning("[ProceduralDungeonGenerator] Kein Dungeonherz gefunden für Kamera-Positionierung!");
            return;
        }

        // Dungeonherz Welt-Position berechnen (Ziel der Kamera)
        Vector3 heartWorldPos = tilemap.CellToWorld(new Vector3Int(heartRoom.center.x, heartRoom.center.y, 0));

        if (useXZYSwizzle)
        {
            heartWorldPos = new Vector3(heartWorldPos.x + 0.5f, 0f, heartWorldPos.z + 0.5f);
        }
        else
        {
            heartWorldPos = new Vector3(heartWorldPos.x + 0.5f, 0f, heartWorldPos.z + 0.5f);
        }

        // Kamera-Rotation zuerst setzen
        Quaternion cameraRotation = Quaternion.Euler(cameraXRotation, cameraYRotation, 0f);
        mainCamera.transform.rotation = cameraRotation;

        // Berechne die Kamera-Position basierend auf der Rotation und Distanz
        Vector3 directionFromHeart = cameraRotation * Vector3.forward;

        // Kamera-Position: Vom Dungeonherz aus in entgegengesetzter Blickrichtung
        Vector3 cameraPosition = heartWorldPos - directionFromHeart * cameraHeight;

        // Kamera positionieren
        mainCamera.transform.position = cameraPosition;

        // Nochmals die Rotation setzen um sicher zu gehen
        mainCamera.transform.rotation = cameraRotation;

        // Zur Verifikation: Kamera sollte jetzt auf das Dungeonherz schauen
        Vector3 directionToHeart = (heartWorldPos - cameraPosition).normalized;
        Vector3 cameraForward = mainCamera.transform.forward;
        float lookAlignment = Vector3.Dot(directionToHeart, cameraForward);

        Debug.Log($"[ProceduralDungeonGenerator] Kamera positioniert - " +
                  $"Position: {cameraPosition}, " +
                  $"Rotation: ({cameraXRotation}°, {cameraYRotation}°, 0°), " +
                  $"Ziel: Dungeonherz at {heartWorldPos}, " +
                  $"Ausrichtung: {lookAlignment:F2} (1.0 = perfekt ausgerichtet)");
    }

    private void SpawnImpsInHeartRoom()
    {
        if (impPrefab == null)
        {
            Debug.LogWarning("[ProceduralDungeonGenerator] Kein Imp-Prefab gesetzt - kann keine Imps spawnen!");
            return;
        }

        if (!heartRoom.isHeartRoom)
        {
            Debug.LogWarning("[ProceduralDungeonGenerator] Kein Dungeonherz-Raum für Imp-Spawning gefunden!");
            return;
        }

        // Bestehende Imps aufräumen
        CleanupImps();

        // Sammle alle verfügbaren Spawn-Positionen im Dungeonherz-Raum
        List<Vector2Int> availablePositions = GetAvailableImpSpawnPositions();

        if (availablePositions.Count == 0)
        {
            Debug.LogWarning("[ProceduralDungeonGenerator] Keine verfügbaren Positionen für Imp-Spawning gefunden!");
            return;
        }

        // Spawne die gewünschte Anzahl von Imps
        int impsToSpawn = Mathf.Min(impSpawnCount, availablePositions.Count);

        for (int i = 0; i < impsToSpawn; i++)
        {
            // Wähle eine zufällige verfügbare Position
            int randomIndex = random.Next(availablePositions.Count);
            Vector2Int spawnGridPos = availablePositions[randomIndex];
            availablePositions.RemoveAt(randomIndex); // Entferne verwendete Position

            Vector3Int worldGridPos = new Vector3Int(
                heartRoom.x + spawnGridPos.x,
                heartRoom.y + spawnGridPos.y,
                0
            );

            Vector3 spawnWorldPos = tilemap.CellToWorld(worldGridPos);

            if (useXZYSwizzle)
                spawnWorldPos = new Vector3(spawnWorldPos.x + 0.5f, objectHeightOffset, spawnWorldPos.z + 0.5f);
            else
                spawnWorldPos = new Vector3(spawnWorldPos.x + 0.5f, objectHeightOffset, spawnWorldPos.z + 0.5f);

#if UNITY_EDITOR
            GameObject imp = (GameObject)PrefabUtility.InstantiatePrefab(impPrefab, objectParent);
            imp.transform.position = spawnWorldPos;
#else
            GameObject imp = Instantiate(impPrefab, spawnWorldPos, Quaternion.identity, objectParent);
#endif
            imp.name = $"Imp_{i + 1}";
            spawnedImps.Add(imp);

            // ✅ KRITISCHER FIX: TileController-Referenz für jeden gespawnten Imp setzen
            SetupImpTileControllerReference(imp);
        }

        Debug.Log($"[ProceduralDungeonGenerator] {spawnedImps.Count} Imps im Dungeonherz-Raum gespawnt mit TileController-Referenzen");
    }

    /// <summary>
    /// ✅ NEUE METHODE: Setzt die TileController-Referenz für einen gespawnten Imp
    /// </summary>
    private void SetupImpTileControllerReference(GameObject imp)
    {
        if (imp == null) return;

        // Suche UnitAI-Komponente
        UnitAI unitAI = imp.GetComponent<UnitAI>();
        if (unitAI == null)
        {
            Debug.LogWarning($"[ProceduralDungeonGenerator] {imp.name} hat keine UnitAI-Komponente!");
            return;
        }

        // Setze TileController-Referenz
        TileController tileController = FindTileController();
        if (tileController != null)
        {
            unitAI.tileController = tileController;
            Debug.Log($"[ProceduralDungeonGenerator] TileController-Referenz für {imp.name} gesetzt");
        }
        else
        {
            Debug.LogError($"[ProceduralDungeonGenerator] Kein TileController gefunden für {imp.name}!");
        }
    }

    /// <summary>
    /// ✅ NEUE METHODE: Findet den TileController in der Szene
    /// </summary>
    private TileController FindTileController()
    {
        // 1. Prüfe DigManager.Instance.tileController
        if (DigManager.Instance != null && DigManager.Instance.tileController != null)
        {
            return DigManager.Instance.tileController;
        }

        // 2. Suche in der Szene
        TileController foundController = FindObjectOfType<TileController>();
        if (foundController != null)
        {
            return foundController;
        }

        // 3. Erstelle einen neuen TileController falls keiner existiert
        Debug.LogWarning("[ProceduralDungeonGenerator] Kein TileController gefunden - erstelle einen neuen");
        return CreateTileController();
    }

    /// <summary>
    /// ✅ NEUE METHODE: Erstellt einen neuen TileController falls keiner existiert
    /// </summary>
    private TileController CreateTileController()
    {
        GameObject tileControllerGO = new GameObject("TileController");
        TileController newController = tileControllerGO.AddComponent<TileController>();

        // Setze Tilemap-Referenz
        newController.tilemap = this.tilemap;

        // Setze im DigManager falls verfügbar
        if (DigManager.Instance != null)
        {
            DigManager.Instance.tileController = newController;
            Debug.Log("[ProceduralDungeonGenerator] Neuer TileController erstellt und im DigManager registriert");
        }

        return newController;
    }

    /// <summary>
    /// ✅ NEUE CONTEXT MENU METHODE: Repariert TileController-Referenzen für alle UnitAIs
    /// </summary>
    [ContextMenu("Fix All UnitAI TileController References")]
    public void FixAllUnitAITileControllerReferences()
    {
        TileController tileController = FindTileController();
        if (tileController == null)
        {
            Debug.LogError("[ProceduralDungeonGenerator] Kein TileController verfügbar für Reparatur!");
            return;
        }

        UnitAI[] allUnitAIs = FindObjectsOfType<UnitAI>();
        int fixedCount = 0;

        foreach (UnitAI unitAI in allUnitAIs)
        {
            if (unitAI.tileController == null)
            {
                unitAI.tileController = tileController;
                fixedCount++;
                Debug.Log($"[ProceduralDungeonGenerator] TileController-Referenz für {unitAI.name} repariert");
            }
        }

        Debug.Log($"[ProceduralDungeonGenerator] {fixedCount} von {allUnitAIs.Length} UnitAI TileController-Referenzen repariert");
    }

    private void CleanupImps()
    {
        foreach (GameObject imp in spawnedImps)
        {
            if (imp != null)
            {
#if UNITY_EDITOR
                DestroyImmediate(imp);
#else
                Destroy(imp);
#endif
            }
        }
        spawnedImps.Clear();
    }

    private List<Vector2Int> GetAvailableImpSpawnPositions()
    {
        List<Vector2Int> positions = new List<Vector2Int>();

        // Durchlaufe alle Positionen im Dungeonherz-Raum
        for (int x = 0; x < heartRoomSize; x++)
        {
            for (int y = 0; y < heartRoomSize; y++)
            {
                Vector2Int relativePos = new Vector2Int(x, y);

                // Überprüfe ob Position verfügbar ist
                if (IsPositionAvailableForImp(relativePos))
                {
                    positions.Add(relativePos);
                }
            }
        }

        return positions;
    }

    private bool IsPositionAvailableForImp(Vector2Int relativePos)
    {
        // Prüfe ob Position in den Ecken ist (Säulen im Prefab)
        if (IsCornerPosition(relativePos))
            return false;

        // Prüfe ob Position im 3x3 Dungeonherz-Bereich ist (Prefab nimmt 3x3 ein)
        if (IsInDungeonHeartArea(relativePos))
            return false;

        return true;
    }

    private bool IsCornerPosition(Vector2Int relativePos)
    {
        return (relativePos.x == 0 && relativePos.y == 0) ||
               (relativePos.x == heartRoomSize - 1 && relativePos.y == 0) ||
               (relativePos.x == 0 && relativePos.y == heartRoomSize - 1) ||
               (relativePos.x == heartRoomSize - 1 && relativePos.y == heartRoomSize - 1);
    }

    private bool IsInDungeonHeartArea(Vector2Int relativePos)
    {
        // Dungeonherz-Prefab nimmt 3x3 Tiles im Zentrum ein
        Vector2Int heartCenter = new Vector2Int(heartRoomSize / 2, heartRoomSize / 2);
        int heartRadius = 1; // 3x3 = Zentrum ± 1

        return Mathf.Abs(relativePos.x - heartCenter.x) <= heartRadius &&
               Mathf.Abs(relativePos.y - heartCenter.y) <= heartRadius;
    }

    // ORIGINALE DigManager Integration (unverändert von deinem ursprünglichen Script)
    void IntegrateWithDigManager()
    {
        if (DigManager.Instance == null)
        {
            Debug.LogWarning("[ProceduralDungeonGenerator] DigManager.Instance ist null - Integration übersprungen");
            return;
        }

        int floorTilesCreated = 0;
        int voidTilesCreated = 0;

        for (int x = 0; x < dungeonWidth; x++)
        {
            for (int y = 0; y < dungeonHeight; y++)
            {
                Vector3Int pos = new Vector3Int(x, y, 0);
                TileState state;

                if (dungeonGrid[x, y] == TileType.Floor)
                {
                    state = TileState.Floor_Dug;
                    floorTilesCreated++;
                }
                else
                {
                    // Prüfe ob Position in Gold-Bereich liegt
                    Vector2Int currentPos = new Vector2Int(x, y);
                    GoldArea? goldArea = GetGoldAreaAtPosition(currentPos);

                    if (useStarterChunk && isStarterChunk)
                    {
                        if (goldArea.HasValue)
                        {
                            // Gold- oder Jewel-Wand
                            state = goldArea.Value.isGold ? TileState.Wall_Gold : TileState.Wall_JewelVein;
                        }
                        else
                        {
                            // Normale grabbare Erde
                            state = TileState.Wall_Intact;
                        }
                    }
                    else
                    {
                        // In normalen Chunks: Void-Tiles bleiben als Neutral für spätere Eroberung
                        state = TileState.Floor_Neutral;
                    }
                    voidTilesCreated++;
                }

                DigManager.Instance.tileMap[pos] = new DungeonTileData(state, pos);
            }
        }

        string chunkType = (useStarterChunk && isStarterChunk) ? "STARTER" : "NORMAL";
        Debug.Log($"[ProceduralDungeonGenerator] DigManager Integration abgeschlossen ({chunkType}): " +
                  $"{floorTilesCreated} Floor_Dug, {voidTilesCreated} {(useStarterChunk && isStarterChunk ? "Wall_Intact/Gold/Jewel" : "Floor_Neutral")} Tiles erstellt");

        if (heartRoom.isHeartRoom)
        {
            ProcessHeartRoomArea();
        }
    }

    /// <summary>
    /// Findet den Gold-Bereich an einer bestimmten Position
    /// </summary>
    private GoldArea? GetGoldAreaAtPosition(Vector2Int position)
    {
        foreach (GoldArea goldArea in goldAreas)
        {
            if (goldArea.ContainsPosition(position))
            {
                return goldArea;
            }
        }
        return null;
    }

    void ProcessHeartRoomArea()
    {
        if (DigManager.Instance == null) return;

        int expandedSize = heartRoomSize + (heartAreaExpansion * 2);
        int startX = heartRoom.x - heartAreaExpansion;
        int startY = heartRoom.y - heartAreaExpansion;
        int endX = startX + expandedSize;
        int endY = startY + expandedSize;

        int heartFloorTiles = 0;

        for (int x = startX; x < endX; x++)
        {
            for (int y = startY; y < endY; y++)
            {
                if (x >= 0 && x < dungeonWidth && y >= 0 && y < dungeonHeight)
                {
                    Vector3Int pos = new Vector3Int(x, y, 0);

                    if (DigManager.Instance.tileMap.ContainsKey(pos))
                    {
                        DigManager.Instance.tileMap[pos].State = TileState.Floor_Dug;
                        heartFloorTiles++;
                    }
                    else
                    {
                        DigManager.Instance.tileMap[pos] = new DungeonTileData(TileState.Floor_Dug, pos);
                        heartFloorTiles++;
                    }

                    tilemap.SetTile(pos, floorTile);
                }
            }
        }

        Debug.Log($"[ProceduralDungeonGenerator] Heart Room Bereich erweitert: " +
                  $"{heartFloorTiles} Tiles als Floor_Dug mit Tunnel Rule Tile");
    }

    public void ExpandDungeon(string direction)
    {
        Debug.Log($"=== EXPANDING FROM ACTIVE CHUNK {activeChunkPosition} TO {direction.ToUpper()} ===");

        random = new System.Random();

        Vector2Int newChunkPosition = GetNewChunkPosition(direction);

        if (generatedChunks.Contains(newChunkPosition))
        {
            Debug.LogWarning($"Chunk at {newChunkPosition} already exists! Skipping expansion.");
            return;
        }

        Vector2Int worldOffset = new Vector2Int(
            newChunkPosition.x * dungeonWidth,
            newChunkPosition.y * dungeonHeight
        );

        // Neue Chunks sind immer normale Dungeon-Chunks (nicht Starter)
        FillChunkWithVoid(worldOffset);
        GenerateChunkRooms(worldOffset);
        ConnectChunkToExisting(worldOffset, newChunkPosition);

        generatedChunks.Add(newChunkPosition);
        activeChunkPosition = newChunkPosition;

        IntegrateNewChunkWithDigManager(worldOffset);

        Debug.Log($"=== CHUNK EXPANSION COMPLETED! NEW ACTIVE CHUNK: {activeChunkPosition} ===");
    }

    void IntegrateNewChunkWithDigManager(Vector2Int worldOffset)
    {
        if (DigManager.Instance == null) return;

        int newFloorTiles = 0;
        int newVoidTiles = 0;

        foreach (Room room in rooms)
        {
            if (IsRoomInChunk(room, worldOffset))
            {
                for (int x = room.x; x < room.x + room.width; x++)
                {
                    for (int y = room.y; y < room.y + room.height; y++)
                    {
                        Vector3Int pos = new Vector3Int(x, y, 0);
                        DigManager.Instance.tileMap[pos] = new DungeonTileData(TileState.Floor_Dug, pos);
                        newFloorTiles++;
                    }
                }
            }
        }

        for (int x = worldOffset.x; x < worldOffset.x + dungeonWidth; x++)
        {
            for (int y = worldOffset.y; y < worldOffset.y + dungeonHeight; y++)
            {
                Vector3Int pos = new Vector3Int(x, y, 0);

                if (!DigManager.Instance.tileMap.ContainsKey(pos))
                {
                    DigManager.Instance.tileMap[pos] = new DungeonTileData(TileState.Floor_Neutral, pos);
                    newVoidTiles++;
                }
            }
        }

        Debug.Log($"[ProceduralDungeonGenerator] Neuer Chunk integriert: " +
                  $"{newFloorTiles} Floor_Dug, {newVoidTiles} Floor_Neutral");
    }

    Vector2Int GetNewChunkPosition(string direction)
    {
        Vector2Int newPos = activeChunkPosition;

        switch (direction.ToLower())
        {
            case "left":
                newPos.x -= 1;
                break;
            case "right":
                newPos.x += 1;
                break;
            case "up":
                newPos.y += 1;
                break;
            case "down":
                newPos.y -= 1;
                break;
        }

        return newPos;
    }

    void FillChunkWithVoid(Vector2Int worldOffset)
    {
        BoundsInt chunkArea = new BoundsInt(worldOffset.x, worldOffset.y, 0, dungeonWidth, dungeonHeight, 1);
        TileBase[] voidArray = new TileBase[dungeonWidth * dungeonHeight];

        for (int i = 0; i < voidArray.Length; i++)
        {
            voidArray[i] = voidTile;
        }

        tilemap.SetTilesBlock(chunkArea, voidArray);
        Debug.Log($"Filled chunk at world offset {worldOffset} with earth tiles");
    }

    void GenerateChunkRooms(Vector2Int worldOffset)
    {
        List<Room> newRooms = new List<Room>();
        int roomCount = random.Next(minRoomCount, maxRoomCount + 1);

        for (int attempt = 0; attempt < roomCount * 20 && newRooms.Count < roomCount; attempt++)
        {
            int w = random.Next(minRoomSize, maxRoomSize + 1);
            int h = random.Next(minRoomSize, maxRoomSize + 1);

            int x = random.Next(1, dungeonWidth - w - 1) + worldOffset.x;
            int y = random.Next(1, dungeonHeight - h - 1) + worldOffset.y;

            Room newRoom = new Room(x, y, w, h, false);
            int buffer = random.Next(minRoomBuffer, maxRoomBuffer + 1);

            bool canPlace = true;

            foreach (Room existingRoom in rooms)
            {
                if (newRoom.Overlaps(existingRoom, buffer))
                {
                    canPlace = false;
                    break;
                }
            }

            foreach (Room otherNewRoom in newRooms)
            {
                if (newRoom.Overlaps(otherNewRoom, buffer))
                {
                    canPlace = false;
                    break;
                }
            }

            if (canPlace)
            {
                newRooms.Add(newRoom);

                for (int rx = newRoom.x; rx < newRoom.x + newRoom.width; rx++)
                {
                    for (int ry = newRoom.y; ry < newRoom.y + newRoom.height; ry++)
                    {
                        Vector3Int position = new Vector3Int(rx, ry, 0);
                        tilemap.SetTile(position, neutralTile);
                    }
                }
            }
        }

        rooms.AddRange(newRooms);
        Debug.Log($"Generated {newRooms.Count} rooms in new chunk");
    }

    void ConnectChunkToExisting(Vector2Int worldOffset, Vector2Int chunkPosition)
    {
        if (rooms.Count == 0) return;

        List<Room> newChunkRooms = new List<Room>();
        foreach (Room room in rooms)
        {
            if (IsRoomInChunk(room, worldOffset))
            {
                newChunkRooms.Add(room);
            }
        }

        if (newChunkRooms.Count == 0) return;

        Room closestExistingRoom = new Room();
        Room closestNewRoom = new Room();
        float shortestDistance = float.MaxValue;
        bool foundConnection = false;

        Vector2Int[] adjacentChunks = {
            chunkPosition + Vector2Int.left,
            chunkPosition + Vector2Int.right,
            chunkPosition + Vector2Int.up,
            chunkPosition + Vector2Int.down
        };

        foreach (Vector2Int adjacentChunk in adjacentChunks)
        {
            if (!generatedChunks.Contains(adjacentChunk)) continue;

            Vector2Int adjacentWorldOffset = new Vector2Int(
                adjacentChunk.x * dungeonWidth,
                adjacentChunk.y * dungeonHeight
            );

            foreach (Room existingRoom in rooms)
            {
                if (!IsRoomInChunk(existingRoom, adjacentWorldOffset)) continue;

                foreach (Room newRoom in newChunkRooms)
                {
                    float distance = Vector2.Distance(existingRoom.center, newRoom.center);
                    if (distance < shortestDistance)
                    {
                        shortestDistance = distance;
                        closestExistingRoom = existingRoom;
                        closestNewRoom = newRoom;
                        foundConnection = true;
                    }
                }
            }
        }

        if (foundConnection)
        {
            ConnectTwoRoomsGlobal(closestExistingRoom, closestNewRoom);
        }

        for (int i = 0; i < newChunkRooms.Count - 1; i++)
        {
            ConnectTwoRoomsGlobal(newChunkRooms[i], newChunkRooms[i + 1]);
        }
    }

    bool IsRoomInChunk(Room room, Vector2Int worldOffset)
    {
        return room.x >= worldOffset.x && room.x < worldOffset.x + dungeonWidth &&
               room.y >= worldOffset.y && room.y < worldOffset.y + dungeonHeight;
    }

    void ConnectTwoRoomsGlobal(Room roomA, Room roomB)
    {
        Vector2Int pointA = roomA.center;
        Vector2Int pointB = roomB.center;

        if (random.Next(0, 2) == 0)
        {
            CreateHorizontalCorridorGlobal(pointA.x, pointB.x, pointA.y);
            CreateVerticalCorridorGlobal(pointA.y, pointB.y, pointB.x);
        }
        else
        {
            CreateVerticalCorridorGlobal(pointA.y, pointB.y, pointA.x);
            CreateHorizontalCorridorGlobal(pointA.x, pointB.x, pointB.y);
        }
    }

    void CreateHorizontalCorridorGlobal(int x1, int x2, int y)
    {
        int startX = Mathf.Min(x1, x2);
        int endX = Mathf.Max(x1, x2);

        for (int x = startX; x <= endX; x++)
        {
            for (int w = 0; w < corridorWidth; w++)
            {
                int corridorY = y + w - corridorWidth / 2;
                Vector3Int position = new Vector3Int(x, corridorY, 0);
                tilemap.SetTile(position, neutralTile);
            }
        }
    }

    void CreateVerticalCorridorGlobal(int y1, int y2, int x)
    {
        int startY = Mathf.Min(y1, y2);
        int endY = Mathf.Max(y1, y2);

        for (int y = startY; y <= endY; y++)
        {
            for (int w = 0; w < corridorWidth; w++)
            {
                int corridorX = x + w - corridorWidth / 2;
                Vector3Int position = new Vector3Int(corridorX, y, 0);
                tilemap.SetTile(position, neutralTile);
            }
        }
    }

    void InitializeDungeon()
    {
        dungeonGrid = new TileType[dungeonWidth, dungeonHeight];
        rooms.Clear();

        for (int x = 0; x < dungeonWidth; x++)
            for (int y = 0; y < dungeonHeight; y++)
                dungeonGrid[x, y] = TileType.Void;
    }

    void GenerateRooms()
    {
        int roomCount = random.Next(minRoomCount, maxRoomCount + 1);

        if (generateHeartRoom)
            GenerateHeartRoom();

        for (int attempt = 0; attempt < roomCount * 20 && rooms.Count < roomCount; attempt++)
        {
            int w = random.Next(minRoomSize, maxRoomSize + 1);
            int h = random.Next(minRoomSize, maxRoomSize + 1);
            int x = random.Next(1, dungeonWidth - w - 1);
            int y = random.Next(1, dungeonHeight - h - 1);

            Room newRoom = new Room(x, y, w, h, false);
            int buffer = random.Next(minRoomBuffer, maxRoomBuffer + 1);

            bool canPlace = true;
            foreach (Room existingRoom in rooms)
            {
                if (newRoom.Overlaps(existingRoom, buffer))
                {
                    canPlace = false;
                    break;
                }
            }

            if (canPlace)
            {
                rooms.Add(newRoom);
                CarveRoom(newRoom);
            }
        }

        Debug.Log($"Generated {rooms.Count} rooms in initial chunk");
    }

    void GenerateHeartRoom()
    {
        for (int attempt = 0; attempt < 100; attempt++)
        {
            int x = random.Next(dungeonWidth / 4, dungeonWidth * 3 / 4 - heartRoomSize);
            int y = random.Next(dungeonHeight / 4, dungeonHeight * 3 / 4 - heartRoomSize);

            Room newHeartRoom = new Room(x, y, heartRoomSize, heartRoomSize, true);

            bool canPlace = true;
            foreach (Room existingRoom in rooms)
            {
                if (newHeartRoom.Overlaps(existingRoom, 2))
                {
                    canPlace = false;
                    break;
                }
            }

            if (canPlace)
            {
                heartRoom = newHeartRoom;
                rooms.Insert(0, heartRoom);
                CarveRoom(heartRoom);
                Debug.Log($"[ProceduralDungeonGenerator] Heart Room generiert: {heartRoomSize}x{heartRoomSize} at {heartRoom.center}");
                break;
            }
        }
    }

    void CarveRoom(Room room)
    {
        for (int x = room.x; x < room.x + room.width; x++)
            for (int y = room.y; y < room.y + room.height; y++)
                if (x >= 0 && x < dungeonWidth && y >= 0 && y < dungeonHeight)
                    dungeonGrid[x, y] = TileType.Floor;
    }

    void ConnectRooms()
    {
        for (int i = 0; i < rooms.Count - 1; i++)
            ConnectTwoRooms(rooms[i], rooms[i + 1]);

        if (rooms.Count > 2)
            ConnectTwoRooms(rooms[rooms.Count - 1], rooms[0]);
    }

    void ConnectTwoRooms(Room roomA, Room roomB)
    {
        Vector2Int pointA = roomA.center;
        Vector2Int pointB = roomB.center;

        if (random.Next(0, 2) == 0)
        {
            CreateHorizontalCorridor(pointA.x, pointB.x, pointA.y);
            CreateVerticalCorridor(pointA.y, pointB.y, pointB.x);
        }
        else
        {
            CreateVerticalCorridor(pointA.y, pointB.y, pointA.x);
            CreateHorizontalCorridor(pointA.x, pointB.x, pointB.y);
        }
    }

    void CreateHorizontalCorridor(int x1, int x2, int y)
    {
        int startX = Mathf.Min(x1, x2);
        int endX = Mathf.Max(x1, x2);

        for (int x = startX; x <= endX; x++)
            for (int w = 0; w < corridorWidth; w++)
            {
                int corridorY = y + w - corridorWidth / 2;
                if (corridorY >= 0 && corridorY < dungeonHeight && x >= 0 && x < dungeonWidth)
                    dungeonGrid[x, corridorY] = TileType.Floor;
            }
    }

    void CreateVerticalCorridor(int y1, int y2, int x)
    {
        int startY = Mathf.Min(y1, y2);
        int endY = Mathf.Max(y1, y2);

        for (int y = startY; y <= endY; y++)
            for (int w = 0; w < corridorWidth; w++)
            {
                int corridorX = x + w - corridorWidth / 2;
                if (corridorX >= 0 && corridorX < dungeonWidth && y >= 0 && y < dungeonHeight)
                    dungeonGrid[corridorX, y] = TileType.Floor;
            }
    }

    void ApplyTiles()
    {
        if (tilemap == null) return;

        BoundsInt area = new BoundsInt(0, 0, 0, dungeonWidth, dungeonHeight, 1);
        TileBase[] tileArray = new TileBase[dungeonWidth * dungeonHeight];

        for (int x = 0; x < dungeonWidth; x++)
        {
            for (int y = 0; y < dungeonHeight; y++)
            {
                Vector3Int pos = new Vector3Int(x, y, 0);
                TileBase tile;

                if (dungeonGrid[x, y] == TileType.Floor)
                {
                    if (IsInHeartRoom(pos))
                    {
                        // Tunnel Rule Tile nur für Dungeonherz-Bereich
                        tile = floorTile;
                    }
                    else
                    {
                        // Neutral Ground Rule Tile für Portal-Bereich und andere Räume
                        tile = neutralTile;
                    }
                }
                else
                {
                    if (useStarterChunk && isStarterChunk)
                    {
                        // Im Starter Chunk: Earth Rule Tile für grabbare Erde
                        tile = voidTile;
                    }
                    else
                    {
                        // In normalen Chunks: Earth Rule Tile für leere Bereiche
                        tile = voidTile;
                    }
                }

                tileArray[x + y * dungeonWidth] = tile;
            }
        }

        tilemap.SetTilesBlock(area, tileArray);
    }

    /// <summary>
    /// Setzt die visuellen Gold- und Jewel-Tiles auf der Tilemap
    /// </summary>
    /// <summary>
    /// Setzt die visuellen Gold- und Jewel-Tiles auf der Tilemap
    /// mit organisch geformten „Blobs“ statt starren Rechtecken.
    /// </summary>
    void ApplyGoldTiles()
    {
        if (tilemap == null) return;
        if (goldAreas == null || goldAreas.Count == 0) return;

        int goldTilesSet = 0;

        // Stärke des Zufalls (0–1): je höher, desto dichter das Geflecht
        float fillDensity = 0.8f;

        foreach (var area in goldAreas)
        {
            // Nur reine Gold-Areale verarbeiten
            if (!area.isGold) continue;

            Vector2 center = area.center;
            float halfW = area.width * 0.5f;
            float halfH = area.height * 0.5f;

            int xMin = Mathf.Max(0, Mathf.FloorToInt(center.x - halfW));
            int xMax = Mathf.Min(dungeonWidth - 1, Mathf.CeilToInt(center.x + halfW));
            int yMin = Mathf.Max(0, Mathf.FloorToInt(center.y - halfH));
            int yMax = Mathf.Min(dungeonHeight - 1, Mathf.CeilToInt(center.y + halfH));

            // Zentrum sicher belegen
            int cx = Mathf.RoundToInt(center.x);
            int cy = Mathf.RoundToInt(center.y);
            if (cx >= 0 && cx < dungeonWidth && cy >= 0 && cy < dungeonHeight
                && dungeonGrid[cx, cy] == TileType.Void)
            {
                tilemap.SetTile(new Vector3Int(cx, cy, 0), goldWallTile ?? voidTile);
                goldTilesSet++;
            }

            for (int x = xMin; x <= xMax; x++)
            {
                for (int y = yMin; y <= yMax; y++)
                {
                    if (dungeonGrid[x, y] != TileType.Void) continue;

                    // Ellipsen-Maske
                    float dx = (x - center.x) / halfW;
                    float dy = (y - center.y) / halfH;
                    if (dx * dx + dy * dy > 1f) continue;

                    // Wahrscheinlichkeit sinkt mit Distanz²
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float prob = fillDensity * (1f - dist * dist);

                    if (Random.value > prob) continue;

                    tilemap.SetTile(new Vector3Int(x, y, 0), goldWallTile ?? voidTile);
                    goldTilesSet++;
                }
            }
        }

        tilemap.RefreshAllTiles();
        Debug.Log($"[ProceduralDungeonGenerator] Gold-Tiles gesetzt: {goldTilesSet}");
    }




    bool IsInHeartRoom(Vector3Int pos)
    {
        if (!heartRoom.isHeartRoom) return false;

        int expandedSize = heartRoomSize + (heartAreaExpansion * 2);
        int startX = heartRoom.x - heartAreaExpansion;
        int startY = heartRoom.y - heartAreaExpansion;
        int endX = startX + expandedSize;
        int endY = startY + expandedSize;

        return pos.x >= startX && pos.x < endX &&
               pos.y >= startY && pos.y < endY;
    }

    void SpawnHeart()
    {
        if (dungeonHeartPrefab == null || !generateHeartRoom) return;

        if (currentDungeonHeart != null)
        {
#if UNITY_EDITOR
            DestroyImmediate(currentDungeonHeart);
#else
            Destroy(currentDungeonHeart);
#endif
        }

        foreach (Room room in rooms)
        {
            if (room.isHeartRoom)
            {
                Vector3 pos = tilemap.CellToWorld(new Vector3Int(room.center.x, room.center.y, 0));

                if (useXZYSwizzle)
                    pos = new Vector3(pos.x + 0.5f, objectHeightOffset, pos.z + 0.5f);
                else
                    pos = new Vector3(pos.x + 0.5f, pos.y + objectHeightOffset, pos.z + 0.5f);

#if UNITY_EDITOR
                currentDungeonHeart = (GameObject)PrefabUtility.InstantiatePrefab(dungeonHeartPrefab, objectParent);
                currentDungeonHeart.transform.position = pos;
#else
                currentDungeonHeart = Instantiate(dungeonHeartPrefab, pos, Quaternion.identity, objectParent);
#endif
                currentDungeonHeart.name = "DungeonHeart";
                break;
            }
        }
    }

    // Helper methods
    public Vector2Int GetActiveChunkPosition()
    {
        return activeChunkPosition;
    }

    public int GetGeneratedChunkCount()
    {
        return generatedChunks.Count;
    }

    public Room GetHeartRoom()
    {
        return heartRoom;
    }

    public Vector2Int GetPortalPosition()
    {
        return portalPosition;
    }

    public List<Room> GetAllRooms()
    {
        return new List<Room>(rooms);
    }

    public bool IsStarterChunk()
    {
        return isStarterChunk;
    }

    public List<GameObject> GetSpawnedImps()
    {
        return new List<GameObject>(spawnedImps);
    }

    public List<GoldArea> GetGoldAreas()
    {
        return new List<GoldArea>(goldAreas);
    }

    public bool IsPositionInAnyRoom(Vector2Int position)
    {
        foreach (Room room in rooms)
        {
            if (position.x >= room.x && position.x < room.x + room.width &&
                position.y >= room.y && position.y < room.y + room.height)
            {
                return true;
            }
        }
        return false;
    }

    public Room? GetRoomAtPosition(Vector2Int position)
    {
        foreach (Room room in rooms)
        {
            if (position.x >= room.x && position.x < room.x + room.width &&
                position.y >= room.y && position.y < room.y + room.height)
            {
                return room;
            }
        }
        return null;
    }

    // UI-Methoden für Inspector-Buttons
    [ContextMenu("Generate Starter Chunk")]
    public void ForceGenerateStarterChunk()
    {
        useStarterChunk = true;
        GenerateDungeon();
    }

    [ContextMenu("Generate Normal Chunk")]
    public void ForceGenerateNormalChunk()
    {
        useStarterChunk = false;
        GenerateDungeon();
    }

    [ContextMenu("Position Camera on Heart")]
    public void ForcePositionCamera()
    {
        if (heartRoom.isHeartRoom)
        {
            PositionCameraOnDungeonHeart();
        }
        else
        {
            Debug.LogWarning("[ProceduralDungeonGenerator] Kein Dungeonherz vorhanden für Kamera-Positionierung!");
        }
    }

    [ContextMenu("Spawn Heart Room Contents")]
    public void ForceSpawnHeartRoomContents()
    {
        if (heartRoom.isHeartRoom)
        {
            SpawnImpsInHeartRoom();
        }
        else
        {
            Debug.LogWarning("[ProceduralDungeonGenerator] Kein Dungeonherz-Raum vorhanden für Imp-Spawning!");
        }
    }

    [ContextMenu("Generate Gold Areas")]
    public void ForceGenerateGoldAreas()
    {
        if (useStarterChunk && isStarterChunk)
        {
            goldAreas.Clear();
            GenerateGoldAreas();

            // Visuelle Tiles aktualisieren
            ApplyTiles();
            if (spawnGoldResources)
            {
                ApplyGoldTiles();
            }

            // DigManager Integration aktualisieren
            if (DigManager.Instance != null)
            {
                IntegrateWithDigManager();
            }

            Debug.Log($"[ProceduralDungeonGenerator] {goldAreas.Count} Gold-Bereiche mit visuellen Tiles manuell generiert");
        }
        else
        {
            Debug.LogWarning("[ProceduralDungeonGenerator] Gold-Bereiche nur in Starter Chunks verfügbar!");
        }
    }

    [ContextMenu("Apply Gold Tiles Only")]
    public void ForceApplyGoldTiles()
    {
        if (useStarterChunk && isStarterChunk && goldAreas.Count > 0)
        {
            ApplyGoldTiles();
            Debug.Log("[ProceduralDungeonGenerator] Gold-Tiles manuell angewendet");
        }
        else
        {
            Debug.LogWarning("[ProceduralDungeonGenerator] Keine Gold-Bereiche zum Anwenden verfügbar!");
        }
    }

    [ContextMenu("Expand Left")]
    public void ExpandLeft() => ExpandDungeon("left");

    [ContextMenu("Expand Right")]
    public void ExpandRight() => ExpandDungeon("right");

    [ContextMenu("Expand Up")]
    public void ExpandUp() => ExpandDungeon("up");

    [ContextMenu("Expand Down")]
    public void ExpandDown() => ExpandDungeon("down");

    // Visualization in Scene View
    void OnDrawGizmosSelected()
    {
        if (!showActiveChunk) return;

        Vector2Int worldOffset = new Vector2Int(
            activeChunkPosition.x * dungeonWidth,
            activeChunkPosition.y * dungeonHeight
        );

        Vector3 chunkCenter = new Vector3(
            worldOffset.x + dungeonWidth * 0.5f,
            worldOffset.y + dungeonHeight * 0.5f,
            0
        );

        // Aktiver Chunk - unterschiedliche Farbe für Starter vs Normal
        Gizmos.color = (isStarterChunk && activeChunkPosition == Vector2Int.zero) ? starterChunkColor : activeChunkColor;
        Gizmos.DrawWireCube(chunkCenter, new Vector3(dungeonWidth, dungeonHeight, 0));

        // Andere generierte Chunks
        Gizmos.color = Color.gray;
        foreach (Vector2Int chunkPos in generatedChunks)
        {
            if (chunkPos == activeChunkPosition) continue;

            Vector2Int offset = new Vector2Int(
                chunkPos.x * dungeonWidth,
                chunkPos.y * dungeonHeight
            );

            Vector3 center = new Vector3(
                offset.x + dungeonWidth * 0.5f,
                offset.y + dungeonHeight * 0.5f,
                0
            );

            Gizmos.DrawWireCube(center, new Vector3(dungeonWidth, dungeonHeight, 0));
        }

        // Heart Room Bereich
        if (heartRoom.isHeartRoom)
        {
            Vector3 heartCenter = new Vector3(heartRoom.center.x, heartRoom.center.y, 0);
            int expandedSize = heartRoomSize + (heartAreaExpansion * 2);

            Gizmos.color = Color.red;
            Gizmos.DrawWireCube(heartCenter, new Vector3(heartRoomSize, heartRoomSize, 0));

            if (heartAreaExpansion > 0)
            {
                Gizmos.color = Color.magenta;
                Gizmos.DrawWireCube(heartCenter, new Vector3(expandedSize, expandedSize, 0));
            }
        }

        // Portal Position (nur im Starter Chunk)
        if (useStarterChunk && isStarterChunk && portalPosition != Vector2Int.zero)
        {
            Vector3 portalCenter = new Vector3(portalPosition.x, portalPosition.y, 0);

            Gizmos.color = Color.cyan;
            Gizmos.DrawWireCube(portalCenter, new Vector3(portalAreaSize, portalAreaSize, 0));

            // Linie zwischen Portal und Dungeonherz
            if (heartRoom.isHeartRoom)
            {
                Gizmos.color = Color.yellow;
                Vector3 heartPos = new Vector3(heartRoom.center.x, heartRoom.center.y, 0);
                Gizmos.DrawLine(portalCenter, heartPos);

                // Zeige Distanz als Text (nur in Scene View)
                float distance = Vector2.Distance(portalPosition, heartRoom.center);
#if UNITY_EDITOR
                UnityEditor.Handles.Label(
                    (portalCenter + heartPos) * 0.5f,
                    $"Distance: {distance:F1}"
                );
#endif
            }
        }

        // Gold-Bereiche visualisieren (nur im Starter Chunk)
        if (useStarterChunk && isStarterChunk && goldAreas.Count > 0)
        {
            foreach (GoldArea goldArea in goldAreas)
            {
                Vector3 goldCenter = new Vector3(goldArea.center.x, goldArea.center.y, 0);

                // Unterschiedliche Farben für Gold vs Jewels
                Gizmos.color = goldArea.isGold ? Color.yellow : Color.magenta;
                Gizmos.DrawWireCube(goldCenter, new Vector3(goldArea.width, goldArea.height, 0));

                // Gefüllte Box mit transparenter Farbe
                Color fillColor = goldArea.isGold ? Color.yellow : Color.magenta;
                fillColor.a = 0.3f;
                Gizmos.color = fillColor;
                Gizmos.DrawCube(goldCenter, new Vector3(goldArea.width, goldArea.height, 0));

#if UNITY_EDITOR
                // Label für Gold-Bereich
                UnityEditor.Handles.Label(
                    goldCenter + Vector3.up * 0.5f,
                    goldArea.isGold ? $"Gold {goldArea.width}x{goldArea.height}" : $"Jewels {goldArea.width}x{goldArea.height}"
                );
#endif
            }
        }
    }
}
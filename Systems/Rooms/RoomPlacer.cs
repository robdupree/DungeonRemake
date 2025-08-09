// RoomPlacer.cs - Überarbeitet für Creature Attraction System
using System.Linq;
using UnityEngine;
using UnityEngine.Tilemaps;

public class RoomPlacer : MonoBehaviour
{
    [Header("Scene References")]
    public Camera mainCamera;
    public Tilemap tilemap;
    public GameObject tileClickHandler;

    [Header("Original Room Tiles")]
    public TileBase treasuryTile;
    public TileBase lairTile;
    public TileBase trainingTile;

    [Header("New Room Tiles - Creature Attraction")]
    public TileBase libraryTile;
    public TileBase hatcheryTile;
    public TileBase workshopTile;
    public TileBase prisonTile;
    public TileBase tortureChamberTile;
    public TileBase templeTile;
    public TileBase graveyardTile;
    public TileBase barracksTile;

    [Header("Original Ghost Prefabs")]
    public GameObject ghostTreasuryPrefab;
    public GameObject ghostLairPrefab;
    public GameObject ghostTrainingPrefab;

    [Header("New Ghost Prefabs - Creature Attraction")]
    public GameObject ghostLibraryPrefab;
    public GameObject ghostHatcheryPrefab;
    public GameObject ghostWorkshopPrefab;
    public GameObject ghostPrisonPrefab;
    public GameObject ghostTortureChamberPrefab;
    public GameObject ghostTemplePrefab;
    public GameObject ghostGraveyardPrefab;
    public GameObject ghostBarracksPrefab;

    [Header("Effects")]
    public AudioClip placementSound;
    public ParticleSystem placementEffectPrefab;
    public AudioSource audioSource;

    [Header("Layer Configuration")]
    [Tooltip("LayerMask für die Tilemap-Collider")]
    public LayerMask tilemapLayerMask;

    [Header("Room Costs")]
    [Tooltip("Gold-Kosten für verschiedene Raumtypen")]
    public int libraryCost = 200;
    public int hatcheryCost = 300;
    public int workshopCost = 400;
    public int prisonCost = 150;
    public int tortureChamberCost = 500;
    public int templeCost = 1000;
    public int graveyardCost = 800;
    public int barracksCost = 250;

    private GameObject currentGhost;
    private TileState currentRoom = TileState.Floor_Dug;
    private bool isPlacing = false;
    private Vector3Int? lastTilePos = null;

    void Update()
    {
        if (!isPlacing) return;

        if (GetGridTileUnderMouse(out Vector3Int tilePos, out Vector3 worldPos))
        {
            if (lastTilePos != tilePos)
            {
                lastTilePos = tilePos;
                UpdateGhostPosition(worldPos);
            }

            if (Input.GetMouseButtonDown(0))
            {
                if (CanPlaceRoomAt(tilePos))
                {
                    PlaceRoom(tilePos, worldPos);
                }
            }

            if (Input.GetMouseButtonDown(1))
            {
                CancelPlacement();
            }
        }
        else if (currentGhost)
        {
            currentGhost.SetActive(false);
        }
    }

    bool CanPlaceRoomAt(Vector3Int tilePos)
    {
        // Grundlegende Validierung
        if (!DigManager.Instance.tileMap.TryGetValue(tilePos, out var tileData))
        {
            Debug.LogWarning($"Kann Raum nicht platzieren: Position {tilePos} existiert nicht");
            return false;
        }

        // NUR Floor_Conquered erlauben - Spieler kann nur auf erobertem Gebiet bauen
        if (tileData.State != TileState.Floor_Conquered)
        {
            Debug.LogWarning($"Kann Raum nicht platzieren: Position {tilePos} hat State {tileData.State} (nur Floor_Conquered erlaubt)");
            return false;
        }

        // Gold-Kosten prüfen (optional - falls GameModeManager verfügbar)
        if (GameModeManager.Instance != null)
        {
            int cost = GetRoomCost(currentRoom);
            if (GameModeManager.Instance.PlayerGold < cost)
            {
                Debug.LogWarning($"Nicht genug Gold für {currentRoom}: Benötigt {cost}, verfügbar {GameModeManager.Instance.PlayerGold}");
                return false;
            }
        }

        // Spezielle Validierungen
        if (currentRoom == TileState.Room_Graveyard)
        {
            return ValidateGraveyardPlacement(tilePos);
        }

        return true;
    }

    void PlaceRoom(Vector3Int tilePos, Vector3 worldPos)
    {
        var tileData = DigManager.Instance.tileMap[tilePos];
        int cost = GetRoomCost(currentRoom);

        // Gold abziehen
        // GameModeManager.Instance.SpendGold(cost); // Falls du eine SpendGold Methode hast

        // Raum platzieren
        tileData.State = currentRoom;
        tilemap.SetTile(tilePos, GetTileForRoom(currentRoom));

        PlayPlacementFeedback(tilePos);
        TriggerCreatureAttractionCheck();

        // Spezielle Behandlung für Graveyard (automatisch 5x5)
        if (currentRoom == TileState.Room_Graveyard)
        {
            CompleteGraveyardConstruction(tilePos);
        }

        // Ghost bleibt für weitere Platzierungen
        UpdateGhostPosition(worldPos);

        Debug.Log($"Raum {currentRoom} für {cost} Gold platziert bei {tilePos}");
    }

    int GetRoomCost(TileState roomType)
    {
        return roomType switch
        {
            TileState.Room_Library => libraryCost,
            TileState.Room_Hatchery => hatcheryCost,
            TileState.Room_Workshop => workshopCost,
            TileState.Room_Prison => prisonCost,
            TileState.Room_TortureChamber => tortureChamberCost,
            TileState.Room_Temple => templeCost,
            TileState.Room_Graveyard => graveyardCost,
            TileState.Room_Barracks => barracksCost,
            _ => 0
        };
    }

    // === ORIGINAL ROOM CALLBACKS ===
    public void StartPlacement_Treasury() => StartPlacement(TileState.Room_Treasury, ghostTreasuryPrefab);
    public void StartPlacement_Lair() => StartPlacement(TileState.Room_Lair, ghostLairPrefab);
    public void StartPlacement_Training() => StartPlacement(TileState.Room_Training, ghostTrainingPrefab);

    // === NEW ROOM CALLBACKS ===
    public void StartPlacement_Library() => StartPlacement(TileState.Room_Library, ghostLibraryPrefab);
    public void StartPlacement_Hatchery() => StartPlacement(TileState.Room_Hatchery, ghostHatcheryPrefab);
    public void StartPlacement_Workshop() => StartPlacement(TileState.Room_Workshop, ghostWorkshopPrefab);
    public void StartPlacement_Prison() => StartPlacement(TileState.Room_Prison, ghostPrisonPrefab);
    public void StartPlacement_TortureChamber() => StartPlacement(TileState.Room_TortureChamber, ghostTortureChamberPrefab);
    public void StartPlacement_Temple() => StartPlacement(TileState.Room_Temple, ghostTemplePrefab);
    public void StartPlacement_Graveyard() => StartPlacement(TileState.Room_Graveyard, ghostGraveyardPrefab);
    public void StartPlacement_Barracks() => StartPlacement(TileState.Room_Barracks, ghostBarracksPrefab);

    void StartPlacement(TileState roomType, GameObject ghostPrefab)
    {
        // Prüfe ob genug Gold vorhanden
        int cost = GetRoomCost(roomType);
        if (GameModeManager.Instance.PlayerGold < cost)
        {
            Debug.LogWarning($"Nicht genug Gold für {roomType}: Benötigt {cost}");
            return;
        }

        CancelPlacement();

        currentRoom = roomType;

        if (ghostPrefab != null)
        {
            currentGhost = Instantiate(ghostPrefab);
            SetLayerRecursively(currentGhost, LayerMask.NameToLayer("Ignore Raycast"));
        }

        isPlacing = true;
        tileClickHandler.SetActive(false);
        GameModeManager.Instance.SetMode(GameMode.RoomPlacing);

        Debug.Log($"Raum-Platzierung gestartet: {roomType} (Kosten: {cost} Gold)");
    }

    void CancelPlacement()
    {
        if (currentGhost)
            Destroy(currentGhost);

        isPlacing = false;
        currentGhost = null;
        tileClickHandler.SetActive(true);
        GameModeManager.Instance.SetMode(GameMode.Default);
    }

    void UpdateGhostPosition(Vector3 worldPos)
    {
        if (!currentGhost) return;

        Vector3 cellWorldPos = tilemap.GetCellCenterWorld(tilemap.WorldToCell(worldPos));
        currentGhost.SetActive(true);
        currentGhost.transform.position = new Vector3(cellWorldPos.x, 0f, cellWorldPos.z);
    }

    void PlayPlacementFeedback(Vector3Int tilePos)
    {
        // Sound
        if (audioSource != null && placementSound != null)
            audioSource.PlayOneShot(placementSound);

        // Partikel
        if (placementEffectPrefab != null)
        {
            Vector3 world = tilemap.GetCellCenterWorld(tilePos);
            Instantiate(placementEffectPrefab, world, Quaternion.identity);
        }
    }

    void TriggerCreatureAttractionCheck()
    {
        if (CreatureAttractionManager.Instance != null)
        {
            CreatureAttractionManager.Instance.TriggerCreatureAttractionCheck();
            Debug.Log($"[RoomPlacer] Creature attraction check getriggert nach {currentRoom} Platzierung");
        }
    }

    TileBase GetTileForRoom(TileState state)
    {
        return state switch
        {
            // Original Räume
            TileState.Room_Treasury => treasuryTile,
            TileState.Room_Lair => lairTile,
            TileState.Room_Training => trainingTile,

            // Neue Creature Attraction Räume
            TileState.Room_Library => libraryTile,
            TileState.Room_Hatchery => hatcheryTile,
            TileState.Room_Workshop => workshopTile,
            TileState.Room_Prison => prisonTile,
            TileState.Room_TortureChamber => tortureChamberTile,
            TileState.Room_Temple => templeTile,
            TileState.Room_Graveyard => graveyardTile,
            TileState.Room_Barracks => barracksTile,

            _ => null
        };
    }

    bool GetGridTileUnderMouse(out Vector3Int tilePos, out Vector3 worldPos)
    {
        Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
        RaycastHit[] hits = Physics.RaycastAll(ray, Mathf.Infinity, tilemapLayerMask);

        if (hits.Length == 0)
        {
            tilePos = default;
            worldPos = default;
            return false;
        }

        RaycastHit nearest = hits.OrderBy(h => h.distance).First();
        worldPos = nearest.point;
        tilePos = tilemap.WorldToCell(worldPos);
        return true;
    }

    void SetLayerRecursively(GameObject obj, int layer)
    {
        obj.layer = layer;
        foreach (Transform child in obj.transform)
            SetLayerRecursively(child.gameObject, layer);
    }

    // === GRAVEYARD SPEZIAL-LOGIK ===
    bool ValidateGraveyardPlacement(Vector3Int centerPos)
    {
        // Prüfe 5x5 Bereich - NUR Floor_Conquered
        for (int x = -2; x <= 2; x++)
        {
            for (int y = -2; y <= 2; y++)
            {
                Vector3Int checkPos = centerPos + new Vector3Int(x, y, 0);
                if (!DigManager.Instance.tileMap.TryGetValue(checkPos, out var data))
                {
                    Debug.LogWarning($"Graveyard benötigt 5x5 erobertes Gebiet. Position {checkPos} existiert nicht");
                    return false;
                }

                // NUR Floor_Conquered für Graveyard - ganzer 5x5 Bereich muss erobert sein
                if (data.State != TileState.Floor_Conquered)
                {
                    Debug.LogWarning($"Graveyard benötigt 5x5 erobertes Gebiet. Position {checkPos} hat State {data.State} (Floor_Conquered benötigt)");
                    return false;
                }
            }
        }
        Debug.Log("Graveyard 5x5 Validierung erfolgreich - kompletter Bereich erobert");
        return true;
    }

    void CompleteGraveyardConstruction(Vector3Int centerPos)
    {
        var graveyardTileToUse = GetTileForRoom(TileState.Room_Graveyard);
        if (graveyardTileToUse == null)
        {
            Debug.LogError("Graveyard Tile nicht gefunden!");
            return;
        }

        int tilesPlaced = 0;
        for (int x = -2; x <= 2; x++)
        {
            for (int y = -2; y <= 2; y++)
            {
                Vector3Int tilePos = centerPos + new Vector3Int(x, y, 0);

                if (DigManager.Instance.tileMap.TryGetValue(tilePos, out var data))
                {
                    // KORRIGIERT: Erlaube alle drei Floor-Typen
                    if (data.State == TileState.Floor_Dug ||
                        data.State == TileState.Floor_Neutral ||
                        data.State == TileState.Floor_Conquered)
                    {
                        data.State = TileState.Room_Graveyard;
                        tilemap.SetTile(tilePos, graveyardTileToUse);
                        tilesPlaced++;
                    }
                }
            }
        }

        Debug.Log($"Graveyard 5x5 fertiggestellt bei {centerPos} ({tilesPlaced} Tiles platziert)");

        // Extra Creature Check für Graveyard da es speziell ist
        TriggerCreatureAttractionCheck();
    }

    // === DEBUG & INFO METHODEN ===
    [ContextMenu("Debug Room Info")]
    public void DebugRoomInfo()
    {
        Debug.Log("=== CREATURE ROOM REQUIREMENTS ===");
        Debug.Log("🔮 Library (≥12): Zauberin, Mentalist, Orakel, Baba, Pionier, Hexer");
        Debug.Log("🥚 Hatchery (≥8-25): Skorpid, Oger, Bile Demon");
        Debug.Log("🔨 Workshop (≥8-20): Schildkämpfer, Zyklop, Pionier");
        Debug.Log("⛓️ Prison: Ghoul (durch verhungernde Gefangene)");
        Debug.Log("🗡️ Torture Chamber (≥8-15): Mentalist, Dämonin, Baba, Banshee (durch Folter-Tod)");
        Debug.Log("🏛️ Temple (≥10-25): Paladin, Orakel, Kleriker, Mönch, Opfer-Rituale");
        Debug.Log("💀 Graveyard (exakt 5x5): Vampir");
        Debug.Log("🛡️ Barracks (≥12-25): Schildkämpfer, Champion, Minotaurus");
        Debug.Log("=====================================");
    }

    [ContextMenu("Debug Current Room Stats")]
    public void DebugCurrentRoomStats()
    {
        if (CreatureAttractionManager.Instance != null)
        {
            CreatureAttractionManager.Instance.DebugRoomSizes();
        }
        else
        {
            Debug.LogWarning("CreatureAttractionManager nicht gefunden!");
        }
    }

    // === PUBLIC API FÜR UI ===
    public bool CanAffordRoom(TileState roomType)
    {
        int cost = GetRoomCost(roomType);
        return GameModeManager.Instance.PlayerGold >= cost;
    }

    public string GetRoomRequirementText(TileState roomType)
    {
        return roomType switch
        {
            TileState.Room_Library => "Attracts: Zauberin, Mentalist, Orakel\nCost: " + libraryCost + " Gold",
            TileState.Room_Hatchery => "Attracts: Skorpid, Oger\nCost: " + hatcheryCost + " Gold",
            TileState.Room_Workshop => "Attracts: Schildkämpfer, Zyklop\nCost: " + workshopCost + " Gold",
            TileState.Room_Prison => "Spawns: Ghoul (starvation)\nCost: " + prisonCost + " Gold",
            TileState.Room_TortureChamber => "Attracts: Mentalist, Dämonin\nSpawns: Banshee\nCost: " + tortureChamberCost + " Gold",
            TileState.Room_Temple => "Attracts: Paladin, Orakel, Kleriker\nSacrifice Rituals\nCost: " + templeCost + " Gold",
            TileState.Room_Graveyard => "Attracts: Vampir (5x5 required)\nCost: " + graveyardCost + " Gold",
            TileState.Room_Barracks => "Attracts: Schildkämpfer, Champion\nCost: " + barracksCost + " Gold",
            _ => "Unknown room type"
        };
    }
}
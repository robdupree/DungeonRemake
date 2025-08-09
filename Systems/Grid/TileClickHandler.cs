using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Tilemaps;

public class TileClickHandler : MonoBehaviour
{
    public Camera mainCam;
    public Tilemap tilemap;

    private bool isDragging = false;
    private bool deselectMode = false;
    private Vector3Int? lastModifiedTile = null;

    [Header("Konfiguration")]
    [Tooltip("Layer, auf dem die 3D-Tile-Volumen-Collider liegen.")]
    public LayerMask tileVolumeLayer;

    [Header("Integration")]
    [Tooltip("CreatureInteractionSystem für Cursor-Mode-Checking")]
    public CreatureInteractionSystem creatureInteractionSystem;

    // Ein kleiner Offset, um 'hit.point' einen winzigen Schritt INSIDE des getroffenen Colliders zu verschieben.
    private const float epsilon = 0.01f;

    void Start()
    {
        // Automatisch CreatureInteractionSystem finden falls nicht zugewiesen
        if (creatureInteractionSystem == null)
        {
            creatureInteractionSystem = FindObjectOfType<CreatureInteractionSystem>();
        }

        if (creatureInteractionSystem == null)
        {
            Debug.LogWarning("[TileClickHandler] Kein CreatureInteractionSystem gefunden - funktioniert nur im Standard-Modus");
        }
    }

    void Update()
    {
        // Prüfe ob wir Tile-Input verarbeiten sollen
        if (!ShouldHandleTileInput())
        {
            return;
        }

        if (Input.GetMouseButtonDown(0))
        {
            Vector3Int? clickedTile = GetTileUnderMouse();
            if (clickedTile.HasValue && DigManager.Instance.IsTileMarked(clickedTile.Value))
            {
                deselectMode = true;
            }
            else
            {
                deselectMode = false;
            }

            isDragging = true;
            TryModifyTileUnderMouse();
        }

        if (Input.GetMouseButtonUp(0))
        {
            isDragging = false;
            lastModifiedTile = null;
        }

        if (isDragging)
        {
            TryModifyTileUnderMouse();
        }
    }

    /// <summary>
    /// Prüft ob das TileClickHandler Input verarbeiten soll
    /// </summary>
    bool ShouldHandleTileInput()
    {
        // Falls kein CreatureInteractionSystem vorhanden, immer verarbeiten (Fallback)
        if (creatureInteractionSystem == null)
        {
            return true;
        }

        // Im Dig-Modus: Immer Tile-Input verarbeiten
        if (creatureInteractionSystem.CurrentCursorMode == CursorController.CursorMode.Dig)
        {
            return true;
        }

        // Im Standard-Modus: Nur verarbeiten wenn keine Kreaturen gehalten werden
        if (creatureInteractionSystem.CurrentCursorMode == CursorController.CursorMode.Standard)
        {
            // Kein Tile-Input wenn Kreaturen gehalten werden (um Kollision zu vermeiden)
            return !creatureInteractionSystem.IsHoldingCreatures;
        }

        return false;
    }

    void TryModifyTileUnderMouse()
    {
        Vector3Int? gridPosOpt = GetTileUnderMouse();
        if (!gridPosOpt.HasValue) return;

        Vector3Int gridPos = gridPosOpt.Value;

        if (lastModifiedTile.HasValue && lastModifiedTile.Value == gridPos)
            return;

        bool isMarked = DigManager.Instance.IsTileMarked(gridPos);

        if (deselectMode && isMarked)
        {
            DigManager.Instance.ToggleMarking(gridPos);
            lastModifiedTile = gridPos;

            if (creatureInteractionSystem != null && creatureInteractionSystem.DebugEnabled)
            {
                Debug.Log($"[TileClickHandler] Earth Tile demarkiert: {gridPos}");
            }
        }
        else if (!deselectMode && !isMarked)
        {
            DigManager.Instance.ToggleMarking(gridPos);
            lastModifiedTile = gridPos;

            if (creatureInteractionSystem != null && creatureInteractionSystem.DebugEnabled)
            {
                Debug.Log($"[TileClickHandler] Earth Tile markiert: {gridPos}");
            }
        }
    }

    /// <summary>
    /// Führt einen RaycastAll durch, sortiert Treffer nach Distanz, sucht den ersten Treffer
    /// im Layer 'tileVolumeLayer' und berechnet eine robuste Tile-Position.
    /// </summary>
    Vector3Int? GetTileUnderMouse()
    {
        Ray ray = mainCam.ScreenPointToRay(Input.mousePosition);
        // RaycastAll nur auf den Layer, der die Tile-Volumen enthält
        RaycastHit[] hits = Physics.RaycastAll(ray, Mathf.Infinity, tileVolumeLayer);

        if (hits.Length == 0)
            return null;

        // Den nächstliegenden Treffer (kleinste .distance) wählen
        RaycastHit hit = hits.OrderBy(h => h.distance).First();

        // VERBESSERTE Tile-Position-Berechnung
        Vector3Int cellPos = CalculateTilePosition(hit);

        // Debug für problematische Tiles
        if (creatureInteractionSystem != null && creatureInteractionSystem.DebugEnabled)
        {
            Debug.Log($"[TileClickHandler] Hit: {hit.point}, Normal: {hit.normal}, CellPos: {cellPos}");
        }

        return cellPos;
    }

    /// <summary>
    /// Berechnet die Tile-Position robuster, besonders für X-Achsen-Endstücke
    /// </summary>
    Vector3Int CalculateTilePosition(RaycastHit hit)
    {
        Vector3 hitPoint = hit.point;
        Vector3 normal = hit.normal;

        // METHODE 1: Standard-Epsilon (funktioniert für die meisten Fälle)
        Vector3 insidePoint = hitPoint + normal * epsilon;
        Vector3Int standardCell = tilemap.WorldToCell(insidePoint);

        // METHODE 2: Mehrere Epsilon-Varianten testen für robustere Erkennung
        Vector3Int[] candidateCells = new Vector3Int[]
        {
            standardCell,
            tilemap.WorldToCell(hitPoint + normal * (epsilon * 0.5f)),   // Kleinerer Offset
            tilemap.WorldToCell(hitPoint + normal * (epsilon * 2f)),      // Größerer Offset
            tilemap.WorldToCell(hitPoint - normal * epsilon),             // Umgekehrte Richtung
            tilemap.WorldToCell(hitPoint),                                // Direkter Hit-Point
        };

        // METHODE 3: Teste auch seitliche Offsets für X-Achsen-Probleme
        Vector3[] sideOffsets = new Vector3[]
        {
            Vector3.right * epsilon,
            Vector3.left * epsilon,
            Vector3.forward * epsilon,
            Vector3.back * epsilon,
            Vector3.up * epsilon,
            Vector3.down * epsilon
        };

        List<Vector3Int> allCandidates = new List<Vector3Int>(candidateCells);

        foreach (var sideOffset in sideOffsets)
        {
            allCandidates.Add(tilemap.WorldToCell(hitPoint + sideOffset));
        }

        // Finde den besten Kandidaten (der ein valides Tile hat)
        foreach (var candidate in allCandidates)
        {
            if (IsValidTilePosition(candidate))
            {
                if (creatureInteractionSystem != null && creatureInteractionSystem.DebugEnabled && candidate != standardCell)
                {
                    Debug.Log($"[TileClickHandler] Fallback verwendet: {candidate} (Standard: {standardCell})");
                }
                return candidate;
            }
        }

        // Falls nichts gefunden, verwende Standard-Ergebnis
        return standardCell;
    }

    /// <summary>
    /// Prüft ob eine Tile-Position valide ist (hat ein Tile im DigManager)
    /// </summary>
    bool IsValidTilePosition(Vector3Int pos)
    {
        if (DigManager.Instance == null) return false;
        return DigManager.Instance.tileMap.ContainsKey(pos);
    }

    #region Debug & Info

    /// <summary>
    /// Debug-Info für den aktuellen Input-Status
    /// </summary>
    public void LogInputStatus()
    {
        if (creatureInteractionSystem == null)
        {
            Debug.Log("[TileClickHandler] Status: Kein CreatureInteractionSystem - Standard-Modus");
            return;
        }

        string mode = creatureInteractionSystem.CurrentCursorMode.ToString();
        bool handlingInput = ShouldHandleTileInput();
        bool holdingCreatures = creatureInteractionSystem.IsHoldingCreatures;

        Debug.Log($"[TileClickHandler] Status: Mode={mode}, HandlingInput={handlingInput}, HoldingCreatures={holdingCreatures}");
    }

    /// <summary>
    /// Context Menu für Testing
    /// </summary>
    [ContextMenu("Log Current Input Status")]
    public void LogCurrentInputStatus()
    {
        LogInputStatus();
    }

    #endregion

    #region Debug-Gizmos
    private void OnDrawGizmosSelected()
    {
        // Hilfsmittel: Zeichne einen kleinen Würfel am InsidePoint jedes Hit, wenn Debugger aktiv ist
        Ray ray = mainCam != null ? mainCam.ScreenPointToRay(Input.mousePosition) : default;
        if (mainCam == null) return;

        // ALLE Hits anzeigen (nicht nur tileVolumeLayer)
        RaycastHit[] allHits = Physics.RaycastAll(ray, Mathf.Infinity);
        RaycastHit[] tileHits = Physics.RaycastAll(ray, Mathf.Infinity, tileVolumeLayer);

        // Debug: Zeige alle Hits
        Gizmos.color = Color.cyan;
        for (int i = 0; i < allHits.Length; i++)
        {
            Gizmos.DrawWireSphere(allHits[i].point + Vector3.up * (i * 0.1f), 0.03f);

#if UNITY_EDITOR
            if (creatureInteractionSystem != null && creatureInteractionSystem.DebugEnabled)
            {
                UnityEditor.Handles.Label(allHits[i].point + Vector3.up * (i * 0.1f + 0.2f),
                    $"Hit {i}: {allHits[i].collider.name}\nLayer: {allHits[i].collider.gameObject.layer}");
            }
#endif
        }

        if (tileHits.Length == 0)
        {
            // KEIN TILE-HIT - das ist das Problem!
            Gizmos.color = Color.red;
            Gizmos.DrawWireCube(ray.origin + ray.direction * 5f, Vector3.one * 0.2f);

#if UNITY_EDITOR
            if (creatureInteractionSystem != null && creatureInteractionSystem.DebugEnabled)
            {
                UnityEditor.Handles.Label(ray.origin + ray.direction * 5f + Vector3.up * 0.5f,
                    $"KEIN TILE HIT!\nLayer Mask: {tileVolumeLayer.value}\nAll Hits: {allHits.Length}");
            }
#endif
            return;
        }

        RaycastHit hit = tileHits.OrderBy(h => h.distance).First();

        // Zeichne Hit-Point
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(hit.point, 0.05f);

        // Zeichne Normal-Richtung
        Gizmos.color = Color.blue;
        Gizmos.DrawRay(hit.point, hit.normal * 0.3f);

        // Zeichne verschiedene Test-Punkte
        Vector3[] testPoints = new Vector3[]
        {
            hit.point + hit.normal * epsilon,           // Standard
            hit.point + hit.normal * (epsilon * 0.5f), // Kleiner
            hit.point + hit.normal * (epsilon * 2f),   // Größer
            hit.point - hit.normal * epsilon,          // Umgekehrt
            hit.point,                                  // Direkt
            hit.point + Vector3.right * epsilon,       // X+
            hit.point + Vector3.left * epsilon,        // X-
            hit.point + Vector3.forward * epsilon,     // Z+
            hit.point + Vector3.back * epsilon,        // Z-
        };

        for (int i = 0; i < testPoints.Length; i++)
        {
            Vector3Int cellPos = tilemap.WorldToCell(testPoints[i]);
            bool isValid = IsValidTilePosition(cellPos);

            Gizmos.color = isValid ? Color.green : Color.red;
            Gizmos.DrawWireCube(testPoints[i], Vector3.one * 0.05f);

            // Nummeriere die Test-Punkte
            if (i == 0)
            {
                Gizmos.color = Color.white;
                Gizmos.DrawWireCube(testPoints[i] + Vector3.up * 0.1f, Vector3.one * 0.02f);
            }
        }

        // Zeige finales Ergebnis
        Vector3Int finalCell = CalculateTilePosition(hit);
        Vector3 finalWorldPos = tilemap.GetCellCenterWorld(finalCell);

        Gizmos.color = Color.magenta;
        Gizmos.DrawWireCube(finalWorldPos, Vector3.one * 0.8f);

        // Zeige Input-Status
        if (creatureInteractionSystem != null)
        {
            bool shouldHandle = ShouldHandleTileInput();
            Gizmos.color = shouldHandle ? Color.green : Color.red;
            Gizmos.DrawWireCube(hit.point + Vector3.up * 0.3f, Vector3.one * 0.1f);
        }

        // Debug-Text im Scene-View (nur bei aktivem Debug)
        if (creatureInteractionSystem != null && creatureInteractionSystem.DebugEnabled)
        {
#if UNITY_EDITOR
            UnityEditor.Handles.Label(hit.point + Vector3.up * 0.5f,
                $"Cell: {finalCell}\nValid: {IsValidTilePosition(finalCell)}\nHit: {hit.collider.name}");
#endif
        }
    }
    #endregion
}
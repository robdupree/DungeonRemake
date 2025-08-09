using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Component für eroberbare GameObjects (Portale, Tempel etc.)
/// Das GameObject selbst wird erobert, nicht die Tiles darunter
/// </summary>
public class ConquerableAsset : MonoBehaviour
{
    [Header("Asset Info")]
    [Tooltip("Name des Assets (Portal, Tempel, etc.)")]
    public string assetName = "Portal";

    [Tooltip("Aktuelle Fraktion des Assets")]
    public Faction currentFaction = Faction.Neutral;

    [Header("Conquest Settings")]
    [Tooltip("Zeit in Sekunden um das Asset zu erobern")]
    public float conquestTime = 10f;

    [Tooltip("Maximale Anzahl Imps die gleichzeitig erobern können")]
    public int maxConquerors = 2;

    [Header("Visual Settings")]
    [Tooltip("Lichtsäulen um das Asset")]
    public GameObject[] lightPillars;

    [Tooltip("Hauptrenderer des Assets für Farbwechsel")]
    public Renderer mainRenderer;

    [Header("Faction Colors")]
    [Tooltip("Farbe für neutrale Assets")]
    public Color neutralColor = Color.cyan;

    [Tooltip("Farbe für Player-Assets")]
    public Color playerColor = Color.red;

    [Tooltip("Farbe für Enemy-Assets")]
    public Color enemyColor = Color.yellow;

    [Header("Conquest Positions")]
    [Tooltip("Positionen wo Imps stehen können um zu erobern (automatisch generiert falls leer)")]
    public Transform[] conquestPositions;

    // Runtime-Daten
    private List<GameObject> currentConquerors = new List<GameObject>();
    private float conquestProgress = 0f;
    private bool isBeingConquered = false;
    private Material originalMaterial;

    // Events
    public System.Action<ConquerableAsset, Faction> OnFactionChanged;

    void Start()
    {
        // Material speichern
        if (mainRenderer != null)
        {
            originalMaterial = mainRenderer.material;
        }

        // Conquest Positionen automatisch erstellen falls nicht vorhanden
        if (conquestPositions == null || conquestPositions.Length == 0)
        {
            CreateConquestPositions();
        }

        // Lichtsäulen automatisch erstellen falls nicht vorhanden
        if (lightPillars == null || lightPillars.Length == 0)
        {
            CreateLightPillars();
        }

        // Initial state setzen
        UpdateVisualState();

        // Bei ConquestManager registrieren
        if (ConquestManager.Instance != null)
        {
            ConquestManager.Instance.RegisterAsset(this);
        }

        // Debug.Log($"[ConquerableAsset] {assetName} initialisiert, Fraktion: {currentFaction}");
    }

    /// <summary>
    /// Erstellt automatisch Eroberungs-Positionen um das Asset
    /// </summary>
    private void CreateConquestPositions()
    {
        var positions = new List<Transform>();
        var angles = new float[] { 0f, 90f, 180f, 270f }; // 4 Richtungen

        for (int i = 0; i < Mathf.Min(maxConquerors, 4); i++)
        {
            var angle = angles[i] * Mathf.Deg2Rad;
            var offset = new Vector3(Mathf.Cos(angle) * 2f, 0f, Mathf.Sin(angle) * 2f);

            var conquestPoint = new GameObject($"ConquestPoint_{i}");
            conquestPoint.transform.SetParent(transform);
            conquestPoint.transform.localPosition = offset;

            positions.Add(conquestPoint.transform);
        }

        conquestPositions = positions.ToArray();
        //  Debug.Log($"[ConquerableAsset] {positions.Count} Eroberungs-Positionen für {assetName} erstellt");
    }

    /// <summary>
    /// Erstellt automatisch Lichtsäulen um das Asset
    /// </summary>
    private void CreateLightPillars()
    {
        var pillarPrefab = ConquestManager.Instance?.GetLightPillarPrefab();
        if (pillarPrefab == null) return;

        var pillars = new List<GameObject>();

        // Lichtsäulen in einem Kreis um das Asset
        int pillarCount = 6;
        for (int i = 0; i < pillarCount; i++)
        {
            var angle = (i * 360f / pillarCount) * Mathf.Deg2Rad;
            var offset = new Vector3(Mathf.Cos(angle) * 3f, 0.1f, Mathf.Sin(angle) * 3f);

            var pillar = Instantiate(pillarPrefab, transform.position + offset, Quaternion.identity, transform);

            var pillarScript = pillar.GetComponent<RoomPillar>();
            if (pillarScript != null)
            {
                pillarScript.Initialize(this);
            }

            pillars.Add(pillar);
        }

        lightPillars = pillars.ToArray();
        //  Debug.Log($"[ConquerableAsset] {pillars.Count} Lichtsäulen für {assetName} erstellt");
    }

    /// <summary>
    /// Versucht einen Imp zur Eroberung hinzuzufügen
    /// </summary>
    public bool TryStartConquest(GameObject imp, out Vector3 assignedPosition)
    {
        assignedPosition = Vector3.zero;

        // Prüfe ob Asset eroberbar ist
        if (currentFaction == Faction.Player)
        {
            //  Debug.Log($"[ConquerableAsset] {assetName} bereits erobert");
            return false;
        }

        // Prüfe ob noch Platz für weitere Eroberer
        if (currentConquerors.Count >= maxConquerors)
        {
            //  Debug.Log($"[ConquerableAsset] {assetName} bereits voll ({currentConquerors.Count}/{maxConquerors})");
            return false;
        }

        // Prüfe ob Asset von Player-Territorium erreichbar ist
        if (!IsAccessibleFromPlayerTerritory())
        {
            //  Debug.Log($"[ConquerableAsset] {assetName} nicht von Player-Territorium erreichbar");
            return false;
        }

        // Finde freie Eroberungs-Position
        var freePosition = FindFreeConquestPosition();
        if (freePosition == null)
        {
            // Debug.Log($"[ConquerableAsset] {assetName} keine freie Eroberungs-Position");
            return false;
        }

        // Füge Imp zur Eroberung hinzu
        currentConquerors.Add(imp);
        assignedPosition = freePosition.position;

        // Starte Eroberung falls erste Imp
        if (currentConquerors.Count == 1)
        {
            StartConquest();
        }

        //  Debug.Log($"[ConquerableAsset] {imp.name} beginnt Eroberung von {assetName}. {currentConquerors.Count}/{maxConquerors} Eroberer");
        return true;
    }

    /// <summary>
    /// Prüft ob Asset von Player-Territorium erreichbar ist
    /// </summary>
    private bool IsAccessibleFromPlayerTerritory()
    {
        var assetWorldPos = transform.position;

        //   Debug.Log($"[ConquerableAsset] Prüfe Erreichbarkeit für {assetName} bei Welt-Position: {assetWorldPos}");

        // SCHRITT 1: Konvertiere Portal-Position zu Tile-Koordinaten
        Vector3Int portalTilePos;

        if (DigManager.Instance?.tileController?.tilemap != null)
        {
            // Verwende Tilemap für korrekte Konvertierung
            portalTilePos = DigManager.Instance.tileController.tilemap.WorldToCell(assetWorldPos);
            //  Debug.Log($"[ConquerableAsset] Portal Tile-Position (via Tilemap): {portalTilePos}");
        }
        else
        {
            // Fallback: Manuelle Konvertierung
            portalTilePos = new Vector3Int(
                Mathf.FloorToInt(assetWorldPos.x),
                Mathf.FloorToInt(assetWorldPos.y),
                Mathf.FloorToInt(assetWorldPos.z)
            );
            //  Debug.Log($"[ConquerableAsset] Portal Tile-Position (Fallback): {portalTilePos}");
        }

        // SCHRITT 2: Prüfe alle angrenzenden Tile-Positionen
        var adjacentOffsets = new Vector3Int[] {
        Vector3Int.right,   // (1, 0, 0)
        Vector3Int.left,    // (-1, 0, 0)
        Vector3Int.up,      // (0, 1, 0) - aber das ist Z in der Welt!
        Vector3Int.down,    // (0, -1, 0)
        new Vector3Int(0, 0, 1),  // Z+ in Welt-Koordinaten
        new Vector3Int(0, 0, -1), // Z- in Welt-Koordinaten
    };

        foreach (var offset in adjacentOffsets)
        {
            var checkTilePos = portalTilePos + offset;

            // Prüfe ob Tile in DigManager existiert
            if (DigManager.Instance?.tileMap?.TryGetValue(checkTilePos, out var tileData) == true)
            {
                //  Debug.Log($"[ConquerableAsset] Gefundener Tile {checkTilePos}: {tileData.State}");

                if (IsPlayerTerritory(tileData.State))
                {
                    //  Debug.Log($"[ConquerableAsset] ✅ {assetName} erreichbar via Player-Territorium bei {checkTilePos} (State: {tileData.State})");
                    return true;
                }
            }
            else
            {
                //   Debug.Log($"[ConquerableAsset] Tile {checkTilePos} nicht in DigManager.tileMap gefunden");
            }
        }

        // SCHRITT 3: Erweiterte Suche in größerem Radius
        Debug.Log($"[ConquerableAsset] Direkte Nachbarn nicht gefunden - erweitere Suche...");

        for (int radius = 1; radius <= 3; radius++)
        {
            for (int x = -radius; x <= radius; x++)
            {
                for (int z = -radius; z <= radius; z++)
                {
                    if (x == 0 && z == 0) continue; // Portal-Position selbst überspringen

                    var searchTilePos = new Vector3Int(portalTilePos.x + x, portalTilePos.y, portalTilePos.z + z);

                    if (DigManager.Instance?.tileMap?.TryGetValue(searchTilePos, out var tileData) == true)
                    {
                        //  Debug.Log($"[ConquerableAsset] Erweiterte Suche - Tile {searchTilePos}: {tileData.State}");

                        if (IsPlayerTerritory(tileData.State))
                        {
                            //   Debug.Log($"[ConquerableAsset] ✅ {assetName} erreichbar via erweiterte Suche bei {searchTilePos} (State: {tileData.State}, Radius: {radius})");
                            return true;
                        }
                    }
                }
            }
        }

        Debug.LogWarning($"[ConquerableAsset] {assetName} NICHT erreichbar! Alle Tiles im Umkreis:");

        for (int x = -2; x <= 2; x++)
        {
            for (int z = -2; z <= 2; z++)
            {
                var debugTilePos = new Vector3Int(portalTilePos.x + x, portalTilePos.y, portalTilePos.z + z);

                if (DigManager.Instance?.tileMap?.TryGetValue(debugTilePos, out var debugTile) == true)
                {
                    //  Debug.Log($"[ConquerableAsset] Debug - Tile {debugTilePos}: {debugTile.State}");
                }
                else
                {
                    //  Debug.Log($"[ConquerableAsset] Debug - Tile {debugTilePos}: NICHT GEFUNDEN");
                }
            }
        }

        return false;
    }

    /// <summary>
    /// Prüft ob TileState zu Player-Territorium gehört
    /// </summary>
    private bool IsPlayerTerritory(TileState state)
    {
        bool isPlayerTerritory = state == TileState.Floor_Dug ||
               state == TileState.Floor_Conquered ||
               state == TileState.Room_Treasury ||
               state == TileState.Room_Lair ||
               state == TileState.Room_Training ||
               state == TileState.Room_Portal_Player ||
               state == TileState.Room_Temple_Player ||
               state == TileState.Room_Library_Player ||
               state == TileState.Room_Armory_Player;

        if (isPlayerTerritory)
        {
            // Debug.Log($"[ConquerableAsset] Player-Territorium erkannt: {state}");
        }

        return isPlayerTerritory;
    }

    /// <summary>
    /// Findet eine freie Eroberungsposition
    /// </summary>
    private Transform FindFreeConquestPosition()
    {
        foreach (var position in conquestPositions)
        {
            bool isFree = true;

            // Prüfe ob Position bereits belegt
            foreach (var conqueror in currentConquerors)
            {
                if (conqueror != null)
                {
                    float distance = Vector3.Distance(conqueror.transform.position, position.position);
                    if (distance < 1f) // Position ist belegt
                    {
                        isFree = false;
                        break;
                    }
                }
            }

            if (isFree)
            {
                return position;
            }
        }

        return null;
    }

    /// <summary>
    /// Startet den Eroberungsprozess
    /// </summary>
    private void StartConquest()
    {
        isBeingConquered = true;
        conquestProgress = 0f;

        //  Debug.Log($"[ConquerableAsset] Eroberung von {assetName} gestartet!");

        // Lichtsäulen animieren
        StartPillarAnimation();
    }

    /// <summary>
    /// Aktualisiert den Eroberungsfortschritt
    /// </summary>
    void Update()
    {
        if (!isBeingConquered) return;

        // Prüfe ob noch Eroberer vorhanden
        currentConquerors.RemoveAll(c => c == null);

        if (currentConquerors.Count == 0)
        {
            StopConquest();
            return;
        }

        // Eroberungsfortschritt basierend auf Anzahl aktiver Eroberer
        float conquestSpeed = currentConquerors.Count / conquestTime;
        conquestProgress += conquestSpeed * Time.deltaTime;

        // Visuelle Updates
        UpdateConquestVisuals();

        // Prüfe auf Abschluss
        if (conquestProgress >= 1f)
        {
            CompleteConquest();
        }
    }

    /// <summary>
    /// Stoppt die Eroberung
    /// </summary>
    private void StopConquest()
    {
        isBeingConquered = false;
        conquestProgress = 0f;

        StopPillarAnimation();
        UpdateVisualState();

        //   Debug.Log($"[ConquerableAsset] Eroberung von {assetName} gestoppt");
    }

    /// <summary>
    /// Schließt die Eroberung ab
    /// </summary>
    private void CompleteConquest()
    {
        isBeingConquered = false;
        currentFaction = Faction.Player;
        currentConquerors.Clear();

        //  Debug.Log($"[ConquerableAsset] {assetName} wurde vollständig erobert!");

        // Visuelle Umstellung auf Player
        UpdateVisualState();

        // Events für andere Systeme
        OnFactionChanged?.Invoke(this, currentFaction);
    }

    /// <summary>
    /// Aktualisiert visuelle Darstellung basierend auf Fraktion
    /// </summary>
    private void UpdateVisualState()
    {
        Color targetColor = GetFactionColor(currentFaction);

        // Hauptrenderer färben
        if (mainRenderer != null)
        {
            mainRenderer.material.color = targetColor;
        }

        // Lichtsäulen aktualisieren
        foreach (var pillar in lightPillars)
        {
            if (pillar == null) continue;

            var pillarScript = pillar.GetComponent<RoomPillar>();
            if (pillarScript != null)
            {
                pillarScript.SetFaction(currentFaction);
            }
        }
    }

    /// <summary>
    /// Aktualisiert visuelle Effekte während Eroberung
    /// </summary>
    private void UpdateConquestVisuals()
    {
        Color neutralColor = GetFactionColor(Faction.Neutral);
        Color playerColor = GetFactionColor(Faction.Player);
        Color progressColor = Color.Lerp(neutralColor, playerColor, conquestProgress);

        if (mainRenderer != null)
        {
            mainRenderer.material.color = progressColor;
        }

        foreach (var pillar in lightPillars)
        {
            if (pillar == null) continue;

            var pillarScript = pillar.GetComponent<RoomPillar>();
            if (pillarScript != null)
            {
                pillarScript.SetColor(progressColor);
                pillarScript.SetConquestProgress(conquestProgress);
            }
        }
    }

    /// <summary>
    /// Startet Lichtsäulen-Animation
    /// </summary>
    private void StartPillarAnimation()
    {
        foreach (var pillar in lightPillars)
        {
            if (pillar == null) continue;

            var pillarScript = pillar.GetComponent<RoomPillar>();
            if (pillarScript != null)
            {
                pillarScript.StartConquestAnimation();
            }
        }
    }

    /// <summary>
    /// Stoppt Lichtsäulen-Animation
    /// </summary>
    private void StopPillarAnimation()
    {
        foreach (var pillar in lightPillars)
        {
            if (pillar == null) continue;

            var pillarScript = pillar.GetComponent<RoomPillar>();
            if (pillarScript != null)
            {
                pillarScript.StopConquestAnimation();
            }
        }
    }

    /// <summary>
    /// Gibt Farbe für Fraktion zurück
    /// </summary>
    private Color GetFactionColor(Faction faction)
    {
        return faction switch
        {
            Faction.Player => playerColor,
            Faction.Enemy => enemyColor,
            Faction.Neutral => neutralColor,
            _ => neutralColor
        };
    }

    /// <summary>
    /// Entfernt einen Eroberer
    /// </summary>
    public void RemoveConqueror(GameObject imp)
    {
        currentConquerors.Remove(imp);

        if (currentConquerors.Count == 0 && isBeingConquered)
        {
            StopConquest();
        }
    }

    /// <summary>
    /// Prüft ob Asset eroberbar ist
    /// </summary>
    public bool IsConquerable()
    {
        // WICHTIG: Prüfe JEDEN AUFRUF neu, nicht nur beim Start!
        bool isAccessible = IsAccessibleFromPlayerTerritory();
        bool notAlreadyPlayer = currentFaction != Faction.Player;
        bool hasRoomForWorkers = currentConquerors.Count < maxConquerors;

        // DEBUG: Logge warum Portal nicht eroberbar ist
        if (!isAccessible)
        {
            //  Debug.Log($"[ConquerableAsset] {assetName} nicht eroberbar: Nicht erreichbar");
        }
        else if (!notAlreadyPlayer)
        {
            //  Debug.Log($"[ConquerableAsset] {assetName} nicht eroberbar: Bereits Player-Fraktion");
        }
        else if (!hasRoomForWorkers)
        {
            //   Debug.Log($"[ConquerableAsset] {assetName} nicht eroberbar: Keine freien Slots ({currentConquerors.Count}/{maxConquerors})");
        }
        else
        {
            // Debug.Log($"[ConquerableAsset] {assetName} ist EROBERBAR! ✅");
        }

        return isAccessible && notAlreadyPlayer && hasRoomForWorkers;
    }


    /// <summary>
    /// Getter für Eroberungsfortschritt
    /// </summary>
    public float GetConquestProgress() => conquestProgress;

    /// <summary>
    /// Getter für aktuelle Eroberer-Anzahl
    /// </summary>
    public int GetConquerorCount() => currentConquerors.Count;

    void OnDestroy()
    {
        if (ConquestManager.Instance != null)
        {
            ConquestManager.Instance.UnregisterAsset(this);
        }

        if (originalMaterial != null)
        {
            DestroyImmediate(originalMaterial);
        }
    }
}

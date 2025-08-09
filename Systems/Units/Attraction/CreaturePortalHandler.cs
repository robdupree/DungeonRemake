// CreaturePortalHandler.cs - COMPLETE (Original + funktionierend)
using UnityEngine;

public class CreaturePortalHandler : MonoBehaviour
{
    [Header("Portal Control")]
    [Tooltip("Wird automatisch gesetzt wenn Portal erobert wird")]
    public bool isControlledByPlayer = false;

    [Header("Spawn Settings")]
    [Tooltip("Spawn-Position relativ zum Portal")]
    public Vector3 spawnOffset = Vector3.zero;

    [Tooltip("Zufälliger Spawn-Radius")]
    public float spawnRadius = 1f;

    [Header("Debug")]
    public bool enableDebugLogs = false;

    void Start()
    {
        // Automatische Portal-Kontrolle-Detection
        CheckPortalControlStatus();
    }

    void Update()
    {
        // Kontinuierliche Prüfung der Portal-Kontrolle
        if (Time.frameCount % 300 == 0) // Alle 5 Sekunden
        {
            CheckPortalControlStatus();
        }
    }

    /// <summary>
    /// Prüft automatisch ob Portal vom Player kontrolliert wird
    /// </summary>
    void CheckPortalControlStatus()
    {
        // Methode 1: Prüfe Tile-Status unter dem Portal
        Vector3Int portalTilePos = GetPortalTilePosition();

        if (DigManager.Instance?.tileMap?.TryGetValue(portalTilePos, out var tileData) == true)
        {
            bool wasControlled = isControlledByPlayer;

            // Portal ist kontrolliert wenn auf erobertem Gebiet
            isControlledByPlayer = (tileData.State == TileState.Floor_Conquered) ||
                                 (tileData.State == TileState.Room_Portal_Player);

            if (isControlledByPlayer != wasControlled)
            {
                LogDebug($"Portal-Kontrolle geändert: {wasControlled} → {isControlledByPlayer} (Tile: {tileData.State})");
            }
        }
        else
        {
            LogDebug($"Portal-Tile {portalTilePos} nicht in DigManager gefunden");
        }
    }

    /// <summary>
    /// Berechnet Tile-Position des Portals
    /// </summary>
    Vector3Int GetPortalTilePosition()
    {
        if (DigManager.Instance?.tileController?.tilemap != null)
        {
            return DigManager.Instance.tileController.tilemap.WorldToCell(transform.position);
        }
        else
        {
            // Fallback: Manuelle Berechnung
            return new Vector3Int(
                Mathf.FloorToInt(transform.position.x),
                Mathf.FloorToInt(transform.position.y),
                Mathf.FloorToInt(transform.position.z)
            );
        }
    }

    /// <summary>
    /// 🎯 HAUPTMETHODE: Spawnt Kreatur am Portal (ORIGINAL FUNKTIONIERT)
    /// </summary>
    public GameObject SpawnCreatureAtPortal(GameObject creaturePrefab)
    {
        if (creaturePrefab == null)
        {
            LogDebug("Kann keine Kreatur spawnen - Prefab ist null");
            return null;
        }

        if (!IsAvailableForSpawning())
        {
            LogDebug("Portal nicht verfügbar für Spawning");
            return null;
        }

        // Berechne Spawn-Position
        Vector3 spawnPosition = CalculateSpawnPosition();

        // Spawne Kreatur
        GameObject spawnedCreature = Instantiate(creaturePrefab, spawnPosition, Quaternion.identity);

        if (spawnedCreature != null)
        {
            LogDebug($"Kreatur {spawnedCreature.name} am Portal gespawnt bei {spawnPosition}");

            // WICHTIG: Registriere bei CreatureArrivalManager (ORIGINAL SYSTEM)
            if (CreatureArrivalManager.Instance != null)
            {
                CreatureArrivalManager.Instance.RegisterNewCreature(spawnedCreature);
            }
            else
            {
                Debug.LogWarning("CreatureArrivalManager.Instance ist null - Kreatur wird nicht registriert!");
            }

            return spawnedCreature;
        }
        else
        {
            Debug.LogError("Spawning fehlgeschlagen - Instantiate returned null");
            return null;
        }
    }

    /// <summary>
    /// Prüft ob Portal für Spawning verfügbar ist
    /// </summary>
    public bool IsAvailableForSpawning()
    {
        return isControlledByPlayer;
    }

    /// <summary>
    /// Berechnet sichere Spawn-Position
    /// </summary>
    Vector3 CalculateSpawnPosition()
    {
        Vector3 basePosition = transform.position + spawnOffset;

        // Zufälliger Offset innerhalb des Spawn-Radius
        if (spawnRadius > 0f)
        {
            Vector2 randomCircle = Random.insideUnitCircle * spawnRadius;
            basePosition += new Vector3(randomCircle.x, 0f, randomCircle.y);
        }

        // Prüfe NavMesh-Kompatibilität
        if (UnityEngine.AI.NavMesh.SamplePosition(basePosition, out UnityEngine.AI.NavMeshHit hit, 3f, UnityEngine.AI.NavMesh.AllAreas))
        {
            return hit.position;
        }

        // Fallback: Original-Position
        LogDebug("NavMesh-Sampling fehlgeschlagen - verwende Portal-Position");
        return transform.position;
    }

    void LogDebug(string message)
    {
        if (enableDebugLogs)
        {
            Debug.Log($"[CreaturePortalHandler] {message}");
        }
    }

    // === DEBUG METHODEN ===

    [ContextMenu("🔧 Force Portal Conquest")]
    public void ForcePortalConquest()
    {
        isControlledByPlayer = true;
        Debug.Log($"Portal {name} als erobert markiert (manuell)");
    }

    [ContextMenu("🔍 Debug Portal Status")]
    public void DebugPortalStatus()
    {
        Debug.Log("========== PORTAL STATUS ==========");
        Debug.Log($"Portal: {name}");
        Debug.Log($"Position: {transform.position}");
        Debug.Log($"Controlled: {isControlledByPlayer}");
        Debug.Log($"Available for Spawning: {IsAvailableForSpawning()}");

        Vector3Int tilePos = GetPortalTilePosition();
        Debug.Log($"Tile Position: {tilePos}");

        if (DigManager.Instance?.tileMap?.TryGetValue(tilePos, out var tileData) == true)
        {
            Debug.Log($"Tile State: {tileData.State}");
        }
        else
        {
            Debug.Log("Tile Data: NOT FOUND");
        }
        Debug.Log("==================================");
    }

    [ContextMenu("🧪 Test Creature Spawn")]
    public void TestCreatureSpawn()
    {
        // Versuche ein Test-Prefab zu finden
        var testPrefab = Resources.Load<GameObject>("TestCreature");

        if (testPrefab == null)
        {
            Debug.LogWarning("Kein TestCreature Prefab in Resources gefunden");

            // Erstelle temporäres Test-GameObject
            var tempGO = new GameObject("TempTestCreature");
            tempGO.AddComponent<DK.UnitAI>();

            GameObject spawned = SpawnCreatureAtPortal(tempGO);

            if (spawned != null)
            {
                Debug.Log($"✅ Test-Spawn erfolgreich: {spawned.name}");
            }
            else
            {
                Debug.LogError("❌ Test-Spawn fehlgeschlagen");
            }

            // Cleanup
            if (Application.isPlaying)
            {
                Destroy(tempGO);
            }
            else
            {
                DestroyImmediate(tempGO);
            }
        }
        else
        {
            GameObject spawned = SpawnCreatureAtPortal(testPrefab);
            Debug.Log(spawned != null ? "✅ Test-Spawn erfolgreich" : "❌ Test-Spawn fehlgeschlagen");
        }
    }

    // === GIZMOS für Debug ===
    void OnDrawGizmosSelected()
    {
        // Portal-Status visualisieren
        Gizmos.color = isControlledByPlayer ? Color.green : Color.red;
        Gizmos.DrawWireSphere(transform.position, 1f);

        // Spawn-Bereich visualisieren
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position + spawnOffset, spawnRadius);
    }
}
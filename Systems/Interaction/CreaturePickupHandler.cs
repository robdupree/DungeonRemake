using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using System.Collections;

/// <summary>
/// ULTRA-ROBUSTE VERSION - Komplett vereinfacht, keine Hover-Logik
/// Funktioniert NUR mit direktem Input-zu-Kreatur Mapping
/// </summary>
public class CreaturePickupHandler : MonoBehaviour
{
    [Header("=== DETECTION SETTINGS ===")]
    [Tooltip("Screen-Radius für Kreatur-Erkennung")]
    public float screenSelectRadius = 150f;

    [Tooltip("Maximale 3D-Distanz für Raycast")]
    public float maxRaycastDistance = 50f;

    [Header("=== PICKUP SETTINGS ===")]
    public int maxCreaturesHeld = 10;
    public float multiPickupRadius = 2f;
    public Transform creatureAnchor;
    public string anchorName = "CreatureAnchor";
    public Vector3 anchorLocalPosition = new Vector3(0, -0.5f, 0);

    [Header("=== DROP & FALL ===")]
    public float fallSpeed = 8f;
    public float maxFallSpeed = 15f;
    public float fallAcceleration = 20f;
    public float minFallHeight = 0.5f;

    [Header("=== DEBUG ===")]
    public bool enableDebugLogs = true;
    public bool enableDebugGizmos = true;

    // Public Properties - VEREINFACHT
    public bool IsHoldingCreatures => isHoldingCreatures;
    public int HeldCreatureCount => heldCreatures.Count;
    public int MaxCreaturesHeld => maxCreaturesHeld;
    public CreatureInteractable HoveredCreature => null; // DEAKTIVIERT

    // Private Variables
    private List<CreatureInteractable> heldCreatures = new List<CreatureInteractable>();
    private bool isHoldingCreatures = false;

    // References
    private CreatureInteractionSystem mainSystem;
    private CursorController cursorController;
    private Camera playerCamera;
    private LayerMask creatureLayer;
    private LayerMask tilemapLayerMask;

    // Input-Debouncing - REDUZIERT für bessere Responsivität
    private float lastInputTime = 0f;
    private const float INPUT_DEBOUNCE = 0.02f; // Nur 20ms statt 100ms

    public void Initialize()
    {
        mainSystem = CreatureInteractionSystem.Instance;
        if (mainSystem == null)
        {
            Debug.LogError("[CreaturePickupHandler] CreatureInteractionSystem Instance nicht gefunden!");
            return;
        }

        cursorController = mainSystem.cursorController;
        playerCamera = mainSystem.PlayerCamera;
        creatureLayer = mainSystem.CreatureLayer;
        tilemapLayerMask = mainSystem.TilemapLayerMask;

        SetupCreatureAnchor();

        if (enableDebugLogs)
            Debug.Log("[CreaturePickupHandler] Initialisiert - ULTRA-ROBUSTE VERSION");
    }

    private int lastProcessedFrame = -1;

    public void UpdateSystem()
    {
        // *** NOTFALL-THROTTLING: Verhindere mehrfache Ausführung pro Frame ***
        if (Time.frameCount == lastProcessedFrame)
        {
            return; // Bereits in diesem Frame verarbeitet
        }
        lastProcessedFrame = Time.frameCount;

        // NUR Input-Handling - KEIN Hovering
        HandleDirectInput();
        UpdateHeldCreatures();
    }

    void SetupCreatureAnchor()
    {
        if (cursorController?.CursorObject == null) return;

        if (creatureAnchor == null)
        {
            Transform existingAnchor = cursorController.CursorObject.transform.Find(anchorName);
            if (existingAnchor != null)
            {
                creatureAnchor = existingAnchor;
            }
            else
            {
                GameObject anchorObject = new GameObject(anchorName);
                anchorObject.transform.SetParent(cursorController.CursorObject.transform);
                anchorObject.transform.localPosition = anchorLocalPosition;
                anchorObject.transform.localRotation = Quaternion.identity;
                anchorObject.transform.localScale = Vector3.one;
                creatureAnchor = anchorObject.transform;
            }
        }
    }

    /// <summary>
    /// DIREKTES Input-Handling ohne Hover-Komplikationen
    /// VERBESSERT: Minimales Debouncing für maximale Responsivität
    /// </summary>
    /// <summary>
    /// ERSETZE NUR die HandleDirectInput() Methode in CreaturePickupHandler.cs mit dieser Version:
    /// Das Problem war: FindBestCreatureForPickup() lief kontinuierlich ohne Klicks
    /// </summary>
    void HandleDirectInput()
    {
        // MINIMALES Input-Debouncing - nur gegen Doppel-Klicks innerhalb 20ms
        if (Time.time - lastInputTime < INPUT_DEBOUNCE)
        {
            if (enableDebugLogs)
                Debug.Log($"[DIRECT-INPUT] Input zu schnell - {(Time.time - lastInputTime) * 1000:F0}ms seit letztem Input");
            return;
        }

        // Ignoriere Input im Dig-Modus
        if (cursorController != null && cursorController.CurrentMode == CursorController.CursorMode.Dig)
            return;

        // *** KRITISCHER FIX: NUR bei echten Klicks reagieren ***
        bool hasLeftClick = Input.GetMouseButtonDown(0);
        bool hasRightClick = Input.GetMouseButtonDown(1);
        bool hasMiddleClick = Input.GetMouseButtonDown(2);

        // FRÜHER AUSSTIEG: Keine Inputs -> keine Verarbeitung
        if (!hasLeftClick && !hasRightClick && !hasMiddleClick)
        {
            return; // *** WICHTIG: Verhindert Endlosschleife ***
        }

        // LINKSKLICK
        if (hasLeftClick)
        {
            lastInputTime = Time.time;

            if (enableDebugLogs)
                Debug.Log($"[DIRECT-INPUT] Linksklick erkannt - Holding: {isHoldingCreatures}");

            if (isHoldingCreatures)
            {
                // DROPPEN
                DropAllCreatures();
            }
            else
            {
                // PICKUP
                AttemptPickup();
            }
        }

        // RECHTSKLICK - Slap
        if (hasRightClick)
        {
            lastInputTime = Time.time;

            if (enableDebugLogs)
                Debug.Log($"[DIRECT-INPUT] Rechtsklick erkannt - Holding: {isHoldingCreatures}");

            if (!isHoldingCreatures)
            {
                AttemptSlap();
            }
        }

        // MITTELKLICK - Notfall-Drop
        if (hasMiddleClick && isHoldingCreatures)
        {
            lastInputTime = Time.time;

            if (enableDebugLogs)
                Debug.Log($"[DIRECT-INPUT] Mittelklick erkannt - Droppe alle Kreaturen");

            DropAllCreatures();
        }
    }

    /// <summary>
    /// Versuche Pickup mit ALLEN verfügbaren Methoden
    /// </summary>
    void AttemptPickup()
    {
        CreatureInteractable targetCreature = FindBestCreatureForPickup();

        if (targetCreature == null)
        {
            if (enableDebugLogs)
                Debug.Log("[PICKUP] Keine gültige Kreatur gefunden");
            return;
        }

        if (enableDebugLogs)
            Debug.Log($"[PICKUP] Versuche Pickup: {targetCreature.name}");

        if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))
        {
            PickupMultipleCreatures(targetCreature);
        }
        else
        {
            PickupSingleCreature(targetCreature);
        }
    }

    /// <summary>
    /// Versuche Slap
    /// </summary>
    void AttemptSlap()
    {
        CreatureInteractable targetCreature = FindBestCreatureForSlap();

        if (targetCreature == null)
        {
            if (enableDebugLogs)
                Debug.Log("[SLAP] Keine gültige Kreatur gefunden");
            return;
        }

        if (enableDebugLogs)
            Debug.Log($"[SLAP] Versuche Slap: {targetCreature.name}");

        // Triggere Slap über das SlapHandler-System
        var slapHandler = mainSystem.GetComponent<CreatureSlapHandler>();
        if (slapHandler != null)
        {
            slapHandler.SlapCreature(targetCreature);
        }
    }

    /// <summary>
    /// ROBUSTE Kreatur-Suche für Pickup mit MEHREREN Fallbacks
    /// </summary>
    CreatureInteractable FindBestCreatureForPickup()
    {
        if (playerCamera == null) return null;

        List<CreatureCandidate> candidates = new List<CreatureCandidate>();

        // METHODE 1: PHYSICS RAYCAST - ERSTE PRIORITÄT
        Ray mouseRay = playerCamera.ScreenPointToRay(Input.mousePosition);
        RaycastHit[] raycastHits = Physics.RaycastAll(mouseRay, maxRaycastDistance);

        if (enableDebugLogs)
            Debug.Log($"[PICKUP-SEARCH] Raycast fand {raycastHits.Length} Hits insgesamt");

        foreach (var hit in raycastHits)
        {
            var creature = GetCreatureFromHit(hit);
            if (IsValidForPickup(creature))
            {
                candidates.Add(new CreatureCandidate
                {
                    creature = creature,
                    distance = hit.distance,
                    method = "Physics",
                    priority = 1
                });

                if (enableDebugLogs)
                    Debug.Log($"[PICKUP-SEARCH] Physics-Kandidat: {creature.name} (Dist: {hit.distance:F2}m)");
            }
        }

        // METHODE 2: LAYERMASK RAYCAST - ZWEITE PRIORITÄT
        RaycastHit[] layerHits = Physics.RaycastAll(mouseRay, maxRaycastDistance, creatureLayer);

        if (enableDebugLogs)
            Debug.Log($"[PICKUP-SEARCH] Layer-Raycast fand {layerHits.Length} Hits");

        foreach (var hit in layerHits)
        {
            var creature = GetCreatureFromHit(hit);
            if (IsValidForPickup(creature) && !candidates.Any(c => c.creature == creature))
            {
                candidates.Add(new CreatureCandidate
                {
                    creature = creature,
                    distance = hit.distance,
                    method = "Layer",
                    priority = 2
                });

                if (enableDebugLogs)
                    Debug.Log($"[PICKUP-SEARCH] Layer-Kandidat: {creature.name} (Dist: {hit.distance:F2}m)");
            }
        }

        // METHODE 3: SCREEN-SPACE SEARCH - DRITTE PRIORITÄT
        var allCreatures = FindObjectsOfType<CreatureInteractable>();
        Vector2 mousePos = Input.mousePosition;

        if (enableDebugLogs)
            Debug.Log($"[PICKUP-SEARCH] Screen-Space prüft {allCreatures.Length} Kreaturen");

        foreach (var creature in allCreatures)
        {
            if (!IsValidForPickup(creature)) continue;
            if (candidates.Any(c => c.creature == creature)) continue; // Bereits gefunden

            Vector3 screenPoint = playerCamera.WorldToScreenPoint(creature.transform.position);
            if (screenPoint.z < 0f) continue; // Hinter Kamera

            Vector2 screenPos = new Vector2(screenPoint.x, screenPoint.y);
            float screenDistance = Vector2.Distance(screenPos, mousePos);

            if (screenDistance <= screenSelectRadius)
            {
                candidates.Add(new CreatureCandidate
                {
                    creature = creature,
                    distance = screenDistance,
                    method = "Screen",
                    priority = 3
                });

                if (enableDebugLogs)
                    Debug.Log($"[PICKUP-SEARCH] Screen-Kandidat: {creature.name} (Screen-Dist: {screenDistance:F1}px)");
            }
        }

        // METHODE 4: NAHBEREICHS-SUCHE - NOTFALL
        if (candidates.Count == 0)
        {
            if (enableDebugLogs)
                Debug.Log("[PICKUP-SEARCH] Keine Kandidaten - starte Nahbereichs-Suche");

            var nearbyCreatures = allCreatures
                .Where(c => IsValidForPickup(c))
                .Where(c => Vector3.Distance(playerCamera.transform.position, c.transform.position) < 10f)
                .OrderBy(c => Vector3.Distance(playerCamera.transform.position, c.transform.position))
                .Take(3);

            foreach (var creature in nearbyCreatures)
            {
                candidates.Add(new CreatureCandidate
                {
                    creature = creature,
                    distance = Vector3.Distance(playerCamera.transform.position, creature.transform.position),
                    method = "Nearby",
                    priority = 4
                });

                if (enableDebugLogs)
                    Debug.Log($"[PICKUP-SEARCH] Nearby-Kandidat: {creature.name}");
            }
        }

        // BESTE KREATUR AUSWÄHLEN
        if (candidates.Count == 0)
        {
            if (enableDebugLogs)
                Debug.Log("[PICKUP-SEARCH] Keine Kandidaten gefunden");
            return null;
        }

        var bestCandidate = candidates
            .OrderBy(c => c.priority)
            .ThenBy(c => c.distance)
            .First();

        if (enableDebugLogs)
            Debug.Log($"[PICKUP-SEARCH] BESTE WAHL: {bestCandidate.creature.name} " +
                     $"(Methode: {bestCandidate.method}, Priorität: {bestCandidate.priority})");

        return bestCandidate.creature;
    }

    /// <summary>
    /// Suche Kreatur für Slap (vereinfacht)
    /// </summary>
    CreatureInteractable FindBestCreatureForSlap()
    {
        var pickupCandidate = FindBestCreatureForPickup();
        if (pickupCandidate != null && pickupCandidate.canBeSlapped)
        {
            return pickupCandidate;
        }
        return null;
    }

    /// <summary>
    /// Extrahiert CreatureInteractable aus RaycastHit (mit Parent-Suche)
    /// </summary>
    CreatureInteractable GetCreatureFromHit(RaycastHit hit)
    {
        // Erst am Hit-Objekt selbst suchen
        var creature = hit.collider.GetComponent<CreatureInteractable>();
        if (creature != null) return creature;

        // Dann in Parent-Objekten suchen
        Transform parent = hit.collider.transform.parent;
        while (parent != null)
        {
            creature = parent.GetComponent<CreatureInteractable>();
            if (creature != null) return creature;
            parent = parent.parent;
        }

        return null;
    }

    /// <summary>
    /// Prüft ob Kreatur für Pickup gültig ist
    /// </summary>
    bool IsValidForPickup(CreatureInteractable creature)
    {
        return creature != null &&
               creature.isInteractable &&
               creature.canBePickedUp &&
               !heldCreatures.Contains(creature);
    }

    void PickupSingleCreature(CreatureInteractable creature)
    {
        if (heldCreatures.Count >= maxCreaturesHeld)
        {
            if (enableDebugLogs)
                Debug.Log($"[Pickup] Abgelehnt - Limit erreicht ({heldCreatures.Count}/{maxCreaturesHeld})");
            return;
        }

        DoPickupCreature(creature);
    }

    void PickupMultipleCreatures(CreatureInteractable centerCreature)
    {
        Vector3 center = centerCreature.transform.position;
        var nearbyCreatures = FindObjectsOfType<CreatureInteractable>()
            .Where(c => IsValidForPickup(c))
            .Where(c => Vector3.Distance(c.transform.position, center) <= multiPickupRadius)
            .OrderBy(c => Vector3.Distance(c.transform.position, center))
            .Take(maxCreaturesHeld - heldCreatures.Count);

        int pickupCount = 0;
        foreach (var creature in nearbyCreatures)
        {
            if (heldCreatures.Count >= maxCreaturesHeld) break;
            DoPickupCreature(creature);
            pickupCount++;
        }

        if (enableDebugLogs)
            Debug.Log($"[Multi-Pickup] {pickupCount} Kreaturen aufgenommen");
    }

    void DoPickupCreature(CreatureInteractable creature)
    {
        heldCreatures.Add(creature);
        creature.OnPickedUp();

        // Zur Hand anhängen
        if (creatureAnchor != null)
        {
            creature.transform.SetParent(creatureAnchor);
            Vector3 localPos = CalculateCreaturePosition(heldCreatures.Count - 1);
            creature.transform.localPosition = localPos;
            creature.transform.localRotation = Quaternion.identity;
            creature.transform.localScale = Vector3.one;
        }

        isHoldingCreatures = true;

        // Cursor-State
        cursorController.SetCursorState(CursorController.CursorState.Grab);

        CreatureInteractionSystem.TriggerCreaturePickedUp(creature);

        if (enableDebugLogs)
            Debug.Log($"[Pickup] {creature.name} aufgenommen. Total: {heldCreatures.Count}");
    }

    Vector3 CalculateCreaturePosition(int index)
    {
        if (heldCreatures.Count == 1)
            return Vector3.zero;

        float angleStep = 360f / heldCreatures.Count;
        float radius = 0.3f * Mathf.Min(1f, heldCreatures.Count * 0.3f);
        float angle = index * angleStep * Mathf.Deg2Rad;

        return new Vector3(
            Mathf.Cos(angle) * radius,
            0f,
            Mathf.Sin(angle) * radius
        );
    }

    void DropAllCreatures()
    {
        if (heldCreatures.Count == 0) return;

        if (enableDebugLogs)
            Debug.Log($"[Drop] Droppe {heldCreatures.Count} Kreaturen");

        foreach (var creature in heldCreatures)
        {
            if (creature != null)
            {
                creature.transform.SetParent(null);
                creature.transform.localScale = Vector3.one;
                StartCoroutine(PerformCreatureFall(creature));
            }
        }

        heldCreatures.Clear();
        isHoldingCreatures = false;

        // Cursor-State zurücksetzen
        cursorController.SetCursorState(CursorController.CursorState.Idle);
    }

    IEnumerator PerformCreatureFall(CreatureInteractable creature)
    {
        if (creature == null) yield break;

        Vector3 startPos = creature.transform.position;
        Vector3 groundPos = FindGroundBelow(startPos);
        float fallDistance = startPos.y - groundPos.y;

        if (fallDistance < minFallHeight)
        {
            creature.transform.position = groundPos;
            creature.OnDropped(groundPos);
            CreatureInteractionSystem.TriggerCreatureDropped(creature, groundPos);
            yield break;
        }

        Vector3 currentPos = startPos;
        float currentSpeed = fallSpeed;

        while (currentPos.y > groundPos.y + 0.05f)
        {
            currentSpeed += fallAcceleration * Time.deltaTime;
            currentSpeed = Mathf.Min(currentSpeed, maxFallSpeed);

            currentPos.y -= currentSpeed * Time.deltaTime;
            if (currentPos.y <= groundPos.y)
                currentPos.y = groundPos.y;

            creature.transform.position = currentPos;
            yield return null;
        }

        creature.transform.position = groundPos;
        creature.OnDropped(groundPos);
        CreatureInteractionSystem.TriggerCreatureDropped(creature, groundPos);

        if (enableDebugLogs)
            Debug.Log($"[Fall] {creature.name} gelandet bei {groundPos}");
    }

    Vector3 FindGroundBelow(Vector3 startPos)
    {
        Ray downRay = new Ray(startPos + Vector3.up * 0.1f, Vector3.down);

        if (Physics.Raycast(downRay, out RaycastHit hit, 50f, tilemapLayerMask))
        {
            return hit.point;
        }

        Vector3 groundPos = startPos;
        groundPos.y = 0f;
        return groundPos;
    }

    void UpdateHeldCreatures()
    {
        if (!isHoldingCreatures || heldCreatures.Count == 0) return;

        for (int i = 0; i < heldCreatures.Count; i++)
        {
            if (heldCreatures[i] != null)
            {
                Vector3 targetPos = CalculateCreaturePosition(i);
                heldCreatures[i].transform.localPosition = Vector3.Lerp(
                    heldCreatures[i].transform.localPosition, targetPos, Time.deltaTime * 5f);
            }
        }

        heldCreatures.RemoveAll(c => c == null);
        if (heldCreatures.Count == 0)
        {
            isHoldingCreatures = false;
        }
    }

    // Public API
    public void AddCreature(CreatureInteractable creature)
    {
        if (heldCreatures.Count < maxCreaturesHeld && !heldCreatures.Contains(creature))
        {
            DoPickupCreature(creature);
        }
    }

    public void RemoveCreature(CreatureInteractable creature)
    {
        if (heldCreatures.Contains(creature))
        {
            heldCreatures.Remove(creature);

            if (creature != null)
            {
                creature.transform.SetParent(null);
                StartCoroutine(PerformCreatureFall(creature));
            }

            if (heldCreatures.Count == 0)
            {
                isHoldingCreatures = false;
            }
        }
    }

    public void DropAllCreaturesImmediately()
    {
        DropAllCreatures();
    }

    public void DrawGizmos()
    {
        if (!enableDebugGizmos) return;

        // Gehaltene Kreaturen
        if (creatureAnchor != null && heldCreatures.Count > 0)
        {
            Gizmos.color = Color.magenta;
            for (int i = 0; i < heldCreatures.Count; i++)
            {
                Vector3 localPos = CalculateCreaturePosition(i);
                Vector3 worldPos = creatureAnchor.TransformPoint(localPos);
                Gizmos.DrawWireCube(worldPos, Vector3.one * 0.3f);
            }
        }

        // Screen-Select-Radius
        if (playerCamera != null)
        {
            Ray mouseRay = playerCamera.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(mouseRay, out RaycastHit hit, 100f))
            {
                Gizmos.color = new Color(0, 1, 0, 0.3f);
                Gizmos.DrawWireSphere(hit.point, 2f);
            }
        }
    }
}

/// <summary>
/// Hilfsklasse für Kreatur-Kandidaten
/// </summary>
[System.Serializable]
public class CreatureCandidate
{
    public CreatureInteractable creature;
    public float distance;
    public string method;
    public int priority;
}
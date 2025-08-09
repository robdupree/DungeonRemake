using UnityEngine;
using DK;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// INTEGRIERT mit AdaptiveCursorSystem - Nutzt kontextabhängige 3D Cursor
/// SLAVE: Leitet alle Range-Settings vom AdaptiveCursorSystem ab
/// MULTI-PICKUP: Unterstützt mehrere Einheiten gleichzeitig
/// FOV-SKALIERUNG: Icons skalieren mit Kamera-Zoom
/// DROP-PREVIEW: Zeigt an wo Kreatur landen wird
/// KORRIGIERT: Vereinfachte Tile-Detection die wirklich funktioniert
/// </summary>
public class SimpleImpPickup : MonoBehaviour
{
    [Header("Setup")]
    public Camera playerCamera;
    public LayerMask impLayer = -1;
    public float holdHeight = 2f;

    [Header("Adaptive Cursor Integration")]
    public AdaptiveCursorSystem adaptiveCursor;
    public bool useAdaptiveCursor = true;

    [Header("🎯 DROP & FALL SETTINGS")]
    [Tooltip("Fallgeschwindigkeit beim Ablegen (m/s)")]
    [Range(1f, 20f)]
    public float fallSpeed = 8f;
    [Tooltip("Maximale Fallzeit bevor Imp auf Boden teleportiert wird")]
    [Range(1f, 10f)]
    public float maxFallTime = 3f;
    [Tooltip("Gravitationsbeschleunigung (addiert sich zur fallSpeed)")]
    [Range(0f, 20f)]
    public float gravity = 9.81f;
    [Tooltip("Offset von der Kamera weg für Fall-Startposition")]
    [Range(0f, 10f)]
    public float fallStartOffset = 2f;
    [Tooltip("Maximale Entfernung für NavMesh-Suche beim Drop")]
    [Range(1f, 20f)]
    public float navMeshSearchRadius = 5f;
    [Tooltip("Debug-Anzeige für Fall-Verhalten")]
    public bool showFallDebug = false;
    [Tooltip("Debug-Anzeige für NavMesh-Validierung")]
    public bool showNavMeshDebug = false;

    [Header("🎯 MULTI-PICKUP SYSTEM")]
    [Tooltip("Maximale Anzahl Einheiten die gleichzeitig gehalten werden können")]
    [Range(1, 10)]
    public int maxHeldCreatures = 5;
    [Tooltip("Grundlegender Abstand der Icons vom Cursor (in Bildschirm-Pixeln bei Standard-Zoom)")]
    [Range(5f, 300f)]
    public float iconBaseOffset = 100f;
    [Tooltip("Abstand zwischen Icon-Einheiten (in Bildschirm-Pixeln bei Standard-Zoom)")]
    [Range(5f, 150f)]
    public float iconSpacing = 80f;
    [Tooltip("Skalierung für Icon-Einheiten")]
    [Range(0.1f, 1f)]
    public float iconScale = 0.4f;
    [Tooltip("Höhenversatz für Icon-Einheiten (in Welt-Einheiten)")]
    [Range(-2f, 2f)]
    public float iconHeightOffset = 0.3f;

    [Header("🎯 FOV-ZOOM KOMPENSATION")]
    [Tooltip("Basis Field of View für Referenz-Skalierung (Standard-Zoom)")]
    [Range(5f, 90f)]
    public float baseFOV = 60f;

    [Header("🎯 DROP PREVIEW")]
    [Tooltip("Prefab für Drop-Circle (transparenter Ring am Boden)")]
    public GameObject dropCirclePrefab;
    [Tooltip("Farbe des Drop-Circles")]
    public Color dropCircleColor = new Color(0, 1, 0, 0.5f);
    [Tooltip("Größe des Drop-Circles")]
    [Range(0.5f, 3f)]
    public float dropCircleSize = 1f;

    [Header("🔧 DEBUG & TESTING")]
    [Tooltip("Aktiviert detaillierte Debug-Logs")]
    public bool showCurrentRangeInfo = true;

    [Space(10)]
    [Tooltip("Test-Button: Klicke hier um Tile-Detection zu testen")]
    public bool testTileDetection = false;

    [Tooltip("Test-Button: Klicke hier um Grab-Animation zu testen")]
    public bool testGrabAnimation = false;

    // 🎯 MULTI-PICKUP SYSTEM
    /// <summary>
    /// Stack von gehaltenen Kreaturen - Index 0 = neueste (in Hand), Rest = Icons
    /// </summary>
    private List<GameObject> heldCreatures = new List<GameObject>();

    /// <summary>
    /// Original-Skalierungen für Icon-Wiederherstellung
    /// </summary>
    private Dictionary<GameObject, Vector3> originalScales = new Dictionary<GameObject, Vector3>();

    // 🎯 DROP PREVIEW SYSTEM
    private GameObject dropCircleInstance;
    private bool isShowingDropPreview = false;

    // 🎯 PUBLIC PROPERTY für AdaptiveCursorSystem
    /// <summary>
    /// Gibt zurück ob gerade Kreaturen gehalten werden
    /// </summary>
    public bool IsHoldingCreature => heldCreatures.Count > 0;

    /// <summary>
    /// Anzahl der aktuell gehaltenen Kreaturen
    /// </summary>
    public int HeldCreatureCount => heldCreatures.Count;

    // 🎯 DIREKTE ABLEITUNG von AdaptiveCursorSystem (kein Caching)
    private float PickupRange => adaptiveCursor != null ? adaptiveCursor.HandCursorRange : 5f;
    private float PickupPriorityRadius => adaptiveCursor != null ? adaptiveCursor.PriorityRadius : 2f;

    private Transform pickupAnchor;
    private Vector3 targetHoldPosition;

    // 🎯 LEGACY SUPPORT (für Rückwärtskompatibilität)
    private GameObject heldImp => heldCreatures.Count > 0 ? heldCreatures[0] : null;
    private bool isHolding => heldCreatures.Count > 0;

    void Start()
    {
        if (playerCamera == null)
            playerCamera = Camera.main;

        // Finde AdaptiveCursorSystem automatisch
        if (adaptiveCursor == null)
        {
            adaptiveCursor = AdaptiveCursorSystem.Instance;

            if (adaptiveCursor == null)
                adaptiveCursor = FindObjectOfType<AdaptiveCursorSystem>();
        }

        if (adaptiveCursor == null)
        {
            Debug.LogWarning("AdaptiveCursorSystem nicht gefunden - verwende einfachen Modus");
            useAdaptiveCursor = false;
        }
        else
        {
            Debug.Log($"✅ AdaptiveCursorSystem gefunden: {adaptiveCursor.name}");
            Debug.Log($"📊 Pickup orientiert sich an Cursor-Range: {PickupRange}m, Priority: {PickupPriorityRadius}m");
        }

        CreatePickupAnchor();
    }

    void Update()
    {
        // 🔧 TEST-BUTTONS im Inspector
        if (testTileDetection)
        {
            testTileDetection = false;
            Debug.Log("🔧 TILE-DETECTION TEST:");
            bool overTile = IsOverSelectableTile();
            Debug.Log($"Resultat: {(overTile ? "ÜBER TILE (Pickup blockiert)" : "KEIN TILE (Pickup erlaubt)")}");
        }

        if (testGrabAnimation)
        {
            testGrabAnimation = false;
            Debug.Log("🔧 GRAB-ANIMATION TEST:");
            TriggerGrabAnimation();
        }

        // 📊 Update Info-Fields für Inspector-Anzeige
        UpdateRangeInfo();

        // 🎯 NEUE LOGIK: Linksklick für Pickup, Rechtsklick für Drop
        if (Input.GetMouseButtonDown(0)) // LINKSKLICK für Pickup
        {
            // 🔧 ERSTE PRÜFUNG: Blockiere ALLE Aktionen über selektierbaren Tiles
            if (IsOverSelectableTile())
            {
                if (showCurrentRangeInfo)
                    Debug.Log("🚫 LINKSKLICK BLOCKIERT - Cursor über Earth/Gold/Rock-Tiles!");
                return; // FRÜHER EXIT: Keine Aktion über Tiles erlaubt
            }

            if (heldCreatures.Count < maxHeldCreatures) // Nur Pickup wenn Platz vorhanden
            {
                TryPickupImp();
            }
            else
            {
                if (showCurrentRangeInfo)
                    Debug.Log($"🎯 Pickup nicht möglich - maximale Kapazität erreicht ({heldCreatures.Count}/{maxHeldCreatures})");
            }
        }

        if (Input.GetMouseButtonDown(1)) // RECHTSKLICK für Drop
        {
            // 🔧 ERSTE PRÜFUNG: Blockiere ALLE Aktionen über selektierbaren Tiles  
            if (IsOverSelectableTile())
            {
                if (showNavMeshDebug)
                    Debug.LogWarning("🚫 RECHTSKLICK BLOCKIERT - Cursor über Earth/Gold/Rock-Tiles!");
                return; // FRÜHER EXIT: Keine Aktion über Tiles erlaubt
            }

            if (heldCreatures.Count > 0) // Nur Drop wenn etwas gehalten wird
            {
                // 🎯 ZWEITE PRÜFUNG: NavMesh-Validierung (nur noch für NavMesh, nicht mehr für Tiles)
                if (CanDropAtMousePosition())
                {
                    DropCreature(); // Drop nur die neueste Kreatur
                }
                else
                {
                    if (showNavMeshDebug)
                        Debug.LogWarning("🚫 Drop nicht möglich - kein NavMesh unter Mausposition gefunden!");
                }
            }
        }

        // 🎯 NEUE LOGIK: Drop-Preview beim Hovern (wenn Kreaturen gehalten werden)
        if (heldCreatures.Count > 0) // Nur zeigen wenn Kreaturen gehalten werden
        {
            ShowDropPreview();
        }
        else
        {
            HideDropPreview();
        }
    }

    void UpdateRangeInfo()
    {
        // Info nur für Debug-Zwecke - keine Inspector-Updates nötig
        if (showCurrentRangeInfo && Time.frameCount % 60 == 0) // Nur alle Sekunde loggen
        {
            Debug.Log($"📊 Pickup-Range: {PickupRange:F1}m, Priority: {PickupPriorityRadius:F1}m (von AdaptiveCursor)");
        }
    }

    void LateUpdate()
    {
        // Position jeden Frame für alle gehaltenen Kreaturen forcieren
        if (heldCreatures.Count > 0)
        {
            UpdateHeldCreaturePositions();
        }
    }

    /// <summary>
    /// 🎯 NEUE METHODE: Prüft ob an Mausposition ein Drop möglich ist (NavMesh vorhanden)
    /// </summary>
    bool CanDropAtMousePosition()
    {
        Vector3 mouseWorldPos = GetMouseWorldPosition();
        if (mouseWorldPos == Vector3.zero)
        {
            if (showNavMeshDebug)
                Debug.LogWarning("🎯 Keine gültige Maus-Weltposition gefunden");
            return false;
        }

        // Prüfe NavMesh an Mausposition
        bool hasNavMesh = UnityEngine.AI.NavMesh.SamplePosition(
            mouseWorldPos,
            out UnityEngine.AI.NavMeshHit hit,
            navMeshSearchRadius,
            UnityEngine.AI.NavMesh.AllAreas
        );

        if (showNavMeshDebug)
        {
            if (hasNavMesh)
            {
                Debug.Log($"🎯 ✅ NavMesh gefunden bei {mouseWorldPos} → Drop möglich bei {hit.position}");
            }
            else
            {
                Debug.LogWarning($"🎯 ❌ Kein NavMesh bei {mouseWorldPos} in {navMeshSearchRadius}m Radius gefunden");
            }
        }

        return hasNavMesh;
    }

    Vector3 GetMouseWorldPosition()
    {
        if (playerCamera == null) return Vector3.zero;

        Ray ray = playerCamera.ScreenPointToRay(Input.mousePosition);

        // 🎯 FIX für geneigte Kamera: Raycast auf Boden-Ebene (Y=0)
        Plane groundPlane = new Plane(Vector3.up, Vector3.zero);

        if (groundPlane.Raycast(ray, out float distance))
        {
            return ray.GetPoint(distance);
        }
        return Vector3.zero;
    }

    void CreatePickupAnchor()
    {
        // 🎯 NEUE LOGIK: Verwende CreatureAnchor vom Hand-Cursor
        if (useAdaptiveCursor && adaptiveCursor != null)
        {
            Transform handCursorAnchor = FindCreatureAnchorInHandCursor();
            if (handCursorAnchor != null)
            {
                pickupAnchor = handCursorAnchor;
                Debug.Log($"✅ Verwende CreatureAnchor vom Hand-Cursor: {pickupAnchor.name}");
                return;
            }
            else
            {
                Debug.LogWarning("⚠️ CreatureAnchor nicht im Hand-Cursor gefunden!");
            }
        }

        // Fallback: Eigenes Anchor-GameObject
        GameObject anchorObject = new GameObject("CreatureAnchor_Fallback");
        pickupAnchor = anchorObject.transform;
        Debug.Log("CreatureAnchor Fallback erstellt!");
    }

    /// <summary>
    /// 🎯 VEREINFACHTE METHODE: Findet den CreatureAnchor im Hand-Cursor Prefab
    /// </summary>
    Transform FindCreatureAnchorInHandCursor()
    {
        if (adaptiveCursor == null) return null;

        // 🎯 DIREKTER ZUGRIFF auf Hand-Cursor
        GameObject handCursor = adaptiveCursor.GetHandCursor();

        if (handCursor != null)
        {
            // Suche nach "CreatureAnchor" in Children
            Transform anchor = handCursor.transform.Find("CreatureAnchor");
            if (anchor == null)
            {
                // Fallback: Suche rekursiv in allen Children
                anchor = FindInChildren(handCursor.transform, "CreatureAnchor");
            }

            if (anchor != null)
            {
                Debug.Log($"🎯 CreatureAnchor gefunden: {anchor.name} in {handCursor.name}");
                return anchor;
            }
            else
            {
                Debug.LogWarning($"⚠️ 'CreatureAnchor' nicht gefunden in {handCursor.name}. Verfügbare Children:");
                LogAllChildren(handCursor.transform);
            }
        }
        else
        {
            Debug.LogWarning("⚠️ Hand-Cursor nicht verfügbar");
        }

        return null;
    }

    /// <summary>
    /// Rekursive Suche in Children
    /// </summary>
    Transform FindInChildren(Transform parent, string name)
    {
        foreach (Transform child in parent)
        {
            if (child.name == name)
                return child;

            Transform found = FindInChildren(child, name);
            if (found != null)
                return found;
        }
        return null;
    }

    /// <summary>
    /// Debug-Hilfe: Logge alle Child-Namen
    /// </summary>
    void LogAllChildren(Transform parent, string prefix = "")
    {
        foreach (Transform child in parent)
        {
            Debug.Log($"{prefix}- {child.name}");
            if (child.childCount > 0)
                LogAllChildren(child, prefix + "  ");
        }
    }

    /// <summary>
    /// 🎯 NEUE METHODE: Aktualisiert Positionen aller gehaltenen Kreaturen
    /// </summary>
    void UpdateHeldCreaturePositions()
    {
        UpdatePickupAnchorPosition();

        for (int i = 0; i < heldCreatures.Count; i++)
        {
            var creature = heldCreatures[i];
            if (creature == null) continue;

            if (i == 0)
            {
                // Neueste Kreatur: In der Hand (am CreatureAnchor)
                creature.transform.position = targetHoldPosition;

                // Parent-Update falls Cursor gewechselt hat
                if (creature.transform.parent != pickupAnchor)
                {
                    creature.transform.SetParent(pickupAnchor);
                    creature.transform.localPosition = Vector3.zero;
                    Debug.Log($"🎯 Hauptkreatur {creature.name} zu neuem CreatureAnchor bewegt");
                }
            }
            else
            {
                // Ältere Kreaturen: Als Icons neben der Hand
                Vector3 iconPosition = CalculateIconPosition(i);
                creature.transform.position = iconPosition;

                // Icons haben keinen Parent (schweben frei)
                if (creature.transform.parent != null)
                {
                    creature.transform.SetParent(null);
                }
            }
        }
    }

    /// <summary>
    /// 🎯 NEUE METHODE: Berechnet Icon-Position für Kreatur an Index (FOV-basierte Skalierung)
    /// </summary>
    Vector3 CalculateIconPosition(int index)
    {
        if (index == 0) return targetHoldPosition; // Hauptkreatur

        // 🎯 FOV-BASIERTE SCREEN-SPACE BERECHNUNG
        Vector3 cursorScreenPos = playerCamera.WorldToScreenPoint(targetHoldPosition);

        // 🎯 FOV-SKALIERUNG: Berechne Zoom-Faktor basierend auf Field of View
        float currentFOV = playerCamera.fieldOfView;

        // Je kleiner die FOV (mehr Zoom), desto größer der Zoom-Faktor
        float zoomFactor = baseFOV / currentFOV;

        // Skalierte Abstände basierend auf FOV-Zoom
        float scaledBaseOffset = iconBaseOffset * zoomFactor;
        float scaledSpacing = iconSpacing * zoomFactor;

        // Berechne Icon-Position im Screen-Space (horizontal rechts vom Cursor)
        float totalOffset = scaledBaseOffset + (scaledSpacing * (index - 1));
        Vector3 iconScreenPos = cursorScreenPos + Vector3.right * totalOffset;

        // Konvertiere zurück zu World-Space
        Ray iconRay = playerCamera.ScreenPointToRay(iconScreenPos);

        // Berechne World-Position an der gleichen Tiefe wie der Cursor
        float cursorDistanceFromCamera = Vector3.Distance(playerCamera.transform.position, targetHoldPosition);
        Vector3 iconWorldPos = iconRay.GetPoint(cursorDistanceFromCamera);

        // Höhenversatz hinzufügen
        iconWorldPos += Vector3.up * iconHeightOffset;

        return iconWorldPos;
    }

    /// <summary>
    /// 🎯 ÜBERARBEITETE METHODE: Anchor-Position updaten (aus UpdateHeldImpPosition)
    /// </summary>
    void UpdatePickupAnchorPosition()
    {
        // 🎯 NEUE LOGIK: Verwende CreatureAnchor Position direkt
        if (useAdaptiveCursor && adaptiveCursor != null && pickupAnchor != null)
        {
            // Prüfe ob wir noch den richtigen CreatureAnchor haben
            if (pickupAnchor.name.Contains("Fallback") || !pickupAnchor.gameObject.activeInHierarchy)
            {
                // Versuche CreatureAnchor erneut zu finden
                Transform newAnchor = FindCreatureAnchorInHandCursor();
                if (newAnchor != null)
                {
                    pickupAnchor = newAnchor;
                    Debug.Log($"🎯 CreatureAnchor aktualisiert: {pickupAnchor.name}");
                }
            }

            // Verwende direkt die CreatureAnchor Position
            targetHoldPosition = pickupAnchor.position;
            return;
        }

        // Fallback: Maus-Position berechnen
        if (playerCamera == null) return;

        Ray ray = playerCamera.ScreenPointToRay(Input.mousePosition);
        Plane groundPlane = new Plane(Vector3.up, Vector3.zero);

        if (groundPlane.Raycast(ray, out float distance))
        {
            Vector3 worldPosition = ray.GetPoint(distance);
            worldPosition.y = holdHeight;
            targetHoldPosition = worldPosition;
        }

        if (pickupAnchor != null)
        {
            pickupAnchor.position = targetHoldPosition;
        }
    }

    void TryPickupImp()
    {
        // 🔧 KORRIGIERTE PRIORITÄTS-LOGIK: Verwende AdaptiveCursorSystem als MASTER
        if (useAdaptiveCursor && adaptiveCursor != null)
        {
            var currentCursorType = adaptiveCursor.GetCurrentCursorType();

            // 🔧 VEREINFACHTER CHECK: Vertraue dem AdaptiveCursorSystem komplett
            if (currentCursorType != AdaptiveCursorSystem.CursorType.Hand)
            {
                if (showCurrentRangeInfo)
                    Debug.Log($"🎯 Pickup nur möglich bei Hand-Cursor, aktuell: {currentCursorType}");
                return; // FRÜHER EXIT: Kein Pickup wenn nicht Hand-Cursor
            }
        }

        if (playerCamera == null) return;

        Ray ray = playerCamera.ScreenPointToRay(Input.mousePosition);

        // 🎯 NUTZE DIREKT AdaptiveCursorSystem Range-Settings
        CreatureInteractable bestCreature = FindBestCreatureForPickup(ray);

        if (bestCreature != null)
        {
            var unitAI = bestCreature.GetComponent<UnitAI>();
            if (unitAI != null)
            {
                // 🎯 NEUE LOGIK: Füge zur Creature-Liste hinzu
                AddCreatureToStack(bestCreature.gameObject);
                return;
            }
        }

        if (showCurrentRangeInfo)
            Debug.Log("🎯 Keine gültige Kreatur zum Aufnehmen gefunden");
    }

    /// <summary>
    /// 🎯 NEUE METHODE: Fügt Kreatur zum Stack hinzu
    /// </summary>
    void AddCreatureToStack(GameObject creature)
    {
        // Speichere Original-Skalierung
        if (!originalScales.ContainsKey(creature))
        {
            originalScales[creature] = creature.transform.localScale;
        }

        // Füge an den Anfang der Liste hinzu (neueste = Index 0)
        heldCreatures.Insert(0, creature);

        var unitAI = creature.GetComponent<UnitAI>();
        if (unitAI != null)
        {
            // ROBUSTE DEAKTIVIERUNG
            DisableImpCompletely(unitAI);
        }

        // Positioniere Kreatur
        if (heldCreatures.Count == 1)
        {
            // Erste Kreatur: In der Hand (am CreatureAnchor)
            creature.transform.SetParent(pickupAnchor);
            creature.transform.localPosition = Vector3.zero;
            creature.transform.localScale = originalScales[creature]; // Normale Größe

            Debug.Log($"🎯 Erste Kreatur {creature.name} in Hand aufgenommen!");
        }
        else
        {
            // Weitere Kreaturen: Als Icons
            creature.transform.SetParent(null); // Kein Parent für Icons
            creature.transform.localScale = originalScales[creature] * iconScale; // Skaliert

            Debug.Log($"🎯 Kreatur {creature.name} als Icon hinzugefügt! (Stack: {heldCreatures.Count}/{maxHeldCreatures})");
        }

        // Alle älteren Kreaturen werden zu Icons
        UpdateCreatureStack();

        // 🎯 AdaptiveCursor über Pickup informieren + GRAB-ANIMATION
        if (adaptiveCursor != null)
        {
            Debug.Log($"🎯 AdaptiveCursor: Hand-Cursor sollte Grab-Animation zeigen (Stack: {heldCreatures.Count})");

            // 🎯 NEUE FUNKTION: Triggere Grab-Animation bei jeder neuen Kreatur
            TriggerGrabAnimation();
        }
    }

    /// <summary>
    /// 🔧 VEREINFACHTE Grab-Animation - Direkt und robust
    /// </summary>
    void TriggerGrabAnimation()
    {
        if (adaptiveCursor == null)
        {
            Debug.LogWarning("🚫 AdaptiveCursor nicht verfügbar für Grab-Animation");
            return;
        }

        GameObject handCursor = adaptiveCursor.GetHandCursor();
        if (handCursor == null)
        {
            Debug.LogWarning("🚫 Hand-Cursor nicht gefunden");
            return;
        }

        Debug.Log($"🎯 Hand-Cursor gefunden: {handCursor.name}");

        // Suche alle Animators (auch in Children)
        Animator[] animators = handCursor.GetComponentsInChildren<Animator>();

        if (animators.Length == 0)
        {
            Debug.LogWarning($"🚫 Kein Animator gefunden in {handCursor.name} oder Children");
            return;
        }

        // Versuche alle gefundenen Animators
        foreach (var animator in animators)
        {
            if (animator == null) continue;

            Debug.Log($"🔍 Versuche Animator: {animator.name}");

            // Liste alle verfügbaren Parameter
            Debug.Log($"📋 Verfügbare Parameter:");
            foreach (var param in animator.parameters)
            {
                Debug.Log($"   - {param.name} ({param.type})");
            }

            // Versuche verschiedene übliche Parameter-Namen
            string[] triggerNames = { "GrabTrigger", "Grab", "PickupTrigger", "Take" };
            string[] boolNames = { "IsGrab", "IsGrabbing", "IsHolding", "HasCreature" };

            bool animationTriggered = false;

            // Versuche Trigger
            foreach (string triggerName in triggerNames)
            {
                try
                {
                    if (HasParameter(animator, triggerName, AnimatorControllerParameterType.Trigger))
                    {
                        animator.SetTrigger(triggerName);
                        Debug.Log($"✅ Trigger gesetzt: {triggerName}");
                        animationTriggered = true;
                        break;
                    }
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning($"⚠️ Trigger {triggerName} fehlgeschlagen: {e.Message}");
                }
            }

            // Versuche Bool
            foreach (string boolName in boolNames)
            {
                try
                {
                    if (HasParameter(animator, boolName, AnimatorControllerParameterType.Bool))
                    {
                        animator.SetBool(boolName, true);
                        Debug.Log($"✅ Bool gesetzt: {boolName} = true");
                        animationTriggered = true;
                    }
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning($"⚠️ Bool {boolName} fehlgeschlagen: {e.Message}");
                }
            }

            if (animationTriggered)
            {
                Debug.Log($"🎯 Grab-Animation erfolgreich getriggert auf {animator.name}");
                return;
            }
        }

        Debug.LogWarning($"🚫 Keine passenden Animation-Parameter gefunden in {animators.Length} Animators");
    }

    /// <summary>
    /// Hilfsmethode: Prüft ob Animator einen Parameter hat
    /// </summary>
    bool HasParameter(Animator animator, string paramName, AnimatorControllerParameterType paramType)
    {
        foreach (var param in animator.parameters)
        {
            if (param.name == paramName && param.type == paramType)
                return true;
        }
        return false;
    }

    /// <summary>
    /// 🎯 NEUE METHODE: Aktualisiert den gesamten Kreatur-Stack
    /// </summary>
    void UpdateCreatureStack()
    {
        for (int i = 0; i < heldCreatures.Count; i++)
        {
            var creature = heldCreatures[i];
            if (creature == null) continue;

            if (i == 0)
            {
                // Hauptkreatur: Normale Größe, am Anchor
                creature.transform.localScale = originalScales[creature];
                if (creature.transform.parent != pickupAnchor)
                {
                    creature.transform.SetParent(pickupAnchor);
                    creature.transform.localPosition = Vector3.zero;
                }
            }
            else
            {
                // Icon-Kreaturen: Skaliert, kein Parent
                creature.transform.localScale = originalScales[creature] * iconScale;
                if (creature.transform.parent != null)
                {
                    creature.transform.SetParent(null);
                }
            }
        }
    }

    /// <summary>
    /// 🔧 KOMPLETT VEREINFACHTE TILE-DETECTION - Nutzt nur AdaptiveCursorSystem
    /// </summary>
    bool IsOverSelectableTile()
    {
        // 🔧 EINFACHSTER ANSATZ: Vertraue dem AdaptiveCursorSystem vollständig
        if (useAdaptiveCursor && adaptiveCursor != null)
        {
            var currentCursorType = adaptiveCursor.GetCurrentCursorType();
            bool isOverTile = (currentCursorType == AdaptiveCursorSystem.CursorType.Pickaxe);

            if (showCurrentRangeInfo && isOverTile)
                Debug.Log($"🚫 AdaptiveCursor zeigt Pickaxe-Cursor → über selektierbaren Tiles!");

            return isOverTile;
        }

        // Fallback ohne AdaptiveCursor
        return false;
    }

    /// <summary>
    /// 🎯 NEUE METHODE: Zeigt Drop-Circle an der exakten Fall-Position (nur wenn erlaubt)
    /// </summary>
    void ShowDropPreview()
    {
        // 🎯 NEUE PRÜFUNG: Verstecke Preview wenn über selektierbaren Tiles
        if (IsOverSelectableTile())
        {
            HideDropPreview(); // Verstecke Preview über Earth/Gold/Rock-Tiles
            return;
        }

        // Berechne exakte Drop-Position (Hand-Position + Kamera-Offset)
        Vector3 handPos = targetHoldPosition;
        Vector3 cameraDirection = (handPos - playerCamera.transform.position).normalized;
        Vector3 fallStartPosition = handPos + cameraDirection * fallStartOffset;

        // Drop-Position ist direkt unter der Fall-Start-Position
        Vector3 dropWorldPos = new Vector3(fallStartPosition.x, 0f, fallStartPosition.z);

        // Prüfe ob NavMesh an dieser Position verfügbar ist
        if (!UnityEngine.AI.NavMesh.SamplePosition(dropWorldPos, out UnityEngine.AI.NavMeshHit hit, navMeshSearchRadius, UnityEngine.AI.NavMesh.AllAreas))
        {
            // Kein NavMesh verfügbar - verstecke Preview
            HideDropPreview();
            return;
        }

        // Verwende NavMesh-Position für genauere Platzierung
        Vector3 finalDropPos = hit.position;

        // Prüfe ob Preview bereits für diese Position aktiv ist
        if (isShowingDropPreview && dropCircleInstance != null)
        {
            Vector3 currentCirclePos = dropCircleInstance.transform.position;

            // Nur updaten wenn Position sich signifikant geändert hat
            if (Vector3.Distance(currentCirclePos, finalDropPos) < 0.2f)
            {
                return; // Position praktisch unverändert
            }
            else
            {
                // Position hat sich geändert - update Circle-Position
                dropCircleInstance.transform.position = finalDropPos;
                return;
            }
        }

        // Erstelle neuen Drop-Circle
        CreateDropCircle(finalDropPos);
        isShowingDropPreview = true;
    }

    /// <summary>
    /// 🎯 NEUE METHODE: Versteckt Drop-Circle
    /// </summary>
    void HideDropPreview()
    {
        if (!isShowingDropPreview) return;

        if (dropCircleInstance != null)
        {
            Destroy(dropCircleInstance);
            dropCircleInstance = null;
        }

        isShowingDropPreview = false;
    }

    /// <summary>
    /// 🎯 NEUE METHODE: Erstellt Drop-Circle an exakter Position
    /// </summary>
    void CreateDropCircle(Vector3 worldPosition)
    {
        // Entferne vorherigen Circle
        if (dropCircleInstance != null)
        {
            Destroy(dropCircleInstance);
        }

        if (dropCirclePrefab != null)
        {
            // Verwende Prefab
            dropCircleInstance = Instantiate(dropCirclePrefab, worldPosition, Quaternion.identity);
            dropCircleInstance.transform.localScale = Vector3.one * dropCircleSize;

            // Setze Farbe falls Material vorhanden
            var renderer = dropCircleInstance.GetComponent<Renderer>();
            if (renderer != null && renderer.material != null)
            {
                renderer.material.color = dropCircleColor;
            }
        }
        else
        {
            // Fallback: Erzeuge einfachen Circle (Cylinder)
            dropCircleInstance = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            dropCircleInstance.name = "DropPreviewCircle";

            // Position direkt am Boden
            dropCircleInstance.transform.position = worldPosition;
            dropCircleInstance.transform.localScale = new Vector3(dropCircleSize, 0.05f, dropCircleSize); // Sehr flach

            // Material erstellen
            var renderer = dropCircleInstance.GetComponent<Renderer>();
            if (renderer != null)
            {
                Material circleMat = new Material(Shader.Find("Standard"));
                circleMat.color = dropCircleColor;
                circleMat.SetFloat("_Mode", 3); // Transparent mode
                circleMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                circleMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                circleMat.SetInt("_ZWrite", 0);
                circleMat.DisableKeyword("_ALPHATEST_ON");
                circleMat.EnableKeyword("_ALPHABLEND_ON");
                circleMat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                circleMat.renderQueue = 3000;

                renderer.material = circleMat;
            }

            // Entferne Collider
            var collider = dropCircleInstance.GetComponent<Collider>();
            if (collider != null)
            {
                Destroy(collider);
            }
        }

        if (showFallDebug)
            Debug.Log($"🎯 Drop-Circle erstellt an Position {worldPosition}");
    }

    CreatureInteractable FindBestCreatureForPickup(Ray ray)
    {
        // 🎯 NUTZE DIREKT AdaptiveCursorSystem Range-Settings
        float pickupRange = PickupRange;
        float pickupPriority = PickupPriorityRadius;

        // 🎯 FIX: Verwende Boden-Position für perspektive-korrekte Reichweite
        Vector3 mouseWorldPos = GetMouseWorldPosition();
        if (mouseWorldPos == Vector3.zero) return null;

        // 1. PRIORITÄTS-SUCHE ZUERST (nähester = wichtigster)
        var nearbyCreatures = Physics.OverlapSphere(mouseWorldPos, pickupPriority, impLayer);
        CreatureInteractable closestCreature = null;
        float closestDistance = float.MaxValue;

        foreach (var collider in nearbyCreatures)
        {
            var creature = collider.GetComponent<CreatureInteractable>();
            if (creature != null && creature.CanBePickedUp())
            {
                // 🎯 Verwende 2D-Distanz (nur X/Z) für perspektive-korrekte Messung
                Vector3 creaturePos = creature.transform.position;
                float distance2D = Vector2.Distance(
                    new Vector2(mouseWorldPos.x, mouseWorldPos.z),
                    new Vector2(creaturePos.x, creaturePos.z)
                );

                if (distance2D < closestDistance)
                {
                    closestDistance = distance2D;
                    closestCreature = creature;
                }
            }
        }

        if (closestCreature != null)
        {
            Debug.Log($"🎯 Priority-Treffer: {closestCreature.name} (2D-Distanz: {closestDistance:F1}m)");
            return closestCreature;
        }

        // 2. ERWEITERTE SUCHE (Vollbereich)
        var allNearbyCreatures = Physics.OverlapSphere(mouseWorldPos, pickupRange, impLayer);

        foreach (var collider in allNearbyCreatures)
        {
            var creature = collider.GetComponent<CreatureInteractable>();
            if (creature != null && creature.CanBePickedUp())
            {
                Debug.Log($"🎯 Erweiterte Suche-Treffer: {creature.name} (Cursor-Range: {pickupRange}m)");
                return creature;
            }
        }

        // 3. FALLBACK: Direkter Raycast (für Präzision)
        RaycastHit[] hits = Physics.RaycastAll(ray, pickupRange, impLayer);
        foreach (var hit in hits)
        {
            var creature = hit.collider.GetComponent<CreatureInteractable>();
            if (creature != null && creature.CanBePickedUp())
            {
                Debug.Log($"🎯 Direkter Raycast-Treffer: {creature.name}");
                return creature;
            }
        }

        return null;
    }

    void DisableImpCompletely(UnitAI unitAI)
    {
        // 1. SOFORT alle Tasks löschen BEVOR UnitAI deaktiviert wird
        bool tasksClearSuccessful = false;
        try
        {
            unitAI.ClearTasks();
            tasksClearSuccessful = true;
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"Task-Clearing fehlgeschlagen: {e.Message}");
        }

        // 2. NavMeshAgent SICHER deaktivieren
        bool navMeshAgentDisabled = false;
        var agent = unitAI.GetComponent<UnityEngine.AI.NavMeshAgent>();
        if (agent != null)
        {
            try
            {
                if (agent.enabled && agent.isOnNavMesh)
                {
                    agent.isStopped = true;
                    agent.velocity = Vector3.zero;
                }
                agent.enabled = false; // Komplett deaktivieren
                navMeshAgentDisabled = true;
                Debug.Log("NavMeshAgent komplett deaktiviert");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"NavMeshAgent Deaktivierung fehlgeschlagen: {e.Message}");
            }
        }

        // 3. UnitAI als LETZTES deaktivieren
        bool unitAIDisabled = false;
        try
        {
            unitAI.enabled = false;
            unitAIDisabled = true;
            Debug.Log("UnitAI deaktiviert");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"UnitAI Deaktivierung fehlgeschlagen: {e.Message}");
        }

        // 4. CreatureInteractable für saubere Integration
        var creature = unitAI.GetComponent<CreatureInteractable>();
        if (creature != null)
        {
            creature.OnPickedUp();
        }

        // Status-Logging
        Debug.Log($"🎯 Pickup Status - Tasks: {tasksClearSuccessful}, NavMesh: {navMeshAgentDisabled}, UnitAI: {unitAIDisabled}");
    }

    /// <summary>
    /// 🎯 NEUE METHODE: Droppt die neueste Kreatur (aus der Hand)
    /// </summary>
    void DropCreature()
    {
        if (heldCreatures.Count == 0) return;

        GameObject creatureToDrop = heldCreatures[0]; // Neueste Kreatur (in Hand)
        Debug.Log($"🎯 Dropping Creature {creatureToDrop.name}... (Stack: {heldCreatures.Count})");

        // Entferne von Stack
        heldCreatures.RemoveAt(0);

        // Entferne vom Anchor
        creatureToDrop.transform.SetParent(null);

        // Stelle Original-Skalierung wieder her
        if (originalScales.TryGetValue(creatureToDrop, out Vector3 originalScale))
        {
            creatureToDrop.transform.localScale = originalScale;
            originalScales.Remove(creatureToDrop);
        }

        // ROBUSTE REAKTIVIERUNG
        EnableCreatureSafely(creatureToDrop);

        // Stack aktualisieren - nächste Kreatur wird zur Hauptkreatur
        if (heldCreatures.Count > 0)
        {
            UpdateCreatureStack();
            Debug.Log($"🎯 Nächste Kreatur {heldCreatures[0].name} ist jetzt in der Hand (Stack: {heldCreatures.Count})");
        }

        Debug.Log($"🎯 Creature {creatureToDrop.name} dropped! (Verbleibend: {heldCreatures.Count})");

        // 🎯 AdaptiveCursor über Drop informieren
        if (adaptiveCursor != null)
        {
            if (heldCreatures.Count == 0)
            {
                Debug.Log($"🎯 AdaptiveCursor: Hand-Cursor sollte zu Idle wechseln (Stack leer)");
            }
            else
            {
                Debug.Log($"🎯 AdaptiveCursor: Hand-Cursor zeigt weiterhin Grab-Animation (Stack: {heldCreatures.Count})");
            }
        }
    }

    /// <summary>
    /// 🎯 NEUE METHODE: Reaktiviert Kreatur sicher nach Drop
    /// </summary>
    void EnableCreatureSafely(GameObject creature)
    {
        // 🎯 KORRIGIERT: Falle von aktueller Hand-Position, nicht zur Maus-Position
        Vector3 currentCreaturePos = creature.transform.position; // Position in der Hand

        // Fall-System starten - falle gerade nach unten von Hand-Position
        StartCoroutine(CreatureFallCoroutine(creature, currentCreaturePos));
    }

    /// <summary>
    /// 🎯 KORRIGIERTE METHODE: Smooth Fall-System - fällt gerade nach unten mit Kamera-Offset
    /// </summary>
    System.Collections.IEnumerator CreatureFallCoroutine(GameObject creature, Vector3 startHandPosition)
    {
        // 🎯 KORRIGIERT: Start-Position mit Kamera-Offset von Hand-Position aus
        Vector3 cameraDirection = (startHandPosition - playerCamera.transform.position).normalized;
        Vector3 fallStartPosition = startHandPosition + cameraDirection * fallStartOffset;

        creature.transform.position = fallStartPosition;

        // 🎯 KORRIGIERT: Ziel-Position ist direkt unter der Fall-Start-Position
        Vector3 groundTarget = new Vector3(fallStartPosition.x, 0f, fallStartPosition.z);

        // NavMesh-Position finden (nahe der Fall-Position, nicht Maus-Position)
        Vector3 finalPosition = groundTarget;
        if (UnityEngine.AI.NavMesh.SamplePosition(groundTarget, out UnityEngine.AI.NavMeshHit hit, navMeshSearchRadius, UnityEngine.AI.NavMesh.AllAreas))
        {
            finalPosition = hit.position;
        }

        // Fall-Simulation
        Vector3 currentPosition = fallStartPosition;
        float currentFallSpeed = fallSpeed;
        float fallTime = 0f;

        if (showFallDebug)
            Debug.Log($"🎯 Fall beginnt: {fallStartPosition} → {finalPosition} (direkt nach unten)");

        while (currentPosition.y > finalPosition.y + 0.1f && fallTime < maxFallTime)
        {
            fallTime += Time.deltaTime;

            // Gravitation hinzufügen
            currentFallSpeed += gravity * Time.deltaTime;

            // Position updaten - nur Y-Achse! (gerade nach unten)
            currentPosition.y -= currentFallSpeed * Time.deltaTime;

            // 🎯 KORRIGIERT: KEINE horizontale Bewegung - falle gerade nach unten
            // Horizontale Position bleibt konstant
            currentPosition.x = fallStartPosition.x;
            currentPosition.z = fallStartPosition.z;

            creature.transform.position = currentPosition;

            yield return null;
        }

        // Finale Position setzen
        creature.transform.position = finalPosition;

        if (showFallDebug)
            Debug.Log($"🎯 Fall beendet nach {fallTime:F1}s bei {finalPosition}");

        // Komponenten reaktivieren
        ReactivateCreatureComponents(creature);
    }

    /// <summary>
    /// 🎯 NEUE METHODE: Reaktiviert alle Kreatur-Komponenten
    /// </summary>
    void ReactivateCreatureComponents(GameObject creature)
    {
        var unitAI = creature.GetComponent<UnitAI>();
        var navAgent = creature.GetComponent<UnityEngine.AI.NavMeshAgent>();
        var creatureInteractable = creature.GetComponent<CreatureInteractable>();

        // 1. NavMeshAgent ZUERST reaktivieren
        if (navAgent != null)
        {
            try
            {
                navAgent.enabled = true;

                // Warte bis Agent auf NavMesh ist
                if (navAgent.isOnNavMesh)
                {
                    navAgent.isStopped = false;
                    Debug.Log("NavMeshAgent reaktiviert");
                }
                else
                {
                    Debug.LogWarning("NavMeshAgent nicht auf NavMesh nach Drop");
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"NavMeshAgent Reaktivierung fehlgeschlagen: {e.Message}");
            }
        }

        // 2. UnitAI reaktivieren
        if (unitAI != null)
        {
            try
            {
                unitAI.enabled = true;
                Debug.Log("UnitAI reaktiviert");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"UnitAI Reaktivierung fehlgeschlagen: {e.Message}");
            }
        }

        // 3. CreatureInteractable informieren
        if (creatureInteractable != null)
        {
            creatureInteractable.OnDropped(creature.transform.position);
        }

        Debug.Log($"🎯 Kreatur {creature.name} vollständig reaktiviert");
    }

    void OnDestroy()
    {
        // Cleanup beim Zerstören der Komponente
        HideDropPreview();
    }

    /// <summary>
    /// 🎯 DEBUG GIZMOS: Visualisierung des Multi-Pickup Systems
    /// </summary>
#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        if (playerCamera == null) return;

        Vector3 mouseWorldPos = GetMouseWorldPosition();
        if (mouseWorldPos == Vector3.zero) return;

        // 1. CURSOR-STATUS VISUALISIERUNG
        if (useAdaptiveCursor && adaptiveCursor != null)
        {
            var currentCursorType = adaptiveCursor.GetCurrentCursorType();

            // Pickup-Berechtigung anzeigen
            if (IsOverSelectableTile())
            {
                // 🚫 PICKUP BLOCKIERT (Tile-Modus) - Earth/Gold/Juwelen
                Gizmos.color = new Color(1, 0, 0, 0.3f); // Rot
                Gizmos.DrawCube(mouseWorldPos + Vector3.up * 0.5f, Vector3.one);
                UnityEditor.Handles.Label(mouseWorldPos + Vector3.up * 1.5f, "🚫 PICKUP BLOCKIERT\n(Über Earth/Gold/Juwelen-Tiles)");
            }
            else if (currentCursorType == AdaptiveCursorSystem.CursorType.Hand)
            {
                // ✅ PICKUP MÖGLICH (Hand-Cursor)
                Gizmos.color = new Color(0, 1, 0, 0.3f); // Grün
                Gizmos.DrawCube(mouseWorldPos + Vector3.up * 0.5f, Vector3.one);
                UnityEditor.Handles.Label(mouseWorldPos + Vector3.up * 1.5f, "✅ PICKUP MÖGLICH\n(Hand-Cursor aktiv)");
            }
            else
            {
                // ⚪ KEIN PICKUP (Anderer Cursor)
                Gizmos.color = new Color(1, 1, 0, 0.3f); // Gelb
                Gizmos.DrawCube(mouseWorldPos + Vector3.up * 0.5f, Vector3.one);
                UnityEditor.Handles.Label(mouseWorldPos + Vector3.up * 1.5f, "⚪ KEIN PICKUP\n(Arrow-Cursor aktiv)");
            }
        }

        // 2. RANGE-VISUALISIERUNG (vom AdaptiveCursorSystem übernommen)
        Gizmos.color = new Color(0, 1, 0, 0.2f); // Grün für Priority
        Gizmos.DrawSphere(mouseWorldPos, PickupPriorityRadius);

        Gizmos.color = new Color(1, 1, 0, 0.1f); // Gelb für Extended Range
        Gizmos.DrawSphere(mouseWorldPos, PickupRange);

        // 3. MULTI-PICKUP STACK VISUALISIERUNG
        if (heldCreatures.Count > 0)
        {
            // Hauptkreatur (in Hand)
            var mainCreature = heldCreatures[0];
            if (mainCreature != null)
            {
                Gizmos.color = Color.green;
                Gizmos.DrawWireSphere(mainCreature.transform.position, 0.5f);
                UnityEditor.Handles.Label(mainCreature.transform.position + Vector3.up * 1f, $"🎯 MAIN: {mainCreature.name}");
            }

            // Icon-Kreaturen (FOV-skaliert)
            for (int i = 1; i < heldCreatures.Count; i++)
            {
                var creature = heldCreatures[i];
                if (creature == null) continue;

                Vector3 iconPos = CalculateIconPosition(i);

                // Icon-Position anzeigen
                Gizmos.color = Color.cyan;
                Gizmos.DrawWireCube(iconPos, Vector3.one * 0.3f);

                // Verbindungslinie zur Hauptkreatur
                if (mainCreature != null)
                {
                    Gizmos.color = Color.yellow;
                    Gizmos.DrawLine(mainCreature.transform.position, iconPos);
                }

                UnityEditor.Handles.Label(iconPos + Vector3.up * 0.5f, $"📋 ICON {i}: {creature.name}");

                // FOV-Debug Info
                Vector3 screenPos = playerCamera.WorldToScreenPoint(iconPos);
                Vector3 cursorScreenPos = playerCamera.WorldToScreenPoint(targetHoldPosition);
                float screenDistance = Vector2.Distance(
                    new Vector2(screenPos.x, screenPos.y),
                    new Vector2(cursorScreenPos.x, cursorScreenPos.y)
                );

                float currentFOV = playerCamera.fieldOfView;
                float zoomFactor = baseFOV / currentFOV;
                float scaledOffset = iconBaseOffset * zoomFactor;

                UnityEditor.Handles.Label(iconPos + Vector3.down * 0.5f,
                    $"Screen: {screenDistance:F0}px\nScaled: {scaledOffset:F0}px\nFOV: {currentFOV:F1}°");
            }

            // Stack-Info mit FOV-Skalierung
            float stackInfoFOV = playerCamera.fieldOfView;
            float currentZoom = baseFOV / stackInfoFOV;
            float currentScaledOffset = iconBaseOffset * currentZoom;
            float currentScaledSpacing = iconSpacing * currentZoom;

            UnityEditor.Handles.Label(mouseWorldPos + Vector3.up * 3f,
                $"🎯 MULTI-PICKUP STACK: {heldCreatures.Count}/{maxHeldCreatures}\n" +
                $"📊 Range: {PickupRange:F1}m, Priority: {PickupPriorityRadius:F1}m\n" +
                $"🖥️ Base Offset: {iconBaseOffset}px → {currentScaledOffset:F0}px\n" +
                $"🔍 FOV: {stackInfoFOV:F1}° (Base: {baseFOV}°, Zoom: {currentZoom:F2}x)");
        }

        // 4. DROP-CIRCLE VISUALISIERUNG (wenn gerade gefallen wird)
        if (showFallDebug && isShowingDropPreview)
        {
            // Start-Position für Fall berechnen
            Vector3 handPos = targetHoldPosition;
            Vector3 cameraDirection = (handPos - playerCamera.transform.position).normalized;
            Vector3 fallStartPos = handPos + cameraDirection * fallStartOffset;
            Vector3 dropPos = new Vector3(fallStartPos.x, 0f, fallStartPos.z);

            // Fall-Trajektorie
            Gizmos.color = Color.red;
            Gizmos.DrawLine(fallStartPos, dropPos);
            Gizmos.DrawWireSphere(fallStartPos, 0.2f);

            // NavMesh-Suchbereich
            Gizmos.color = new Color(0, 0, 1, 0.2f);
            Gizmos.DrawSphere(dropPos, navMeshSearchRadius);

            // Drop-Circle Position
            if (dropCircleInstance != null)
            {
                Gizmos.color = Color.green;
                Gizmos.DrawWireSphere(dropCircleInstance.transform.position, dropCircleSize * 0.5f);
            }

            UnityEditor.Handles.Label(fallStartPos + Vector3.up * 0.5f, "🎯 FALL START");
            if (dropCircleInstance != null)
                UnityEditor.Handles.Label(dropCircleInstance.transform.position + Vector3.up * 0.2f, "🎯 DROP CIRCLE");
        }
    }
#endif
}
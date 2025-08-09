using UnityEngine;
using DK;

/// <summary>
/// Adaptives 3D Cursor-System das basierend auf dem Inhalt unter der Maus wechselt
/// MASTER für alle Range-Settings - andere Scripts leiten davon ab
/// KORRIGIERT: Units haben höhere Priorität als Tiles!
/// </summary>
public class AdaptiveCursorSystem : MonoBehaviour
{
    [Header("=== CURSOR PREFABS ===")]
    [Tooltip("Standard Pfeil-Cursor für Böden/Räume")]
    public GameObject arrowCursorPrefab;

    [Tooltip("Spitzhacke-Cursor für Earth/Gold/Juwelen-Tiles")]
    public GameObject pickaxeCursorPrefab;

    [Tooltip("Hand-Cursor für Einheiten/Kreaturen")]
    public GameObject handCursorPrefab;

    [Header("=== DETECTION SETTINGS ===")]
    [Tooltip("Kamera für Raycast")]
    public Camera playerCamera;

    [Tooltip("Layer für Tilemap-Detection")]
    public LayerMask tilemapLayerMask = -1;

    [Tooltip("Layer für Einheiten-Detection")]
    public LayerMask unitLayerMask = -1;

    [Tooltip("DigManager für Tile-Info")]
    public DigManager digManager;

    [Header("=== 🎯 MASTER RANGE SETTINGS ===")]
    [Tooltip("🎯 MASTER: Maximale Entfernung für Hand-Cursor Aktivierung")]
    [Range(1f, 20f)]
    public float masterHandCursorRange = 5f;

    [Tooltip("🎯 MASTER: Priorität-Radius für nahegelegene Einheiten")]
    [Range(0.5f, 5f)]
    public float masterPriorityRadius = 2f;

    [Tooltip("Debug-Anzeige für Hand-Cursor Reichweite")]
    public bool showHandCursorRange = false;

    [Header("=== CURSOR MOVEMENT ===")]
    [Tooltip("Feste Höhe des Cursors")]
    public float cursorHeight = 2f;

    [Tooltip("Bewegungsgeschwindigkeit")]
    [Range(1f, 50f)]
    public float followSpeed = 25f;

    [Tooltip("Cursor-Skalierung")]
    public float cursorScale = 1f;

    [Header("=== ANIMATIONS ===")]
    [Tooltip("Rotation aktivieren")]
    public bool enableRotation = false;

    [Range(10f, 360f)]
    public float rotationSpeed = 90f;

    [Header("=== DEBUG ===")]
    public bool enableDebugLogs = false;
    public bool hideSystemCursor = true;

    // 🎯 PUBLIC PROPERTIES für direkte Ableitung durch andere Scripts
    /// <summary>
    /// Hand-Cursor Range - direkt für Pickup-Systeme verwendbar
    /// </summary>
    public float HandCursorRange => masterHandCursorRange;

    /// <summary>
    /// Priority Radius - direkt für Pickup-Systeme verwendbar  
    /// </summary>
    public float PriorityRadius => masterPriorityRadius;

    /// <summary>
    /// STATIC Instance für globalen Zugriff
    /// </summary>
    public static AdaptiveCursorSystem Instance { get; private set; }

    // Cursor Types
    public enum CursorType
    {
        Arrow,    // Böden, Räume, leere Bereiche
        Pickaxe,  // Earth, Gold, Juwelen-Tiles
        Hand      // Einheiten, Kreaturen
    }

    // Private Variables
    private GameObject currentCursorObject;
    private CursorType currentCursorType = CursorType.Arrow;
    private Vector3 targetPosition;
    private Vector3 currentVelocity;

    // Cursor Object Cache
    private GameObject arrowCursor;
    private GameObject pickaxeCursor;
    private GameObject handCursor;

    void Awake()
    {
        // Singleton Pattern für globalen Zugriff
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    void Start()
    {
        if (playerCamera == null)
            playerCamera = Camera.main;

        if (digManager == null)
            digManager = FindObjectOfType<DigManager>();

        if (hideSystemCursor)
            Cursor.visible = false;

        CreateCursorObjects();
        SetCursor(CursorType.Arrow); // Start mit Arrow-Cursor
    }

    void Update()
    {
        DetectCursorContext();
        UpdateCursorPosition();
        UpdateCursorAnimations();

        // 🎯 NEUE ZEILE: Kontinuierlich Hand-Cursor Animation updaten
        if (currentCursorType == CursorType.Hand)
        {
            UpdateHandCursorAnimation();
        }
    }

    void CreateCursorObjects()
    {
        // Arrow Cursor erstellen
        if (arrowCursorPrefab != null)
        {
            arrowCursor = Instantiate(arrowCursorPrefab);
            arrowCursor.name = "ArrowCursor";
            SetupCursorObject(arrowCursor);
        }
        else
        {
            arrowCursor = CreateDefaultCursor("Arrow", Color.blue);
        }

        // Pickaxe Cursor erstellen
        if (pickaxeCursorPrefab != null)
        {
            pickaxeCursor = Instantiate(pickaxeCursorPrefab);
            pickaxeCursor.name = "PickaxeCursor";
            SetupCursorObject(pickaxeCursor);
        }
        else
        {
            pickaxeCursor = CreateDefaultCursor("Pickaxe", Color.yellow);
        }

        // Hand Cursor erstellen
        if (handCursorPrefab != null)
        {
            handCursor = Instantiate(handCursorPrefab);
            handCursor.name = "HandCursor";
            SetupCursorObject(handCursor);
        }
        else
        {
            handCursor = CreateDefaultCursor("Hand", Color.green);
        }

        // Alle verstecken außer Arrow
        pickaxeCursor.SetActive(false);
        handCursor.SetActive(false);

        currentCursorObject = arrowCursor;
    }

    GameObject CreateDefaultCursor(string name, Color color)
    {
        GameObject cursor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cursor.name = $"Default{name}Cursor";
        cursor.transform.localScale = Vector3.one * 0.3f;

        Material mat = new Material(Shader.Find("Standard"));
        mat.color = color;
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", color * 0.3f);

        cursor.GetComponent<Renderer>().material = mat;
        DestroyImmediate(cursor.GetComponent<Collider>());

        SetupCursorObject(cursor);
        return cursor;
    }

    void SetupCursorObject(GameObject cursor)
    {
        if (cursor == null) return;

        cursor.transform.localScale = Vector3.one * cursorScale;

        // Collider deaktivieren
        Collider[] colliders = cursor.GetComponentsInChildren<Collider>();
        foreach (var col in colliders)
        {
            col.enabled = false;
        }
    }

    void DetectCursorContext()
    {
        if (playerCamera == null) return;

        CursorType newCursorType = CursorType.Arrow; // Default

        Ray ray = playerCamera.ScreenPointToRay(Input.mousePosition);

        // 🔧 KORRIGIERTE PRIORITÄTEN: TILES haben IMMER höchste Priorität!
        // 1. HÖCHSTE PRIORITÄT: Prüfe auf grabbare Tiles ZUERST (egal ob Kreatur gehalten wird)
        if (CheckForDiggableTiles(ray))
        {
            newCursorType = CursorType.Pickaxe;
            if (enableDebugLogs)
                Debug.Log("[AdaptiveCursor] 🔨 Grabbares Tile gefunden → Pickaxe-Cursor (höchste Priorität)");
        }
        // 2. MITTLERE PRIORITÄT: Prüfe auf gehaltene Kreaturen
        else if (IsCreatureBeingHeld())
        {
            newCursorType = CursorType.Hand; // Hand-Cursor für gehaltene Kreaturen
            if (enableDebugLogs)
                Debug.Log("[AdaptiveCursor] 🎯 Kreatur gehalten → Hand-Cursor");
        }
        // 3. NIEDRIGERE PRIORITÄT: Prüfe auf Einheiten/Kreaturen nur wenn KEINE Tiles und KEINE gehaltenen Kreaturen
        else if (CheckForUnits(ray))
        {
            newCursorType = CursorType.Hand;
            if (enableDebugLogs)
                Debug.Log("[AdaptiveCursor] ✅ Unit gefunden → Hand-Cursor");
        }
        // 4. DEFAULT: Arrow für alles andere (Böden, Räume, etc.)
        else
        {
            if (enableDebugLogs)
                Debug.Log("[AdaptiveCursor] ➡️ Nichts besonderes → Arrow-Cursor");
        }

        // Cursor wechseln wenn nötig
        if (newCursorType != currentCursorType)
        {
            SetCursor(newCursorType);
        }
    }

    /// <summary>
    /// 🎯 NEUE METHODE: Prüft ob gerade eine Kreatur gehalten wird
    /// </summary>
    bool IsCreatureBeingHeld()
    {
        // Suche nach aktiven SimpleImpPickup-Komponenten
        var pickupSystems = FindObjectsOfType<SimpleImpPickup>();

        foreach (var pickup in pickupSystems)
        {
            if (pickup.IsHoldingCreature)
            {
                if (enableDebugLogs)
                    Debug.Log($"[AdaptiveCursor] Kreatur wird gehalten - behalte Hand-Cursor");
                return true;
            }
        }

        return false;
    }

    bool CheckForUnits(Ray ray)
    {
        // Verwende MASTER Range-Settings
        float handRange = masterHandCursorRange;
        float priorityRange = masterPriorityRadius;

        // 1. DIREKTER RAYCAST (höchste Priorität) - NUR kurze Distanz für Präzision
        RaycastHit[] hits = Physics.RaycastAll(ray, priorityRange, unitLayerMask);

        foreach (var hit in hits)
        {
            if (IsValidUnit(hit.collider))
            {
                if (enableDebugLogs)
                    Debug.Log($"[MASTER] ✅ Direkte Unit gefunden: {hit.collider.name} (Distanz: {hit.distance:F1}m)");
                return true;
            }
        }

        // 2. RADIUS-SUCHE an Maus-Position
        Vector3 mouseWorldPos = GetMouseWorldPosition();
        if (mouseWorldPos == Vector3.zero) return false;

        // Prioritäts-Radius (nähere Einheiten) - KLEINERE Reichweite für bessere Präzision
        Collider[] nearbyUnits = Physics.OverlapSphere(mouseWorldPos, priorityRange, unitLayerMask);
        foreach (var collider in nearbyUnits)
        {
            if (IsValidUnit(collider))
            {
                if (enableDebugLogs)
                    Debug.Log($"[MASTER] ✅ Nahbereich-Unit gefunden: {collider.name}");
                return true;
            }
        }

        // 3. Erweiterte Reichweite - nur wenn wirklich keine nahegelegenen Units
        Collider[] extendedUnits = Physics.OverlapSphere(mouseWorldPos, handRange, unitLayerMask);
        foreach (var collider in extendedUnits)
        {
            if (IsValidUnit(collider))
            {
                // 🔧 ZUSÄTZLICHE DISTANZ-PRÜFUNG: Nur wenn wirklich nahe
                float distance = Vector3.Distance(mouseWorldPos, collider.transform.position);
                if (distance < handRange * 0.7f) // Nur 70% der maximalen Reichweite
                {
                    if (enableDebugLogs)
                        Debug.Log($"[MASTER] ✅ Erweiterte Unit gefunden: {collider.name} (Distanz: {distance:F1}m)");
                    return true;
                }
            }
        }

        return false;
    }

    bool IsValidUnit(Collider collider)
    {
        // Prüfe auf UnitAI oder CreatureInteractable
        var unitAI = collider.GetComponent<UnitAI>();
        var creature = collider.GetComponent<CreatureInteractable>();

        if (unitAI != null || creature != null)
        {
            // Zusätzliche Prüfung: Kann die Einheit aufgenommen werden?
            if (creature != null && !creature.CanBePickedUp())
                return false;

            return true;
        }
        return false;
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

    bool CheckForDiggableTiles(Ray ray)
    {
        if (digManager == null) return false;

        RaycastHit[] hits = Physics.RaycastAll(ray, Mathf.Infinity, tilemapLayerMask);

        if (hits.Length == 0) return false;

        // Nähesten Hit nehmen
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        RaycastHit hit = hits[0];

        // Zu Tile-Position konvertieren
        Vector3 insidePoint = hit.point + hit.normal * 0.01f;
        Vector3Int tilePos = digManager.tileController.tilemap.WorldToCell(insidePoint);

        // Prüfe Tile-Typ
        if (digManager.tileMap.TryGetValue(tilePos, out var tileData))
        {
            bool isDiggable = (tileData.State == TileState.Wall_Intact ||
                              tileData.State == TileState.Wall_Gold ||
                              tileData.State == TileState.Wall_JewelVein ||
                              tileData.State == TileState.Wall_Marked ||
                              tileData.State == TileState.Wall_BeingDug);

            if (enableDebugLogs && isDiggable)
                Debug.Log($"🔨 Grabbare Tile gefunden: {tilePos} ({tileData.State})");

            return isDiggable;
        }

        return false;
    }

    void SetCursor(CursorType newType)
    {
        if (currentCursorType == newType) return;

        if (enableDebugLogs)
            Debug.Log($"🔄 Cursor wechselt: {currentCursorType} → {newType}");

        // Aktuellen Cursor verstecken
        if (currentCursorObject != null)
            currentCursorObject.SetActive(false);

        // Neuen Cursor aktivieren
        currentCursorType = newType;

        switch (newType)
        {
            case CursorType.Arrow:
                currentCursorObject = arrowCursor;
                break;
            case CursorType.Pickaxe:
                currentCursorObject = pickaxeCursor;
                break;
            case CursorType.Hand:
                currentCursorObject = handCursor;
                break;
        }

        if (currentCursorObject != null)
        {
            currentCursorObject.SetActive(true);
            // Position übertragen
            if (targetPosition != Vector3.zero)
                currentCursorObject.transform.position = targetPosition;

            // 🎯 NEUE LOGIK: Animator-State für Hand-Cursor setzen
            UpdateHandCursorAnimation();
        }
    }

    /// <summary>
    /// 🎯 NEUE METHODE: Aktualisiert Hand-Cursor Animation basierend auf Hold-Status
    /// </summary>
    void UpdateHandCursorAnimation()
    {
        if (currentCursorType != CursorType.Hand || currentCursorObject == null)
            return;

        var animator = currentCursorObject.GetComponent<Animator>();
        if (animator == null)
            animator = currentCursorObject.GetComponentInChildren<Animator>();

        if (animator != null)
        {
            bool isHolding = IsCreatureBeingHeld();

            // Setze Grab-Animation
            animator.SetBool("IsGrab", isHolding);
            animator.SetBool("IsIdle", !isHolding);
            animator.SetBool("IsHover", false);

            if (enableDebugLogs)
                Debug.Log($"[AdaptiveCursor] Hand-Cursor Animation: IsGrab = {isHolding}");
        }
    }

    void UpdateCursorPosition()
    {
        if (currentCursorObject == null || playerCamera == null) return;

        // 🎯 PRÄZISE METHODE: Cursor direkt auf Kamera-Ray platzieren
        Ray cameraRay = playerCamera.ScreenPointToRay(Input.mousePosition);

        // Finde Punkt auf dem Ray der cursorHeight über dem Boden ist
        Vector3 mouseWorldPos = GetMouseWorldPosition(); // Boden-Position
        if (mouseWorldPos != Vector3.zero)
        {
            // Berechne den Punkt auf dem Ray der die gewünschte Höhe über dem Boden hat
            float rayDistance = Vector3.Distance(playerCamera.transform.position, mouseWorldPos) - cursorHeight;
            Vector3 newTarget = cameraRay.GetPoint(rayDistance);

            if (Vector3.Distance(targetPosition, newTarget) > 0.05f)
            {
                targetPosition = newTarget;
            }
        }

        // Smooth Movement
        currentCursorObject.transform.position = Vector3.SmoothDamp(
            currentCursorObject.transform.position, targetPosition,
            ref currentVelocity, 1f / followSpeed);
    }

    void UpdateCursorAnimations()
    {
        if (currentCursorObject == null) return;

        // Rotation
        if (enableRotation)
        {
            Vector3 rotation = currentCursorObject.transform.rotation.eulerAngles;
            rotation.y += rotationSpeed * Time.deltaTime;
            currentCursorObject.transform.rotation = Quaternion.Euler(rotation);
        }
    }

    // 🎯 PUBLIC API für andere Scripts die Range-Settings benötigen
    /// <summary>
    /// Statischer Zugriff auf Hand-Cursor Range für alle Scripts
    /// </summary>
    public static float GetHandCursorRange()
    {
        return Instance != null ? Instance.masterHandCursorRange : 5f;
    }

    /// <summary>
    /// Statischer Zugriff auf Priority Radius für alle Scripts
    /// </summary>
    public static float GetPriorityRadius()
    {
        return Instance != null ? Instance.masterPriorityRadius : 2f;
    }

    // Standard Public API
    public CursorType GetCurrentCursorType() => currentCursorType;
    public GameObject GetCurrentCursorObject() => currentCursorObject;
    public bool IsOverDiggableTile() => currentCursorType == CursorType.Pickaxe;
    public bool IsOverUnit() => currentCursorType == CursorType.Hand;

    /// <summary>
    /// 🎯 NEUE METHODE: Direkter Zugriff auf Hand-Cursor für CreatureAnchor
    /// </summary>
    public GameObject GetHandCursor() => handCursor;

    void OnDestroy()
    {
        if (hideSystemCursor)
            Cursor.visible = true;

        // Singleton cleanup
        if (Instance == this)
            Instance = null;
    }

    void OnDrawGizmosSelected()
    {
        if (playerCamera == null) return;

        // 🎯 Zeichne Kamera-Ray für besseres Verständnis
        Ray cameraRay = playerCamera.ScreenPointToRay(Input.mousePosition);
        Vector3 mouseWorldPos = GetMouseWorldPosition();

        if (mouseWorldPos != Vector3.zero)
        {
            // Zeichne Kamera-Ray
            Gizmos.color = Color.white;
            Gizmos.DrawLine(playerCamera.transform.position, mouseWorldPos);

            // Zeichne Cursor-Position auf Ray
            if (currentCursorObject != null)
            {
                Gizmos.color = Color.cyan;
                Gizmos.DrawWireSphere(currentCursorObject.transform.position, 0.3f);

                // Verbindung zu Boden-Position
                Gizmos.color = Color.yellow;
                Gizmos.DrawLine(currentCursorObject.transform.position, mouseWorldPos);
            }
        }

        // Zeichne Hand-Cursor Reichweite (MASTER Settings)
        if (showHandCursorRange && mouseWorldPos != Vector3.zero)
        {
            // Prioritäts-Radius (grün)
            Gizmos.color = new Color(0, 1, 0, 0.3f);
            Gizmos.DrawSphere(mouseWorldPos, masterPriorityRadius);

            // Erweiterte Reichweite (gelb)
            Gizmos.color = new Color(1, 1, 0, 0.2f);
            Gizmos.DrawSphere(mouseWorldPos, masterHandCursorRange);

            // Zentrum markieren
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(mouseWorldPos, 0.1f);

            // Range-Info als Text
#if UNITY_EDITOR
            UnityEditor.Handles.Label(mouseWorldPos + Vector3.up * 0.5f,
                $"Master Range: {masterHandCursorRange:F1}m\nPriority: {masterPriorityRadius:F1}m\nCursor Height: {cursorHeight:F1}m");
#endif
        }

        // Zeichne aktuellen Cursor-Typ
        if (currentCursorObject != null)
        {
            Gizmos.color = currentCursorType switch
            {
                CursorType.Arrow => Color.blue,
                CursorType.Pickaxe => Color.yellow,
                CursorType.Hand => Color.green,
                _ => Color.white
            };
            Gizmos.DrawWireSphere(currentCursorObject.transform.position, 0.5f);
        }
    }
}
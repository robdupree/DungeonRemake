using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Hauptklasse für das Kreatur-Interaktionssystem
/// Koordiniert alle Subsysteme und verwaltet globale Einstellungen
/// </summary>
public class CreatureInteractionSystem : MonoBehaviour
{
    [Header("=== MAIN SETTINGS ===")]
    [Header("References")]
    [Tooltip("Kamera (automatisch gefunden wenn leer)")]
    public Camera playerCamera;
    [Tooltip("Layer für Raycast")]
    public LayerMask tilemapLayerMask = -1;
    [Tooltip("Layer auf dem Kreaturen sind")]
    public LayerMask creatureLayer = -1;
    [Tooltip("DigManager für Earth Tile Detection")]
    public DigManager digManager;

    [Header("UI")]
    [Tooltip("UI Text für gehaltene Kreaturen-Anzahl")]
    public Text heldCreaturesText;

    [Header("Debug")]
    [Tooltip("Debug-Ausgaben für alle Subsysteme")]
    public bool enableDebug = false;

    [Header("Performance")]
    [Range(0.05f, 0.3f)]
    public float updateInterval = 0.1f;

    // Subsystem-Komponenten
    [HideInInspector] public CursorController cursorController;
    [HideInInspector] public CreaturePickupHandler pickupHandler;
    [HideInInspector] public CreatureSlapHandler slapHandler;
    [HideInInspector] public KnockbackValidator knockbackValidator;

    // Globale Properties für alle Subsysteme
    public static CreatureInteractionSystem Instance { get; private set; }
    public Camera PlayerCamera => playerCamera;
    public LayerMask TilemapLayerMask => tilemapLayerMask;
    public LayerMask CreatureLayer => creatureLayer;
    public DigManager DigManager => digManager;
    public bool DebugEnabled => enableDebug;

    // Events für Subsystem-Kommunikation
    public static event System.Action<CreatureInteractable> OnCreatureHovered;
    public static event System.Action OnCreatureUnhovered;
    public static event System.Action<CreatureInteractable> OnCreaturePickedUp;
    public static event System.Action<CreatureInteractable, Vector3> OnCreatureDropped;
    public static event System.Action<CreatureInteractable, Vector3> OnCreatureSlapped;
    public static event System.Action<CursorController.CursorMode> OnCursorModeChanged;

    private float lastUpdateTime;

    void Awake()
    {
        // Singleton Pattern
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        InitializeSubsystems();
    }

    void Start()
    {
        InitializeReferences();
        StartSubsystems();
    }

    // ERSETZE die Update() Methode in CreatureInteractionSystem.cs mit dieser Version:

    void Update()
    {
        // DEBUG: Prüfe ob Update läuft
        if (Time.frameCount % 60 == 0 && enableDebug) // Alle 60 Frames
        {
            Debug.Log($"[CreatureInteractionSystem] Update läuft - Frame {Time.frameCount}");
            Debug.Log($"[CreatureInteractionSystem] pickupHandler: {(pickupHandler != null ? "OK" : "NULL")}");
            Debug.Log($"[CreatureInteractionSystem] cursorController: {(cursorController != null ? "OK" : "NULL")}");
            Debug.Log($"[CreatureInteractionSystem] slapHandler: {(slapHandler != null ? "OK" : "NULL")}");
        }

        // Performance-optimierte Updates
        if (cursorController != null)
        {
            cursorController.UpdateSystem();
        }
        else if (enableDebug)
        {
            Debug.LogError("[CreatureInteractionSystem] cursorController ist NULL!");
        }

        if (Time.time - lastUpdateTime < updateInterval)
            return;
        lastUpdateTime = Time.time;

        // DEBUG: Prüfe Input direkt hier
        if (Input.GetMouseButtonDown(0) && enableDebug)
        {
            Debug.Log($"[CreatureInteractionSystem] LINKSKLICK in Update erkannt!");
        }

        if (pickupHandler != null)
        {
            pickupHandler.UpdateSystem();

            // DEBUG: Bestätige dass UpdateSystem aufgerufen wurde
            if (Input.GetMouseButtonDown(0) && enableDebug)
            {
                Debug.Log($"[CreatureInteractionSystem] pickupHandler.UpdateSystem() aufgerufen");
            }
        }
        else if (enableDebug)
        {
            Debug.LogError("[CreatureInteractionSystem] pickupHandler ist NULL!");
        }

        if (slapHandler != null)
        {
            slapHandler.UpdateSystem();
        }
        else if (enableDebug)
        {
            Debug.LogError("[CreatureInteractionSystem] slapHandler ist NULL!");
        }

        UpdateUI();
    }
    void InitializeReferences()
    {
        if (playerCamera == null)
            playerCamera = Camera.main ?? FindObjectOfType<Camera>();

        if (playerCamera == null)
            Debug.LogError("[CreatureInteractionSystem] Keine Kamera gefunden!");

        if (digManager == null)
            digManager = FindObjectOfType<DigManager>();

        if (digManager == null)
            Debug.LogWarning("[CreatureInteractionSystem] Kein DigManager gefunden!");
    }

    // NEUE VERSION:
    void InitializeSubsystems()
    {
        // Subsysteme MANUELL zuweisen (nicht automatisch erstellen)
        cursorController = GetComponent<CursorController>();
        pickupHandler = GetComponent<CreaturePickupHandler>();
        slapHandler = GetComponent<CreatureSlapHandler>();
        knockbackValidator = GetComponent<KnockbackValidator>();

        // Validierung
        if (cursorController == null)
            Debug.LogError("[CreatureInteractionSystem] CursorController-Komponente fehlt! Bitte manuell hinzufügen.");
        if (pickupHandler == null)
            Debug.LogError("[CreatureInteractionSystem] CreaturePickupHandler-Komponente fehlt! Bitte manuell hinzufügen.");
        if (slapHandler == null)
            Debug.LogError("[CreatureInteractionSystem] CreatureSlapHandler-Komponente fehlt! Bitte manuell hinzufügen.");
        if (knockbackValidator == null)
            Debug.LogError("[CreatureInteractionSystem] KnockbackValidator-Komponente fehlt! Bitte manuell hinzufügen.");

        if (enableDebug)
            Debug.Log("[CreatureInteractionSystem] Alle Subsysteme validiert");
    }

    void StartSubsystems()
    {
        // Subsysteme starten
        cursorController?.Initialize();
        pickupHandler?.Initialize();
        slapHandler?.Initialize();
        knockbackValidator?.Initialize();
    }

    void UpdateSubsystems()
    {
        // Subsysteme updaten
        cursorController?.UpdateSystem();
        pickupHandler?.UpdateSystem();
        slapHandler?.UpdateSystem();
    }

    void UpdateUI()
    {
        if (heldCreaturesText != null && pickupHandler != null)
        {
            heldCreaturesText.text = $"Gehaltene Kreaturen: {pickupHandler.HeldCreatureCount}/{pickupHandler.MaxCreaturesHeld}";
        }
    }

    #region PUBLIC API

    /// <summary>
    /// Öffentliche API für externe Scripts
    /// </summary>
    public bool IsHoldingCreatures => pickupHandler?.IsHoldingCreatures ?? false;
    public int HeldCreatureCount => pickupHandler?.HeldCreatureCount ?? 0;
    public CursorController.CursorState CurrentCursorState => cursorController?.CurrentState ?? CursorController.CursorState.Idle;
    public CursorController.CursorMode CurrentCursorMode => cursorController?.CurrentMode ?? CursorController.CursorMode.Standard;
    public CreatureInteractable HoveredCreature => pickupHandler?.HoveredCreature;
    public bool IsOverEarthTile => cursorController?.IsOverEarthTile ?? false;

    public void ForceDropAllCreatures()
    {
        pickupHandler?.DropAllCreaturesImmediately();
    }

    public void ForceCursorMode(CursorController.CursorMode mode)
    {
        cursorController?.SwitchCursorMode(mode);
    }

    public void AddCreature(CreatureInteractable creature)
    {
        pickupHandler?.AddCreature(creature);
    }

    public void RemoveCreature(CreatureInteractable creature)
    {
        pickupHandler?.RemoveCreature(creature);
    }

    #endregion

    #region EVENT TRIGGERS

    /// <summary>
    /// Event-Trigger für Subsystem-Kommunikation
    /// </summary>
    public static void TriggerCreatureHovered(CreatureInteractable creature)
    {
        OnCreatureHovered?.Invoke(creature);
    }

    public static void TriggerCreatureUnhovered()
    {
        OnCreatureUnhovered?.Invoke();
    }

    public static void TriggerCreaturePickedUp(CreatureInteractable creature)
    {
        OnCreaturePickedUp?.Invoke(creature);
    }

    public static void TriggerCreatureDropped(CreatureInteractable creature, Vector3 position)
    {
        OnCreatureDropped?.Invoke(creature, position);
    }

    public static void TriggerCreatureSlapped(CreatureInteractable creature, Vector3 direction)
    {
        OnCreatureSlapped?.Invoke(creature, direction);
    }

    public static void TriggerCursorModeChanged(CursorController.CursorMode mode)
    {
        OnCursorModeChanged?.Invoke(mode);
    }

    #endregion

    #region GIZMOS

    void OnDrawGizmosSelected()
    {
        // Delegiere Gizmo-Zeichnung an Subsysteme
        cursorController?.DrawGizmos();
        pickupHandler?.DrawGizmos();
        slapHandler?.DrawGizmos();
    }

    #endregion

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
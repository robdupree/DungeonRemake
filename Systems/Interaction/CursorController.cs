using UnityEngine;
using System.Collections;

/// <summary>
/// Verwaltet den 3D Cursor: Bewegung, Animationen, Modus-Wechsel (Standard/Dig)
/// </summary>
public class CursorController : MonoBehaviour
{
    [Header("=== CURSOR PREFABS ===")]
    public GameObject cursorPrefab;
    public GameObject digCursorPrefab;
    public bool enableDigCursorSwapping = true;

    [Header("=== POSITION & MOVEMENT ===")]
    [Range(-5f, 5f)]
    public float cameraDirectionOffset = 0f;
    public float fixedWorldHeight = 2f;
    [Range(1f, 50f)]
    public float followSpeed = 25f;
    public float cursorScale = 1f;
    public bool hideSystemCursor = true;

    [Header("=== ANIMATIONS ===")]
    public bool enableHoverAnimation = false;
    [Range(0.1f, 3f)]
    public float hoverSpeed = 1.5f;
    [Range(0.01f, 0.5f)]
    public float hoverAmplitude = 0.1f;
    public bool enableRotationAnimation = false;
    [Range(10f, 360f)]
    public float rotationSpeed = 90f;

    [Header("=== CURSOR STATES ===")]
    public float hoverScale = 1.2f;
    public float grabScale = 0.8f;
    public float slapScale = 1.5f;
    public string handSlapTriggerName = "SlapTrigger";

    [Header("=== PERFORMANCE ===")]
    [Range(0.01f, 1f)]
    public float stateChangeDebounceTime = 0.2f;

    // Enums
    public enum CursorState { Idle = 0, Hover = 1, Grab = 2, Slap = 3 }
    public enum CursorMode { Standard = 0, Dig = 1 }

    // Public Properties
    public CursorState CurrentState => currentCursorState;
    public CursorMode CurrentMode => currentCursorMode;
    public bool IsOverEarthTile => isOverEarthTile;
    public GameObject CursorObject => cursorObject;
    public Animator CursorAnimator => cursorAnimator;

    // Private Variables
    private GameObject cursorObject;
    private GameObject standardCursorObject;
    private GameObject digCursorObject;
    private CursorMode currentCursorMode = CursorMode.Standard;
    private Vector3 targetPosition;
    private Vector3 currentVelocity;
    private float hoverOffset = 0f;
    private bool isOverValidArea = false;
    private bool isOverEarthTile = false;
    private Animator cursorAnimator;
    private Animation cursorAnimation;
    private CursorState currentCursorState = CursorState.Idle;
    private float lastStateChangeTime = 0f;

    // References
    private CreatureInteractionSystem mainSystem;
    private Camera playerCamera;
    private DigManager digManager;
    private LayerMask tilemapLayerMask;

    public void Initialize()
    {
        mainSystem = CreatureInteractionSystem.Instance;
        if (mainSystem == null)
        {
            Debug.LogError("[CursorController] CreatureInteractionSystem Instance nicht gefunden!");
            return;
        }

        playerCamera = mainSystem.PlayerCamera;
        digManager = mainSystem.DigManager;
        tilemapLayerMask = mainSystem.TilemapLayerMask;

        CreateCursor();

        if (hideSystemCursor)
        {
            Cursor.visible = false;
        }

        UpdateTargetPosition();
        if (cursorObject != null)
        {
            cursorObject.transform.position = targetPosition;
        }

        if (mainSystem.DebugEnabled)
            Debug.Log("[CursorController] Initialisiert");
    }

    public void UpdateSystem()
    {
        if (cursorObject == null) return;

        UpdateTargetPosition();
        CheckForEarthTiles();
        MoveCursorToTarget();
        UpdateCursorAnimations();
    }

    void CreateCursor()
    {
        Debug.Log($"[CursorController] cursorPrefab: {(cursorPrefab != null ? cursorPrefab.name : "NULL")}");

        // Erstelle Standard-Cursor
        if (cursorPrefab != null)
        {
            standardCursorObject = Instantiate(cursorPrefab);
            standardCursorObject.name = "3D Cursor (Standard)";
        }
        else
        {
            standardCursorObject = CreateDefaultCursor();
        }

        // Erstelle Dig-Cursor (falls Prefab vorhanden)
        if (digCursorPrefab != null && enableDigCursorSwapping)
        {
            digCursorObject = Instantiate(digCursorPrefab);
            digCursorObject.name = "3D Cursor (Dig)";
            digCursorObject.SetActive(false);
        }

        // Setze aktiven Cursor
        cursorObject = standardCursorObject;
        currentCursorMode = CursorMode.Standard;

        if (cursorObject != null)
        {
            SetupCurrentCursor();
        }

        targetPosition = Vector3.zero;

        if (mainSystem.DebugEnabled)
            Debug.Log("[CursorController] Cursor erstellt");
    }

    GameObject CreateDefaultCursor()
    {
        GameObject defaultCursor = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        defaultCursor.name = "Default 3D Cursor";

        Material cursorMat = new Material(Shader.Find("Standard"));
        cursorMat.color = Color.cyan;
        cursorMat.EnableKeyword("_EMISSION");
        cursorMat.SetColor("_EmissionColor", Color.cyan * 0.3f);

        defaultCursor.GetComponent<Renderer>().material = cursorMat;
        DestroyImmediate(defaultCursor.GetComponent<Collider>());

        return defaultCursor;
    }

    void SetupCurrentCursor()
    {
        if (cursorObject == null) return;

        cursorObject.transform.localScale = Vector3.one * cursorScale;
        SetupCursorAnimation();

        // Collider deaktivieren
        Collider[] colliders = cursorObject.GetComponentsInChildren<Collider>();
        foreach (var col in colliders)
        {
            col.enabled = false;
        }
    }

    void SetupCursorAnimation()
    {
        if (cursorObject == null) return;

        cursorAnimator = cursorObject.GetComponent<Animator>();
        if (cursorAnimator == null)
            cursorAnimator = cursorObject.GetComponentInChildren<Animator>();

        cursorAnimation = cursorObject.GetComponent<Animation>();
        if (cursorAnimation == null)
            cursorAnimation = cursorObject.GetComponentInChildren<Animation>();
    }

    void UpdateTargetPosition()
    {
        if (playerCamera == null) return;

        Vector3? planePosition = GetMousePositionOnFixedPlane();
        isOverValidArea = planePosition.HasValue;

        if (isOverValidArea)
        {
            Vector3 newTarget = planePosition.Value;

            if (cameraDirectionOffset != 0f)
            {
                Vector3 planeToCamera = (playerCamera.transform.position - newTarget).normalized;
                newTarget += planeToCamera * cameraDirectionOffset;
            }

            if (Vector3.Distance(targetPosition, newTarget) > 0.05f)
            {
                targetPosition = newTarget;
            }
        }
    }

    void MoveCursorToTarget()
    {
        Vector3 currentPos = cursorObject.transform.position;
        Vector3 finalTarget = targetPosition;

        if (enableHoverAnimation)
        {
            finalTarget.y += hoverOffset;
        }

        cursorObject.transform.position = Vector3.SmoothDamp(
            currentPos, finalTarget, ref currentVelocity, 1f / followSpeed);
    }

    void UpdateCursorAnimations()
    {
        if (enableHoverAnimation)
        {
            hoverOffset = Mathf.Sin(Time.time * hoverSpeed * 5f) * hoverAmplitude;
        }

        if (enableRotationAnimation && cursorObject != null)
        {
            Vector3 currentRotation = cursorObject.transform.rotation.eulerAngles;
            Vector3 rotationDelta = Vector3.up * rotationSpeed * Time.deltaTime;
            cursorObject.transform.rotation = Quaternion.Euler(currentRotation + rotationDelta);
        }
    }

    Vector3? GetMousePositionOnFixedPlane()
    {
        if (playerCamera == null) return null;

        Ray ray = playerCamera.ScreenPointToRay(Input.mousePosition);
        Plane fixedPlane = new Plane(Vector3.up, new Vector3(0, fixedWorldHeight, 0));

        if (fixedPlane.Raycast(ray, out float distance))
        {
            return ray.GetPoint(distance);
        }

        return null;
    }

    void CheckForEarthTiles()
    {
        if (!enableDigCursorSwapping || digManager == null || playerCamera == null)
        {
            isOverEarthTile = false;
            return;
        }

        // Raycast von Maus zu Tilemap
        Ray ray = playerCamera.ScreenPointToRay(Input.mousePosition);
        RaycastHit[] hits = Physics.RaycastAll(ray, Mathf.Infinity, tilemapLayerMask);

        bool foundEarthTile = false;

        if (hits.Length > 0)
        {
            // Nimm den nähesten Hit
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            RaycastHit hit = hits[0];

            // Konvertiere zu Tile-Position
            Vector3 hitPoint = hit.point + hit.normal * 0.01f; // Leicht inside
            Vector3Int tilePos = digManager.tileController.tilemap.WorldToCell(hitPoint);

            // Prüfe ob es ein grabbare Earth Tile ist
            if (digManager.tileMap.TryGetValue(tilePos, out var tileData))
            {
                foundEarthTile = (tileData.State == TileState.Wall_Intact ||
                                 tileData.State == TileState.Wall_Gold ||
                                 tileData.State == TileState.Wall_JewelVein ||
                                 tileData.State == TileState.Wall_Marked ||
                                 tileData.State == TileState.Wall_BeingDug);
            }
        }

        // State geändert?
        if (foundEarthTile != isOverEarthTile)
        {
            isOverEarthTile = foundEarthTile;

            CursorMode desiredMode = isOverEarthTile ? CursorMode.Dig : CursorMode.Standard;
            if (desiredMode != currentCursorMode)
            {
                SwitchCursorMode(desiredMode);
            }
        }
    }

    public void SwitchCursorMode(CursorMode newMode)
    {
        if (currentCursorMode == newMode) return;

        if (mainSystem.DebugEnabled)
            Debug.Log($"[CursorController] Mode Switch: {currentCursorMode} → {newMode}");

        // Verstecke aktuellen Cursor
        if (cursorObject != null)
        {
            cursorObject.SetActive(false);
        }

        // Wechsle zum neuen Cursor
        currentCursorMode = newMode;

        switch (newMode)
        {
            case CursorMode.Standard:
                if (standardCursorObject != null)
                {
                    cursorObject = standardCursorObject;
                    cursorObject.SetActive(true);
                    SetupCurrentCursor();
                }
                break;

            case CursorMode.Dig:
                if (digCursorObject != null)
                {
                    cursorObject = digCursorObject;
                    cursorObject.SetActive(true);
                    SetupCurrentCursor();
                }
                else
                {
                    // Fallback auf Standard Cursor
                    cursorObject = standardCursorObject;
                    if (cursorObject != null) cursorObject.SetActive(true);
                }
                break;
        }

        // Position übertragen
        if (cursorObject != null && targetPosition != Vector3.zero)
        {
            cursorObject.transform.position = targetPosition;
        }

        // Event triggern
        CreatureInteractionSystem.TriggerCursorModeChanged(newMode);
    }

    public void SetCursorState(CursorState newState)
    {
        // Slap ist immer erlaubt (wiederholbar)
        if (currentCursorState == newState && newState != CursorState.Slap)
        {
            if (mainSystem.DebugEnabled)
                Debug.Log($"[CursorController] State {newState} bereits aktiv - ignoriere");
            return;
        }

        // Debouncing für alle States außer Slap
        if (newState != CursorState.Slap && Time.time - lastStateChangeTime < stateChangeDebounceTime)
        {
            if (mainSystem.DebugEnabled)
                Debug.Log($"[CursorController] State-Change zu {newState} zu früh - warte noch {stateChangeDebounceTime - (Time.time - lastStateChangeTime):F2}s");
            return;
        }

        if (mainSystem.DebugEnabled)
            Debug.Log($"[CursorController] State Change: {currentCursorState} → {newState}");

        CursorState previousState = currentCursorState;

        // Nur echte State-Changes für Debouncing zählen (Slap nicht)
        if (newState != CursorState.Slap)
        {
            currentCursorState = newState;
            lastStateChangeTime = Time.time;
        }

        // Animator Updates
        if (cursorAnimator != null)
        {
            if (newState != CursorState.Slap)
            {
                switch (newState)
                {
                    case CursorState.Idle:
                        cursorAnimator.SetBool("IsIdle", true);
                        cursorAnimator.SetBool("IsHover", false);
                        cursorAnimator.SetBool("IsGrab", false);
                        break;

                    case CursorState.Hover:
                        cursorAnimator.SetBool("IsIdle", false);
                        cursorAnimator.SetBool("IsHover", true);
                        cursorAnimator.SetBool("IsGrab", false);
                        break;

                    case CursorState.Grab:
                        cursorAnimator.SetBool("IsIdle", false);
                        cursorAnimator.SetBool("IsHover", false);
                        cursorAnimator.SetBool("IsGrab", true);
                        break;
                }
            }
            else
            {
                // Slap Animation
                if (!string.IsNullOrEmpty(handSlapTriggerName))
                {
                    StopAllCoroutines();
                    cursorAnimator.SetTrigger(handSlapTriggerName);
                    StartCoroutine(ResetFromSlapState(previousState));
                }
            }
        }

        // Cursor Scale Updates
        switch (newState)
        {
            case CursorState.Idle:
                SetCursorScale(1f);
                break;
            case CursorState.Hover:
                SetCursorScale(hoverScale);
                break;
            case CursorState.Grab:
                SetCursorScale(grabScale);
                break;
            case CursorState.Slap:
                SetCursorScale(slapScale);
                break;
        }
    }

    void SetCursorScale(float scale)
    {
        cursorScale = scale;
        if (cursorObject != null)
        {
            cursorObject.transform.localScale = Vector3.one * scale;
        }
    }

    IEnumerator ResetFromSlapState(CursorState returnState)
    {
        yield return new WaitForSeconds(1f);
        SetCursorState(returnState);
    }

    public void DrawGizmos()
    {
        if (playerCamera == null) return;

        // Zeichne die feste Höhen-Ebene
        Gizmos.color = new Color(0, 1, 0, 0.1f);
        Vector3 planeCenter = playerCamera.transform.position;
        planeCenter.y = fixedWorldHeight;
        Gizmos.DrawCube(planeCenter, new Vector3(20f, 0.02f, 20f));

        // Zeichne Maus-Position auf der Ebene
        Vector3? mouseOnPlane = GetMousePositionOnFixedPlane();
        if (mouseOnPlane.HasValue)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(mouseOnPlane.Value, 0.2f);

            // Zeichne Kamera-Offset
            if (cameraDirectionOffset != 0f)
            {
                Vector3 planeToCamera = (playerCamera.transform.position - mouseOnPlane.Value).normalized;
                Vector3 offsetPos = mouseOnPlane.Value + planeToCamera * cameraDirectionOffset;

                Gizmos.color = Color.cyan;
                Gizmos.DrawWireSphere(offsetPos, 0.15f);
                Gizmos.DrawLine(mouseOnPlane.Value, offsetPos);

                Gizmos.color = Color.yellow;
                Gizmos.DrawRay(mouseOnPlane.Value, planeToCamera * cameraDirectionOffset);
            }
        }
    }
}
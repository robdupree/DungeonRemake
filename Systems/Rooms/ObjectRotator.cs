using UnityEngine;

/// <summary>
/// Dreht ein GameObject kontinuierlich um seine eigene Achse
/// Unterstützt verschiedene Rotationsachsen und Geschwindigkeiten
/// </summary>
public class ObjectRotator : MonoBehaviour
{
    [Header("Rotation Settings")]
    [Tooltip("Rotationsgeschwindigkeit in Grad pro Sekunde")]
    public float rotationSpeed = 90f;

    [Header("Rotation Axes")]
    [Tooltip("Rotation um die X-Achse")]
    public bool rotateX = false;

    [Tooltip("Rotation um die Y-Achse")]
    public bool rotateY = true;

    [Tooltip("Rotation um die Z-Achse")]
    public bool rotateZ = false;

    [Header("Advanced Settings")]
    [Tooltip("Verwende lokale statt globale Koordinaten")]
    public bool useLocalSpace = true;

    [Tooltip("Verschiedene Geschwindigkeiten für jede Achse")]
    public bool useIndividualSpeeds = false;

    [Space]
    [Tooltip("Individuelle Geschwindigkeiten (nur wenn useIndividualSpeeds = true)")]
    public Vector3 individualSpeeds = new Vector3(0f, 90f, 0f);

    [Header("Control")]
    [Tooltip("Rotation pausieren")]
    public bool isPaused = false;

    [Tooltip("Umgekehrte Rotation")]
    public bool reverseDirection = false;

    [Header("Smooth Rotation")]
    [Tooltip("Weiche Beschleunigung/Verlangsamung")]
    public bool useSmoothRotation = false;

    [Tooltip("Zeit zum Erreichen der vollen Geschwindigkeit")]
    [Range(0.1f, 5f)]
    public float accelerationTime = 1f;

    // Private Variables
    private Vector3 currentRotationSpeed;
    private Vector3 targetRotationSpeed;
    private float currentSpeedMultiplier = 1f;

    void Start()
    {
        // Initialisiere Rotation
        UpdateTargetSpeed();

        if (!useSmoothRotation)
        {
            currentRotationSpeed = targetRotationSpeed;
        }
    }

    void Update()
    {
        if (isPaused) return;

        // Update target speed falls sich Settings geändert haben
        UpdateTargetSpeed();

        // Smooth rotation handling
        if (useSmoothRotation)
        {
            float speedChange = (1f / accelerationTime) * Time.deltaTime;
            currentSpeedMultiplier = Mathf.MoveTowards(currentSpeedMultiplier, 1f, speedChange);
            currentRotationSpeed = Vector3.Lerp(Vector3.zero, targetRotationSpeed, currentSpeedMultiplier);
        }
        else
        {
            currentRotationSpeed = targetRotationSpeed;
        }

        // Führe Rotation aus
        PerformRotation();
    }

    /// <summary>
    /// Aktualisiert die Ziel-Rotationsgeschwindigkeit basierend auf den Settings
    /// </summary>
    void UpdateTargetSpeed()
    {
        Vector3 speed = Vector3.zero;
        float direction = reverseDirection ? -1f : 1f;

        if (useIndividualSpeeds)
        {
            // Verwende individuelle Geschwindigkeiten
            speed = new Vector3(
                rotateX ? individualSpeeds.x * direction : 0f,
                rotateY ? individualSpeeds.y * direction : 0f,
                rotateZ ? individualSpeeds.z * direction : 0f
            );
        }
        else
        {
            // Verwende einheitliche Geschwindigkeit
            speed = new Vector3(
                rotateX ? rotationSpeed * direction : 0f,
                rotateY ? rotationSpeed * direction : 0f,
                rotateZ ? rotationSpeed * direction : 0f
            );
        }

        targetRotationSpeed = speed;
    }

    /// <summary>
    /// Führt die tatsächliche Rotation aus
    /// </summary>
    void PerformRotation()
    {
        Vector3 rotationThisFrame = currentRotationSpeed * Time.deltaTime;

        if (useLocalSpace)
        {
            // Lokale Rotation (um die eigene Achse des Objekts)
            transform.Rotate(rotationThisFrame, Space.Self);
        }
        else
        {
            // Globale Rotation (um die Weltachsen)
            transform.Rotate(rotationThisFrame, Space.World);
        }
    }

    #region Public Control Methods

    /// <summary>
    /// Pausiert oder setzt die Rotation fort
    /// </summary>
    public void SetPaused(bool paused)
    {
        isPaused = paused;

        if (useSmoothRotation && paused)
        {
            currentSpeedMultiplier = 0f;
        }
    }

    /// <summary>
    /// Ändert die Rotationsgeschwindigkeit zur Laufzeit
    /// </summary>
    public void SetRotationSpeed(float newSpeed)
    {
        rotationSpeed = newSpeed;
        UpdateTargetSpeed();
    }

    /// <summary>
    /// Ändert die Rotationsrichtung
    /// </summary>
    public void SetReverseDirection(bool reverse)
    {
        reverseDirection = reverse;
        UpdateTargetSpeed();
    }

    /// <summary>
    /// Aktiviert/deaktiviert Rotation um bestimmte Achse
    /// </summary>
    public void SetRotationAxis(bool x, bool y, bool z)
    {
        rotateX = x;
        rotateY = y;
        rotateZ = z;
        UpdateTargetSpeed();
    }

    /// <summary>
    /// Setzt individuelle Geschwindigkeiten für jede Achse
    /// </summary>
    public void SetIndividualSpeeds(Vector3 speeds)
    {
        individualSpeeds = speeds;
        useIndividualSpeeds = true;
        UpdateTargetSpeed();
    }

    /// <summary>
    /// Stoppt die Rotation sofort
    /// </summary>
    public void StopRotation()
    {
        isPaused = true;
        currentRotationSpeed = Vector3.zero;
        currentSpeedMultiplier = 0f;
    }

    /// <summary>
    /// Startet die Rotation neu
    /// </summary>
    public void StartRotation()
    {
        isPaused = false;

        if (useSmoothRotation)
        {
            currentSpeedMultiplier = 0f;
        }
    }

    #endregion

    #region Utility Methods

    /// <summary>
    /// Gibt die aktuelle Rotationsgeschwindigkeit zurück
    /// </summary>
    public Vector3 GetCurrentRotationSpeed()
    {
        return currentRotationSpeed;
    }

    /// <summary>
    /// Prüft ob das Objekt gerade rotiert
    /// </summary>
    public bool IsRotating()
    {
        return !isPaused && currentRotationSpeed.magnitude > 0.01f;
    }

    #endregion
}
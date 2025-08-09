using UnityEngine;

public class DimmableLightController : MonoBehaviour
{
    [Header("Light Settings")]
    public Light pointLight;

    [Header("Intensity Control")]
    [Range(0f, 5f)]
    public float minIntensity = 0.1f;
    [Range(0f, 5f)]
    public float maxIntensity = 2f;
    [Range(0.1f, 5f)]
    public float fadeSpeed = 1f;

    [Header("Automatic Dimming")]
    public bool enableAutomaticDimming = true;
    public float dimmingInterval = 2f;

    [Header("Manual Control")]
    [Range(0f, 1f)]
    public float manualDimLevel = 1f;

    private float targetIntensity;
    private float currentIntensity;
    private bool isDimming = false;

    void Start()
    {
        // Falls kein Light zugewiesen ist, versuche es automatisch zu finden
        if (pointLight == null)
        {
            pointLight = GetComponent<Light>();
        }

        // Überprüfung, ob ein Point Light vorhanden ist
        if (pointLight == null || pointLight.type != LightType.Point)
        {
            Debug.LogError("Kein Point Light gefunden! Bitte ein Point Light zuweisen.");
            enabled = false;
            return;
        }

        // Startwerte setzen
        currentIntensity = pointLight.intensity;
        targetIntensity = currentIntensity;

        // Automatisches Dimmen starten
        if (enableAutomaticDimming)
        {
            InvokeRepeating(nameof(ToggleDimming), dimmingInterval, dimmingInterval);
        }
    }

    void Update()
    {
        // Manuelle Steuerung über Inspector
        if (!enableAutomaticDimming)
        {
            targetIntensity = Mathf.Lerp(minIntensity, maxIntensity, manualDimLevel);
        }

        // Sanfte Interpolation zur Zielintensität
        currentIntensity = Mathf.Lerp(currentIntensity, targetIntensity, fadeSpeed * Time.deltaTime);
        pointLight.intensity = currentIntensity;

        // Tastatursteuerung (optional)
        HandleKeyboardInput();
    }

    void ToggleDimming()
    {
        isDimming = !isDimming;
        targetIntensity = isDimming ? minIntensity : maxIntensity;
    }

    void HandleKeyboardInput()
    {
        // D-Taste zum Dimmen
        if (Input.GetKeyDown(KeyCode.D))
        {
            DimLight();
        }

        // B-Taste zum Aufhellen
        if (Input.GetKeyDown(KeyCode.B))
        {
            BrightenLight();
        }

        // T-Taste zum Umschalten des automatischen Dimmens
        if (Input.GetKeyDown(KeyCode.T))
        {
            ToggleAutomaticDimming();
        }
    }

    [ContextMenu("Dim Light")]
    public void DimLight()
    {
        targetIntensity = minIntensity;
        isDimming = true;
    }

    [ContextMenu("Brighten Light")]
    public void BrightenLight()
    {
        targetIntensity = maxIntensity;
        isDimming = false;
    }

    [ContextMenu("Toggle Automatic Dimming")]
    public void ToggleAutomaticDimming()
    {
        enableAutomaticDimming = !enableAutomaticDimming;

        if (enableAutomaticDimming)
        {
            InvokeRepeating(nameof(ToggleDimming), dimmingInterval, dimmingInterval);
        }
        else
        {
            CancelInvoke(nameof(ToggleDimming));
        }
    }

    // Öffentliche Methoden für externe Steuerung
    public void SetDimLevel(float level)
    {
        level = Mathf.Clamp01(level);
        targetIntensity = Mathf.Lerp(minIntensity, maxIntensity, level);
    }

    public void SetIntensity(float intensity)
    {
        targetIntensity = Mathf.Clamp(intensity, 0f, 10f);
    }
}
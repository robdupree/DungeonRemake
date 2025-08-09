// ==========================================
// ERWEITERTE ROOM PILLAR KLASSE
// ==========================================

using UnityEngine;

/// <summary>
/// Erweiterte Lichtsäule für Assets und Tile-Räume
/// Unterstützt Fraktions-Farben und Eroberungs-Animationen
/// </summary>
[RequireComponent(typeof(Light))]
public class RoomPillar : MonoBehaviour
{
    [Header("Components")]
    public Light pillarLight;
    public ParticleSystem particles;
    public Renderer pillarRenderer;

    [Header("Settings")]
    public float baseIntensity = 2f;
    public float pulseSpeed = 2f;
    public float pulseAmplitude = 0.3f;
    public float conquestAnimationSpeed = 4f;

    // Asset-basierte Variablen
    private ConquerableAsset parentAsset;

    // Allgemeine Variablen
    private Color currentColor = Color.white;
    private Material pillarMaterial;
    private bool isConquering = false;
    private float conquestProgress = 0f;

    void Awake()
    {
        if (pillarLight == null) pillarLight = GetComponent<Light>();
        if (particles == null) particles = GetComponentInChildren<ParticleSystem>();
        if (pillarRenderer == null) pillarRenderer = GetComponentInChildren<Renderer>();

        if (pillarRenderer != null)
        {
            pillarMaterial = pillarRenderer.material;
        }

        SetupLight();
    }

    /// <summary>
    /// Initialisiert die Lichtsäule für ein ConquerableAsset
    /// </summary>
    public void Initialize(ConquerableAsset asset)
    {
        parentAsset = asset;
        SetFaction(asset.currentFaction);
    }

    /// <summary>
    /// Legacy-Methode für Kompatibilität mit altem System
    /// </summary>
    public void Initialize(Color color)
    {
        SetColor(color);
    }

    private void SetupLight()
    {
        if (pillarLight != null)
        {
            pillarLight.intensity = baseIntensity;
            pillarLight.range = 8f;
            pillarLight.shadows = LightShadows.Soft;
        }

        if (particles != null)
        {
            var main = particles.main;
            main.maxParticles = 15;

            var emission = particles.emission;
            emission.rateOverTime = 3f;
        }
    }

    void Update()
    {
        if (isConquering)
        {
            HandleConquestAnimation();
        }
        else
        {
            HandleNormalPulsation();
        }
    }

    /// <summary>
    /// Normale Pulsation
    /// </summary>
    private void HandleNormalPulsation()
    {
        if (pillarLight == null) return;

        float pulse = Mathf.Sin(Time.time * pulseSpeed) * pulseAmplitude;
        pillarLight.intensity = baseIntensity + pulse;
    }

    /// <summary>
    /// Eroberungs-Animation (schnellere Pulsation)
    /// </summary>
    private void HandleConquestAnimation()
    {
        if (pillarLight == null) return;

        // Intensivere Animation während Eroberung
        float conquestPulse = Mathf.Sin(Time.time * conquestAnimationSpeed) * (pulseAmplitude * 2f);
        pillarLight.intensity = baseIntensity + conquestPulse;

        // Partikel-Intensität erhöhen
        if (particles != null)
        {
            var emission = particles.emission;
            emission.rateOverTime = 8f + conquestProgress * 15f;
        }
    }

    /// <summary>
    /// Setzt die Fraktion und aktualisiert Farbe (für Assets)
    /// </summary>
    public void SetFaction(Faction faction)
    {
        if (parentAsset == null)
        {
            // Fallback für Legacy-Nutzung
            Color fallbackColor = faction switch
            {
                Faction.Player => Color.red,
                Faction.Enemy => Color.yellow,
                Faction.Neutral => Color.cyan,
                _ => Color.white
            };
            SetColor(fallbackColor);
            return;
        }

        Color targetColor = faction switch
        {
            Faction.Player => parentAsset.playerColor,
            Faction.Enemy => parentAsset.enemyColor,
            Faction.Neutral => parentAsset.neutralColor,
            _ => parentAsset.neutralColor
        };

        SetColor(targetColor);
    }

    /// <summary>
    /// Setzt die Farbe der Lichtsäule
    /// </summary>
    public void SetColor(Color color)
    {
        currentColor = color;

        if (pillarLight != null)
        {
            pillarLight.color = color;
        }

        if (pillarMaterial != null)
        {
            pillarMaterial.color = color;

            if (pillarMaterial.HasProperty("_EmissionColor"))
            {
                pillarMaterial.SetColor("_EmissionColor", color * 0.5f);
            }
        }

        if (particles != null)
        {
            var main = particles.main;
            main.startColor = color;
        }
    }

    /// <summary>
    /// Startet die Eroberungs-Animation
    /// </summary>
    public void StartConquestAnimation()
    {
        isConquering = true;
        conquestProgress = 0f;

        Debug.Log($"[RoomPillar] Starte Eroberungs-Animation");
    }

    /// <summary>
    /// Stoppt die Eroberungs-Animation
    /// </summary>
    public void StopConquestAnimation()
    {
        isConquering = false;
        conquestProgress = 0f;

        // Partikel zurücksetzen
        if (particles != null)
        {
            var emission = particles.emission;
            emission.rateOverTime = 3f;
        }

        Debug.Log($"[RoomPillar] Stoppe Eroberungs-Animation");
    }

    /// <summary>
    /// Setzt den Eroberungsfortschritt (0-1)
    /// </summary>
    public void SetConquestProgress(float progress)
    {
        conquestProgress = Mathf.Clamp01(progress);
    }

    /// <summary>
    /// Setzt ob die Säule als erobert markiert werden soll
    /// </summary>
    public void SetConquered(bool conquered)
    {
        if (conquered)
        {
            isConquering = false;

            if (pillarLight != null)
            {
                pillarLight.intensity = baseIntensity * 1.2f;
            }

            if (particles != null)
            {
                var emission = particles.emission;
                emission.rateOverTime = 5f;
            }
        }
    }

    void OnDestroy()
    {
        if (pillarMaterial != null)
        {
            DestroyImmediate(pillarMaterial);
        }
    }
}
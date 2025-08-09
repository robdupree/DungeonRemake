using UnityEngine;

[RequireComponent(typeof(MeshFilter))]
public class DungeonHeartPulse : MonoBehaviour
{
    [Header("Pulse Settings")]
    public float pulseSpeed = 2f;
    public float pulseAmount = 0.1f;

    [Header("Heartbeat Settings")]
    public bool addHeartbeat = true;
    [Tooltip("Beats per minute")]
    public float heartRate = 60f;
    [Tooltip("Intensity of the heartbeat effect (multiplier)")]
    [Range(0f, 5f)]
    public float heartbeatIntensity = 0.5f;
    [Tooltip("Intensity of the second beat (0-1)")]
    [Range(0f, 1f)]
    public float secondBeatIntensity = 0.7f;
    [Tooltip("Time between first and second beat (0-1 of beat cycle)")]
    [Range(0.1f, 0.4f)]
    public float beatSeparation = 0.15f;
    [Tooltip("Time offset in seconds to delay audio beat")]
    public float heartbeatAudioDelay = 0f;
    [Tooltip("Controls how fast the heartbeat contracts vs expands (1 = symmetrical, >1 = faster contraction)")]
    [Range(0.5f, 5f)]
    public float contractionSpeedFactor = 2f;

    [Header("Perlin Noise Settings")]
    public bool addPerlinNoise = true;
    [Tooltip("Intensity of the Perlin noise displacement")]
    [Range(0f, 3f)]
    public float noiseIntensity = 0.2f;
    [Tooltip("Scale of the Perlin noise (higher = more detailed)")]
    [Range(0.1f, 10f)]
    public float noiseScale = 2f;
    [Tooltip("Speed of the noise animation")]
    [Range(0.1f, 5f)]
    public float noiseSpeed = 1f;
    [Tooltip("Use 3D noise instead of 2D (more organic but more expensive)")]
    public bool use3DNoise = true;

    [Header("Vertex Color Settings")]
    [Tooltip("Minimum red value (0-1) for a vertex to be displaced")]
    [Range(0f, 1f)]
    public float redThreshold = 0.9f;

    [Header("Material Emission Control")]
    public bool controlEmission = true;
    [Tooltip("The material with emission to control")]
    public Material targetMaterial;
    [Tooltip("Base emission intensity")]
    [Range(0f, 5f)]
    public float baseEmissionIntensity = 1f;
    [Tooltip("Additional emission intensity on heartbeat")]
    [Range(0f, 10f)]
    public float heartbeatEmissionBoost = 3f;
    [Tooltip("Emission color (will be multiplied with texture)")]
    public Color emissionColor = Color.red;
    [Tooltip("Name of the emission property in the shader")]
    public string emissionPropertyName = "_EmissionColor";

    [Header("Audio Settings")]
    public AudioSource heartbeatAudioSource;
    public AudioClip heartbeatClip;
    public Transform cameraTransform;
    public float maxAudibleDistance = 30f;

    [Header("Debug")]
    public bool showDebugInfo = false;

    private Mesh originalMesh;
    private Mesh workingMesh;
    private Vector3[] baseVertices;
    private Vector3[] displacedVertices;
    private Color[] vertexColors;
    private int displacedVertexCount = 0;

    private Renderer meshRenderer;
    private bool hasValidMaterial = false;

    private bool playedPrimaryBeat = false;
    private bool playedSecondaryBeat = false;

    void Start()
    {
        InitializeMesh();
        InitializeMaterial();
        AnalyzeVertexColors();
        if (cameraTransform == null)
            cameraTransform = Camera.main?.transform;
    }

    void InitializeMaterial()
    {
        meshRenderer = GetComponent<Renderer>();

        if (controlEmission)
        {
            if (targetMaterial == null && meshRenderer != null)
            {
                targetMaterial = meshRenderer.material;
                if (showDebugInfo)
                {
                    Debug.Log($"{name}: Auto-assigned material from renderer: {targetMaterial.name}");
                }
            }

            if (targetMaterial != null && targetMaterial.HasProperty(emissionPropertyName))
            {
                hasValidMaterial = true;
                targetMaterial.EnableKeyword("_EMISSION");

                if (showDebugInfo)
                {
                    Debug.Log($"{name}: Material emission control initialized successfully");
                    Debug.Log($"Material: {targetMaterial.name}, Property: {emissionPropertyName}");
                }
            }
            else
            {
                hasValidMaterial = false;
                if (showDebugInfo)
                {
                    if (targetMaterial == null)
                        Debug.LogWarning($"{name}: No target material assigned for emission control");
                    else
                        Debug.LogWarning($"{name}: Material '{targetMaterial.name}' doesn't have property '{emissionPropertyName}'");
                }
            }
        }
    }

    void InitializeMesh()
    {
        MeshFilter mf = GetComponent<MeshFilter>();
        originalMesh = mf.sharedMesh;

        if (originalMesh == null)
        {
            Debug.LogError($"{name}: No mesh found on MeshFilter!");
            return;
        }

        workingMesh = Instantiate(originalMesh);
        mf.mesh = workingMesh;

        baseVertices = workingMesh.vertices;
        displacedVertices = new Vector3[baseVertices.Length];
        vertexColors = workingMesh.colors;

        System.Array.Copy(baseVertices, displacedVertices, baseVertices.Length);
    }

    void AnalyzeVertexColors()
    {
        if (vertexColors == null || vertexColors.Length != baseVertices.Length)
        {
            Debug.LogError($"{name}: Mesh has no valid vertex colors or count mismatch! Vertices: {baseVertices.Length}, Colors: {(vertexColors?.Length ?? 0)}");
            return;
        }

        displacedVertexCount = 0;
        for (int i = 0; i < vertexColors.Length; i++)
        {
            if (vertexColors[i].r >= redThreshold)
            {
                displacedVertexCount++;
            }
        }

        if (showDebugInfo)
        {
            Debug.Log($"{name}: Found {displacedVertexCount} vertices with red >= {redThreshold} (out of {vertexColors.Length} total vertices)");
        }
    }

    void Update()
    {
        if (vertexColors == null || baseVertices == null) return;

        float basePulse = Mathf.Sin(Time.time * pulseSpeed) * 0.5f + 0.5f;
        float heartbeat = addHeartbeat ? CalculateHeartbeatPulse() : 0f;
        float combinedPulse = basePulse + (heartbeat * heartbeatIntensity);

        if (controlEmission && hasValidMaterial)
        {
            UpdateMaterialEmission(basePulse, heartbeat);
        }

        Vector3 pivot = Vector3.zero;
        float timeOffset = Time.time * noiseSpeed;

        for (int i = 0; i < baseVertices.Length; i++)
        {
            Vector3 baseVertex = baseVertices[i];
            float redValue = vertexColors[i].r;

            if (redValue >= redThreshold)
            {
                Vector3 direction = (baseVertex - pivot).normalized;
                float mainDisplacementIntensity = redValue * combinedPulse;
                Vector3 mainDisplacement = -direction * pulseAmount * mainDisplacementIntensity;

                Vector3 noiseDisplacement = Vector3.zero;
                if (addPerlinNoise)
                {
                    noiseDisplacement = CalculatePerlinNoiseDisplacement(baseVertex, timeOffset, redValue);
                }

                displacedVertices[i] = baseVertex + mainDisplacement + noiseDisplacement;
            }
            else
            {
                displacedVertices[i] = baseVertex;
            }
        }

        workingMesh.vertices = displacedVertices;
        workingMesh.RecalculateNormals();

        if (addHeartbeat && heartbeatAudioSource != null && heartbeatClip != null)
        {
            float cycleDuration = 60f / heartRate;
            float adjustedTime = Time.time - heartbeatAudioDelay;
            float cycleTime = (adjustedTime % cycleDuration) / cycleDuration;

            float distance = Vector3.Distance(transform.position, cameraTransform.position);
            float volume = Mathf.Clamp01(1f - distance / maxAudibleDistance);
            heartbeatAudioSource.volume = volume;

            if (!playedPrimaryBeat && cycleTime < beatSeparation)
            {
                heartbeatAudioSource.PlayOneShot(heartbeatClip);
                playedPrimaryBeat = true;
                playedSecondaryBeat = false;
            }
            else if (cycleTime >= beatSeparation * 2f)
            {
                playedPrimaryBeat = false;
                playedSecondaryBeat = false;
            }
        }
    }

    void UpdateMaterialEmission(float basePulse, float heartbeat)
    {
        float totalEmissionIntensity = baseEmissionIntensity + (heartbeat * heartbeatEmissionBoost);
        Color finalEmissionColor = emissionColor * totalEmissionIntensity;
        targetMaterial.SetColor(emissionPropertyName, finalEmissionColor);
    }

    Vector3 CalculatePerlinNoiseDisplacement(Vector3 vertex, float timeOffset, float redValue)
    {
        Vector3 noiseDisplacement = Vector3.zero;

        if (use3DNoise)
        {
            float noiseX = Mathf.PerlinNoise((vertex.x * noiseScale) + timeOffset, (vertex.y * noiseScale) + timeOffset) - 0.5f;
            float noiseY = Mathf.PerlinNoise((vertex.y * noiseScale) + timeOffset + 100f, (vertex.z * noiseScale) + timeOffset + 100f) - 0.5f;
            float noiseZ = Mathf.PerlinNoise((vertex.z * noiseScale) + timeOffset + 200f, (vertex.x * noiseScale) + timeOffset + 200f) - 0.5f;
            noiseDisplacement = new Vector3(noiseX, noiseY, noiseZ);
        }
        else
        {
            float noise = Mathf.PerlinNoise((vertex.x * noiseScale) + timeOffset, (vertex.z * noiseScale) + timeOffset) - 0.5f;
            Vector3 direction = vertex.normalized;
            noiseDisplacement = direction * noise;
        }

        noiseDisplacement *= noiseIntensity * pulseAmount * redValue;
        return noiseDisplacement;
    }

    [Tooltip("Starting intensity of the fade-out at the end of the heartbeat cycle")]
    [Range(0f, 1f)]
    public float fadeOutStartIntensity = 0.2f;

    float CalculateHeartbeatPulse()
    {
        float cycleDuration = 60f / heartRate;
        float cycleTime = (Time.time % cycleDuration) / cycleDuration;

        float pulse = 0f;

        if (cycleTime < beatSeparation)
        {
            float beatPhase = cycleTime / beatSeparation;
            float reverse = 1f - beatPhase;
            pulse = Mathf.Sin(Mathf.Pow(reverse, contractionSpeedFactor) * Mathf.PI);
        }
        else if (cycleTime < beatSeparation * 2f)
        {
            float beatPhase = (cycleTime - beatSeparation) / beatSeparation;
            float reverse = 1f - beatPhase;
            pulse = Mathf.Sin(Mathf.Pow(reverse, contractionSpeedFactor) * Mathf.PI) * secondBeatIntensity;
        }
        else
        {
            // Fade out smoothly until end of cycle
            float fadePhase = (cycleTime - beatSeparation * 2f) / (1f - beatSeparation * 2f);
            pulse = Mathf.Lerp(fadeOutStartIntensity, 0f, fadePhase);
        }

        pulse = Mathf.Pow(pulse, 1.5f);
        return pulse;
    }





    void OnValidate()
    {
        if (Application.isPlaying && vertexColors != null)
        {
            AnalyzeVertexColors();
        }

        if (Application.isPlaying && controlEmission)
        {
            InitializeMaterial();
        }
    }

    void OnDestroy()
    {
        if (workingMesh != null)
        {
            if (Application.isPlaying)
                Destroy(workingMesh);
            else
                DestroyImmediate(workingMesh);
        }

        if (targetMaterial != null && meshRenderer != null && meshRenderer.material == targetMaterial)
        {
            if (Application.isPlaying)
                Destroy(targetMaterial);
            else
                DestroyImmediate(targetMaterial);
        }
    }
}

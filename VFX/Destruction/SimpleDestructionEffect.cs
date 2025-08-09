using UnityEngine;
using System.Collections;

/// <summary>
/// Vereinfachte Version des Destruction Effects - funktioniert garantiert ohne komplexe Setup
/// </summary>
public class SimpleDestructionEffect : MonoBehaviour
{
    [Header("Simple Destruction Settings")]
    [Tooltip("Anzahl der Debris-Partikel")]
    public int debrisCount = 10;

    [Tooltip("Explosionskraft (für Explosion-Modus)")]
    public float explosionForce = 5f;

    [Tooltip("Lebensdauer der Debris")]
    public float debrisLifetime = 3f;

    [Tooltip("Kamera-Shake")]
    public float shakeIntensity = 0.1f;
    public float shakeDuration = 0.2f;

    [Header("Falling Behavior")]
    [Tooltip("Art der Zerstörung")]
    public DestructionType destructionType = DestructionType.Collapse;

    [Tooltip("Maximale Höhe von der Debris fallen")]
    public float maxFallHeight = 1.2f;

    [Tooltip("Seitliche Drift beim Fallen")]
    public float lateralDrift = 0.1f;

    [Header("Debris Size")]
    [Tooltip("Minimale Größe der Debris-Objekte")]
    [Range(0.01f, 0.5f)]
    public float minDebrisSize = 0.05f;

    [Tooltip("Maximale Größe der Debris-Objekte")]
    [Range(0.02f, 1.0f)]
    public float maxDebrisSize = 0.2f;

    [Header("Materials")]
    [Tooltip("Sollen vorhandene Materialien der Debris-Prefabs verwendet werden?")]
    public bool useDebrisPrefabMaterials = true;

    [Tooltip("Material für Debris wenn keine Prefabs verwendet werden oder als Fallback")]
    public Material fallbackDebrisMaterial;

    public enum DestructionType
    {
        Collapse,    // Wand stürzt in sich zusammen
        Explosion,   // Wand explodiert
        Crumble      // Wand bröckelt ab
    }

    void OnValidate()
    {
        // Stelle sicher, dass minDebrisSize nicht größer als maxDebrisSize ist
        if (minDebrisSize > maxDebrisSize)
        {
            maxDebrisSize = minDebrisSize + 0.01f;
        }

        // Stelle sicher, dass beide Werte sinnvoll sind
        minDebrisSize = Mathf.Max(0.01f, minDebrisSize);
        maxDebrisSize = Mathf.Max(minDebrisSize + 0.01f, maxDebrisSize);
    }

    /// <summary>
    /// Spielt einen einfachen aber sichtbaren Zerstörungseffekt ab
    /// </summary>
    public void PlaySimpleDestructionEffect(Vector3 position, TileState tileType = TileState.Wall_Intact)
    {
        transform.position = position;
        // Debug.Log($"[SimpleDestruction] Playing effect at {position} for {tileType}");

        StartCoroutine(SimpleDestructionSequence(tileType));
    }

    private IEnumerator SimpleDestructionSequence(TileState tileType)
    {
        // 1. Kamera-Shake
        if (Camera.main != null)
        {
            StartCoroutine(SimpleCameraShake());
        }

        // 2. Debris spawnen basierend auf Destruction Type
        switch (destructionType)
        {
            case DestructionType.Collapse:
                SpawnCollapsingDebris(tileType);
                break;
            case DestructionType.Explosion:
                SpawnExplodingDebris(tileType);
                break;
            case DestructionType.Crumble:
                StartCoroutine(SpawnCrumblingDebris(tileType));
                break;
        }

        // 3. Warten und cleanup
        yield return new WaitForSeconds(debrisLifetime + 1f);

        //  Debug.Log("[SimpleDestruction] Effect completed, destroying object");
        Destroy(gameObject);
    }

    /// <summary>
    /// Wand stürzt in sich zusammen - Debris fällt von oben nach unten
    /// </summary>
    private void SpawnCollapsingDebris(TileState tileType)
    {
        // Debug.Log($"[SimpleDestruction] Spawning {debrisCount} collapsing debris pieces");

        Color debrisColor = GetColorForTileType(tileType);

        for (int i = 0; i < debrisCount; i++)
        {
            CreateFallingDebris(i, debrisColor, tileType);
        }
    }

    /// <summary>
    /// Wand explodiert - Debris fliegt in alle Richtungen mit Height-Kontrolle
    /// </summary>
    private void SpawnExplodingDebris(TileState tileType)
    {
        //  Debug.Log($"[SimpleDestruction] Spawning {debrisCount} exploding debris pieces");

        Color debrisColor = GetColorForTileType(tileType);

        for (int i = 0; i < debrisCount; i++)
        {
            GameObject debris;

            // Verwende Debris-Prefabs falls verfügbar, sonst erstelle einfache Cubes
            if (HasValidDebrisPrefabs())
            {
                debris = CreateDebrisFromPrefabs(i);
            }
            else
            {
                debris = CreateBasicDebris(i, debrisColor);
            }

            // Position INNERHALB des Tile-Volumens, aber mit variabler Höhe
            Vector3 spawnPos = transform.position;
            spawnPos.x += Random.Range(-0.3f, 0.3f); // X innerhalb des Tiles
            spawnPos.z += Random.Range(-0.3f, 0.3f); // Z innerhalb des Tiles
            spawnPos.y += Random.Range(0.1f, maxFallHeight); // Y basierend auf Height-Slider!

            debris.transform.position = spawnPos;

            // Explosions-Physik mit Height-abhängiger Kraft
            Rigidbody rb = debris.GetComponent<Rigidbody>();
            if (rb == null)
                rb = debris.AddComponent<Rigidbody>();

            // Explosionsrichtung vom Zentrum weg
            Vector3 explosionDir = (spawnPos - transform.position).normalized;

            // Y-Komponente basierend auf Height-Einstellung
            // Niedrigere Height = mehr horizontale Explosion
            // Höhere Height = mehr vertikale Explosion
            float heightFactor = maxFallHeight / 1.2f; // Normalisiert auf Standard-Height
            explosionDir.y = Random.Range(0.2f * heightFactor, 0.9f * heightFactor);

            // Explosionskraft auch von Height beeinflusst
            float heightMultiplier = Mathf.Lerp(0.7f, 1.5f, heightFactor);
            float force = Random.Range(explosionForce * 0.8f, explosionForce * 1.2f) * heightMultiplier;

            rb.AddForce(explosionDir * force, ForceMode.Impulse);

            // Rotation proportional zur Explosionskraft
            float torqueStrength = force * 0.3f;
            rb.AddTorque(Random.insideUnitSphere * torqueStrength, ForceMode.Impulse);

            // Physik-Eigenschaften
            rb.linearDamping = Random.Range(0.1f, 0.3f);
            rb.angularDamping = Random.Range(0.2f, 0.5f);

            // Material-spezifische Masse
            ConfigureDebrisMass(rb, tileType);

            // Bouncy Material
            SetupBouncyMaterial(debris);

            Destroy(debris, debrisLifetime);
        }
    }

    /// <summary>
    /// Wand bröckelt ab - Debris erscheint zeitversetzt
    /// </summary>
    private IEnumerator SpawnCrumblingDebris(TileState tileType)
    {
        //  Debug.Log($"[SimpleDestruction] Spawning {debrisCount} crumbling debris pieces over time");

        Color debrisColor = GetColorForTileType(tileType);

        for (int i = 0; i < debrisCount; i++)
        {
            CreateFallingDebris(i, debrisColor, tileType);

            // Kurze Pause zwischen den Debris-Stücken
            yield return new WaitForSeconds(Random.Range(0.02f, 0.1f));
        }
    }

    /// <summary>
    /// Erstellt ein fallendes Debris-Stück
    /// </summary>
    private void CreateFallingDebris(int index, Color debrisColor, TileState tileType)
    {
        GameObject debris;

        // Verwende Debris-Prefabs falls verfügbar, sonst erstelle einfache Cubes
        if (HasValidDebrisPrefabs())
        {
            debris = CreateDebrisFromPrefabs(index);
        }
        else
        {
            debris = CreateBasicDebris(index, debrisColor);
        }

        // Position INNERHALB des 1x1x1 Tile-Volumens
        Vector3 spawnPos = transform.position;
        spawnPos.x += Random.Range(-0.4f, 0.4f); // X innerhalb des Tiles
        spawnPos.z += Random.Range(-0.4f, 0.4f); // Z innerhalb des Tiles
        spawnPos.y += Random.Range(0.2f, maxFallHeight); // Y von verschiedenen Höhen

        debris.transform.position = spawnPos;

        // Fallende Physik
        Rigidbody rb = debris.GetComponent<Rigidbody>();
        if (rb == null)
            rb = debris.AddComponent<Rigidbody>();

        // Sehr leichte seitliche Bewegung
        Vector3 fallDirection = Vector3.down;
        fallDirection.x += Random.Range(-lateralDrift, lateralDrift);
        fallDirection.z += Random.Range(-lateralDrift, lateralDrift);

        // Sanfte Fallkraft
        float fallForce = Random.Range(0.5f, 2f);
        rb.AddForce(fallDirection * fallForce, ForceMode.Impulse);

        // Leichte Rotation
        rb.AddTorque(Random.insideUnitSphere * 1.5f, ForceMode.Impulse);

        // Physik-Eigenschaften
        rb.linearDamping = Random.Range(0.1f, 0.3f);
        rb.angularDamping = Random.Range(0.2f, 0.5f);

        // Material-spezifische Masse
        ConfigureDebrisMass(rb, tileType);

        // Bouncy Material
        SetupBouncyMaterial(debris);

        Destroy(debris, debrisLifetime);
    }

    /// <summary>
    /// Prüft ob gültige Debris-Prefabs verfügbar sind
    /// </summary>
    private bool HasValidDebrisPrefabs()
    {
        // Falls im TileDestructionEffect debrisPrefabs definiert sind, verwende diese
        var destructionEffect = GetComponent<TileDestructionEffect>();
        if (destructionEffect != null &&
            destructionEffect.debrisPrefabs != null &&
            destructionEffect.debrisPrefabs.Length > 0)
        {
            return true;
        }
        return false;
    }

    /// <summary>
    /// Erstellt Debris aus vordefinierten Prefabs
    /// </summary>
    private GameObject CreateDebrisFromPrefabs(int index)
    {
        var destructionEffect = GetComponent<TileDestructionEffect>();
        GameObject[] prefabs = destructionEffect.debrisPrefabs;

        // Zufälliges Prefab wählen
        GameObject selectedPrefab = prefabs[Random.Range(0, prefabs.Length)];
        GameObject debris = Instantiate(selectedPrefab);
        debris.name = $"PrefabDebris_{index}";

        // Größe anpassen basierend auf Slider-Werten
        float scale = Random.Range(minDebrisSize, maxDebrisSize);
        debris.transform.localScale = Vector3.one * scale;
        debris.transform.rotation = Random.rotation;

        // Debug.Log($"[SimpleDestruction] Created debris from prefab: {selectedPrefab.name}");

        return debris;
    }

    /// <summary>
    /// Erstellt ein Basis-Debris-Objekt (nur als Fallback verwendet)
    /// </summary>
    private GameObject CreateBasicDebris(int index, Color debrisColor)
    {
        GameObject debris = GameObject.CreatePrimitive(PrimitiveType.Cube);
        debris.name = $"FallingDebris_{index}";

        // Zufällige Größe basierend auf Slider-Werten
        float scale = Random.Range(minDebrisSize, maxDebrisSize);
        debris.transform.localScale = Vector3.one * scale;
        debris.transform.rotation = Random.rotation;

        // Material-Handling: Verwende vorhandenes Material oder Fallback
        Renderer renderer = debris.GetComponent<Renderer>();
        if (renderer != null)
        {
            if (!useDebrisPrefabMaterials || fallbackDebrisMaterial == null)
            {
                // Verwende das Standard-Material und ändere nur die Farbe
                Material mat = renderer.material; // Unity erstellt automatisch eine Instanz
                mat.color = debrisColor;
                //  Debug.Log($"[SimpleDestruction] Using default material with color {debrisColor} for Debris_{index}");
            }
            else
            {
                // Verwende das zugewiesene Fallback-Material
                renderer.material = fallbackDebrisMaterial;
                //  Debug.Log($"[SimpleDestruction] Using fallback material: {fallbackDebrisMaterial.name} for Debris_{index}");
            }
        }

        // Rigidbody hinzufügen
        debris.AddComponent<Rigidbody>();

        return debris;
    }

    /// <summary>
    /// Konfiguriert die Masse basierend auf Tile-Typ
    /// </summary>
    private void ConfigureDebrisMass(Rigidbody rb, TileState tileType)
    {
        switch (tileType)
        {
            case TileState.Wall_Gold:
                rb.mass = Random.Range(0.3f, 0.6f); // Schwerer
                break;
            case TileState.Wall_Rock:
                rb.mass = Random.Range(0.4f, 0.7f); // Sehr schwer
                break;
            default:
                rb.mass = Random.Range(0.1f, 0.3f); // Normal
                break;
        }
    }

    /// <summary>
    /// Richtet bouncy Material für realistisches Aufprallen ein
    /// </summary>
    private void SetupBouncyMaterial(GameObject debris)
    {
        Collider collider = debris.GetComponent<Collider>();
        if (collider != null)
        {
            PhysicsMaterial bounceMaterial = new PhysicsMaterial("DebrisBounce");
            bounceMaterial.bounciness = Random.Range(0.1f, 0.4f);
            bounceMaterial.dynamicFriction = 0.6f;
            bounceMaterial.staticFriction = 0.8f;
            collider.material = bounceMaterial;
        }
    }

    /// <summary>
    /// Fallback-Farben für Debris (nur verwendet wenn keine eigenen Materialien vorhanden)
    /// </summary>
    private Color GetColorForTileType(TileState tileType)
    {
        switch (tileType)
        {
            case TileState.Wall_Gold:
                return new Color(1f, 0.84f, 0f, 1f); // Gold
            case TileState.Wall_JewelVein:
                return new Color(0.6f, 0.2f, 0.8f, 1f); // Lila für Edelsteine
            case TileState.Wall_Rock:
                return new Color(0.5f, 0.5f, 0.5f, 1f); // Grau für Stein
            default:
                return new Color(0.45f, 0.35f, 0.25f, 1f); // Erdbraun
        }
    }

    private IEnumerator SimpleCameraShake()
    {
        if (Camera.main == null) yield break;

        Vector3 originalPos = Camera.main.transform.position;
        float elapsed = 0f;

        while (elapsed < shakeDuration)
        {
            elapsed += Time.deltaTime;

            float strength = shakeIntensity * (1f - (elapsed / shakeDuration));
            Vector3 randomOffset = Random.insideUnitSphere * strength;
            randomOffset.z = 0; // Kein Z-Shake für 2.5D

            Camera.main.transform.position = originalPos + randomOffset;

            yield return null;
        }

        Camera.main.transform.position = originalPos;
    }

    [ContextMenu("Debug Available Shaders")]
    public void DebugAvailableShaders()
    {
        // Debug.Log("=== Checking Available Shaders ===");

        string[] commonShaders = {
            "Standard",
            "Legacy Shaders/Diffuse",
            "Legacy Shaders/Bumped Diffuse",
            "Mobile/Diffuse",
            "Diffuse",
            "Unlit/Color",
            "Unlit/Texture",
            "Sprites/Default"
        };

        foreach (string shaderName in commonShaders)
        {
            Shader shader = Shader.Find(shaderName);
            if (shader != null)
            {
                //  Debug.Log($"✅ AVAILABLE: {shaderName}");
            }
            else
            {
                //  Debug.Log($"❌ NOT FOUND: {shaderName}");
            }
        }

        // Test: Erstelle ein Primitive und schaue welches Material es hat
        GameObject testCube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Renderer testRenderer = testCube.GetComponent<Renderer>();
        if (testRenderer?.sharedMaterial?.shader != null)
        {
            // Debug.Log($"🎯 PRIMITIVE DEFAULT SHADER: {testRenderer.sharedMaterial.shader.name}");
        }
        DestroyImmediate(testCube);

        //  Debug.Log("=== End Shader Check ===");
    }
}
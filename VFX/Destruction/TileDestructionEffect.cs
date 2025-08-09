using UnityEngine;
using System.Collections;

public class TileDestructionEffect : MonoBehaviour
{
    [Header("Destruction Effect Settings")]
    [Tooltip("Anzahl der Erd-/Steinpartikel die gespawnt werden")]
    public int debrisCount = 15;

    [Tooltip("Prefabs für Erde und Steinbrocken")]
    public GameObject[] debrisPrefabs;

    [Tooltip("Kraft mit der die Partikel weggeschleudert werden")]
    public float explosionForce = 8f;

    [Tooltip("Radius des Explosionseffekts")]
    public float explosionRadius = 2f;

    [Tooltip("Zeit bis die Partikel wieder verschwinden")]
    public float debrisLifetime = 3f;

    [Tooltip("ParticleSystem für Staub/Rauch")]
    public ParticleSystem dustEffect;

    [Tooltip("ParticleSystem für kleinere Steinchen")]
    public ParticleSystem stoneParticles;

    [Tooltip("Audio für den Zerstörungseffekt")]
    public AudioClip destructionSound;

    [Tooltip("Kamera-Shake Stärke")]
    public float shakeIntensity = 0.2f;

    [Tooltip("Kamera-Shake Dauer")]
    public float shakeDuration = 0.3f;

    private AudioSource audioSource;

    void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();
    }

    /// <summary>
    /// Spielt den kompletten Zerstörungseffekt ab
    /// </summary>
    /// <param name="tileWorldPos">Weltposition des zerstörten Tiles</param>
    /// <param name="tileType">Typ des zerstörten Tiles für unterschiedliche Effekte</param>
    public void PlayDestructionEffect(Vector3 tileWorldPos, TileState tileType = TileState.Wall_Intact)
    {
        transform.position = tileWorldPos;

        Debug.Log($"[TileDestructionEffect] Starting destruction effect at {tileWorldPos} for tile type {tileType}");

        StartCoroutine(PlayDestructionSequence(tileType));
    }

    private IEnumerator PlayDestructionSequence(TileState tileType)
    {
        Debug.Log($"[TileDestructionEffect] Starting destruction sequence for {tileType}");

        // 1. Sound abspielen
        if (destructionSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(destructionSound);
            Debug.Log("[TileDestructionEffect] Playing destruction sound");
        }
        else
        {
            Debug.LogWarning("[TileDestructionEffect] No destruction sound or audio source configured");
        }

        // 2. Kamera-Shake
        if (Camera.main != null)
        {
            Debug.Log("[TileDestructionEffect] Starting camera shake");
            StartCoroutine(CameraShake());
        }
        else
        {
            Debug.LogWarning("[TileDestructionEffect] No main camera found for shake effect");
        }

        // 3. Staub-Effekt sofort
        if (dustEffect != null)
        {
            Debug.Log("[TileDestructionEffect] Playing dust effect");
            dustEffect.Play();
        }
        else
        {
            Debug.LogWarning("[TileDestructionEffect] No dust effect configured");
        }

        // 4. Kurze Pause für dramatischen Effekt
        yield return new WaitForSeconds(0.1f);

        // 5. Stein-Partikel
        if (stoneParticles != null)
        {
            Debug.Log("[TileDestructionEffect] Playing stone particles");
            stoneParticles.Play();
        }
        else
        {
            Debug.LogWarning("[TileDestructionEffect] No stone particles configured");
        }

        // 6. 3D Debris spawnen
        Debug.Log($"[TileDestructionEffect] Spawning {debrisCount} debris pieces");
        SpawnDebris(tileType);

        // 7. Warten bis Effekt abgeschlossen
        yield return new WaitForSeconds(debrisLifetime + 1f);

        // 8. Selbst zerstören
        Debug.Log("[TileDestructionEffect] Destroying effect object");
        Destroy(gameObject);
    }

    private void SpawnDebris(TileState tileType)
    {
        if (debrisPrefabs == null || debrisPrefabs.Length == 0)
        {
            Debug.LogWarning("[TileDestructionEffect] No debris prefabs configured - creating simple debris");
            CreateSimpleDebris(tileType);
            return;
        }

        Debug.Log($"[TileDestructionEffect] Spawning {debrisCount} debris from {debrisPrefabs.Length} prefabs");

        for (int i = 0; i < debrisCount; i++)
        {
            // Zufälliges Debris Prefab wählen
            GameObject prefab = debrisPrefabs[Random.Range(0, debrisPrefabs.Length)];
            if (prefab == null)
            {
                Debug.LogWarning($"[TileDestructionEffect] Debris prefab at index {i} is null");
                continue;
            }

            // Spawn-Position leicht variieren
            Vector3 spawnPos = transform.position + Random.insideUnitSphere * 0.3f;
            spawnPos.y = transform.position.y; // Y-Position beibehalten

            // Debris spawnen
            GameObject debris = Instantiate(prefab, spawnPos, Random.rotation);
            Debug.Log($"[TileDestructionEffect] Spawned debris {i}: {debris.name} at {spawnPos}");

            // Größe variieren
            float scale = Random.Range(0.7f, 1.3f);
            debris.transform.localScale = Vector3.one * scale;

            // Physik hinzufügen falls nicht vorhanden
            Rigidbody rb = debris.GetComponent<Rigidbody>();
            if (rb == null)
                rb = debris.AddComponent<Rigidbody>();

            // Explosion simulieren
            Vector3 explosionDirection = (spawnPos - transform.position).normalized;
            explosionDirection.y = Random.Range(0.3f, 0.8f); // Nach oben bias

            float force = Random.Range(explosionForce * 0.7f, explosionForce * 1.3f);
            rb.AddForce(explosionDirection * force, ForceMode.Impulse);

            // Rotation hinzufügen
            rb.AddTorque(Random.insideUnitSphere * 5f, ForceMode.Impulse);

            // Material-spezifische Eigenschaften
            ConfigureDebrisForTileType(rb, tileType);

            // Debris nach einer Zeit zerstören
            StartCoroutine(FadeAndDestroyDebris(debris, debrisLifetime));
        }
    }

    /// <summary>
    /// Erstellt einfache Debris falls keine Prefabs konfiguriert sind
    /// </summary>
    private void CreateSimpleDebris(TileState tileType)
    {
        Debug.Log("[TileDestructionEffect] Creating simple cube debris");

        for (int i = 0; i < debrisCount; i++)
        {
            // Einfacher Würfel als Debris
            GameObject debris = GameObject.CreatePrimitive(PrimitiveType.Cube);
            debris.name = $"SimpleDebris_{i}";

            // Position und Größe
            Vector3 spawnPos = transform.position + Random.insideUnitSphere * 0.3f;
            spawnPos.y = transform.position.y;
            debris.transform.position = spawnPos;

            float scale = Random.Range(0.1f, 0.3f);
            debris.transform.localScale = Vector3.one * scale;

            // Farbe basierend auf Tile-Typ
            Renderer renderer = debris.GetComponent<Renderer>();
            if (renderer != null)
            {
                Material mat = new Material(Shader.Find("Standard"));
                switch (tileType)
                {
                    case TileState.Wall_Gold:
                        mat.color = Color.yellow;
                        break;
                    case TileState.Wall_JewelVein:
                        mat.color = Color.magenta;
                        break;
                    case TileState.Wall_Rock:
                        mat.color = Color.gray;
                        break;
                    default:
                        mat.color = new Color(0.4f, 0.3f, 0.2f); // Braun für Erde
                        break;
                }
                renderer.material = mat;
            }

            // Physik
            Rigidbody rb = debris.AddComponent<Rigidbody>();
            rb.mass = Random.Range(0.1f, 0.5f);

            // Explosion
            Vector3 explosionDirection = (spawnPos - transform.position).normalized;
            explosionDirection.y = Random.Range(0.3f, 0.8f);

            float force = Random.Range(explosionForce * 0.7f, explosionForce * 1.3f);
            rb.AddForce(explosionDirection * force, ForceMode.Impulse);
            rb.AddTorque(Random.insideUnitSphere * 5f, ForceMode.Impulse);

            // Material-spezifische Eigenschaften
            ConfigureDebrisForTileType(rb, tileType);

            // Cleanup
            StartCoroutine(FadeAndDestroyDebris(debris, debrisLifetime));
        }
    }

    private void ConfigureDebrisForTileType(Rigidbody rb, TileState tileType)
    {
        switch (tileType)
        {
            case TileState.Wall_Gold:
                rb.mass = 2f; // Schwerer für Gold
                break;
            case TileState.Wall_JewelVein:
                rb.mass = 1.5f; // Mittelschwer für Edelsteine
                break;
            case TileState.Wall_Rock:
                rb.mass = 3f; // Sehr schwer für Felsen
                break;
            default:
                rb.mass = 1f; // Standard für normale Erde
                break;
        }

        // Bouncing für realistischere Physik - Material dem Collider zuweisen
        Collider collider = rb.GetComponent<Collider>();
        if (collider != null)
        {
            collider.material = CreateBouncyMaterial();
        }
    }

    private PhysicsMaterial CreateBouncyMaterial()
    {
        PhysicsMaterial material = new PhysicsMaterial("DebrisMaterial");
        material.bounciness = 0.3f;
        material.dynamicFriction = 0.6f;
        material.staticFriction = 0.8f;
        return material;
    }

    private IEnumerator FadeAndDestroyDebris(GameObject debris, float lifetime)
    {
        yield return new WaitForSeconds(lifetime * 0.7f);

        // Fade-out über die letzten 30% der Lifetime
        float fadeTime = lifetime * 0.3f;
        float elapsed = 0f;

        Renderer[] renderers = debris.GetComponentsInChildren<Renderer>();
        Material[] originalMaterials = new Material[renderers.Length];

        // Originalfarben speichern
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] != null)
                originalMaterials[i] = renderers[i].material;
        }

        while (elapsed < fadeTime)
        {
            elapsed += Time.deltaTime;
            float alpha = 1f - (elapsed / fadeTime);

            // Alpha für alle Renderer setzen
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null && originalMaterials[i] != null)
                {
                    Color color = originalMaterials[i].color;
                    color.a = alpha;
                    renderers[i].material.color = color;
                }
            }

            yield return null;
        }

        // Debris zerstören
        if (debris != null)
            Destroy(debris);
    }

    private IEnumerator CameraShake()
    {
        Vector3 originalPosition = Camera.main.transform.position;
        float elapsed = 0f;

        while (elapsed < shakeDuration)
        {
            elapsed += Time.deltaTime;

            float strength = shakeIntensity * (1f - (elapsed / shakeDuration));
            Vector3 randomOffset = Random.insideUnitSphere * strength;
            randomOffset.z = 0; // Kein Shake in Z-Richtung für 2.5D

            Camera.main.transform.position = originalPosition + randomOffset;

            yield return null;
        }

        Camera.main.transform.position = originalPosition;
    }
}
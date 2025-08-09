using UnityEngine;

/// <summary>
/// Utility-Script um schnell Debris-Prefabs zu generieren
/// Kann als Editor-Script oder zur Runtime verwendet werden
/// </summary>
public class DebrisPrefabGenerator : MonoBehaviour
{
    [Header("Debris Generation Settings")]
    [Tooltip("Parent-GameObject für die generierten Debris")]
    public Transform debrisParent;

    [Tooltip("Materialien für verschiedene Debris-Typen")]
    public Material[] debrisMaterials;

    [Tooltip("Verschiedene primitive Formen für Debris")]
    public PrimitiveType[] debrisShapes = {
        PrimitiveType.Cube,
        PrimitiveType.Sphere,
        PrimitiveType.Capsule
    };

    [ContextMenu("Generate Debris Prefabs")]
    public void GenerateDebrisPrefabs()
    {
        if (debrisParent == null)
        {
            GameObject parent = new GameObject("Generated Debris");
            debrisParent = parent.transform;
        }

        // Verschiedene Debris-Varianten erstellen
        for (int i = 0; i < 10; i++)
        {
            CreateDebrisPiece($"Debris_{i:00}");
        }

        Debug.Log("Debris-Prefabs generiert! Ziehe sie in den Project-Ordner um sie als Prefabs zu speichern.");
    }

    private void CreateDebrisPiece(string name)
    {
        // Zufällige Form wählen
        PrimitiveType shape = debrisShapes[Random.Range(0, debrisShapes.Length)];
        GameObject debris = GameObject.CreatePrimitive(shape);
        debris.name = name;
        debris.transform.SetParent(debrisParent);

        // Zufällige Größe
        Vector3 scale = Vector3.one * Random.Range(0.1f, 0.3f);
        debris.transform.localScale = scale;

        // Zufälliges Material falls vorhanden
        if (debrisMaterials != null && debrisMaterials.Length > 0)
        {
            Renderer renderer = debris.GetComponent<Renderer>();
            if (renderer != null)
            {
                Material material = debrisMaterials[Random.Range(0, debrisMaterials.Length)];
                renderer.material = material;
            }
        }

        // Rigidbody hinzufügen
        Rigidbody rb = debris.AddComponent<Rigidbody>();
        rb.mass = Random.Range(0.1f, 0.5f);

        // Collider ist bereits durch CreatePrimitive vorhanden

        // Leicht deformieren für organischeren Look
        if (Random.value > 0.5f)
        {
            debris.transform.localScale = Vector3.Scale(scale,
                new Vector3(
                    Random.Range(0.8f, 1.2f),
                    Random.Range(0.8f, 1.2f),
                    Random.Range(0.8f, 1.2f)
                ));
        }

        // Zufällige Rotation
        debris.transform.rotation = Random.rotation;
    }

    /// <summary>
    /// Erstellt ein einfaches Erd-Material
    /// </summary>
    [ContextMenu("Create Dirt Material")]
    public void CreateDirtMaterial()
    {
        Material dirtMaterial = new Material(Shader.Find("Standard"));
        dirtMaterial.name = "Dirt_Material";
        dirtMaterial.color = new Color(0.4f, 0.3f, 0.2f, 1f); // Braun
        dirtMaterial.SetFloat("_Metallic", 0f);
        dirtMaterial.SetFloat("_Glossiness", 0.1f);

        Debug.Log("Dirt-Material erstellt! Speichere es als Asset im Project.");
    }

    /// <summary>
    /// Erstellt ein Stein-Material
    /// </summary>
    [ContextMenu("Create Stone Material")]
    public void CreateStoneMaterial()
    {
        Material stoneMaterial = new Material(Shader.Find("Standard"));
        stoneMaterial.name = "Stone_Material";
        stoneMaterial.color = new Color(0.5f, 0.5f, 0.5f, 1f); // Grau
        stoneMaterial.SetFloat("_Metallic", 0f);
        stoneMaterial.SetFloat("_Glossiness", 0.2f);

        Debug.Log("Stone-Material erstellt! Speichere es als Asset im Project.");
    }
}
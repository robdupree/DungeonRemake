using UnityEngine;

/// <summary>
/// Test-Script um den Destruction Effect zu testen
/// </summary>
public class DestructionEffectTester : MonoBehaviour
{
    [Header("Effect Testing")]
    [Tooltip("Das TileDestructionEffect Prefab zum Testen")]
    public GameObject destructionEffectPrefab;

    [Tooltip("Position wo der Effekt getestet werden soll")]
    public Transform testPosition;

    [Tooltip("Tile-Typ für den Test")]
    public TileState testTileType = TileState.Wall_Intact;

    void Update()
    {
        // Test mit Leertaste
        if (Input.GetKeyDown(KeyCode.Space))
        {
            TestDestructionEffect();
        }

        // Verschiedene Tile-Typen testen mit Zahlen
        if (Input.GetKeyDown(KeyCode.Alpha1))
        {
            TestSpecificTileType(TileState.Wall_Intact);
        }
        if (Input.GetKeyDown(KeyCode.Alpha2))
        {
            TestSpecificTileType(TileState.Wall_Gold);
        }
        if (Input.GetKeyDown(KeyCode.Alpha3))
        {
            TestSpecificTileType(TileState.Wall_JewelVein);
        }
        if (Input.GetKeyDown(KeyCode.Alpha4))
        {
            TestSpecificTileType(TileState.Wall_Rock);
        }
    }

    [ContextMenu("Test Destruction Effect")]
    public void TestDestructionEffect()
    {
        Vector3 testPos = testPosition != null ? testPosition.position : transform.position;

        if (destructionEffectPrefab != null)
        {
            Debug.Log($"[DestructionTester] Testing destruction effect at {testPos} with tile type {testTileType}");

            GameObject effectInstance = Instantiate(destructionEffectPrefab, testPos, Quaternion.identity);

            TileDestructionEffect effect = effectInstance.GetComponent<TileDestructionEffect>();
            if (effect != null)
            {
                effect.PlayDestructionEffect(testPos, testTileType);
            }
            else
            {
                Debug.LogError("[DestructionTester] DestructionEffectPrefab has no TileDestructionEffect component!");
                Destroy(effectInstance);
            }
        }
        else
        {
            Debug.LogError("[DestructionTester] No destructionEffectPrefab assigned!");
        }
    }

    private void TestSpecificTileType(TileState tileType)
    {
        testTileType = tileType;
        TestDestructionEffect();
        Debug.Log($"[DestructionTester] Testing {tileType} destruction");
    }

    void OnGUI()
    {
        GUILayout.BeginArea(new Rect(10, 100, 300, 200));
        GUILayout.Label("=== Destruction Effect Tester ===");
        GUILayout.Label("SPACE - Test Effect");
        GUILayout.Label("1 - Test Normal Wall");
        GUILayout.Label("2 - Test Gold Wall");
        GUILayout.Label("3 - Test Jewel Vein");
        GUILayout.Label("4 - Test Rock Wall");

        if (GUILayout.Button("Test at Current Position"))
        {
            TestDestructionEffect();
        }

        GUILayout.Label($"Current Test Type: {testTileType}");
        GUILayout.EndArea();
    }
}
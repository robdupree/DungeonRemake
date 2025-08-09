using UnityEngine;

/// <summary>
/// TEMPORÄRES DEBUG-SCRIPT: Teste Input-Verhalten direkt
/// Füge dieses Script zu einem leeren GameObject hinzu um zu testen
/// </summary>
public class InputDebugTest : MonoBehaviour
{
    [Header("Debug Settings")]
    public bool enableInputDebug = true;
    public Camera playerCamera;
    public LayerMask creatureLayer = -1;

    void Start()
    {
        if (playerCamera == null)
            playerCamera = Camera.main;
    }

    void Update()
    {
        if (!enableInputDebug) return;

        // DIREKTE Input-Tests
        if (Input.GetMouseButtonDown(0))
        {
            Debug.Log("=== DIRECT INPUT TEST ===");
            Debug.Log($"[INPUT-DEBUG] Linksklick erkannt! Frame: {Time.frameCount}, Time: {Time.time:F3}");

            TestDirectRaycast();
            TestScreenSpace();
        }

        // Kontinuierliche Input-States
        if (Input.GetMouseButton(0))
        {
            // Debug nur alle 30 Frames
            if (Time.frameCount % 30 == 0)
                Debug.Log($"[INPUT-DEBUG] Maus GEHALTEN Frame: {Time.frameCount}");
        }

        if (Input.GetMouseButtonUp(0))
        {
            Debug.Log($"[INPUT-DEBUG] Maus LOSGELASSEN Frame: {Time.frameCount}");
        }
    }

    void TestDirectRaycast()
    {
        Ray ray = playerCamera.ScreenPointToRay(Input.mousePosition);
        RaycastHit[] hits = Physics.RaycastAll(ray, 100f, creatureLayer);

        Debug.Log($"[RAYCAST-TEST] {hits.Length} Hits auf Creature Layer");

        for (int i = 0; i < hits.Length; i++)
        {
            var hit = hits[i];
            var creature = hit.collider.GetComponent<CreatureInteractable>();

            Debug.Log($"[RAYCAST-TEST {i}] GameObject: {hit.collider.name}, " +
                     $"Distance: {hit.distance:F2}m, " +
                     $"HasCreatureInteractable: {creature != null}");

            if (creature != null)
            {
                Debug.Log($"[RAYCAST-TEST {i}] ✅ GÜLTIGE KREATUR: {creature.name} " +
                         $"(canBePickedUp: {creature.canBePickedUp}, " +
                         $"isInteractable: {creature.isInteractable})");
            }
        }
    }

    void TestScreenSpace()
    {
        Vector2 mousePos = Input.mousePosition;
        var allCreatures = FindObjectsOfType<CreatureInteractable>();

        Debug.Log($"[SCREEN-TEST] Prüfe {allCreatures.Length} Kreaturen bei Mausposition {mousePos}");

        float bestDistance = float.MaxValue;
        CreatureInteractable bestCreature = null;

        foreach (var creature in allCreatures)
        {
            Vector3 screenPoint = playerCamera.WorldToScreenPoint(creature.transform.position);
            if (screenPoint.z < 0f) continue;

            Vector2 screenPos = new Vector2(screenPoint.x, screenPoint.y);
            float distance = Vector2.Distance(screenPos, mousePos);

            Debug.Log($"[SCREEN-TEST] {creature.name}: ScreenPos={screenPos}, Distance={distance:F1}px");

            if (distance < bestDistance)
            {
                bestDistance = distance;
                bestCreature = creature;
            }
        }

        if (bestCreature != null)
        {
            Debug.Log($"[SCREEN-TEST] ✅ NÄHESTE KREATUR: {bestCreature.name} (Distance: {bestDistance:F1}px)");
        }
        else
        {
            Debug.Log($"[SCREEN-TEST] ❌ KEINE KREATUR IN REICHWEITE");
        }
    }
}
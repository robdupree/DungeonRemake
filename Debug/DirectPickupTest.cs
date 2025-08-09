using UnityEngine;

/// <summary>
/// DIREKTER TEST - Erstelle ein neues GameObject und füge dieses Script hinzu
/// Das sollte SOFORT funktionieren ohne jegliche andere Systeme
/// </summary>
public class DirectPickupTest : MonoBehaviour
{
    [Header("Setup")]
    public Camera playerCamera;
    public LayerMask creatureLayer = -1;
    public float screenSelectRadius = 150f;

    void Start()
    {
        if (playerCamera == null)
            playerCamera = Camera.main;
    }

    void Update()
    {
        // DIREKTER Input-Test
        if (Input.GetMouseButtonDown(0))
        {
            Debug.Log($"[DirectPickupTest] LINKSKLICK erkannt! Frame: {Time.frameCount}");
            TestDirectPickup();
        }
    }

    void TestDirectPickup()
    {
        if (playerCamera == null)
        {
            Debug.LogError("[DirectPickupTest] Keine Kamera gefunden!");
            return;
        }

        // METHODE 1: Direct Raycast
        Ray mouseRay = playerCamera.ScreenPointToRay(Input.mousePosition);
        RaycastHit[] hits = Physics.RaycastAll(mouseRay, 100f, creatureLayer);

        Debug.Log($"[DirectPickupTest] Raycast fand {hits.Length} Hits auf Creature Layer");

        CreatureInteractable bestCreature = null;
        float bestDistance = float.MaxValue;

        foreach (var hit in hits)
        {
            var creature = hit.collider.GetComponent<CreatureInteractable>();
            if (creature == null)
            {
                // Suche in Parent
                Transform parent = hit.collider.transform.parent;
                while (parent != null && creature == null)
                {
                    creature = parent.GetComponent<CreatureInteractable>();
                    parent = parent.parent;
                }
            }

            if (creature != null && creature.canBePickedUp && hit.distance < bestDistance)
            {
                bestDistance = hit.distance;
                bestCreature = creature;
                Debug.Log($"[DirectPickupTest] RAYCAST-Kandidat: {creature.name} (Dist: {hit.distance:F2}m)");
            }
        }

        // METHODE 2: Screen-Space als Fallback
        if (bestCreature == null)
        {
            Vector2 mousePos = Input.mousePosition;
            var allCreatures = FindObjectsOfType<CreatureInteractable>();

            Debug.Log($"[DirectPickupTest] Screen-Space sucht unter {allCreatures.Length} Kreaturen");

            float bestScreenDist = float.MaxValue;

            foreach (var creature in allCreatures)
            {
                if (!creature.canBePickedUp) continue;

                Vector3 screenPoint = playerCamera.WorldToScreenPoint(creature.transform.position);
                if (screenPoint.z < 0f) continue; // Hinter Kamera

                Vector2 screenPos = new Vector2(screenPoint.x, screenPoint.y);
                float screenDistance = Vector2.Distance(screenPos, mousePos);

                if (screenDistance <= screenSelectRadius && screenDistance < bestScreenDist)
                {
                    bestScreenDist = screenDistance;
                    bestCreature = creature;
                    Debug.Log($"[DirectPickupTest] SCREEN-Kandidat: {creature.name} (Screen-Dist: {screenDistance:F1}px)");
                }
            }
        }

        // ERGEBNIS
        if (bestCreature != null)
        {
            Debug.Log($"[DirectPickupTest] ✅ BESTE KREATUR GEFUNDEN: {bestCreature.name}");

            // TESTE DIREKTES PICKUP
            bestCreature.OnPickedUp();
            Debug.Log($"[DirectPickupTest] 🎯 PICKUP DURCHGEFÜHRT!");

            // Kreatur nach 2 Sekunden wieder absetzen
            StartCoroutine(DelayedDrop(bestCreature));
        }
        else
        {
            Debug.Log($"[DirectPickupTest] ❌ KEINE KREATUR GEFUNDEN");
        }
    }

    System.Collections.IEnumerator DelayedDrop(CreatureInteractable creature)
    {
        yield return new WaitForSeconds(2f);
        if (creature != null)
        {
            creature.OnDropped(creature.transform.position);
            Debug.Log($"[DirectPickupTest] 📤 CREATURE DROPPED: {creature.name}");
        }
    }
}
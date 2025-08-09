using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Validiert Knockback-Positionen gegen Wände und andere Hindernisse
/// Anti-Wall-Clipping System mit konfigurierbaren Sicherheitsabständen
/// </summary>
public class KnockbackValidator : MonoBehaviour
{
    [Header("=== KNOCKBACK WALL SAFETY ===")]
    [Range(0.1f, 1.5f)]
    public float wallSafetyMargin = 0.4f;
    [Range(0.2f, 0.8f)]
    public float knockbackDetectionRadius = 0.35f;
    [Range(0.05f, 0.2f)]
    public float stepwiseValidationStepSize = 0.1f;

    // References
    private CreatureInteractionSystem mainSystem;
    private LayerMask tilemapLayerMask;
    private LayerMask creatureLayer;

    public void Initialize()
    {
        mainSystem = CreatureInteractionSystem.Instance;
        if (mainSystem == null)
        {
            Debug.LogError("[KnockbackValidator] CreatureInteractionSystem Instance nicht gefunden!");
            return;
        }

        tilemapLayerMask = mainSystem.TilemapLayerMask;
        creatureLayer = mainSystem.CreatureLayer;

        if (mainSystem.DebugEnabled)
            Debug.Log("[KnockbackValidator] Initialisiert");
    }

    /// <summary>
    /// Validiert die Knockback-Position (NavMesh, Kollisionen, Grenzen) - VERBESSERT gegen Wall-Clipping
    /// </summary>
    public Vector3 ValidateKnockbackPosition(Vector3 startPos, Vector3 targetPos)
    {
        Vector3 direction = (targetPos - startPos).normalized;
        float maxDistance = Vector3.Distance(startPos, targetPos);

        if (mainSystem.DebugEnabled)
        {
            Debug.Log($"[KnockbackValidation] Start: {startPos}, Target: {targetPos}, Direction: {direction}, MaxDist: {maxDistance:F2}m");
        }

        // MULTI-LAYERED COLLISION DETECTION gegen Wände

        // 1. SPHERECAST MIT MEHREREN RADIEN für bessere Detection
        float[] testRadii = {
            knockbackDetectionRadius * 0.6f,
            knockbackDetectionRadius * 0.8f,
            knockbackDetectionRadius,
            knockbackDetectionRadius * 1.2f
        }; // Dynamische Radien basierend auf Inspector-Einstellung

        float earliestHitDistance = maxDistance;
        RaycastHit bestHit = new RaycastHit();
        bool foundWallCollision = false;

        foreach (float radius in testRadii)
        {
            // Test mit verschiedenen Höhen-Offsets
            Vector3[] startOffsets = {
                Vector3.up * 0.1f,  // Standard
                Vector3.up * 0.3f,  // Etwas höher
                Vector3.up * 0.5f   // Noch höher (für größere Imps)
            };

            foreach (Vector3 offset in startOffsets)
            {
                Vector3 sphereStart = startPos + offset;

                if (Physics.SphereCast(sphereStart, radius, direction, out RaycastHit hit, maxDistance, tilemapLayerMask))
                {
                    if (hit.distance < earliestHitDistance)
                    {
                        earliestHitDistance = hit.distance;
                        bestHit = hit;
                        foundWallCollision = true;

                        if (mainSystem.DebugEnabled)
                        {
                            Debug.Log($"[KnockbackValidation] SphereCast Hit! Radius: {radius:F1}m, Distance: {hit.distance:F2}m, Object: {hit.collider.name}");
                        }
                    }
                }
            }
        }

        // 2. BACKUP: STANDARD RAYCAST falls SphereCast nichts findet
        if (!foundWallCollision)
        {
            if (Physics.Raycast(startPos + Vector3.up * 0.3f, direction, out RaycastHit rayHit, maxDistance, tilemapLayerMask))
            {
                earliestHitDistance = rayHit.distance;
                bestHit = rayHit;
                foundWallCollision = true;

                if (mainSystem.DebugEnabled)
                {
                    Debug.Log($"[KnockbackValidation] Backup Raycast Hit! Distance: {rayHit.distance:F2}m, Object: {rayHit.collider.name}");
                }
            }
        }

        // 3. FALLS COLLISION GEFUNDEN: Verkürze Distanz mit konfigurierbarem Sicherheitsabstand
        if (foundWallCollision)
        {
            // Konfigurierbare Sicherheitsmarge aus Inspector
            float safeDistance = Mathf.Max(0.05f, earliestHitDistance - wallSafetyMargin);

            targetPos = startPos + direction * safeDistance;

            if (mainSystem.DebugEnabled)
            {
                Debug.Log($"[KnockbackValidation] WAND-KOLLISION! Ursprüngliche Distanz: {maxDistance:F2}m, Hit bei: {earliestHitDistance:F2}m, " +
                         $"Safety Margin: {wallSafetyMargin:F2}m, Verkürzt auf: {safeDistance:F2}m");
            }
        }

        // 4. ADDITIONAL SAFETY: CheckSphere an der Zielposition mit konfigurierbarem Radius
        if (Physics.CheckSphere(targetPos, knockbackDetectionRadius, tilemapLayerMask))
        {
            // Zielposition ist IN einer Wand! Verkürze drastisch
            float emergencyDistance = maxDistance * 0.2f; // Nur 20% der ursprünglichen Distanz
            targetPos = startPos + direction * emergencyDistance;

            if (mainSystem.DebugEnabled)
            {
                Debug.Log($"[KnockbackValidation] EMERGENCY! Zielposition in Wand erkannt (Radius: {knockbackDetectionRadius:F2}m) - verkürze auf {emergencyDistance:F2}m");
            }

            // Falls immer noch in Wand, komplett abbrechen
            if (Physics.CheckSphere(targetPos, knockbackDetectionRadius, tilemapLayerMask))
            {
                targetPos = startPos; // Gar keine Bewegung
                if (mainSystem.DebugEnabled)
                {
                    Debug.Log($"[KnockbackValidation] ABBRUCH! Selbst verkürzte Position noch in Wand - Knockback komplett gestoppt");
                }
            }
        }

        // 5. STEPWISE VALIDATION: Teste Zwischenpositionen
        Vector3 validatedTarget = StepwiseValidatePosition(startPos, targetPos, direction);
        if (validatedTarget != targetPos)
        {
            targetPos = validatedTarget;
            if (mainSystem.DebugEnabled)
            {
                Debug.Log($"[KnockbackValidation] Stepwise Validation korrigierte Position zu: {validatedTarget}");
            }
        }

        // 6. NavMesh-Validation (erst nach Kollisions-Checks!)
        if (NavMesh.SamplePosition(targetPos, out NavMeshHit navHit, 2f, NavMesh.AllAreas))
        {
            targetPos = navHit.position;
        }
        else
        {
            // Falls kein NavMesh gefunden, reduziere die Distanz schrittweise
            float finalDistance = Vector3.Distance(startPos, targetPos);
            for (float distance = finalDistance * 0.8f; distance > 0.2f; distance -= 0.2f)
            {
                Vector3 testPos = startPos + direction * distance;
                if (NavMesh.SamplePosition(testPos, out navHit, 1f, NavMesh.AllAreas))
                {
                    targetPos = navHit.position;
                    break;
                }
            }
        }

        // 7. Zusätzliche Collision-Checks gegen andere Kreaturen
        if (Physics.CheckSphere(targetPos, 0.3f, creatureLayer))
        {
            float reducedDistance = Vector3.Distance(startPos, targetPos) * 0.6f;
            targetPos = startPos + direction * reducedDistance;

            if (mainSystem.DebugEnabled)
            {
                Debug.Log($"[KnockbackValidation] Kollision mit anderen Kreaturen - reduziere auf {reducedDistance:F2}m");
            }
        }

        // 8. FINALE SICHERHEITSPRÜFUNG: Mindestbewegung
        float finalDistance2 = Vector3.Distance(startPos, targetPos);
        if (finalDistance2 < 0.15f) // Erhöht von 0.2f auf 0.15f
        {
            targetPos = startPos; // Gar keine Bewegung wenn zu wenig Platz
            if (mainSystem.DebugEnabled)
            {
                Debug.Log($"[KnockbackValidation] Finale Bewegung zu klein ({finalDistance2:F2}m) - Knockback komplett abgebrochen");
            }
        }

        if (mainSystem.DebugEnabled)
        {
            Debug.Log($"[KnockbackValidation] FINAL: {startPos} → {targetPos} (Distanz: {Vector3.Distance(startPos, targetPos):F2}m)");
        }

        return targetPos;
    }

    /// <summary>
    /// NEUE METHODE: Stepwise Position Validation - testet kleine Schritte zur Zielposition
    /// </summary>
    Vector3 StepwiseValidatePosition(Vector3 startPos, Vector3 targetPos, Vector3 direction)
    {
        float totalDistance = Vector3.Distance(startPos, targetPos);
        float stepSize = stepwiseValidationStepSize; // Konfigurierbare Schrittgröße aus Inspector
        int maxSteps = Mathf.FloorToInt(totalDistance / stepSize);

        Vector3 lastValidPosition = startPos;

        for (int step = 1; step <= maxSteps; step++)
        {
            float currentDistance = step * stepSize;
            Vector3 testPosition = startPos + direction * currentDistance;

            // Teste ob diese Position frei ist (mit konfigurierbarem Radius)
            if (Physics.CheckSphere(testPosition, knockbackDetectionRadius, tilemapLayerMask))
            {
                // Kollision gefunden! Verwende letzte gültige Position
                if (mainSystem.DebugEnabled)
                {
                    Debug.Log($"[StepwiseValidation] Kollision bei Schritt {step} (Distanz: {currentDistance:F2}m, StepSize: {stepSize:F2}m, Radius: {knockbackDetectionRadius:F2}m) - verwende letzte gültige Position");
                }
                break;
            }
            else
            {
                // Position ist frei
                lastValidPosition = testPosition;
            }
        }

        return lastValidPosition;
    }

    /// <summary>
    /// Prüft ob eine Position gültig ist (keine Kollisionen)
    /// </summary>
    public bool IsPositionValid(Vector3 position)
    {
        // Prüfe auf Wand-Kollisionen
        if (Physics.CheckSphere(position, knockbackDetectionRadius, tilemapLayerMask))
        {
            return false;
        }

        // Prüfe auf NavMesh
        if (!NavMesh.SamplePosition(position, out NavMeshHit hit, 1f, NavMesh.AllAreas))
        {
            return false;
        }

        return true;
    }

    /// <summary>
    /// Findet die nächste gültige Position in der Nähe
    /// </summary>
    public Vector3 FindNearestValidPosition(Vector3 invalidPosition, float searchRadius = 2f)
    {
        // Teste verschiedene Richtungen
        for (int angle = 0; angle < 360; angle += 30)
        {
            Vector3 direction = new Vector3(
                Mathf.Cos(angle * Mathf.Deg2Rad),
                0,
                Mathf.Sin(angle * Mathf.Deg2Rad)
            );

            for (float radius = 0.5f; radius <= searchRadius; radius += 0.5f)
            {
                Vector3 testPos = invalidPosition + direction * radius;
                if (IsPositionValid(testPos))
                {
                    return testPos;
                }
            }
        }

        // Fallback: Ursprüngliche Position
        return invalidPosition;
    }

    /// <summary>
    /// Debug-Gizmos für Collision-Detection
    /// </summary>
    public void DrawValidationGizmos(Vector3 startPos, Vector3 targetPos, Vector3 validatedPos)
    {
        // Ursprüngliche Trajektorie
        Gizmos.color = Color.red;
        Gizmos.DrawLine(startPos, targetPos);
        Gizmos.DrawWireSphere(targetPos, 0.2f);

        // Validierte Trajektorie
        Gizmos.color = Color.green;
        Gizmos.DrawLine(startPos, validatedPos);
        Gizmos.DrawWireSphere(validatedPos, 0.15f);

        // Detection-Radius an der validierten Position
        Gizmos.color = new Color(0, 1, 0, 0.3f);
        Gizmos.DrawSphere(validatedPos, knockbackDetectionRadius);

        // Safety Margin Visualisierung
        Vector3 direction = (targetPos - startPos).normalized;
        Vector3 safetyPoint = startPos + direction * (Vector3.Distance(startPos, validatedPos) + wallSafetyMargin);

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(safetyPoint, 0.1f);
        Gizmos.DrawLine(validatedPos, safetyPoint);
    }

    /// <summary>
    /// Gizmos für die Inspector-Konfiguration
    /// </summary>
    void OnDrawGizmosSelected()
    {
        // Zeige Detection-Radius
        Gizmos.color = new Color(1, 0, 0, 0.2f);
        Gizmos.DrawSphere(transform.position, knockbackDetectionRadius);

        // Zeige Safety Margin
        Gizmos.color = new Color(1, 1, 0, 0.3f);
        Gizmos.DrawWireSphere(transform.position, wallSafetyMargin);

        // Zeige Stepwise Validation Steps
        Gizmos.color = Color.cyan;
        for (int i = 1; i <= 10; i++)
        {
            Vector3 stepPos = transform.position + Vector3.forward * (i * stepwiseValidationStepSize);
            Gizmos.DrawWireCube(stepPos, Vector3.one * 0.1f);
        }
    }
}
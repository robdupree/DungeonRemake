using UnityEngine;
using UnityEngine.AI;
using System.Collections;

/// <summary>
/// Verwaltet das Slapping von Kreaturen mit Knockback-Effekt
/// </summary>
public class CreatureSlapHandler : MonoBehaviour
{
    [Header("=== SLAP SETTINGS ===")]
    public float slapSpeedBoost = 2f;
    public float slapBoostDuration = 10f;

    [Header("=== SLAP KNOCKBACK ===")]
    [Range(0.5f, 5f)]
    public float slapKnockbackForce = 2f;
    [Range(0.1f, 1f)]
    public float slapKnockbackDuration = 0.3f;
    public bool knockbackFromCamera = true;

    // Private Variables
    private CreatureInteractionSystem mainSystem;
    private CursorController cursorController;
    private CreaturePickupHandler pickupHandler;
    private KnockbackValidator knockbackValidator;
    private Camera playerCamera;

    public void Initialize()
    {
        mainSystem = CreatureInteractionSystem.Instance;
        if (mainSystem == null)
        {
            Debug.LogError("[CreatureSlapHandler] CreatureInteractionSystem Instance nicht gefunden!");
            return;
        }

        cursorController = mainSystem.cursorController;
        pickupHandler = mainSystem.pickupHandler;
        knockbackValidator = mainSystem.knockbackValidator;
        playerCamera = mainSystem.PlayerCamera;

        if (mainSystem.DebugEnabled)
            Debug.Log("[CreatureSlapHandler] Initialisiert");
    }

    public void UpdateSystem()
    {
        HandleSlapInput();
    }

    void HandleSlapInput()
    {
        // Im Dig-Modus keine Slap-Interaktion
        if (cursorController.CurrentMode == CursorController.CursorMode.Dig)
            return;

        // Rechtsklick - Slap
        if (Input.GetMouseButtonDown(1) &&
            pickupHandler.HoveredCreature != null &&
            pickupHandler.HoveredCreature.canBeSlapped)
        {
            SlapCreature(pickupHandler.HoveredCreature);
        }
    }

    public void SlapCreature(CreatureInteractable creature)
    {
        if (!creature.canBeSlapped) return;

        if (mainSystem.DebugEnabled)
            Debug.Log($"[CreatureSlapHandler] Starte Slap für {creature.name}");

        cursorController.SetCursorState(CursorController.CursorState.Slap);

        // Berechne Rückstoß-Richtung
        Vector3 knockbackDirection = CalculateKnockbackDirection(creature.transform.position);

        // Prüfe vorab ob genug Platz für Knockback vorhanden ist
        Vector3 testTargetPos = creature.transform.position + knockbackDirection * slapKnockbackForce;
        Vector3 validatedPos = knockbackValidator.ValidateKnockbackPosition(creature.transform.position, testTargetPos);
        float actualKnockbackDistance = Vector3.Distance(creature.transform.position, validatedPos);

        // Slap mit Rückstoß (falls möglich)
        creature.OnSlapped(slapSpeedBoost, slapBoostDuration);
        creature.PlaySlapAnimation();

        if (actualKnockbackDistance > 0.2f)
        {
            // Starte Rückstoß-Animation
            StartCoroutine(PerformSlapKnockback(creature, knockbackDirection));

            if (mainSystem.DebugEnabled)
                Debug.Log($"Kreatur geslapped: {creature.name} - Speed Boost: {slapSpeedBoost}x für {slapBoostDuration}s + Knockback ({actualKnockbackDistance:F2}m)");
        }
        else
        {
            // Kein Platz für Knockback - nur Slap-Effekt
            if (mainSystem.DebugEnabled)
                Debug.Log($"Kreatur geslapped: {creature.name} - Speed Boost: {slapSpeedBoost}x für {slapBoostDuration}s (Knockback blockiert durch Hindernis)");
        }

        // Event triggern
        CreatureInteractionSystem.TriggerCreatureSlapped(creature, knockbackDirection);
    }

    /// <summary>
    /// Berechnet die Rückstoß-Richtung basierend auf Kamera oder Hand-Position
    /// </summary>
    Vector3 CalculateKnockbackDirection(Vector3 creaturePosition)
    {
        Vector3 direction;

        if (knockbackFromCamera && playerCamera != null)
        {
            // Für Vogelperspektive: Projiziere Kamera-Position auf gleiche Y-Höhe wie Kreatur
            Vector3 cameraPositionFlat = playerCamera.transform.position;
            cameraPositionFlat.y = creaturePosition.y; // Gleiche Höhe!

            // Richtung von (projizierter) Kamera weg
            direction = (creaturePosition - cameraPositionFlat).normalized;

            // Falls die Richtung zu klein ist (Kamera direkt über Kreatur)
            if (direction.magnitude < 0.1f)
            {
                // Fallback: Verwende Kamera-Forward-Richtung (bereits horizontal)
                direction = playerCamera.transform.forward;
                direction.y = 0; // Sicherheitshalber Y entfernen
                direction = direction.normalized;
            }
        }
        else if (cursorController.CursorObject != null)
        {
            // Richtung von Hand weg (horizontal)
            Vector3 handPositionFlat = cursorController.CursorObject.transform.position;
            handPositionFlat.y = creaturePosition.y; // Gleiche Höhe!

            direction = (creaturePosition - handPositionFlat).normalized;

            if (direction.magnitude < 0.1f)
            {
                // Fallback: Zufällige horizontale Richtung
                direction = new Vector3(Random.Range(-1f, 1f), 0, Random.Range(-1f, 1f)).normalized;
            }
        }
        else
        {
            // Fallback: Horizontale Richtung basierend auf Kamera-Blick
            direction = playerCamera.transform.forward;
            direction.y = 0;
            direction = direction.normalized;
        }

        // WICHTIG: Stelle sicher dass Y = 0 ist
        direction.y = 0;

        // Validierung: Falls direction immer noch zu klein, verwende Fallback
        if (direction.magnitude < 0.1f)
        {
            direction = Vector3.forward; // Fallback-Richtung
        }

        direction = direction.normalized;

        // Debug für Vogelperspektive
        if (mainSystem.DebugEnabled)
        {
            Debug.Log($"[Knockback] Kreatur: {creaturePosition}, Kamera: {playerCamera.transform.position}, Richtung: {direction}");
        }

        return direction;
    }

    /// <summary>
    /// Führt den Rückstoß-Effekt aus - OHNE try-catch um yield-Probleme zu vermeiden
    /// </summary>
    IEnumerator PerformSlapKnockback(CreatureInteractable creature, Vector3 knockbackDirection)
    {
        if (creature == null) yield break;

        Vector3 startPosition = creature.transform.position;
        Vector3 targetPosition = startPosition + knockbackDirection * slapKnockbackForce;

        // Prüfe ob die Zielposition gültig ist (NavMesh, Kollisionen, etc.)
        targetPosition = knockbackValidator.ValidateKnockbackPosition(startPosition, targetPosition);

        float elapsedTime = 0f;

        // Disable NavMeshAgent während Knockback (falls vorhanden)
        var navAgent = creature.GetComponent<NavMeshAgent>();
        bool hadNavAgent = navAgent != null && navAgent.enabled && navAgent.isOnNavMesh;

        if (hadNavAgent)
        {
            navAgent.isStopped = true;  // Stoppe Agent aber deaktiviere ihn nicht
            if (mainSystem.DebugEnabled)
                Debug.Log($"[SlapKnockback] NavMeshAgent gestoppt für {creature.name}");
        }

        if (mainSystem.DebugEnabled)
            Debug.Log($"[SlapKnockback] {creature.name} wird von {startPosition} zu {targetPosition} geschoben (Distanz: {Vector3.Distance(startPosition, targetPosition):F2}m)");

        // Smooth Knockback-Animation
        while (elapsedTime < slapKnockbackDuration)
        {
            elapsedTime += Time.deltaTime;
            float progress = elapsedTime / slapKnockbackDuration;

            // Easing: Schnell am Anfang, langsam am Ende
            float easedProgress = 1f - Mathf.Pow(1f - progress, 3f);

            Vector3 currentPosition = Vector3.Lerp(startPosition, targetPosition, easedProgress);
            creature.transform.position = currentPosition;

            yield return null;
        }

        // Finale Position setzen
        creature.transform.position = targetPosition;

        // NavMeshAgent korrekt reaktivieren - OHNE try-catch
        if (hadNavAgent && navAgent != null)
        {
            // Warte mehrere Frames für Position-Stabilisierung
            yield return new WaitForEndOfFrame();
            yield return new WaitForEndOfFrame();

            // Stelle sicher dass die finale Position auf NavMesh ist
            if (!NavMesh.SamplePosition(targetPosition, out NavMeshHit navHit, 1f, NavMesh.AllAreas))
            {
                if (mainSystem.DebugEnabled)
                    Debug.LogWarning($"[SlapKnockback] Zielposition {targetPosition} nicht auf NavMesh! Repositioniere...");

                // Versuche nahegelegene NavMesh-Position zu finden
                if (NavMesh.SamplePosition(startPosition, out navHit, 3f, NavMesh.AllAreas))
                {
                    targetPosition = navHit.position;
                    creature.transform.position = targetPosition;
                }
                else
                {
                    Debug.LogError($"[SlapKnockback] Konnte keine gültige NavMesh-Position für {creature.name} finden!");
                    targetPosition = startPosition; // Zurück zur Startposition
                    creature.transform.position = targetPosition;
                }
            }

            // Prüfe NavMeshAgent-Status vor Reaktivierung
            if (navAgent.enabled && navAgent.gameObject.activeInHierarchy)
            {
                // Robuste NavMeshAgent-Reaktivierung ohne try-catch
                bool warpSuccess = SafeWarpNavMeshAgent(navAgent, targetPosition);

                if (warpSuccess)
                {
                    yield return new WaitForEndOfFrame();

                    // Nur reaktivieren wenn Agent korrekt auf NavMesh ist
                    if (navAgent.isOnNavMesh)
                    {
                        navAgent.isStopped = false;
                        SafeSetDestination(navAgent, targetPosition);
                        if (mainSystem.DebugEnabled)
                            Debug.Log($"[SlapKnockback] NavMeshAgent erfolgreich reaktiviert für {creature.name}");
                    }
                    else
                    {
                        if (mainSystem.DebugEnabled)
                            Debug.LogWarning($"[SlapKnockback] NavMeshAgent nicht auf NavMesh nach Warp für {creature.name}");
                    }
                }
                else
                {
                    Debug.LogError($"[SlapKnockback] Warp fehlgeschlagen für {creature.name}");
                }
            }
            else
            {
                if (mainSystem.DebugEnabled)
                    Debug.LogWarning($"[SlapKnockback] NavMeshAgent nicht verfügbar für {creature.name}");
            }
        }

        if (mainSystem.DebugEnabled)
            Debug.Log($"[SlapKnockback] {creature.name} Knockback abgeschlossen");
    }

    /// <summary>
    /// Sichere NavMeshAgent.Warp() Methode ohne Exceptions
    /// </summary>
    bool SafeWarpNavMeshAgent(NavMeshAgent agent, Vector3 position)
    {
        if (agent == null || !agent.enabled || !agent.gameObject.activeInHierarchy)
            return false;

        // Einfacher Warp ohne Exception-Handling
        agent.Warp(position);
        return true;
    }

    /// <summary>
    /// Sichere NavMeshAgent.SetDestination() Methode ohne Exceptions
    /// </summary>
    bool SafeSetDestination(NavMeshAgent agent, Vector3 destination)
    {
        if (agent == null || !agent.enabled || !agent.isOnNavMesh)
            return false;

        // Einfaches SetDestination ohne Exception-Handling
        agent.SetDestination(destination);
        return true;
    }

    public void DrawGizmos()
    {
        // Knockback-Richtung visualisieren wenn Kreatur gehovered wird
        if (pickupHandler.HoveredCreature != null && pickupHandler.HoveredCreature.canBeSlapped)
        {
            Vector3 creaturePos = pickupHandler.HoveredCreature.transform.position;
            Vector3 knockbackDir = CalculateKnockbackDirection(creaturePos);
            Vector3 knockbackEnd = creaturePos + knockbackDir * slapKnockbackForce;

            // Zeichne Knockback-Richtung
            Gizmos.color = new Color(1f, 0.5f, 0f); // Orange
            Gizmos.DrawRay(creaturePos, knockbackDir * slapKnockbackForce);

            // Zeichne Knockback-Ziel
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(knockbackEnd, 0.3f);

            // Validierte Position anzeigen
            Vector3 validatedPos = knockbackValidator.ValidateKnockbackPosition(creaturePos, knockbackEnd);
            if (Vector3.Distance(knockbackEnd, validatedPos) > 0.1f)
            {
                Gizmos.color = Color.green;
                Gizmos.DrawWireSphere(validatedPos, 0.25f);
                Gizmos.DrawLine(knockbackEnd, validatedPos);
            }
        }
    }
}
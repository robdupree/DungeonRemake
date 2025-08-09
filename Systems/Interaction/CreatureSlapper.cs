using UnityEngine;
using DK;
using System.Collections;

/// <summary>
/// Dungeon Keeper Style Creature Slapping System
/// Integriert mit AdaptiveCursorSystem und SimpleImpPickup
/// Rechtsklick zum Schlagen, verschiedene Effekte basierend auf Kreatur-Typ
/// </summary>
public class CreatureSlapper : MonoBehaviour
{
    [Header("🎯 SLAP DETECTION")]
    [Tooltip("Kamera für Raycast")]
    public Camera playerCamera;

    [Tooltip("Layer für Kreaturen-Detection")]
    public LayerMask creatureLayerMask = -1;

    [Space(5)]
    [Header("📊 Range wird automatisch vom AdaptiveCursorSystem übernommen:")]
    [Tooltip("- Master Hand Cursor Range (erweiterte Reichweite)\n- Priority Radius (höchste Priorität)")]
    public bool showRangeInfo = true;

    [Header("🎯 SLAP EFFECTS")]
    [Tooltip("🔧 DIREKTE Knockback-Distanz in Metern (Hauptparameter)")]
    [Range(0f, 10f)]
    public float directKnockbackDistance = 3f;

    [Tooltip("Geschwindigkeits-Boost beim Schlagen")]
    [Range(1.1f, 3f)]
    public float speedBoostMultiplier = 1.5f;

    [Tooltip("Dauer des Speed-Boosts in Sekunden")]
    [Range(1f, 10f)]
    public float speedBoostDuration = 5f;

    [Header("🎯 VISUAL EFFECTS")]
    [Tooltip("Partikel-Effekt beim Schlagen")]
    public GameObject slapParticlesPrefab;

    [Tooltip("Prefab für Slap-Impact (Stern-Effekt, etc.)")]
    public GameObject slapImpactPrefab;

    [Tooltip("Farbe für Damage-Numbers")]
    public Color damageNumberColor = Color.red;

    [Header("🎯 AUDIO")]
    [Tooltip("Sound beim Schlagen")]
    public AudioClip slapSound;

    [Tooltip("AudioSource für Slap-Sounds")]
    public AudioSource audioSource;

    [Tooltip("Lautstärke der Slap-Sounds")]
    [Range(0f, 1f)]
    public float slapVolume = 0.7f;

    [Header("🎯 INTEGRATION")]
    [Tooltip("AdaptiveCursorSystem für Range-Settings")]
    public AdaptiveCursorSystem adaptiveCursor;

    [Tooltip("SimpleImpPickup für Interaktion mit Pickup-System")]
    public SimpleImpPickup pickupSystem;

    [Header("🎯 SLAP TYPES")]
    [Tooltip("Standard Slap für normale Imps")]
    public SlapType standardSlap = new SlapType("Standard Slap", 1.5f, 5f, 2f, 1f);

    [Tooltip("Stärkerer Slap für faule Imps")]
    public SlapType motivationalSlap = new SlapType("Motivational Slap", 2f, 8f, 4f, 1.5f);

    [Tooltip("Sanfter Slap für beschäftigte Imps")]
    public SlapType gentleSlap = new SlapType("Gentle Slap", 1.2f, 3f, 1f, 0.5f);

    [Header("🔧 DEBUG")]
    public bool enableDebugLogs = false;
    [Tooltip("Zeige AdaptiveCursorSystem Ranges als Debug-Gizmos")]
    public bool showAdaptiveRanges = false;

    // Private Variables
    private bool canSlap = true;
    private float lastSlapTime = 0f;
    private const float SLAP_COOLDOWN = 0.2f; // Verhindert Spam

    void Start()
    {
        // Auto-finde Komponenten falls nicht zugewiesen
        if (playerCamera == null)
            playerCamera = Camera.main;

        if (adaptiveCursor == null)
            adaptiveCursor = AdaptiveCursorSystem.Instance;

        if (pickupSystem == null)
            pickupSystem = FindObjectOfType<SimpleImpPickup>();

        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        // Fallback AudioSource erstellen
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.volume = slapVolume;
        }

        Debug.Log("✅ CreatureSlapper initialisiert!");
    }

    void Update()
    {
        // 🔧 GEÄNDERT: Slap mit Rechtsklick (aber nur wenn keine Kreatur gehalten wird)
        if (Input.GetMouseButtonDown(1) && canSlap) // Rechtsklick
        {
            // 🔧 WICHTIG: Nur Slap wenn KEINE Kreatur gehalten wird
            if (pickupSystem != null && pickupSystem.IsHoldingCreature)
            {
                if (enableDebugLogs)
                    Debug.Log("🚫 Slap blockiert - Kreatur wird gerade gehalten (Drop hat Priorität)!");
                return; // Pickup-System hat Priorität für Rechtsklick
            }

            TrySlap();
        }

        // Cooldown Management
        if (!canSlap && Time.time - lastSlapTime > SLAP_COOLDOWN)
        {
            canSlap = true;
        }
    }

    /// <summary>
    /// Versucht eine Kreatur zu schlagen
    /// </summary>
    void TrySlap()
    {
        if (playerCamera == null) return;

        // 🔧 WICHTIG: Prüfe ob über Tiles → blockiere Slap
        if (IsOverSelectableTile())
        {
            if (enableDebugLogs)
                Debug.Log("🚫 Slap blockiert - Cursor über selektierbaren Tiles!");
            return;
        }

        // 🔧 WICHTIG: Prüfe ob Kreatur gerade gehalten wird → blockiere Slap
        if (pickupSystem != null && pickupSystem.IsHoldingCreature)
        {
            if (enableDebugLogs)
                Debug.Log("🚫 Slap blockiert - Kreatur wird gerade gehalten!");
            return;
        }

        Ray ray = playerCamera.ScreenPointToRay(Input.mousePosition);
        CreatureInteractable targetCreature = FindBestCreatureForSlap(ray);

        if (targetCreature != null)
        {
            PerformSlap(targetCreature);
        }
        else
        {
            // Leerer Slap für Feedback
            PerformEmptySlap();
        }
    }

    /// <summary>
    /// Findet die beste Kreatur zum Schlagen (nutzt AdaptiveCursorSystem Ranges)
    /// </summary>
    CreatureInteractable FindBestCreatureForSlap(Ray ray)
    {
        // 🔧 NEUE LOGIK: Verwende AdaptiveCursorSystem Ranges direkt
        float slapRange = adaptiveCursor != null ? adaptiveCursor.HandCursorRange : 5f;
        float priorityRadius = adaptiveCursor != null ? adaptiveCursor.PriorityRadius : 2f;

        if (enableDebugLogs)
            Debug.Log($"🎯 SLAP RANGE: HandCursorRange={slapRange:F1}m, PriorityRadius={priorityRadius:F1}m (vom AdaptiveCursorSystem)");

        // 1. Direkter Raycast (höchste Priorität) - verwende Priority Radius für Präzision
        RaycastHit[] hits = Physics.RaycastAll(ray, priorityRadius, creatureLayerMask);

        foreach (var hit in hits)
        {
            var creature = hit.collider.GetComponent<CreatureInteractable>();
            if (creature != null && creature.CanBeSlapped())
            {
                if (enableDebugLogs)
                    Debug.Log($"🎯 Direkter Slap-Treffer: {creature.name} (Distanz: {hit.distance:F1}m)");
                return creature;
            }
        }

        // 2. Bereich-Suche an Mausposition (gleiche Logik wie AdaptiveCursorSystem)
        Vector3 mouseWorldPos = GetMouseWorldPosition();
        if (mouseWorldPos == Vector3.zero) return null;

        // 2a. Priority-Radius (höchste Priorität)
        Collider[] nearbyCreatures = Physics.OverlapSphere(mouseWorldPos, priorityRadius, creatureLayerMask);
        CreatureInteractable closestCreature = null;
        float closestDistance = float.MaxValue;

        foreach (var collider in nearbyCreatures)
        {
            var creature = collider.GetComponent<CreatureInteractable>();
            if (creature != null && creature.CanBeSlapped())
            {
                float distance = Vector3.Distance(mouseWorldPos, creature.transform.position);
                if (distance < closestDistance)
                {
                    closestDistance = distance;
                    closestCreature = creature;
                }
            }
        }

        if (closestCreature != null)
        {
            if (enableDebugLogs)
                Debug.Log($"🎯 Priority-Radius Slap-Treffer: {closestCreature.name} (Distanz: {closestDistance:F1}m)");
            return closestCreature;
        }

        // 2b. Erweiterte Reichweite (Hand Cursor Range)
        Collider[] extendedCreatures = Physics.OverlapSphere(mouseWorldPos, slapRange, creatureLayerMask);

        foreach (var collider in extendedCreatures)
        {
            var creature = collider.GetComponent<CreatureInteractable>();
            if (creature != null && creature.CanBeSlapped())
            {
                float distance = Vector3.Distance(mouseWorldPos, creature.transform.position);
                if (enableDebugLogs)
                    Debug.Log($"🎯 Extended-Range Slap-Treffer: {creature.name} (Distanz: {distance:F1}m)");
                return creature;
            }
        }

        if (enableDebugLogs)
            Debug.Log($"🎯 Kein Slap-Ziel gefunden in Range {slapRange:F1}m");

        return null;
    }

    /// <summary>
    /// Führt den Slap auf eine Kreatur aus
    /// </summary>
    void PerformSlap(CreatureInteractable creature)
    {
        if (creature == null) return;

        // Slap-Cooldown setzen
        canSlap = false;
        lastSlapTime = Time.time;

        // Bestimme Slap-Typ basierend auf Kreatur-Status
        SlapType slapToUse = DetermineSlapType(creature);

        if (enableDebugLogs)
            Debug.Log($"🎯 SLAP! {creature.name} mit {slapToUse.name}");

        // 🔧 NEUE FUNKTION: Triggere Hand-Cursor Slap-Animation
        TriggerHandCursorSlapAnimation();

        // Visual Effects
        PlaySlapVisualEffects(creature.transform.position);

        // Audio
        PlaySlapAudio();

        // Kreatur-spezifische Animation
        creature.PlaySlapAnimation();

        // Apply Slap Effects
        ApplySlapEffects(creature, slapToUse);

        // Knockback Effect
        ApplyKnockback(creature, slapToUse);

        // Damage Numbers (optional)
        ShowDamageNumbers(creature.transform.position, slapToUse);
    }

    /// <summary>
    /// Bestimmt welcher Slap-Typ verwendet werden soll
    /// </summary>
    SlapType DetermineSlapType(CreatureInteractable creature)
    {
        var unitAI = creature.GetComponent<UnitAI>();

        if (unitAI == null)
        {
            Debug.Log($"🎯 SLAP-TYPE DEBUG: Verwende Standard Slap (kein UnitAI) - Force: {standardSlap.knockbackForce}");
            return standardSlap;
        }

        // Prüfe Kreatur-Status
        bool isIdle = unitAI.IsAvailable();
        bool isWorking = !isIdle;

        // Faule Imps bekommen motivationalen Slap
        if (isIdle)
        {
            Debug.Log($"🎯 SLAP-TYPE DEBUG: Verwende Motivational Slap (idle) - Force: {motivationalSlap.knockbackForce}");
            return motivationalSlap;
        }
        // Arbeitende Imps bekommen sanften Slap
        else if (isWorking)
        {
            Debug.Log($"🎯 SLAP-TYPE DEBUG: Verwende Gentle Slap (working) - Force: {gentleSlap.knockbackForce}");
            return gentleSlap;
        }

        Debug.Log($"🎯 SLAP-TYPE DEBUG: Verwende Standard Slap (fallback) - Force: {standardSlap.knockbackForce}");
        return standardSlap;
    }

    /// <summary>
    /// Wendet Slap-Effekte auf die Kreatur an
    /// </summary>
    void ApplySlapEffects(CreatureInteractable creature, SlapType slapType)
    {
        // 🔧 VEREINFACHT: Verwende direkte Parameter statt SlapType
        creature.OnSlapped(speedBoostMultiplier, speedBoostDuration);

        // Zusätzliche Effekte basierend auf UnitAI
        var unitAI = creature.GetComponent<UnitAI>();
        if (unitAI != null)
        {
            // Faule Imps: Vergebe Task (nur bei idle Imps)
            if (unitAI.IsAvailable())
            {
                TriggerTaskAssignment(unitAI);
            }
        }
    }

    /// <summary>
    /// Triggert Task-Zuweisung für faule Imps
    /// </summary>
    void TriggerTaskAssignment(UnitAI unitAI)
    {
        var taskAssigner = FindObjectOfType<TaskAssigner>();
        if (taskAssigner != null)
        {
            taskAssigner.TriggerImmediateAssignment();

            if (enableDebugLogs)
                Debug.Log($"🎯 Task-Assignment getriggert für {unitAI.name}");
        }
    }

    /// <summary>
    /// Wendet Knockback-Effekt an
    /// </summary>
    void ApplyKnockback(CreatureInteractable creature, SlapType slapType)
    {
        // 🔧 VEREINFACHT: Verwende direkten Parameter statt SlapType
        float actualKnockbackDistance = directKnockbackDistance;

        // Early exit wenn keine Bewegung gewünscht
        if (actualKnockbackDistance <= 0f)
        {
            Debug.Log($"🎯 KNOCKBACK ÜBERSPRUNGEN: directKnockbackDistance = {actualKnockbackDistance}");
            return;
        }

        // 🔧 DEBUG: Zeige die tatsächlich verwendeten Werte
        Debug.Log($"🎯 KNOCKBACK STARTS: directKnockbackDistance = {actualKnockbackDistance}m");

        // 🔧 KORRIGIERT: Berechne Knockback-Richtung von Kamera weg
        Vector3 cameraPosition = playerCamera.transform.position;
        Vector3 creaturePosition = creature.transform.position;

        // Richtung von Kamera zur Kreatur (horizontal)
        Vector3 knockbackDirection = (creaturePosition - cameraPosition).normalized;
        knockbackDirection.y = 0; // Nur horizontaler Knockback

        Debug.Log($"🎯 Knockback-Richtung: {knockbackDirection} (von Kamera {cameraPosition} zu Kreatur {creaturePosition})");

        // 🔧 VEREINFACHTE BEWEGUNG: Direkte Coroutine mit einfachen Parametern
        StartCoroutine(SimpleKnockbackCoroutine(creature, knockbackDirection, actualKnockbackDistance));
    }

    /// <summary>
    /// 🔧 KOMPLETT NEUE METHODE: Einfache, direkte Knockback-Bewegung
    /// </summary>
    System.Collections.IEnumerator SimpleKnockbackCoroutine(CreatureInteractable creature, Vector3 direction, float knockbackDistance)
    {
        var navAgent = creature.GetComponent<UnityEngine.AI.NavMeshAgent>();
        var rigidbody = creature.GetComponent<Rigidbody>();
        var unitAI = creature.GetComponent<UnitAI>();

        // Speichere ursprüngliche Zustände
        bool originalNavEnabled = navAgent != null ? navAgent.enabled : false;
        bool originalRigidbodyKinematic = rigidbody != null ? rigidbody.isKinematic : true;
        bool originalUnitAIEnabled = unitAI != null ? unitAI.enabled : false;

        Vector3 startPosition = creature.transform.position;

        // 🔧 DIREKTE BERECHNUNG: Ziel-Position basiert DIREKT auf dem Parameter
        Vector3 targetPosition = startPosition + direction * knockbackDistance;

        Debug.Log($"🎯 SIMPLE KNOCKBACK: Start {startPosition} → Ziel {targetPosition} (Distanz soll: {knockbackDistance}m, tatsächlich: {Vector3.Distance(startPosition, targetPosition):F1}m)");

        // Versuche NavMesh-Position zu finden, aber mit Fallbacks
        Vector3 finalTargetPosition = targetPosition;
        bool foundValidPosition = false;

        // Versuche exakte Position
        if (UnityEngine.AI.NavMesh.SamplePosition(targetPosition, out UnityEngine.AI.NavMeshHit hit, 1f, UnityEngine.AI.NavMesh.AllAreas))
        {
            finalTargetPosition = hit.position;
            foundValidPosition = true;
            Debug.Log($"🎯 NavMesh gefunden: {finalTargetPosition}");
        }
        else
        {
            // Wenn keine NavMesh-Position gefunden, verwende Ziel trotzdem (für Test)
            finalTargetPosition = targetPosition;
            Debug.LogWarning($"🎯 KEIN NavMesh gefunden, verwende trotzdem Ziel: {finalTargetPosition}");
        }

        float actualDistance = Vector3.Distance(startPosition, finalTargetPosition);
        Debug.Log($"🎯 FINALE DISTANZ: {actualDistance:F1}m");

        // PHASE 1: Deaktiviere AI-Komponenten
        if (navAgent != null) navAgent.enabled = false;
        if (unitAI != null) unitAI.enabled = false;
        if (rigidbody != null) rigidbody.isKinematic = true;

        // PHASE 2: Bewegung über feste Zeit (0.4s)
        float knockbackDuration = 0.4f; // Feste Zeit für Konsistenz
        float elapsed = 0f;

        while (elapsed < knockbackDuration)
        {
            elapsed += Time.deltaTime;
            float progress = elapsed / knockbackDuration;

            // Einfache Lerp-Bewegung
            creature.transform.position = Vector3.Lerp(startPosition, finalTargetPosition, progress);

            yield return null;
        }

        // Finale Position setzen
        creature.transform.position = finalTargetPosition;

        Debug.Log($"🎯 BEWEGUNG FERTIG: Kreatur bei {creature.transform.position}, bewegt um {Vector3.Distance(startPosition, creature.transform.position):F1}m");

        // PHASE 3: Kurze Pause
        yield return new WaitForSeconds(0.2f);

        // PHASE 4: Komponenten reaktivieren
        if (navAgent != null && originalNavEnabled)
        {
            navAgent.enabled = true;
            yield return null;

            if (navAgent.isOnNavMesh)
            {
                Debug.Log($"🎯 NavMeshAgent reaktiviert erfolgreich");
            }
            else
            {
                Debug.LogWarning($"⚠️ NavMeshAgent NICHT auf NavMesh!");
            }
        }

        if (rigidbody != null) rigidbody.isKinematic = originalRigidbodyKinematic;
        if (unitAI != null && originalUnitAIEnabled) unitAI.enabled = true;

        Debug.Log($"✅ Simple Knockback abgeschlossen");
    }

    /// <summary>
    /// Führt leeren Slap aus (für Feedback)
    /// </summary>
    void PerformEmptySlap()
    {
        canSlap = false;
        lastSlapTime = Time.time;

        // 🔧 NEUE FUNKTION: Triggere Hand-Cursor Slap-Animation auch bei leerem Slap
        TriggerHandCursorSlapAnimation();

        Vector3 mouseWorldPos = GetMouseWorldPosition();
        if (mouseWorldPos != Vector3.zero)
        {
            // Visual Effect an Mausposition
            PlaySlapVisualEffects(mouseWorldPos);

            // Schwächerer Sound
            if (audioSource != null && slapSound != null)
            {
                audioSource.pitch = 0.8f;
                audioSource.PlayOneShot(slapSound, slapVolume * 0.5f);
                audioSource.pitch = 1f;
            }
        }

        if (enableDebugLogs)
            Debug.Log("🎯 Leerer Slap ausgeführt");
    }

    /// <summary>
    /// 🔧 NEUE METHODE: Triggert Slap-Animation am Hand-Cursor
    /// </summary>
    void TriggerHandCursorSlapAnimation()
    {
        if (adaptiveCursor == null)
        {
            if (enableDebugLogs)
                Debug.LogWarning("🚫 AdaptiveCursor nicht verfügbar für Hand-Cursor Slap-Animation");
            return;
        }

        GameObject handCursor = adaptiveCursor.GetHandCursor();
        if (handCursor == null)
        {
            if (enableDebugLogs)
                Debug.LogWarning("🚫 Hand-Cursor nicht gefunden für Slap-Animation");
            return;
        }

        // Suche alle Animators (auch in Children)
        Animator[] animators = handCursor.GetComponentsInChildren<Animator>();

        if (animators.Length == 0)
        {
            if (enableDebugLogs)
                Debug.LogWarning($"🚫 Kein Animator gefunden in {handCursor.name} für Slap-Animation");
            return;
        }

        // Versuche SlapTrigger zu setzen
        bool animationTriggered = false;

        foreach (var animator in animators)
        {
            if (animator == null) continue;

            // Versuche verschiedene Slap-Parameter Namen
            string[] slapTriggerNames = { "SlapTrigger", "Slap", "Strike", "Hit", "Attack" };

            foreach (string triggerName in slapTriggerNames)
            {
                try
                {
                    if (HasParameter(animator, triggerName, AnimatorControllerParameterType.Trigger))
                    {
                        animator.SetTrigger(triggerName);
                        animationTriggered = true;

                        if (enableDebugLogs)
                            Debug.Log($"✅ Hand-Cursor Slap-Animation getriggert: {triggerName} auf {animator.name}");
                        break;
                    }
                }
                catch (System.Exception e)
                {
                    if (enableDebugLogs)
                        Debug.LogWarning($"⚠️ Slap-Trigger {triggerName} fehlgeschlagen: {e.Message}");
                }
            }

            if (animationTriggered)
                break; // Erfolgreich getriggert, beende Schleife
        }

        if (!animationTriggered && enableDebugLogs)
        {
            Debug.LogWarning($"🚫 Keine Slap-Trigger gefunden in {animators.Length} Hand-Cursor Animators");

            // Debug: Zeige verfügbare Parameter
            foreach (var animator in animators)
            {
                Debug.Log($"📋 Verfügbare Parameter in {animator.name}:");
                foreach (var param in animator.parameters)
                {
                    Debug.Log($"   - {param.name} ({param.type})");
                }
            }
        }
    }

    /// <summary>
    /// Hilfsmethode: Prüft ob Animator einen Parameter hat
    /// </summary>
    bool HasParameter(Animator animator, string paramName, AnimatorControllerParameterType paramType)
    {
        foreach (var param in animator.parameters)
        {
            if (param.name == paramName && param.type == paramType)
                return true;
        }
        return false;
    }

    /// <summary>
    /// Spielt Visual Effects für Slap ab
    /// </summary>
    void PlaySlapVisualEffects(Vector3 position)
    {
        // Partikel-Effekt
        if (slapParticlesPrefab != null)
        {
            var particles = Instantiate(slapParticlesPrefab, position + Vector3.up * 0.5f, Quaternion.identity);
            Destroy(particles, 2f);
        }

        // Impact-Effekt
        if (slapImpactPrefab != null)
        {
            var impact = Instantiate(slapImpactPrefab, position + Vector3.up * 1f, Quaternion.identity);
            Destroy(impact, 1f);
        }
    }

    /// <summary>
    /// Spielt Slap-Audio ab
    /// </summary>
    void PlaySlapAudio()
    {
        if (audioSource != null && slapSound != null)
        {
            // Leichte Pitch-Variation für mehr Dynamik
            audioSource.pitch = Random.Range(0.9f, 1.1f);
            audioSource.PlayOneShot(slapSound, slapVolume);
            audioSource.pitch = 1f;
        }
    }

    /// <summary>
    /// Zeigt Damage Numbers an
    /// </summary>
    void ShowDamageNumbers(Vector3 position, SlapType slapType)
    {
        // Hier könntest du ein Damage-Number-System integrieren
        // Für jetzt nur Debug-Log
        if (enableDebugLogs)
            Debug.Log($"💥 {slapType.name} @ {position}");
    }

    /// <summary>
    /// Prüft ob Cursor über selektierbaren Tiles ist (nutzt AdaptiveCursorSystem)
    /// </summary>
    bool IsOverSelectableTile()
    {
        if (adaptiveCursor != null)
        {
            return adaptiveCursor.GetCurrentCursorType() == AdaptiveCursorSystem.CursorType.Pickaxe;
        }
        return false;
    }

    /// <summary>
    /// Berechnet Maus-Weltposition
    /// </summary>
    Vector3 GetMouseWorldPosition()
    {
        if (playerCamera == null) return Vector3.zero;

        Ray ray = playerCamera.ScreenPointToRay(Input.mousePosition);
        Plane groundPlane = new Plane(Vector3.up, Vector3.zero);

        if (groundPlane.Raycast(ray, out float distance))
        {
            return ray.GetPoint(distance);
        }
        return Vector3.zero;
    }

    /// <summary>
    /// Debug Gizmos (zeigt AdaptiveCursorSystem Ranges)
    /// </summary>
    void OnDrawGizmosSelected()
    {
        if (!showAdaptiveRanges || playerCamera == null || adaptiveCursor == null) return;

        Vector3 mouseWorldPos = GetMouseWorldPosition();
        if (mouseWorldPos == Vector3.zero) return;

        // Zeige AdaptiveCursorSystem Ranges (identisch mit SimpleImpPickup)
        float handCursorRange = adaptiveCursor.HandCursorRange;
        float priorityRadius = adaptiveCursor.PriorityRadius;

        // Priority Radius (höchste Priorität - grün)
        Gizmos.color = new Color(0, 1, 0, 0.3f);
        Gizmos.DrawSphere(mouseWorldPos, priorityRadius);

        // Hand Cursor Range (erweiterte Reichweite - gelb)  
        Gizmos.color = new Color(1, 1, 0, 0.2f);
        Gizmos.DrawSphere(mouseWorldPos, handCursorRange);

        // Zeige Slap-Status
        Gizmos.color = canSlap ? Color.green : Color.red;
        Gizmos.DrawWireSphere(mouseWorldPos, 0.2f);

#if UNITY_EDITOR
        // Zeige Range-Info
        string rangeInfo = $"🎯 SLAP RANGES (von AdaptiveCursor):\n" +
                          $"Priority Radius: {priorityRadius:F1}m\n" +
                          $"Hand Cursor Range: {handCursorRange:F1}m\n" +
                          $"Slap Ready: {(canSlap ? "✅" : "❌")}\n" +
                          $"Over Tile: {(IsOverSelectableTile() ? "🚫" : "✅")}";

        UnityEditor.Handles.Label(mouseWorldPos + Vector3.up * 2f, rangeInfo);

        // Zeige Cooldown
        if (!canSlap)
        {
            float remaining = SLAP_COOLDOWN - (Time.time - lastSlapTime);
            UnityEditor.Handles.Label(mouseWorldPos + Vector3.up * 1f, $"Cooldown: {remaining:F1}s");
        }
#endif
    }
}

/// <summary>
/// Konfiguration für verschiedene Slap-Typen
/// </summary>
[System.Serializable]
public class SlapType
{
    [Tooltip("Name des Slap-Typs")]
    public string name = "Standard Slap";

    [Tooltip("Geschwindigkeits-Multiplikator")]
    [Range(1f, 3f)]
    public float speedMultiplier = 1.5f;

    [Tooltip("Dauer des Effekts")]
    [Range(1f, 10f)]
    public float duration = 5f;

    [Tooltip("Knockback-Kraft")]
    [Range(0f, 10f)]
    public float knockbackForce = 3f;

    [Tooltip("Knockback-Höhe")]
    [Range(0f, 5f)]
    public float knockbackHeight = 1f;

    [Tooltip("Farbe für Visual Effects")]
    public Color effectColor = Color.red;

    public SlapType()
    {
        name = "Standard Slap";
        speedMultiplier = 1.5f;
        duration = 5f;
        knockbackForce = 2f;    // 🔧 KORRIGIERT: Realistischer Wert in Metern
        knockbackHeight = 1f;
        effectColor = Color.red;
    }

    public SlapType(string slapName, float speed, float dur, float force, float height)
    {
        name = slapName;
        speedMultiplier = speed;
        duration = dur;
        knockbackForce = force;
        knockbackHeight = height;
        effectColor = Color.red;
    }
}
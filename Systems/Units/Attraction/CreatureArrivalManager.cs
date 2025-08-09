// CreatureArrivalManager.cs - UPDATED für Task-Integration
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Linq;
using DK.Tasks; // WICHTIG: Für DungeonArrivalTask

public class CreatureArrivalManager : MonoBehaviour
{
    public static CreatureArrivalManager Instance;

    [Header("Dungeon Heart")]
    [Tooltip("Das Dungeonherz - wird automatisch gesucht falls nicht gesetzt")]
    public Transform dungeonHeart;

    [Header("Arrival Settings")]
    [Tooltip("Wie nah Kreaturen dem Dungeonherz kommen müssen")]
    public float heartRegistrationDistance = 2f;

    [Tooltip("Wie lange Kreaturen beim Dungeonherz warten")]
    public float heartRegistrationTime = 3f;

    [Header("Lair Assignment")]
    [Tooltip("Automatisch Lair-Plätze zuweisen")]
    public bool autoAssignLairSpots = true;

    [Tooltip("Radius um Lair-Tile für Schlafplatz-Suche")]
    public float lairSpotSearchRadius = 1.5f;

    [Header("Effects")]
    [Tooltip("Effekt beim Dungeonherz")]
    public ParticleSystem heartRegistrationEffect;

    [Tooltip("Sound bei Anmeldung")]
    public AudioClip registrationSound;

    [Tooltip("Effekt bei Lair-Zuweisung")]
    public ParticleSystem lairAssignmentEffect;

    [Header("Debug")]
    public bool enableDetailedLogging = false;

    private AudioSource audioSource;
    private List<CreatureArrival> activeArrivals = new List<CreatureArrival>();
    private bool isInitialized = false;

    // NEUE VARIABLEN für Task-Integration
    [Header("Task Integration")]
    [Tooltip("Verwende DungeonArrivalTask statt direkte Coroutines")]
    public bool useTaskBasedArrival = true;

    void Awake()
    {
        Instance = this;
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();
    }

    void Start()
    {
        StartCoroutine(DelayedInitialization());
    }

    // 🔧 SICHERE Initialisierung mit Retry-Logik
    IEnumerator DelayedInitialization()
    {
        yield return new WaitForSeconds(1f);

        FindDungeonHeart();

        int retryCount = 0;
        while (!isInitialized && retryCount < 5)
        {
            yield return new WaitForSeconds(1f);
            FindDungeonHeart();
            retryCount++;
        }

        if (isInitialized)
        {
            Debug.Log("[CreatureArrival] ✅ System erfolgreich initialisiert");
        }
        else
        {
            Debug.LogWarning("[CreatureArrival] ⚠️ Kein Dungeonherz gefunden - erstelle Fallback");
            CreateFallbackDungeonHeart();
        }
    }

    void FindDungeonHeart()
    {
        if (dungeonHeart == null)
        {
            // Methode 1: Tag-basierte Suche
            GameObject heartObject = GameObject.FindGameObjectWithTag("DungeonHeart");
            if (heartObject != null)
            {
                dungeonHeart = heartObject.transform;
                isInitialized = true;
                Debug.Log($"[CreatureArrival] Dungeonherz gefunden via Tag: {heartObject.name}");
                return;
            }

            // Methode 2: Name-basierte Suche
            heartObject = GameObject.Find("DungeonHeart");
            if (heartObject == null)
                heartObject = GameObject.Find("Dungeon Heart");
            if (heartObject == null)
                heartObject = GameObject.Find("Heart");

            if (heartObject != null)
            {
                dungeonHeart = heartObject.transform;
                isInitialized = true;
                Debug.Log($"[CreatureArrival] Dungeonherz gefunden via Name: {heartObject.name}");
                return;
            }

            Debug.LogWarning("[CreatureArrival] Kein Dungeonherz gefunden!");
            isInitialized = false;
        }
        else
        {
            isInitialized = true;
        }
    }

    void CreateFallbackDungeonHeart()
    {
        Debug.LogWarning("[CreatureArrival] Erstelle Fallback-Dungeonherz...");

        GameObject fallbackHeart = new GameObject("FallbackDungeonHeart");
        fallbackHeart.transform.position = Vector3.zero;
        fallbackHeart.tag = "DungeonHeart";

        dungeonHeart = fallbackHeart.transform;
        isInitialized = true;

        Debug.Log("[CreatureArrival] ⚠️ Fallback-Dungeonherz bei (0,0,0) erstellt");
    }

    /// <summary>
    /// UNIVERSAL: Jede Kreatur aus Portal bekommt DungeonArrivalTask
    /// </summary>
    public void RegisterNewCreature(GameObject creature)
    {
        if (creature == null)
        {
            Debug.LogWarning("[CreatureArrival] Kann null-Kreatur nicht registrieren");
            return;
        }

        var unitAI = creature.GetComponent<DK.UnitAI>();
        if (unitAI == null)
        {
            Debug.LogError($"[CreatureArrival] {creature.name} hat kein UnitAI Component!");
            return;
        }

        if (dungeonHeart == null)
        {
            Debug.LogError("[CreatureArrival] Kein Dungeonherz gefunden!");
            return;
        }

        Debug.Log($"[CreatureArrival] ✅ {creature.name} bekommt DungeonArrivalTask");

        // UNIVERSAL: Jede Kreatur bekommt HIGH PRIORITY DungeonArrivalTask
        var arrivalTask = DungeonArrivalTask.CreateForNewCreature();
        unitAI.EnqueueTask(arrivalTask, DK.TaskPriority.High);

        Debug.Log($"[CreatureArrival] 🎯 HIGH PRIORITY Task für {creature.name} erstellt");
    }
    void StartTaskBasedArrival(GameObject creature, DK.UnitAI unitAI)
    {
        // Erstelle DungeonArrivalTask mit HIGH PRIORITY
        var arrivalTask = DungeonArrivalTask.CreateForNewCreature();

        // KRITISCH: High Priority damit TaskAssigner keine anderen Tasks zuweist
        unitAI.EnqueueTask(arrivalTask, DK.TaskPriority.High);

        if (enableDetailedLogging)
        {
            Debug.Log($"[CreatureArrival] 🎯 DungeonArrivalTask mit HIGH PRIORITY für {creature.name} erstellt");
        }

        // Tracking für Statistiken
        var arrival = new CreatureArrival(creature);
        activeArrivals.Add(arrival);

        // Optional: Cleanup nach Timeout
        StartCoroutine(TrackArrivalTimeout(arrival, 60f)); // 60s Timeout
    }

    /// <summary>
    /// 🔄 FALLBACK: Coroutine-basierter Ankunftsprozess (Original)
    /// </summary>
    void StartCoroutineBasedArrival(GameObject creature)
    {
        StartCoroutine(HandleCreatureArrival(creature));
    }

    /// <summary>
    /// ⏱️ NEUE METHODE: Überwacht Arrival-Timeout
    /// </summary>
    IEnumerator TrackArrivalTimeout(CreatureArrival arrival, float timeoutSeconds)
    {
        float startTime = Time.time;

        while (arrival.creature != null && activeArrivals.Contains(arrival))
        {
            if (Time.time - startTime > timeoutSeconds)
            {
                Debug.LogWarning($"[CreatureArrival] ⏰ TIMEOUT für {arrival.creature?.name ?? "NULL"} nach {timeoutSeconds}s");

                // Cleanup
                if (activeArrivals.Contains(arrival))
                {
                    activeArrivals.Remove(arrival);
                }
                yield break;
            }

            yield return new WaitForSeconds(5f); // Check alle 5s
        }
    }

    /// <summary>
    /// 📞 NEUE PUBLIC METHODE: Wird von DungeonArrivalTask aufgerufen wenn abgeschlossen
    /// </summary>
    public void OnCreatureArrivalCompleted(GameObject creature)
    {
        var arrival = activeArrivals.Find(a => a.creature == creature);
        if (arrival != null)
        {
            arrival.heartRegistrationComplete = true;
            arrival.lairAssignmentComplete = true;

            if (enableDetailedLogging)
            {
                Debug.Log($"[CreatureArrival] ✅ {creature.name} Ankunft vollständig abgeschlossen via Task-System");
            }

            // Cleanup nach kurzer Verzögerung
            StartCoroutine(DelayedArrivalCleanup(arrival, 2f));
        }
    }

    IEnumerator DelayedArrivalCleanup(CreatureArrival arrival, float delay)
    {
        yield return new WaitForSeconds(delay);

        if (activeArrivals.Contains(arrival))
        {
            activeArrivals.Remove(arrival);

            if (enableDetailedLogging)
            {
                Debug.Log($"[CreatureArrival] 🧹 Cleanup für {arrival.creature?.name ?? "NULL"} abgeschlossen");
            }
        }
    }

    // 🔧 NEUE METHODE: Verzögerte Registrierung wenn System noch nicht bereit
    IEnumerator DelayedCreatureRegistration(GameObject creature)
    {
        float timeout = 10f;
        float elapsed = 0f;

        while ((!isInitialized || dungeonHeart == null) && elapsed < timeout && creature != null)
        {
            elapsed += Time.deltaTime;
            yield return new WaitForSeconds(0.5f);

            if (!isInitialized)
            {
                FindDungeonHeart();
            }
        }

        if (creature != null && isInitialized && dungeonHeart != null)
        {
            Debug.Log($"[CreatureArrival] ⏰ Verzögerte Registrierung erfolgreich für {creature.name}");
            RegisterNewCreature(creature);
        }
        else
        {
            Debug.LogError($"[CreatureArrival] ❌ Verzögerte Registrierung fehlgeschlagen für {creature?.name ?? "NULL"}");
        }
    }

    // 🎯 HAUPT-COROUTINE: Verwaltet den kompletten Ankunftsprozess (FALLBACK)
    IEnumerator HandleCreatureArrival(GameObject creature)
    {
        var arrival = new CreatureArrival(creature);
        activeArrivals.Add(arrival);

        // Phase 1: Zum Dungeonherz gehen und registrieren
        yield return StartCoroutine(MoveToHeartAndRegister(arrival));

        // Phase 2: Lair-Platz suchen und zuweisen (nur wenn autoAssign aktiv)
        if (autoAssignLairSpots && arrival.creature != null)
        {
            yield return StartCoroutine(AssignLairSpot(arrival));
        }

        if (enableDetailedLogging)
        {
            Debug.Log($"[CreatureArrival] ✅ Ankunftsprozess für {creature.name} abgeschlossen");
        }

        // Cleanup
        activeArrivals.Remove(arrival);
    }

    // 🏰 PHASE 1: Bewegung zum Dungeonherz mit robusten Checks
    IEnumerator MoveToHeartAndRegister(CreatureArrival arrival)
    {
        if (arrival.creature == null || dungeonHeart == null)
        {
            Debug.LogWarning("[CreatureArrival] Creature oder Dungeonherz ist null - Abbruch");
            yield break;
        }

        var unitAI = arrival.creature.GetComponent<DK.UnitAI>();
        if (unitAI == null)
        {
            Debug.LogError($"[CreatureArrival] {arrival.creature.name} hat kein UnitAI Component!");
            yield break;
        }

        if (enableDetailedLogging)
        {
            Debug.Log($"[CreatureArrival] {arrival.creature.name} geht zum Dungeonherz");
        }

        // 🚀 Bewegung zum Dungeonherz starten
        unitAI.MoveTo(dungeonHeart.position);

        // 🕐 Warten bis angekommen mit robustem Timeout
        float timeout = 30f;
        float elapsed = 0f;
        bool hasArrived = false;

        while (!hasArrived && elapsed < timeout && arrival.creature != null)
        {
            elapsed += Time.deltaTime;

            // Prüfe verschiedene Ankunftsbedingungen
            hasArrived = HasArrivedAtHeart(arrival.creature) ||
                        HasArrivedAtHeartAlternative(arrival.creature) ||
                        (elapsed > 5f && IsCloseToHeart(arrival.creature)); // Fallback nach 5s

            yield return new WaitForSeconds(0.2f);
        }

        if (arrival.creature == null)
        {
            Debug.LogWarning("[CreatureArrival] Creature wurde während Bewegung zerstört");
            yield break;
        }

        if (!hasArrived)
        {
            Debug.LogWarning($"[CreatureArrival] {arrival.creature.name} Timeout beim Dungeonherz erreichen (versuchte {elapsed:F1}s)");

            // Fallback: Wenn nah genug, akzeptiere als angekommen
            if (IsCloseToHeart(arrival.creature))
            {
                Debug.Log($"[CreatureArrival] {arrival.creature.name} ist nah genug - akzeptiere als angekommen");
                hasArrived = true;
            }
        }

        if (hasArrived)
        {
            if (enableDetailedLogging)
            {
                Debug.Log($"[CreatureArrival] ✅ {arrival.creature.name} hat das Dungeonherz erreicht");
            }

            // 🎉 Registrierungseffekte abspielen
            PlayRegistrationEffects();

            // ⏱️ Registrierungszeit warten
            yield return new WaitForSeconds(heartRegistrationTime);

            arrival.heartRegistrationComplete = true;
        }
        else
        {
            Debug.LogWarning($"[CreatureArrival] {arrival.creature.name} konnte Dungeonherz nicht erreichen");
        }
    }

    // ALLE BESTEHENDEN HILFSMETHODEN BLEIBEN UNVERÄNDERT
    bool HasArrivedAtHeart(GameObject creature)
    {
        if (creature == null || dungeonHeart == null)
            return true;

        float distance = Vector3.Distance(creature.transform.position, dungeonHeart.position);
        return distance <= heartRegistrationDistance;
    }

    bool HasArrivedAtHeartAlternative(GameObject creature)
    {
        if (creature == null || dungeonHeart == null)
            return true;

        var unitAI = creature.GetComponent<DK.UnitAI>();
        if (unitAI != null)
        {
            // SICHERHEITSPRÜFUNG: NavMeshAgent validieren
            var navAgent = unitAI.GetComponent<UnityEngine.AI.NavMeshAgent>();
            if (navAgent == null || !navAgent.isActiveAndEnabled || !navAgent.isOnNavMesh)
            {
                // NavMesh-Problem - verwende nur Distanz-Check
                if (enableDetailedLogging)
                {
                    Debug.LogWarning($"[CreatureArrival] {creature.name} NavMesh-Problem - verwende Distanz-Check");
                }
                return IsCloseToHeart(creature);
            }

            // Nur wenn NavMesh OK ist, verwende UnitAI.HasTrulyArrived()
            try
            {
                return unitAI.HasTrulyArrived() && IsCloseToHeart(creature);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[CreatureArrival] HasTrulyArrived() Fehler für {creature.name}: {e.Message}");
                return IsCloseToHeart(creature);
            }
        }
        return false;
    }

    bool IsCloseToHeart(GameObject creature)
    {
        if (creature == null || dungeonHeart == null)
            return false;

        float distance = Vector3.Distance(creature.transform.position, dungeonHeart.position);
        return distance <= (heartRegistrationDistance * 2f); // Doppelte Toleranz für Fallback
    }

    void PlayRegistrationEffects()
    {
        // Partikeleffekt
        if (heartRegistrationEffect != null)
        {
            heartRegistrationEffect.Play();
        }

        // Sound
        if (registrationSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(registrationSound);
        }

        if (enableDetailedLogging)
        {
            Debug.Log("[CreatureArrival] 🎉 Registrierungseffekte abgespielt");
        }
    }

    // REST DER BESTEHENDEN METHODEN BLEIBEN UNVERÄNDERT...
    // (AssignLairSpot, FindAvailableLairSpot, etc. - alle wie vorher)

    // 🏠 PHASE 2: Lair-Platz Zuweisung
    IEnumerator AssignLairSpot(CreatureArrival arrival)
    {
        if (arrival.creature == null)
            yield break;

        if (enableDetailedLogging)
        {
            Debug.Log($"[CreatureArrival] Suche Lair-Platz für {arrival.creature.name}");
        }

        Vector3? lairSpot = FindAvailableLairSpot();

        if (lairSpot.HasValue)
        {
            var unitAI = arrival.creature.GetComponent<DK.UnitAI>();
            if (unitAI != null)
            {
                if (enableDetailedLogging)
                {
                    Debug.Log($"[CreatureArrival] Lair-Platz gefunden für {arrival.creature.name}: {lairSpot.Value}");
                }

                // Zur Lair-Position bewegen
                unitAI.MoveTo(lairSpot.Value);

                // Warten bis angekommen (mit Timeout)
                float timeout = 20f;
                float elapsed = 0f;

                while (!HasArrivedAtPosition(arrival.creature, lairSpot.Value) &&
                       elapsed < timeout && arrival.creature != null)
                {
                    elapsed += Time.deltaTime;
                    yield return new WaitForSeconds(0.2f);
                }

                if (arrival.creature != null)
                {
                    // Schlafplatz erstellen
                    CreateSleepingSpot(arrival.creature, lairSpot.Value);
                    arrival.lairAssignmentComplete = true;

                    if (enableDetailedLogging)
                    {
                        Debug.Log($"[CreatureArrival] ✅ {arrival.creature.name} hat Lair-Platz bezogen");
                    }
                }
            }
        }
        else
        {
            Debug.LogWarning($"[CreatureArrival] Kein freier Lair-Platz für {arrival.creature.name} gefunden");
        }
    }

    public Vector3? FindAvailableLairSpot()
    {
        var lairRooms = FindRoomsOfType(TileState.Room_Lair);

        foreach (var room in lairRooms)
        {
            foreach (var tilePos in room)
            {
                if (DigManager.Instance?.tileController?.tilemap != null)
                {
                    Vector3 worldPos = DigManager.Instance.tileController.tilemap.GetCellCenterWorld(tilePos);

                    if (IsSpotAvailable(worldPos))
                    {
                        return worldPos;
                    }
                }
            }
        }

        // Fallback: Suche in anderen begehbaren Bereichen
        if (DigManager.Instance?.tileMap != null)
        {
            var floorTiles = DigManager.Instance.tileMap
                .Where(kvp => kvp.Value.State == TileState.Floor_Dug || kvp.Value.State == TileState.Floor_Conquered)
                .Select(kvp => kvp.Key)
                .Take(20)
                .ToList();

            foreach (var tilePos in floorTiles)
            {
                if (DigManager.Instance?.tileController?.tilemap != null)
                {
                    Vector3 worldPos = DigManager.Instance.tileController.tilemap.GetCellCenterWorld(tilePos);
                    if (IsSpotAvailable(worldPos))
                    {
                        Debug.Log($"[CreatureArrival] Fallback-Spot in Floor-Bereich gefunden: {worldPos}");
                        return worldPos;
                    }
                }
            }
        }

        return null;
    }

    public bool IsSpotAvailable(Vector3 position)
    {
        Collider[] colliders = Physics.OverlapSphere(position, lairSpotSearchRadius);

        foreach (var collider in colliders)
        {
            if (collider.CompareTag("Creature") || collider.CompareTag("SleepingSpot"))
            {
                return false;
            }
        }

        return true;
    }

    bool HasArrivedAtPosition(GameObject creature, Vector3 targetPosition)
    {
        if (creature == null)
            return true;

        float distance = Vector3.Distance(creature.transform.position, targetPosition);
        return distance <= 1.5f; // Großzügige Toleranz
    }

    public void CreateSleepingSpot(GameObject creature, Vector3 position)
    {
        GameObject sleepingSpot = new GameObject($"SleepingSpot_{creature.name}");
        sleepingSpot.transform.position = position;
        sleepingSpot.tag = "SleepingSpot";

        var spotComponent = sleepingSpot.AddComponent<SleepingSpot>();
        spotComponent.owner = creature;

        if (lairAssignmentEffect != null)
        {
            var effect = Instantiate(lairAssignmentEffect, position, Quaternion.identity);
            Destroy(effect.gameObject, 3f);
        }

        if (enableDetailedLogging)
        {
            Debug.Log($"[CreatureArrival] Schlafplatz erstellt für {creature.name} bei {position}");
        }
    }

    // 🏗️ HILFSMETHODEN für Raum-Erkennung
    public List<List<Vector3Int>> FindRoomsOfType(TileState roomType)
    {
        var rooms = new List<List<Vector3Int>>();
        var visitedTiles = new HashSet<Vector3Int>();

        if (DigManager.Instance?.tileMap == null)
            return rooms;

        foreach (var kvp in DigManager.Instance.tileMap)
        {
            var pos = kvp.Key;
            var data = kvp.Value;

            if (data.State == roomType && !visitedTiles.Contains(pos))
            {
                var room = FloodFillRoom(pos, roomType, visitedTiles);
                if (room.Count > 0)
                {
                    rooms.Add(room);
                }
            }
        }

        return rooms;
    }

    List<Vector3Int> FloodFillRoom(Vector3Int startPos, TileState roomType, HashSet<Vector3Int> visited)
    {
        var room = new List<Vector3Int>();
        var queue = new Queue<Vector3Int>();
        queue.Enqueue(startPos);

        var directions = new Vector3Int[]
        {
            Vector3Int.right, Vector3Int.left, Vector3Int.up, Vector3Int.down
        };

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();

            if (visited.Contains(current))
                continue;

            if (!DigManager.Instance.tileMap.TryGetValue(current, out var data) ||
                data.State != roomType)
                continue;

            visited.Add(current);
            room.Add(current);

            foreach (var dir in directions)
            {
                var neighbor = current + dir;
                if (!visited.Contains(neighbor))
                {
                    queue.Enqueue(neighbor);
                }
            }
        }

        return room;
    }

    // 🔧 DEBUG-METHODEN
    [ContextMenu("🏛️ Debug Dungeon Heart")]
    public void DebugDungeonHeart()
    {
        Debug.Log("========== DUNGEON HEART DEBUG ==========");
        Debug.Log($"System Initialized: {isInitialized}");
        Debug.Log($"Dungeon Heart: {(dungeonHeart != null ? dungeonHeart.name : "NULL")}");

        if (dungeonHeart != null)
        {
            Debug.Log($"Heart Position: {dungeonHeart.position}");
            Debug.Log($"Heart Tag: {dungeonHeart.tag}");
        }

        Debug.Log($"Active Arrivals: {activeArrivals.Count}");
        Debug.Log($"Use Task Based Arrival: {useTaskBasedArrival}");
        Debug.Log("=========================================");
    }

    [ContextMenu("🔄 Toggle Task Based Arrival")]
    public void ToggleTaskBasedArrival()
    {
        useTaskBasedArrival = !useTaskBasedArrival;
        Debug.Log($"[CreatureArrival] Task-basierte Ankunft: {(useTaskBasedArrival ? "AKTIVIERT" : "DEAKTIVIERT")}");
    }

    [ContextMenu("🧪 Test Task Based Arrival")]
    public void TestTaskBasedArrival()
    {
        var testCreature = FindObjectOfType<DK.UnitAI>();
        if (testCreature != null)
        {
            Debug.Log($"Teste Task-basierte Ankunft mit {testCreature.name}");
            bool originalSetting = useTaskBasedArrival;
            useTaskBasedArrival = true;
            RegisterNewCreature(testCreature.gameObject);
            useTaskBasedArrival = originalSetting;
        }
        else
        {
            Debug.LogWarning("Keine Kreatur für Test gefunden");
        }
    }
}

// 📊 HILFKLASSE: Verfolgt Ankunfts-Status (UNVERÄNDERT)
[System.Serializable]
public class CreatureArrival
{
    public GameObject creature;
    public float startTime;
    public bool heartRegistrationComplete;
    public bool lairAssignmentComplete;

    public CreatureArrival(GameObject creature)
    {
        this.creature = creature;
        this.startTime = Time.time;
        this.heartRegistrationComplete = false;
        this.lairAssignmentComplete = false;
    }
}

// 🛏️ KOMPONENTE: Schlafplatz-Verwaltung (UNVERÄNDERT)
public class SleepingSpot : MonoBehaviour
{
    [Header("Sleeping Spot")]
    public GameObject owner;
    public bool isOccupied = false;

    [Header("Visual")]
    public GameObject sleepingSpotPrefab;

    void Start()
    {
        if (sleepingSpotPrefab != null)
        {
            Instantiate(sleepingSpotPrefab, transform.position, transform.rotation, transform);
        }

        isOccupied = (owner != null);
    }

    void Update()
    {
        if (owner == null && isOccupied)
        {
            isOccupied = false;
            Debug.Log($"[SleepingSpot] Schlafplatz bei {transform.position} ist wieder frei");
        }
    }

    public bool IsAvailable()
    {
        return !isOccupied && owner == null;
    }

    public void AssignTo(GameObject creature)
    {
        owner = creature;
        isOccupied = true;
        Debug.Log($"[SleepingSpot] Schlafplatz zugewiesen an {creature.name}");
    }

    public void Release()
    {
        owner = null;
        isOccupied = false;
        Debug.Log($"[SleepingSpot] Schlafplatz freigegeben");
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = isOccupied ? Color.red : Color.green;
        Gizmos.DrawWireSphere(transform.position, 0.5f);
    }
}
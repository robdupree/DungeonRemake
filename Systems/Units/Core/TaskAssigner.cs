// TaskAssigner.cs - TEIL 1: Basis-Funktionalität mit High Priority Protection

using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using DK.Tasks;
using System.Reflection;

namespace DK
{
    public class TaskAssigner : MonoBehaviour
    {
        [Header("Performance Settings")]
        [Tooltip("Maximale Anzahl Task-Zuweisungen pro Frame")]
        public int maxAssignmentsPerFrame = 5;

        [Tooltip("Frames zwischen Task-Assignment-Zyklen")]
        public int framesBetweenAssignments = 1;

        [Header("Debug Settings")]
        public bool enableDetailedLogging = false;
        public bool showPerformanceGUI = false;

        [Header("Task Assignment Rules")]
        [Tooltip("Nur Imps bekommen Dig-Tasks")]
        public bool digTasksOnlyForImps = true;

        [Tooltip("High Priority Tasks blockieren andere Assignments")]
        public bool respectHighPriorityTasks = true;

        // Thread-Safe Task-Tracking
        private static Dictionary<Vector2Int, TileTaskInfo> tileTaskTracking = new Dictionary<Vector2Int, TileTaskInfo>();

        // Performance-Tracking
        private int frameCounter = 0;
        private Queue<UnitAI> impProcessingQueue = new Queue<UnitAI>();
        private bool isProcessingQueue = false;

        // Cache für bessere Performance
        private List<UnitAI> cachedAvailableImps = new List<UnitAI>();
        private float lastImpCacheUpdate = 0f;
        private const float IMP_CACHE_INTERVAL = 0.5f;

        // Statistics
        private int totalAssignmentsThisSecond = 0;
        private float lastStatsReset = 0f;

        // Anti-Spam für Logs
        private Dictionary<string, float> lastLogTime = new Dictionary<string, float>();
        private const float LOG_COOLDOWN = 5f;

        // Task Assignment Protection
        private Dictionary<UnitAI, float> lastTaskAssignmentTime = new Dictionary<UnitAI, float>();
        private const float TASK_ASSIGNMENT_COOLDOWN = 2.0f;

        void Update()
        {
            frameCounter++;

            if (frameCounter % framesBetweenAssignments != 0)
                return;

            if (frameCounter % 300 == 0)
            {
                CleanupCompletedTasks();
                CleanupStaleReservations();
                ResetStatistics();
            }

            if (Time.time - lastImpCacheUpdate > IMP_CACHE_INTERVAL)
            {
                UpdateAvailableImpsCache();
            }

            if (!isProcessingQueue && cachedAvailableImps.Count > 0)
            {
                BuildPrioritizedImpQueue();
            }

            ProcessImpQueue();
        }

        void UpdateAvailableImpsCache()
        {
            cachedAvailableImps.Clear();

            var allImps = Object.FindObjectsByType<UnitAI>(FindObjectsSortMode.None);
            foreach (var imp in allImps)
            {
                if (imp != null && imp.IsAvailable() && !IsImpCurrentlyWorking(imp))
                {
                    cachedAvailableImps.Add(imp);
                }
            }

            lastImpCacheUpdate = Time.time;
        }

        /// <summary>
        /// ERWEITERTE METHODE: Prüft ob Imp gerade arbeitet MIT High-Priority Schutz
        /// </summary>
        bool IsImpCurrentlyWorking(UnitAI imp)
        {
            // NEUE PRÜFUNG: High-Priority Tasks haben absoluten Vorrang
            if (respectHighPriorityTasks && HasHighPriorityTask(imp))
            {
                if (enableDetailedLogging)
                {
                    LogWithCooldown($"high_priority_{imp.name}",
                        $"[TaskAssigner] {imp.name} hat HIGH PRIORITY Task - überspringe Assignment");
                }
                return true; // Imp ist mit wichtigen Tasks beschäftigt
            }

            // Standard-Verfügbarkeitsprüfung
            if (!imp.IsAvailable())
            {
                var currentTaskField = typeof(UnitAI).GetField("currentTask",
                    BindingFlags.NonPublic | BindingFlags.Instance);

                if (currentTaskField != null)
                {
                    var currentTask = currentTaskField.GetValue(imp);
                    if (currentTask != null)
                    {
                        string taskName = currentTask.GetType().Name;
                        if (taskName == "WanderTask" || taskName == "IdleTask")
                        {
                            return false;
                        }
                    }
                }
                return true;
            }

            // NavMeshAgent-Prüfung
            var navAgent = imp.GetComponent<UnityEngine.AI.NavMeshAgent>();
            if (navAgent != null)
            {
                if (navAgent.hasPath && navAgent.velocity.magnitude > 0.05f)
                {
                    return true;
                }

                if (navAgent.hasPath && !navAgent.isStopped && navAgent.remainingDistance > 0.1f)
                {
                    return true;
                }
            }

            if (HasRecentTaskAssignment(imp))
            {
                return true;
            }

            return false;
        }

        /// <summary>
        /// EINFACH: Prüft ob Unit High-Priority Tasks hat
        /// </summary>
        bool HasHighPriorityTask(UnitAI unit)
        {
            if (unit == null) return false;

            // EINFACH: Prüfe die High Priority Queue direkt
            if (unit.highPriority.Count > 0)
            {
                if (enableDetailedLogging)
                {
                    Debug.Log($"[TaskAssigner] {unit.name} hat {unit.highPriority.Count} High Priority Tasks");
                }
                return true;
            }

            return false;
        }
        bool IsRecentlySpawned(UnitAI imp)
        {
            // Prüfe GameObject-Namen auf "Clone" 
            if (imp.name.Contains("Clone") || imp.name.Contains("(Clone)"))
            {
                return true;
            }

            // ZUSÄTZLICH: Prüfe ob es eine Kreatur ist (nicht Imp/Worker)
            string unitName = imp.name.ToLower();
            if (unitName.Contains("fly") || unitName.Contains("bat") ||
                unitName.Contains("creature") || unitName.Contains("monster"))
            {
                return true; // Kreaturen sind immer "recently spawned" für High Priority
            }

            return false;
        }

        
        bool IsImp(UnitAI unit)
        {
            if (unit == null) return false;

            // Nur Worker Tag = Imp
            try
            {
                return unit.CompareTag("Worker");
            }
            catch (UnityException)
            {
                return false;
            }
        }

        bool HasRecentTaskAssignment(UnitAI imp)
        {
            if (lastTaskAssignmentTime.TryGetValue(imp, out var lastTime))
            {
                return (Time.time - lastTime) < TASK_ASSIGNMENT_COOLDOWN;
            }
            return false;
        }

        void RecordTaskAssignment(UnitAI imp)
        {
            lastTaskAssignmentTime[imp] = Time.time;
        }

        void BuildPrioritizedImpQueue()
        {
            impProcessingQueue.Clear();

            if (cachedAvailableImps.Count == 0)
                return;

            var validImps = cachedAvailableImps
                .Where(imp => imp != null && imp.IsAvailable() && !IsImpCurrentlyWorking(imp))
                .Take(15)
                .ToList();

            if (validImps.Count == 0)
                return;

            var prioritizedImps = validImps
                .Select(imp => new ImpPriorityInfo(imp))
                .OrderBy(info => info.IsWandering ? 1 : 0)
                .ThenBy(info => info.DistanceToNearestTask)
                .ThenBy(info => info.Age)
                .Take(maxAssignmentsPerFrame * 3)
                .Select(info => info.Imp)
                .ToList();

            foreach (var imp in prioritizedImps)
            {
                impProcessingQueue.Enqueue(imp);
            }

            isProcessingQueue = true;

            LogWithCooldown("queue_built", $"[TaskAssigner] {prioritizedImps.Count} Imps eingereiht");
        }

        void ProcessImpQueue()
        {
            int assignmentsThisFrame = 0;

            while (impProcessingQueue.Count > 0 && assignmentsThisFrame < maxAssignmentsPerFrame)
            {
                var ai = impProcessingQueue.Dequeue();

                if (ai == null || !ai.IsAvailable() || IsImpCurrentlyWorking(ai))
                    continue;

                if (TryAssignTaskToImp(ai))
                {
                    assignmentsThisFrame++;
                    totalAssignmentsThisSecond++;
                }
            }

            if (impProcessingQueue.Count == 0)
            {
                isProcessingQueue = false;
            }
        }

        /// <summary>
        /// ERWEITERTE METHODE: Task-Assignment mit High-Priority Schutz + Imp-Only Dig Tasks
        /// </summary>
        bool TryAssignTaskToImp(UnitAI ai)
        {
            // NEUE SICHERHEITSPRÜFUNG: High-Priority Tasks haben Vorrang
            if (respectHighPriorityTasks && HasHighPriorityTask(ai))
            {
                if (enableDetailedLogging)
                {
                    Debug.Log($"[TaskAssigner] {ai.name} hat HIGH PRIORITY Task - kein neues Assignment");
                }
                return false;
            }

            // Standard-Verfügbarkeitsprüfung
            if (!ai.IsAvailable() || IsImpCurrentlyWorking(ai))
            {
                if (enableDetailedLogging)
                {
                    Debug.Log($"[TaskAssigner] {ai.name} ist beschäftigt - überspringe Assignment");
                }
                return false;
            }

            var openTasks = TaskManager.Instance.openTasks
                .Where(t => !t.isCompleted && !t.isAssigned)
                .ToList();

            if (!openTasks.Any())
            {
                return false;
            }

            Vector3 impPosition = ai.transform.position;
            Task taskToAssign = null;

            var digType = DigManager.Instance.digTaskType;
            bool unitIsImp = IsImp(ai);

            // PRIORITÄT 1: Asset Conquest Tasks (für alle Units)
            var assetConquestTasks = openTasks
                .Where(t => t.type.taskName == "ConquerAsset")
                .OrderBy(t => Vector3.Distance(impPosition, new Vector3(t.location.x, 0, t.location.y)))
                .ToList();

            if (assetConquestTasks.Any())
            {
                taskToAssign = assetConquestTasks.First();
                Debug.Log($"[TaskAssigner] ✅ ASSET CONQUEST Task für {ai.name}: {taskToAssign.location}");
            }
            // PRIORITÄT 2: Dig Tasks (NUR FÜR IMPS)
            else if (unitIsImp || !digTasksOnlyForImps)
            {
                var availableDigTasks = openTasks
                    .Where(t => t.type == digType)
                    .Where(t => IsDigTaskValidAndAvailable(t))
                    .Select(t => new {
                        Task = t,
                        Distance = Vector3.Distance(impPosition, new Vector3(t.location.x, 0, t.location.y)),
                        Position = new Vector3Int(t.location.x, t.location.y, 0)
                    })
                    .OrderBy(x => x.Distance)
                    .ToList();

                if (availableDigTasks.Any())
                {
                    foreach (var taskInfo in availableDigTasks.Take(3))
                    {
                        if (DigManager.Instance.tileMap.TryGetValue(taskInfo.Position, out var data))
                        {
                            if (data.TryReserveBestSlot(impPosition, out var testDir, out var testWorldPos))
                            {
                                data.ReleaseSlot(testDir);
                                taskToAssign = taskInfo.Task;

                                Debug.Log($"[TaskAssigner] ✅ DIG Task für {ai.name} (Imp: {unitIsImp}): {taskInfo.Task.location} " +
                                         $"(Dist: {taskInfo.Distance:F1}m)");
                                break;
                            }
                        }
                    }

                    if (taskToAssign == null && availableDigTasks.Any())
                    {
                        taskToAssign = availableDigTasks.First().Task;
                    }
                }
            }
            else if (!unitIsImp && digTasksOnlyForImps)
            {
                // Keine Dig-Tasks für Nicht-Imps wenn Restriction aktiv ist
                if (enableDetailedLogging)
                {
                    LogWithCooldown($"no_dig_{ai.name}",
                        $"[TaskAssigner] {ai.name} ist kein Imp - keine Dig-Tasks (Restriction aktiv)");
                }
            }

            // PRIORITÄT 3: Andere Tasks (für alle Units)
            if (taskToAssign == null)
            {
                taskToAssign = openTasks
                    .Where(t => t.type != digType && t.type.taskName != "ConquerAsset")
                    .Where(t => IsTaskLocationValid(t.location))
                    .OrderBy(t => Vector3.Distance(impPosition, new Vector3(t.location.x, 0, t.location.y)))
                    .FirstOrDefault();

                if (taskToAssign != null)
                {
                    Debug.Log($"[TaskAssigner] ✅ OTHER Task für {ai.name}: {taskToAssign.type.taskName} at {taskToAssign.location}");
                }
            }

            if (taskToAssign == null)
            {
                if (enableDetailedLogging)
                {
                    Debug.Log($"[TaskAssigner] Kein geeigneter Task für {ai.name} gefunden (Imp: {unitIsImp})");
                }
                return false;
            }

            // FINALE SICHERHEITSPRÜFUNG vor Task-Zuweisung
            if (!ai.IsAvailable() || IsImpCurrentlyWorking(ai) ||
                (respectHighPriorityTasks && HasHighPriorityTask(ai)))
            {
                Debug.LogWarning($"[TaskAssigner] {ai.name} wurde während Assignment beschäftigt - abgebrochen");
                return false;
            }

            // Task zuweisen
            taskToAssign.isAssigned = true;
            TrackTaskAssignmentAtomic(taskToAssign);

            ITask concrete = CreateConcreteTask(taskToAssign, ai);
            if (concrete != null)
            {
                // WICHTIG: Normale Tasks bekommen NORMAL Priority (High Priority ist für DungeonArrival reserviert)
                ai.EnqueueTask(concrete, TaskPriority.Normal);
                RecordTaskAssignment(ai);

                if (enableDetailedLogging)
                {
                    var distance = Vector3.Distance(impPosition, new Vector3(taskToAssign.location.x, 0, taskToAssign.location.y));
                    Debug.Log($"[TaskAssigner] ✅ ASSIGNED: {taskToAssign.type.taskName} at {taskToAssign.location} → {ai.name} (Dist: {distance:F1}m, Imp: {unitIsImp})");
                }

                return true;
            }
            else
            {
                taskToAssign.isAssigned = false;
                UntrackTaskAssignment(taskToAssign);
                return false;
            }
        }

        // === TASK VALIDATION ===

        /// <summary>
        /// VERBESSERTE IsDigTaskValidAndAvailable - EINZIGE VERSION
        /// </summary>
        bool IsDigTaskValidAndAvailable(Task task)
        {
            var pos = new Vector3Int(task.location.x, task.location.y, 0);

            if (!DigManager.Instance.tileMap.TryGetValue(pos, out var data))
            {
                Debug.LogWarning($"[TaskAssigner] Task {task.location} verweist auf nicht-existierende Position");
                task.isCompleted = true;
                return false;
            }

            if (data.State != TileState.Wall_Marked && data.State != TileState.Wall_BeingDug)
            {
                Debug.LogWarning($"[TaskAssigner] Task {task.location} verweist auf Tile mit falschem State: {data.State}");
                task.isCompleted = true;
                return false;
            }

            // KRITISCHER FIX: Verwende DigManager.HasAdjacentFloor() direkt
            bool hasAdjacentWalkable = CallDigManagerHasAdjacentFloor(pos);

            if (!hasAdjacentWalkable)
            {
                if (enableDetailedLogging)
                {
                    Debug.LogWarning($"[TaskAssigner] Task {task.location} hat keinen angrenzenden begehbaren Tile");
                    LogAdjacentTiles(pos);
                }
                return false;
            }

            bool hasBasicSlotAvailability = HasBasicWorkerSlots(task.location, data);
            return hasBasicSlotAvailability;
        }

        /// <summary>
        /// Ruft DigManager.HasAdjacentFloor() über Reflection auf
        /// </summary>
        bool CallDigManagerHasAdjacentFloor(Vector3Int pos)
        {
            var digManager = DigManager.Instance;
            if (digManager == null) return false;

            var method = typeof(DigManager).GetMethod("HasAdjacentFloor",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

            if (method != null)
            {
                var result = method.Invoke(digManager, new object[] { pos });
                return (bool)result;
            }

            // Fallback
            return HasAdjacentWalkableTileFallback(pos);
        }

        /// <summary>
        /// Fallback für Adjacent-Prüfung
        /// </summary>
        bool HasAdjacentWalkableTileFallback(Vector3Int pos)
        {
            var dirs = new[] { Vector3Int.right, Vector3Int.left, Vector3Int.up, Vector3Int.down };
            foreach (var d in dirs)
            {
                if (DigManager.Instance.tileMap.TryGetValue(pos + d, out var nd))
                {
                    if (IsWalkableTileState(nd.State))
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        /// <summary>
        /// EINZIGE IsWalkableTileState Methode - definiert was begehbar ist
        /// </summary>
        bool IsWalkableTileState(TileState state)
        {
            return state switch
            {
                // Floor-Types
                TileState.Floor_Dug => true,
                TileState.Floor_Neutral => true,
                TileState.Floor_Conquered => true,

                // Rooms - ALLE begehbar!
                TileState.Room_Treasury => true,
                TileState.Room_Lair => true,
                TileState.Room_Training => true,

                // Wände und andere sind NICHT begehbar
                _ => false
            };
        }

        // === UTILITY METHODEN ===

        /// <summary>
        /// Debug-Ausgabe für angrenzende Tiles
        /// </summary>
        void LogAdjacentTiles(Vector3Int pos)
        {
            if (!enableDetailedLogging) return;

            Debug.Log($"[TaskAssigner] Adjacent Tiles für {pos}:");

            var dirs = new[] {
                (Vector3Int.right, "RECHTS"),
                (Vector3Int.left, "LINKS"),
                (Vector3Int.up, "OBEN"),
                (Vector3Int.down, "UNTEN")
            };

            foreach (var (dir, name) in dirs)
            {
                var neighborPos = pos + dir;
                if (DigManager.Instance.tileMap.TryGetValue(neighborPos, out var neighborData))
                {
                    bool isWalkable = IsWalkableTileState(neighborData.State);
                    string status = isWalkable ? "✅ WALKABLE" : "❌ NOT WALKABLE";
                    Debug.Log($"  {name}: {neighborData.State} {status}");
                }
                else
                {
                    Debug.Log($"  {name}: KEIN TILE");
                }
            }
        }

        bool HasBasicWorkerSlots(Vector2Int tileLocation, DungeonTileData data)
        {
            var availableDirections = data.GetAvailableDirections().Count;
            var maxWorkers = Mathf.Max(1, availableDirections * 3);
            var activeWorkers = data.AssignedWorkers?.Where(w => w != null).Count() ?? 0;
            var pendingWorkers = GetPendingWorkersForTile(tileLocation);
            var totalWorkers = activeWorkers + pendingWorkers;

            return totalWorkers < (maxWorkers - 1);
        }

        bool IsTaskLocationValid(Vector2Int location)
        {
            var pos = new Vector3Int(location.x, location.y, 0);
            return DigManager.Instance.tileMap.ContainsKey(pos);
        }

        void TrackTaskAssignmentAtomic(Task task)
        {
            var location = task.location;
            if (!tileTaskTracking.ContainsKey(location))
            {
                tileTaskTracking[location] = new TileTaskInfo();
            }
            tileTaskTracking[location].PendingTasks++;
            tileTaskTracking[location].LastAssignmentTime = Time.time;
        }

        void UntrackTaskAssignment(Task task)
        {
            var location = task.location;
            if (tileTaskTracking.TryGetValue(location, out var info))
            {
                info.PendingTasks = Mathf.Max(0, info.PendingTasks - 1);
                if (info.PendingTasks == 0)
                {
                    tileTaskTracking.Remove(location);
                }
            }
        }

        int GetPendingWorkersForTile(Vector2Int tileLocation)
        {
            if (tileTaskTracking.TryGetValue(tileLocation, out var info))
            {
                return info.PendingTasks;
            }
            return 0;
        }

        void CleanupCompletedTasks()
        {
            var completedTasks = TaskManager.Instance.openTasks
                .Where(t => t.isCompleted)
                .ToList();

            foreach (var task in completedTasks)
            {
                UntrackTaskAssignment(task);
            }
        }

        void CleanupStaleReservations()
        {
            var staleTiles = new List<Vector2Int>();
            foreach (var kvp in tileTaskTracking.ToList())
            {
                var pos = new Vector3Int(kvp.Key.x, kvp.Key.y, 0);
                if (!DigManager.Instance.tileMap.TryGetValue(pos, out var data) ||
                    (data.State != TileState.Wall_Marked && data.State != TileState.Wall_BeingDug))
                {
                    staleTiles.Add(kvp.Key);
                }
                else if (Time.time - kvp.Value.LastAssignmentTime > 10f)
                {
                    staleTiles.Add(kvp.Key);
                }
            }

            foreach (var tile in staleTiles)
            {
                tileTaskTracking.Remove(tile);
            }
        }

        void ResetStatistics()
        {
            if (Time.time - lastStatsReset > 1f)
            {
                if (enableDetailedLogging && totalAssignmentsThisSecond > 0)
                {
                    LogWithCooldown("stats", $"[TaskAssigner] Assignments: {totalAssignmentsThisSecond}/s");
                }

                totalAssignmentsThisSecond = 0;
                lastStatsReset = Time.time;
            }
        }

        void LogWithCooldown(string key, string message)
        {
            if (!lastLogTime.TryGetValue(key, out var lastTime) || Time.time - lastTime > LOG_COOLDOWN)
            {
                Debug.Log(message);
                lastLogTime[key] = Time.time;
            }
        }

        ITask CreateConcreteTask(Task taskData, UnitAI ai)
        {
            return taskData.type.taskName switch
            {
                "Dig" => new DigTask(taskData, ai.config != null ? ai.config.digDuration : 1f),
                "Conquer" => new ConquerTask(taskData, ai.config != null ? ai.config.conquerDuration : 1f),
                "ConquerAsset" => CreateAssetConquestTask(taskData, ai),
                _ => null
            };
        }

        ITask CreateAssetConquestTask(Task taskData, UnitAI ai)
        {
            // Finde ConquestManager
            var conquestManager = FindFirstObjectByType<ConquestManager>();
            if (conquestManager == null)
            {
                Debug.LogWarning($"[TaskAssigner] Kein ConquestManager gefunden für Asset Conquest Task");
                return null;
            }

            // Versuche Asset-Eroberung zu starten
            if (conquestManager.TryStartAssetConquest(ai.transform.position, ai.gameObject, out var assetTask))
            {
                Debug.Log($"[TaskAssigner] Asset-Eroberungs-Task für {ai.name} erstellt");
                return assetTask;
            }

            Debug.LogWarning($"[TaskAssigner] Konnte keine Asset-Eroberung für {ai.name} starten");
            return null;
        }

        public void TriggerImmediateAssignment()
        {
            Debug.Log("[TaskAssigner] Sofortige Task-Zuweisung getriggert (High Priority Protected)");

            UpdateAvailableImpsCache();

            if (cachedAvailableImps.Count == 0)
            {
                Debug.Log("[TaskAssigner] Keine verfügbaren Imps");
                return;
            }

            impProcessingQueue.Clear();
            isProcessingQueue = false;

            for (int attempt = 0; attempt < 3; attempt++)
            {
                if (cachedAvailableImps.Count > 0)
                {
                    BuildPrioritizedImpQueue();
                    ProcessImpQueue();
                    UpdateAvailableImpsCache();
                }
                else
                {
                    break;
                }
            }
        }

        // === DEBUG METHODEN ===

        [ContextMenu("🔍 Debug High Priority Tasks")]
        public void DebugHighPriorityTasks()
        {
            Debug.Log("========== HIGH PRIORITY TASKS DEBUG ==========");

            var allUnits = FindObjectsByType<UnitAI>(FindObjectsSortMode.None);
            int highPriorityCount = 0;
            int impCount = 0;

            foreach (var unit in allUnits)
            {
                bool hasHighPriority = HasHighPriorityTask(unit);
                bool isRecentlySpawned = IsRecentlySpawned(unit);
                bool isAvailable = unit.IsAvailable();
                bool unitIsImp = IsImp(unit);

                if (unitIsImp) impCount++;

                if (hasHighPriority)
                {
                    highPriorityCount++;
                    Debug.Log($"🔥 {unit.name} (Imp: {unitIsImp}): HIGH PRIORITY (RecentSpawn: {isRecentlySpawned}, Available: {isAvailable})");
                }
                else
                {
                    Debug.Log($"✅ {unit.name} (Imp: {unitIsImp}): Normal (RecentSpawn: {isRecentlySpawned}, Available: {isAvailable})");
                }
            }

            Debug.Log($"Total High Priority Tasks: {highPriorityCount}/{allUnits.Length}");
            Debug.Log($"Total Imps: {impCount}/{allUnits.Length}");
            Debug.Log($"Dig Tasks Only For Imps: {digTasksOnlyForImps}");
            Debug.Log($"Respect High Priority Tasks: {respectHighPriorityTasks}");
            Debug.Log("================================================");
        }

        [ContextMenu("🧪 Test Imp Detection")]
        public void TestImpDetection()
        {
            Debug.Log("========== IMP DETECTION TEST ==========");

            var allUnits = FindObjectsByType<UnitAI>(FindObjectsSortMode.None);
            int detectedImps = 0;

            foreach (var unit in allUnits)
            {
                bool isImp = IsImp(unit);
                if (isImp) detectedImps++;

                // Detaillierte Analyse
                string unitName = unit.name.ToLower();
                bool hasImpInName = unitName.Contains("imp");
                bool hasImpTag = unit.CompareTag("Imp");
                bool hasImpController = unit.GetComponent<ImpController>() != null;

                var factionMember = unit.GetComponent<FactionMember>();
                bool isPlayerFaction = factionMember != null && factionMember.faction == Faction.Player;

                string detection = isImp ? "✅ IMP" : "❌ NOT IMP";
                Debug.Log($"{detection} - {unit.name}: Name({hasImpInName}) Tag({hasImpTag}) Controller({hasImpController}) Faction({isPlayerFaction})");
            }

            Debug.Log($"Detected Imps: {detectedImps}/{allUnits.Length}");
            Debug.Log($"Dig Tasks Only For Imps: {digTasksOnlyForImps}");
            Debug.Log("=====================================");
        }

        [ContextMenu("🔧 Toggle Dig Tasks Only For Imps")]
        public void ToggleDigTasksOnlyForImps()
        {
            digTasksOnlyForImps = !digTasksOnlyForImps;
            Debug.Log($"[TaskAssigner] Dig Tasks Only For Imps: {digTasksOnlyForImps}");
        }

        [ContextMenu("🔧 Toggle High Priority Protection")]
        public void ToggleHighPriorityProtection()
        {
            respectHighPriorityTasks = !respectHighPriorityTasks;
            Debug.Log($"[TaskAssigner] High Priority Protection: {respectHighPriorityTasks}");
        }

        void OnGUI()
        {
            if (!showPerformanceGUI) return;

            GUILayout.BeginArea(new Rect(10, 10, 500, 400));

            GUILayout.Label("=== TaskAssigner Monitor (High Priority Protected) ===", GUI.skin.box);
            GUILayout.Label($"Queue: {impProcessingQueue.Count}");
            GUILayout.Label($"Tracked Tiles: {tileTaskTracking.Count}");
            GUILayout.Label($"Processing: {isProcessingQueue}");
            GUILayout.Label($"Assignments/Sec: {totalAssignmentsThisSecond}");

            var cacheAge = Time.time - lastImpCacheUpdate;
            GUILayout.Label($"Imp Cache: {cachedAvailableImps.Count} (age: {cacheAge:F1}s)");

            var allImps = Object.FindObjectsByType<UnitAI>(FindObjectsSortMode.None);
            var availableImps = cachedAvailableImps.Count;
            var busyImps = allImps.Length - availableImps;

            GUILayout.Label($"Imps: {allImps.Length} total ({availableImps} available, {busyImps} busy)");

            // High Priority Status
            int highPriorityCount = allImps.Count(imp => HasHighPriorityTask(imp));
            int impCountTotal = allImps.Count(imp => IsImp(imp));
            GUILayout.Label($"High Priority: {highPriorityCount}, Detected Imps: {impCountTotal}");

            // Task Statistics
            var allTasks = TaskManager.Instance.openTasks;
            var digTasks = allTasks.Where(t => t.type == DigManager.Instance.digTaskType).Count();
            var assignedTasks = allTasks.Where(t => t.isAssigned && !t.isCompleted).Count();
            var completedTasks = allTasks.Where(t => t.isCompleted).Count();

            GUILayout.Label($"Tasks: {allTasks.Count} total ({digTasks} dig, {assignedTasks} assigned, {completedTasks} completed)");

            // Settings
            GUILayout.BeginHorizontal();
            GUILayout.Label($"Assignments/Frame: {maxAssignmentsPerFrame}");
            if (GUILayout.Button("-") && maxAssignmentsPerFrame > 1) maxAssignmentsPerFrame--;
            if (GUILayout.Button("+") && maxAssignmentsPerFrame < 10) maxAssignmentsPerFrame++;
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label($"Frames Between: {framesBetweenAssignments}");
            if (GUILayout.Button("-") && framesBetweenAssignments > 1) framesBetweenAssignments--;
            if (GUILayout.Button("+") && framesBetweenAssignments < 20) framesBetweenAssignments++;
            GUILayout.EndHorizontal();

            // Toggle Buttons
            digTasksOnlyForImps = GUILayout.Toggle(digTasksOnlyForImps, "Dig Tasks Only For Imps");
            respectHighPriorityTasks = GUILayout.Toggle(respectHighPriorityTasks, "Respect High Priority Tasks");
            enableDetailedLogging = GUILayout.Toggle(enableDetailedLogging, "Detailed Logging");

            // Debug Buttons
            if (GUILayout.Button("🔍 Debug High Priority Tasks"))
            {
                DebugHighPriorityTasks();
            }

            if (GUILayout.Button("🧪 Test Imp Detection"))
            {
                TestImpDetection();
            }

            GUILayout.EndArea();
        }

        // === HILFKLASSEN ===

        private class ImpPriorityInfo
        {
            public UnitAI Imp;
            public float DistanceToNearestTask;
            public float Age;
            public bool IsWandering;

            private static List<Task> cachedDigTasks = new List<Task>();
            private static float lastDigTaskCacheUpdate = 0f;
            private const float DIG_TASK_CACHE_INTERVAL = 0.5f;

            public ImpPriorityInfo(UnitAI imp)
            {
                Imp = imp;
                Age = 0f; // Vereinfacht - könnte erweitert werden
                IsWandering = false; // Könnte durch Reflection ermittelt werden

                // NUR berechnen wenn Imp wirklich verfügbar ist
                if (imp.IsAvailable())
                {
                    DistanceToNearestTask = CalculateDistanceToNearestDigTask(imp);
                }
                else
                {
                    DistanceToNearestTask = float.MaxValue; // Beschäftigte Imps haben "unendliche" Distanz
                }
            }

            float CalculateDistanceToNearestDigTask(UnitAI imp)
            {
                // Cache nur Dig-Tasks für bessere Performance
                if (Time.time - lastDigTaskCacheUpdate > DIG_TASK_CACHE_INTERVAL)
                {
                    cachedDigTasks.Clear();
                    cachedDigTasks.AddRange(TaskManager.Instance.openTasks
                        .Where(t => !t.isCompleted && !t.isAssigned && t.type == DigManager.Instance.digTaskType));
                    lastDigTaskCacheUpdate = Time.time;
                }

                if (!cachedDigTasks.Any())
                    return float.MaxValue;

                var impPos = imp.transform.position;
                float nearestDistance = float.MaxValue;

                // Finde die 2 nähesten Dig-Tasks
                var nearbyTasks = cachedDigTasks
                    .OrderBy(t => Vector3.Distance(impPos, new Vector3(t.location.x, 0, t.location.y)))
                    .Take(2)
                    .ToList();

                foreach (var task in nearbyTasks)
                {
                    var taskWorldPos = new Vector3(task.location.x, 0, task.location.y);
                    float distance = Vector3.Distance(impPos, taskWorldPos);

                    if (distance < nearestDistance)
                    {
                        nearestDistance = distance;
                    }
                }

                return nearestDistance;
            }
        }

        private class TileTaskInfo
        {
            public int PendingTasks = 0;
            public float LastAssignmentTime = 0f;
        }
    }

    // === ImpController KOMPONENTE ===
    // Füge diese Komponente zu deinen Imps hinzu für bessere Erkennung

    public class ImpController : MonoBehaviour
    {
        [Header("Imp Configuration")]
        public string impType = "Worker";
        public float workEfficiency = 1.0f;

        void Awake()
        {
            // Automatisch Player Faction zuweisen
            var factionMember = GetComponent<FactionMember>();
            if (factionMember == null)
            {
                factionMember = gameObject.AddComponent<FactionMember>();
            }
            factionMember.faction = Faction.Player;

            // Imp Tag setzen
            if (!gameObject.CompareTag("Imp"))
            {
                gameObject.tag = "Imp";
            }
        }
    }
}
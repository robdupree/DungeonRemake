// Assets/Scripts02/Systems/Units/Core/CreatureAI.cs
using UnityEngine;

namespace DK
{
    /// <summary>
    /// Schlanke AI für Kreaturen, basiert auf UnitAI.
    /// - Keine Worker-Features (Graben/Gold etc. wird upstream gar nicht zugewiesen)
    /// - Nutzt die vorhandene Task- und Move-Logik aus UnitAI
    /// - Optional leichtes Umherwandern, wenn frei
    /// </summary>
    public class CreatureAI : UnitAI
    {
        [Header("Creature Tuning")]
        [Tooltip("Kreatur darf umherwandern, wenn keine Tasks anliegen")]
        public bool creaturesWanderWhenIdle = true;

        [Tooltip("Max. Distanz der Wanderziele für Kreaturen (weicher als Imps)")]
        public float creatureMaxWanderDistance = 6f;

        [Tooltip("Min. Distanz der Wanderziele")]
        public float creatureMinWanderDistance = 2f;

        [Tooltip("Wie häufig Kreaturen aus Idle ins Wandern gehen")]
        [Range(0f, 1f)]
        public float creatureWanderProbability = 0.06f;

        [Tooltip("Wie häufig Kreaturen das Wandern wieder beenden")]
        [Range(0f, 1f)]
        public float creatureStopWanderProbability = 0.25f;

        void Start()
        {
            // Einmalige Defaults für Kreaturen setzen (nutzt vorhandene Felder aus UnitAI)
            enableWanderBehavior = creaturesWanderWhenIdle;

            // Weicheres/kleineres Wanderfenster als bei Imps
            maxWanderDistance = creatureMaxWanderDistance;
            minWanderDistance = creatureMinWanderDistance;

            wanderProbability = creatureWanderProbability;
            stopWanderProbability = creatureStopWanderProbability;

            // Idle eher kurz und unauffällig
            minIdleTime = Mathf.Min(minIdleTime, 2f);
            maxIdleTime = Mathf.Min(maxIdleTime, 6f);

            // Tag/Layers helfen, dass TaskAssigner sie als „Nicht-Imp“ behandelt
            if (gameObject.tag != "Creature")
                gameObject.tag = "Creature";
        }

        /// <summary>
        /// Optionaler Helper: explizit alle Queues leeren, falls du sie hart in Idle/Wander zwingen willst.
        /// </summary>
        public void ForceCreatureIdle()
        {
            ClearTasks();
            if (enableWanderBehavior && IsAvailable())
            {
                // UnitAI hat bereits Wander/Idle-Logik – kein extra Code nötig
            }
        }
    }
}

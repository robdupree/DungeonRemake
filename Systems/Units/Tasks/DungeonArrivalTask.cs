// DungeonArrivalTask.cs - Task für neue Kreaturen
using UnityEngine;
using DK.Tasks;
using System.Linq;

namespace DK.Tasks
{
    /// <summary>
    /// Task für neue Kreaturen: Anmeldung am Dungeonherz + Lair-Platz bauen
    /// </summary>
    public class DungeonArrivalTask : ITask
    {
        private Transform dungeonHeart;
        private bool hasArrived = false;

        public DungeonArrivalTask()
        {
            dungeonHeart = FindDungeonHeart();
        }

        public void OnEnter(UnitAI ai)
        {
            Debug.Log($"[DungeonArrival] *** OnEnter() AUFGERUFEN für {ai.name} ***");
            Debug.Log($"[DungeonArrival] Dungeonherz: {(dungeonHeart != null ? dungeonHeart.name : "NULL")}");

            if (dungeonHeart == null)
            {
                Debug.LogError($"[DungeonArrival] KEIN DUNGEONHERZ für {ai.name}!");
                return;
            }

            Debug.Log($"[DungeonArrival] Starte Bewegung zu {dungeonHeart.position}");
            ai.MoveTo(dungeonHeart.position);
        }

        public bool UpdateTask(UnitAI ai)
        {
            Debug.Log($"[DungeonArrival] *** UpdateTask() AUFGERUFEN für {ai.name} ***");
            return false; // Erstmal nie beenden für Test
        }
        public void OnExit(UnitAI ai)
        {
            Debug.Log($"[DungeonArrival] {ai.name} Ankunftsprozess beendet");
        }

        private Transform FindDungeonHeart()
        {
            var heart = GameObject.FindGameObjectWithTag("DungeonHeart");
            return heart?.transform;
        }

        public static DungeonArrivalTask CreateForNewCreature()
        {
            return new DungeonArrivalTask();
        }

        private float startTime = Time.time;
    }
}
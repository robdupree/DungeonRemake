using UnityEngine;
using DK;

namespace DK.Tasks
{
    /// <summary>
    /// Task für die Eroberung von Assets (Portale, Tempel etc.)
    /// Erobert das GameObject direkt, nicht die Tiles darunter
    /// </summary>
    public class AssetConquestTask : ITask
    {
        private readonly ConquerableAsset asset;
        private Vector3 assignedPosition;
        private bool hasArrived = false;
        private bool isConquering = false;

        public AssetConquestTask(ConquerableAsset asset, Vector3 conquestPosition)
        {
            this.asset = asset;
            this.assignedPosition = conquestPosition;
        }

        public void OnEnter(UnitAI ai)
        {
            Debug.Log($"[{ai.name}] Startet Eroberung von {asset.assetName}");

            // Bewegung zur zugewiesenen Position
            ai.MoveTo(assignedPosition);

            hasArrived = false;
            isConquering = false;
        }

        public bool UpdateTask(UnitAI ai)
        {
            // Phase 1: Zur Eroberungsposition bewegen
            if (!hasArrived)
            {
                if (!ai.HasTrulyArrived())
                {
                    ai.MoveTo(assignedPosition);
                    return false;
                }

                hasArrived = true;
                isConquering = true;

                Debug.Log($"[{ai.name}] Beginnt Eroberung von {asset.assetName}");

                // Eroberungs-Animation
                if (ai.animator != null)
                {
                    ai.animator.SetBool("IsConquering", true);
                }

                return false;
            }

            // Phase 2: Eroberung durchführen (Asset selbst verwaltet Fortschritt)
            if (isConquering)
            {
                // Prüfe ob Asset noch eroberbar ist
                if (asset == null || asset.currentFaction == Faction.Player)
                {
                    Debug.Log($"[{ai.name}] Asset bereits erobert oder zerstört");
                    return true;
                }

                // Task läuft kontinuierlich - Asset selbst verwaltet Fortschritt und Abschluss
                return false;
            }

            return false;
        }

        public void OnExit(UnitAI ai)
        {
            Debug.Log($"[{ai.name}] Beendet Eroberungs-Task für {asset?.assetName ?? "Unknown"}");

            // Eroberungs-Animation stoppen
            if (ai.animator != null)
            {
                ai.animator.SetBool("IsConquering", false);
            }

            // Imp aus Asset-Eroberung entfernen
            if (asset != null)
            {
                asset.RemoveConqueror(ai.gameObject);
            }
        }
    }
}
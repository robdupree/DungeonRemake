using UnityEngine;
using DK.Tasks;
using UnityObject = UnityEngine.Object;
using UnityEngine.Tilemaps;

namespace DK.Tasks
{
    public class ConquerTask : ITask
    {
        private readonly Task dataTask;
        private readonly float tickInterval = 0.5f;
        private float tickTimer;
        private Vector3Int tilePos;
        private Vector3 worldPos;
        private bool hasArrived;
        private TileState originalTileState;

        public ConquerTask(Task taskData, float duration)
        {
            dataTask = taskData;
            tilePos = new Vector3Int(taskData.location.x, taskData.location.y, 0);
            tickTimer = tickInterval;
            hasArrived = false;
        }

        public void OnEnter(DK.UnitAI ai)
        {
            // Debug.Log($"[{ai.name}] ConquerTask.OnEnter für Tile {tilePos}");

            if (ai.tileController == null && DigManager.Instance != null)
                ai.tileController = DigManager.Instance.tileController;

            var manager = UnityObject.FindFirstObjectByType<ConquestManager>();
            if (manager == null || !manager.TryReserveTile(ai.gameObject, out var reservedPos))
            {
                Debug.LogWarning($"[{ai.name}] Konnte kein Tile für Eroberung reservieren");
                TaskManager.Instance.CompleteTask(dataTask);
                return;
            }

            tilePos = reservedPos;
            worldPos = ai.tileController.tilemap.GetCellCenterWorld(tilePos);

            // Speichere original TileState für später
            if (DigManager.Instance.tileMap.TryGetValue(tilePos, out var tileData))
            {
                originalTileState = tileData.State;
               // Debug.Log($"[{ai.name}] Erobere Tile {tilePos} mit State: {originalTileState}");
            }

            ai.MoveTo(worldPos);
        }

        public bool UpdateTask(DK.UnitAI ai)
        {
            var manager = UnityObject.FindFirstObjectByType<ConquestManager>();
            if (manager == null)
                return true;

            // Phase 1: Bewegung zum Tile
            if (!hasArrived)
            {
                ai.MoveTo(worldPos);
                if (!ai.IsAtDestination())
                    return false;

                hasArrived = true;
               // Debug.Log($"[{ai.name}] Angekommen bei Eroberungs-Tile {tilePos}");

                // Eroberungs-Animation starten
                if (ai.animator != null)
                {
                    ai.animator.SetBool("IsConquering", true);
                }

                return false;
            }

            // Phase 2: Eroberung durchführen
            tickTimer -= Time.deltaTime;
            if (tickTimer > 0f)
                return false;

            tickTimer = tickInterval;

            if (!DigManager.Instance.tileMap.TryGetValue(tilePos, out var tile))
            {
               //  Debug.LogWarning($"[{ai.name}] Tile {tilePos} existiert nicht mehr");
                return true;
            }

            // Eroberung durchführen
            bool destroyed = tile.ReduceHealth();
            if (destroyed)
            {
                CompleteConquest(ai, manager, tile);
                return true;
            }

            return false;
        }

        /// <summary>
        /// Schließt die Eroberung ab und konvertiert den Tile-Typ
        /// </summary>
        private void CompleteConquest(DK.UnitAI ai, ConquestManager manager, DungeonTileData tile)
        {
           //  Debug.Log($"[{ai.name}] Eroberung von {tilePos} abgeschlossen! Original State: {originalTileState}");

            // Konvertiere zu Player-State
            TileState newPlayerState = manager.ConvertToPlayerState(originalTileState);
            tile.State = newPlayerState;

            // Setze entsprechendes visuelles Tile
            TileBase newTile = manager.GetPlayerTileForState(newPlayerState);
            ai.tileController.tilemap.SetTile(tilePos, newTile);

            // Cleanup
            manager.FinishReservation(tilePos);
            TaskManager.Instance.CompleteTask(dataTask);

            // Debug.Log($"[{ai.name}] Tile {tilePos} konvertiert: {originalTileState} → {newPlayerState}");

            // Optional: Spezielle Effekte für verschiedene Raumtypen
            PlayConquestEffects(ai, originalTileState);
        }

        /// <summary>
        /// Spielt eroberungs-spezifische Effekte ab
        /// </summary>
        private void PlayConquestEffects(DK.UnitAI ai, TileState conqueredState)
        {
            string effectType = conqueredState switch
            {
                TileState.Room_Portal_Neutral => "Portal Conquered",
                TileState.Room_Temple_Neutral => "Temple Conquered",
                TileState.Room_Library_Neutral => "Library Conquered",
                TileState.Room_Armory_Neutral => "Armory Conquered",
                TileState.Floor_Neutral => "Floor Conquered",
                _ => "Unknown Conquered"
            };

            Debug.Log($"[ConquerTask] {effectType} Effekte bei {worldPos}");

            // Hier könntest du raumspezifische Partikel, Sounds etc. hinzufügen
            // Zum Beispiel:
            // - Portal: Teleportations-Effekt
            // - Tempel: Magische Glitzer-Partikel
            // - Bibliothek: Buch-Seiten-Effekt
            // - Waffenkammer: Metall-Klingel-Sound
        }

        public void OnExit(DK.UnitAI ai)
        {
            // Debug.Log($"[{ai.name}] ConquerTask.OnExit für Tile {tilePos}");

            // Eroberungs-Animation stoppen
            if (ai.animator != null)
            {
                ai.animator.SetBool("IsConquering", false);
            }
        }
    }
}

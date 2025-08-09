using System.Collections.Generic;
using UnityEngine;

public class TileMonitorVisualizer : MonoBehaviour
{
    private static HashSet<Vector3Int> recentChanges = new();
    private static float displayTime = 3f;
    private static Dictionary<Vector3Int, float> timers = new();

    public static void MarkTile(Vector3Int pos)
    {
        recentChanges.Add(pos);
        timers[pos] = Time.time;
    }

    void OnDrawGizmos()
    {
        Gizmos.color = Color.yellow;

        foreach (var pos in recentChanges)
        {
            if (Time.time - timers[pos] > displayTime) continue;

            Vector3 world = DigManager.Instance.tileController.tilemap.CellToWorld(pos) + new Vector3(0.5f, 0.1f, 0.5f);
            Gizmos.DrawWireCube(world, Vector3.one * 0.9f);
        }

        // Cleanup veralteter Einträge
        var toRemove = new List<Vector3Int>();
        foreach (var kvp in timers)
        {
            if (Time.time - kvp.Value > displayTime)
                toRemove.Add(kvp.Key);
        }

        foreach (var key in toRemove)
        {
            timers.Remove(key);
            recentChanges.Remove(key);
        }
    }
}

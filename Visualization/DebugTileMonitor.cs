using System.IO;
using UnityEngine;

public static class DebugTileMonitor
{
    public static bool Enabled = true;
    private static string logFilePath;

    static DebugTileMonitor()
    {
        logFilePath = Path.Combine(Application.persistentDataPath, "TileStateLog.txt");
        File.WriteAllText(logFilePath, "Tile State Log Start\n");
    }

    public static void LogStateChange(Vector3Int pos, TileState oldState, TileState newState, string source = "Unknown")
    {
        if (!Enabled) return;

        string message = $"[TileMonitor] {source} änderte {pos} von {oldState} zu {newState} (Frame {Time.frameCount})";

        // Debug.Log(message);
        File.AppendAllText(logFilePath, message + "\n");

        TileMonitorVisualizer.MarkTile(pos);
    }
}

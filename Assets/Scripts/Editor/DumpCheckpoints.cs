using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public class DumpCheckpoints
{
    static DumpCheckpoints()
    {
        Dump();
        DumpPlayers();
    }

    [MenuItem("Tools/Dump Checkpoints")]
    public static void Dump()
    {
        var cps = Object.FindObjectsByType<CheckpointInteraction>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        string report = "=== CHECKPOINT REPORT ===\n";
        foreach(var cp in cps)
        {
            report += $"GameObject: {cp.gameObject.name} | ID: {cp.CheckpointID} | DisplayName: {cp.DisplayName} | Pos: {cp.transform.position}\n";
        }
        Debug.Log(report);
    }

    [MenuItem("Tools/Dump Players")]
    public static void DumpPlayers()
    {
        var players = GameObject.FindGameObjectsWithTag("Player");
        string report = "=== PLAYER REPORT ===\n";
        foreach(var p in players)
        {
            report += $"GameObject: {p.name} | Pos: {p.transform.position} | Active: {p.activeInHierarchy}\n";
        }
        
        var walks = Object.FindObjectsByType<PlayerWalk>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        report += "\n=== PLAYERWALK REPORT ===\n";
        foreach(var w in walks)
        {
            report += $"GameObject: {w.gameObject.name} | Pos: {w.transform.position} | Active: {w.gameObject.activeInHierarchy}\n";
        }
        
        Debug.Log(report);
    }
}

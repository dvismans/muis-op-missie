// Testhulp voor Muis op Missie: voert opdrachten uit het bestand MomTest/go.txt (in de projectmap) uit,
// zodat het spel getest kan worden zonder in Unity te klikken. Opdrachten: refresh, play, stop.
#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class MomAuto
{
    static double next;
    static MomAuto() { EditorApplication.update += Tick; }
    static void Tick()
    {
        if (EditorApplication.timeSinceStartup < next) return; next = EditorApplication.timeSinceStartup + 0.5;
        try
        {
            string dir = Path.Combine(Path.GetDirectoryName(Application.dataPath), "MomTest"), trig = Path.Combine(dir, "go.txt");
            if (!File.Exists(trig)) return;
            string cmd = File.ReadAllText(trig).Trim(); File.Delete(trig);
            if (cmd == "refresh") AssetDatabase.Refresh();
            else if (cmd == "play") { if (!EditorApplication.isPlaying) EditorApplication.EnterPlaymode(); }
            else if (cmd == "stop") { if (EditorApplication.isPlaying) EditorApplication.ExitPlaymode(); }
            File.WriteAllText(Path.Combine(dir, "done.txt"), cmd + " " + DateTime.Now.ToString("HH:mm:ss") + " playing=" + EditorApplication.isPlaying + " compiling=" + EditorApplication.isCompiling);
        }
        catch (Exception ex) { Debug.LogWarning("MomAuto: " + ex.Message); }
    }
}
#endif

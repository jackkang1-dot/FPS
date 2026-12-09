using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;

// Editor-only helper. It never goes into the built game.
// Dragging a clip onto an object adds a second Audio Source to it. This removes the music copy
// that ended up on the Terrain, so only the Music object plays it (at the volume you set).
public static class MusicCleanup
{
    [MenuItem("Tools/Audio/Remove Extra Music From Terrain")]
    static void Cleanup()
    {
        string report = "MUSIC CLEANUP\n";
        foreach (AudioSource src in Resources.FindObjectsOfTypeAll<AudioSource>())
        {
            if (EditorUtility.IsPersistent(src) || !src.gameObject.scene.IsValid()) { continue; }
            string clip = src.clip != null ? src.clip.name : "no clip";
            if (src.GetComponent<Terrain>() != null && src.clip != null && src.clip.name.Contains("Horror Music"))
            {
                report += "removed from " + src.gameObject.name + ": " + clip + " (volume " + src.volume + ")\n";
                Undo.DestroyObjectImmediate(src);
                continue;
            }
            if (src.clip != null && !src.gameObject.name.StartsWith("Raptor"))
            {
                report += "kept " + src.gameObject.name + ": " + clip + " | volume " + src.volume + " | loop " + src.loop + " | play on awake " + src.playOnAwake + " | enabled " + src.enabled + "\n";
            }
        }
        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        report += "scene saved\n";
        Debug.Log(report);
        File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "../FinalBuilds/music.txt")), report);
    }
}

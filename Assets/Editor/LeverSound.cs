using UnityEngine;
using UnityEditor;
using UnityEngine.Networking;
using UnityEditor.SceneManagement;
using System.IO;

// Editor-only helper. It never goes into the built game.
// Step 1 downloads a free lever-action sound (Pixabay, "Lever action cocking 2", no credit required) to FinalBuilds/lever_raw.mp3.
// Step 2 puts Assets/Audio/LeverCycle.wav on the lever-action rifle's Cycle Sounds slot.
public static class LeverSound
{
    const string Url = "https://cdn.pixabay.com/audio/2022/03/10/audio_6b51617f64.mp3";
    static UnityWebRequest request;

    static string Out(string name)
    {
        return Path.GetFullPath(Path.Combine(Application.dataPath, "../FinalBuilds/" + name));
    }

    [MenuItem("Tools/Audio/Lever 1 - Download Lever Sound")]
    static void Download()
    {
        request = UnityWebRequest.Get(Url);
        request.SendWebRequest();
        EditorApplication.update += Poll;
    }

    static void Poll()
    {
        if (!request.isDone) { return; }
        EditorApplication.update -= Poll;
        string report;
        if (request.result == UnityWebRequest.Result.Success)
        {
            byte[] data = request.downloadHandler.data;
            File.WriteAllBytes(Out("lever_raw.mp3"), data);
            report = "downloaded " + data.Length + " bytes";
        }
        else
        {
            report = "FAILED " + request.responseCode + " " + request.error;
        }
        request.Dispose();
        File.WriteAllText(Out("lever.txt"), report + "\n");
        Debug.Log("Lever sound: " + report);
    }

    [MenuItem("Tools/Audio/Lever 2 - Hook Up Lever Sound")]
    static void HookUp()
    {
        AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/LeverCycle.wav");
        string report = clip == null ? "MISSING Assets/Audio/LeverCycle.wav\n" : "clip " + clip.name + " " + clip.length.ToString("0.00") + "s\n";
        if (clip != null)
        {
            foreach (Weapon w in Resources.FindObjectsOfTypeAll<Weapon>())
            {
                if (EditorUtility.IsPersistent(w) || !w.gameObject.scene.IsValid()) { continue; }
                SerializedObject so = new SerializedObject(w);
                SerializedProperty type = so.FindProperty("ammoType");
                string typeName = type.enumNames[type.enumValueIndex];
                SerializedProperty cycle = so.FindProperty("cycleSounds");
                if (typeName == "Rifle4570")
                {
                    cycle.arraySize = 1;
                    cycle.GetArrayElementAtIndex(0).objectReferenceValue = clip;
                }
                so.ApplyModifiedProperties();
                report += w.name + " (" + typeName + "): cycle sounds " + cycle.arraySize + ", delay " + so.FindProperty("cycleDelay").floatValue + ", cooldown " + so.FindProperty("shotCooldown").floatValue + "\n";
            }
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            report += "scene saved\n";
        }
        File.WriteAllText(Out("lever.txt"), report);
        Debug.Log(report);
    }
}

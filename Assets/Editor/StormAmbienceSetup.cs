using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;

// Editor-only helper. It never goes into the built game.
// Downloads a free storm ambience loop ("rain and thunders" by kindland, OpenGameArt, CC0 license, no credit needed)
// into Assets/Audio, then adds a StormAmbience object to the level with an Audio Source that loops it quietly.
public static class StormAmbienceSetup
{
    const string Url = "https://opengameart.org/sites/default/files/Dark_Rainy_Night%28ambience%29.ogg";
    const string ClipPath = "Assets/Audio/StormAmbience.ogg";
    const string LevelScene = "Assets/Scenes/Terrain.unity";

    static UnityWebRequest request;

    [MenuItem("Tools/Audio/Add Storm Ambience")]
    static void AddStormAmbience()
    {
        if (request != null) { Debug.LogWarning("The storm sound is still downloading."); return; }
        if (File.Exists(FullPath(ClipPath))) { Setup(); return; }
        request = UnityWebRequest.Get(Url);
        request.SendWebRequest();
        EditorApplication.update += WaitForDownload;
        Debug.Log("STORM AMBIENCE downloading " + Url);
    }

    // Checks every editor frame until the download finishes.
    static void WaitForDownload()
    {
        if (!request.isDone) { return; }
        EditorApplication.update -= WaitForDownload;
        UnityWebRequest done = request;
        request = null;

        if (done.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError("STORM AMBIENCE download failed: " + done.error);
            done.Dispose();
            return;
        }
        byte[] data = done.downloadHandler.data;
        done.Dispose();

        // An Ogg sound file always starts with the letters "OggS". Anything else means the download went wrong.
        if (data.Length < 100000 || data[0] != 'O' || data[1] != 'g' || data[2] != 'g' || data[3] != 'S')
        {
            Debug.LogError("STORM AMBIENCE the download wasn't a sound file (" + data.Length + " bytes). Nothing was saved.");
            return;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(FullPath(ClipPath)));
        File.WriteAllBytes(FullPath(ClipPath), data);
        AssetDatabase.ImportAsset(ClipPath);
        Setup();
    }

    static void Setup()
    {
        // Long background sounds stream from disk instead of loading all at once.
        AudioImporter importer = (AudioImporter)AssetImporter.GetAtPath(ClipPath);
        AudioImporterSampleSettings settings = importer.defaultSampleSettings;
        settings.loadType = AudioClipLoadType.Streaming;
        importer.defaultSampleSettings = settings;
        importer.SaveAndReimport();
        AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(ClipPath);

        // Make sure the level is the open scene. Unity asks to save any other scene with changes first.
        Scene level = SceneManager.GetActiveScene();
        if (level.path != LevelScene)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) { return; }
            level = EditorSceneManager.OpenScene(LevelScene, OpenSceneMode.Single);
        }

        GameObject ambience = GameObject.Find("StormAmbience");
        if (ambience == null)
        {
            ambience = new GameObject("StormAmbience");
            Undo.RegisterCreatedObjectUndo(ambience, "Add Storm Ambience");
        }
        AudioSource source = ambience.GetComponent<AudioSource>();
        if (source == null) { source = Undo.AddComponent<AudioSource>(ambience); }

        source.clip = clip;
        source.loop = true;          // plays over and over
        source.playOnAwake = true;   // starts when the level loads
        source.spatialBlend = 0f;    // 2D: same volume everywhere on the map
        source.volume = 0.3f;        // quiet, so it sits under everything else

        EditorSceneManager.MarkSceneDirty(level);
        EditorSceneManager.SaveScene(level);
        Selection.activeGameObject = ambience;
        Debug.Log("STORM AMBIENCE added to " + level.name + ": looping " + (clip != null ? clip.name + " (" + clip.length.ToString("F0") + "s)" : "NO CLIP") + " at volume 0.3, scene saved.");
    }

    // Turns a project path like Assets/... into a full path on disk.
    static string FullPath(string projectPath)
    {
        return Path.GetFullPath(Path.Combine(Application.dataPath, "..", projectPath));
    }
}

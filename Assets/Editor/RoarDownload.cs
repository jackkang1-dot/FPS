using UnityEngine;
using UnityEditor;
using UnityEngine.Networking;
using System.IO;

// Editor-only helper. It never goes into the built game.
// Downloads two free Pixabay T-Rex roars (GSMsea, no credit required) to the FinalBuilds folder so they can be edited.
public static class RoarDownload
{
    static readonly string[] Urls = {
        "https://cdn.pixabay.com/audio/2025/10/29/audio_fa4ea09280.mp3",   // Dinosaur Roar, T-Rex Dragon, Reptile, Large Animal (4s)
        "https://cdn.pixabay.com/audio/2025/10/29/audio_62327f1a61.mp3"    // Same creator: Dinosaur Roar, T. Rex, Many Versions (1m40s)
    };
    static UnityWebRequest request;
    static int index;
    static string report;

    [MenuItem("Tools/Audio/Download T-Rex Roars")]
    static void Download()
    {
        index = 0;
        report = "";
        Next();
    }

    static void Next()
    {
        request = UnityWebRequest.Get(Urls[index]);
        request.SendWebRequest();
        EditorApplication.update += Poll;
    }

    static void Poll()
    {
        if (!request.isDone) { return; }
        EditorApplication.update -= Poll;
        string outPath = Path.GetFullPath(Path.Combine(Application.dataPath, "../FinalBuilds/trex_raw" + (index + 1) + ".mp3"));
        if (request.result == UnityWebRequest.Result.Success)
        {
            File.WriteAllBytes(outPath, request.downloadHandler.data);
            report += "trex_raw" + (index + 1) + ": " + request.downloadHandler.data.Length + " bytes\n";
        }
        else
        {
            report += "trex_raw" + (index + 1) + ": FAILED " + request.responseCode + " " + request.error + "\n";
        }
        request.Dispose();
        index++;
        if (index < Urls.Length) { Next(); return; }
        File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "../FinalBuilds/trex.txt")), report);
        Debug.Log(report);
    }
}

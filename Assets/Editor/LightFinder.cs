using UnityEngine;
using UnityEditor;
using System.IO;
using System.Text;

// Editor-only helper. Lists anything in the project that sounds like a strobing or flickering light,
// plus every light in the open scene and any scripts or animators on it. Saves to FinalBuilds/lights.txt.
public static class LightFinder
{
    [MenuItem("Tools/Lights/Find Strobe and Flicker Lights")]
    static void Find()
    {
        StringBuilder sb = new StringBuilder("PROJECT ASSETS\n");
        string[] words = { "strobe", "flicker", "blink", "alarm", "siren", "emergency", "beacon", "pulse", "flash", "warning", "rotating", "spinning" };
        foreach (string guid in AssetDatabase.FindAssets("", new[] { "Assets" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            string name = Path.GetFileNameWithoutExtension(path).ToLower();
            foreach (string w in words)
            {
                if (name.Contains(w) && !AssetDatabase.IsValidFolder(path)) { sb.Append(path + "\n"); break; }
            }
        }
        sb.Append("\nLIGHTS IN SCENE\n");
        foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include))
        {
            string scripts = "";
            foreach (Component c in l.GetComponents<Component>())
            {
                if (c is MonoBehaviour || c is Animator || c is Animation) { scripts += c.GetType().Name + " "; }
            }
            string p = l.name;
            for (Transform t = l.transform.parent; t != null; t = t.parent) { p = t.name + "/" + p; }
            sb.Append(p + " | " + l.type + " | active " + l.gameObject.activeInHierarchy + " | " + scripts + "\n");
        }
        File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "../FinalBuilds/lights.txt")), sb.ToString());
        Debug.Log(sb.ToString());
    }
}

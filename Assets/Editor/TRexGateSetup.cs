using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;

// Editor-only helper. It never goes into the built game.
// Select the gate, then run this. It moves the T-Rex Scare trigger zone to the gate,
// makes the roar come from your TRexRoar object, and makes it wait for the generator.
public static class TRexGateSetup
{
    [MenuItem("Tools/Audio/Move T-Rex Trigger To Selected Gate")]
    static void Move()
    {
        GameObject gate = Selection.activeGameObject;
        GameObject scare = GameObject.Find("T-Rex Scare");
        GameObject roarObject = GameObject.Find("TRexRoar");
        if (gate == null || !gate.scene.IsValid() || gate == scare || gate == roarObject)
        {
            EditorUtility.DisplayDialog("T-Rex Trigger", "Select the gate in the Hierarchy or Scene view, then run this again.", "OK");
            return;
        }
        if (scare == null) { EditorUtility.DisplayDialog("T-Rex Trigger", "Couldn't find the T-Rex Scare object.", "OK"); return; }
        string report = "T-REX GATE\n";

        // The roar comes from your TRexRoar object. It only plays when the trigger tells it to.
        AudioSource src = null;
        if (roarObject != null)
        {
            src = roarObject.GetComponent<AudioSource>();
            if (src == null) { src = Undo.AddComponent<AudioSource>(roarObject); }
            Undo.RecordObject(src, "T-Rex roar source");
            src.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/TRexRoar.wav");
            src.playOnAwake = false;
            src.loop = false;
            src.volume = 1f;
            src.spatialBlend = 1f;
            src.minDistance = 40f;
            src.maxDistance = 400f;
            src.rolloffMode = AudioRolloffMode.Logarithmic;
            report += "roar comes from TRexRoar at " + roarObject.transform.position.ToString("0") + "\n";

            // Remove the extra sound object the first tool made.
            Transform extra = scare.transform.Find("T-Rex Roar Sound");
            if (extra != null) { Undo.DestroyObjectImmediate(extra.gameObject); report += "removed the extra T-Rex Roar Sound\n"; }
        }
        else
        {
            Transform extra = scare.transform.Find("T-Rex Roar Sound");
            if (extra != null) { src = extra.GetComponent<AudioSource>(); }
            report += "no TRexRoar object found, kept the sound behind the first object\n";
        }

        // Move the trigger zone onto the gate: the gate's size plus 8 m around it.
        Bounds b = new Bounds(gate.transform.position, Vector3.one);
        foreach (Renderer r in gate.GetComponentsInChildren<Renderer>()) { b.Encapsulate(r.bounds); }
        foreach (Collider c in gate.GetComponentsInChildren<Collider>()) { b.Encapsulate(c.bounds); }
        Undo.RecordObject(scare.transform, "Move T-Rex trigger");
        // Keep the sound where it is while the parent moves.
        Vector3 srcPos = src != null ? src.transform.position : Vector3.zero;
        scare.transform.position = new Vector3(b.center.x, b.min.y, b.center.z);
        if (src != null && src.transform.IsChildOf(scare.transform)) { src.transform.position = srcPos; }
        BoxCollider zone = scare.GetComponent<BoxCollider>();
        Undo.RecordObject(zone, "Resize T-Rex trigger");
        zone.isTrigger = true;
        zone.center = new Vector3(0f, 4f, 0f);
        zone.size = new Vector3(b.size.x + 16f, 12f, b.size.z + 16f);

        // Hook up the roar sound and the generator.
        RoarTrigger trigger = scare.GetComponent<RoarTrigger>();
        Generator generator = Object.FindAnyObjectByType<Generator>();
        SerializedObject so = new SerializedObject(trigger);
        so.FindProperty("roarSource").objectReferenceValue = src;
        so.FindProperty("generator").objectReferenceValue = generator;
        so.ApplyModifiedProperties();

        report += "gate: " + gate.name + " (size " + b.size.ToString("0") + ")\n";
        report += "trigger zone: center " + zone.bounds.center.ToString("0") + " size " + zone.size.ToString("0") + "\n";
        report += "waits for generator: " + (generator != null ? generator.name : "NONE FOUND") + "\n";
        report += "roar source: " + (src != null ? src.name + " clip " + (src.clip != null ? src.clip.name : "MISSING") + ", play on awake " + src.playOnAwake : "MISSING") + "\n";
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null && zone.bounds.Contains(player.transform.position)) { report += "WARNING: the player starts inside the zone.\n"; }
        if (b.size.x > 150f || b.size.z > 150f) { report += "WARNING: the selected object is very large. Select just the gate.\n"; }

        EditorSceneManager.MarkSceneDirty(scare.scene);
        EditorSceneManager.SaveScene(scare.scene);
        report += "scene saved\n";
        Selection.activeGameObject = scare;
        Debug.Log(report);
        File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "../FinalBuilds/trex_gate.txt")), report);
    }

    // The roar is far from the gate, so stretch the full-volume distance to reach it.
    [MenuItem("Tools/Audio/Make T-Rex Roar Full Volume At Gate")]
    static void Louder()
    {
        GameObject scare = GameObject.Find("T-Rex Scare");
        GameObject roarObject = GameObject.Find("TRexRoar");
        if (scare == null || roarObject == null) { Debug.Log("T-Rex Scare or TRexRoar not found."); return; }
        AudioSource src = roarObject.GetComponent<AudioSource>();
        Vector3 zoneCenter = scare.GetComponent<BoxCollider>().bounds.center;
        float distance = Vector3.Distance(roarObject.transform.position, zoneCenter);
        Undo.RecordObject(src, "T-Rex roar volume");
        src.minDistance = distance * 1.1f;
        src.maxDistance = distance * 4f;
        EditorSceneManager.MarkSceneDirty(scare.scene);
        EditorSceneManager.SaveScene(scare.scene);
        string report = "T-REX VOLUME\ndistance from roar to gate: " + distance.ToString("0") + "m\nfull volume out to: " + src.minDistance.ToString("0") + "m\nscene saved\n";
        Debug.Log(report);
        File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "../FinalBuilds/trex_volume.txt")), report);
    }
}

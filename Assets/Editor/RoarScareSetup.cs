using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;

// Editor-only helper. It never goes into the built game.
// Select the object the roar should come from (the pen wall, for example), then run this.
// It adds a 3D roar sound behind that object and a trigger zone around it that plays the roar
// and shakes the camera the first time the player walks in (using the RoarTrigger script).
public static class RoarScareSetup
{
    const string ClipPath = "Assets/Audio/TRexRoar.wav";

    [MenuItem("Tools/Audio/Place T-Rex Scare At Selected Object")]
    static void Place()
    {
        GameObject target = Selection.activeGameObject;
        if (target == null || !target.scene.IsValid())
        {
            EditorUtility.DisplayDialog("T-Rex Scare", "Select the wall or object in the Hierarchy that the roar should come from, then run this again.", "OK");
            return;
        }

        // How big the selected object is, from its renderers and colliders.
        Bounds b = new Bounds(target.transform.position, Vector3.one);
        foreach (Renderer r in target.GetComponentsInChildren<Renderer>()) { b.Encapsulate(r.bounds); }
        foreach (Collider c in target.GetComponentsInChildren<Collider>()) { b.Encapsulate(c.bounds); }

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        Transform cameraRoot = player != null ? player.transform.Find("PlayerCameraRoot") : null;
        AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(ClipPath);

        // Remove an earlier scare so running this twice doesn't make two.
        GameObject old = GameObject.Find("T-Rex Scare");
        if (old != null) { Undo.DestroyObjectImmediate(old); }

        GameObject scare = new GameObject("T-Rex Scare");
        Undo.RegisterCreatedObjectUndo(scare, "Place T-Rex Scare");
        scare.transform.position = new Vector3(b.center.x, b.min.y, b.center.z);

        // The roar comes from the far side of the object, as seen from the player's start.
        GameObject sound = new GameObject("T-Rex Roar Sound");
        sound.transform.SetParent(scare.transform, false);
        Vector3 away = player != null ? (b.center - player.transform.position) : Vector3.forward;
        away.y = 0f;
        if (away.sqrMagnitude < 0.01f) { away = Vector3.forward; }
        away.Normalize();
        float behind = Mathf.Max(b.extents.x, b.extents.z) + 15f;
        sound.transform.position = new Vector3(b.center.x, b.max.y + 3f, b.center.z) + away * behind;
        AudioSource src = sound.AddComponent<AudioSource>();
        src.clip = clip;
        src.playOnAwake = false;
        src.loop = false;
        src.volume = 1f;
        src.spatialBlend = 1f;      // 3D, so it comes from that direction
        src.minDistance = 40f;      // stays loud out to 40 m
        src.maxDistance = 400f;
        src.rolloffMode = AudioRolloffMode.Logarithmic;

        // The trigger zone: the object's footprint plus 20 m around it.
        BoxCollider zone = scare.AddComponent<BoxCollider>();
        zone.isTrigger = true;
        zone.center = new Vector3(0f, 5f, 0f);
        zone.size = new Vector3(b.size.x + 40f, 20f, b.size.z + 40f);

        RoarTrigger trigger = scare.AddComponent<RoarTrigger>();
        SerializedObject so = new SerializedObject(trigger);
        so.FindProperty("roarSource").objectReferenceValue = src;
        so.FindProperty("cameraRoot").objectReferenceValue = cameraRoot;
        so.FindProperty("shakeDuration").floatValue = 3f;
        so.ApplyModifiedProperties();

        string report = "T-REX SCARE\n";
        report += "around: " + target.name + " (size " + b.size.ToString("0") + ")\n";
        report += "trigger zone: center " + zone.bounds.center.ToString("0") + " size " + zone.size.ToString("0") + "\n";
        report += "roar sound at: " + sound.transform.position.ToString("0") + "\n";
        report += "clip: " + (clip != null ? clip.name + " " + clip.length.ToString("0.0") + "s" : "MISSING") + "\n";
        report += "camera root: " + (cameraRoot != null ? cameraRoot.name : "MISSING") + "\n";
        if (player != null && zone.bounds.Contains(player.transform.position)) { report += "WARNING: the player starts inside the zone, so it would roar right away. Pick an object farther from the start.\n"; }
        if (b.size.x > 250f || b.size.z > 250f) { report += "WARNING: that object is very large, so the zone covers most of the map. Select a single wall instead.\n"; }

        EditorSceneManager.MarkSceneDirty(scare.scene);
        EditorSceneManager.SaveScene(scare.scene);
        report += "scene saved\n";
        Selection.activeGameObject = scare;
        Debug.Log(report);
        File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "../FinalBuilds/trex_scare.txt")), report);
    }
}

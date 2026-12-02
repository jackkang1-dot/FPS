using UnityEngine;
using UnityEditor;
using System.Text;

// Editor-only helper. Prints how each door in the scene is built (size, children, colliders) to the Console.
public static class DoorReport
{
    [MenuItem("Tools/Doors/Report Doors")]
    static void Report()
    {
        StringBuilder sb = new StringBuilder("DOOR REPORT\n");
        foreach (Transform t in Object.FindObjectsByType<Transform>())
        {
            if (!t.name.ToLower().Contains("door")) { continue; }
            string path = t.name;
            for (Transform p = t.parent; p != null; p = p.parent) { path = p.name + "/" + path; }
            sb.Append("== " + path + " | pos " + t.position.ToString("F2") + " rotY " + t.eulerAngles.y.ToString("F0") + " scale " + t.lossyScale.ToString("F2") + " children " + t.childCount + "\n");
            MeshFilter mf = t.GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != null) { sb.Append("   mesh " + mf.sharedMesh.name + " localBounds c" + mf.sharedMesh.bounds.center.ToString("F2") + " s" + mf.sharedMesh.bounds.size.ToString("F2") + "\n"); }
            Renderer r = t.GetComponent<Renderer>();
            if (r != null) { sb.Append("   worldBounds c" + r.bounds.center.ToString("F2") + " s" + r.bounds.size.ToString("F2") + "\n"); }
            foreach (Collider c in t.GetComponents<Collider>()) { sb.Append("   collider " + c.GetType().Name + " trigger=" + c.isTrigger + " bounds s" + c.bounds.size.ToString("F2") + "\n"); }
            foreach (MonoBehaviour m in t.GetComponents<MonoBehaviour>()) { if (m != null) sb.Append("   script " + m.GetType().Name + "\n"); }
            foreach (Transform child in t) { sb.Append("   child " + child.name + "\n"); }
        }
        Debug.Log(sb.ToString());
        System.IO.File.WriteAllText(System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "../FinalBuilds/door_report.txt")), sb.ToString());
    }

    // Casts rays straight through the selected door's doorway from both sides, at several heights,
    // and lists everything solid they hit (other than the door itself). Saves to FinalBuilds/door_probe.txt.
    [MenuItem("Tools/Doors/Probe Selected Doorway")]
    static void Probe()
    {
        GameObject door = Selection.activeGameObject;
        if (door == null || door.GetComponent<MeshFilter>() == null) { Debug.LogWarning("Select the moving part of a door."); return; }
        Physics.SyncTransforms();

        Bounds b = door.GetComponent<MeshFilter>().sharedMesh.bounds;
        bool widthAlongX = b.size.x >= b.size.z;
        Vector3 center = door.transform.TransformPoint(b.center);
        Vector3 across = (widthAlongX ? door.transform.forward : door.transform.right); across.y = 0; across.Normalize();
        Vector3 along = Vector3.Cross(Vector3.up, across).normalized;
        float bottom = door.GetComponent<Renderer>().bounds.min.y;
        float width = (widthAlongX ? b.size.x * door.transform.lossyScale.x : b.size.z * door.transform.lossyScale.z);

        StringBuilder sb = new StringBuilder("DOOR PROBE " + door.name + " center " + center.ToString("F2") + " across " + across.ToString("F2") + " width " + width.ToString("F2") + "\n");
        float[] heights = { 0.3f, 1.0f, 1.7f };
        float[] sides = { -0.35f, 0f, 0.35f };
        foreach (float dir in new float[] { 1f, -1f })
        {
            foreach (float h in heights)
            {
                foreach (float s in sides)
                {
                    Vector3 start = new Vector3(center.x, bottom + h, center.z) + along * (s * width) - across * dir * 4f;
                    RaycastHit[] hits = Physics.RaycastAll(start, across * dir, 8f, ~0, QueryTriggerInteraction.Ignore);
                    System.Array.Sort(hits, (x, y) => x.distance.CompareTo(y.distance));
                    sb.Append((dir > 0 ? "dir+ " : "dir- ") + "h" + h + " s" + s + ": ");
                    foreach (RaycastHit hit in hits)
                    {
                        if (hit.collider.transform == door.transform) { sb.Append("[door] "); continue; }
                        string path = hit.collider.name;
                        for (Transform p = hit.collider.transform.parent; p != null; p = p.parent) { path = p.name + "/" + path; }
                        sb.Append(path + " (" + hit.collider.GetType().Name + ") @" + hit.distance.ToString("F2") + "  ");
                    }
                    sb.Append("\n");
                }
            }
        }
        Debug.Log(sb.ToString());
        System.IO.File.WriteAllText(System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "../FinalBuilds/door_probe.txt")), sb.ToString());
    }
}

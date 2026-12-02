using UnityEngine;
using UnityEditor;
using System.Text;
using System.IO;

// Editor-only helper for laying out the server room. It never goes into the built game.
// Select one Server Rack in the room, then use the Tools > Server Room menu.
public static class ServerRoomFiller
{
    // Finds how far the walls are from the selected rack in each direction and prints it to the Console.
    [MenuItem("Tools/Server Room/Measure From Selected")]
    static void Measure()
    {
        GameObject rack = Selection.activeGameObject;
        if (rack == null) { Debug.LogWarning("Select a Server Rack first."); return; }

        Vector3 origin = rack.transform.position + Vector3.up * 1f;
        StringBuilder report = new StringBuilder("SERVER ROOM MEASURE from " + rack.name + " at " + rack.transform.position.ToString("F2") + "\n");
        Vector3[] directions = { Vector3.right, Vector3.left, Vector3.forward, Vector3.back };
        string[] names = { "+X", "-X", "+Z", "-Z" };

        for (int i = 0; i < directions.Length; i++)
        {
            RaycastHit[] hits = Physics.RaycastAll(origin, directions[i], 200f, ~0, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            report.Append(names[i] + ": ");
            int shown = 0;
            foreach (RaycastHit hit in hits)
            {
                if (hit.collider.transform.IsChildOf(rack.transform)) { continue; }
                report.Append(hit.collider.name + " @ " + hit.distance.ToString("F2") + "m (point " + hit.point.ToString("F2") + ")  ");
                shown++;
                if (shown >= 3) { break; }
            }
            if (shown == 0) { report.Append("nothing within 200m"); }
            report.Append("\n");
        }
        Debug.Log(report.ToString());
    }

    // Takes a straight-down picture of the building the selected rack is in, and saves it to FinalBuilds/server_room_map.png.
    [MenuItem("Tools/Server Room/Snapshot Map")]
    static void SnapshotMap()
    {
        GameObject rack = Selection.activeGameObject;
        if (rack == null) { Debug.LogWarning("Select a Server Rack first."); return; }

        // Find the building by casting a ray sideways from the rack and taking the first wall it hits.
        Vector3 origin = rack.transform.position + Vector3.up * 1f;
        RaycastHit[] hits = Physics.RaycastAll(origin, Vector3.right, 200f, ~0, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        Collider building = null;
        foreach (RaycastHit hit in hits)
        {
            if (hit.collider.transform.IsChildOf(rack.transform)) { continue; }
            building = hit.collider;
            break;
        }
        if (building == null) { Debug.LogWarning("No wall found."); return; }

        Bounds b = building.bounds;
        float size = Mathf.Max(b.extents.x, b.extents.z) + 2f;
        int pixels = 2048;

        GameObject camObject = new GameObject("TempMapCamera");
        Camera cam = camObject.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = size;
        cam.transform.position = new Vector3(b.center.x, b.max.y + 20f, b.center.z);
        cam.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 200f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.magenta;

        RenderTexture rt = new RenderTexture(pixels, pixels, 24);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        Texture2D tex = new Texture2D(pixels, pixels, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, pixels, pixels), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        cam.targetTexture = null;
        rt.Release();
        Object.DestroyImmediate(camObject);

        string path = Path.GetFullPath(Path.Combine(Application.dataPath, "../FinalBuilds/server_room_map.png"));
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        StringBuilder report = new StringBuilder("SERVER ROOM MAP saved to " + path + "\n");
        report.Append("building " + building.name + " bounds min " + b.min.ToString("F2") + " max " + b.max.ToString("F2") + "\n");
        report.Append("map center X " + b.center.x.ToString("F2") + " Z " + b.center.z.ToString("F2") + " half-size " + size.ToString("F2") + " pixels " + pixels + " (+X right, +Z up)\n");

        // List the other wall pieces inside the building so the layout can avoid them.
        foreach (Collider c in Object.FindObjectsByType<Collider>())
        {
            if (c == building || c.isTrigger) { continue; }
            Bounds cb = c.bounds;
            if (!b.Intersects(cb)) { continue; }
            if (!c.name.StartsWith("PolyShape") && !c.name.StartsWith("Cube") && !c.name.ToLower().Contains("door") && !c.name.ToLower().Contains("wall")) { continue; }
            report.Append(c.name + " min " + cb.min.ToString("F2") + " max " + cb.max.ToString("F2") + "\n");
        }
        Debug.Log(report.ToString());
    }

    // Fills the server room with copies of the selected rack: back-to-back double rows, split into sections with cross aisles.
    // Select Server Rack (4) first. Every copy goes under one parent called ServerRoomRacks, and Ctrl+Z undoes the whole fill.
    [MenuItem("Tools/Server Room/Fill Server Room")]
    static void Fill()
    {
        GameObject source = Selection.activeGameObject;
        if (source == null) { Debug.LogWarning("Select Server Rack (4) first."); return; }
        Physics.SyncTransforms();

        Vector3 anchor = source.transform.position;
        float rackWidth = 0.6432102f;      // from the rack's Box Collider
        float rackDepth = 0.5224736f;
        float rackPitch = 0.65f;           // racks side by side, almost touching
        int racksPerSection = 10;
        int anchorIndex = 9;               // the selected rack is the last one in its section
        float crossAisle = 3.0f;           // walkway between sections
        float pairOffset = 0.63f;          // gap between Server Rack (4) and (5), back to back
        float rowAisle = 2.5f;             // walkway between double rows
        int[] sections = { -1, 0, 1 };
        int rows = 7;

        float sectionPeriod = (racksPerSection - 1) * rackPitch + rackWidth + crossAisle;
        float rowPitch = pairOffset + rackDepth + rowAisle;
        Quaternion facing = source.transform.rotation;
        Quaternion flipped = facing * Quaternion.Euler(0f, 180f, 0f);
        Vector3 checkSize = new Vector3(0.28f, 0.9f, 0.22f);

        int group = Undo.GetCurrentGroup();
        GameObject parent = new GameObject("ServerRoomRacks");
        Undo.RegisterCreatedObjectUndo(parent, "Fill Server Room");
        int placed = 0, skipped = 0;

        for (int row = 0; row < rows; row++)
        {
            foreach (int section in sections)
            {
                for (int i = 0; i < racksPerSection; i++)
                {
                    for (int side = 0; side < 2; side++)
                    {
                        float x = anchor.x + (i - anchorIndex) * rackPitch + section * sectionPeriod;
                        float z = anchor.z + row * rowPitch + side * pairOffset;
                        Vector3 position = new Vector3(x, anchor.y, z);

                        // Skip any spot that's already taken (like the two racks that are already there).
                        if (Physics.CheckBox(position + Vector3.up, checkSize, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
                        {
                            skipped++;
                            continue;
                        }

                        GameObject copy = Object.Instantiate(source, position, side == 0 ? facing : flipped, parent.transform);
                        copy.name = "Server Rack";
                        Undo.RegisterCreatedObjectUndo(copy, "Fill Server Room");
                        placed++;
                    }
                }
            }
        }

        Undo.CollapseUndoOperations(group);
        Selection.activeGameObject = parent;
        Debug.Log("SERVER ROOM FILL placed " + placed + " racks, skipped " + skipped + " spots that were already taken.");
    }

    // Prints how the racks nearest the server room door are being drawn. Run it while the game is playing.
    [MenuItem("Tools/Server Room/Debug Rack Visibility")]
    static void DebugVisibility()
    {
        StringBuilder sb = new StringBuilder("RACK VISIBILITY (playing=" + Application.isPlaying + ")\n");
        GameObject player = GameObject.FindWithTag("Player");
        if (player != null) { sb.Append("player at " + player.transform.position.ToString("F2") + " rotY " + player.transform.eulerAngles.y.ToString("F1") + "\n"); }
        if (Camera.main != null) { sb.Append("camera at " + Camera.main.transform.position.ToString("F2") + " rot " + Camera.main.transform.eulerAngles.ToString("F1") + " occlusion=" + Camera.main.useOcclusionCulling + "\n"); }
        Vector3[] probes = { new Vector3(234.35f, 150f, 123.13f), new Vector3(234.35f, 150f, 119.48f), new Vector3(234.35f, 150f, 126.79f) };
        GameObject parent = GameObject.Find("ServerRoomRacks");
        if (parent == null) { sb.Append("ServerRoomRacks not found\n"); }
        else
        {
            sb.Append("ServerRoomRacks active=" + parent.activeInHierarchy + " children=" + parent.transform.childCount + "\n");
            foreach (Vector3 probe in probes)
            {
                Transform best = null; float bestD = 999f;
                foreach (Transform rack in parent.transform)
                {
                    float d = Vector2.Distance(new Vector2(rack.position.x, rack.position.z), new Vector2(probe.x, probe.z));
                    if (d < bestD) { bestD = d; best = rack; }
                }
                if (best == null) { continue; }
                sb.Append("near " + probe.ToString("F2") + ": " + best.name + " at " + best.position.ToString("F2") + " active=" + best.gameObject.activeInHierarchy + " static=" + best.gameObject.isStatic + "\n");
                foreach (Renderer r in best.GetComponentsInChildren<Renderer>(true))
                {
                    sb.Append("   renderer " + r.name + " enabled=" + r.enabled + " active=" + r.gameObject.activeInHierarchy + " visible=" + r.isVisible + " staticBatch=" + r.isPartOfStaticBatch + " forceOff=" + r.forceRenderingOff + " layer=" + LayerMask.LayerToName(r.gameObject.layer) + " bounds c" + r.bounds.center.ToString("F2") + " s" + r.bounds.size.ToString("F2") + "\n");
                }
                foreach (LODGroup lod in best.GetComponentsInChildren<LODGroup>(true)) { sb.Append("   LODGroup on " + lod.name + " lods=" + lod.lodCount + "\n"); }
            }
        }
        Debug.Log(sb.ToString());
        File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "../FinalBuilds/rack_visibility.txt")), sb.ToString());
    }

    // Puts every rack's visible model back on top of its collider, copying the layout from Server Rack (5),
    // whose model already sits where it should. Fixes the copies in ServerRoomRacks and Server Rack (4).
    [MenuItem("Tools/Server Room/Fix Rack Offsets")]
    static void FixRackOffsets()
    {
        GameObject reference = GameObject.Find("Server Rack (5)");
        if (reference == null) { Debug.LogWarning("Server Rack (5) not found."); return; }

        // Make sure the reference really has its model on its collider before copying it.
        float refOffset = ModelOffset(reference.transform);
        if (refOffset > 0.3f) { Debug.LogWarning("Server Rack (5)'s model is " + refOffset.ToString("F2") + "m off too. Nothing changed."); return; }

        System.Collections.Generic.Dictionary<string, Transform> layout = new System.Collections.Generic.Dictionary<string, Transform>();
        foreach (Transform t in reference.GetComponentsInChildren<Transform>(true))
        {
            if (t == reference.transform) { continue; }
            layout[RelativePath(reference.transform, t)] = t;
        }

        System.Collections.Generic.List<Transform> racks = new System.Collections.Generic.List<Transform>();
        GameObject parent = GameObject.Find("ServerRoomRacks");
        if (parent != null) { foreach (Transform rack in parent.transform) { racks.Add(rack); } }
        GameObject four = GameObject.Find("Server Rack (4)");
        if (four != null) { racks.Add(four.transform); }

        int group = Undo.GetCurrentGroup();
        int fixedCount = 0;
        float worstBefore = 0f, worstAfter = 0f;
        foreach (Transform rack in racks)
        {
            worstBefore = Mathf.Max(worstBefore, ModelOffset(rack));
            foreach (Transform t in rack.GetComponentsInChildren<Transform>(true))
            {
                if (t == rack) { continue; }
                Transform match;
                if (!layout.TryGetValue(RelativePath(rack, t), out match)) { continue; }
                Undo.RecordObject(t, "Fix Rack Offsets");
                t.localPosition = match.localPosition;
                t.localRotation = match.localRotation;
                t.localScale = match.localScale;
            }
            worstAfter = Mathf.Max(worstAfter, ModelOffset(rack));
            fixedCount++;
        }
        Undo.CollapseUndoOperations(group);
        Debug.Log("FIX RACK OFFSETS fixed " + fixedCount + " racks. Worst model-to-collider gap before " + worstBefore.ToString("F2") + "m, after " + worstAfter.ToString("F2") + "m.");
    }

    // How far (sideways) a rack's main box model is from the rack's own position, where its collider is.
    static float ModelOffset(Transform rack)
    {
        Renderer main = null;
        foreach (Renderer r in rack.GetComponentsInChildren<Renderer>(true)) { if (r.name.StartsWith("Box")) { main = r; break; } }
        if (main == null) { return 0f; }
        Vector3 c = main.bounds.center;
        return Vector2.Distance(new Vector2(c.x, c.z), new Vector2(rack.position.x, rack.position.z));
    }

    static string RelativePath(Transform root, Transform t)
    {
        string path = t.name;
        for (Transform p = t.parent; p != null && p != root; p = p.parent) { path = p.name + "/" + path; }
        return path;
    }

    // Run this while the game is playing and the player is stuck. It lists every solid collider touching
    // (or just in front of) the player, and saves the list to FinalBuilds/blocking.txt.
    [MenuItem("Tools/Server Room/What Is Blocking The Player")]
    static void WhatIsBlocking()
    {
        StringBuilder sb = new StringBuilder("BLOCKING CHECK (playing=" + Application.isPlaying + ")\n");
        GameObject player = GameObject.FindWithTag("Player");
        if (player == null) { Debug.LogWarning("No Player found."); return; }
        CharacterController cc = player.GetComponent<CharacterController>();
        Vector3 center = player.transform.TransformPoint(cc != null ? cc.center : Vector3.up);
        float radius = (cc != null ? cc.radius : 0.5f) + 0.25f;
        float half = (cc != null ? cc.height : 2f) * 0.5f - radius;
        Vector3 top = center + Vector3.up * Mathf.Max(half, 0f);
        Vector3 bottom = center - Vector3.up * Mathf.Max(half, 0f) + Vector3.up * 0.3f;
        sb.Append("player at " + player.transform.position.ToString("F2") + " rotY " + player.transform.eulerAngles.y.ToString("F1") + "\n");

        foreach (Collider c in Physics.OverlapCapsule(bottom, top, radius, ~0, QueryTriggerInteraction.Collide))
        {
            if (c.transform.IsChildOf(player.transform)) { continue; }
            sb.Append("TOUCHING: " + FullPath(c.transform) + " | " + c.GetType().Name + " trigger=" + c.isTrigger + " enabled=" + c.enabled + " hasRenderer=" + (c.GetComponent<Renderer>() != null && c.GetComponent<Renderer>().enabled) + " bounds c" + c.bounds.center.ToString("F2") + " s" + c.bounds.size.ToString("F2") + "\n");
        }

        Vector3 forward = player.transform.forward;
        for (int a = -60; a <= 60; a += 30)
        {
            Vector3 dir = Quaternion.AngleAxis(a, Vector3.up) * forward;
            foreach (float h in new float[] { 0.4f, 1.0f, 1.6f })
            {
                RaycastHit hit;
                if (Physics.Raycast(player.transform.position + Vector3.up * h, dir, out hit, 2.5f, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (hit.collider.transform.IsChildOf(player.transform)) { continue; }
                    sb.Append("ray " + a + "deg h" + h + ": " + FullPath(hit.collider.transform) + " @" + hit.distance.ToString("F2") + "m (" + hit.collider.GetType().Name + ")\n");
                }
            }
        }
        Debug.Log(sb.ToString());
        File.WriteAllText(System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "../FinalBuilds/blocking.txt")), sb.ToString());
    }

    static string FullPath(Transform t)
    {
        string path = t.name;
        for (Transform p = t.parent; p != null; p = p.parent) { path = p.name + "/" + path; }
        return path;
    }

    // Moves each server rack's Box Collider off the empty parent and onto the visible box model,
    // so the collider always sits exactly where the rack is drawn, even if the model gets dragged around.
    [MenuItem("Tools/Server Room/Lock Rack Colliders To Models")]
    static void LockCollidersToModels()
    {
        int group = Undo.GetCurrentGroup();
        int moved = 0;
        foreach (Transform root in Object.FindObjectsByType<Transform>())
        {
            if (!root.name.StartsWith("Server Rack")) { continue; }
            BoxCollider rootCollider = root.GetComponent<BoxCollider>();
            if (rootCollider == null) { continue; }

            MeshFilter box = null;
            foreach (MeshFilter mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.transform != root && mf.name.StartsWith("Box") && mf.sharedMesh != null) { box = mf; break; }
            }
            if (box == null) { continue; }

            if (box.GetComponent<BoxCollider>() == null)
            {
                BoxCollider c = Undo.AddComponent<BoxCollider>(box.gameObject);
                c.center = box.sharedMesh.bounds.center;
                c.size = box.sharedMesh.bounds.size;
            }
            Undo.DestroyObjectImmediate(rootCollider);
            moved++;
        }
        Undo.CollapseUndoOperations(group);
        Debug.Log("LOCK RACK COLLIDERS moved " + moved + " colliders onto their rack models.");
    }
}

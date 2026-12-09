using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.IO;
using System.Text;

// Editor-only helper. It never goes into the built game.
// Copies the Classic_fluorescent_lamp you placed into rows across the server room ceiling,
// one row over each aisle between the racks, keeping its size and rotation.
// Every lamp goes under one parent called ServerRoomLamps, and Ctrl+Z undoes the whole thing.
public static class ServerRoomLamps
{
    const string LampName = "Classic_fluorescent_lamp";

    [MenuItem("Tools/Server Room/Place Ceiling Lamps")]
    static void PlaceCeilingLamps()
    {
        // If the lamps were already placed once, use one of them as the pattern and replace the whole set.
        GameObject oldParent = GameObject.Find("ServerRoomLamps");
        GameObject source = (oldParent != null && oldParent.transform.childCount > 0) ? oldParent.transform.GetChild(0).gameObject : GameObject.Find(LampName);
        if (source == null) { Debug.LogWarning(LampName + " not found in the scene."); return; }
        GameObject prefab = PrefabUtility.GetCorrespondingObjectFromSource(source);
        if (prefab == null) { Debug.LogWarning(LampName + " in the scene isn't a prefab copy."); return; }
        GameObject rackParent = GameObject.Find("ServerRoomRacks");
        if (rackParent == null) { Debug.LogWarning("ServerRoomRacks not found."); return; }
        Renderer sourceRenderer = source.GetComponentInChildren<Renderer>();
        if (sourceRenderer == null) { Debug.LogWarning(LampName + " has no renderer."); return; }

        StringBuilder report = new StringBuilder("SERVER ROOM LAMPS\n");
        Material lampMaterial = sourceRenderer.sharedMaterial;
        Physics.SyncTransforms();

        // Rays need to hit the inside of the building's walls and roof too.
        bool oldBackfaces = Physics.queriesHitBackfaces;
        Physics.queriesHitBackfaces = true;
        try
        {
            // 1. Find the racks and the area they cover.
            List<Transform> racks = new List<Transform>();
            foreach (Transform rack in rackParent.transform) { racks.Add(rack); }
            Bounds area = RackBounds(racks);
            Bounds grown = area;
            grown.Expand(6f);
            foreach (Transform t in Object.FindObjectsByType<Transform>())
            {
                if (t.parent == rackParent.transform || !t.name.StartsWith("Server Rack")) { continue; }
                if (t.parent != null && HasRackAncestor(t.parent)) { continue; }
                if (grown.Contains(t.position)) { racks.Add(t); }
            }
            area = RackBounds(racks);
            float rackTop = area.max.y;
            report.Append("racks " + racks.Count + " area min " + area.min.ToString("F2") + " max " + area.max.ToString("F2") + "\n");

            // 2. Find the ceiling by looking straight up from a grid of points over the racks.
            List<float> ceilingHits = new List<float>();
            Dictionary<string, int> ceilingNames = new Dictionary<string, int>();
            for (int i = 0; i < 5; i++)
            {
                for (int j = 0; j < 5; j++)
                {
                    float x = Mathf.Lerp(area.min.x, area.max.x, 0.1f + 0.2f * i);
                    float z = Mathf.Lerp(area.min.z, area.max.z, 0.1f + 0.2f * j);
                    RaycastHit hit;
                    if (Nearest(new Vector3(x, rackTop + 0.2f, z), Vector3.up, 40f, out hit) && hit.point.y > rackTop + 0.3f)
                    {
                        ceilingHits.Add(hit.point.y);
                        string n = hit.collider.name;
                        ceilingNames[n] = ceilingNames.ContainsKey(n) ? ceilingNames[n] + 1 : 1;
                    }
                }
            }
            float ceilingY;
            if (ceilingHits.Count >= 5)
            {
                ceilingY = Median(ceilingHits);
                report.Append("ceiling Y " + ceilingY.ToString("F2") + " from " + ceilingHits.Count + "/25 rays:");
                foreach (KeyValuePair<string, int> pair in ceilingNames) { report.Append(" " + pair.Key + " x" + pair.Value); }
                report.Append("\n");
            }
            else
            {
                ceilingY = sourceRenderer.bounds.max.y + 0.03f;
                report.Append("no ceiling found (" + ceilingHits.Count + " hits), keeping your lamp height\n");
            }

            // 3. Find the walls on each side, using several rays and the middle answer so one prop or doorway can't throw it off.
            Vector3 center = area.center;
            float[] heights = { rackTop + 0.4f, (rackTop + ceilingY) * 0.5f };
            float wallMinX = center.x - WallDistance(center, Vector3.left, Vector3.forward, area.extents.z, area.extents.x, heights);
            float wallMaxX = center.x + WallDistance(center, Vector3.right, Vector3.forward, area.extents.z, area.extents.x, heights);
            float wallMinZ = center.z - WallDistance(center, Vector3.back, Vector3.right, area.extents.x, area.extents.z, heights);
            float wallMaxZ = center.z + WallDistance(center, Vector3.forward, Vector3.right, area.extents.x, area.extents.z, heights);
            report.Append("walls X " + wallMinX.ToString("F2") + " to " + wallMaxX.ToString("F2") + ", Z " + wallMinZ.ToString("F2") + " to " + wallMaxZ.ToString("F2") + "\n");

            // Cover the whole room out to the walls. If a wall is very far away, that side is probably open
            // to the rest of the building, so stop a few meters past the racks instead.
            float xMin = (area.min.x - wallMinX > 25f) ? area.min.x - 3f : wallMinX;
            float xMax = (wallMaxX - area.max.x > 25f) ? area.max.x + 3f : wallMaxX;
            float zMin = (area.min.z - wallMinZ > 25f) ? area.min.z - 3f : wallMinZ;
            float zMax = (wallMaxZ - area.max.z > 25f) ? area.max.z + 3f : wallMaxZ;

            // 4. Lamp size and direction. The long side of each lamp runs along the aisles (the X direction).
            Bounds lb = sourceRenderer.bounds;
            bool longIsZ = lb.size.z > lb.size.x;
            Quaternion rotation = longIsZ ? Quaternion.Euler(0f, 90f, 0f) * source.transform.rotation : source.transform.rotation;
            float length = Mathf.Max(lb.size.x, lb.size.z);
            float width = Mathf.Min(lb.size.x, lb.size.z);
            report.Append("lamp size length " + length.ToString("F2") + " width " + width.ToString("F2") + " height " + lb.size.y.ToString("F2") + (longIsZ ? " (turned 90 to run along the aisles)" : "") + "\n");

            // 5. One row of lamps over each aisle. The racks stand in lines along X, so look for the gaps between lines in Z.
            List<float> rows = AisleRows(racks, area, zMin, zMax);
            if (rows.Count == 0)
            {
                for (float z = zMin + 1.8f; z <= zMax - 1.8f; z += 3.65f) { rows.Add(z); }
                report.Append("no aisles found, using evenly spaced rows\n");
            }

            // Fill any wide stretch without a row (for example over racks that are packed close together)
            // so the rows stay roughly one aisle apart across the whole room.
            rows.Sort();
            List<float> filled = new List<float>();
            for (int i = 0; i < rows.Count; i++)
            {
                filled.Add(rows[i]);
                if (i + 1 >= rows.Count) { continue; }
                float gapZ = rows[i + 1] - rows[i];
                int extra = Mathf.RoundToInt(gapZ / 3.65f) - 1;
                for (int k = 1; k <= extra; k++) { filled.Add(rows[i] + gapZ * k / (extra + 1)); }
            }
            rows = filled;
            report.Append("rows at Z:");
            foreach (float z in rows) { report.Append(" " + z.ToString("F2")); }
            report.Append("\n");

            float gap = Mathf.Clamp(length, 1.5f, 3f);
            float pitch = length + gap;
            float firstX = xMin + 0.8f + length * 0.5f;
            float lastX = xMax - 0.8f - length * 0.5f;
            int perRow = Mathf.Max(1, Mathf.FloorToInt((lastX - firstX) / pitch) + 1);
            float startX = (firstX + lastX) * 0.5f - (perRow - 1) * pitch * 0.5f;
            report.Append("lamps per row " + perRow + ", " + pitch.ToString("F2") + "m apart\n");

            // 6. Place them.
            int group = Undo.GetCurrentGroup();
            GameObject parent = new GameObject("ServerRoomLamps");
            Undo.RegisterCreatedObjectUndo(parent, "Place Ceiling Lamps");
            int placed = 0, skipped = 0;
            foreach (float z in rows)
            {
                for (int i = 0; i < perRow; i++)
                {
                    float x = startX + i * pitch;
                    GameObject lamp = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent.transform);
                    lamp.transform.SetPositionAndRotation(new Vector3(x, ceilingY, z), rotation);
                    lamp.transform.localScale = source.transform.localScale;

                    // Slide it so it's centered on the spot and its top sits just under the ceiling.
                    Bounds b = lamp.GetComponentInChildren<Renderer>().bounds;
                    Vector3 shift = new Vector3(x - b.center.x, (ceilingY - 0.03f - b.extents.y) - b.center.y, z - b.center.z);
                    lamp.transform.position += shift;
                    b.center += shift;

                    // Skip any spot where something solid (like a pipe) is already in the way.
                    string blocker = null;
                    foreach (Collider c in Physics.OverlapBox(b.center, b.extents * 0.9f, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
                    {
                        if (IsIgnored(c.transform)) { continue; }
                        blocker = c.name;
                        break;
                    }
                    // Only hang a lamp where the same ceiling is right above it.
                    RaycastHit up;
                    if (blocker == null && !(Nearest(new Vector3(x, rackTop + 0.2f, z), Vector3.up, 40f, out up) && Mathf.Abs(up.point.y - ceilingY) < 0.3f))
                    {
                        blocker = "(no ceiling right above)";
                    }
                    if (blocker != null)
                    {
                        Object.DestroyImmediate(lamp);
                        report.Append("skipped " + new Vector3(x, b.center.y, z).ToString("F2") + " blocked by " + blocker + "\n");
                        skipped++;
                        continue;
                    }

                    lamp.name = LampName;
                    Undo.RegisterCreatedObjectUndo(lamp, "Place Ceiling Lamps");
                    placed++;
                }
            }

            // The original lamp (or the old set of lamps) is replaced by the new copies.
            if (placed > 0)
            {
                if (oldParent != null) { Undo.DestroyObjectImmediate(oldParent); }
                else { Undo.DestroyObjectImmediate(source); }
            }
            Undo.CollapseUndoOperations(group);
            Selection.activeGameObject = parent;
            report.Append("PLACED " + placed + " lamps, skipped " + skipped + "\n");
            report.Append(MaterialInfo(lampMaterial, prefab));
        }
        finally
        {
            Physics.queriesHitBackfaces = oldBackfaces;
        }

        Debug.Log(report.ToString());
        File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "../FinalBuilds/lamps.txt")), report.ToString());
    }

    // Moves the Scene view camera to eye height just inside the server room door, looking into the room.
    [MenuItem("Tools/Server Room/View From Door")]
    static void ViewFromDoor()
    {
        SceneView view = SceneView.lastActiveSceneView;
        if (view == null) { return; }
        view.LookAt(new Vector3(237f, 151.8f, 129f), Quaternion.Euler(-12f, 90f, 0f), 1f, false, true);
        view.Repaint();
    }

    // Lists where the lamps ended up and what their material looks like, and saves it to FinalBuilds/lamps.txt.
    [MenuItem("Tools/Server Room/Report Ceiling Lamps")]
    static void ReportCeilingLamps()
    {
        GameObject parent = GameObject.Find("ServerRoomLamps");
        if (parent == null) { Debug.LogWarning("ServerRoomLamps not found."); return; }
        StringBuilder report = new StringBuilder("SERVER ROOM LAMPS REPORT\n");
        report.Append("lamps " + parent.transform.childCount + "\n");

        SortedDictionary<float, List<float>> rows = new SortedDictionary<float, List<float>>();
        Bounds all = new Bounds();
        bool first = true;
        Renderer sample = null;
        foreach (Transform lamp in parent.transform)
        {
            Renderer r = lamp.GetComponentInChildren<Renderer>();
            if (r == null) { continue; }
            if (sample == null) { sample = r; }
            if (first) { all = r.bounds; first = false; } else { all.Encapsulate(r.bounds); }
            float z = Mathf.Round(r.bounds.center.z * 100f) / 100f;
            if (!rows.ContainsKey(z)) { rows[z] = new List<float>(); }
            rows[z].Add(r.bounds.center.x);
        }
        report.Append("all lamps min " + all.min.ToString("F2") + " max " + all.max.ToString("F2") + "\n");
        if (sample != null)
        {
            report.Append("one lamp size " + sample.bounds.size.ToString("F2") + " rotation " + sample.transform.eulerAngles.ToString("F0") + " scale " + sample.transform.lossyScale.ToString("F1") + "\n");
        }
        foreach (KeyValuePair<float, List<float>> row in rows)
        {
            row.Value.Sort();
            report.Append("row Z " + row.Key.ToString("F2") + ": " + row.Value.Count + " lamps, X " + row.Value[0].ToString("F2") + " to " + row.Value[row.Value.Count - 1].ToString("F2") + "\n");
        }

        GameObject rackParent = GameObject.Find("ServerRoomRacks");
        if (rackParent != null)
        {
            List<Transform> racks = new List<Transform>();
            foreach (Transform rack in rackParent.transform) { racks.Add(rack); }
            Bounds area = RackBounds(racks);
            report.Append("racks area min " + area.min.ToString("F2") + " max " + area.max.ToString("F2") + "\n");
        }

        if (sample != null)
        {
            GameObject prefab = PrefabUtility.GetCorrespondingObjectFromSource(sample.gameObject);
            if (prefab == null) { prefab = sample.gameObject; }
            report.Append(MaterialInfo(sample.sharedMaterial, prefab));
        }
        Debug.Log(report.ToString());
        File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "../FinalBuilds/lamps.txt")), report.ToString());
    }

    // The box around every rack's visible parts.
    static Bounds RackBounds(List<Transform> racks)
    {
        Bounds area = new Bounds();
        bool first = true;
        foreach (Transform rack in racks)
        {
            foreach (Renderer r in rack.GetComponentsInChildren<Renderer>())
            {
                if (first) { area = r.bounds; first = false; }
                else { area.Encapsulate(r.bounds); }
            }
        }
        return area;
    }

    // The middle of each aisle: the racks stand in lines along X, and a gap of more than 1.5m in Z between lines is an aisle.
    static List<float> AisleRows(List<Transform> racks, Bounds area, float zMin, float zMax)
    {
        List<float> zs = new List<float>();
        foreach (Transform rack in racks) { zs.Add(rack.position.z); }
        zs.Sort();
        List<float> lines = new List<float>();
        List<int> counts = new List<int>();
        foreach (float z in zs)
        {
            int last = lines.Count - 1;
            if (last >= 0 && z - lines[last] / counts[last] < 0.15f) { lines[last] += z; counts[last]++; }
            else { lines.Add(z); counts.Add(1); }
        }
        for (int i = 0; i < lines.Count; i++) { lines[i] /= counts[i]; }

        List<float> rows = new List<float>();
        // Past the racks, add a row 1.5m out, then one every aisle-width until the wall is close.
        for (float z = area.min.z - 1.5f; z >= zMin + 1.5f; z -= 3.65f) { rows.Add(z); }
        for (int i = 0; i + 1 < lines.Count; i++)
        {
            if (lines[i + 1] - lines[i] > 1.5f) { rows.Add((lines[i] + lines[i + 1]) * 0.5f); }
        }
        for (float z = area.max.z + 1.5f; z <= zMax - 1.5f; z += 3.65f) { rows.Add(z); }
        return rows;
    }

    // How far the wall is in one direction, from several rays spread across the room. Uses the middle answer.
    static float WallDistance(Vector3 center, Vector3 direction, Vector3 across, float acrossExtent, float ownExtent, float[] heights)
    {
        List<float> distances = new List<float>();
        foreach (float h in heights)
        {
            foreach (float k in new float[] { -0.6f, 0f, 0.6f })
            {
                Vector3 origin = new Vector3(center.x, h, center.z) + across * (acrossExtent * k);
                RaycastHit hit;
                if (Nearest(origin, direction, 80f, out hit)) { distances.Add(hit.distance); }
            }
        }
        if (distances.Count == 0) { return ownExtent + 2f; }
        return Median(distances);
    }

    // The closest thing a ray hits, not counting racks or lamps.
    static bool Nearest(Vector3 origin, Vector3 direction, float distance, out RaycastHit nearest)
    {
        nearest = new RaycastHit();
        RaycastHit[] hits = Physics.RaycastAll(origin, direction, distance, ~0, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        foreach (RaycastHit hit in hits)
        {
            if (IsIgnored(hit.collider.transform)) { continue; }
            nearest = hit;
            return true;
        }
        return false;
    }

    static bool IsIgnored(Transform t)
    {
        for (Transform p = t; p != null; p = p.parent)
        {
            if (p.name.StartsWith("Server Rack") || p.name == "ServerRoomRacks" || p.name == "ServerRoomLamps" || p.name.StartsWith(LampName)) { return true; }
        }
        return false;
    }

    static bool HasRackAncestor(Transform t)
    {
        for (Transform p = t; p != null; p = p.parent)
        {
            if (p.name.StartsWith("Server Rack") || p.name == "ServerRoomRacks") { return true; }
        }
        return false;
    }

    static float Median(List<float> values)
    {
        values.Sort();
        return values[values.Count / 2];
    }

    // What the lamp's material looks like, so we know whether the tubes can be made to glow.
    static string MaterialInfo(Material m, GameObject prefab)
    {
        StringBuilder sb = new StringBuilder("material ");
        if (m == null) { return "material none\n"; }
        sb.Append(m.name + " at " + AssetDatabase.GetAssetPath(m) + " shader " + m.shader.name + " variant=" + m.isVariant + "\n");
        sb.Append("keywords: " + string.Join(", ", m.shaderKeywords) + "\n");
        if (m.HasProperty("_EmissionColor")) { sb.Append("emission color " + m.GetColor("_EmissionColor") + "\n"); }
        foreach (string prop in m.GetTexturePropertyNames())
        {
            Texture tex = m.GetTexture(prop);
            if (tex != null) { sb.Append("texture " + prop + " = " + tex.name + " (" + AssetDatabase.GetAssetPath(tex) + ")\n"); }
        }
        sb.Append("lights inside the prefab: " + prefab.GetComponentsInChildren<Light>(true).Length + "\n");
        return sb.ToString();
    }
}

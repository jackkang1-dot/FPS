using UnityEngine;
using UnityEditor;
using UnityEngine.ProBuilder;
using System.Collections.Generic;
using System.IO;
using System.Text;

// Editor-only helper. It never goes into the built game.
// Sorts every face of the ProBuilder buildings into exterior (facing open air) and interior (facing into a room),
// so the outside and inside of each building can have different materials.
public static class BuildingSurfaces
{
    const float RayLength = 150f;

    // Dry run: reports what it would do, changes nothing. Saves to FinalBuilds/building_report.txt.
    [MenuItem("Tools/Buildings/Report Interior and Exterior Faces")]
    static void Report()
    {
        cachedBuildings = null;
        StringBuilder sb = new StringBuilder("BUILDING REPORT\n");
        foreach (ProBuilderMesh pb in Object.FindObjectsByType<ProBuilderMesh>())
        {
            Renderer r = pb.GetComponent<Renderer>();
            int interior = 0, exterior = 0;
            foreach (Face f in pb.faces) { if (IsInterior(pb, f)) interior++; else exterior++; }
            string mats = "";
            if (r != null) { foreach (Material m in r.sharedMaterials) mats += (m != null ? m.name : "none") + ", "; }
            sb.Append(PathOf(pb.transform) + " | faces " + pb.faceCount + " interior " + interior + " exterior " + exterior
                + " | collider " + (pb.GetComponent<MeshCollider>() != null) + " | polyShape " + (pb.GetComponent<PolyShape>() != null)
                + " | materials " + mats + " | bounds c" + (r != null ? r.bounds.center.ToString("F1") + " s" + r.bounds.size.ToString("F1") : "-") + "\n");
        }
        Debug.Log(sb.ToString());
        File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "../FinalBuilds/building_report.txt")), sb.ToString());
    }

    // True if the face points into the hollow of one of the buildings: that one building's own walls
    // surround the spot right in front of the face. Neighbouring buildings and the park walls don't count.
    public static bool IsInterior(ProBuilderMesh pb, Face face)
    {
        Vector3 local = Vector3.zero;
        IList<int> idx = face.distinctIndexes;
        foreach (int i in idx) { local += pb.positions[i]; }
        local /= Mathf.Max(1, idx.Count);
        Vector3 center = pb.transform.TransformPoint(local);
        Vector3 normal = pb.transform.TransformDirection(UnityEngine.ProBuilder.Math.Normal(pb, face)).normalized;

        if (normal.y < -0.7f) { return false; }                                   // undersides: outside
        Vector3 p = normal.y > 0.7f ? center + Vector3.up * 1f : center + normal * 0.3f;   // floors vs wall faces

        bool oldBackfaces = Physics.queriesHitBackfaces;
        Physics.queriesHitBackfaces = true;
        bool inside = false;
        foreach (Collider building in BuildingColliders())
        {
            if (SurroundedBy(p, building)) { inside = true; break; }
        }
        Physics.queriesHitBackfaces = oldBackfaces;
        return inside;
    }

    // At least 6 of 8 flat rays around the point hit this one building.
    static bool SurroundedBy(Vector3 p, Collider building)
    {
        int hits = 0;
        for (int a = 0; a < 360; a += 45)
        {
            Vector3 dir = Quaternion.AngleAxis(a, Vector3.up) * Vector3.forward;
            foreach (RaycastHit h in Physics.RaycastAll(p, dir, RayLength, ~0, QueryTriggerInteraction.Ignore))
            {
                if (h.collider == building) { hits++; break; }
            }
        }
        return hits >= 6;
    }

    static List<Collider> cachedBuildings;
    static List<Collider> BuildingColliders()
    {
        if (cachedBuildings != null) { return cachedBuildings; }
        cachedBuildings = new List<Collider>();
        foreach (ProBuilderMesh b in Object.FindObjectsByType<ProBuilderMesh>())
        {
            if (System.Array.IndexOf(Targets, b.name) < 0) { continue; }
            Collider c = b.GetComponent<Collider>();
            if (c != null) { cachedBuildings.Add(c); }
        }
        return cachedBuildings;
    }

    public static string PathOf(Transform t)
    {
        string path = t.name;
        for (Transform p = t.parent; p != null; p = p.parent) { path = p.name + "/" + path; }
        return path;
    }

    // The building pieces to split. The park's boundary walls, pillars, stairs and tanks are left alone.
    static readonly string[] Targets = {
        "PolyShape (1)", "PolyShape (2)", "PolyShape (7)", "PolyShape (9)", "PolyShape (11)",
        "PolyShape (16)", "PolyShape (17)", "PolyShape (18)", "PolyShape (19)", "PolyShape (20)",
        "PolyShape (21)", "PolyShape (22)", "PolyShape (23)", "WelcomeCenter" };
    const string InteriorFolder = "Assets/Materials/BuildingInteriors";

    // Gives every building two material slots on its Mesh Renderer: Element 0 = outside walls, Element 1 = inside walls.
    // The inside slot starts as a copy of the current material, so nothing looks different until you swap it.
    [MenuItem("Tools/Buildings/Split Interior and Exterior Materials")]
    static void Split()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Materials")) { AssetDatabase.CreateFolder("Assets", "Materials"); }
        if (!AssetDatabase.IsValidFolder(InteriorFolder)) { AssetDatabase.CreateFolder("Assets/Materials", "BuildingInteriors"); }
        Physics.SyncTransforms();

        // Decide every face first, before anything changes. Faces already split earlier are re-decided too.
        cachedBuildings = null;
        Dictionary<ProBuilderMesh, Dictionary<Material, List<Face>>> plan = new Dictionary<ProBuilderMesh, Dictionary<Material, List<Face>>>();
        Dictionary<ProBuilderMesh, Dictionary<Material, List<Face>>> outside = new Dictionary<ProBuilderMesh, Dictionary<Material, List<Face>>>();
        foreach (ProBuilderMesh pb in Object.FindObjectsByType<ProBuilderMesh>())
        {
            if (System.Array.IndexOf(Targets, pb.name) < 0) { continue; }
            Renderer r = pb.GetComponent<Renderer>();
            if (r == null) { continue; }
            Material[] mats = r.sharedMaterials;
            Dictionary<string, Material> byName = new Dictionary<string, Material>();
            foreach (Material m in mats) { if (m != null && !byName.ContainsKey(m.name)) byName[m.name] = m; }
            Dictionary<Material, List<Face>> inMap = new Dictionary<Material, List<Face>>();
            Dictionary<Material, List<Face>> outMap = new Dictionary<Material, List<Face>>();
            foreach (Face f in pb.faces)
            {
                Material m = mats.Length > 0 ? mats[Mathf.Clamp(f.submeshIndex, 0, mats.Length - 1)] : null;
                if (m == null) { continue; }
                Material baseMat = m;
                if (m.name.EndsWith("_Interior"))
                {
                    if (!byName.TryGetValue(m.name.Substring(0, m.name.Length - "_Interior".Length), out baseMat)) { continue; }
                }
                Dictionary<Material, List<Face>> target = IsInterior(pb, f) ? inMap : outMap;
                if (!target.ContainsKey(baseMat)) { target[baseMat] = new List<Face>(); }
                target[baseMat].Add(f);
            }
            plan[pb] = inMap;
            outside[pb] = outMap;
        }

        int group = Undo.GetCurrentGroup();
        StringBuilder sb = new StringBuilder("BUILDING SPLIT\n");
        foreach (KeyValuePair<ProBuilderMesh, Dictionary<Material, List<Face>>> entry in plan)
        {
            ProBuilderMesh pb = entry.Key;
            Renderer r = pb.GetComponent<Renderer>();
            Undo.RecordObject(pb, "Split Building Materials");
            Undo.RecordObject(r, "Split Building Materials");
            int count = 0;
            foreach (KeyValuePair<Material, List<Face>> m in outside[pb]) { pb.SetMaterial(m.Value, m.Key); }
            foreach (KeyValuePair<Material, List<Face>> m in entry.Value)
            {
                pb.SetMaterial(m.Value, InteriorCopy(m.Key));
                count += m.Value.Count;
            }
            pb.ToMesh();
            pb.Refresh();
            EditorUtility.SetDirty(pb);
            string slots = "";
            foreach (Material mat in r.sharedMaterials) { slots += (mat != null ? mat.name : "none") + ", "; }
            sb.Append(PathOf(pb.transform) + ": " + count + " inside faces -> slots " + slots + "\n");
        }
        Undo.CollapseUndoOperations(group);
        AssetDatabase.SaveAssets();
        Debug.Log(sb.ToString());
        File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "../FinalBuilds/building_split.txt")), sb.ToString());
    }

    static Material InteriorCopy(Material source)
    {
        string safe = source.name.Replace("/", "_").Replace("\\", "_");
        string path = InteriorFolder + "/" + safe + "_Interior.mat";
        Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null) { return existing; }
        Material copy = new Material(source);
        copy.name = safe + "_Interior";
        AssetDatabase.CreateAsset(copy, path);
        return copy;
    }

    // Temporary check: tints every interior material red so the inside walls stand out. Run Restore afterwards.
    [MenuItem("Tools/Buildings/Preview - Tint Interiors Red")]
    static void TintRed() { Tint(true); }

    [MenuItem("Tools/Buildings/Preview - Restore Interior Colors")]
    static void Restore() { Tint(false); }

    static void Tint(bool red)
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { InteriorFolder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            string prop = m.HasProperty("_BaseColor") ? "_BaseColor" : (m.HasProperty("_Color") ? "_Color" : null);
            if (prop == null) { continue; }
            string key = "BuildingInteriorColor_" + guid;
            if (red)
            {
                if (!EditorPrefs.HasKey(key)) { EditorPrefs.SetString(key, ColorUtility.ToHtmlStringRGBA(m.GetColor(prop))); }
                m.SetColor(prop, Color.red);
            }
            else if (EditorPrefs.HasKey(key))
            {
                Color c;
                if (ColorUtility.TryParseHtmlString("#" + EditorPrefs.GetString(key), out c)) { m.SetColor(prop, c); }
                EditorPrefs.DeleteKey(key);
            }
            EditorUtility.SetDirty(m);
        }
        AssetDatabase.SaveAssets();
    }

    // Lists every face of the selected building: where it is, which way it faces, and which slot it's in.
    [MenuItem("Tools/Buildings/Debug Faces Of Selected")]
    static void DebugFaces()
    {
        ProBuilderMesh pb = Selection.activeGameObject != null ? Selection.activeGameObject.GetComponent<ProBuilderMesh>() : null;
        if (pb == null) { Debug.LogWarning("Select a ProBuilder building."); return; }
        Renderer r = pb.GetComponent<Renderer>();
        StringBuilder sb = new StringBuilder("FACES OF " + PathOf(pb.transform) + "\n");
        foreach (Face f in pb.faces)
        {
            Vector3 local = Vector3.zero;
            foreach (int i in f.distinctIndexes) { local += pb.positions[i]; }
            local /= Mathf.Max(1, f.distinctIndexes.Count);
            Vector3 c = pb.transform.TransformPoint(local);
            Vector3 n = pb.transform.TransformDirection(UnityEngine.ProBuilder.Math.Normal(pb, f)).normalized;
            Material m = r.sharedMaterials[Mathf.Clamp(f.submeshIndex, 0, r.sharedMaterials.Length - 1)];
            sb.Append("center " + c.ToString("F1") + " normal " + n.ToString("F2") + " slot " + f.submeshIndex + " " + (m != null ? m.name : "none") + "\n");
        }
        File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "../FinalBuilds/building_faces.txt")), sb.ToString());
        Debug.Log(sb.ToString());
    }
}

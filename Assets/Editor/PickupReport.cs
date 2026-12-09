using UnityEngine;
using UnityEditor;
using System.IO;
using System.Text;

// Editor-only helper. It never goes into the built game.
// Lists every ammo and battery pickup in the open scene and how it's set up, plus the player's side
// of things, and saves it to FinalBuilds/pickups.txt.
public static class PickupReport
{
    [MenuItem("Tools/Pickups/Report Pickups")]
    static void Report()
    {
        StringBuilder sb = new StringBuilder("PICKUP REPORT\n");

        // The player's side.
        GameObject[] players = GameObject.FindGameObjectsWithTag("Player");
        sb.Append("objects tagged Player: " + players.Length + "\n");
        foreach (GameObject p in players)
        {
            sb.Append("  " + FullPath(p.transform) + " layer " + LayerMask.LayerToName(p.layer) + " pos " + p.transform.position.ToString("F2") + "\n");
            foreach (Collider c in p.GetComponents<Collider>()) { sb.Append("    collider " + Describe(c) + "\n"); }
            CharacterController cc = p.GetComponent<CharacterController>();
            if (cc != null) { sb.Append("    CharacterController radius " + cc.radius + " height " + cc.height + " center " + cc.center + "\n"); }
            Component ammo = p.GetComponentInChildren(System.Type.GetType("Ammo, Assembly-CSharp"), true);
            sb.Append("    Ammo script: " + (ammo != null ? FullPath(ammo.transform) + Fields(ammo) : "NONE") + "\n");
            System.Type weaponType = System.Type.GetType("Weapon, Assembly-CSharp");
            if (weaponType != null)
            {
                foreach (Component w in p.GetComponentsInChildren(weaponType, true))
                {
                    sb.Append("    Weapon " + FullPath(w.transform) + " active " + w.gameObject.activeInHierarchy + Fields(w, "ammoType") + "\n");
                }
            }
            System.Type flashType = System.Type.GetType("FlashLightSystem, Assembly-CSharp");
            if (flashType != null)
            {
                foreach (Component f in p.GetComponentsInChildren(flashType, true))
                {
                    Light l = f.GetComponentInChildren<Light>();
                    sb.Append("    FlashLightSystem " + FullPath(f.transform) + Fields(f) + (l != null ? " light intensity " + l.intensity + " angle " + l.spotAngle + " range " + l.range : " NO LIGHT") + "\n");
                }
            }
        }

        // Every pickup script in the scene.
        foreach (string typeName in new string[] { "AmmoPickup", "BatteryPickup" })
        {
            System.Type type = System.Type.GetType(typeName + ", Assembly-CSharp");
            if (type == null) { sb.Append(typeName + ": script not found\n"); continue; }
            System.Collections.Generic.List<Object> found = SceneObjects(type);
            sb.Append("\n" + typeName + " components in scene: " + found.Count + "\n");
            foreach (Object o in found)
            {
                Component comp = (Component)o;
                GameObject go = comp.gameObject;
                sb.Append("- " + FullPath(go.transform) + " | active " + go.activeInHierarchy + " enabled " + ((Behaviour)comp).enabled + " | layer " + LayerMask.LayerToName(go.layer) + " | pos " + go.transform.position.ToString("F2") + " | scale " + go.transform.lossyScale.ToString("F2") + Fields(comp) + "\n");
                foreach (Collider c in go.GetComponents<Collider>()) { sb.Append("    on same object: " + Describe(c) + "\n"); }
                foreach (Collider c in go.GetComponentsInChildren<Collider>(true)) { if (c.gameObject != go) { sb.Append("    on child " + c.name + ": " + Describe(c) + "\n"); } }
                if (go.transform.parent != null)
                {
                    foreach (Collider c in go.transform.parent.GetComponents<Collider>()) { sb.Append("    on parent " + c.name + ": " + Describe(c) + "\n"); }
                }
                Rigidbody rb = go.GetComponentInParent<Rigidbody>();
                if (rb != null) { sb.Append("    rigidbody on " + rb.name + " kinematic " + rb.isKinematic + " gravity " + rb.useGravity + "\n"); }
                if (players.Length > 0 && Physics.GetIgnoreLayerCollision(go.layer, players[0].layer)) { sb.Append("    LAYERS DON'T COLLIDE with the player's layer\n"); }
            }
        }

        // Things that look like pickups but have no pickup script on them or above them.
        sb.Append("\nlook like pickups but have no pickup script:\n");
        System.Type ammoPickup = System.Type.GetType("AmmoPickup, Assembly-CSharp");
        System.Type batteryPickup = System.Type.GetType("BatteryPickup, Assembly-CSharp");
        foreach (Object to in SceneObjects(typeof(Transform)))
        {
            Transform t = (Transform)to;
            string n = t.name.ToLower();
            if (!(n.Contains("ammo") || n.Contains("battery") || n.Contains("12x70") || n.Contains("shell"))) { continue; }
            if (t.parent != null)
            {
                string pn = t.parent.name.ToLower();
                if (pn.Contains("ammo") || pn.Contains("battery") || pn.Contains("12x70") || pn.Contains("shell")) { continue; }
            }
            bool hasScript = (ammoPickup != null && t.GetComponentInParent(ammoPickup, true) != null) || (batteryPickup != null && t.GetComponentInParent(batteryPickup, true) != null)
                || (ammoPickup != null && t.GetComponentInChildren(ammoPickup, true) != null) || (batteryPickup != null && t.GetComponentInChildren(batteryPickup, true) != null);
            if (hasScript) { continue; }
            sb.Append("- " + FullPath(t) + " pos " + t.position.ToString("F2") + " colliders:");
            foreach (Collider c in t.GetComponentsInChildren<Collider>(true)) { sb.Append(" [" + c.name + ": " + Describe(c) + "]"); }
            sb.Append("\n");
        }

        // The scripts themselves, as they are in this project.
        foreach (string typeName in new string[] { "AmmoPickup", "BatteryPickup", "Ammo", "AmmoType", "FlashLightSystem" })
        {
            string[] guids = AssetDatabase.FindAssets(typeName + " t:MonoScript");
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(path) != typeName) { continue; }
                sb.Append("\n===== " + path + " =====\n" + File.ReadAllText(path) + "\n");
            }
        }

        Debug.Log(sb.ToString());
        File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "../FinalBuilds/pickups.txt")), sb.ToString());
    }

    // Fixes the two problems the report found:
    // 1. A pickup script has to be on the same object as the trigger collider, or OnTriggerEnter never runs.
    //    So each pickup script moves to the top object of its pickup, which gets one trigger big enough for the player to reach.
    // 2. An ammo pickup has to give a type of ammo the player actually carries, or the Ammo script can't find a slot for it.
    [MenuItem("Tools/Pickups/Fix Pickups")]
    static void Fix()
    {
        StringBuilder sb = new StringBuilder("FIX PICKUPS\n");
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Fix Pickups");

        // The ammo types the player has a slot for.
        System.Collections.Generic.List<int> carried = new System.Collections.Generic.List<int>();
        GameObject player = GameObject.FindWithTag("Player");
        Ammo playerAmmo = player != null ? player.GetComponentInChildren<Ammo>(true) : null;
        if (playerAmmo != null)
        {
            SerializedProperty slots = new SerializedObject(playerAmmo).FindProperty("ammoSlots");
            for (int i = 0; i < slots.arraySize; i++) { carried.Add(slots.GetArrayElementAtIndex(i).FindPropertyRelative("ammoType").enumValueIndex); }
        }

        foreach (Object o in SceneObjects(typeof(AmmoPickup)))
        {
            Component pickup = MoveToTop((Component)o, sb);
            MakeTrigger(pickup.gameObject, sb);
            SerializedObject so = new SerializedObject(pickup);
            SerializedProperty type = so.FindProperty("ammoType");
            if (carried.Count > 0 && !carried.Contains(type.enumValueIndex))
            {
                string before = type.enumDisplayNames[type.enumValueIndex];
                int magnum = System.Array.IndexOf(type.enumNames, "Magnum500");
                type.enumValueIndex = magnum >= 0 ? magnum : carried[0];
                so.ApplyModifiedProperties();
                sb.Append("  " + pickup.name + ": ammo type " + before + " -> " + type.enumDisplayNames[type.enumValueIndex] + "\n");
            }
        }
        foreach (Object o in SceneObjects(typeof(BatteryPickup)))
        {
            Component pickup = MoveToTop((Component)o, sb);
            MakeTrigger(pickup.gameObject, sb);
        }

        Undo.CollapseUndoOperations(group);
        Debug.Log(sb.ToString());
        File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "../FinalBuilds/pickups_fix.txt")), sb.ToString());
    }

    // Moves a pickup script up to the top object of its pickup (for example from a battery's light up to the battery itself).
    static Component MoveToTop(Component comp, StringBuilder sb)
    {
        Transform top = comp.transform;
        GameObject outer = PrefabUtility.GetOutermostPrefabInstanceRoot(comp.gameObject);
        if (outer != null && LooksLikePickup(outer.name)) { top = outer.transform; }
        while (top.parent != null && LooksLikePickup(top.parent.name)) { top = top.parent; }
        if (top == comp.transform) { return comp; }

        Component moved = top.GetComponent(comp.GetType());
        if (moved == null)
        {
            moved = Undo.AddComponent(top.gameObject, comp.GetType());
            UnityEditorInternal.ComponentUtility.CopyComponent(comp);
            UnityEditorInternal.ComponentUtility.PasteComponentValues(moved);
        }
        sb.Append("  moved " + comp.GetType().Name + " from " + FullPath(comp.transform) + " up to " + FullPath(top) + "\n");
        Undo.DestroyObjectImmediate(comp);
        return moved;
    }

    // Makes sure the pickup's top object has exactly one trigger, reaching at least 0.5m past its solid parts
    // (and 0.9m from its center) so the player can walk into it. Triggers lower down are turned off,
    // because those would send the message to the wrong object.
    static void MakeTrigger(GameObject top, StringBuilder sb)
    {
        float solid = 0f;
        Bounds look = new Bounds(top.transform.position, Vector3.zero);
        bool haveLook = false;
        foreach (Collider c in top.GetComponentsInChildren<Collider>())
        {
            if (c.isTrigger) { continue; }
            Vector3 offset = c.bounds.center - top.transform.position;
            solid = Mathf.Max(solid, Mathf.Abs(offset.x) + c.bounds.extents.x, Mathf.Abs(offset.z) + c.bounds.extents.z);
        }
        foreach (Renderer r in top.GetComponentsInChildren<Renderer>())
        {
            if (!haveLook) { look = r.bounds; haveLook = true; } else { look.Encapsulate(r.bounds); }
        }
        float need = Mathf.Max(0.9f, solid + 0.5f);

        foreach (Collider c in top.GetComponentsInChildren<Collider>())
        {
            if (c.isTrigger && c.gameObject != top && c.enabled)
            {
                Undo.RecordObject(c, "Fix Pickups");
                c.enabled = false;
                sb.Append("  " + top.name + ": turned off the trigger on child " + c.name + "\n");
            }
        }

        Collider keep = null;
        foreach (Collider c in top.GetComponents<Collider>())
        {
            if (!c.isTrigger || !c.enabled) { continue; }
            if (keep == null && (c is BoxCollider || c is SphereCollider)) { keep = c; continue; }
            Undo.RecordObject(c, "Fix Pickups");
            c.enabled = false;
            sb.Append("  " + top.name + ": turned off an extra " + c.GetType().Name + " trigger\n");
        }

        Vector3 scale = top.transform.lossyScale;
        float sx = Mathf.Max(Mathf.Abs(scale.x), 0.0001f), sz = Mathf.Max(Mathf.Abs(scale.z), 0.0001f);
        if (keep == null)
        {
            SphereCollider sphere = Undo.AddComponent<SphereCollider>(top);
            sphere.isTrigger = true;
            sphere.center = top.transform.InverseTransformPoint(haveLook ? look.center : top.transform.position);
            sphere.radius = need / Mathf.Max(sx, sz);
            sb.Append("  " + top.name + ": added a trigger sphere, " + need.ToString("F2") + "m across from center\n");
            return;
        }

        Undo.RecordObject(keep, "Fix Pickups");
        BoxCollider box = keep as BoxCollider;
        if (box != null)
        {
            Vector3 size = box.size;
            float before = Mathf.Min(size.x * sx, size.z * sz) * 0.5f;
            size.x = Mathf.Max(size.x, 2f * need / sx);
            size.z = Mathf.Max(size.z, 2f * need / sz);
            box.size = size;
            sb.Append("  " + top.name + ": trigger box reaches " + before.ToString("F2") + "m -> " + Mathf.Min(size.x * sx, size.z * sz) * 0.5f + "m from center\n");
        }
        SphereCollider ball = keep as SphereCollider;
        if (ball != null)
        {
            float s = Mathf.Max(sx, sz);
            float before = ball.radius * s;
            ball.radius = Mathf.Max(ball.radius, need / s);
            sb.Append("  " + top.name + ": trigger sphere radius " + before.ToString("F2") + "m -> " + (ball.radius * s).ToString("F2") + "m\n");
        }
    }

    static bool LooksLikePickup(string name)
    {
        string n = name.ToLower();
        return n.Contains("battery") || n.Contains("ammo") || n.Contains("12x70") || n.Contains("shell") || n.Contains("pickup");
    }

    // Every object of a type in the open scene, including turned-off ones (but not assets in the Project).
    static System.Collections.Generic.List<Object> SceneObjects(System.Type type)
    {
        System.Collections.Generic.List<Object> list = new System.Collections.Generic.List<Object>();
        foreach (Object o in Resources.FindObjectsOfTypeAll(type))
        {
            Component c = o as Component;
            if (c == null || EditorUtility.IsPersistent(c) || !c.gameObject.scene.IsValid()) { continue; }
            list.Add(o);
        }
        return list;
    }

    static string Describe(Collider c)
    {
        string s = c.GetType().Name + " trigger " + c.isTrigger + " enabled " + c.enabled + " bounds size " + c.bounds.size.ToString("F2");
        MeshCollider mc = c as MeshCollider;
        if (mc != null) { s += " convex " + mc.convex + " mesh " + (mc.sharedMesh != null ? mc.sharedMesh.name : "NONE"); }
        SphereCollider sc = c as SphereCollider;
        if (sc != null) { s += " radius " + sc.radius; }
        return s;
    }

    // The values shown in the Inspector for a script, such as Ammo Type and Ammo Amount.
    static string Fields(Component comp, string only = null)
    {
        StringBuilder sb = new StringBuilder();
        SerializedObject so = new SerializedObject(comp);
        SerializedProperty prop = so.GetIterator();
        bool enter = true;
        while (prop.NextVisible(enter))
        {
            enter = false;
            if (prop.name == "m_Script") { continue; }
            if (only != null && prop.name != only) { continue; }
            sb.Append(" | " + prop.name + " = " + Value(prop));
        }
        return sb.ToString();
    }

    static string Value(SerializedProperty prop)
    {
        switch (prop.propertyType)
        {
            case SerializedPropertyType.Integer: return prop.intValue.ToString();
            case SerializedPropertyType.Float: return prop.floatValue.ToString();
            case SerializedPropertyType.Boolean: return prop.boolValue.ToString();
            case SerializedPropertyType.String: return prop.stringValue;
            case SerializedPropertyType.Enum: return prop.enumValueIndex >= 0 && prop.enumValueIndex < prop.enumDisplayNames.Length ? prop.enumDisplayNames[prop.enumValueIndex] : prop.intValue.ToString();
            case SerializedPropertyType.ObjectReference: return prop.objectReferenceValue != null ? prop.objectReferenceValue.name : "None";
            default:
                if (prop.isArray)
                {
                    StringBuilder sb = new StringBuilder("[");
                    for (int i = 0; i < prop.arraySize; i++)
                    {
                        SerializedProperty el = prop.GetArrayElementAtIndex(i);
                        SerializedProperty end = el.GetEndProperty();
                        SerializedProperty child = el.Copy();
                        bool first = true;
                        sb.Append("{");
                        if (child.NextVisible(true))
                        {
                            while (!SerializedProperty.EqualContents(child, end))
                            {
                                if (!first) { sb.Append(", "); }
                                sb.Append(child.name + "=" + Value(child));
                                first = false;
                                if (!child.NextVisible(false)) { break; }
                            }
                        }
                        sb.Append("} ");
                    }
                    return sb.Append("]").ToString();
                }
                return prop.propertyType.ToString();
        }
    }

    static string FullPath(Transform t)
    {
        string path = t.name;
        for (Transform p = t.parent; p != null; p = p.parent) { path = p.name + "/" + path; }
        return path;
    }
}

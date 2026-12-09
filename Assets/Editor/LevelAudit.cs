using UnityEngine;
using UnityEngine.AI;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
using System.Text;
using System.Collections.Generic;

// Editor-only helper. It never goes into the built game.
// Checks the open level for empty slots, raptors that can't reach the player, pickups under the ground, and so on.
// Changes nothing. Writes FinalBuilds/level_audit.txt.
public static class LevelAudit
{
    static StringBuilder sb;

    static string PathOf(Transform t)
    {
        string p = t.name;
        while (t.parent != null) { t = t.parent; p = t.name + "/" + p; }
        return p;
    }

    static List<T> All<T>() where T : Component
    {
        List<T> list = new List<T>();
        foreach (T c in Resources.FindObjectsOfTypeAll<T>())
        {
            if (c == null || EditorUtility.IsPersistent(c) || !c.gameObject.scene.IsValid()) { continue; }
            list.Add(c);
        }
        return list;
    }

    static string Ground(Vector3 pos)
    {
        string s = "";
        Terrain terrain = Terrain.activeTerrain;
        if (terrain != null)
        {
            float h = terrain.SampleHeight(pos) + terrain.transform.position.y;
            if (pos.y < h - 0.5f) { s += " UNDER TERRAIN by " + (h - pos.y).ToString("0.0") + "m"; }
        }
        RaycastHit hit;
        if (!Physics.Raycast(pos + Vector3.up * 0.5f, Vector3.down, out hit, 30f, ~0, QueryTriggerInteraction.Ignore))
        {
            s += " NOTHING UNDERNEATH";
        }
        else if (hit.distance > 3f)
        {
            s += " floating " + (hit.distance - 0.5f).ToString("0.0") + "m above " + hit.collider.name;
        }
        return s;
    }

    static string Count(Component c, string field)
    {
        if (c == null) { return "-"; }
        SerializedProperty p = new SerializedObject(c).FindProperty(field);
        return p != null && p.isArray ? p.arraySize.ToString() : "?";
    }

    [MenuItem("Tools/Build/Audit Level")]
    static void Audit()
    {
        // The level has to be open to check it.
        if (EditorSceneManager.GetActiveScene().path != "Assets/Scenes/Terrain.unity")
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) { return; }
            EditorSceneManager.OpenScene("Assets/Scenes/Terrain.unity", OpenSceneMode.Single);
        }
        sb = new StringBuilder();
        var scene = EditorSceneManager.GetActiveScene();
        sb.Append("LEVEL AUDIT: " + scene.path + "\n\n");

        // Build list
        sb.Append("BUILD SCENE LIST\n");
        int i = 0;
        foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes) { sb.Append("  " + (i++) + ": " + s.path + (s.enabled ? "" : " (UNCHECKED)") + "\n"); }

        // Lighting
        sb.Append("\nLIGHTING\n  lighting data asset: " + (Lightmapping.lightingDataAsset != null ? Lightmapping.lightingDataAsset.name : "NONE (Generate Lighting not run)") + "\n");
        sb.Append("  lightmaps: " + LightmapSettings.lightmaps.Length + "\n");

        // Player
        sb.Append("\nPLAYER\n");
        GameObject[] players = GameObject.FindGameObjectsWithTag("Player");
        sb.Append("  objects tagged Player: " + players.Length + "\n");
        GameObject player = players.Length > 0 ? players[0] : null;
        if (player != null)
        {
            sb.Append("  at " + player.transform.position + Ground(player.transform.position) + "\n");
            NavMeshHit nh;
            sb.Append("  on NavMesh: " + NavMesh.SamplePosition(player.transform.position, out nh, 2f, NavMesh.AllAreas) + "\n");
            foreach (Light l in player.GetComponentsInChildren<Light>(true)) { sb.Append("  light " + l.name + ": " + l.type + " intensity " + l.intensity + " range " + l.range + " angle " + l.spotAngle + " active " + l.gameObject.activeInHierarchy + "\n"); }
        }

        // Weapons and ammo
        sb.Append("\nWEAPONS AND AMMO\n");
        foreach (Weapon w in All<Weapon>())
        {
            SerializedObject so = new SerializedObject(w);
            SerializedProperty t = so.FindProperty("ammoType");
            sb.Append("  weapon " + PathOf(w.transform) + " | " + t.enumNames[t.enumValueIndex] + " | active " + w.gameObject.activeInHierarchy + " | damage " + so.FindProperty("damage").floatValue + "\n");
        }
        foreach (Ammo a in All<Ammo>())
        {
            SerializedObject so = new SerializedObject(a);
            SerializedProperty slots = so.FindProperty("ammoSlots");
            if (slots != null && slots.isArray)
            {
                for (int k = 0; k < slots.arraySize; k++)
                {
                    SerializedProperty el = slots.GetArrayElementAtIndex(k);
                    SerializedProperty at = el.FindPropertyRelative("ammoType");
                    SerializedProperty amt = el.FindPropertyRelative("ammoAmount");
                    sb.Append("  starting ammo: " + (at != null ? at.enumNames[at.enumValueIndex] : "?") + " = " + (amt != null ? amt.intValue.ToString() : "?") + "\n");
                }
            }
        }
        foreach (MonoBehaviour mb in All<MonoBehaviour>())
        {
            if (mb == null) { continue; }
            string type = mb.GetType().Name;
            if (type != "AmmoPickup" && type != "BatteryPickup" && type != "WeaponPickup" && type != "FusePickup" && type != "KeyPickup") { continue; }
            SerializedObject so = new SerializedObject(mb);
            string extra = "";
            SerializedProperty p = so.FindProperty("ammoType"); if (p != null) { extra += " " + p.enumNames[p.enumValueIndex]; }
            p = so.FindProperty("ammoAmount"); if (p != null) { extra += " x" + p.intValue; }
            p = so.FindProperty("weaponToGive"); if (p != null) { extra += " gives " + (p.objectReferenceValue != null ? p.objectReferenceValue.name : "NOTHING"); }
            bool trigger = false;
            foreach (Collider c in mb.GetComponents<Collider>()) { if (c.isTrigger && c.enabled) { trigger = true; } }
            sb.Append("  " + type + " " + PathOf(mb.transform) + extra + " | active " + mb.gameObject.activeInHierarchy + (trigger ? "" : " | NO TRIGGER COLLIDER") + Ground(mb.transform.position) + "\n");
        }

        // Raptors
        sb.Append("\nRAPTORS\n");
        NavMeshTriangulation tri = NavMesh.CalculateTriangulation();
        sb.Append("  NavMesh triangles: " + tri.indices.Length / 3 + (tri.indices.Length == 0 ? "  <-- NO NAVMESH BAKED" : "") + "\n");
        System.Type surfaceType = System.Type.GetType("Unity.AI.Navigation.NavMeshSurface, Unity.AI.Navigation");
        if (surfaceType != null) { sb.Append("  NavMeshSurface components: " + Object.FindObjectsByType(surfaceType, FindObjectsInactive.Include, FindObjectsSortMode.None).Length + "\n"); }
        foreach (EnemyScript e in All<EnemyScript>())
        {
            SerializedObject so = new SerializedObject(e);
            Object target = so.FindProperty("target").objectReferenceValue;
            float chase = so.FindProperty("chaseRange").floatValue;
            NavMeshAgent agent = e.GetComponent<NavMeshAgent>();
            NavMeshHit nh;
            bool onMesh = NavMesh.SamplePosition(e.transform.position, out nh, 2f, NavMesh.AllAreas);
            string path = "";
            if (onMesh && player != null)
            {
                NavMeshPath np = new NavMeshPath();
                NavMeshHit ph;
                if (NavMesh.SamplePosition(player.transform.position, out ph, 3f, NavMesh.AllAreas))
                {
                    NavMesh.CalculatePath(nh.position, ph.position, NavMesh.AllAreas, np);
                    float len = 0f;
                    for (int c = 1; c < np.corners.Length; c++) { len += Vector3.Distance(np.corners[c - 1], np.corners[c]); }
                    path = " | path to player: " + np.status + " (" + len.ToString("0") + "m walk)";
                    if (np.status == NavMeshPathStatus.PathPartial && np.corners.Length > 0)
                    {
                        path += " gets stuck at " + np.corners[np.corners.Length - 1];
                        // What's around it, to tell which building or room it's in.
                        HashSet<string> near = new HashSet<string>();
                        foreach (Collider c in Physics.OverlapSphere(e.transform.position, 12f)) { if (c.transform.root != e.transform.root) { near.Add(c.transform.root.name + (c.transform.root != c.transform ? "/" + c.name : "")); } }
                        path += "\n      near: " + string.Join(", ", near);
                        foreach (MonoBehaviour d in All<MonoBehaviour>()) { if (d != null && (d.GetType().Name == "Door" || d.GetType().Name == "LockedDoor") && Vector3.Distance(d.transform.position, e.transform.position) < 25f) { path += "\n      door within 25m: " + PathOf(d.transform) + " (" + Vector3.Distance(d.transform.position, e.transform.position).ToString("0") + "m)"; } }
                    }
                }
                else { path = " | player not on NavMesh"; }
            }
            EnemyHealth h = e.GetComponent<EnemyHealth>();
            string hp = h != null ? new SerializedObject(h).FindProperty("hitPoints") != null ? new SerializedObject(h).FindProperty("hitPoints").floatValue.ToString() : "?" : "NO HEALTH";
            EnemyAttack atk = e.GetComponentInChildren<EnemyAttack>(true);
            string dmg = atk != null ? new SerializedObject(atk).FindProperty("damage").floatValue.ToString() : "NO ATTACK";
            float dist = player != null ? Vector3.Distance(player.transform.position, e.transform.position) : -1;
            sb.Append("  " + PathOf(e.transform) + " | active " + e.gameObject.activeInHierarchy + " | target " + (target != null ? target.name : "EMPTY") + " | chase " + chase + " | hp " + hp + " | bite " + dmg + " | agent " + (agent != null ? (agent.enabled ? "on" : "OFF") : "MISSING") + " | on NavMesh " + onMesh + path + " | " + dist.ToString("0") + "m from start" + Ground(e.transform.position) + " | sounds roar/bite/death " + Count(e, "roarSounds") + "/" + Count(atk, "attackSounds") + "/" + Count(h, "deathSounds") + "\n");
        }

        // Big props (containers, vehicles): do they block the player and the raptors?
        sb.Append("\nBIG PROPS (containers / vehicles)\n");
        string[] words = { "conex", "container", "cargo", "shipping", "truck", "car", "jeep", "vehicle", "van", "bus", "humvee", "trailer" };
        HashSet<Transform> seen = new HashSet<Transform>();
        foreach (Renderer r in All<Renderer>())
        {
            GameObject rootGo = PrefabUtility.GetOutermostPrefabInstanceRoot(r.gameObject);
            Transform top = rootGo != null ? rootGo.transform : r.transform;
            if (top.GetComponentInChildren<EnemyScript>(true) != null) { continue; }
            string low = top.name.ToLower();
            bool match = false;
            foreach (string wd in words) { if (low.Contains(wd)) { match = true; } }
            if (!match || seen.Contains(top) || !top.gameObject.activeInHierarchy) { continue; }
            seen.Add(top);
            Bounds b = new Bounds(top.position, Vector3.zero);
            bool firstB = true;
            foreach (Renderer rr in top.GetComponentsInChildren<Renderer>()) { if (firstB) { b = rr.bounds; firstB = false; } else { b.Encapsulate(rr.bounds); } }
            int solid = 0;
            foreach (Collider c in top.GetComponentsInChildren<Collider>()) { if (!c.isTrigger && c.enabled) { solid++; } }
            NavMeshHit under;
            bool walkThrough = NavMesh.SamplePosition(new Vector3(b.center.x, b.min.y + 0.2f, b.center.z), out under, 0.6f, NavMesh.AllAreas) && under.position.y < b.min.y + 1f;
            sb.Append("  " + PathOf(top) + " | size " + b.size.x.ToString("0.0") + "x" + b.size.y.ToString("0.0") + "x" + b.size.z.ToString("0.0") + " | solid colliders " + solid + (solid == 0 ? " <-- PLAYER WALKS THROUGH" : "") + (walkThrough ? " | NAVMESH UNDER IT (raptors walk through, rebake)" : "") + "\n");
        }

        // Objectives
        sb.Append("\nOBJECTIVE CHAIN\n");
        foreach (MonoBehaviour mb in All<MonoBehaviour>())
        {
            if (mb == null) { continue; }
            string type = mb.GetType().Name;
            if (type != "FuseBox" && type != "Generator" && type != "LevelComplete" && type != "LockedDoor" && type != "ObjectiveTracker" && type != "RoarTrigger") { continue; }
            sb.Append("  " + type + " " + PathOf(mb.transform) + " | active " + mb.gameObject.activeInHierarchy + "\n");
        }

        // Empty slots on our own scripts
        sb.Append("\nEMPTY SLOTS ON PROJECT SCRIPTS (Assets/Scripts and the handout scripts)\n");
        int empty = 0;
        foreach (MonoBehaviour mb in All<MonoBehaviour>())
        {
            if (mb == null) { continue; }
            MonoScript ms = MonoScript.FromMonoBehaviour(mb);
            string sp = ms != null ? AssetDatabase.GetAssetPath(ms) : "";
            if (!sp.StartsWith("Assets/Scripts") && !sp.StartsWith("Assets/PBS Barrels and Crates/Scripts")) { continue; }
            SerializedObject so = new SerializedObject(mb);
            SerializedProperty it = so.GetIterator();
            bool enter = true;
            while (it.NextVisible(enter))
            {
                enter = it.propertyType == SerializedPropertyType.Generic;
                if (it.propertyType == SerializedPropertyType.ObjectReference && it.name != "m_Script" && it.objectReferenceValue == null)
                {
                    sb.Append("  " + PathOf(mb.transform) + " | " + mb.GetType().Name + " | " + it.propertyPath + "\n");
                    empty++;
                }
            }
        }
        sb.Append("  total empty: " + empty + "\n");

        // Misc
        sb.Append("\nMISC\n");
        int listeners = 0; foreach (AudioListener al in All<AudioListener>()) { if (al.enabled && al.gameObject.activeInHierarchy) { listeners++; } }
        sb.Append("  active Audio Listeners: " + listeners + "\n");
        sb.Append("  Event Systems: " + All<UnityEngine.EventSystems.EventSystem>().Count + "\n");
        int missing = 0;
        foreach (Transform t in All<Transform>()) { missing += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject); }
        sb.Append("  missing-script slots (the yellow warnings): " + missing + "\n");
        int music = 0;
        foreach (AudioSource src in All<AudioSource>()) { sb.Append("  AudioSource " + PathOf(src.transform) + " | " + (src.clip != null ? src.clip.name : "no clip") + " | loop " + src.loop + " | playOnAwake " + src.playOnAwake + " | active " + src.gameObject.activeInHierarchy + "\n"); music++; }

        string outPath = Path.GetFullPath(Path.Combine(Application.dataPath, "../FinalBuilds/level_audit.txt"));
        File.WriteAllText(outPath, sb.ToString());
        Debug.Log("Level audit written to " + outPath);
    }
}

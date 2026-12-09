using UnityEngine;
using UnityEngine.AI;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;

// Editor-only helper. It never goes into the built game.
// Adds a hidden copy of the raptor prefab (switched off), points it at the player,
// and puts it in the FuseBox's Ambush Raptor slot. Running it again replaces the old one.
public static class AmbushSetup
{
    [MenuItem("Tools/Objectives/Add Fuse Box Ambush Raptor")]
    static void Add()
    {
        string report = "AMBUSH RAPTOR\n";
        FuseBox fuseBox = Object.FindAnyObjectByType<FuseBox>();
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemy.prefab");
        if (fuseBox == null || player == null || prefab == null)
        {
            report += "MISSING: fuse box " + (fuseBox != null) + ", player " + (player != null) + ", raptor prefab " + (prefab != null) + "\n";
            Debug.Log(report);
            File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "../FinalBuilds/ambush.txt")), report);
            return;
        }

        // Replace an earlier one (it's switched off, so search inactive objects too).
        foreach (EnemyScript e in Resources.FindObjectsOfTypeAll<EnemyScript>())
        {
            if (!EditorUtility.IsPersistent(e) && e.gameObject.scene.IsValid() && e.name == "Ambush Raptor") { Undo.DestroyObjectImmediate(e.gameObject); report += "removed the old Ambush Raptor\n"; }
        }

        GameObject raptor = (GameObject)PrefabUtility.InstantiatePrefab(prefab, fuseBox.gameObject.scene);
        Undo.RegisterCreatedObjectUndo(raptor, "Add Ambush Raptor");
        raptor.name = "Ambush Raptor";

        // Park it on the walkable ground near the fuse box. The FuseBox script moves it behind the player anyway.
        NavMeshHit hit;
        Vector3 park = fuseBox.transform.position;
        bool fuseOnMesh = NavMesh.SamplePosition(park, out hit, 5f, NavMesh.AllAreas);
        if (fuseOnMesh) { park = hit.position; }
        raptor.transform.position = park;

        // Point it at the player, like the other raptors.
        SerializedObject es = new SerializedObject(raptor.GetComponent<EnemyScript>());
        es.FindProperty("target").objectReferenceValue = player.transform;
        es.ApplyModifiedProperties();

        // Hidden until the fuse goes in.
        raptor.SetActive(false);

        SerializedObject fs = new SerializedObject(fuseBox);
        fs.FindProperty("ambushRaptor").objectReferenceValue = raptor;
        fs.ApplyModifiedProperties();

        report += "fuse box: " + fuseBox.name + " at " + fuseBox.transform.position.ToString("0.0") + "\n";
        report += "walkable ground near the fuse box: " + fuseOnMesh + (fuseOnMesh ? " (" + Vector3.Distance(hit.position, fuseBox.transform.position).ToString("0.0") + "m away)" : "") + "\n";

        // How far an ambush could land in eight directions around the fuse box, to check there's room.
        if (fuseOnMesh)
        {
            string ring = "room around the fuse box (meters the raptor can appear behind the player, max 8): ";
            for (int a = 0; a < 360; a += 45)
            {
                Vector3 dir = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                NavMeshHit rh;
                float d = NavMesh.Raycast(hit.position, hit.position + dir * 8f, out rh, NavMesh.AllAreas) ? Vector3.Distance(hit.position, rh.position) : 8f;
                ring += a + "deg " + d.ToString("0.0") + "  ";
            }
            report += ring + "\n";
        }
        report += "ambush raptor target: " + player.name + ", starts switched off, in the FuseBox slot\n";

        EditorSceneManager.MarkSceneDirty(fuseBox.gameObject.scene);
        EditorSceneManager.SaveScene(fuseBox.gameObject.scene);
        report += "scene saved\n";
        Debug.Log(report);
        File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "../FinalBuilds/ambush.txt")), report);
    }

    // Play mode only: springs the ambush right now, as if the fuse just went in, and reports where the raptor landed.
    [MenuItem("Tools/Objectives/Test Ambush (Play mode)")]
    static void Test()
    {
        if (!Application.isPlaying) { Debug.Log("Press Play first."); return; }
        FuseBox fuseBox = Object.FindAnyObjectByType<FuseBox>();
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        fuseBox.SendMessage("SpringAmbush", player.transform);
        GameObject raptor = GameObject.Find("Ambush Raptor");
        string report = "AMBUSH TEST\n";
        if (raptor == null) { report += "raptor not active\n"; }
        else
        {
            Vector3 toRaptor = raptor.transform.position - player.transform.position;
            float behind = Vector3.Dot(Camera.main.transform.forward.normalized, toRaptor.normalized);
            NavMeshAgent agent = raptor.GetComponent<NavMeshAgent>();
            report += "raptor at " + raptor.transform.position.ToString("0.0") + ", " + toRaptor.magnitude.ToString("0.0") + "m from player\n";
            report += "facing check (-1 = directly behind the player): " + behind.ToString("0.00") + "\n";
            report += "agent on NavMesh: " + (agent != null && agent.isOnNavMesh) + "\n";
        }
        Debug.Log(report);
        File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "../FinalBuilds/ambush_test.txt")), report);
    }

    // Select the fence piece by the hole, then run this. It puts the "Ambush Spawn Point" there,
    // on walkable ground the raptor can run from to the fuse box, and fills the FuseBox's Ambush Spawn Point slot.
    [MenuItem("Tools/Objectives/Set Ambush Spawn At Selected Object")]
    static void SetSpawn()
    {
        GameObject sel = Selection.activeGameObject;
        FuseBox fuseBox = Object.FindAnyObjectByType<FuseBox>();
        if (sel == null || !sel.scene.IsValid() || fuseBox == null)
        {
            EditorUtility.DisplayDialog("Ambush Spawn", "Select the fence piece next to the hole (in the Hierarchy or Scene view), then run this again.", "OK");
            return;
        }
        string report = "AMBUSH SPAWN\nselected: " + sel.name + "\n";

        // The middle of the selected object, at its base.
        Bounds b = new Bounds(sel.transform.position, Vector3.zero);
        foreach (Renderer r in sel.GetComponentsInChildren<Renderer>()) { b.Encapsulate(r.bounds); }
        Vector3 center = new Vector3(b.center.x, b.min.y, b.center.z);

        // Where the raptor will run to.
        NavMeshHit fh;
        Vector3 goal = fuseBox.transform.position;
        if (NavMesh.SamplePosition(goal, out fh, 5f, NavMesh.AllAreas)) { goal = fh.position; }

        // Try spots on and around the selected object, closest first, and keep the first one
        // the raptor can actually run from all the way to the fuse box.
        Vector3 best = Vector3.zero;
        bool found = false;
        float bestPath = 0f;
        for (float radius = 0f; radius <= 10f && !found; radius += 1f)
        {
            int steps = radius == 0f ? 1 : 16;
            for (int i = 0; i < steps && !found; i++)
            {
                Vector3 p = center + Quaternion.Euler(0f, i * 360f / steps, 0f) * Vector3.forward * radius;
                NavMeshHit h;
                if (!NavMesh.SamplePosition(p, out h, 2f, NavMesh.AllAreas)) { continue; }
                NavMeshPath path = new NavMeshPath();
                if (NavMesh.CalculatePath(h.position, goal, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete)
                {
                    best = h.position;
                    found = true;
                    for (int c = 1; c < path.corners.Length; c++) { bestPath += Vector3.Distance(path.corners[c - 1], path.corners[c]); }
                }
            }
        }
        if (!found)
        {
            report += "NO spot within 10 m of that object can reach the fuse box. Pick a spot on the fuse box side of the fence.\n";
            Debug.Log(report);
            File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "../FinalBuilds/ambush_spawn.txt")), report);
            return;
        }

        GameObject sp = GameObject.Find("Ambush Spawn Point");
        if (sp == null) { sp = new GameObject("Ambush Spawn Point"); Undo.RegisterCreatedObjectUndo(sp, "Ambush Spawn Point"); }
        Undo.RecordObject(sp.transform, "Move Ambush Spawn Point");
        sp.transform.position = best;

        SerializedObject fs = new SerializedObject(fuseBox);
        fs.FindProperty("ambushSpawnPoint").objectReferenceValue = sp.transform;
        fs.ApplyModifiedProperties();

        report += "spawn point at " + best.ToString("0.0") + ", " + Vector3.Distance(best, center).ToString("0.0") + " m from the selected object\n";
        report += "straight-line distance to the fuse box: " + Vector3.Distance(best, goal).ToString("0") + " m\n";
        report += "running distance to the fuse box: " + bestPath.ToString("0") + " m\n";

        EditorSceneManager.MarkSceneDirty(fuseBox.gameObject.scene);
        EditorSceneManager.SaveScene(fuseBox.gameObject.scene);
        report += "scene saved\n";
        Selection.activeGameObject = sp;
        Debug.Log(report);
        File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "../FinalBuilds/ambush_spawn.txt")), report);
    }
}

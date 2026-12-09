using UnityEngine;
using UnityEngine.AI;
using UnityEditor;
using System.IO;
using System.Collections.Generic;
using System.Reflection;

// Editor-only helper. It never goes into the built game.
// In Play mode: moves the player to a few spots around the level and saves a screenshot of the Game view
// at each one into FinalBuilds/itch. Raptors are paused while it runs so nothing attacks.
public static class ItchScreenshots
{
    class Shot { public string name; public Vector3 feet; public float yaw; public float pitch; }

    static List<Shot> shots;
    static int index, frame, phase;
    static string folder;
    static string report;

    [MenuItem("Tools/Build/Capture itch Screenshots (Play mode)")]
    static void Begin()
    {
        if (!Application.isPlaying) { Debug.Log("Press Play first."); return; }
        folder = Path.GetFullPath(Path.Combine(Application.dataPath, "../FinalBuilds/itch"));
        Directory.CreateDirectory(folder);
        report = "ITCH SCREENSHOTS\n";

        // Stop mouse look from turning the camera while the shots are taken.
        GameObject p0 = GameObject.FindGameObjectWithTag("Player");
        MonoBehaviour fpc0 = p0.GetComponent("FirstPersonController") as MonoBehaviour;
        if (fpc0 != null) { fpc0.enabled = false; }

        // Pause the raptors (they still play their idle animation).
        foreach (EnemyScript e in Object.FindObjectsByType<EnemyScript>(FindObjectsInactive.Exclude)) { e.enabled = false; }

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        shots = new List<Shot>();
        shots.Add(new Shot { name = "01_start", feet = player.transform.position, yaw = player.transform.eulerAngles.y, pitch = 0f });
        AddShot("02_raptor", Find("Enemy (6)"), 7f);
        AddShot("03_server_room", Find("Enemy (5)"), 6f);
        AddShot("04_generator", Find("Generator"), 4.5f);
        AddShot("05_fuse_box", Find("FuseBox"), 3.5f);
        AddShot("06_gate", Find("Cylinder (5)"), 10f);
        AddShot("07_raptor_close", Find("Enemy (4)"), 5f);
        AddShot("08_control_tower", Find("Control Panel _Lo002"), 3.5f);

        index = 0; frame = 0; phase = 0;
        EditorApplication.update += Step;
    }

    static GameObject Find(string name)
    {
        GameObject g = GameObject.Find(name);
        if (g == null) { report += "not found: " + name + "\n"; }
        return g;
    }

    static Bounds BoundsOf(GameObject g)
    {
        Bounds b = new Bounds(g.transform.position, Vector3.zero);
        foreach (Renderer r in g.GetComponentsInChildren<Renderer>()) { b.Encapsulate(r.bounds); }
        return b;
    }

    // Looks for a walkable spot about "distance" away with a clear view of the target.
    static void AddShot(string name, GameObject target, float distance)
    {
        if (target == null) { return; }
        Bounds b = BoundsOf(target);
        Vector3 look = b.center;
        for (float d = distance; d >= 2f; d -= 1.5f)
        {
            for (int i = 0; i < 16; i++)
            {
                Vector3 dir = Quaternion.Euler(0f, i * 22.5f, 0f) * Vector3.forward;
                Vector3 p = new Vector3(look.x, b.min.y, look.z) + dir * (d + Mathf.Max(b.extents.x, b.extents.z) * 0.5f);
                NavMeshHit hit;
                if (!NavMesh.SamplePosition(p, out hit, 1.5f, NavMesh.AllAreas)) { continue; }
                Vector3 eye = hit.position + Vector3.up * 1.4f;
                RaycastHit rh;
                // Clear view = nothing in the way except things right next to the target.
                if (Physics.Linecast(eye, look, out rh, ~0, QueryTriggerInteraction.Ignore) && Vector3.Distance(rh.point, look) > Mathf.Max(1.5f, b.extents.magnitude)) { continue; }
                Vector3 to = look - eye;
                Vector3 flat = new Vector3(to.x, 0f, to.z);
                Shot s = new Shot { name = name, feet = hit.position, yaw = Quaternion.LookRotation(flat).eulerAngles.y };
                s.pitch = Mathf.Clamp(-Mathf.Atan2(to.y, flat.magnitude) * Mathf.Rad2Deg, -30f, 30f);
                shots.Add(s);
                return;
            }
        }
        report += "no clear view found for " + name + "\n";
    }

    static void Step()
    {
        if (!Application.isPlaying) { EditorApplication.update -= Step; return; }
        frame++;
        if (phase == 0)
        {
            Teleport(shots[index]);
            phase = 1; frame = 0;
        }
        else if (phase == 1 && frame >= 30)
        {
            string path = Path.Combine(folder, "SURVIVAL_" + shots[index].name + ".png");
            ScreenCapture.CaptureScreenshot(path);
            report += shots[index].name + " at " + shots[index].feet.ToString("0") + "\n";
            phase = 2; frame = 0;
        }
        else if (phase == 2 && frame >= 15)
        {
            index++;
            phase = 0;
            if (index >= shots.Count)
            {
                EditorApplication.update -= Step;
                MonoBehaviour fpcEnd = GameObject.FindGameObjectWithTag("Player").GetComponent("FirstPersonController") as MonoBehaviour;
                if (fpcEnd != null) { fpcEnd.enabled = true; }
                report += "DONE\n";
                File.WriteAllText(Path.Combine(folder, "shots.txt"), report);
                Debug.Log(report);
            }
        }
    }

    static void Teleport(Shot s)
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        CharacterController cc = player.GetComponent<CharacterController>();
        if (cc != null) { cc.enabled = false; }
        player.transform.SetPositionAndRotation(s.feet, Quaternion.Euler(0f, s.yaw, 0f));
        if (cc != null) { cc.enabled = true; }
        // Tilt the camera up or down (the camera follows PlayerCameraRoot).
        Transform camRoot = player.transform.Find("PlayerCameraRoot");
        if (camRoot != null) { camRoot.localRotation = Quaternion.Euler(s.pitch, 0f, 0f); }
    }
}

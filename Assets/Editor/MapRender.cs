using UnityEngine;
using UnityEditor;
using System.IO;
using System.Text;

// Editor-only helper. It never goes into the built game.
// Renders the level straight down from above into FinalBuilds/itch/map_raw.png,
// and lists where the important objects are on that picture (map_points.txt) so they can be labeled.
public static class MapRender
{
    [MenuItem("Tools/Build/Render Top-Down Map")]
    static void Render()
    {
        Terrain t = Terrain.activeTerrain;
        Vector3 tp = t.transform.position;
        Vector3 ts = t.terrainData.size;
        float maxY = tp.y + ts.y + 200f;

        // Frame the area where the action is (everything the player can reach), with some margin.
        Bounds area = new Bounds();
        bool first = true;
        foreach (string n in new string[] { "Player", "FuseBox", "Generator", "Control Panel _Lo002", "T-Rex Scare", "TRexRoar", "Ambush Spawn Point", "Fuse", "USBKey_Yellow", "VintageRifle" })
        {
            GameObject g = GameObject.Find(n);
            if (g == null) { continue; }
            if (first) { area = new Bounds(g.transform.position, Vector3.one); first = false; } else { area.Encapsulate(g.transform.position); }
        }
        foreach (EnemyScript e in Object.FindObjectsByType<EnemyScript>(FindObjectsInactive.Include)) { area.Encapsulate(e.transform.position); }
        area.Expand(new Vector3(60f, 0f, 60f));
        float half = Mathf.Max(area.extents.x, area.extents.z);

        GameObject camGo = new GameObject("MapCam");
        camGo.hideFlags = HideFlags.HideAndDontSave;
        Camera cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = half;
        cam.aspect = 1f;
        cam.transform.position = new Vector3(area.center.x, maxY, area.center.z);
        cam.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        cam.nearClipPlane = 1f;
        cam.farClipPlane = 2000f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.15f, 0.15f, 0.15f);

        bool fog = RenderSettings.fog;
        RenderSettings.fog = false;
        int size = 2048;
        RenderTexture rt = new RenderTexture(size, size, 24);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, size, size), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        cam.targetTexture = null;
        RenderSettings.fog = fog;

        string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "../FinalBuilds/itch"));
        Directory.CreateDirectory(folder);
        File.WriteAllBytes(Path.Combine(folder, "map_raw.png"), tex.EncodeToPNG());

        // Where things are on the picture (pixels from the top-left).
        StringBuilder sb = new StringBuilder();
        System.Action<string, Vector3> add = (label, w) =>
        {
            Vector3 v = cam.WorldToViewportPoint(w);
            sb.Append(label + "|" + Mathf.RoundToInt(v.x * size) + "|" + Mathf.RoundToInt((1f - v.y) * size) + "\n");
        };
        foreach (string n in new string[] { "Player", "FuseBox", "Fuse", "Generator", "Control Panel _Lo002", "T-Rex Scare", "TRexRoar", "Ambush Spawn Point", "USBKey_Yellow", "VintageRifle", "door", "ServerRoomLamps" })
        {
            GameObject g = GameObject.Find(n);
            if (g != null) { add(n, g.transform.position); }
        }
        foreach (EnemyScript e in Object.FindObjectsByType<EnemyScript>(FindObjectsInactive.Exclude)) { add("Raptor:" + e.name, e.transform.position); }
        foreach (MonoBehaviour mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Exclude))
        {
            if (mb == null) { continue; }
            string ty = mb.GetType().Name;
            if (ty == "BatteryPickup" || ty == "AmmoPickup") { add(ty + ":" + mb.name, mb.transform.position); }
        }
        File.WriteAllText(Path.Combine(folder, "map_points.txt"), sb.ToString());
        Object.DestroyImmediate(camGo);
        Object.DestroyImmediate(rt);
        Debug.Log("Map rendered to " + folder);
    }
}

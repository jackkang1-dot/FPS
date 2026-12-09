using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using System.IO;
using System.Text;
using System.Collections.Generic;
using UnityEditor.SceneManagement;

// Editor-only helper. It never goes into the built game.
// Lists the lights, sky, fog and post-processing in the open scene, and saves it to FinalBuilds/lighting.txt.
public static class LightingReport
{
    [MenuItem("Tools/Lights/Report Sky And Lighting")]
    static void Report()
    {
        StringBuilder sb = new StringBuilder("SKY AND LIGHTING REPORT\n");
        sb.Append("skybox " + (RenderSettings.skybox != null ? RenderSettings.skybox.name + " (" + RenderSettings.skybox.shader.name + ")" : "none") + "\n");
        sb.Append("sun source " + (RenderSettings.sun != null ? RenderSettings.sun.name : "none") + "\n");
        sb.Append("ambient mode " + RenderSettings.ambientMode + " intensity " + RenderSettings.ambientIntensity + " sky color " + RenderSettings.ambientSkyColor + "\n");
        sb.Append("reflection intensity " + RenderSettings.reflectionIntensity + "\n");
        sb.Append("fog " + RenderSettings.fog + " mode " + RenderSettings.fogMode + " color " + RenderSettings.fogColor + " density " + RenderSettings.fogDensity + " start " + RenderSettings.fogStartDistance + " end " + RenderSettings.fogEndDistance + "\n");
        sb.Append("lighting data asset " + (Lightmapping.lightingDataAsset != null ? Lightmapping.lightingDataAsset.name : "none") + "\n");

        foreach (Object o in Resources.FindObjectsOfTypeAll(typeof(Light)))
        {
            Light l = (Light)o;
            if (EditorUtility.IsPersistent(l) || !l.gameObject.scene.IsValid()) { continue; }
            if (l.type != LightType.Directional) { continue; }
            sb.Append("directional light " + FullPath(l.transform) + " active " + l.gameObject.activeInHierarchy + " enabled " + l.enabled + " intensity " + l.intensity + " color " + l.color + " temp " + (l.useColorTemperature ? l.colorTemperature.ToString() : "off") + " shadows " + l.shadows + " strength " + l.shadowStrength + " rotation " + l.transform.eulerAngles.ToString("F0") + "\n");
        }

        foreach (Camera cam in Object.FindObjectsByType<Camera>())
        {
            UniversalAdditionalCameraData data = cam.GetComponent<UniversalAdditionalCameraData>();
            sb.Append("camera " + FullPath(cam.transform) + " clear " + cam.clearFlags + " postprocessing " + (data != null ? data.renderPostProcessing.ToString() : "?") + "\n");
        }

        foreach (Volume v in Object.FindObjectsByType<Volume>())
        {
            sb.Append("volume " + FullPath(v.transform) + " active " + v.gameObject.activeInHierarchy + " global " + v.isGlobal + " weight " + v.weight + " profile " + (v.sharedProfile != null ? v.sharedProfile.name : "none") + "\n");
            if (v.sharedProfile == null) { continue; }
            foreach (VolumeComponent c in v.sharedProfile.components)
            {
                sb.Append("   " + c.GetType().Name + " active " + c.active);
                foreach (VolumeParameter p in c.parameters)
                {
                    if (p.overrideState) { sb.Append(" | " + p.GetType().Name.Replace("Parameter", "") + "=" + p); }
                }
                sb.Append("\n");
            }
        }

        Debug.Log(sb.ToString());
        File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "../FinalBuilds/lighting.txt")), sb.ToString());
    }

    // Sets up a gray, storm-is-coming look: one dimmer, cooler sun, a dark gray sky with no sun disc,
    // light fog that matches the sky, and slightly washed-out colors. Every value can be tuned afterward.
    [MenuItem("Tools/Lights/Apply Storm Look")]
    static void ApplyStormLook()
    {
        StringBuilder sb = new StringBuilder("STORM LOOK\n");
        sb.Append("before: skybox " + (RenderSettings.skybox != null ? RenderSettings.skybox.name : "none") + ", ambient " + RenderSettings.ambientIntensity + ", reflections " + RenderSettings.reflectionIntensity + ", fog " + RenderSettings.fog + "\n");

        // 1. Only one sun, dimmer and cooler, with softer shadows.
        List<Light> suns = new List<Light>();
        foreach (Object o in Resources.FindObjectsOfTypeAll(typeof(Light)))
        {
            Light l = (Light)o;
            if (EditorUtility.IsPersistent(l) || !l.gameObject.scene.IsValid() || l.gameObject.hideFlags != HideFlags.None) { continue; }
            if (l.type == LightType.Directional && l.enabled && l.gameObject.activeInHierarchy && l.name != "Lightning") { suns.Add(l); }
        }
        Light sun = RenderSettings.sun != null && suns.Contains(RenderSettings.sun) ? RenderSettings.sun : (suns.Count > 0 ? suns[0] : null);
        foreach (Light l in suns)
        {
            if (l == sun) { continue; }
            Undo.RecordObject(l, "Storm Look");
            l.enabled = false;
            sb.Append("turned off the extra sun " + FullPath(l.transform) + "\n");
        }
        if (sun != null)
        {
            Undo.RecordObject(sun, "Storm Look");
            sun.intensity = 0.55f;
            sun.color = new Color(0.72f, 0.77f, 0.84f);
            sun.useColorTemperature = false;
            sun.shadowStrength = 0.5f;
            sb.Append("sun " + FullPath(sun.transform) + ": intensity 0.55, pale gray-blue, shadow strength 0.5\n");
        }

        // 2. A dark gray sky with no visible sun.
        string skyPath = "Assets/Materials/StormSky.mat";
        Material sky = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
        if (sky == null)
        {
            sky = new Material(Shader.Find("Skybox/Procedural"));
            AssetDatabase.CreateAsset(sky, skyPath);
        }
        sky.SetFloat("_SunDisk", 0f);
        sky.DisableKeyword("_SUNDISK_SIMPLE");
        sky.DisableKeyword("_SUNDISK_HIGH_QUALITY");
        sky.EnableKeyword("_SUNDISK_NONE");
        sky.SetFloat("_AtmosphereThickness", 0.8f);
        sky.SetColor("_SkyTint", new Color(0.32f, 0.34f, 0.37f));
        sky.SetColor("_GroundColor", new Color(0.22f, 0.23f, 0.24f));
        sky.SetFloat("_Exposure", 0.55f);
        EditorUtility.SetDirty(sky);
        RenderSettings.skybox = sky;
        sb.Append("sky: new material " + skyPath + "\n");

        // 3. Less light bouncing around from the sky, and light fog the color of the sky.
        RenderSettings.ambientIntensity = 0.8f;
        RenderSettings.reflectionIntensity = 0.7f;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogColor = new Color(0.40f, 0.42f, 0.45f);
        RenderSettings.fogDensity = 0.008f;
        sb.Append("ambient 0.8, reflections 0.7, fog on (exponential, density 0.008)\n");

        // 4. Slightly washed-out, cooler colors through the existing post-processing.
        foreach (Volume v in Object.FindObjectsByType<Volume>())
        {
            if (!v.isGlobal || v.sharedProfile == null) { continue; }
            ColorAdjustments color;
            if (!v.sharedProfile.TryGet(out color)) { color = v.sharedProfile.Add<ColorAdjustments>(); }
            Undo.RecordObject(color, "Storm Look");
            color.active = true;
            color.saturation.overrideState = true;
            color.saturation.value = -25f;
            color.colorFilter.overrideState = true;
            color.colorFilter.value = new Color(0.92f, 0.96f, 1f);
            EditorUtility.SetDirty(color);
            EditorUtility.SetDirty(v.sharedProfile);
            sb.Append("post-processing " + v.sharedProfile.name + ": saturation -25, slight blue tint\n");
        }

        DynamicGI.UpdateEnvironment();
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        SceneView.RepaintAll();
        Debug.Log(sb.ToString());
        File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "../FinalBuilds/storm.txt")), sb.ToString());
    }

    static string FullPath(Transform t)
    {
        string path = t.name;
        for (Transform p = t.parent; p != null; p = p.parent) { path = p.name + "/" + path; }
        return path;
    }
}

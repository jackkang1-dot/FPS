using UnityEngine;
using UnityEngine.Networking;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
using System.Security.Cryptography;
using System.Text;

// Editor-only helper. It never goes into the built game.
// Downloads a free overcast sky from Poly Haven (CC0 license, no credit needed) into Assets/Materials/Sky,
// turns it into a skybox material, puts it in the Lighting window's Skybox slot, and matches the fog to it.
public static class SkyDownloader
{
    const string SkyUrl = "https://dl.polyhaven.org/file/ph-assets/HDRIs/hdr/2k/kloofendal_overcast_puresky_2k.hdr";
    const string SkyMd5 = "26462123fc5ce757a331553d05e4db37";
    const string SkyFile = "Assets/Materials/Sky/kloofendal_overcast_puresky_2k.hdr";
    const string SkyMaterial = "Assets/Materials/Sky/StormClouds.mat";

    static UnityWebRequest request;

    [MenuItem("Tools/Lights/Download Cloudy Sky")]
    static void DownloadCloudySky()
    {
        if (request != null) { Debug.LogWarning("The sky is still downloading."); return; }
        if (File.Exists(FullPath(SkyFile))) { Setup(); return; }
        request = UnityWebRequest.Get(SkyUrl);
        request.SendWebRequest();
        EditorApplication.update += WaitForDownload;
        Debug.Log("CLOUDY SKY downloading " + SkyUrl);
    }

    // Checks every editor frame until the download finishes.
    static void WaitForDownload()
    {
        if (!request.isDone) { return; }
        EditorApplication.update -= WaitForDownload;
        UnityWebRequest done = request;
        request = null;

        if (done.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError("CLOUDY SKY download failed: " + done.error);
            done.Dispose();
            return;
        }
        byte[] data = done.downloadHandler.data;
        done.Dispose();

        // Make sure the file arrived complete and is the exact one Poly Haven lists.
        string md5 = Md5(data);
        if (md5 != SkyMd5)
        {
            Debug.LogError("CLOUDY SKY file didn't match (got " + md5 + "). Nothing was saved.");
            return;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(FullPath(SkyFile)));
        File.WriteAllBytes(FullPath(SkyFile), data);
        AssetDatabase.ImportAsset(SkyFile);
        Setup();
    }

    static void Setup()
    {
        StringBuilder sb = new StringBuilder("CLOUDY SKY\n");

        // Import settings for a 360-degree sky picture. Mipmaps off avoids a thin seam line in the sky.
        // Readable for a moment so the horizon color can be measured for the fog.
        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(SkyFile);
        importer.mipmapEnabled = false;
        importer.wrapModeU = TextureWrapMode.Repeat;
        importer.wrapModeV = TextureWrapMode.Clamp;
        importer.maxTextureSize = 2048;
        TextureImporterCompression compression = importer.textureCompression;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.isReadable = true;
        importer.SaveAndReimport();
        Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(SkyFile);

        // The sky material.
        Material sky = AssetDatabase.LoadAssetAtPath<Material>(SkyMaterial);
        if (sky == null)
        {
            sky = new Material(Shader.Find("Skybox/Panoramic"));
            AssetDatabase.CreateAsset(sky, SkyMaterial);
        }
        sky.SetTexture("_MainTex", tex);
        sky.SetFloat("_Mapping", 1f);
        sky.EnableKeyword("_MAPPING_LATITUDE_LONGITUDE_LAYOUT");
        sky.DisableKeyword("_MAPPING_6_FRAMES_LAYOUT");
        sky.SetFloat("_ImageType", 0f);
        float exposure = 0.6f;
        Color tint = new Color(0.44f, 0.46f, 0.5f);
        sky.SetFloat("_Exposure", exposure);
        sky.SetColor("_Tint", tint);
        EditorUtility.SetDirty(sky);
        RenderSettings.skybox = sky;
        sb.Append("sky material " + SkyMaterial + " exposure " + exposure + "\n");

        // Fog the same color as the sky just above the horizon, so the land fades into the sky.
        Color horizon = new Color(0.8f, 0.82f, 0.85f);
        try
        {
            Color sum = Color.black;
            int samples = 0;
            int row = Mathf.RoundToInt(tex.height * 0.52f);
            for (int x = 0; x < tex.width; x += 8)
            {
                sum += tex.GetPixel(x, row);
                samples++;
            }
            horizon = sum / samples;
        }
        catch (System.Exception e)
        {
            sb.Append("couldn't measure the horizon (" + e.Message + "), using a light gray\n");
        }
        Color fog = new Color(horizon.r * exposure * tint.r * 2f, horizon.g * exposure * tint.g * 2f, horizon.b * exposure * tint.b * 2f).gamma;
        fog.a = 1f;
        RenderSettings.fog = true;
        RenderSettings.fogColor = fog;
        RenderSettings.fogDensity = 0.006f;
        sb.Append("horizon " + horizon + " -> fog color " + fog + " density " + RenderSettings.fogDensity + "\n");

        importer.isReadable = false;
        importer.textureCompression = compression;
        importer.SaveAndReimport();
        sky.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(SkyFile));

        DynamicGI.UpdateEnvironment();
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        SceneView.RepaintAll();
        Debug.Log(sb.ToString());
        File.WriteAllText(FullPath("FinalBuilds/sky.txt"), sb.ToString());
    }

    // Points the Scene view from the player's spot, tilted up, to check the sky.
    [MenuItem("Tools/Lights/Look At Sky")]
    static void LookAtSky()
    {
        SceneView view = SceneView.lastActiveSceneView;
        GameObject player = GameObject.FindWithTag("Player");
        if (view == null || player == null) { return; }
        view.LookAt(player.transform.position + Vector3.up * 1.7f, Quaternion.Euler(-25f, player.transform.eulerAngles.y, 0f), 1f, false, true);
        view.Repaint();
    }

    static string Md5(byte[] data)
    {
        using (MD5 md5 = MD5.Create())
        {
            StringBuilder sb = new StringBuilder();
            foreach (byte b in md5.ComputeHash(data)) { sb.Append(b.ToString("x2")); }
            return sb.ToString();
        }
    }

    // Turns a project path like Assets/... into a full path on disk.
    static string FullPath(string projectPath)
    {
        return Path.GetFullPath(Path.Combine(Application.dataPath, "..", projectPath));
    }
}

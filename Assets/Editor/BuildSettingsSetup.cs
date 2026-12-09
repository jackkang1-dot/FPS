using UnityEngine;
using UnityEditor;
using UnityEditor.Build;
using System.IO;

// Editor-only helper. It never goes into the built game.
// Fills in the Player Settings from the Week 17 handout: company, product name, version, icon, and splash screen.
public static class BuildSettingsSetup
{
    const string IconPath = "Assets/Original Art/Icon/SurvivalIcon.png";
    const string LogoPath = "Assets/Original Art/Menu Art/SurvivalTitle.png";

    [MenuItem("Tools/Build/Set Up Player Settings")]
    static void Setup()
    {
        string report = "PLAYER SETTINGS\n";

        // The icon image: full quality, no shrinking or blurring.
        TextureImporter ti = AssetImporter.GetAtPath(IconPath) as TextureImporter;
        if (ti != null)
        {
            ti.textureType = TextureImporterType.Default;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.maxTextureSize = 1024;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.SaveAndReimport();
        }
        Texture2D icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
        Sprite logo = AssetDatabase.LoadAssetAtPath<Sprite>(LogoPath);

        PlayerSettings.companyName = "Moorpark College";
        PlayerSettings.productName = "SURVIVAL";
        PlayerSettings.bundleVersion = "1.0.0";

        // Default Icon: Unity makes all the smaller sizes from this one.
        if (icon != null)
        {
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new Texture2D[] { icon }, IconKind.Any);
        }

        // Splash screen settings from the handout.
        PlayerSettings.SplashScreen.show = true;
        PlayerSettings.SplashScreen.unityLogoStyle = PlayerSettings.SplashScreen.UnityLogoStyle.DarkOnLight;
        PlayerSettings.SplashScreen.animationMode = PlayerSettings.SplashScreen.AnimationMode.Static;
        PlayerSettings.SplashScreen.drawMode = PlayerSettings.SplashScreen.DrawMode.AllSequential;
        PlayerSettings.SplashScreen.backgroundColor = Color.white;
        if (logo != null)
        {
            PlayerSettings.SplashScreen.logos = new PlayerSettings.SplashScreenLogo[] { PlayerSettings.SplashScreenLogo.Create(2f, logo) };
        }

        // Publishing Settings > Compression Format: Disabled.
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;

        AssetDatabase.SaveAssets();

        Texture2D[] icons = PlayerSettings.GetIcons(NamedBuildTarget.Unknown, IconKind.Any);
        report += "company: " + PlayerSettings.companyName + "\n";
        report += "product: " + PlayerSettings.productName + "\n";
        report += "version: " + PlayerSettings.bundleVersion + "\n";
        report += "default icon: " + (icons.Length > 0 && icons[0] != null ? icons[0].name + " " + icons[0].width + "x" + icons[0].height : "NONE") + "\n";
        report += "splash: show " + PlayerSettings.SplashScreen.show + ", style " + PlayerSettings.SplashScreen.unityLogoStyle + ", animation " + PlayerSettings.SplashScreen.animationMode + ", draw " + PlayerSettings.SplashScreen.drawMode + ", background " + PlayerSettings.SplashScreen.backgroundColor + "\n";
        report += "splash logos: " + PlayerSettings.SplashScreen.logos.Length + (logo != null ? " (" + logo.name + ")" : " (logo MISSING)") + "\n";
        report += "unity logo shown: " + PlayerSettings.SplashScreen.showUnityLogo + "\n";
        report += "webgl compression: " + PlayerSettings.WebGL.compressionFormat + "\n";
        Debug.Log(report);
        File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "../FinalBuilds/player_settings.txt")), report);
    }

    // Takes SampleScene out of the Build Profile's Scene List, leaving MainMenu (0) and the level (1).
    [MenuItem("Tools/Build/Remove SampleScene From Scene List")]
    static void RemoveSampleScene()
    {
        System.Collections.Generic.List<EditorBuildSettingsScene> kept = new System.Collections.Generic.List<EditorBuildSettingsScene>();
        string report = "SCENE LIST\n";
        foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
        {
            if (s.path.EndsWith("SampleScene.unity")) { report += "removed " + s.path + "\n"; continue; }
            kept.Add(s);
        }
        EditorBuildSettings.scenes = kept.ToArray();
        AssetDatabase.SaveAssets();
        int i = 0;
        foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes) { if (s.enabled) { report += "  " + (i++) + ": " + s.path + "\n"; } else { report += "  (unchecked) " + s.path + "\n"; } }
        Debug.Log(report);
        File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "../FinalBuilds/scene_list.txt")), report);
    }
}

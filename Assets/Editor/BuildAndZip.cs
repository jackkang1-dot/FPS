using UnityEngine;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using System.IO;
using System.IO.Compression;
using System.Text;

// Editor-only helper. It never goes into the built game.
// Saves the open scenes, deletes the old build (and the old zip inside it), builds a fresh Windows version
// into FinalBuilds/SURVIVAL-WIN, then zips it as FinalBuilds/SURVIVAL-WIN.zip without the
// "DoNotShip" debug folder. Progress goes to FinalBuilds/build.txt.
public static class BuildAndZip
{
    [MenuItem("Tools/Build/Build And Zip Windows Version")]
    static void Run()
    {
        string root = Path.GetFullPath(Path.Combine(Application.dataPath, "../FinalBuilds"));
        string buildDir = Path.Combine(root, "SURVIVAL-WIN");
        string zipPath = Path.Combine(root, "SURVIVAL-WIN.zip");
        string log = Path.Combine(root, "build.txt");
        StringBuilder sb = new StringBuilder("BUILD\n");
        File.WriteAllText(log, sb.ToString() + "building...\n");

        // Builds use the scene files on disk, so save first.
        EditorSceneManager.SaveOpenScenes();
        sb.Append("scenes saved\n");

        // Start clean so nothing old (like the previous zip) ends up in the new one.
        if (Directory.Exists(buildDir)) { Directory.Delete(buildDir, true); sb.Append("deleted old build folder\n"); }
        if (File.Exists(zipPath)) { File.Delete(zipPath); sb.Append("deleted old zip\n"); }

        System.Collections.Generic.List<string> scenes = new System.Collections.Generic.List<string>();
        foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes) { if (s.enabled) { scenes.Add(s.path); } }
        sb.Append("scenes in build: " + string.Join(", ", scenes) + "\n");

        BuildPlayerOptions options = new BuildPlayerOptions();
        options.scenes = scenes.ToArray();
        options.locationPathName = Path.Combine(buildDir, "SURVIVAL.exe");
        options.target = BuildTarget.StandaloneWindows64;
        options.options = BuildOptions.None;
        BuildReport report = BuildPipeline.BuildPlayer(options);
        sb.Append("build result: " + report.summary.result + ", errors " + report.summary.totalErrors + ", warnings " + report.summary.totalWarnings + ", time " + report.summary.totalTime + "\n");
        if (report.summary.result != BuildResult.Succeeded)
        {
            foreach (BuildStep step in report.steps) { foreach (BuildStepMessage m in step.messages) { if (m.type == LogType.Error || m.type == LogType.Exception) { sb.Append("ERROR: " + m.content + "\n"); } } }
            File.WriteAllText(log, sb.ToString());
            return;
        }
        File.WriteAllText(log, sb.ToString() + "zipping...\n");

        // Zip everything in the build folder except the DoNotShip debug folder.
        int files = 0;
        using (FileStream fs = new FileStream(zipPath, FileMode.Create))
        using (ZipArchive zip = new ZipArchive(fs, ZipArchiveMode.Create))
        {
            foreach (string file in Directory.GetFiles(buildDir, "*", SearchOption.AllDirectories))
            {
                string rel = file.Substring(buildDir.Length + 1).Replace('\\', '/');
                if (rel.Contains("_DoNotShip")) { continue; }
                ZipArchiveEntry entry = zip.CreateEntry(rel, System.IO.Compression.CompressionLevel.Optimal);
                using (Stream src = File.OpenRead(file))
                using (Stream dst = entry.Open()) { src.CopyTo(dst); }
                files++;
            }
        }
        sb.Append("zip: " + zipPath + " (" + (new FileInfo(zipPath).Length / 1048576f).ToString("0") + " MB, " + files + " files)\n");
        sb.Append("DONE\n");
        File.WriteAllText(log, sb.ToString());
        Debug.Log(sb.ToString());
    }
}

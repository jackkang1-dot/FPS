using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;

// Editor-only helper. It never goes into the built game.
// The black Panels on the Pause, Game Over, and Level Complete screens use Unity's rounded "Background" sprite,
// so the level peeks through at the edges and corners. This removes the sprite so each Panel is a solid rectangle.
public static class MenuPanelFix
{
    [MenuItem("Tools/UI/Make Menu Panels Solid")]
    static void Fix()
    {
        string report = "MENU PANELS\n";
        string[] canvasNames = { "PauseCanvas", "GameOverCanvas", "LevelCompleteCanvas" };
        foreach (Canvas canvas in Resources.FindObjectsOfTypeAll<Canvas>())
        {
            if (EditorUtility.IsPersistent(canvas) || !canvas.gameObject.scene.IsValid()) { continue; }
            if (System.Array.IndexOf(canvasNames, canvas.name) < 0) { continue; }
            foreach (Image image in canvas.GetComponentsInChildren<Image>(true))
            {
                RectTransform rt = image.rectTransform;
                bool fullScreen = rt.anchorMin == Vector2.zero && rt.anchorMax == Vector2.one;
                if (!fullScreen || image.GetComponent<Button>() != null) { continue; }
                string before = image.sprite == null ? "none" : image.sprite.name;
                Undo.RecordObject(image, "Make Menu Panel Solid");
                image.sprite = null;
                image.type = Image.Type.Simple;
                Color c = image.color;
                c.a = 1f;
                image.color = c;
                EditorUtility.SetDirty(image);
                report += canvas.name + "/" + image.name + ": sprite " + before + " -> none, color " + image.color + "\n";
            }
        }
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        report += "scene saved: " + EditorSceneManager.GetActiveScene().path + "\n";
        Debug.Log(report);
        File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "../FinalBuilds/panels.txt")), report);
    }

    // Play mode only: shows the Game Over screen right away, to check that dying freezes the game.
    [MenuItem("Tools/UI/Test Death Screen (Play mode)")]
    static void TestDeath()
    {
        if (!Application.isPlaying) { Debug.Log("Press Play first."); return; }
        DeathHandler death = Object.FindFirstObjectByType<DeathHandler>();
        if (death != null) { death.HandleDeath(); }
        string report = "DEATH TEST\ntimeScale " + Time.timeScale + "\naudio paused " + AudioListener.pause + "\n";
        StarterAssets.FirstPersonController fpc = death.GetComponent<StarterAssets.FirstPersonController>();
        report += "controller enabled " + (fpc != null && fpc.enabled) + "\ncursor " + Cursor.lockState + " visible " + Cursor.visible + "\n";
        File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "../FinalBuilds/death_test.txt")), report);
        Debug.Log(report);
    }
}

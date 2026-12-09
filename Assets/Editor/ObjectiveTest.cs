using UnityEngine;
using UnityEditor;

// Editor-only helper. It never goes into the built game.
// In Play mode, acts as if the player just found the controls without power, to check the thought and the list.
public static class ObjectiveTest
{
    [MenuItem("Tools/UI/Test Power-Out Thought (Play mode)")]
    static void Test()
    {
        if (!Application.isPlaying) { Debug.Log("Press Play first."); return; }
        ObjectiveTracker tracker = Object.FindAnyObjectByType<ObjectiveTracker>();
        if (tracker != null) { tracker.RevealList(); }
    }
}

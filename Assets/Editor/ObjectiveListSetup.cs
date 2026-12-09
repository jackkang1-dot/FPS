using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// Editor-only helper. It never goes into the built game.
// Builds the on-screen objective list (a dark panel in the top-left with a text inside it) and the Objectives object.
public static class ObjectiveListSetup
{
    [MenuItem("Tools/Objectives/Create Objective List")]
    static void Create()
    {
        if (Object.FindAnyObjectByType<ObjectiveTracker>() != null) { Debug.LogWarning("There's already an ObjectiveTracker in the scene."); return; }

        GameObject canvasObject = GameObject.Find("ReticleCanvas");
        Canvas canvas = canvasObject != null ? canvasObject.GetComponent<Canvas>() : Object.FindAnyObjectByType<Canvas>();
        if (canvas == null) { Debug.LogWarning("No canvas found."); return; }

        int group = Undo.GetCurrentGroup();

        // Dark see-through panel, pinned to the top-left corner. It grows to fit the text.
        GameObject panel = new GameObject("ObjectivePanel", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        Undo.RegisterCreatedObjectUndo(panel, "Create Objective List");
        panel.transform.SetParent(canvas.transform, false);
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0f, 1f);
        panelRect.anchorMax = new Vector2(0f, 1f);
        panelRect.pivot = new Vector2(0f, 1f);
        panelRect.anchoredPosition = new Vector2(24f, -24f);
        panelRect.sizeDelta = new Vector2(620f, 100f);
        Image image = panel.GetComponent<Image>();
        image.color = new Color(0f, 0f, 0f, 0.55f);
        image.raycastTarget = false;
        VerticalLayoutGroup layout = panel.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(18, 18, 14, 14);
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        ContentSizeFitter fitter = panel.GetComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // The text the list is written into.
        GameObject textObject = new GameObject("ObjectiveText", typeof(RectTransform), typeof(TextMeshProUGUI));
        Undo.RegisterCreatedObjectUndo(textObject, "Create Objective List");
        textObject.transform.SetParent(panel.transform, false);
        TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
        text.fontSize = 26f;
        text.color = Color.white;
        text.alignment = TextAlignmentOptions.TopLeft;
        text.raycastTarget = false;
        text.text = "Objectives";

        // The Objectives object that holds the tracker, with the five objectives filled in.
        GameObject trackerObject = new GameObject("Objectives");
        Undo.RegisterCreatedObjectUndo(trackerObject, "Create Objective List");
        ObjectiveTracker tracker = trackerObject.AddComponent<ObjectiveTracker>();
        SerializedObject so = new SerializedObject(tracker);
        so.FindProperty("objectiveText").objectReferenceValue = text;
        so.FindProperty("heading").stringValue = "Need to get the main gate open to link up with the rest of the team.";
        string[] names = { "Find the missing fuse", "Install the fuse in the fuse box", "Find the head custodian's key", "Restart the generator", "Use the gate controls in the control tower" };
        bool[] hidden = { false, false, true, false, false };
        SerializedProperty list = so.FindProperty("objectives");
        list.arraySize = names.Length;
        for (int i = 0; i < names.Length; i++)
        {
            SerializedProperty slot = list.GetArrayElementAtIndex(i);
            slot.FindPropertyRelative("description").stringValue = names[i];
            slot.FindPropertyRelative("startsHidden").boolValue = hidden[i];
        }
        so.ApplyModifiedProperties();

        Undo.CollapseUndoOperations(group);
        Selection.activeGameObject = trackerObject;
        Debug.Log("OBJECTIVE LIST created under " + canvas.name + ".");
    }

    // Test helpers: use these while the game is playing to see how the list changes.
    [MenuItem("Tools/Objectives/Test - Complete Objective 0 (fuse)")]
    static void TestComplete() { ObjectiveTracker t = Object.FindAnyObjectByType<ObjectiveTracker>(); if (t != null) t.CompleteObjective(0); }

    [MenuItem("Tools/Objectives/Test - Reveal Objective 2 (key)")]
    static void TestReveal() { ObjectiveTracker t = Object.FindAnyObjectByType<ObjectiveTracker>(); if (t != null) t.RevealObjective(2); }
}

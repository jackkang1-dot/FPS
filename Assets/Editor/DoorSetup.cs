using UnityEngine;
using UnityEditor;

// Editor-only helper. It never goes into the built game.
// Select the moving part of one or more doors, then use Tools > Doors > Make Selected Doors Open.
// It adds the Door script, a solid Box Collider the size of the door, and a bigger trigger Box Collider
// that reaches about 1.5 meters out on each side, so the door opens as the player walks up.
public static class DoorSetup
{
    [MenuItem("Tools/Doors/Make Selected Doors Open")]
    static void MakeOpen()
    {
        int group = Undo.GetCurrentGroup();
        int done = 0;

        foreach (GameObject door in Selection.gameObjects)
        {
            MeshFilter filter = door.GetComponent<MeshFilter>();
            if (filter == null || filter.sharedMesh == null) { Debug.LogWarning(door.name + " has no mesh, skipped."); continue; }
            if (door.GetComponent<Door>() != null) { Debug.LogWarning(door.name + " already has a Door script, skipped."); continue; }

            // A Static door can't move in the built game, so make it non-static.
            Undo.RecordObject(door, "Make Door Open");
            GameObjectUtility.SetStaticEditorFlags(door, 0);

            Bounds b = filter.sharedMesh.bounds;
            bool widthAlongX = b.size.x >= b.size.z;
            Vector3 scale = door.transform.lossyScale;

            // Solid collider so the closed door blocks the player.
            BoxCollider solid = Undo.AddComponent<BoxCollider>(door);
            solid.center = b.center;
            solid.size = b.size;

            // Trigger that sticks out about 1.5 m on each side of the door.
            BoxCollider trigger = Undo.AddComponent<BoxCollider>(door);
            trigger.isTrigger = true;
            trigger.center = b.center;
            Vector3 size = b.size;
            if (widthAlongX) { size.z = 3f / Mathf.Abs(scale.z); }
            else { size.x = 3f / Mathf.Abs(scale.x); }
            trigger.size = size;

            Undo.AddComponent<Door>(door);
            done++;
        }

        Undo.CollapseUndoOperations(group);
        Debug.Log("DOOR SETUP done on " + done + " door(s).");
    }
}

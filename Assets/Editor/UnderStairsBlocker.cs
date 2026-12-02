using UnityEngine;
using UnityEditor;

// Editor-only helper. It never goes into the built game.
// Select one or more ProBuilder stair flights, then use Tools > Stairs > Block Under Selected Stairs.
// It adds a child called UnderStairsBlocker with invisible stepped Box Colliders that fill the space
// under the steps, so the player can't walk under the stairs and get stuck. The steps themselves are untouched.
public static class UnderStairsBlocker
{
    const int Pieces = 5;          // more pieces = a closer fit under the steps
    const float Margin = 0.05f;    // keeps every box just below the steps

    [MenuItem("Tools/Stairs/Block Under Selected Stairs")]
    static void BlockUnderSelected()
    {
        int group = Undo.GetCurrentGroup();
        int done = 0;

        foreach (GameObject stairs in Selection.gameObjects)
        {
            MeshFilter filter = stairs.GetComponent<MeshFilter>();
            if (filter == null || filter.sharedMesh == null) { continue; }

            // Remove an older blocker so running this twice doesn't stack them.
            Transform old = stairs.transform.Find("UnderStairsBlocker");
            if (old != null) { Undo.DestroyObjectImmediate(old.gameObject); }

            Mesh mesh = filter.sharedMesh;
            Bounds b = mesh.bounds;   // in the stairs' own (local) space

            // The stairs run along whichever flat axis is longer.
            bool runsAlongZ = b.size.z >= b.size.x;
            float runMin = runsAlongZ ? b.min.z : b.min.x;
            float runMax = runsAlongZ ? b.max.z : b.max.x;

            // Find which end is the top by averaging where the highest points are.
            float sum = 0f; int count = 0;
            foreach (Vector3 v in mesh.vertices)
            {
                if (v.y >= b.max.y - 0.01f) { sum += runsAlongZ ? v.z : v.x; count++; }
            }
            float topRun = count > 0 ? sum / count : runMax;
            bool topAtMax = topRun > (runMin + runMax) * 0.5f;
            float lowEnd = topAtMax ? runMin : runMax;
            float highEnd = topAtMax ? runMax : runMin;
            float length = runMax - runMin;
            float height = b.size.y;

            GameObject blocker = new GameObject("UnderStairsBlocker");
            Undo.RegisterCreatedObjectUndo(blocker, "Block Under Stairs");
            blocker.transform.SetParent(stairs.transform, false);

            // Each box starts part-way up the flight and runs to the top end.
            // Its height matches the slope at its start, so it always stays under the steps.
            for (int k = 1; k < Pieces; k++)
            {
                float t = (float)k / Pieces;
                float start = Mathf.Lerp(lowEnd, highEnd, t);
                float boxHeight = height * t - Margin;
                float boxLength = Mathf.Abs(highEnd - start);
                float runCenter = (start + highEnd) * 0.5f;

                BoxCollider box = Undo.AddComponent<BoxCollider>(blocker);
                float y = b.min.y + boxHeight * 0.5f;
                if (runsAlongZ)
                {
                    box.center = new Vector3(b.center.x, y, runCenter);
                    box.size = new Vector3(b.size.x, boxHeight, boxLength);
                }
                else
                {
                    box.center = new Vector3(runCenter, y, b.center.z);
                    box.size = new Vector3(boxLength, boxHeight, b.size.z);
                }
            }
            done++;
        }

        Undo.CollapseUndoOperations(group);
        Debug.Log("UNDER STAIRS BLOCKER added to " + done + " stair flight(s).");
    }
}

using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

// Editor-only helper. It never goes into the built game.
// Select a bunch of props floating above the floor, tables, shelves, etc., then use Tools > Props.
// Unity runs the physics right in the editor, the props fall and settle, and they stay where they landed.
// Nothing extra is left on them afterward, so they cost nothing while the game runs. Ctrl+Z puts them back.
public static class DropWithPhysics
{
    [MenuItem("Tools/Props/Drop Selected")]
    static void DropSelected()
    {
        Drop(false);
    }

    // Same thing, but gives each prop a random tilt first so they land in messier, more natural poses.
    [MenuItem("Tools/Props/Spin And Drop Selected")]
    static void SpinAndDropSelected()
    {
        Drop(true);
    }

    static void Drop(bool spin)
    {
        GameObject[] selected = Selection.gameObjects;
        if (selected.Length == 0) { Debug.LogWarning("Select the props you want to drop first."); return; }
        if (EditorApplication.isPlaying) { Debug.LogWarning("Stop the game first. This works in the editor."); return; }

        // Remember where everything starts so Ctrl+Z can put it back.
        List<Transform> moved = new List<Transform>();
        foreach (GameObject go in selected) { moved.Add(go.transform); }
        Undo.RecordObjects(moved.ToArray(), "Drop Props");

        List<Rigidbody> addedBodies = new List<Rigidbody>();
        List<Collider> addedColliders = new List<Collider>();
        List<MeshCollider> madeConvex = new List<MeshCollider>();
        List<Rigidbody> madeMoving = new List<Rigidbody>();
        List<Rigidbody> frozen = new List<Rigidbody>();
        HashSet<Rigidbody> ours = new HashSet<Rigidbody>();

        foreach (GameObject go in selected)
        {
            // Physics needs something solid to collide with. If the prop has no collider, give it a box for now.
            if (go.GetComponentInChildren<Collider>() == null)
            {
                BoxCollider box = go.AddComponent<BoxCollider>();
                FitBox(box);
                addedColliders.Add(box);
            }

            // Moving physics objects can't use a regular mesh collider, so switch those to convex for now.
            foreach (MeshCollider mc in go.GetComponentsInChildren<MeshCollider>())
            {
                if (!mc.convex) { mc.convex = true; madeConvex.Add(mc); }
            }

            // The Rigidbody is what makes it fall.
            Rigidbody body = go.GetComponent<Rigidbody>();
            if (body == null)
            {
                body = go.AddComponent<Rigidbody>();
                addedBodies.Add(body);
            }
            else if (body.isKinematic)
            {
                body.isKinematic = false;
                madeMoving.Add(body);
            }
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            ours.Add(body);

            if (spin)
            {
                go.transform.rotation = Random.rotation;
            }
        }

        // Hold everything else in the scene still, so only the selected props move.
        foreach (Rigidbody other in Object.FindObjectsByType<Rigidbody>())
        {
            if (ours.Contains(other) || other.isKinematic) { continue; }
            other.isKinematic = true;
            frozen.Add(other);
        }

        // Run up to 10 seconds of physics, stopping early once everything has settled.
        SimulationMode oldMode = Physics.simulationMode;
        Physics.simulationMode = SimulationMode.Script;
        Physics.SyncTransforms();
        int steps = 0;
        for (; steps < 500; steps++)
        {
            Physics.Simulate(0.02f);
            if (steps > 25 && AllAsleep(ours)) { break; }
        }
        Physics.simulationMode = oldMode;

        // Put everything back the way it was, except where the props ended up.
        foreach (Rigidbody body in addedBodies) { Object.DestroyImmediate(body); }
        foreach (Collider c in addedColliders) { Object.DestroyImmediate(c); }
        foreach (MeshCollider mc in madeConvex) { mc.convex = false; }
        foreach (Rigidbody body in madeMoving) { body.isKinematic = true; }
        foreach (Rigidbody body in frozen) { body.isKinematic = false; }

        Debug.Log("DROP PROPS settled " + selected.Length + " props in " + (steps * 0.02f).ToString("F1") + " seconds of physics.");
    }

    static bool AllAsleep(HashSet<Rigidbody> bodies)
    {
        foreach (Rigidbody body in bodies)
        {
            if (!body.IsSleeping()) { return false; }
        }
        return true;
    }

    // Sizes a box collider to fit around all of the prop's visible parts.
    static void FitBox(BoxCollider box)
    {
        Renderer[] renderers = box.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) { return; }
        Transform t = box.transform;
        Bounds local = new Bounds(t.InverseTransformPoint(renderers[0].bounds.center), Vector3.zero);
        foreach (Renderer r in renderers)
        {
            Bounds b = r.bounds;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                local.Encapsulate(t.InverseTransformPoint(corner));
            }
        }
        box.center = local.center;
        box.size = local.size;
    }
}

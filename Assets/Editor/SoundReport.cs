using UnityEngine;
using UnityEditor;
using System.IO;
using System.Text;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

// Editor-only helper. It never goes into the built game.
// Lists every sound clip in the project and where the raptor model comes from, and saves it to FinalBuilds/audio_clips.txt.
public static class SoundReport
{
    [MenuItem("Tools/Audio/Report Sounds")]
    static void Report()
    {
        StringBuilder sb = new StringBuilder("SOUND REPORT\n");
        GameObject enemy = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemy.prefab");
        if (enemy != null)
        {
            foreach (Transform t in enemy.GetComponentsInChildren<Transform>(true))
            {
                GameObject source = PrefabUtility.GetCorrespondingObjectFromOriginalSource(t.gameObject);
                if (source != null && source != t.gameObject)
                {
                    sb.Append("raptor model part " + t.name + " comes from " + AssetDatabase.GetAssetPath(source) + "\n");
                    break;
                }
            }
            foreach (Renderer r in enemy.GetComponentsInChildren<Renderer>(true))
            {
                if (r is SkinnedMeshRenderer s && s.sharedMesh != null) { sb.Append("raptor mesh " + AssetDatabase.GetAssetPath(s.sharedMesh) + "\n"); break; }
            }
        }
        foreach (string guid in AssetDatabase.FindAssets("t:AudioClip"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            sb.Append(path + (clip != null ? " | " + clip.length.ToString("F1") + "s" : "") + "\n");
        }
        Debug.Log(sb.ToString());
        File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "../FinalBuilds/audio_clips.txt")), sb.ToString());
    }

    // Fills in the new sound slots: gunshots on both guns in the level, and roars, bite screeches,
    // and death cries on the raptor prefab (so every raptor gets them). Saves the scene and the prefab.
    [MenuItem("Tools/Audio/Hook Up Gun And Raptor Sounds")]
    static void HookUp()
    {
        StringBuilder sb = new StringBuilder("HOOK UP SOUNDS\n");
        string gun = "Assets/FreeWeaponSFX_v1.1/";
        string raptor = "Assets/FerociousIndustries/PBRDinosaurs/PBRVelociraptor/Audio Clips/";
        AudioClip[] handgun = Load(sb, gun + "Handgun/Gunshots/sfx_wpn_hgn_gunshot_01.wav", gun + "Handgun/Gunshots/sfx_wpn_hgn_gunshot_02.wav", gun + "Handgun/Gunshots/sfx_wpn_hgn_gunshot_03.wav");
        AudioClip[] shotgun = Load(sb, gun + "Shotgun/Gunshots/sfx_wpn_sgn_gunshot_01.wav", gun + "Shotgun/Gunshots/sfx_wpn_sgn_gunshot_02.wav", gun + "Shotgun/Gunshots/sfx_wpn_sgn_gunshot_03.wav");
        AudioClip[] roars = Load(sb, raptor + "RaptorRoar1.wav", raptor + "RaptorRoar2.wav", raptor + "RaptorRoar3.wav", raptor + "RaptorRoar4.wav");
        AudioClip[] screeches = Load(sb, raptor + "RaptorScreech1.wav", raptor + "RaptorScreech2.wav");
        AudioClip[] deaths = Load(sb, raptor + "RaptorDeath1.wav", raptor + "RaptorDeath2.wav");

        // The guns live on the Player in the level, so make sure the level is open.
        Scene level = SceneManager.GetActiveScene();
        if (level.path != "Assets/Scenes/Terrain.unity")
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) { return; }
            level = EditorSceneManager.OpenScene("Assets/Scenes/Terrain.unity", OpenSceneMode.Single);
        }

        foreach (Weapon w in Resources.FindObjectsOfTypeAll<Weapon>())
        {
            if (EditorUtility.IsPersistent(w) || !w.gameObject.scene.IsValid()) { continue; }
            SerializedObject so = new SerializedObject(w);
            SerializedProperty type = so.FindProperty("ammoType");
            string typeName = type.enumNames[type.enumValueIndex];
            AudioClip[] set = typeName == "Rifle4570" ? shotgun : handgun;
            SetClips(so.FindProperty("shootSounds"), set);
            so.ApplyModifiedProperties();
            sb.Append("gun " + w.name + " (" + typeName + "): " + set.Length + " gunshots\n");
        }

        // The raptor prefab, so all seven raptors (and any new ones) get the sounds.
        string enemyPath = "Assets/Prefabs/Enemy.prefab";
        GameObject root = PrefabUtility.LoadPrefabContents(enemyPath);
        try
        {
            EnemyScript script = root.GetComponentInChildren<EnemyScript>(true);
            EnemyAttack attack = root.GetComponentInChildren<EnemyAttack>(true);
            EnemyHealth health = root.GetComponentInChildren<EnemyHealth>(true);
            sb.Append(Fill(script, "roarSounds", roars)).Append(Fill(attack, "attackSounds", screeches)).Append(Fill(health, "deathSounds", deaths));
            PrefabUtility.SaveAsPrefabAsset(root, enemyPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        // Any raptor in the level that isn't a copy of the prefab gets them directly.
        int extra = 0;
        foreach (EnemyScript e in Resources.FindObjectsOfTypeAll<EnemyScript>())
        {
            if (EditorUtility.IsPersistent(e) || !e.gameObject.scene.IsValid()) { continue; }
            if (PrefabUtility.GetPrefabInstanceHandle(e.gameObject) != null) { continue; }
            Fill(e, "roarSounds", roars);
            Fill(e.GetComponentInChildren<EnemyAttack>(true), "attackSounds", screeches);
            Fill(e.GetComponentInChildren<EnemyHealth>(true), "deathSounds", deaths);
            extra++;
        }
        sb.Append("raptors in the level that aren't prefab copies, filled directly: " + extra + "\n");

        // Count what every raptor in the level ends up with.
        foreach (EnemyScript e in Resources.FindObjectsOfTypeAll<EnemyScript>())
        {
            if (EditorUtility.IsPersistent(e) || !e.gameObject.scene.IsValid()) { continue; }
            EnemyAttack a = e.GetComponentInChildren<EnemyAttack>(true);
            EnemyHealth h = e.GetComponentInChildren<EnemyHealth>(true);
            sb.Append("  " + e.name + ": roars " + Count(e, "roarSounds") + ", bite " + Count(a, "attackSounds") + ", death " + Count(h, "deathSounds") + "\n");
        }

        EditorSceneManager.MarkSceneDirty(level);
        EditorSceneManager.SaveScene(level);
        AssetDatabase.SaveAssets();
        sb.Append("scene saved\n");
        Debug.Log(sb.ToString());
        File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "../FinalBuilds/sfx.txt")), sb.ToString());
    }

    static AudioClip[] Load(StringBuilder sb, params string[] paths)
    {
        System.Collections.Generic.List<AudioClip> list = new System.Collections.Generic.List<AudioClip>();
        foreach (string p in paths)
        {
            AudioClip c = AssetDatabase.LoadAssetAtPath<AudioClip>(p);
            if (c != null) { list.Add(c); } else { sb.Append("MISSING " + p + "\n"); }
        }
        return list.ToArray();
    }

    static void SetClips(SerializedProperty prop, AudioClip[] clips)
    {
        prop.arraySize = clips.Length;
        for (int i = 0; i < clips.Length; i++) { prop.GetArrayElementAtIndex(i).objectReferenceValue = clips[i]; }
    }

    static string Fill(Component c, string field, AudioClip[] clips)
    {
        if (c == null) { return "no component for " + field + "\n"; }
        SerializedObject so = new SerializedObject(c);
        SetClips(so.FindProperty(field), clips);
        so.ApplyModifiedProperties();
        return c.GetType().Name + " on " + c.name + ": " + clips.Length + " " + field + "\n";
    }

    static int Count(Component c, string field)
    {
        if (c == null) { return -1; }
        SerializedProperty p = new SerializedObject(c).FindProperty(field);
        return p == null ? -1 : p.arraySize;
    }
}

using UnityEngine;
using UnityEditor;
using System.IO;
using System.Text;

// Editor-only helper. It never goes into the built game.
// Finds materials that ended up on URP's 2D shaders (from running the "Built-in to 2D" converter by mistake)
// and moves them to the normal 3D shader, URP Lit, keeping their textures and colors.
public static class Fix2DMaterials
{
    [MenuItem("Tools/Materials/Report Materials On 2D Shaders")]
    static void Report()
    {
        StringBuilder sb = new StringBuilder("MATERIALS ON 2D SHADERS\n");
        foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null && m.shader != null && m.shader.name.Contains("/2D/")) { sb.Append(path + " | " + m.shader.name + "\n"); }
        }
        File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "../FinalBuilds/materials_2d.txt")), sb.ToString());
        Debug.Log(sb.ToString());
    }

    [MenuItem("Tools/Materials/Fix Materials On 2D Shaders")]
    static void Fix()
    {
        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        if (lit == null) { Debug.LogWarning("URP Lit shader not found."); return; }

        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        System.Collections.Generic.List<Material> parents = new System.Collections.Generic.List<Material>();
        System.Collections.Generic.List<Material> variants = new System.Collections.Generic.List<Material>();
        foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets" }))
        {
            Material m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
            if (m == null || m.shader == null || !m.shader.name.Contains("/2D/")) { continue; }
            if (m.isVariant) { variants.Add(m); } else { parents.Add(m); }
        }

        StringBuilder sb = new StringBuilder("FIXED MATERIALS\n");
        int count = 0;
        // Regular materials first, then variants (a variant takes its shader from its parent).
        foreach (System.Collections.Generic.List<Material> batch in new[] { parents, variants })
        {
            foreach (Material m in batch)
            {
                // Read every saved texture, color and number BEFORE the shader changes, because changing it wipes the old slots.
                System.Collections.Generic.Dictionary<string, Texture> tex = new System.Collections.Generic.Dictionary<string, Texture>();
                System.Collections.Generic.Dictionary<string, Color> col = new System.Collections.Generic.Dictionary<string, Color>();
                System.Collections.Generic.Dictionary<string, float> num = new System.Collections.Generic.Dictionary<string, float>();
                SerializedObject so = new SerializedObject(m);
                SerializedProperty texEnvs = so.FindProperty("m_SavedProperties.m_TexEnvs");
                for (int i = 0; i < texEnvs.arraySize; i++)
                {
                    SerializedProperty e = texEnvs.GetArrayElementAtIndex(i);
                    tex[e.FindPropertyRelative("first").stringValue] = e.FindPropertyRelative("second.m_Texture").objectReferenceValue as Texture;
                }
                SerializedProperty colors = so.FindProperty("m_SavedProperties.m_Colors");
                for (int i = 0; i < colors.arraySize; i++)
                {
                    SerializedProperty e = colors.GetArrayElementAtIndex(i);
                    col[e.FindPropertyRelative("first").stringValue] = e.FindPropertyRelative("second").colorValue;
                }
                SerializedProperty floats = so.FindProperty("m_SavedProperties.m_Floats");
                for (int i = 0; i < floats.arraySize; i++)
                {
                    SerializedProperty e = floats.GetArrayElementAtIndex(i);
                    num[e.FindPropertyRelative("first").stringValue] = e.FindPropertyRelative("second").floatValue;
                }

                Undo.RecordObject(m, "Fix 2D Materials");
                if (!m.isVariant) { m.shader = lit; }

                Texture albedo = Pick(tex, "_MainTex", "_BaseMap");
                Texture normal = Pick(tex, "_BumpMap", "_NormalMap");
                Texture metal = Pick(tex, "_MetallicGlossMap", null);
                Texture occlusion = Pick(tex, "_OcclusionMap", null);
                Color tint = col.ContainsKey("_Color") ? col["_Color"] : (col.ContainsKey("_BaseColor") ? col["_BaseColor"] : Color.white);
                tint.a = 1f;

                if (albedo != null) { m.SetTexture("_BaseMap", albedo); }
                m.SetColor("_BaseColor", tint);
                if (normal != null) { m.SetTexture("_BumpMap", normal); m.EnableKeyword("_NORMALMAP"); }
                if (metal != null) { m.SetTexture("_MetallicGlossMap", metal); m.EnableKeyword("_METALLICSPECGLOSSMAP"); }
                if (occlusion != null) { m.SetTexture("_OcclusionMap", occlusion); m.EnableKeyword("_OCCLUSIONMAP"); }
                float smooth = metal != null ? (num.ContainsKey("_GlossMapScale") ? num["_GlossMapScale"] : 1f) : (num.ContainsKey("_Glossiness") ? num["_Glossiness"] : 0.5f);
                m.SetFloat("_Smoothness", Mathf.Clamp01(smooth) * 0.6f);

                EditorUtility.SetDirty(m);
                sb.Append(AssetDatabase.GetAssetPath(m) + (m.isVariant ? " (variant)" : "") + " | base map " + (albedo != null ? albedo.name : "none")
                    + " | normal " + (normal != null ? normal.name : "none") + " | color " + tint + "\n");
                count++;
            }
        }
        Undo.CollapseUndoOperations(group);
        AssetDatabase.SaveAssets();
        sb.Insert(0, count + " materials\n");
        File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "../FinalBuilds/materials_fixed.txt")), sb.ToString());
        Debug.Log(sb.ToString());
    }

    static Texture Pick(System.Collections.Generic.Dictionary<string, Texture> tex, string first, string second)
    {
        Texture t;
        if (first != null && tex.TryGetValue(first, out t) && t != null) { return t; }
        if (second != null && tex.TryGetValue(second, out t) && t != null) { return t; }
        return null;
    }
}

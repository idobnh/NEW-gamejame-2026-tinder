using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

/// <summary>
/// The game's text font, Bebas Neue (Dharma Type, SIL Open Font License 1.1, from google/fonts):
/// a static TMP SDF asset of it, with TeX Gyre Heros Bold behind it for any character it lacks;
/// TMP Settings' default font; and the player-facing texts no other builder makes (the pause
/// overlay's tutorial label, the floating text). Run it before BuildTutorial, BuildLoseScreen
/// and BuildMilestoneScreen, which load the asset by path. Touches no scene. Safe to re-run: an
/// asset that already holds every character is left alone.
/// </summary>
public static class BuildGameFont
{
    const string SourcePath = "Assets/Fonts/BebasNeue-Regular.ttf";
    const string Name = "Bebas Neue SDF";
    const string AssetPath = "Assets/Fonts/" + Name + ".asset";
    const string FallbackPath = "Assets/Fonts/TeX Gyre Heros Bold SDF.asset";
    const string SettingsPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";

    // Printable ASCII, then what the game's lines use beyond it: ’ “ ” – — … →.
    static string Characters()
    {
        var chars = "";
        for (char c = (char)0x20; c <= (char)0x7E; c++) chars += c;
        return chars + "\u2019\u201C\u201D\u2013\u2014\u2026\u2192";
    }

    // Prefab, text object, size. Bebas is all capitals, so these read at the old sizes' weight.
    static readonly (string prefab, string name, float size)[] Retargets =
    {
        ("Assets/Prefabs/UI/PauseOverlay.prefab", "Tutorial Label", 80f),
        ("Assets/Prefabs/Effects/FloatingText.prefab", "FloatingText", 7f),
    };

    public static string Run()
    {
        var font = Font();
        var report = new List<string> { Describe(font) };

        var settings = AssetDatabase.LoadAssetAtPath<TMP_Settings>(SettingsPath);
        var so = new SerializedObject(settings);
        var fontProperty = so.FindProperty("m_defaultFontAsset");
        if (fontProperty.objectReferenceValue != font)
        {
            fontProperty.objectReferenceValue = font;
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            report.Add("TMP Settings default font set");
        }

        foreach (var (prefab, name, size) in Retargets)
            report.Add(Retarget(prefab, name, size, font));
        return string.Join("; ", report);
    }

    static TMP_FontAsset Font()
    {
        var fallback = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FallbackPath);
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetPath);
        if (font != null && font.characterTable.Count > 0 && font.fallbackFontAssetTable.Contains(fallback))
            return font;
        if (font != null) AssetDatabase.DeleteAsset(AssetPath);

        AssetDatabase.ImportAsset(SourcePath, ImportAssetOptions.ForceSynchronousImport);
        var source = AssetDatabase.LoadAssetAtPath<Font>(SourcePath);
        font = TMP_FontAsset.CreateFontAsset(source, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, false);
        font.name = Name;
        AssetDatabase.CreateAsset(font, AssetPath);
        font.atlasTextures[0].name = Name + " Atlas";
        AssetDatabase.AddObjectToAsset(font.atlasTextures[0], font);
        font.material.name = Name + " Material";
        AssetDatabase.AddObjectToAsset(font.material, font);
        font.TryAddCharacters(Characters(), out _);
        // Fixed from here: nothing is added at runtime, so the asset never changes in play.
        font.atlasPopulationMode = AtlasPopulationMode.Static;
        font.fallbackFontAssetTable = new List<TMP_FontAsset> { fallback };
        EditorUtility.SetDirty(font);
        AssetDatabase.SaveAssets();
        return font;
    }

    static string Describe(TMP_FontAsset font)
    {
        font.HasCharacters(Characters(), out uint[] missing, false, false);
        var face = font.faceInfo;
        return $"{font.name}: {font.characterTable.Count} characters, from Heros: '{new string(System.Array.ConvertAll(missing ?? new uint[0], c => (char)c))}', "
            + $"pointSize {face.pointSize} cap {face.capLine} ascent {face.ascentLine} descent {face.descentLine} line {face.lineHeight}";
    }

    static string Retarget(string prefabPath, string name, float size, TMP_FontAsset font)
    {
        var root = PrefabUtility.LoadPrefabContents(prefabPath);
        try
        {
            foreach (var text in root.GetComponentsInChildren<TMP_Text>(true))
            {
                if (text.gameObject.name != name) continue;
                if (text.font == font && Mathf.Approximately(text.fontSize, size)) return $"{name} already set";
                text.font = font;
                text.fontSharedMaterial = font.material;
                text.fontSize = size;
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                return $"{name} set";
            }
            return $"{name} NOT FOUND in {prefabPath}";
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }
}

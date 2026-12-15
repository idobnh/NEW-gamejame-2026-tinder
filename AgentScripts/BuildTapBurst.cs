using Jam.View;
using UnityEditor;
using UnityEngine;

/// <summary>
/// The tap burst on the empty board: imports its ring and stroke (Effects/Tap Ring.png, Tap Stroke.png,
/// made by AgentScripts/tap_burst_art.py) so each is 1 unit at scale 1 (across, and long), and puts a
/// TapBurst on the Board prefab. Safe to re-run.
/// </summary>
public static class BuildTapBurst
{
    const string BoardPath = "Assets/Prefabs/Board/Board.prefab";

    public static string Run()
    {
        var ring = Import("Assets/Art/Effects/Tap Ring.png", 128f);
        var stroke = Import("Assets/Art/Effects/Tap Stroke.png", 96f);

        var root = PrefabUtility.LoadPrefabContents(BoardPath);
        try
        {
            var burst = root.GetComponent<TapBurst>() ?? root.AddComponent<TapBurst>();
            var so = new SerializedObject(burst);
            so.FindProperty("ring").objectReferenceValue = ring;
            so.FindProperty("stroke").objectReferenceValue = stroke;
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, BoardPath);
            return $"tap burst on Board: ring {ring.bounds.size}, stroke {stroke.bounds.size}";
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    static Sprite Import(string path, float pixelsPerUnit)
    {
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = pixelsPerUnit;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}

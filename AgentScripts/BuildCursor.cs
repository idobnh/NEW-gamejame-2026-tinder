using Jam.View;
using UnityEditor;
using UnityEngine;

/// <summary>
/// The frog-hand cursors (Drive "עכבר": מצביע pointing, פתוח open, תופס grabbing) in Assets/Art/Cursor,
/// imported as cursors and set on a GameCursor on the Board prefab. Hotspots measured from the art:
/// the pointing fingertip, and the palm of the other two. Safe to re-run.
/// </summary>
public static class BuildCursor
{
    const string Art = "Assets/Art/Cursor/";
    const string BoardPath = "Assets/Prefabs/Board/Board.prefab";

    public static string Run()
    {
        var root = PrefabUtility.LoadPrefabContents(BoardPath);
        try
        {
            var cursor = root.GetComponent<GameCursor>() ?? root.AddComponent<GameCursor>();
            var so = new SerializedObject(cursor);
            so.FindProperty("sizeMultiplier").floatValue = 1.5f;
            Set(so, "pointer", "Pointer", new Vector2(15, 17));
            Set(so, "open", "Open Hand", new Vector2(34, 35));
            Set(so, "grab", "Grab", new Vector2(32, 31));
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, BoardPath);
            return "cursor set on Board";
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    static void Set(SerializedObject so, string field, string file, Vector2 hotspot)
    {
        so.FindProperty(field + ".texture").objectReferenceValue = Import(Art + file + ".png");
        so.FindProperty(field + ".hotspot").vector2Value = hotspot;
    }

    static Texture2D Import(string path)
    {
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Cursor;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Point; // pixel art
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
}

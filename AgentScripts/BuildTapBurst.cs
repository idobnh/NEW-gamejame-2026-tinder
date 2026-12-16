using Jam.View;
using UnityEditor;
using UnityEngine;

/// <summary>
/// The knock on the table when the empty board is clicked: imports its one shape (Effects/Tap Puff.png,
/// a soft round spot made by AgentScripts/tap_puff_art.py) at 1 unit across, puts a TapBurst on the
/// Board prefab and sets its look. Writes every value, so the prefab drops what the earlier versions
/// (ring and strokes) left. Safe to re-run.
/// </summary>
public static class BuildTapBurst
{
    const string BoardPath = "Assets/Prefabs/Board/Board.prefab";
    const string PuffPath = "Assets/Art/Effects/Tap Puff.png";

    public static string Run()
    {
        var puff = Import(PuffPath, 64f);

        var root = PrefabUtility.LoadPrefabContents(BoardPath);
        try
        {
            var burst = root.GetComponent<TapBurst>() ?? root.AddComponent<TapBurst>();
            // Back to the code's defaults (drops the old ring and stroke values), then the sprite.
            var fresh = new GameObject("Defaults").AddComponent<TapBurst>();
            EditorUtility.CopySerialized(fresh, burst);
            Object.DestroyImmediate(fresh.gameObject);
            var so = new SerializedObject(burst);
            so.FindProperty("puff").objectReferenceValue = puff;
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, BoardPath);
            return $"tap on Board: puff {puff.bounds.size}";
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

using Jam.View;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Board parallax: the table top becomes plain pink (same size and pivot, so the board sizes exactly
/// as before) and its scratches move to their own layer, drawn only inside the table and zoomed by
/// ParallaxLayer. The frame is drawn above it. Safe to re-run.
/// </summary>
public static class BuildParallax
{
    const string Plain = "Assets/Art/Board/Table Plain.png";
    const string Scratches = "Assets/Art/Board/Table Scratches.png";
    const float FramePpu = 724f;
    // The table top's pivot sits on the frame's centre, 10 px above the table's own centre.
    const float PivotY = 2017f / 4014f;

    public static string Run()
    {
        Sprite(Plain, new Vector2(0.5f, PivotY));
        Sprite(Scratches, new Vector2(0.5f, 0.5f));

        const string path = "Assets/Prefabs/Board/Board.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var table = root.transform.Find("Table");
            var top = table.Find("Table Top").GetComponent<SpriteRenderer>();
            var before = top.sprite.bounds;
            top.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Plain);
            var after = top.sprite.bounds;

            var mask = Child(table, "Table Mask", top.transform.GetSiblingIndex() + 1);
            if (!mask.TryGetComponent(out SpriteMask spriteMask)) spriteMask = mask.gameObject.AddComponent<SpriteMask>();
            spriteMask.sprite = top.sprite;
            spriteMask.isCustomRangeActive = true;
            spriteMask.backSortingOrder = -1000;
            spriteMask.frontSortingOrder = -999;

            var layer = Child(table, "Scratches", mask.GetSiblingIndex() + 1);
            if (!layer.TryGetComponent(out SpriteRenderer renderer)) renderer = layer.gameObject.AddComponent<SpriteRenderer>();
            renderer.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Scratches);
            renderer.sortingOrder = -999;
            renderer.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            // Centred on the table's own centre (the scratches art is the table art, uncropped).
            layer.localPosition = new Vector3(0f, -(PivotY - 0.5f) * 4014f / FramePpu, 0f);
            if (!layer.TryGetComponent(out ParallaxLayer parallax)) parallax = layer.gameObject.AddComponent<ParallaxLayer>();
            var so = new SerializedObject(parallax);
            so.FindProperty("bounds").objectReferenceValue = root.GetComponent<BoardBounds>();
            so.FindProperty("cover").objectReferenceValue = top;
            so.ApplyModifiedPropertiesWithoutUndo();
            layer.localScale = new Vector3(so.FindProperty("startScale").floatValue, so.FindProperty("startScale").floatValue, 1f);

            table.Find("Surround").GetComponent<SpriteRenderer>().sortingOrder = -998;
            PrefabUtility.SaveAsPrefabAsset(root, path);
            return $"table top bounds before {before.size} {before.center}, after {after.size} {after.center}";
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    static Transform Child(Transform parent, string name, int sibling)
    {
        var child = parent.Find(name);
        if (child == null)
        {
            child = new GameObject(name).transform;
            child.SetParent(parent, false);
        }
        child.SetSiblingIndex(Mathf.Min(sibling, parent.childCount - 1));
        child.localPosition = Vector3.zero;
        child.localRotation = Quaternion.identity;
        child.localScale = Vector3.one;
        return child;
    }

    static void Sprite(string path, Vector2 pivot)
    {
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = FramePpu;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.maxTextureSize = 2048;
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        settings.spriteAlignment = (int)SpriteAlignment.Custom;
        settings.spritePivot = pivot;
        importer.SetTextureSettings(settings);
        importer.SaveAndReimport();
    }
}

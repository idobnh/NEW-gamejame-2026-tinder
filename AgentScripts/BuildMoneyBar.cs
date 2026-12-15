using Jam.View;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Turns the money pill into a bar: a flat green fill and a dark line at its edge, both the shape of the
/// pill's inside (Hud/Pill Fill.png), with the money text across the pill over them. TopBar prefab
/// only. Safe to re-run; takes out the dollar bill an earlier version put at the bar's end.
/// </summary>
public static class BuildMoneyBar
{
    const string ShapeArt = "Assets/Art/Hud/Pill Fill.png";
    const string PrefabPath = "Assets/Prefabs/UI/TopBar.prefab";
    static readonly Color Green = new Color32(0x00, 0xBC, 0x78, 255); // the patience bar's green
    static readonly Color Ink = new Color32(0x1F, 0x1F, 0x1F, 255); // the pill's outline

    public static string Run()
    {
        var shape = ImportSprite(ShapeArt);

        var root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            var pill = (RectTransform)root.transform.Find("Money Pill");
            RemoveEarlierVersions(pill);
            var edge = Layer(pill, "Money Edge", shape, Ink, 0);
            var fill = Layer(pill, "Money Fill", shape, Green, 1);

            // The text across the pill, clear of its rounded ends.
            var text = (RectTransform)pill.Find("Money");
            text.SetAsLastSibling();
            text.anchorMin = Vector2.zero;
            text.anchorMax = Vector2.one;
            text.offsetMin = new Vector2(22f, 2f);
            text.offsetMax = new Vector2(-22f, 2f);
            // Every amount up to "9,999/9,999$" fits at this size (the widest fits at 84), so the
            // numbers don't change size as the money grows; only longer amounts shrink.
            text.GetComponent<TMPro.TMP_Text>().fontSizeMax = 80f;

            var view = new SerializedObject(root.GetComponent<TopBarView>());
            view.FindProperty("moneyFill").objectReferenceValue = fill;
            view.FindProperty("moneyEdge").objectReferenceValue = edge;
            // A thin line: about 2 of the pill's 414, under half its outline.
            view.FindProperty("moneyEdgeWidth").floatValue = 0.005f;
            view.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            return $"money bar {fill.rectTransform.sizeDelta}";
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    static Sprite ImportSprite(string path)
    {
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    /// <summary>Earlier tries: a dollar bill at the bar's left end, and a mask that kept it on white.</summary>
    static void RemoveEarlierVersions(RectTransform pill)
    {
        var icon = pill.Find("Money Icon");
        if (icon != null) Object.DestroyImmediate(icon.gameObject);
        var bar = pill.Find("Money Bar");
        if (bar == null) return;
        for (int i = bar.childCount - 1; i >= 0; i--)
            bar.GetChild(i).SetParent(pill, false);
        Object.DestroyImmediate(bar.gameObject);
    }

    static Vector2 SourceSize(Sprite sprite)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(sprite));
        importer.GetSourceTextureWidthAndHeight(out int width, out int height);
        return new Vector2(width, height);
    }

    static Image Layer(RectTransform pill, string name, Sprite sprite, Color colour, int order)
    {
        var found = pill.Find(name);
        var go = found != null ? found.gameObject : new GameObject(name, typeof(RectTransform), typeof(Image));
        go.layer = pill.gameObject.layer;
        var rect = (RectTransform)go.transform;
        rect.SetParent(pill, false);
        rect.SetSiblingIndex(order);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        // At the pill art's own scale, so it sits exactly inside the outline. From the source PNGs'
        // sizes: they are imported at different maximum sizes.
        var pillSize = SourceSize(pill.GetComponent<Image>().sprite);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = SourceSize(sprite) * (pill.rect.width / pillSize.x);

        var image = go.GetComponent<Image>();
        image.sprite = sprite;
        image.color = colour;
        image.raycastTarget = false;
        image.type = Image.Type.Filled;
        image.fillMethod = Image.FillMethod.Horizontal;
        image.fillOrigin = (int)Image.OriginHorizontal.Left;
        image.fillAmount = 0f;
        return image;
    }
}

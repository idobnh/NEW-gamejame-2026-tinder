using System.Linq;
using Jam.View;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Applies the artists' restyled play screen ("assets new/play screen", ref.png and "ref 2 icon.png"):
/// red frame with one top notch for both pills, gold stars, the money font, the new card (white card,
/// framed portrait on the card's colour, flat shapes in that colour, patience bar below the card)
/// and the new +/- popups. Safe to re-run. Measurements are in the artists' pixels: the card at
/// 653 px per unit (931 px wide), the board frame at 724.
/// </summary>
public static class BuildPlayScreen
{
    const float CardPpu = 653f;
    static readonly Color Ink = new Color32(31, 31, 31, 255);

    // The card, top to bottom: body 1115 px, 17 px gap, bar 109 px.
    const float FootprintPx = 1241f, BodyPx = 1115f, BarTopPx = 1132f, BarPx = 109f;
    static float Y(float pxFromTop) => (FootprintPx * 0.5f - pxFromTop) / CardPpu;
    static float Px(float px) => px / CardPpu;

    public static string All()
    {
        var log = new System.Text.StringBuilder();
        Import(log);
        Config(log);
        Card(log);
        TopBar(log);
        Board(log);
        Popups(log);
        Camera(log);
        AssetDatabase.SaveAssets();
        return log.ToString();
    }

    // ---------------------------------------------------------------- import settings

    static void Import(System.Text.StringBuilder log)
    {
        foreach (var path in new[]
                 {
                     "Assets/Art/Cards/Patience Bar Inner.png", "Assets/Art/Cards/Patience Bar Outline.png",
                     "Assets/Art/Cards/Portrait Frame.png", "Assets/Art/Cards/Portrait Window.png",
                     "Assets/Art/Cards/Traits/Circle.png", "Assets/Art/Cards/Traits/Rectangle.png",
                     "Assets/Art/Cards/Traits/Diamond.png", "Assets/Art/Cards/Card Frame.png",
                     "Assets/Art/Cards/Patience Bar.png",
                 })
            Sprite(path, CardPpu, 1024, mipmaps: true);
        foreach (var path in new[] { "Assets/Art/Hud/Stars Empty.png", "Assets/Art/Hud/Stars Gold.png", "Assets/Art/Hud/Pill.png" })
            Sprite(path, 100f, 1024, mipmaps: false);
        foreach (var path in new[] { "Assets/Art/Effects/Star Gain.png", "Assets/Art/Effects/Star Loss.png", "Assets/Art/Effects/Money Gain.png" })
            Sprite(path, 260f, 512, mipmaps: true);
        Sprite("Assets/Art/Board/Surround.png", 724f, null, mipmaps: false);
        // The table is cut to the frame's opening, which sits 9.5 px below the frame's centre: pivot on the frame's centre.
        Sprite("Assets/Art/Board/Table Scratched.png", 724f, null, mipmaps: false, pivot: new Vector2(0.5f, 2017f / 4014f));
        foreach (var name in new[] { "Curly", "Giraffe", "Beanie", "Covered Ears", "Glasses" })
            AssetDatabase.ImportAsset($"Assets/Art/Portraits/{name}.png", ImportAssetOptions.ForceUpdate);
        log.AppendLine("imported");
    }

    static void Sprite(string path, float ppu, int? maxSize, bool mipmaps, Vector2? pivot = null)
    {
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = ppu;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = mipmaps;
        if (maxSize.HasValue) importer.maxTextureSize = maxSize.Value;
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        if (pivot.HasValue)
        {
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = pivot.Value;
        }
        else
        {
            settings.spriteAlignment = (int)SpriteAlignment.Center;
        }
        importer.SetTextureSettings(settings);
        importer.SaveAndReimport();
    }

    static Sprite Load(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path)
                                       ?? throw new System.Exception("missing sprite " + path);

    // ---------------------------------------------------------------- board config

    static void Config(System.Text.StringBuilder log)
    {
        var config = AssetDatabase.FindAssets("t:BoardConfig").Select(AssetDatabase.GUIDToAssetPath)
            .Select(AssetDatabase.LoadAssetAtPath<BoardConfig>).Single();
        Undo.RecordObject(config, "Play screen");
        config.cardSize = new Vector2(Px(931f), Px(FootprintPx));
        config.traitColors = new Color[]
        {
            new Color32(0x5C, 0xC9, 0xFF, 255), new Color32(0xFC, 0xCE, 0x08, 255), new Color32(0xFF, 0x49, 0xA9, 255)
        };
        config.traitSprites = new[]
        {
            Load("Assets/Art/Cards/Traits/Circle.png"), Load("Assets/Art/Cards/Traits/Rectangle.png"),
            Load("Assets/Art/Cards/Traits/Diamond.png")
        };
        foreach (var row in config.traitIcons)
            for (int i = 0; i < row.byColor.Length; i++) row.byColor[i] = null;
        // The shapes are smaller than the old icons but flat and bold: keep the board's largest size as it was.
        config.smallestTraitIconSize = TraitHeight;
        config.minTraitIconPixels = 19;
        EditorUtility.SetDirty(config);
        log.AppendLine($"config {AssetDatabase.GetAssetPath(config)} cardSize={config.cardSize}");
    }

    // ---------------------------------------------------------------- card

    static readonly float BodyY = Y(BodyPx * 0.5f);
    static readonly Vector2 BodySize = new Vector2(Px(931f), Px(BodyPx));
    static readonly float WindowY = Y(66f + 807f * 0.5f);
    const float WindowInnerPx = 791f;
    static readonly float TraitsY = Y(991f);
    static readonly float TraitHeight = Px(137f);
    static readonly float BarY = Y(BarTopPx + BarPx * 0.5f);

    static void Card(System.Text.StringBuilder log)
    {
        const string path = "Assets/Prefabs/Card.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var art = root.transform.Find("Visual/Artwork");
            T Get<T>(string name) where T : Component => art.Find(name).GetComponent<T>();

            var background = Get<SpriteRenderer>("Background");
            background.size = BodySize;
            background.transform.localPosition = new Vector3(0f, BodyY, 0f);
            var shadow = Get<SpriteRenderer>("Shadow");
            shadow.size = BodySize;
            shadow.transform.localPosition = new Vector3(0.03f, BodyY - 0.05f, 0f);
            var locked = Get<SpriteRenderer>("Locked Tint");
            locked.size = BodySize;
            locked.transform.localPosition = new Vector3(0f, BodyY, 0f);
            locked.color = new Color32(0x60, 0x00, 0x1B, 0);

            // The dashed outline keeps its margin round the whole card, bar included.
            var outline = Get<SpriteRenderer>("Target Outline");
            outline.transform.localScale = new Vector3(1f, (Px(FootprintPx) + 0.33f) / (2f + 0.33f), 1f);

            var window = Load("Assets/Art/Cards/Portrait Window.png");
            var mask = Get<SpriteMask>("Portrait Mask");
            mask.sprite = window;
            mask.transform.localPosition = new Vector3(0f, WindowY, 0f);
            mask.transform.localScale = Vector3.one;
            var backdrop = Get<SpriteRenderer>("Portrait Backdrop");
            backdrop.sprite = window;
            backdrop.drawMode = SpriteDrawMode.Simple;
            backdrop.transform.localPosition = new Vector3(0f, WindowY, 0f);
            backdrop.transform.localScale = Vector3.one;
            backdrop.maskInteraction = SpriteMaskInteraction.None;
            var portrait = Get<SpriteRenderer>("Portrait");
            portrait.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;

            var frame = Child(art, "Portrait Frame", portrait.transform.GetSiblingIndex() + 1);
            var frameRenderer = Renderer(frame, Load("Assets/Art/Cards/Portrait Frame.png"), Color.white, 5);
            frame.localPosition = new Vector3(0f, WindowY, 0f);

            // The silhouettes shown before there are portraits: scaled from the old window into the new one.
            var placeholder = art.Find("Placeholder Portrait");
            float placeholderScale = Px(WindowInnerPx) / 1.294f;
            placeholder.localScale = new Vector3(placeholderScale, placeholderScale, 1f);
            placeholder.localPosition = new Vector3(0f, WindowY - 0.2884f * placeholderScale, 0f);

            art.Find("Traits").localPosition = new Vector3(0f, TraitsY, 0f);

            // Patience bar: dark track, the patience left in the level's colour at the right end with a
            // dark line at its edge, clipped to the inside of the bar, then the bar's outline on top.
            var bar = art.Find("Patience Bar");
            bar.localPosition = new Vector3(0f, BarY, 0f);
            var oldFrame = bar.Find("Frame");
            if (oldFrame != null) Object.DestroyImmediate(oldFrame.gameObject);
            var back = Child(bar, "Back", 0);
            Renderer(back, Load("Assets/Art/Cards/Patience Bar.png"), new Color32(0x00, 0x61, 0x43, 255), 6);

            var barMask = Child(bar, "Mask", 1).gameObject;
            if (!barMask.TryGetComponent(out SpriteMask maskComponent)) maskComponent = barMask.AddComponent<SpriteMask>();
            maskComponent.sprite = Load("Assets/Art/Cards/Patience Bar Inner.png");
            maskComponent.isCustomRangeActive = true;
            maskComponent.backSortingOrder = 6;
            maskComponent.frontSortingOrder = 9;

            var area = Child(bar, "Fill Area", 2);
            area.localScale = new Vector3(Px(912f), Px(91f), 1f);
            var square = Load("Assets/Art/Generated/CardSquare.png");
            var fill = bar.Find("Fill") != null ? bar.Find("Fill") : area.Find("Fill");
            fill.SetParent(area, false);
            var fillRenderer = Renderer(fill, square, Color.white, 7);
            fillRenderer.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            var loss = bar.Find("Loss") != null ? bar.Find("Loss") : area.Find("Loss");
            loss.SetParent(area, false);
            var lossRenderer = Renderer(loss, square, new Color32(0xFF, 0xFF, 0xFF, 255), 8);
            lossRenderer.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            var divider = Child(area, "Divider", 2);
            var dividerRenderer = Renderer(divider, square, Ink, 9);
            dividerRenderer.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            divider.localScale = new Vector3(8f / 912f, 1f, 1f);
            foreach (Transform t in new[] { fill, loss, divider }) t.localPosition = Vector3.zero;

            var barOutline = Child(bar, "Outline", 3);
            Renderer(barOutline, Load("Assets/Art/Cards/Patience Bar Outline.png"), Color.white, 10);

            var view = new SerializedObject(root.GetComponent<CardView>());
            view.FindProperty("artworkDesignSize").vector2Value = new Vector2(Px(931f), Px(FootprintPx));
            view.FindProperty("traitHeight").floatValue = TraitHeight;
            view.FindProperty("traitGap").floatValue = Px(85f);
            view.FindProperty("portraitCentre").vector2Value = new Vector2(0f, WindowY);
            view.FindProperty("portraitSize").vector2Value = Vector2.one * Px(WindowInnerPx);
            view.FindProperty("lockedTintAlpha").floatValue = 0.5f;
            view.FindProperty("patienceHigh").colorValue = new Color32(0x00, 0xBC, 0x78, 255);
            view.FindProperty("patienceMid").colorValue = new Color32(0xFF, 0x9D, 0x00, 255);
            view.FindProperty("patienceLow").colorValue = new Color32(0xFF, 0x00, 0x46, 255);
            view.FindProperty("patienceFromRight").boolValue = false;
            view.FindProperty("patienceDivider").objectReferenceValue = divider;
            view.FindProperty("patienceFill").objectReferenceValue = fillRenderer;
            view.FindProperty("patienceLoss").objectReferenceValue = lossRenderer;
            view.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, path);
            log.AppendLine($"card: body y={BodyY:F3} window y={WindowY:F3} traits y={TraitsY:F3} bar y={BarY:F3}");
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

    static SpriteRenderer Renderer(Transform t, Sprite sprite, Color colour, int order)
    {
        if (!t.TryGetComponent(out SpriteRenderer renderer)) renderer = t.gameObject.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.drawMode = SpriteDrawMode.Simple;
        renderer.color = colour;
        renderer.sortingOrder = order;
        renderer.maskInteraction = SpriteMaskInteraction.None;
        return renderer;
    }

    // ---------------------------------------------------------------- top bar

    const string MoneyFontPath = "Assets/Fonts/Almoni Tzar Light SDF.asset";

    static TMP_FontAsset MoneyFont()
    {
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(MoneyFontPath);
        if (font != null) return font;
        var source = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/Almoni Tzar Light.otf");
        font = TMP_FontAsset.CreateFontAsset(source, 90, 9, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 512, 512, AtlasPopulationMode.Dynamic);
        font.name = "Almoni Tzar Light SDF";
        AssetDatabase.CreateAsset(font, MoneyFontPath);
        font.atlasTextures[0].name = "Almoni Tzar Light SDF Atlas";
        AssetDatabase.AddObjectToAsset(font.atlasTextures[0], font);
        font.material.name = "Almoni Tzar Light SDF Material";
        AssetDatabase.AddObjectToAsset(font.material, font);
        font.TryAddCharacters("0123456789,$");
        AssetDatabase.SaveAssets();
        return font;
    }

    static void TopBar(System.Text.StringBuilder log)
    {
        const string path = "Assets/Prefabs/UI/TopBar.prefab";
        var font = MoneyFont();
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var stars = (RectTransform)root.transform.Find("Stars Pill");
            var moneyPill = (RectTransform)root.transform.Find("Money Pill");
            foreach (var pill in new[] { stars, moneyPill })
            {
                pill.sizeDelta = new Vector2(414f, 100f);
                pill.GetComponent<Image>().type = Image.Type.Simple;
            }
            var empty = stars.Find("Stars Empty").GetComponent<Image>();
            var gold = stars.Find("Stars Fill").GetComponent<Image>();
            empty.sprite = Load("Assets/Art/Hud/Stars Empty.png");
            gold.sprite = Load("Assets/Art/Hud/Stars Gold.png");
            foreach (var image in new[] { empty, gold })
            {
                image.color = Color.white;
                image.rectTransform.anchoredPosition = Vector2.zero;
                image.rectTransform.sizeDelta = new Vector2(349f, 349f * 200f / 1143f);
            }

            var money = moneyPill.GetComponentInChildren<TMP_Text>(true);
            money.font = font;
            money.fontSharedMaterial = font.material;
            money.color = Ink;
            money.fontSize = 100f;
            money.enableAutoSizing = false;
            money.alignment = TextAlignmentOptions.Center;
            money.rectTransform.anchoredPosition = new Vector2(0f, 2f);

            var view = new SerializedObject(root.GetComponent<TopBarView>());
            view.FindProperty("starWidth").floatValue = 207f / 1143f;
            view.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, path);
            log.AppendLine("top bar");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // ---------------------------------------------------------------- board

    static void Board(System.Text.StringBuilder log)
    {
        const string path = "Assets/Prefabs/Board/Board.prefab";
        const float FramePpu = 724f;
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var table = root.transform.Find("Table");
            // The frame has an open middle now: above the table, under the cards.
            table.Find("Surround").GetComponent<SpriteRenderer>().sortingOrder = -999;

            // One notch, at the top centre (frame px 2416-5598 wide, its floor at 580; the table starts at 280).
            var notch = table.Find("Top Notch");
            notch.localPosition = new Vector3(0f, (2269f - 430f) / FramePpu, 0f);
            notch.localScale = new Vector3(3205f / FramePpu, 300f / FramePpu, 1f);
            var bottom = table.Find("Bottom Notch");

            // Both pills in it, side by side, as tall as in the reference (312 px) and the pill art's shape.
            float pillHeight = 312f / FramePpu, pillWidth = pillHeight * 1383f / 334f, gap = 114f / FramePpu;
            float pillX = (pillWidth + gap) * 0.5f, pillY = (2269f - 330f) / FramePpu;
            var starsAnchor = table.Find("Stars Pill Anchor");
            starsAnchor.localPosition = new Vector3(-pillX, pillY, 0f);
            starsAnchor.localScale = new Vector3(pillWidth, pillHeight, 1f);
            var moneyAnchor = table.Find("Money Pill Anchor");
            moneyAnchor.localPosition = new Vector3(pillX, pillY, 0f);
            moneyAnchor.localScale = new Vector3(pillWidth, pillHeight, 1f);

            var bounds = new SerializedObject(root.GetComponent<BoardBounds>());
            var keepOut = bounds.FindProperty("keepOut");
            keepOut.arraySize = 1;
            keepOut.GetArrayElementAtIndex(0).objectReferenceValue = notch;
            bounds.FindProperty("starsPillAnchor").objectReferenceValue = starsAnchor;
            bounds.FindProperty("moneyPillAnchor").objectReferenceValue = moneyAnchor;
            bounds.ApplyModifiedPropertiesWithoutUndo();
            if (bottom != null) Object.DestroyImmediate(bottom.gameObject);

            PrefabUtility.SaveAsPrefabAsset(root, path);
            log.AppendLine($"board: pills at ±{pillX:F3}, {pillY:F3}, {pillWidth:F3} x {pillHeight:F3}");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // ---------------------------------------------------------------- popups

    static void Popups(System.Text.StringBuilder log)
    {
        foreach (var name in new[] { "Star Gain", "Star Loss", "Money Gain" })
        {
            var path = $"Assets/Prefabs/Effects/{name}.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var icon = root.transform.Find("Icon");
                icon.GetComponent<SpriteRenderer>().sprite = Load($"Assets/Art/Effects/{name}.png");
                icon.localPosition = Vector3.zero;
                var popup = new SerializedObject(root.GetComponent<Popup>());
                popup.FindProperty("text").objectReferenceValue = null;
                popup.ApplyModifiedPropertiesWithoutUndo();
                var sign = root.transform.Find("Sign");
                if (sign != null) Object.DestroyImmediate(sign.gameObject);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
        log.AppendLine("popups");
    }

    // ---------------------------------------------------------------- camera

    static void Camera(System.Text.StringBuilder log)
    {
        var scene = EditorSceneManager.GetActiveScene();
        var camera = UnityEngine.Camera.main;
        if (camera == null || scene.path != "Assets/Scenes/Game.unity")
        {
            log.AppendLine("camera: Game scene not open, skipped");
            return;
        }
        Undo.RecordObject(camera, "Play screen");
        // The frame's red, so wider or taller windows blend into it.
        camera.backgroundColor = new Color32(0xFF, 0x00, 0x46, 255);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        log.AppendLine("camera background");
    }
}

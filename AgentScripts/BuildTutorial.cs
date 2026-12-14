using System.Linq;
using Jam.View;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One-off builder for the tutorial: imports Cupid's art, builds the Tutorial prefab (dimmer,
/// Cupid's dialogue), adds the Tutorial Toggle button to the PauseOverlay prefab, links the Card
/// prefab's patience bar, and places the Tutorial prefab in Game.unity. Safe to re-run.
/// </summary>
public static class BuildTutorial
{
    const string TutorialPath = "Assets/Prefabs/Systems/Tutorial.prefab";
    const string ScenePath = "Assets/Scenes/Game.unity";

    /// <summary>Rebuilds the Tutorial prefab and its place in the scene, and the HUD pills' fades.</summary>
    public static string Prefab()
    {
        AddPillFades();
        return PlaceInScene(BuildPrefab());
    }

    // Was Chewy (the goofy font); the team asked for Helvetica. TeX Gyre Heros is a free font of
    // Helvetica's design (GUST Font License), which the game can ship.
    const string FontSource = "Assets/Fonts/TeXGyreHeros-Bold.otf";
    const string FontName = "TeX Gyre Heros Bold SDF";
    const string FontPath = "Assets/Fonts/" + FontName + ".asset";
    const string FontMaterialPath = "Assets/Fonts/" + FontName + " Cupid.mat";

    /// <summary>
    /// TeX Gyre Heros Bold as a TextMesh Pro font, with Latin pre-rendered, and a material with a
    /// plum outline and a soft drop shadow for Cupid's lines.
    /// </summary>
    static (TMP_FontAsset, Material) CupidFont()
    {
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        if (font == null)
        {
            var source = AssetDatabase.LoadAssetAtPath<Font>(FontSource);
            font = TMP_FontAsset.CreateFontAsset(source, 90, 9, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic);
            font.name = FontName;
            AssetDatabase.CreateAsset(font, FontPath);
            font.atlasTextures[0].name = FontName + " Atlas";
            AssetDatabase.AddObjectToAsset(font.atlasTextures[0], font);
            font.material.name = FontName + " Material";
            AssetDatabase.AddObjectToAsset(font.material, font);
            var latin = "";
            for (char c = (char)0x20; c <= (char)0x7E; c++) latin += c;
            font.TryAddCharacters(latin + "\u2019\u2018\u201C\u201D\u2026\u2013\u2014");
            EditorUtility.SetDirty(font);
            AssetDatabase.SaveAssets();
        }

        var material = AssetDatabase.LoadAssetAtPath<Material>(FontMaterialPath);
        if (material == null)
        {
            material = new Material(font.material) { name = FontName + " Cupid" };
            AssetDatabase.CreateAsset(material, FontMaterialPath);
        }
        material.CopyPropertiesFromMaterial(font.material);
        material.EnableKeyword("OUTLINE_ON");
        material.SetFloat("_OutlineWidth", 0.2f);
        material.SetColor("_OutlineColor", new Color32(0x3A, 0x1C, 0x3A, 255));
        material.EnableKeyword("UNDERLAY_ON");
        material.SetColor("_UnderlayColor", new Color(0.1f, 0.03f, 0.1f, 0.6f));
        material.SetFloat("_UnderlayOffsetX", 0.6f);
        material.SetFloat("_UnderlayOffsetY", -0.8f);
        material.SetFloat("_UnderlaySoftness", 0.3f);
        material.SetFloat("_FaceDilate", 0.05f);
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssets();
        return (font, material);
    }

    const string IconsSheetPath = "Assets/Art/Tutorial/Line Icons.png";
    const string IconsAssetPath = "Assets/Art/Tutorial/Line Icons.asset";

    /// <summary>
    /// The small icons Cupid's lines put after keywords (TutorialView → Words): a dollar bill
    /// ("money") and the gold star ("rating"), packed into one sheet as a TMP sprite asset. Each is
    /// as tall as the font's capitals and sits on the line.
    /// </summary>
    static TMP_SpriteAsset LineIcons()
    {
        var sources = new[] { ("money", "Assets/Art/Tutorial/Dollar Bill.png"), ("rating", "Assets/Art/Effects/Star.png") };
        var textures = sources.Select(source =>
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            texture.LoadImage(System.IO.File.ReadAllBytes(source.Item2));
            return texture;
        }).ToArray();
        var sheet = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        var rects = sheet.PackTextures(textures, 4, 1024);
        System.IO.File.WriteAllBytes(IconsSheetPath, sheet.EncodeToPNG());
        AssetDatabase.ImportAsset(IconsSheetPath);
        var importer = (TextureImporter)AssetImporter.GetAtPath(IconsSheetPath);
        importer.textureType = TextureImporterType.Default;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.SaveAndReimport();
        var sheetAsset = AssetDatabase.LoadAssetAtPath<Texture2D>(IconsSheetPath);

        var asset = AssetDatabase.LoadAssetAtPath<TMP_SpriteAsset>(IconsAssetPath);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<TMP_SpriteAsset>();
            AssetDatabase.CreateAsset(asset, IconsAssetPath);
        }
        // A new sprite asset starts without its tables or version (and TMP would treat it as a
        // legacy one and clear the tables); these are internal.
        var type = typeof(TMP_SpriteAsset);
        type.GetField("m_Version", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
            .SetValue(asset, "1.1.0");
        if (asset.spriteGlyphTable == null)
            type.GetProperty("spriteGlyphTable").GetSetMethod(true).Invoke(asset, new object[] { new System.Collections.Generic.List<TMP_SpriteGlyph>() });
        if (asset.spriteCharacterTable == null)
            type.GetProperty("spriteCharacterTable").GetSetMethod(true).Invoke(asset, new object[] { new System.Collections.Generic.List<TMP_SpriteCharacter>() });
        asset.spriteSheet = sheetAsset;
        asset.spriteGlyphTable.Clear();
        asset.spriteCharacterTable.Clear();
        for (int i = 0; i < sources.Length; i++)
        {
            var r = rects[i];
            int x = Mathf.RoundToInt(r.x * sheet.width), y = Mathf.RoundToInt(r.y * sheet.height);
            int w = textures[i].width, h = textures[i].height;
            var glyph = new TMP_SpriteGlyph((uint)i, new UnityEngine.TextCore.GlyphMetrics(w, h, 0, h * 0.92f, w * 1.04f),
                new UnityEngine.TextCore.GlyphRect(x, y, w, h), 1f, 0);
            asset.spriteGlyphTable.Add(glyph);
            asset.spriteCharacterTable.Add(new TMP_SpriteCharacter(0xFFFE, glyph) { name = sources[i].Item1 });
        }
        if (asset.material == null)
        {
            var material = new Material(Shader.Find("TextMeshPro/Sprite")) { name = "Line Icons Material" };
            AssetDatabase.AddObjectToAsset(material, asset);
            asset.material = material;
        }
        asset.material.mainTexture = sheetAsset;
        asset.UpdateLookupTables();
        EditorUtility.SetDirty(asset);
        AssetDatabase.SaveAssets();
        return asset;
    }

    static Popup EffectPopup(string name) =>
        AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/Effects/{name}.prefab").GetComponent<Popup>();

    /// <summary>A CanvasGroup on each TopBar pill, so the tutorial can hide and dim them.</summary>
    static void AddPillFades()
    {
        const string path = "Assets/Prefabs/UI/TopBar.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var view = new SerializedObject(root.GetComponent<TopBarView>());
            foreach (var (pill, group) in new[] { ("starsPill", "starsGroup"), ("moneyPill", "moneyGroup") })
            {
                var rect = (RectTransform)view.FindProperty(pill).objectReferenceValue;
                var canvasGroup = rect.GetComponent<CanvasGroup>();
                if (canvasGroup == null) canvasGroup = rect.gameObject.AddComponent<CanvasGroup>();
                canvasGroup.blocksRaycasts = false;
                canvasGroup.interactable = false;
                view.FindProperty(group).objectReferenceValue = canvasGroup;
            }
            view.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Rebuilds only the line icons sheet and sprite asset (in place), leaving the prefab and scene alone.</summary>
    public static string Icons() => $"{LineIcons().spriteCharacterTable.Count} icons";

    static void SetLineFont(TMP_Text text)
    {
        var (font, material) = CupidFont();
        text.font = font;
        text.fontSharedMaterial = material;
        text.lineSpacing = 0;
        // The same space between every two lines, whether a sentence wraps or Cupid starts a new one.
        text.paragraphSpacing = 0;
        text.characterSpacing = 0;
        // Heros is wider than Chewy was: a little smaller, so lines don't leave a word on its own.
        text.fontSizeMax = 37;
        // Letters appear in pink ink that cools as they're written, and "rating" and "money" wave once written.
        if (!text.TryGetComponent(out Jam.View.TextReveal _)) text.gameObject.AddComponent<Jam.View.TextReveal>();
    }

    /// <summary>
    /// Updates only the Tutorial prefab's line (font) and Cupid's intro, leaving the scene alone: the
    /// scene's instance follows the prefab.
    /// </summary>
    public static string Text()
    {
        const string path = "Assets/Prefabs/Systems/Tutorial.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var view = root.GetComponentInChildren<TutorialView>(true);
            var so = new SerializedObject(view);
            var line = (TMP_Text)so.FindProperty("lineText").objectReferenceValue;
            SetLineFont(line);
            so.FindProperty("introLine").stringValue = IntroLine;
            so.FindProperty("introPunchline").stringValue = IntroPunchline;
            so.FindProperty("punchlineSize").floatValue = PunchlineSize;
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, path);
            return $"font {line.font.name}";
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    const string IntroLine = "Welcome! I'm Cupid, the boss around here.\nAnd in this dating app, there are only two things we care about...";
    const string IntroPunchline = "RATING AND MONEY!";
    const float PunchlineSize = 130f;

    public static string All()
    {
        Import("Assets/Art/Tutorial/Cupid.png");
        LinkPatienceBar();
        AddToggle();
        AddPillFades();
        var prefab = BuildPrefab();
        return PlaceInScene(prefab);
    }

    static void Import(string path)
    {
        AssetDatabase.ImportAsset(path);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.maxTextureSize = 1024;
        importer.SaveAndReimport();
    }

    static void LinkPatienceBar()
    {
        const string path = "Assets/Prefabs/Card.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var bar = root.GetComponentsInChildren<Transform>(true).First(t => t.name == "Patience Bar");
            var view = new SerializedObject(root.GetComponent<CardView>());
            view.FindProperty("patienceBar").objectReferenceValue = bar.gameObject;
            view.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>A copy of the game-over Restart button, so it looks the same.</summary>
    static void AddToggle()
    {
        const string path = "Assets/Prefabs/UI/PauseOverlay.prefab";
        var gameOver = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/GameOverPanel.prefab");
        // The old game-over Restart button. The lose screen has since been rebuilt without it, and
        // the toggle it was copied into is already in the PauseOverlay prefab, so skip it then.
        var source = gameOver.GetComponentsInChildren<Button>(true).FirstOrDefault(b => b.name == "RestartButton");
        if (source == null) return;

        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var content = root.transform.Find("Content");
            var old = content.Find("Tutorial Toggle");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var toggle = Object.Instantiate(source.gameObject, content, false);
            toggle.name = "Tutorial Toggle";
            var button = toggle.GetComponent<Button>();
            var clicks = new SerializedObject(button);
            clicks.FindProperty("m_OnClick.m_PersistentCalls.m_Calls").arraySize = 0;
            clicks.ApplyModifiedPropertiesWithoutUndo();

            var label = toggle.GetComponentInChildren<TMP_Text>(true);
            label.text = "Tutorial: On";
            var view = toggle.AddComponent<TutorialToggleView>();
            var so = new SerializedObject(view);
            so.FindProperty("button").objectReferenceValue = button;
            so.FindProperty("label").objectReferenceValue = label;
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    static GameObject BuildPrefab()
    {
        var root = new GameObject("Tutorial");
        var view = root.AddComponent<TutorialView>();
        // Shows a player who hasn't matched the first pair that cards are dragged onto each other.
        root.AddComponent<DragHint>();

        var dimmer = new GameObject("Dimmer").AddComponent<SpriteRenderer>();
        dimmer.transform.SetParent(root.transform, false);
        dimmer.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Generated/CardSquare.png");
        dimmer.color = new Color(0.08f, 0.04f, 0.12f, 0f);
        dimmer.sortingOrder = 30000;
        dimmer.enabled = false;

        var canvasObject = new GameObject("Cupid Canvas", typeof(RectTransform));
        canvasObject.transform.SetParent(root.transform, false);
        var canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        var scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        // A soft white flash over everything as time stops.
        var flashRect = Rect("Freeze Flash", canvasObject.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        var flash = flashRect.gameObject.AddComponent<Image>();
        flash.color = new Color(1f, 0.96f, 1f, 0f);
        flash.raycastTarget = false;
        flash.enabled = false;

        // Cupid and his line own the left half of the screen; the cards go in the right half.
        var dialogue = Rect("Dialogue", canvasObject.transform, Vector2.zero, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        var group = dialogue.gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;
        // One column, a little in from the table's edge: Cupid centred, his line under him.
        const float column = 40f;
        var cupid = Image("Cupid", dialogue, "Assets/Art/Tutorial/Cupid.png", new Vector2(column, 175), new Vector2(440, 339));

        // No bubble: the line is written straight over the dimmed board, under Cupid, in Helvetica's
        // design with an outline and a shadow so it reads on anything.
        // Its top edge, just under Cupid, is where every line starts; it's written downwards.
        var lineRect = Rect("Line", dialogue, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1f), new Vector2(column, -20), new Vector2(800, 420));
        var text = lineRect.gameObject.AddComponent<TextMeshProUGUI>();
        text.spriteAsset = LineIcons();
        text.text = "Same color, same shape. True love!";
        text.color = new Color32(0xFF, 0xF6, 0xE8, 255);
        // Top: written downwards from under Cupid.
        text.alignment = TextAlignmentOptions.Top;
        text.enableAutoSizing = true;
        text.fontSizeMin = 28;
        text.fontSizeMax = 42;
        SetLineFont(text);
        text.textWrappingMode = TextWrappingModes.Normal;
        text.raycastTarget = false;
        dialogue.gameObject.SetActive(false);

        var so = new SerializedObject(view);
        so.FindProperty("dimmer").objectReferenceValue = dimmer;
        so.FindProperty("flash").objectReferenceValue = flash;
        so.FindProperty("dialogue").objectReferenceValue = group;
        so.FindProperty("cupid").objectReferenceValue = cupid;
        so.FindProperty("lineText").objectReferenceValue = text;
        so.FindProperty("perfectMatchIcon").objectReferenceValue = EffectPopup("Star Gain");
        so.FindProperty("partialMatchIcon").objectReferenceValue = EffectPopup("Money Gain");
        so.FindProperty("churnIcon").objectReferenceValue = EffectPopup("Star Loss");
        so.FindProperty("badMatchIcon").objectReferenceValue = EffectPopup("Cross");
        so.ApplyModifiedPropertiesWithoutUndo();

        var prefab = PrefabUtility.SaveAsPrefabAsset(root, TutorialPath);
        Object.DestroyImmediate(root);
        return prefab;
    }

    static RectTransform Rect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    static RectTransform Image(string name, Transform parent, string spritePath, Vector2 position, Vector2 size)
    {
        var rect = Rect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, size);
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
        image.preserveAspect = true;
        image.raycastTarget = false;
        return rect;
    }

    static string PlaceInScene(GameObject prefab)
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != ScenePath) return $"prefab built; open {ScenePath} to place it";
        // Replaced rather than kept: the rebuilt prefab's objects are new, so old overrides wouldn't match.
        foreach (var old in Object.FindObjectsByType<TutorialView>(FindObjectsInactive.Include))
            Object.DestroyImmediate(old.gameObject);
        PrefabUtility.InstantiatePrefab(prefab, scene);
        EditorSceneManager.SaveScene(scene);
        return "prefab built and placed in Game.unity";
    }
}

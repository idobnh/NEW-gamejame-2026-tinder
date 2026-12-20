using System.Collections.Generic;
using System.Linq;
using Jam.View;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Builds Mr. Love's tutorial into the Tutorial prefab, in place, so the instance in Game.unity keeps
/// its links: imports the tutorial art (AgentScripts/tutorial_art.py puts it in Assets/Art/Tutorial),
/// makes the sprite asset his lines write the game's star, bill, down arrow and heart with
/// ("Line Icons"), builds one page per moment (title, white panel, what's on it), Mr. Love, his line,
/// "Press anything to continue", the flying star or bill and its burst, and wires TutorialView. His
/// lines themselves are left alone (edit them on the prefab). Also makes sure the HUD pills can fade.
/// Positions are in canvas units (1920 x 1080, from the middle), as in the artists' reference screens.
/// Safe to re-run.
/// Run (after AgentScripts/BuildGameFont.cs): unity command script run --file AgentScripts/BuildTutorial.cs --entry BuildTutorial.All
/// </summary>
public static class BuildTutorial
{
    const string TutorialPath = "Assets/Prefabs/Systems/Tutorial.prefab";
    const string ScenePath = "Assets/Scenes/Game.unity";
    const string Art = "Assets/Art/Tutorial/";
    // The game's font, Bebas Neue: AgentScripts/BuildGameFont.cs makes it.
    const string FontPath = "Assets/Fonts/Bebas Neue SDF.asset";
    const string IconsSheetPath = Art + "Line Icons.png";
    const string IconsAssetPath = Art + "Line Icons.asset";
    // The art's own black.
    static readonly Color Ink = new Color32(0x1D, 0x1B, 0x1D, 255);
    static readonly Color Track = new Color32(0xC4, 0xC0, 0xC4, 255);

    // The art, as tutorial_art.py writes it, and the 9-slice border of each white panel (pixels).
    static readonly (string name, int border)[] ArtFiles =
    {
        ("Title Welcome", 0), ("Title Match", 0), ("Title Perfect Match", 0), ("Title Out Of Time", 0), ("Title Partial Match", 0), ("Title Patience", 0),
        ("Panel Wide", 64), ("Panel Tall", 90), ("Panel Small", 40), ("Panel Medium", 60), ("Panel Pill", 40),
        ("Tile Yellow Bar", 0), ("Tile Blue Bar", 0), ("Tile Pink Circle", 0), ("Tile Pink Diamond", 0), ("Tile Blue Diamond", 0),
        ("Tile Money", 0), ("Tile Star Lost", 0), ("Tile Star Gain", 0), ("Star Rating", 0), ("Sign Equals", 0), ("Sign Plus", 0), ("Or Divider", 0),
        ("Bar", 0), ("Heart", 0),
    };

    public static string All()
    {
        if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath) == null)
            return "Bebas Neue SDF is missing: run BuildGameFont.Run first";
        foreach (var (name, border) in ArtFiles)
            Import(Art + name + ".png", border);
        Import(Art + "Glyphs/Arrow Down.png", 0);
        var icons = LineIcons();
        AddPillFades();
        BuildPrefab(icons);
        return CleanScene();
    }

    /// <summary>A single sprite at 200 pixels a unit: shown at half its pixels on the 1920 x 1080 canvas (the art is drawn at 2x).</summary>
    static void Import(string path, int border)
    {
        AssetDatabase.ImportAsset(path);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 200f;
        importer.spriteBorder = Vector4.one * border;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = true;
        importer.maxTextureSize = 2048;
        importer.filterMode = FilterMode.Bilinear;
        importer.textureCompression = TextureImporterCompression.CompressedHQ;
        importer.SaveAndReimport();
    }

    static Sprite Sprite(string path) =>
        AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s => s.name == System.IO.Path.GetFileNameWithoutExtension(path) ? 0 : 1).First();

    static Sprite ArtSprite(string name) => Sprite(Art + name + ".png");

    /// <summary>
    /// What Mr. Love's lines write in place of emoji, by &lt;sprite name="..."&gt;: the game's star
    /// (star), its bill (money), a down arrow (down), a pink heart (heart) and the HUD's five empty
    /// stars (nostars), packed into one sheet as a TMP sprite asset. TMP draws a sprite as tall as
    /// the font's ascender (Bebas: 0.9 of its size, its capitals 0.7): each glyph's scale takes it to
    /// a share of the capitals' height, centred on them, and it ends with a small gap, not a share of
    /// its width (the five-star strip is wide).
    /// </summary>
    static TMP_SpriteAsset LineIcons()
    {
        const float Ascender = 0.9f, Capitals = 0.7f;
        // Name, file, height in capitals.
        var sources = new[]
        {
            ("star", "Assets/Art/Effects/Star.png", 1.25f), ("money", Art + "Dollar Bill.png", 1.15f),
            ("down", Art + "Glyphs/Arrow Down.png", 1.25f), ("heart", Art + "Heart.png", 1.25f),
            ("nostars", "Assets/Art/Hud/Stars Empty.png", 1f),
        };
        var textures = sources.Select(source =>
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            texture.LoadImage(System.IO.File.ReadAllBytes(source.Item2));
            return texture;
        }).ToArray();
        var sheet = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        // Big enough that nothing is scaled down (the five stars alone are 1143 wide).
        var rects = sheet.PackTextures(textures, 4, 2048);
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
            type.GetProperty("spriteGlyphTable").GetSetMethod(true).Invoke(asset, new object[] { new List<TMP_SpriteGlyph>() });
        if (asset.spriteCharacterTable == null)
            type.GetProperty("spriteCharacterTable").GetSetMethod(true).Invoke(asset, new object[] { new List<TMP_SpriteCharacter>() });
        asset.spriteSheet = sheetAsset;
        asset.spriteGlyphTable.Clear();
        asset.spriteCharacterTable.Clear();
        for (int i = 0; i < sources.Length; i++)
        {
            var r = rects[i];
            int x = Mathf.RoundToInt(r.x * sheet.width), y = Mathf.RoundToInt(r.y * sheet.height);
            int w = textures[i].width, h = textures[i].height;
            float height = sources[i].Item3 * Capitals;
            // Centred on the capitals: its top half its height above their middle.
            float top = (Capitals / 2f + height / 2f) / height * h;
            var glyph = new TMP_SpriteGlyph((uint)i, new UnityEngine.TextCore.GlyphMetrics(w, h, 0, top, w + h * 0.08f),
                new UnityEngine.TextCore.GlyphRect(x, y, w, h), height / Ascender, 0);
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

    static void BuildPrefab(TMP_SpriteAsset icons)
    {
        var root = PrefabUtility.LoadPrefabContents(TutorialPath);
        try
        {
            var view = root.GetComponent<TutorialView>();
            if (root.GetComponent<DragHint>() == null) root.AddComponent<DragHint>();
            var canvas = root.GetComponentInChildren<Canvas>(true);
            // Over the HUD, so the star and bill fly over the pills.
            canvas.sortingOrder = 10;

            var bars = BarColours();
            var so = new SerializedObject(view);

            // Pages, under Mr. Love so he stands in front of a panel's corner.
            var intro = Page(canvas.transform, "Intro Page");
            var welcome = Art_(intro, "Title Welcome", new Vector2(0f, 100f));
            var pill = Art_(intro, "Panel Pill", new Vector2(0f, -205f));
            var punchline = Text(Child(pill, "Punchline"), FontPath, 58f, TextAlignmentOptions.Center);
            Stretch(punchline.rectTransform, new Vector2(30f, 0f));
            punchline.spriteAsset = icons;
            Get<TextReveal>(punchline.rectTransform);
            SetPage(so, "introPage", intro, welcome);
            so.FindProperty("punchlinePill").objectReferenceValue = pill;
            so.FindProperty("punchlineText").objectReferenceValue = punchline;

            // MATCH: same shape AND same color, a tile and the same tile make "★ rating".
            var perfect = Page(canvas.transform, "Perfect Page");
            var matchTitle = Art_(perfect, "Title Perfect Match", new Vector2(0f, 220f), "Title Match");
            float matchTitleHeight = ArtSprite("Title Match").rect.height * 0.5f;
            var matchTitleSprite = ArtSprite("Title Perfect Match");
            matchTitle.sizeDelta = new Vector2(matchTitleHeight * matchTitleSprite.rect.width / matchTitleSprite.rect.height, matchTitleHeight);
            var wide = Art_(perfect, "Panel Wide", new Vector2(-255f, -38f));
            var rating = Art_(wide, "Tile Star Gain", new Vector2(176f, -31f), "Star Rating");
            float outcomeHeight = ArtSprite("Tile Blue Diamond").rect.height * 0.5f;
            var outcomeSprite = ArtSprite("Tile Star Gain");
            rating.sizeDelta = new Vector2(outcomeHeight * outcomeSprite.rect.width / outcomeSprite.rect.height, outcomeHeight);
            SetPage(so, "perfectPage", perfect, matchTitle, wide,
                Caption(wide, "Caption", "same shape  AND  same color", new Vector2(0f, 57f)),
                Art_(wide, "Tile Blue Diamond", new Vector2(-260f, -31f), "Tile A"),
                Art_(wide, "Sign Plus", new Vector2(-163f, -31f)),
                Art_(wide, "Tile Blue Diamond", new Vector2(-67f, -31f), "Tile B"),
                Art_(wide, "Sign Equals", new Vector2(21f, -31f)),
                rating);
            // The outcome tile's star, where the star that flies into the counter sets off.
            var starFrom = Child(rating, "Star");
            Place(starFrom, Vector2.zero, new Vector2(40f, 40f));
            so.FindProperty("starFrom").objectReferenceValue = starFrom;

            // OUT OF TIME: patience, a bar that drains, = a lost star.
            var outOfTime = Page(canvas.transform, "Out Of Time Page");
            var outTitle = Art_(outOfTime, "Title Out Of Time", new Vector2(0f, 240f));
            var small = Art_(outOfTime, "Panel Small", new Vector2(-125f, -26f));
            var fill = DrainingBar(small, "Bar", new Vector2(-70f, -18f), bars[0]);
            SetPage(so, "outOfTimePage", outOfTime, outTitle, small,
                Caption(small, "Caption", "patience", new Vector2(0f, 38f)),
                (RectTransform)fill.transform.parent);
            so.FindProperty("drainFill").objectReferenceValue = fill;
            SetArray(so.FindProperty("drainOutcome"),
                Art_(small, "Sign Equals", new Vector2(84f, -18f)),
                Art_(small, "Tile Star Lost", new Vector2(155f, -18f)));

            // PARTIAL MATCH: same color (pink ◆ + pink ● = money), or, same shape (blue ▮ + yellow ▮ = money).
            // Roomier than the reference: a smaller title, a wider panel, and smaller tiles further apart.
            var partial = Page(canvas.transform, "Partial Page");
            var partialTitle = Art_(partial, "Title Partial Match", new Vector2(0f, 318f), scale: 0.85f);
            var tall = Art_(partial, "Panel Tall", new Vector2(-300f, 5f));
            tall.sizeDelta = new Vector2(940f, 430f);
            const float tile = 0.85f, top = 92f, bottom = -92f;
            float[] x = { -258f, -133f, -8f, 117f, 250f };
            var money = Art_(tall, "Tile Money", new Vector2(x[4], top), "Money A", tile);
            var or = Art_(tall, "Or Divider", new Vector2(0f, 0f));
            var orText = Caption(or, "Or", "or", Vector2.zero);
            SetPage(so, "partialPage", partial, partialTitle, tall,
                Caption(tall, "Same Color", "same color", new Vector2(0f, 172f)),
                Art_(tall, "Tile Pink Diamond", new Vector2(x[0], top), null, tile),
                Art_(tall, "Sign Plus", new Vector2(x[1], top), "Plus A", tile),
                Art_(tall, "Tile Pink Circle", new Vector2(x[2], top), null, tile),
                Art_(tall, "Sign Equals", new Vector2(x[3], top), "Equals A", tile),
                money,
                or,
                Art_(tall, "Tile Blue Bar", new Vector2(x[0], bottom), null, tile),
                Art_(tall, "Sign Plus", new Vector2(x[1], bottom), "Plus B", tile),
                Art_(tall, "Tile Yellow Bar", new Vector2(x[2], bottom), null, tile),
                Art_(tall, "Sign Equals", new Vector2(x[3], bottom), "Equals B", tile),
                Art_(tall, "Tile Money", new Vector2(x[4], bottom), "Money B", tile),
                Caption(tall, "Same Shape", "same shape", new Vector2(0f, -172f)));
            // "or" sits in the divider's gap, on the panel's white.
            orText.sizeDelta = new Vector2(60f, 40f);
            so.FindProperty("moneyFrom").objectReferenceValue = money;

            // PATIENCE: patience, then green, orange and red bars.
            var patience = Page(canvas.transform, "Patience Page");
            var patienceTitle = Art_(patience, "Title Patience", new Vector2(0f, 225f));
            var medium = Art_(patience, "Panel Medium", new Vector2(-160f, -38f));
            // Each a grey track with its colour's fill: the fills drain together, each at its level's rate.
            var rows = new[]
            {
                DrainingBar(medium, "Green", new Vector2(0f, 33f), bars[0]),
                DrainingBar(medium, "Orange", new Vector2(0f, -25f), bars[1]),
                DrainingBar(medium, "Red", new Vector2(0f, -84f), bars[2]),
            };
            SetPage(so, "patiencePage", patience, patienceTitle, medium,
                Caption(medium, "Caption", "patience", new Vector2(0f, 92f)),
                (RectTransform)rows[0].transform.parent, (RectTransform)rows[1].transform.parent, (RectTransform)rows[2].transform.parent);
            SetArray(so.FindProperty("patienceRows"), rows);

            // Mr. Love and his lines, over the pages.
            var dialogue = canvas.transform.Find("Dialogue");
            var dialogueRect = (RectTransform)dialogue;
            dialogueRect.anchorMin = Vector2.zero;
            dialogueRect.anchorMax = Vector2.one;
            dialogueRect.offsetMin = dialogueRect.offsetMax = Vector2.zero;
            dialogue.SetAsLastSibling();
            var cupid = (RectTransform)dialogue.Find("Cupid");
            var cupidSize = cupid.GetComponent<Image>().sprite.rect.size;
            // Big beside WELCOME; at the bottom left everywhere else, as in the references.
            var cupidIntro = Spot(dialogue, "Cupid Intro Spot", new Vector2(-409f, 145f), cupidSize * (258f / cupidSize.y), new Vector2(0.5f, 0.5f));
            var cupidSpot = Spot(dialogue, "Cupid Spot", new Vector2(-735f, -320f), cupidSize * (210f / cupidSize.y), new Vector2(0.5f, 0.5f));
            // His lines: centred under WELCOME in two even rows (the box is narrower than the whole
            // line, so it is balanced over two), written downwards; beside him, a block from his right,
            // its middle level with his.
            var lineIntro = Spot(dialogue, "Line Intro Spot", new Vector2(0f, 15f), new Vector2(820f, 150f), new Vector2(0.5f, 1f));
            var lineSpot = Spot(dialogue, "Line Spot", new Vector2(-575f, -320f), new Vector2(1460f, 160f), new Vector2(0f, 0.5f));

            // Black capitals, big, as the references set him; the lines on the prefab stay as written.
            // Bebas is tall and narrow: at 62 its capitals stand 43 high, its rows a little closer
            // than the font's own spacing.
            var line = Child(dialogue, "Line");
            var lineText = Text(line, FontPath, 62f, TextAlignmentOptions.MidlineLeft);
            lineText.fontStyle = FontStyles.UpperCase;
            lineText.spriteAsset = icons;
            lineText.enableAutoSizing = true;
            lineText.fontSizeMin = 44;
            lineText.fontSizeMax = 62;
            lineText.lineSpacing = -15f;
            Get<TextReveal>(line);
            line.SetAsLastSibling();

            // "Press anything to continue": small, under his lines (TutorialView puts it there).
            var more = Child(dialogue, "Continue");
            more.sizeDelta = new Vector2(700f, 40f);
            var moreText = Text(more, FontPath, 28f, TextAlignmentOptions.TopLeft);
            moreText.text = "Press anything to continue";
            moreText.color = new Color(Ink.r, Ink.g, Ink.b, 0.8f);
            // Its letters hop in, then a small hop runs through them every couple of seconds while it waits.
            var reveal = new SerializedObject(Get<TextReveal>(more));
            reveal.FindProperty("repeatSeconds").floatValue = 1.8f;
            reveal.FindProperty("repeatStep").floatValue = 0.04f;
            reveal.FindProperty("repeatHeight").floatValue = 0.15f;
            reveal.ApplyModifiedPropertiesWithoutUndo();
            more.gameObject.SetActive(false);

            // The star or bill that flies into its counter, and the burst where it lands.
            var flyer = Child(canvas.transform, "Flyer");
            Place(flyer, Vector2.zero, new Vector2(64f, 64f));
            var flyerImage = Get<Image>(flyer);
            flyerImage.raycastTarget = false;
            flyerImage.preserveAspect = true;
            flyer.gameObject.SetActive(false);
            var burst = BuildBurst(canvas.transform);

            so.FindProperty("dialogue").objectReferenceValue = dialogue.GetComponent<CanvasGroup>();
            so.FindProperty("cupid").objectReferenceValue = cupid;
            so.FindProperty("cupidIntroSpot").objectReferenceValue = cupidIntro;
            so.FindProperty("cupidSpot").objectReferenceValue = cupidSpot;
            so.FindProperty("lineText").objectReferenceValue = lineText;
            so.FindProperty("lineIntroSpot").objectReferenceValue = lineIntro;
            so.FindProperty("lineSpot").objectReferenceValue = lineSpot;
            so.FindProperty("continueText").objectReferenceValue = moreText;
            so.FindProperty("flyer").objectReferenceValue = flyerImage;
            so.FindProperty("burst").objectReferenceValue = burst;
            so.FindProperty("starIcon").objectReferenceValue = Sprite("Assets/Art/Effects/Star.png");
            so.FindProperty("moneyIcon").objectReferenceValue = Sprite(Art + "Dollar Bill.png");
            so.FindProperty("flash").objectReferenceValue = canvas.transform.Find("Freeze Flash").GetComponent<Image>();
            // The cards on show: right of the panels, about as big as in the references.
            so.FindProperty("showAt").vector2Value = new Vector2(0.785f, 0.47f);
            so.FindProperty("showHeight").floatValue = 0.29f;
            so.FindProperty("showGap").floatValue = 0.05f;
            so.FindProperty("showWidth").floatValue = 0.36f;
            so.FindProperty("showTilt").floatValue = 6f;
            // The prompt close under his block of lines.
            so.FindProperty("continueGap").floatValue = 14f;
            so.ApplyModifiedPropertiesWithoutUndo();

            // The drag hint: almost at once on the first board, after a while on the partial one.
            var hint = new SerializedObject(root.GetComponent<DragHint>());
            hint.FindProperty("firstIdleSeconds").floatValue = 1.5f;
            hint.FindProperty("laterIdleSeconds").floatValue = 6f;
            hint.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, TutorialPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>The cards' patience colours, green, orange and red, from the Card prefab.</summary>
    static Color[] BarColours()
    {
        var card = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Card.prefab").GetComponent<CardView>();
        var so = new SerializedObject(card);
        return new[] { "patienceHigh", "patienceMid", "patienceLow" }.Select(name => so.FindProperty(name).colorValue).ToArray();
    }

    /// <summary>A page: everything on it fades together. Rebuilt from scratch each time.</summary>
    static RectTransform Page(Transform canvas, string name)
    {
        if (canvas.Find(name) is Transform old) Object.DestroyImmediate(old.gameObject);
        var page = Child(canvas, name);
        Stretch(page, Vector2.zero);
        Get<CanvasGroup>(page).blocksRaycasts = false;
        page.gameObject.SetActive(false);
        return page;
    }

    static void SetPage(SerializedObject view, string field, RectTransform page, params RectTransform[] pieces)
    {
        var property = view.FindProperty(field);
        property.FindPropertyRelative("root").objectReferenceValue = page.GetComponent<CanvasGroup>();
        SetArray(property.FindPropertyRelative("pieces"), pieces);
    }

    static void SetArray(SerializedProperty array, params Object[] items)
    {
        array.arraySize = items.Length;
        for (int i = 0; i < items.Length; i++)
            array.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
    }

    /// <summary>A piece of the artists' art at its own size (half its pixels) times scale, its middle here.</summary>
    static RectTransform Art_(RectTransform parent, string art, Vector2 position, string name = null, float scale = 1f)
    {
        var rect = Child(parent, name ?? art);
        var image = Get<Image>(rect);
        image.sprite = ArtSprite(art);
        image.type = image.sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
        image.raycastTarget = false;
        Place(rect, position, image.sprite.rect.size * (0.5f * scale));
        return rect;
    }

    /// <summary>A patience bar (the rounded bar, tinted), 224 x 26.</summary>
    static Image Bar(RectTransform parent, string name, Vector2 position, Color colour)
    {
        var rect = Art_(parent, "Bar", position, name);
        var image = rect.GetComponent<Image>();
        image.color = colour;
        return image;
    }

    /// <summary>A patience bar that can drain: a grey track and, in it, the colour's fill (returned), full.</summary>
    static Image DrainingBar(RectTransform parent, string name, Vector2 position, Color colour)
    {
        var track = Bar(parent, name, position, Track);
        var fill = Bar(track.rectTransform, "Fill", Vector2.zero, colour);
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillOrigin = (int)Image.OriginHorizontal.Left;
        fill.fillAmount = 1f;
        return fill;
    }

    /// <summary>A caption on a panel: black Bebas Neue.</summary>
    static RectTransform Caption(RectTransform parent, string name, string text, Vector2 position)
    {
        var rect = Child(parent, name);
        Place(rect, position, new Vector2(700f, 44f));
        var caption = Text(rect, FontPath, 34f, TextAlignmentOptions.Center);
        caption.text = text;
        caption.textWrappingMode = TextWrappingModes.NoWrap;
        return rect;
    }

    /// <summary>An empty rect that only marks where (and how big) something goes.</summary>
    static RectTransform Spot(Transform parent, string name, Vector2 position, Vector2 size, Vector2 pivot)
    {
        var rect = Child(parent, name);
        Place(rect, position, size);
        rect.pivot = pivot;
        return rect;
    }

    /// <summary>The burst where a star lands in (or leaves) its pill: a big star and six sparks round it.</summary>
    static RectTransform BuildBurst(Transform canvas)
    {
        if (canvas.Find("Star Burst") is Transform old) Object.DestroyImmediate(old.gameObject);
        var star = Sprite("Assets/Art/Effects/Star.png");
        var burst = Child(canvas, "Star Burst");
        Place(burst, Vector2.zero, new Vector2(60f, 60f));
        var image = Get<Image>(burst);
        image.sprite = star;
        image.preserveAspect = true;
        image.raycastTarget = false;
        for (int i = 0; i < 6; i++)
        {
            var spark = Child(burst, $"Spark {i + 1}");
            Place(spark, Vector2.zero, new Vector2(26f, 26f));
            var sparkImage = Get<Image>(spark);
            sparkImage.sprite = star;
            sparkImage.preserveAspect = true;
            sparkImage.raycastTarget = false;
        }
        burst.gameObject.SetActive(false);
        return burst;
    }

    /// <summary>Black text in the given font, plain (the font's own material: no outline, no shadow).</summary>
    static TextMeshProUGUI Text(RectTransform rect, string fontPath, float size, TextAlignmentOptions alignment)
    {
        var text = Get<TextMeshProUGUI>(rect);
        text.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(fontPath);
        text.fontSharedMaterial = text.font.material;
        text.color = Ink;
        // A real size, not the -99 a fresh text starts with: TMP would replace that, and the
        // auto-size range with it, with its defaults the first time the text wakes up.
        text.fontSize = size;
        text.enableAutoSizing = false;
        text.alignment = alignment;
        text.lineSpacing = 0;
        text.paragraphSpacing = 0;
        text.characterSpacing = 0;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.raycastTarget = false;
        return text;
    }

    static RectTransform Child(Transform parent, string name)
    {
        var existing = parent.Find(name);
        if (existing != null) return (RectTransform)existing;
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        return rect;
    }

    /// <summary>Anchored at the parent's middle, its own middle at position.</summary>
    static void Place(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        rect.localScale = Vector3.one;
    }

    /// <summary>Fills the parent, inset by margin on each side.</summary>
    static void Stretch(RectTransform rect, Vector2 margin)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = margin;
        rect.offsetMax = -margin;
    }

    static T Get<T>(Component on) where T : Component =>
        on.TryGetComponent<T>(out var component) ? component : on.gameObject.AddComponent<T>();

    /// <summary>A CanvasGroup on each TopBar pill, so the tutorial can hide and dim them.</summary>
    static void AddPillFades()
    {
        const string path = "Assets/Prefabs/UI/TopBar.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var view = new SerializedObject(root.GetComponent<TopBarView>());
            bool changed = false;
            foreach (var (pill, group) in new[] { ("starsPill", "starsGroup"), ("moneyPill", "moneyGroup") })
            {
                var rect = (RectTransform)view.FindProperty(pill).objectReferenceValue;
                var canvasGroup = rect.GetComponent<CanvasGroup>();
                if (canvasGroup != null && view.FindProperty(group).objectReferenceValue == canvasGroup) continue;
                if (canvasGroup == null) canvasGroup = rect.gameObject.AddComponent<CanvasGroup>();
                canvasGroup.blocksRaycasts = false;
                canvasGroup.interactable = false;
                view.FindProperty(group).objectReferenceValue = canvasGroup;
                changed = true;
            }
            if (!changed) return;
            view.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>
    /// Drops the scene's overrides that pointed at what was removed (Cupid's ladder's lines and
    /// pieces): the only change to Game.unity.
    /// </summary>
    static string CleanScene()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != ScenePath) return $"prefab built; open {ScenePath} to drop its unused overrides";
        var instances = Object.FindObjectsByType<TutorialView>(FindObjectsInactive.Include)
            .Select(view => PrefabUtility.GetOutermostPrefabInstanceRoot(view.gameObject))
            .Where(go => go != null).ToArray();
        if (instances.Length == 0) return "prefab built; no instance in the scene";
        PrefabUtility.RemoveUnusedOverrides(instances, InteractionMode.AutomatedAction);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return $"prefab built; {instances.Length} instance(s) in Game.unity cleaned";
    }
}

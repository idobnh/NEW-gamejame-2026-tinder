using Jam.View;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The lose screen, after the artists' reference (Assets/Art/Reference/Lose Screen.png): the white
/// card, a Cupid at each top corner, five stars, FIRED!, the time and money with the bests, and Main
/// Menu / Play Again. Rebuilds the GameOverPanel prefab's contents; touches no scene. Safe to re-run.
/// Positions are the reference's, scaled to a 1600-wide card on the 1920×1080 canvas.
/// </summary>
public static class BuildLoseScreen
{
    const string Art = "Assets/Art/Lose/";
    const string PrefabPath = "Assets/Prefabs/UI/GameOverPanel.prefab";
    // Helvetica's design, as in the reference (TeX Gyre Heros, GUST Font License, like Cupid's lines).
    const string SansSource = "Assets/Fonts/TeXGyreHeros-Regular.otf";
    const string SansName = "TeX Gyre Heros Regular SDF";
    const string Sans = "Assets/Fonts/" + SansName + ".asset";
    const string Numbers = "Assets/Fonts/Almoni Tzar Light SDF.asset";
    static readonly Color Ink = new(0.12f, 0.12f, 0.12f);
    static readonly Color Pink = new(0.949f, 0.663f, 0.878f);
    static readonly Vector2 CardSize = new(1600f, 757f);

    public static string Run()
    {
        Import(Art + "Panel.png", Vector4.zero);
        Import(Art + "Fired.png", Vector4.zero);
        Import(Art + "Button.png", new Vector4(60, 60, 60, 60));
        var sans = SansFont();
        var numbers = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Numbers);

        var root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            for (int i = root.transform.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(root.transform.GetChild(i).gameObject);
            // The root takes the clicks (to skip ahead, and so none reach the board) but draws nothing.
            var catcher = root.GetComponent<Image>();
            catcher.sprite = null;
            catcher.color = Color.clear;
            catcher.raycastTarget = true;

            var dim = Make("Dim", root.transform);
            Stretch(dim);
            var dimImage = dim.gameObject.AddComponent<Image>();
            dimImage.color = new Color(0f, 0f, 0f, 0.6f);
            dimImage.raycastTarget = false;
            var dimGroup = dim.gameObject.AddComponent<CanvasGroup>();
            dimGroup.blocksRaycasts = false;

            var card = Make("Card", root.transform, Vector2.zero, CardSize);
            var cardImage = card.gameObject.AddComponent<Image>();
            cardImage.sprite = Sprite("Panel");
            cardImage.raycastTarget = false;
            var cardGroup = card.gameObject.AddComponent<CanvasGroup>();

            var cupidSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Tutorial/Cupid.png");
            var cupids = new RectTransform[2];
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                var cupid = Make(i == 0 ? "Cupid Left" : "Cupid Right", card, new Vector2(side * 589f, 294f), new Vector2(360f, 277f));
                var image = cupid.gameObject.AddComponent<Image>();
                image.sprite = cupidSprite;
                image.raycastTarget = false;
                // The art faces right: the right one is mirrored to face the middle.
                cupid.localScale = new Vector3(-side, 1f, 1f);
                cupids[i] = cupid;
            }

            var starRow = Make("Stars", card, new Vector2(0f, 270f), new Vector2(310f, 60f));
            var stars = new RectTransform[5];
            for (int i = 0; i < 5; i++)
            {
                var slot = Make($"Star {i + 1}", starRow, new Vector2((i - 2) * 62f, 0f), new Vector2(58f, 56f));
                var empty = slot.gameObject.AddComponent<Image>();
                empty.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Effects/Star Empty.png");
                empty.raycastTarget = false;
                var gold = Make("Gold", slot);
                Stretch(gold);
                var goldImage = gold.gameObject.AddComponent<Image>();
                goldImage.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Effects/Star.png");
                goldImage.raycastTarget = false;
                stars[i] = gold;
            }

            var fired = Make("Fired", card, new Vector2(0f, 122f), new Vector2(369f, 160f));
            var firedImage = fired.gameObject.AddComponent<Image>();
            firedImage.sprite = Sprite("Fired");
            firedImage.preserveAspect = true;
            firedImage.raycastTarget = false;

            var subtitle = Make("Subtitle", card, new Vector2(0f, -8f), new Vector2(1100f, 50f));
            Text(subtitle, sans, "THE STARS ARE GONE, YOU'RE FIRED!", 34f, Ink);
            var subtitleGroup = subtitle.gameObject.AddComponent<CanvasGroup>();

            var stats = Make("Stats", card, Vector2.zero, Vector2.zero);
            var statsGroup = stats.gameObject.AddComponent<CanvasGroup>();
            var time = Column(stats, "Time", -160f, "TIME", "25:30", "Best 27:00", sans, numbers);
            var money = Column(stats, "Score", 160f, "SCORE", "400$", "Best 700$", sans, numbers);

            var mainMenu = PillButton(card, "Main Menu", new Vector2(-170f, -282f), "MAIN MENU", Color.white, sans);
            var playAgain = PillButton(card, "Play Again", new Vector2(170f, -282f), "PLAY AGAIN", Pink, sans);

            var view = root.GetComponent<GameOverView>();
            var so = new SerializedObject(view);
            so.FindProperty("dim").objectReferenceValue = dimGroup;
            so.FindProperty("card").objectReferenceValue = card;
            so.FindProperty("cardGroup").objectReferenceValue = cardGroup;
            SetArray(so.FindProperty("cupids"), cupids);
            SetArray(so.FindProperty("stars"), stars);
            so.FindProperty("fired").objectReferenceValue = fired;
            so.FindProperty("subtitle").objectReferenceValue = subtitleGroup;
            so.FindProperty("stats").objectReferenceValue = statsGroup;
            so.FindProperty("time").objectReferenceValue = time.value;
            so.FindProperty("timeBest").objectReferenceValue = time.best;
            so.FindProperty("money").objectReferenceValue = money.value;
            so.FindProperty("moneyBest").objectReferenceValue = money.best;
            so.FindProperty("mainMenu").objectReferenceValue = mainMenu;
            so.FindProperty("playAgain").objectReferenceValue = playAgain;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            return "built";
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    static TMP_FontAsset SansFont()
    {
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Sans);
        if (font != null) return font;
        var source = AssetDatabase.LoadAssetAtPath<Font>(SansSource);
        font = TMP_FontAsset.CreateFontAsset(source, 90, 9, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024, TMPro.AtlasPopulationMode.Dynamic);
        font.name = SansName;
        AssetDatabase.CreateAsset(font, Sans);
        font.atlasTextures[0].name = SansName + " Atlas";
        AssetDatabase.AddObjectToAsset(font.atlasTextures[0], font);
        font.material.name = SansName + " Material";
        AssetDatabase.AddObjectToAsset(font.material, font);
        var latin = "";
        for (char c = (char)0x20; c <= (char)0x7E; c++) latin += c;
        font.TryAddCharacters(latin + "\u2019");
        EditorUtility.SetDirty(font);
        AssetDatabase.SaveAssets();
        return font;
    }

    static (TMP_Text value, TMP_Text best) Column(RectTransform parent, string name, float x, string label,
        string value, string best, TMP_FontAsset sans, TMP_FontAsset numbers)
    {
        var column = Make(name, parent, new Vector2(x, 0f), Vector2.zero);
        Text(Make("Label", column, new Vector2(0f, -86f), new Vector2(300f, 36f)), sans, label, 28f, Ink);
        var valueText = Text(Make("Value", column, new Vector2(0f, -132f), new Vector2(300f, 64f)), numbers, value, 66f, Ink);
        var bestText = Text(Make("Best", column, new Vector2(0f, -177f), new Vector2(300f, 30f)), sans, best, 22f, Pink);
        return (valueText, bestText);
    }

    static Button PillButton(RectTransform parent, string name, Vector2 position, string label, Color fill, TMP_FontAsset font)
    {
        // The slot pops the button in; the button itself grows and squashes under the pointer.
        var slot = Make(name, parent, position, new Vector2(320f, 60f));
        var body = Make("Button", slot);
        Stretch(body);
        var image = body.gameObject.AddComponent<Image>();
        image.sprite = Sprite("Button");
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = 2f;
        image.color = fill;
        var button = body.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.None;
        var navigation = button.navigation;
        navigation.mode = Navigation.Mode.None;
        button.navigation = navigation;
        body.gameObject.AddComponent<CanvasGroup>();
        body.gameObject.AddComponent<ButtonFeel>();
        var text = Make("Label", body);
        Stretch(text);
        Text(text, font, label, 24f, Color.black).raycastTarget = false;
        return button;
    }

    static TMP_Text Text(RectTransform at, TMP_FontAsset font, string value, float size, Color color)
    {
        var text = at.gameObject.AddComponent<TextMeshProUGUI>();
        text.font = font;
        text.text = value;
        text.fontSize = size;
        text.color = color;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;
        return text;
    }

    static RectTransform Make(string name, Transform parent, Vector2 position = default, Vector2 size = default)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = LayerMask.NameToLayer("UI");
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    static void SetArray(SerializedProperty property, Object[] items)
    {
        property.arraySize = items.Length;
        for (int i = 0; i < items.Length; i++)
            property.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
    }

    static Sprite Sprite(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(Art + name + ".png");

    static void Import(string path, Vector4 border)
    {
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.maxTextureSize = 2048;
        importer.spriteBorder = border;
        importer.SaveAndReimport();
    }
}

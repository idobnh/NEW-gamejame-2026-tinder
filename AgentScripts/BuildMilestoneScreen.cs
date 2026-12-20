using Jam.View;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The milestone screen, after the artists' reference (Assets/Art/Reference/Milestone Screen.png):
/// the white card, a Cupid at each top corner, five gold stars, AWESOME, "YOU'VE MADE ME RICH", and
/// Main Menu / Make Me Even Richer. Builds the MilestonePanel prefab and nests it in the Hud prefab,
/// beside the game-over panel. Touches no scene. Safe to re-run.
/// Positions are the reference's, on a 1600-wide card on the 1920×1080 canvas.
/// </summary>
public static class BuildMilestoneScreen
{
    const string Art = "Assets/Art/Milestone/";
    const string PrefabPath = "Assets/Prefabs/UI/MilestonePanel.prefab";
    const string HudPath = "Assets/Prefabs/UI/Hud.prefab";
    // The game's font, Bebas Neue (AgentScripts/BuildGameFont.cs makes it).
    const string Sans = "Assets/Fonts/Bebas Neue SDF.asset";
    static readonly Vector2 CardSize = new(1600f, 671f);

    public static string Run()
    {
        foreach (var name in new[] { "Panel", "Awesome", "Made Me Rich", "Button Pink", "Button White" })
            Import(Art + name + ".png");
        BuildPanel();
        return NestInHud();
    }

    static void BuildPanel()
    {
        var root = new GameObject("MilestonePanel", typeof(RectTransform));
        try
        {
            root.layer = LayerMask.NameToLayer("UI");
            Stretch((RectTransform)root.transform);
            // Takes the clicks (to skip ahead, and so none reach the board) but draws nothing.
            var catcher = root.AddComponent<Image>();
            catcher.color = Color.clear;

            var dim = Make("Dim", root.transform);
            Stretch(dim);
            var dimImage = dim.gameObject.AddComponent<Image>();
            dimImage.color = new Color(0f, 0f, 0f, 0.6f);
            dimImage.raycastTarget = false;
            var dimGroup = dim.gameObject.AddComponent<CanvasGroup>();
            dimGroup.blocksRaycasts = false;

            var card = Make("Card", root.transform, Vector2.zero, CardSize);
            Picture(card, Sprite("Panel"));
            var cardGroup = card.gameObject.AddComponent<CanvasGroup>();

            var cupidSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Tutorial/Cupid.png");
            var cupids = new RectTransform[2];
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                var cupid = Make(i == 0 ? "Cupid Left" : "Cupid Right", card, new Vector2(side * 574f, 288f), new Vector2(410f, 316f));
                Picture(cupid, cupidSprite);
                // The art faces right: the right one is mirrored to face the middle.
                cupid.localScale = new Vector3(-side, 1f, 1f);
                cupids[i] = cupid;
            }

            var starRow = Make("Stars", card, new Vector2(0f, 257f), new Vector2(360f, 62f));
            var stars = new RectTransform[5];
            for (int i = 0; i < 5; i++)
            {
                var star = Make($"Star {i + 1}", starRow, new Vector2((i - 2) * 73f, 0f), new Vector2(62f, 60f));
                Picture(star, AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Effects/Star.png"));
                stars[i] = star;
            }

            var headline = Make("Awesome", card, new Vector2(0f, 41f), new Vector2(750f, 183f));
            Picture(headline, Sprite("Awesome")).preserveAspect = true;

            var subtitle = Make("Made Me Rich", card, new Vector2(0f, -99f), new Vector2(437f, 30f));
            Picture(subtitle, Sprite("Made Me Rich")).preserveAspect = true;
            var subtitleGroup = subtitle.gameObject.AddComponent<CanvasGroup>();

            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Sans);
            var mainMenu = PillButton(card, "Main Menu", new Vector2(-193f, -221f), "MAIN MENU", Sprite("Button White"), font);
            var keepGoing = PillButton(card, "Make Me Even Richer", new Vector2(194f, -221f), "MAKE ME EVEN RICHER", Sprite("Button Pink"), font);

            var view = root.AddComponent<MilestoneView>();
            var so = new SerializedObject(view);
            so.FindProperty("dim").objectReferenceValue = dimGroup;
            so.FindProperty("card").objectReferenceValue = card;
            so.FindProperty("cardGroup").objectReferenceValue = cardGroup;
            SetArray(so.FindProperty("cupids"), cupids);
            SetArray(so.FindProperty("stars"), stars);
            so.FindProperty("headline").objectReferenceValue = headline;
            so.FindProperty("subtitle").objectReferenceValue = subtitleGroup;
            so.FindProperty("mainMenu").objectReferenceValue = mainMenu;
            so.FindProperty("keepGoing").objectReferenceValue = keepGoing;
            so.ApplyModifiedPropertiesWithoutUndo();

            root.SetActive(false);
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    /// <summary>An instance in the Hud prefab, just after the game-over panel, and HudView pointed at it.</summary>
    static string NestInHud()
    {
        var hud = PrefabUtility.LoadPrefabContents(HudPath);
        try
        {
            var view = hud.GetComponent<HudView>();
            var so = new SerializedObject(view);
            var gameOver = (GameOverView)so.FindProperty("gameOver").objectReferenceValue;
            var parent = gameOver.transform.parent;
            var old = parent.Find("MilestonePanel");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var panel = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath), parent);
            panel.transform.SetSiblingIndex(gameOver.transform.GetSiblingIndex() + 1);
            panel.SetActive(false);
            so.FindProperty("milestone").objectReferenceValue = panel.GetComponent<MilestoneView>();
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(hud, HudPath);
            return $"nested under {parent.name} at {panel.transform.GetSiblingIndex()}";
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(hud);
        }
    }

    static Button PillButton(RectTransform parent, string name, Vector2 position, string label, Sprite art, TMP_FontAsset font)
    {
        // The slot pops the button in; the button itself grows and squashes under the pointer.
        var slot = Make(name, parent, position, new Vector2(370f, 68f));
        var body = Make("Button", slot);
        Stretch(body);
        var image = Picture(body, art);
        image.raycastTarget = true;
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
        var tmp = text.gameObject.AddComponent<TextMeshProUGUI>();
        tmp.font = font;
        tmp.text = label;
        tmp.fontSize = 31f;
        tmp.color = Color.black;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.raycastTarget = false;
        return button;
    }

    static Image Picture(RectTransform at, Sprite sprite)
    {
        var image = at.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.raycastTarget = false;
        return image;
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

    static void Import(string path)
    {
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.maxTextureSize = 2048;
        importer.SaveAndReimport();
    }
}

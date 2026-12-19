using System.Linq;
using Jam.View;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Builds the wordless tutorial ("Cupid's ladder") into the Tutorial prefab, in place, so the instance
/// in Game.unity keeps its links: imports the pictogram glyphs (AgentScripts/tutorial_glyphs.py) and
/// Cupid's hand, adds Cupid's speech bubble, his pointing hand, the tapping hand and the equation
/// (MatchPictogram) and wires TutorialView. Removes what the old, written tutorial had (the line of
/// text and its scripts). Also makes sure the Card prefab links its patience bar and the HUD pills can
/// fade. Safe to re-run.
/// Run: unity command script run --file AgentScripts/BuildTutorial.cs --entry BuildTutorial.All
/// </summary>
public static class BuildTutorial
{
    const string TutorialPath = "Assets/Prefabs/Systems/Tutorial.prefab";
    const string ScenePath = "Assets/Scenes/Game.unity";
    const string Glyphs = "Assets/Art/Tutorial/Glyphs/";
    const string HandPath = "Assets/Art/Tutorial/Cupid Hand.png";
    // Above the tutorial's dimmer (30000) and the cards on show (31000 and up).
    const int PictogramOrder = 32000;

    public static string All()
    {
        foreach (var name in new[] { "Equals", "Not Equal", "Almost Equal", "Check", "Cross Mark", "Arrow Down", "Chevron Down", "Card Frame", "Card Window", "Broken Bar", "Tap Ring" })
            Import(Glyphs + name + ".png", 256, 256f);
        Import(HandPath, 256, 256f, point: true);
        LinkPatienceBar();
        AddPillFades();
        BuildPrefab();
        return CleanScene();
    }

    static void Import(string path, int maxSize, float pixelsPerUnit, bool point = false)
    {
        AssetDatabase.ImportAsset(path);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = pixelsPerUnit;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.maxTextureSize = maxSize;
        importer.filterMode = point ? FilterMode.Point : FilterMode.Bilinear;
        importer.textureCompression = point ? TextureImporterCompression.Uncompressed : TextureImporterCompression.Compressed;
        importer.SaveAndReimport();
    }

    static Sprite Sprite(string path) =>
        AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s => s.name == System.IO.Path.GetFileNameWithoutExtension(path) ? 0 : 1).First();

    static void BuildPrefab()
    {
        var root = PrefabUtility.LoadPrefabContents(TutorialPath);
        try
        {
            // What the written tutorial needed: the line and the text effect on it.
            foreach (var t in root.GetComponentsInChildren<Transform>(true).Where(t => t.name == "Line").ToArray())
                Object.DestroyImmediate(t.gameObject);
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);

            var view = root.GetComponent<TutorialView>();
            if (root.GetComponent<DragHint>() == null) root.AddComponent<DragHint>();
            var canvas = root.GetComponentInChildren<Canvas>(true);
            // Over the HUD, so Cupid's hand can point at its pills.
            canvas.sortingOrder = 10;
            var dialogue = canvas.transform.Find("Dialogue");
            var cupid = (RectTransform)dialogue.Find("Cupid");
            // A little lower than the written tutorial had him, so his bubble clears the HUD pills.
            cupid.anchoredPosition = new Vector2(cupid.anchoredPosition.x, 130f);

            // Cupid's speech bubble, up and to his right, its tail towards him, with his reaction in it.
            var bubble = Child(dialogue, "Bubble");
            Place(bubble, new Vector2(0.5f, 0.5f), new Vector2(cupid.anchoredPosition.x + 215f, cupid.anchoredPosition.y + 175f), new Vector2(230f, 153f));
            var bubbleImage = Get<Image>(bubble);
            bubbleImage.sprite = Sprite("Assets/Art/Chat/Bubble White.png");
            bubbleImage.preserveAspect = true;
            bubbleImage.raycastTarget = false;
            var icon = Child(bubble, "Icon");
            Place(icon, new Vector2(0.5f, 0.5f), new Vector2(6f, 10f), new Vector2(104f, 104f));
            var iconImage = Get<Image>(icon);
            iconImage.preserveAspect = true;
            iconImage.raycastTarget = false;
            bubble.SetAsLastSibling();

            // His hand that points at the pills during the introduction: the frog-hand cursor, big.
            var pointer = Child(canvas.transform, "Cupid Hand");
            var hand = Sprite(HandPath);
            Place(pointer, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(128f, 128f));
            // Pivot at the fingertip (the cursor's hotspot, 15, 17 of 64).
            pointer.pivot = new Vector2(15f / 64f, 1f - 17f / 64f);
            var pointerImage = Get<Image>(pointer);
            pointerImage.sprite = hand;
            pointerImage.raycastTarget = false;
            Get<CanvasGroup>(pointer).blocksRaycasts = false;
            pointer.gameObject.SetActive(false);

            // The tapping hand: a click moves on. It taps the empty table low on the left, under
            // Cupid and clear of the cards and the equation, so it isn't taken for "tap this".
            var tap = Child(canvas.transform, "Tap Hint");
            tap.anchorMin = tap.anchorMax = new Vector2(0.25f, 0.27f);
            tap.pivot = new Vector2(15f / 64f, 1f - 17f / 64f);
            tap.anchoredPosition = Vector2.zero;
            tap.sizeDelta = new Vector2(180f, 180f);
            var tapImage = Get<Image>(tap);
            tapImage.sprite = hand;
            tapImage.raycastTarget = false;
            Get<CanvasGroup>(tap).blocksRaycasts = false;
            // The ring that ripples out from under the fingertip, behind the hand.
            var ring = Child(tap, "Ring");
            ring.anchorMin = ring.anchorMax = tap.pivot;
            ring.pivot = new Vector2(0.5f, 0.5f);
            ring.anchoredPosition = Vector2.zero;
            ring.sizeDelta = new Vector2(110f, 110f);
            ring.SetAsFirstSibling();
            var ringImage = Get<Image>(ring);
            ringImage.sprite = Sprite(Glyphs + "Tap Ring.png");
            ringImage.color = new Color(1f, 1f, 1f, 0.9f);
            ringImage.raycastTarget = false;
            tap.gameObject.SetActive(false);

            var pictogram = BuildPictogram(root.transform);
            var burst = BuildBurst(canvas.transform);

            var so = new SerializedObject(view);
            so.FindProperty("pictogram").objectReferenceValue = pictogram;
            so.FindProperty("bubble").objectReferenceValue = bubble;
            so.FindProperty("bubbleIcon").objectReferenceValue = iconImage;
            so.FindProperty("pointer").objectReferenceValue = pointer;
            so.FindProperty("tapHint").objectReferenceValue = tap;
            so.FindProperty("tapRing").objectReferenceValue = ringImage;
            so.FindProperty("perfectReaction").objectReferenceValue = Sprite("Assets/Art/Chat/Emoji/Heart Eyes.png");
            so.FindProperty("partialReaction").objectReferenceValue = Sprite("Assets/Art/Chat/Emoji/Thumbs Up.png");
            so.FindProperty("badReaction").objectReferenceValue = Sprite("Assets/Art/Chat/Emoji/Hands Over Face.png");
            so.FindProperty("walkOutReaction").objectReferenceValue = Sprite("Assets/Art/Chat/Emoji/Angry.png");
            so.FindProperty("doomReaction").objectReferenceValue = Sprite("Assets/Art/Chat/Emoji/Skull.png");
            so.FindProperty("burst").objectReferenceValue = burst;
            so.FindProperty("starIcon").objectReferenceValue = Sprite("Assets/Art/Effects/Star.png");
            so.FindProperty("moneyIcon").objectReferenceValue = Sprite("Assets/Art/Tutorial/Dollar Bill.png");
            // The cards on show sit higher and smaller than the written tutorial had them, with room
            // between them for the signs and under them for the equation.
            so.FindProperty("showAt").vector2Value = new Vector2(0.75f, 0.66f);
            so.FindProperty("showHeight").floatValue = 0.32f;
            so.FindProperty("showGap").floatValue = 0.17f;
            so.FindProperty("showWidth").floatValue = 0.46f;
            so.FindProperty("continueDelay").floatValue = 0.6f;
            so.FindProperty("dialogueInSeconds").floatValue = 0.35f;
            so.FindProperty("hopSeconds").floatValue = 0.45f;
            so.FindProperty("tapHintAfter").floatValue = 1.2f;
            so.FindProperty("multiShapeHoldSeconds").floatValue = 1.6f;
            so.FindProperty("refillSeconds").floatValue = 0.6f;
            so.FindProperty("refillHoldSeconds").floatValue = 0.7f;
            so.FindProperty("levelDropSeconds").floatValue = 0.45f;
            so.FindProperty("chevronShare").floatValue = 0.16f;
            so.ApplyModifiedPropertiesWithoutUndo();

            // The drag hint: almost at once on the first board, after a while on the later ones.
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

    /// <summary>The equation's pieces: world-space sprites, each set up by MatchPictogram when shown.</summary>
    static MatchPictogram BuildPictogram(Transform parent)
    {
        var old = parent.Find("Pictogram");
        if (old != null) Object.DestroyImmediate(old.gameObject);
        var holder = new GameObject("Pictogram");
        holder.transform.SetParent(parent, false);
        var pictogram = holder.AddComponent<MatchPictogram>();
        var frame = Sprite(Glyphs + "Card Frame.png");
        var window = Sprite(Glyphs + "Card Window.png");

        SpriteRenderer Piece(string name, Sprite sprite = null, Transform under = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(under != null ? under : holder.transform, false);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = PictogramOrder;
            renderer.enabled = false;
            return renderer;
        }

        Transform Row(string name)
        {
            var row = new GameObject(name).transform;
            row.SetParent(holder.transform, false);
            return row;
        }

        var colourRow = Row("Colour Row");
        var shapeRow = Row("Shape Row");
        var traitSprite = Sprite("Assets/Art/Cards/Traits/Circle.png");
        var so = new SerializedObject(pictogram);
        // A little card under each card: its frame, and over it its window in the card's colour.
        so.FindProperty("colourFrameA").objectReferenceValue = Piece("Card A", frame, colourRow);
        var windowA = Piece("Colour A", window, colourRow);
        windowA.sortingOrder = PictogramOrder + 1;
        so.FindProperty("colourA").objectReferenceValue = windowA;
        so.FindProperty("colourSign").objectReferenceValue = Piece("Sign", null, colourRow);
        so.FindProperty("colourFrameB").objectReferenceValue = Piece("Card B", frame, colourRow);
        var windowB = Piece("Colour B", window, colourRow);
        windowB.sortingOrder = PictogramOrder + 1;
        so.FindProperty("colourB").objectReferenceValue = windowB;
        so.FindProperty("colourMark").objectReferenceValue = Piece("Mark", null, colourRow);
        var a = so.FindProperty("shapesA");
        var b = so.FindProperty("shapesB");
        a.arraySize = b.arraySize = 3;
        for (int i = 0; i < 3; i++)
        {
            a.GetArrayElementAtIndex(i).objectReferenceValue = Piece($"Shape A{i + 1}", traitSprite, shapeRow);
            b.GetArrayElementAtIndex(i).objectReferenceValue = Piece($"Shape B{i + 1}", traitSprite, shapeRow);
        }
        so.FindProperty("shapeSign").objectReferenceValue = Piece("Sign", null, shapeRow);
        so.FindProperty("shapeMark").objectReferenceValue = Piece("Mark", null, shapeRow);
        so.FindProperty("arrow").objectReferenceValue = Piece("Arrow", Sprite(Glyphs + "Arrow Down.png"));
        var outcome = Piece("Outcome");
        outcome.sortingOrder = PictogramOrder + 1;
        so.FindProperty("outcome").objectReferenceValue = outcome;
        var badPiece = Piece("Bad Piece", Sprite(Glyphs + "Broken Bar.png"));
        badPiece.sortingOrder = PictogramOrder + 1;
        so.FindProperty("badPiece").objectReferenceValue = badPiece;
        so.FindProperty("brokenBar").objectReferenceValue = badPiece.sprite;
        var chevrons = so.FindProperty("chevrons");
        chevrons.arraySize = 2;
        for (int i = 0; i < 2; i++)
            chevrons.GetArrayElementAtIndex(i).objectReferenceValue = Piece($"Chevron {i + 1}", Sprite(Glyphs + "Chevron Down.png"));

        so.FindProperty("equalsSprite").objectReferenceValue = Sprite(Glyphs + "Equals.png");
        so.FindProperty("notEqualSprite").objectReferenceValue = Sprite(Glyphs + "Not Equal.png");
        so.FindProperty("almostEqualSprite").objectReferenceValue = Sprite(Glyphs + "Almost Equal.png");
        so.FindProperty("checkSprite").objectReferenceValue = Sprite(Glyphs + "Check.png");
        so.FindProperty("crossMarkSprite").objectReferenceValue = Sprite(Glyphs + "Cross Mark.png");
        so.FindProperty("starGain").objectReferenceValue = Sprite("Assets/Art/Effects/Star Gain.png");
        so.FindProperty("moneyGain").objectReferenceValue = Sprite("Assets/Art/Effects/Money Gain.png");
        so.FindProperty("badCross").objectReferenceValue = Sprite("Assets/Art/Generated/Cross.png");
        so.FindProperty("starLoss").objectReferenceValue = Sprite("Assets/Art/Effects/Star Loss.png");
        so.FindProperty("star").objectReferenceValue = Sprite("Assets/Art/Effects/Star.png");
        so.ApplyModifiedPropertiesWithoutUndo();
        return pictogram;
    }

    /// <summary>The burst where a star lands in (or leaves) its pill: a big star and six sparks round it.</summary>
    static RectTransform BuildBurst(Transform canvas)
    {
        var old = canvas.Find("Star Burst");
        if (old != null) Object.DestroyImmediate(old.gameObject);
        var star = Sprite("Assets/Art/Effects/Star.png");
        var burst = Child(canvas, "Star Burst");
        Place(burst, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(60f, 60f));
        var image = Get<Image>(burst);
        image.sprite = star;
        image.preserveAspect = true;
        image.raycastTarget = false;
        for (int i = 0; i < 6; i++)
        {
            var spark = Child(burst, $"Spark {i + 1}");
            Place(spark, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(26f, 26f));
            var sparkImage = Get<Image>(spark);
            sparkImage.sprite = star;
            sparkImage.preserveAspect = true;
            sparkImage.raycastTarget = false;
        }
        burst.gameObject.SetActive(false);
        return burst;
    }

    static RectTransform Child(Transform parent, string name)
    {
        var existing = parent.Find(name);
        if (existing != null) return (RectTransform)existing;
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        return rect;
    }

    static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    static T Get<T>(Component on) where T : Component =>
        on.TryGetComponent<T>(out var component) ? component : on.gameObject.AddComponent<T>();

    /// <summary>The Card prefab's patience bar, which the tutorial hides on its first board.</summary>
    static void LinkPatienceBar()
    {
        const string path = "Assets/Prefabs/Card.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var bar = root.GetComponentsInChildren<Transform>(true).First(t => t.name == "Patience Bar");
            var view = new SerializedObject(root.GetComponent<CardView>());
            if (view.FindProperty("patienceBar").objectReferenceValue == bar.gameObject) return;
            view.FindProperty("patienceBar").objectReferenceValue = bar.gameObject;
            view.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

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
    /// Drops the scene's overrides that pointed at the removed text (its reveal style): the only
    /// change to Game.unity.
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

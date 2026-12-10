using System.Linq;
using Jam.View;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// One-off builder: imports the match-effect art and builds the Star Gain, Star Loss, Money Gain
/// and Chat Bubble prefabs, wires them into the Effects prefab, and adds the Locked Tint to the
/// Card prefab. Re-running overwrites the effect prefabs and reuses the Locked Tint.
/// </summary>
public static class BuildMatchEffects
{
    const string Art = "Assets/Art/";
    const string Prefabs = "Assets/Prefabs/Effects/";
    static readonly Color Gain = new Color32(0x5D, 0xAA, 0x7E, 255);   // the HUD money green
    static readonly Color Loss = new Color32(0xCC, 0x39, 0x32, 255);   // the artists' low-patience red

    public static string All()
    {
        Import(Art + "Effects/Star.png", 260);
        Import(Art + "Effects/Star Empty.png", 260);
        Import(Art + "Effects/Money.png", 300);
        // Sized so three fit one under another beside a card (about 0.95 x 0.63 units).
        Import(Art + "Chat/Bubble White.png", 330);
        Import(Art + "Chat/Bubble Green.png", 330);
        var emojiPaths = AssetDatabase.FindAssets("t:Texture2D", new[] { Art + "Chat/Emoji" })
            .Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p).ToArray();
        foreach (var path in emojiPaths) Import(path, 1700);

        var starGain = IconPopup("Star Gain", Art + "Effects/Star.png", "+", Gain);
        var starLoss = IconPopup("Star Loss", Art + "Effects/Star Empty.png", "−", Loss);
        var moneyGain = IconPopup("Money Gain", Art + "Effects/Money.png", "+", Gain);
        var emojis = emojiPaths.Select(Load).ToArray();
        // Each bubble's emoji sits over the round part, clear of the tail.
        var left = Bubble("Chat Bubble Left", Art + "Chat/Bubble White.png", emojis, new Vector2(0.045f, 0.04f));
        var right = Bubble("Chat Bubble Right", Art + "Chat/Bubble Green.png", emojis, new Vector2(-0.045f, 0.04f));

        var root = PrefabUtility.LoadPrefabContents(Prefabs + "Effects.prefab");
        try
        {
            var effects = new SerializedObject(root.GetComponent<CardEffects>());
            effects.FindProperty("starGainPrefab").objectReferenceValue = starGain;
            effects.FindProperty("starLossPrefab").objectReferenceValue = starLoss;
            effects.FindProperty("moneyGainPrefab").objectReferenceValue = moneyGain;
            effects.FindProperty("leftSpeakerBubble").objectReferenceValue = left;
            effects.FindProperty("rightSpeakerBubble").objectReferenceValue = right;
            effects.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, Prefabs + "Effects.prefab");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        LockedTint();
        return $"built 5 prefabs, {emojis.Length} emoji, card locked tint";
    }

    /// <summary>A grey film the shape of the card, over everything on it, for CardView to fade in.</summary>
    static void LockedTint()
    {
        const string path = "Assets/Prefabs/Card.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var view = root.GetComponent<CardView>();
            var background = root.GetComponentsInChildren<SpriteRenderer>(true).First(r => r.name == "Background");
            var existing = background.transform.parent.Find("Locked Tint");
            var tint = existing != null ? existing.GetComponent<SpriteRenderer>() : new GameObject("Locked Tint").AddComponent<SpriteRenderer>();
            tint.transform.SetParent(background.transform.parent, false);
            tint.transform.SetAsLastSibling();
            tint.transform.localPosition = background.transform.localPosition;
            tint.transform.localScale = background.transform.localScale;
            tint.sprite = background.sprite;
            tint.drawMode = background.drawMode;
            tint.size = background.size;
            tint.sharedMaterial = background.sharedMaterial;
            tint.sortingOrder = 20;
            tint.color = new Color(0.42f, 0.42f, 0.46f, 0f);
            tint.enabled = false;

            var so = new SerializedObject(view);
            so.FindProperty("lockedTint").objectReferenceValue = tint;
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    static void Import(string path, float pixelsPerUnit)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = pixelsPerUnit;
        importer.alphaIsTransparency = true;
        // Effects shrink with the cards as the board grows.
        importer.mipmapEnabled = true;
        importer.SaveAndReimport();
    }

    static Sprite Load(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path);

    /// <summary>A sign ("+" or "−") beside an icon, popping up and floating away together.</summary>
    static Popup IconPopup(string name, string iconPath, string sign, Color signColour)
    {
        var root = new GameObject(name);
        root.AddComponent<SortingGroup>().sortingOrder = short.MaxValue;

        var icon = new GameObject("Icon").AddComponent<SpriteRenderer>();
        icon.transform.SetParent(root.transform, false);
        icon.sprite = Load(iconPath);
        icon.transform.localPosition = new Vector3(0.2f, 0f, 0f);

        var text = new GameObject("Sign").AddComponent<TextMeshPro>();
        text.transform.SetParent(root.transform, false);
        text.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/Kartiv-Black SDF.asset");
        text.fontSharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Fonts/Kartiv-Black SDF Money.mat");
        text.text = sign;
        text.fontSize = 8f;
        text.color = signColour;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.rectTransform.sizeDelta = new Vector2(1f, 1f);
        text.transform.localPosition = new Vector3(-0.32f, 0.04f, 0f);
        text.sortingOrder = 1;

        var popup = root.AddComponent<Popup>();
        var so = new SerializedObject(popup);
        so.FindProperty("sprite").objectReferenceValue = icon;
        so.FindProperty("text").objectReferenceValue = text;
        so.FindProperty("lifetime").floatValue = 0.9f;
        so.FindProperty("rise").floatValue = 0.8f;
        so.ApplyModifiedPropertiesWithoutUndo();

        return Save(root, name).GetComponent<Popup>();
    }

    static ChatBubble Bubble(string name, string bubblePath, Sprite[] emojis, Vector2 emojiOffset)
    {
        var root = new GameObject(name);
        root.AddComponent<SortingGroup>().sortingOrder = short.MaxValue;

        var bubble = new GameObject("Bubble").AddComponent<SpriteRenderer>();
        bubble.transform.SetParent(root.transform, false);
        bubble.sprite = Load(bubblePath);

        var emoji = new GameObject("Emoji").AddComponent<SpriteRenderer>();
        emoji.transform.SetParent(root.transform, false);
        emoji.sprite = emojis.FirstOrDefault();
        emoji.sortingOrder = 1;
        emoji.transform.localPosition = emojiOffset;

        var chat = root.AddComponent<ChatBubble>();
        var so = new SerializedObject(chat);
        so.FindProperty("emoji").objectReferenceValue = emoji;
        var list = so.FindProperty("emojis");
        list.arraySize = emojis.Length;
        for (int i = 0; i < emojis.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = emojis[i];
        so.ApplyModifiedPropertiesWithoutUndo();

        return Save(root, name).GetComponent<ChatBubble>();
    }

    static GameObject Save(GameObject root, string name)
    {
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, Prefabs + name + ".prefab");
        Object.DestroyImmediate(root);
        return prefab;
    }
}

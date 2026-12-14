using Jam.View;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The start screen's guy with his hand as its own piece, so he can swipe right on his phone when
/// the player clicks (StartScreenView → Swipe). The artists' body without the hand (start/Asset 82,
/// cropped to the drawing: Art/Start/Start Body.png) replaces Start Character.png, at the same
/// scale, left edge and bottom; the hand with its sleeve (start/Asset 80: Start Hand.png) is a child
/// of it, its pivot at the fingertip. The hand's pose was fitted to the old art (same angle, 8%
/// bigger), then turned 10 degrees clockwise about the fingertip and slid a little down the arm,
/// so the sleeve's cut end is below the screen and the fingertip rests on the phone's screen.
/// StartScreen prefab only. Safe to re-run.
/// </summary>
public static class BuildStartHand
{
    const string BodyPath = "Assets/Art/Start/Start Body.png";
    const string HandPath = "Assets/Art/Start/Start Hand.png";
    const string PrefabPath = "Assets/Prefabs/UI/StartScreen.prefab";

    // In the body art's pixels (3982×3581, from its top-left): where the fingertip rests.
    static readonly Vector2 FingertipOnBody = new(1739f, 3411f);
    // In the hand art's pixels (2531×1027, from its top-left): the fingertip.
    static readonly Vector2 FingertipOnHand = new(88.9f, 908.3f);
    const float HandScale = 1.08f;   // hand art pixels to body art pixels
    const float HandTurn = -10f;     // degrees, clockwise
    // The art's own sizes: the imported textures are capped at 2048, so the sprites are smaller.
    static readonly Vector2 BodyArt = new(3982f, 3581f);
    static readonly Vector2 HandArt = new(2531f, 1027f);
    // The old art's layout on the prefab (Start Character.png, 3707 px wide, shown 884 wide with its
    // left edge at -409): the body keeps that scale and left edge.
    const float Scale = 884f / 3707f;
    const float LeftEdge = 33f - 884f / 2f;

    public static string Run()
    {
        Import(BodyPath);
        Import(HandPath);
        var body = AssetDatabase.LoadAssetAtPath<Sprite>(BodyPath);
        var handSprite = AssetDatabase.LoadAssetAtPath<Sprite>(HandPath);

        var root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            var view = root.GetComponent<StartScreenView>();
            var so = new SerializedObject(view);
            var character = (RectTransform)so.FindProperty("character").objectReferenceValue;
            var image = character.GetComponent<Image>();

            // Same scale and left edge as the art it replaces; the new body is wider on the right.
            var size = BodyArt * Scale;
            image.sprite = body;
            character.sizeDelta = size;
            character.anchoredPosition = new Vector2(LeftEdge + character.pivot.x * size.x, character.anchoredPosition.y);

            var hand = character.Find("Hand") as RectTransform;
            if (hand == null)
            {
                hand = new GameObject("Hand", typeof(RectTransform)).GetComponent<RectTransform>();
                hand.gameObject.layer = character.gameObject.layer;
                hand.SetParent(character, false);
                hand.gameObject.AddComponent<Image>();
            }
            var handImage = hand.GetComponent<Image>();
            handImage.sprite = handSprite;
            handImage.raycastTarget = false;
            var point = new Vector2(FingertipOnBody.x / BodyArt.x, 1f - FingertipOnBody.y / BodyArt.y);
            hand.anchorMin = hand.anchorMax = point;
            hand.pivot = new Vector2(FingertipOnHand.x / HandArt.x, 1f - FingertipOnHand.y / HandArt.y);
            hand.anchoredPosition = Vector2.zero;
            hand.sizeDelta = HandArt * (HandScale * Scale);
            hand.localRotation = Quaternion.Euler(0f, 0f, HandTurn);
            hand.localScale = Vector3.one;

            so.FindProperty("hand").objectReferenceValue = hand;
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            return $"character {size.x:F1}x{size.y:F1} at x {character.anchoredPosition.x:F1}; hand {hand.sizeDelta.x:F1}x{hand.sizeDelta.y:F1} at {point}";
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    static void Import(string path)
    {
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        var old = (TextureImporter)AssetImporter.GetAtPath("Assets/Art/Start/Start Character.png");
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.maxTextureSize = old != null ? old.maxTextureSize : 2048;
        importer.textureCompression = old != null ? old.textureCompression : TextureImporterCompression.Compressed;
        importer.SaveAndReimport();
    }
}

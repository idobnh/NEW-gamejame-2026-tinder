using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Jam.View;

/// <summary>
/// Adds Cupid to the StartScreen prefab: an image in front of the character that StartScreenView
/// flies back and forth. Safe to re-run.
/// </summary>
public static class BuildStartCupid
{
    const string PrefabPath = "Assets/Prefabs/UI/StartScreen.prefab";

    public static string Run()
    {
        var root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            var old = root.transform.Find("Cupid");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var character = root.transform.Find("Character");
            var rect = (RectTransform)new GameObject("Cupid", typeof(RectTransform)).transform;
            rect.SetParent(root.transform, false);
            // Just in front of the character.
            rect.SetSiblingIndex(character.GetSiblingIndex() + 1);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(((RectTransform)character).anchoredPosition.x, 330f);
            rect.sizeDelta = new Vector2(380f, 293f);

            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Tutorial/Cupid.png");
            image.preserveAspect = true;
            image.raycastTarget = false;
            var group = rect.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;

            var view = new SerializedObject(root.GetComponent<StartScreenView>());
            view.FindProperty("cupid").objectReferenceValue = rect;
            view.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            return $"Cupid added at sibling {rect.GetSiblingIndex()}";
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }
}

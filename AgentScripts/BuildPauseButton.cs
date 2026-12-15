using Jam.View;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The on-screen pause button, for touch players (tablets have no Space key): imports its sprite and
/// adds a PauseButton to the Hud prefab, under the pause overlay, with the Button and ButtonFeel on
/// a child. Hud prefab only. Safe to re-run: it replaces the PauseButton it made before.
/// </summary>
public static class BuildPauseButton
{
    const string Sprite = "Assets/Art/Hud/Pause Button.png";
    const string Prefab = "Assets/Prefabs/UI/Hud.prefab";
    const string Name = "PauseButton";
    // Reaches past the drawn button on every side, in its own pixels, so a finger needn't be exact.
    const float ExtraTouchArea = 24f;

    public static string Run()
    {
        AssetDatabase.ImportAsset(Sprite);
        var importer = (TextureImporter)AssetImporter.GetAtPath(Sprite);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.maxTextureSize = 256;
        importer.SaveAndReimport();
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Sprite);
        if (sprite == null) return $"no sprite at {Sprite}";

        var root = PrefabUtility.LoadPrefabContents(Prefab);
        try
        {
            var old = root.transform.Find(Name);
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var holder = new GameObject(Name, typeof(RectTransform), typeof(CanvasGroup));
            var rect = (RectTransform)holder.transform;
            rect.SetParent(root.transform, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(100f, 100f);

            var face = new GameObject("Button", typeof(RectTransform), typeof(Image), typeof(Button), typeof(ButtonFeel));
            var faceRect = (RectTransform)face.transform;
            faceRect.SetParent(rect, false);
            faceRect.anchorMin = Vector2.zero;
            faceRect.anchorMax = Vector2.one;
            faceRect.offsetMin = faceRect.offsetMax = Vector2.zero;
            var image = face.GetComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastPadding = -Vector4.one * ExtraTouchArea;
            var button = face.GetComponent<Button>();
            button.transition = Selectable.Transition.None; // ButtonFeel animates it
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.targetGraphic = image;

            var view = holder.AddComponent<PauseButtonView>();
            var serialized = new SerializedObject(view);
            serialized.FindProperty("button").objectReferenceValue = button;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            // Under the pause overlay and the end screens, which cover it.
            var hud = root.GetComponent<HudView>();
            var overlay = new SerializedObject(hud).FindProperty("pauseOverlay").objectReferenceValue as GameObject;
            if (overlay != null && overlay.transform.parent == root.transform)
                rect.SetSiblingIndex(overlay.transform.GetSiblingIndex());

            PrefabUtility.SaveAsPrefabAsset(root, Prefab);
            return $"{Name} added to {Prefab} at sibling {rect.GetSiblingIndex()} of {root.transform.childCount}";
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }
}

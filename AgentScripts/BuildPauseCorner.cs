using Jam.View;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The pause toggle in the table's new top-left notch (the artists' new surround, "כפתור עצירה"
/// Asset 87): a keep-out area over the notch and an anchor for the button on the Board prefab's
/// table; on the Hud prefab, the button's pause and play icons (Asset 86, 85), and the button moved
/// above the pause overlay so it can unpause.
/// Positions in the table's units, measured from the surround art (724 px a unit). Safe to re-run.
/// </summary>
public static class BuildPauseCorner
{
    const string BoardPath = "Assets/Prefabs/Board/Board.prefab";
    const string HudPath = "Assets/Prefabs/UI/Hud.prefab";
    const string PauseArt = "Assets/Art/Hud/Pause Button.png";
    const string PlayArt = "Assets/Art/Hud/Play Button.png";

    // The red the new surround adds at the table's top-left corner.
    static readonly Vector2 NotchCentre = new(-4.976f, 2.529f);
    static readonly Vector2 NotchSize = new(0.627f, 0.492f);
    // The button: its centre and width. Up and to the left of the notch's middle, in the red where the
    // frame and the notch meet, clear of the table; as tall as the pills in the top notch.
    static readonly Vector2 ButtonCentre = new(-5.05f, 2.63f);
    const float ButtonWidth = 0.43f;

    public static string Run()
    {
        var pause = ImportIcon(PauseArt);
        var play = ImportIcon(PlayArt);
        return Board() + "; " + Hud(pause, play);
    }

    static string Board()
    {
        var root = PrefabUtility.LoadPrefabContents(BoardPath);
        try
        {
            var bounds = root.GetComponent<BoardBounds>();
            var so = new SerializedObject(bounds);
            var table = (Transform)so.FindProperty("table").objectReferenceValue;

            var notch = Child(table, "Corner Notch", NotchCentre, NotchSize);
            var anchor = Child(table, "Pause Button Anchor", ButtonCentre, new Vector2(ButtonWidth, ButtonWidth));

            var keepOut = so.FindProperty("keepOut");
            bool listed = false;
            for (int i = 0; i < keepOut.arraySize; i++)
                listed |= keepOut.GetArrayElementAtIndex(i).objectReferenceValue == notch;
            if (!listed)
            {
                keepOut.InsertArrayElementAtIndex(keepOut.arraySize);
                keepOut.GetArrayElementAtIndex(keepOut.arraySize - 1).objectReferenceValue = notch;
            }
            so.FindProperty("pauseButtonAnchor").objectReferenceValue = anchor;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, BoardPath);
            return $"board: keep-out {keepOut.arraySize}, anchor at {ButtonCentre}";
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    static string Hud(Sprite pause, Sprite play)
    {
        var root = PrefabUtility.LoadPrefabContents(HudPath);
        try
        {
            var holder = root.transform.Find("PauseButton");
            var view = holder.GetComponent<PauseButtonView>();
            var image = holder.Find("Button").GetComponent<Image>();
            image.sprite = pause;
            var so = new SerializedObject(view);
            so.FindProperty("icon").objectReferenceValue = image;
            so.FindProperty("pauseIcon").objectReferenceValue = pause;
            so.FindProperty("playIcon").objectReferenceValue = play;
            so.ApplyModifiedPropertiesWithoutUndo();

            // Above the pause overlay (so it can unpause), below the end screens.
            var overlay = new SerializedObject(root.GetComponent<HudView>()).FindProperty("pauseOverlay").objectReferenceValue as GameObject;
            int index = overlay.transform.GetSiblingIndex();
            holder.SetSiblingIndex(holder.GetSiblingIndex() < index ? index : index + 1);

            PrefabUtility.SaveAsPrefabAsset(root, HudPath);
            return $"hud: button at {holder.GetSiblingIndex()}, overlay at {overlay.transform.GetSiblingIndex()}";
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    static Transform Child(Transform table, string name, Vector2 centre, Vector2 size)
    {
        var found = table.Find(name);
        var child = found != null ? found : new GameObject(name).transform;
        child.SetParent(table, false);
        child.localPosition = new Vector3(centre.x, centre.y, 0f);
        child.localRotation = Quaternion.identity;
        child.localScale = new Vector3(size.x, size.y, 1f);
        return child;
    }

    static Sprite ImportIcon(string path)
    {
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.maxTextureSize = 256;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}

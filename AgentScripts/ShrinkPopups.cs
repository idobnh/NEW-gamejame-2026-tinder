using UnityEditor;
using UnityEngine;

/// <summary>
/// Resizes effect popups (in game, and on show in the tutorial). Set sets the root's scale; Times
/// multiplies it.
/// </summary>
public static class ShrinkPopups
{
    public static string Run(float scale) => Resize(new[] { "Star Gain", "Money Gain" }, _ => scale);

    public static string Times(float factor, string names) =>
        Resize(names.Split(','), current => current * factor);

    static string Resize(string[] names, System.Func<float, float> size)
    {
        var result = "";
        foreach (var name in names)
        {
            var path = $"Assets/Prefabs/Effects/{name}.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var scale = size(root.transform.localScale.x);
                root.transform.localScale = Vector3.one * scale;
                PrefabUtility.SaveAsPrefabAsset(root, path);
                result += $"{name}={scale} ";
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
        return result;
    }
}

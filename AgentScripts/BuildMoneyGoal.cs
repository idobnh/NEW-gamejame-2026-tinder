using TMPro;
using UnityEditor;
using UnityEngine;

/// <summary>
/// The money pill's text shrinks to fit when it also shows the next milestone ("412/2,500$"); at
/// most its old size, so plain money looks as before. TopBar prefab only. Safe to re-run.
/// </summary>
public static class BuildMoneyGoal
{
    public static string Run()
    {
        const string path = "Assets/Prefabs/UI/TopBar.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var money = root.GetComponentsInChildren<TMP_Text>(true);
            var text = System.Array.Find(money, t => t.name == "Money");
            float size = text.fontSize;
            text.enableAutoSizing = true;
            text.fontSizeMax = size;
            text.fontSizeMin = size * 0.4f;
            PrefabUtility.SaveAsPrefabAsset(root, path);
            return $"auto-size {text.fontSizeMin}..{text.fontSizeMax}";
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }
}

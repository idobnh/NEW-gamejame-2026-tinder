using UnityEditor;
using UnityEngine;

/// <summary>
/// Smaller chat bubbles and emoji after a partial match, and a compact pair (2026-12-10): the thread
/// is one straight column between the two cards, and the gap between them is the bubbles' width plus
/// a small margin, so the bubbles fit between the cards, never over them. Sets absolute values, so it
/// is safe to re-run.
/// </summary>
public static class ShrinkChat
{
    const float BubbleScale = 0.6f;               // the bubble, of its art's size
    const float EmojiSize = 0.7f * 0.85f;         // the emoji, of its art's size (as in the first pass)
    const float BubbleWidth = 0.95f * BubbleScale; // the bubble art is 0.95 units wide
    const float Margin = 0.03f;                    // between a bubble and each card

    public static string Run()
    {
        var log = new System.Text.StringBuilder();
        foreach (var name in new[] { "Chat Bubble Left", "Chat Bubble Right" })
        {
            var path = $"Assets/Prefabs/Effects/{name}.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                root.transform.localScale = Vector3.one * BubbleScale;
                root.transform.Find("Emoji").localScale = Vector3.one * (EmojiSize / BubbleScale);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        Set("Assets/Prefabs/Effects/Effects.prefab", typeof(Jam.View.CardEffects),
            ("threadTop", 0.66f * BubbleScale), ("lineSpacing", 0.66f * BubbleScale), ("bubbleStagger", 0f), log);
        Set("Assets/Prefabs/Board/Board.prefab", typeof(Jam.View.CardSeparation), ("chatGap", BubbleWidth + 2f * Margin), log);
        return log.ToString();
    }

    static void Set(string path, System.Type type, (string, float) a, System.Text.StringBuilder log) =>
        Set(path, type, new[] { a }, log);

    static void Set(string path, System.Type type, (string, float) a, (string, float) b, (string, float) c, System.Text.StringBuilder log) =>
        Set(path, type, new[] { a, b, c }, log);

    static void Set(string path, System.Type type, (string, float)[] values, System.Text.StringBuilder log)
    {
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var so = new SerializedObject(root.GetComponentInChildren(type, true));
            foreach (var (name, value) in values)
            {
                var property = so.FindProperty(name);
                log.Append($"{type.Name}.{name}: {property.floatValue:F3} -> {value:F3}\n");
                property.floatValue = value;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }
}

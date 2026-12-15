using Jam.View;
using UnityEditor;

/// <summary>
/// Writes the rating at which the music turns intense, and calms again, into the Audio prefab
/// (they replaced the user counts on 2026-12-15). Audio prefab only. Safe to re-run.
/// </summary>
public static class SetMusicStars
{
    public static string Run()
    {
        const string path = "Assets/Prefabs/Systems/Audio.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var serialized = new SerializedObject(root.GetComponent<AudioManager>());
            serialized.FindProperty("intenseAtStars").floatValue = 1.5f;
            serialized.FindProperty("calmAtStars").floatValue = 2.5f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, path);
            return "intense at 1.5 stars, calm at 2.5";
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }
}

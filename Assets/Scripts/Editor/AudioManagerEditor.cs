using System.Collections.Generic;
using System.Linq;
using System.Text;
using Jam.View;
using UnityEditor;
using UnityEngine;

namespace Jam.Editor
{
    /// <summary>
    /// The Audio object's Inspector: a drop box that sorts sound files into the right sounds by file
    /// name, a play button on every sound, and each sound folded to one line.
    /// </summary>
    [CustomEditor(typeof(AudioManager))]
    public sealed class AudioManagerEditor : UnityEditor.Editor
    {
        const string DropHelp =
            "Drop sound files or folders here. Each file goes to the sound its name mentions, e.g. " +
            "perfect_match_2.wav → Perfect Match, card-pickup.ogg → Card Pickup. Music goes by its name too: " +
            "opening / intro, speedup / transition, intense / fast, and main / chill / music / theme / bgm.";

        // Checked in this order; the first slot whose words the file name contains gets the clip.
        static readonly (string field, string label, string[] words)[] MusicSlots =
        {
            ("menuOpeningMusic", "Menu Opening Music", new[] { "mainmenuopening" }),
            ("menuLoopMusic", "Menu Loop Music", new[] { "mainmenuloop" }),
            ("openingMusic", "Opening Music", new[] { "opening", "intro" }),
            ("speedupMusic", "Speedup Music", new[] { "speedup", "transition" }),
            ("intenseMusic", "Intense Music", new[] { "intense", "fast" }),
            ("mainMusic", "Main Music", new[] { "main", "chill", "music", "theme", "bgm", "soundtrack", "loop" }),
        };
        static AudioSource preview;

        readonly HashSet<int> expanded = new();

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            Field("menuOpeningMusic");
            Field("menuLoopMusic");

            Field("openingMusic");
            Field("mainMusic");
            Field("speedupMusic");
            Field("intenseMusic");
            Field("intenseAtStars");
            Field("calmAtStars");
            Field("speedupFadeSeconds");
            Field("calmFadeSeconds");
            Field("musicVolume");
            Field("quietMusicShare");
            Field("musicFadeSeconds");

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Sound effects", EditorStyles.boldLabel);
            DropBox();
            DrawSounds();
            Field("arrivalCooldownSeconds");

            Field("musicSource");
            Field("secondMusicSource");
            Field("effectSources");
            Field("voiceSource");

            serializedObject.ApplyModifiedProperties();
        }

        void Field(string name) => EditorGUILayout.PropertyField(serializedObject.FindProperty(name), true);

        void DrawSounds()
        {
            var sounds = serializedObject.FindProperty("sounds");
            for (int i = 0; i < sounds.arraySize; i++)
            {
                var sound = sounds.GetArrayElementAtIndex(i);
                var clips = sound.FindPropertyRelative("clips");
                int filled = 0;
                for (int c = 0; c < clips.arraySize; c++)
                    if (clips.GetArrayElementAtIndex(c).objectReferenceValue != null) filled++;

                using (new EditorGUILayout.HorizontalScope())
                {
                    string label = $"{sound.FindPropertyRelative("name").stringValue}   " +
                                   (filled == 0 ? "(silent)" : filled == 1 ? "(1 clip)" : $"({filled} clips)");
                    bool open = EditorGUILayout.Foldout(expanded.Contains(i), label, true);
                    if (open) expanded.Add(i); else expanded.Remove(i);
                    using (new EditorGUI.DisabledScope(filled == 0))
                        if (GUILayout.Button(new GUIContent("▶", "Play a random clip"), GUILayout.Width(28)))
                            Preview(sound);
                }

                // Dropping files on a closed row adds them to that sound.
                AcceptDrop(GUILayoutUtility.GetLastRect(), clipsDropped => Add(clips, clipsDropped));

                if (!expanded.Contains(i)) continue;
                using (new EditorGUI.IndentLevelScope())
                {
                    EditorGUILayout.PropertyField(clips, true);
                    EditorGUILayout.PropertyField(sound.FindPropertyRelative("volume"));
                    EditorGUILayout.PropertyField(sound.FindPropertyRelative("pitch"));
                    EditorGUILayout.PropertyField(sound.FindPropertyRelative("pitchVariation"));
                }
            }
        }

        void DropBox()
        {
            var rect = GUILayoutUtility.GetRect(0, 46, GUILayout.ExpandWidth(true));
            GUI.Box(rect, GUIContent.none, EditorStyles.helpBox);
            var style = new GUIStyle(EditorStyles.wordWrappedMiniLabel) { alignment = TextAnchor.MiddleCenter };
            GUI.Label(new RectOffset(6, 6, 2, 2).Remove(rect), DropHelp, style);
            AcceptDrop(rect, SortByName);
        }

        static void AcceptDrop(Rect rect, System.Action<List<AudioClip>> onDrop)
        {
            var e = Event.current;
            if ((e.type != EventType.DragUpdated && e.type != EventType.DragPerform) || !rect.Contains(e.mousePosition))
                return;
            var clips = DraggedClips();
            if (clips.Count == 0) return;
            DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
            if (e.type == EventType.DragPerform)
            {
                DragAndDrop.AcceptDrag();
                onDrop(clips);
            }
            e.Use();
        }

        // Clips dragged directly, and every clip inside dragged folders.
        static List<AudioClip> DraggedClips()
        {
            var clips = DragAndDrop.objectReferences.OfType<AudioClip>().ToList();
            var folders = DragAndDrop.paths.Where(AssetDatabase.IsValidFolder).ToArray();
            if (folders.Length > 0)
                clips.AddRange(AssetDatabase.FindAssets("t:AudioClip", folders)
                    .Select(guid => AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(guid))));
            return clips.Where(c => c != null).Distinct().ToList();
        }

        void SortByName(List<AudioClip> clips)
        {
            var sounds = serializedObject.FindProperty("sounds");
            var log = new StringBuilder();
            var unsorted = new List<string>();
            foreach (var clip in clips)
            {
                string file = Letters(clip.name);
                var slot = MusicSlots.FirstOrDefault(m => m.words.Any(file.Contains));
                if (slot.field != null)
                {
                    serializedObject.FindProperty(slot.field).objectReferenceValue = clip;
                    log.AppendLine($"  {clip.name} → {slot.label}");
                    continue;
                }

                int match = BestSound(sounds, file);
                if (match < 0)
                {
                    unsorted.Add(clip.name);
                    continue;
                }
                var sound = sounds.GetArrayElementAtIndex(match);
                if (Add(sound.FindPropertyRelative("clips"), new[] { clip }))
                    log.AppendLine($"  {clip.name} → {sound.FindPropertyRelative("name").stringValue}");
            }
            serializedObject.ApplyModifiedProperties();

            if (log.Length > 0) Debug.Log("Audio: sorted by file name:\n" + log, target);
            if (unsorted.Count > 0)
                Debug.LogWarning("Audio: no sound matches these file names; drop them on a sound's row instead:\n  " +
                                 string.Join("\n  ", unsorted), target);
        }

        // The sound whose name's words cover the most of the file name, or -1 if none or a tie.
        static int BestSound(SerializedProperty sounds, string file)
        {
            int best = -1, bestScore = 0;
            bool tie = false;
            for (int i = 0; i < sounds.arraySize; i++)
            {
                string name = sounds.GetArrayElementAtIndex(i).FindPropertyRelative("name").stringValue;
                int score = name.Split(' ')
                    .Select(Letters)
                    .Where(word => word.Length >= 3 && file.Contains(word))
                    .Sum(word => word.Length);
                if (score > bestScore) { best = i; bestScore = score; tie = false; }
                else if (score == bestScore && score > 0) tie = true;
            }
            return tie ? -1 : best;
        }

        static string Letters(string s) => new string(s.ToLowerInvariant().Where(char.IsLetter).ToArray());

        // Adds the clips that aren't in the list yet, filling empty slots first. True if any was added.
        static bool Add(SerializedProperty list, IEnumerable<AudioClip> clips)
        {
            bool added = false;
            foreach (var clip in clips)
            {
                bool present = false;
                int empty = -1;
                for (int i = 0; i < list.arraySize; i++)
                {
                    var item = list.GetArrayElementAtIndex(i).objectReferenceValue;
                    if (item == clip) present = true;
                    if (item == null && empty < 0) empty = i;
                }
                if (present) continue;
                if (empty < 0)
                {
                    empty = list.arraySize;
                    list.arraySize++;
                }
                list.GetArrayElementAtIndex(empty).objectReferenceValue = clip;
                added = true;
            }
            list.serializedObject.ApplyModifiedProperties();
            return added;
        }

        static void Preview(SerializedProperty sound)
        {
            var clips = sound.FindPropertyRelative("clips");
            var choices = Enumerable.Range(0, clips.arraySize)
                .Select(i => clips.GetArrayElementAtIndex(i).objectReferenceValue as AudioClip)
                .Where(c => c != null).ToList();
            if (choices.Count == 0) return;

            if (preview == null)
            {
                var go = EditorUtility.CreateGameObjectWithHideFlags("Audio Preview", HideFlags.HideAndDontSave, typeof(AudioSource));
                preview = go.GetComponent<AudioSource>();
                preview.playOnAwake = false;
            }
            float pitch = sound.FindPropertyRelative("pitchVariation").floatValue;
            float own = sound.FindPropertyRelative("pitch").floatValue;
            preview.pitch = (own > 0f ? own : 1f) + Random.Range(-pitch, pitch);
            preview.PlayOneShot(choices[Random.Range(0, choices.Count)], sound.FindPropertyRelative("volume").floatValue);
        }
    }
}

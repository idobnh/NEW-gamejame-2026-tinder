using System.Collections.Generic;
using Jam.View;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Cupid's talking sound: brings the sound artist's three blips, made deeper and croaky for a frog
/// (AgentScripts/cupid_croak.py makes them from the levelled, mono blips), into Assets/Audio/FX, imports them uncompressed and preloaded (they are 50 to 80 ms long and play many times a second),
/// gives the Audio prefab a Voice source for them alone, and puts them on its Cupid Talk sound.
/// Audio prefab only. Safe to re-run: it keeps the volume and pitch already set there.
/// </summary>
public static class BuildCupidTalk
{
    const string Incoming = "Assets/Incoming/SOUNDS/Cupid Talk/v2/frog/cupid_croak_{0}.wav";
    const string Clip = "Assets/Audio/FX/Cupid Croak {0}.wav";
    // The plain blips, used before the croaky ones: still in Assets/Incoming.
    const string OldClip = "Assets/Audio/FX/Cupid Talk {0}.wav";
    const string Prefab = "Assets/Prefabs/Systems/Audio.prefab";
    // The blips were levelled about 10 dB above the other effects; this puts them back among them.
    const float Volume = 0.35f;
    const float PitchVariation = 0.05f;

    public static string Run()
    {
        AssetDatabase.Refresh();
        var clips = new List<AudioClip>();
        for (int i = 1; i <= 3; i++)
        {
            string path = string.Format(Clip, i);
            // Copied again each time, so a new version of the croak replaces the old.
            AssetDatabase.DeleteAsset(path);
            if (!AssetDatabase.CopyAsset(string.Format(Incoming, i), path))
                return $"could not copy {string.Format(Incoming, i)}";
            AssetDatabase.DeleteAsset(string.Format(OldClip, i));

            var importer = (AudioImporter)AssetImporter.GetAtPath(path);
            var settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = AudioCompressionFormat.PCM;
            settings.preloadAudioData = true;
            importer.defaultSampleSettings = settings;
            importer.forceToMono = false;
            importer.SaveAndReimport();
            clips.Add(AssetDatabase.LoadAssetAtPath<AudioClip>(path));
        }

        var root = PrefabUtility.LoadPrefabContents(Prefab);
        try
        {
            var manager = root.GetComponent<AudioManager>();
            var serialized = new SerializedObject(manager);

            // The voice: a source like the effects', beside them.
            var effects = serialized.FindProperty("effectSources");
            var model = (AudioSource)effects.GetArrayElementAtIndex(0).objectReferenceValue;
            var voiceField = serialized.FindProperty("voiceSource");
            var voice = (AudioSource)voiceField.objectReferenceValue;
            if (voice == null)
            {
                var holder = new GameObject("Voice");
                holder.transform.SetParent(root.transform, false);
                voice = holder.AddComponent<AudioSource>();
                voiceField.objectReferenceValue = voice;
            }
            voice.outputAudioMixerGroup = model.outputAudioMixerGroup;
            voice.playOnAwake = false;
            voice.loop = false;
            voice.spatialBlend = 0f;
            voice.volume = 1f;

            var sounds = serialized.FindProperty("sounds");
            SerializedProperty talk = null;
            for (int i = 0; i < sounds.arraySize; i++)
                if (sounds.GetArrayElementAtIndex(i).FindPropertyRelative("pitch").floatValue <= 0f)
                    sounds.GetArrayElementAtIndex(i).FindPropertyRelative("pitch").floatValue = 1f;
            for (int i = 0; i < sounds.arraySize; i++)
                if (sounds.GetArrayElementAtIndex(i).FindPropertyRelative("sound").intValue == (int)SoundEvent.CupidTalk)
                    talk = sounds.GetArrayElementAtIndex(i);
            bool added = talk == null;
            if (added)
            {
                sounds.arraySize++;
                talk = sounds.GetArrayElementAtIndex(sounds.arraySize - 1);
                talk.FindPropertyRelative("name").stringValue = "Cupid Talk";
                talk.FindPropertyRelative("sound").intValue = (int)SoundEvent.CupidTalk;
            }
            var list = talk.FindPropertyRelative("clips");
            bool wasSilent = added || list.arraySize == 0;
            list.arraySize = clips.Count;
            for (int i = 0; i < clips.Count; i++)
                list.GetArrayElementAtIndex(i).objectReferenceValue = clips[i];
            if (wasSilent)
            {
                talk.FindPropertyRelative("volume").floatValue = Volume;
                talk.FindPropertyRelative("pitch").floatValue = 1f;
                talk.FindPropertyRelative("pitchVariation").floatValue = PitchVariation;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, Prefab);
            return $"{clips.Count} clips on Cupid Talk, volume {talk.FindPropertyRelative("volume").floatValue}, " +
                   $"pitch {talk.FindPropertyRelative("pitch").floatValue} ±{talk.FindPropertyRelative("pitchVariation").floatValue}; voice → {voice.outputAudioMixerGroup.name}";
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }
}

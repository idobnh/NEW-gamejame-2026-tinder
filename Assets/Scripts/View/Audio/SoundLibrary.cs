using System;
using UnityEngine;
using UnityEngine.Audio;

namespace Jam.View
{
    /// <summary>Every clip the game plays. Drop the audio team's files in here; empty entries play nothing.</summary>
    [CreateAssetMenu(fileName = "SoundLibrary", menuName = "Jam/Sound Library")]
    public sealed class SoundLibrary : ScriptableObject
    {
        [Serializable]
        public sealed class Sound
        {
            [HideInInspector] public string name;
            public SoundEvent sound;

            [Tooltip("One is picked at random each time the sound plays.")]
            public AudioClip[] clips = Array.Empty<AudioClip>();

            [Range(0f, 1f)] public float volume = 1f;

            [Tooltip("The pitch varies randomly by up to this much either way.")]
            [Range(0f, 0.5f)] public float pitchVariation = 0.05f;
        }

        [Header("Music")]
        public AudioClip music;
        [Range(0f, 1f)] public float musicVolume = 0.6f;

        [Header("Mixer")]
        public AudioMixerGroup musicGroup;
        public AudioMixerGroup sfxGroup;

        [Header("Sound effects")]
        [Tooltip("One entry per sound event.")]
        public Sound[] sounds = Array.Empty<Sound>();

        /// <summary>The entry for this event, or null.</summary>
        public Sound Get(SoundEvent sound)
        {
            foreach (var entry in sounds)
                if (entry.sound == sound)
                    return entry;
            return null;
        }

        // Keeps exactly one entry per SoundEvent, in enum order, labelled in the Inspector.
        void OnValidate()
        {
            var events = (SoundEvent[])Enum.GetValues(typeof(SoundEvent));
            var complete = new Sound[events.Length];
            for (var i = 0; i < events.Length; i++)
            {
                complete[i] = Get(events[i]) ?? new Sound { sound = events[i] };
                complete[i].name = events[i].ToString();
            }
            sounds = complete;
        }
    }
}

using System;
using Jam.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using Random = UnityEngine.Random;

namespace Jam.View
{
    /// <summary>
    /// Plays the music and every sound effect. Lives on the Audio prefab in the Game scene: select it
    /// and drop sound files onto it. Plays the sounds that come from GameState events itself;
    /// GameAudio.Play reaches it for the rest. Empty entries play nothing.
    /// </summary>
    public sealed class AudioManager : MonoBehaviour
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
        [Tooltip("Drop music files here. They play one after another and the list repeats; a single track loops.")]
        [SerializeField] AudioClip[] musicTracks = Array.Empty<AudioClip>();
        [Tooltip("Play the tracks in a random order instead of top to bottom.")]
        [SerializeField] bool shuffleMusic;
        [Range(0f, 1f)] [SerializeField] float musicVolume = 0.6f;
        [Tooltip("Music volume while paused or on the game over screen, as a share of musicVolume (0.5 is about -6 dB).")]
        [Range(0f, 1f)] [SerializeField] float quietMusicShare = 0.5f;
        [Tooltip("Seconds the music takes to fade between volumes, and to fade in at the start.")]
        [Min(0.01f)] [SerializeField] float musicFadeSeconds = 0.5f;

        [Header("Sound effects")]
        [Tooltip("One entry per sound. Drop files on an entry's Clips, or on the drop box above to sort them by file name.")]
        [SerializeField] Sound[] sounds = Array.Empty<Sound>();
        [Tooltip("Late-game arrivals come every half second; the arrival sound plays at most this often.")]
        [Min(0f)] [SerializeField] float arrivalCooldownSeconds = 0.3f;

        [Header("Sources (set up in the prefab)")]
        [Tooltip("Plays the music. Its output is the mixer's Music group.")]
        [SerializeField] AudioSource musicSource;
        [Tooltip("Sound effects take turns on these, so several can overlap. Their output is the mixer's SFX group.")]
        [SerializeField] AudioSource[] effectSources = Array.Empty<AudioSource>();

        public static AudioManager Instance { get; private set; }

        GameManager manager;
        GameState state;
        int nextSource;
        int trackIndex = -1;
        float lastArrivalTime = float.NegativeInfinity;
        bool musicMuted;
        bool musicStarted;

        /// <summary>The entry for this sound, or null.</summary>
        public Sound Get(SoundEvent sound)
        {
            foreach (var entry in sounds)
                if (entry != null && entry.sound == sound)
                    return entry;
            return null;
        }

        public void Play(SoundEvent sound)
        {
            var entry = Get(sound);
            if (entry == null || entry.clips.Length == 0 || effectSources.Length == 0)
                return;
            var clip = entry.clips[Random.Range(0, entry.clips.Length)];
            if (clip == null)
                return;

            var source = effectSources[nextSource];
            nextSource = (nextSource + 1) % effectSources.Length;
            source.pitch = 1f + Random.Range(-entry.pitchVariation, entry.pitchVariation);
            source.PlayOneShot(clip, entry.volume);
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogError("There is more than one AudioManager in the scene.", this);
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (musicSource == null)
                Debug.LogWarning("AudioManager has no music source; there will be no music.", this);
            else
                musicSource.volume = 0f;

            // The GameManager runs first (execution order -100), so the first run hasn't started yet.
            manager = GameManager.Instance;
            if (manager != null)
            {
                manager.GameStarted += Bind;
                if (manager.State != null)
                    Bind(manager.State);
            }

#if !(UNITY_WEBGL && !UNITY_EDITOR)
            StartMusic();
#endif
        }

        void Bind(GameState newState)
        {
            if (state != null)
            {
                state.Matched -= OnMatched;
                state.UserChurned -= OnUserChurned;
                state.UserSpawned -= OnUserSpawned;
                state.GameOver -= OnGameOver;
            }
            state = newState;
            state.Matched += OnMatched;
            state.UserChurned += OnUserChurned;
            state.UserSpawned += OnUserSpawned;
            state.GameOver += OnGameOver;
        }

        void OnMatched(MatchOutcome outcome)
        {
            switch (outcome.Result)
            {
                case MatchResult.Perfect: Play(SoundEvent.PerfectMatch); break;
                case MatchResult.Partial: Play(SoundEvent.PartialMatch); break;
                default: Play(SoundEvent.BadMatch); break;
            }
        }

        void OnUserChurned(User user) => Play(SoundEvent.UserLeft);

        void OnUserSpawned(User user)
        {
            // The starting users arrive at time zero: they make no sound.
            if (state.Elapsed <= 0f || Time.unscaledTime - lastArrivalTime < arrivalCooldownSeconds)
                return;
            lastArrivalTime = Time.unscaledTime;
            Play(SoundEvent.UserArrived);
        }

        void OnGameOver() => Play(SoundEvent.GameOver);

        void Update()
        {
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;

            // Browsers block audio until the first click or key press.
            if (!musicStarted
                && ((keyboard != null && keyboard.anyKey.wasPressedThisFrame)
                    || (mouse != null && mouse.leftButton.wasPressedThisFrame)))
                StartMusic();

            if (keyboard != null && keyboard.mKey.wasPressedThisFrame)
                musicMuted = !musicMuted;

            if (musicSource == null)
                return;

            bool quiet = state != null && (state.IsPaused || state.IsOver);
            float target = musicMuted ? 0f : musicVolume * (quiet ? quietMusicShare : 1f);
            musicSource.volume = Mathf.MoveTowards(musicSource.volume, target, Time.unscaledDeltaTime / musicFadeSeconds);

            // Next track when one ends. A lone track loops on its own; an unfocused browser tab pauses audio.
            if (musicStarted && musicTracks.Length > 1 && !musicSource.isPlaying && Application.isFocused)
                PlayNextTrack();
        }

        void StartMusic()
        {
            musicStarted = true;
            PlayNextTrack();
        }

        void PlayNextTrack()
        {
            if (musicSource == null || musicTracks.Length == 0)
                return;
            int count = musicTracks.Length;
            if (shuffleMusic && count > 1)
                trackIndex = (trackIndex + Random.Range(1, count)) % count; // never the same one twice
            else
                trackIndex = (trackIndex + 1) % count;

            var clip = musicTracks[trackIndex];
            if (clip == null)
                return;
            musicSource.clip = clip;
            musicSource.loop = count == 1;
            musicSource.Play();
        }

        void OnDestroy()
        {
            if (manager != null)
                manager.GameStarted -= Bind;
            if (Instance == this)
                Instance = null;
        }

        // Keeps exactly one entry per SoundEvent, in enum order, labelled in the Inspector.
        void OnValidate()
        {
            var events = (SoundEvent[])Enum.GetValues(typeof(SoundEvent));
            var complete = new Sound[events.Length];
            for (var i = 0; i < events.Length; i++)
            {
                complete[i] = Get(events[i]) ?? new Sound { sound = events[i] };
                complete[i].name = Spaced(events[i]);
            }
            sounds = complete;
        }

        static string Spaced(SoundEvent sound)
        {
            // "PerfectMatch" -> "Perfect Match", for the Inspector.
            var name = sound.ToString();
            var spaced = new System.Text.StringBuilder(name.Length + 4);
            for (int i = 0; i < name.Length; i++)
            {
                if (i > 0 && char.IsUpper(name[i])) spaced.Append(' ');
                spaced.Append(name[i]);
            }
            return spaced.ToString();
        }
    }
}

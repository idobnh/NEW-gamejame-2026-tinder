using Jam.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Jam.View
{
    /// <summary>
    /// Plays the music and every sound effect. Created by the GameManager and kept across restarts.
    /// Plays the sounds that come from GameState events itself; GameAudio.Play reaches it for the rest.
    /// </summary>
    sealed class AudioManager : MonoBehaviour
    {
        const int SfxVoices = 8;
        const float ArrivalCooldownSeconds = 0.3f;
        const float PausedMusicGain = 0.5f; // about -6 dB
        const float MusicFadePerSecond = 2f;

        public static AudioManager Instance { get; private set; }

        SoundLibrary library;
        AudioSource music;
        readonly AudioSource[] voices = new AudioSource[SfxVoices];
        int nextVoice;
        GameState state;
        float lastArrivalTime = float.NegativeInfinity;
        bool musicMuted;
        bool musicStarted;

        public void Init(SoundLibrary soundLibrary, GameManager manager)
        {
            library = soundLibrary;
            Instance = this;

            music = gameObject.AddComponent<AudioSource>();
            music.loop = true;
            music.playOnAwake = false;
            music.clip = library.music;
            music.outputAudioMixerGroup = library.musicGroup;
            music.volume = 0f;

            for (var i = 0; i < voices.Length; i++)
            {
                voices[i] = gameObject.AddComponent<AudioSource>();
                voices[i].playOnAwake = false;
                voices[i].outputAudioMixerGroup = library.sfxGroup;
            }

            manager.GameStarted += Bind;

#if !(UNITY_WEBGL && !UNITY_EDITOR)
            StartMusic();
#endif
        }

        public void Play(SoundEvent sound)
        {
            var entry = library.Get(sound);
            if (entry == null || entry.clips.Length == 0)
                return;
            var clip = entry.clips[Random.Range(0, entry.clips.Length)];
            if (clip == null)
                return;

            var voice = voices[nextVoice];
            nextVoice = (nextVoice + 1) % voices.Length;
            voice.pitch = 1f + Random.Range(-entry.pitchVariation, entry.pitchVariation);
            voice.PlayOneShot(clip, entry.volume);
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
            // The starting users arrive at time zero, from Start(): they make no sound. Late-game
            // arrivals come every half second, so the sound is rate-limited.
            if (state.Elapsed <= 0f || Time.unscaledTime - lastArrivalTime < ArrivalCooldownSeconds)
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

            var target = musicMuted ? 0f : library.musicVolume * (state != null && state.IsPaused ? PausedMusicGain : 1f);
            music.volume = Mathf.MoveTowards(music.volume, target, MusicFadePerSecond * Time.unscaledDeltaTime);
        }

        void StartMusic()
        {
            musicStarted = true;
            if (music.clip != null)
                music.Play();
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }
    }
}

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
    /// The music follows the board: the opening plays once and runs into the main loop; when the
    /// board gets crowded the speedup plays once and runs into the intense loop; once the player
    /// thins the board out, the main loop fades back in. Two music sources take turns, so one clip
    /// can run into the next with no gap.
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

        enum MusicPhase { Silent, Opening, Main, Speedup, Intense, MenuOpening, MenuLoop }

        [Header("Title screen music")]
        [SerializeField] AudioClip menuOpeningMusic;
        [SerializeField] AudioClip menuLoopMusic;

        [Header("Music")]
        [Tooltip("Plays once when the music starts, then runs into the main loop with no gap. Optional.")]
        [SerializeField] AudioClip openingMusic;
        [Tooltip("Loops while the board is calm.")]
        [SerializeField] AudioClip mainMusic;
        [Tooltip("Plays once when the board gets crowded, then runs into the intense loop with no gap. Optional.")]
        [SerializeField] AudioClip speedupMusic;
        [Tooltip("Loops while the board is crowded. Without one, the main loop plays throughout.")]
        [SerializeField] AudioClip intenseMusic;
        [Tooltip("The music speeds up once this many users are on the board.")]
        [Min(1)] [SerializeField] int intenseAtUsers = 12;
        [Tooltip("It calms back down once the player brings the board below this many users. Keep it well below " +
                 "Intense At Users so the music doesn't flip back and forth.")]
        [Min(0)] [SerializeField] int calmBelowUsers = 6;
        [Tooltip("Seconds the main loop takes to fade out under the speedup.")]
        [Min(0f)] [SerializeField] float speedupFadeSeconds = 0.3f;
        [Tooltip("Seconds the intense loop takes to fade out, and the main loop to fade in, when the board calms.")]
        [Min(0f)] [SerializeField] float calmFadeSeconds = 1.5f;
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
        [Tooltip("Plays the music, taking turns with the second music source. Its output is the mixer's Music group.")]
        [SerializeField] AudioSource musicSource;
        [Tooltip("Takes turns with the music source, so one clip can run into the next. Output: the Music group.")]
        [SerializeField] AudioSource secondMusicSource;
        [Tooltip("Sound effects take turns on these, so several can overlap. Their output is the mixer's SFX group.")]
        [SerializeField] AudioSource[] effectSources = Array.Empty<AudioSource>();

        public static AudioManager Instance { get; private set; }

        GameManager manager;
        GameState state;
        int nextSource;
        float lastArrivalTime = float.NegativeInfinity;
        bool musicMuted;
        bool musicStarted;

        readonly AudioSource[] music = new AudioSource[2];
        readonly float[] musicGain = new float[2];
        readonly float[] gainTarget = new float[2];
        readonly float[] gainSpeed = new float[2];
        int current;
        MusicPhase phase;
        // A loop waiting to follow the clip playing now; scheduled once the other source is free.
        AudioClip pendingClip;
        MusicPhase pendingPhase;
        bool pendingScheduled;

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

            music[0] = musicSource;
            music[1] = secondMusicSource;
            if (musicSource == null || secondMusicSource == null)
                Debug.LogWarning("AudioManager needs both music sources; there will be no music.", this);
            foreach (var source in music)
                if (source != null)
                    source.volume = 0f;

            // The GameManager runs first (execution order -100), so the first run hasn't started yet.
            manager = GameManager.Instance;
            if (manager != null)
            {
                manager.GameStarted += Bind;
                manager.MainMenuShown += OnMainMenuShown;
                if (manager.State != null)
                    Bind(manager.State);
            }

#if !(UNITY_WEBGL && !UNITY_EDITOR)
            StartMusic();
#endif
        }

        /// <summary>Back on the title screen: its music again, from the opening, while the old run sits behind it.</summary>
        void OnMainMenuShown()
        {
            onMenu = true;
            if (!musicStarted)
                return;
            if (menuOpeningMusic != null)
            {
                PlayNow(menuOpeningMusic, false, MusicPhase.MenuOpening, musicFadeSeconds, musicFadeSeconds);
                Queue(menuLoopMusic, MusicPhase.MenuLoop);
            }
            else PlayNow(menuLoopMusic, true, MusicPhase.MenuLoop, musicFadeSeconds, musicFadeSeconds);
        }

        bool InMenu => phase == MusicPhase.MenuOpening || phase == MusicPhase.MenuLoop;

        void Bind(GameState newState)
        {
            onMenu = false;
            if (musicStarted && InMenu)
                StartGameplayMusic();
            // A new run starts on an empty board.
            if (phase == MusicPhase.Speedup || phase == MusicPhase.Intense)
                PlayNow(mainMusic, true, MusicPhase.Main, calmFadeSeconds, calmFadeSeconds);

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

            if (music[0] == null || music[1] == null)
                return;

            FollowQueue();
            FollowBoard();

            // The title screen's music plays at full volume, even over a run that ended.
            bool quiet = state != null && !InMenu && (state.IsPaused || state.IsOver);
            masterVolume = Mathf.MoveTowards(masterVolume, musicMuted ? 0f : musicVolume * (quiet ? quietMusicShare : 1f),
                Time.unscaledDeltaTime / musicFadeSeconds);
            for (int i = 0; i < 2; i++)
            {
                musicGain[i] = Mathf.MoveTowards(musicGain[i], gainTarget[i], gainSpeed[i] * Time.unscaledDeltaTime);
                music[i].volume = masterVolume * musicGain[i];
                // A faded-out clip stops, freeing its source for the next one.
                if (i != current && musicGain[i] <= 0f && gainTarget[i] <= 0f && music[i].isPlaying && !(pendingScheduled && i != current))
                    music[i].Stop();
            }
        }

        float masterVolume;
        // On the title screen after a run, until the next run starts.
        bool onMenu;

        void StartMusic()
        {
            musicStarted = true;
            if ((state == null || onMenu) && (menuOpeningMusic != null || menuLoopMusic != null))
            {
                if (menuOpeningMusic != null)
                {
                    PlayNow(menuOpeningMusic, false, MusicPhase.MenuOpening, 0f, 0f);
                    Queue(menuLoopMusic, MusicPhase.MenuLoop);
                }
                else PlayNow(menuLoopMusic, true, MusicPhase.MenuLoop, 0f, 0f);
                return;
            }
            StartGameplayMusic();
        }

        void StartGameplayMusic()
        {
            if (openingMusic != null)
            {
                PlayNow(openingMusic, false, MusicPhase.Opening, speedupFadeSeconds, speedupFadeSeconds);
                Queue(mainMusic, MusicPhase.Main);
            }
            else
            {
                PlayNow(mainMusic, true, MusicPhase.Main, speedupFadeSeconds, speedupFadeSeconds);
            }
        }

        /// <summary>Speeds up when the board is crowded, calms down when it has thinned out.</summary>
        void FollowBoard()
        {
            // On the title screen the music doesn't follow the run left behind it.
            if (!musicStarted || state == null || intenseMusic == null || InMenu)
                return;
            int users = state.Users.Count;
            bool calm = phase == MusicPhase.Opening || phase == MusicPhase.Main;
            if (calm && users >= intenseAtUsers)
            {
                if (speedupMusic != null)
                {
                    PlayNow(speedupMusic, false, MusicPhase.Speedup, 0f, speedupFadeSeconds);
                    Queue(intenseMusic, MusicPhase.Intense);
                }
                else
                {
                    PlayNow(intenseMusic, true, MusicPhase.Intense, speedupFadeSeconds, speedupFadeSeconds);
                }
            }
            else if (!calm && users < calmBelowUsers)
            {
                PlayNow(mainMusic, true, MusicPhase.Main, calmFadeSeconds, calmFadeSeconds);
            }
        }

        /// <summary>Starts a clip on the free source now, fading it in and the playing one out.</summary>
        void PlayNow(AudioClip clip, bool loop, MusicPhase newPhase, float fadeIn, float fadeOut)
        {
            if (clip == null || music[0] == null || music[1] == null)
                return;
            CancelQueue();
            int next = 1 - current;
            var source = music[next];
            source.Stop();
            source.clip = clip;
            source.loop = loop;
            source.Play();
            musicGain[next] = fadeIn > 0f ? 0f : 1f;
            FadeTo(next, 1f, fadeIn);
            FadeTo(current, 0f, fadeOut);
            current = next;
            phase = newPhase;
        }

        /// <summary>Lines up a loop to start the moment the clip playing now (not looping) ends.</summary>
        void Queue(AudioClip clip, MusicPhase newPhase)
        {
            pendingClip = clip;
            pendingPhase = newPhase;
            pendingScheduled = false;
        }

        void CancelQueue()
        {
            if (pendingScheduled)
                music[1 - current].Stop();
            pendingClip = null;
            pendingScheduled = false;
        }

        void FollowQueue()
        {
            if (pendingClip == null)
                return;
            var playing = music[current];
            int next = 1 - current;
            var source = music[next];

            // Schedule once the other source has finished fading out what it played before.
            if (!pendingScheduled && (!source.isPlaying || musicGain[next] <= 0f) && playing.isPlaying)
            {
                source.Stop();
                source.clip = pendingClip;
                source.loop = true;
                double end = AudioSettings.dspTime + (double)(playing.clip.samples - playing.timeSamples) / playing.clip.frequency;
                source.PlayScheduled(end);
                musicGain[next] = 1f;
                FadeTo(next, 1f, 0f);
                pendingScheduled = true;
                return;
            }

            // The clip ended: the scheduled loop has taken over, or, if there was no time to schedule
            // it (an unfocused tab), it starts now.
            if (!playing.isPlaying)
            {
                if (!pendingScheduled)
                {
                    source.Stop();
                    source.clip = pendingClip;
                    source.loop = true;
                    source.Play();
                    musicGain[next] = 1f;
                    FadeTo(next, 1f, 0f);
                }
                current = next;
                phase = pendingPhase;
                pendingClip = null;
                pendingScheduled = false;
            }
        }

        void FadeTo(int index, float gain, float seconds)
        {
            gainTarget[index] = gain;
            gainSpeed[index] = seconds > 0f ? 1f / seconds : float.PositiveInfinity;
            if (seconds <= 0f)
                musicGain[index] = gain;
        }

        void OnDestroy()
        {
            if (manager != null)
            {
                manager.GameStarted -= Bind;
                manager.MainMenuShown -= OnMainMenuShown;
            }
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

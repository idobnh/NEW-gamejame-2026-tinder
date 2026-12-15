namespace Jam.View
{
    public enum SoundEvent
    {
        CardPickup,
        CardDropEmpty,
        PerfectMatch,
        PartialMatch,
        BadMatch,
        UserAboutToLeave,
        UserLeft,
        UserArrived,
        BoardGrew,
        GameOver,
        ButtonClick,
        BoardShrank,
        BoardClick,
        CupidTalk,
    }

    /// <summary>
    /// The one way to play a sound. The board calls it for pickup, drop on empty space,
    /// about-to-leave and board growth and shrinking, and the tutorial for Cupid's talking sound; the audio
    /// manager plays the rest from GameState events.
    /// </summary>
    public static class GameAudio
    {
        /// <summary>Plays the sound's clip, if the sound library has one.</summary>
        public static void Play(SoundEvent sound)
        {
            if (AudioManager.Instance != null)
                AudioManager.Instance.Play(sound);
        }
    }
}

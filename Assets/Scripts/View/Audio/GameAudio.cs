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
    }

    /// <summary>
    /// The one way to play a sound. The board calls it for pickup, drop on empty space,
    /// about-to-leave and board growth; the audio manager plays the rest from GameState events.
    /// </summary>
    public static class GameAudio
    {
        /// <summary>Stub: silent until the audio manager exists (step A9).</summary>
        public static void Play(SoundEvent sound)
        {
        }
    }
}

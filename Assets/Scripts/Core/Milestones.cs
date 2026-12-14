using System;
using System.Collections.Generic;
using System.Linq;

namespace Jam.Core
{
    /// <summary>
    /// The money milestones (set on the GameManager). When the money reaches the next one, the
    /// run is held (GameState.IsHeld) while the milestone screen is up; Continue lets it go on. Each
    /// milestone shows once a run; money that jumps past several at once shows only the highest. Waits
    /// while the run is paused, over, or already held (Cupid talking), so nothing else is cut short.
    /// </summary>
    public sealed class Milestones
    {
        readonly GameState state;
        readonly float[] amounts;
        int next;

        /// <param name="amounts">The money amounts, in any order; amounts of 0 or less are ignored.</param>
        public Milestones(GameState state, IEnumerable<float> amounts)
        {
            this.state = state ?? throw new ArgumentNullException(nameof(state));
            this.amounts = (amounts ?? Array.Empty<float>()).Where(a => a > 0f).Distinct().OrderBy(a => a).ToArray();
        }

        /// <summary>The milestone screen is up and the run is held for it.</summary>
        public bool IsShowing { get; private set; }

        /// <summary>The milestone last reached, or 0 before the first.</summary>
        public float Reached { get; private set; }

        /// <summary>The next milestone to reach, or null once they're all reached (or there are none).</summary>
        public float? Next => next < amounts.Length ? amounts[next] : null;

        /// <summary>A milestone was just reached; the run is now held.</summary>
        public event Action<float> MilestoneReached;

        /// <summary>Checks the money. Call every frame after GameState.Tick.</summary>
        public void Tick()
        {
            if (IsShowing || state.IsOver || state.IsPaused || state.IsHeld)
                return;
            if (next >= amounts.Length || state.Money < amounts[next])
                return;
            while (next < amounts.Length && state.Money >= amounts[next])
                Reached = amounts[next++];
            IsShowing = true;
            state.IsHeld = true;
            MilestoneReached?.Invoke(Reached);
        }

        /// <summary>The player plays on: the run goes on from where it stopped.</summary>
        public void Continue()
        {
            if (!IsShowing)
                return;
            IsShowing = false;
            state.IsHeld = false;
        }
    }
}

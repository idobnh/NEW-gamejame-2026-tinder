using System.Collections.Generic;
using UnityEngine;

namespace Jam.View
{
    /// <summary>
    /// Every portrait a card can show. Filled by Jam > Refresh Portraits from the sprites in
    /// Assets/Art/Portraits (the artists' work) and Assets/Art/Generated/Placeholders. Cards use the
    /// artists' portraits once there are any, and the placeholders until then.
    /// </summary>
    [CreateAssetMenu(menuName = "Jam/Portrait Library")]
    public sealed class PortraitLibrary : ScriptableObject
    {
        [Tooltip("Artists' portraits. Filled by Jam > Refresh Portraits.")]
        public List<Sprite> portraits = new();
        [Tooltip("Generated silhouettes, used while there are no portraits. Filled by Jam > Refresh Portraits.")]
        public List<Sprite> placeholders = new();

        /// <summary>The portraits to draw from: the artists' if there are any, else the placeholders.</summary>
        public IReadOnlyList<Sprite> Pool => portraits.Count > 0 ? portraits : placeholders;
    }

    /// <summary>
    /// Hands out portraits: a random one no card on the board is using, or, when every one is in
    /// use, the one handed out longest ago. Asked for the least recent, it hands out the free one
    /// handed out longest ago, so a run of those never repeats a face before the pool is used up.
    /// </summary>
    internal sealed class PortraitPicker
    {
        private readonly Dictionary<Sprite, int> inUse = new();
        private readonly Dictionary<Sprite, long> lastHandedOut = new();
        private readonly List<Sprite> free = new();
        private long clock;

        public Sprite Take(IReadOnlyList<Sprite> pool, bool leastRecent = false)
        {
            free.Clear();
            Sprite oldest = null;
            long oldestTime = long.MaxValue, oldestFreeTime = long.MaxValue;
            foreach (var sprite in pool)
            {
                if (sprite == null) continue;
                long time = lastHandedOut.TryGetValue(sprite, out var t) ? t : -1;
                if (!inUse.ContainsKey(sprite))
                {
                    // Least recent: only the free ones handed out longest ago (never, at first).
                    if (leastRecent && time < oldestFreeTime) free.Clear();
                    if (!leastRecent || time <= oldestFreeTime)
                    {
                        free.Add(sprite);
                        oldestFreeTime = time;
                    }
                }
                if (time < oldestTime)
                {
                    oldestTime = time;
                    oldest = sprite;
                }
            }

            var chosen = free.Count > 0 ? free[Random.Range(0, free.Count)] : oldest;
            if (chosen == null) return null;
            inUse[chosen] = inUse.TryGetValue(chosen, out var count) ? count + 1 : 1;
            lastHandedOut[chosen] = ++clock;
            return chosen;
        }

        public void Release(Sprite sprite)
        {
            if (sprite == null || !inUse.TryGetValue(sprite, out var count)) return;
            if (count > 1) inUse[sprite] = count - 1;
            else inUse.Remove(sprite);
        }

        /// <summary>Forgets what is in use, for a new run. How recently each was used is kept.</summary>
        public void ReleaseAll() => inUse.Clear();
    }
}

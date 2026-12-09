using System.Text;
using Jam.Core;
using TMPro;
using UnityEngine;

namespace Jam.View
{
    /// <summary>The F1 stats overlay for playtests. On the DebugOverlay prefab.</summary>
    public sealed class DebugOverlayView : MonoBehaviour
    {
        [SerializeField] TMP_Text text;

        readonly StringBuilder builder = new StringBuilder();

        public void Show(GameState state, GameManager manager)
        {
            var byTraitCount = new int[state.MaxTraitsPerUser + 1];
            foreach (var user in state.Users)
                byTraitCount[Mathf.Min(user.Traits.Count, state.MaxTraitsPerUser)]++;

            var stats = state.Stats;
            builder.Clear();
            builder.Append("Users by trait count: ");
            for (var count = 1; count < byTraitCount.Length; count++)
                builder.Append(count).Append(": ").Append(byTraitCount[count]).Append(count < byTraitCount.Length - 1 ? "  |  " : "\n");
            builder.Append("Spawn interval: ").Append(state.SpawnInterval.ToString("0.00")).Append(" s\n");
            builder.Append("Speed: x").Append(manager.Speed).Append("  |  Seed: ").Append(state.Seed).Append('\n');
            builder.Append("Perfect ").Append(stats.PerfectMatches)
                .Append("  |  Partial ").Append(stats.PartialMatches)
                .Append("  |  Bad ").Append(stats.BadMatches)
                .Append("  |  Churned ").Append(stats.UsersChurned).Append('\n');
            builder.Append("Peak users ").Append(stats.PeakUsers)
                .Append("  |  Reached max traits ").Append(stats.UsersReachedMaxTraits).Append('\n');
            builder.Append("F1 hide  |  +/- speed  |  N spawn");
            text.SetText(builder);
        }
    }
}

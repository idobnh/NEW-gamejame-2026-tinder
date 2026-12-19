using TMPro;
using UnityEngine;

namespace Jam.View
{
    /// <summary>
    /// Animates letters in as a typewriter reveals them: each starts a little low and faded, hops up
    /// past its place and settles. Letters revealed together (a press that finishes the line) ripple in
    /// one after another. Can also send a gentle hop through the letters again every few seconds, once
    /// they are all in (a waiting prompt). Works on any TMP text revealed through maxVisibleCharacters;
    /// put it on the text's GameObject. Unscaled time. Purely visual: the text's layout never moves.
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    public sealed class TextReveal : MonoBehaviour
    {
        [Tooltip("Seconds one letter takes to hop in and settle.")]
        [SerializeField, Min(0.01f)] private float hopSeconds = 0.3f;
        [Tooltip("How far below its place a letter starts, in ems.")]
        [SerializeField] private float startDepth = 0.22f;
        [Tooltip("How far above its place a letter hops before settling, in ems.")]
        [SerializeField] private float hopHeight = 0.12f;
        [Tooltip("Share of the hop over which the letter fades in.")]
        [SerializeField, Range(0.01f, 1f)] private float fadeShare = 0.35f;

        [Header("Letters revealed together")]
        [Tooltip("Seconds between letters revealed at the same moment, so they ripple in...")]
        [SerializeField, Min(0f)] private float rippleStep = 0.03f;
        [Tooltip("...but the whole ripple takes at most this long, however many letters.")]
        [SerializeField, Min(0f)] private float rippleMaxSeconds = 0.35f;

        [Header("Again and again")]
        [Tooltip("Once all the letters are in, a hop runs through them again every this many seconds. 0 for never.")]
        [SerializeField, Min(0f)] private float repeatSeconds;
        [Tooltip("Seconds between one letter's hop and the next's, as it runs through them.")]
        [SerializeField, Min(0f)] private float repeatStep = 0.04f;
        [Tooltip("How high a letter hops then, in ems. No fade, no start below: just up and back.")]
        [SerializeField] private float repeatHeight = 0.15f;

        private TMP_Text text;
        private float[] revealedAt = new float[0];
        private int shown;
        private float repeatFrom;
        private string lastText;

        private void Awake() => text = GetComponent<TMP_Text>();

        private void OnEnable()
        {
            shown = 0;
            lastText = null;
        }

        private void LateUpdate()
        {
            float now = Time.unscaledTime;
            text.ForceMeshUpdate();
            var info = text.textInfo;
            int count = info.characterCount;
            int visible = Mathf.Min(text.maxVisibleCharacters, count);

            // New text, or fewer letters than last frame: a new line has started.
            if (!ReferenceEquals(text.text, lastText) || visible < shown)
            {
                lastText = text.text;
                if (revealedAt.Length != count) revealedAt = new float[count];
                shown = 0;
            }
            if (visible > shown)
            {
                repeatFrom = float.PositiveInfinity;
                int added = visible - shown;
                float step = added > 1 ? Mathf.Min(rippleStep, rippleMaxSeconds / added) : 0f;
                for (int i = shown; i < visible; i++)
                    revealedAt[i] = now + (i - shown) * step;
                shown = visible;
            }

            bool changed = false;
            float em = text.fontSize;
            if (repeatSeconds > 0f && visible > 0)
            {
                // The next run starts a while after the last letter has settled, or after the last run.
                float settled = revealedAt[visible - 1] + hopSeconds;
                if (float.IsPositiveInfinity(repeatFrom)) repeatFrom = settled + repeatSeconds;
                else if (now >= repeatFrom + (visible - 1) * repeatStep + hopSeconds + repeatSeconds)
                    repeatFrom += (visible - 1) * repeatStep + hopSeconds + repeatSeconds;
            }
            for (int i = 0; i < visible; i++)
            {
                var c = info.characterInfo[i];
                if (!c.isVisible) continue;
                float age = (now - revealedAt[i]) / hopSeconds;
                float offset, alpha = 1f;
                if (age < 1f)
                {
                    offset = Hop(Mathf.Max(age, 0f)) * em;
                    alpha = age <= 0f ? 0f : Mathf.Clamp01(age / fadeShare);
                }
                else
                {
                    float again = repeatSeconds > 0f ? (now - repeatFrom - i * repeatStep) / hopSeconds : -1f;
                    if (again <= 0f || again >= 1f) continue;
                    offset = Mathf.Sin(again * Mathf.PI) * repeatHeight * em;
                }

                var mesh = info.meshInfo[c.materialReferenceIndex];
                int v = c.vertexIndex;
                for (int k = 0; k < 4; k++)
                {
                    mesh.vertices[v + k] += new Vector3(0f, offset, 0f);
                    var colour = mesh.colors32[v + k];
                    colour.a = (byte)(colour.a * alpha);
                    mesh.colors32[v + k] = colour;
                }
                changed = true;
            }
            if (changed)
                text.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices | TMP_VertexDataUpdateFlags.Colors32);
        }

        /// <summary>From below to above its place and back down to it, as t goes 0 to 1, in ems.</summary>
        private float Hop(float t)
        {
            const float peak = 0.45f;
            if (t < peak) return Mathf.Lerp(-startDepth, hopHeight, Ease.OutQuad(t / peak));
            return Mathf.Lerp(hopHeight, 0f, Ease.InOutSine((t - peak) / (1f - peak)));
        }
    }
}

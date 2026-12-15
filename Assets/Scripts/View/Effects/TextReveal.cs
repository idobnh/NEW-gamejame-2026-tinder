using TMPro;
using UnityEngine;

namespace Jam.View
{
    /// <summary>
    /// Animates letters in as a typewriter reveals them, in one of three styles: Pink Ink (each new
    /// letter appears in hot pink and cools to its own colour, like fresh ink; nothing moves), Jelly
    /// Pop (each pops in from small with a squash-and-stretch wobble, on its own line) or Hop (each
    /// starts a little low and faded, hops up past its place and settles). Letters revealed together (a click
    /// that finishes the line, a punchline) ripple in one after another. Words inside a link with the Wave Link ID
    /// keep a gentle wave once written. Works on any TMP text revealed through maxVisibleCharacters;
    /// put it on the text's GameObject. Unscaled time. Purely visual: the text's layout never moves.
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    public sealed class TextReveal : MonoBehaviour
    {
        public enum Style { PinkInk, JellyPop, Hop }

        [Tooltip("How each letter comes in. Can be changed while playing.")]
        [SerializeField] private Style style = Style.PinkInk;

        [Header("Pink ink")]
        [Tooltip("The colour a new letter appears in: the game's hot pink.")]
        [SerializeField] private Color inkColour = new Color32(0xFF, 0x49, 0xA9, 0xFF);
        [Tooltip("Seconds a new letter takes to cool from the ink colour to its own.")]
        [SerializeField, Min(0.01f)] private float inkSeconds = 0.55f;
        [Tooltip("Share of that time it stays fully pink before it starts cooling.")]
        [SerializeField, Range(0f, 0.9f)] private float inkHoldShare = 0.2f;
        [Tooltip("Seconds a new letter takes to fade in. Short, so it seems to appear at once.")]
        [SerializeField, Min(0f)] private float inkFadeSeconds = 0.06f;

        [Header("Jelly pop")]
        [Tooltip("Seconds one letter takes to pop in and stop wobbling.")]
        [SerializeField, Min(0.01f)] private float jellySeconds = 0.32f;
        [Tooltip("How much a letter stretches and squashes: 0.35 starts it 35% taller and thinner.")]
        [SerializeField, Range(0f, 1f)] private float jellyStretch = 0.35f;
        [Tooltip("Share of the pop over which the letter fades in.")]
        [SerializeField, Range(0.01f, 1f)] private float jellyFadeShare = 0.25f;

        [Header("Hop")]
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

        [Header("Wave")]
        [Tooltip("Letters inside <link=\"ID\"> with this ID wave once written. Empty for none.")]
        [SerializeField] private string waveLink = "keyword";
        [Tooltip("How far the waving letters rise and fall, in ems, and how long one wave takes.")]
        [SerializeField] private float waveHeight = 0.06f;
        [SerializeField, Min(0.1f)] private float waveSeconds = 1.4f;
        [Tooltip("How far behind its neighbour each letter is in the wave, in turns.")]
        [SerializeField] private float waveSpread = 0.08f;

        private TMP_Text text;
        private float[] revealedAt = new float[0];
        private bool[] waves = new bool[0];
        private int shown;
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
                FindWaves(info, count);
                shown = 0;
            }
            if (visible > shown)
            {
                int added = visible - shown;
                float step = added > 1 ? Mathf.Min(rippleStep, rippleMaxSeconds / added) : 0f;
                for (int i = shown; i < visible; i++)
                    revealedAt[i] = now + (i - shown) * step;
                shown = visible;
            }

            bool changed = false;
            float em = text.fontSize;
            float seconds = style switch
            {
                Style.PinkInk => inkSeconds,
                Style.JellyPop => jellySeconds,
                _ => hopSeconds,
            };
            Color32 ink = inkColour;
            for (int i = 0; i < visible; i++)
            {
                var c = info.characterInfo[i];
                if (!c.isVisible) continue;
                float age = (now - revealedAt[i]) / seconds;
                float offset = 0f;
                float alpha = 1f;
                float inked = 0f;
                var scale = Vector2.one;
                if (age < 1f)
                {
                    float a = Mathf.Max(age, 0f);
                    if (style == Style.PinkInk)
                    {
                        // Icons keep their own colours: only the letters are inked.
                        if (c.elementType == TMP_TextElementType.Character)
                            inked = 1f - Ease.InOutSine(Mathf.Clamp01((a - inkHoldShare) / (1f - inkHoldShare)));
                        float shown = now - revealedAt[i];
                        alpha = shown <= 0f ? 0f : inkFadeSeconds <= 0f ? 1f : Mathf.Clamp01(shown / inkFadeSeconds);
                    }
                    else if (style == Style.JellyPop)
                    {
                        scale = Jelly(a);
                        alpha = age <= 0f ? 0f : Mathf.Clamp01(age / jellyFadeShare);
                    }
                    else
                    {
                        offset = Hop(a) * em;
                        alpha = age <= 0f ? 0f : Mathf.Clamp01(age / fadeShare);
                    }
                }
                else if (waves[i])
                {
                    float turn = (now - revealedAt[i] - seconds) / waveSeconds - i * waveSpread;
                    // Eased in from the end of the reveal, so the wave starts at rest.
                    float ease = Mathf.Clamp01((now - revealedAt[i] - seconds) / (waveSeconds * 0.5f));
                    offset = Mathf.Sin(turn * Mathf.PI * 2f) * waveHeight * em * ease;
                }
                if (offset == 0f && alpha >= 1f && inked <= 0f && scale == Vector2.one) continue;

                var mesh = info.meshInfo[c.materialReferenceIndex];
                int v = c.vertexIndex;
                var shift = new Vector3(0f, offset, 0f);
                // Scaled about the middle of the letter's foot, so it grows up out of its line.
                var pivot = new Vector3((c.bottomLeft.x + c.bottomRight.x) * 0.5f, c.baseLine, 0f);
                for (int k = 0; k < 4; k++)
                {
                    var p = mesh.vertices[v + k] - pivot;
                    mesh.vertices[v + k] = pivot + new Vector3(p.x * scale.x, p.y * scale.y, p.z) + shift;
                    var colour = mesh.colors32[v + k];
                    byte own = colour.a;
                    if (inked > 0f) colour = Color32.Lerp(colour, ink, inked);
                    colour.a = (byte)(own * alpha);
                    mesh.colors32[v + k] = colour;
                }
                changed = true;
            }
            if (changed)
                text.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices | TMP_VertexDataUpdateFlags.Colors32);
        }

        /// <summary>
        /// Width and height of a popping letter as t goes 0 to 1: it grows from nothing, first tall and
        /// thin, then wide and short, then a smaller tall, settling at its own size.
        /// </summary>
        private Vector2 Jelly(float t)
        {
            float grow = Ease.OutBack(Mathf.Clamp01(t / 0.45f));
            float wobble = jellyStretch * (1f - t) * (1f - t) * Mathf.Cos(3f * Mathf.PI * t);
            return new Vector2(grow * (1f - wobble), grow * (1f + wobble));
        }

        /// <summary>From below to above its place and back down to it, as t goes 0 to 1, in ems.</summary>
        private float Hop(float t)
        {
            const float peak = 0.45f;
            if (t < peak) return Mathf.Lerp(-startDepth, hopHeight, Ease.OutQuad(t / peak));
            return Mathf.Lerp(hopHeight, 0f, Ease.InOutSine((t - peak) / (1f - peak)));
        }

        private void FindWaves(TMP_TextInfo info, int count)
        {
            if (waves.Length != count) waves = new bool[count];
            else System.Array.Clear(waves, 0, count);
            if (string.IsNullOrEmpty(waveLink)) return;
            for (int l = 0; l < info.linkCount; l++)
            {
                var link = info.linkInfo[l];
                if (link.GetLinkID() != waveLink) continue;
                for (int i = link.linkTextfirstCharacterIndex; i < link.linkTextfirstCharacterIndex + link.linkTextLength && i < count; i++)
                    waves[i] = true;
            }
        }
    }
}

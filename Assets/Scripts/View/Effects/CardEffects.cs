using System.Collections.Generic;
using Jam.Core;
using UnityEngine;

namespace Jam.View
{
    /// <summary>
    /// Match and churn effects on the board. Perfect: both cards slide together, a heart pops up and
    /// they shrink away. Partial: both bounce. Bad: both shake and a small cross pops up between them. Churn: the card greys out and shrinks
    /// away. Reputation changes float up as text. Moves the card root only; the card's own motion
    /// (CardMotion) works on its visual child, so the two don't fight.
    /// </summary>
    public sealed class CardEffects : MonoBehaviour
    {
        [Tooltip("Falls back to the BoardView in the scene when empty.")]
        [SerializeField] private BoardView board;

        [Header("Popups")]
        [SerializeField] private Popup heartPrefab;
        [Tooltip("Pops up between the two cards on a bad match.")]
        [SerializeField] private Popup crossPrefab;
        [SerializeField] private Popup textPrefab;
        [SerializeField] private Color gainColour = new Color(0.30f, 0.85f, 0.45f);
        [SerializeField] private Color lossColour = new Color(0.95f, 0.35f, 0.35f);
        [Tooltip("Where the reputation text starts, relative to the card or pair.")]
        [SerializeField] private Vector3 textOffset = new Vector3(0f, 0.8f, 0f);

        [Header("Perfect")]
        [Min(0)] [SerializeField] private float slideSeconds = 0.18f;
        [Tooltip("How far each card slides toward the midpoint: 1 meets in the middle.")]
        [Range(0, 1)] [SerializeField] private float slideShare = 0.7f;
        [Min(0.01f)] [SerializeField] private float vanishSeconds = 0.32f;

        [Header("Partial")]
        [Min(0.01f)] [SerializeField] private float bounceSeconds = 0.25f;
        [SerializeField] private float bounceScale = 1.12f;

        [Header("Bad")]
        [Min(0.01f)] [SerializeField] private float shakeSeconds = 0.25f;
        [Tooltip("Sideways reach of the shake, in world units.")]
        [SerializeField] private float shakeDistance = 0.09f;
        [Min(1)] [SerializeField] private int shakeCycles = 3;

        [Header("Churn")]
        [Min(0.01f)] [SerializeField] private float greySeconds = 0.12f;
        [Min(0.01f)] [SerializeField] private float churnVanishSeconds = 0.3f;
        [SerializeField] private Color churnGrey = new Color(0.42f, 0.42f, 0.45f);

        private readonly Tweener tweener = new();
        private readonly HashSet<CardView> pairedExits = new();
        private GameState state;
        private float lastReputation;

        private void Awake()
        {
            if (board == null) board = FindAnyObjectByType<BoardView>();
            if (board == null)
            {
                Debug.LogError("CardEffects found no BoardView.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            if (board == null) return;
            board.CardsMatched += OnMatched;
            board.CardLeaving += OnLeaving;
        }

        private void OnDisable()
        {
            if (board == null) return;
            board.CardsMatched -= OnMatched;
            board.CardLeaving -= OnLeaving;
        }

        private void Update()
        {
            TrackRun();
            // Reputation only changes inside the events handled below, so the value seen each
            // frame is the baseline for the next change.
            if (state != null) lastReputation = state.Reputation;
            tweener.Update(Time.deltaTime);
        }

        /// <summary>A new run destroys every card, so forget what was playing.</summary>
        private void TrackRun()
        {
            if (board.State == state) return;
            state = board.State;
            tweener.Clear();
            pairedExits.Clear();
            if (state != null) lastReputation = state.Reputation;
        }

        private void OnMatched(MatchOutcome outcome, CardView a, CardView b)
        {
            TrackRun();
            switch (outcome.Result)
            {
                case MatchResult.Perfect:
                    // Both cards leave right after this; OnLeaving skips them.
                    pairedExits.Add(a);
                    pairedExits.Add(b);
                    var middle = (a.transform.position + b.transform.position) * 0.5f;
                    ShowReputationChange(middle);
                    SlideAndVanish(a, middle, heart: true);
                    SlideAndVanish(b, middle, heart: false);
                    break;
                case MatchResult.Partial:
                    Bounce(a);
                    Bounce(b);
                    break;
                case MatchResult.Bad:
                    Shake(a);
                    Shake(b);
                    if (crossPrefab != null)
                        Instantiate(crossPrefab, transform).Play((a.transform.position + b.transform.position) * 0.5f);
                    break;
            }
        }

        private void OnLeaving(CardView card)
        {
            TrackRun();
            if (pairedExits.Remove(card)) return;

            // Churned.
            tweener.CancelAll(card);
            ShowReputationChange(card.transform.position);
            var tint = new CardTint(card);
            tweener.Add(card, Tweener.Channel.Colour, greySeconds, t => tint.Apply(1f, churnGrey, Ease.OutQuad(t)));
            var startScale = card.transform.localScale;
            tweener.Add(card, Tweener.Channel.Scale, churnVanishSeconds, t =>
            {
                float e = Ease.InBack(t);
                card.transform.localScale = startScale * Mathf.Max(0f, 1f - e);
                tint.Apply(1f - Ease.InQuad(t), churnGrey, 1f);
            }, () => board.Retire(card), greySeconds);
        }

        private void SlideAndVanish(CardView card, Vector3 middle, bool heart)
        {
            tweener.CancelAll(card);
            var from = card.transform.position;
            var to = Vector3.Lerp(from, middle, slideShare);
            tweener.Add(card, Tweener.Channel.Position, slideSeconds, t =>
                card.transform.position = Vector3.Lerp(from, to, Ease.OutQuad(t)), () =>
            {
                if (heart && heartPrefab != null) Instantiate(heartPrefab, transform).Play(middle);
            });

            var tint = new CardTint(card);
            var startScale = card.transform.localScale;
            tweener.Add(card, Tweener.Channel.Scale, vanishSeconds, t =>
            {
                card.transform.localScale = startScale * Mathf.Max(0f, 1f - Ease.InBack(t));
                tint.Apply(1f - Ease.InQuad(t), Color.white, 0f);
            }, () => board.Retire(card), slideSeconds);
        }

        private void Bounce(CardView card)
        {
            tweener.Cancel(card, Tweener.Channel.Scale);
            card.transform.localScale = Vector3.one;
            tweener.Add(card, Tweener.Channel.Scale, bounceSeconds, t =>
                card.transform.localScale = Vector3.one * Mathf.LerpUnclamped(1f, bounceScale, Mathf.Sin(Mathf.PI * t)));
        }

        private void Shake(CardView card)
        {
            tweener.Cancel(card, Tweener.Channel.Position);
            // Applied as a change from last frame's offset, so push-apart can still move the card.
            float applied = 0f;
            tweener.Add(card, Tweener.Channel.Position, shakeSeconds, t =>
            {
                float offset = Mathf.Sin(t * shakeCycles * 2f * Mathf.PI) * shakeDistance * (1f - t);
                card.transform.localPosition += Vector3.right * (offset - applied);
                applied = offset;
            });
        }

        private void ShowReputationChange(Vector3 position)
        {
            if (state == null) return;
            float change = state.Reputation - lastReputation;
            lastReputation = state.Reputation;
            int rounded = Mathf.RoundToInt(change);
            if (rounded == 0 || textPrefab == null) return;
            var label = rounded > 0 ? $"+{rounded}" : $"−{-rounded}";
            Instantiate(textPrefab, transform).Play(position + textOffset, label, rounded > 0 ? gainColour : lossColour);
        }

        /// <summary>Fades and greys every sprite on a card, from the colours it had when the effect began.</summary>
        private readonly struct CardTint
        {
            private readonly SpriteRenderer[] renderers;
            private readonly Color[] colours;

            public CardTint(CardView card)
            {
                renderers = card.GetComponentsInChildren<SpriteRenderer>();
                colours = new Color[renderers.Length];
                for (int i = 0; i < renderers.Length; i++) colours[i] = renderers[i].color;
            }

            public void Apply(float alpha, Color grey, float greyAmount)
            {
                for (int i = 0; i < renderers.Length; i++)
                {
                    if (renderers[i] == null) continue;
                    var original = colours[i];
                    float luminance = original.r * 0.3f + original.g * 0.59f + original.b * 0.11f;
                    var greyed = new Color(grey.r * luminance * 1.6f, grey.g * luminance * 1.6f, grey.b * luminance * 1.6f);
                    var colour = Color.Lerp(original, greyed, greyAmount);
                    colour.a = original.a * alpha;
                    renderers[i].color = colour;
                }
            }
        }
    }
}

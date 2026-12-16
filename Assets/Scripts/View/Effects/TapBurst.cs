using System.Collections.Generic;
using UnityEngine;

namespace Jam.View
{
    /// <summary>
    /// A knock on the table where the player clicks the empty board, so the board feels like a physical
    /// table (as Hearthstone's boards answer a poke): nearby cards jolt (CardView.Bump: a small hop, a
    /// wobble and a nudge away, the closer the more; only their pictures move), a soft faint dent spreads
    /// under the finger, and a few specks of dust puff out and settle. On the Board, next to the
    /// CardDragger that reports the taps. Unscaled time, as the tutorial changes Time.timeScale.
    /// </summary>
    [RequireComponent(typeof(CardDragger), typeof(BoardView))]
    public sealed class TapBurst : MonoBehaviour
    {
        [Tooltip("A white soft round spot, 1 unit across at scale 1; tinted for the dent and the dust.")]
        [SerializeField] Sprite puff;
        [Tooltip("Above the table, below the cards (theirs start at 0).")]
        [SerializeField] int sortingOrder = -10;
        [SerializeField, Min(0.05f)] float seconds = 0.45f;

        [Header("Cards")]
        [Tooltip("Cards whose centre is this close, in world units, jolt; the closer, the harder.")]
        [SerializeField, Min(0f)] float reach = 2.4f;

        [Header("Dent")]
        [SerializeField] Color dentColour = new Color32(0x1F, 0x1F, 0x1F, 255);
        [SerializeField, Range(0f, 1f)] float dentOpacity = 0.1f;
        [Tooltip("Width across at the start and the end, in world units.")]
        [SerializeField] Vector2 dentSize = new Vector2(0.12f, 0.42f);

        [Header("Dust")]
        [Tooltip("The table's scratches are white.")]
        [SerializeField] Color dustColour = Color.white;
        [SerializeField, Range(0f, 1f)] float dustOpacity = 0.85f;
        [SerializeField, Range(0, 12)] int dustCount = 6;
        [Tooltip("How far a speck travels, at least and at most, in world units.")]
        [SerializeField] Vector2 dustDistance = new Vector2(0.12f, 0.26f);
        [Tooltip("A speck's width at the start, at least and at most; it shrinks to nothing.")]
        [SerializeField] Vector2 dustSize = new Vector2(0.05f, 0.08f);

        sealed class Speck
        {
            public SpriteRenderer renderer;
            public Vector2 direction;
            public float distance, size;
        }

        sealed class Burst
        {
            public Transform root;
            public SpriteRenderer dent;
            public Speck[] dust;
            public float age;
        }

        CardDragger dragger;
        BoardView board;
        readonly List<Burst> bursts = new List<Burst>();
        readonly Stack<Burst> spare = new Stack<Burst>();

        void Awake()
        {
            dragger = GetComponent<CardDragger>();
            board = GetComponent<BoardView>();
        }

        void OnEnable() => dragger.EmptyBoardTapped += Play;
        void OnDisable() => dragger.EmptyBoardTapped -= Play;

        /// <summary>Knocks on the table at this point.</summary>
        public void Play(Vector3 point)
        {
            KnockCards(point);

            var burst = spare.Count > 0 ? spare.Pop() : Make();
            burst.root.gameObject.SetActive(true);
            burst.root.position = new Vector3(point.x, point.y, transform.position.z);
            burst.age = 0f;
            // Each puff of dust is different: evenly around, each speck turned and sized a little at random.
            float turn = Random.value * 360f;
            for (int i = 0; i < burst.dust.Length; i++)
            {
                var speck = burst.dust[i];
                float angle = (turn + (i + Random.Range(-0.3f, 0.3f)) * 360f / burst.dust.Length) * Mathf.Deg2Rad;
                speck.direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                speck.distance = Random.Range(dustDistance.x, dustDistance.y);
                speck.size = Random.Range(dustSize.x, dustSize.y);
            }
            Apply(burst);
            bursts.Add(burst);
        }

        void KnockCards(Vector3 point)
        {
            if (reach <= 0f || board.Cards == null) return;
            foreach (var card in board.Cards)
            {
                Vector2 away = card.transform.position - point;
                float distance = away.magnitude;
                if (distance >= reach) continue;
                card.Bump(1f - distance / reach, away);
            }
        }

        void Update()
        {
            for (int i = bursts.Count - 1; i >= 0; i--)
            {
                var burst = bursts[i];
                burst.age += Time.unscaledDeltaTime;
                if (burst.age >= seconds)
                {
                    burst.root.gameObject.SetActive(false);
                    bursts.RemoveAt(i);
                    spare.Push(burst);
                    continue;
                }
                Apply(burst);
            }
        }

        void Apply(Burst burst)
        {
            float t = burst.age / seconds;
            float spread = 1f - (1f - t) * (1f - t) * (1f - t); // out cubic: fast, then settles

            // The dent: in at once, spreading as it fades.
            burst.dent.transform.localScale = Vector3.one * Mathf.Lerp(dentSize.x, dentSize.y, spread);
            burst.dent.color = Tinted(dentColour, dentOpacity * (1f - t));

            // The dust: flies out and slows, shrinking, fading over the second half.
            float fade = t < 0.5f ? 1f : 1f - (t - 0.5f) / 0.5f;
            foreach (var speck in burst.dust)
            {
                speck.renderer.transform.localPosition = speck.direction * (speck.distance * spread);
                speck.renderer.transform.localScale = Vector3.one * (speck.size * (1f - 0.6f * t));
                speck.renderer.color = Tinted(dustColour, dustOpacity * fade);
            }
        }

        static Color Tinted(Color colour, float alpha)
        {
            colour.a *= Mathf.Clamp01(alpha);
            return colour;
        }

        Burst Make()
        {
            var root = new GameObject("Tap").transform;
            root.SetParent(transform, false);
            var burst = new Burst { root = root, dent = Part("Dent", root, sortingOrder) };
            burst.dust = new Speck[dustCount];
            for (int i = 0; i < dustCount; i++)
                burst.dust[i] = new Speck { renderer = Part("Dust", root, sortingOrder + 1) };
            return burst;
        }

        SpriteRenderer Part(string name, Transform parent, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = puff;
            renderer.sortingOrder = order;
            return renderer;
        }
    }
}

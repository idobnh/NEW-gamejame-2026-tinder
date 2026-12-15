using System.Collections.Generic;
using UnityEngine;

namespace Jam.View
{
    /// <summary>
    /// A small cartoon "tap" where the player clicks the empty board: an ink ring ripples out and a few
    /// short strokes pop out from the fingertip, away from the pointing hand (up and to the left), then
    /// fade. On the Board, next to the CardDragger that reports the taps. Unscaled time, as the tutorial
    /// changes Time.timeScale.
    /// </summary>
    [RequireComponent(typeof(CardDragger))]
    public sealed class TapBurst : MonoBehaviour
    {
        [Tooltip("White ring, tinted with Colour; drawn 1 unit across at scale 1.")]
        [SerializeField] Sprite ring;
        [Tooltip("White stroke with round ends, tinted with Colour; 1 unit long at scale 1.")]
        [SerializeField] Sprite stroke;
        [SerializeField] Color colour = new Color32(0x1F, 0x1F, 0x1F, 255);
        [Tooltip("Above the table, below the cards (theirs start at 0).")]
        [SerializeField] int sortingOrder = -10;
        [SerializeField, Min(0.05f)] float seconds = 0.35f;

        [Header("Ring")]
        [Tooltip("Width across at the start and the end, in world units.")]
        [SerializeField] Vector2 ringSize = new Vector2(0.1f, 0.55f);
        [SerializeField, Range(0f, 1f)] float ringOpacity = 0.55f;

        [Header("Strokes")]
        [Tooltip("Directions of the strokes, in degrees (0 right, 90 up). The pointing hand is below and to the right of its fingertip, so they point away from it.")]
        [SerializeField] float[] strokeAngles = { 90f, 135f, 180f };
        [Tooltip("Distance of a stroke's middle from the tap, at the start and the end.")]
        [SerializeField] Vector2 strokeDistance = new Vector2(0.14f, 0.34f);
        [Tooltip("Length of a stroke at the start and the end.")]
        [SerializeField] Vector2 strokeLength = new Vector2(0.16f, 0.04f);
        [SerializeField, Min(0.001f)] float strokeWidth = 0.045f;

        sealed class Burst
        {
            public Transform root;
            public SpriteRenderer ring;
            public SpriteRenderer[] strokes;
            public float age;
        }

        CardDragger dragger;
        readonly List<Burst> bursts = new List<Burst>();
        readonly Stack<Burst> spare = new Stack<Burst>();

        void Awake() => dragger = GetComponent<CardDragger>();
        void OnEnable() => dragger.EmptyBoardTapped += Play;
        void OnDisable() => dragger.EmptyBoardTapped -= Play;

        /// <summary>Plays a burst at this point on the board.</summary>
        public void Play(Vector3 point)
        {
            var burst = spare.Count > 0 ? spare.Pop() : Make();
            burst.root.gameObject.SetActive(true);
            burst.root.position = new Vector3(point.x, point.y, transform.position.z);
            burst.age = 0f;
            Apply(burst);
            bursts.Add(burst);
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
            float grow = Ease.OutQuad(t);
            // Full for the first third, then fades out.
            float fade = t < 0.35f ? 1f : 1f - (t - 0.35f) / 0.65f;

            burst.ring.transform.localScale = Vector3.one * Mathf.Lerp(ringSize.x, ringSize.y, grow);
            burst.ring.color = Faded(ringOpacity * fade);

            float distance = Mathf.Lerp(strokeDistance.x, strokeDistance.y, grow);
            float length = Mathf.Lerp(strokeLength.x, strokeLength.y, grow);
            for (int i = 0; i < burst.strokes.Length; i++)
            {
                var line = burst.strokes[i];
                float angle = strokeAngles[i] * Mathf.Deg2Rad;
                line.transform.localPosition = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
                line.transform.localScale = new Vector3(strokeWidth * stroke.rect.height / stroke.rect.width, length, 1f);
                line.color = Faded(fade);
            }
        }

        Color Faded(float alpha)
        {
            var c = colour;
            c.a *= Mathf.Clamp01(alpha);
            return c;
        }

        Burst Make()
        {
            var root = new GameObject("Tap Burst").transform;
            root.SetParent(transform, false);
            var burst = new Burst { root = root, ring = Part("Ring", ring, root, 0f) };
            burst.strokes = new SpriteRenderer[strokeAngles.Length];
            for (int i = 0; i < strokeAngles.Length; i++)
                burst.strokes[i] = Part("Stroke", stroke, root, strokeAngles[i] - 90f);
            return burst;
        }

        SpriteRenderer Part(string name, Sprite sprite, Transform parent, float turn)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localRotation = Quaternion.Euler(0f, 0f, turn);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = sortingOrder;
            return renderer;
        }
    }
}

using UnityEngine;

namespace Jam.View
{
    /// <summary>
    /// One speech bubble in the chat after a partial match: pops in between the two cards, follows
    /// them, shows a random emoji, and shrinks away when hidden. On the Chat Bubble prefabs;
    /// CardEffects decides who speaks when, and where in the thread.
    /// </summary>
    public sealed class ChatBubble : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer emoji;
        [Tooltip("One is picked at random each time the bubble is shown.")]
        [SerializeField] private Sprite[] emojis;

        [Tooltip("Seconds to pop in.")]
        [Min(0.01f)] [SerializeField] private float popSeconds = 0.16f;
        [Tooltip("Scale at the top of the pop, before settling at 1.")]
        [Min(1)] [SerializeField] private float popOvershoot = 1.15f;
        [Tooltip("Seconds to shrink away once hidden.")]
        [Min(0.01f)] [SerializeField] private float hideSeconds = 0.12f;

        private Transform first;
        private Transform second;
        private Vector3 offset;
        private Vector3 baseScale;
        private float age;
        private float hideAge = -1f;

        /// <summary>Shows the bubble at this offset from the middle of two cards, in world units.</summary>
        public void Show(Transform cardA, Transform cardB, Vector3 offsetFromMiddle)
        {
            first = cardA;
            second = cardB;
            offset = offsetFromMiddle;
            if (emoji != null && emojis != null && emojis.Length > 0)
                emoji.sprite = emojis[Random.Range(0, emojis.Length)];
            age = 0f;
            hideAge = -1f;
            Apply();
        }

        /// <summary>Shrinks the bubble away, then destroys it.</summary>
        public void Hide()
        {
            if (hideAge < 0f) hideAge = 0f;
        }

        private void Awake() => baseScale = transform.localScale;

        // After the cards have moved this frame.
        private void LateUpdate()
        {
            if (first == null || second == null)
            {
                Destroy(gameObject);
                return;
            }

            age += Time.deltaTime;
            if (hideAge >= 0f)
            {
                hideAge += Time.deltaTime;
                if (hideAge >= hideSeconds)
                {
                    Destroy(gameObject);
                    return;
                }
            }
            Apply();
        }

        private void Apply()
        {
            if (first != null && second != null)
                transform.position = (first.position + second.position) * 0.5f + offset;

            float pop = Mathf.Clamp01(age / popSeconds);
            float scale = pop < 0.6f
                ? Mathf.Lerp(0f, popOvershoot, Ease.OutQuad(pop / 0.6f))
                : Mathf.Lerp(popOvershoot, 1f, Ease.InOutSine((pop - 0.6f) / 0.4f));
            if (hideAge >= 0f) scale *= 1f - Ease.InQuad(Mathf.Clamp01(hideAge / hideSeconds));
            transform.localScale = baseScale * scale;
        }
    }
}

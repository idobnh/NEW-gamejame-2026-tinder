using TMPro;
using UnityEngine;

namespace Jam.View
{
    /// <summary>
    /// A short-lived effect that pops in, floats up and fades out, then destroys itself: the +star,
    /// −star, +money and cross popups. Give it a sprite, a text or both; each keeps the colour set on
    /// the prefab unless Play passes a tint.
    /// </summary>
    public sealed class Popup : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer sprite;
        [SerializeField] private TMP_Text text;

        [Tooltip("Seconds from appearing to gone.")]
        [Min(0.05f)] [SerializeField] private float lifetime = 0.9f;
        [Tooltip("How far it floats up over its lifetime, in world units.")]
        [SerializeField] private float rise = 1.2f;
        [Tooltip("Seconds to pop in.")]
        [Min(0.01f)] [SerializeField] private float popSeconds = 0.18f;
        [Tooltip("Scale at the top of the pop, before settling at 1.")]
        [Min(1)] [SerializeField] private float popOvershoot = 1.25f;
        [Tooltip("Share of the lifetime after which it starts fading.")]
        [Range(0, 1)] [SerializeField] private float fadeFrom = 0.5f;

        private float age;
        private Vector3 start;
        private Vector3 baseScale;
        private Color spriteColour = Color.white;
        private Color textColour = Color.white;

        /// <summary>Starts the popup here, with an optional label and colour.</summary>
        public void Play(Vector3 position, string label = null, Color? tint = null)
        {
            start = position;
            transform.position = position;
            if (label != null && text != null) text.text = label;
            if (sprite != null) spriteColour = tint ?? sprite.color;
            if (text != null) textColour = tint ?? text.color;
            age = 0f;
            Apply();
        }

        private void Awake()
        {
            baseScale = transform.localScale;
            start = transform.position;
        }

        private void Update()
        {
            age += Time.deltaTime;
            if (age >= lifetime)
            {
                Destroy(gameObject);
                return;
            }
            Apply();
        }

        private void Apply()
        {
            float t = age / lifetime;
            transform.position = start + Vector3.up * (rise * Ease.OutQuad(t));

            float pop = Mathf.Clamp01(age / popSeconds);
            float scale = pop < 0.6f
                ? Mathf.Lerp(0f, popOvershoot, Ease.OutQuad(pop / 0.6f))
                : Mathf.Lerp(popOvershoot, 1f, Ease.InOutSine((pop - 0.6f) / 0.4f));
            transform.localScale = baseScale * scale;

            float alpha = t < fadeFrom ? 1f : 1f - (t - fadeFrom) / Mathf.Max(1e-4f, 1f - fadeFrom);
            if (sprite != null) sprite.color = Faded(spriteColour, alpha);
            if (text != null) text.color = Faded(textColour, alpha);
        }

        private static Color Faded(Color colour, float alpha)
        {
            colour.a *= alpha;
            return colour;
        }
    }
}

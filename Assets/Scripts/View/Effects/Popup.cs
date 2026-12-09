using TMPro;
using UnityEngine;

namespace Jam.View
{
    /// <summary>
    /// A short-lived effect that pops in, floats up and fades out, then destroys itself: the heart
    /// after a perfect match and the floating "+5" / "−10" text. On the Heart and FloatingText
    /// prefabs; give it a sprite or a text to tint.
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
        private Color colour = Color.white;
        private static Sprite reputationStar;

        public void PlayReputation(Vector3 position, bool gain, Color tint)
        {
            if (reputationStar == null)
            {
                var vertices = new Vector2[10];
                for (int i = 0; i < vertices.Length; i++)
                {
                    float angle = Mathf.PI * 0.5f + i * Mathf.PI / 5f;
                    vertices[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (i % 2 == 0 ? 0.47f : 0.21f);
                }
                var texture = new Texture2D(128, 128, TextureFormat.RGBA32, false);
                texture.wrapMode = TextureWrapMode.Clamp;
                var pixels = new Color[128 * 128];
                for (int y = 0; y < 128; y++)
                for (int x = 0; x < 128; x++)
                {
                    var p = new Vector2((x + 0.5f) / 128 - 0.5f, (y + 0.5f) / 128 - 0.5f);
                    bool inside = false;
                    for (int i = 0, j = 9; i < 10; j = i++)
                    {
                        var a = vertices[i];
                        var b = vertices[j];
                        if ((a.y > p.y) != (b.y > p.y) && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x)
                            inside = !inside;
                    }
                    pixels[y * 128 + x] = inside ? Color.white : Color.clear;
                }
                texture.SetPixels(pixels);
                texture.Apply(false, true);
                reputationStar = Sprite.Create(texture, new Rect(0, 0, 128, 128), Vector2.one * 0.5f, 128);
                reputationStar.name = "Reputation Star";
            }
            var icon = new GameObject("Reputation Star");
            icon.transform.SetParent(transform, false);
            icon.transform.localPosition = new Vector3(0.25f, 0, 0);
            icon.transform.localScale = Vector3.one * 0.65f;
            sprite = icon.AddComponent<SpriteRenderer>();
            sprite.sprite = reputationStar;
            sprite.sortingOrder = short.MaxValue;
            if (text != null) text.transform.localPosition += Vector3.left * 0.35f;
            Play(position, gain ? "+" : "−", tint);
        }

        /// <summary>Starts the popup here, with an optional label and colour.</summary>
        public void Play(Vector3 position, string label = null, Color? tint = null)
        {
            start = position;
            transform.position = position;
            if (label != null && text != null) text.text = label;
            colour = tint ?? (sprite != null ? sprite.color : text != null ? text.color : Color.white);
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
            var tinted = colour;
            tinted.a *= alpha;
            if (sprite != null) sprite.color = tinted;
            if (text != null) text.color = tinted;
        }
    }
}

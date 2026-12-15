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
        private RectTransform destination;
        private Camera flightCamera;
        private Vector3 screenStart;
        private float initialCameraHeight;
        private System.Action onArrival;
        private float flightSize = 1f;
        private float curveSide;
        private Quaternion baseRotation;

        /// <summary>Pops in at the reward's world position, then flies toward a screen-space HUD pill.</summary>
        public void FlyTo(Vector3 position, RectTransform target, Camera camera, System.Action arrived = null)
        {
            if (target == null || camera == null)
            {
                Play(position);
                return;
            }
            destination = target;
            onArrival = arrived;
            flightCamera = camera;
            screenStart = camera.WorldToScreenPoint(position);
            initialCameraHeight = camera.orthographicSize;
            curveSide = Random.value < 0.5f ? -1f : 1f;
            float pixelHeight = sprite != null
                ? sprite.bounds.size.y * Screen.height / Mathf.Max(0.001f, camera.orthographicSize * 2f) : 0f;
            float minimumHeight = Mathf.Clamp(Screen.height * 0.05f, 36f, 72f);
            flightSize = pixelHeight > 0 ? Mathf.Max(1f, minimumHeight / pixelHeight) : 1f;
            Play(position);
        }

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
            baseRotation = transform.localRotation;
            start = transform.position;
        }

        private void Update()
        {
            age += Time.deltaTime;
            if (age >= lifetime)
            {
                Apply();
                var arrived = onArrival;
                onArrival = null;
                if (destination != null) arrived?.Invoke();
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

            if (destination != null && flightCamera != null)
            {
                float travel = Mathf.Clamp01((age - popSeconds) / Mathf.Max(0.01f, lifetime - popSeconds));
                float eased = travel < 0.5f ? 4f * travel * travel * travel
                    : 1f - Mathf.Pow(-2f * travel + 2f, 3f) * 0.5f;
                var canvas = destination.GetComponentInParent<Canvas>();
                var uiCamera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
                Vector2 end = RectTransformUtility.WorldToScreenPoint(uiCamera, destination.TransformPoint(destination.rect.center));
                float popProgress = Mathf.Clamp01(age / popSeconds);
                var liftedStart = (Vector2)screenStart
                    + new Vector2(curveSide * 0.018f, 0.045f) * (Screen.height * Ease.OutQuad(popProgress));
                liftedStart = KeepOnScreen(liftedStart);
                Vector2 direction = (end - liftedStart).normalized;
                var sideways = new Vector2(-direction.y, direction.x) * (Screen.height * 0.12f * curveSide);
                Vector2 controlA = KeepOnScreen(liftedStart + sideways + Vector2.up * (Screen.height * 0.08f));
                Vector2 controlB = KeepOnScreen(end + sideways * 0.35f - Vector2.up * (Screen.height * 0.07f));
                float inverse = 1 - eased;
                Vector2 screen = inverse * inverse * inverse * liftedStart
                    + 3 * inverse * inverse * eased * controlA
                    + 3 * inverse * eased * eased * controlB + eased * eased * eased * end;
                var position = flightCamera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, screenStart.z));
                transform.position = position;
                float cameraScale = flightCamera.orthographicSize / Mathf.Max(0.001f, initialCameraHeight);
                float arrivalShrink = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.8f, 1f, travel));
                transform.localScale = baseScale * (flightSize * scale * Mathf.Lerp(1f, 0.8f, arrivalShrink) * cameraScale);
                float tilt = Mathf.Sin(travel * Mathf.PI) * curveSide * 20f;
                transform.localRotation = baseRotation * Quaternion.Euler(0, 0, tilt);
            }

            float fadeAt = destination != null ? 0.95f : fadeFrom;
            float alpha = t < fadeAt ? 1f : 1f - (t - fadeAt) / Mathf.Max(1e-4f, 1f - fadeAt);
            if (sprite != null) sprite.color = Faded(spriteColour, alpha);
            if (text != null) text.color = Faded(textColour, alpha);
        }

        private static Vector2 KeepOnScreen(Vector2 point)
        {
            float margin = Mathf.Min(Screen.width, Screen.height) * 0.04f;
            return new Vector2(Mathf.Clamp(point.x, margin, Screen.width - margin),
                Mathf.Clamp(point.y, margin, Screen.height - margin));
        }

        private static Color Faded(Color colour, float alpha)
        {
            colour.a *= alpha;
            return colour;
        }
    }
}

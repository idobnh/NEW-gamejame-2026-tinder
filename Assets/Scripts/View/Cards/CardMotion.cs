using UnityEngine;

namespace Jam.View
{
    /// <summary>
    /// How a card moves and reacts: its visual trails the card's real position, leans into drags,
    /// sways while idle, grows and wobbles when hovered or picked up, pops in on spawn, and lifts its
    /// shadow while held. Only the visual child moves; the card's position and hitbox stay exact.
    /// On the Card prefab; CardView tells it when the card is hovered or lifted.
    /// </summary>
    public sealed class CardMotion : MonoBehaviour
    {
        [Tooltip("Everything that moves, tilts and scales. A child of the card root.")]
        [SerializeField] Transform visual;
        [SerializeField] Transform shadow;

        [Header("Follow")]
        [Tooltip("How quickly the visual catches up with the card. Higher is tighter.")]
        [SerializeField, Min(0.1f)] float followSharpness = 25f;

        [Header("Lean while moving")]
        [Tooltip("Degrees of lean per world unit the visual trails behind the card.")]
        [SerializeField] float leanPerUnit = 45f;
        [SerializeField, Range(0, 90)] float maxLean = 25f;
        [SerializeField, Min(0.1f)] float leanSharpness = 18f;

        [Header("Idle sway")]
        [SerializeField, Min(0)] float swayDegrees = 1.5f;
        [SerializeField, Min(0)] float swaySpeed = 1.2f;
        [Tooltip("Sway multiplier while hovered or held.")]
        [SerializeField, Range(0, 1)] float swayWhileActive = 0.2f;

        [Header("Scale")]
        [SerializeField] float hoverScale = 1.08f;
        [SerializeField] float liftedScale = 1.15f;
        [Tooltip("Spring stiffness. Higher snaps faster.")]
        [SerializeField, Min(1)] float scaleStiffness = 500f;
        [Tooltip("Spring damping. Lower overshoots more.")]
        [SerializeField, Min(0)] float scaleDamping = 22f;
        [SerializeField] bool popInOnSpawn = true;

        [Header("Wobble")]
        [SerializeField] float hoverWobbleDegrees = 5f;
        [SerializeField] float pickupWobbleDegrees = 9f;
        [SerializeField] float dropWobbleDegrees = 6f;
        [SerializeField, Min(1)] float wobbleStiffness = 700f;
        [SerializeField, Min(0)] float wobbleDamping = 14f;

        [Header("Shadow")]
        [SerializeField] Vector2 shadowRestOffset = new Vector2(0.03f, -0.05f);
        [SerializeField] Vector2 shadowLiftedOffset = new Vector2(0.12f, -0.22f);
        [SerializeField, Min(0.1f)] float shadowSharpness = 14f;

        Vector3 visualPosition;
        float lean;
        float swayPhase;
        float scale = 1f, scaleVelocity;
        float wobble, wobbleVelocity;
        bool hovered, lifted;

        /// <summary>Called when the card is placed: snaps the visual onto it.</summary>
        public void Snap(int seed)
        {
            visualPosition = transform.position;
            lean = wobble = wobbleVelocity = scaleVelocity = 0f;
            scale = popInOnSpawn ? 0f : 1f;
            swayPhase = seed * 1.7f;
            hovered = lifted = false;
            Apply();
        }

        public void SetHovered(bool value)
        {
            if (value == hovered) return;
            hovered = value;
            if (value && !lifted) Kick(hoverWobbleDegrees);
        }

        public void SetLifted(bool value)
        {
            if (value == lifted) return;
            lifted = value;
            Kick(value ? pickupWobbleDegrees : dropWobbleDegrees);
        }

        void Awake() => Snap(0);

        void LateUpdate()
        {
            // Unscaled: the card still settles while the game is paused.
            var dt = Mathf.Min(Time.unscaledDeltaTime, 1f / 20f);
            if (dt <= 0f) return;

            var target = transform.position;
            visualPosition = Vector3.Lerp(visualPosition, target, Sharp(followSharpness, dt));
            var trail = visualPosition.x - target.x;
            var targetLean = Mathf.Clamp(trail * leanPerUnit, -maxLean, maxLean);
            lean = Mathf.Lerp(lean, targetLean, Sharp(leanSharpness, dt));

            var goal = lifted ? liftedScale : hovered ? hoverScale : 1f;
            Spring(ref scale, ref scaleVelocity, goal, scaleStiffness, scaleDamping, dt);
            Spring(ref wobble, ref wobbleVelocity, 0f, wobbleStiffness, wobbleDamping, dt);

            if (shadow != null)
            {
                var offset = lifted ? shadowLiftedOffset : shadowRestOffset;
                shadow.localPosition = Vector3.Lerp(shadow.localPosition, offset, Sharp(shadowSharpness, dt));
            }
            Apply();
        }

        void Apply()
        {
            visual.position = new Vector3(visualPosition.x, visualPosition.y, transform.position.z);
            var sway = Mathf.Sin(Time.unscaledTime * swaySpeed + swayPhase) * swayDegrees
                       * (hovered || lifted ? swayWhileActive : 1f);
            visual.localRotation = Quaternion.Euler(0f, 0f, lean + sway + wobble);
            visual.localScale = Vector3.one * Mathf.Max(0f, scale);
        }

        void Kick(float degrees)
        {
            // Alternate the direction so repeated kicks don't all lean the same way.
            wobble = wobble > 0f ? -degrees : degrees;
            wobbleVelocity = 0f;
        }

        static float Sharp(float sharpness, float dt) => 1f - Mathf.Exp(-sharpness * dt);

        static void Spring(ref float value, ref float velocity, float target, float stiffness, float damping, float dt)
        {
            velocity += ((target - value) * stiffness - velocity * damping) * dt;
            value += velocity * dt;
        }
    }
}

using UnityEngine;

namespace Jam.View
{
    /// <summary>
    /// How a card moves and reacts: its visual trails the card's real position, leans into drags,
    /// sways while idle, grows and wobbles when hovered or picked up, pops in on spawn, lifts its
    /// shadow while held, and tilts back and forth while its user is about to leave. Only the visual child moves; the card's position and hitbox stay exact.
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
        [Tooltip("A knock on the table next to the card (TapBurst), at full strength: a hop (scale speed), a wobble, and a nudge away, in world units.")]
        [SerializeField] float bumpHop = 1.2f;
        [SerializeField] float bumpWobbleDegrees = 4f;
        [SerializeField] float bumpNudge = 0.06f;
        [SerializeField] float pickupWobbleDegrees = 9f;
        [SerializeField] float dropWobbleDegrees = 6f;
        [SerializeField, Min(1)] float wobbleStiffness = 700f;
        [SerializeField, Min(0)] float wobbleDamping = 14f;

        [Header("About to leave")]
        [Tooltip("How far the card wiggles each way while its user is about to leave, in degrees. 0 turns it off.")]
        [SerializeField, Range(0, 10)] float expiringTiltDegrees = 3f;
        [Tooltip("Back-and-forth wiggles per second just below BoardConfig.warningBelow.")]
        [SerializeField, Range(0, 6)] float expiringSlowHz = 1f;
        [Tooltip("Back-and-forth wiggles per second at zero patience.")]
        [SerializeField, Range(0, 6)] float expiringFastHz = 2.2f;
        [Tooltip("Seconds the tilt takes to grow in, or to die away after a refill.")]
        [SerializeField, Min(0.01f)] float expiringFadeSeconds = 0.3f;

        [Header("Shadow")]
        [SerializeField] Vector2 shadowRestOffset = new Vector2(0.03f, -0.05f);
        [SerializeField] Vector2 shadowLiftedOffset = new Vector2(0.12f, -0.22f);
        [SerializeField, Min(0.1f)] float shadowSharpness = 14f;

        Vector3 visualPosition;
        float lean;
        float swayPhase;
        // Advances with game time, so a tutorial freeze (Time.timeScale 0) holds the sway still.
        float swayClock;
        bool frozen;
        Vector3 frozenOffset;
        float frozenSize;
        float scale = 1f, scaleVelocity;
        float wobble, wobbleVelocity;
        bool hovered, lifted;
        float expiringUrgency = -1f;
        float tiltPhase, tiltWeight;

        /// <summary>Called when the card is placed: snaps the visual onto it.</summary>
        public void Snap(int seed)
        {
            visualPosition = transform.position;
            lean = wobble = wobbleVelocity = scaleVelocity = 0f;
            scale = popInOnSpawn ? 0f : 1f;
            swayPhase = seed * 1.7f;
            hovered = lifted = false;
            expiringUrgency = -1f;
            tiltPhase = tiltWeight = 0f;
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

        /// <summary>
        /// A knock on the table nearby, 0 to 1 by how close: the card's picture hops a little, wobbles and
        /// is nudged away from the knock, then springs back. Its place on the board doesn't change.
        /// </summary>
        public void Bump(float strength, Vector2 away)
        {
            if (lifted || strength <= 0f || Time.timeScale <= 0f) return;
            scaleVelocity += bumpHop * strength;
            Kick(bumpWobbleDegrees * strength);
            visualPosition += (Vector3)(away.normalized * (bumpNudge * strength));
        }

        /// <summary>
        /// How close the user is to leaving: 0 just below the warning threshold, 1 at zero patience.
        /// Negative stops the tilt.
        /// </summary>
        public void SetExpiring(float urgency) => expiringUrgency = urgency;

        void Awake() => Snap(0);

        void LateUpdate()
        {
            // Unscaled: the card still settles while the game is paused.
            var dt = Mathf.Min(Time.unscaledDeltaTime, 1f / 20f);
            if (dt <= 0f) return;

            var target = transform.position;
            // While the tutorial freezes time, the card holds its pose (lean, wobble, scale) and the
            // visual sticks to the card, so it can be moved without swinging.
            if (Time.timeScale <= 0f)
            {
                if (!frozen)
                {
                    frozen = true;
                    frozenOffset = visualPosition - target;
                    frozenSize = Mathf.Max(transform.lossyScale.x, 1e-4f);
                }
                visualPosition = target + frozenOffset * (transform.lossyScale.x / frozenSize);
                Apply();
                return;
            }
            frozen = false;
            visualPosition = Vector3.Lerp(visualPosition, target, Sharp(followSharpness, dt));
            var trail = visualPosition.x - target.x;
            var targetLean = Mathf.Clamp(trail * leanPerUnit, -maxLean, maxLean);
            lean = Mathf.Lerp(lean, targetLean, Sharp(leanSharpness, dt));

            var goal = lifted ? liftedScale : hovered ? hoverScale : 1f;
            Spring(ref scale, ref scaleVelocity, goal, scaleStiffness, scaleDamping, dt);
            Spring(ref wobble, ref wobbleVelocity, 0f, wobbleStiffness, wobbleDamping, dt);

            // The tilt fades in and out, and its phase carries on, so speed changes don't jump.
            bool expiring = expiringUrgency >= 0f;
            tiltWeight = Mathf.MoveTowards(tiltWeight, expiring ? 1f : 0f, dt / expiringFadeSeconds);
            if (tiltWeight > 0f)
                tiltPhase += Mathf.Lerp(expiringSlowHz, expiringFastHz, Mathf.Clamp01(expiringUrgency)) * dt * Time.timeScale;
            else
                tiltPhase = 0f;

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
            swayClock += Mathf.Min(Time.unscaledDeltaTime, 1f / 20f) * Time.timeScale;
            var sway = Mathf.Sin(swayClock * swaySpeed + swayPhase) * swayDegrees
                       * (hovered || lifted ? swayWhileActive : 1f);
            var tilt = Mathf.Sin(tiltPhase * 2f * Mathf.PI) * expiringTiltDegrees * tiltWeight;
            visual.localRotation = Quaternion.Euler(0f, 0f, lean + sway + wobble + tilt);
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

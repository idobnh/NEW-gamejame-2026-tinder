using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Jam.View
{
    /// <summary>
    /// The title screen ("MISMATCH", click to start) on the StartScreen prefab. GameManager shows it
    /// at launch and starts the first run once the player clicks anywhere, or presses Enter or Space.
    /// Animates on unscaled time: the tutorial changes Time.timeScale.
    /// </summary>
    public sealed class StartScreenView : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField] CanvasGroup group;
        [SerializeField] RectTransform title;
        [SerializeField] RectTransform character;
        [SerializeField] CanvasGroup clickToStart;

        [Header("Entrance")]
        [Tooltip("Seconds the character takes to rise into place.")]
        [SerializeField, Min(0.01f)] float riseSeconds = 0.6f;
        [Tooltip("How far below its place the character starts, in canvas pixels.")]
        [SerializeField] float riseDistance = 420f;
        [Tooltip("Seconds the title takes to pop in, after the character starts rising.")]
        [SerializeField, Min(0.01f)] float titleSeconds = 0.45f;
        [SerializeField, Min(0f)] float titleDelay = 0.2f;

        [Header("Idle")]
        [Tooltip("Seconds for one fade out and back in of \"Click to start\".")]
        [SerializeField, Min(0.1f)] float blinkSeconds = 1.6f;
        [SerializeField, Range(0f, 1f)] float blinkMinAlpha = 0.6f;
        [Tooltip("How far the character bobs down and back, in canvas pixels. Only down: it stands on the screen's bottom edge.")]
        [SerializeField] float bobDistance = 8f;
        [SerializeField, Min(0.1f)] float bobSeconds = 3.2f;

        [Header("Cupid")]
        [Tooltip("Flies back and forth in front of the character, turning round at each end. Empty for none.")]
        [SerializeField] RectTransform cupid;
        [Tooltip("How far Cupid flies to each side of where he's placed, in canvas pixels.")]
        [SerializeField] float cupidRange = 600f;
        [Tooltip("How fast Cupid flies, in canvas pixels per second on average (he slows into each end). " +
                 "Can be changed while playing.")]
        [SerializeField, Min(0f)] float cupidSpeed = 250f;
        [Tooltip("Seconds Cupid takes to turn round at an end.")]
        [SerializeField, Min(0.01f)] float cupidTurnSeconds = 0.2f;
        [Tooltip("How far Cupid bobs up and down as he flies, in canvas pixels, and how fast.")]
        [SerializeField] float cupidBob = 18f;
        [SerializeField, Min(0.1f)] float cupidBobSeconds = 1.1f;
        [Tooltip("Seconds Cupid takes to fade in, after the character has risen.")]
        [SerializeField, Min(0.01f)] float cupidFadeSeconds = 0.4f;

        [Header("Exit")]
        [Tooltip("Seconds the screen takes to fade away after the click. The run starts after it.")]
        [SerializeField, Min(0.01f)] float exitSeconds = 0.35f;

        Vector2 characterHome;
        Vector2 cupidHome;
        Vector3 cupidScale;
        float cupidFacing = 1f;
        float cupidPhase;
        CanvasGroup cupidGroup;
        Vector3 titleScale;
        float shownFor;
        float leavingFor = -1f;
        Action onStart;

        public bool IsShown => gameObject.activeSelf;

        void Awake()
        {
            characterHome = character.anchoredPosition;
            titleScale = title.localScale;
            if (cupid != null)
            {
                cupidHome = cupid.anchoredPosition;
                cupidScale = cupid.localScale;
                cupidGroup = cupid.GetComponent<CanvasGroup>();
            }
        }

        /// <summary>Shows the screen from the start of its entrance; calls <paramref name="started"/> after the click.</summary>
        public void Show(Action started)
        {
            onStart = started;
            shownFor = 0f;
            cupidPhase = 0f;
            leavingFor = -1f;
            group.alpha = 1f;
            group.blocksRaycasts = true;
            gameObject.SetActive(true);
            Animate();
        }

        /// <summary>Hides the screen at once, without starting anything.</summary>
        public void Hide()
        {
            onStart = null;
            leavingFor = -1f;
            gameObject.SetActive(false);
        }

        public void OnPointerClick(PointerEventData eventData) => Leave();

        void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame
                                     || keyboard.spaceKey.wasPressedThisFrame))
                Leave();

            var deltaTime = Time.unscaledDeltaTime;
            shownFor += deltaTime;
            if (leavingFor >= 0f)
            {
                leavingFor += deltaTime;
                if (leavingFor >= exitSeconds)
                {
                    var started = onStart;
                    Hide();
                    started?.Invoke();
                    return;
                }
            }
            Animate();
        }

        void Leave()
        {
            if (leavingFor >= 0f || !IsShown)
                return;
            leavingFor = 0f;
            group.blocksRaycasts = false;
        }

        void Animate()
        {
            float rise = Ease.OutBack(Mathf.Clamp01(shownFor / riseSeconds));
            float bob = (Mathf.Cos(shownFor * Mathf.PI * 2f / bobSeconds) - 1f) * 0.5f * bobDistance;
            float drop = 0f;
            if (leavingFor >= 0f)
            {
                float t = Mathf.Clamp01(leavingFor / exitSeconds);
                group.alpha = 1f - Ease.InQuad(t);
                drop = Ease.InQuad(t) * riseDistance * 0.5f;
            }
            character.anchoredPosition = characterHome + new Vector2(0f, (1f - rise) * -riseDistance + bob - drop);

            float pop = Ease.OutBack(Mathf.Clamp01((shownFor - titleDelay) / titleSeconds));
            title.localScale = titleScale * Mathf.LerpUnclamped(0.6f, 1f, pop);

            float appear = Mathf.Clamp01((shownFor - titleDelay - titleSeconds) / 0.3f);
            float blink = Mathf.Lerp(blinkMinAlpha, 1f, 0.5f + 0.5f * Mathf.Cos(Mathf.Max(0f, shownFor - titleDelay - titleSeconds) * Mathf.PI * 2f / blinkSeconds));
            clickToStart.alpha = appear * blink;

            AnimateCupid(Time.unscaledDeltaTime);
        }

        /// <summary>
        /// Back and forth across the character, slowing into each end; he faces the way he's going
        /// (the art faces right) and turns round with a quick squash.
        /// </summary>
        void AnimateCupid(float deltaTime)
        {
            if (cupid == null) return;
            // One trip there and back covers four ranges. Added up frame by frame, so changing the
            // speed mid-flight doesn't make him jump.
            cupidPhase += deltaTime * cupidSpeed / Mathf.Max(4f * cupidRange, 1f) * Mathf.PI * 2f;
            float phase = cupidPhase;
            float x = Mathf.Sin(phase) * cupidRange;
            float bob = Mathf.Sin(shownFor * Mathf.PI * 2f / cupidBobSeconds) * cupidBob;
            cupid.anchoredPosition = cupidHome + new Vector2(x, bob);

            float heading = Mathf.Cos(phase) >= 0f ? 1f : -1f;
            cupidFacing = Mathf.MoveTowards(cupidFacing, heading, 2f * deltaTime / cupidTurnSeconds);
            cupid.localScale = new Vector3(cupidScale.x * cupidFacing, cupidScale.y, cupidScale.z);

            if (cupidGroup != null)
                cupidGroup.alpha = Mathf.Clamp01((shownFor - riseSeconds * 0.5f) / cupidFadeSeconds);
        }
    }
}

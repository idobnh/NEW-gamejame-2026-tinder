using Jam.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Jam.View
{
    /// <summary>
    /// The milestone screen ("AWESOME, you've made me rich") on the MilestonePanel prefab, shown by the
    /// HudView when the money reaches a milestone (GameManager.Milestones), with the run held. It plays
    /// in: the screen dims, the card pops up, the Cupids fly in, the five stars pop in one by one,
    /// AWESOME bounces in, then the line and the buttons. The stars twinkle and the Cupids bob while it
    /// waits. "Make me even richer" plays on; Main Menu goes to the title screen. A click or a key skips
    /// the entrance; Enter then plays on. Animates on unscaled time.
    /// </summary>
    public sealed class MilestoneView : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField] CanvasGroup dim;
        [SerializeField] RectTransform card;
        [SerializeField] CanvasGroup cardGroup;
        [Tooltip("Left, then right. Each bobs gently once it has flown in.")]
        [SerializeField] RectTransform[] cupids;
        [Tooltip("The gold stars, left to right. They pop in from the left.")]
        [SerializeField] RectTransform[] stars;
        [SerializeField] RectTransform headline;
        [SerializeField] CanvasGroup subtitle;
        [SerializeField] Button mainMenu;
        [SerializeField] Button keepGoing;

        [Header("Timing (seconds from the start)")]
        [SerializeField, Min(0.01f)] float dimSeconds = 0.3f;
        [SerializeField] float cardAt = 0.05f;
        [SerializeField, Min(0.01f)] float cardSeconds = 0.45f;
        [SerializeField] float cupidsAt = 0.25f;
        [SerializeField, Min(0.01f)] float cupidsSeconds = 0.6f;
        [SerializeField] float starsAt = 0.55f;
        [Tooltip("Seconds between one star popping in and the next.")]
        [SerializeField, Min(0.01f)] float starStep = 0.12f;
        [SerializeField, Min(0.01f)] float starSeconds = 0.35f;
        [Tooltip("Seconds AWESOME takes to bounce in, after the last star.")]
        [SerializeField, Min(0.01f)] float headlineSeconds = 0.45f;
        [SerializeField, Min(0.01f)] float buttonsSeconds = 0.35f;
        [Tooltip("Seconds the screen takes to go when the player plays on. The run goes on after it.")]
        [SerializeField, Min(0.01f)] float exitSeconds = 0.25f;

        [Header("Feel")]
        [Tooltip("How far the Cupids bob up and down, in canvas pixels, and how long one bob takes.")]
        [SerializeField] float cupidBob = 10f;
        [SerializeField, Min(0.1f)] float cupidBobSeconds = 2.4f;
        [Tooltip("How far the Cupids fly in from, beyond their place, in canvas pixels.")]
        [SerializeField] float cupidFlyIn = 500f;
        [Tooltip("How much the stars swell as a twinkle runs along them, and how long one run takes.")]
        [SerializeField, Range(0f, 0.5f)] float twinkle = 0.12f;
        [SerializeField, Min(0.1f)] float twinkleSeconds = 1.8f;

        GameManager manager;
        float shownFor;
        float leavingFor = -1f;
        Vector2 cardHome;
        Vector2[] cupidHomes;
        Vector3[] cupidScales;
        Vector3 headlineScale;

        public bool IsShown => gameObject.activeSelf;

        float HeadlineAt => starsAt + (stars.Length - 1) * starStep + starSeconds * 0.6f;
        float SubtitleAt => HeadlineAt + headlineSeconds * 0.6f;
        float ButtonsAt => SubtitleAt + 0.2f;
        float EndAt => ButtonsAt + buttonsSeconds + 0.1f;

        void Awake()
        {
            mainMenu.onClick.AddListener(OnMainMenuClicked);
            keepGoing.onClick.AddListener(OnKeepGoingClicked);
            cardHome = card.anchoredPosition;
            headlineScale = headline.localScale;
            cupidHomes = new Vector2[cupids.Length];
            cupidScales = new Vector3[cupids.Length];
            for (int i = 0; i < cupids.Length; i++)
            {
                cupidHomes[i] = cupids[i].anchoredPosition;
                cupidScales[i] = cupids[i].localScale;
            }
        }

        public void Show(GameManager gameManager)
        {
            manager = gameManager;
            shownFor = 0f;
            leavingFor = -1f;
            gameObject.SetActive(true);
            GameAudio.Play(SoundEvent.PerfectMatch);
            Animate();
        }

        public void Hide()
        {
            leavingFor = -1f;
            gameObject.SetActive(false);
        }

        /// <summary>A click on the screen while it plays in skips to the end.</summary>
        public void OnPointerClick(PointerEventData eventData) => Skip();

        void Skip()
        {
            if (leavingFor < 0f && shownFor < EndAt)
                shownFor = EndAt;
        }

        void Update()
        {
            float delta = Time.unscaledDeltaTime;
            shownFor += delta;
            if (leavingFor >= 0f)
            {
                leavingFor += delta;
                if (leavingFor >= exitSeconds)
                {
                    Hide();
                    // The run goes on once the screen has gone.
                    manager.Milestones?.Continue();
                    return;
                }
            }
            else
            {
                var keyboard = Keyboard.current;
                if (keyboard != null)
                {
                    bool confirm = keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame;
                    if (confirm && shownFor >= ButtonsAt + buttonsSeconds)
                        OnKeepGoingClicked();
                    else if (confirm || keyboard.spaceKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame)
                        Skip();
                }
            }
            Animate();
        }

        void Animate()
        {
            float t = shownFor;
            float exit = leavingFor >= 0f ? Ease.InQuad(Mathf.Clamp01(leavingFor / exitSeconds)) : 0f;
            dim.alpha = Ease.OutQuad(Phase(t, 0f, dimSeconds)) * (1f - exit);

            // The card pops up from a little below, and shrinks away when the player plays on.
            float pop = Phase(t, cardAt, cardSeconds);
            cardGroup.alpha = Mathf.Clamp01(pop * 3f) * (1f - exit);
            card.localScale = Vector3.one * Mathf.LerpUnclamped(0.7f, 1f, Ease.OutBack(pop)) * Mathf.Lerp(1f, 0.85f, exit);
            card.anchoredPosition = cardHome + new Vector2(0f, (1f - Ease.OutQuad(pop)) * -60f);

            // The Cupids fly in from the sides, then bob, out of step with each other.
            float fly = Ease.OutBack(Phase(t, cupidsAt, cupidsSeconds));
            for (int i = 0; i < cupids.Length; i++)
            {
                float side = cupidHomes[i].x < 0f ? -1f : 1f;
                float bobT = Mathf.Max(0f, t - cupidsAt) * Mathf.PI * 2f / cupidBobSeconds + i * Mathf.PI * 0.6f;
                cupids[i].anchoredPosition = cupidHomes[i] + new Vector2(side * (1f - fly) * cupidFlyIn, Mathf.Sin(bobT) * cupidBob);
                cupids[i].localScale = cupidScales[i];
                cupids[i].localRotation = Quaternion.Euler(0f, 0f, Mathf.Cos(bobT) * 2.5f * -side);
            }

            // The stars pop in from the left, each spinning up from nothing past its size and settling;
            // then a twinkle runs along them now and again.
            for (int i = 0; i < stars.Length; i++)
            {
                float start = starsAt + i * starStep;
                float s = Phase(t, start, starSeconds);
                float scale = Ease.OutBack(s) * 1f;
                float wave = Mathf.Repeat((t - EndAt) / twinkleSeconds - i * 0.08f, 1f);
                float sparkle = t > EndAt && wave < 0.2f ? Mathf.Sin(wave / 0.2f * Mathf.PI) * twinkle : 0f;
                stars[i].localScale = Vector3.one * (scale + sparkle);
                stars[i].localRotation = Quaternion.Euler(0f, 0f, (1f - s) * -120f);
            }

            // AWESOME bounces in, with a small happy wobble.
            float h = Phase(t, HeadlineAt, headlineSeconds);
            headline.gameObject.SetActive(h > 0f);
            headline.localScale = headlineScale * Mathf.LerpUnclamped(0.3f, 1f, Ease.OutBack(h));
            headline.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(h * Mathf.PI * 2f) * 4f * (1f - h));

            float sub = Ease.OutQuad(Phase(t, SubtitleAt, 0.3f));
            subtitle.alpha = sub;
            subtitle.transform.localScale = Vector3.one * Mathf.Lerp(0.9f, 1f, sub);

            PopButton(mainMenu, Phase(t, ButtonsAt, buttonsSeconds), leavingFor < 0f);
            PopButton(keepGoing, Phase(t, ButtonsAt + 0.08f, buttonsSeconds), leavingFor < 0f);
        }

        static void PopButton(Button button, float p, bool live)
        {
            var group = button.GetComponent<CanvasGroup>();
            group.alpha = Mathf.Clamp01(p * 2f);
            group.interactable = group.blocksRaycasts = live && p >= 1f;
            button.transform.parent.localScale = Vector3.one * Mathf.LerpUnclamped(0.5f, 1f, Ease.OutBack(p));
        }

        static float Phase(float t, float start, float seconds) => Mathf.Clamp01((t - start) / seconds);

        void OnKeepGoingClicked()
        {
            if (!IsShown || leavingFor >= 0f)
                return;
            DropSelection();
            GameAudio.Play(SoundEvent.ButtonClick);
            leavingFor = 0f;
        }

        void OnMainMenuClicked()
        {
            if (!IsShown || leavingFor >= 0f)
                return;
            DropSelection();
            GameAudio.Play(SoundEvent.ButtonClick);
            Hide();
            // The held run is left behind; the title screen's click starts a new one.
            manager.ShowMainMenu();
        }

        // A selected button takes Submit, so drop it before the panel hides.
        static void DropSelection()
        {
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(null);
        }
    }
}

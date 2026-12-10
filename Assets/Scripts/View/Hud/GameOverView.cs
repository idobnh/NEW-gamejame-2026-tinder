using Jam.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Jam.View
{
    /// <summary>
    /// The lose screen ("FIRED!") on the GameOverPanel prefab, which stays inactive until the HudView
    /// shows it. It plays in, in order: the screen dims, the card pops up, the Cupids fly in, the five
    /// stars drain away one by one, FIRED! slams down, then the time and money count up and the buttons
    /// pop in. A click or a key skips to the end. Animates on unscaled time.
    /// </summary>
    public sealed class GameOverView : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField] CanvasGroup dim;
        [SerializeField] RectTransform card;
        [SerializeField] CanvasGroup cardGroup;
        [Tooltip("Left, then right. Each bobs gently once it has flown in.")]
        [SerializeField] RectTransform[] cupids;
        [Tooltip("The gold stars over the empty ones, left to right. They drain from the right.")]
        [SerializeField] RectTransform[] stars;
        [SerializeField] RectTransform fired;
        [SerializeField] CanvasGroup subtitle;
        [SerializeField] CanvasGroup stats;
        [SerializeField] TMP_Text time;
        [SerializeField] TMP_Text timeBest;
        [SerializeField] TMP_Text money;
        [SerializeField] TMP_Text moneyBest;
        [SerializeField] Button mainMenu;
        [SerializeField] Button playAgain;

        [Header("Timing (seconds from the start)")]
        [SerializeField, Min(0.01f)] float dimSeconds = 0.3f;
        [SerializeField] float cardAt = 0.05f;
        [SerializeField, Min(0.01f)] float cardSeconds = 0.45f;
        [SerializeField] float cupidsAt = 0.25f;
        [SerializeField, Min(0.01f)] float cupidsSeconds = 0.6f;
        [SerializeField] float drainAt = 0.6f;
        [Tooltip("Seconds between one star going out and the next.")]
        [SerializeField, Min(0.01f)] float drainStep = 0.22f;
        [Tooltip("Seconds one star takes to go out.")]
        [SerializeField, Min(0.01f)] float starSeconds = 0.35f;
        [Tooltip("Seconds FIRED! takes to slam down, after the last star is out.")]
        [SerializeField, Min(0.01f)] float firedSeconds = 0.28f;
        [SerializeField, Min(0.01f)] float countSeconds = 0.8f;
        [SerializeField, Min(0.01f)] float buttonsSeconds = 0.35f;

        [Header("Feel")]
        [Tooltip("How far the Cupids bob up and down, in canvas pixels, and how long one bob takes.")]
        [SerializeField] float cupidBob = 10f;
        [SerializeField, Min(0.1f)] float cupidBobSeconds = 2.4f;
        [Tooltip("How far the Cupids fly in from, beyond their place, in canvas pixels.")]
        [SerializeField] float cupidFlyIn = 500f;
        [Tooltip("How hard the card shakes when FIRED! lands, in canvas pixels.")]
        [SerializeField] float slamShake = 14f;
        [SerializeField] Color bestColor = new(0.95f, 0.66f, 0.88f);
        [SerializeField] Color newBestColor = new(0.85f, 0.25f, 0.6f);

        GameManager manager;
        GameState state;
        float shownFor;
        Vector2 cardHome;
        Vector2[] cupidHomes;
        Vector3[] cupidScales;
        Vector3 firedScale;
        bool newBestTime, newBestMoney;

        public bool IsShown => gameObject.activeSelf;

        float FiredAt => drainAt + (stars.Length - 1) * drainStep + starSeconds;
        float SubtitleAt => FiredAt + firedSeconds;
        float StatsAt => SubtitleAt + 0.15f;
        float ButtonsAt => StatsAt + 0.35f;
        float EndAt => Mathf.Max(StatsAt + countSeconds, ButtonsAt + buttonsSeconds + 0.1f);

        void Awake()
        {
            mainMenu.onClick.AddListener(OnMainMenuClicked);
            playAgain.onClick.AddListener(OnPlayAgainClicked);
            cardHome = card.anchoredPosition;
            firedScale = fired.localScale;
            cupidHomes = new Vector2[cupids.Length];
            cupidScales = new Vector3[cupids.Length];
            for (int i = 0; i < cupids.Length; i++)
            {
                cupidHomes[i] = cupids[i].anchoredPosition;
                cupidScales[i] = cupids[i].localScale;
            }
        }

        public void Show(GameState runState, GameManager gameManager)
        {
            state = runState;
            manager = gameManager;
            newBestTime = manager.IsNewBestTime;
            newBestMoney = manager.IsNewHighScore;
            timeBest.text = newBestTime ? "New best!" : "Best " + Format.Duration(manager.BestTime);
            moneyBest.text = newBestMoney ? "New best!" : "Best " + Money(manager.HighScore);
            timeBest.color = newBestTime ? newBestColor : bestColor;
            moneyBest.color = newBestMoney ? newBestColor : bestColor;
            shownFor = 0f;
            gameObject.SetActive(true);
            GameAudio.Play(SoundEvent.GameOver);
            Animate();
        }

        public void Hide() => gameObject.SetActive(false);

        /// <summary>A click on the screen while it plays in skips to the end.</summary>
        public void OnPointerClick(PointerEventData eventData) => Skip();

        void Skip()
        {
            if (shownFor < EndAt)
                shownFor = EndAt;
        }

        void Update()
        {
            shownFor += Time.unscaledDeltaTime;
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                bool confirm = keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame;
                if (confirm && shownFor >= ButtonsAt + buttonsSeconds)
                    OnPlayAgainClicked();
                else if (confirm || keyboard.spaceKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame)
                    Skip();
            }
            Animate();
        }

        void Animate()
        {
            float t = shownFor;
            dim.alpha = Ease.OutQuad(Phase(t, 0f, dimSeconds));

            // The card pops up from a little below.
            float pop = Phase(t, cardAt, cardSeconds);
            cardGroup.alpha = Mathf.Clamp01(pop * 3f);
            card.localScale = Vector3.one * Mathf.LerpUnclamped(0.7f, 1f, Ease.OutBack(pop));
            float slam = Phase(t, FiredAt + firedSeconds, 0.3f);
            var shake = slam > 0f && slam < 1f
                ? new Vector2(Mathf.Sin(slam * 47f), Mathf.Cos(slam * 39f)) * slamShake * (1f - slam)
                : Vector2.zero;
            card.anchoredPosition = cardHome + new Vector2(0f, (1f - Ease.OutQuad(pop)) * -60f) + shake;

            // The Cupids fly in from the sides, then bob, out of step with each other.
            float fly = Ease.OutBack(Phase(t, cupidsAt, cupidsSeconds));
            for (int i = 0; i < cupids.Length; i++)
            {
                float side = cupidHomes[i].x < 0f ? -1f : 1f;
                float bobT = Mathf.Max(0f, t - cupidsAt) * Mathf.PI * 2f / cupidBobSeconds + i * Mathf.PI * 0.6f;
                float bob = Mathf.Sin(bobT) * cupidBob;
                cupids[i].anchoredPosition = cupidHomes[i] + new Vector2(side * (1f - fly) * cupidFlyIn, bob);
                cupids[i].localScale = cupidScales[i];
                cupids[i].localRotation = Quaternion.Euler(0f, 0f, Mathf.Cos(bobT) * 2.5f * -side);
            }

            // The stars go out from the right: each swells, then shrinks away with a twist.
            for (int i = 0; i < stars.Length; i++)
            {
                int order = stars.Length - 1 - i;
                float s = Phase(t, drainAt + order * drainStep, starSeconds);
                float scale = s < 0.3f
                    ? Mathf.Lerp(1f, 1.3f, Ease.OutQuad(s / 0.3f))
                    : Mathf.LerpUnclamped(1.3f, 0f, Ease.InBack((s - 0.3f) / 0.7f));
                stars[i].localScale = Vector3.one * Mathf.Max(0f, scale);
                stars[i].localRotation = Quaternion.Euler(0f, 0f, s * 90f);
            }

            // FIRED! slams down from big.
            float f = Phase(t, FiredAt, firedSeconds);
            fired.gameObject.SetActive(f > 0f);
            fired.localScale = firedScale * Mathf.Lerp(2.4f, 1f, Ease.InQuad(f));
            fired.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-8f, -2f, f));

            float sub = Ease.OutQuad(Phase(t, SubtitleAt, 0.3f));
            subtitle.alpha = sub;
            ((RectTransform)subtitle.transform).localScale = Vector3.one * Mathf.Lerp(0.9f, 1f, sub);

            // The time and money count up.
            float c = Phase(t, StatsAt, countSeconds);
            stats.alpha = Ease.OutQuad(Mathf.Clamp01(c * 3f));
            float count = Ease.OutQuad(c);
            time.text = Format.Duration(state.Elapsed * count);
            money.text = Money(state.Money * count);
            float bestPulse = c >= 1f ? 1f + 0.06f * Mathf.Sin((t - StatsAt - countSeconds) * 6f) : 1f;
            timeBest.transform.localScale = Vector3.one * (newBestTime ? bestPulse : 1f);
            moneyBest.transform.localScale = Vector3.one * (newBestMoney ? bestPulse : 1f);

            PopButton(mainMenu, Phase(t, ButtonsAt, buttonsSeconds));
            PopButton(playAgain, Phase(t, ButtonsAt + 0.08f, buttonsSeconds));
        }

        static void PopButton(Button button, float p)
        {
            var group = button.GetComponent<CanvasGroup>();
            group.alpha = Mathf.Clamp01(p * 2f);
            group.interactable = group.blocksRaycasts = p >= 1f;
            button.transform.parent.localScale = Vector3.one * Mathf.LerpUnclamped(0.5f, 1f, Ease.OutBack(p));
        }

        static float Phase(float t, float start, float seconds) => Mathf.Clamp01((t - start) / seconds);

        /// <summary>Whole money, as in the reference: "400$".</summary>
        static string Money(double amount) => $"{System.Math.Floor(amount):0}$";

        void OnPlayAgainClicked()
        {
            if (state == null || !state.IsOver || !IsShown)
                return;
            Leave();
            manager.Restart();
        }

        void OnMainMenuClicked()
        {
            if (state == null || !state.IsOver || !IsShown)
                return;
            Leave();
            manager.ShowMainMenu();
        }

        void Leave()
        {
            // A selected button takes Submit, so drop it before the panel hides.
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(null);
            GameAudio.Play(SoundEvent.ButtonClick);
            Hide();
        }
    }
}

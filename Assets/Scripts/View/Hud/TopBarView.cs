using Jam.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Jam.View
{
    /// <summary>
    /// Reputation and money share a safe top row independent of the board camera.
    /// On the TopBar prefab; HudView binds each run. Needs a Screen Space - Overlay canvas.
    /// </summary>
    public sealed class TopBarView : MonoBehaviour
    {
        [Tooltip("Reputation pill on the left of the top HUD row.")]
        [SerializeField] RectTransform starsPill;
        [Tooltip("Money pill on the right of the top HUD row.")]
        [SerializeField] RectTransform moneyPill;
        [SerializeField] TMP_Text money;

        [Header("Reputation stars")]
        [Tooltip("The filled stars over the empty ones: an Image of Filled type, Horizontal, from the left.")]
        [SerializeField] Image starsFill;
        [SerializeField] Sprite filledStar;
        [SerializeField] Sprite emptyStar;
        Image[] individualStars;
        [SerializeField, Min(1)] int starCount = 5;
        [Tooltip("One star's width as a share of the stars sprite's width, with even gaps between stars " +
                 "(0.1907 for the artists' stars). Each star is an equal share of reputation and fills smoothly.")]
        [SerializeField, Range(0.01f, 1f)] float starWidth = 0.1907f;

        [Header("Reputation feedback")]
        [Tooltip("The stars pill swells to this scale when reputation changes, then settles back.")]
        [SerializeField] Vector2 pulseScale = new Vector2(1.06f, 1.06f);
        [SerializeField, Min(0.01f)] float pulseSeconds = 0.3f;
        [Tooltip("Seconds the stars take to fill or empty completely.")]
        [SerializeField, Min(0.01f)] float fillSeconds = 0.25f;

        float lastReputation;
        float shownFraction;
        float pulse;
        CanvasGroup starsGroup, moneyGroup;

        void Awake()
        {
            starsGroup = GroupFor(starsPill);
            moneyGroup = GroupFor(moneyPill);
            if (filledStar != null && emptyStar != null)
            {
                individualStars = new Image[starCount];
                starsFill.enabled = false;
                var oldEmpty = starsPill.Find("Stars Empty");
                if (oldEmpty != null) oldEmpty.gameObject.SetActive(false);
                for (int i = 0; i < starCount; i++)
                {
                    var root = new GameObject("Star " + (i + 1), typeof(RectTransform), typeof(Image));
                    root.transform.SetParent(starsFill.transform.parent, false);
                    var rect = (RectTransform)root.transform;
                    var area = starsFill.rectTransform.rect;
                    float width = Mathf.Min(area.width / starCount * 0.92f, area.height * filledStar.rect.width / filledStar.rect.height);
                    rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * 0.5f;
                    rect.sizeDelta = new Vector2(width, width * filledStar.rect.height / filledStar.rect.width);
                    rect.anchoredPosition = starsFill.rectTransform.anchoredPosition
                        + Vector2.right * ((i - (starCount - 1) * 0.5f) * area.width / starCount);
                    var background = root.GetComponent<Image>();
                    background.sprite = emptyStar;
                    background.raycastTarget = false;
                    var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
                    fill.transform.SetParent(root.transform, false);
                    var fillRect = (RectTransform)fill.transform;
                    fillRect.anchorMin = Vector2.zero;
                    fillRect.anchorMax = Vector2.one;
                    fillRect.sizeDelta = Vector2.zero;
                    var image = fill.GetComponent<Image>();
                    image.sprite = filledStar;
                    image.type = Image.Type.Filled;
                    image.fillMethod = Image.FillMethod.Horizontal;
                    image.fillOrigin = 0;
                    image.raycastTarget = false;
                    individualStars[i] = image;
                }
            }
        }

        static CanvasGroup GroupFor(RectTransform pill) => pill.TryGetComponent<CanvasGroup>(out var group)
            ? group : pill.gameObject.AddComponent<CanvasGroup>();

        public void Bind(GameState state)
        {
            lastReputation = state.Reputation;
            shownFraction = state.Reputation / state.MaxReputation;
            pulse = 0f;
        }

        public void Show(GameState state)
        {
            money.text = $"{Format.Money(state.Money)}  <size=50%>+{Format.Money(state.IncomePerSecond)}/s</size>";
            starsGroup.alpha = state.Tutorial == TutorialStep.PartialDialogue || state.Tutorial == TutorialStep.BurnoutDialogue ? 0.22f : 1f;
            moneyGroup.alpha = state.Tutorial == TutorialStep.ChurnDialogue || state.Tutorial == TutorialStep.BurnoutDialogue ? 0.22f : 1f;

            var reputation = state.Reputation;
            if (reputation != lastReputation)
            {
                pulse = 1f;
                lastReputation = reputation;
            }

            var delta = Time.unscaledDeltaTime;
            shownFraction = Mathf.MoveTowards(shownFraction, reputation / state.MaxReputation, delta / fillSeconds);
            starsFill.fillAmount = StarsFill(shownFraction);
            if (individualStars != null)
                for (int i = 0; i < individualStars.Length; i++)
                    individualStars[i].fillAmount = Mathf.Clamp01(shownFraction * starCount - i);
            pulse = Mathf.MoveTowards(pulse, 0f, delta / pulseSeconds);
        }

        /// <summary>
        /// The share of the stars sprite to fill for this share of reputation: whole stars for each full
        /// step, part of the next star for the rest, so the empty gaps between stars don't count.
        /// </summary>
        float StarsFill(float fraction)
        {
            float stars = Mathf.Clamp01(fraction) * starCount;
            int whole = Mathf.FloorToInt(stars);
            if (whole >= starCount) return 1f;
            float pitch = starCount > 1 ? (1f - starWidth) / (starCount - 1) : 0f;
            return whole * pitch + (stars - whole) * starWidth;
        }

        void LateUpdate()
        {
            var safe = Screen.safeArea;
            float margin = Mathf.Max(8f, Mathf.Min(safe.width, safe.height) * 0.02f);
            float gap = margin;
            float maxSwellX = Mathf.Max(1f, pulseScale.x);
            float maxSwellY = Mathf.Max(1f, pulseScale.y);
            float width = Mathf.Min((safe.width - margin * 2 - gap) / (2 * maxSwellX), safe.height * 0.4f);
            float height = Mathf.Max(starsPill.rect.height / starsPill.rect.width,
                moneyPill.rect.height / moneyPill.rect.width) * width;
            float top = safe.yMax - margin - height * maxSwellY * 0.5f;
            float offset = (width * maxSwellX + gap) * 0.5f;
            var swell = Vector2.Lerp(Vector2.one, pulseScale, pulse);
            Place(starsPill, new Vector2(safe.center.x - offset, top), width, swell);
            Place(moneyPill, new Vector2(safe.center.x + offset, top), width, Vector2.one);
        }

        /// <summary>Positions HUD pills in screen space, independent of the board camera's zoom.</summary>
        void Place(RectTransform pill, Vector2 centre, float pixels, Vector2 swell)
        {
            float parentScale = pill.parent != null ? pill.parent.lossyScale.x : 1f;
            float scale = pixels / Mathf.Max(pill.rect.width * parentScale, 0.01f);
            pill.pivot = Vector2.one * 0.5f;
            pill.position = new Vector3(centre.x, centre.y, pill.position.z);
            pill.localScale = new Vector3(scale * swell.x, scale * swell.y, 1f);
        }
    }
}

using Jam.Core;
using TMPro;
using UnityEngine;

namespace Jam.View
{
    /// <summary>
    /// The top bar: money, income, reputation, users and time. On the TopBar prefab; the HudView
    /// calls Bind on every new run and Show every frame.
    /// </summary>
    public sealed class TopBarView : MonoBehaviour
    {
        [SerializeField] TMP_Text money;
        [SerializeField] TMP_Text income;
        [SerializeField] TMP_Text users;
        [SerializeField] TMP_Text time;

        [Header("Reputation")]
        [SerializeField] RectTransform reputationBar;
        [Tooltip("Stretched across the track; its right anchor follows reputation.")]
        [SerializeField] RectTransform reputationFill;
        [SerializeField] UnityEngine.UI.Graphic reputationFrame;
        [SerializeField] TMP_Text reputationValue;

        [Header("Reputation feedback")]
        [SerializeField] Color frameColor = new Color(1f, 1f, 1f, 0.12f);
        [SerializeField] Color gainColor = new Color32(80, 220, 120, 255);
        [SerializeField] Color lossColor = new Color32(240, 70, 70, 255);
        [SerializeField] Vector2 pulseScale = new Vector2(1.02f, 1.15f);
        [SerializeField, Min(0.01f)] float pulseSeconds = 0.3f;
        [Tooltip("Seconds the fill takes to move across the whole bar.")]
        [SerializeField, Min(0.01f)] float fillSeconds = 0.25f;

        float lastReputation;
        float shownFraction;
        float pulse;
        Color pulseColor;

        public void Bind(GameState state)
        {
            lastReputation = state.Reputation;
            shownFraction = state.Reputation / state.MaxReputation;
            pulse = 0f;
        }

        public void Show(GameState state)
        {
            money.text = Format.Money(state.Money);
            income.text = Format.Income(state.IncomePerSecond);
            users.text = state.Users.Count.ToString();
            time.text = Format.Duration(state.Elapsed);
            ShowReputation(state);
        }

        void ShowReputation(GameState state)
        {
            var reputation = state.Reputation;
            if (reputation != lastReputation)
            {
                pulse = 1f;
                pulseColor = reputation > lastReputation ? gainColor : lossColor;
                lastReputation = reputation;
            }

            var delta = Time.unscaledDeltaTime;
            shownFraction = Mathf.MoveTowards(shownFraction, reputation / state.MaxReputation, delta / fillSeconds);
            reputationFill.anchorMax = new Vector2(shownFraction, 1f);
            reputationValue.text = Mathf.CeilToInt(reputation).ToString();

            pulse = Mathf.MoveTowards(pulse, 0f, delta / pulseSeconds);
            reputationFrame.color = Color.Lerp(frameColor, pulseColor, pulse);
            reputationBar.localScale = Vector3.Lerp(Vector3.one, new Vector3(pulseScale.x, pulseScale.y, 1f), pulse);
        }
    }
}

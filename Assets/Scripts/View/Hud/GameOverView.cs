using Jam.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Jam.View
{
    /// <summary>
    /// The game-over panel and its Restart button. On the GameOverPanel prefab, which stays
    /// inactive until the HudView shows it.
    /// </summary>
    public sealed class GameOverView : MonoBehaviour
    {
        [SerializeField] TMP_Text finalMoney;
        [SerializeField] GameObject newBest;
        [SerializeField] TMP_Text best;
        [SerializeField] TMP_Text survived;

        [Header("Run breakdown")]
        [SerializeField] TMP_Text perfect;
        [SerializeField] TMP_Text partial;
        [SerializeField] TMP_Text bad;
        [SerializeField] TMP_Text churned;
        [SerializeField] TMP_Text peak;
        [SerializeField] TMP_Text maxTraits;
        [SerializeField] TMP_Text maxTraitsLabel;

        [SerializeField] UnityEngine.UI.Button restart;

        GameManager manager;
        GameState state;

        public bool IsShown => gameObject.activeSelf;

        void Awake() => restart.onClick.AddListener(OnRestartClicked);

        public void Show(GameState runState, GameManager gameManager)
        {
            state = runState;
            manager = gameManager;
            var stats = state.Stats;
            finalMoney.text = Format.Money(state.Money);
            newBest.SetActive(manager.IsNewHighScore);
            best.text = "Personal best: " + Format.Money(manager.HighScore);
            survived.text = "Survived " + Format.Duration(state.Elapsed);
            perfect.text = stats.PerfectMatches.ToString();
            partial.text = stats.PartialMatches.ToString();
            bad.text = stats.BadMatches.ToString();
            churned.text = stats.UsersChurned.ToString();
            peak.text = stats.PeakUsers.ToString();
            maxTraits.text = stats.UsersReachedMaxTraits.ToString();
            maxTraitsLabel.text = $"Users who reached {state.MaxTraitsPerUser} traits";
            gameObject.SetActive(true);
        }

        public void Hide() => gameObject.SetActive(false);

        void OnRestartClicked()
        {
            if (state == null || !state.IsOver)
                return;
            // A selected button takes Submit, so drop it before the panel hides.
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(null);
            GameAudio.Play(SoundEvent.ButtonClick);
            manager.Restart();
        }
    }
}

using System.Text;
using Jam.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Jam.View
{
    /// <summary>
    /// The top bar, pause overlay, game-over screen and F1 stats overlay. Reads the state every
    /// frame and rebinds on every GameStarted. Created by the GameManager.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class HudView : MonoBehaviour
    {
        const string Hidden = "hidden";
        const string ReputationUp = "reputation-up";
        const string ReputationDown = "reputation-down";
        const long PulseMilliseconds = 250;

        GameManager manager;
        GameState state;
        float lastReputation;
        bool gameOverShown;
        readonly StringBuilder debugText = new StringBuilder();

        Label money, income, reputationValue, users, time;
        VisualElement reputationBar, reputationFill;
        VisualElement pauseOverlay, gameOver, debugOverlay;
        Label finalMoney, newBest, best, survived, debugLabel;
        Label statPerfect, statPartial, statBad, statChurned, statPeak, statMaxTraits, statMaxTraitsLabel;
        Button restart;

        void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            money = root.Q<Label>("money");
            income = root.Q<Label>("income");
            reputationBar = root.Q("reputation-bar");
            reputationFill = root.Q("reputation-fill");
            reputationValue = root.Q<Label>("reputation-value");
            users = root.Q<Label>("users");
            time = root.Q<Label>("time");
            pauseOverlay = root.Q("pause-overlay");
            gameOver = root.Q("game-over");
            finalMoney = root.Q<Label>("final-money");
            newBest = root.Q<Label>("new-best");
            best = root.Q<Label>("best");
            survived = root.Q<Label>("survived");
            statPerfect = root.Q<Label>("stat-perfect");
            statPartial = root.Q<Label>("stat-partial");
            statBad = root.Q<Label>("stat-bad");
            statChurned = root.Q<Label>("stat-churned");
            statPeak = root.Q<Label>("stat-peak");
            statMaxTraits = root.Q<Label>("stat-max-traits");
            statMaxTraitsLabel = root.Q<Label>("stat-max-traits-label");
            restart = root.Q<Button>("restart");
            debugOverlay = root.Q("debug-overlay");
            debugLabel = root.Q<Label>("debug-text");

            // Not focusable: a hidden, focused button would still take Enter or Space and restart mid-run.
            restart.focusable = false;
            restart.clicked += OnRestartClicked;

            manager = GameManager.Instance;
            manager.GameStarted += Bind;
            if (manager.State != null)
                Bind(manager.State);
        }

        void OnDisable()
        {
            if (restart != null)
                restart.clicked -= OnRestartClicked;
            if (manager != null)
                manager.GameStarted -= Bind;
        }

        void Bind(GameState newState)
        {
            state = newState;
            lastReputation = state.Reputation;
            gameOverShown = false;
            gameOver.AddToClassList(Hidden);
        }

        void Update()
        {
            if (state == null)
                return;

            money.text = Format.Money(state.Money);
            income.text = Format.Income(state.IncomePerSecond);
            users.text = state.Users.Count.ToString();
            time.text = Format.Duration(state.Elapsed);
            UpdateReputation();

            pauseOverlay.EnableInClassList(Hidden, !state.IsPaused || state.IsOver);
            if (state.IsOver && !gameOverShown)
                ShowGameOver();

            var keyboard = Keyboard.current;
            if (Debug.isDebugBuild && keyboard != null && keyboard.f1Key.wasPressedThisFrame)
                debugOverlay.ToggleInClassList(Hidden);
            if (!debugOverlay.ClassListContains(Hidden))
                UpdateDebugOverlay();
        }

        void UpdateReputation()
        {
            var reputation = state.Reputation;
            reputationFill.style.width = Length.Percent(100f * reputation / state.MaxReputation);
            reputationValue.text = Mathf.CeilToInt(reputation).ToString();

            if (reputation > lastReputation)
                Pulse(ReputationUp);
            else if (reputation < lastReputation)
                Pulse(ReputationDown);
            lastReputation = reputation;
        }

        void Pulse(string className)
        {
            reputationBar.RemoveFromClassList(ReputationUp);
            reputationBar.RemoveFromClassList(ReputationDown);
            reputationBar.AddToClassList(className);
            reputationBar.schedule.Execute(() => reputationBar.RemoveFromClassList(className)).StartingIn(PulseMilliseconds);
        }

        void ShowGameOver()
        {
            gameOverShown = true;
            var stats = state.Stats;
            finalMoney.text = Format.Money(state.Money);
            newBest.EnableInClassList(Hidden, !manager.IsNewHighScore);
            best.text = "Personal best: " + Format.Money(manager.HighScore);
            survived.text = "Survived " + Format.Duration(state.Elapsed);
            statPerfect.text = stats.PerfectMatches.ToString();
            statPartial.text = stats.PartialMatches.ToString();
            statBad.text = stats.BadMatches.ToString();
            statChurned.text = stats.UsersChurned.ToString();
            statPeak.text = stats.PeakUsers.ToString();
            statMaxTraits.text = stats.UsersReachedMaxTraits.ToString();
            statMaxTraitsLabel.text = $"Users who reached {state.MaxTraitsPerUser} traits";
            gameOver.RemoveFromClassList(Hidden);
        }

        void OnRestartClicked()
        {
            if (state == null || !state.IsOver)
                return;
            GameAudio.Play(SoundEvent.ButtonClick);
            manager.Restart();
        }

        void UpdateDebugOverlay()
        {
            var byTraitCount = new int[state.MaxTraitsPerUser + 1];
            foreach (var user in state.Users)
                byTraitCount[Mathf.Min(user.Traits.Count, state.MaxTraitsPerUser)]++;

            var stats = state.Stats;
            debugText.Clear();
            debugText.Append("Users by trait count: ");
            for (var count = 1; count < byTraitCount.Length; count++)
                debugText.Append(count).Append(": ").Append(byTraitCount[count]).Append(count < byTraitCount.Length - 1 ? "  |  " : "\n");
            debugText.Append("Spawn interval: ").Append(state.SpawnInterval.ToString("0.00")).Append(" s\n");
            debugText.Append("Speed: x").Append(manager.Speed).Append("  |  Seed: ").Append(state.Seed).Append('\n');
            debugText.Append("Perfect ").Append(stats.PerfectMatches)
                .Append("  |  Partial ").Append(stats.PartialMatches)
                .Append("  |  Bad ").Append(stats.BadMatches)
                .Append("  |  Churned ").Append(stats.UsersChurned).Append('\n');
            debugText.Append("Peak users ").Append(stats.PeakUsers)
                .Append("  |  Reached max traits ").Append(stats.UsersReachedMaxTraits).Append('\n');
            debugText.Append("F1 hide  |  +/- speed  |  N spawn");
            debugLabel.text = debugText.ToString();
        }
    }
}

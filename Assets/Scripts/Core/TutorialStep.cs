using System;

namespace Jam.Core
{
    public enum TutorialStep
    {
        Play, PerfectPair, PerfectDialogue, PerfectExit, PartialPair, PartialDialogue,
        PartialExit, WaitingCustomer, ChurnDialogue, BurnoutDialogue
    }

    public sealed partial class GameState
    {
        public TutorialStep Tutorial { get; private set; }
        public User FocusUser { get; private set; }
        public bool PlacingLessonPair { get; private set; }
        public bool ShowingCupid => Tutorial == TutorialStep.PerfectDialogue || Tutorial == TutorialStep.PartialDialogue
            || Tutorial == TutorialStep.ChurnDialogue || Tutorial == TutorialStep.BurnoutDialogue;
        public bool ShowPatience => Tutorial == TutorialStep.Play || Tutorial == TutorialStep.BurnoutDialogue
            || Tutorial == TutorialStep.WaitingCustomer || Tutorial == TutorialStep.ChurnDialogue;
        bool TutorialBlocksInput => Tutorial != TutorialStep.Play && Tutorial != TutorialStep.PerfectPair
            && Tutorial != TutorialStep.PartialPair && Tutorial != TutorialStep.WaitingCustomer;

        public event Action<User> LessonUserCleared;
        public event Action OpeningCompleted;
        public event Action BurnoutExplained;
        private User lessonPartner, nextPartner;
        private bool watchBurnout;
        private float transitionTime;
        private int demonstrationArrivals;

        void SpawnLessonPair(TutorialStep step)
        {
            Tutorial = step;
            PlacingLessonPair = true;
            SpawnUser(new[] { new Trait(Shape.Circle, TraitColor.First) });
            SpawnUser(new[] { new Trait(step == TutorialStep.PerfectPair ? Shape.Circle : Shape.Triangle, TraitColor.First) });
            PlacingLessonPair = false;
        }

        bool TickTutorial(float dt)
        {
            switch (Tutorial)
            {
                case TutorialStep.Play: return false;
                case TutorialStep.WaitingCustomer:
                    FocusUser.PatienceRemaining = Math.Max(0, FocusUser.PatienceRemaining - dt);
                    if (FocusUser.PatienceRemaining == 0) Tutorial = TutorialStep.ChurnDialogue;
                    break;
                case TutorialStep.PerfectExit:
                case TutorialStep.PartialExit:
                    transitionTime -= dt;
                    if (transitionTime > 0) break;
                    if (Tutorial == TutorialStep.PerfectExit) SpawnLessonPair(TutorialStep.PartialPair);
                    else
                    {
                        foreach (var user in users.ToArray())
                        {
                            users.Remove(user);
                            LessonUserCleared?.Invoke(user);
                        }
                        Tutorial = TutorialStep.WaitingCustomer;
                        FocusUser = SpawnUser(new[] { new Trait(Shape.Square, TraitColor.Second) }, 4f);
                    }
                    break;
            }
            return true;
        }

        public void DismissCupid()
        {
            switch (Tutorial)
            {
                case TutorialStep.PerfectDialogue:
                case TutorialStep.PartialDialogue:
                    var result = Preview(FocusUser, lessonPartner);
                    Tutorial = result == MatchResult.Perfect ? TutorialStep.PerfectExit : TutorialStep.PartialExit;
                    ResolveMatch(FocusUser, lessonPartner, result);
                    lessonPartner = null;
                    transitionTime = 0.7f;
                    break;
                case TutorialStep.ChurnDialogue:
                    DrainPatience(0f);
                    Tutorial = TutorialStep.Play;
                    demonstrationArrivals = Stats.Arrivals;
                    if (!IsOver) SpawnLessonPair(TutorialStep.Play);
                    OpeningCompleted?.Invoke();
                    break;
                case TutorialStep.BurnoutDialogue:
                    nextPartner = FocusUser;
                    Tutorial = TutorialStep.Play;
                    BurnoutExplained?.Invoke();
                    break;
                default: return;
            }
            FocusUser = null;
        }
    }
}

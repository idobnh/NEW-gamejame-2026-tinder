using NUnit.Framework;
using UnityEngine;

namespace Jam.Core.Tests
{
    public class MilestonesTests
    {
        GameConfig config;
        GameState state;
        Milestones milestones;

        [SetUp]
        public void SetUp()
        {
            config = ScriptableObject.CreateInstance<GameConfig>();
            state = new GameState(config, seed: 7);
            state.Start();
            milestones = new Milestones(state, new[] { 2500f });
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(config);

        void Tick(int frames = 1)
        {
            for (int i = 0; i < frames; i++)
            {
                state.Tick(0.1f);
                milestones.Tick();
            }
        }

        [Test]
        public void BelowTheMilestone_NothingHappens()
        {
            state.Money = 2499;
            Tick(5);
            Assert.That(milestones.Next, Is.EqualTo(2500f));
            Assert.That(milestones.IsShowing, Is.False);
            Assert.That(state.IsHeld, Is.False);
        }

        [Test]
        public void ReachingIt_HoldsTheRun_UntilThePlayerPlaysOn()
        {
            float? reached = null;
            milestones.MilestoneReached += amount => reached = amount;
            state.Money = 2500;
            Tick();

            Assert.That(milestones.IsShowing, Is.True);
            Assert.That(reached, Is.EqualTo(2500f));
            Assert.That(milestones.Next, Is.Null, "the pill drops the goal once it's reached");
            Assert.That(state.IsHeld, Is.True);
            float elapsed = state.Elapsed;
            Tick(5);
            Assert.That(state.Elapsed, Is.EqualTo(elapsed), "the run stands still behind the screen");

            milestones.Continue();
            Assert.That(milestones.IsShowing, Is.False);
            Assert.That(state.IsHeld, Is.False);
            Tick(5);
            Assert.That(state.Elapsed, Is.GreaterThan(elapsed));
        }

        [Test]
        public void EachMilestone_ShowsOnceARun()
        {
            state.Money = 2500;
            Tick();
            milestones.Continue();
            state.Money = 9000;
            Tick(5);
            Assert.That(milestones.IsShowing, Is.False);
        }

        [Test]
        public void SeveralMilestones_ShowInTurn_AndAJumpPastTwoShowsOnlyTheHighest()
        {
            milestones = new Milestones(state, new[] { 5000f, 1000f, 2500f });
            int shown = 0;
            milestones.MilestoneReached += _ => shown++;

            state.Money = 1000;
            Tick();
            Assert.That(milestones.Reached, Is.EqualTo(1000f), "lowest first, whatever the order in the config");
            milestones.Continue();

            state.Money = 6000;
            Tick();
            Assert.That(milestones.Reached, Is.EqualTo(5000f));
            milestones.Continue();
            Tick(5);
            Assert.That(shown, Is.EqualTo(2));
            Assert.That(milestones.Next, Is.Null, "all reached");
        }

        [Test]
        public void WaitsWhilePausedOrHeldByCupid()
        {
            state.Money = 2500;
            state.SetPaused(true);
            Tick();
            Assert.That(milestones.IsShowing, Is.False, "not over the pause menu");
            state.SetPaused(false);

            state.IsHeld = true;
            Tick();
            Assert.That(milestones.IsShowing, Is.False, "not while Cupid talks");
            state.IsHeld = false;
            Tick();
            Assert.That(milestones.IsShowing, Is.True);
        }

        [Test]
        public void NoMilestones_NeverShows()
        {
            milestones = new Milestones(state, new float[0]);
            state.Money = 100000;
            Tick(5);
            Assert.That(milestones.IsShowing, Is.False);
        }
    }
}

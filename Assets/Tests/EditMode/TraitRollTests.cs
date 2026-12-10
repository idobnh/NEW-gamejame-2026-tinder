using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Jam.Core.Tests
{
    public class TraitRollTests
    {
        [Test]
        public void RollTraits_EveryCardHasOneColourAndDifferentShapes([Values(1, 2, 3)] int count)
        {
            var random = new System.Random(11);
            for (var i = 0; i < 500; i++)
            {
                var traits = random.RollTraits(count);

                Assert.That(traits, Has.Count.EqualTo(count));
                Assert.That(traits.Select(t => t.Color).Distinct().Count(), Is.EqualTo(1), "one colour per card");
                Assert.That(traits.Select(t => t.Shape).Distinct().Count(), Is.EqualTo(count), "no shape twice");
            }
        }

        [Test]
        public void RollTraits_WithOneTrait_EveryTraitComesUp()
        {
            var random = new System.Random(5);
            var seen = new HashSet<Trait>();
            for (var i = 0; i < 500; i++)
                seen.Add(random.RollTraits(1)[0]);

            Assert.That(seen, Is.EquivalentTo(Trait.All));
        }

        [Test]
        public void RollTraits_NeverMoreThanOneOfEachShape()
        {
            Assert.That(new System.Random(3).RollTraits(5), Has.Count.EqualTo(3));
        }

        [Test]
        public void SameColourCards_MatchPartially_WithNoSymbolInCommon()
        {
            var a = new[] { new Trait(Shape.Circle, TraitColor.First) };
            var b = new[] { new Trait(Shape.Square, TraitColor.First), new Trait(Shape.Triangle, TraitColor.First) };
            var c = new[] { new Trait(Shape.Square, TraitColor.Second) };

            Assert.That(MatchRules.Classify(a, b), Is.EqualTo(MatchResult.Partial), "same colour");
            Assert.That(MatchRules.Classify(b, c), Is.EqualTo(MatchResult.Partial), "a symbol in common");
            Assert.That(MatchRules.Classify(a, c), Is.EqualTo(MatchResult.Bad), "neither");
        }
    }
}

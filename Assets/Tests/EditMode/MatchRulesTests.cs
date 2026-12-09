using System.Collections.Generic;
using NUnit.Framework;
using static Jam.Core.Tests.TestTraits;

namespace Jam.Core.Tests
{
    public class MatchRulesTests
    {
        static IEnumerable<TestCaseData> Cases()
        {
            yield return Case(new[] { BlueCircle }, new[] { BlueCircle }, MatchResult.Perfect, "identical single traits");
            yield return Case(new[] { BlueCircle, OrangeSquare }, new[] { OrangeSquare, BlueCircle }, MatchResult.Perfect, "same set, different order");
            yield return Case(new[] { BlueCircle, OrangeSquare, PurpleTriangle }, new[] { PurpleTriangle, BlueCircle, OrangeSquare }, MatchResult.Perfect, "same three traits");
            yield return Case(new[] { BlueCircle }, new[] { BlueSquare }, MatchResult.Partial, "same colour");
            yield return Case(new[] { BlueCircle }, new[] { OrangeCircle }, MatchResult.Partial, "same shape");
            yield return Case(new[] { BlueCircle }, new[] { OrangeSquare }, MatchResult.Bad, "nothing in common");
            yield return Case(new[] { BlueCircle }, new[] { BlueCircle, OrangeSquare }, MatchResult.Partial, "smaller set inside the larger");
            yield return Case(new[] { BlueCircle, OrangeSquare }, new[] { BlueCircle, OrangeSquare, PurpleTriangle }, MatchResult.Partial, "two inside three");
            yield return Case(new[] { OrangeSquare }, new[] { BlueCircle, PurpleTriangle }, MatchResult.Bad, "different counts, nothing shared");
            yield return Case(new[] { BlueCircle }, new[] { BlueSquare, OrangeCircle }, MatchResult.Bad, "different counts, only look-alikes");
            yield return Case(new[] { BlueCircle, OrangeSquare }, new[] { BlueCircle, PurpleTriangle, OrangeTriangle }, MatchResult.Partial, "two and three, one shared");
            yield return Case(new[] { BlueCircle }, new[] { BlueCircle, OrangeSquare, PurpleTriangle }, MatchResult.Partial, "counts differ by two, one shared");
            yield return Case(new[] { BlueCircle }, new[] { BlueSquare, OrangeCircle, PurpleTriangle }, MatchResult.Bad, "counts differ by two, nothing shared");
            yield return Case(new[] { BlueCircle, OrangeSquare }, new[] { BlueCircle, OrangeTriangle }, MatchResult.Partial, "leftovers share a colour");
            yield return Case(new[] { BlueCircle, OrangeSquare }, new[] { BlueCircle, PurpleSquare }, MatchResult.Partial, "leftovers share a shape");
            yield return Case(new[] { BlueCircle, OrangeSquare }, new[] { BlueCircle, PurpleTriangle }, MatchResult.Bad, "leftovers share nothing");
            yield return Case(new[] { BlueCircle, OrangeSquare }, new[] { BlueSquare, OrangeCircle }, MatchResult.Bad, "nothing shared");
            yield return Case(new[] { BlueCircle, OrangeSquare, PurpleTriangle }, new[] { BlueCircle, OrangeSquare, BlueTriangle }, MatchResult.Partial, "three traits, leftovers share a shape");
            yield return Case(new[] { BlueCircle, OrangeSquare, PurpleTriangle }, new[] { BlueCircle, OrangeSquare, PurpleCircle }, MatchResult.Partial, "three traits, leftovers share a colour");
            yield return Case(new[] { BlueCircle, OrangeSquare, PurpleTriangle }, new[] { BlueCircle, OrangeSquare, BlueSquare }, MatchResult.Bad, "three traits, leftovers share nothing");
            yield return Case(new[] { BlueCircle, OrangeSquare, PurpleTriangle }, new[] { BlueCircle, OrangeCircle, PurpleCircle }, MatchResult.Bad, "three traits, only one shared");
        }

        static TestCaseData Case(Trait[] a, Trait[] b, MatchResult expected, string name) =>
            new TestCaseData(a, b).Returns(expected).SetName($"Classify: {name}");

        [TestCaseSource(nameof(Cases))]
        public MatchResult Classify(Trait[] a, Trait[] b) => MatchRules.Classify(a, b);

        [TestCaseSource(nameof(Cases))]
        public MatchResult Classify_IsSymmetric(Trait[] a, Trait[] b)
        {
            var forward = MatchRules.Classify(a, b);
            Assert.That(MatchRules.Classify(b, a), Is.EqualTo(forward));
            return forward;
        }
    }
}

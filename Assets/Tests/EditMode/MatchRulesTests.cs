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

            yield return Case(new[] { BlueCircle }, new[] { BlueSquare }, MatchResult.Partial, "one each, same colour");
            yield return Case(new[] { BlueCircle }, new[] { OrangeCircle }, MatchResult.Partial, "one each, same shape");
            yield return Case(new[] { BlueCircle }, new[] { OrangeSquare }, MatchResult.Bad, "one each, nothing in common");

            yield return Case(new[] { BlueCircle }, new[] { BlueSquare, OrangeTriangle }, MatchResult.Partial, "one and two, a colour in common");
            yield return Case(new[] { BlueCircle }, new[] { OrangeTriangle, PurpleCircle }, MatchResult.Partial, "one and two, a shape in common");
            yield return Case(new[] { BlueCircle }, new[] { OrangeSquare, PurpleTriangle }, MatchResult.Bad, "one and two, nothing in common");
            yield return Case(new[] { BlueCircle }, new[] { BlueCircle, OrangeSquare }, MatchResult.Partial, "one and two, a whole trait in common");

            yield return Case(new[] { BlueCircle, OrangeSquare }, new[] { BlueSquare, OrangeCircle }, MatchResult.Partial, "two each, colours and shapes in common");
            yield return Case(new[] { BlueCircle, BlueSquare }, new[] { OrangeTriangle, PurpleTriangle }, MatchResult.Bad, "two each, nothing in common");
            yield return Case(new[] { BlueCircle, BlueSquare }, new[] { PurpleTriangle, PurpleSquare }, MatchResult.Partial, "two each, one shape in common");

            yield return Case(new[] { BlueCircle, OrangeSquare }, new[] { PurpleTriangle, PurpleCircle, OrangeTriangle }, MatchResult.Partial, "two and three, shapes in common");
            yield return Case(new[] { BlueCircle, BlueSquare, OrangeCircle }, new[] { PurpleTriangle }, MatchResult.Bad, "three and one, nothing in common");
            yield return Case(new[] { BlueCircle, OrangeSquare, PurpleTriangle }, new[] { BlueCircle, OrangeSquare, BlueTriangle }, MatchResult.Partial, "three each, mostly shared");
            yield return Case(new[] { BlueCircle, OrangeCircle }, new[] { PurpleSquare, PurpleTriangle }, MatchResult.Bad, "colours and shapes all different");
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

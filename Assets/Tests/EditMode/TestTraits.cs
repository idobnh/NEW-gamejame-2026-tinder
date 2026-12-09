namespace Jam.Core.Tests
{
    /// <summary>The nine traits by their display names: First is blue, Second orange, Third purple.</summary>
    static class TestTraits
    {
        public static readonly Trait BlueCircle = new Trait(Shape.Circle, TraitColor.First);
        public static readonly Trait BlueSquare = new Trait(Shape.Square, TraitColor.First);
        public static readonly Trait BlueTriangle = new Trait(Shape.Triangle, TraitColor.First);
        public static readonly Trait OrangeCircle = new Trait(Shape.Circle, TraitColor.Second);
        public static readonly Trait OrangeSquare = new Trait(Shape.Square, TraitColor.Second);
        public static readonly Trait OrangeTriangle = new Trait(Shape.Triangle, TraitColor.Second);
        public static readonly Trait PurpleCircle = new Trait(Shape.Circle, TraitColor.Third);
        public static readonly Trait PurpleSquare = new Trait(Shape.Square, TraitColor.Third);
        public static readonly Trait PurpleTriangle = new Trait(Shape.Triangle, TraitColor.Third);
    }
}

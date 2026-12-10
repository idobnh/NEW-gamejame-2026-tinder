using System;
using System.Collections.Generic;

namespace Jam.Core
{
    public enum Shape { Circle, Square, Triangle }

    /// <summary>A card's colour (all its traits share it): blue / yellow / pink, set in BoardConfig.</summary>
    public enum TraitColor { First, Second, Third }

    public readonly struct Trait : IEquatable<Trait>
    {
        public readonly Shape Shape;
        public readonly TraitColor Color;

        public Trait(Shape shape, TraitColor color)
        {
            Shape = shape;
            Color = color;
        }

        /// <summary>All nine shape and colour combinations.</summary>
        public static readonly IReadOnlyList<Trait> All = BuildAll();

        public bool Equals(Trait other) => Shape == other.Shape && Color == other.Color;
        public override bool Equals(object obj) => obj is Trait other && Equals(other);
        public override int GetHashCode() => (int)Shape * 3 + (int)Color;
        public override string ToString() => $"{Color} {Shape}";

        public static bool operator ==(Trait a, Trait b) => a.Equals(b);
        public static bool operator !=(Trait a, Trait b) => !a.Equals(b);

        static Trait[] BuildAll()
        {
            var all = new Trait[9];
            var i = 0;
            foreach (Shape shape in Enum.GetValues(typeof(Shape)))
                foreach (TraitColor color in Enum.GetValues(typeof(TraitColor)))
                    all[i++] = new Trait(shape, color);
            return all;
        }
    }
}

using System;
using System.Globalization;

namespace Jam.View
{
    /// <summary>How numbers are written on screen and in logs.</summary>
    public static class Format
    {
        /// <summary>12,345$ (the sign after the number, as in the artists' HUD)</summary>
        /// <summary>Whole money without the sign: "2,512".</summary>
        public static string Number(double amount) =>
            Math.Floor(amount).ToString("N0", CultureInfo.InvariantCulture);

        public static string Money(double amount) =>
            Math.Floor(amount).ToString("N0", CultureInfo.InvariantCulture) + "$";

        /// <summary>m:ss</summary>
        public static string Duration(float seconds)
        {
            var whole = (int)Math.Max(0f, seconds);
            return $"{whole / 60}:{whole % 60:00}";
        }
    }
}

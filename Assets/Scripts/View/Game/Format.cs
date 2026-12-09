using System;
using System.Globalization;

namespace Jam.View
{
    /// <summary>How numbers are written on screen and in logs.</summary>
    public static class Format
    {
        /// <summary>$12,345</summary>
        public static string Money(double amount) =>
            "$" + Math.Floor(amount).ToString("N0", CultureInfo.InvariantCulture);

        /// <summary>+$14/s</summary>
        public static string Income(float perSecond) =>
            "+$" + Math.Round(perSecond).ToString("N0", CultureInfo.InvariantCulture) + "/s";

        /// <summary>m:ss</summary>
        public static string Duration(float seconds)
        {
            var whole = (int)Math.Max(0f, seconds);
            return $"{whole / 60}:{whole % 60:00}";
        }
    }
}

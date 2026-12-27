using System;
using System.Globalization;
using InfinityForge.Utilities;

namespace InfinityForge.UI
{
    /// <summary>Shared text formatting for interface numbers (large-number friendly).</summary>
    public static class UiFormat
    {
        public static string Number(double value)
            => Math.Abs(value) >= 1000d ? NumberFormatter.Format(value) : value.ToString("0.##", CultureInfo.InvariantCulture);

        /// <summary>"(+6)" or "(-5)", or an empty string when there is no difference.</summary>
        public static string Delta(double difference)
        {
            if (Math.Abs(difference) < 0.005d) return string.Empty;
            return $" ({(difference > 0d ? "+" : "-")}{Number(Math.Abs(difference))})";
        }

        /// <summary>A 0 to 1 value as a whole percent, e.g. "87%".</summary>
        public static string Percent(double fraction)
            => Math.Round(fraction * 100d).ToString("0", CultureInfo.InvariantCulture) + "%";
    }
}

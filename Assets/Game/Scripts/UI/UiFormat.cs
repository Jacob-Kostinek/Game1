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

        /// <summary>A time span such as "45s", "12m 5s", "3h 20m" or "2d 5h".</summary>
        public static string Duration(double seconds)
        {
            long total = double.IsNaN(seconds) || seconds < 0d ? 0L : (long)Math.Round(seconds);
            long days = total / 86400L;
            long hours = total % 86400L / 3600L;
            long minutes = total % 3600L / 60L;
            long secs = total % 60L;

            if (days > 0L) return $"{days}d {hours}h";
            if (hours > 0L) return $"{hours}h {minutes}m";
            if (minutes > 0L) return $"{minutes}m {secs}s";
            return $"{secs}s";
        }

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

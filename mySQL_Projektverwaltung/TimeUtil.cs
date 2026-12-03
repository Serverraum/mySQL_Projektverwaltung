using System;
using System.Globalization;
using System.Text.RegularExpressions;

namespace mySQL_Projektverwaltung
{
    /// <summary>Eingabe und Anzeige von Arbeitszeiten (in Stunden).</summary>
    public static class TimeUtil
    {
        public const decimal MaxHours = 999.99m;

        private static readonly Regex Plain = new Regex(@"^\d+(?:[.,]\d+)?$", RegexOptions.Compiled);
        private static readonly Regex HourMinute = new Regex(@"^(\d+):(\d{1,2})$", RegexOptions.Compiled);
        private static readonly Regex HoursMinutes = new Regex(@"^(\d+(?:[.,]\d+)?)\s*(?:h|std\.?)(?:\s*(\d{1,2})\s*(?:m|min\.?)?)?$", RegexOptions.Compiled);
        private static readonly Regex MinutesOnly = new Regex(@"^(\d+)\s*(?:m|min\.?)$", RegexOptions.Compiled);

        /// <summary>
        /// Liest eine Dauer in Stunden. Erlaubt: 1,5 / 1.5 / 1:30 / 1h / 1h30 / 1h 30m / 90m. Ergebnis auf 2 Nachkommastellen gerundet,
        /// 0 bis MaxHours.
        /// </summary>
        public static bool TryParseHours(string text, out decimal hours)
        {
            hours = 0m;
            if (string.IsNullOrWhiteSpace(text)) { return false; }
            string t = text.Trim().ToLowerInvariant();
            decimal value;
            Match m;
            if (Plain.IsMatch(t))
            {
                if (!decimal.TryParse(t.Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out value)) { return false; }
            }
            else if ((m = HourMinute.Match(t)).Success)
            {
                int minutes = int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);
                if (minutes >= 60) { return false; }
                value = decimal.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture) + minutes / 60m;
            }
            else if ((m = HoursMinutes.Match(t)).Success)
            {
                if (!decimal.TryParse(m.Groups[1].Value.Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out value)) { return false; }
                if (m.Groups[2].Success)
                {
                    int minutes = int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);
                    if (minutes >= 60) { return false; }
                    value += minutes / 60m;
                }
            }
            else if ((m = MinutesOnly.Match(t)).Success)
            {
                value = decimal.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture) / 60m;
            }
            else
            {
                return false;
            }
            value = Math.Round(value, 2, MidpointRounding.AwayFromZero);
            if (value < 0m || value > MaxHours) { return false; }
            hours = value;
            return true;
        }

        /// <summary>Stunden für die Anzeige, z. B. 1,5 oder 2 (höchstens 2 Nachkommastellen).</summary>
        public static string FormatHours(decimal hours, CultureInfo culture = null)
        {
            return hours.ToString("0.##", culture ?? CultureInfo.CurrentCulture);
        }

        /// <summary>Laufzeit der Stoppuhr als hh:mm:ss (Stunden auch über 24 hinaus).</summary>
        public static string FormatElapsed(TimeSpan elapsed)
        {
            if (elapsed < TimeSpan.Zero) { elapsed = TimeSpan.Zero; }
            return ((int)elapsed.TotalHours).ToString("00", CultureInfo.InvariantCulture) + ":"
                + elapsed.Minutes.ToString("00", CultureInfo.InvariantCulture) + ":"
                + elapsed.Seconds.ToString("00", CultureInfo.InvariantCulture);
        }

        /// <summary>Gelaufene Zeit in Stunden, auf 2 Nachkommastellen gerundet, mindestens 0,01.</summary>
        public static decimal ElapsedToHours(TimeSpan elapsed)
        {
            decimal h = Math.Round((decimal)elapsed.TotalHours, 2, MidpointRounding.AwayFromZero);
            return h < 0.01m ? 0.01m : h;
        }
    }
}

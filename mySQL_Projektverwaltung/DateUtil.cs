#nullable enable
using System;

namespace mySQL_Projektverwaltung
{
    public static class DateUtil
    {
        /// <summary>
        /// Wandelt ein Datum in die sortierbare ISO-8601-Form um: "12.03.2024" -> "2024-03-12T00:00:00".
        /// Gibt false zurück, wenn der Text kein Datum ist.
        /// </summary>
        public static bool TryToIso8601(string? text, out string iso)
        {
            if (DateTime.TryParse(text, out DateTime date))
            {
                iso = date.ToString("s");
                return true;
            }
            iso = "";
            return false;
        }
    }
}

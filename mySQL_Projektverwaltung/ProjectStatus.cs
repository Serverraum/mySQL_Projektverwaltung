#nullable enable
using System;

namespace mySQL_Projektverwaltung
{
    /// <summary>
    /// Status eines Projekts, gespeichert in proj.completed (int):
    /// 0 = offen (rot), 1 = abgeschlossen (grün), 2 = vorerst abgeschlossen, kann wiederkommen (orange).
    /// </summary>
    public enum ProjectStatus
    {
        Open = 0,
        Completed = 1,
        Paused = 2
    }

    public static class ProjectStatusInfo
    {
        /// <summary>
        /// Liest den Status aus dem DB-Wert (int bei MySQL, je nach Spaltentyp auch bool/Text bei SQLite).
        /// NULL/unbekannt = offen; jeder andere Wert außer 0 und 2 gilt wie früher als "abgeschlossen".
        /// </summary>
        public static ProjectStatus FromDb(object? value)
        {
            if (value == null || value == DBNull.Value) { return ProjectStatus.Open; }
            if (value is bool b) { return b ? ProjectStatus.Completed : ProjectStatus.Open; }

            string text = Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture)?.Trim() ?? "";
            if (text.Equals("true", StringComparison.OrdinalIgnoreCase)) { return ProjectStatus.Completed; }
            if (text.Equals("false", StringComparison.OrdinalIgnoreCase)) { return ProjectStatus.Open; }
            if (!long.TryParse(text, out long number)) { return ProjectStatus.Open; }

            if (number == 0) { return ProjectStatus.Open; }
            if (number == 2) { return ProjectStatus.Paused; }
            return ProjectStatus.Completed;
        }

        public static int ToDb(ProjectStatus status) => (int)status;

        /// <summary>Reihenfolge beim Klick auf den Knopf: offen -> abgeschlossen -> vorerst abgeschlossen -> offen.</summary>
        public static ProjectStatus Next(ProjectStatus status)
        {
            switch (status)
            {
                case ProjectStatus.Open: return ProjectStatus.Completed;
                case ProjectStatus.Completed: return ProjectStatus.Paused;
                default: return ProjectStatus.Open;
            }
        }
    }
}

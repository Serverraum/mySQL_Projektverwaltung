using System;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace mySQL_Projektverwaltung
{
    /// <summary>
    /// Einfaches Logbuch: schreibt nach %APPDATA%\mySQL_Projektverwaltung\logs\app-JJJJ-MM-TT.log.
    /// Logging darf selbst nie eine Exception auslösen.
    /// </summary>
    public static class Log
    {
        private static readonly object sync = new object();
        private const int KeepDays = 30;
        private static bool cleaned;

        public static string LogDirectory
        {
            get
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "mySQL_Projektverwaltung", "logs");
            }
        }

        public static string CurrentLogFile
        {
            get { return Path.Combine(LogDirectory, "app-" + DateTime.Now.ToString("yyyy-MM-dd") + ".log"); }
        }

        public static void Info(string message) { Write("INFO ", message, null); }

        public static void Warn(string message) { Write("WARN ", message, null); }

        public static void Error(string message, Exception ex = null) { Write("ERROR", message, ex); }

        /// <summary>
        /// Schreibt die Exception ins Log und zeigt dem Benutzer eine verständliche Meldung
        /// (ohne Stacktrace; der steht nur in der Logdatei).
        /// </summary>
        public static void ShowError(Exception ex, string context = null)
        {
            Error(context ?? "Fehler", ex);
            try
            {
                string text = string.IsNullOrEmpty(context) ? ex.Message : context + "\r\n\r\n" + ex.Message;
                MessageBox.Show(text + "\r\n\r\nDetails stehen in der Logdatei:\r\n" + CurrentLogFile,
                    "Fehler", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch { /* Anzeige darf nicht erneut scheitern */ }
        }

        private static void Write(string level, string message, Exception ex)
        {
            try
            {
                StringBuilder sb = new StringBuilder();
                sb.Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff")).Append(' ').Append(level).Append(' ').Append(message);
                if (ex != null) { sb.AppendLine().Append(ex.ToString()); }
                sb.AppendLine();
                lock (sync)
                {
                    Directory.CreateDirectory(LogDirectory);
                    File.AppendAllText(CurrentLogFile, sb.ToString(), Encoding.UTF8);
                    if (!cleaned) { cleaned = true; DeleteOldLogs(); }
                }
                System.Diagnostics.Debug.WriteLine(sb.ToString());
            }
            catch { /* z.B. Platte voll / keine Rechte: Logging ist best effort */ }
        }

        private static void DeleteOldLogs()
        {
            try
            {
                foreach (string file in Directory.GetFiles(LogDirectory, "app-*.log"))
                {
                    if (File.GetLastWriteTime(file) < DateTime.Now.AddDays(-KeepDays)) { File.Delete(file); }
                }
            }
            catch { }
        }
    }

    /// <summary>
    /// Statuszeile am unteren Fensterrand statt MessageBoxen für Erfolgsmeldungen.
    /// Kann aus jedem Thread aufgerufen werden; Main zeigt den Text an.
    /// </summary>
    public static class Status
    {
        public static event Action<string> Changed;

        public static void Set(string message)
        {
            Action<string> handler = Changed;
            if (handler != null) { handler(message); }
        }
    }
}

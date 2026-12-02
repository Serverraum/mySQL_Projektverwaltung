using System;

namespace mySQL_Projektverwaltung
{
    /// <summary>
    /// Zentrale Ereignisse zwischen Steuerelementen und Fenstern. Ersetzt das Durchsuchen von
    /// Application.OpenForms: Sender kennen die Empfänger nicht, Empfänger melden sich selbst an/ab.
    /// </summary>
    public static class AppEvents
    {
        /// <summary>Projektliste hat sich geändert (neues Projekt, geänderte Stammdaten): Auswahlfenster neu laden.</summary>
        public static event Action ProjectListChanged;

        /// <summary>Ein Projekt soll im Hauptfenster geladen werden.</summary>
        public static event Action<long> ProjectSelected;

        public static void RaiseProjectListChanged()
        {
            Action handler = ProjectListChanged;
            if (handler != null) { handler(); }
        }

        public static void RaiseProjectSelected(long projID)
        {
            Action<long> handler = ProjectSelected;
            if (handler != null) { handler(projID); }
        }
    }
}

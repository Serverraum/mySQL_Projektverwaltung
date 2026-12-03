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

        /// <summary>Die Arbeitsstunden eines Projekts haben sich geändert oder wurden geladen (Projekt-ID).</summary>
        public static event Action<long> ProjectHoursChanged;

        /// <summary>Lehrstühle/Arbeitsgruppen wurden geändert (Parameter: LSID und AGID, die danach angezeigt werden sollen; null = egal).</summary>
        public static event Action<string, string> LsAgChanged;

        public static void RaiseLsAgChanged(string lsId, string agId)
        {
            Action<string, string> handler = LsAgChanged;
            if (handler != null) { handler(lsId, agId); }
        }

        public static void RaiseProjectHoursChanged(long projID)
        {
            Action<long> handler = ProjectHoursChanged;
            if (handler != null) { handler(projID); }
        }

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

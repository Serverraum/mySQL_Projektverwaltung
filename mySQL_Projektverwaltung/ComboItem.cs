#nullable enable
using System;
using System.Windows.Forms;

namespace mySQL_Projektverwaltung
{
    /// <summary>
    /// Eintrag einer ComboBox mit Datenbank-ID und Anzeigetext. Die ID wird direkt verwendet, statt den Datensatz
    /// über den Anzeigenamen wiederzufinden (doppelte Namen würden sonst den falschen Datensatz treffen).
    /// </summary>
    public sealed class ComboItem
    {
        public string Id { get; }
        public string Text { get; }

        public ComboItem(string id, string text)
        {
            Id = id;
            Text = text;
        }

        public override string ToString() => Text;

        /// <summary>ID des gewählten Eintrags; wirft eine verständliche Exception, wenn nichts gewählt ist.</summary>
        public static string SelectedId(ComboBox box, string what)
        {
            if (box.SelectedItem is ComboItem item) { return item.Id; }
            throw new InvalidOperationException("Bitte " + what + " auswählen.");
        }
    }
}

using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace mySQL_Projektverwaltung
{
    /// <summary>Gespeicherte Fensterposition und -größe (Normalzustand) samt "maximiert"-Kennzeichen.</summary>
    public class SavedWindow
    {
        public int X { get; set; }
        public int Y { get; set; }
        public int Width { get; set; }  // 0 = noch nichts gespeichert
        public int Height { get; set; }
        public bool Maximized { get; set; }
    }

    public sealed partial class Settings
    {
        public SavedWindow MainWindow { get; set; } = new SavedWindow();
        public SavedWindow ProjAuswahlWindow { get; set; } = new SavedWindow();
    }

    /// <summary>Fenster beim Beenden merken und beim Start wiederherstellen (nur auf sichtbaren Bildschirmbereichen).</summary>
    public static class WindowPlacement
    {
        /// <summary>Muss vor dem Anzeigen des Fensters aufgerufen werden (z. B. im Konstruktor).</summary>
        public static void Restore(Form form, SavedWindow saved)
        {
            if (form == null || saved == null || saved.Width <= 0 || saved.Height <= 0) { return; }
            Rectangle target = new Rectangle(saved.X, saved.Y, saved.Width, saved.Height);
            // Sichtbar genug? Sonst (Bildschirm abgesteckt, Auflösung geändert) bei der Standardposition bleiben.
            bool visible = Screen.AllScreens.Any(s =>
            {
                Rectangle overlap = Rectangle.Intersect(s.WorkingArea, target);
                return overlap.Width >= 100 && overlap.Height >= 50;
            });
            if (!visible) { return; }
            form.StartPosition = FormStartPosition.Manual;
            form.Bounds = target;
            if (saved.Maximized) { form.WindowState = FormWindowState.Maximized; }
        }

        /// <summary>Aktuellen Zustand merken. Im minimierten Zustand bleibt der gespeicherte Wert unverändert.</summary>
        public static void Capture(Form form, SavedWindow saved)
        {
            if (form == null || saved == null || form.IsDisposed) { return; }
            if (form.WindowState == FormWindowState.Minimized) { return; }
            Rectangle b = form.WindowState == FormWindowState.Normal ? form.Bounds : form.RestoreBounds;
            if (b.Width <= 0 || b.Height <= 0) { return; }
            saved.X = b.X;
            saved.Y = b.Y;
            saved.Width = b.Width;
            saved.Height = b.Height;
            saved.Maximized = form.WindowState == FormWindowState.Maximized;
        }
    }
}

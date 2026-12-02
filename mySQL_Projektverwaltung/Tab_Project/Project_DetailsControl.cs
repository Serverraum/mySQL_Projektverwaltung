using Microsoft.VisualBasic;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

//~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~//
//  Hard Connection to/from:                 //
//   - ProjMain  (project_MainControl1)      //
//   (For Save-Function)                     //
//~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~//
namespace mySQL_Projektverwaltung.Tab_Project
{
    public partial class Project_DetailsControl : UserControl
    {
        private Font defaultFont;
        private bool toolbarBusy; // verhindert Rückkopplung, solange die Leiste selbst Änderungen macht
        private ToolStripButton btBold, btItalic, btUnderline, btColor;
        private ToolStripComboBox cbSize;

        public Project_DetailsControl()
        {
            InitializeComponent();
            defaultFont = (Font)richTextBox1.Font.Clone();
            richTextBox1.HideSelection = false; // Markierung bleibt sichtbar, wenn man auf einen Knopf klickt
            InitFormatToolbar();
            richTextBox1.SelectionChanged += (s, e) => UpdateToolbarState();
        }

        /// <summary>
        /// Einfache Formatierungsleiste über dem Textfeld: Fett, Kursiv, Unterstrichen, Schriftgröße, Textfarbe
        /// und ein Knopf, der alle Formatierungen entfernt. Mit Markierung wirken die Knöpfe auf die Markierung,
        /// ohne Markierung auf den weiter getippten Text (nur "Formatierung entfernen" dann auf den gesamten Text).
        /// </summary>
        private void InitFormatToolbar()
        {
            var bar = new ToolStrip
            {
                Dock = DockStyle.Top,
                GripStyle = ToolStripGripStyle.Hidden,
                RenderMode = ToolStripRenderMode.System
            };
            Font baseFont = SystemFonts.MessageBoxFont ?? SystemFonts.DefaultFont;

            btBold = new ToolStripButton("F") { ToolTipText = "Fett (Strg+B)", DisplayStyle = ToolStripItemDisplayStyle.Text, Font = new Font(baseFont, FontStyle.Bold) };
            btBold.Click += (s, e) => ToggleStyle(FontStyle.Bold);
            btItalic = new ToolStripButton("K") { ToolTipText = "Kursiv (Strg+I)", DisplayStyle = ToolStripItemDisplayStyle.Text, Font = new Font(baseFont, FontStyle.Italic) };
            btItalic.Click += (s, e) => ToggleStyle(FontStyle.Italic);
            btUnderline = new ToolStripButton("U") { ToolTipText = "Unterstrichen (Strg+U)", DisplayStyle = ToolStripItemDisplayStyle.Text, Font = new Font(baseFont, FontStyle.Underline) };
            btUnderline.Click += (s, e) => ToggleStyle(FontStyle.Underline);

            cbSize = new ToolStripComboBox { ToolTipText = "Schriftgröße", AutoSize = false, Width = 50 };
            foreach (string sz in new[] { "8", "9", "10", "11", "12", "14", "16", "18", "20", "24", "28", "36" }) { cbSize.Items.Add(sz); }
            cbSize.SelectedIndexChanged += (s, e) => ApplySizeFromBox();
            cbSize.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; ApplySizeFromBox(); } };

            btColor = new ToolStripButton("A") { ToolTipText = "Textfarbe wählen", DisplayStyle = ToolStripItemDisplayStyle.Text, Font = new Font(baseFont, FontStyle.Bold) };
            btColor.Click += (s, e) => ChooseColor();

            var clear = new ToolStripButton("Formatierung entfernen")
            {
                ToolTipText = "Entfernt Fett, Kursiv, Unterstrichen, Farbe und Schriftgröße (Markierung, sonst gesamter Text)",
                DisplayStyle = ToolStripItemDisplayStyle.Text
            };
            clear.Click += (s, e) => ClearFormatting();

            bar.Items.AddRange(new ToolStripItem[] { btBold, btItalic, btUnderline, new ToolStripSeparator(), cbSize, btColor, new ToolStripSeparator(), clear });
            Controls.Add(bar);
            // Direkt über dem Textfeld, aber unter den beiden Kopfzeilen einsortieren.
            Controls.SetChildIndex(bar, Controls.GetChildIndex(richTextBox1) + 1);
        }

        private void UpdateToolbarState()
        {
            if (toolbarBusy) { return; }
            toolbarBusy = true;
            try
            {
                Font f = richTextBox1.SelectionFont; // null bei gemischter Markierung
                btBold.Checked = f != null && f.Style.HasFlag(FontStyle.Bold);
                btItalic.Checked = f != null && f.Style.HasFlag(FontStyle.Italic);
                btUnderline.Checked = f != null && f.Style.HasFlag(FontStyle.Underline);
                cbSize.Text = f != null ? Math.Round(f.Size).ToString() : "";
                Color c = richTextBox1.SelectionColor;
                btColor.ForeColor = c.IsEmpty ? richTextBox1.ForeColor : c;
                f?.Dispose();
            }
            catch (Exception) { /* nur Anzeige */ }
            finally { toolbarBusy = false; }
        }

        private void ToggleStyle(FontStyle style)
        {
            Font cur = richTextBox1.SelectionFont;
            bool add = cur == null || !cur.Style.HasFlag(style);
            cur?.Dispose();
            ModifyFonts(f =>
            {
                bool has = f.Style.HasFlag(style);
                if (add == has) { return null; }
                return new Font(f, add ? f.Style | style : f.Style & ~style);
            });
        }

        private void ApplySizeFromBox()
        {
            if (toolbarBusy) { return; }
            if (!float.TryParse(cbSize.Text, out float size) || size < 4 || size > 96) { return; }
            ModifyFonts(f => Math.Abs(f.Size - size) > 0.01f ? new Font(f.FontFamily, size, f.Style) : null);
        }

        private void ChooseColor()
        {
            using (var dlg = new ColorDialog { FullOpen = true })
            {
                Color current = richTextBox1.SelectionColor;
                if (!current.IsEmpty) { dlg.Color = current; }
                if (dlg.ShowDialog(this) != DialogResult.OK) { return; }
                richTextBox1.SelectionColor = dlg.Color;
            }
            richTextBox1.Focus();
            if (richTextBox1.SelectionLength > 0) { OnSaveStateChanged(); }
            UpdateToolbarState();
        }

        /// <summary>Setzt Schriftart, -größe, -stil und -farbe der Markierung (ohne Markierung: des gesamten Textes) auf den Standard.</summary>
        private void ClearFormatting()
        {
            RichTextBox rtb = richTextBox1;
            int origStart = rtb.SelectionStart, origLength = rtb.SelectionLength;
            if (rtb.TextLength == 0) { return; }
            toolbarBusy = true;
            SetRedraw(rtb, false);
            try
            {
                if (origLength == 0) { rtb.SelectAll(); }
                rtb.SelectionFont = defaultFont;
                rtb.SelectionColor = rtb.ForeColor;
                rtb.SelectionCharOffset = 0;
            }
            finally
            {
                rtb.Select(origStart, origLength);
                SetRedraw(rtb, true);
                rtb.Invalidate();
                toolbarBusy = false;
            }
            rtb.Focus();
            OnSaveStateChanged();
            UpdateToolbarState();
        }

        /// <summary>
        /// Wendet <paramref name="transform"/> auf jeden Schriftabschnitt der Markierung an. Ohne Markierung
        /// wirkt die Änderung auf den weiter getippten Text. Die Funktion liefert eine neue Schrift oder null,
        /// wenn nichts zu ändern ist.
        /// </summary>
        private void ModifyFonts(Func<Font, Font> transform)
        {
            RichTextBox rtb = richTextBox1;
            int origStart = rtb.SelectionStart;
            int origLength = rtb.SelectionLength;

            if (origLength == 0)
            {
                Font cur = rtb.SelectionFont ?? rtb.Font;
                Font neu = transform(cur);
                if (neu != null) { rtb.SelectionFont = neu; neu.Dispose(); }
                rtb.Focus();
                UpdateToolbarState();
                return;
            }

            int start = origStart, end = origStart + origLength;
            bool changed = false;
            toolbarBusy = true;
            rtb.SuspendLayout();
            SetRedraw(rtb, false);
            try
            {
                // Abschnitte gleicher Schrift zusammenfassen: pro Zeichen die Schrift lesen, bei Wechsel den Abschnitt anwenden.
                int runStart = start;
                Font runFont = null;
                for (int i = start; i <= end; i++)
                {
                    Font current = null;
                    if (i < end)
                    {
                        rtb.Select(i, 1);
                        current = rtb.SelectionFont;
                    }
                    bool same = i < end && runFont != null && current != null
                        && runFont.Name == current.Name && runFont.Size == current.Size && runFont.Style == current.Style;
                    if (!same)
                    {
                        if (runFont != null && i > runStart)
                        {
                            Font neu = transform(runFont);
                            if (neu != null)
                            {
                                rtb.Select(runStart, i - runStart);
                                rtb.SelectionFont = neu;
                                neu.Dispose();
                                changed = true;
                            }
                        }
                        runFont?.Dispose();
                        runFont = current;
                        runStart = i;
                    }
                    else
                    {
                        current?.Dispose();
                    }
                }
                runFont?.Dispose();
            }
            finally
            {
                rtb.Select(origStart, origLength);
                SetRedraw(rtb, true);
                rtb.ResumeLayout();
                rtb.Invalidate();
                toolbarBusy = false;
            }
            rtb.Focus();
            if (changed) { OnSaveStateChanged(); }
            UpdateToolbarState();
        }

        private const int WM_SETREDRAW = 0x000B;
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
        private static void SetRedraw(Control c, bool on)
        {
            SendMessage(c.Handle, WM_SETREDRAW, on ? (IntPtr)1 : IntPtr.Zero, IntPtr.Zero);
        }

        public event EventHandler SaveStateChanged;

        private void OnSaveStateChanged()
        {
            SaveStateChanged?.Invoke(this, EventArgs.Empty);
        }

        public void ReLoad_Project_DetailsControl(long projID)
        {
            string sql = "SELECT desc_long FROM proj WHERE projID=@projID";
            DbConnParam.DbConn.Instance.DbAddCmd(sql);
            DbConnParam.DbConn.Instance.CmdAddParam("@projID", projID);
            string text = "";
            try
            {
                text = DbConnParam.DbConn.Instance.DbScalarString("");
                richTextBox1.Rtf = text;
            }
            catch (ArgumentException) //Falls Text nicht im RTF-Format ist, Fallback auf Normaltext.
            {
                richTextBox1.Text = text;
            }
        }
        public string Save_Project_DetailsControl() { return richTextBox1.Rtf; }

        private void richTextBox1_KeyPress(object sender, KeyPressEventArgs e)
        {
            /*------ Change SaveState ------*/
            OnSaveStateChanged();
            // Searched all Applications. Now this will be returned at first Startup of this function.
            //
            //foreach (var item in Application.OpenForms)
            //{
            //    Main main = item as Main;
            //    if (main != null)
            //    {
            //        main.project_MainControl1.SaveStateChanged();
            //    }
            //}
        }

        private void button1_Click(object sender, EventArgs e)
        {

        }
    }
}

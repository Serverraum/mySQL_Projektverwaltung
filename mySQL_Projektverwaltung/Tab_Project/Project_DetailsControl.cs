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
        private float defaultFontSize;

        public Project_DetailsControl()
        {
            InitializeComponent();
            defaultFontSize = richTextBox1.Font.Size;
            richTextBox1.HideSelection = false; // Markierung bleibt sichtbar, wenn man auf einen Knopf klickt
            InitFormatToolbar();
        }

        /// <summary>
        /// Kleine Werkzeugleiste über dem Textfeld, um Formatierungen (fett, kursiv, unterstrichen, Schriftgröße)
        /// wieder zu entfernen. Gilt für die Markierung; ohne Markierung für den gesamten Text.
        /// </summary>
        private void InitFormatToolbar()
        {
            var bar = new ToolStrip
            {
                Dock = DockStyle.Top,
                GripStyle = ToolStripGripStyle.Hidden,
                RenderMode = ToolStripRenderMode.System
            };
            bar.Items.Add(MakeFormatButton("Fett entfernen", "F", FontStyle.Bold,
                "Fett entfernen (Markierung, sonst gesamter Text)", (s, e) => RemoveStyle(FontStyle.Bold)));
            bar.Items.Add(MakeFormatButton("Kursiv entfernen", "K", FontStyle.Italic,
                "Kursiv entfernen (Markierung, sonst gesamter Text)", (s, e) => RemoveStyle(FontStyle.Italic)));
            bar.Items.Add(MakeFormatButton("Unterstrichen entfernen", "U", FontStyle.Underline,
                "Unterstreichung entfernen (Markierung, sonst gesamter Text)", (s, e) => RemoveStyle(FontStyle.Underline)));
            bar.Items.Add(new ToolStripSeparator());

            var size = new ToolStripButton("Standardschriftgröße")
            {
                ToolTipText = "Schriftgröße auf Standard zurücksetzen (Markierung, sonst gesamter Text)",
                DisplayStyle = ToolStripItemDisplayStyle.Text
            };
            size.Click += (s, e) => ResetFontSize();
            bar.Items.Add(size);

            var all = new ToolStripButton("Alles zurücksetzen")
            {
                ToolTipText = "Fett, Kursiv, Unterstrichen, Durchgestrichen und Schriftgröße entfernen (Markierung, sonst gesamter Text)",
                DisplayStyle = ToolStripItemDisplayStyle.Text
            };
            all.Click += (s, e) => ResetAllFormatting();
            bar.Items.Add(all);

            Controls.Add(bar);
            // Direkt über dem Textfeld, aber unter den beiden Kopfzeilen einsortieren.
            Controls.SetChildIndex(bar, Controls.GetChildIndex(richTextBox1) + 1);
        }

        private static ToolStripButton MakeFormatButton(string text, string letter, FontStyle style, string tooltip, EventHandler onClick)
        {
            var btn = new ToolStripButton(letter)
            {
                ToolTipText = tooltip,
                AccessibleName = text,
                DisplayStyle = ToolStripItemDisplayStyle.Text
            };
            // Der Buchstabe wird im jeweiligen Stil dargestellt (F fett, K kursiv, U unterstrichen).
            btn.Font = new Font(SystemFonts.MessageBoxFont ?? SystemFonts.DefaultFont, style);
            btn.Click += onClick;
            return btn;
        }

        private void RemoveStyle(FontStyle style)
        {
            ModifyFonts(f => f.Style.HasFlag(style) ? new Font(f, f.Style & ~style) : null);
        }

        private void ResetFontSize()
        {
            ModifyFonts(f => Math.Abs(f.Size - defaultFontSize) > 0.01f ? new Font(f.FontFamily, defaultFontSize, f.Style) : null);
        }

        private void ResetAllFormatting()
        {
            const FontStyle remove = FontStyle.Bold | FontStyle.Italic | FontStyle.Underline | FontStyle.Strikeout;
            ModifyFonts(f =>
            {
                FontStyle style = f.Style & ~remove;
                if (style == f.Style && Math.Abs(f.Size - defaultFontSize) <= 0.01f) { return null; }
                return new Font(f.FontFamily, defaultFontSize, style);
            });
        }

        /// <summary>
        /// Wendet <paramref name="transform"/> auf jeden Schriftabschnitt der Markierung an (ohne Markierung: auf den
        /// gesamten Text). Die Funktion liefert eine neue Schrift oder null, wenn nichts zu ändern ist.
        /// </summary>
        private void ModifyFonts(Func<Font, Font> transform)
        {
            RichTextBox rtb = richTextBox1;
            int origStart = rtb.SelectionStart;
            int origLength = rtb.SelectionLength;
            bool wholeText = origLength == 0;
            int start = wholeText ? 0 : origStart;
            int end = wholeText ? rtb.TextLength : origStart + origLength;
            if (end <= start) { return; }

            bool changed = false;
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
            }
            rtb.Focus();
            if (changed) { OnSaveStateChanged(); }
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

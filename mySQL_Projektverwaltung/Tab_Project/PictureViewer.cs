using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace mySQL_Projektverwaltung
{
    /// <summary>Einfache Großansicht für Bilder: eingepasst oder in Originalgröße (Doppelklick), Blättern mit Pfeiltasten.</summary>
    internal sealed class PictureViewer : Form
    {
        private sealed class SmoothBox : PictureBox
        {
            protected override void OnPaint(PaintEventArgs pe)
            {
                pe.Graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                pe.Graphics.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
                base.OnPaint(pe);
            }
        }

        private readonly IList<Bitmap> pictures;
        private int index;
        private bool actualSize;
        private readonly Panel host = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Color.Black };
        private readonly SmoothBox box = new SmoothBox { SizeMode = PictureBoxSizeMode.Zoom, Dock = DockStyle.Fill };

        public PictureViewer(IList<Bitmap> pictures, int startIndex)
        {
            this.pictures = pictures;
            index = Math.Max(0, Math.Min(startIndex, pictures.Count - 1));

            StartPosition = FormStartPosition.CenterParent;
            Rectangle area = Screen.FromPoint(Cursor.Position).WorkingArea;
            Size = new Size(Math.Max(400, area.Width * 7 / 10), Math.Max(300, area.Height * 8 / 10));
            KeyPreview = true;
            ShowInTaskbar = false;
            MinimizeBox = false;

            host.Controls.Add(box);
            Controls.Add(host);
            box.DoubleClick += (s, e) => ToggleActualSize();
            KeyDown += OnViewerKeyDown;
            ShowCurrent();
        }

        private void OnViewerKeyDown(object sender, KeyEventArgs e)
        {
            switch (e.KeyCode)
            {
                case Keys.Escape: Close(); e.Handled = true; break;
                case Keys.Left:
                case Keys.PageUp: Step(-1); e.Handled = true; break;
                case Keys.Right:
                case Keys.PageDown: Step(1); e.Handled = true; break;
                case Keys.Enter:
                case Keys.Space: ToggleActualSize(); e.Handled = true; break;
            }
        }

        private void Step(int delta)
        {
            int next = index + delta;
            if (next < 0 || next >= pictures.Count) { return; }
            index = next;
            ShowCurrent();
        }

        private void ToggleActualSize()
        {
            actualSize = !actualSize;
            if (actualSize)
            {
                box.Dock = DockStyle.None;
                box.SizeMode = PictureBoxSizeMode.AutoSize;
                box.Location = new Point(0, 0);
            }
            else
            {
                host.AutoScrollPosition = new Point(0, 0);
                box.SizeMode = PictureBoxSizeMode.Zoom;
                box.Dock = DockStyle.Fill;
            }
            ShowCurrent();
        }

        private void ShowCurrent()
        {
            Bitmap bm = pictures[index];
            box.Image = bm;
            Text = "Bild " + (index + 1) + " von " + pictures.Count + " - " + bm.Width + " x " + bm.Height + " px"
                + (actualSize ? " (Originalgröße)" : " (eingepasst)")
                + "   |   Doppelklick: Originalgröße/eingepasst, Pfeiltasten: blättern, Esc: schließen";
        }
    }
}

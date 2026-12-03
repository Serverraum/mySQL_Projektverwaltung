using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Windows.Forms;
using System.Windows.Forms.VisualStyles;

namespace mySQL_Projektverwaltung
{
    public partial class PictureList : UserControl
    {
        public PictureList()
        {
            InitializeComponent();
            // Zusätzliche Einträge im Kontextmenü: Großansicht und Speichern.
            mnuView = new ToolStripMenuItem("Bild &vergrößern...", null, (s, e) => OpenViewer(ClickedIndex));
            mnuSaveAs = new ToolStripMenuItem("Bild &speichern unter...", null, (s, e) => SavePicture(ClickedIndex));
            ctxPictures.Items.Insert(0, mnuView);
            ctxPictures.Items.Insert(1, mnuSaveAs);
            ctxPictures.Items.Insert(2, new ToolStripSeparator());
            Disposed += (s, e) => { CloseViewer(); foreach (Bitmap b in Pictures) { b.Dispose(); } Pictures.Clear(); };
        }
        private ToolStripMenuItem mnuView, mnuSaveAs;
        public double projID = 0;
        /*--------- --------- --------- --- Fremdcode Beginn -- --------- --------- ---------*/
        /*--------- http://www.csharphelper.com/howtos/howto_edit_picture_list.html ---------*/
        // The currently loaded pictures.
        private List<Bitmap> Pictures = new List<Bitmap>();
        // Parallel zu Pictures: DB-ID jedes Bildes (-1 = unbekannt), damit es auch aus der DB gelöscht werden kann.
        private List<long> PictureIds = new List<long>();
        // Name der ID-Spalte (erste Spalte der Tabelle pictures), beim Laden aus der DB ermittelt.
        private string pictureIdColumn = null;
        private const int PictureMargin = 8;

        // The index of the picture we clicked or
        // the picture before which we clicked.
        private int ClickedIndex = -1;
        private int pictureIndex;
        /// <summary>Entfernt die PictureBoxes und gibt ihre Handles frei (Controls.Clear() allein disposed nicht; die Bitmaps gehören der Liste).</summary>
        private void ClearPanel()
        {
            List<Control> old = new List<Control>();
            foreach (Control c in panPictures.Controls) { old.Add(c); }
            panPictures.Controls.Clear();
            foreach (Control c in old) { c.Dispose(); }
        }

        /// <summary>Gibt alle geladenen Bitmaps frei und leert die Listen.</summary>
        private void DisposePictures()
        {
            CloseViewer(); // das Fenster zeigt die Bilder dieser Liste direkt an
            ClearPanel();
            foreach (Bitmap bm in Pictures) { bm.Dispose(); }
            Pictures.Clear();
            PictureIds.Clear();
        }

        /// <summary>
        /// Erzeugt eine Bitmap, die nicht mehr von Datei/Stream abhängt (new Bitmap(path) sperrt die Datei,
        /// new Bitmap(stream) verlangt einen offenen Stream).
        /// </summary>
        private static Bitmap BitmapFromBytes(byte[] data)
        {
            using (MemoryStream ms = new MemoryStream(data))
            using (Bitmap tmp = new Bitmap(ms))
            {
                Bitmap copy = new Bitmap(tmp); // übernimmt keine Metadaten (EXIF) mehr
                // GDI+ ignoriert die EXIF-Ausrichtung: Handy-Fotos würden sonst seitlich liegen.
                try
                {
                    if (Array.IndexOf(tmp.PropertyIdList, 0x0112) >= 0)
                    {
                        byte[] v = tmp.GetPropertyItem(0x0112).Value;
                        RotateFlipType t = RotateFlipType.RotateNoneFlipNone;
                        switch (v != null && v.Length > 0 ? v[0] : 1)
                        {
                            case 2: t = RotateFlipType.RotateNoneFlipX; break;
                            case 3: t = RotateFlipType.Rotate180FlipNone; break;
                            case 4: t = RotateFlipType.Rotate180FlipX; break;
                            case 5: t = RotateFlipType.Rotate90FlipX; break;
                            case 6: t = RotateFlipType.Rotate90FlipNone; break;
                            case 7: t = RotateFlipType.Rotate270FlipX; break;
                            case 8: t = RotateFlipType.Rotate270FlipNone; break;
                        }
                        if (t != RotateFlipType.RotateNoneFlipNone) { copy.RotateFlip(t); }
                    }
                }
                catch (Exception) { /* Ausrichtung nicht lesbar: Bild unverändert anzeigen */ }
                return copy;
            }
        }

        /// <summary>Liest eine Bilddatei, ohne sie zu sperren. PNG/JPEG werden unverändert gespeichert (kein Neu-Kodieren als PNG).</summary>
        private void InsertPicFile(int index, string filename)
        {
            byte[] raw = File.ReadAllBytes(filename);
            Bitmap bm = BitmapFromBytes(raw);
            string ext = Path.GetExtension(filename).ToLowerInvariant();
            bool keepOriginal = ext == ".png" || ext == ".jpg" || ext == ".jpeg";
            InsertPics(index, bm, keepOriginal ? raw : null);
        }

        private const int MaxPictureBytes = 16777215;

        /// <summary>PictureBox mit hochwertiger Verkleinerung (Standard-Interpolation wirkt bei großen Bildern körnig).</summary>
        private sealed class SmoothPictureBox : PictureBox
        {
            protected override void OnPaint(PaintEventArgs pe)
            {
                pe.Graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                pe.Graphics.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
                base.OnPaint(pe);
            }
        }

        private void ArrangePanel()
        {
            ClearPanel();
            int i = 0;
            foreach (Bitmap picture in Pictures)
            {
                if (pictureIndex <= i)
                {
                    PictureBox pic = new SmoothPictureBox();
                    pic.SizeMode = PictureBoxSizeMode.Zoom;
                    pic.Image = picture;
                    pic.Visible = true;
                    pic.MouseDown += pic_MouseDown;
                    pic.DoubleClick += pic_DoubleClick;
                    panPictures.Controls.Add(pic);
                };
                i++;
            }

            // Add one placeholder PictureBox.
            PictureBox placeholder = new PictureBox();
            placeholder.Size = new Size(0, 0);
            placeholder.Visible = true;
            placeholder.MouseDown += pic_MouseDown;
            panPictures.Controls.Add(placeholder);

            LayoutPictures();
        }

        private bool layouting;

        /// <summary>Größe eines Bildes so wählen, dass es komplett in den verfügbaren Platz passt (nie vergrößern).</summary>
        private static Size FitSize(Size original, int maxW, int maxH)
        {
            double scale = Math.Min(1.0, Math.Min(maxW / (double)Math.Max(1, original.Width), maxH / (double)Math.Max(1, original.Height)));
            return new Size(Math.Max(1, (int)(original.Width * scale)), Math.Max(1, (int)(original.Height * scale)));
        }

        /// <summary>
        /// Ordnet die vorhandenen PictureBoxes an und passt ihre Größe an die Anzeige an: jedes Bild ist
        /// vollständig sichtbar (Höhe und Breite), mehrere Bilder stehen nebeneinander.
        /// </summary>
        private void LayoutPictures()
        {
            int count = panPictures.Controls.Count - 1; // letztes Control = Platzhalter
            if (count < 0 || layouting || pictureIndex + count > Pictures.Count) { return; }
            layouting = true;
            panPictures.SuspendLayout();
            try
            {
                panPictures.AutoScrollPosition = new Point(0, 0);
                int innerW = Math.Max(40, panPictures.Width - 2 * SystemInformation.Border3DSize.Width - 2 * PictureMargin);
                int innerH = Math.Max(40, panPictures.Height - 2 * SystemInformation.Border3DSize.Height - 2 * PictureMargin);

                Size[] sizes = new Size[count];
                int total = 0;
                for (int pass = 0; pass < 2; pass++)
                {
                    total = 0;
                    for (int i = 0; i < count; i++)
                    {
                        Bitmap bm = Pictures[pictureIndex + i];
                        sizes[i] = FitSize(bm.Size, innerW, innerH);
                        total += sizes[i].Width + PictureMargin;
                    }
                    // Passen die Bilder nicht nebeneinander, erscheint ein waagerechter Scrollbalken:
                    // dessen Höhe vorab abziehen, damit kein senkrechter dazukommt.
                    if (pass == 0 && total - PictureMargin > innerW) { innerH = Math.Max(40, innerH - SystemInformation.HorizontalScrollBarHeight); }
                    else { break; }
                }

                int x = PictureMargin;
                for (int i = 0; i < count; i++)
                {
                    Control c = panPictures.Controls[i];
                    c.Size = sizes[i];
                    c.Location = new Point(x, PictureMargin + (innerH - sizes[i].Height) / 2);
                    x += sizes[i].Width + PictureMargin;
                }
                panPictures.Controls[count].Location = new Point(x, PictureMargin);
            }
            finally
            {
                panPictures.ResumeLayout(true);
                layouting = false;
            }
        }

        private void pic_DoubleClick(object sender, EventArgs e)
        {
            PictureBox pic = sender as PictureBox;
            if (pic == null) { return; }
            OpenViewer(panPictures.Controls.IndexOf(pic) + pictureIndex);
        }

        private void OpenViewer(int index)
        {
            if (index < 0 || index >= Pictures.Count) { return; }
            // Nicht modal: Das Projektauswahlfenster und das Hauptfenster bleiben bedienbar.
            // Beim Projektwechsel (oder Löschen eines Bildes) wird das Fenster automatisch geschlossen.
            CloseViewer();
            PictureViewer viewer = new PictureViewer(Pictures, index);
            openViewer = viewer;
            viewer.FormClosed += (s, e) =>
            {
                if (ReferenceEquals(openViewer, viewer)) { openViewer = null; }
                viewer.Dispose();
            };
            viewer.Show(FindForm());
        }

        private PictureViewer openViewer;

        private void CloseViewer()
        {
            PictureViewer v = openViewer;
            openViewer = null;
            if (v != null && !v.IsDisposed) { v.Close(); }
        }

        private void SavePicture(int index)
        {
            if (index < 0 || index >= Pictures.Count) { return; }
            using (SaveFileDialog dlg = new SaveFileDialog())
            {
                dlg.Title = "Bild speichern";
                dlg.Filter = "PNG (*.png)|*.png|JPEG (*.jpg)|*.jpg|Bitmap (*.bmp)|*.bmp";
                dlg.FileName = "Bild_" + (index + 1) + ".png";
                dlg.OverwritePrompt = true;
                if (dlg.ShowDialog(FindForm()) != DialogResult.OK) { return; }
                try
                {
                    string ext = Path.GetExtension(dlg.FileName).ToLowerInvariant();
                    ImageFormat format = ImageFormat.Png;
                    if (ext == ".jpg" || ext == ".jpeg") { format = ImageFormat.Jpeg; }
                    else if (ext == ".bmp") { format = ImageFormat.Bmp; }
                    Pictures[index].Save(dlg.FileName, format);
                    Status.Set("Bild gespeichert: " + Path.GetFileName(dlg.FileName));
                }
                catch (Exception ex)
                {
                    Log.ShowError(ex);
                }
            }
        }

        private void pic_MouseDown(object sender, MouseEventArgs e)
        {
            // Ignore left mouse clicks.
            if (e.Button != MouseButtons.Right) return;

            // Display the context menu.
            PictureBox pic = sender as PictureBox;
            ShowContextMenu(new Point(pic.Left + e.X, pic.Top + e.Y));
        }

        private void panPictures_MouseDown(object sender, MouseEventArgs e)
        {
            // Ignore left mouse clicks.
            if (e.Button != MouseButtons.Right) return;

            // Display the context menu.
            ShowContextMenu(e.Location);
        }

        private void mnuMoveLeft_Click(object sender, EventArgs e)
        {
            if (pictureIndex > 0) { pictureIndex--; }
            //Bitmap bm = Pictures[ClickedIndex];
            //Pictures.RemoveAt(ClickedIndex);
            //Pictures.Insert(ClickedIndex - 1, bm);
            ArrangePanel();
        }

        private void mnuMoveRight_Click(object sender, EventArgs e)
        {
            if (pictureIndex < Pictures.Count()) { pictureIndex++; }
            //Bitmap bm = Pictures[ClickedIndex];
            //Pictures.RemoveAt(ClickedIndex);
            //Pictures.Insert(ClickedIndex + 1, bm);
            ArrangePanel();
        }

        private void mnuDeletePicture_Click(object sender, EventArgs e)
        {
            if (MessageBox.Show(
                "Dieses Bild wirklich löschen?",
                "Bild löschen", MessageBoxButtons.YesNo) == DialogResult.Yes)
            {
                DeletePics(ClickedIndex);
                ArrangePanel();
            }
        }

        // Let the user insert a picture.
        private void mnuInsertPicture_Click(object sender, EventArgs e)
        {
            try
            {
                if (ofdPicture.ShowDialog() == DialogResult.OK)
                {
                    int i = 0;
                    foreach (string filename in ofdPicture.FileNames)
                    {
                        InsertPicFile(ClickedIndex + i, filename);
                        i++;
                    }
                    ArrangePanel();
                }
            }
            catch (Exception ex)
            {
                Log.ShowError(ex);
            }
        }

        // Prepare the context menu and display it.
        private void ShowContextMenu(Point location)
        {
            // Assume we click after the final picture.
            bool clicked_on_picture = false;
            ClickedIndex = Pictures.Count;

            // See if we clicked on or before a picture.
            int x = location.X + panPictures.HorizontalScroll.Value;
            //for (int i = 0; i < Pictures.Count; i++)
            for (int i = pictureIndex; i < Pictures.Count; i++)
            {
                // See if we are before the next picture.
                x -= PictureMargin;
                if (x < 0)
                {
                    ClickedIndex = i;
                    break;
                }

                // See if we are on this picture.
                x -= panPictures.Controls[(i - pictureIndex)].Width;
                if (x < 0)
                {
                    ClickedIndex = i;
                    clicked_on_picture = true;
                    break;
                }
            }

            // Enable and disable context menu items.
            mnuMoveLeft.Enabled =
                (clicked_on_picture && (ClickedIndex > 0));
            mnuMoveRight.Enabled =
                (clicked_on_picture && (ClickedIndex < Pictures.Count - 1));
            mnuDeletePicture.Enabled = clicked_on_picture;
            mnuView.Enabled = clicked_on_picture;
            mnuSaveAs.Enabled = clicked_on_picture;
            mnuInsertPicture.Enabled = !clicked_on_picture;

            // Display the context menu.
            ctxPictures.Show(panPictures, location);
        }
        /*--------- --------- --------- ---- Fremdcode Ende --- --------- --------- ---------*/

        private void bt_right_Click(object sender, EventArgs e)
        {

            if (pictureIndex < Pictures.Count() - 1) { pictureIndex++; }
            ArrangePanel();
        }

        private void bt_left_Click(object sender, EventArgs e)
        {
            if (pictureIndex > 0) { pictureIndex--; }
            ArrangePanel();
        }

        //Bitmap bm = new Bitmap(filename);
        //Pictures.Insert(ClickedIndex + i, bm);
        //     Bitmap bmp = new Bitmap(pictureBox2.Image);

        private void PictureList_DragDrop(object sender, DragEventArgs e)
        {
            // Handle FileDrop data.
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                // Assign the file names to a string array, in 
                // case the user has selected multiple files.
                string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);
                try
                {
                    //Bitmap bm = new Bitmap(Image.FromFile(files[0]));
                    //Pictures.Insert(ClickedIndex + i, bm);
                    ClickedIndex = Pictures.Count;
                    int i = 0;
                    foreach (string file in files)
                    {
                        InsertPicFile(ClickedIndex + i, file);
                        i++;
                    }
                    ArrangePanel();
                    //// Assign the first image to the picture variable.
                    //this.picture = Image.FromFile(files[0]);
                    //// Set the picture location equal to the drop point.
                    //this.pictureLocation = this.PointToClient(new Point(e.X, e.Y));
                }
                catch (Exception ex)
                {
                    Log.ShowError(ex);
                    return;
                }
            }
            /*
            // Handle Bitmap data.
            if (e.Data.GetDataPresent(DataFormats.Bitmap))
            {
                try
                {
                    // Create an Image and assign it to the picture variable.
                    this.picture = (Image)e.Data.GetData(DataFormats.Bitmap);
                    // Set the picture location equal to the drop point.
                    this.pictureLocation = this.PointToClient(new Point(e.X, e.Y));
                }
                catch (Exception ex)
                {
                    Log.ShowError(ex);
                    return;
                }
            }
            // Force the form to be redrawn with the image.
            this.Invalidate();*/
        }

        private void PictureList_DragEnter(object sender, DragEventArgs e)
        {
            // If the data is a file or a bitmap, display the copy cursor.
            if (e.Data.GetDataPresent(DataFormats.Bitmap) ||
               e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                e.Effect = DragDropEffects.Copy;
            }
            else
            {
                e.Effect = DragDropEffects.None;
            }
        }


        public DateTime keyTime = new DateTime();

        private void panPictures_KeyDown(object sender, KeyEventArgs e)
        {
            if (((e.KeyCode == Keys.V && e.Control) || e.KeyCode == Keys.Left || e.KeyCode == Keys.Right) && keyTime.AddSeconds(0.2) < DateTime.Now) //Update screen only when needed; Add Slowness
            {
                if ((e.KeyCode == Keys.V && e.Control) && Clipboard.ContainsImage())
                {
                    ClickedIndex = Pictures.Count;

                    Bitmap bm;
                    using (Image clip = Clipboard.GetImage())
                    {
                        bm = new Bitmap(clip);
                    }
                    InsertPics(ClickedIndex, bm);
                }
                if (e.KeyCode == Keys.Left && pictureIndex > 0) { pictureIndex--; } //Left Key pushes Pics to left
                if (e.KeyCode == Keys.Right && pictureIndex < Pictures.Count() - 1) { pictureIndex++; } //Right Key pushes Pics to right
                ArrangePanel();
                keyTime = DateTime.Now;
            }

        }


        private void panPictures_Scroll(object sender, ScrollEventArgs e)
        {

            panPictures.Invalidate();

        }
        private void panPictures_MouseWheel(object sender, System.Windows.Forms.MouseEventArgs e)
        {
            if (keyTime.AddSeconds(0.05) < DateTime.Now)
            {
                // Update the drawing based upon the mouse wheel scrolling.
                panPictures.Invalidate();
                keyTime = DateTime.Now;
            }
        }

        private void panPictures_Resize(object sender, EventArgs e)
        {
            LayoutPictures(); // Bilder an die neue Fenstergröße anpassen
            panPictures.Invalidate();
        }



        /*------ Insert Pics into DB and screen ------*/

        public static byte[] ImageToByte2(Image img)
        {
            using (var stream = new MemoryStream())
            {
                img.Save(stream, System.Drawing.Imaging.ImageFormat.Png);

                if (stream.Length > MaxPictureBytes) { throw new ArgumentOutOfRangeException("Picture-Size "+stream.Length.ToString() + " Bytes longer than 16777215 Bytes/15MiB"); }
                return stream.ToArray();
            }
        }


        private const int MaxPictureSide = 2048; // längste Seite in Pixel; größere Bilder werden verkleinert
        private const long JpegQuality = 85L;

        /// <summary>Prüft, ob das Bild echte Transparenz enthält (bei Format32bppArgb steht das Alpha-Format immer an).</summary>
        private static bool HasTransparency(Bitmap bm)
        {
            Rectangle rect = new Rectangle(0, 0, bm.Width, bm.Height);
            BitmapData bd = bm.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            try
            {
                byte[] row = new byte[bd.Stride > 0 ? bd.Stride : -bd.Stride];
                for (int y = 0; y < bm.Height; y++)
                {
                    IntPtr ptr = IntPtr.Add(bd.Scan0, y * bd.Stride);
                    System.Runtime.InteropServices.Marshal.Copy(ptr, row, 0, bm.Width * 4);
                    for (int x = 3; x < bm.Width * 4; x += 4) { if (row[x] != 255) { return true; } }
                }
                return false;
            }
            finally { bm.UnlockBits(bd); }
        }

        private static byte[] EncodePng(Bitmap bm)
        {
            using (MemoryStream ms = new MemoryStream())
            {
                bm.Save(ms, ImageFormat.Png);
                return ms.ToArray();
            }
        }

        private static byte[] EncodeJpeg(Bitmap bm)
        {
            ImageCodecInfo codec = ImageCodecInfo.GetImageEncoders().FirstOrDefault(c => c.FormatID == ImageFormat.Jpeg.Guid);
            if (codec == null) { return null; }
            using (MemoryStream ms = new MemoryStream())
            using (EncoderParameters ep = new EncoderParameters(1))
            {
                ep.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, JpegQuality);
                bm.Save(ms, codec, ep);
                return ms.ToArray();
            }
        }

        /// <summary>
        /// Verkleinert große Bilder (längste Seite höchstens MaxPictureSide) und wählt das kleinste sinnvolle Format:
        /// PNG (verlustfrei), JPEG nur wenn das Bild keine Transparenz hat und deutlich kleiner wird (&lt; 60 % von PNG),
        /// oder die unveränderte Originaldatei, falls sie nicht größer ist. Gibt die zu speichernde Bitmap zurück
        /// (bei Verkleinerung eine neue; die übergebene wird dann freigegeben).
        /// </summary>
        private static Bitmap PrepareForStorage(Bitmap bm, byte[] rawData, out byte[] data)
        {
            bool resized = false;
            int longest = Math.Max(bm.Width, bm.Height);
            if (longest > MaxPictureSide)
            {
                double scale = (double)MaxPictureSide / longest;
                int w = Math.Max(1, (int)Math.Round(bm.Width * scale));
                int h = Math.Max(1, (int)Math.Round(bm.Height * scale));
                Bitmap scaled = new Bitmap(w, h, PixelFormat.Format32bppArgb);
                using (Graphics g = Graphics.FromImage(scaled))
                using (System.Drawing.Imaging.ImageAttributes ia = new System.Drawing.Imaging.ImageAttributes())
                {
                    g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
                    ia.SetWrapMode(System.Drawing.Drawing2D.WrapMode.TileFlipXY); // keine hellen Ränder
                    g.DrawImage(bm, new Rectangle(0, 0, w, h), 0, 0, bm.Width, bm.Height, GraphicsUnit.Pixel, ia);
                }
                bm.Dispose();
                bm = scaled;
                resized = true;
            }

            byte[] best = EncodePng(bm);
            if (!HasTransparency(bm))
            {
                byte[] jpg = EncodeJpeg(bm);
                if (jpg != null && jpg.Length < best.Length * 0.6) { best = jpg; }
            }
            if (rawData != null && !resized && rawData.Length <= best.Length) { best = rawData; }
            data = best;
            return bm;
        }

        /// <summary>Speichert das Bild in der DB und nimmt es in die Liste auf (die Liste übernimmt dann die Bitmap). rawData: bereits kodierte Bytes, sonst wird als PNG kodiert.</summary>
        private void InsertPics(int index, Bitmap bm, byte[] rawData = null)
        {
            bool added = false;
            // Zuerst in die DB: Das Bild erscheint nur dann in der Liste, wenn es auch gespeichert wurde
            // (sonst wäre es nach dem nächsten Laden des Projekts einfach weg).
            try
            {
                // Verkleinern/komprimieren, bevor gespeichert wird (die Anzeige verwendet dasselbe, ggf. verkleinerte Bild).
                byte[] data;
                bm = PrepareForStorage(bm, rawData, out data);
                if (data.Length > MaxPictureBytes)
                {
                    throw new ArgumentOutOfRangeException("Picture-Size " + data.Length.ToString() + " Bytes longer than 16777215 Bytes/15MiB");
                }
                string sql = @"INSERT INTO pictures (projID, pic) VALUES (@projID, @pic)";
                DbConnParam.DbConn.Instance.DbAddCmd(sql);
                DbConnParam.DbConn.Instance.CmdAddParam("@projID", projID);
                DbConnParam.DbConn.Instance.CmdAddParam("@pic", data);
                int i = DbConnParam.DbConn.Instance.DbExecuteNonQuery();
                if (i == 1)
                {
                    long newId = DbConnParam.DbConn.Instance.DbLastInsertId();
                    index = Math.Max(0, Math.Min(index, Pictures.Count));
                    Pictures.Insert(index, bm);
                    PictureIds.Insert(index, newId > 0 ? newId : -1);
                    added = true;
                }
            }
            catch (ArgumentOutOfRangeException e)
            {
                MessageBox.Show(e.Message);
            }
            catch (Exception e) { Log.ShowError(e); }
            finally
            {
                // Nicht gespeichert -> nicht in der Liste -> Bitmap freigeben.
                if (!added) { bm.Dispose(); }
            }
        }
        /*------ Remove Pics from DB and screen ------*/
        private void DeletePics(int index)
        {
            if (index < 0 || index >= Pictures.Count) { return; }

            //Do Database-Stuff
            long id = PictureIds[index];
            if (id >= 0 && !string.IsNullOrEmpty(pictureIdColumn))
            {
                try
                {
                    // Spaltenname stammt aus den DB-Metadaten (nicht aus Benutzereingaben); projID als zusätzliche Absicherung.
                    string sql = "DELETE FROM pictures WHERE `" + pictureIdColumn + "` = @id AND projID = @projID";
                    DbConnParam.DbConn.Instance.DbAddCmd(sql);
                    DbConnParam.DbConn.Instance.CmdAddParam("@id", id);
                    DbConnParam.DbConn.Instance.CmdAddParam("@projID", projID);
                    DbConnParam.DbConn.Instance.DbExecuteNonQuery();
                }
                catch (Exception e)
                {
                    // Nicht aus der Liste entfernen, wenn es in der DB bleibt - sonst taucht es beim nächsten Laden wieder auf.
                    Log.ShowError(e);
                    return;
                }
            }
            else
            {
                MessageBox.Show("Das Bild konnte keiner Datenbank-ID zugeordnet werden und wird nur aus der Ansicht entfernt.");
            }

            CloseViewer();
            Bitmap removed = Pictures[index];
            Pictures.RemoveAt(index);
            PictureIds.RemoveAt(index);
            removed.Dispose(); // der Aufrufer ordnet das Panel direkt danach neu an
            if (pictureIndex >= Pictures.Count) { pictureIndex = Math.Max(0, Pictures.Count - 1); }
        }
        /*------ Load Pics from DB on ProjChange ------*/
        public void ReLoad_Project_PictureList(long ProjID)
        {
            //Reset pictureindex, so after reload the first picture is shown.
            pictureIndex = 0;
            //On Load of Project, set local ProjID-Var and load Pics
            DisposePictures();
            projID = ProjID;
            // ORDER BY 1: feste Reihenfolge nach der ersten Spalte (der ID), sonst ist sie von der DB nicht garantiert.
            string sql = "SELECT * FROM pictures WHERE projID=@projID ORDER BY 1";
            DbConnParam.DbConn.Instance.DbAddCmd(sql);
            DbConnParam.DbConn.Instance.CmdAddParam("@projID", projID);
            DataTable dt = DbConnParam.DbConn.Instance.DbGetDataTable();
            pictureIdColumn = dt.Columns.Count > 0 ? dt.Columns[0].ColumnName : null;
            int index = 0;
            foreach(DataRow dr in dt.Rows) {
                Bitmap bm;
                try
                {
                    bm = BitmapFromBytes((byte[])dr[2]);
                }
                catch (Exception ex)
                {
                    // Ein defektes Bild darf nicht das ganze Projekt unbenutzbar machen.
                    Log.Error("Bild in der Datenbank nicht lesbar (Zeile " + dr[0] + ")", ex);
                    continue;
                }
                Pictures.Insert(index, bm);
                long id;
                try { id = Convert.ToInt64(dr[0]); } catch (Exception) { id = -1; }
                PictureIds.Insert(index, id);
                index++;
            }
            ArrangePanel();

        }

    }
}


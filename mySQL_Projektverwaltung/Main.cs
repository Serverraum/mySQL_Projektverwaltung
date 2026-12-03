using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.IO;
using System.Data.SQLite;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows.Media.Media3D;
using System.Globalization;
using System.Data.Common;
using System.Diagnostics;
using System.Runtime.InteropServices.ComTypes;
using mySQL_Projektverwaltung.Tab_Project;
using System.Configuration;
using QuestPDF.Infrastructure;
using System.Windows.Controls;
using mySQL_Projektverwaltung.Tab_Search;

namespace mySQL_Projektverwaltung
{


    public partial class Main : Form
    {
        public String connectString;
        long projID = 0;
        int i;
        public Boolean ProjLoad;
        private ProjAuswahl projAuswahl;

        public Main()
        {
            //string sAttr = Properties.Settings.Default.test;
            //splitContainer_horiz_left.SplitterDistance
            QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;
            InitializeComponent();
            DbConnParam.DbConn.Instance.connLoadParam();
            // Fenstergröße/-position sofort, die Teiler erst in OnShown: Erst dann haben die verschachtelten
            // Container ihre endgültige Größe (im Konstruktor galten noch die Designer-Maße).
            WindowPlacement.Restore(this, mySQL_Projektverwaltung.Settings.Instance.MainWindow);
            project_PrintControl1.CreateDocumentProj += Project_PrintControl1_CreateDocumentProj;
            project_DetailsControl1.SaveStateChanged += ProjectSaveStateChanged;
            project_MainControl1.UpdateProj += UpdateProj;
            project_MainControl1.UpdateUserControl1Reference(project_DetailsControl1);
            InitStatusStrip();
            AppEvents.ProjectSelected += LoadProject;
            FormClosed += (s, e) => AppEvents.ProjectSelected -= LoadProject;
        }

        /// <summary>Strg+S speichert das aktuelle Projekt, egal welches Steuerelement gerade den Fokus hat.</summary>
        protected override bool ProcessCmdKey(ref System.Windows.Forms.Message msg, Keys keyData)
        {
            if (keyData == (Keys.Control | Keys.S))
            {
                project_MainControl1.TrySave();
                return true;
            }
            if (keyData == (Keys.Control | Keys.F))
            {
                // Strg+F: zum Tab "Suche" wechseln und direkt ins Suchfeld springen
                tabControl1.SelectedTab = Search;
                searchControl11.FocusSearchBox();
                return true;
            }
            if (keyData == (Keys.Control | Keys.N))
            {
                project_NewControl1.StartNewProject();
                return true;
            }
            if (keyData == (Keys.Alt | Keys.PageDown) || keyData == (Keys.Alt | Keys.PageUp))
            {
                // Alt+Bild runter/hoch: nächstes/vorheriges Projekt (Reihenfolge wie in der Projektauswahl)
                GoToNeighborProject(keyData == (Keys.Alt | Keys.PageDown) ? 1 : -1);
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        /// <summary>Lädt das Projekt vor/nach dem aktuellen in der Reihenfolge der Projektauswahl (neueste zuerst).</summary>
        private void GoToNeighborProject(int delta)
        {
            long currentId = project_MainControl1.projID; // das Feld "projID" von Main wird nicht bei jedem Laden nachgeführt
            if (currentId <= 0) { return; }
            try
            {
                DbConnParam.DbConn.Instance.DbAddCmd("SELECT projID FROM proj ORDER BY date DESC, projID DESC");
                DataTable dt = DbConnParam.DbConn.Instance.DbGetDataTable();
                int current = -1;
                for (int k = 0; k < dt.Rows.Count; k++)
                {
                    if (Convert.ToInt64(dt.Rows[k][0]) == currentId) { current = k; break; }
                }
                int target = current + delta;
                if (current < 0 || target < 0 || target >= dt.Rows.Count) { return; }
                LoadProject(Convert.ToInt64(dt.Rows[target][0]));
            }
            catch (Exception ex)
            {
                Log.ShowError(ex);
            }
        }

        private System.Windows.Forms.ToolStripStatusLabel statusLabel;
        private System.Windows.Forms.Timer statusClearTimer;

        /// <summary>Statuszeile unten im Fenster: zeigt Erfolgsmeldungen statt MessageBoxen und blendet sie nach 6 s aus.</summary>
        private void InitStatusStrip()
        {
            System.Windows.Forms.StatusStrip strip = new System.Windows.Forms.StatusStrip();
            statusLabel = new System.Windows.Forms.ToolStripStatusLabel();
            statusLabel.Spring = true;
            statusLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            strip.Items.Add(statusLabel);
            strip.Dock = DockStyle.Bottom;
            Controls.Add(strip);
            strip.SendToBack(); // wird vor dem (Fill-)TabControl angedockt

            statusClearTimer = new System.Windows.Forms.Timer();
            statusClearTimer.Interval = 6000;
            statusClearTimer.Tick += (s, e) => { statusClearTimer.Stop(); statusLabel.Text = ""; };

            Status.Changed += ShowStatus;
            FormClosed += (s, e) => Status.Changed -= ShowStatus;
        }

        private void ShowStatus(string message)
        {
            if (IsDisposed || !IsHandleCreated) { return; }
            if (InvokeRequired) { BeginInvoke(new Action<string>(ShowStatus), message); return; }
            statusLabel.Text = message;
            statusClearTimer.Stop();
            statusClearTimer.Start();
        }



        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            ApplySavedSplitters();
        }

        /// <summary>Teiler von außen nach innen setzen und dazwischen das Layout abschließen, damit die inneren Container ihre neue Größe kennen.</summary>
        private void ApplySavedSplitters()
        {
            MainSlider slider = mySQL_Projektverwaltung.Settings.Instance.MainSlider ?? new MainSlider();
            ApplySplitterPercent(splitContainer_horiz_right, slider.Slider1);
            PerformLayout();
            ApplySplitterPercent(splitContainer_mid_horiz, slider.Slider2);
            PerformLayout();
            ApplySplitterPercent(splitContainer_right_vert, slider.Slider3);
        }

        /// <summary>
        /// Setzt den Teiler eines SplitContainers anhand eines Prozentwerts (0-100).
        /// Ungültige Werte aus der Config (z.B. 907) werden begrenzt, statt eine Exception beim Start auszulösen.
        /// </summary>
        private static void ApplySplitterPercent(SplitContainer sc, int percent)
        {
            int total = sc.Orientation == System.Windows.Forms.Orientation.Vertical ? sc.Width : sc.Height;
            int min = sc.Panel1MinSize;
            int max = total - sc.Panel2MinSize - sc.SplitterWidth;
            if (total <= 0 || max < min) { return; } // Layout noch nicht berechnet / kein Platz: Designer-Wert behalten

            percent = Math.Clamp(percent, 0, 100);
            int distance = total * percent / 100;
            sc.SplitterDistance = Math.Clamp(distance, min, max);
        }

        /// <summary>Aktuelle Teilerposition in Prozent, oder -1 wenn sie nicht sinnvoll bestimmbar ist.</summary>
        private static int GetSplitterPercent(SplitContainer sc)
        {
            int total = sc.Orientation == System.Windows.Forms.Orientation.Vertical ? sc.Width : sc.Height;
            if (total <= 0) { return -1; }
            return Math.Clamp(sc.SplitterDistance * 100 / total, 0, 100);
        }

        private void ProjectSaveStateChanged(object sender, EventArgs e)
        {
            project_MainControl1.SaveStateChanged();
        }

        private void UpdateProj(object sender, ProjIdEventArgs e)
        {
            LoadProject(e.projID);
        }
        /// <summary>
        /// Fragt bei ungespeicherten Änderungen am aktuellen Projekt nach (Speichern / Verwerfen / Abbrechen).
        /// Liefert false, wenn der Vorgang abgebrochen werden soll.
        /// </summary>
        private bool ConfirmDiscardChanges()
        {
            if (!project_MainControl1.HasUnsavedChanges) { return true; }

            DialogResult answer = MessageBox.Show(
                "Das aktuelle Projekt hat ungespeicherte Änderungen.\r\n\r\nJetzt speichern?",
                "Ungespeicherte Änderungen", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
            if (answer == DialogResult.Cancel) { return false; }
            if (answer == DialogResult.Yes)
            {
                project_MainControl1.TrySave();
                // Schlägt das Speichern fehl oder wird es abgelehnt, bleibt der Knopf aktiv -> nicht weitermachen.
                return !project_MainControl1.HasUnsavedChanges;
            }
            return true; // "Nein": Änderungen verwerfen
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            // Beim Herunterfahren von Windows nicht nachfragen, sonst blockiert das Programm das Abmelden.
            if ((e.CloseReason == CloseReason.UserClosing || e.CloseReason == CloseReason.FormOwnerClosing) && !ConfirmDiscardChanges())
            {
                e.Cancel = true;
            }
            base.OnFormClosing(e);
        }

        public void LoadProject(long projID)
        {
            if (!ConfirmDiscardChanges()) { return; }
            project_TimeControl1.ReLoad_Project_TimeControl(projID);
            project_MainControl1.ReLoad_Project_MainControl(projID);
            if (!pictureList1.Enabled) { pictureList1.Enabled = !pictureList1.Enabled; };
            pictureList1.ReLoad_Project_PictureList(projID);
            if (!project_DetailsControl1.Enabled) { project_DetailsControl1.Enabled = !project_DetailsControl1.Enabled; };
            project_DetailsControl1.ReLoad_Project_DetailsControl(projID);
            project_FolderControl1.ReLoad_Project_FolderControl(projID);
            project_PrintControl1.ReLoad_Project_PrintControl(projID);

        }



        private void ProjAuswahl_TreeNodeClicked(object sender, TreeNodeClickedEventArgs e)
        {
            TreeNode clickedNode = e.ClickedNode;
            // Hier kannst du den geklickten Knoten verwenden, z. B.:
            //MessageBox.Show($"Knoten '{clickedNode.Text}' wurde in Form1 geklickt.'{clickedNode.Tag}' ");
            if (clickedNode.Tag != null)
            {
                this.BringToFront();
                ProjLoad = true;
                //MessageBox.Show(clickedNode.Tag.ToString());
                projID = Convert.ToInt32(clickedNode.Tag);
                LoadProject(projID);




                ProjLoad = false;


            }
        }


        public void Main_Load(object sender, EventArgs e)
        {
            if (projID > 0)
            {
                LoadProject(projID);
            }
        }

        private void button4_Click(object sender, EventArgs e)
        {
            // Eine Instanz halten: ist das Fenster schon offen, nur nach vorne holen.
            if (projAuswahl != null && !projAuswahl.IsDisposed)
            {
                if (projAuswahl.WindowState == FormWindowState.Minimized) { projAuswahl.WindowState = FormWindowState.Normal; }
                projAuswahl.Activate();
                return;
            }
            projAuswahl = new ProjAuswahl();
            projAuswahl.TreeNodeClicked += ProjAuswahl_TreeNodeClicked;
            projAuswahl.Show(this);

        }






        private void Main_FormClosed(object sender, FormClosedEventArgs e)
        {

            WindowPlacement.Capture(this, mySQL_Projektverwaltung.Settings.Instance.MainWindow);
            if (projAuswahl != null && !projAuswahl.IsDisposed)
            {
                WindowPlacement.Capture(projAuswahl, mySQL_Projektverwaltung.Settings.Instance.ProjAuswahlWindow);
            }
            // Im minimierten Zustand (oder bei Größe 0) wären die Prozentwerte unbrauchbar bzw. es gäbe eine Division durch 0.
            if (this.WindowState != FormWindowState.Minimized)
            {
                int p1 = GetSplitterPercent(splitContainer_horiz_right);
                int p2 = GetSplitterPercent(splitContainer_mid_horiz);
                int p3 = GetSplitterPercent(splitContainer_right_vert);
                if (p1 >= 0) { mySQL_Projektverwaltung.Settings.Instance.MainSlider.Slider1 = p1; }
                if (p2 >= 0) { mySQL_Projektverwaltung.Settings.Instance.MainSlider.Slider2 = p2; }
                if (p3 >= 0) { mySQL_Projektverwaltung.Settings.Instance.MainSlider.Slider3 = p3; }
            }
            DbConnParam.DbConn.Instance.connSaveParam();
            DbConnParam.DbConn.Instance.connClose();
        }

        private void tabControl1_TabIndexChanged(object sender, EventArgs e)
        {
            if (tabControl1.SelectedTab.Name.ToString() == "Search") {
                searchControl11.Focus();//ActiveControl = searchControl11.;//BackColor = System.Drawing.Color.Red;
            };
        }
    }

    public class MainSlider
    {
        [JsonInclude]
        public int Slider1 = 50;
        [JsonInclude]
        public int Slider2 = 50;
        [JsonInclude]
        public int Slider3 = 50;
    }
    public sealed partial class Settings
    {
        public MainSlider MainSlider { get; set; } = new MainSlider();
    }
}

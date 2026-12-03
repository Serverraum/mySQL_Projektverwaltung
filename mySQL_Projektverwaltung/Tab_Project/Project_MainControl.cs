using mySQL_Projektverwaltung;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SQLite;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Controls;
using System.Windows.Forms;
using System.Windows.Media;
using static mySQL_Projektverwaltung.Main;


//~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~//
//  Hard Connection to/from:                 //
//   - Desc_long (project_DetailsControl1)   //
//   - Folder    (project_FolderControl1)    //
//   (Both for Save-Function)                //
//~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~//

namespace mySQL_Projektverwaltung.Tab_Project
{
    public partial class Project_MainControl : System.Windows.Forms.UserControl
    {
        private Project_DetailsControl detailsControl;
        public long projID = 0;
        DataTable dtProj = new DataTable();

        private System.Windows.Forms.Label lbInfo; // Stundensumme und "zuletzt geändert" am unteren Rand

        public Project_MainControl()
        {
            InitializeComponent();

            lbInfo = new System.Windows.Forms.Label
            {
                Dock = System.Windows.Forms.DockStyle.Bottom,
                AutoSize = false,
                Height = 38,
                Padding = new System.Windows.Forms.Padding(6, 0, 0, 0),
                TextAlign = System.Drawing.ContentAlignment.MiddleLeft,
                ForeColor = System.Drawing.SystemColors.GrayText,
                Text = ""
            };
            Controls.Add(lbInfo); // höherer Index als groupBox1 (Fill): dockt zuerst unten, der Rest bleibt für die Gruppe

            Action<long> hoursChanged = id => { if (id == projID) { UpdateInfoLabel(); } };
            AppEvents.ProjectHoursChanged += hoursChanged;
            Disposed += (s, e) => AppEvents.ProjectHoursChanged -= hoursChanged;
        }

        /// <summary>Zeigt die Gesamtstunden des Projekts und den Zeitpunkt der letzten Änderung (proj.datechanged) an.</summary>
        private void UpdateInfoLabel()
        {
            try
            {
                string hours = "";
                if (projID > 0)
                {
                    DbConnParam.DbConn.Instance.DbAddCmd("SELECT COALESCE(SUM(time_h), 0), COUNT(*) FROM projTime WHERE projID=@projID");
                    DbConnParam.DbConn.Instance.CmdAddParam("@projID", projID);
                    DataTable dt = DbConnParam.DbConn.Instance.DbGetDataTable();
                    if (dt.Rows.Count > 0)
                    {
                        decimal sum = Convert.ToDecimal(dt.Rows[0][0], CultureInfo.InvariantCulture);
                        hours = "Stunden gesamt: " + TimeUtil.FormatHours(sum) + " h (" + dt.Rows[0][1] + " Einträge)";
                    }
                }
                string changed = "";
                if (loadedDateChanged is DateTime)
                {
                    changed = "Zuletzt geändert: " + ((DateTime)loadedDateChanged).ToString("dd.MM.yyyy HH:mm", CultureInfo.CurrentCulture);
                }
                lbInfo.Text = hours + (hours.Length > 0 && changed.Length > 0 ? "\r\n" : "") + changed;
            }
            catch (Exception ex)
            {
                Log.Warn("Projektkopf: Zusammenfassung nicht ladbar: " + ex.Message);
            }
        }

        public void ReLoad_Project_MainControl(long projId)
        {
            projID = projId;
            /*Enable Items after first Project has been loaded*/
            if (editProj.Checked)
            {
                editProj.Checked = false;
            }
            /**/
            if (bt_proj_save.Enabled == true)
            {
                bt_proj_save.Enabled = false;
            }

            ReadDataProj(projID);
        }
        ProjectStatus status = ProjectStatus.Open;
        private void ReadDataProj(double projID)
        {
            //cmd.CommandText = @"INSERT INTO projTime (date, description, time_h, ProjID, LSID, AGID) VALUES (@date, @description, @time_h, @projID, 1, 1)";
            try
            {

                String sql = @"SELECT * FROM proj WHERE projID = @projID";
                DbConnParam.DbConn.Instance.DbAddCmd(sql);
                DbConnParam.DbConn.Instance.CmdAddParam("@projID", projID);
                dtProj = DbConnParam.DbConn.Instance.DbGetDataTable();
                if (dtProj.Rows.Count == 0) { Status.Set("Projekt " + projID + " nicht gefunden"); return; }
                // Zeitstempel merken, um beim Speichern zwischenzeitliche Änderungen anderer zu erkennen
                loadedDateChanged = dtProj.Columns.Contains("datechanged") ? dtProj.Rows[0]["datechanged"] : null;
                UpdateInfoLabel();
                string projDate = dtProj.Rows[0][1].ToString();
                string projLSID = dtProj.Rows[0][2].ToString();
                string projAGID = dtProj.Rows[0][3].ToString();
                tb_name.Text = dtProj.Rows[0][4].ToString();
                tb_tel.Text = dtProj.Rows[0][5].ToString();
                tb_email.Text = dtProj.Rows[0][6].ToString();
                tb_shortdesc.Text = dtProj.Rows[0][7].ToString();
                string textlong = dtProj.Rows[0][8].ToString(); //-ext. Load
                ProjectStatus loadedStatus = ProjectStatusInfo.FromDb(dtProj.Rows[0][9]);
                //string folder = dtProj.Rows[0][10].ToString(); //-ext. Load, not yet implemented

                /* -- Prepare UI -- */

                /*------ Set Completed-Button ------*/
                status = loadedStatus;
                bt_completed_change(status);

                /*------ Set Date ------*/
                mtb_date.Text = iso8601ToDate(projDate);//dtProj.Rows[0][1].ToString();


                /*------ Set combobox_LS ------*/
                sql = "SELECT * FROM ls WHERE datecreated < @endDate AND (dateremoved > @startDate OR dateremoved IS NULL)";
                DbConnParam.DbConn.Instance.DbAddCmd(sql);
                DbConnParam.DbConn.Instance.CmdAddParam("@endDate", dtProj.Rows[0][1].ToString());
                DbConnParam.DbConn.Instance.CmdAddParam("@startDate", dtProj.Rows[0][1].ToString());
                cb_LS.Items.Clear();
                int i = 0;
                DataTable dt = DbConnParam.DbConn.Instance.DbGetDataTable();
                foreach (DataRow dr in dt.Rows)
                {
                    cb_LS.Items.Add(new ComboItem(dr[0].ToString(), dr[1].ToString()));
                    if (dtProj.Rows[0][2].ToString() == dr[0].ToString())
                    {
                        cb_LS.SelectedIndex = i;
                    }
                    i++;
                }

                /*------ Set combobox_AG ------*/
                cb_AG_Refill(projDate, projLSID);

            }
            catch (Exception ex)
            {
                Log.ShowError(ex);
            }
        }

        /// <summary>true, solange Eingaben vorliegen, die noch nicht gespeichert wurden (Speichern-Knopf aktiv).</summary>
        public bool HasUnsavedChanges
        {
            get { return bt_proj_save.Enabled; }
        }

        private object loadedDateChanged; // proj.datechanged zum Zeitpunkt des Ladens (von MySQL automatisch gepflegt)

        /// <summary>
        /// Vergleicht den beim Laden gemerkten Zeitstempel "datechanged" mit dem aktuellen Wert in der Datenbank.
        /// Weicht er ab, wurde das Projekt inzwischen von jemand anderem gespeichert: der Benutzer entscheidet,
        /// ob er dessen Änderungen überschreiben will.
        /// </summary>
        private bool ConfirmNoConflict()
        {
            if (loadedDateChanged == null || loadedDateChanged == DBNull.Value) { return true; }

            DbConnParam.DbConn.Instance.DbAddCmd("SELECT datechanged FROM proj WHERE ProjID = @id");
            DbConnParam.DbConn.Instance.CmdAddParam("@id", projID);
            object current = DbConnParam.DbConn.Instance.DbScalar();

            if (current == null)
            {
                MessageBox.Show("Dieses Projekt existiert nicht mehr in der Datenbank (wurde es gelöscht?). Es wird nicht gespeichert.",
                    "Speichern", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            string loaded = Convert.ToString(loadedDateChanged, System.Globalization.CultureInfo.InvariantCulture);
            string now = Convert.ToString(current, System.Globalization.CultureInfo.InvariantCulture);
            if (loaded == now) { return true; }

            DialogResult answer = MessageBox.Show(
                "Dieses Projekt wurde seit dem Laden von jemand anderem geändert (zuletzt am " + now + ").\r\n\r\n" +
                "Trotzdem speichern und diese Änderungen überschreiben?\r\n" +
                "(Bei \"Nein\" bleiben deine Eingaben stehen; lade das Projekt neu, um den aktuellen Stand zu sehen.)",
                "Projekt wurde geändert", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
            return answer == DialogResult.Yes;
        }

        /// <summary>Speichern per Tastenkürzel (Strg+S): wie ein Klick auf den Speichern-Knopf, aber nur wenn es etwas zu speichern gibt.</summary>
        public bool TrySave()
        {
            if (!bt_proj_save.Enabled)
            {
                Status.Set("Keine Änderungen zu speichern");
                return false;
            }
            bt_proj_save_Click(this, EventArgs.Empty);
            return true;
        }

        public void SaveStateChanged()
        {
            bt_proj_save.Enabled = true;
        }

        private void tb_shortdesc_TextChanged(object sender, EventArgs e)
        {
            if (editProj.Checked == true)
            {
                bt_proj_save.Enabled = true;
            }
        }
        private void editProj_CheckedChanged(object sender, EventArgs e)
        {
            bt_completed.Enabled = editProj.Checked;
            cb_LS.Enabled = editProj.Checked;
            cb_AG.Enabled = editProj.Checked;
            tb_name.Enabled = editProj.Checked;
            tb_tel.Enabled = editProj.Checked;
            tb_email.Enabled = editProj.Checked;
            mtb_date.Enabled = editProj.Checked;
            tb_shortdesc.Enabled = editProj.Checked;
        }
        private void bt_proj_save_Click(object sender, EventArgs e) //Save Function
        {
            bt_proj_save.Enabled = false;
            try
            {
                /* IDs direkt aus den ComboBox-Einträgen (kein Nachschlagen über den Anzeigenamen) */
                string LSID = ComboItem.SelectedId(cb_LS, "einen Lehrstuhl");
                string AGID = ComboItem.SelectedId(cb_AG, "eine Arbeitsgruppe");
                string sql;

                /*------ Hat jemand anderes das Projekt inzwischen geändert? ------*/
                if (!ConfirmNoConflict())
                {
                    bt_proj_save.Enabled = true;
                    return;
                }

                /*------ Prepare Commit ------*/
                sql = @"UPDATE proj set date=@date, LSID=@LSID, AGID=@AGID, name=@name, email=@email, tel=@tel, desc_short=@desc_short, desc_long=@desc_long, completed=@completed WHERE ProjID= @id";
                DbConnParam.DbConn.Instance.DbAddCmd(sql);
                DbConnParam.DbConn.Instance.CmdAddParam("@id", projID);


                /*Poll desc_long*/
                string desc_long = "";
                desc_long = GetTextBoxTextFromUserControl1();// main.project_DetailsControl1.Save_Project_DetailsControl();


                // Save_Project_DetailsControl
                /*Poll folder, not yet implemented*/

                /*------ Add Params ------*/
                string dateString = mtb_date.Text.ToString();
                string iso8601 = dateToIso8601(dateString);
                DbConnParam.DbConn.Instance.CmdAddParam("@date", iso8601);
                DbConnParam.DbConn.Instance.CmdAddParam("@LSID", LSID); // cb_LS.SelectedItem.ToString()=> "Lanz"
                DbConnParam.DbConn.Instance.CmdAddParam("@AGID", AGID);
                DbConnParam.DbConn.Instance.CmdAddParam("@name", tb_name.Text.ToString());
                DbConnParam.DbConn.Instance.CmdAddParam("@email", tb_email.Text.ToString());
                DbConnParam.DbConn.Instance.CmdAddParam("@tel", tb_tel.Text.ToString());
                DbConnParam.DbConn.Instance.CmdAddParam("@desc_long", desc_long);
                DbConnParam.DbConn.Instance.CmdAddParam("@desc_short", tb_shortdesc.Text.ToString());
                DbConnParam.DbConn.Instance.CmdAddParam("@completed", ProjectStatusInfo.ToDb(status));

                // Beide UPDATEs gehören zusammen: Schlägt der zweite fehl, wird auch der erste zurückgenommen.
                int i;
                using (var tx = DbConnParam.DbConn.Instance.BeginTransaction())
                {
                    i = DbConnParam.DbConn.Instance.DbExecuteNonQuery();

                    if (i == 1)
                    {
                        sql = "UPDATE projTime SET LSID = @LSID, AGID = @AGID WHERE projID=@ProjID";
                        DbConnParam.DbConn.Instance.DbAddCmd(sql);
                        DbConnParam.DbConn.Instance.CmdAddParam("@LSID", LSID);
                        DbConnParam.DbConn.Instance.CmdAddParam("@AGID", AGID);
                        DbConnParam.DbConn.Instance.CmdAddParam("@projID", projID);
                        DbConnParam.DbConn.Instance.DbExecuteNonQuery(); // darf 0..n Zeilen treffen (Projekt ohne Zeiteinträge)
                        tx.Commit();
                    }
                }

                if (i == 1)
                {
                    Status.Set("Gespeichert");
                    //update windows
                    /*------ Reload projAuswahl-Windows ------*/
                    AppEvents.RaiseProjectListChanged();
                    /*------ Reload Main Project Page ------*/
                    OnUpdateProject(projID);
                    //main.LoadProject(projID);
                }
            }
            catch (InvalidOperationException ex) when (ex.Message.StartsWith("Bitte "))
            {
                // Eingabe unvollständig (z.B. keine Arbeitsgruppe gewählt): Hinweis statt Fehlerdialog, erneut speicherbar.
                bt_proj_save.Enabled = true;
                MessageBox.Show(ex.Message, "Speichern", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                // Speichern ist fehlgeschlagen: Knopf wieder freigeben, damit es erneut versucht werden kann.
                bt_proj_save.Enabled = true;
                Log.ShowError(ex);
            }

        }
        private void cb_AG_SelectionChangeCommitted(object sender, EventArgs e)
        {
            if (editProj.Checked == true)//&& cb_LS.SelectedItem.ToString() == "LS ()")
            {
                bt_proj_save.Enabled = true;
            }
        }
        private void cb_LS_SelectionChangeCommitted(object sender, EventArgs e)
        {
            /*Enable Save-Button*/
            if (editProj.Checked == true)//&& cb_LS.SelectedItem.ToString() == "LS ()")
            {
                bt_proj_save.Enabled = true;
            }
            /*Get LSID from Database*/
            /*'LS Parodi' --> LSID=3 */
            string LSID = ComboItem.SelectedId(cb_LS, "einen Lehrstuhl");


            string dateString = mtb_date.Text.ToString();
            cb_AG_Refill(dateString, LSID);
        }

        private void tb_name_TextChanged(object sender, EventArgs e)
        {
            if (editProj.Checked == true)//&& cb_LS.SelectedItem.ToString() == "LS ()")
            {
                bt_proj_save.Enabled = true;
            }
        }
        private void tb_tel_TextChanged(object sender, EventArgs e)
        {
            if (editProj.Checked == true)//&& cb_LS.SelectedItem.ToString() == "LS ()")
            {
                bt_proj_save.Enabled = true;
            }
        }
        private void tb_email_TextChanged(object sender, EventArgs e)
        {
            if (editProj.Checked == true)//&& cb_LS.SelectedItem.ToString() == "LS ()")
            {
                bt_proj_save.Enabled = true;
            }
        }
        private void mtb_date_TextChanged(object sender, EventArgs e)
        {
            if (editProj.Checked == true)//&& cb_LS.SelectedItem.ToString() == "LS ()")
            {
                bt_proj_save.Enabled = true;
            }
        }


        private void bt_completed_Click(object sender, EventArgs e)
        {
            if (editProj.Checked == true)//&& cb_LS.SelectedItem.ToString() == "LS ()")
            {
                bt_proj_save.Enabled = true;
            }
            status = ProjectStatusInfo.Next(status);
            bt_completed_change(status);
        }

        private void cb_AG_Refill(string projDate, string LSID)//Refill Function used by my other functions
        {
            try
            {
                /*------ Refill comboBox AG ------*/
                string sql = "SELECT * FROM ag WHERE datecreated < @startDate AND (dateremoved > @endDate OR dateremoved IS NULL) AND LSID=@LSID"; //dtProj.Rows[0][1] => Projekt-Erstelldatum im ISO8601-Format
                DbConnParam.DbConn.Instance.DbAddCmd(sql);
                string iso8601 = dateToIso8601(projDate);
                DbConnParam.DbConn.Instance.CmdAddParam("@startDate", iso8601);
                DbConnParam.DbConn.Instance.CmdAddParam("@endDate", iso8601);
                DbConnParam.DbConn.Instance.CmdAddParam("@LSID", LSID);
                cb_AG.Items.Clear();
                DataTable dt = DbConnParam.DbConn.Instance.DbGetDataTable();
                int i = 0;
                foreach (DataRow dr in dt.Rows)
                {
                    cb_AG.Items.Add(new ComboItem(dr[0].ToString(), dr[2].ToString()));
                    if (dtProj != null && dtProj.Rows.Count > 0 && dtProj.Rows[0][3].ToString() == dr[0].ToString())
                    {
                        cb_AG.SelectedIndex = i;

                    }
                    i++;
                }
            }
            /*------ Refill stopped ------*/
            catch (InvalidDateException e)
            {
                MessageBox.Show(e.Message);
            }
        }
        private void bt_completed_change(ProjectStatus newStatus)
        {
            switch (newStatus)
            {
                case ProjectStatus.Completed:
                    bt_completed.BackColor = System.Drawing.Color.Green;
                    bt_completed.ForeColor = System.Drawing.Color.Black;
                    bt_completed.Text = "Completed";
                    break;
                case ProjectStatus.Paused:
                    bt_completed.BackColor = System.Drawing.Color.Orange;
                    bt_completed.ForeColor = System.Drawing.Color.Black;
                    bt_completed.Text = "Paused (may return)";
                    break;
                default:
                    bt_completed.BackColor = System.Drawing.Color.Red;
                    bt_completed.ForeColor = System.Drawing.Color.White;
                    bt_completed.Text = "Project Uncompleted";
                    break;
            }
        }

        private string dateToIso8601(string Datestring)
        {
            if (!DateUtil.TryToIso8601(Datestring, out string formattedDate))
            {
                throw new InvalidDateException("Ungültiges Datumsformat: dd.mm.yyyy");
            }
            return formattedDate;
        }
        private string iso8601ToDate(string dateIso8601)
        {
            string datestring;
            DateTime date;
            if (DateTime.TryParseExact(dateIso8601, "s", CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
            {
                // Konvertiere das Datum in das ShortDateString-Format
                datestring = date.ToShortDateString();

            }
            else
            {
                datestring = "";
                throw new InvalidDateException("DateNotInIso8601: iso8601ToDate() needs '2023-04-11T00:00:00'");
            }
            return datestring;
        }

        // Methode zum Aktualisieren der Referenz auf UserControl1
        public void UpdateUserControl1Reference(Project_DetailsControl uc1)
        {
            detailsControl = uc1;
        }

        // Methode zum Zugriff auf den Textinhalt der TextBox in UserControl1
        public string GetTextBoxTextFromUserControl1()
        {
            if (detailsControl != null)
                return detailsControl.Save_Project_DetailsControl();
            else
                return string.Empty;
        }
        /*~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~*/
        /*--- --- --- Exceptions --- --- ---*/
        /*~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~*/
        [Serializable]
        public class InvalidDateException : Exception
        {
            public InvalidDateException() : base() { }
            public InvalidDateException(string message) : base(message) { }
            public InvalidDateException(string message, Exception inner) : base(message, inner) { }
        }


        /*~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~*/
        /*--- --- --- Events --- --- ---*/
        /*~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~*/

        public event EventHandler<ProjIdEventArgs> UpdateProj;
        private void OnUpdateProject(long projID)
        {
            UpdateProj?.Invoke(this, new ProjIdEventArgs(projID));
        }

        //project_PrintControl1.CreateDocumentProj += Project_PrintControl1_CreateDocumentProj;



    }

}

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Controls;
using System.Windows.Forms;

namespace mySQL_Projektverwaltung.Tab_LS_AG
{
    public partial class AG_Control : System.Windows.Forms.UserControl
    {
        public AG_Control()
        {
            InitializeComponent();
            btRemoveAG.AutoSize = true;
            btRemoveAG.Text = "Arbeitsgruppe entfernen…";
            btRemoveAG.Margin = new Padding(3, 12, 3, 3);
            btRemoveAG.Click += (s, e) => RemoveAG();
            flowLayoutPanel1.Controls.Add(btRemoveAG);
        }

        readonly System.Windows.Forms.Button btRemoveAG = new System.Windows.Forms.Button();
        bool newAG = false;

        public void AG_Control_Load(object sender, EventArgs e)
        {

            // Prüfen, ob das Control oder das übergeordnete Fenster gerade zerstört wird
            if (this.Disposing || this.IsDisposed) return;

            Form parentForm = this.FindForm();
            if (parentForm == null || parentForm.Disposing || parentForm.IsDisposed)
            {
                // Wenn wir hier landen, versucht WinForms das Control nach dem Schließen neu zu laden!
                return;
            }

            string sql = "SELECT * FROM ag WHERE AGID=@agid";//datecreated < @endDate AND (dateremoved > @startDate OR dateremoved IS NULL)";
            DbConnParam.DbConn.Instance.DbAddCmd(sql);
            DbConnParam.DbConn.Instance.CmdAddParam("@agid", this.Name.ToString());
            //DbConnParam.DbConn.Instance.CmdAddParam("@startDate", dtProj.Rows[0][1].ToString());
            //cb_LS.Items.Clear();

            DataTable dt = DbConnParam.DbConn.Instance.DbGetDataTable();
            if (dt.Rows.Count == 0) { Status.Set("Arbeitsgruppe nicht gefunden"); return; }
            dtp_datecreated.Value = Convert.ToDateTime(dt.Rows[0][3].ToString());
            DBNull dbNullValue = DBNull.Value;
            if (dt.Rows[0][4] == dbNullValue)
            {
                dtp_dateremoved.Value = DateTimePicker.MinimumDateTime;
                dtp_dateremoved.Enabled = false;
                cb_removed_null.Checked = true;
            }
            else
            {
                dtp_dateremoved.Value = Convert.ToDateTime(dt.Rows[0][4]);
                dtp_dateremoved.Enabled = true;
                cb_removed_null.Checked = false;
            }

            tb_AG.Text = dt.Rows[0][2].ToString();
            cb_extra_bill.Checked = Convert.ToBoolean(dt.Rows[0][6]);
            btRemoveAG.Visible = true;
            btRemoveAG.Enabled = !LsAgHelper.IsRemoved(dt.Rows[0][4]);

        }

        public void AG_Control_New(object sender, EventArgs e)
        {

            // Prüfen, ob das Control oder das übergeordnete Fenster gerade zerstört wird
            if (this.Disposing || this.IsDisposed) return;

            Form parentForm = this.FindForm();
            if (parentForm == null || parentForm.Disposing || parentForm.IsDisposed)
            {
                // Wenn wir hier landen, versucht WinForms das Control nach dem Schließen neu zu laden!
                return;
            }

            newAG = true;
            btRemoveAG.Visible = false;

            dtp_datecreated.Value = DateTime.Now;
            //dtp_dateremoved.Value = DateTime.Now;
            dtp_dateremoved.Checked = false;
            //dtp_dateremoved.MinDate = DateTime.MinValue; 
            dtp_dateremoved.Value = DateTimePicker.MinimumDateTime;
            dtp_dateremoved.Enabled = false;
            cb_removed_null.Checked = true;
            tb_AG.Text = "";
        }

        private void cb_removed_null_CheckedChanged(object sender, EventArgs e)
        {
            if (cb_removed_null.Checked == true)
            {
                dtp_dateremoved.Enabled = false;
                dtp_dateremoved.Value = DateTimePicker.MinimumDateTime;
            }
            else
            {
                dtp_dateremoved.Enabled = true;
                string sql = "SELECT dateremoved FROM ag WHERE AGID = @agid ";
                DbConnParam.DbConn.Instance.DbAddCmd(sql);
                DbConnParam.DbConn.Instance.CmdAddParam("@agid", this.Name.ToString());
                // Nur einmal abfragen (der Befehl wird beim Ausführen verbraucht); SQLite liefert Text, MySQL DateTime.
                object removed = DbConnParam.DbConn.Instance.DbScalar();
                DateTime removedDate;
                if (removed == null || removed == DBNull.Value
                    || !DateTime.TryParse(Convert.ToString(removed, System.Globalization.CultureInfo.InvariantCulture),
                        System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out removedDate))
                {
                    dtp_dateremoved.Value = DateTime.Now;
                }
                else
                {
                    dtp_dateremoved.Value = removedDate;
                }

            }
        }

        private void bt_saveAG_Click(object sender, EventArgs e)
        {
            string name = tb_AG.Text.Trim();
            if (name.Length == 0)
            {
                MessageBox.Show("Bitte einen Namen für die Arbeitsgruppe eingeben.", "Arbeitsgruppe speichern", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (!cb_removed_null.Checked && dtp_dateremoved.Value.Date < dtp_datecreated.Value.Date)
            {
                MessageBox.Show("Das Enddatum liegt vor dem Ernennungsdatum.", "Arbeitsgruppe speichern", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                // Gleicher Name im selben Lehrstuhl schon vorhanden?
                DbConnParam.DbConn.Instance.DbAddCmd("SELECT COUNT(*) FROM ag WHERE LSID=@lsid AND AG=@ag AND AGID<>@agid");
                DbConnParam.DbConn.Instance.CmdAddParam("@lsid", this.Tag.ToString());
                DbConnParam.DbConn.Instance.CmdAddParam("@ag", name);
                DbConnParam.DbConn.Instance.CmdAddParam("@agid", newAG ? "0" : this.Name.ToString());
                int dup;
                if (int.TryParse(DbConnParam.DbConn.Instance.DbScalarString("0"), out dup) && dup > 0
                    && MessageBox.Show("In diesem Lehrstuhl gibt es schon eine Arbeitsgruppe \"" + name + "\". Trotzdem speichern?",
                        "Arbeitsgruppe speichern", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                {
                    return;
                }

                object removed = cb_removed_null.Checked ? (object)DBNull.Value : dtp_dateremoved.Value.ToString("s");
                string agId;
                if (newAG)
                {
                    string sql = @"INSERT INTO ag (LSID, AG, datecreated, dateremoved, extra_bill) VALUES (@lsid, @ag, @datecreated, @dateremoved, @extra_bill )";
                    DbConnParam.DbConn.Instance.DbAddCmd(sql);
                    DbConnParam.DbConn.Instance.CmdAddParam("@extra_bill", cb_extra_bill.Checked);
                    DbConnParam.DbConn.Instance.CmdAddParam("@lsid", this.Tag.ToString());
                    DbConnParam.DbConn.Instance.CmdAddParam("@ag", name);
                    DbConnParam.DbConn.Instance.CmdAddParam("@datecreated", dtp_datecreated.Value.ToString("s"));
                    DbConnParam.DbConn.Instance.CmdAddParam("@dateremoved", removed);
                    int i = DbConnParam.DbConn.Instance.DbExecuteNonQuery();
                    if (i != 1) { return; }
                    // Sonst würde ein zweiter Klick auf "Speichern" denselben Eintrag nochmal anlegen.
                    newAG = false;
                    agId = DbConnParam.DbConn.Instance.DbLastInsertId().ToString();
                    this.Name = agId;
                }
                else
                {
                    string sql = "UPDATE ag set AG=@ag, LSID=@lsid, datecreated=@datecreated, dateremoved=@dateremoved, extra_bill=@extra_bill WHERE AGID= @agid";
                    DbConnParam.DbConn.Instance.DbAddCmd(sql);
                    DbConnParam.DbConn.Instance.CmdAddParam("@extra_bill", cb_extra_bill.Checked);
                    DbConnParam.DbConn.Instance.CmdAddParam("@lsid", this.Tag.ToString());
                    DbConnParam.DbConn.Instance.CmdAddParam("@agid", this.Name.ToString());
                    DbConnParam.DbConn.Instance.CmdAddParam("@ag", name);
                    DbConnParam.DbConn.Instance.CmdAddParam("@datecreated", dtp_datecreated.Value.ToString("s"));
                    DbConnParam.DbConn.Instance.CmdAddParam("@dateremoved", removed);
                    DbConnParam.DbConn.Instance.DbExecuteNonQuery();
                    agId = this.Name.ToString();
                }
                Status.Set("Arbeitsgruppe \"" + name + "\" gespeichert");
                AppEvents.RaiseLsAgChanged(this.Tag.ToString(), agId);
            }
            catch (Exception ex)
            {
                Log.ShowError(ex);
            }
        }

        /// <summary>
        /// "Entfernen" löscht nichts: Die Arbeitsgruppe bekommt das heutige Enddatum. Projekte und Stunden
        /// bleiben erhalten, sie ist nur für neue Projekte nicht mehr wählbar.
        /// </summary>
        private void RemoveAG()
        {
            if (newAG) { return; }
            try
            {
                string name = tb_AG.Text;
                int projects = LsAgHelper.Count("SELECT COUNT(*) FROM proj WHERE AGID=@id", "@id", this.Name.ToString());
                DialogResult answer = MessageBox.Show(
                    "Arbeitsgruppe \"" + name + "\" entfernen?\r\n\r\n" +
                    "Sie wird nicht aus der Datenbank gelöscht, sondern erhält heute als Enddatum. " +
                    "Bestehende Projekte" + (projects > 0 ? " (" + projects + ")" : "") + " und Stunden bleiben unverändert erhalten; " +
                    "neuen Projekten kann die Arbeitsgruppe danach nicht mehr zugeordnet werden.\r\n\r\n" +
                    "Rückgängig machen: \"Noch aktiv / kein Enddatum\" anhaken und speichern.",
                    "Arbeitsgruppe entfernen", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
                if (answer != DialogResult.Yes) { return; }

                DbConnParam.DbConn.Instance.DbAddCmd("UPDATE ag SET dateremoved=@d WHERE AGID=@agid");
                DbConnParam.DbConn.Instance.CmdAddParam("@d", LsAgHelper.NowIso());
                DbConnParam.DbConn.Instance.CmdAddParam("@agid", this.Name.ToString());
                DbConnParam.DbConn.Instance.DbExecuteNonQuery();
                Status.Set("Arbeitsgruppe \"" + name + "\" entfernt");
                AppEvents.RaiseLsAgChanged(this.Tag.ToString(), this.Name.ToString());
            }
            catch (Exception ex)
            {
                Log.ShowError(ex);
            }
        }

    }
}

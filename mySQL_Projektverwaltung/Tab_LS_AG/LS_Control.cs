using mySQL_Projektverwaltung;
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
    public partial class LS_Control : System.Windows.Forms.UserControl
    {
        public LS_Control()
        {
            InitializeComponent();
            btRemoveLS.AutoSize = true;
            btRemoveLS.Text = "Lehrstuhl entfernen…";
            btRemoveLS.Margin = new Padding(3, 12, 3, 3);
            btRemoveLS.Click += (s, e) => RemoveLS();
            flowLayoutPanel1.Controls.Add(btRemoveLS);
            flowLayoutPanel1.Controls.SetChildIndex(btRemoveLS, flowLayoutPanel1.Controls.GetChildIndex(bt_saveLS) + 1);
        }

        readonly System.Windows.Forms.Button btRemoveLS = new System.Windows.Forms.Button();
        bool newLS = false;
        bool tabsBuilt = false;
        string pendingAgId = null;

        /// <summary>Wählt nach dem Neuaufbau die Arbeitsgruppe mit dieser AGID aus (ggf. erst, wenn die Tabs geladen sind).</summary>
        public void SelectAG(string agId)
        {
            pendingAgId = agId;
            if (tabsBuilt) { ApplyPendingAg(); }
        }

        private void ApplyPendingAg()
        {
            if (pendingAgId == null) { return; }
            foreach (TabPage tp in tabControl1.TabPages)
            {
                if (tp.Tag != null && tp.Tag.ToString() == pendingAgId)
                {
                    pendingAgId = null;
                    if (tabControl1.SelectedTab != tp) { tabControl1.SelectedTab = tp; }
                    return;
                }
            }
            pendingAgId = null;
        }
        public void LS_Control_Load(object sender, EventArgs e)
        {

            // Prüfen, ob das Control oder das übergeordnete Fenster gerade zerstört wird
            if (this.Disposing || this.IsDisposed) return;

            Form parentForm = this.FindForm();
            if (parentForm == null || parentForm.Disposing || parentForm.IsDisposed)
            {
                // Wenn wir hier landen, versucht WinForms das Control nach dem Schließen neu zu laden!
                return;
            }

            string sql = "SELECT * FROM ls WHERE LSID=@lsid";//datecreated < @endDate AND (dateremoved > @startDate OR dateremoved IS NULL)";
            DbConnParam.DbConn.Instance.DbAddCmd(sql);
            DbConnParam.DbConn.Instance.CmdAddParam("@lsid", this.Tag.ToString());
            //DbConnParam.DbConn.Instance.CmdAddParam("@startDate", dtProj.Rows[0][1].ToString());
            //cb_LS.Items.Clear();
            int i = 0;
            DataTable dt = DbConnParam.DbConn.Instance.DbGetDataTable();
            if (dt.Rows.Count == 0) { Status.Set("Lehrstuhl nicht gefunden"); return; }
            dtp_datecreated.Value = Convert.ToDateTime(dt.Rows[0][2].ToString());
            DBNull dbNullValue = DBNull.Value;
            if (dt.Rows[0][3] == dbNullValue)
            {
                dtp_dateremoved.Value = DateTimePicker.MinimumDateTime;
                dtp_dateremoved.Enabled = false;
                cb_removed_null.Checked = true;
            }
            else
            {
                dtp_dateremoved.Value = Convert.ToDateTime(dt.Rows[0][3]);
                dtp_dateremoved.Enabled = true;
                cb_removed_null.Checked = false;
            }

            tb_LS.Text = dt.Rows[0][1].ToString();
            btRemoveLS.Visible = true;
            btRemoveLS.Enabled = !LsAgHelper.IsRemoved(dt.Rows[0][3]);







            ///Get all LS
            ///


            //sql = "SELECT * FROM ag WHERE dateremoved IS NULL AND LSID = @lsid ";
            sql = "SELECT * FROM ag WHERE LSID = @lsid ";
            DbConnParam.DbConn.Instance.DbAddCmd(sql);
            DbConnParam.DbConn.Instance.CmdAddParam("@lsid", this.Tag.ToString());
            tabControl1.TabPages.Clear();

            dt = DbConnParam.DbConn.Instance.DbGetDataTable();

            i = 0;
            TabPage tpo;
            foreach (DataRow dr in dt.Rows)
            {

                tpo = new TabPage(dr[2].ToString() + (LsAgHelper.IsRemoved(dr[4]) ? " (entfernt)" : ""));
                tpo.Tag = dr[0].ToString();
                tabControl1.TabPages.Add(tpo);

                AG_Control ag1 = new AG_Control();
                ag1.Tag = dr[1].ToString(); //LSID
                ag1.Name = dr[0].ToString();//AGID
                ag1.Dock = DockStyle.Fill;
                tpo.Controls.Add(ag1);
                i++;
            }
            tpo = new TabPage("Neu");

            tpo.Name = "0";
            tpo.Tag = this.Tag.ToString();
            tabControl1.TabPages.Add(tpo);
            tabControl1.Selecting -= tabControl1_Selecting;
            tabControl1.Selecting += new TabControlCancelEventHandler(tabControl1_Selecting);
            tabsBuilt = true;
            ApplyPendingAg();
            //int c = ListRowCount[0];
            //i = ListRowCount.Count;

            //while (i > 0)
            //{
            //    i--;
            //    if (ListRowCount[i] > 0) { ag1.BackColor = Color.OliveDrab; } else { ag1.ForeColor = Color.Green; }
            //}
        }

        public void LS_Control_New(object sender, EventArgs e)
        {

            // Prüfen, ob das Control oder das übergeordnete Fenster gerade zerstört wird
            if (this.Disposing || this.IsDisposed) return;

            Form parentForm = this.FindForm();
            if (parentForm == null || parentForm.Disposing || parentForm.IsDisposed)
            {
                // Wenn wir hier landen, versucht WinForms das Control nach dem Schließen neu zu laden!
                return;
            }

            newLS = true;
            btRemoveLS.Visible = false;

            dtp_datecreated.Value = DateTime.Now;
            //dtp_dateremoved.Value = DateTime.Now;
            dtp_dateremoved.Checked = false;
            //dtp_dateremoved.MinDate = DateTime.MinValue; 
            dtp_dateremoved.Value = DateTimePicker.MinimumDateTime;
            dtp_dateremoved.Enabled = false;
            cb_removed_null.Checked = true;
            tb_LS.Text = "";



            TabPage tpo;
            tpo = new TabPage("Neu");
            tpo.Tag = "new";
            tabControl1.TabPages.Clear();
            tabControl1.TabPages.Add(tpo);

            tabControl1.Selecting -= tabControl1_Selecting;
            tabControl1.Selecting += new TabControlCancelEventHandler(tabControl1_Selecting); //Funktioniert hier bei einem Tab nicht. Muss manuell laden
        }

        private void tabControl1_Selecting(object sender, TabControlCancelEventArgs e)
        {
            if (e.TabPage != null)
            {
                if (e.TabPage.Name.ToString() == null || e.TabPage.Name.ToString() == "0")
                {
                    tabControl1.SelectedTab.Controls.Clear();
                    //e.TabPage.Controls.Clear();
                    AG_Control ag1 = new AG_Control();
                    ag1.Load -= ag1.AG_Control_Load;
                    ag1.Load += ag1.AG_Control_New;
                    ag1.Tag = e.TabPage.Tag.ToString(); //LSID: wird ausgelesen
                    ag1.Name = "0"; //Backup
                    ag1.Dock = DockStyle.Fill;
                    tabControl1.SelectedTab.Controls.Add(ag1);
                    //e.TabPage.Controls.Add(ls1);
                    //throw new NotImplementedException();
                }
                else
                {
                    tabControl1.SelectedTab.Controls.Clear();
                    string sql = "SELECT * FROM ag WHERE agid=@agid";
                    DbConnParam.DbConn.Instance.DbAddCmd(sql);
                    DbConnParam.DbConn.Instance.CmdAddParam("@agid", e.TabPage.Tag.ToString());
                    DataTable dt = DbConnParam.DbConn.Instance.DbGetDataTable();
                    if (dt.Rows.Count == 0) { Status.Set("Arbeitsgruppe nicht gefunden"); return; }

                    AG_Control ag1 = new AG_Control();
                    ag1.Tag = dt.Rows[0][1].ToString(); //AGID
                    ag1.Name = dt.Rows[0][0].ToString(); //LSID
                    ag1.Dock = DockStyle.Fill;
                    tabControl1.SelectedTab.Controls.Add(ag1);
                }
            }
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
                dtp_dateremoved.Value = DateTime.Now;
            }
        }

        private void bt_saveLS_Click(object sender, EventArgs e)
        {
            string name = tb_LS.Text.Trim();
            if (name.Length == 0)
            {
                MessageBox.Show("Bitte einen Namen für den Lehrstuhl eingeben.", "Lehrstuhl speichern", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (!cb_removed_null.Checked && dtp_dateremoved.Value.Date < dtp_datecreated.Value.Date)
            {
                MessageBox.Show("Das Enddatum liegt vor dem Ernennungsdatum.", "Lehrstuhl speichern", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                DbConnParam.DbConn.Instance.DbAddCmd("SELECT COUNT(*) FROM ls WHERE LS=@ls AND LSID<>@lsid");
                DbConnParam.DbConn.Instance.CmdAddParam("@ls", name);
                DbConnParam.DbConn.Instance.CmdAddParam("@lsid", newLS ? "0" : this.Tag.ToString());
                int dup;
                if (int.TryParse(DbConnParam.DbConn.Instance.DbScalarString("0"), out dup) && dup > 0
                    && MessageBox.Show("Es gibt schon einen Lehrstuhl \"" + name + "\". Trotzdem speichern?",
                        "Lehrstuhl speichern", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                {
                    return;
                }

                object removed = cb_removed_null.Checked ? (object)DBNull.Value : dtp_dateremoved.Value.ToString("s");
                string lsId;
                if (newLS)
                {
                    string sql = @"INSERT INTO ls (LS, datecreated, dateremoved) VALUES (@LS, @datecreated, @dateremoved)";
                    DbConnParam.DbConn.Instance.DbAddCmd(sql);
                    DbConnParam.DbConn.Instance.CmdAddParam("@ls", name);
                    DbConnParam.DbConn.Instance.CmdAddParam("@datecreated", dtp_datecreated.Value.ToString("s"));
                    DbConnParam.DbConn.Instance.CmdAddParam("@dateremoved", removed);
                    int i = DbConnParam.DbConn.Instance.DbExecuteNonQuery();
                    if (i != 1) { return; }
                    // Sonst würde ein zweiter Klick auf "Speichern" denselben Eintrag nochmal anlegen.
                    newLS = false;
                    lsId = DbConnParam.DbConn.Instance.DbLastInsertId().ToString();
                    this.Tag = lsId;
                }
                else
                {
                    string sql = "UPDATE ls set LS=@ls, datecreated=@datecreated, dateremoved=@dateremoved WHERE LSID= @lsid";
                    DbConnParam.DbConn.Instance.DbAddCmd(sql);
                    DbConnParam.DbConn.Instance.CmdAddParam("@lsid", this.Tag.ToString());
                    DbConnParam.DbConn.Instance.CmdAddParam("@ls", name);
                    DbConnParam.DbConn.Instance.CmdAddParam("@datecreated", dtp_datecreated.Value.ToString("s"));
                    DbConnParam.DbConn.Instance.CmdAddParam("@dateremoved", removed);
                    DbConnParam.DbConn.Instance.DbExecuteNonQuery();
                    lsId = this.Tag.ToString();
                }
                Status.Set("Lehrstuhl \"" + name + "\" gespeichert");
                AppEvents.RaiseLsAgChanged(lsId, null);
            }
            catch (Exception ex)
            {
                Log.ShowError(ex);
            }
        }

        /// <summary>
        /// "Entfernen" löscht nichts: Der Lehrstuhl (und auf Wunsch seine noch aktiven Arbeitsgruppen)
        /// bekommt das heutige Enddatum. Projekte und Stunden bleiben erhalten.
        /// </summary>
        private void RemoveLS()
        {
            if (newLS) { return; }
            try
            {
                string name = tb_LS.Text;
                string lsId = this.Tag.ToString();
                int projects = LsAgHelper.Count("SELECT COUNT(*) FROM proj WHERE LSID=@id", "@id", lsId);
                int activeAgs = LsAgHelper.Count("SELECT COUNT(*) FROM ag WHERE LSID=@id AND dateremoved IS NULL", "@id", lsId);

                string text = "Lehrstuhl \"" + name + "\" entfernen?\r\n\r\n" +
                    "Er wird nicht aus der Datenbank gelöscht, sondern erhält heute als Enddatum. " +
                    "Bestehende Projekte" + (projects > 0 ? " (" + projects + ")" : "") + " und Stunden bleiben unverändert erhalten; " +
                    "neuen Projekten kann der Lehrstuhl danach nicht mehr zugeordnet werden.\r\n\r\n" +
                    "Rückgängig machen: \"Noch aktiv / kein Enddatum\" anhaken und speichern.";

                bool endAgs = false;
                if (activeAgs > 0)
                {
                    DialogResult answer = MessageBox.Show(
                        text + "\r\n\r\nDer Lehrstuhl hat noch " + activeAgs + " aktive Arbeitsgruppe(n).\r\nSollen diese ebenfalls entfernt werden?",
                        "Lehrstuhl entfernen", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question, MessageBoxDefaultButton.Button3);
                    if (answer == DialogResult.Cancel) { return; }
                    endAgs = answer == DialogResult.Yes;
                }
                else if (MessageBox.Show(text, "Lehrstuhl entfernen", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                {
                    return;
                }

                string now = LsAgHelper.NowIso();
                DbConnParam.DbConn.Instance.DbAddCmd("UPDATE ls SET dateremoved=@d WHERE LSID=@lsid");
                DbConnParam.DbConn.Instance.CmdAddParam("@d", now);
                DbConnParam.DbConn.Instance.CmdAddParam("@lsid", lsId);
                DbConnParam.DbConn.Instance.DbExecuteNonQuery();
                if (endAgs)
                {
                    DbConnParam.DbConn.Instance.DbAddCmd("UPDATE ag SET dateremoved=@d WHERE LSID=@lsid AND dateremoved IS NULL");
                    DbConnParam.DbConn.Instance.CmdAddParam("@d", now);
                    DbConnParam.DbConn.Instance.CmdAddParam("@lsid", lsId);
                    DbConnParam.DbConn.Instance.DbExecuteNonQuery();
                }
                Status.Set("Lehrstuhl \"" + name + "\" entfernt");
                AppEvents.RaiseLsAgChanged(lsId, null);
            }
            catch (Exception ex)
            {
                Log.ShowError(ex);
            }
        }
    }
}

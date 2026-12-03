using System;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace mySQL_Projektverwaltung
{
    public partial class Project_TimeControl : UserControl
    {
        public double projID;

        private readonly DataGridViewTextBoxColumn colId = new DataGridViewTextBoxColumn();
        private readonly DataGridViewTextBoxColumn colDate = new DataGridViewTextBoxColumn();
        private readonly DataGridViewTextBoxColumn colDesc = new DataGridViewTextBoxColumn();
        private readonly DataGridViewTextBoxColumn colHours = new DataGridViewTextBoxColumn();

        // true, solange die Spalte time_h ein Ganzzahlfeld (INT) ist: dann nur ganze Stunden zulassen, sonst würde MySQL
        // Nachkommastellen stillschweigend runden (0,25 h würde zu 0 h). Sicherer Startwert, bis die Spalte geprüft ist.
        private bool wholeHoursOnly = true;
        private bool columnTypeChecked;

        private const string WholeHoursMessage =
            "Das Datenbankfeld für die Stunden (time_h) ist eine Ganzzahl (INT), es sind daher nur ganze Stunden möglich.\r\n"
            + "Für Teilstunden kann die Spalte auf DECIMAL(6,2) umgestellt werden (nach einem Neustart des Programms erkannt).";

        // Stoppuhr
        private readonly System.Windows.Forms.Timer uiTimer = new System.Windows.Forms.Timer();
        private bool timerRunning;
        private DateTime timerStart;
        private long timerProjID;

        public Project_TimeControl()
        {
            projID = 0;
            InitializeComponent();
            InitGrid();

            tlpEntry.Enabled = false; // erst nach dem Laden eines Projekts
            uiTimer.Interval = 1000;
            uiTimer.Tick += (s, e) => UpdateTimerLabel();
            Disposed += (s, e) => uiTimer.Dispose();

            btAdd.Click += btAdd_Click;
            btTimer.Click += btTimer_Click;
            KeyEventHandler enterAdds = (s, e) =>
            {
                if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; btAdd_Click(s, EventArgs.Empty); }
            };
            tbDesc.KeyDown += enterAdds;
            tbHours.KeyDown += enterAdds;
            dtpDate.KeyDown += enterAdds;
        }

        private void InitGrid()
        {
            DataGridView g = dataGridView1;
            g.AutoGenerateColumns = false;
            g.AllowUserToAddRows = false;
            g.AllowUserToDeleteRows = true;
            g.MultiSelect = false;
            g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;

            colId.Name = "colId";
            colId.DataPropertyName = "ID";
            colId.Visible = false;

            colDate.Name = "colDate";
            colDate.HeaderText = "Datum";
            colDate.DataPropertyName = "Datum";
            colDate.AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells;
            colDate.DefaultCellStyle.Format = "dd.MM.yyyy";

            colDesc.Name = "colDesc";
            colDesc.HeaderText = "Beschreibung";
            colDesc.DataPropertyName = "Beschreibung";
            colDesc.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;

            colHours.Name = "colHours";
            colHours.HeaderText = "Stunden";
            colHours.DataPropertyName = "Stunden";
            colHours.AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells;
            colHours.DefaultCellStyle.Format = "0.##";
            colHours.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;

            g.Columns.AddRange(new DataGridViewColumn[] { colId, colDate, colDesc, colHours });

            g.CellEndEdit += DGV_Update;
            g.CellParsing += DGV_CellParsing;
            g.DataError += DGV_DataError;
            g.UserDeletingRow += DGVprojHours_UserDeletingRow;
            g.UserDeletedRow += (s, e) => UpdateSum();
        }

        public void ReLoad_Project_TimeControl(long projId)
        {
            // Läuft die Stoppuhr noch für ein anderes Projekt, nicht stillschweigend verlieren.
            if (timerRunning && projId != timerProjID) { ResolveRunningTimerOnProjectChange(); }
            projID = projId;
            if (!columnTypeChecked) { DetectHoursColumnType(); }
            tlpEntry.Enabled = projId > 0;
            ReadDataProjHours();
        }

        /// <summary>Prüft einmal, ob time_h ein Ganzzahlfeld ist (information_schema; bei Fehlern/SQLite bleibt es bei "nur ganze Stunden").</summary>
        private void DetectHoursColumnType()
        {
            try
            {
                DbConnParam.DbConn.Instance.DbAddCmd(
                    "SELECT CAST(DATA_TYPE AS CHAR) FROM information_schema.COLUMNS WHERE TABLE_SCHEMA = DATABASE() AND LOWER(TABLE_NAME) = 'projtime' AND COLUMN_NAME = 'time_h'");
                string type = DbConnParam.DbConn.Instance.DbScalarString("").Trim().ToLowerInvariant();
                if (type.Length > 0)
                {
                    wholeHoursOnly = type == "int" || type == "integer" || type == "smallint" || type == "mediumint" || type == "bigint" || type == "tinyint";
                    columnTypeChecked = true;
                    Log.Info("Arbeitszeit: time_h hat Typ '" + type + "' -> " + (wholeHoursOnly ? "nur ganze Stunden" : "Teilstunden erlaubt"));
                }
                else
                {
                    Log.Warn("Arbeitszeit: Typ von time_h nicht ermittelbar, es werden nur ganze Stunden zugelassen.");
                }
            }
            catch (Exception ex)
            {
                Log.Warn("Arbeitszeit: Typ von time_h nicht ermittelbar (" + ex.Message + "), es werden nur ganze Stunden zugelassen.");
            }
            tbHours.PlaceholderText = wholeHoursOnly ? "Std. (ganze)" : "Std.";
        }

        private static bool IsWhole(decimal h) { return h == Math.Floor(h); }

        // ------------------------------------------------------------------------------------------
        // Neuer Eintrag (Eingabezeile)
        // ------------------------------------------------------------------------------------------

        private void btAdd_Click(object sender, EventArgs e)
        {
            if (projID <= 0) { return; }
            decimal hours;
            if (!TimeUtil.TryParseHours(tbHours.Text, out hours) || hours <= 0m)
            {
                MessageBox.Show(this, "Bitte eine Dauer größer 0 eingeben, z. B. 1,5 oder 1:30 oder 90m.", "Arbeitszeit", MessageBoxButtons.OK, MessageBoxIcon.Information);
                tbHours.Focus();
                tbHours.SelectAll();
                return;
            }
            if (wholeHoursOnly && !IsWhole(hours))
            {
                MessageBox.Show(this, WholeHoursMessage, "Arbeitszeit", MessageBoxButtons.OK, MessageBoxIcon.Information);
                tbHours.Focus();
                tbHours.SelectAll();
                return;
            }
            string description = tbDesc.Text.Trim();
            if (description.Length == 0)
            {
                MessageBox.Show(this, "Bitte eine Beschreibung eingeben.", "Arbeitszeit", MessageBoxButtons.OK, MessageBoxIcon.Information);
                tbDesc.Focus();
                return;
            }
            try
            {
                // projTime.date ist ein reines DATE-Feld: nur das Datum speichern.
                DateTime when = dtpDate.Value.Date;
                long id = InsertEntry((long)projID, when, description, hours);
                Status.Set("Gespeichert");
                tbDesc.Clear();
                tbHours.Clear();
                ReadDataProjHours(id);
                tbDesc.Focus();
            }
            catch (Exception ex)
            {
                Log.ShowError(ex);
            }
        }

        /// <summary>Legt einen Eintrag in projTime an (LSID/AGID kommen aus dem Projekt) und liefert die neue ID.</summary>
        private static long InsertEntry(long forProjID, DateTime date, string description, decimal hours)
        {
            DbConnParam.DbConn.Instance.DbAddCmd("SELECT LSID, AGID FROM proj WHERE projID=@projID");
            DbConnParam.DbConn.Instance.CmdAddParam("@projID", forProjID);
            DataTable p = DbConnParam.DbConn.Instance.DbGetDataTable();
            object lsid = DBNull.Value, agid = DBNull.Value;
            if (p.Rows.Count > 0) { lsid = p.Rows[0][0]; agid = p.Rows[0][1]; }

            string sql = @"INSERT INTO projTime (date, description, time_h, projID, LSID, AGID) VALUES (@date, @description, @time_h, @projID, @LSID, @AGID)";
            DbConnParam.DbConn.Instance.DbAddCmd(sql);
            DbConnParam.DbConn.Instance.CmdAddParam("@date", date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
            DbConnParam.DbConn.Instance.CmdAddParam("@description", description);
            DbConnParam.DbConn.Instance.CmdAddParam("@time_h", hours);
            DbConnParam.DbConn.Instance.CmdAddParam("@projID", forProjID);
            DbConnParam.DbConn.Instance.CmdAddParam("@LSID", lsid);
            DbConnParam.DbConn.Instance.CmdAddParam("@AGID", agid);
            int n = DbConnParam.DbConn.Instance.DbExecuteNonQuery();
            if (n != 1) { throw new InvalidOperationException("Der Eintrag wurde nicht gespeichert."); }
            return DbConnParam.DbConn.Instance.DbLastInsertId();
        }

        // ------------------------------------------------------------------------------------------
        // Stoppuhr
        // ------------------------------------------------------------------------------------------

        private void btTimer_Click(object sender, EventArgs e)
        {
            if (!timerRunning)
            {
                if (projID <= 0) { return; }
                timerStart = DateTime.Now;
                timerProjID = (long)projID;
                timerRunning = true;
                uiTimer.Start();
                btTimer.Text = "■ Stopp";
                UpdateTimerLabel();
            }
            else
            {
                TimeSpan elapsed = StopTimer();
                decimal hours = StopwatchHours(elapsed);
                tbHours.Text = TimeUtil.FormatHours(hours);
                Status.Set("Stoppuhr: " + TimeUtil.FormatElapsed(elapsed) + " (" + TimeUtil.FormatHours(hours) + " h) - Beschreibung eingeben und Hinzufügen");
                tbDesc.Focus();
            }
        }

        /// <summary>Gelaufene Zeit als Stunden: mit Ganzzahlfeld auf ganze Stunden gerundet (mindestens 1), sonst auf 0,01.</summary>
        private decimal StopwatchHours(TimeSpan elapsed)
        {
            decimal h = TimeUtil.ElapsedToHours(elapsed);
            if (!wholeHoursOnly) { return h; }
            h = Math.Round(h, 0, MidpointRounding.AwayFromZero);
            return h < 1m ? 1m : h;
        }

        private TimeSpan StopTimer()
        {
            TimeSpan elapsed = DateTime.Now - timerStart;
            timerRunning = false;
            uiTimer.Stop();
            btTimer.Text = "▶ Stoppuhr";
            lbTimer.Text = TimeUtil.FormatElapsed(elapsed);
            return elapsed;
        }

        private void UpdateTimerLabel()
        {
            if (timerRunning) { lbTimer.Text = TimeUtil.FormatElapsed(DateTime.Now - timerStart); }
        }

        private void ResolveRunningTimerOnProjectChange()
        {
            TimeSpan elapsed = DateTime.Now - timerStart;
            DialogResult answer = MessageBox.Show(this,
                "Die Stoppuhr läuft noch (" + TimeUtil.FormatElapsed(elapsed) + ") für das bisherige Projekt.\r\n\r\n"
                + "Ja: Zeit dort als Eintrag speichern\r\nNein: Zeit verwerfen",
                "Stoppuhr", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            elapsed = StopTimer();
            lbTimer.Text = "00:00:00";
            if (answer != DialogResult.Yes) { return; }
            try
            {
                string description = tbDesc.Text.Trim();
                if (description.Length == 0) { description = "Stoppuhr"; }
                InsertEntry(timerProjID, DateTime.Now, description, StopwatchHours(elapsed));
                tbDesc.Clear();
                tbHours.Clear();
                Status.Set("Stoppuhr-Zeit gespeichert");
            }
            catch (Exception ex)
            {
                Log.ShowError(ex);
            }
        }

        // ------------------------------------------------------------------------------------------
        // Tabelle: bearbeiten, löschen, laden
        // ------------------------------------------------------------------------------------------

        /// <summary>Dauer wie "1:30" oder "90m" in der Tabelle akzeptieren.</summary>
        private void DGV_CellParsing(object sender, DataGridViewCellParsingEventArgs e)
        {
            if (e.ColumnIndex == colHours.Index && e.Value is string text)
            {
                decimal h;
                if (TimeUtil.TryParseHours(text, out h)) { e.Value = h; e.ParsingApplied = true; }
            }
        }

        private void DGV_DataError(object sender, DataGridViewDataErrorEventArgs e)
        {
            e.ThrowException = false;
            // Nur bei Eingabefehlern melden, nicht beim reinen Anzeigen.
            if ((e.Context & (DataGridViewDataErrorContexts.Parsing | DataGridViewDataErrorContexts.Commit)) == 0) { return; }
            string message = "Ungültige Eingabe.";
            if (e.ColumnIndex == colDate.Index) { message = "Bitte ein gültiges Datum eingeben, z. B. 24.12.2026."; }
            else if (e.ColumnIndex == colHours.Index) { message = "Bitte eine Dauer eingeben, z. B. 1,5 oder 1:30 oder 90m."; }
            MessageBox.Show(this, message, "Arbeitszeit", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void DGV_Update(object sender, DataGridViewCellEventArgs e) // Zeile der Tabelle in die Datenbank schreiben
        {
            if (e.RowIndex < 0) { return; }
            DataRowView rv = dataGridView1.Rows[e.RowIndex].DataBoundItem as DataRowView;
            if (rv == null) { return; }
            long id = 0;
            try
            {
                id = Convert.ToInt64(rv["ID"]);
                if (rv["Datum"] == DBNull.Value)
                {
                    MessageBox.Show(this, "Bitte ein gültiges Datum eingeben, z. B. 24.12.2026.", "Arbeitszeit", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    BeginInvoke(new Action(() => ReadDataProjHours(id))); // gespeicherten Stand wieder anzeigen
                    return;
                }
                decimal hours = rv["Stunden"] == DBNull.Value ? 0m : Convert.ToDecimal(rv["Stunden"]);
                if (hours < 0m || hours > TimeUtil.MaxHours)
                {
                    MessageBox.Show(this, "Die Dauer muss zwischen 0 und " + TimeUtil.FormatHours(TimeUtil.MaxHours) + " Stunden liegen.", "Arbeitszeit", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    BeginInvoke(new Action(() => ReadDataProjHours(id)));
                    return;
                }
                if (wholeHoursOnly && !IsWhole(hours))
                {
                    MessageBox.Show(this, WholeHoursMessage, "Arbeitszeit", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    BeginInvoke(new Action(() => ReadDataProjHours(id)));
                    return;
                }
                string description = rv["Beschreibung"] == DBNull.Value ? "" : Convert.ToString(rv["Beschreibung"]);

                string sql = @"UPDATE projTime set date=@date, description=@description, time_h=@time_h WHERE ID=@id";
                DbConnParam.DbConn.Instance.DbAddCmd(sql);
                DbConnParam.DbConn.Instance.CmdAddParam("@id", id);
                DbConnParam.DbConn.Instance.CmdAddParam("@date", ((DateTime)rv["Datum"]).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
                DbConnParam.DbConn.Instance.CmdAddParam("@description", description);
                DbConnParam.DbConn.Instance.CmdAddParam("@time_h", hours);
                DbConnParam.DbConn.Instance.DbExecuteNonQuery();
                Status.Set("Gespeichert");
            }
            catch (Exception ex)
            {
                Log.ShowError(ex);
            }
            // Asynchron neu laden (Sortierung nach Datum, Summe), sonst Wiedereintritt in SetCurrentCellAddressCore.
            long reselect = id;
            BeginInvoke(new Action(() => ReadDataProjHours(reselect)));
        }

        private void DGVprojHours_UserDeletingRow(object sender, DataGridViewRowCancelEventArgs e) // Taste "Entf"
        {
            DataRowView rv = e.Row.DataBoundItem as DataRowView;
            if (rv == null) { e.Cancel = true; return; }
            string what = (rv["Datum"] == DBNull.Value ? "" : ((DateTime)rv["Datum"]).ToString("dd.MM.yyyy") + " - ")
                + Convert.ToString(rv["Beschreibung"]) + " (" + TimeUtil.FormatHours(Convert.ToDecimal(rv["Stunden"])) + " h)";
            DialogResult answer = MessageBox.Show(this, "Diesen Eintrag löschen?\r\n\r\n" + what, "Löschen", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
            if (answer != DialogResult.Yes) { e.Cancel = true; return; }
            try
            {
                DbConnParam.DbConn.Instance.DbAddCmd("DELETE FROM projTime WHERE ID=@id");
                DbConnParam.DbConn.Instance.CmdAddParam("@id", Convert.ToInt64(rv["ID"]));
                DbConnParam.DbConn.Instance.DbExecuteNonQuery();
                Status.Set("Gelöscht");
            }
            catch (Exception ex)
            {
                Log.ShowError(ex);
                e.Cancel = true; // bleibt in der DB, also auch in der Tabelle
            }
        }

        /// <summary>Datum aus der Datenbank lesen (DATETIME oder Text im ISO-Format bzw. deutschen Format).</summary>
        private static DateTime? ParseDbDate(object value)
        {
            if (value == null || value == DBNull.Value) { return null; }
            if (value is DateTime) { return (DateTime)value; }
            string s = Convert.ToString(value);
            DateTime d;
            if (DateTime.TryParseExact(s, "s", CultureInfo.InvariantCulture, DateTimeStyles.None, out d)) { return d; }
            if (DateTime.TryParse(s, CultureInfo.CurrentCulture, DateTimeStyles.AllowWhiteSpaces, out d)) { return d; }
            if (DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out d)) { return d; }
            Log.Warn("Arbeitszeit: Datum nicht lesbar: '" + s + "'");
            return null;
        }

        /// <summary>Lädt die Einträge des Projekts (nach Datum sortiert); selectId wird markiert und sichtbar gemacht.</summary>
        private void ReadDataProjHours(long selectId = 0)
        {
            try
            {
                DbConnParam.DbConn.Instance.DbAddCmd("SELECT ID, date, description, time_h FROM projTime WHERE projID=@projID");
                DbConnParam.DbConn.Instance.CmdAddParam("@projID", (long)projID);
                DataTable src = DbConnParam.DbConn.Instance.DbGetDataTable();

                DataTable dt = new DataTable();
                dt.Columns.Add("ID", typeof(long));
                dt.Columns.Add("Datum", typeof(DateTime));
                dt.Columns.Add("Beschreibung", typeof(string));
                dt.Columns.Add("Stunden", typeof(decimal));
                foreach (DataRow r in src.Rows)
                {
                    DateTime? date = ParseDbDate(r[1]);
                    decimal hours = 0m;
                    if (r[3] != DBNull.Value) { decimal.TryParse(Convert.ToString(r[3], CultureInfo.InvariantCulture), NumberStyles.Any, CultureInfo.InvariantCulture, out hours); }
                    dt.Rows.Add(Convert.ToInt64(r[0]), date.HasValue ? (object)date.Value : DBNull.Value,
                        r[2] == DBNull.Value ? "" : Convert.ToString(r[2]), hours);
                }
                DataView view = new DataView(dt);
                view.Sort = "Datum ASC, ID ASC";
                dataGridView1.DataSource = view;
                UpdateSum();

                dataGridView1.ClearSelection();
                dataGridView1.CurrentCell = null;
                if (selectId > 0)
                {
                    foreach (DataGridViewRow row in dataGridView1.Rows)
                    {
                        DataRowView rv = row.DataBoundItem as DataRowView;
                        if (rv != null && Convert.ToInt64(rv["ID"]) == selectId)
                        {
                            row.Selected = true;
                            if (row.Index >= 0 && row.Index < dataGridView1.RowCount) { dataGridView1.FirstDisplayedScrollingRowIndex = row.Index; }
                            break;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Log.ShowError(ex);
            }
        }

        private void UpdateSum()
        {
            decimal sum = 0m;
            int count = 0;
            DataView view = dataGridView1.DataSource as DataView;
            if (view != null)
            {
                foreach (DataRowView rv in view)
                {
                    if (rv["Stunden"] != DBNull.Value) { sum += Convert.ToDecimal(rv["Stunden"]); }
                    count++;
                }
            }
            lbSum.Text = "Summe: " + TimeUtil.FormatHours(sum) + " h  (" + count + (count == 1 ? " Eintrag)" : " Einträge)");
            AppEvents.RaiseProjectHoursChanged((long)projID); // Projektkopf aktualisieren
        }
    }
}

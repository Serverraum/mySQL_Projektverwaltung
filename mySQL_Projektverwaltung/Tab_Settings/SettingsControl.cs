using System;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace mySQL_Projektverwaltung
{
    public partial class SettingsControl : UserControl
    {
        public SettingsControl()
        {
            InitializeComponent();

            // Lesbare Platzhalter und Passwort-Knopf
            tb_server.PlaceholderText = "z. B. localhost";
            tb_database.PlaceholderText = "Datenbankname";
            tb_uid.PlaceholderText = "Benutzername";
            tb_pwd.PlaceholderText = "Passwort";
            bt_showPWD.Text = "\U0001F441";
            new ToolTip().SetToolTip(bt_showPWD, "Passwort anzeigen/verbergen");
            Button_SetDB.Text = "Datei…";
            Button_SetDB.Size = new System.Drawing.Size(55, 22);

            btTest.Text = "Verbindung testen";
            btTest.Location = new System.Drawing.Point(22, 269);
            btTest.Size = new System.Drawing.Size(120, 27);
            btTest.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            btTest.Click += (s, e) => ApplySettings(false);
            Controls.Add(btTest);
        }

        private readonly Button btTest = new Button();

        private void rb_SQLite_CheckedChanged(object sender, EventArgs e)
        {
            if (!rb_SQLite.Checked)
            {
                Button_SetDB.Enabled = false;
                label8.Enabled = false;
            }
            else
            {
                Button_SetDB.Enabled = true;
                label8.Enabled = true;
            };
        }

        private void rb_mySQL_CheckedChanged(object sender, EventArgs e)
        {
            if (!rb_mySQL.Checked)
            {
                tb_server.Enabled = false;
                label2.Enabled = false;
                tb_database.Enabled = false;
                label3.Enabled = false;
                tb_uid.Enabled = false;
                label4.Enabled = false;
                tb_pwd.Enabled = false;
                label5.Enabled = false;
                bt_showPWD.Enabled = false;


            }
            else
            {
                tb_server.Enabled = true;
                label2.Enabled = true;
                tb_database.Enabled = true;
                label3.Enabled = true;
                tb_uid.Enabled = true;
                label4.Enabled = true;
                tb_pwd.Enabled = true;
                label5.Enabled = true;
                bt_showPWD.Enabled = true;

            };
        }

        private void bt_showPWD_Click(object sender, EventArgs e)
        {
            if (!tb_pwd.UseSystemPasswordChar)
            {
                tb_pwd.UseSystemPasswordChar = true;
            }
            else { tb_pwd.UseSystemPasswordChar = false; }
        }
        /*###########################-------------------###############################*/
        /*########################### End of UI-Control ###############################*/
        /*###########################-------------------###############################*/
        private void Button_SetDB_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog dlg = new OpenFileDialog
            {
                Title = "SQLite-Datenbank auswählen",
                CheckFileExists = true,
                CheckPathExists = true,
                DefaultExt = "db",
                Filter = "SQLite-Dateien (*.sqlite;*.db;*.sqlite3;*.db3)|*.sqlite;*.db;*.sqlite3;*.db3|Alle Dateien|*",
                FilterIndex = 1,
                RestoreDirectory = true,
            })
            {
                string current = tb_DB_File.Text;
                if (!string.IsNullOrEmpty(current) && Directory.Exists(Path.GetDirectoryName(current) ?? ""))
                {
                    dlg.InitialDirectory = Path.GetDirectoryName(current);
                }
                // Erst mit "Speichern" (nach Verbindungsprüfung) wird die Auswahl übernommen.
                if (dlg.ShowDialog() == DialogResult.OK) { tb_DB_File.Text = dlg.FileName; }
            }
        }

        /// <summary>Pfad aus dem gespeicherten Verbindungstext "Data Source=...;version=3" (leer, wenn keiner gesetzt ist).</summary>
        private static string SQLitePathFromConnection(string connection)
        {
            if (string.IsNullOrEmpty(connection)) { return ""; }
            Match m = Regex.Match(connection, @"^Data Source=(?<p>.*?)(;version=3)?$", RegexOptions.IgnoreCase);
            return m.Success ? m.Groups["p"].Value : "";
        }

        private void SettingsControl_Load(object sender, EventArgs e)
        {
            tb_DB_File.Text = SQLitePathFromConnection(DbConnParam.DbConn.Instance.connParamGetSQLite());

            DbConnParam.MySQLParam mySQLParam = DbConnParam.DbConn.Instance.connParamGetMySQL();
            if (!(mySQLParam.mySQL_Addr is null)) { tb_server.Text = mySQLParam.mySQL_Addr; };
            if (!(mySQLParam.mySQL_Dat is null)) { tb_database.Text = mySQLParam.mySQL_Dat; };
            if (!(mySQLParam.mySQL_UID is null)) { tb_uid.Text = mySQLParam.mySQL_UID; };
            if (!(mySQLParam.mySQL_PWD is null)) { tb_pwd.Text = mySQLParam.mySQL_PWD; };
            switch (mySQLParam.DbType) // Check active Database-Field
            {
                case 1: rb_SQLite.Checked = true; break;
                case 2: rb_mySQL.Checked = true; break;
                default: break;
            }
        }

        private void bt_Save_Click(object sender, EventArgs e)
        {
            ApplySettings(true);
        }

        /// <summary>
        /// Prüft die Eingaben, probiert die Verbindung aus und übernimmt die Einstellungen nur, wenn sie funktionieren.
        /// Bei einem Fehler (oder beim reinen Testen) bleiben die bisherigen Einstellungen unverändert.
        /// </summary>
        private void ApplySettings(bool keep)
        {
            int type = rb_SQLite.Checked ? 1 : rb_mySQL.Checked ? 2 : 0;
            if (type == 0)
            {
                MessageBox.Show("Bitte zuerst den Datenbanktyp wählen (SQLite oder mySQL).", "Einstellungen", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (type == 1)
            {
                if (string.IsNullOrWhiteSpace(tb_DB_File.Text) || !File.Exists(tb_DB_File.Text))
                {
                    MessageBox.Show("Die SQLite-Datei wurde nicht gefunden. Bitte über \"Datei…\" auswählen.", "Einstellungen", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }
            else if (string.IsNullOrWhiteSpace(tb_server.Text) || string.IsNullOrWhiteSpace(tb_database.Text) || string.IsNullOrWhiteSpace(tb_uid.Text))
            {
                MessageBox.Show("Bitte Server, Datenbank und Benutzername angeben.", "Einstellungen", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DbConnParam p = Settings.Instance.DbConnParam;
            int oldType = p.DbType;
            string oldSqlite = p.SQLiteAddr, oldAddr = p.mySQL_Addr, oldDat = p.mySQL_Dat, oldUid = p.mySQL_UID, oldPwd = p.mySQL_PWD;
            Cursor old = Cursor;
            try
            {
                Cursor = Cursors.WaitCursor;
                DbConnParam.DbConn.Instance.connClose();
                p.DbType = type;
                if (type == 1) { p.SQLiteAddr = @"Data Source=" + tb_DB_File.Text.Trim() + @";version=3"; }
                else
                {
                    p.mySQL_Addr = tb_server.Text.Trim();
                    p.mySQL_Dat = tb_database.Text.Trim();
                    p.mySQL_UID = tb_uid.Text.Trim();
                    p.mySQL_PWD = tb_pwd.Text;
                }
                DbConnParam.DbConn.Instance.connOpen(); // wirft bei Fehlern
            }
            catch (Exception ex)
            {
                RestoreOld(p, oldType, oldSqlite, oldAddr, oldDat, oldUid, oldPwd);
                Cursor = old;
                MessageBox.Show("Die Verbindung zur Datenbank ist fehlgeschlagen. Die bisherigen Einstellungen bleiben unverändert.\r\n\r\n" + ex.Message,
                    "Einstellungen", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            Cursor = old;

            if (!keep)
            {
                RestoreOld(p, oldType, oldSqlite, oldAddr, oldDat, oldUid, oldPwd);
                MessageBox.Show("Verbindung erfolgreich.", "Verbindung testen", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                DbConnParam.DbConn.Instance.connSaveParam();
            }
            catch (Exception ex)
            {
                Log.ShowError(ex);
                return;
            }
            Status.Set("Datenbank-Einstellungen gespeichert");
            // Alle Listen und Tabs kommen jetzt evtl. aus einer anderen Datenbank.
            AppEvents.RaiseProjectListChanged();
            AppEvents.RaiseLsAgChanged(null, null);
            MessageBox.Show("Verbindung erfolgreich, Einstellungen gespeichert.", "Einstellungen", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private static void RestoreOld(DbConnParam p, int type, string sqlite, string addr, string dat, string uid, string pwd)
        {
            p.DbType = type;
            p.SQLiteAddr = sqlite;
            p.mySQL_Addr = addr;
            p.mySQL_Dat = dat;
            p.mySQL_UID = uid;
            p.mySQL_PWD = pwd;
            try { DbConnParam.DbConn.Instance.connClose(); } catch (Exception) { }
        }
    }
}

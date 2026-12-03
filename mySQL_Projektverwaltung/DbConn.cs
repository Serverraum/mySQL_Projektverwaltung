//using MySql.Data.MySqlClient;
using MySqlConnector;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Data.SQLite;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using mySQL_Projektverwaltung;
using static mySQL_Projektverwaltung.DbConnParam;
using System.Xml;

namespace mySQL_Projektverwaltung
{

    public sealed partial class Settings
    {
        private static readonly Lazy<Settings> lazy =
                new Lazy<Settings>(() => new Settings());

        public static Settings Instance { get { return lazy.Value; } }

        public DbConnParam DbConnParam { get; set; } = new DbConnParam();
    }

    public class DbConnParam
    {
        [JsonInclude]
        protected internal string SQLiteAddr;
        [JsonInclude]
        protected internal int DbType; //1 =  SQLite; 2 = mySQL
        [JsonInclude]
        protected internal string mySQL_Addr;//Address to Database
        [JsonInclude]
        protected internal string mySQL_Dat; //Database
        [JsonInclude]
        protected internal string mySQL_PWD; //Password
        [JsonInclude]
        protected internal string mySQL_UID; //Username
        /// <summary>
        /// Speicherort der Konfiguration (enthält u.a. das MySQL-Passwort): %APPDATA%\mySQL_Projektverwaltung\configdatabase.json.
        /// Bewusst nicht im Programm- oder Projektordner, damit die Datei nicht versehentlich eingecheckt oder beim Build überschrieben wird.
        /// </summary>
        internal static string DefaultConfigPath
        {
            get
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "mySQL_Projektverwaltung", "configdatabase.json");
            }
        }
        protected internal string configFilePath = DefaultConfigPath; //______________________________CONFIGSTRING!!!

        public class MySQLParam
        {
            internal String mySQL_Addr;
            internal String mySQL_Dat;
            internal String mySQL_PWD;
            internal String mySQL_UID;
            internal int DbType;
        }

        public sealed class DbConn //Init als Singleton-Funktion
        {
            private static readonly Lazy<DbConn> lazy =
                new Lazy<DbConn>(() => new DbConn());

            public static DbConn Instance { get { return lazy.Value; } }

            private DbConn()
            {
            }

            /*###########################--------------------##############################*/
            /*########################### Start of Functions ##############################*/
            /*###########################--------------------##############################*/

            /*-----------------------------------------------------------------------------*/
            /* Aufbau (seit dem Umbau auf kurzlebige Verbindungen):                        */
            /*  - Es gibt keine dauerhaft geöffnete Verbindung und kein gemeinsames        */
            /*    Command-Objekt mehr. DbAddCmd/CmdAddParam merken sich nur SQL und        */
            /*    Parameter (pro Thread); beim Ausführen wird eine eigene Verbindung       */
            /*    geöffnet (Connection-Pool) und danach wieder zurückgegeben.              */
            /*  - Dadurch stören sich verschachtelte oder gleichzeitige Abfragen nicht,    */
            /*    und eine "MySQL server has gone away"-Verbindung bleibt nicht hängen.    */
            /*  - Mehrere Statements, die zusammengehören: BeginTransaction().             */
            /*-----------------------------------------------------------------------------*/

            /// <summary>SQL und Parameter des zuletzt mit DbAddCmd vorbereiteten Befehls.</summary>
            private sealed class PendingCommand
            {
                public string Sql;
                public List<KeyValuePair<string, object>> Params = new List<KeyValuePair<string, object>>();
            }

            // Zustand pro Thread, damit sich z.B. ein Hintergrund-Thread (PDF-Erzeugung) und die Oberfläche nicht in die Quere kommen.
            private readonly ThreadLocal<PendingCommand> pending = new ThreadLocal<PendingCommand>();
            private readonly ThreadLocal<long> lastInsertId = new ThreadLocal<long>();
            private readonly ThreadLocal<DbTransactionScope> activeTransaction = new ThreadLocal<DbTransactionScope>();

            /// <summary>
            /// Eine laufende Transaktion. Ohne Commit() wird beim Dispose automatisch zurückgerollt.
            /// Nutzung: using (var tx = DbConn.Instance.BeginTransaction()) { ...DbAddCmd/DbExecuteNonQuery...; tx.Commit(); }
            /// </summary>
            public sealed class DbTransactionScope : IDisposable
            {
                private readonly DbConn owner;
                internal readonly DbConnection Connection;
                internal readonly DbTransaction Transaction;
                private bool finished;

                internal DbTransactionScope(DbConn owner, DbConnection connection, DbTransaction transaction)
                {
                    this.owner = owner;
                    this.Connection = connection;
                    this.Transaction = transaction;
                }

                public void Commit()
                {
                    Transaction.Commit();
                    finished = true;
                }

                public void Rollback()
                {
                    Transaction.Rollback();
                    finished = true;
                }

                public void Dispose()
                {
                    try
                    {
                        if (!finished) { Transaction.Rollback(); }
                    }
                    catch (Exception)
                    {
                        // Verbindung evtl. schon weg; zurückgerollt wird dann vom Server.
                    }
                    finally
                    {
                        Transaction.Dispose();
                        Connection.Dispose();
                        owner.activeTransaction.Value = null;
                    }
                }
            }

            /*******************************************************************************/
            /*                           JSON SAVE/LOAD-Functions                          */
            /*                       ! --- ! INIT EVERY MODULE  ! --- !                    */
            /*                       ! --- ! IN connLoadParam() ! --- !                    */
            /*******************************************************************************/

            public void connLoadParam()// Load Param from JSON
            {

                try
                {

                    //DbConnParam dbConnParam = new DbConnParam();
                    EnsureConfigLocation(Settings.Instance.DbConnParam.configFilePath);
                    string json = File.ReadAllText(path: Settings.Instance.DbConnParam.configFilePath);
                    Settings settings = JsonSerializer.Deserialize<Settings>(json);
                    /*~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~*/
                    /* --- --- ---  INIT Every Module  --- --- ---*/
                    /*~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~*/
                    Settings.Instance.DbConnParam = settings.DbConnParam;
                    Settings.Instance.ProjFolder = settings.ProjFolder;
                    if (settings.MainSlider != null) { Settings.Instance.MainSlider = settings.MainSlider; }
                    if (settings.MainWindow != null) { Settings.Instance.MainWindow = settings.MainWindow; }
                    if (settings.ProjAuswahlWindow != null) { Settings.Instance.ProjAuswahlWindow = settings.ProjAuswahlWindow; }
                    connOpen();
                }
                catch (FileNotFoundException)
                {
                    // Falls die Datei nicht gefunden wird, erstelle eine neue Konfiguration
                    Settings settings = new Settings()
                    {


                    };
                    DbConnParam dbConnParam = new DbConnParam
                    {
                        // Beispiel-Pfad zur SQLite-Datenbank
                        SQLiteAddr = "",//"C:\\path\\to\\your-database.db"
                        DbType = 0,
                        mySQL_Addr = "",
                        mySQL_Dat = "",
                        mySQL_PWD = ""
                    };


                    // Serialisiere und speichere die Standardkonfiguration
                    string defaultConfigJson = JsonSerializer.Serialize(dbConnParam);
                    File.WriteAllText(dbConnParam.configFilePath, defaultConfigJson);
                    MessageBox.Show("DB not configured", "Warning");
                    // ToDo: config DB
                }
                catch (Exception e)
                {
                    Log.ShowError(e);
                }
            }
            public void connSaveParam()// Save Param to JSON
            {
                //string defaultConfigJson = JsonSerializer.Serialize(Settings.Instance.DbConnParam);
                //File.WriteAllText(Settings.Instance.DbConnParam.configFilePath, defaultConfigJson);
                JsonSerializerOptions jsonSerializerOptions = new JsonSerializerOptions();
                jsonSerializerOptions.WriteIndented = true;
                string defaultConfigJson = JsonSerializer.Serialize(Settings.Instance, jsonSerializerOptions);
                string configDir = Path.GetDirectoryName(Settings.Instance.DbConnParam.configFilePath);
                if (!string.IsNullOrEmpty(configDir)) { Directory.CreateDirectory(configDir); }
                File.WriteAllText(Settings.Instance.DbConnParam.configFilePath, defaultConfigJson);
            }

            /// <summary>
            /// Legt den Config-Ordner an. Gibt es dort noch keine Datei, wird eine bisherige Config
            /// (Arbeitsverzeichnis bzw. neben der .exe) einmalig übernommen, damit bestehende Einstellungen nicht verloren gehen.
            /// Die alte Datei bleibt unverändert liegen.
            /// </summary>
            private static void EnsureConfigLocation(string path)
            {
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir)) { Directory.CreateDirectory(dir); }
                if (File.Exists(path)) { return; }

                string[] legacyCandidates = new string[]
                {
                    Path.Combine(Environment.CurrentDirectory, "configdatabase.json"),
                    Path.Combine(AppContext.BaseDirectory, "configdatabase.json")
                };
                foreach (string legacy in legacyCandidates)
                {
                    if (File.Exists(legacy))
                    {
                        File.Copy(legacy, path);
                        return;
                    }
                }
            }

            /// <summary>
            /// Es gibt keine dauerhaft offene Verbindung mehr. Hier werden nur die gepoolten Verbindungen freigegeben
            /// (z.B. beim Beenden oder wenn sich die Zugangsdaten ändern).
            /// </summary>
            public void connClose()
            {
                switch (Settings.Instance.DbConnParam.DbType)
                {
                    case 1:
                        SQLiteConnection.ClearAllPools();
                        break;
                    case 2:
                        MySqlConnection.ClearAllPools();
                        break;
                    default: break;
                }
            }

            /// <summary>
            /// Prüft, ob mit den aktuellen Einstellungen eine Verbindung möglich ist (öffnet und schließt sie gleich wieder).
            /// Wirft bei Fehlern wie bisher die Exception des Treibers.
            /// </summary>
            public void connOpen()
            {
                switch (Settings.Instance.DbConnParam.DbType)
                {
                    case 1:
                    case 2:
                        using (DbConnection test = CreateConnection())
                        {
                            test.Open();
                        }
                        break;
                    default: MessageBox.Show("DB not configured", "Warning"); break;
                }
            }
            public void connParamNewDbType(int DbType)// Set DbType 1:SQLite or 2:mySQL
            {
                connClose();
                Settings.Instance.DbConnParam.DbType = DbType;
                connOpen();
            }
            public void connParamNewSQLite(string connectionString) // Save new SQLiteParams to JSON
            {

                String connectString = @"Data Source=" + connectionString + @";version=3";
                Settings.Instance.DbConnParam.SQLiteAddr = connectString;
                connSaveParam();
            }
            public void connParamNewMySQL(string addr, string database, string uid, string password)//Save new mySQLParams to JSON
            {
                Settings.Instance.DbConnParam.mySQL_Addr = addr;
                Settings.Instance.DbConnParam.mySQL_Dat = database;
                Settings.Instance.DbConnParam.mySQL_UID = uid;
                Settings.Instance.DbConnParam.mySQL_PWD = password;
                connSaveParam();
            }

            /*******************************************************************************/
            /*                UI-Interface-Functions for SettingsControl.cs                */
            /*******************************************************************************/

            public string connParamGetSQLite()//returns Data to fill the UserInterface for SQLite
            {
                return Settings.Instance.DbConnParam.SQLiteAddr;
            }
            public MySQLParam connParamGetMySQL()//returns Data to fill the UserInterface for mySQL
            {
                MySQLParam mySQLParam = new MySQLParam();
                mySQLParam.mySQL_Addr = Settings.Instance.DbConnParam.mySQL_Addr;
                mySQLParam.mySQL_UID = Settings.Instance.DbConnParam.mySQL_UID;
                mySQLParam.mySQL_PWD = Settings.Instance.DbConnParam.mySQL_PWD;
                mySQLParam.mySQL_Dat = Settings.Instance.DbConnParam.mySQL_Dat;
                mySQLParam.DbType = Settings.Instance.DbConnParam.DbType;
                return mySQLParam;
            }

            /*******************************************************************************/
            /*                         Database-Interface-Functions                        */
            /*******************************************************************************/

            /*-----------------------------------------------------------------------------*/
            /*         3 Steps to Success:                                                 */
            /* 1. Prepare: DbAddCmd(sql_command)                                           */
            /* 2. Add Params, if applicable: CmdAddParams(paramname, param)                */
            /* 3.1 Get Data:                                                               */
            /*      - DbGetDataSet()                                                       */
            /*      - DbGetDataTable()                                                     */
            /*      - DbScalar() for single Items                                          */
            /* 3.2 Set Data:                                                               */
            /*      - DbExecuteNonQuery()                                                  */
            /*      - DbLastInsertId() directly afterwards for the new auto-ID             */
            /*-----------------------------------------------------------------------------*/

            /// <summary>Neue Verbindung passend zum eingestellten DB-Typ (noch nicht geöffnet).</summary>
            private DbConnection CreateConnection()
            {
                DbConnParam p = Settings.Instance.DbConnParam;
                switch (p.DbType)
                {
                    case 1:
                        return new SQLiteConnection(p.SQLiteAddr);
                    case 2:
                        MySqlConnectionStringBuilder sb = new MySqlConnectionStringBuilder();
                        sb.Server = p.mySQL_Addr ?? "";
                        sb.UserID = p.mySQL_UID ?? "";
                        sb.Password = p.mySQL_PWD ?? "";
                        sb.Database = p.mySQL_Dat ?? "";
                        return new MySqlConnection(sb.ConnectionString);
                    default:
                        throw new Exception("No Database");
                }
            }

            /// <summary>
            /// Führt den zuletzt vorbereiteten Befehl aus. Innerhalb einer Transaktion auf deren Verbindung,
            /// sonst auf einer eigenen kurzlebigen Verbindung.
            /// </summary>
            private T Execute<T>(Func<DbCommand, T> action, bool captureInsertId)
            {
                PendingCommand p = pending.Value;
                if (p == null) { throw new InvalidOperationException("DbAddCmd muss vor dem Ausführen aufgerufen werden."); }

                DbTransactionScope tx = activeTransaction.Value;
                for (int attempt = 0; ; attempt++)
                {
                    DbConnection conn = tx != null ? tx.Connection : CreateConnection();
                    bool executing = false; // true, sobald der Befehl an den Server gegangen sein könnte
                    try
                    {
                        if (tx == null) { conn.Open(); }
                        using (DbCommand cmd = conn.CreateCommand())
                        {
                            cmd.CommandText = p.Sql;
                            if (tx != null) { cmd.Transaction = tx.Transaction; }
                            foreach (KeyValuePair<string, object> kv in p.Params)
                            {
                                DbParameter dp = cmd.CreateParameter();
                                dp.ParameterName = kv.Key;
                                dp.Value = kv.Value ?? DBNull.Value;
                                cmd.Parameters.Add(dp);
                            }

                            executing = true;
                            T result = action(cmd);

                            if (captureInsertId)
                            {
                                // Muss auf derselben Verbindung gelesen werden, die eingefügt hat.
                                long id = 0;
                                if (cmd is MySqlCommand mysqlCmd) { id = mysqlCmd.LastInsertedId; }
                                else if (conn is SQLiteConnection sqliteConn) { id = sqliteConn.LastInsertRowId; }
                                if (id > 0) { lastInsertId.Value = id; }
                            }
                            return result;
                        }
                    }
                    // Der Server schließt ungenutzte Verbindungen (z.B. nach wait_timeout, oft ~24 h). Eine tote Verbindung
                    // aus dem Pool wird verworfen und der Vorgang einmal mit einer frischen Verbindung wiederholt.
                    // Schreibende Befehle nur, wenn sie noch nicht losgeschickt wurden (sonst droht doppeltes Einfügen).
                    // In einer Transaktion nie: sie ist mit der Verbindung verloren.
                    catch (Exception ex) when (tx == null && attempt == 0 && IsConnectionLost(ex) && (!captureInsertId || !executing))
                    {
                        Log.Warn("Datenbankverbindung verloren, neuer Versuch: " + ex.Message);
                        if (conn is MySqlConnection lost) { MySqlConnection.ClearPool(lost); }
                    }
                    finally
                    {
                        if (tx == null) { conn.Dispose(); }
                    }
                }
            }

            /// <summary>Erkennt Fehler, die auf eine vom Server geschlossene/unterbrochene Verbindung hindeuten.</summary>
            private static bool IsConnectionLost(Exception ex)
            {
                for (Exception e = ex; e != null; e = e.InnerException)
                {
                    if (e is IOException || e is System.Net.Sockets.SocketException || e is ObjectDisposedException) { return true; }
                    if (e is MySqlException me)
                    {
                        // 2002/2003 kein Kontakt zum Server, 2006 "server has gone away", 2013 Verbindung während der Abfrage verloren,
                        // 1053 Server fährt herunter, 1927 Verbindung beendet (killed)
                        int code = (int)me.ErrorCode;
                        if (code == 2002 || code == 2003 || code == 2006 || code == 2013 || code == 1053 || code == 1927) { return true; }
                    }
                }
                return false;
            }

            /*-----------------------------------Prepare-----------------------------------*/

            public void DbAddCmd(string cmd)
            {
                switch (Settings.Instance.DbConnParam.DbType)
                {
                    case 1:
                    case 2:
                        PendingCommand p = new PendingCommand();
                        p.Sql = cmd; //Applying commandtext to Command
                        pending.Value = p;
                        break;
                    default: throw new Exception("No Database, DbAddCmd");
                }
            }

            /*----------------------------------AddParams----------------------------------*/

            public void CmdAddParam(string Param, object Value)
            {
                PendingCommand p = pending.Value;
                if (p == null) { throw new InvalidOperationException("DbAddCmd muss vor CmdAddParam aufgerufen werden."); }

                // Gleicher Parametername zweimal: der spätere Wert ersetzt den früheren.
                for (int i = 0; i < p.Params.Count; i++)
                {
                    if (string.Equals(p.Params[i].Key, Param, StringComparison.OrdinalIgnoreCase))
                    {
                        p.Params[i] = new KeyValuePair<string, object>(Param, Value);
                        return;
                    }
                }
                p.Params.Add(new KeyValuePair<string, object>(Param, Value));
            }

            /*-----------------------------------GetData-----------------------------------*/
            private static DataTable ReadTable(DbCommand cmd)
            {
                DataTable dt = new DataTable();
                // Wie bisher per DataAdapter füllen (gleiche Spaltentypen/-reihenfolge wie vorher, keine zusätzlichen Schlüssel).
                DbDataAdapter adapter;
                if (cmd is MySqlCommand mysqlCmd) { adapter = new MySqlDataAdapter(mysqlCmd); }
                else if (cmd is SQLiteCommand sqliteCmd) { adapter = new SQLiteDataAdapter(sqliteCmd); }
                else { throw new Exception("No DataBase"); }
                using (adapter)
                {
                    adapter.Fill(dt);
                }
                return dt;
            }

            public DataSet DbGetDataSet()
            {
                DataTable dt = Execute<DataTable>(ReadTable, false);
                DataSet ds = new DataSet();
                ds.Tables.Add(dt);
                return ds;
            }

            public DataTable DbGetDataTable()//Datatable 0
            {
                return Execute<DataTable>(ReadTable, false);
            }

            public Object DbScalar()//Single Cell
            {
                return Execute<object>(cmd => cmd.ExecuteScalar(), false);
            }

            /// <summary>
            /// Einzelwert als Text; null, wenn die Abfrage keine Zeile liefert oder der Wert NULL ist
            /// (statt NullReferenceException bei DbScalar().ToString()).
            /// </summary>
            public string DbScalarString()
            {
                object o = DbScalar();
                if (o == null || o == DBNull.Value) { return null; }
                return Convert.ToString(o, System.Globalization.CultureInfo.InvariantCulture);
            }

            /// <summary>Wie DbScalarString, liefert bei fehlendem Wert aber den angegebenen Ersatzwert.</summary>
            public string DbScalarString(string fallback)
            {
                return DbScalarString() ?? fallback;
            }

            /// <summary>
            /// ID der zuletzt mit DbExecuteNonQuery eingefügten Zeile (auf diesem Thread).
            /// Gibt 0 zurück, wenn noch nichts eingefügt wurde.
            /// </summary>
            public long DbLastInsertId()
            {
                return lastInsertId.Value;
            }

            public int DbExecuteNonQuery()
            {
                return Execute<int>(cmd => cmd.ExecuteNonQuery(), true);
            }

            /// <summary>
            /// Startet eine Transaktion für alle folgenden DbExecute-/DbGet-Aufrufe auf diesem Thread,
            /// bis der Scope per Dispose beendet wird. Ohne Commit() wird zurückgerollt.
            /// </summary>
            public DbTransactionScope BeginTransaction()
            {
                if (activeTransaction.Value != null)
                {
                    throw new InvalidOperationException("Es läuft bereits eine Transaktion.");
                }
                DbConnection conn = CreateConnection();
                try
                {
                    conn.Open();
                    DbTransaction transaction = conn.BeginTransaction();
                    DbTransactionScope scope = new DbTransactionScope(this, conn, transaction);
                    activeTransaction.Value = scope;
                    return scope;
                }
                catch (Exception)
                {
                    conn.Dispose();
                    throw;
                }
            }
        }
    }
}


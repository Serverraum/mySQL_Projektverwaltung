using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;



namespace mySQL_Projektverwaltung.Tab_Search
{
    public partial class SearchControl1 : UserControl
    {
        // Die Suche startet erst, wenn kurz nicht mehr getippt wurde (nicht bei jedem Tastendruck).
        private readonly System.Windows.Forms.Timer searchTimer = new System.Windows.Forms.Timer();
        private readonly ComboBox cbStatus = new ComboBox();
        private readonly Label lbCount = new Label();

        /// <summary>Setzt den Fokus ins Suchfeld und markiert den bisherigen Suchtext (für Strg+F).</summary>
        public void FocusSearchBox()
        {
            textBox1.Focus();
            textBox1.SelectAll();
        }

        public SearchControl1()
        {
            InitializeComponent();
            searchTimer.Interval = 300;
            searchTimer.Tick += (s, e) => { searchTimer.Stop(); SearchLoad(); };
            this.Disposed += (s, e) => searchTimer.Dispose();

            // Status-Filter und Trefferzahl rechts neben dem Suchfeld
            textBox1.Width -= 250;
            cbStatus.DropDownStyle = ComboBoxStyle.DropDownList;
            cbStatus.Items.AddRange(new object[] { "Alle Status", "Offen", "Abgeschlossen", "Pausiert" });
            cbStatus.SelectedIndex = 0;
            cbStatus.Width = 120;
            cbStatus.Location = new Point(textBox1.Right + 6, textBox1.Top);
            cbStatus.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            cbStatus.SelectedIndexChanged += (s, e) => SearchLoad();
            lbCount.AutoSize = false;
            lbCount.Size = new Size(110, 23);
            lbCount.TextAlign = ContentAlignment.MiddleLeft;
            lbCount.Location = new Point(cbStatus.Right + 6, textBox1.Top);
            lbCount.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            Controls.Add(cbStatus);
            Controls.Add(lbCount);

            // Esc leert das Suchfeld, Enter öffnet das markierte Projekt
            textBox1.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Escape) { textBox1.Clear(); e.SuppressKeyPress = true; }
                else if (e.KeyCode == Keys.Down && dataGridView1.Rows.Count > 0) { dataGridView1.Focus(); e.Handled = true; }
            };
            dataGridView1.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter && dataGridView1.CurrentRow != null)
                {
                    OpenRow(dataGridView1.CurrentRow.Index);
                    e.Handled = true;
                }
            };
            dataGridView1.CellFormatting += dataGridView1_CellFormatting;
        }

        private void textBox1_TextChanged(object sender, EventArgs e)
        {
            searchTimer.Stop();
            searchTimer.Start();
        }

        /// <summary>
        /// Macht die LIKE-Platzhalter % und _ in der Eingabe unschädlich (Escape-Zeichen ist '!'),
        /// damit z.B. "50%" nach genau diesem Text sucht.
        /// </summary>
        private static string EscapeLike(string text)
        {
            return text.Replace("!", "!!").Replace("%", "!%").Replace("_", "!_");
        }

        private void SearchLoad()
        {
            try
            {
                dataGridView1.DataSource = null;

                // Mehrere Suchwörter: Jedes Wort muss in mindestens einem der angehakten Felder vorkommen (UND-Verknüpfung).
                // Die Eingabe wird nie in den SQL-Text eingesetzt, sondern als Parameter übergeben (keine SQL-Injection).
                string[] words = (textBox1.Text ?? "").Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
                var wordConditions = new List<string>();
                for (int i = 0; i < words.Length; i++)
                {
                    string q = "@q" + i;
                    var fields = new List<string>();
                    if (cb_AG.Checked) { fields.Add("ag.AG LIKE " + q + " ESCAPE '!'"); }
                    if (cb_desc_long.Checked) { fields.Add("p.desc_long LIKE " + q + " ESCAPE '!'"); }
                    if (cb_desc_short.Checked) { fields.Add("p.desc_short LIKE " + q + " ESCAPE '!'"); }
                    if (cb_LS.Checked) { fields.Add("ls.LS LIKE " + q + " ESCAPE '!'"); }
                    if (cb_name.Checked) { fields.Add("p.name LIKE " + q + " ESCAPE '!'"); }
                    if (cb_projID.Checked) { fields.Add("p.projID LIKE " + q + " ESCAPE '!'"); }
                    if (fields.Count > 0) { wordConditions.Add("(" + string.Join(" OR ", fields) + ")"); }
                }

                string sql = @"SELECT p.projID, p.date, ls.LS, ag.AG, p.name, p.desc_short, p.desc_long, p.completed
                               FROM proj p
                               LEFT JOIN ls ON ls.LSID = p.LSID
                               LEFT JOIN ag ON ag.AGID = p.AGID";
                if (wordConditions.Count > 0) { sql += " WHERE " + string.Join(" AND ", wordConditions); }
                sql += " ORDER BY p.projID DESC";

                DbConnParam.DbConn.Instance.DbAddCmd(sql);
                if (wordConditions.Count > 0)
                {
                    for (int i = 0; i < words.Length; i++)
                    {
                        DbConnParam.DbConn.Instance.CmdAddParam("@q" + i, "%" + EscapeLike(words[i]) + "%");
                    }
                }
                DataTable src = DbConnParam.DbConn.Instance.DbGetDataTable();

                int statusFilter = cbStatus.SelectedIndex; // 0 = alle, 1 = offen, 2 = abgeschlossen, 3 = vorerst abgeschlossen
                var dt = new DataTable();
                dt.Columns.Add("Nr.", typeof(long));
                dt.Columns.Add("Datum", typeof(DateTime));
                dt.Columns.Add("Lehrstuhl", typeof(string));
                dt.Columns.Add("Arbeitsgruppe", typeof(string));
                dt.Columns.Add("Name", typeof(string));
                dt.Columns.Add("Kurzbeschreibung", typeof(string));
                dt.Columns.Add("Beschreibung", typeof(string));
                dt.Columns.Add("Status", typeof(string));

                foreach (DataRow r in src.Rows)
                {
                    ProjectStatus status = ProjectStatusInfo.FromDb(r["completed"]);
                    if (statusFilter == 1 && status != ProjectStatus.Open) { continue; }
                    if (statusFilter == 2 && status != ProjectStatus.Completed) { continue; }
                    if (statusFilter == 3 && status != ProjectStatus.Paused) { continue; }

                    object dateValue = DBNull.Value;
                    if (r["date"] != DBNull.Value && DateTime.TryParse(r["date"].ToString(), out DateTime d)) { dateValue = d; }

                    // Beschreibung ist RTF: für die Tabelle als einzeilige Vorschau ohne Formatierung.
                    string desc = RichTextStripper.StripRichTextFormat(r["desc_long"].ToString()) ?? "";
                    desc = Regex.Replace(desc, @"\s+", " ").Trim();
                    if (desc.Length > 200) { desc = desc.Substring(0, 200) + "…"; }

                    string statusText = status == ProjectStatus.Completed ? "Abgeschlossen"
                                      : status == ProjectStatus.Paused ? "Pausiert" : "Offen";

                    dt.Rows.Add(Convert.ToInt64(r["projID"]), dateValue, r["LS"].ToString(), r["AG"].ToString(),
                                r["name"].ToString(), r["desc_short"].ToString(), desc, statusText);
                }

                dataGridView1.DataSource = dt;
                dataGridView1.Columns["Nr."].AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells;
                dataGridView1.Columns["Datum"].AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells;
                dataGridView1.Columns["Datum"].DefaultCellStyle.Format = "d";
                dataGridView1.Columns["Status"].AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells;
                dataGridView1.Columns["Beschreibung"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                dataGridView1.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
                dataGridView1.MultiSelect = false;
                dataGridView1.RowHeadersVisible = false;

                lbCount.Text = dt.Rows.Count == 1 ? "1 Projekt" : dt.Rows.Count + " Projekte";
            }
            catch (Exception ex)
            {
                Log.ShowError(ex);
            }
        }

        private void dataGridView1_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || dataGridView1.Columns[e.ColumnIndex].Name != "Status") { return; }
            switch (Convert.ToString(e.Value))
            {
                case "Abgeschlossen": e.CellStyle.ForeColor = Color.Green; break;
                case "Pausiert": e.CellStyle.ForeColor = Color.DarkOrange; break;
                default: e.CellStyle.ForeColor = Color.Red; break;
            }
        }

        private void OpenRow(int rowIndex)
        {
            if (rowIndex < 0 || rowIndex >= dataGridView1.Rows.Count) { return; }
            long projID = Convert.ToInt64(dataGridView1.Rows[rowIndex].Cells["Nr."].Value);
            TabControl parentTabControl = this.Parent.Parent as TabControl;
            if (parentTabControl != null) { parentTabControl.SelectedTab = parentTabControl.TabPages["Projekt"]; }
            AppEvents.RaiseProjectSelected(projID);
        }

        private void dataGridView1_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            // Klick auf die Spaltenköpfe (Sortieren) hat RowIndex -1 und öffnet kein Projekt.
            OpenRow(e.RowIndex);
        }

        private void cb_Load(object sender, EventArgs e)
        {
            SearchLoad();
        }
    }
    /// <summary>
    /// Rich Text Stripper
    /// </summary>
    /// <remarks>
    /// Translated from Python located at:
    /// http://stackoverflow.com/a/188877/448
    /// </remarks>
    public static class RichTextStripper
    {
        private class StackEntry
        {
            public int NumberOfCharactersToSkip { get; set; }
            public bool Ignorable { get; set; }

            public StackEntry(int numberOfCharactersToSkip, bool ignorable)
            {
                NumberOfCharactersToSkip = numberOfCharactersToSkip;
                Ignorable = ignorable;
            }
        }

        private static readonly Regex _rtfRegex = new Regex(@"\\([a-z]{1,32})(-?\d{1,10})?[ ]?|\\'([0-9a-f]{2})|\\([^a-z])|([{}])|[\r\n]+|(.)", RegexOptions.Singleline | RegexOptions.IgnoreCase);

        private static readonly List<string> destinations = new List<string>
    {
        "aftncn","aftnsep","aftnsepc","annotation","atnauthor","atndate","atnicn","atnid",
        "atnparent","atnref","atntime","atrfend","atrfstart","author","background",
        "bkmkend","bkmkstart","blipuid","buptim","category","colorschememapping",
        "colortbl","comment","company","creatim","datafield","datastore","defchp","defpap",
        "do","doccomm","docvar","dptxbxtext","ebcend","ebcstart","factoidname","falt",
        "fchars","ffdeftext","ffentrymcr","ffexitmcr","ffformat","ffhelptext","ffl",
        "ffname","ffstattext","field","file","filetbl","fldinst","fldrslt","fldtype",
        "fname","fontemb","fontfile","fonttbl","footer","footerf","footerl","footerr",
        "footnote","formfield","ftncn","ftnsep","ftnsepc","g","generator","gridtbl",
        "header","headerf","headerl","headerr","hl","hlfr","hlinkbase","hlloc","hlsrc",
        "hsv","htmltag","info","keycode","keywords","latentstyles","lchars","levelnumbers",
        "leveltext","lfolevel","linkval","list","listlevel","listname","listoverride",
        "listoverridetable","listpicture","liststylename","listtable","listtext",
        "lsdlockedexcept","macc","maccPr","mailmerge","maln","malnScr","manager","margPr",
        "mbar","mbarPr","mbaseJc","mbegChr","mborderBox","mborderBoxPr","mbox","mboxPr",
        "mchr","mcount","mctrlPr","md","mdeg","mdegHide","mden","mdiff","mdPr","me",
        "mendChr","meqArr","meqArrPr","mf","mfName","mfPr","mfunc","mfuncPr","mgroupChr",
        "mgroupChrPr","mgrow","mhideBot","mhideLeft","mhideRight","mhideTop","mhtmltag",
        "mlim","mlimloc","mlimlow","mlimlowPr","mlimupp","mlimuppPr","mm","mmaddfieldname",
        "mmath","mmathPict","mmathPr","mmaxdist","mmc","mmcJc","mmconnectstr",
        "mmconnectstrdata","mmcPr","mmcs","mmdatasource","mmheadersource","mmmailsubject",
        "mmodso","mmodsofilter","mmodsofldmpdata","mmodsomappedname","mmodsoname",
        "mmodsorecipdata","mmodsosort","mmodsosrc","mmodsotable","mmodsoudl",
        "mmodsoudldata","mmodsouniquetag","mmPr","mmquery","mmr","mnary","mnaryPr",
        "mnoBreak","mnum","mobjDist","moMath","moMathPara","moMathParaPr","mopEmu",
        "mphant","mphantPr","mplcHide","mpos","mr","mrad","mradPr","mrPr","msepChr",
        "mshow","mshp","msPre","msPrePr","msSub","msSubPr","msSubSup","msSubSupPr","msSup",
        "msSupPr","mstrikeBLTR","mstrikeH","mstrikeTLBR","mstrikeV","msub","msubHide",
        "msup","msupHide","mtransp","mtype","mvertJc","mvfmf","mvfml","mvtof","mvtol",
        "mzeroAsc","mzeroDesc","mzeroWid","nesttableprops","nextfile","nonesttables",
        "objalias","objclass","objdata","object","objname","objsect","objtime","oldcprops",
        "oldpprops","oldsprops","oldtprops","oleclsid","operator","panose","password",
        "passwordhash","pgp","pgptbl","picprop","pict","pn","pnseclvl","pntext","pntxta",
        "pntxtb","printim","private","propname","protend","protstart","protusertbl","pxe",
        "result","revtbl","revtim","rsidtbl","rxe","shp","shpgrp","shpinst",
        "shppict","shprslt","shptxt","sn","sp","staticval","stylesheet","subject","sv",
        "svb","tc","template","themedata","title","txe","ud","upr","userprops",
        "wgrffmtfilter","windowcaption","writereservation","writereservhash","xe","xform",
        "xmlattrname","xmlattrvalue","xmlclose","xmlname","xmlnstbl",
        "xmlopen"
    };

        private static readonly Dictionary<string, string> specialCharacters = new Dictionary<string, string>
    {
        { "par", "\n" },
        { "sect", "\n\n" },
        { "page", "\n\n" },
        { "line", "\n" },
        { "tab", "\t" },
        { "emdash", "\u2014" },
        { "endash", "\u2013" },
        { "emspace", "\u2003" },
        { "enspace", "\u2002" },
        { "qmspace", "\u2005" },
        { "bullet", "\u2022" },
        { "lquote", "\u2018" },
        { "rquote", "\u2019" },
        { "ldblquote", "\u201C" },
        { "rdblquote", "\u201D" },
    };
        /// <summary>
        /// Strip RTF Tags from RTF Text
        /// </summary>
        /// <param name="inputRtf">RTF formatted text</param>
        /// <returns>Plain text from RTF</returns>
        public static string StripRichTextFormat(string inputRtf)
        {
            if (inputRtf == null)
            {
                return null;
            }

            string returnString;

            var stack = new Stack<StackEntry>();
            bool ignorable = false;              // Whether this group (and all inside it) are "ignorable".
            int ucskip = 1;                      // Number of ASCII characters to skip after a unicode character.
            int curskip = 0;                     // Number of ASCII characters left to skip
            var outList = new List<string>();    // Output buffer.

            MatchCollection matches = _rtfRegex.Matches(inputRtf);

            if (matches.Count > 0)
            {
                foreach (Match match in matches)
                {
                    string word = match.Groups[1].Value;
                    string arg = match.Groups[2].Value;
                    string hex = match.Groups[3].Value;
                    string character = match.Groups[4].Value;
                    string brace = match.Groups[5].Value;
                    string tchar = match.Groups[6].Value;

                    if (!String.IsNullOrEmpty(brace))
                    {
                        curskip = 0;
                        if (brace == "{")
                        {
                            // Push state
                            stack.Push(new StackEntry(ucskip, ignorable));
                        }
                        else if (brace == "}")
                        {
                            // Pop state
                            StackEntry entry = stack.Pop();
                            ucskip = entry.NumberOfCharactersToSkip;
                            ignorable = entry.Ignorable;
                        }
                    }
                    else if (!String.IsNullOrEmpty(character)) // \x (not a letter)
                    {
                        curskip = 0;
                        if (character == "~")
                        {
                            if (!ignorable)
                            {
                                outList.Add("\xA0");
                            }
                        }
                        else if ("{}\\".Contains(character))
                        {
                            if (!ignorable)
                            {
                                outList.Add(character);
                            }
                        }
                        else if (character == "*")
                        {
                            ignorable = true;
                        }
                    }
                    else if (!String.IsNullOrEmpty(word)) // \foo
                    {
                        curskip = 0;
                        if (destinations.Contains(word))
                        {
                            ignorable = true;
                        }
                        else if (ignorable)
                        {
                        }
                        else if (specialCharacters.ContainsKey(word))
                        {
                            outList.Add(specialCharacters[word]);
                        }
                        else if (word == "uc")
                        {
                            ucskip = Int32.Parse(arg);
                        }
                        else if (word == "u")
                        {
                            int c = Int32.Parse(arg);
                            if (c < 0)
                            {
                                c += 0x10000;
                            }
                            //Ein gültiger UTF32-Wert ist zwischen 0x000000 und 0x10ffff (einschließlich) und sollte keine Ersatzcodepunktwerte (0x00d800 ~ 0x00dfff)
                            if (c >= 0x000000 && c <= 0x10ffff && (c < 0x00d800 || c > 0x00dfff))
                                outList.Add(Char.ConvertFromUtf32(c));
                            else outList.Add("?");
                            curskip = ucskip;
                        }
                    }
                    else if (!String.IsNullOrEmpty(hex)) // \'xx
                    {
                        if (curskip > 0)
                        {
                            curskip -= 1;
                        }
                        else if (!ignorable)
                        {
                            int c = Int32.Parse(hex, System.Globalization.NumberStyles.HexNumber);
                            outList.Add(Char.ConvertFromUtf32(c));
                        }
                    }
                    else if (!String.IsNullOrEmpty(tchar))
                    {
                        if (curskip > 0)
                        {
                            curskip -= 1;
                        }
                        else if (!ignorable)
                        {
                            outList.Add(tchar);
                        }
                    }
                }
            }
            else
            {
                // Didn't match the regex
                returnString = inputRtf;
            }

            returnString = String.Join(String.Empty, outList.ToArray());

            return returnString;
        }
    }
}

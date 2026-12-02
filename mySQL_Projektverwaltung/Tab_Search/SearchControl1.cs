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
        private bool dateWarningShown = false;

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
                //Generierung des Suchstrings.
                //Die Eingabe wird nie in den SQL-Text eingesetzt, sondern als Parameter @q übergeben (kein SQL-Injection, Hochkommas in der Suche sind kein Fehler mehr).
                List<string> conditions = new List<string>();
                if (cb_AG.Checked == true) { conditions.Add("AGID IN ( SELECT AGID from ag WHERE AG LIKE @q ESCAPE '!')"); }
                if (cb_desc_long.Checked == true) { conditions.Add("desc_long LIKE @q ESCAPE '!'"); }
                if (cb_desc_short.Checked == true) { conditions.Add("desc_short LIKE @q ESCAPE '!'"); }
                if (cb_LS.Checked == true) { conditions.Add("LSID IN ( SELECT LSID from ls WHERE LS LIKE @q ESCAPE '!')"); }
                if (cb_name.Checked == true) { conditions.Add("name LIKE @q ESCAPE '!'"); }
                if (cb_projID.Checked == true) { conditions.Add("projID LIKE @q ESCAPE '!'"); }

                string sql = "SELECT * FROM proj";
                if (conditions.Count > 0) { sql += " WHERE " + string.Join(" OR ", conditions); }

                DbConnParam.DbConn.Instance.DbAddCmd(sql);
                if (conditions.Count > 0) { DbConnParam.DbConn.Instance.CmdAddParam("@q", "%" + EscapeLike(textBox1.Text) + "%"); }
                DataTable dt = DbConnParam.DbConn.Instance.DbGetDataTable();
                int badDateCount = 0;
                string firstBadDate = null;

                // Konvertiere das Datum in der ersten Spalte in das ShortDateString-Format
                foreach (DataRow row in dt.Rows)
                {
                    // Annahme: Das Datum liegt in der ersten Spalte (Index 0)
                    string desc_long = row[8].ToString(); // Hole das Datum als String aus der DataRow
                    row[8] = RichTextStripper.StripRichTextFormat(desc_long);

                    // Annahme: Das Datum liegt in der ersten Spalte (Index 0)
                    string dateString = row[1].ToString(); // Hole das Datum als String aus der DataRow

                    // Parsen des Datums in das DateTime-Objekt
                    DateTime date;
                    if (DateTime.TryParseExact(dateString, "s", CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
                    {
                        // Konvertiere das Datum in das ShortDateString-Format
                        string shortDateString = date.ToShortDateString();

                        // Setze das konvertierte Datum zurück in die erste Spalte der DataRow
                        row[1] = shortDateString;
                    }
                    else if (DateTime.TryParseExact(dateString, "dd.MM.yyyy hh:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.AllowInnerWhite, out date))
                    {
                        // Konvertiere das Datum in das ShortDateString-Format
                        string shortDateString = date.ToShortDateString();

                        // Setze das konvertierte Datum zurück in die erste Spalte der DataRow
                        row[1] = shortDateString;
                    }
                    else
                    {
                        // Nicht pro Zeile eine MessageBox (bei vielen Treffern unbedienbar), sondern sammeln.
                        badDateCount++;
                        if (firstBadDate == null) { firstBadDate = row[1].ToString(); }
                    }
                }

                if (badDateCount > 0 && !dateWarningShown)
                {
                    dateWarningShown = true; // pro geöffneter Suche nur einmal melden
                    MessageBox.Show("Date wrong: " + badDateCount + " entries not in Format of dd.mm.yy, e.g. '" + firstBadDate + "'");
                }


                dataGridView1.DataSource = dt;
                //dataGridView1.Columns[1].HeaderText = "Datum";
                //dataGridView1.Columns[2].HeaderText = "Beschreibung";
                //dataGridView1.Columns[3].HeaderText = "Zeit";
                //dataGridView1.Columns[0].Visible = false; //projID
                //dataGridView1.Columns[2].Visible = false; //LSID
                //dataGridView1.Columns[3].Visible = false; //AGID
                dataGridView1.Columns[9].Visible = false; //completed
                dataGridView1.Columns[10].Visible = false; //folder
                dataGridView1.Columns[11].Visible = false; //datechanged
                dataGridView1.Columns[1].AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells;
                dataGridView1.Columns[8].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                dataGridView1.Columns[3].AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells;
                dataGridView1.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            }
            catch (Exception ex)
            {
                Log.ShowError(ex);
            }
        }


        private void dataGridView1_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            long projID = Convert.ToInt64(dataGridView1.Rows[e.RowIndex].Cells[0].Value);
            TabControl parentTabControl = this.Parent.Parent as TabControl;
            parentTabControl.SelectedTab = parentTabControl.TabPages["Projekt"];
            AppEvents.RaiseProjectSelected(projID);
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

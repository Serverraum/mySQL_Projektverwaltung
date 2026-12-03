using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using System.Windows.Forms;
using static mySQL_Projektverwaltung.SettingsControl_Folder;

namespace mySQL_Projektverwaltung
{

    public partial class SettingsControl_Folder : UserControl
    {
        public SettingsControl_Folder()
        {
            InitializeComponent();
        }

        private void bt_folder_Click(object sender, EventArgs e) //Set Main Folder Path
        {
            using (var dlg = new FolderBrowserDialog())
            {
                dlg.InitialDirectory = Directory.Exists(tb_folder.Text) ? tb_folder.Text : (Directory.Exists(Settings.Instance.ProjFolder.MainFolder) ? Settings.Instance.ProjFolder.MainFolder : @"C:\");
                dlg.Description = "Hauptordner für die Projektordner auswählen";
                dlg.UseDescriptionForTitle = true;
                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    // Erst mit "Speichern" übernehmen
                    tb_folder.Text = dlg.SelectedPath;
                }
            }
        }

        private void bt_save_Click(object sender, EventArgs e)
        {
            string pattern = tb_regex.Text.Trim();
            if (pattern.Length == 0)
            {
                MessageBox.Show("Bitte ein Muster für die Projektordner eingeben, z. B. \"Projekt[n3]\".", "Einstellungen", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (!Directory.Exists(tb_folder.Text))
            {
                if (MessageBox.Show("Der Hauptordner \"" + tb_folder.Text + "\" existiert nicht (oder ist nicht erreichbar). Trotzdem speichern?",
                    "Einstellungen", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) { return; }
            }
            Settings.Instance.ProjFolder.MainFolder = tb_folder.Text;
            Settings.Instance.ProjFolder.ProjRegex = pattern;
            try
            {
                DbConnParam.DbConn.Instance.connSaveParam(); // sofort sichern, nicht erst beim Beenden
                Status.Set("Ordner-Einstellungen gespeichert (gilt für neu angelegte Projektordner)");
            }
            catch (Exception ex)
            {
                Log.ShowError(ex);
            }
        }

        private void tb_regex_TextChanged(object sender, EventArgs e)
        {
            int textprojID = 12;

            string regextext = tb_regex.Text;
            

            lb_regex.Text = "Vorschau für Projekt 12: " + FolderRegex(regextext, textprojID); //Add true for Debug


        }

        public string FolderRegex(string regextext, long projID, bool debug = false)
        {
            return BuildFolderName(regextext, projID, debug);
        }

        /// <summary>Ordnername aus dem Muster, z.B. "Projekt_[n4]" + 12 -> "Projekt_0012" (ohne UI testbar).</summary>
        public static string BuildFolderName(string regextext, long projID, bool debug = false)
        {
            string regexPattern = @"([[](?<group>[A-Za-z0-9]*)[\]])"; // [], [n], [M], [n5], ... werden gezählt.  Elemente innerhalb der Klammer werden als ${group}-Variable gespeichert.
            Regex regex = new Regex(regexPattern);
#if NET7_0_OR_GREATER
            int count = regex.Count(regextext);
#else
            int count = regex.Matches(regextext).Count();
#endif

            /*Debug*/
            string debugstr;
            debugstr = "Count: " + count.ToString();

            Match match = regex.Match(regextext);
            int i = 0;
            int regcnt = 0;
            while (i < count)
            {
                if (count > i && i > 0) { match = match.NextMatch(); }

                /*Debug*/ //Add found group
                debugstr = debugstr + "\r\nLenght: " + match.Length + "\r\nIndex: " + match.Index + "\r\n" + match.Result("${group}");


                /*Zahl mit n Leading Zeros*/
                Regex regex2 = new Regex("[n](?<nr>[1-9])");
                Match match2 = regex2.Match(match.Result("${group}"));
                if (match2.Success)
                {
                    long len = long.Parse(match2.Result("${nr}"));
                    string replacestr = projID.ToString("D" + len);
                    regextext = ReplaceFirst(regextext, match.Value, replacestr);
                    //regextext = regex.Replace(regextext, replacestr ,match.Length, match.Index);//-Replaces all matches
                    regcnt++;
                }
                /*Zahl*/
                else if (match.Result("${group}") == "n")
                {
                    string replacestr = projID.ToString();
                    regextext = ReplaceFirst(regextext, match.Value, replacestr);
                    //regextext = regex.Replace(regextext, replacestr, match.Length, match.Index);
                    regcnt++;
                }

                /*~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~*/
                /*--- Place for more Regex-Stuff ---*/
                /*~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~*/





                i++;
            }
            if (count == 0 || regcnt == 0) //FALLBACK     (Zahl hintenangestellt)
            {
                regextext = regextext + projID.ToString();
            }

            debugstr =  debugstr + "\r\n" + regextext;

            // Das Ergebnis wird als Ordnername auf der Platte verwendet: ungültige Zeichen und "..", absolute Pfade usw. entfernen.
            regextext = SanitizeFolderName(regextext);
            if (string.IsNullOrEmpty(regextext)) { regextext = projID.ToString(); }

            switch (debug)
            {
                case false: return regextext;
                case true: return debugstr;
            }
        }
        /// <summary>
        /// Macht aus dem Muster einen sicheren relativen Ordnernamen: Ungültige Zeichen (z.B. : * ? " &lt; &gt; |) werden zu '_',
        /// '\\' und '/' bleiben als Trennzeichen für Unterordner erhalten, leere Teile sowie "." und ".." werden entfernt,
        /// damit das Ergebnis nie aus dem Hauptordner herausführt.
        /// </summary>
        public static string SanitizeFolderName(string name)
        {
            if (string.IsNullOrEmpty(name)) { return name; }
            char[] invalid = Path.GetInvalidFileNameChars();
            List<string> clean = new List<string>();
            foreach (string part in name.Split(new char[] { '\\', '/' }, StringSplitOptions.RemoveEmptyEntries))
            {
                char[] chars = part.ToCharArray();
                for (int k = 0; k < chars.Length; k++)
                {
                    if (Array.IndexOf(invalid, chars[k]) >= 0) { chars[k] = '_'; }
                }
                // Windows entfernt Punkte/Leerzeichen am Ende stillschweigend; ".." wird dadurch zu "" und fällt weg.
                string cleaned = new string(chars).Trim().TrimEnd('.', ' ');
                if (cleaned.Length > 0) { clean.Add(cleaned); }
            }
            return string.Join(Path.DirectorySeparatorChar.ToString(), clean);
        }

        public static string ReplaceFirst(string text, string search, string replace)
        {
            int pos = text.IndexOf(search);
            if (pos < 0)
            {
                return text;
            }
            return text.Substring(0, pos) + replace + text.Substring(pos + search.Length);
        }

        private void SettingsControl_Folder_Load(object sender, EventArgs e)
        {
            tb_folder.Text = Settings.Instance.ProjFolder.MainFolder;
            tb_regex.Text = Settings.Instance.ProjFolder.ProjRegex;
        }
    }
    

    public class ProjFolder
    {
        [JsonInclude]
        public string MainFolder = "C:\\";
        [JsonInclude]
        public string ProjRegex = "Projekt";
    }
    public sealed partial class Settings
    {
        public ProjFolder ProjFolder { get; set; } = new ProjFolder();
    }

}

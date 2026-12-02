using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Drawing.Imaging;
using System.Diagnostics;
using System.Windows.Shapes;
using System.Security.AccessControl;
using System.Reflection.Metadata.Ecma335;
using CSharpLib;
using static System.Net.Mime.MediaTypeNames;
//~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~//
//  Hard Connection to/from:                 //
//   - MainProj    (project_MainControl1)    //
//   (For Save-Function)                     //
//~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~//
namespace mySQL_Projektverwaltung.Tab_Project
{
    public partial class Project_FolderControl : UserControl
    {
        public Project_FolderControl()
        {
            InitializeComponent();
            setctrl.FolderRegex(Settings.Instance.ProjFolder.ProjRegex, projID);
            InitFileList();
        }
        SettingsControl_Folder setctrl = new SettingsControl_Folder();
        long projID;
        string folderprev; //Root Project Folder
        string folder; // Folder, where the user is, when he's in subdirectories
        bool FolderCreated;
        /// <summary>
        /// Relative Ordnernamen (aus der Regex) an den Hauptordner hängen, absolute Pfade unverändert lassen.
        /// </summary>
        private static string ResolveFolder(string f)
        {
            if (string.IsNullOrEmpty(f)) { return f; }
            return System.IO.Path.IsPathRooted(f) ? f : System.IO.Path.Combine(Settings.Instance.ProjFolder.MainFolder, f);
        }

        public void ReLoad_Project_FolderControl(long projId)
        {
            projID = projId;
            //Future: Check, if Files are available for Download. If yes, push Filenames into DownloadList and enable Download-Button.
            FolderCreated = false;
            folder = null; // sonst würde ein Drag&Drop noch in den Ordner des vorherigen Projekts kopieren

            SettingsControl_Folder cf = new SettingsControl_Folder();
            lb_ProjRegex.Text = cf.FolderRegex(Settings.Instance.ProjFolder.ProjRegex, projID);

            ///Load Folder from DB
            ///If Cell "folder" empty, set prevFolder to Regex and check if folder exists; else set prevFolder to Cell "folder (from DB)
            /// string prevFolder = Regex OR Db[proj - folder]; bool FolderCreated = true|false
            /// Set tb_folder to prevFolder
            ///
            ///On bool FolderCreated == true; load Files (and maybe also Subfolders) into Listview.
            listView_projfolder.Clear();
            //Load Folder From DB
            string sql = "SELECT folder FROM proj WHERE projID=@projID";
            DbConnParam.DbConn.Instance.DbAddCmd(sql);
            DbConnParam.DbConn.Instance.CmdAddParam("@projID", projId);
            folderprev = DbConnParam.DbConn.Instance.DbScalar()?.ToString() ?? "";

            //If Cell "folder" empty, set prevFolder to Regex and check if folder exists;
            // else set prevFolder to Cell "folder (from DB)
            if (folderprev == "")
            {
                folderprev = cf.FolderRegex(Settings.Instance.ProjFolder.ProjRegex, projID);
                //check if created; On Error Do Nothing, Else LoadFiles
                //Check RootDirectory
                if (!Directory.Exists(Settings.Instance.ProjFolder.MainFolder)) { MessageBox.Show("Top Project Directory nonexistent! \r\n \r\n Change Topdir? \r\n Chancel?"); return; }
                //Check Proj-Subdir
                if (!Directory.Exists(Settings.Instance.ProjFolder.MainFolder + System.IO.Path.DirectorySeparatorChar + folderprev))
                { tb_folder.Text = ""; return; };
                //Load Files + Add to DB
                sql = "UPDATE proj SET folder=@folder WHERE projID=@projID";
                DbConnParam.DbConn.Instance.DbAddCmd(sql);
                DbConnParam.DbConn.Instance.CmdAddParam("@projID", projID);
                DbConnParam.DbConn.Instance.CmdAddParam("@folder", Settings.Instance.ProjFolder.MainFolder + System.IO.Path.DirectorySeparatorChar + folderprev);
                int i = DbConnParam.DbConn.Instance.DbExecuteNonQuery();
                if (i == 1)
                {
                    Status.Set("Projektordner gespeichert");
                    //to complete Dir
                    folderprev = Settings.Instance.ProjFolder.MainFolder + System.IO.Path.DirectorySeparatorChar + folderprev;
                    folder = folderprev;
                    FolderCreated = true;
                    LoadFiles(folderprev);
                }

                //LoadFiles(dir);
            }
            else
            {
                // check if created; On Error Show Message { Create-Folder; ChangeFolder; Clear[Reset Db[folder] to null or ""] }
                // Else LoadFiles(folderprev)
                if (!Directory.Exists(ResolveFolder(folderprev))) // -> Directory not found!!!
                {
                    bool ProblemSolved = false;
                    while (ProblemSolved == false)
                    {
                        using (var form = new ProjFolder_Missing())
                        {
                            var result = form.ShowDialog();
                            if (result != DialogResult.OK)
                            {
                                // Dialog abgebrochen/geschlossen: nichts ändern und raus.
                                // Sonst würde die Schleife den Dialog endlos neu öffnen.
                                tb_folder.Text = folderprev;
                                return;
                            }

                            RETURN ret = form.ReturnValue;

                            ///Create Folder
                            if (ret == RETURN.Create)
                            {
                                try
                                {
                                    Directory.CreateDirectory(ResolveFolder(folderprev));
                                    ProblemSolved = true;
                                }
                                catch (Exception ex)
                                {
                                    Log.ShowError(ex);
                                }
                            };
                            if (ret == RETURN.Change)
                            {
                                using (var dlg = new FolderBrowserDialog())
                                {
                                dlg.InitialDirectory = Directory.Exists(Settings.Instance.ProjFolder.MainFolder) ? Settings.Instance.ProjFolder.MainFolder : @"C:\";
                                dlg.Description = "Select Project Folder";
                                dlg.UseDescriptionForTitle = true;
                                if (dlg.ShowDialog() == DialogResult.OK)
                                {
                                    folderprev = dlg.SelectedPath;
                                    sql = "UPDATE proj SET folder=@folder WHERE projID=@projID";
                                    DbConnParam.DbConn.Instance.DbAddCmd(sql);
                                    DbConnParam.DbConn.Instance.CmdAddParam("@projID", projID);
                                    DbConnParam.DbConn.Instance.CmdAddParam("@folder", folderprev);
                                    int i = DbConnParam.DbConn.Instance.DbExecuteNonQuery();
                                    if (i == 1)
                                    {
                                        Status.Set("Projektordner gespeichert");
                                        folder = folderprev;
                                        FolderCreated = true;
                                        LoadFiles(folderprev);
                                    }
                                    ProblemSolved = true;
                                }
                                }

                            }
                            if (ret == RETURN.Reset)
                            {
                                sql = "UPDATE proj SET folder=@folder WHERE projID=@projID";
                                DbConnParam.DbConn.Instance.DbAddCmd(sql);
                                DbConnParam.DbConn.Instance.CmdAddParam("@projID", projID);
                                DbConnParam.DbConn.Instance.CmdAddParam("@folder", DBNull.Value);
                                int i = DbConnParam.DbConn.Instance.DbExecuteNonQuery();
                                if (i == 1)
                                {
                                    Status.Set("Projektordner zurückgesetzt");
                                    // Zurück in den Zustand "noch kein Ordner": Drag&Drop legt ihn dann neu an.
                                    folderprev = cf.FolderRegex(Settings.Instance.ProjFolder.ProjRegex, projID);
                                    folder = null;
                                    tb_folder.Text = "";
                                }
                                else
                                {
                                    MessageBox.Show("ProjFolder could not be resetted");
                                }
                                // In beiden Fällen gibt es keinen vorhandenen Ordner zum Laden.
                                return;
                            }
                        }
                    }

                    //Yes Create No Change Retry Reset

                }

                folder = ResolveFolder(folderprev);
                FolderCreated = true;
                LoadFiles(folder);
            }
        }

        // Drag'n'Drop: On bool FolderCreated == false, create Folder. Then regardless of FolderCreated push File into folder
        // Same for Download and



        public void LoadFiles(string dirstr, bool WithoutClear = false)
        {
            DirectoryInfo topdir = new DirectoryInfo(dirstr);
            DirectoryInfo[] subdirs = topdir.GetDirectories();
            FileInfo[] subfiles = topdir.GetFiles();

            listView_projfolder.ListViewItemSorter = null; // während des Befüllens nicht bei jedem Eintrag sortieren
            if (!WithoutClear) { listView_projfolder.Clear(); }
            tb_folder.Text = dirstr;
            listView_projfolder.Columns.Add("Name", ColumnTitles[0], 240);
            listView_projfolder.Columns.Add("Changed", ColumnTitles[1], 120);
            listView_projfolder.Columns.Add("Size", ColumnTitles[2], 80);
            // Alte ImageLists freigeben UND auf null setzen. Sonst schreibt AddItemToListView
            // in eine bereits disposed ImageList, und die LargeImageList wächst bei jedem Laden weiter.
            ImageList oldSmall = listView_projfolder.SmallImageList;
            ImageList oldLarge = listView_projfolder.LargeImageList;
            listView_projfolder.SmallImageList = null;
            listView_projfolder.LargeImageList = null;
            oldSmall?.Dispose();
            oldLarge?.Dispose();
            int i = 0;
            foreach (DirectoryInfo dir in subdirs)
            {
                ListViewHelper.AddItemToListView(listView_projfolder, dir.FullName, i);
                i++;
            }
            foreach (FileInfo file in subfiles)
            {
                ListViewHelper.AddItemToListView(listView_projfolder, file.FullName, i);
                i++;
            }
            ApplySort();
            listView_projfolder_Resize(null, EventArgs.Empty);
            //ListViewHelper.AddItemToListView(yourListView, "C:\\example\\example.txt");
            //ListViewHelper.AddItemToListView(yourListView, "C:\\example\\exampleFolder");

        }


        private void listView_projfolder_DoubleClick_1(object sender, EventArgs e)
        {
            if (listView_projfolder.SelectedItems.Count == 0) { return; }
            OpenItem(listView_projfolder.SelectedItems[0]);
        }

        // ---------------------------------------------------------------------------------------------
        // Dateiliste: Navigation, Sortierung, Kontextmenü, Tastatur
        // ---------------------------------------------------------------------------------------------

        private const string BackTag = "FileTop";
        private static readonly string[] ColumnTitles = { "Name", "Geändert", "Größe" };
        private readonly FileItemComparer sorter = new FileItemComparer();
        private ToolStripMenuItem miOpen, miExplorer, miRename, miDelete, miNewFolder, miRefresh;

        private void InitFileList()
        {
            listView_projfolder.View = View.Details;
            listView_projfolder.FullRowSelect = true;
            listView_projfolder.LabelEdit = true;

            var menu = new ContextMenuStrip();
            miOpen = new ToolStripMenuItem("Öffnen", null, (s, e) => OpenSelected());
            miExplorer = new ToolStripMenuItem("Im Explorer anzeigen", null, (s, e) => ShowInExplorer());
            miRename = new ToolStripMenuItem("Umbenennen (F2)", null, (s, e) => RenameSelected());
            miDelete = new ToolStripMenuItem("Löschen (Entf)", null, (s, e) => DeleteSelected());
            miNewFolder = new ToolStripMenuItem("Neuer Ordner", null, (s, e) => NewFolder());
            miRefresh = new ToolStripMenuItem("Aktualisieren (F5)", null, (s, e) => RefreshList());
            menu.Items.AddRange(new ToolStripItem[]
            {
                miOpen, miExplorer, new ToolStripSeparator(), miRename, miDelete, new ToolStripSeparator(), miNewFolder, miRefresh
            });
            menu.Opening += (s, e) =>
            {
                bool hasSel = SelectedPaths().Count > 0;
                bool single = SelectedPaths().Count == 1;
                bool folderOk = !string.IsNullOrEmpty(folder) && Directory.Exists(folder);
                miOpen.Enabled = single;
                miExplorer.Enabled = hasSel || folderOk;
                miRename.Enabled = single;
                miDelete.Enabled = hasSel;
                miNewFolder.Enabled = folderOk;
                miRefresh.Enabled = folderOk;
            };
            listView_projfolder.ContextMenuStrip = menu;

            // Kompakte Leiste statt der großen Ansichts-Knöpfe.
            var bar = new ToolStrip { Dock = DockStyle.Top, GripStyle = ToolStripGripStyle.Hidden, RenderMode = ToolStripRenderMode.System };
            var view = new ToolStripDropDownButton("Ansicht") { ToolTipText = "Darstellung der Dateiliste" };
            view.DropDownItems.Add(new ToolStripMenuItem("Details", null, (s, e) => listView_projfolder.View = View.Details));
            view.DropDownItems.Add(new ToolStripMenuItem("Liste", null, (s, e) => listView_projfolder.View = View.List));
            view.DropDownItems.Add(new ToolStripMenuItem("Kleine Symbole", null, (s, e) => listView_projfolder.View = View.SmallIcon));
            view.DropDownItems.Add(new ToolStripMenuItem("Große Symbole", null, (s, e) => listView_projfolder.View = View.LargeIcon));
            view.DropDownItems.Add(new ToolStripMenuItem("Kacheln", null, (s, e) => listView_projfolder.View = View.Tile));
            var openExplorer = new ToolStripButton("Ordner im Explorer öffnen") { ToolTipText = "Aktuellen Ordner im Windows-Explorer öffnen" };
            openExplorer.Click += (s, e) => OpenFolderInExplorer();
            var newFolder = new ToolStripButton("Neuer Ordner");
            newFolder.Click += (s, e) => NewFolder();
            var refresh = new ToolStripButton("Aktualisieren") { ToolTipText = "Liste neu laden (F5)" };
            refresh.Click += (s, e) => RefreshList();
            var change = new ToolStripButton("Ordner ändern…") { ToolTipText = "Anderen Projektordner wählen" };
            change.Click += (s, e) => ChangeProjectFolder();
            bar.Items.AddRange(new ToolStripItem[] { view, new ToolStripSeparator(), openExplorer, newFolder, refresh, new ToolStripSeparator(), change });
            Controls.Add(bar);
            Controls.SetChildIndex(bar, Controls.GetChildIndex(listView_projfolder) + 1); // unter Pfadfeld, über der Liste

            listView_projfolder.KeyDown += listView_projfolder_KeyDown;
            listView_projfolder.ColumnClick += listView_projfolder_ColumnClick;
            listView_projfolder.ItemDrag += listView_projfolder_ItemDrag;
            listView_projfolder.Resize += listView_projfolder_Resize;
            listView_projfolder.BeforeLabelEdit += listView_projfolder_BeforeLabelEdit;
            listView_projfolder.AfterLabelEdit += listView_projfolder_AfterLabelEdit;
        }

        private static bool SamePath(string a, string b)
        {
            if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b)) { return false; }
            try
            {
                return string.Equals(
                    System.IO.Path.TrimEndingDirectorySeparator(System.IO.Path.GetFullPath(a)),
                    System.IO.Path.TrimEndingDirectorySeparator(System.IO.Path.GetFullPath(b)),
                    StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception) { return false; }
        }

        /// <summary>Zeigt den Inhalt eines (Unter-)Ordners; unterhalb des Projektordners mit "Back"-Eintrag.</summary>
        private void ShowFolder(string dir)
        {
            folder = dir;
            listView_projfolder.ListViewItemSorter = null;
            listView_projfolder.Clear();
            if (!SamePath(dir, ResolveFolder(folderprev)))
            {
                ListViewItem back = new ListViewItem();
                back.Tag = BackTag;
                back.Text = "Back";
                listView_projfolder.Items.Add(back);
            }
            try
            {
                LoadFiles(dir, true);
            }
            catch (Exception ex)
            {
                Log.ShowError(ex);
                string root = ResolveFolder(folderprev);
                if (!SamePath(dir, root) && Directory.Exists(root)) { ShowFolder(root); }
            }
        }

        private void RefreshList()
        {
            if (!string.IsNullOrEmpty(folder) && Directory.Exists(folder)) { ShowFolder(folder); }
        }

        private void GoUp()
        {
            if (string.IsNullOrEmpty(folder)) { return; }
            if (SamePath(folder, ResolveFolder(folderprev))) { return; }
            string parent = Directory.GetParent(folder)?.FullName;
            if (parent != null) { ShowFolder(parent); }
        }

        private void OpenItem(ListViewItem item)
        {
            string path = item?.Tag as string;
            if (path == null) { return; }
            if (path == BackTag) { GoUp(); return; }
            if (Directory.Exists(path)) { ShowFolder(path); return; }
            if (File.Exists(path))
            {
                try
                {
                    System.Diagnostics.Process.Start(new ProcessStartInfo { FileName = path, UseShellExecute = true });
                }
                catch (Exception ex)
                {
                    Log.ShowError(ex);
                }
            }
        }

        private void OpenSelected()
        {
            if (listView_projfolder.SelectedItems.Count > 0) { OpenItem(listView_projfolder.SelectedItems[0]); }
        }

        /// <summary>Pfade der markierten Einträge (ohne "Back").</summary>
        private List<string> SelectedPaths()
        {
            var list = new List<string>();
            foreach (ListViewItem item in listView_projfolder.SelectedItems)
            {
                string p = item.Tag as string;
                if (p != null && p != BackTag) { list.Add(p); }
            }
            return list;
        }

        private void listView_projfolder_KeyDown(object sender, KeyEventArgs e)
        {
            switch (e.KeyCode)
            {
                case Keys.Enter: OpenSelected(); e.Handled = true; e.SuppressKeyPress = true; break;
                case Keys.Delete: DeleteSelected(); e.Handled = true; break;
                case Keys.F2: RenameSelected(); e.Handled = true; break;
                case Keys.F5: RefreshList(); e.Handled = true; break;
                case Keys.Back: GoUp(); e.Handled = true; break;
            }
        }

        private void listView_projfolder_ColumnClick(object sender, ColumnClickEventArgs e)
        {
            if (e.Column == sorter.Column) { sorter.Ascending = !sorter.Ascending; }
            else { sorter.Column = e.Column; sorter.Ascending = true; }
            ApplySort();
        }

        private void ApplySort()
        {
            for (int i = 0; i < listView_projfolder.Columns.Count && i < ColumnTitles.Length; i++)
            {
                string arrow = i == sorter.Column ? (sorter.Ascending ? " ▲" : " ▼") : "";
                listView_projfolder.Columns[i].Text = ColumnTitles[i] + arrow;
            }
            // Bewusst von Hand sortiert statt über ListViewItemSorter: unabhängig davon, ob das Steuerelement
            // schon ein Fenster-Handle hat (z.B. auf einem noch nie angezeigten Tab).
            var items = new List<ListViewItem>();
            var selected = new HashSet<ListViewItem>();
            foreach (ListViewItem it in listView_projfolder.Items)
            {
                items.Add(it);
                if (it.Selected) { selected.Add(it); }
            }
            string before = items.Count > 0 ? items[0].Text : "";
            items.Sort((p, q) => sorter.Compare(p, q));
            Log.Info("Dateiliste sortiert: Spalte " + sorter.Column + ", aufsteigend=" + sorter.Ascending
                + ", " + items.Count + " Einträge, erster Eintrag vorher '" + before + "', nachher '" + (items.Count > 0 ? items[0].Text : "") + "'");
            listView_projfolder.BeginUpdate();
            try
            {
                listView_projfolder.Items.Clear();
                listView_projfolder.Items.AddRange(items.ToArray());
                foreach (ListViewItem it in selected) { it.Selected = true; }
            }
            finally
            {
                listView_projfolder.EndUpdate();
            }
        }

        /// <summary>Spalte "Name" füllt die verbleibende Breite aus.</summary>
        private void listView_projfolder_Resize(object sender, EventArgs e)
        {
            ListView lv = listView_projfolder;
            if (lv.View != View.Details || lv.Columns.Count != ColumnTitles.Length) { return; }
            int rest = lv.ClientSize.Width - lv.Columns[1].Width - lv.Columns[2].Width - SystemInformation.VerticalScrollBarWidth;
            lv.Columns[0].Width = Math.Max(120, rest);
        }

        private bool internalDrag; // Ziehen aus der Liste heraus, darf nicht wieder hineinkopiert werden

        /// <summary>Markierte Dateien/Ordner per Drag&Drop in andere Programme ziehen (E-Mail, Explorer, ...).</summary>
        private void listView_projfolder_ItemDrag(object sender, ItemDragEventArgs e)
        {
            List<string> paths = SelectedPaths();
            if (paths.Count == 0) { return; }
            internalDrag = true;
            try
            {
                listView_projfolder.DoDragDrop(new DataObject(DataFormats.FileDrop, paths.ToArray()), DragDropEffects.Copy);
            }
            catch (Exception ex)
            {
                Log.ShowError(ex);
            }
            finally
            {
                internalDrag = false;
            }
        }

        private void OpenFolderInExplorer()
        {
            if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder))
            {
                MessageBox.Show(this, "Es gibt noch keinen Projektordner. Das Hineinziehen von Dateien legt ihn an.", "Ordner öffnen", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            try { Process.Start(new ProcessStartInfo { FileName = folder, UseShellExecute = true }); }
            catch (Exception ex) { Log.ShowError(ex); }
        }

        /// <summary>Anderen Projektordner wählen und in der Datenbank speichern.</summary>
        private void ChangeProjectFolder()
        {
            if (projID == 0) { return; }
            using (var dlg = new FolderBrowserDialog())
            {
                string start = ResolveFolder(folderprev);
                dlg.InitialDirectory = !string.IsNullOrEmpty(start) && Directory.Exists(start) ? start
                    : (Directory.Exists(Settings.Instance.ProjFolder.MainFolder) ? Settings.Instance.ProjFolder.MainFolder : @"C:\");
                dlg.Description = "Projektordner wählen";
                dlg.UseDescriptionForTitle = true;
                if (dlg.ShowDialog(this) != DialogResult.OK) { return; }
                try
                {
                    DbConnParam.DbConn.Instance.DbAddCmd("UPDATE proj SET folder=@folder WHERE projID=@projID");
                    DbConnParam.DbConn.Instance.CmdAddParam("@projID", projID);
                    DbConnParam.DbConn.Instance.CmdAddParam("@folder", dlg.SelectedPath);
                    DbConnParam.DbConn.Instance.DbExecuteNonQuery();
                    folderprev = dlg.SelectedPath;
                    FolderCreated = true;
                    Status.Set("Projektordner gespeichert");
                    ShowFolder(folderprev);
                }
                catch (Exception ex)
                {
                    Log.ShowError(ex);
                }
            }
        }

        private void ShowInExplorer()
        {
            try
            {
                List<string> paths = SelectedPaths();
                if (paths.Count > 0)
                {
                    Process.Start(new ProcessStartInfo("explorer.exe", "/select,\"" + paths[0] + "\"") { UseShellExecute = true });
                }
                else if (!string.IsNullOrEmpty(folder) && Directory.Exists(folder))
                {
                    Process.Start(new ProcessStartInfo { FileName = folder, UseShellExecute = true });
                }
            }
            catch (Exception ex)
            {
                Log.ShowError(ex);
            }
        }

        private void RenameSelected()
        {
            if (listView_projfolder.SelectedItems.Count != 1) { return; }
            ListViewItem item = listView_projfolder.SelectedItems[0];
            if ((item.Tag as string) == BackTag) { return; }
            item.BeginEdit();
        }

        private void listView_projfolder_BeforeLabelEdit(object sender, LabelEditEventArgs e)
        {
            if ((listView_projfolder.Items[e.Item].Tag as string) == BackTag) { e.CancelEdit = true; }
        }

        private void listView_projfolder_AfterLabelEdit(object sender, LabelEditEventArgs e)
        {
            if (e.Label == null) { return; } // abgebrochen
            ListViewItem item = listView_projfolder.Items[e.Item];
            string oldPath = item.Tag as string;
            if (oldPath == null || oldPath == BackTag) { e.CancelEdit = true; return; }

            string newName = e.Label.Trim();
            string oldName = System.IO.Path.GetFileName(oldPath);
            if (newName == oldName) { e.CancelEdit = true; return; }
            if (newName.Length == 0 || newName.IndexOfAny(System.IO.Path.GetInvalidFileNameChars()) >= 0)
            {
                MessageBox.Show(this, "Der Name ist leer oder enthält ungültige Zeichen.", "Umbenennen", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                e.CancelEdit = true;
                return;
            }
            string newPath = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(oldPath), newName);
            bool caseOnly = string.Equals(oldName, newName, StringComparison.OrdinalIgnoreCase);
            if (!caseOnly && (File.Exists(newPath) || Directory.Exists(newPath)))
            {
                MessageBox.Show(this, "Es gibt bereits eine Datei oder einen Ordner mit diesem Namen.", "Umbenennen", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                e.CancelEdit = true;
                return;
            }
            try
            {
                if (Directory.Exists(oldPath)) { Directory.Move(oldPath, newPath); }
                else { File.Move(oldPath, newPath); }
            }
            catch (Exception ex)
            {
                Log.ShowError(ex);
                e.CancelEdit = true;
                return;
            }
            Status.Set("Umbenannt: " + newName);
            BeginInvoke(new Action(RefreshList)); // Liste neu aufbauen (Tag/Vorschaubild passen sonst nicht mehr)
        }

        private void DeleteSelected()
        {
            List<string> paths = SelectedPaths();
            if (paths.Count == 0) { return; }
            string text = paths.Count == 1
                ? "\u201E" + System.IO.Path.GetFileName(paths[0]) + "\u201C wirklich löschen?"
                : paths.Count + " Elemente wirklich löschen?";
            text += "\r\n(Wird in den Papierkorb verschoben, sofern das Laufwerk einen hat.)";
            if (MessageBox.Show(this, text, "Löschen", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) { return; }
            try
            {
                foreach (string p in paths)
                {
                    if (Directory.Exists(p))
                    {
                        Microsoft.VisualBasic.FileIO.FileSystem.DeleteDirectory(p,
                            Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs, Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin);
                    }
                    else if (File.Exists(p))
                    {
                        Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile(p,
                            Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs, Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin);
                    }
                }
                Status.Set(paths.Count == 1 ? "Gelöscht" : paths.Count + " Elemente gelöscht");
            }
            catch (Exception ex)
            {
                Log.ShowError(ex);
            }
            RefreshList();
        }

        private void NewFolder()
        {
            if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder))
            {
                MessageBox.Show(this, "Es gibt noch keinen Projektordner. Das Hineinziehen von Dateien legt ihn an.", "Neuer Ordner", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            string path = System.IO.Path.Combine(folder, "Neuer Ordner");
            for (int n = 2; Directory.Exists(path) || File.Exists(path); n++)
            {
                path = System.IO.Path.Combine(folder, "Neuer Ordner (" + n + ")");
            }
            try { Directory.CreateDirectory(path); }
            catch (Exception ex) { Log.ShowError(ex); return; }

            RefreshList();
            foreach (ListViewItem it in listView_projfolder.Items)
            {
                if (string.Equals(it.Tag as string, path, StringComparison.OrdinalIgnoreCase))
                {
                    it.Selected = true;
                    it.EnsureVisible();
                    it.BeginEdit();
                    break;
                }
            }
        }

        /// <summary>Sortierung: "Back" zuerst, dann Ordner, dann nach Spalte (Name/Datum/Größe).</summary>
        private sealed class FileItemComparer : System.Collections.IComparer
        {
            public int Column;
            public bool Ascending = true;

            public int Compare(object a, object b)
            {
                ListViewItem x = (ListViewItem)a, y = (ListViewItem)b;
                bool backX = (x.Tag as string) == BackTag, backY = (y.Tag as string) == BackTag;
                if (backX || backY) { return backX == backY ? 0 : (backX ? -1 : 1); }

                bool dirX = x.Name == "D", dirY = y.Name == "D";
                if (dirX != dirY) { return dirX ? -1 : 1; }

                int r = 0;
                if (Column == 1) { r = KeyDate(x).CompareTo(KeyDate(y)); }
                else if (Column == 2) { r = KeySize(x).CompareTo(KeySize(y)); }
                if (r == 0) { r = string.Compare(x.Text, y.Text, StringComparison.CurrentCultureIgnoreCase); }
                return Ascending ? r : -r;
            }

            private static DateTime KeyDate(ListViewItem i)
            {
                return i.SubItems.Count > 1 && i.SubItems[1].Tag is DateTime d ? d : DateTime.MinValue;
            }

            private static long KeySize(ListViewItem i)
            {
                return i.SubItems.Count > 2 && i.SubItems[2].Tag is long l ? l : 0L;
            }
        }

        private bool copying; // verhindert ein zweites Drop, solange noch kopiert wird

        /// <summary>Kopiert Dateien/Ordner in den Projektordner (läuft im Hintergrund-Thread, fasst keine Steuerelemente an).</summary>
        private static void CopyDroppedItems(string[] items, string target)
        {
            int n = 0;
            foreach (string file in items)
            {
                n++;
                Status.Set("Kopiere " + n + "/" + items.Length + ": " + System.IO.Path.GetFileName(file.TrimEnd(System.IO.Path.DirectorySeparatorChar)));
                if (File.Exists(file))
                {
                    FileInfo fileInfo = new FileInfo(file);
                    string baseName = fileInfo.Name.Substring(0, fileInfo.Name.Length - fileInfo.Extension.Length);
                    string dest = target + System.IO.Path.DirectorySeparatorChar + fileInfo.Name;
                    int x = 1;
                    while (File.Exists(dest))
                    {
                        dest = target + System.IO.Path.DirectorySeparatorChar + baseName + "(" + x.ToString() + ")" + fileInfo.Extension;
                        x++;
                    }
                    System.IO.File.Copy(file, dest);
                }
                else if (Directory.Exists(file))
                {
                    DirectoryInfo directoryInfo = new DirectoryInfo(file);
                    string dest = target + System.IO.Path.DirectorySeparatorChar + directoryInfo.Name;
                    int x = 1;
                    while (Directory.Exists(dest))
                    {
                        dest = target + System.IO.Path.DirectorySeparatorChar + directoryInfo.Name + "(" + x.ToString() + ")";
                        x++;
                    }
                    CopyDirectory(@file, dest, true);
                }
            }
        }

        private async void Folder_DragDrop(object sender, DragEventArgs e)
        {
            if (copying || internalDrag) { return; }
            // Handle FileDrop data.
            if (e.Data.GetDataPresent(DataFormats.FileDrop, true))
            {
                // Assign the file names to a string array, in 
                // case the user has selected multiple files.
                string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);
                try
                {
                    // Es gibt noch keinen (existierenden) Projektordner: jetzt anlegen und in der DB eintragen.
                    // Geprüft wird der tatsächliche Zustand statt des Flags, damit ein bereits vorhandener Ordner
                    // (auch ein per "Change" gewählter absoluter Pfad) nicht überschrieben wird.
                    if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder))
                    {
                        string newFolder = ResolveFolder(folderprev);
                        if (string.IsNullOrEmpty(newFolder))
                        {
                            throw new InvalidOperationException("Kein Projektordner bekannt.");
                        }
                        Directory.CreateDirectory(newFolder);
                        string sql = "UPDATE proj SET folder=@folder WHERE projID=@projID";
                        DbConnParam.DbConn.Instance.DbAddCmd(sql);
                        DbConnParam.DbConn.Instance.CmdAddParam("@projID", projID);
                        DbConnParam.DbConn.Instance.CmdAddParam("@folder", folderprev);
                        int y = DbConnParam.DbConn.Instance.DbExecuteNonQuery();
                        if (y == 1)
                        {
                            Status.Set("Projektordner gespeichert");
                        }
                        folder = newFolder;
                        FolderCreated = true;
                    }


                    // Kopieren im Hintergrund, damit die Oberfläche bei großen Dateien/Ordnern bedienbar bleibt.
                    string target = folder;
                    copying = true;
                    listView_projfolder.Enabled = false;
                    Cursor = Cursors.WaitCursor;
                    try
                    {
                        await Task.Run(() => CopyDroppedItems(files, target));
                    }
                    finally
                    {
                        copying = false;
                        listView_projfolder.Enabled = true;
                        Cursor = Cursors.Default;
                    }
                    Status.Set("Kopieren abgeschlossen");
                    ShowFolder(folder);
                }
                catch (Exception ex)
                {
                    Log.ShowError(ex);
                    return;
                }
            }
            /*
            // Handle Bitmap data.
            if (e.Data.GetDataPresent(DataFormats.Bitmap))
            {
                try
                {
                    // Create an Image and assign it to the picture variable.
                    this.picture = (Image)e.Data.GetData(DataFormats.Bitmap);
                    // Set the picture location equal to the drop point.
                    this.pictureLocation = this.PointToClient(new Point(e.X, e.Y));
                }
                catch (Exception ex)
                {
                    Log.ShowError(ex);
                    return;
                }
            }
            // Force the form to be redrawn with the image.
            this.Invalidate();*/
        }

        private void Folder_DragEnter(object sender, DragEventArgs e)
        {

            // If the data is a file, display the copy cursor.
            if (internalDrag) { e.Effect = DragDropEffects.None; return; }
            if (e.Data.GetDataPresent(DataFormats.FileDrop, true))
            {
                e.Effect = DragDropEffects.Copy;
            }
            else
            {
                e.Effect = DragDropEffects.None;
            }
        }


        static void CopyDirectory(string sourceDir, string destinationDir, bool recursive)
        {
            // Get information about the source directory
            var dir = new DirectoryInfo(sourceDir);

            // Check if the source directory exists
            if (!dir.Exists)
                throw new DirectoryNotFoundException($"Source directory not found: {dir.FullName}");

            // Cache directories before we start copying
            DirectoryInfo[] dirs = dir.GetDirectories();

            // Create the destination directory
            Directory.CreateDirectory(destinationDir);

            // Get the files in the source directory and copy to the destination directory
            foreach (FileInfo file in dir.GetFiles())
            {
                string targetFilePath = System.IO.Path.Combine(destinationDir, file.Name);
                file.CopyTo(targetFilePath);
            }

            // If recursive and copying subdirectories, recursively call this method
            if (recursive)
            {
                foreach (DirectoryInfo subDir in dirs)
                {
                    string newDestinationDir = System.IO.Path.Combine(destinationDir, subDir.Name);
                    CopyDirectory(subDir.FullName, newDestinationDir, true);
                }
            }
        }
    }


    /*------ ------ ------ HELPER Functions ------ ------ ------*/
    public class ListViewHelper
    {
        /// <summary>
        /// Comment
        /// </summary>
        /// <param name="listView"></param>
        /// <param name="path"></param>
        /// <param name="count"></param>
        public static void AddItemToListView(ListView listView, string path, int count = 0)
        {
            // Thumbnails können fehlschlagen (Shell-Handler, Berechtigungen, defekte Dateien).
            // Der Eintrag soll trotzdem in der Liste erscheinen, nur eben ohne Vorschaubild.
            Bitmap image = SafeGetThumbnail(path, 32, 32);
            Bitmap imageL = SafeGetThumbnail(path, 64, 64);
            Bitmap smallImage = image ?? imageL;
            Bitmap largeImage = imageL ?? image;

            if (listView.SmallImageList is null) { listView.SmallImageList = new ImageList(); }
            if (listView.LargeImageList is null) { listView.LargeImageList = new ImageList(); Size s = new Size(); s.Width = 64; s.Height = 64; listView.LargeImageList.ImageSize = s; }

            //create new Tag
            ListViewItem myItem = new ListViewItem();
            myItem.Tag = path; // or any other object
            myItem.Text = System.IO.Path.GetFileName(path);

            // Bild über den Pfad als Schlüssel zuordnen statt über einen laufenden Index:
            // Der Index verrutscht, sobald ein einzelnes Thumbnail fehlt.
            if (smallImage != null) { listView.SmallImageList.Images.Add(path, smallImage); }
            if (largeImage != null) { listView.LargeImageList.Images.Add(path, largeImage); }
            if (smallImage != null || largeImage != null) { myItem.ImageKey = path; }

            bool isDir = Directory.Exists(path);
            bool isFile = !isDir && File.Exists(path);
            myItem.Name = isDir ? "D" : "F"; // für die Sortierung (Ordner zuerst)

            ///Add SUB-Details for DetailView
            ListViewItem.ListViewSubItem subItem = new ListViewItem.ListViewSubItem(myItem, "Changed");
            subItem.Name = "Changed";
            string date = "";
            DateTime changed = DateTime.MinValue;
            if (isDir) { changed = Directory.GetLastWriteTime(path); }
            else if (isFile) { changed = File.GetLastWriteTime(path); }
            if (isDir || isFile) { date = changed.ToString("g"); }
            subItem.Text = "" + date;
            subItem.Tag = changed; // Sortierschlüssel
            myItem.SubItems.Add(subItem);

            subItem = new ListViewItem.ListViewSubItem(myItem, "FileSize");
            subItem.Name = "FileSize";
            string lenght = "";
            if (isDir) { lenght = new DirectoryInfo(path).FormatBytes(); }
            else if (isFile) { lenght = new FileInfo(path).FormatBytes(); }
            if (lenght == "0 B") { lenght = ""; }
            subItem.Text = "" + lenght;
            subItem.Tag = isFile ? new FileInfo(path).Length : 0L; // Sortierschlüssel
            myItem.SubItems.Add(subItem);

            listView.Items.Add(myItem);
        }

        private static Bitmap SafeGetThumbnail(string path, int width, int height)
        {
            try
            {
                return WindowsThumbnailProvider.GetThumbnail(path, width, height, ThumbnailOptions.BiggerSizeOk);
            }
            catch (Exception)
            {
                return null;
            }
        }
    }




    /*________________________________________________-*/
    /// <summary>
    /// Code by snickers; 2017, Stackoverflow
    /// https://stackoverflow.com/questions/21751747/extract-thumbnail-for-any-file-in-windows/42178963#42178963
    /// </summary>
    [Flags]
    public enum ThumbnailOptions
    {
        None = 0x00,
        BiggerSizeOk = 0x01,
        InMemoryOnly = 0x02,
        IconOnly = 0x04,
        ThumbnailOnly = 0x08,
        InCacheOnly = 0x10
    }

    public class WindowsThumbnailProvider
    {
        private const string IShellItem2Guid = "7E9FB0D3-919F-4307-AB2E-9B1860310C93";

        [DllImport("shell32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        internal static extern int SHCreateItemFromParsingName(
            [MarshalAs(UnmanagedType.LPWStr)] string path,
            // The following parameter is not used - binding context.
            IntPtr pbc,
            ref Guid riid,
            [MarshalAs(UnmanagedType.Interface)] out IShellItem shellItem);

        [DllImport("gdi32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool DeleteObject(IntPtr hObject);

        public static Bitmap GetThumbnail(string fileName, int width, int height, ThumbnailOptions options)
        {
            var hBitmap = GetHBitmap(System.IO.Path.GetFullPath(fileName), width, height, options);

            try
            {
                // return a System.Drawing.Bitmap from the hBitmap
                return GetBitmapFromHBitmap(hBitmap);
            }
            finally
            {
                // delete HBitmap to avoid memory leaks
                DeleteObject(hBitmap);
            }
        }

        public static Bitmap GetBitmapFromHBitmap(IntPtr nativeHBitmap)
        {
            Bitmap bmp = System.Drawing.Image.FromHbitmap(nativeHBitmap);

            if (System.Drawing.Image.GetPixelFormatSize(bmp.PixelFormat) < 32)
                return bmp;

            using (bmp)
                return CreateAlphaBitmap(bmp, PixelFormat.Format32bppArgb);
        }

        public static unsafe Bitmap CreateAlphaBitmap(Bitmap srcBitmap, PixelFormat targetPixelFormat)
        {
            var result = new Bitmap(srcBitmap.Width, srcBitmap.Height, targetPixelFormat);
            var bmpBounds = new System.Drawing.Rectangle(0, 0, srcBitmap.Width, srcBitmap.Height);
            BitmapData srcData = null;
            BitmapData destData = null;
            bool ok = false;

            try
            {
                srcData = srcBitmap.LockBits(bmpBounds, ImageLockMode.ReadOnly, srcBitmap.PixelFormat);
                // Ziel wird nur beschrieben (WriteOnly): kein unnötiges Vorab-Kopieren der leeren Pixel.
                destData = result.LockBits(bmpBounds, ImageLockMode.WriteOnly, targetPixelFormat);

                var srcDataPtr = (byte*)srcData.Scan0;
                var destDataPtr = (byte*)destData.Scan0;
                long rowBytes = 4L * srcData.Width; // beide Formate: 4 Byte pro Pixel

                for (int y = 0; y < srcData.Height; y++)
                {
                    // Stride kann pro Bitmap positiv oder negativ sein, daher jede Zeile einzeln adressieren.
                    Buffer.MemoryCopy(srcDataPtr + (long)srcData.Stride * y, destDataPtr + (long)destData.Stride * y, rowBytes, rowBytes);
                }
                ok = true;
            }
            finally
            {
                if (srcData != null) { srcBitmap.UnlockBits(srcData); }
                if (destData != null) { result.UnlockBits(destData); }
                if (!ok) { result.Dispose(); }
            }

            return result;
        }

        private static IntPtr GetHBitmap(string fileName, int width, int height, ThumbnailOptions options)
        {
            IShellItem nativeShellItem;
            Guid shellItem2Guid = new Guid(IShellItem2Guid);
            int retCode = SHCreateItemFromParsingName(fileName, IntPtr.Zero, ref shellItem2Guid, out nativeShellItem);

            if (retCode != 0)
                throw Marshal.GetExceptionForHR(retCode);

            NativeSize nativeSize = new NativeSize();
            nativeSize.Width = width;
            nativeSize.Height = height;

            IntPtr hBitmap;
            HResult hr = ((IShellItemImageFactory)nativeShellItem).GetImage(nativeSize, options, out hBitmap);

            Marshal.ReleaseComObject(nativeShellItem);

            if (hr == HResult.Ok) return hBitmap;

            throw Marshal.GetExceptionForHR((int)hr);
        }

        [ComImport]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        [Guid("43826d1e-e718-42ee-bc55-a1e261c37bfe")]
        internal interface IShellItem
        {
            void BindToHandler(IntPtr pbc,
                [MarshalAs(UnmanagedType.LPStruct)] Guid bhid,
                [MarshalAs(UnmanagedType.LPStruct)] Guid riid,
                out IntPtr ppv);

            void GetParent(out IShellItem ppsi);
            void GetDisplayName(SIGDN sigdnName, out IntPtr ppszName);
            void GetAttributes(uint sfgaoMask, out uint psfgaoAttribs);
            void Compare(IShellItem psi, uint hint, out int piOrder);
        }

        internal enum SIGDN : uint
        {
            NORMALDISPLAY = 0,
            PARENTRELATIVEPARSING = 0x80018001,
            PARENTRELATIVEFORADDRESSBAR = 0x8001c001,
            DESKTOPABSOLUTEPARSING = 0x80028000,
            PARENTRELATIVEEDITING = 0x80031001,
            DESKTOPABSOLUTEEDITING = 0x8004c000,
            FILESYSPATH = 0x80058000,
            URL = 0x80068000
        }

        internal enum HResult
        {
            Ok = 0x0000,
            False = 0x0001,
            InvalidArguments = unchecked((int)0x80070057),
            OutOfMemory = unchecked((int)0x8007000E),
            NoInterface = unchecked((int)0x80004002),
            Fail = unchecked((int)0x80004005),
            ElementNotFound = unchecked((int)0x80070490),
            TypeElementNotFound = unchecked((int)0x8002802B),
            NoObject = unchecked((int)0x800401E5),
            Win32ErrorCanceled = 1223,
            Canceled = unchecked((int)0x800704C7),
            ResourceInUse = unchecked((int)0x800700AA),
            AccessDenied = unchecked((int)0x80030005)
        }

        [ComImport]
        [Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        internal interface IShellItemImageFactory
        {
            [PreserveSig]
            HResult GetImage(
                [In, MarshalAs(UnmanagedType.Struct)] NativeSize size,
                [In] ThumbnailOptions flags,
                [Out] out IntPtr phbm);
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct NativeSize
        {
            private int width;
            private int height;

            public int Width
            {
                set { width = value; }
            }

            public int Height
            {
                set { height = value; }
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct RGBQUAD
        {
            public byte rgbBlue;
            public byte rgbGreen;
            public byte rgbRed;
            public byte rgbReserved;
        }
    }
}
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SQLite;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Forms;
using DbConn = mySQL_Projektverwaltung.DbConnParam.DbConn;


namespace mySQL_Projektverwaltung
{
    public partial class ProjAuswahl : Form
    {
        public event EventHandler<TreeNodeClickedEventArgs> TreeNodeClicked;

        DataTable dt = new DataTable();


        public ProjAuswahl()
        {
            InitializeComponent();
            WindowPlacement.Restore(this, Settings.Instance.ProjAuswahlWindow);
            AppEvents.ProjectListChanged += OnProjectListChanged;
            treeView1.AfterExpand += (s, e) => FitWidthToContent();
            treeView1.AfterCollapse += (s, e) => FitWidthToContent();
            FormClosed += (s, e) =>
            {
                AppEvents.ProjectListChanged -= OnProjectListChanged;
                WindowPlacement.Capture(this, Settings.Instance.ProjAuswahlWindow);
            };
        }

        private void OnProjectListChanged()
        {
            if (IsDisposed) { return; }
            UpdateSurface();
        }

        public void UpdateSurface()
        {
            treeView1.Nodes.Clear();
            ProjAuswahl_Load(this, new EventArgs());
        }

        protected virtual void OnTreeNodeClicked(TreeNodeClickedEventArgs e)
        {
            TreeNodeClicked?.Invoke(this, e);
        }
        // Methode zum Verarbeiten des Klicks auf den Knoten im TreeView
        private void treeView1_NodeMouseClick(object sender, TreeNodeMouseClickEventArgs e)
        {
            // Löse das Ereignis aus und sende den angeklickten Knoten zurück
            OnTreeNodeClicked(new TreeNodeClickedEventArgs(e.Node));
        }
        private void treeView1_AfterSelect(object sender, TreeViewEventArgs e)
        {

        }

        private void ProjAuswahl_Load(object sender, EventArgs e)
        {
            try
            {
                String sql = "SELECT * FROM proj ORDER BY projID DESC"; //WHERE projID=" + projID;
                DbConn.Instance.DbAddCmd(sql);
                dt = DbConn.Instance.DbGetDataTable();
                PopulateTreeView(treeView1 as TreeView, dt);
            }
            catch (Exception ex)
            {
                Log.ShowError(ex);
            }
        }

        private void PopulateTreeView(TreeView treeView, DataTable dataTable)
        {
            // Datensätze nach Jahr sortieren
            DataView dataView = dataTable.DefaultView;
            dataView.Sort = "date DESC";

            foreach (DataRowView rowView in dataView)
            {
                DataRow row = rowView.Row;
                DateTime date = Convert.ToDateTime(row["date"]);
                int year = date.Year;

                TreeNode yearNode = FindOrCreateNode(treeView.Nodes, year.ToString(), year.ToString(), null);

                int projId = Convert.ToInt32(row["ProjID"]);
                string projectName = row["desc_short"].ToString();
                ProjectStatus projectStatus = ProjectStatusInfo.FromDb(row["completed"]);

                TreeNode projectNode = new TreeNode(projectName);
                projectNode.Tag = projId;
                switch (projectStatus)
                {
                    case ProjectStatus.Completed: projectNode.ForeColor = Color.Green; break;
                    case ProjectStatus.Paused: projectNode.ForeColor = Color.DarkOrange; break;
                    default: projectNode.ForeColor = Color.Red; break;
                }

                yearNode.Nodes.Add(projectNode);
            }
            if (treeView.Nodes.Count > 0) { treeView.Nodes[0].Expand(); }
            FitWidthToContent();
        }

        /// <summary>
        /// Stellt die Fensterbreite auf den längsten sichtbaren Eintrag ein (die Breite ist nicht frei verstellbar,
        /// sondern folgt dem Inhalt). Obergrenze: 60 % der Arbeitsfläche des Bildschirms.
        /// </summary>
        private void FitWidthToContent()
        {
            if (IsDisposed) { return; }
            int widest = 0;
            Font defaultFont = treeView1.Font;
            void Visit(TreeNodeCollection nodes)
            {
                foreach (TreeNode node in nodes)
                {
                    Font f = node.NodeFont ?? defaultFont;
                    int w = TextRenderer.MeasureText(node.Text ?? "", f, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding).Width
                            + (node.Level + 1) * treeView1.Indent;
                    if (w > widest) { widest = w; }
                    if (node.IsExpanded) { Visit(node.Nodes); }
                }
            }
            Visit(treeView1.Nodes);

            // Rand der Liste, Scrollbalken und etwas Luft rechts vom Text.
            int clientWidth = widest + SystemInformation.VerticalScrollBarWidth + 16 + treeView1.Left * 2;
            int formWidth = clientWidth + (Width - ClientSize.Width);
            int cap = (int)(Screen.FromControl(this).WorkingArea.Width * 0.6);
            formWidth = Math.Max(180, Math.Min(formWidth, cap));

            // Reihenfolge, damit Minimum nie größer als Maximum wird.
            int minH = MinimumSize.Height, maxH = MaximumSize.Height;
            MinimumSize = new Size(0, minH);
            MaximumSize = new Size(formWidth, maxH);
            MinimumSize = new Size(formWidth, minH);
            if (Width != formWidth) { Width = formWidth; }
        }

        private TreeNode FindOrCreateNode(TreeNodeCollection nodes, string key, string text, object tag)
        {
            foreach (TreeNode node in nodes)
            {
                if (node.Name == key)
                    return node;
            }

            TreeNode newNode = new TreeNode(text);
            newNode.Name = key;
            newNode.Tag = tag;
            nodes.Add(newNode);
            return newNode;
        }

        private void treeView1_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Right)
            {
                // Prüfe, ob ein Knoten ausgewählt ist
                if (treeView1.SelectedNode != null)
                {
                    // Erzeuge das gleiche Ereignis wie bei einem Mausklick
                    OnTreeNodeClicked(new TreeNodeClickedEventArgs(treeView1.SelectedNode));
                }
                 treeView1.Focus();
            }
        }
    }
}


    public class TreeNodeClickedEventArgs : EventArgs
    {
        public TreeNode ClickedNode { get; }

        public TreeNodeClickedEventArgs(TreeNode clickedNode)
        {
            ClickedNode = clickedNode;
        }
    }


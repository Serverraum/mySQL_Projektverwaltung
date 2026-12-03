namespace mySQL_Projektverwaltung
{
    partial class Main
    {
        /// <summary>
        /// Erforderliche Designervariable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Verwendete Ressourcen bereinigen.
        /// </summary>
        /// <param name="disposing">True, wenn verwaltete Ressourcen gelöscht werden sollen; andernfalls False.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Vom Windows Form-Designer generierter Code

        /// <summary>
        /// Erforderliche Methode für die Designerunterstützung.
        /// Der Inhalt der Methode darf nicht mit dem Code-Editor geändert werden.
        /// Project_MainControl (this)
        /// Project_DetailsControl (this)
        /// </summary>
        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(Main));
            tabControl1 = new System.Windows.Forms.TabControl();
            Projekt = new System.Windows.Forms.TabPage();
            splitContainer_horiz_left = new System.Windows.Forms.SplitContainer();
            tableLayoutPanel2 = new System.Windows.Forms.TableLayoutPanel();
            button4 = new System.Windows.Forms.Button();
            project_PrintControl1 = new Project_PrintControl();
            label10 = new System.Windows.Forms.Label();
            project_MainControl1 = new Tab_Project.Project_MainControl();
            splitContainer_horiz_right = new System.Windows.Forms.SplitContainer();
            splitContainer_mid_horiz = new System.Windows.Forms.SplitContainer();
            project_DetailsControl1 = new Tab_Project.Project_DetailsControl();
            project_FolderControl1 = new Tab_Project.Project_FolderControl();
            splitContainer_right_vert = new System.Windows.Forms.SplitContainer();
            pictureList1 = new PictureList();
            project_TimeControl1 = new Project_TimeControl();
            flowLayoutPanel1 = new System.Windows.Forms.FlowLayoutPanel();
            project_NewControl1 = new Tab_Project.Project_NewControl();
            Übersicht = new System.Windows.Forms.TabPage();
            uebersicht_Control1 = new Tab_Übersicht.Uebersicht_MainControl();
            Search = new System.Windows.Forms.TabPage();
            searchControl11 = new Tab_Search.SearchControl1();
            Settings = new System.Windows.Forms.TabPage();
            tabControl2 = new System.Windows.Forms.TabControl();
            tabPage4 = new System.Windows.Forms.TabPage();
            settingsControl1 = new SettingsControl();
            tabPage5 = new System.Windows.Forms.TabPage();
            settingsControl_Folder1 = new SettingsControl_Folder();
            Settings2 = new System.Windows.Forms.TabPage();
            changelsag1 = new Tab_LS_AG.LSAG_Control();
            notifyIcon1 = new System.Windows.Forms.NotifyIcon(components);
            tabControl1.SuspendLayout();
            Projekt.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)splitContainer_horiz_left).BeginInit();
            splitContainer_horiz_left.Panel1.SuspendLayout();
            splitContainer_horiz_left.Panel2.SuspendLayout();
            splitContainer_horiz_left.SuspendLayout();
            tableLayoutPanel2.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)splitContainer_horiz_right).BeginInit();
            splitContainer_horiz_right.Panel1.SuspendLayout();
            splitContainer_horiz_right.Panel2.SuspendLayout();
            splitContainer_horiz_right.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)splitContainer_mid_horiz).BeginInit();
            splitContainer_mid_horiz.Panel1.SuspendLayout();
            splitContainer_mid_horiz.Panel2.SuspendLayout();
            splitContainer_mid_horiz.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)splitContainer_right_vert).BeginInit();
            splitContainer_right_vert.Panel1.SuspendLayout();
            splitContainer_right_vert.Panel2.SuspendLayout();
            splitContainer_right_vert.SuspendLayout();
            flowLayoutPanel1.SuspendLayout();
            Übersicht.SuspendLayout();
            Search.SuspendLayout();
            Settings.SuspendLayout();
            tabControl2.SuspendLayout();
            tabPage4.SuspendLayout();
            tabPage5.SuspendLayout();
            Settings2.SuspendLayout();
            SuspendLayout();
            // 
            // tabControl1
            // 
            tabControl1.Appearance = System.Windows.Forms.TabAppearance.FlatButtons;
            tabControl1.Controls.Add(Projekt);
            tabControl1.Controls.Add(Übersicht);
            tabControl1.Controls.Add(Search);
            tabControl1.Controls.Add(Settings);
            tabControl1.Controls.Add(Settings2);
            tabControl1.Dock = System.Windows.Forms.DockStyle.Fill;
            tabControl1.Location = new System.Drawing.Point(0, 0);
            tabControl1.Margin = new System.Windows.Forms.Padding(2);
            tabControl1.Name = "tabControl1";
            tabControl1.SelectedIndex = 0;
            tabControl1.ShowToolTips = true;
            tabControl1.Size = new System.Drawing.Size(1024, 583);
            tabControl1.TabIndex = 8;
            tabControl1.SelectedIndexChanged += tabControl1_TabIndexChanged;
            tabControl1.TabIndexChanged += tabControl1_TabIndexChanged;
            tabControl1.TabStopChanged += tabControl1_TabIndexChanged;
            tabControl1.Click += Main_Load;
            // 
            // Projekt
            // 
            Projekt.AutoScroll = true;
            Projekt.Controls.Add(splitContainer_horiz_left);
            Projekt.Controls.Add(flowLayoutPanel1);
            Projekt.Location = new System.Drawing.Point(4, 27);
            Projekt.Margin = new System.Windows.Forms.Padding(2);
            Projekt.Name = "Projekt";
            Projekt.Padding = new System.Windows.Forms.Padding(2);
            Projekt.Size = new System.Drawing.Size(1016, 552);
            Projekt.TabIndex = 0;
            Projekt.Text = "Auftrag/Projekt";
            Projekt.UseVisualStyleBackColor = true;
            // 
            // splitContainer_horiz_left
            // 
            splitContainer_horiz_left.Dock = System.Windows.Forms.DockStyle.Fill;
            splitContainer_horiz_left.FixedPanel = System.Windows.Forms.FixedPanel.Panel1;
            splitContainer_horiz_left.IsSplitterFixed = true;
            splitContainer_horiz_left.Location = new System.Drawing.Point(2, 33);
            splitContainer_horiz_left.Name = "splitContainer_horiz_left";
            // 
            // splitContainer_horiz_left.Panel1
            // 
            splitContainer_horiz_left.Panel1.Controls.Add(tableLayoutPanel2);
            splitContainer_horiz_left.Panel1.RightToLeft = System.Windows.Forms.RightToLeft.No;
            splitContainer_horiz_left.Panel1MinSize = 200;
            // 
            // splitContainer_horiz_left.Panel2
            // 
            splitContainer_horiz_left.Panel2.Controls.Add(splitContainer_horiz_right);
            splitContainer_horiz_left.Panel2.RightToLeft = System.Windows.Forms.RightToLeft.No;
            splitContainer_horiz_left.Panel2MinSize = 100;
            splitContainer_horiz_left.RightToLeft = System.Windows.Forms.RightToLeft.No;
            splitContainer_horiz_left.Size = new System.Drawing.Size(1012, 517);
            splitContainer_horiz_left.SplitterDistance = 200;
            splitContainer_horiz_left.TabIndex = 24;
            // 
            // tableLayoutPanel2
            // 
            tableLayoutPanel2.AutoScroll = true;
            tableLayoutPanel2.AutoSize = true;
            tableLayoutPanel2.ColumnCount = 2;
            tableLayoutPanel2.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 49.99999F));
            tableLayoutPanel2.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50.0000076F));
            tableLayoutPanel2.Controls.Add(button4, 1, 0);
            tableLayoutPanel2.Controls.Add(project_PrintControl1, 1, 1);
            tableLayoutPanel2.Controls.Add(label10, 0, 0);
            tableLayoutPanel2.Controls.Add(project_MainControl1, 0, 2);
            tableLayoutPanel2.Dock = System.Windows.Forms.DockStyle.Fill;
            tableLayoutPanel2.Location = new System.Drawing.Point(0, 0);
            tableLayoutPanel2.Name = "tableLayoutPanel2";
            tableLayoutPanel2.RowCount = 3;
            tableLayoutPanel2.RowStyles.Add(new System.Windows.Forms.RowStyle());
            tableLayoutPanel2.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 30F));
            tableLayoutPanel2.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 300F));
            tableLayoutPanel2.Size = new System.Drawing.Size(200, 517);
            tableLayoutPanel2.TabIndex = 21;
            // 
            // button4
            // 
            button4.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            button4.AutoSize = true;
            button4.Location = new System.Drawing.Point(101, 2);
            button4.Margin = new System.Windows.Forms.Padding(2);
            button4.Name = "button4";
            button4.Size = new System.Drawing.Size(97, 25);
            button4.TabIndex = 19;
            button4.Text = "Proj.-Wahl";
            button4.UseVisualStyleBackColor = true;
            button4.Click += button4_Click;
            // 
            // project_PrintControl1
            // 
            project_PrintControl1.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            project_PrintControl1.AutoSize = true;
            project_PrintControl1.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            project_PrintControl1.Location = new System.Drawing.Point(102, 32);
            project_PrintControl1.Name = "project_PrintControl1";
            project_PrintControl1.Size = new System.Drawing.Size(95, 24);
            project_PrintControl1.TabIndex = 21;
            // 
            // label10
            // 
            label10.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            label10.AutoSize = true;
            label10.Location = new System.Drawing.Point(2, 7);
            label10.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
            label10.Name = "label10";
            label10.Size = new System.Drawing.Size(95, 15);
            label10.TabIndex = 19;
            label10.Text = "ProjID(Vorläufig)";
            // 
            // project_MainControl1
            // 
            project_MainControl1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            tableLayoutPanel2.SetColumnSpan(project_MainControl1, 2);
            project_MainControl1.Location = new System.Drawing.Point(3, 62);
            project_MainControl1.MinimumSize = new System.Drawing.Size(150, 440);
            project_MainControl1.Name = "project_MainControl1";
            project_MainControl1.Size = new System.Drawing.Size(194, 452);
            project_MainControl1.TabIndex = 22;
            // 
            // splitContainer_horiz_right
            // 
            splitContainer_horiz_right.Dock = System.Windows.Forms.DockStyle.Fill;
            splitContainer_horiz_right.Location = new System.Drawing.Point(0, 0);
            splitContainer_horiz_right.Name = "splitContainer_horiz_right";
            // 
            // splitContainer_horiz_right.Panel1
            // 
            splitContainer_horiz_right.Panel1.Controls.Add(splitContainer_mid_horiz);
            splitContainer_horiz_right.Panel1.RightToLeft = System.Windows.Forms.RightToLeft.No;
            splitContainer_horiz_right.Panel1MinSize = 100;
            // 
            // splitContainer_horiz_right.Panel2
            // 
            splitContainer_horiz_right.Panel2.Controls.Add(splitContainer_right_vert);
            splitContainer_horiz_right.Panel2.RightToLeft = System.Windows.Forms.RightToLeft.No;
            splitContainer_horiz_right.Panel2MinSize = 150;
            splitContainer_horiz_right.Size = new System.Drawing.Size(808, 517);
            splitContainer_horiz_right.SplitterDistance = 467;
            splitContainer_horiz_right.TabIndex = 0;
            // 
            // splitContainer_mid_horiz
            // 
            splitContainer_mid_horiz.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            splitContainer_mid_horiz.Dock = System.Windows.Forms.DockStyle.Fill;
            splitContainer_mid_horiz.Location = new System.Drawing.Point(0, 0);
            splitContainer_mid_horiz.Name = "splitContainer_mid_horiz";
            splitContainer_mid_horiz.Orientation = System.Windows.Forms.Orientation.Horizontal;
            // 
            // splitContainer_mid_horiz.Panel1
            // 
            splitContainer_mid_horiz.Panel1.Controls.Add(project_DetailsControl1);
            splitContainer_mid_horiz.Panel1.RightToLeft = System.Windows.Forms.RightToLeft.No;
            splitContainer_mid_horiz.Panel1MinSize = 100;
            // 
            // splitContainer_mid_horiz.Panel2
            // 
            splitContainer_mid_horiz.Panel2.Controls.Add(project_FolderControl1);
            splitContainer_mid_horiz.Panel2.RightToLeft = System.Windows.Forms.RightToLeft.No;
            splitContainer_mid_horiz.Panel2MinSize = 100;
            splitContainer_mid_horiz.Size = new System.Drawing.Size(467, 517);
            splitContainer_mid_horiz.SplitterDistance = 150;
            splitContainer_mid_horiz.TabIndex = 0;
            // 
            // project_DetailsControl1
            // 
            project_DetailsControl1.Dock = System.Windows.Forms.DockStyle.Fill;
            project_DetailsControl1.Enabled = false;
            project_DetailsControl1.Location = new System.Drawing.Point(0, 0);
            project_DetailsControl1.Name = "project_DetailsControl1";
            project_DetailsControl1.Padding = new System.Windows.Forms.Padding(5);
            project_DetailsControl1.Size = new System.Drawing.Size(465, 148);
            project_DetailsControl1.TabIndex = 0;
            // 
            // project_FolderControl1
            // 
            project_FolderControl1.Dock = System.Windows.Forms.DockStyle.Fill;
            project_FolderControl1.Location = new System.Drawing.Point(0, 0);
            project_FolderControl1.Name = "project_FolderControl1";
            project_FolderControl1.Size = new System.Drawing.Size(465, 361);
            project_FolderControl1.TabIndex = 0;
            // 
            // splitContainer_right_vert
            // 
            splitContainer_right_vert.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            splitContainer_right_vert.Dock = System.Windows.Forms.DockStyle.Fill;
            splitContainer_right_vert.Location = new System.Drawing.Point(0, 0);
            splitContainer_right_vert.Name = "splitContainer_right_vert";
            splitContainer_right_vert.Orientation = System.Windows.Forms.Orientation.Horizontal;
            // 
            // splitContainer_right_vert.Panel1
            // 
            splitContainer_right_vert.Panel1.Controls.Add(pictureList1);
            splitContainer_right_vert.Panel1.RightToLeft = System.Windows.Forms.RightToLeft.No;
            splitContainer_right_vert.Panel1MinSize = 100;
            // 
            // splitContainer_right_vert.Panel2
            // 
            splitContainer_right_vert.Panel2.Controls.Add(project_TimeControl1);
            splitContainer_right_vert.Panel2.RightToLeft = System.Windows.Forms.RightToLeft.No;
            splitContainer_right_vert.Panel2MinSize = 50;
            splitContainer_right_vert.Size = new System.Drawing.Size(337, 517);
            splitContainer_right_vert.SplitterDistance = 109;
            splitContainer_right_vert.TabIndex = 0;
            // 
            // pictureList1
            // 
            pictureList1.AutoSize = true;
            pictureList1.Dock = System.Windows.Forms.DockStyle.Fill;
            pictureList1.Enabled = false;
            pictureList1.Location = new System.Drawing.Point(0, 0);
            pictureList1.Margin = new System.Windows.Forms.Padding(4, 3, 4, 3);
            pictureList1.MinimumSize = new System.Drawing.Size(152, 58);
            pictureList1.Name = "pictureList1";
            pictureList1.Size = new System.Drawing.Size(335, 107);
            pictureList1.TabIndex = 21;
            // 
            // project_TimeControl1
            // 
            project_TimeControl1.AutoSize = true;
            project_TimeControl1.Dock = System.Windows.Forms.DockStyle.Fill;
            project_TimeControl1.Location = new System.Drawing.Point(0, 0);
            project_TimeControl1.Name = "project_TimeControl1";
            project_TimeControl1.Size = new System.Drawing.Size(335, 402);
            project_TimeControl1.TabIndex = 19;
            // 
            // flowLayoutPanel1
            // 
            flowLayoutPanel1.AutoSize = true;
            flowLayoutPanel1.Controls.Add(project_NewControl1);
            flowLayoutPanel1.Dock = System.Windows.Forms.DockStyle.Top;
            flowLayoutPanel1.Location = new System.Drawing.Point(2, 2);
            flowLayoutPanel1.Name = "flowLayoutPanel1";
            flowLayoutPanel1.Size = new System.Drawing.Size(1012, 31);
            flowLayoutPanel1.TabIndex = 22;
            // 
            // project_NewControl1
            // 
            project_NewControl1.AutoSize = true;
            project_NewControl1.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            project_NewControl1.Location = new System.Drawing.Point(3, 3);
            project_NewControl1.Name = "project_NewControl1";
            project_NewControl1.Size = new System.Drawing.Size(90, 25);
            project_NewControl1.TabIndex = 1;
            // 
            // Übersicht
            // 
            Übersicht.Controls.Add(uebersicht_Control1);
            Übersicht.Location = new System.Drawing.Point(4, 27);
            Übersicht.Margin = new System.Windows.Forms.Padding(2);
            Übersicht.Name = "Übersicht";
            Übersicht.Padding = new System.Windows.Forms.Padding(2);
            Übersicht.Size = new System.Drawing.Size(1016, 552);
            Übersicht.TabIndex = 1;
            Übersicht.Text = "Übersicht";
            Übersicht.UseVisualStyleBackColor = true;
            // 
            // uebersicht_Control1
            // 
            uebersicht_Control1.Dock = System.Windows.Forms.DockStyle.Fill;
            uebersicht_Control1.Location = new System.Drawing.Point(2, 2);
            uebersicht_Control1.Name = "uebersicht_Control1";
            uebersicht_Control1.Size = new System.Drawing.Size(1012, 548);
            uebersicht_Control1.TabIndex = 10;
            // 
            // Search
            // 
            Search.Controls.Add(searchControl11);
            Search.Location = new System.Drawing.Point(4, 27);
            Search.Name = "Search";
            Search.Padding = new System.Windows.Forms.Padding(3);
            Search.Size = new System.Drawing.Size(1016, 552);
            Search.TabIndex = 3;
            Search.Text = "Suche";
            Search.UseVisualStyleBackColor = true;
            // 
            // searchControl11
            // 
            searchControl11.Dock = System.Windows.Forms.DockStyle.Fill;
            searchControl11.Location = new System.Drawing.Point(3, 3);
            searchControl11.Name = "searchControl11";
            searchControl11.Size = new System.Drawing.Size(1010, 546);
            searchControl11.TabIndex = 0;
            // 
            // Settings
            // 
            Settings.Controls.Add(tabControl2);
            Settings.Location = new System.Drawing.Point(4, 27);
            Settings.Margin = new System.Windows.Forms.Padding(2);
            Settings.Name = "Settings";
            Settings.Size = new System.Drawing.Size(192, 69);
            Settings.TabIndex = 2;
            Settings.Tag = "dbConn";
            Settings.Text = "Einstellungen";
            Settings.UseVisualStyleBackColor = true;
            // 
            // tabControl2
            // 
            tabControl2.Controls.Add(tabPage4);
            tabControl2.Controls.Add(tabPage5);
            tabControl2.Dock = System.Windows.Forms.DockStyle.Fill;
            tabControl2.Location = new System.Drawing.Point(0, 0);
            tabControl2.Name = "tabControl2";
            tabControl2.SelectedIndex = 0;
            tabControl2.Size = new System.Drawing.Size(192, 69);
            tabControl2.TabIndex = 10;
            // 
            // tabPage4
            // 
            tabPage4.Controls.Add(settingsControl1);
            tabPage4.Location = new System.Drawing.Point(4, 24);
            tabPage4.Name = "tabPage4";
            tabPage4.Padding = new System.Windows.Forms.Padding(3);
            tabPage4.Size = new System.Drawing.Size(184, 41);
            tabPage4.TabIndex = 0;
            tabPage4.Text = "Datenbank";
            tabPage4.UseVisualStyleBackColor = true;
            // 
            // settingsControl1
            // 
            settingsControl1.BorderStyle = System.Windows.Forms.BorderStyle.Fixed3D;
            settingsControl1.Dock = System.Windows.Forms.DockStyle.Fill;
            settingsControl1.Location = new System.Drawing.Point(3, 3);
            settingsControl1.Margin = new System.Windows.Forms.Padding(5, 3, 5, 3);
            settingsControl1.MinimumSize = new System.Drawing.Size(259, 316);
            settingsControl1.Name = "settingsControl1";
            settingsControl1.Size = new System.Drawing.Size(259, 316);
            settingsControl1.TabIndex = 3;
            // 
            // tabPage5
            // 
            tabPage5.Controls.Add(settingsControl_Folder1);
            tabPage5.Location = new System.Drawing.Point(4, 24);
            tabPage5.Name = "tabPage5";
            tabPage5.Padding = new System.Windows.Forms.Padding(3);
            tabPage5.Size = new System.Drawing.Size(192, 72);
            tabPage5.TabIndex = 1;
            tabPage5.Text = "Gruppen";
            tabPage5.UseVisualStyleBackColor = true;
            // 
            // settingsControl_Folder1
            // 
            settingsControl_Folder1.AutoSize = true;
            settingsControl_Folder1.Dock = System.Windows.Forms.DockStyle.Fill;
            settingsControl_Folder1.Location = new System.Drawing.Point(3, 3);
            settingsControl_Folder1.Name = "settingsControl_Folder1";
            settingsControl_Folder1.Size = new System.Drawing.Size(186, 66);
            settingsControl_Folder1.TabIndex = 0;
            // 
            // Settings2
            // 
            Settings2.Controls.Add(changelsag1);
            Settings2.Location = new System.Drawing.Point(4, 27);
            Settings2.Name = "Settings2";
            Settings2.Size = new System.Drawing.Size(192, 69);
            Settings2.TabIndex = 4;
            Settings2.Text = "LS / AG";
            Settings2.UseVisualStyleBackColor = true;
            // 
            // changelsag1
            // 
            changelsag1.Dock = System.Windows.Forms.DockStyle.Fill;
            changelsag1.Location = new System.Drawing.Point(0, 0);
            changelsag1.Name = "changelsag1";
            changelsag1.Size = new System.Drawing.Size(192, 69);
            changelsag1.TabIndex = 0;
            // 
            // notifyIcon1
            // 
            notifyIcon1.Text = "notifyIcon1";
            notifyIcon1.Visible = true;
            // 
            // Main
            // 
            AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            AutoSize = true;
            ClientSize = new System.Drawing.Size(1024, 583);
            Controls.Add(tabControl1);
            Icon = (System.Drawing.Icon)resources.GetObject("$this.Icon");
            Margin = new System.Windows.Forms.Padding(2);
            MinimumSize = new System.Drawing.Size(231, 107);
            Name = "Main";
            Text = "Projektverwaltung";
            FormClosed += Main_FormClosed;
            Load += Main_Load;
            tabControl1.ResumeLayout(false);
            Projekt.ResumeLayout(false);
            Projekt.PerformLayout();
            splitContainer_horiz_left.Panel1.ResumeLayout(false);
            splitContainer_horiz_left.Panel1.PerformLayout();
            splitContainer_horiz_left.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)splitContainer_horiz_left).EndInit();
            splitContainer_horiz_left.ResumeLayout(false);
            tableLayoutPanel2.ResumeLayout(false);
            tableLayoutPanel2.PerformLayout();
            splitContainer_horiz_right.Panel1.ResumeLayout(false);
            splitContainer_horiz_right.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)splitContainer_horiz_right).EndInit();
            splitContainer_horiz_right.ResumeLayout(false);
            splitContainer_mid_horiz.Panel1.ResumeLayout(false);
            splitContainer_mid_horiz.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)splitContainer_mid_horiz).EndInit();
            splitContainer_mid_horiz.ResumeLayout(false);
            splitContainer_right_vert.Panel1.ResumeLayout(false);
            splitContainer_right_vert.Panel1.PerformLayout();
            splitContainer_right_vert.Panel2.ResumeLayout(false);
            splitContainer_right_vert.Panel2.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)splitContainer_right_vert).EndInit();
            splitContainer_right_vert.ResumeLayout(false);
            flowLayoutPanel1.ResumeLayout(false);
            flowLayoutPanel1.PerformLayout();
            Übersicht.ResumeLayout(false);
            Search.ResumeLayout(false);
            Settings.ResumeLayout(false);
            tabControl2.ResumeLayout(false);
            tabPage4.ResumeLayout(false);
            tabPage5.ResumeLayout(false);
            tabPage5.PerformLayout();
            Settings2.ResumeLayout(false);
            ResumeLayout(false);
        }

        #endregion
        private System.Windows.Forms.TabControl tabControl1;
        private System.Windows.Forms.TabPage Projekt;
        private System.Windows.Forms.TabPage Übersicht;
        private System.Windows.Forms.Label label10;
        private System.Windows.Forms.Button button4;
        private SettingsControl settingsControl1;
        private System.Windows.Forms.TabPage Settings;
        private Project_TimeControl project_TimeControl1;
        private System.Windows.Forms.TableLayoutPanel tableLayoutPanel2;
        private mySQL_Projektverwaltung.PictureList pictureList1;
        private System.Windows.Forms.SplitContainer splitContainer_horiz_left;
        private System.Windows.Forms.SplitContainer splitContainer_horiz_right;
        private System.Windows.Forms.SplitContainer splitContainer_mid_horiz;
        private System.Windows.Forms.SplitContainer splitContainer_right_vert;
        private Tab_Project.Project_FolderControl project_FolderControl1;
        internal Tab_Project.Project_DetailsControl project_DetailsControl1;
        private System.Windows.Forms.TabControl tabControl2;
        private System.Windows.Forms.TabPage tabPage4;
        private System.Windows.Forms.TabPage tabPage5;
        private SettingsControl_Folder settingsControl_Folder1;
        private Project_PrintControl project_PrintControl1;
        private System.Windows.Forms.FlowLayoutPanel flowLayoutPanel1;
        private Tab_Project.Project_MainControl project_MainControl1;
        private Tab_Project.Project_NewControl project_NewControl1;
        private System.Windows.Forms.NotifyIcon notifyIcon1;
        private Tab_Übersicht.Uebersicht_MainControl uebersicht_Control1;
        private System.Windows.Forms.TabPage Search;
        private Tab_Search.SearchControl1 searchControl11;
        private System.Windows.Forms.TabPage Settings2;
        private Tab_LS_AG.LSAG_Control changelsag1;
    }
}

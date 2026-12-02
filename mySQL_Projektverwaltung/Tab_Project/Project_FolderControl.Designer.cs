namespace mySQL_Projektverwaltung.Tab_Project
{
    partial class Project_FolderControl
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

        #region Vom Komponenten-Designer generierter Code

        /// <summary> 
        /// Erforderliche Methode für die Designerunterstützung. 
        /// Der Inhalt der Methode darf nicht mit dem Code-Editor geändert werden.
        /// </summary>
        private void InitializeComponent()
        {
            listView_projfolder = new System.Windows.Forms.ListView();
            tb_folder = new System.Windows.Forms.TextBox();
            lb_ProjRegex = new System.Windows.Forms.Label();
            SuspendLayout();
            // 
            // listView_projfolder
            // 
            listView_projfolder.AllowDrop = true;
            listView_projfolder.Dock = System.Windows.Forms.DockStyle.Fill;
            listView_projfolder.Location = new System.Drawing.Point(5, 85);
            listView_projfolder.Name = "listView_projfolder";
            listView_projfolder.Size = new System.Drawing.Size(469, 356);
            listView_projfolder.TabIndex = 2;
            listView_projfolder.UseCompatibleStateImageBehavior = false;
            listView_projfolder.View = System.Windows.Forms.View.Details;
            listView_projfolder.DragDrop += Folder_DragDrop;
            listView_projfolder.DragEnter += Folder_DragEnter;
            listView_projfolder.DoubleClick += listView_projfolder_DoubleClick_1;
            // 
            // tb_folder
            // 
            tb_folder.Dock = System.Windows.Forms.DockStyle.Top;
            tb_folder.Location = new System.Drawing.Point(5, 62);
            tb_folder.Name = "tb_folder";
            tb_folder.ReadOnly = true;
            tb_folder.Size = new System.Drawing.Size(469, 23);
            tb_folder.TabIndex = 5;
            // 
            // lb_ProjRegex
            // 
            lb_ProjRegex.AutoSize = true;
            lb_ProjRegex.Dock = System.Windows.Forms.DockStyle.Top;
            lb_ProjRegex.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point);
            lb_ProjRegex.Location = new System.Drawing.Point(5, 5);
            lb_ProjRegex.Name = "lb_ProjRegex";
            lb_ProjRegex.Padding = new System.Windows.Forms.Padding(0, 0, 0, 4);
            lb_ProjRegex.Size = new System.Drawing.Size(469, 23);
            lb_ProjRegex.TabIndex = 11;
            lb_ProjRegex.Text = "ProjRegex";
            // 
            // Project_FolderControl
            // 
            AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            Controls.Add(listView_projfolder);
            Controls.Add(tb_folder);
            Controls.Add(lb_ProjRegex);
            Name = "Project_FolderControl";
            Padding = new System.Windows.Forms.Padding(5);
            Size = new System.Drawing.Size(479, 446);
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private System.Windows.Forms.ListView listView_projfolder;
        private System.Windows.Forms.TextBox tb_folder;
        private System.Windows.Forms.Label lb_ProjRegex;
    }
}

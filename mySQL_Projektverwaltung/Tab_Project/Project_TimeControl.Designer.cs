namespace mySQL_Projektverwaltung
{
    partial class Project_TimeControl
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
            dataGridView1 = new System.Windows.Forms.DataGridView();
            lbSum = new System.Windows.Forms.Label();
            tlpEntry = new System.Windows.Forms.TableLayoutPanel();
            dtpDate = new System.Windows.Forms.DateTimePicker();
            tbDesc = new System.Windows.Forms.TextBox();
            tbHours = new System.Windows.Forms.TextBox();
            btAdd = new System.Windows.Forms.Button();
            btTimer = new System.Windows.Forms.Button();
            lbTimer = new System.Windows.Forms.Label();
            ((System.ComponentModel.ISupportInitialize)dataGridView1).BeginInit();
            tlpEntry.SuspendLayout();
            SuspendLayout();
            // 
            // dataGridView1
            // 
            dataGridView1.AllowUserToAddRows = false;
            dataGridView1.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            dataGridView1.Dock = System.Windows.Forms.DockStyle.Fill;
            dataGridView1.Location = new System.Drawing.Point(3, 62);
            dataGridView1.Margin = new System.Windows.Forms.Padding(2);
            dataGridView1.MultiSelect = false;
            dataGridView1.Name = "dataGridView1";
            dataGridView1.RowHeadersWidth = 51;
            dataGridView1.RowTemplate.Height = 24;
            dataGridView1.Size = new System.Drawing.Size(358, 346);
            dataGridView1.TabIndex = 1;
            // 
            // lbSum
            // 
            lbSum.Dock = System.Windows.Forms.DockStyle.Bottom;
            lbSum.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point);
            lbSum.Location = new System.Drawing.Point(3, 408);
            lbSum.Name = "lbSum";
            lbSum.Size = new System.Drawing.Size(358, 22);
            lbSum.TabIndex = 2;
            lbSum.Text = "Summe: 0 h";
            lbSum.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            // 
            // tlpEntry
            // 
            tlpEntry.AutoSize = true;
            tlpEntry.ColumnCount = 4;
            tlpEntry.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 110F));
            tlpEntry.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            tlpEntry.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 70F));
            tlpEntry.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 90F));
            tlpEntry.Controls.Add(dtpDate, 0, 0);
            tlpEntry.Controls.Add(tbDesc, 1, 0);
            tlpEntry.Controls.Add(tbHours, 2, 0);
            tlpEntry.Controls.Add(btAdd, 3, 0);
            tlpEntry.Controls.Add(btTimer, 0, 1);
            tlpEntry.Controls.Add(lbTimer, 1, 1);
            tlpEntry.Dock = System.Windows.Forms.DockStyle.Top;
            tlpEntry.Location = new System.Drawing.Point(3, 3);
            tlpEntry.Name = "tlpEntry";
            tlpEntry.RowCount = 2;
            tlpEntry.RowStyles.Add(new System.Windows.Forms.RowStyle());
            tlpEntry.RowStyles.Add(new System.Windows.Forms.RowStyle());
            tlpEntry.Size = new System.Drawing.Size(358, 59);
            tlpEntry.TabIndex = 0;
            // 
            // dtpDate
            // 
            dtpDate.Dock = System.Windows.Forms.DockStyle.Fill;
            dtpDate.Format = System.Windows.Forms.DateTimePickerFormat.Short;
            dtpDate.Location = new System.Drawing.Point(3, 3);
            dtpDate.Name = "dtpDate";
            dtpDate.Size = new System.Drawing.Size(104, 23);
            dtpDate.TabIndex = 0;
            // 
            // tbDesc
            // 
            tbDesc.Dock = System.Windows.Forms.DockStyle.Fill;
            tbDesc.Location = new System.Drawing.Point(113, 3);
            tbDesc.Name = "tbDesc";
            tbDesc.PlaceholderText = "Beschreibung";
            tbDesc.Size = new System.Drawing.Size(82, 23);
            tbDesc.TabIndex = 1;
            // 
            // tbHours
            // 
            tbHours.Dock = System.Windows.Forms.DockStyle.Fill;
            tbHours.Location = new System.Drawing.Point(201, 3);
            tbHours.Name = "tbHours";
            tbHours.PlaceholderText = "Std.";
            tbHours.Size = new System.Drawing.Size(64, 23);
            tbHours.TabIndex = 2;
            // 
            // btAdd
            // 
            btAdd.Dock = System.Windows.Forms.DockStyle.Fill;
            btAdd.Location = new System.Drawing.Point(271, 3);
            btAdd.Name = "btAdd";
            btAdd.Size = new System.Drawing.Size(84, 24);
            btAdd.TabIndex = 3;
            btAdd.Text = "Hinzufügen";
            btAdd.UseVisualStyleBackColor = true;
            // 
            // btTimer
            // 
            btTimer.Dock = System.Windows.Forms.DockStyle.Fill;
            btTimer.Location = new System.Drawing.Point(3, 33);
            btTimer.Name = "btTimer";
            btTimer.Size = new System.Drawing.Size(104, 23);
            btTimer.TabIndex = 4;
            btTimer.Text = "▶ Stoppuhr";
            btTimer.UseVisualStyleBackColor = true;
            // 
            // lbTimer
            // 
            lbTimer.AutoSize = true;
            lbTimer.Dock = System.Windows.Forms.DockStyle.Fill;
            lbTimer.Location = new System.Drawing.Point(113, 30);
            lbTimer.Name = "lbTimer";
            lbTimer.Size = new System.Drawing.Size(82, 29);
            lbTimer.TabIndex = 5;
            lbTimer.Text = "00:00:00";
            lbTimer.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // Project_TimeControl
            // 
            AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            Controls.Add(dataGridView1);
            Controls.Add(lbSum);
            Controls.Add(tlpEntry);
            Name = "Project_TimeControl";
            Padding = new System.Windows.Forms.Padding(3);
            Size = new System.Drawing.Size(364, 433);
            ((System.ComponentModel.ISupportInitialize)dataGridView1).EndInit();
            tlpEntry.ResumeLayout(false);
            tlpEntry.PerformLayout();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private System.Windows.Forms.DataGridView dataGridView1;
        private System.Windows.Forms.Label lbSum;
        private System.Windows.Forms.TableLayoutPanel tlpEntry;
        private System.Windows.Forms.DateTimePicker dtpDate;
        private System.Windows.Forms.TextBox tbDesc;
        private System.Windows.Forms.TextBox tbHours;
        private System.Windows.Forms.Button btAdd;
        private System.Windows.Forms.Button btTimer;
        private System.Windows.Forms.Label lbTimer;
    }
}

using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace mySQL_Projektverwaltung.Tab_Übersicht
{
    /// <summary>
    /// Auswertung eines Lehrstuhls für ein Jahr: oben die Arbeitsgruppen mit Stunden, Anteilen und
    /// Betrag, darunter (zur gewählten AG) die Projekte, unten die Summen für die Rechnung.
    /// </summary>
    public partial class Uebersicht_AG : UserControl
    {
        static readonly CultureInfo De = new CultureInfo("de-DE");

        readonly DataGridView gridProj = new DataGridView();
        readonly Label lbProj = new Label();
        readonly Label lbSum = new Label();

        List<AgHours> ags = new List<AgHours>();
        List<ProjHours> projs = new List<ProjHours>();

        public Uebersicht_AG()
        {
            InitializeComponent();
            BuildExtraUi();
        }

        void BuildExtraUi()
        {
            SetupGrid(dataGridView1);
            SetupGrid(gridProj);
            dataGridView1.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.DisplayedCells;

            lbSum.Dock = DockStyle.Bottom;
            lbSum.AutoSize = false;
            lbSum.Height = 96;
            lbSum.Padding = new Padding(2, 6, 2, 2);

            gridProj.Dock = DockStyle.Bottom;
            gridProj.Height = 150;

            lbProj.Dock = DockStyle.Bottom;
            lbProj.AutoSize = true;
            lbProj.Padding = new Padding(2, 6, 2, 2);
            lbProj.Font = new Font(Font, FontStyle.Bold);
            lbProj.Text = "Projekte der markierten Arbeitsgruppe";

            // Bottom-Docks: zuerst hinzugefügt = ganz unten.
            Controls.Add(lbSum);
            Controls.Add(gridProj);
            Controls.Add(lbProj);
            dataGridView1.BringToFront(); // Fill muss zuletzt angeordnet werden

            dataGridView1.SelectionChanged += (s, e) => ShowProjects();
        }

        static void SetupGrid(DataGridView g)
        {
            g.AllowUserToAddRows = false;
            g.AllowUserToDeleteRows = false;
            g.AllowUserToResizeRows = false;
            g.ReadOnly = true;
            g.RowHeadersVisible = false;
            g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            g.MultiSelect = false;
            g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            g.BackgroundColor = SystemColors.Window;
        }

        /// <summary>Zeigt die Auswertung dieses Lehrstuhls.</summary>
        /// <param name="yearHours">Stunden aller Lehrstühle im Jahr (Basis für die Anteile an den Gesamtkosten).</param>
        /// <param name="totalCost">Gesamtkosten des Jahres; 0 = keine Beträge anzeigen.</param>
        public void ShowData(string lsName, List<AgHours> agRows, List<ProjHours> projRows, decimal yearHours, decimal totalCost)
        {
            ags = agRows;
            projs = projRows;
            bool withCost = totalCost > 0m;

            decimal lsHours = agRows.Sum(a => a.Hours);
            decimal extraHours = agRows.Where(a => a.ExtraBill).Sum(a => a.Hours);
            decimal restHours = lsHours - extraHours;

            LS_name.Text = lsName;

            var dt = new DataTable();
            dt.Columns.Add("AGID", typeof(int));
            dt.Columns.Add("Arbeitsgruppe", typeof(string));
            dt.Columns.Add("Stunden", typeof(decimal));
            dt.Columns.Add("Anteil am LS", typeof(string));
            dt.Columns.Add("Anteil gesamt", typeof(string));
            if (withCost) dt.Columns.Add("Betrag", typeof(string));
            dt.Columns.Add("Eigene Rechnung", typeof(string));

            foreach (var a in agRows)
            {
                var row = new List<object>
                {
                    a.AgId, a.Ag, a.Hours,
                    UebersichtData.Share(a.Hours, lsHours).ToString("P1", De),
                    UebersichtData.Share(a.Hours, yearHours).ToString("P1", De)
                };
                if (withCost) row.Add(UebersichtData.Amount(a.Hours, yearHours, totalCost).ToString("N2", De) + " €");
                row.Add(a.ExtraBill ? "Ja" : "");
                dt.Rows.Add(row.ToArray());
            }

            dataGridView1.DataSource = null;
            dataGridView1.DataSource = dt;
            dataGridView1.Columns["AGID"].Visible = false;
            dataGridView1.Columns["Stunden"].DefaultCellStyle.Format = "N2";
            dataGridView1.Columns["Stunden"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            dataGridView1.Columns["Anteil am LS"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            dataGridView1.Columns["Anteil gesamt"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            if (withCost) dataGridView1.Columns["Betrag"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            dataGridView1.Columns["Eigene Rechnung"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            dataGridView1.Columns["Arbeitsgruppe"].FillWeight = 160;

            string nl = Environment.NewLine;
            string text = "Summe " + lsName + ": " + lsHours.ToString("N2", De) + " h = "
                + UebersichtData.Share(lsHours, yearHours).ToString("P1", De) + " aller Stunden im Jahr";
            if (withCost)
                text += " → " + UebersichtData.Amount(lsHours, yearHours, totalCost).ToString("N2", De) + " €";
            if (extraHours > 0m)
            {
                text += nl + "Davon eigene Rechnungen der AGs: " + extraHours.ToString("N2", De) + " h";
                if (withCost) text += " → " + UebersichtData.Amount(extraHours, yearHours, totalCost).ToString("N2", De) + " €";
                text += nl + "Rechnung an den Lehrstuhl (ohne eigene Rechnungen): " + restHours.ToString("N2", De) + " h";
                if (withCost) text += " → " + UebersichtData.Amount(restHours, yearHours, totalCost).ToString("N2", De) + " €";
            }
            lbSum.Text = text;

            ShowProjects();
        }

        void ShowProjects()
        {
            gridProj.DataSource = null;
            if (dataGridView1.CurrentRow == null || dataGridView1.Columns["AGID"] == null) return;
            int agId = Convert.ToInt32(dataGridView1.CurrentRow.Cells["AGID"].Value, CultureInfo.InvariantCulture);
            string agName = Convert.ToString(dataGridView1.CurrentRow.Cells["Arbeitsgruppe"].Value);
            lbProj.Text = "Projekte von " + agName;

            var dt = new DataTable();
            dt.Columns.Add("Nr.", typeof(int));
            dt.Columns.Add("Projekt", typeof(string));
            dt.Columns.Add("Stunden", typeof(decimal));
            var lsId = ags.FirstOrDefault(a => a.AgId == agId);
            foreach (var p in projs.Where(p => p.AgId == agId && (lsId == null || p.LsId == lsId.LsId)))
                dt.Rows.Add(p.ProjId, p.Name, p.Hours);

            gridProj.DataSource = dt;
            gridProj.Columns["Nr."].FillWeight = 40;
            gridProj.Columns["Projekt"].FillWeight = 160;
            gridProj.Columns["Stunden"].DefaultCellStyle.Format = "N2";
            gridProj.Columns["Stunden"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        }
    }
}

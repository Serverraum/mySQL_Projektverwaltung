using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace mySQL_Projektverwaltung.Tab_Übersicht
{
    public partial class Uebersicht_MainControl : UserControl
    {
        static readonly CultureInfo De = new CultureInfo("de-DE");

        readonly NumericUpDown nudCost = new NumericUpDown();
        readonly Button btnExport = new Button();
        readonly Label lbCost = new Label();
        readonly Label lbTotal = new Label();

        // Letzte Auswertung (Basis für den Export)
        List<AgHours> lastAgs = new List<AgHours>();
        List<ProjHours> lastProjs = new List<ProjHours>();
        int lastYear;
        decimal lastCost;

        public Uebersicht_MainControl()
        {
            InitializeComponent();

            // Platzhalter aus dem Designer entfernen
            tabControl1.TabPages.Clear();
            tabPage1.Dispose();
            tabPage2.Dispose();
            uebersicht_ag1.Dispose();

            DateTime date = DateTime.Now;
            year_select_UD.Minimum = 2000;
            year_select_UD.Maximum = date.Year;
            year_select_UD.Value = date.Year;

            label1.Text = "Jahr:";
            button2.Text = "Auswerten";

            lbCost.AutoSize = true;
            lbCost.Location = new Point(18, 70);
            lbCost.Text = "Gesamtkosten (€):";

            nudCost.Location = new Point(18, 88);
            nudCost.Size = new Size(127, 23);
            nudCost.DecimalPlaces = 2;
            nudCost.Minimum = 0;
            nudCost.Maximum = 100000000;
            nudCost.Increment = 100;
            nudCost.ThousandsSeparator = true;

            button2.Location = new Point(18, 122);

            btnExport.Location = new Point(18, 172);
            btnExport.Size = new Size(127, 42);
            btnExport.Text = "Als CSV exportieren";
            btnExport.Enabled = false;
            btnExport.Click += (s, e) => ExportCsv();

            lbTotal.Location = new Point(18, 228);
            lbTotal.Size = new Size(130, 150);
            lbTotal.Text = "";

            Controls.Add(lbCost);
            Controls.Add(nudCost);
            Controls.Add(btnExport);
            Controls.Add(lbTotal);
        }

        private void button2_Click(object sender, EventArgs e)
        {
            try
            {
                int year = (int)year_select_UD.Value;
                decimal cost = nudCost.Value;
                UebersichtData.Load(year, out var ags, out var projs);

                lastAgs = ags;
                lastProjs = projs;
                lastYear = year;
                lastCost = cost;

                decimal yearHours = ags.Sum(a => a.Hours);

                tabControl1.TabPages.Clear();
                foreach (var grp in ags.GroupBy(a => a.LsId))
                {
                    string lsName = grp.First().Ls;
                    var tp = new TabPage(lsName);
                    var page = new Uebersicht_AG { Dock = DockStyle.Fill };
                    tp.Controls.Add(page);
                    tabControl1.TabPages.Add(tp);
                    page.ShowData(lsName, grp.ToList(), projs.Where(p => p.LsId == grp.Key).ToList(), yearHours, cost);
                }

                btnExport.Enabled = ags.Count > 0;
                lbTotal.Text = ags.Count == 0
                    ? "Im Jahr " + year + " wurden keine Stunden gebucht."
                    : "Gesamt " + year + ":" + Environment.NewLine + yearHours.ToString("N2", De) + " h"
                      + Environment.NewLine + ags.Select(a => a.LsId).Distinct().Count() + " Lehrstühle";
                Status.Set("Übersicht " + year + ": " + yearHours.ToString("N2", De) + " h");
            }
            catch (Exception ex)
            {
                Log.ShowError(ex);
            }
        }

        static string Csv(string s)
        {
            if (s == null) return "";
            if (s.IndexOfAny(new[] { ';', '"', '\n', '\r' }) >= 0) return "\"" + s.Replace("\"", "\"\"") + "\"";
            return s;
        }

        static string Num(decimal d) { return d.ToString("0.00", De); }

        void ExportCsv()
        {
            if (lastAgs.Count == 0) return;
            using (var dlg = new SaveFileDialog())
            {
                dlg.Filter = "CSV-Datei (*.csv)|*.csv";
                dlg.FileName = "Uebersicht_" + lastYear + ".csv";
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    decimal yearHours = lastAgs.Sum(a => a.Hours);
                    bool withCost = lastCost > 0m;
                    var sb = new StringBuilder();
                    sb.AppendLine("Jahr;Lehrstuhl;Arbeitsgruppe;Eigene Rechnung;Stunden;Anteil am Lehrstuhl %;Anteil gesamt %;Betrag EUR");
                    foreach (var grp in lastAgs.GroupBy(a => a.LsId))
                    {
                        decimal lsHours = grp.Sum(a => a.Hours);
                        foreach (var a in grp)
                        {
                            sb.AppendLine(string.Join(";", new[]
                            {
                                lastYear.ToString(), Csv(a.Ls), Csv(a.Ag), a.ExtraBill ? "Ja" : "Nein",
                                Num(a.Hours), Num(UebersichtData.Share(a.Hours, lsHours) * 100m), Num(UebersichtData.Share(a.Hours, yearHours) * 100m),
                                withCost ? Num(UebersichtData.Amount(a.Hours, yearHours, lastCost)) : ""
                            }));
                        }
                        sb.AppendLine(string.Join(";", new[]
                        {
                            lastYear.ToString(), Csv(grp.First().Ls), "SUMME", "",
                            Num(lsHours), "100,00", Num(UebersichtData.Share(lsHours, yearHours) * 100m),
                            withCost ? Num(UebersichtData.Amount(lsHours, yearHours, lastCost)) : ""
                        }));
                    }

                    string detail = Path.Combine(Path.GetDirectoryName(dlg.FileName) ?? "",
                        Path.GetFileNameWithoutExtension(dlg.FileName) + "_Projekte.csv");
                    var sp = new StringBuilder();
                    sp.AppendLine("Jahr;Lehrstuhl;Arbeitsgruppe;Projekt-Nr;Projekt;Stunden");
                    var agById = lastAgs.ToDictionary(a => a.LsId + ":" + a.AgId);
                    foreach (var p in lastProjs.OrderBy(p => agById[p.LsId + ":" + p.AgId].Ls).ThenBy(p => agById[p.LsId + ":" + p.AgId].Ag).ThenBy(p => p.ProjId))
                    {
                        var a = agById[p.LsId + ":" + p.AgId];
                        sp.AppendLine(string.Join(";", new[] { lastYear.ToString(), Csv(a.Ls), Csv(a.Ag), p.ProjId.ToString(), Csv(p.Name), Num(p.Hours) }));
                    }

                    var enc = new UTF8Encoding(true);
                    File.WriteAllText(dlg.FileName, sb.ToString(), enc);
                    File.WriteAllText(detail, sp.ToString(), enc);
                    Status.Set("Export: " + Path.GetFileName(dlg.FileName) + " und " + Path.GetFileName(detail));
                }
                catch (Exception ex)
                {
                    Log.ShowError(ex);
                }
            }
        }
    }
}

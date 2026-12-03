using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;

namespace mySQL_Projektverwaltung.Tab_Übersicht
{
    /// <summary>Stunden einer Arbeitsgruppe (innerhalb eines Lehrstuhls) in einem Jahr.</summary>
    public sealed class AgHours
    {
        public int LsId;
        public string Ls;
        public int AgId;
        public string Ag;
        public bool ExtraBill;   // AG will eine eigene Rechnung
        public decimal Hours;
    }

    /// <summary>Stunden eines Projekts (innerhalb einer Arbeitsgruppe) in einem Jahr.</summary>
    public sealed class ProjHours
    {
        public int LsId;
        public int AgId;
        public int ProjId;
        public string Name;
        public decimal Hours;
    }

    public static class UebersichtData
    {
        static decimal ToDec(object o)
        {
            if (o == null || o == DBNull.Value) return 0m;
            return Convert.ToDecimal(o, CultureInfo.InvariantCulture);
        }

        static bool ToBool(object o)
        {
            if (o == null || o == DBNull.Value) return false;
            return Convert.ToInt32(o, CultureInfo.InvariantCulture) != 0;
        }

        /// <summary>Lädt alle gebuchten Stunden eines Jahres, gruppiert nach LS/AG bzw. LS/AG/Projekt.</summary>
        public static void Load(int year, out List<AgHours> ags, out List<ProjHours> projs)
        {
            string start = year.ToString("D4") + "-01-01T00:00:00";
            string end = (year + 1).ToString("D4") + "-01-01T00:00:00";
            var db = DbConnParam.DbConn.Instance;

            ags = new List<AgHours>();
            db.DbAddCmd(@"SELECT ls.LSID, ls.LS, ag.AGID, ag.AG, ag.extra_bill, SUM(pt.time_h) AS Stunden
                          FROM projTime pt
                          JOIN ls ON ls.LSID = pt.LSID
                          JOIN ag ON ag.AGID = pt.AGID
                          WHERE pt.`date` >= @startDate AND pt.`date` < @endDate
                          GROUP BY ls.LSID, ls.LS, ag.AGID, ag.AG, ag.extra_bill
                          ORDER BY ls.LS, ag.AG");
            db.CmdAddParam("@startDate", start);
            db.CmdAddParam("@endDate", end);
            foreach (DataRow r in db.DbGetDataTable().Rows)
            {
                ags.Add(new AgHours
                {
                    LsId = Convert.ToInt32(r[0], CultureInfo.InvariantCulture),
                    Ls = r[1].ToString(),
                    AgId = Convert.ToInt32(r[2], CultureInfo.InvariantCulture),
                    Ag = r[3].ToString(),
                    ExtraBill = ToBool(r[4]),
                    Hours = ToDec(r[5])
                });
            }

            projs = new List<ProjHours>();
            db.DbAddCmd(@"SELECT pt.LSID, pt.AGID, pt.projID, p.name, SUM(pt.time_h) AS Stunden
                          FROM projTime pt
                          LEFT JOIN proj p ON p.projID = pt.projID
                          WHERE pt.`date` >= @startDate AND pt.`date` < @endDate
                          GROUP BY pt.LSID, pt.AGID, pt.projID, p.name
                          ORDER BY pt.projID");
            db.CmdAddParam("@startDate", start);
            db.CmdAddParam("@endDate", end);
            foreach (DataRow r in db.DbGetDataTable().Rows)
            {
                int pid = Convert.ToInt32(r[2], CultureInfo.InvariantCulture);
                projs.Add(new ProjHours
                {
                    LsId = Convert.ToInt32(r[0], CultureInfo.InvariantCulture),
                    AgId = Convert.ToInt32(r[1], CultureInfo.InvariantCulture),
                    ProjId = pid,
                    Name = r[3] == DBNull.Value ? "(Projekt " + pid + ")" : r[3].ToString(),
                    Hours = ToDec(r[4])
                });
            }
        }

        /// <summary>Anteil (0..1) von part an total; 0 bei total &lt;= 0.</summary>
        public static decimal Share(decimal part, decimal total)
        {
            return total <= 0m ? 0m : part / total;
        }

        /// <summary>Anteiliger Betrag der Gesamtkosten, auf Cent gerundet.</summary>
        public static decimal Amount(decimal hours, decimal totalHours, decimal totalCost)
        {
            if (totalHours <= 0m || totalCost <= 0m) return 0m;
            return Math.Round(totalCost * hours / totalHours, 2, MidpointRounding.AwayFromZero);
        }
    }
}

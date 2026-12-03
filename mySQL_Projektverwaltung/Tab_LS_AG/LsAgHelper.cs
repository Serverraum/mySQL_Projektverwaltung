using System;
using System.Globalization;

namespace mySQL_Projektverwaltung.Tab_LS_AG
{
    internal static class LsAgHelper
    {
        /// <summary>True, wenn ein Enddatum gesetzt ist und nicht in der Zukunft liegt.</summary>
        public static bool IsRemoved(object dateRemoved)
        {
            if (dateRemoved == null || dateRemoved == DBNull.Value) return false;
            DateTime d;
            if (!DateTime.TryParse(Convert.ToString(dateRemoved, CultureInfo.InvariantCulture), CultureInfo.InvariantCulture, DateTimeStyles.None, out d)) return false;
            return d <= DateTime.Now;
        }

        /// <summary>Führt ein "SELECT COUNT(*) ... WHERE x = @param" aus (0 bei Fehler/NULL).</summary>
        public static int Count(string sql, string param, object value)
        {
            DbConnParam.DbConn.Instance.DbAddCmd(sql);
            DbConnParam.DbConn.Instance.CmdAddParam(param, value);
            int n;
            return int.TryParse(DbConnParam.DbConn.Instance.DbScalarString("0"), out n) ? n : 0;
        }

        public static string NowIso()
        {
            return DateTime.Now.ToString("s");
        }
    }
}

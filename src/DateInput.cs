using System;
using System.Globalization;

namespace CalcRapido
{
    /// <summary>Reconoce fechas y horas escritas a mano (es-CO).</summary>
    internal static class DateInput
    {
        private static readonly string[] DateFormats =
        {
            "d/M/yyyy", "dd/MM/yyyy", "d-M-yyyy", "d.M.yyyy", "d/M/yy",
            "yyyy-MM-dd", "d/MMM/yyyy", "d-MMM-yyyy", "d MMM yyyy"
        };
        private static readonly string[] TimeFormats = { "H:mm", "H:mm:ss", "h:mm tt", "hh:mm tt" };
        private static readonly CultureInfo Es = CultureInfo.GetCultureInfo("es-CO");

        public static bool TryParse(string text, out double serial, out NumberFormatKind kind)
        {
            serial = 0; kind = NumberFormatKind.Date;
            string s = (text ?? "").Trim();
            if (s.Length < 3 || s.Length > 40) return false;
            CultureInfo[] cultures = { CultureInfo.CurrentCulture, Es, CultureInfo.InvariantCulture };
            foreach (CultureInfo culture in cultures)
            {
                DateTime dt;
                if (DateTime.TryParseExact(s, DateFormats, culture, DateTimeStyles.None, out dt))
                {
                    serial = dt.ToOADate();
                    return true;
                }
                if (DateTime.TryParseExact(s, TimeFormats, culture, DateTimeStyles.None, out dt))
                {
                    serial = dt.TimeOfDay.TotalDays;
                    kind = NumberFormatKind.Time;
                    return true;
                }
            }
            return false;
        }
    }
}
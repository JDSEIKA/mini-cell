using System.Globalization;
using System.Threading;

namespace CalcRapido
{
    /// <summary>Fija la cultura de las pruebas para que no dependan del runner.</summary>
    internal static class TestCulture
    {
        public static void Set()
        {
            CultureInfo es = CultureInfo.GetCultureInfo("es-CO");
            Thread.CurrentThread.CurrentCulture = es;
            Thread.CurrentThread.CurrentUICulture = es;
        }
    }
}

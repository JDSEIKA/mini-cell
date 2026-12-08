using System;
using MiniCell;

internal static class CheckFilterLoad
{
    private static int Main(string[] args)
    {
        if (args.Length == 0) { Console.WriteLine("Falta la ruta."); return 2; }
        Workbook wb = XlsxIO.Load(args[0]);
        if (args.Length < 2 || args[1] != "norecalc") wb.Recalculate();
        Sheet s = wb.Sheets[0];
        Console.WriteLine("B1=" + s.GetCell(0, 1).Value.ToDisplayString());
        Console.WriteLine("B2=" + s.GetCell(1, 1).Value.ToDisplayString());
        Cell b3 = s.GetCell(2, 1);
        Console.WriteLine("B3=" + (b3 == null ? "(vacía)" : b3.Value.ToDisplayString()));
        return 0;
    }
}

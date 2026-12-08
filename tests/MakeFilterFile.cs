using System;
using System.IO;
using MiniCell;

internal static class MakeFilterFile
{
    private static int Main(string[] args)
    {
        string path = args.Length > 0 ? args[0] : "PRUEBA-FILTER.xlsx";
        Workbook wb = new Workbook();
        Sheet data = wb.Sheets[0];
        data.Name = "Datos";
        data.SetTextLiteral(0, 3, "Número");
        data.SetNumber(0, 4, 1);
        data.SetNumber(1, 4, 2);
        data.SetNumber(2, 4, 3);
        data.SetTextLiteral(0, 0, "Resultado de FILTER (mayores que 1):");
        data.SetInput(0, 1, "=FILTER(E1:E3;E1:E3>1)");

        Sheet help = wb.AddSheet("Instrucciones");
        help.SetTextLiteral(0, 0, "Prueba de compatibilidad de FILTER con Excel");
        help.SetTextLiteral(2, 0, "1. Abre este archivo en Excel 365 o Excel 2021.");
        help.SetTextLiteral(3, 0, "2. No debe aparecer el aviso \"Excel encontró contenido ilegible\" ni reparación.");
        help.SetTextLiteral(4, 0, "3. En B1 deben verse 2 y 3 (derramados en B1:B2).");
        help.SetTextLiteral(5, 0, "4. La fórmula debe mostrarse como =FILTER(E1:E3,E1:E3>1).");
        help.SetTextLiteral(7, 0, "Si Excel repara el archivo, envía el mensaje exacto y la versión de Excel.");

        wb.Recalculate();
        Console.WriteLine("HasDynamicArrays: " + wb.HasDynamicArrays);
        XlsxIO.Save(wb, path);
        Console.WriteLine("Creado: " + Path.GetFullPath(path));
        Console.WriteLine("B1: " + data.GetCell(0, 1).Value.ToDisplayString());
        Console.WriteLine("B2: " + data.GetCell(1, 1).Value.ToDisplayString());
        return 0;
    }
}

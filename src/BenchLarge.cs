#if DEBUG
using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;

namespace MiniCell
{
    /// <summary>
    /// Banco de pruebas de libros grandes. No se usa desde la interfaz:
    /// se ejecuta con MiniCell.exe --bench-large N --bench-out archivo.json.
    /// </summary>
    internal static class BenchLarge
    {
        public static bool TryRun(string[] args)
        {
            if (args == null || args.Length < 2) return false;
            if (!string.Equals(args[0], "--bench-large", StringComparison.OrdinalIgnoreCase)) return false;
            int cells;
            if (!int.TryParse(args[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out cells) || cells < 1000 || cells > 10000000)
                return false;
            string output = null;
            string kind = "number";
            for (int i = 2; i + 1 < args.Length; i++)
            {
                if (string.Equals(args[i], "--bench-out", StringComparison.OrdinalIgnoreCase)) output = args[i + 1];
                else if (string.Equals(args[i], "--bench-kind", StringComparison.OrdinalIgnoreCase)) kind = args[i + 1];
            }
            Run(cells, output, kind);
            return true;
        }

        private static void Run(int cells, string output, string kind)
        {
            int rows = Math.Max(1, Math.Min(5000, cells / 200));
            int cols = Math.Max(1, (cells + rows - 1) / rows);
            if (cols > Limits.MaxCols) { cols = Limits.MaxCols; rows = (cells + cols - 1) / cols; }
            string dir = Path.Combine(Path.GetTempPath(), "minicell-bench");
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, "bench-" + cells.ToString(CultureInfo.InvariantCulture) + ".xlsx");
            string savedPath = Path.Combine(dir, "bench-" + cells.ToString(CultureInfo.InvariantCulture) + "-saved.xlsx");
            StringBuilder report = new StringBuilder();
            report.AppendLine("cells=" + cells.ToString(CultureInfo.InvariantCulture));
            report.AppendLine("kind=" + kind);
            report.AppendLine("rows=" + rows.ToString(CultureInfo.InvariantCulture));
            report.AppendLine("cols=" + cols.ToString(CultureInfo.InvariantCulture));

            long managedBefore = GC.GetTotalMemory(true);
            Process process = Process.GetCurrentProcess();
            long wsBefore = process.WorkingSet64;

            Stopwatch clock = Stopwatch.StartNew();
            Workbook wb = new Workbook();
            Sheet sheet = wb.Sheets[0];
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < cols; c++)
                    if (string.Equals(kind, "text", StringComparison.OrdinalIgnoreCase))
                        sheet.SetTextLiteral(r, c, "Texto " + r.ToString(CultureInfo.InvariantCulture) + ":" + c.ToString(CultureInfo.InvariantCulture));
                    else if (string.Equals(kind, "formula", StringComparison.OrdinalIgnoreCase))
                        sheet.SetInput(r, c, "=" + (r + 1).ToString(CultureInfo.InvariantCulture) + "+" + (c + 1).ToString(CultureInfo.InvariantCulture));
                    else
                        sheet.SetNumber(r, c, r * 0.5 + c);
            clock.Stop();
            long createMs = clock.ElapsedMilliseconds;
            GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
            long managedAfterCreate = GC.GetTotalMemory(true);
            process.Refresh();
            long wsAfterCreate = process.WorkingSet64;

            clock.Restart();
            wb.Recalculate();
            clock.Stop();
            long recalcMs = clock.ElapsedMilliseconds;

            clock.Restart();
            XlsxIO.Save(wb, path);
            clock.Stop();
            long saveMs = clock.ElapsedMilliseconds;
            long fileBytes = new FileInfo(path).Length;

            // Liberar el libro de creación antes de medir la carga.
            wb = null; sheet = null;
            GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
            long managedBeforeLoad = GC.GetTotalMemory(true);
            process.Refresh();
            long wsBeforeLoad = process.WorkingSet64;

            clock.Restart();
            Workbook loaded = XlsxIO.Load(path);
            clock.Stop();
            long loadMs = clock.ElapsedMilliseconds;
            GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
            long managedAfterLoad = GC.GetTotalMemory(true);
            process.Refresh();
            long wsAfterLoad = process.WorkingSet64;
            long peak = process.PeakWorkingSet64;
            int loadedCells = 0;
            foreach (Sheet s in loaded.Sheets) loadedCells += s.Cells.Count;
            report.AppendLine("loadedCells=" + loadedCells.ToString(CultureInfo.InvariantCulture));

            clock.Restart();
            XlsxIO.Save(loaded, savedPath);
            clock.Stop();
            long saveLoadedMs = clock.ElapsedMilliseconds;

            report.AppendLine("createMs=" + createMs.ToString(CultureInfo.InvariantCulture));
            report.AppendLine("recalcMs=" + recalcMs.ToString(CultureInfo.InvariantCulture));
            report.AppendLine("saveMs=" + saveMs.ToString(CultureInfo.InvariantCulture));
            report.AppendLine("loadMs=" + loadMs.ToString(CultureInfo.InvariantCulture));
            report.AppendLine("saveLoadedMs=" + saveLoadedMs.ToString(CultureInfo.InvariantCulture));
            report.AppendLine("fileBytes=" + fileBytes.ToString(CultureInfo.InvariantCulture));
            report.AppendLine("managedBefore=" + managedBefore.ToString(CultureInfo.InvariantCulture));
            report.AppendLine("managedAfterCreate=" + managedAfterCreate.ToString(CultureInfo.InvariantCulture));
            report.AppendLine("managedBeforeLoad=" + managedBeforeLoad.ToString(CultureInfo.InvariantCulture));
            report.AppendLine("managedAfterLoad=" + managedAfterLoad.ToString(CultureInfo.InvariantCulture));
            report.AppendLine("wsBefore=" + wsBefore.ToString(CultureInfo.InvariantCulture));
            report.AppendLine("wsAfterCreate=" + wsAfterCreate.ToString(CultureInfo.InvariantCulture));
            report.AppendLine("wsBeforeLoad=" + wsBeforeLoad.ToString(CultureInfo.InvariantCulture));
            report.AppendLine("wsAfterLoad=" + wsAfterLoad.ToString(CultureInfo.InvariantCulture));
            report.AppendLine("peakWorkingSet=" + peak.ToString(CultureInfo.InvariantCulture));
            report.AppendLine("path=" + path);
            if (output != null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output)));
                File.WriteAllText(output, report.ToString(), new UTF8Encoding(false));
            }
            Console.WriteLine(report.ToString());
        }
    }
}

#endif

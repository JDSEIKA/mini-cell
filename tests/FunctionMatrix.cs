using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace MiniCell
{
    /// <summary>
    /// Auditoría independiente: genera una fórmula por cada función del catálogo,
    /// la calcula en Mini Cell y la compara con LibreOffice Calc (conversión a CSV).
    /// </summary>
    internal static class FunctionMatrix
    {
        private static readonly string[] Volatile =
            { "RAND", "RANDBETWEEN", "RANDARRAY", "NOW", "TODAY", "CELL", "INFO" };

        private static int Main(string[] args)
        {
            string root = args.Length > 0 ? args[0] : Directory.GetCurrentDirectory();
            string temp = Path.Combine(root, "tests", "bin", "matrix");
            Directory.CreateDirectory(temp);
            string xlsx = Path.Combine(temp, "funciones.xlsx");

            Workbook wb = new Workbook();
            Sheet sheet = wb.Sheets[0];
            for (int i = 0; i < 4; i++)
            {
                sheet.SetNumber(i, 7, i + 1);        // H1:H4 = 1..4
                sheet.SetNumber(i, 8, (i + 1) * 10); // I1:I4 = 10..40
            }
            sheet.SetTextLiteral(0, 9, "abc");
            sheet.SetTextLiteral(1, 9, "def");
            sheet.SetTextLiteral(2, 9, "a,b");

            List<string> names = new List<string>();
            List<string> formulas = new List<string>();
            List<string> categories = new List<string>();
            int row = 0;
            foreach (string line in Builtins.CatalogLines())
            {
                string canonical = line;
                int cut = line.IndexOf("   (", StringComparison.Ordinal);
                if (cut > 0) canonical = line.Substring(0, cut);
                string signature, description, category;
                if (!FunctionHelp.TryGet(canonical, out signature, out description, out category)) continue;
                string formula = "=" + canonical + "(" + Arguments(canonical, signature) + ")";
                names.Add(canonical);
                formulas.Add(formula);
                categories.Add(category ?? "");
                sheet.SetTextLiteral(row, 0, canonical);
                sheet.SetInput(row, 1, formula);
                row += 6;
            }

            string error;
            wb.Recalculate();
            List<string> mini = new List<string>();
            for (int i = 0; i < formulas.Count; i++)
                mini.Add(Describe(sheet.GetCell(i * 6, 1).Value));

            try { XlsxIO.Save(wb, xlsx); } catch (Exception ex) { Console.WriteLine("No se pudo guardar: " + ex.Message); return 2; }

            string csv = ConvertWithLibreOffice(xlsx, temp);
            List<string> office = csv == null ? null : ReadColumn(csv, 1);

            StringBuilder report = new StringBuilder();
            report.AppendLine("FUNCION\tCATEGORIA\tFORMULA\tMINI CELL\tLIBREOFFICE\tESTADO");
            int ok = 0, difference = 0, miniError = 0, officeError = 0, bothError = 0, skipped = 0;
            for (int i = 0; i < formulas.Count; i++)
            {
                string mine = mini[i];
                string theirs = office != null && i < office.Count ? office[i].Trim() : "";
                string state;
                if (Array.IndexOf(Volatile, names[i]) >= 0) { state = "VOLATIL"; skipped++; }
                else if (IsError(mine) && IsError(theirs)) { state = "AMBOS-ERROR"; bothError++; }
                else if (IsError(mine)) { state = "SOLO-ERROR-MINI"; miniError++; }
                else if (office == null) { state = "SIN-LIBREOFFICE"; skipped++; }
                else if (IsError(theirs)) { state = "SOLO-ERROR-LO"; officeError++; }
                else if (Equivalent(mine, theirs)) { state = "OK"; ok++; }
                else { state = "DIFERENTE"; difference++; }
                report.AppendLine(Escape(names[i]) + "\t" + Escape(categories[i]) + "\t" + Escape(formulas[i]) +
                    "\t" + Escape(mine) + "\t" + Escape(theirs) + "\t" + state);
            }

            string target = Path.Combine(temp, "FUNCIONES-AUDITORIA.tsv");
            File.WriteAllText(target, report.ToString(), new UTF8Encoding(false));
            Console.WriteLine("Funciones: " + formulas.Count);
            Console.WriteLine("OK: " + ok + " | DIFERENTE: " + difference + " | AMBOS-ERROR: " + bothError);
            Console.WriteLine("SOLO-ERROR-MINI: " + miniError + " | SOLO-ERROR-LO: " + officeError + " | VOLATIL/OMITIDA: " + skipped);
            Console.WriteLine("Informe: " + target);
            return difference == 0 ? 0 : 1;
        }

        private static bool IsError(string text)
        {
            return text.StartsWith("#", StringComparison.Ordinal) || text.StartsWith("Err:", StringComparison.Ordinal);
        }

        private static bool Equivalent(string mine, string theirs)
        {
            double a = 0, b = 0;
            if (TryNumber(mine, out a) && TryNumber(theirs, out b))
                return Math.Abs(a - b) <= 1e-9 * Math.Max(1, Math.Max(Math.Abs(a), Math.Abs(b)));
            string x = Normalize(mine), y = Normalize(theirs);
            if (x == y) return true;
            // Fechas: serial de Mini Cell frente a texto de LibreOffice.
            if (TryNumber(mine, out a) && a > 1 && a < 80000)
            {
                DateTime parsed;
                if (DateTime.TryParse(theirs, CultureInfo.CurrentCulture, DateTimeStyles.None, out parsed) ||
                    DateTime.TryParse(theirs, CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed))
                    return Math.Abs(parsed.ToOADate() - a) < 0.5;
            }
            return false;
        }

        private static bool TryNumber(string text, out double value)
        {
            value = 0;
            if (string.IsNullOrEmpty(text)) return false;
            text = text.Trim().Replace(" ", "").Replace("\u00A0", "").Replace("$", "").Replace("€", "");
            if (text.IndexOf(',') >= 0 && text.IndexOf('.') >= 0) text = text.Replace(".", "");
            if (text.IndexOf(',') >= 0) text = text.Replace(',', '.');
            return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        }

        private static string Normalize(string text)
        {
            text = (text ?? "").Trim().Replace('\u00A0', ' ');
            return Regex.Replace(text, "\\s+", " ").ToLowerInvariant();
        }

        private static string Describe(CellValue value)
        {
            if (value.IsError) return value.Error ?? "#ERROR";
            if (value.Kind == ValueKind.Number) return value.Number.ToString("R", CultureInfo.InvariantCulture);
            return value.ToDisplayString();
        }

        private static string Arguments(string function, string signature)
        {
            string inner = signature ?? "";
            int open = inner.IndexOf('(');
            int close = inner.LastIndexOf(')');
            if (open >= 0 && close > open) inner = inner.Substring(open + 1, close - open - 1);
            List<string> args = new List<string>();
            int depth = 0;
            StringBuilder current = new StringBuilder();
            for (int i = 0; i < inner.Length; i++)
            {
                char ch = inner[i];
                if (ch == '(') depth++;
                if (ch == ')') depth--;
                if (ch == ';' && depth == 0) { args.Add(current.ToString()); current.Length = 0; }
                else current.Append(ch);
            }
            if (current.Length > 0) args.Add(current.ToString());
            List<string> result = new List<string>();
            for (int i = 0; i < args.Count && result.Count < 5; i++)
            {
                string arg = args[i].Trim();
                if (arg.Length == 0 || arg == "...") continue;
                bool optional = arg.StartsWith("[", StringComparison.Ordinal);
                if (optional) continue;
                string special = SampleFor(function, arg, result.Count);
                string sample = special ?? Sample(arg);
                result.Add(sample.Replace(",", "."));
            }
            return string.Join(";", result.ToArray());
        }

        private static string SampleFor(string function, string arg, int index)
        {
            string f = function.ToUpperInvariant();
            if ((f == "ACOS" || f == "ASIN" || f == "ATANH") && index == 0) return "0,5";
            if (f.StartsWith("BIN2", StringComparison.Ordinal) && index == 0) return "\"1010\"";
            if (f == "BASE") return index == 0 ? "2" : "2";
            if (f == "DECIMAL") return index == 0 ? "\"10\"" : "2";
            if (f == "ARABIC") return "\"X\"";
            if (f == "CONVERT") return index == 0 ? "\"m\"" : "\"ft\"";
            if (f == "DATEVALUE") return "\"2020-01-01\"";
            if ((f.StartsWith("COUP", StringComparison.Ordinal) || f.StartsWith("TBILL", StringComparison.Ordinal)) && index >= 0)
            {
                if (index == 0) return "DATE(2020;1;1)";
                if (index == 1) return "DATE(2021;1;1)";
                if (index == 2) return "0,1";
            }
            if (f == "ACCRINT" || f == "ACCRINTM" || f == "PRICEDISC" || f == "YIELDDISC" || f == "RECEIVED")
            {
                if (index == 0) return "DATE(2020;1;1)";
                if (index == 1) return "DATE(2021;1;1)";
            }
            if ((f == "CUMIPMT" || f == "CUMPRINC") && index >= 0)
            {
                string[] values = { "0,1", "10", "1000", "1", "5", "0" };
                return values[Math.Min(index, values.Length - 1)];
            }
            return null;
        }

        private static string Sample(string arg)
        {
            string a = arg.ToLowerInvariant();
            if (a.Contains("rango") || a.Contains("matriz") || a.Contains("conocidos_y") || a.Contains("valores") ||
                a.Contains("datos") || a.Contains("array")) return "$H$1:$H$4";
            if (a.Contains("matriz2") || a.Contains("conocidos_x")) return "$I$1:$I$4";
            if (a.Contains("texto") || a.Contains("cadena") || a.Contains("delimitador") || a.Contains("separador"))
                return "\"abc\"";
            if (a.Contains("unidad")) return "\"d\"";
            if (a.Contains("criterio")) return "\">1\"";
            if (a.Contains("fecha") || a.Contains("liquidacion") || a.Contains("vencimiento") ||
                a.Contains("emision") || a.Contains("inicio") || a.Contains("fin")) return "DATE(2020;1;1)";
            if (a.Contains("prob") || a.Contains("alfa") || a.Contains("significacion")) return "0,5";
            if (a.Contains("tasa") || a.Contains("interes") || a.Contains("descuento")) return "0,1";
            if (a.Contains("grados") || a.Contains("n") || a.Contains("k") || a.Contains("cuartil")) return "2";
            if (a.Contains("logico") || a.Contains("verdad")) return "VERDADERO";
            if (a.Contains("ref") || a.Contains("celda")) return "$H$1";
            return "1";
        }

        private static string ConvertWithLibreOffice(string xlsx, string dir)
        {
            string program = @"C:\Program Files\LibreOffice\program\soffice.com";
            if (!File.Exists(program)) return null;
            ProcessStartInfo start = new ProcessStartInfo(program,
                "--headless --convert-to csv --outdir \"" + dir + "\" \"" + xlsx + "\"");
            start.CreateNoWindow = true;
            start.UseShellExecute = false;
            using (Process process = Process.Start(start))
            {
                if (process == null) return null;
                if (!process.WaitForExit(300000)) { try { process.Kill(); } catch (Exception) { } return null; }
            }
            string csv = Path.Combine(dir, Path.GetFileNameWithoutExtension(xlsx) + ".csv");
            return File.Exists(csv) ? csv : null;
        }

        private static List<string> ReadColumn(string csvPath, int column)
        {
            List<string> values = new List<string>();
            foreach (string line in File.ReadAllLines(csvPath, Encoding.UTF8))
            {
                List<string> fields = SplitCsv(line);
                values.Add(column < fields.Count ? fields[column] : "");
            }
            return values;
        }

        private static List<string> SplitCsv(string line)
        {
            List<string> fields = new List<string>();
            StringBuilder current = new StringBuilder();
            bool quoted = false;
            for (int i = 0; i < line.Length; i++)
            {
                char ch = line[i];
                if (ch == '"')
                {
                    if (quoted && i + 1 < line.Length && line[i + 1] == '"') { current.Append('"'); i++; }
                    else quoted = !quoted;
                }
                else if (ch == ',' && !quoted) { fields.Add(current.ToString()); current.Length = 0; }
                else current.Append(ch);
            }
            fields.Add(current.ToString());
            return fields;
        }

        private static string Escape(string text)
        {
            return (text ?? "").Replace("\t", " ").Replace("\r", " ").Replace("\n", " ");
        }
    }
}

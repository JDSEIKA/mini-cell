using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Xml.Linq;

namespace CalcRapido
{
    /// <summary>Tipos de paso que el grabador entiende. Lista cerrada: no hay código arbitrario.</summary>
    public enum RecordedActionKind
    {
        Values = 0,
        Style = 1,
        ColumnWidth = 2,
        RowHeight = 3
    }

    public sealed class RecordedAction
    {
        public RecordedActionKind Kind;
        public string SheetName;
        public int Row1, Col1, Row2, Col2;
        public string Payload;

        public string Describe()
        {
            string range = AddressUtil.CellName(Row1, Col1) + ":" + AddressUtil.CellName(Row2, Col2);
            switch (Kind)
            {
                case RecordedActionKind.Values: return "Valores en " + range;
                case RecordedActionKind.Style: return "Formato en " + range;
                case RecordedActionKind.ColumnWidth: return "Ancho de columna " + (Col1 + 1);
                case RecordedActionKind.RowHeight: return "Alto de fila " + (Row1 + 1);
                default: return "Acción";
            }
        }
    }

    /// <summary>
    /// Grabador de acciones: guarda el resultado de operaciones hechas por el usuario y las
    /// reproduce. No ejecuta código ni toca archivos, red o procesos.
    /// </summary>
    public sealed class ActionRecorder
    {
        public const int MaxSteps = 200;
        public const int MaxCellsPerStep = 50000;

        private readonly List<RecordedAction> _steps = new List<RecordedAction>();

        public bool Recording { get; private set; }
        public bool Replaying { get; private set; }
        public IList<RecordedAction> Steps { get { return _steps; } }

        public void Start()
        {
            _steps.Clear();
            Recording = true;
        }

        public void Stop()
        {
            Recording = false;
        }

        public void Clear()
        {
            _steps.Clear();
        }

        public void RemoveAt(int index)
        {
            if (index >= 0 && index < _steps.Count) _steps.RemoveAt(index);
        }

        private bool CanAdd(Sheet sheet, int r1, int c1, int r2, int c2)
        {
            if (!Recording || Replaying || sheet == null) return false;
            if (_steps.Count >= MaxSteps) return false;
            long cells = (long)(r2 - r1 + 1) * (c2 - c1 + 1);
            return cells > 0 && cells <= MaxCellsPerStep;
        }

        public void RecordValues(Sheet sheet, int r1, int c1, int r2, int c2)
        {
            if (!CanAdd(sheet, r1, c1, r2, c2)) return;
            RecordedAction action = new RecordedAction();
            action.Kind = RecordedActionKind.Values;
            action.SheetName = sheet.Name;
            action.Row1 = r1; action.Col1 = c1; action.Row2 = r2; action.Col2 = c2;
            StringBuilder text = new StringBuilder();
            for (int r = r1; r <= r2; r++)
            {
                if (r > r1) text.Append('\n');
                for (int c = c1; c <= c2; c++)
                {
                    if (c > c1) text.Append('\t');
                    text.Append(Escape(CellText(sheet.GetCell(r, c))));
                }
            }
            action.Payload = text.ToString();
            _steps.Add(action);
        }

        public void RecordStyle(Sheet sheet, int r1, int c1, int r2, int c2)
        {
            if (!CanAdd(sheet, r1, c1, r2, c2)) return;
            Cell first = sheet.GetCell(r1, c1);
            RecordedAction action = new RecordedAction();
            action.Kind = RecordedActionKind.Style;
            action.SheetName = sheet.Name;
            action.Row1 = r1; action.Col1 = c1; action.Row2 = r2; action.Col2 = c2;
            action.Payload = EncodeStyle(first == null ? CellStyle.Default : first.EffectiveStyle);
            _steps.Add(action);
        }

        public void RecordColumnWidth(Sheet sheet, int col, float width)
        {
            if (!CanAdd(sheet, 0, col, 0, col)) return;
            RecordedAction action = new RecordedAction();
            action.Kind = RecordedActionKind.ColumnWidth;
            action.SheetName = sheet.Name;
            action.Row1 = 0; action.Col1 = col; action.Row2 = 0; action.Col2 = col;
            action.Payload = width.ToString("0.##", CultureInfo.InvariantCulture);
            _steps.Add(action);
        }

        public void RecordRowHeight(Sheet sheet, int row, float points)
        {
            if (!CanAdd(sheet, row, 0, row, 0)) return;
            RecordedAction action = new RecordedAction();
            action.Kind = RecordedActionKind.RowHeight;
            action.SheetName = sheet.Name;
            action.Row1 = row; action.Col1 = 0; action.Row2 = row; action.Col2 = 0;
            action.Payload = points.ToString("0.##", CultureInfo.InvariantCulture);
            _steps.Add(action);
        }

        /// <summary>Aplica todos los pasos. Devuelve cuántos se aplicaron.</summary>
        public int Run(Workbook workbook, out string error)
        {
            error = null;
            if (workbook == null) { error = "No hay libro."; return 0; }
            int applied = 0;
            Replaying = true;
            try
            {
                foreach (RecordedAction action in _steps)
                {
                    Sheet sheet = FindSheet(workbook, action.SheetName);
                    if (sheet == null) sheet = workbook.ActiveSheet;
                    if (sheet == null) { error = "No hay hoja activa."; return applied; }
                    if (action.Kind == RecordedActionKind.Values) ApplyValues(sheet, action);
                    else if (action.Kind == RecordedActionKind.Style) ApplyStyle(sheet, action);
                    else if (action.Kind == RecordedActionKind.ColumnWidth)
                        sheet.SetColWidth(action.Col1, ParseFloat(action.Payload));
                    else if (action.Kind == RecordedActionKind.RowHeight)
                        sheet.SetRowHeightPoints(action.Row1, ParseFloat(action.Payload));
                    applied++;
                }
            }
            catch (Exception ex)
            {
                error = ex.Message;
            }
            finally
            {
                Replaying = false;
            }
            return applied;
        }

        private static Sheet FindSheet(Workbook workbook, string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            for (int i = 0; i < workbook.Sheets.Count; i++)
                if (string.Equals(workbook.Sheets[i].Name, name, StringComparison.OrdinalIgnoreCase))
                    return workbook.Sheets[i];
            return null;
        }

        private static void ApplyValues(Sheet sheet, RecordedAction action)
        {
            string[] rows = action.Payload.Split('\n');
            int r2 = Math.Min(action.Row2, action.Row1 + rows.Length - 1);
            for (int r = action.Row1; r <= r2; r++)
            {
                string[] cells = rows[r - action.Row1].Split('\t');
                for (int c = action.Col1; c <= action.Col2 && c - action.Col1 < cells.Length; c++)
                    sheet.SetInput(r, c, Unescape(cells[c - action.Col1]));
            }
        }

        private static void ApplyStyle(Sheet sheet, RecordedAction action)
        {
            CellStyle style = DecodeStyle(action.Payload);
            style.Shared = true;
            for (int r = action.Row1; r <= action.Row2; r++)
                for (int c = action.Col1; c <= action.Col2; c++)
                    sheet.SetStyle(r, c, style);
        }

        private static string CellText(Cell cell)
        {
            if (cell == null) return "";
            if (cell.IsFormula)
            {
                string formula = cell.SourceFormulaText;
                if (string.IsNullOrEmpty(formula)) formula = cell.Formula;
                return string.IsNullOrEmpty(formula) ? "" : "=" + formula;
            }
            return cell.Raw ?? cell.Value.ToDisplayString();
        }

        private static string Escape(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            return text.Replace("\\", "\\\\").Replace("\n", "\\n").Replace("\t", "\\t");
        }

        private static string Unescape(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            StringBuilder result = new StringBuilder(text.Length);
            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] != '\\' || i + 1 >= text.Length) { result.Append(text[i]); continue; }
                i++;
                if (text[i] == 'n') result.Append('\n');
                else if (text[i] == 't') result.Append('\t');
                else result.Append(text[i]);
            }
            return result.ToString();
        }

        private static float ParseFloat(string text)
        {
            float value;
            if (float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value)) return value;
            return 0;
        }

        private static string EncodeStyle(CellStyle style)
        {
            if (style == null) style = CellStyle.Default;
            string[] parts = new string[]
            {
                style.Bold ? "1" : "0",
                style.Italic ? "1" : "0",
                style.Underline ? "1" : "0",
                style.WrapText ? "1" : "0",
                style.Align.ToString(CultureInfo.InvariantCulture),
                ((int)style.Format).ToString(CultureInfo.InvariantCulture),
                style.Decimals.ToString(CultureInfo.InvariantCulture),
                style.FontColor.ToArgb().ToString(CultureInfo.InvariantCulture),
                style.FillColor.IsEmpty ? "" : style.FillColor.ToArgb().ToString(CultureInfo.InvariantCulture),
                ((int)style.Borders).ToString(CultureInfo.InvariantCulture),
                style.FontSize.ToString("0.##", CultureInfo.InvariantCulture),
                style.FontName ?? "Segoe UI",
                style.CustomFormat ?? ""
            };
            return string.Join("\u241F", parts);
        }

        private static CellStyle DecodeStyle(string payload)
        {
            CellStyle style = new CellStyle();
            if (string.IsNullOrEmpty(payload)) return style;
            string[] parts = payload.Split('\u241F');
            if (parts.Length < 13) return style;
            style.SetBold(parts[0] == "1");
            style.SetItalic(parts[1] == "1");
            style.SetUnderline(parts[2] == "1");
            style.SetWrapText(parts[3] == "1");
            style.SetAlign(ParseInt(parts[4]));
            style.SetFormatValue((NumberFormatKind)ParseInt(parts[5]));
            style.SetDecimalsValue(ParseInt(parts[6]));
            style.SetFontColor(System.Drawing.Color.FromArgb(ParseInt(parts[7])));
            if (parts[8].Length > 0) style.SetFillColor(System.Drawing.Color.FromArgb(ParseInt(parts[8])));
            style.SetBorders((BorderFlags)ParseInt(parts[9]));
            style.SetFontSize(ParseFloat(parts[10]));
            style.SetFontName(parts[11]);
            style.SetCustomFormat(parts[12].Length == 0 ? null : parts[12]);
            return style;
        }

        private static int ParseInt(string text)
        {
            int value;
            return int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value) ? value : 0;
        }

        public static string SidecarPath(string workbookPath)
        {
            return string.IsNullOrEmpty(workbookPath) ? null : workbookPath + ".mxactions.xml";
        }

        public void Save(string workbookPath)
        {
            string path = SidecarPath(workbookPath);
            if (path == null) return;
            XElement root = new XElement("Actions");
            foreach (RecordedAction action in _steps)
                root.Add(new XElement("Action",
                    new XAttribute("kind", action.Kind.ToString()),
                    new XAttribute("sheet", action.SheetName ?? ""),
                    new XAttribute("r1", action.Row1), new XAttribute("c1", action.Col1),
                    new XAttribute("r2", action.Row2), new XAttribute("c2", action.Col2),
                    new XAttribute("payload", action.Payload ?? "")));
            new XDocument(root).Save(path);
        }

        public void Load(string workbookPath)
        {
            _steps.Clear();
            string path = SidecarPath(workbookPath);
            if (path == null || !File.Exists(path)) return;
            XDocument doc = XDocument.Load(path);
            if (doc.Root == null) return;
            foreach (XElement element in doc.Root.Elements("Action"))
            {
                RecordedAction action = new RecordedAction();
                string kind = (string)element.Attribute("kind");
                action.Kind = (RecordedActionKind)Enum.Parse(typeof(RecordedActionKind), kind);
                action.SheetName = (string)element.Attribute("sheet");
                action.Row1 = (int)element.Attribute("r1");
                action.Col1 = (int)element.Attribute("c1");
                action.Row2 = (int)element.Attribute("r2");
                action.Col2 = (int)element.Attribute("c2");
                action.Payload = (string)element.Attribute("payload");
                if (_steps.Count < MaxSteps) _steps.Add(action);
            }
        }
    }
}

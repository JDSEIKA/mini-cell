using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Xml.Linq;

namespace MiniCell
{
    /// <summary>Tipos de paso que el grabador entiende. Lista cerrada: no hay código arbitrario.</summary>
    public enum RecordedActionKind
    {
        Values = 0,
        Style = 1,
        ColumnWidth = 2,
        RowHeight = 3,
        Filter = 4,
        Merge = 5,
        Unmerge = 6
    }

    public sealed class RecordedAction
    {
        public RecordedActionKind Kind;
        public string SheetName;
        public int Row1, Col1, Row2, Col2;
        public string Payload;
        public bool TypedValues;
        public int AnchorRow = -1;
        public int AnchorCol = -1;

        public string Describe()
        {
            string range = AddressUtil.CellName(Row1, Col1) + ":" + AddressUtil.CellName(Row2, Col2);
            switch (Kind)
            {
                case RecordedActionKind.Values: return "Valores en " + range;
                case RecordedActionKind.Style: return "Formato en " + range;
                case RecordedActionKind.ColumnWidth: return "Ancho de columna " + (Col1 + 1);
                case RecordedActionKind.RowHeight: return "Alto de fila " + (Row1 + 1);
                case RecordedActionKind.Filter: return "Filtro en " + range;
                case RecordedActionKind.Merge: return "Combinar " + range;
                case RecordedActionKind.Unmerge: return "Separar " + range;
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
        public bool Relative;
        public int AnchorRow = -1;
        public int AnchorCol = -1;
        public int ReplayAnchorRow = -1;
        public int ReplayAnchorCol = -1;
        public bool Replaying { get; private set; }
        public int DiscardedSteps { get; private set; }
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

        private void Mark(RecordedAction action)
        {
            if (Relative) { action.AnchorRow = AnchorRow; action.AnchorCol = AnchorCol; }
        }

        public void SetAnchor(int row, int col)
        {
            if (Recording && !Replaying && _steps.Count == 0 && AnchorRow < 0)
            {
                AnchorRow = row; AnchorCol = col;
            }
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
            action.TypedValues = true;
            action.SheetName = sheet.Name;
            action.Row1 = r1; action.Col1 = c1; action.Row2 = r2; action.Col2 = c2;
            StringBuilder text = new StringBuilder();
            for (int r = r1; r <= r2; r++)
            {
                if (r > r1) text.Append('\n');
                for (int c = c1; c <= c2; c++)
                {
                    if (c > c1) text.Append('\t');
                    text.Append(CellPayload(sheet.GetCell(r, c)));
                }
            }
            action.Payload = text.ToString();
            Mark(action);
            _steps.Add(action);
        }


        public void RecordFilter(Sheet sheet)
        {
            if (!Recording || Replaying || sheet == null) return;
            if (_steps.Count >= MaxSteps) return;
            RecordedAction action = new RecordedAction();
            action.Kind = RecordedActionKind.Filter;
            action.SheetName = sheet.Name;
            action.Row1 = 0; action.Col1 = 0; action.Row2 = 0; action.Col2 = 0;
            StringBuilder payload = new StringBuilder();
            payload.Append(sheet.AutoFilterRef ?? "").Append('|');
            bool first = true;
            foreach (int row in sheet.HiddenRows)
            {
                if (!first) payload.Append(',');
                payload.Append(row.ToString(CultureInfo.InvariantCulture));
                first = false;
            }
            action.Payload = payload.ToString();
            Mark(action);
            _steps.Add(action);
        }

        public void RecordMerge(Sheet sheet, MergeRange range, bool add)
        {
            if (!CanAdd(sheet, range.Row1, range.Col1, range.Row2, range.Col2)) return;
            RecordedAction action = new RecordedAction();
            action.Kind = add ? RecordedActionKind.Merge : RecordedActionKind.Unmerge;
            action.SheetName = sheet.Name;
            action.Row1 = range.Row1; action.Col1 = range.Col1; action.Row2 = range.Row2; action.Col2 = range.Col2;
            if (Relative) { action.AnchorRow = AnchorRow; action.AnchorCol = AnchorCol; }
            Mark(action);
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
            Mark(action);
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
            Mark(action);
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
            Mark(action);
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
                    if (sheet == null) { DiscardedSteps++; continue; }
                    int dr = 0, dc = 0;
                    if (Relative && action.AnchorRow >= 0 && ReplayAnchorRow >= 0)
                    {
                        dr = ReplayAnchorRow - action.AnchorRow;
                        dc = ReplayAnchorCol - action.AnchorCol;
                    }
                    if (action.Kind == RecordedActionKind.Values) ApplyValues(sheet, action, dr, dc);
                    else if (action.Kind == RecordedActionKind.Style) ApplyStyle(sheet, action, dr, dc);
                    else if (action.Kind == RecordedActionKind.ColumnWidth)
                        sheet.SetColWidth(action.Col1, ParseFloat(action.Payload));
                    else if (action.Kind == RecordedActionKind.RowHeight)
                        sheet.SetRowHeightPoints(action.Row1, ParseFloat(action.Payload));
                    else if (action.Kind == RecordedActionKind.Filter) ApplyFilter(sheet, action);
                    else if (action.Kind == RecordedActionKind.Merge)
                        sheet.AddMerge(new MergeRange(action.Row1 + dr, action.Col1 + dc, action.Row2 + dr, action.Col2 + dc));
                    else if (action.Kind == RecordedActionKind.Unmerge)
                        sheet.RemoveMergeAt(action.Row1 + dr, action.Col1 + dc);
                    else { DiscardedSteps++; continue; }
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


        private static void ApplyFilter(Sheet sheet, RecordedAction action)
        {
            string payload = action.Payload ?? "";
            int bar = payload.IndexOf('|');
            sheet.AutoFilterRef = bar < 0 ? payload : payload.Substring(0, bar);
            sheet.HiddenRows.Clear();
            if (bar >= 0 && bar + 1 < payload.Length)
            {
                string[] parts = payload.Substring(bar + 1).Split(',');
                for (int i = 0; i < parts.Length; i++)
                {
                    int row;
                    if (int.TryParse(parts[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out row))
                        sheet.HiddenRows.Add(row);
                }
            }
            sheet.RowsDirty = true;
        }
        private static bool TryReadCoord(XElement element, string name, int limit, out int value)
        {
            value = 0;
            XAttribute attribute = element.Attribute(name);
            if (attribute == null) return false;
            int parsed;
            if (!int.TryParse(attribute.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed)) return false;
            value = Math.Max(0, Math.Min(limit - 1, parsed));
            return true;
        }

        private static Sheet FindSheet(Workbook workbook, string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            for (int i = 0; i < workbook.Sheets.Count; i++)
                if (string.Equals(workbook.Sheets[i].Name, name, StringComparison.OrdinalIgnoreCase))
                    return workbook.Sheets[i];
            return null;
        }

        private static void ApplyValues(Sheet sheet, RecordedAction action, int dr, int dc)
        {
            string[] rows = action.Payload.Split('\n');
            int r2 = Math.Min(action.Row2 + dr, action.Row1 + dr + rows.Length - 1);
            for (int r = action.Row1 + dr; r <= r2; r++)
            {
                string[] cells = rows[r - action.Row1 - dr].Split('\t');
                for (int c = action.Col1 + dc; c <= action.Col2 + dc && c - action.Col1 - dc < cells.Length; c++)
                {
                    string value = Unescape(cells[c - action.Col1 - dc]);
                    if (!action.TypedValues || value.Length == 0)
                    {
                        sheet.SetInput(r, c, value);
                        continue;
                    }
                    char kind = value[0];
                    string body = value.Substring(1);
                    if (kind == 'T') sheet.SetTextLiteral(r, c, body);
                    else if (kind == 'N')
                    {
                        double number;
                        if (double.TryParse(body, NumberStyles.Float, CultureInfo.InvariantCulture, out number))
                            sheet.SetNumber(r, c, number);
                    }
                    else if (kind == 'B') sheet.SetInput(r, c, body == "1" ? "VERDADERO" : "FALSO");
                    else if (kind == 'E') sheet.SetError(r, c, body);
                    else if (kind == 'F') sheet.SetInput(r, c, body);
                    else if (kind == 'Z') sheet.SetInput(r, c, "");
                    else sheet.SetInput(r, c, value);
                }
            }
        }

        private static string CellPayload(Cell cell)
        {
            if (cell == null) return "Z";
            if (cell.IsFormula)
            {
                string formula = cell.SourceFormulaText;
                if (string.IsNullOrEmpty(formula)) formula = cell.Formula;
                return "F" + Escape("=" + (formula ?? ""));
            }
            CellValue value = cell.Value;
            if (value.Kind == ValueKind.Text) return "T" + Escape(cell.Raw ?? value.Text ?? "");
            if (value.Kind == ValueKind.Number) return "N" + value.Number.ToString("R", CultureInfo.InvariantCulture);
            if (value.Kind == ValueKind.Bool) return "B" + (value.Bool ? "1" : "0");
            if (value.Kind == ValueKind.Error) return "E" + Escape(value.Error ?? "");
            return "Z";
        }

        private static void ApplyStyle(Sheet sheet, RecordedAction action, int dr, int dc)
        {
            CellStyle style = DecodeStyle(action.Payload);
            style.Shared = true;
            for (int r = action.Row1 + dr; r <= action.Row2 + dr; r++)
                for (int c = action.Col1 + dc; c <= action.Col2 + dc; c++)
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
                    new XAttribute("payload", action.Payload ?? ""),
                    new XAttribute("typed", action.TypedValues ? "1" : "0")));
            string full = Path.GetFullPath(path);
            string temp = full + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                new XDocument(root).Save(temp);
                if (File.Exists(full)) File.Replace(temp, full, null, true);
                else File.Move(temp, full);
            }
            finally
            {
                try { if (File.Exists(temp)) File.Delete(temp); } catch (Exception caught) { Diagnostics.NoteOnce("limpieza del sidecar", caught); }
            }
        }

        public void Load(string workbookPath)
        {
            _steps.Clear();
            DiscardedSteps = 0;
            string path = SidecarPath(workbookPath);
            if (path == null || !File.Exists(path)) return;
            FileInfo info = new FileInfo(path);
            if (info.Length > 4L * 1024 * 1024) return;
            XDocument doc;
            using (FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (System.Xml.XmlReader reader = System.Xml.XmlReader.Create(stream, new System.Xml.XmlReaderSettings
            {
                DtdProcessing = System.Xml.DtdProcessing.Prohibit,
                XmlResolver = null,
                MaxCharactersInDocument = 4L * 1024 * 1024
            }))
                doc = XDocument.Load(reader);
            if (doc.Root == null) return;
            foreach (XElement element in doc.Root.Elements("Action"))
            {
                RecordedAction action = new RecordedAction();
                string kind = (string)element.Attribute("kind");
                RecordedActionKind parsed;
                if (!Enum.TryParse<RecordedActionKind>(kind, out parsed) || !Enum.IsDefined(typeof(RecordedActionKind), parsed))
                { DiscardedSteps++; continue; }
                action.Kind = parsed;
                action.SheetName = (string)element.Attribute("sheet");
                int row1, col1, row2, col2;
                if (!TryReadCoord(element, "r1", Limits.MaxRows, out row1) ||
                    !TryReadCoord(element, "c1", Limits.MaxCols, out col1) ||
                    !TryReadCoord(element, "r2", Limits.MaxRows, out row2) ||
                    !TryReadCoord(element, "c2", Limits.MaxCols, out col2))
                { DiscardedSteps++; continue; }
                action.Row1 = row1; action.Col1 = col1; action.Row2 = row2; action.Col2 = col2;
                action.Payload = (string)element.Attribute("payload");
                action.TypedValues = string.Equals((string)element.Attribute("typed"), "1", StringComparison.Ordinal);
                long area = (long)(action.Row2 - action.Row1 + 1) * (action.Col2 - action.Col1 + 1);
                if (area <= 0 || area > MaxCellsPerStep) { DiscardedSteps++; continue; }
                if (_steps.Count < MaxSteps) _steps.Add(action);
                else DiscardedSteps++;
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace MiniCell
{
    /// <summary>
    /// Importación y exportación ODS básica. Conserva hojas, valores, fórmulas
    /// simples, fechas, horas, booleanos y combinaciones. No conserva estilos
    /// avanzados, gráficos, tablas dinámicas ni macros.
    /// </summary>
    public static class OdsIO
    {
        private static readonly XNamespace Office = "urn:oasis:names:tc:opendocument:xmlns:office:1.0";
        private static readonly XNamespace Table = "urn:oasis:names:tc:opendocument:xmlns:table:1.0";
        private static readonly XNamespace Text = "urn:oasis:names:tc:opendocument:xmlns:text:1.0";
        private static readonly XNamespace Manifest = "urn:oasis:names:tc:opendocument:xmlns:manifest:1.0";
        private const long MaxEntryBytes = 192L * 1024 * 1024;
        private const long MaxTotalBytes = 384L * 1024 * 1024;
        private const long MaxFileBytes = 120L * 1024 * 1024;
        private const int MaxEntries = 10000;
        private const int MaxCells = 2000000;
        private const long MaxExportCells = 2000000;

        public static Workbook Load(string path, Func<bool> isCancelled = null)
        {
            if (isCancelled != null && isCancelled()) throw new OperationCanceledException();
            try
            {
                FileInfo fileInfo = new FileInfo(path);
                if (fileInfo.Length > MaxFileBytes)
                    throw new FileFormatException("El archivo ODS es demasiado grande.");
                using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
                using (ZipArchive zip = new ZipArchive(fs, ZipArchiveMode.Read))
                {
                    if (zip.Entries.Count > MaxEntries)
                        throw new FileFormatException("El ODS contiene demasiadas partes.");
                    ZipArchiveEntry content = zip.GetEntry("content.xml");
                    if (content == null) throw new FileFormatException("El ODS no contiene content.xml.");
                    long total = 0;
                    foreach (ZipArchiveEntry entry in zip.Entries)
                    {
                        if (entry.Length > MaxEntryBytes) throw new FileFormatException("Una parte del ODS es demasiado grande.");
                        if (entry.Length > 16L * 1024 * 1024 && entry.CompressedLength > 0 && entry.Length / entry.CompressedLength > 500)
                            throw new FileFormatException("Una parte del ODS tiene una compresión sospechosa.");
                        total += entry.Length;
                        if (total > MaxTotalBytes) throw new FileFormatException("El ODS descomprimido es demasiado grande.");
                    }
                    XDocument doc = ReadXml(content);
                    Workbook wb = new Workbook();
                    wb.Sheets.Clear();
                    XElement spreadsheet = doc.Root == null ? null : doc.Root.Element(Office + "body");
                    spreadsheet = spreadsheet == null ? null : spreadsheet.Element(Office + "spreadsheet");
                    if (spreadsheet == null) throw new FileFormatException("El ODS no contiene una hoja de cálculo.");
                    int cells = 0;
                    foreach (XElement table in spreadsheet.Elements(Table + "table"))
                    {
                        if (isCancelled != null && isCancelled()) throw new OperationCanceledException();
                        string name = (string)table.Attribute(Table + "name");
                        Sheet sheet = wb.AddSheet(string.IsNullOrEmpty(name) ? "Hoja" : name);
                        Dictionary<string, DataValidationRule> validations = ReadValidations(table);
                        int row = 0;
                        foreach (XElement rowElement in table.Elements(Table + "table-row"))
                        {
                            if (isCancelled != null && isCancelled()) throw new OperationCanceledException();
                            if (row >= Limits.MaxRows) break;
                            int rowRepeat = Repeat(rowElement.Attribute(Table + "number-rows-repeated"), 1);
                            // LibreOffice rellena el final de la hoja con miles de
                            // filas vacías repetidas: se saltan sin contarlas.
                            if (rowRepeat > 1 && !RowHasContent(rowElement))
                            {
                                row = (int)Math.Min((long)Limits.MaxRows, (long)row + rowRepeat);
                                continue;
                            }
                            for (int rr = 0; rr < rowRepeat && row < Limits.MaxRows; rr++)
                            {
                                int col = 0;
                                foreach (XElement cell in rowElement.Elements())
                                {
                                    if (cell.Name != Table + "table-cell" &&
                                        cell.Name != Table + "covered-table-cell") continue;
                                    if (col >= Limits.MaxCols) break;
                                    int colRepeat = Repeat(cell.Attribute(Table + "number-columns-repeated"), 1);
                                    bool covered = cell.Name == Table + "covered-table-cell";
                                    bool blank = IsBlankCell(cell);
                                    if ((covered || blank) && colRepeat > 1)
                                    {
                                        col = (int)Math.Min((long)Limits.MaxCols, (long)col + colRepeat);
                                        continue;
                                    }
                                    for (int cc = 0; cc < colRepeat && col < Limits.MaxCols; cc++)
                                    {
                                        if (++cells > MaxCells) throw new FileFormatException("El ODS tiene demasiadas celdas.");
                                        ReadCell(sheet, row, col, cell);
                                        string validationName = (string)cell.Attribute(Table + "content-validation-name");
                                        DataValidationRule validation;
                                        if (!string.IsNullOrEmpty(validationName) && validations.TryGetValue(validationName, out validation))
                                        {
                                            DataValidationRule cellRule = validation.Clone();
                                            cellRule.Row1 = cellRule.Row2 = row;
                                            cellRule.Col1 = cellRule.Col2 = col;
                                            sheet.Validations.Add(cellRule);
                                        }
                                        col++;
                                    }
                                }
                                row++;
                            }
                        }
                        sheet.RebuildMergeLookup();
                        sheet.RecalculateUsedRange();
                    }
                    if (wb.Sheets.Count == 0) wb.AddSheet("Hoja1");
                    wb.ActiveSheetIndex = 0;
                    wb.Recalculate();
                    wb.AddLoadWarning("ODS importado en modo básico; estilos, gráficos y objetos avanzados pueden no conservarse.");
                    return wb;
                }
            }
            catch (OperationCanceledException) { throw; }
            catch (FileFormatException) { throw; }
            catch (InvalidDataException) { throw new FileFormatException("El archivo ODS no es un paquete válido."); }
            catch (Exception ex) { throw new FileFormatException("No se pudo abrir el ODS: " + ex.Message); }
        }

        private static XDocument ReadXml(ZipArchiveEntry entry)
        {
            using (Stream input = entry.Open())
                return SafeXml.Load(input, MaxEntryBytes);
        }

        private static int Repeat(XAttribute attribute, int fallback)
        {
            if (attribute == null) return fallback;
            int value;
            return int.TryParse(attribute.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out value) && value > 0
                ? Math.Min(value, 100000) : fallback;
        }

        /// <summary>
        /// Celda sin contenido: solo lleva repeticiones o estilo, de modo que
        /// no aporta datos y no debe consumir el presupuesto de celdas.
        /// </summary>
        private static bool IsBlankCell(XElement cell)
        {
            foreach (XAttribute attribute in cell.Attributes())
            {
                if (attribute.Name == Table + "style-name" ||
                    attribute.Name == Table + "number-columns-repeated" ||
                    attribute.Name == Table + "number-columns-spanned" ||
                    attribute.Name == Table + "number-rows-spanned") continue;
                return false;
            }
            if (cell.HasElements) return false;
            return string.IsNullOrEmpty(cell.Value);
        }

        private static bool RowHasContent(XElement rowElement)
        {
            foreach (XElement cell in rowElement.Elements())
            {
                if (cell.Name != Table + "table-cell" &&
                    cell.Name != Table + "covered-table-cell") continue;
                if (!IsBlankCell(cell)) return true;
            }
            return false;
        }

        private static Dictionary<string, DataValidationRule> ReadValidations(XElement table)
        {
            Dictionary<string, DataValidationRule> result =
                new Dictionary<string, DataValidationRule>(StringComparer.OrdinalIgnoreCase);
            if (table == null) return result;
            foreach (XElement validation in table.Elements(Table + "content-validation"))
            {
                string name = (string)validation.Attribute(Table + "name");
                if (string.IsNullOrEmpty(name)) continue;
                DataValidationRule rule = new DataValidationRule();
                rule.AllowBlank = !string.Equals((string)validation.Attribute(Table + "allow-empty-cell"),
                    "false", StringComparison.OrdinalIgnoreCase);
                string condition = (string)validation.Attribute(Table + "condition") ?? "";
                rule.Condition = condition;
                int start = condition.IndexOf("cell-content-is-in-list", StringComparison.OrdinalIgnoreCase);
                if (start >= 0)
                {
                    int open = condition.IndexOf('(', start);
                    int close = condition.LastIndexOf(')');
                    if (open >= 0 && close > open)
                    {
                        string body = condition.Substring(open + 1, close - open - 1);
                        MatchCollection quoted = Regex.Matches(body, "\"([^\"]*)\"");
                        foreach (Match match in quoted) rule.Items.Add(match.Groups[1].Value);
                        if (rule.Items.Count == 0)
                        {
                            string range = body.Replace("[", "").Replace("]", "").Replace(".", "").Trim();
                            if (range.Length > 0) rule.SourceRange = range.Replace(";", ":");
                        }
                    }
                }
                rule.Type = "list";
                result[name] = rule;
            }
            return result;
        }


        private static void ReadCell(Sheet sheet, int row, int col, XElement cell)
        {
            int spanCols = Repeat(cell.Attribute(Table + "number-columns-spanned"), 1);
            int spanRows = Repeat(cell.Attribute(Table + "number-rows-spanned"), 1);
            if ((spanCols > 1 || spanRows > 1) && row + spanRows <= Limits.MaxRows &&
                col + spanCols <= Limits.MaxCols)
                if (sheet.Merges.Count < 10000) sheet.Merges.Add(new MergeRange(row, col, row + spanRows - 1, col + spanCols - 1));
            string formula = (string)cell.Attribute(Table + "formula");
            string type = (string)cell.Attribute(Office + "value-type");
            string text = CellText(cell);
            if (!string.IsNullOrEmpty(formula))
            {
                string translated = TranslateFormula(formula);
                if (!string.IsNullOrEmpty(translated))
                {
                    sheet.SetInput(row, col, translated);
                    return;
                }
                if (sheet.Workbook != null)
                    sheet.Workbook.AddLoadWarning("Fórmula ODS no traducida; se conservó el valor almacenado.");
            }
            if (type == "float" || type == "percentage" || type == "currency")
            {
                double value;
                if (double.TryParse((string)cell.Attribute(Office + "value"), NumberStyles.Float,
                    CultureInfo.InvariantCulture, out value))
                {
                    sheet.SetNumber(row, col, value);
                    return;
                }
            }
            if (type == "boolean")
            {
                string b = (string)cell.Attribute(Office + "boolean-value");
                sheet.SetInput(row, col, string.Equals(b, "true", StringComparison.OrdinalIgnoreCase) ? "VERDADERO" : "FALSO");
                return;
            }
            if (type == "date")
            {
                DateTime date;
                if (DateTime.TryParse((string)cell.Attribute(Office + "date-value"), CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out date))
                {
                    double serial;
                    try { serial = date.ToOADate(); }
                    catch (ArgumentException) { serial = double.NaN; }
                    catch (OverflowException) { serial = double.NaN; }
                    if (double.IsNaN(serial))
                    {
                        sheet.SetTextLiteral(row, col, date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
                        return;
                    }
                    sheet.SetNumber(row, col, serial -
                        (sheet.Workbook != null ? sheet.Workbook.DateOffset : 0.0));
                    Cell c = sheet.GetCell(row, col);
                    if (c != null)
                    {
                        CellStyle style = c.EffectiveStyle.Clone();
                        style.SetFormatValue(NumberFormatKind.Date);
                        sheet.SetStyle(row, col, style);
                    }
                    return;
                }
            }
            if (type == "time")
            {
                TimeSpan time;
                if (TryParseOdfTime((string)cell.Attribute(Office + "time-value"), out time))
                {
                    sheet.SetNumber(row, col, time.TotalDays);
                    Cell c = sheet.GetCell(row, col);
                    if (c != null)
                    {
                        CellStyle style = c.EffectiveStyle.Clone();
                        style.SetFormatValue(NumberFormatKind.Time);
                        sheet.SetStyle(row, col, style);
                    }
                    return;
                }
            }
            if (text.Length > 0)
            {
                if (text[0] == '#') sheet.SetError(row, col, text);
                else sheet.SetTextLiteral(row, col, text);
            }
        }

        private static bool TryParseOdfTime(string text, out TimeSpan time)
        {
            time = TimeSpan.Zero;
            if (string.IsNullOrEmpty(text)) return false;
            if (text.StartsWith("PT", StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    // Formato ISO 8601 de duración usado por ODF: PT12H30M00S.
                    int h = 0, m = 0; double s = 0;
                    string body = text.Substring(2);
                    int hPos = body.IndexOf('H');
                    if (hPos > 0) { int.TryParse(body.Substring(0, hPos), out h); body = body.Substring(hPos + 1); }
                    int mPos = body.IndexOf('M');
                    if (mPos > 0) { int.TryParse(body.Substring(0, mPos), out m); body = body.Substring(mPos + 1); }
                    int sPos = body.IndexOf('S');
                    if (sPos > 0) double.TryParse(body.Substring(0, sPos), NumberStyles.Float,
                        CultureInfo.InvariantCulture, out s);
                    time = new TimeSpan(h, m, 0) + TimeSpan.FromSeconds(s);
                    return true;
                }
                catch { return false; }
            }
            return TimeSpan.TryParse(text, CultureInfo.InvariantCulture, out time);
        }

        private static string CellText(XElement cell)
        {
            StringBuilder sb = new StringBuilder();
            foreach (XElement p in cell.Descendants(Text + "p"))
            {
                if (sb.Length > 0) sb.Append('\n');
                foreach (XNode node in p.Nodes())
                {
                    XText text = node as XText;
                    if (text != null) sb.Append(text.Value);
                    else
                    {
                        XElement element = node as XElement;
                        if (element != null && element.Name == Text + "line-break") sb.Append('\n');
                    }
                }
            }
            return sb.ToString();
        }

        private static string TranslateFormula(string formula)
        {
            string f = formula ?? "";
            if (f.StartsWith("of:=", StringComparison.OrdinalIgnoreCase)) f = f.Substring(4);
            else if (f.StartsWith("=", StringComparison.Ordinal)) f = f.Substring(1);
            f = f.Replace("[.", "").Replace(":.", ":").Replace("]", "").Replace("[", "");
            return f.Length == 0 ? null : "=" + f;
        }

        public static void Save(Workbook wb, string path)
        {
            string dir = Path.GetDirectoryName(Path.GetFullPath(path));
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir))
                throw new DirectoryNotFoundException("No existe la carpeta de destino.");
            AtomicIO.Save(path, delegate(string temp)
            {
                using (FileStream fs = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                using (ZipArchive zip = new ZipArchive(fs, ZipArchiveMode.Create))
                {
                    ZipArchiveEntry mime = zip.CreateEntry("mimetype", CompressionLevel.NoCompression);
                    using (StreamWriter sw = new StreamWriter(mime.Open(), new UTF8Encoding(false)))
                        sw.Write("application/vnd.oasis.opendocument.spreadsheet");
                    WriteXml(zip, "content.xml", BuildContent(wb));
                    WriteXml(zip, "styles.xml", BuildStyles());
                    WriteXml(zip, "meta.xml", BuildMeta());
                    WriteXml(zip, "META-INF/manifest.xml", BuildManifest());
                }
            });
        }

        private static void WriteXml(ZipArchive zip, string name, XDocument document)
        {
            ZipArchiveEntry entry = zip.CreateEntry(name, CompressionLevel.Optimal);
            using (Stream output = entry.Open())
            using (XmlWriter writer = XmlWriter.Create(output, new XmlWriterSettings
            {
                Encoding = new UTF8Encoding(false),
                Indent = false,
                OmitXmlDeclaration = false
            }))
                document.Save(writer);
        }

        private static XDocument BuildContent(Workbook wb)
        {
            XElement spreadsheet = new XElement(Office + "spreadsheet");
            foreach (Sheet sheet in wb.Sheets)
            {
                XElement table = new XElement(Table + "table", new XAttribute(Table + "name", sheet.Name ?? "Hoja"));
                int lastRow = Math.Max(0, sheet.UsedMaxRow);
                int lastCol = Math.Max(0, sheet.UsedMaxCol);
                if ((long)(lastRow + 1) * (lastCol + 1) > MaxExportCells)
                    throw new FileFormatException("El área usada es demasiado grande para exportarla a ODS.");
                List<XElement> rows = new List<XElement>();
                for (int row = 0; row <= lastRow; row++)
                {
                    XElement rowElement = new XElement(Table + "table-row");
                    for (int col = 0; col <= lastCol; col++)
                    {
                        Cell cell = sheet.GetCell(row, col);
                        rowElement.Add(BuildCell(cell, sheet.Workbook != null ? sheet.Workbook.DateOffset : 0.0));
                    }
                    rows.Add(rowElement);
                    table.Add(rowElement);
                }
                foreach (MergeRange merge in sheet.Merges)
                {
                    int r1 = Math.Max(0, merge.Row1), c1 = Math.Max(0, merge.Col1);
                    int r2 = Math.Min(lastRow, merge.Row2), c2 = Math.Min(lastCol, merge.Col2);
                    if (r1 > r2 || c1 > c2) continue;
                    List<XElement> topCells = new List<XElement>(rows[r1].Elements(Table + "table-cell"));
                    if (c1 >= topCells.Count) continue;
                    XElement master = topCells[c1];
                    master.SetAttributeValue(Table + "number-columns-spanned", (c2 - c1 + 1).ToString(CultureInfo.InvariantCulture));
                    master.SetAttributeValue(Table + "number-rows-spanned", (r2 - r1 + 1).ToString(CultureInfo.InvariantCulture));
                    for (int row = r1; row <= r2; row++)
                    {
                        List<XElement> cells = new List<XElement>(rows[row].Elements(Table + "table-cell"));
                        for (int col = c1; col <= c2; col++)
                        {
                            if (row == r1 && col == c1) continue;
                            if (col >= cells.Count) continue;
                            XElement oldCell = cells[col];
                            XElement coveredCell = new XElement(Table + "covered-table-cell",
                                oldCell.Attributes().Where(a => !a.Name.LocalName.StartsWith("number-columns-spanned", StringComparison.Ordinal) &&
                                    !a.Name.LocalName.StartsWith("number-rows-spanned", StringComparison.Ordinal)),
                                oldCell.Nodes());
                            oldCell.ReplaceWith(coveredCell);
                        }
                    }
                }
                WriteValidations(table, rows, sheet, lastRow, lastCol);
                spreadsheet.Add(table);
            }
            return new XDocument(new XElement(Office + "document-content",
                new XAttribute(XNamespace.Xmlns + "office", Office),
                new XAttribute(XNamespace.Xmlns + "table", Table),
                new XAttribute(XNamespace.Xmlns + "text", Text),
                new XElement(Office + "body", spreadsheet)));
        }

        private static XElement BuildCell(Cell cell, double dateOffset)
        {
            XElement element = new XElement(Table + "table-cell");
            if (cell == null) return element;
            CellValue value = cell.Value;
            if (cell.IsFormula)
            {
                string formula = FormulaToOdf(cell.Formula);
                if (formula != null) element.SetAttributeValue(Table + "formula", formula);
                AddValue(element, value, cell.EffectiveStyle, dateOffset);
                return element;
            }
            AddValue(element, value, cell.EffectiveStyle, dateOffset);
            return element;
        }

        private static void AddValue(XElement element, CellValue value, CellStyle style, double dateOffset)
        {
            if (value.Kind == ValueKind.Number)
            {
                if (style != null && style.Format == NumberFormatKind.Date &&
                    value.Number + dateOffset >= 0 && value.Number + dateOffset <= 2958465)
                {
                    element.SetAttributeValue(Office + "value-type", "date");
                    DateTime date = DateTime.FromOADate(value.Number + dateOffset);
                    element.SetAttributeValue(Office + "date-value",
                        date.TimeOfDay.TotalSeconds == 0
                            ? date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                            : date.ToString("yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture));
                }
                else if (style != null && style.Format == NumberFormatKind.Time &&
                    value.Number >= 0 && value.Number < 2)
                {
                    element.SetAttributeValue(Office + "value-type", "time");
                    TimeSpan duration = TimeSpan.FromDays(value.Number);
                    element.SetAttributeValue(Office + "time-value",
                        "PT" + ((int)duration.TotalHours).ToString(CultureInfo.InvariantCulture) + "H" +
                        duration.Minutes.ToString(CultureInfo.InvariantCulture) + "M" +
                        duration.Seconds.ToString(CultureInfo.InvariantCulture) + "S");
                }
                else
                {
                    element.SetAttributeValue(Office + "value-type", "float");
                    element.SetAttributeValue(Office + "value", value.Number.ToString("R", CultureInfo.InvariantCulture));
                }
            }
            else if (value.Kind == ValueKind.Bool)
            {
                element.SetAttributeValue(Office + "value-type", "boolean");
                element.SetAttributeValue(Office + "boolean-value", value.Bool ? "true" : "false");
            }
            else if (value.Kind == ValueKind.Text && !string.IsNullOrEmpty(value.Text))
            {
                element.SetAttributeValue(Office + "value-type", "string");
                element.Add(new XElement(Text + "p", OdsText(value.Text)));
            }
            else if (value.Kind == ValueKind.Error)
            {
                element.SetAttributeValue(Office + "value-type", "string");
                element.Add(new XElement(Text + "p", value.Error));
            }
        }

        private static string OdsText(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            StringBuilder result = new StringBuilder(text.Length);
            for (int i = 0; i < text.Length; i++)
            {
                char ch = text[i];
                if (System.Xml.XmlConvert.IsXmlChar(ch) || ch == '\t' || ch == '\n' || ch == '\r') result.Append(ch);
                else if (char.IsHighSurrogate(ch) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
                    { result.Append(ch); result.Append(text[++i]); }
                else result.Append('\uFFFD');
            }
            return result.ToString();
        }

        private static string FormulaToOdf(string formula)
        {
            if (string.IsNullOrEmpty(formula)) return null;
            string f = formula.TrimStart('=');
            List<string> literals = new List<string>();
            f = Regex.Replace(f, "\"(?:[^\"]|\"\")*\"", delegate(Match m)
            {
                literals.Add(m.Value);
                return "\uE000" + (literals.Count - 1).ToString(CultureInfo.InvariantCulture) + "\uE001";
            });
            Regex refs = new Regex(@"(?<![A-Za-z0-9_\]])(\$?[A-Z]{1,3}\$?\d+)(?::(\$?[A-Z]{1,3}\$?\d+))?(?![A-Za-z0-9_(])");
            f = refs.Replace(f, delegate(Match m)
            {
                string first = m.Groups[1].Value;
                if (m.Groups[2].Success)
                    return "[." + first + ":." + m.Groups[2].Value + "]";
                return "[." + first + "]";
            });
            for (int i = 0; i < literals.Count; i++)
                f = f.Replace("\uE000" + i.ToString(CultureInfo.InvariantCulture) + "\uE001", literals[i]);
            return "of:=" + f;
        }

        public static bool HasLossyContent(Workbook wb)
        {
            if (wb == null) return false;
            foreach (Sheet sheet in wb.Sheets)
            {
                if (sheet.Images.Count > 0 || sheet.Charts.Count > 0 || sheet.Shapes.Count > 0 ||
                    sheet.Slicers.Count > 0 || sheet.TableFormats.Count > 0 ||
                    sheet.PivotRanges.Count > 0 || sheet.ConditionalFormats.Count > 0 ||
                    sheet.Validations.Count > 0) return true;
                foreach (CellEntry entry in sheet.Cells.Entries)
                    if (!entry.Cell.EffectiveStyle.IsDefault()) return true;
            }
            return false;
        }

        private static void WriteValidations(XElement table, List<XElement> rows, Sheet sheet, int lastRow, int lastCol)
        {
            if (sheet == null || sheet.Validations.Count == 0) return;
            int index = 0;
            foreach (DataValidationRule rule in sheet.Validations)
            {
                if (rule.Items.Count == 0 && string.IsNullOrEmpty(rule.SourceRange) && string.IsNullOrEmpty(rule.Condition)) continue;
                string name = "Val" + (++index).ToString(CultureInfo.InvariantCulture);
                string condition;
                if (!string.IsNullOrEmpty(rule.Condition))
                    condition = rule.Condition;
                else if (rule.Items.Count > 0)
                {
                    StringBuilder list = new StringBuilder("of:cell-content-is-in-list(");
                    for (int i = 0; i < rule.Items.Count; i++)
                    {
                        if (i > 0) list.Append(';');
                        list.Append('"').Append((rule.Items[i] ?? "").Replace("\"", "\"\"")).Append('"');
                    }
                    condition = list.Append(')').ToString();
                }
                else
                {
                    string range = rule.SourceRange.Replace("$", "");
                    int bang = range.LastIndexOf('!');
                    if (bang >= 0) range = range.Substring(bang + 1);
                    string[] parts = range.Split(':');
                    condition = "of:cell-content-is-in-list([." + parts[0] + (parts.Length > 1 ? ":." + parts[1] : "") + "])";
                }
                XElement validation = new XElement(Table + "content-validation",
                    new XAttribute(Table + "name", name),
                    new XAttribute(Table + "condition", condition),
                    new XAttribute(Table + "allow-empty-cell", rule.AllowBlank ? "true" : "false"));
                table.AddFirst(validation);
                int r1 = Math.Max(0, Math.Min(rule.Row1, rule.Row2));
                int r2 = Math.Min(lastRow, Math.Max(rule.Row1, rule.Row2));
                int c1 = Math.Max(0, Math.Min(rule.Col1, rule.Col2));
                int c2 = Math.Min(lastCol, Math.Max(rule.Col1, rule.Col2));
                for (int r = r1; r <= r2 && r < rows.Count; r++)
                {
                    List<XElement> cells = rows[r].Elements().Where(e =>
                        e.Name == Table + "table-cell" || e.Name == Table + "covered-table-cell").ToList();
                    for (int c = c1; c <= c2 && c < cells.Count; c++)
                        cells[c].SetAttributeValue(Table + "content-validation-name", name);
                }
            }
        }
        private static XDocument BuildStyles()
        {
            return new XDocument(new XElement(Office + "document-styles",
                new XAttribute(XNamespace.Xmlns + "office", Office),
                new XElement(Office + "styles")));
        }

        private static XDocument BuildMeta()
        {
            return new XDocument(new XElement(Office + "document-meta",
                new XAttribute(XNamespace.Xmlns + "office", Office),
                new XElement(Office + "meta")));
        }

        private static XDocument BuildManifest()
        {
            return new XDocument(new XElement(Manifest + "manifest",
                new XAttribute(XNamespace.Xmlns + "manifest", Manifest),
                new XElement(Manifest + "file-entry", new XAttribute(Manifest + "full-path", "/"),
                    new XAttribute(Manifest + "media-type", "application/vnd.oasis.opendocument.spreadsheet")),
                new XElement(Manifest + "file-entry", new XAttribute(Manifest + "full-path", "content.xml"),
                    new XAttribute(Manifest + "media-type", "text/xml")),
                new XElement(Manifest + "file-entry", new XAttribute(Manifest + "full-path", "styles.xml"),
                    new XAttribute(Manifest + "media-type", "text/xml")),
                new XElement(Manifest + "file-entry", new XAttribute(Manifest + "full-path", "meta.xml"),
                    new XAttribute(Manifest + "media-type", "text/xml"))));
        }
    }
}

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Drawing;
using System.Text;

namespace CalcRapido
{
    /// <summary>
    /// Estilo visual de tabla leído de styles.xml. Es una capa de
    /// presentación: no modifica los estilos de celda del libro.
    /// </summary>
    public sealed class TableStyleDefinition
    {
        public CellStyle WholeTable;
        public CellStyle HeaderRow;
        public CellStyle TotalRow;
        public CellStyle FirstRowStripe;
        public CellStyle FirstColumn;
        public CellStyle LastColumn;
        public CellStyle LastHeaderCell;
        public CellStyle LastTotalCell;
    }

    public sealed class TableFormat
    {
        public int Row1;
        public int Col1;
        public int Row2;
        public int Col2;
        public int HeaderRows = 1;
        public int TotalsRows;
        public bool ShowRowStripes;
        public bool ShowFirstColumn;
        public bool ShowLastColumn;
        public string StyleName;
        public Sheet Sheet;
        public string Name;
        public string SourcePart;
        public TableStyleDefinition Style;

        public TableFormat Clone()
        {
            return (TableFormat)MemberwiseClone();
        }
    }

    internal static class TableFormatting
    {
        public static TableFormat Find(Sheet sheet, int row, int col)
        {
            if (sheet == null) return null;
            foreach (TableFormat t in sheet.TableFormats)
                if (row >= t.Row1 && row <= t.Row2 && col >= t.Col1 && col <= t.Col2)
                    return t;
            return null;
        }

        public static void ExpandForCell(Sheet sheet, int row, int col)
        {
            if (sheet == null) return;
            foreach (TableFormat t in sheet.TableFormats)
            {
                if (row == t.Row2 + 1 && col >= t.Col1 && col <= t.Col2) t.Row2 = row;
                if (col == t.Col2 + 1 && row >= t.Row1 && row <= t.Row2) t.Col2 = col;
            }
        }

        public static Color Fill(TableFormat table, int row, int col)
        {
            if (table == null || table.Style == null) return Color.Empty;
            TableStyleDefinition s = table.Style;
            int headerEnd = table.Row1 + Math.Max(0, table.HeaderRows);
            int dataStart = headerEnd;
            int dataEnd = table.Row2 - Math.Max(0, table.TotalsRows);
            bool lastCol = table.ShowLastColumn && col == table.Col2;
            bool firstCol = table.ShowFirstColumn && col == table.Col1;
            if (row < headerEnd && s.HeaderRow != null && !s.HeaderRow.FillColor.IsEmpty)
                return s.HeaderRow.FillColor;
            if (row > dataEnd && s.TotalRow != null && !s.TotalRow.FillColor.IsEmpty)
                return s.TotalRow.FillColor;
            if (s.WholeTable != null && !s.WholeTable.FillColor.IsEmpty)
                return s.WholeTable.FillColor;
            if (row >= headerEnd && row <= dataEnd)
            {
                if (lastCol && s.LastColumn != null && !s.LastColumn.FillColor.IsEmpty)
                    return s.LastColumn.FillColor;
                if (firstCol && s.FirstColumn != null && !s.FirstColumn.FillColor.IsEmpty)
                    return s.FirstColumn.FillColor;
                if (table.ShowRowStripes && s.FirstRowStripe != null &&
                    !s.FirstRowStripe.FillColor.IsEmpty &&
                    ((row - dataStart) % 2) == 0)
                    return s.FirstRowStripe.FillColor;
            }
            if (lastCol && s.LastColumn != null && !s.LastColumn.FillColor.IsEmpty)
                return s.LastColumn.FillColor;
            if (firstCol && s.FirstColumn != null && !s.FirstColumn.FillColor.IsEmpty)
                return s.FirstColumn.FillColor;
            return Color.Empty;
        }
    }

    internal static class PivotEngine
    {
        public static bool Refresh(Sheet sheet, PivotRange pivot)
        {
            return RefreshGuarded(sheet, pivot, -1, null);
        }

        /// <summary>Refresca sin dejar la tabla en ceros: si el calculo sale vacio, restaura.</summary>
        /// <summary>Diagnostico temporal: deja rastro de cada actualizacion en pivot-log.txt.</summary>
        private static void WritePivotLog(Sheet sheet, PivotRange pivot, string extra)
        {
            try
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("hoja=" + sheet.Name + " origen=[" + pivot.Cache.SourceSheet + "][" + pivot.Cache.SourceRef + "] filas=" + pivot.Cache.Rows.Count);
                sb.AppendLine("config: rowFields=" + pivot.RowFields.Count + " colField=" + pivot.ColField + " dataFields=" + pivot.DataFields.Count + " dataNames=" + pivot.DataNames.Count + " firstDataCol=" + pivot.FirstDataCol);
                for (int i = 0; i < Math.Min(3, pivot.Cache.Rows.Count); i++)
                {
                    sb.Append("  registro " + i + ": ");
                    foreach (CellValue v in pivot.Cache.Rows[i]) sb.Append("[" + v.Kind + ":" + v.ToDisplayString() + "]");
                    sb.AppendLine();
                }
                sb.AppendLine("area R" + (pivot.Row1 + 1) + "C" + (pivot.Col1 + 1) + "..R" + (pivot.Row2 + 1) + "C" + (pivot.Col2 + 1));
                sb.AppendLine("estado: " + extra);
                string path = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "pivot-log.txt");
                if (extra != null && extra.StartsWith("antes:", StringComparison.Ordinal))
                    System.IO.File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
                else
                    System.IO.File.AppendAllText(path, sb.ToString(), new UTF8Encoding(false));
            }
            catch { }
        }

        private static bool RefreshGuarded(Sheet sheet, PivotRange pivot, int filterField, string filterValue)
        {
            ReloadCache(sheet, pivot);
            HealPivot(pivot);
            List<CellValue> snapshot = Snapshot(sheet, pivot);
            bool ok = RefreshCore(sheet, pivot, filterField, filterValue);
            if (!ok) return false;

            if (AllZero(sheet, pivot) && HasNumbers(snapshot))
            {
                Restore(sheet, pivot, snapshot);
                return false;
            }
            return true;
        }

        /// <summary>Si el pivote llego sin campos de datos, se deduce el ultimo campo como valor.</summary>
        private static void HealPivot(PivotRange pivot)
        {
            if (pivot == null || pivot.Cache == null) return;
            if (pivot.DataFields.Count > 0 && pivot.DataNames.Count > 0) return;
            int fields = pivot.Cache.FieldNames.Count;
            if (fields == 0) return;
            if (pivot.DataFields.Count == 0)
            {
                int candidate = fields - 1;
                bool numeric = false;
                foreach (List<CellValue> record in pivot.Cache.Rows)
                    if (candidate < record.Count && record[candidate].Kind == ValueKind.Number) { numeric = true; break; }
                if (!numeric) return;
                pivot.DataFields.Add(candidate);
            }
            if (pivot.DataNames.Count == 0)
                pivot.DataNames.Add(pivot.Cache.FieldNames[pivot.DataFields[0]]);
        }

        private static List<CellValue> Snapshot(Sheet sheet, PivotRange pivot)
        {
            List<CellValue> list = new List<CellValue>();
            for (int r = pivot.Row1; r <= pivot.Row2; r++)
                for (int c = pivot.Col1; c <= pivot.Col2; c++)
                {
                    Cell cell = sheet.GetCell(r, c);
                    list.Add(cell == null ? CellValue.Empty : cell.Value);
                }
            return list;
        }

        private static void Restore(Sheet sheet, PivotRange pivot, List<CellValue> snapshot)
        {
            int i = 0;
            for (int r = pivot.Row1; r <= pivot.Row2; r++)
                for (int c = pivot.Col1; c <= pivot.Col2; c++, i++)
                {
                    if (i >= snapshot.Count) return;
                    CellValue v = snapshot[i];
                    if (v.IsError) sheet.SetError(r, c, v.Error);
                    else if (v.Kind == ValueKind.Number) sheet.SetNumber(r, c, v.Number);
                    else if (v.Kind == ValueKind.Text) sheet.SetTextLiteral(r, c, v.Text);
                    else if (v.Kind == ValueKind.Bool) sheet.SetInput(r, c, v.Bool ? "VERDADERO" : "FALSO");
                    else sheet.ClearContents(r, c);
                }
        }

        private static bool AllZero(Sheet sheet, PivotRange pivot)
        {
            for (int r = pivot.Row1; r <= pivot.Row2; r++)
                for (int c = pivot.Col1; c <= pivot.Col2; c++)
                {
                    Cell cell = sheet.GetCell(r, c);
                    if (cell == null) continue;
                    if (cell.Value.Kind == ValueKind.Number && cell.Value.Number != 0) return false;
                }
            return true;
        }

        private static bool HasNumbers(List<CellValue> snapshot)
        {
            foreach (CellValue v in snapshot)
                if (v.Kind == ValueKind.Number && v.Number != 0) return true;
            return false;
        }

        public static bool RefreshFiltered(Sheet sheet, PivotRange pivot, int field, string value)
        {
            return RefreshGuarded(sheet, pivot, field, value);
        }

        /// <summary>Vuelve a leer el rango de origen para que el refresco vea los cambios.</summary>
        private static void ReloadCache(Sheet sheet, PivotRange pivot)
        {
            if (sheet == null || pivot == null || pivot.Cache == null) return;
            string reference = pivot.Cache.SourceRef;
            if (string.IsNullOrEmpty(reference)) return;
            Sheet source = sheet;
            if (!string.IsNullOrEmpty(pivot.Cache.SourceSheet))
            {
                source = null;
                foreach (Sheet candidate in sheet.Workbook.Sheets)
                    if (string.Equals(candidate.Name, pivot.Cache.SourceSheet, StringComparison.OrdinalIgnoreCase))
                    { source = candidate; break; }
                if (source == null) return;
            }
            int r1, c1, r2, c2;
            if (!AddressUtil.TryParseRange(reference, out r1, out c1, out r2, out c2)) return;
            PivotCache cache = pivot.Cache;
            if (cache.FieldNames.Count == 0)
                for (int c = c1; c <= c2; c++)
                {
                    Cell header = source.GetCell(r1, c);
                    cache.FieldNames.Add(header == null ? "" : header.Value.ToDisplayString());
                }
            cache.Rows.Clear();
            for (int r = r1 + 1; r <= r2; r++)
            {
                List<CellValue> record = new List<CellValue>();
                for (int c = c1; c <= c2; c++)
                {
                    Cell cell = source.GetCell(r, c);
                    record.Add(cell == null ? CellValue.Empty : cell.Value);
                }
                cache.Rows.Add(record);
            }
        }

        private static bool RefreshCore(Sheet sheet, PivotRange pivot, int filterField, string filterValue)
        {
            ReloadCache(sheet, pivot);
            if (sheet == null || pivot == null || pivot.Cache == null) return false;
            if (pivot.ColField >= 0) return RefreshColumns(sheet, pivot, filterField, filterValue);
            List<int> rowFields = new List<int>();
            if (pivot.RowFields.Count > 0) rowFields.AddRange(pivot.RowFields);
            else rowFields.Add(pivot.RowField);
            int visibleRowFields = Math.Min(rowFields.Count, Math.Max(1, pivot.FirstDataCol));
            if (visibleRowFields > 0 && rowFields.Count > visibleRowFields)
                rowFields.RemoveRange(visibleRowFields, rowFields.Count - visibleRowFields);
            foreach (int f in rowFields)
                if (f < 0 || f >= pivot.Cache.FieldNames.Count) return false;
            List<string> order = new List<string>();
            Dictionary<string, string[]> keys = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
            Dictionary<string, double[]> groups =
                new Dictionary<string, double[]>(StringComparer.OrdinalIgnoreCase);
            foreach (List<CellValue> record in pivot.Cache.Rows)
            {
                bool valid = true;
                foreach (int f in rowFields) if (f >= record.Count) { valid = false; break; }
                if (!valid) continue;
                if (filterField >= 0 && filterField < record.Count &&
                    !string.Equals(record[filterField].ToDisplayString(), filterValue,
                        StringComparison.OrdinalIgnoreCase)) continue;
                StringBuilder keyBuilder = new StringBuilder();
                string[] values = new string[rowFields.Count];
                for (int i = 0; i < rowFields.Count; i++)
                {
                    values[i] = GroupLabel(pivot, rowFields[i], record[rowFields[i]]);
                    keyBuilder.Append(values[i]).Append('\u001f');
                }
                string key = keyBuilder.ToString();
                double[] sums;
                if (!groups.TryGetValue(key, out sums))
                {
                    sums = new double[Math.Max(1, PivotCalc.Count(pivot))];
                    groups[key] = sums;
                    keys[key] = values;
                    order.Add(key);
                }
                for (int i = 0; i < pivot.DataFields.Count; i++)
                {
                    int field = pivot.DataFields[i];
                    if (field < 0 || field >= record.Count || record[field].Kind != ValueKind.Number)
                        continue;
                    sums[i] += record[field].Number;
                }
                PivotCalc.AccumulateCalculated(pivot, record, sums);
            }
            for (int r = pivot.Row1; r <= pivot.Row2; r++)
                for (int c = pivot.Col1; c <= pivot.Col2; c++) sheet.ClearContents(r, c);
            int row = pivot.Row1;
            int dataStart = pivot.Col1 + rowFields.Count;
            if (pivot.ShowColHeaders)
            {
                for (int i = 0; i < rowFields.Count; i++)
                {
                    string caption = i == 0 && !string.IsNullOrEmpty(pivot.RowCaption)
                        ? pivot.RowCaption : pivot.Cache.FieldNames[rowFields[i]];
                    sheet.SetTextLiteral(row, pivot.Col1 + i, caption);
                }
                for (int i = 0; i < PivotCalc.Count(pivot) && dataStart + i <= pivot.Col2; i++)
                    sheet.SetTextLiteral(row, dataStart + i, PivotCalc.NameAt(pivot, i));
                row++;
            }
            foreach (string key in order)
            {
                if (row > pivot.Row2) break;
                string[] values = keys[key];
                for (int i = 0; i < values.Length && pivot.Col1 + i <= pivot.Col2; i++)
                    sheet.SetTextLiteral(row, pivot.Col1 + i, values[i]);
                double[] sums = groups[key];
                for (int i = 0; i < sums.Length && dataStart + i <= pivot.Col2; i++)
                    sheet.SetNumber(row, dataStart + i, sums[i]);
                row++;
            }
            if (row <= pivot.Row2)
            {
                sheet.SetTextLiteral(row, pivot.Col1, "Total general");
                for (int i = 0; i < PivotCalc.Count(pivot) && dataStart + i <= pivot.Col2; i++)
                {
                    double total = 0;
                    foreach (double[] sums in groups.Values) total += sums[i];
                    sheet.SetNumber(row, dataStart + i, total);
                }
            }
            sheet.RecalculateUsedRange();
            return true;
        }

        private static void WriteSubtotal(Sheet sheet, PivotRange pivot, int row, int totalCol, int dataStart,
                                          int stride, int colCount, string label, double[] columns, double[] totals)
        {
            if (row > pivot.Row2) return;
            sheet.SetTextLiteral(row, pivot.Col1, "Total " + label);
            if (columns != null)
                for (int ci = 0; ci < colCount; ci++)
                    for (int di = 0; di < stride; di++)
                    {
                        int index = ci * stride + di;
                        if (index >= columns.Length) break;
                        int c = dataStart + index;
                        if (c <= pivot.Col2) sheet.SetNumber(row, c, columns[index]);
                    }
            if (totals != null)
                for (int di = 0; di < totals.Length; di++)
                {
                    int c = totalCol + di;
                    if (c <= pivot.Col2) sheet.SetNumber(row, c, totals[di]);
                }
        }

        /// <summary>Etiqueta de una celda del cache, aplicando la agrupacion del campo.</summary>
        private static string GroupLabel(PivotRange pivot, int field, CellValue value)
        {
            if (pivot.GroupKind <= 0 || string.IsNullOrEmpty(pivot.GroupFieldName)) return value.ToDisplayString();
            if (field < 0 || field >= pivot.Cache.FieldNames.Count) return value.ToDisplayString();
            if (!string.Equals(pivot.Cache.FieldNames[field], pivot.GroupFieldName, StringComparison.CurrentCultureIgnoreCase))
                return value.ToDisplayString();
            if (pivot.GroupKind == 4)
            {
                if (value.Kind != ValueKind.Number) return value.ToDisplayString();
                double size = pivot.GroupSize > 0 ? pivot.GroupSize : 1;
                double start = Math.Floor(value.Number / size) * size;
                return start.ToString("0.###") + " - " + (start + size).ToString("0.###");
            }
            DateTime date;
            if (!TryGroupDate(value, out date)) return value.ToDisplayString();
            switch (pivot.GroupKind)
            {
                case 1: return date.ToString("MMM yyyy", CultureInfo.CurrentCulture);
                case 2: return "T" + ((date.Month - 1) / 3 + 1) + " " + date.Year;
                case 3: return date.Year.ToString(CultureInfo.InvariantCulture);
            }
            return value.ToDisplayString();
        }

        private static bool TryGroupDate(CellValue value, out DateTime date)
        {
            date = DateTime.MinValue;
            if (value.Kind == ValueKind.Number && value.Number > 0 && value.Number < 2958466)
            {
                date = DateTime.FromOADate(value.Number + 1);
                return true;
            }
            if (value.Kind == ValueKind.Text)
                return DateTime.TryParse(value.Text, CultureInfo.CurrentCulture, DateTimeStyles.None, out date);
            return false;
        }

        private static bool RefreshColumns(Sheet sheet, PivotRange pivot, int filterField, string filterValue)
        {
            List<int> rowFields = new List<int>();
            if (pivot.RowFields.Count > 0) rowFields.AddRange(pivot.RowFields);
            else rowFields.Add(pivot.RowField);
            int visible = Math.Min(rowFields.Count, Math.Max(1, pivot.FirstDataCol));
            if (visible <= 0) return false;
            if (rowFields.Count > visible) rowFields.RemoveRange(visible, rowFields.Count - visible);
            if (pivot.ColField < 0 || pivot.ColField >= pivot.Cache.FieldNames.Count) return false;

            // Excel usa dos filas de cabecera: titulos arriba y nombres de campo debajo.
            int headerRow = pivot.Row1;
            bool hasCaption = false;
            if (pivot.ShowColHeaders && pivot.Row2 > pivot.Row1 + 1)
            {
                string topLeft = TextOf(sheet, pivot.Row1, pivot.Col1);
                string nextLeft = TextOf(sheet, pivot.Row1 + 1, pivot.Col1);
                hasCaption = !string.IsNullOrEmpty(topLeft) && !string.IsNullOrEmpty(nextLeft) &&
                             !string.Equals(topLeft, nextLeft, StringComparison.OrdinalIgnoreCase);
            }
            if (hasCaption) headerRow = pivot.Row1 + 1;

            int dataStart = pivot.Col1 + rowFields.Count;
            int stride = Math.Max(1, PivotCalc.Count(pivot));
            List<string> labels = new List<string>();
            if (pivot.ShowColHeaders)
            {
                for (int c = dataStart; c <= pivot.Col2; c++)
                {
                    string label = TextOf(sheet, headerRow, c);
                    if (string.IsNullOrEmpty(label)) continue;
                    if (string.Equals(label, "Total general", StringComparison.OrdinalIgnoreCase)) break;
                    if (pivot.DataNames.Count > 0 &&
                        label.EndsWith(" " + pivot.DataNames[0], StringComparison.OrdinalIgnoreCase))
                        label = label.Substring(0, label.Length - pivot.DataNames[0].Length - 1);
                    if (!labels.Contains(label)) labels.Add(label);
                }
            }

            List<string> colOrder = new List<string>();
            HashSet<string> colSeen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string label in labels)
            {
                bool exists = false;
                foreach (List<CellValue> record in pivot.Cache.Rows)
                    if (pivot.ColField < record.Count &&
                        string.Equals(GroupLabel(pivot, pivot.ColField, record[pivot.ColField]), label, StringComparison.OrdinalIgnoreCase))
                    { exists = true; break; }
                if (exists && colSeen.Add(label)) colOrder.Add(label);
            }
            foreach (List<CellValue> record in pivot.Cache.Rows)
                if (pivot.ColField < record.Count)
                {
                    string v = GroupLabel(pivot, pivot.ColField, record[pivot.ColField]);
                    if (colSeen.Add(v)) colOrder.Add(v);
                }

            List<string> rowOrder = new List<string>();
            Dictionary<string, string[]> rowKeys = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
            Dictionary<string, double[]> cells = new Dictionary<string, double[]>(StringComparer.OrdinalIgnoreCase);
            foreach (List<CellValue> record in pivot.Cache.Rows)
            {
                if (filterField >= 0 && filterField < record.Count &&
                    !string.Equals(record[filterField].ToDisplayString(), filterValue,
                        StringComparison.OrdinalIgnoreCase)) continue;
                bool valid = true;
                foreach (int f in rowFields) if (f >= record.Count) { valid = false; break; }
                if (!valid || pivot.ColField >= record.Count) continue;
                StringBuilder rk = new StringBuilder();
                string[] values = new string[rowFields.Count];
                for (int i = 0; i < rowFields.Count; i++)
                {
                    values[i] = GroupLabel(pivot, rowFields[i], record[rowFields[i]]);
                    rk.Append(values[i]).Append('\u001f');
                }
                string rowKey = rk.ToString();
                if (!rowKeys.ContainsKey(rowKey))
                {
                    rowKeys[rowKey] = values;
                    rowOrder.Add(rowKey);
                }
                string col = GroupLabel(pivot, pivot.ColField, record[pivot.ColField]);
                string key = rowKey + "\u001e" + col;
                double[] sums;
                if (!cells.TryGetValue(key, out sums))
                {
                    sums = new double[Math.Max(1, PivotCalc.Count(pivot))];
                    cells[key] = sums;
                }
                for (int i = 0; i < pivot.DataFields.Count; i++)
                {
                    int field = pivot.DataFields[i];
                    if (field >= 0 && field < record.Count && record[field].Kind == ValueKind.Number)
                        sums[i] += record[field].Number;
                }
                PivotCalc.AccumulateCalculated(pivot, record, sums);
            }

            // Orden por valor si se pidio; si no, alfabetico como Excel.
            List<string> sortedRows = new List<string>(rowOrder);
            if (pivot.SortByValue)
            {
                Dictionary<string, double> sortValues = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
                foreach (string rowKey in sortedRows)
                {
                    double total = 0;
                    for (int ci = 0; ci < colOrder.Count; ci++)
                    {
                        double[] sums;
                        if (cells.TryGetValue(rowKey + "\u001e" + colOrder[ci], out sums) && sums.Length > 0) total += sums[0];
                    }
                    sortValues[rowKey] = total;
                }
                sortedRows.Sort(delegate(string a, string b)
                {
                    int cmp = sortValues[b].CompareTo(sortValues[a]);
                    return cmp != 0 ? cmp : string.Compare(a, b, StringComparison.CurrentCultureIgnoreCase);
                });
            }
            else
            {
                sortedRows.Sort(StringComparer.CurrentCultureIgnoreCase);
            }
            rowOrder = sortedRows;

            int firstRow = headerRow;
            int totalCol = dataStart + colOrder.Count * stride;
            for (int r = firstRow; r <= pivot.Row2; r++)
                for (int c = pivot.Col1; c <= pivot.Col2; c++) sheet.ClearContents(r, c);

            int row = headerRow;
            if (pivot.ShowColHeaders)
            {
                for (int i = 0; i < rowFields.Count; i++)
                    sheet.SetTextLiteral(row, pivot.Col1 + i,
                        i == 0 && !string.IsNullOrEmpty(pivot.RowCaption)
                            ? pivot.RowCaption : pivot.Cache.FieldNames[rowFields[i]]);
                for (int ci = 0; ci < colOrder.Count; ci++)
                    for (int di = 0; di < PivotCalc.Count(pivot); di++)
                    {
                        int c = dataStart + ci * stride + di;
                        if (c > pivot.Col2) continue;
                        string label = hasCaption ? colOrder[ci] : colOrder[ci] + " " + PivotCalc.NameAt(pivot, di);
                        sheet.SetTextLiteral(row, c, label);
                    }
                if (totalCol <= pivot.Col2) sheet.SetTextLiteral(row, totalCol, "Total general");
                row++;
            }

            string outerGroup = null;
            double[] outerTotals = null;
            double[] outerColumns = null;
            bool withSubtotals = pivot.ShowSubtotals && rowFields.Count > 1;
            foreach (string rowKey in rowOrder)
            {
                if (row > pivot.Row2) break;
                string[] values = rowKeys[rowKey];
                if (withSubtotals)
                {
                    if (outerGroup != null && !string.Equals(outerGroup, values[0], StringComparison.OrdinalIgnoreCase))
                    {
                        WriteSubtotal(sheet, pivot, row, totalCol, dataStart, stride, colOrder.Count,
                            outerGroup, outerColumns, outerTotals);
                        row++;
                        outerTotals = null;
                        outerColumns = null;
                    }
                    if (outerTotals == null)
                    {
                        outerTotals = new double[Math.Max(1, PivotCalc.Count(pivot))];
                        outerColumns = new double[Math.Max(1, colOrder.Count * stride)];
                    }
                }
                for (int i = 0; i < values.Length && pivot.Col1 + i <= pivot.Col2; i++)
                    sheet.SetTextLiteral(row, pivot.Col1 + i, values[i]);
                double[] rowTotals = new double[Math.Max(1, PivotCalc.Count(pivot))];
                for (int ci = 0; ci < colOrder.Count; ci++)
                {
                    double[] sums;
                    if (!cells.TryGetValue(rowKey + "\u001e" + colOrder[ci], out sums)) continue;
                    for (int di = 0; di < sums.Length; di++)
                    {
                        int c = dataStart + ci * stride + di;
                        if (c <= pivot.Col2) sheet.SetNumber(row, c, sums[di]);
                        if (di < rowTotals.Length) rowTotals[di] += sums[di];
                        if (outerColumns != null && ci * stride + di < outerColumns.Length)
                            outerColumns[ci * stride + di] += sums[di];
                    }
                }
                for (int di = 0; di < rowTotals.Length; di++)
                {
                    int c = totalCol + di;
                    if (c <= pivot.Col2) sheet.SetNumber(row, c, rowTotals[di]);
                    if (outerTotals != null && di < outerTotals.Length) outerTotals[di] += rowTotals[di];
                }
                outerGroup = withSubtotals ? values[0] : null;
                row++;
            }
            if (withSubtotals && outerTotals != null && row <= pivot.Row2)
            {
                WriteSubtotal(sheet, pivot, row, totalCol, dataStart, stride, colOrder.Count,
                    outerGroup, outerColumns, outerTotals);
                row++;
            }

            if (row <= pivot.Row2)
            {
                sheet.SetTextLiteral(row, pivot.Col1, "Total general");
                for (int ci = 0; ci < colOrder.Count; ci++)
                    for (int di = 0; di < PivotCalc.Count(pivot); di++)
                    {
                        double total = 0;
                        foreach (string key in rowOrder)
                        {
                            double[] sums;
                            if (cells.TryGetValue(key + "\u001e" + colOrder[ci], out sums) && di < sums.Length)
                                total += sums[di];
                        }
                        int c = dataStart + ci * stride + di;
                        if (c <= pivot.Col2) sheet.SetNumber(row, c, total);
                        int tc = totalCol + di;
                        if (tc <= pivot.Col2)
                        {
                            double grand = 0;
                            foreach (string key in rowOrder)
                            {
                                double[] sums;
                                if (cells.TryGetValue(key + "\u001e" + colOrder[ci], out sums) && di < sums.Length)
                                    grand += sums[di];
                            }
                            double existing = 0;
                            Cell cell = sheet.GetCell(row, tc);
                            if (cell != null && cell.Value.Kind == ValueKind.Number) existing = cell.Value.Number;
                            sheet.SetNumber(row, tc, existing + total);
                        }
                    }
            }
            sheet.RecalculateUsedRange();
            return true;
        }

        private static string TextOf(Sheet sheet, int row, int col)
        {
            Cell cell = sheet.GetCell(row, col);
            return cell == null ? "" : cell.Value.ToDisplayString();
        }
    }

    internal static class PivotFormatting
    {
        public static PivotRange Find(Sheet sheet, int row, int col)
        {
            if (sheet == null) return null;
            foreach (PivotRange p in sheet.PivotRanges)
                if (row >= p.Row1 && row <= p.Row2 && col >= p.Col1 && col <= p.Col2) return p;
            return null;
        }

        public static Color Fill(PivotRange pivot, int row, int col)
        {
            if (pivot == null) return Color.Empty;
            if (pivot.ShowColHeaders && row == pivot.Row1 && pivot.Col2 > pivot.Col1)
                return Color.FromArgb(189, 215, 238);
            if (pivot.ShowRowHeaders && col == pivot.Col1 && row > pivot.Row1 &&
                pivot.Row2 > pivot.Row1)
                return Color.FromArgb(217, 226, 243);
            if (pivot.ShowRowStripes && row > pivot.Row1 && ((row - pivot.Row1) % 2) == 0)
                return Color.FromArgb(242, 242, 242);
            return Color.Empty;
        }
    }
}

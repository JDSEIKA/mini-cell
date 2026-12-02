using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;

namespace CalcRapido
{
    /// <summary>
    /// Operaciones de datos que solo estaban en Excel: ocultar filas o
    /// columnas, quitar duplicados, texto en columnas, ordenar por varios
    /// niveles, crear formato condicional e insertar imágenes.
    /// </summary>
    public static class DataTools
    {
        public static void SetRowsHidden(Sheet sheet, int row1, int row2, bool hidden)
        {
            if (sheet == null) return;
            if (row1 > row2) { int t = row1; row1 = row2; row2 = t; }
            if (row1 < 0) row1 = 0;
            if (row2 >= Limits.MaxRows) row2 = Limits.MaxRows - 1;
            for (int r = row1; r <= row2; r++)
            {
                if (hidden) sheet.HiddenRows.Add(r);
                else sheet.HiddenRows.Remove(r);
            }
            sheet.StructureDirty = true;
            sheet.DataVersion++;
        }

        public static void SetColsHidden(Sheet sheet, int col1, int col2, bool hidden)
        {
            if (sheet == null) return;
            if (col1 > col2) { int t = col1; col1 = col2; col2 = t; }
            if (col1 < 0) col1 = 0;
            if (col2 >= Limits.MaxCols) col2 = Limits.MaxCols - 1;
            for (int c = col1; c <= col2; c++)
            {
                if (hidden) sheet.HiddenCols.Add(c);
                else sheet.HiddenCols.Remove(c);
            }
            sheet.StructureDirty = true;
            sheet.DataVersion++;
        }

        /// <summary>
        /// Quita las filas duplicadas de la selección. La clave son las columnas
        /// marcadas (o todas si <paramref name="keys"/> es null). Devuelve el
        /// número de filas eliminadas.
        /// </summary>
        public static int RemoveDuplicates(Sheet sheet, int r1, int c1, int r2, int c2, bool[] keys)
        {
            if (sheet == null || r2 < r1 || c2 < c1) return 0;
            int cols = c2 - c1 + 1;
            if (keys == null)
            {
                keys = new bool[cols];
                for (int i = 0; i < cols; i++) keys[i] = true;
            }
            bool anyKey = false;
            for (int i = 0; i < keys.Length; i++) if (keys[i]) { anyKey = true; break; }
            if (!anyKey) for (int i = 0; i < keys.Length; i++) keys[i] = true;
            List<Cell[]> kept = new List<Cell[]>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            int removed = 0;
            for (int r = r1; r <= r2; r++)
            {
                string key = RowKey(sheet, r, c1, c2, keys);
                if (!seen.Add(key)) { removed++; continue; }
                Cell[] cells = new Cell[cols];
                for (int c = 0; c < cols; c++)
                {
                    Cell cell = sheet.GetCell(r, c1 + c);
                    cells[c] = cell == null ? null : cell.Clone();
                }
                kept.Add(cells);
            }
            if (removed == 0) return 0;
            for (int r = r1; r <= r2; r++)
                for (int c = c1; c <= c2; c++)
                    sheet.Store.Remove(r, c);
            for (int i = 0; i < kept.Count; i++)
                for (int c = 0; c < cols; c++)
                    if (kept[i][c] != null) sheet.Store.Set(r1 + i, c1 + c, kept[i][c]);
            sheet.RecalculateUsedRange();
            return removed;
        }

        private static string RowKey(Sheet sheet, int row, int c1, int c2, bool[] keys)
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            for (int c = c1; c <= c2; c++)
            {
                if (keys != null && c - c1 < keys.Length && !keys[c - c1]) continue;
                Cell cell = sheet.GetCell(row, c);
                sb.Append(cell == null ? "" : cell.Value.ToDisplayString());
                sb.Append('\u0001');
            }
            return sb.ToString();
        }

        /// <summary>
        /// Separa en columnas el texto de las celdas de la selección. Devuelve
        /// cuántas celdas se dividieron.
        /// </summary>
        public static int TextToColumns(Sheet sheet, int r1, int c1, int r2, int c2, char separator)
        {
            if (sheet == null || r2 < r1 || c2 < c1) return 0;
            List<int[]> positions = new List<int[]>();
            List<string[]> pieces = new List<string[]>();
            for (int r = r1; r <= r2; r++)
                for (int c = c1; c <= c2; c++)
                {
                    Cell cell = sheet.GetCell(r, c);
                    if (cell == null || cell.Raw == null) continue;
                    string text = cell.Value.Kind == ValueKind.Text ? (cell.Value.Text ?? "") : cell.Raw;
                    if (text.IndexOf(separator) < 0) continue;
                    positions.Add(new int[] { r, c });
                    pieces.Add(text.Split(separator));
                }
            for (int i = 0; i < positions.Count; i++)
            {
                int r = positions[i][0], c = positions[i][1];
                string[] parts = pieces[i];
                for (int k = 0; k < parts.Length; k++)
                {
                    int target = c + k;
                    if (target >= Limits.MaxCols) break;
                    sheet.SetInput(r, target, parts[k].Trim());
                }
            }
            sheet.RecalculateUsedRange();
            return positions.Count;
        }

        /// <summary>
        /// Ordena la selección por varias columnas, en el orden dado. El orden es
        /// estable: ante claves iguales se conserva el orden original.
        /// </summary>
        public static void SortMulti(Sheet sheet, int r1, int c1, int r2, int c2,
                                     int[] sortCols, bool[] ascending)
        {
            if (sheet == null || r2 <= r1 || c2 < c1) return;
            if (sortCols == null || sortCols.Length == 0) return;
            int cols = c2 - c1 + 1;
            List<Cell[]> cells = new List<Cell[]>();
            List<CellValue[]> keys = new List<CellValue[]>();
            for (int r = r1; r <= r2; r++)
            {
                Cell[] rowCells = new Cell[cols];
                for (int c = 0; c < cols; c++)
                {
                    Cell cell = sheet.GetCell(r, c1 + c);
                    rowCells[c] = cell == null ? null : cell.Clone();
                }
                CellValue[] rowKeys = new CellValue[sortCols.Length];
                for (int k = 0; k < sortCols.Length; k++)
                {
                    int col = c1 + sortCols[k];
                    Cell cell = col >= c1 && col <= c2 ? sheet.GetCell(r, col) : null;
                    rowKeys[k] = cell == null ? CellValue.Empty : cell.Value;
                }
                cells.Add(rowCells);
                keys.Add(rowKeys);
            }
            List<int> order = new List<int>();
            for (int i = 0; i < cells.Count; i++) order.Add(i);
            order.Sort(delegate(int a, int b)
            {
                for (int k = 0; k < sortCols.Length; k++)
                {
                    bool asc = ascending == null || k >= ascending.Length || ascending[k];
                    int cmp = CompareValues(keys[a][k], keys[b][k]);
                    if (cmp != 0) return asc ? cmp : -cmp;
                }
                return a.CompareTo(b);
            });
            for (int r = r1; r <= r2; r++)
                for (int c = c1; c <= c2; c++)
                    sheet.Store.Remove(r, c);
            for (int i = 0; i < order.Count; i++)
            {
                Cell[] rowCells = cells[order[i]];
                for (int c = 0; c < cols; c++)
                    if (rowCells[c] != null) sheet.Store.Set(r1 + i, c1 + c, rowCells[c]);
            }
            sheet.RecalculateUsedRange();
        }

        private static int CompareValues(CellValue a, CellValue b)
        {
            if (a.Kind == ValueKind.Empty && b.Kind == ValueKind.Empty) return 0;
            if (a.Kind == ValueKind.Empty) return 1;
            if (b.Kind == ValueKind.Empty) return -1;
            if (a.Kind == ValueKind.Number && b.Kind == ValueKind.Number) return a.Number.CompareTo(b.Number);
            if (a.Kind == ValueKind.Text && b.Kind == ValueKind.Text)
                return string.Compare(a.Text ?? "", b.Text ?? "", StringComparison.CurrentCultureIgnoreCase);
            if (a.Kind == ValueKind.Number) return -1;
            if (b.Kind == ValueKind.Number) return 1;
            return string.Compare(a.ToDisplayString(), b.ToDisplayString(), StringComparison.CurrentCultureIgnoreCase);
        }

        /// <summary>
        /// Crea una regla de formato condicional sobre el rango. <paramref name="kind"/>
        /// es "cellIs" o "containsText"; <paramref name="op"/> el operador de
        /// comparación y <paramref name="value1"/> el umbral o el texto.
        /// </summary>
        public static ConditionalFormat AddConditionalFormat(Sheet sheet, int r1, int c1, int r2, int c2,
                                                              string kind, string op, string value1,
                                                              CellStyle style)
        {
            if (sheet == null) return null;
            if (r1 > r2) { int t = r1; r1 = r2; r2 = t; }
            if (c1 > c2) { int t = c1; c1 = c2; c2 = t; }
            ConditionalRule rule = new ConditionalRule();
            rule.Kind = kind;
            rule.Operator = op;
            rule.Formula = value1;
            rule.TextValue = value1;
            rule.Style = style == null ? null : style.Clone();
            ConditionalFormat cf = new ConditionalFormat();
            cf.Row1 = r1; cf.Col1 = c1; cf.Row2 = r2; cf.Col2 = c2;
            cf.Rules.Add(rule);
            sheet.ConditionalFormats.Add(cf);
            sheet.DataVersion++;
            return cf;
        }

        /// <summary>
        /// Inserta una imagen anclada a una celda. Devuelve null si el archivo no
        /// es una imagen válida.
        /// </summary>
        public static SheetImage InsertImage(Sheet sheet, string path, int row, int col)
        {
            if (sheet == null || string.IsNullOrEmpty(path) || !File.Exists(path)) return null;
            Image loaded;
            using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (Image source = Image.FromStream(fs))
                loaded = new Bitmap(source);
            if (loaded.Width <= 0 || loaded.Height <= 0) return null;
            SheetImage image = new SheetImage();
            image.Image = loaded;
            image.FromRow = row;
            image.FromCol = col;
            image.WidthPx = Math.Max(20, Math.Min(8000, loaded.Width));
            image.HeightPx = Math.Max(20, Math.Min(8000, loaded.Height));
            image.Dirty = true;
            sheet.Images.Add(image);
            sheet.ImagesDirty = true;
            sheet.DataVersion++;
            return image;
        }
    }
}

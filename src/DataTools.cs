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
        /// <summary>
        /// Las herramientas de datos no deben modificar hojas protegidas. La
        /// ventana lo comprueba antes; esto es la red de seguridad del modelo.
        /// </summary>
        private static void EnsureWritable(Sheet sheet)
        {
            if (sheet != null && sheet.IsProtected)
                throw new InvalidOperationException("La hoja está protegida.");
        }

        /// <summary>
        /// Desplaza las referencias relativas de una fórmula al mover su fila,
        /// igual que hace Excel al ordenar o al compactar filas.
        /// </summary>
        private static void TranslateRow(Sheet sheet, Cell cell, int deltaRows)
        {
            if (cell == null || deltaRows == 0 || !cell.IsFormula) return;
            cell.SetInput(FormulaEngine.TranslateRowRefs(cell.Raw, sheet.Name, deltaRows));
        }

        private static void MarkFormulasChanged(Sheet sheet)
        {
            if (sheet.Workbook != null) sheet.Workbook.MarkFullRecalc();
        }

        public static void SetRowsHidden(Sheet sheet, int row1, int row2, bool hidden)
        {
            if (sheet == null) return;
            EnsureWritable(sheet);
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
            EnsureWritable(sheet);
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
        /// <summary>
        /// Heurística de encabezado: la primera fila es texto y la segunda tiene
        /// algún número. Solo decide el valor inicial de la casilla.
        /// </summary>
        public static bool LooksLikeHeaders(Sheet sheet, int top, int left, int bottom, int right)
        {
            if (sheet == null || bottom <= top) return true;
            bool firstText = false, secondNumber = false;
            for (int c = left; c <= right; c++)
            {
                Cell first = sheet.GetCell(top, c);
                if (first != null && first.Value.Kind == ValueKind.Text) firstText = true;
                Cell second = sheet.GetCell(top + 1, c);
                if (second != null && second.Value.Kind == ValueKind.Number) secondNumber = true;
            }
            return firstText && secondNumber;
        }

        public static int RemoveDuplicates(Sheet sheet, int r1, int c1, int r2, int c2, bool[] keys)
        {
            if (sheet == null) return 0;
            EnsureWritable(sheet);
            if (r2 < r1 || c2 < c1) return 0;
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
            List<int> keptRows = new List<int>();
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
                keptRows.Add(r);
            }
            if (removed == 0) return 0;
            for (int r = r1; r <= r2; r++)
                for (int c = c1; c <= c2; c++)
                    sheet.Store.Remove(r, c);
            for (int i = 0; i < kept.Count; i++)
            {
                int delta = (r1 + i) - keptRows[i];
                for (int c = 0; c < cols; c++)
                {
                    Cell cell = kept[i][c];
                    if (cell == null) continue;
                    TranslateRow(sheet, cell, delta);
                    sheet.Store.Set(r1 + i, c1 + c, cell);
                }
            }
            if (removed > 0) MarkFormulasChanged(sheet);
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
        private static void CollectTextPieces(Sheet sheet, int r1, int c1, int r2, int c2, char separator,
                                              List<int[]> positions, List<string[]> pieces)
        {
            for (int r = r1; r <= r2; r++)
                for (int c = c1; c <= c2; c++)
                {
                    Cell cell = sheet.GetCell(r, c);
                    // Nunca se parte una fórmula: se destruiría.
                    if (cell == null || cell.IsFormula) continue;
                    string text = cell.Raw ?? "";
                    if (cell.Value.Kind == ValueKind.Number || cell.Value.Kind == ValueKind.Bool)
                        text = cell.Value.ToDisplayString();
                    if (text.Length == 0 || text.IndexOf(separator) < 0) continue;
                    positions.Add(new int[] { r, c });
                    pieces.Add(text.Split(separator));
                }
        }

        /// <summary>Celdas ocupadas que se pisarían al dividir el texto.</summary>
        public static int CountTextToColumnsOverwrites(Sheet sheet, int r1, int c1, int r2, int c2,
                                                       char separator)
        {
            if (sheet == null || r2 < r1 || c2 < c1) return 0;
            List<int[]> positions = new List<int[]>();
            List<string[]> pieces = new List<string[]>();
            CollectTextPieces(sheet, r1, c1, r2, c2, separator, positions, pieces);
            int occupied = 0;
            for (int i = 0; i < positions.Count; i++)
            {
                int r = positions[i][0], c = positions[i][1];
                string[] parts = pieces[i];
                for (int k = 1; k < parts.Length; k++)
                {
                    int target = c + k;
                    if (target >= Limits.MaxCols) break;
                    Cell existing = sheet.GetCell(r, target);
                    if (existing != null && existing.Value.Kind != ValueKind.Empty) occupied++;
                }
            }
            return occupied;
        }

        public static int TextToColumns(Sheet sheet, int r1, int c1, int r2, int c2, char separator)
        {
            if (sheet == null) return 0;
            EnsureWritable(sheet);
            if (r2 < r1 || c2 < c1) return 0;
            List<int[]> positions = new List<int[]>();
            List<string[]> pieces = new List<string[]>();
            CollectTextPieces(sheet, r1, c1, r2, c2, separator, positions, pieces);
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
            if (sheet == null) return;
            EnsureWritable(sheet);
            if (r2 <= r1 || c2 < c1) return;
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
                int delta = i - order[i];
                for (int c = 0; c < cols; c++)
                {
                    if (rowCells[c] == null) continue;
                    TranslateRow(sheet, rowCells[c], delta);
                    sheet.Store.Set(r1 + i, c1 + c, rowCells[c]);
                }
            }
            if (order.Count > 1) MarkFormulasChanged(sheet);
            sheet.RecalculateUsedRange();
        }

        /// <summary>Orden de valores compartido por ordenar (un nivel y varios).</summary>
        public static int CompareValues(CellValue a, CellValue b)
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
            EnsureWritable(sheet);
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
            EnsureWritable(sheet);
            byte[] bytes = File.ReadAllBytes(path);
            if (bytes.Length > 40 * 1024 * 1024) return null;
            int width, height;
            using (MemoryStream probe = new MemoryStream(bytes))
            using (Image info = Image.FromStream(probe, false, false))
            {
                width = info.Width;
                height = info.Height;
            }
            if (width <= 0 || height <= 0) return null;
            if (width > 12000 || height > 12000 || (long)width * height > 40000000) return null;
            Image loaded;
            using (MemoryStream source = new MemoryStream(bytes))
            using (Image image = Image.FromStream(source))
                loaded = new Bitmap(image);
            SheetImage result = new SheetImage();
            result.Image = loaded;
            result.FromRow = row;
            result.FromCol = col;
            result.WidthPx = Math.Max(20, Math.Min(8000, loaded.Width));
            result.HeightPx = Math.Max(20, Math.Min(8000, loaded.Height));
            // Si no cabe en pantalla se muestra más pequeña, conservando proporción.
            const int MaxShown = 480;
            if (result.WidthPx > MaxShown || result.HeightPx > MaxShown)
            {
                double scale = Math.Min((double)MaxShown / result.WidthPx, (double)MaxShown / result.HeightPx);
                result.WidthPx = Math.Max(20, (int)Math.Round(result.WidthPx * scale));
                result.HeightPx = Math.Max(20, (int)Math.Round(result.HeightPx * scale));
            }
            result.Dirty = true;
            sheet.Images.Add(result);
            sheet.ImagesDirty = true;
            sheet.DataVersion++;
            return result;
        }
    }
}

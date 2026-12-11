using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;

namespace MiniCell
{
    /// <summary>
    /// Operaciones de datos que solo estaban en Excel: ocultar filas o
    /// columnas, quitar duplicados, texto en columnas, ordenar por varios
    /// niveles, crear formato condicional e insertar imágenes.
    /// </summary>
    internal static class DataTools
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

        private static void RunEdit(Sheet sheet, UndoManager undo, Action body)
        {
            if (sheet == null || sheet.Workbook == null || undo == null)
            {
                body();
                return;
            }
            bool pushed = undo.PushStructure(sheet.Workbook, sheet);
            int version = sheet.DataVersion;
            try
            {
                body();
                if (pushed && sheet.DataVersion == version) undo.DiscardLastStructure();
            }
            catch
            {
                if (pushed)
                {
                    try { undo.Undo(sheet.Workbook); }
                    catch (Exception rollbackError) { Diagnostics.NoteOnce("rollback DataTools", rollbackError); }
                }
                throw;
            }
        }

        private static T RunEdit<T>(Sheet sheet, UndoManager undo, Func<T> body)
        {
            if (sheet == null || sheet.Workbook == null || undo == null) return body();
            bool pushed = undo.PushStructure(sheet.Workbook, sheet);
            int version = sheet.DataVersion;
            try
            {
                T result = body();
                if (pushed && sheet.DataVersion == version) undo.DiscardLastStructure();
                return result;
            }
            catch
            {
                if (pushed)
                {
                    try { undo.Undo(sheet.Workbook); }
                    catch (Exception rollbackError) { Diagnostics.NoteOnce("rollback DataTools", rollbackError); }
                }
                throw;
            }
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

        public static void SetRowsHidden(Sheet sheet, int row1, int row2, bool hidden, UndoManager undo)
        {
            RunEdit(sheet, undo, delegate
            {
            if (sheet == null) return;
            EnsureWritable(sheet);
if (row1 > row2) { int t = row1; row1 = row2; row2 = t; }
            if (row1 < 0) row1 = 0;
            if (row2 >= Limits.MaxRows) row2 = Limits.MaxRows - 1;
            bool changed = false;
            for (int r = row1; r <= row2; r++)
            {
                if (hidden) { if (sheet.HiddenRows.Add(r)) changed = true; }
                else { if (sheet.HiddenRows.Remove(r)) changed = true; }
            }
            if (changed) { sheet.StructureDirty = true; sheet.DataVersion++; }
        
            });
        }

        public static void SetColsHidden(Sheet sheet, int col1, int col2, bool hidden, UndoManager undo)
        {
            RunEdit(sheet, undo, delegate
            {
            if (sheet == null) return;
            EnsureWritable(sheet);
if (col1 > col2) { int t = col1; col1 = col2; col2 = t; }
            if (col1 < 0) col1 = 0;
            if (col2 >= Limits.MaxCols) col2 = Limits.MaxCols - 1;
            bool changed = false;
            for (int c = col1; c <= col2; c++)
            {
                if (hidden) { if (sheet.HiddenCols.Add(c)) changed = true; }
                else { if (sheet.HiddenCols.Remove(c)) changed = true; }
            }
            if (changed) { sheet.StructureDirty = true; sheet.DataVersion++; }
        
            });
        }

        /// <summary>
        /// Heurística de encabezado para el valor inicial de la casilla:
        ///  1) una fila de cabecera no tiene huecos;
        ///  2) manda el formato: negrita, relleno o borde inferior en la mayoría;
        ///  3) si la primera fila es toda texto y la segunda trae números, es
        ///     cabecera;
        ///  4) en tablas solo de texto, si la primera fila es única y alguna
        ///     columna de abajo repite valores.
        /// Solo decide el valor inicial de la casilla; el usuario puede cambiarlo.
        /// </summary>
        public static bool LooksLikeHeaders(Sheet sheet, int top, int left, int bottom, int right)
        {
            if (sheet == null || bottom <= top || right < left) return true;
            int cols = right - left + 1;
            int text = 0, numeric = 0, empty = 0, bold = 0, filled = 0, ruled = 0, unique = 0;
            HashSet<string> keys = new HashSet<string>(StringComparer.CurrentCultureIgnoreCase);
            for (int c = left; c <= right; c++)
            {
                Cell cell = sheet.GetCell(top, c);
                if (cell == null || cell.Value.Kind == ValueKind.Empty) { empty++; continue; }
                if (cell.Value.Kind == ValueKind.Text) text++;
                else if (cell.Value.Kind == ValueKind.Number) numeric++;
                CellStyle style = cell.EffectiveStyle;
                if (style != null)
                {
                    if (style.Bold) bold++;
                    if (style.FillColor.A != 0) filled++;
                    if ((style.Borders & BorderFlags.Bottom) != 0) ruled++;
                }
                if (keys.Add(cell.Value.ToDisplayString())) unique++;
            }
            if (empty > 0) return false;
            // Formato de cabecera: basta con que la mitad tenga negrita, relleno
            // o borde inferior.
            if (bold * 2 >= cols || filled * 2 >= cols || ruled * 2 >= cols) return true;
            if (text == cols && numeric == 0)
            {
                int secondNumber = 0;
                for (int c = left; c <= right; c++)
                {
                    Cell second = sheet.GetCell(top + 1, c);
                    if (second != null && second.Value.Kind == ValueKind.Number) secondNumber++;
                }
                if (secondNumber > 0) return true;
                // Solo texto: la primera fila es única y abajo se repite algo.
                if (unique == cols && bottom - top >= 2 && HasRepeatedText(sheet, top + 1, left, bottom, right))
                    return true;
            }
            return false;
        }

        /// <summary>¿Alguna columna del bloque repite un valor de texto?</summary>
        private static bool HasRepeatedText(Sheet sheet, int top, int left, int bottom, int right)
        {
            for (int c = left; c <= right; c++)
            {
                HashSet<string> seen = new HashSet<string>(StringComparer.CurrentCultureIgnoreCase);
                for (int r = top; r <= bottom; r++)
                {
                    Cell cell = sheet.GetCell(r, c);
                    if (cell == null || cell.Value.Kind != ValueKind.Text) continue;
                    string text = cell.Value.Text ?? "";
                    if (text.Length == 0) continue;
                    if (!seen.Add(text)) return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Quita las filas duplicadas de la selección. La clave son las columnas
        /// marcadas (o todas si <paramref name="keys"/> es null). Devuelve el
        /// número de filas eliminadas.
        /// </summary>
        public static int RemoveDuplicates(Sheet sheet, int r1, int c1, int r2, int c2, bool[] keys, UndoManager undo)
        {
            return RunEdit<int>(sheet, undo, delegate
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
            if (removed > 0) sheet.DataVersion++;
            return removed;
        
            });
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

        public static int TextToColumns(Sheet sheet, int r1, int c1, int r2, int c2, char separator, UndoManager undo)
        {
            return RunEdit<int>(sheet, undo, delegate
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
                    string part = parts[k].Trim();
                    // Dividir texto no debe convertir una parte en fórmula por
                    // empezar con '='; el usuario está separando texto.
                    if (part.StartsWith("=", StringComparison.Ordinal))
                        sheet.SetTextLiteral(r, target, part);
                    else
                        sheet.SetInput(r, target, part);
                }
            }
            sheet.RecalculateUsedRange();
            if (positions.Count > 0) sheet.DataVersion++;
            return positions.Count;
        
            });
        }

        /// <summary>
        /// Ordena la selección por varias columnas, en el orden dado. El orden es
        /// estable: ante claves iguales se conserva el orden original.
        /// </summary>
        public static void SortMulti(Sheet sheet, int r1, int c1, int r2, int c2,
                                     int[] sortCols, bool[] ascending, UndoManager undo)
        {
            RunEdit(sheet, undo, delegate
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
            bool changed = false;
            for (int i = 0; i < order.Count; i++) if (order[i] != i) { changed = true; break; }
            if (!changed)
            {
                sheet.RecalculateUsedRange();
                return;
            }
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
            MarkFormulasChanged(sheet);
            sheet.RecalculateUsedRange();
            sheet.DataVersion++;
        
            });
        }

        /// <summary>
        /// Orden de valores compartido por ordenar (un nivel y varios). Usa los
        /// mismos criterios que el motor (15 cifras y un único comparador de
        /// texto); solo los vacíos van al final, que es lo que espera al ordenar.
        /// </summary>
        public static int CompareValues(CellValue a, CellValue b)
        {
            if (a.Kind == ValueKind.Empty && b.Kind == ValueKind.Empty) return 0;
            if (a.Kind == ValueKind.Empty) return 1;
            if (b.Kind == ValueKind.Empty) return -1;
            if (a.Kind == ValueKind.Number && b.Kind == ValueKind.Number)
                return EvalUtil.CompareNumbers(a.Number, b.Number);
            if (a.Kind == ValueKind.Text && b.Kind == ValueKind.Text)
                return EvalUtil.TextComparer.Compare(a.Text ?? "", b.Text ?? "");
            if (a.Kind == ValueKind.Number) return -1;
            if (b.Kind == ValueKind.Number) return 1;
            return EvalUtil.TextComparer.Compare(a.ToDisplayString(), b.ToDisplayString());
        }

        /// <summary>
        /// Crea una regla de formato condicional sobre el rango. <paramref name="kind"/>
        /// es "cellIs" o "containsText"; <paramref name="op"/> el operador de
        /// comparación y <paramref name="value1"/> el umbral o el texto.
        /// </summary>
        public static ConditionalFormat AddConditionalFormat(Sheet sheet, int r1, int c1, int r2, int c2,
                                                              string kind, string op, string value1,
                                                              CellStyle style, UndoManager undo)
        {
            return RunEdit<ConditionalFormat>(sheet, undo, delegate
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
        
            });
        }

        /// <summary>
        /// Inserta una imagen anclada a una celda. Devuelve null si el archivo no
        /// es una imagen válida.
        /// </summary>
        public static SheetImage InsertImage(Sheet sheet, string path, int row, int col, UndoManager undo)
        {
            return RunEdit<SheetImage>(sheet, undo, delegate
            {
            if (sheet == null || string.IsNullOrEmpty(path) || !File.Exists(path)) return null;
            FileInfo imageInfo = new FileInfo(path);
            if (imageInfo.Length <= 0 || imageInfo.Length > 40L * 1024 * 1024) return null;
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
        
            });
        }
    }
}

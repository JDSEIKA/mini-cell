using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;

namespace MiniCell
{
    public sealed class FileFormatException : Exception
    {
        public FileFormatException(string message) : base(message) { }
    }

    public static class FileIO
    {
        private const string Magic = "CRB1";
        private const int Version = 8;
        internal const int NativeFormatVersion = 8;
        private const int MaxCellsPerSheet = 5000000;
        private const int MaxCellsTotal = 4000000;

        public static Workbook Open(string path, Func<bool> isCancelled = null)
        {
            if (isCancelled != null && isCancelled()) throw new OperationCanceledException();
            string ext = Path.GetExtension(path).ToLowerInvariant();
            Workbook wb;
            if (ext == ".csv" || ext == ".txt" || ext == ".tsv") wb = LoadCsv(path, isCancelled);
            else if (ext == ".xlsx" || ext == ".xlsm") wb = XlsxIO.Load(path, isCancelled);
            else if (ext == ".ods") wb = OdsIO.Load(path, isCancelled);
            else if (ext == ".xls")
            {
                try { wb = XlsIO.Load(path, isCancelled); }
                catch (OperationCanceledException) { throw; }
                catch (FileFormatException) { throw; }
                catch (Exception ex)
                {
                    throw new FileFormatException("El archivo .xls está dañado o no es un libro válido: " + ex.Message);
                }
            }
            else if (ext == ".crb") wb = LoadNative(path, isCancelled);
            else throw new FileFormatException("Extensión no soportada. Use .xlsx, .xls, .ods, .csv, .tsv, .txt o .crb.");
            if (isCancelled != null && isCancelled()) throw new OperationCanceledException();
            CompatibilityScanner.ScanFormulas(wb);
            return wb;
        }

        public static void Save(Workbook wb, string path)
        {
            string ext = Path.GetExtension(path).ToLowerInvariant();
            if (ext == ".csv") { SaveCsv(wb, path); return; }
            if (ext == ".xlsx" || ext == ".xlsm") { XlsxIO.Save(wb, path); return; }
            if (ext == ".ods") { OdsIO.Save(wb, path); return; }
            if (ext == ".xls")
                throw new FileFormatException("El formato .xls es de solo lectura en esta versión. Use Guardar como .xlsx.");
            if (ext == ".crb") { SaveNative(wb, path); return; }
            throw new FileFormatException("Extensión de guardado no soportada. Use .xlsx, .ods, .csv o .crb.");
        }

        public static void SaveNative(Workbook wb, string path)
        {
            if (wb == null) throw new ArgumentNullException("wb");
            foreach (Sheet nativeSheet in wb.Sheets)
            {
                if (nativeSheet.Shapes.Count > 0 || nativeSheet.Slicers.Count > 0 ||
                    nativeSheet.HasSlicerPlaceholders)
                    throw new FileFormatException("El formato .crb no puede conservar formas o segmentadores; guarde como .xlsx.");
            }
            byte[] package = XlsxIO.SaveToBytes(wb);
            if (package == null)
            {
                // Si no se puede conservar el paquete original, se construye
                // desde una copia sin XlsxSource. Se hace todo en memoria para
                // no dejar un .xlsx en claro junto al destino.
                Workbook clean = wb.Clone();
                clean.XlsxSource = null;
                package = XlsxIO.SaveToBytes(clean);
            }
            if (package == null)
                throw new FileFormatException("No se pudo construir el paquete interno del archivo .crb.");
            if (package.Length > 256 * 1024 * 1024)
                throw new FileFormatException("El libro es demasiado grande para el formato .crb.");
            AtomicIO.Save(path, delegate(string temp)
            {
                using (FileStream fs = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
                using (BinaryWriter w = new BinaryWriter(fs, new UTF8Encoding(false)))
                {
                    w.Write(Encoding.ASCII.GetBytes(Magic));
                    w.Write(8);
                    w.Write(package.Length);
                    w.Write(package);
                    int commentCount = 0;
                    for (int si = 0; si < wb.Sheets.Count; si++) foreach (CellEntry entry in wb.Sheets[si].Cells.Entries) if (entry.Cell != null && !string.IsNullOrEmpty(entry.Cell.Comment)) commentCount++;
                    if (commentCount > 100000) throw new FileFormatException("El libro tiene demasiados comentarios para .crb.");
                    w.Write(commentCount);
                    for (int si = 0; si < wb.Sheets.Count; si++)
                        foreach (CellEntry entry in wb.Sheets[si].Cells.Entries)
                            if (entry.Cell != null && !string.IsNullOrEmpty(entry.Cell.Comment))
                            {
                                w.Write(si); w.Write(entry.Row); w.Write(entry.Col); w.Write(entry.Cell.Comment);
                            }
                    w.Flush();
                    fs.Flush(true);
                }
            });
            wb.XlsxSource = null;
        }

        private static void SaveNativeLegacy(Workbook wb, string path)
        {
            long totalCells = 0;
            foreach (Sheet s in wb.Sheets) totalCells += s.Cells.Count;
            if (totalCells > MaxCellsTotal)
                throw new FileFormatException("El libro supera el máximo de celdas del formato .crb.");
            string dir = Path.GetDirectoryName(Path.GetFullPath(path));
            if (!Directory.Exists(dir)) throw new DirectoryNotFoundException("No existe la carpeta de destino.");
            string temp = Path.Combine(dir, "~calcrapido_" + Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                using (FileStream fs = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                using (BinaryWriter w = new BinaryWriter(fs, new UTF8Encoding(false)))
                {
                    w.Write(Encoding.ASCII.GetBytes(Magic));
                    w.Write(Version);
                    w.Write(wb.Sheets.Count);
                    w.Write(wb.ActiveSheetIndex);
                    w.Write(wb.Date1904);
                    w.Write(wb.DefinedNames.Count);
                    foreach (DefinedName dn in wb.DefinedNames)
                    {
                        w.Write(dn.Name ?? "");
                        w.Write(dn.Formula ?? "");
                        w.Write(dn.LocalSheetId);
                        w.Write(dn.Hidden);
                        w.Write(dn.Comment ?? "");
                    }
                    foreach (Sheet sheet in wb.Sheets)
                    {
                        w.Write(sheet.Name ?? "Hoja");
                        w.Write(sheet.ColWidths.Count);
                        foreach (KeyValuePair<int, float> kv in sheet.ColWidths)
                        {
                            w.Write(kv.Key);
                            w.Write(kv.Value);
                        }
                        w.Write(sheet.RowHeights.Count);
                        foreach (KeyValuePair<int, float> kv in sheet.RowHeights)
                        {
                            w.Write(kv.Key);
                            w.Write(kv.Value);
                        }
                        w.Write(sheet.HiddenRows.Count);
                        foreach (int row in sheet.HiddenRows) w.Write(row);
                        w.Write(sheet.HiddenCols.Count);
                        foreach (int col in sheet.HiddenCols) w.Write(col);
                        w.Write(sheet.Merges.Count);
                        foreach (MergeRange m in sheet.Merges)
                        {
                            w.Write(m.Row1); w.Write(m.Col1); w.Write(m.Row2); w.Write(m.Col2);
                        }
                        w.Write(sheet.FreezeRows);
                        w.Write(sheet.FreezeCols);
                        List<CellEntry> entries = new List<CellEntry>(sheet.Cells.Entries);
                        entries.Sort(delegate(CellEntry a, CellEntry b)
                        {
                            int cmp = a.Row.CompareTo(b.Row);
                            return cmp != 0 ? cmp : a.Col.CompareTo(b.Col);
                        });
                        w.Write(entries.Count);
                        foreach (CellEntry entry in entries)
                        {
                            Cell cell = entry.Cell;
                            w.Write(entry.Row);
                            w.Write(entry.Col);
                            byte kind = cell.IsFormula ? (byte)255 : (byte)cell.Value.Kind;
                            w.Write(kind);
                            w.Write(cell.Raw != null);
                            if (cell.Raw != null) w.Write(cell.Raw);
                            if (kind == (byte)ValueKind.Number) w.Write(cell.Value.Number);
                            else if (kind == (byte)ValueKind.Bool) w.Write(cell.Value.Bool);
                            else if (kind == (byte)ValueKind.Error) w.Write(cell.Value.Error ?? "");
                            bool hasStyle = cell.Style != null && !cell.Style.IsDefault();
                            w.Write(hasStyle);
                            if (hasStyle) WriteStyle(w, cell.Style);
                            bool hasLink = !string.IsNullOrEmpty(cell.Hyperlink);
                            w.Write(hasLink);
                            if (hasLink)
                            {
                                w.Write(cell.Hyperlink);
                                w.Write(cell.HyperlinkInternal);
                                w.Write(cell.HyperlinkTooltip ?? "");
                            }
                        }
                        w.Write(sheet.Charts.Count);
                        foreach (SheetChart chart in sheet.Charts)
                        {
                            w.Write((byte)chart.Kind);
                            w.Write(chart.Title ?? "");
                            w.Write(chart.ShowLegend);
                            w.Write(chart.ShowAxes);
                            w.Write(chart.Stacked);
                            w.Write(chart.FromRow);
                            w.Write(chart.FromCol);
                            w.Write(chart.ToRow);
                            w.Write(chart.ToCol);
                            w.Write(chart.FromColOff);
                            w.Write(chart.FromRowOff);
                            w.Write(chart.ToColOff);
                            w.Write(chart.ToRowOff);
                            w.Write(chart.WidthPx);
                            w.Write(chart.HeightPx);
                            w.Write(chart.Series.Count);
                            foreach (ChartSeries ser in chart.Series)
                            {
                                w.Write(ser.Name ?? "");
                                w.Write(ser.NameFormula ?? "");
                                w.Write(ser.CategoriesFormula ?? "");
                                w.Write(ser.ValuesFormula ?? "");
                                w.Write(ser.XValuesFormula ?? "");
                                w.Write(ser.Color.IsEmpty ? 0 : ser.Color.ToArgb());
                            }
                        }
                        w.Write(sheet.Validations.Count);
                        foreach (DataValidationRule rule in sheet.Validations)
                        {
                            w.Write(rule.Row1); w.Write(rule.Col1);
                            w.Write(rule.Row2); w.Write(rule.Col2);
                            w.Write(rule.SourceRange ?? "");
                            w.Write(rule.Message ?? "");
                            w.Write(rule.AllowBlank);
                            w.Write(rule.Items.Count);
                            foreach (string item in rule.Items) w.Write(item ?? "");
                        }
                        w.Write(sheet.Images.Count);
                        foreach (SheetImage img in sheet.Images)
                        {
                            w.Write(img.FromRow); w.Write(img.FromCol);
                            w.Write(img.ToRow); w.Write(img.ToCol);
                            w.Write(img.FromColOff); w.Write(img.FromRowOff);
                            w.Write(img.ToColOff); w.Write(img.ToRowOff);
                            w.Write(img.WidthPx); w.Write(img.HeightPx);
                            byte[] bytes = new byte[0];
                            if (img.Image != null)
                            {
                                using (MemoryStream ms = new MemoryStream())
                                {
                                    img.Image.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
                                    bytes = ms.ToArray();
                                }
                            }
                            w.Write(bytes.Length);
                            w.Write(bytes);
                        }
                        w.Write(sheet.AutoFilterRef ?? "");
                    }
                    w.Flush();
                    fs.Flush(true);
                }
                if (File.Exists(path))
                {
                    try { File.Replace(temp, path, null); }
                    catch (PlatformNotSupportedException ex) { throw new IOException("El sistema de archivos no permite el reemplazo atómico.", ex); }
                    catch (IOException ex) { throw new IOException("No se pudo reemplazar el archivo; el original no fue modificado.", ex); }
                }
                else File.Move(temp, path);
            }
            finally
            {
                if (File.Exists(temp))
                {
                    try { File.Delete(temp); } catch (Exception caught) { Diagnostics.NoteOnce("limpieza temporal en FileIO", caught); }
                }
            }
            wb.XlsxSource = null;
        }

        private static void WriteStyle(BinaryWriter w, CellStyle s)
        {
            int flags = 0;
            if (s.Bold) flags |= 1;
            if (s.Italic) flags |= 2;
            if (s.Underline) flags |= 4;
            if (s.WrapText) flags |= 8;
            w.Write((byte)flags);
            w.Write((sbyte)s.Align);
            w.Write((byte)s.Format);
            w.Write((byte)Math.Max(0, Math.Min(10, s.Decimals)));
            w.Write(s.FontSize);
            w.Write(s.FontColor.ToArgb());
            w.Write(s.FillColor.IsEmpty ? 0 : s.FillColor.ToArgb());
            w.Write((byte)s.Borders);
            w.Write(s.FontName ?? "Segoe UI");
            w.Write(s.CustomFormat ?? "");
        }

        private static string ReadBoundedString(BinaryReader r, int maxBytes)
        {
            int length = 0;
            int shift = 0;
            while (true)
            {
                if (shift > 28) throw new FileFormatException("Cadena no válida en el archivo .crb.");
                byte b = r.ReadByte();
                length |= (b & 0x7F) << shift;
                if ((b & 0x80) == 0) break;
                shift += 7;
            }
            if (length < 0 || length > maxBytes)
                throw new FileFormatException("Cadena demasiado grande en el archivo .crb.");
            byte[] bytes = r.ReadBytes(length);
            if (bytes.Length != length) throw new EndOfStreamException();
            return Encoding.UTF8.GetString(bytes);
        }

        private static CellStyle ReadStyle(BinaryReader r, int version)
        {
            CellStyle s = new CellStyle();
            int flags = r.ReadByte();
            s.SetBold((flags & 1) != 0);
            s.SetItalic((flags & 2) != 0);
            s.SetUnderline((flags & 4) != 0);
            s.SetWrapText((flags & 8) != 0);
            s.SetAlign(r.ReadSByte());
            if (s.Align < -1 || s.Align > 2) s.SetAlign(-1);
            s.SetFormatValue((NumberFormatKind)r.ReadByte());
            if ((int)s.Format < 0 || (int)s.Format > 7) s.SetFormatValue(NumberFormatKind.General);
            s.SetDecimalsValue(r.ReadByte());
            s.SetFontSize(r.ReadSingle());
            if (s.FontSize < 6 || s.FontSize > 72) s.SetFontSize(10);
            s.SetFontColor(Color.FromArgb(r.ReadInt32()));
            int fill = r.ReadInt32();
            s.SetFillColor(fill == 0 ? Color.Empty : Color.FromArgb(fill));
            s.SetBorders((BorderFlags)r.ReadByte());
            s.SetFontName(ReadBoundedString(r, 1024));
            if (string.IsNullOrEmpty(s.FontName)) s.SetFontName("Segoe UI");
            if (version >= 2) s.SetCustomFormat(ReadBoundedString(r, 8192));
            return s;
        }

        private static void ThrowIfCancelled(Func<bool> isCancelled)
        {
            if (isCancelled != null && isCancelled()) throw new OperationCanceledException();
        }

        private static string WritePackageTemp(string preferredPath, byte[] package)
        {
            try
            {
                WritePackageTempCore(preferredPath, package);
                return preferredPath;
            }
            catch (UnauthorizedAccessException)
            {
                string fallback = Path.Combine(Path.GetTempPath(), "~minicell-crb-load-" + Guid.NewGuid().ToString("N") + ".xlsx");
                WritePackageTempCore(fallback, package);
                return fallback;
            }
            catch (IOException)
            {
                string fallback = Path.Combine(Path.GetTempPath(), "~minicell-crb-load-" + Guid.NewGuid().ToString("N") + ".xlsx");
                WritePackageTempCore(fallback, package);
                return fallback;
            }
        }

        private static void WritePackageTempCore(string path, byte[] package)
        {
            try
            {
                using (FileStream fs = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None, 4096,
                    FileOptions.Encrypted))
                {
                    fs.Write(package, 0, package.Length);
                    fs.Flush(true);
                }
            }
            catch
            {
                // EFS puede no estar disponible en todos los volúmenes.
                File.WriteAllBytes(path, package);
            }
        }

        public static Workbook LoadNative(string path, Func<bool> isCancelled = null)
        {
            ThrowIfCancelled(isCancelled);
            FileInfo fi = new FileInfo(path);
            if (fi.Length > 120L * 1024 * 1024) throw new FileFormatException("El archivo .crb es demasiado grande.");
            try
            {
                using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
                using (BinaryReader r = new BinaryReader(fs, new UTF8Encoding(false)))
                {
                    byte[] magic = r.ReadBytes(4);
                    if (magic.Length != 4 || Encoding.ASCII.GetString(magic) != Magic)
                        throw new FileFormatException("El archivo no es un libro de Mini Cell.");
                    int version = r.ReadInt32();
                    if (version < 1 || version > Version)
                        throw new FileFormatException("Versión de archivo no compatible.");
                    if (version == 8)
                    {
                        int packageLength = r.ReadInt32();
                        long available = r.BaseStream.Length - r.BaseStream.Position;
                        if (packageLength <= 0 || packageLength > 256 * 1024 * 1024 || packageLength > available)
                            throw new FileFormatException("El paquete nativo .crb está incompleto o es demasiado grande.");
                        byte[] package = r.ReadBytes(packageLength);
                        if (package.Length != packageLength) throw new EndOfStreamException();
                        string packageDir = Path.GetDirectoryName(Path.GetFullPath(path));
                        string packagePath = Path.Combine(packageDir, "~minicell-crb-load-" + Guid.NewGuid().ToString("N") + ".xlsx");
                        try
                        {
                            packagePath = WritePackageTemp(packagePath, package);
                            Workbook loaded = XlsxIO.Load(packagePath, isCancelled);
                            int commentCount = r.ReadInt32();
                            if (commentCount < 0 || commentCount > 100000) throw new FileFormatException("Comentarios no válidos en el archivo .crb.");
                            for (int ci = 0; ci < commentCount; ci++)
                            {
                                int si = r.ReadInt32(); int cr = r.ReadInt32(); int cc = r.ReadInt32();
                                string text = ReadBoundedString(r, 32767);
                                if (si >= 0 && si < loaded.Sheets.Count && cr >= 0 && cr < Limits.MaxRows && cc >= 0 && cc < Limits.MaxCols)
                                    loaded.Sheets[si].GetOrCreate(cr, cc).SetComment(text);
                            }
                            loaded.XlsxSource = null;
                            loaded.LegacyXlsPath = null;
                            return loaded;
                        }
                        finally
                        {
                            try { if (File.Exists(packagePath)) File.Delete(packagePath); } catch (Exception caught) { Diagnostics.NoteOnce("limpieza paquete nativo", caught); }
                        }
                    }
                    int sheetCount = r.ReadInt32();
                    if (sheetCount < 1 || sheetCount > 1000)
                        throw new FileFormatException("Número de hojas no válido.");
                    int active = r.ReadInt32();
                    Workbook wb = new Workbook();
                    wb.Sheets.Clear();
                    long totalCells = 0;
                    if (version >= 3)
                    {
                        wb.Date1904 = r.ReadBoolean();
                        int names = r.ReadInt32();
                        if (names < 0 || names > 100000) throw new FileFormatException("Nombres definidos no válidos.");
                        for (int i = 0; i < names; i++)
                        {
                            DefinedName d = new DefinedName();
                            d.Name = ReadBoundedString(r, 255);
                            d.Formula = ReadBoundedString(r, 8192);
                            d.LocalSheetId = r.ReadInt32();
                            d.Hidden = r.ReadBoolean();
                            d.Comment = ReadBoundedString(r, 4096);
                            wb.DefinedNames.Add(d);
                        }
                    }
                    for (int si = 0; si < sheetCount; si++)
                    {
                        ThrowIfCancelled(isCancelled);
                        string name = ReadBoundedString(r, 255);
                        if (string.IsNullOrEmpty(name)) name = "Hoja" + (si + 1);
                        Sheet sheet = new Sheet(wb, name);
                        int widthCount = r.ReadInt32();
                        if (widthCount < 0 || widthCount > Limits.MaxCols)
                            throw new FileFormatException("Ancho de columnas no válido.");
                        for (int i = 0; i < widthCount; i++)
                        {
                            int col = r.ReadInt32();
                            float width = r.ReadSingle();
                            if (col >= 0 && col < Limits.MaxCols && width > 0)
                                sheet.ColWidths[col] = Math.Max(28f, Math.Min(800f, width));
                        }
                        if (version >= 3)
                        {
                            int rowHeights = r.ReadInt32();
                            if (rowHeights < 0 || rowHeights > Limits.MaxRows) throw new FileFormatException("Altos de fila no válidos.");
                            for (int i = 0; i < rowHeights; i++)
                            {
                                int row = r.ReadInt32();
                                float height = r.ReadSingle();
                                if (row >= 0 && row < Limits.MaxRows && height >= 0)
                                    sheet.SetRowHeightPointsImported(row, height);
                            }
                            int hiddenRows = r.ReadInt32();
                            if (hiddenRows < 0 || hiddenRows > Limits.MaxRows) throw new FileFormatException("Filas ocultas no válidas.");
                            for (int i = 0; i < hiddenRows; i++)
                            {
                                int row = r.ReadInt32();
                                if (row >= 0 && row < Limits.MaxRows) sheet.SetRowHiddenImported(row, true);
                            }
                            int hiddenCols = r.ReadInt32();
                            if (hiddenCols < 0 || hiddenCols > Limits.MaxCols) throw new FileFormatException("Columnas ocultas no válidas.");
                            for (int i = 0; i < hiddenCols; i++)
                            {
                                int col = r.ReadInt32();
                                if (col >= 0 && col < Limits.MaxCols) sheet.SetColumnHiddenImported(col, true);
                            }
                            int merges = r.ReadInt32();
                            if (merges < 0 || merges > 100000) throw new FileFormatException("Combinaciones no válidas.");
                            for (int i = 0; i < merges; i++)
                            {
                                int r1 = r.ReadInt32(), c1 = r.ReadInt32(), r2 = r.ReadInt32(), c2 = r.ReadInt32();
                                if (r1 >= 0 && c1 >= 0 && r2 < Limits.MaxRows && c2 < Limits.MaxCols)
                                    sheet.Merges.Add(new MergeRange(r1, c1, r2, c2));
                            }
                            sheet.RebuildMergeLookup();
                            sheet.FreezeRows = Math.Max(0, Math.Min(Limits.MaxRows - 1, r.ReadInt32()));
                            sheet.FreezeCols = Math.Max(0, Math.Min(Limits.MaxCols - 1, r.ReadInt32()));
                        }
                        int cellCount = r.ReadInt32();
                        if (cellCount < 0 || cellCount > MaxCellsPerSheet)
                            throw new FileFormatException("El archivo contiene demasiadas celdas.");
                        for (int i = 0; i < cellCount; i++)
                        {
                            ThrowIfCancelled(isCancelled);
                            int row = r.ReadInt32();
                            int col = r.ReadInt32();
                            if (row < 0 || row >= Limits.MaxRows || col < 0 || col >= Limits.MaxCols)
                                throw new FileFormatException("Referencia de celda fuera de rango.");
                            byte kind = version >= 3 ? r.ReadByte() : (byte)255;
                            string raw = r.ReadBoolean() ? ReadBoundedString(r, 1048576) : null;
                            double number = 0;
                            bool boolValue = false;
                            string errorValue = null;
                            if (version >= 3)
                            {
                                if (kind == (byte)ValueKind.Number) number = r.ReadDouble();
                                else if (kind == (byte)ValueKind.Bool) boolValue = r.ReadBoolean();
                                else if (kind == (byte)ValueKind.Error) errorValue = ReadBoundedString(r, 256);
                            }
                            CellStyle style = r.ReadBoolean() ? ReadStyle(r, version) : null;
                            bool hasLink = version >= 3 && r.ReadBoolean();
                            string link = hasLink ? ReadBoundedString(r, 4096) : null;
                            bool linkInternal = hasLink && r.ReadBoolean();
                            string linkTooltip = hasLink ? ReadBoundedString(r, 4096) : null;
                            Cell cell = new Cell();
                            if (version >= 3)
                            {
                                if (kind == 255) cell.SetInput(raw);
                                else if (kind == (byte)ValueKind.Text) cell.SetTextLiteral(raw);
                                else if (kind == (byte)ValueKind.Number) cell.SetNumber(number);
                                else if (kind == (byte)ValueKind.Bool) cell.SetInput(boolValue ? "VERDADERO" : "FALSO");
                                else if (kind == (byte)ValueKind.Error) cell.SetError(errorValue);
                                else { cell.SetRaw(raw); cell.SetValue(CellValue.Empty); }
                            }
                            else if (raw != null) cell.SetInput(raw);
                            cell.SetStyleInternal(style);
                            cell.SetHyperlink(link);
                            cell.SetHyperlinkInternal(linkInternal);
                            cell.SetHyperlinkTooltip(linkTooltip);
                            sheet.Store.Set(row, col, cell);
                        }
                        if (version >= 4)
                        {
                            int chartCount = r.ReadInt32();
                            if (chartCount < 0 || chartCount > 10000)
                                throw new FileFormatException("Gráficos no válidos en el archivo .crb.");
                            for (int ci = 0; ci < chartCount; ci++)
                            {
                                SheetChart chart = new SheetChart();
                                chart.ThemePalette = wb.ThemePalette == null ? null : (Color[])wb.ThemePalette.Clone();
                                chart.Kind = (ChartKind)r.ReadByte();
                                if ((int)chart.Kind < 0 || (int)chart.Kind > (int)ChartKind.Unknown)
                                    chart.Kind = ChartKind.Column;
                                chart.Title = ReadBoundedString(r, 4096);
                                chart.ShowLegend = r.ReadBoolean();
                                chart.ShowAxes = r.ReadBoolean();
                                chart.Stacked = r.ReadBoolean();
                                chart.FromRow = r.ReadInt32();
                                chart.FromCol = r.ReadInt32();
                                chart.ToRow = r.ReadInt32();
                                chart.ToCol = r.ReadInt32();
                                chart.FromColOff = r.ReadInt64();
                                chart.FromRowOff = r.ReadInt64();
                                chart.ToColOff = r.ReadInt64();
                                chart.ToRowOff = r.ReadInt64();
                                chart.WidthPx = Math.Max(40, Math.Min(4000, r.ReadInt32()));
                                chart.HeightPx = Math.Max(30, Math.Min(4000, r.ReadInt32()));
                                int seriesCount = r.ReadInt32();
                                if (seriesCount < 0 || seriesCount > 1000)
                                    throw new FileFormatException("Series de gráfico no válidas.");
                                for (int sidx = 0; sidx < seriesCount; sidx++)
                                {
                                    ChartSeries ser = new ChartSeries();
                                    ser.Name = ReadBoundedString(r, 4096);
                                    ser.NameFormula = ReadBoundedString(r, 8192);
                                    ser.CategoriesFormula = ReadBoundedString(r, 8192);
                                    ser.ValuesFormula = ReadBoundedString(r, 8192);
                                    ser.XValuesFormula = ReadBoundedString(r, 8192);
                                    int color = r.ReadInt32();
                                    ser.Color = color == 0 ? Color.Empty : Color.FromArgb(color);
                                    chart.Series.Add(ser);
                                }
                                sheet.Charts.Add(chart);
                            }
                        }
                        if (version >= 5)
                        {
                            int validationCount = r.ReadInt32();
                            if (validationCount < 0 || validationCount > 10000)
                                throw new FileFormatException("Validaciones no válidas en el archivo .crb.");
                            for (int vi = 0; vi < validationCount; vi++)
                            {
                                DataValidationRule rule = new DataValidationRule();
                                rule.Row1 = r.ReadInt32(); rule.Col1 = r.ReadInt32();
                                rule.Row2 = r.ReadInt32(); rule.Col2 = r.ReadInt32();
                                rule.SourceRange = ReadBoundedString(r, 4096);
                                rule.Message = ReadBoundedString(r, 4096);
                                rule.AllowBlank = r.ReadBoolean();
                                int itemCount = r.ReadInt32();
                                if (itemCount < 0 || itemCount > 10000)
                                    throw new FileFormatException("Lista de validación no válida.");
                                for (int ii = 0; ii < itemCount; ii++)
                                    rule.Items.Add(ReadBoundedString(r, 4096));
                                sheet.Validations.Add(rule);
                            }
                        }
                        if (version >= 6)
                        {
                            long imagePixels = 0;
                            int imageCount = r.ReadInt32();
                            if (imageCount < 0 || imageCount > 1000)
                                throw new FileFormatException("Imágenes no válidas en el archivo .crb.");
                            for (int im = 0; im < imageCount; im++)
                            {
                                SheetImage image = new SheetImage();
                                image.FromRow = r.ReadInt32(); image.FromCol = r.ReadInt32();
                                image.ToRow = r.ReadInt32(); image.ToCol = r.ReadInt32();
                                image.FromColOff = r.ReadInt64(); image.FromRowOff = r.ReadInt64();
                                image.ToColOff = r.ReadInt64(); image.ToRowOff = r.ReadInt64();
                                image.WidthPx = Math.Max(1, Math.Min(10000, r.ReadInt32()));
                                image.HeightPx = Math.Max(1, Math.Min(10000, r.ReadInt32()));
                                int len = r.ReadInt32();
                                if (len < 0 || len > 20 * 1024 * 1024) throw new FileFormatException("Imagen demasiado grande.");
                                byte[] bytes = r.ReadBytes(len);
                                if (bytes.Length != len) throw new EndOfStreamException();
                                if (len > 0)
                                {
                                    if (!XlsxIO.IsSafeRasterImage(bytes)) continue;
                                    using (MemoryStream ms = new MemoryStream(bytes))
                                    using (Image src = Image.FromStream(ms))
                                    {
                                        long pixels = (long)src.Width * src.Height;
                                        if (src.Width <= 0 || src.Height <= 0 ||
                                            src.Width > 12000 || src.Height > 12000 ||
                                            pixels > 8000000 || imagePixels + pixels > 40000000) continue;
                                        imagePixels += pixels;
                                        image.Image = new Bitmap(src);
                                    }
                                }
                                sheet.Images.Add(image);
                            }
                        }
                        if (version >= 7) sheet.AutoFilterRef = ReadBoundedString(r, 4096);
                        totalCells += sheet.Cells.Count;
                        if (totalCells > MaxCellsTotal)
                            throw new FileFormatException("El archivo .crb contiene demasiadas celdas en total.");
                        sheet.RecalculateUsedRange();
                        wb.Sheets.Add(sheet);
                    }
                    wb.ActiveSheetIndex = Math.Max(0, Math.Min(wb.Sheets.Count - 1, active));
                    wb.Recalculate();
                    return wb;
                }
            }
            catch (OperationCanceledException) { throw; }
            catch (FileFormatException) { throw; }
            catch (EndOfStreamException) { throw new FileFormatException("El archivo está incompleto o dañado."); }
            catch (IOException ex) { throw new IOException("No se pudo leer el archivo: " + ex.Message, ex); }
            catch (Exception ex) { throw new FileFormatException("No se pudo abrir el libro: " + ex.Message); }
        }

        public static void SaveCsv(Workbook wb, string path)
        {
            Sheet s = wb.ActiveSheet;
            int maxRow = s.UsedMaxRow;
            int maxCol = s.UsedMaxCol;
            if (maxRow < 0) maxRow = 0;
            if (maxCol < 0) maxCol = 0;
            if (maxRow > 200000 || maxCol > 4000)
                throw new FileFormatException("La hoja supera el límite de exportación CSV (200.001 filas o 4.001 columnas).");
            if ((long)(maxRow + 1) * (maxCol + 1) > 2000000)
                throw new FileFormatException("La hoja es demasiado grande para exportarla a CSV.");
            string listSeparator = CultureInfo.CurrentCulture.TextInfo.ListSeparator;
            char separator = string.IsNullOrEmpty(listSeparator) || listSeparator.Length != 1
                ? ',' : listSeparator[0];
            // Con separador de lista «;» (es-CO, es-ES…) Excel espera coma
            // decimal; con «,» el punto. Nunca se escribe el mismo carácter dos
            // veces con significados distintos.
            CultureInfo numbers = CultureInfo.CurrentCulture;
            if (numbers.NumberFormat.NumberDecimalSeparator.Length == 1 &&
                numbers.NumberFormat.NumberDecimalSeparator[0] == separator)
                numbers = CultureInfo.InvariantCulture;
            StringBuilder sb = new StringBuilder();
            for (int row = 0; row <= maxRow; row++)
            {
                for (int col = 0; col <= maxCol; col++)
                {
                    if (col > 0) sb.Append(separator);
                    Cell c = s.GetCell(row, col);
                    if (c == null) continue;
                    string text = CsvText(c, separator, numbers,
                        s.Workbook != null ? s.Workbook.DateOffset : 0.0);
                    // Se entrecomilla también el tabulador: si va suelto, la
                    // detección de separador puede tomar la columna por un TSV.
                    if (text.IndexOfAny(new char[] { separator, '"', '\r', '\n', '\t' }) >= 0)
                    {
                        sb.Append('"');
                        sb.Append(text.Replace("\"", "\"\""));
                        sb.Append('"');
                    }
                    else sb.Append(text);
                }
                sb.Append("\r\n");
            }
            string dir = Path.GetDirectoryName(Path.GetFullPath(path));
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir))
                throw new DirectoryNotFoundException("No existe la carpeta de destino.");
            AtomicIO.Save(path, delegate(string temp)
            {
                File.WriteAllText(temp, sb.ToString(), new UTF8Encoding(true));
            });
        }

        private static string CsvText(Cell cell, char separator, CultureInfo numbers, double dateOffset)
        {
            if (cell == null) return "";
            CellValue value = cell.Value;
            if (numbers == null) numbers = CultureInfo.InvariantCulture;
            string text;
            if (value.Kind == ValueKind.Number)
            {
                CellStyle style = cell.EffectiveStyle;
                bool wantsDate = false, wantsTime = false;
                if (style != null)
                {
                    if (style.Format == NumberFormatKind.Date) wantsDate = true;
                    else if (style.Format == NumberFormatKind.Time) wantsTime = true;
                    else if (style.Format == NumberFormatKind.Custom)
                        HasDateTimeTokens(style.CustomFormat, out wantsDate, out wantsTime);
                }
                if (wantsDate || wantsTime)
                {
                    try
                    {
                        // El serial está en el calendario del libro; se lleva al
                        // 1900 solo para escribir la fecha ISO.
                        DateTime dt = DateTime.FromOADate(value.Number + dateOffset);
                        if (wantsDate && wantsTime)
                            text = dt.ToString("yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture);
                        else if (wantsDate)
                            text = dt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                        else
                            text = dt.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
                    }
                    catch { text = value.Number.ToString("R", numbers); }
                }
                else
                    text = value.Number.ToString("R", numbers);
            }
            else if (value.Kind == ValueKind.Empty) text = "";
            else text = value.ToDisplayString();

            // Solo texto/errores necesitan protección; los números negativos no.
            if (value.Kind != ValueKind.Number) text = CsvGuard.Protect(text);
            return text;
        }

        private static void HasDateTimeTokens(string code, out bool hasDate, out bool hasTime)
        {
            hasDate = false;
            hasTime = false;
            if (string.IsNullOrEmpty(code)) return;
            bool quoted = false;
            for (int i = 0; i < code.Length; i++)
            {
                char c = code[i];
                if (c == '"') { quoted = !quoted; continue; }
                if (quoted) continue;
                if (c == '\\' && i + 1 < code.Length) { i++; continue; }
                if (c == '[')
                {
                    int close = code.IndexOf(']', i + 1);
                    if (close < 0) break;
                    i = close;
                    continue;
                }
                if (c == 'y' || c == 'Y' || c == 'd' || c == 'D') hasDate = true;
                else if (c == 'h' || c == 'H' || c == 's' || c == 'S') hasTime = true;
            }
        }

        public static Workbook LoadCsv(string path, Func<bool> isCancelled = null)
        {
            ThrowIfCancelled(isCancelled);
            FileInfo fi = new FileInfo(path);
            if (fi.Length > 50L * 1024 * 1024) throw new FileFormatException("El archivo CSV es demasiado grande.");
            bool usedFallback;
            Encoding encoding = DetectCsvEncoding(path, out usedFallback);
            char delimiter;
            using (StreamReader sample = new StreamReader(path, encoding, true, 8192))
            {
                char[] buffer = new char[64 * 1024];
                int read = sample.Read(buffer, 0, buffer.Length);
                delimiter = DetectDelimiter(new string(buffer, 0, Math.Max(0, read)));
            }
            Workbook wb = new Workbook();
            if (usedFallback)
                wb.AddLoadWarning("CSV sin UTF-8 válido: se interpretó como Windows-1252.");
            Sheet sheet = wb.Sheets[0];
            int cells = 0;
            int row = 0;
            using (StreamReader reader = new StreamReader(path, encoding, true, 8192))
            {
                // Se parsea fila a fila: antes se guardaba el archivo entero, la
                // cadena decodificada y todas las filas en memoria.
                foreach (List<string> fields in ReadRows(reader, delimiter))
                {
                    ThrowIfCancelled(isCancelled);
                    if (row >= Limits.MaxRows)
                        throw new FileFormatException("El CSV supera el máximo de filas de Mini Cell.");
                    int maxCols = Math.Min(fields.Count, 4000);
                    for (int c = 0; c < maxCols; c++)
                    {
                        string value = fields[c];
                        if (value == null || value.Length == 0) continue;
                        string unguarded;
                        bool guarded = CsvGuard.TryUnprotect(value, out unguarded);
                        if (guarded) value = unguarded;
                        if (++cells > 2000000)
                            throw new FileFormatException("El CSV contiene demasiadas celdas.");
                        // Los teléfonos con + y espacios deben conservarse como texto,
                        // no convertirse en un número que pierde el prefijo. Un valor
                        // protegido al exportar también vuelve como texto, y un
                        // apóstrofo inicial literal se conserva tal cual.
                        if (guarded || (value.Length > 1 && value[0] == '+' && LooksLikePhone(value)) ||
                            value[0] == '\'')
                            sheet.SetTextLiteral(row, c, value);
                        else
                            sheet.SetInput(row, c, value);
                    }
                    row++;
                }
            }
            sheet.RecalculateUsedRange();
            wb.Recalculate();
            return wb;
        }

        /// <summary>
        /// Decide la codificación leyendo el BOM o una muestra: UTF-8 si la
        /// muestra es válida, Windows-1252 si no.
        /// </summary>
        private static Encoding DetectCsvEncoding(string path, out bool usedFallback)
        {
            usedFallback = false;
            byte[] head = new byte[3];
            int headRead;
            using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
                headRead = fs.Read(head, 0, head.Length);
            if (headRead >= 3 && head[0] == 0xEF && head[1] == 0xBB && head[2] == 0xBF)
                return new UTF8Encoding(false);
            if (headRead >= 2 && head[0] == 0xFF && head[1] == 0xFE) return Encoding.Unicode;
            if (headRead >= 2 && head[0] == 0xFE && head[1] == 0xFF) return Encoding.BigEndianUnicode;
            // Validación completa en streaming: así se detectan los bytes no
            // ASCII que aparecen después de la muestra y los caracteres
            // multibyte partidos en cualquier límite.
            try
            {
                Decoder decoder = new UTF8Encoding(false, true).GetDecoder();
                byte[] buffer = new byte[8192];
                char[] chars = new char[8192 + 4];
                using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    int read;
                    while ((read = fs.Read(buffer, 0, buffer.Length)) > 0)
                        decoder.GetChars(buffer, 0, read, chars, 0, false);
                    decoder.GetChars(buffer, 0, 0, chars, 0, true);
                }
                return new UTF8Encoding(false);
            }
            catch (DecoderFallbackException)
            {
                usedFallback = true;
                try { return Encoding.GetEncoding(1252); }
                catch { return Encoding.Default; }
            }
        }

        /// <summary>Filas de un CSV leídas de una en una (comillas y multilínea incluidos).</summary>
        private static IEnumerable<List<string>> ReadRows(TextReader reader, char delimiter)
        {
            List<string> row = new List<string>();
            StringBuilder field = new StringBuilder();
            bool quoted = false;
            int raw;
            while ((raw = reader.Read()) >= 0)
            {
                char c = (char)raw;
                if (quoted)
                {
                    if (c == '"')
                    {
                        if (reader.Peek() == '"') { reader.Read(); field.Append('"'); }
                        else quoted = false;
                    }
                    else field.Append(c);
                }
                else if (c == '"') quoted = true;
                else if (c == delimiter)
                {
                    row.Add(field.ToString());
                    field.Length = 0;
                }
                else if (c == '\r' || c == '\n')
                {
                    if (c == '\r' && reader.Peek() == '\n') reader.Read();
                    row.Add(field.ToString());
                    field.Length = 0;
                    yield return row;
                    row = new List<string>();
                }
                else field.Append(c);
            }
            if (quoted)
                throw new FileFormatException("El CSV tiene comillas sin cerrar.");
            if (field.Length > 0 || row.Count > 0)
            {
                row.Add(field.ToString());
                yield return row;
            }
        }

        private static bool LooksLikePhone(string value)
        {
            if (value == null || value.Length < 2 || value[0] != '+') return false;
            int digits = 0;
            for (int i = 1; i < value.Length; i++)
            {
                char c = value[i];
                if (char.IsDigit(c)) digits++;
                else if (c == ' ' || c == '-' || c == '(' || c == ')' || c == '.') continue;
                else return false;
            }
            return digits >= 7 || value.IndexOfAny(new char[] { ' ', '-', '(', ')' }) >= 0;
        }

        private static char DetectDelimiter(string text)
        {
            int commas = 0, semis = 0, tabs = 0, lines = 0;
            bool quotes = false;
            for (int i = 0; i < text.Length && lines < 10; i++)
            {
                char ch = text[i];
                if (ch == '"') { quotes = !quotes; continue; }
                if (quotes) continue;
                if (ch == '\n') { lines++; continue; }
                if (ch == ',') commas++;
                else if (ch == ';') semis++;
                else if (ch == '\t') tabs++;
            }
            if (tabs > commas && tabs > semis) return '\t';
            // El punto y coma gana también en empate: en español la coma es el
            // separador decimal y no debe confundirse con el de campos.
            if (semis >= commas && semis > 0) return ';';
            return ',';
        }

    }

    /// <summary>
    /// Regla compartida por la exportación y la importación CSV: un texto que
    /// empiece (saltando espacios) por un carácter que puede iniciar una fórmula
    /// se exporta con apóstrofo delante, y al importar ese apóstrofo se quita.
    /// Un apóstrofo literal al principio se duplica para que el ida y vuelta sea
    /// reversible: "'=1+1" viaja como "''=1+1" y vuelve igual.
    /// </summary>
    internal static class CsvGuard
    {
        private const string Dangerous = "=+-@\t\r\n";

        /// <summary>¿El primer carácter que no sea espacio puede iniciar fórmula?</summary>
        public static bool StartsDangerous(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            int i = 0;
            while (i < text.Length && char.IsWhiteSpace(text[i])) i++;
            return i < text.Length && Dangerous.IndexOf(text[i]) >= 0;
        }

        /// <summary>
        /// Texto listo para el CSV: con apóstrofo si puede leerse como fórmula y
        /// con un apóstrofo extra si ya empieza por uno (escape reversible).
        /// </summary>
        public static string Protect(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            if (text[0] == '\'')
            {
                // Apostrofo literal: solo se duplica si lo que sigue parece
                // formula; asi no se confunde con la marca de proteccion.
                if (text.Length > 1 && StartsDangerous(text.Substring(1))) return "'" + text;
                return text;
            }
            return StartsDangerous(text) ? "'" + text : text;
        }

        /// <summary>
        /// Deshace la protección. Devuelve true si el valor traía guarda (de
        /// fórmula o apóstrofo escapado) y deja el texto original en
        /// <paramref name="unguarded"/>.
        /// </summary>
        public static bool TryUnprotect(string text, out string unguarded)
        {
            unguarded = text;
            if (string.IsNullOrEmpty(text) || text[0] != '\'' || text.Length < 2) return false;
            // Apóstrofo literal duplicado: se devuelve uno solo.
            string rest = text.Substring(1);
            if (StartsDangerous(rest)) { unguarded = rest; return true; }
            // Apostrofo duplicado solo cuando lo que sigue es formula:
            // asi un valor ajeno como ''texto se conserva intacto.
            if (rest.Length > 1 && rest[0] == '\'' && StartsDangerous(rest.Substring(1)))
            {
                unguarded = rest;
                return true;
            }
            return false;
        }
    }
}

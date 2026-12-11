using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

namespace MiniCell
{
    /// <summary>Exporta hojas a PDF vectorial con area de impresion, saltos, titulos y encabezados.</summary>
    internal static class PdfExport
    {
        internal sealed class Options
        {
            public bool Landscape;
            public string PageSize = "A4";
            public double MarginLeft = 36, MarginRight = 36, MarginTop = 36, MarginBottom = 36;
            /// <summary>0 = tamaño real, 1 = ajustar a una página, 2 = ajustar al ancho.</summary>
            public int ScaleMode;
            public bool Gridlines = true;
            public bool RepeatHeaderRow = true;
            public bool RepeatHeaderColumn;
            public bool CenterHorizontal;
            public bool CenterVertical;
            public bool AllowOverwrite = true;
            /// <summary>Rango de una hoja (selección actual); -1 = sin límite.</summary>
            public int RangeRow1 = -1, RangeCol1 = -1, RangeRow2 = -1, RangeCol2 = -1;

            public double Width { get { return PageSize == "Carta" ? (Landscape ? 792 : 612) : (Landscape ? 841.89 : 595.28); } }
            public double Height { get { return PageSize == "Carta" ? (Landscape ? 612 : 792) : (Landscape ? 595.28 : 841.89); } }
        }

        private sealed class Chunk
        {
            public List<int> Columns = new List<int>();
            public double Width;
        }

        public static int Export(Workbook wb, IEnumerable<Sheet> sheets, string path, bool landscape)
        {
            return Export(wb, sheets, path, new Options { Landscape = landscape });
        }

        public static int LastUnsupportedCharacters;
        public static int LastSkippedGraphics;
        private static int _skippedGraphics;

        public static int Export(Workbook wb, IEnumerable<Sheet> sheets, string path, Options options)
        {
            PdfDoc doc = new PdfDoc();
            doc.Title = "Mini Cell";
            _skippedGraphics = 0;
            int pages = 0;
            foreach (Sheet sheet in sheets) Render(doc, sheet, options, ref pages);
            if (pages == 0)
            {
                doc.AddPage(options.Width, options.Height);
                pages = 1;
            }
            doc.Save(path, options.AllowOverwrite);
            LastUnsupportedCharacters = doc.UnsupportedCharacters;
            LastSkippedGraphics = _skippedGraphics;
            UnicodeFonts.Trim(32L * 1024 * 1024);
            LastSkippedGraphics = _skippedGraphics;
            UnicodeFonts.Trim(32L * 1024 * 1024);
            return pages;
        }

        private static int Render(PdfDoc doc, Sheet sheet, Options options, ref int pageNumber)
        {
            double pageWidth = options.Width, pageHeight = options.Height;
            double margin = options.MarginLeft, marginRight = options.MarginRight, marginTop = options.MarginTop, bottomMargin = options.MarginBottom, footerSpace = 22;
            int r1 = 0, c1 = 0, r2 = sheet.UsedMaxRow, c2 = sheet.UsedMaxCol;
            if (!string.IsNullOrEmpty(sheet.PrintArea))
            {
                int ar1, ac1, ar2, ac2;
                string printArea = sheet.PrintArea;
                int comma = printArea.IndexOf(",");
                if (comma > 0) printArea = printArea.Substring(0, comma);
                int bang = printArea.LastIndexOf("!");
                if (bang >= 0) printArea = printArea.Substring(bang + 1);
                if (AddressUtil.TryParseRange(printArea, out ar1, out ac1, out ar2, out ac2))
                { r1 = ar1; c1 = ac1; r2 = ar2; c2 = ac2; }
            }
            if (options.RangeRow1 >= 0 && options.RangeRow2 >= options.RangeRow1)
            {
                r1 = Math.Max(0, options.RangeRow1);
                c1 = Math.Max(0, options.RangeCol1);
                r2 = Math.Max(r1, options.RangeRow2);
                c2 = Math.Max(c1, options.RangeCol2);
            }
            if (sheet.Images != null)
                foreach (SheetImage image in sheet.Images)
                    if (image != null) { if (image.FromRow > r2) r2 = image.FromRow; if (image.FromCol > c2) c2 = image.FromCol; }
            if (sheet.Charts != null)
                foreach (SheetChart chart in sheet.Charts)
                    if (chart != null) { if (chart.FromRow > r2) r2 = chart.FromRow; if (chart.FromCol > c2) c2 = chart.FromCol; }

            doc.AddPage(pageWidth, pageHeight);
            if (r2 < r1 || c2 < c1)
            {
                doc.Text(margin, marginTop, sheet.Name, 12, true, false, 60, 60, 60);
                DrawDecorations(doc, sheet, pageNumber + 1, pageWidth, pageHeight, margin, 0, 0);
                pageNumber++;
                return 1;
            }

            List<double> widths = new List<double>();
            for (int c = 0; c <= c2; c++)
            {
                int longest = 0;
                for (int r = r1; r <= r2 && r < r1 + 400; r++)
                {
                    Cell probe = sheet.GetCell(r, c);
                    if (probe == null) continue;
                    int length = NumberFormatter.Format(probe.Value, probe.EffectiveStyle, DateOffset(sheet)).Length;
                    if (length > longest) longest = length;
                }
                widths.Add(Math.Max(36, Math.Min(240, Math.Max(10 + longest * 5.2, sheet.GetColWidth(c)))));
            }
            List<double> rowHeights = new List<double>();
            for (int r = 0; r <= r2; r++)
            {
                double height = Math.Max(10, sheet.GetRowHeightPoints(r));
                for (int c = c1; c <= c2; c++)
                {
                    Cell cell = sheet.GetCell(r, c);
                    if (cell == null || !cell.EffectiveStyle.WrapText) continue;
                    string text = NumberFormatter.Format(cell.Value, cell.EffectiveStyle, DateOffset(sheet));
                    if (string.IsNullOrEmpty(text)) continue;
                    double size = FontSize(cell.EffectiveStyle, 15);
                    int lines = WrapLines(text, widths[c] - 4, size).Count;
                    if (lines > 1) height = Math.Max(height, lines * size * 1.18 + 2);
                }
                rowHeights.Add(height);
            }

            if (options.ScaleMode != 0)
            {
                double totalW = 0, totalH = 0;
                for (int c = c1; c <= c2; c++) totalW += widths[c];
                for (int r = r1; r <= r2; r++) totalH += rowHeights[r];
                double availW = pageWidth - margin - marginRight;
                double availH = pageHeight - marginTop - bottomMargin - footerSpace;
                double factor = options.ScaleMode == 2 ? availW / Math.Max(1, totalW)
                    : Math.Min(availW / Math.Max(1, totalW), availH / Math.Max(1, totalH));
                if (factor > 0 && factor < 1)
                {
                    for (int c = 0; c < widths.Count; c++) widths[c] *= factor;
                    for (int r = 0; r < rowHeights.Count; r++) rowHeights[r] *= factor;
                }
            }
            List<int> titleColumns = ParseTitleColumns(sheet.PrintTitleCols, c1, c2);
            if (options.RepeatHeaderColumn && titleColumns.Count == 0) titleColumns.Add(c1);
            double available = pageWidth - margin - marginRight;
            List<Chunk> chunks = BuildChunks(c1, c2, widths, titleColumns, available);

            HashSet<int> rowBreaks = new HashSet<int>(sheet.PrintRowBreaks);
            _skippedGraphics = 0;
            int pages = 0;
            bool firstChunk = true;
            foreach (Chunk chunk in chunks)
            {
                double headerHeight = string.IsNullOrEmpty(sheet.PrintHeader) ? 0 : 14;
                double offsetX = options.CenterHorizontal ? Math.Max(0, (available - chunk.Width) / 2) : 0;
            double y = marginTop + headerHeight;
                bool headerPending = false;
                int headerRow = r1;
                bool newPage = true;
                for (int r = r1; r <= r2; r++)
                {
                    bool forced = rowBreaks != null && r > r1 && rowBreaks.Contains(r);
                    double limit = pageHeight - bottomMargin - footerSpace;
                    if ((y + rowHeights[r] > limit && r > r1) || forced)
                    {
                        DrawDecorations(doc, sheet, pageNumber + 1, pageWidth, pageHeight, margin, headerHeight, pages + 1);
                        doc.AddPage(pageWidth, pageHeight);
                        pageNumber++;
                        pages++;
                        y = marginTop + headerHeight;
                        headerPending = options.RepeatHeaderRow;
                        newPage = true;
                    }
                    if (headerPending)
                    {
                        y = DrawRow(doc, sheet, headerRow, chunk, widths, rowHeights, titleColumns, margin + offsetX, y, true, options.Gridlines);
                        headerPending = false;
                    }
                    if (newPage)
                    {
                        if (!firstChunk || pages > 0) { }
                        newPage = false;
                    }
                    y = DrawRow(doc, sheet, r, chunk, widths, rowHeights, titleColumns, margin + offsetX, y, r == headerRow, options.Gridlines);
                    DrawFloating(doc, sheet, r, chunk, widths, margin, y - rowHeights[r]);
                }
                DrawDecorations(doc, sheet, pageNumber + 1, pageWidth, pageHeight, margin, headerHeight, pages + 1);
                pageNumber++;
                pages++;
                firstChunk = false;
                if (chunk != chunks[chunks.Count - 1]) doc.AddPage(pageWidth, pageHeight);
            }
            return Math.Max(1, pages);
        }

        private static List<int> ParseTitleColumns(string reference, int c1, int c2)
        {
            List<int> columns = new List<int>();
            if (string.IsNullOrEmpty(reference)) return columns;
            int r1, tc1, r2, tc2;
            string text = reference.Replace("$", "").Trim();
            if (!text.Contains(":")) text = text + ":" + text;
            if (AddressUtil.TryParseRange(text, out r1, out tc1, out r2, out tc2))
                for (int c = tc1; c <= tc2 && c < c1; c++) columns.Add(c);
            return columns;
        }

        private static List<Chunk> BuildChunks(int c1, int c2, List<double> widths, List<int> titleColumns, double available)
        {
            List<Chunk> chunks = new List<Chunk>();
            Chunk current = new Chunk();
            double titleWidth = 0;
            for (int i = 0; i < titleColumns.Count; i++) titleWidth += widths[titleColumns[i]];
            current.Width = titleWidth;
            for (int c = c1; c <= c2; c++)
            {
                double width = widths[c];
                if (current.Columns.Count > 0 && current.Width + width > available)
                {
                    chunks.Add(current);
                    current = new Chunk();
                    current.Width = titleWidth;
                }
                current.Columns.Add(c);
                current.Width += width;
            }
            chunks.Add(current);
            return chunks;
        }

        private static double DrawRow(PdfDoc doc, Sheet sheet, int row, Chunk chunk,
                                      List<double> widths, List<double> rowHeights, List<int> titleColumns,
                                      double margin, double y, bool header, bool gridlines)
        {
            double height = rowHeights[row];
            double x = margin;
            List<int> columns = new List<int>();
            columns.AddRange(titleColumns);
            columns.AddRange(chunk.Columns);
            for (int index = 0; index < columns.Count; index++)
            {
                int c = columns[index];
                bool isTitle = index < titleColumns.Count;
                double width = widths[c];
                if (isTitle && row == 0) doc.FillRect(x, y, width, height, 244, 244, 244);
                Cell cell = sheet.GetCell(row, c);
                CellStyle style = cell == null ? CellStyle.Default : cell.EffectiveStyle;
                MergeRange merge = sheet.GetMergeAt(row, c);
                if (merge != null && merge.Col1 != c) { x += width; continue; }
                if (merge != null && merge.Col2 > c)
                {
                    double extra = 0;
                    for (int mc = c + 1; mc <= merge.Col2 && mc < widths.Count; mc++) extra += widths[mc];
                    width += extra;
                }
                if (header) doc.FillRect(x, y, width, height, 232, 232, 232);
                else if (style.FillColor.A > 0 && !(style.FillColor.R == 255 && style.FillColor.G == 255 && style.FillColor.B == 255))
                    doc.FillRect(x, y, width, height, style.FillColor.R, style.FillColor.G, style.FillColor.B);

                string text = cell == null ? "" : NumberFormatter.Format(cell.Value, style, DateOffset(sheet));
                if (!string.IsNullOrEmpty(text))
                {
                    bool numeric = cell != null && cell.Value.Kind == ValueKind.Number;
                    double size = FontSize(style, height);
                    doc.BeginClip(x, y, width, height);
                    if (style.WrapText)
                    {
                        List<string> lines = WrapLines(text, width - 4, size);
                        double lineY = y + 1;
                        for (int i = 0; i < lines.Count; i++)
                        {
                            if (lineY + size > y + height) break;
                            doc.Text(x + 2, lineY, lines[i], size, style.Bold || header, style.Italic,
                                style.FontColor.R, style.FontColor.G, style.FontColor.B);
                            lineY += size * 1.18;
                        }
                    }
                    else
                    {
                        double textWidth = ApproximateWidth(text, size);
                        double tx = numeric ? x + width - textWidth - 2 : x + 2;
                        if (numeric && textWidth + 4 > width) tx = x + 2;
                        doc.Text(tx, y + 1, text, size, style.Bold || header, style.Italic,
                            style.FontColor.R, style.FontColor.G, style.FontColor.B);
                    }
                    doc.EndClip();
                }
                if (gridlines) doc.Line(x, y, x, y + height, 0.4, 190);
                x += width;
            }
            if (gridlines) 
            {
                doc.Line(margin, y + height, x, y + height, 0.4, 190);
                doc.Line(x, y, x, y + height, 0.4, 190);
            }
            return y + height;
        }

        private static void DrawFloating(PdfDoc doc, Sheet sheet, int row, Chunk chunk, List<double> widths,
                                         double margin, double rowTop)
        {
            double left = margin;
            for (int i = 0; i < chunk.Columns.Count; i++)
            {
                int col = chunk.Columns[i];
                {
                    if (sheet.Images != null)
                    foreach (SheetImage image in sheet.Images)
                    {
                        if (image == null || image.Image == null || image.FromRow != row || image.FromCol != col) continue;
                        double width = image.WidthPx > 0 ? image.WidthPx * 0.75 : 150;
                        double height = image.HeightPx > 0 ? image.HeightPx * 0.75 : 112;
                        try
                        {
                            int w, h;
                            byte[] jpeg = ToJpeg(image.Image, out w, out h);
                            doc.Image(doc.AddImage(jpeg, w, h), ColumnX(chunk, widths, col, margin), rowTop, width, height);
                        }
                        catch (Exception caught) { Diagnostics.NoteOnce("error tolerado", caught); }
                    }
                }
                if (sheet.Charts != null)
                {
                    foreach (SheetChart chart in sheet.Charts)
                    {
                        if (chart == null || chart.FromRow != row || chart.FromCol != col) continue;
                        double width = Math.Max(80, chart.WidthPx * 0.75);
                        double height = Math.Max(60, chart.HeightPx * 0.75);
                        try
                        {
                            using (Bitmap bitmap = new Bitmap(Math.Max(80, chart.WidthPx), Math.Max(60, chart.HeightPx)))
                            using (Graphics g = Graphics.FromImage(bitmap))
                            {
                                ChartRenderer.Draw(g, new RectangleF(0, 0, bitmap.Width, bitmap.Height), chart, sheet.Workbook, sheet);
                                int w, h;
                                byte[] jpeg = ToJpeg(bitmap, out w, out h);
                                doc.Image(doc.AddImage(jpeg, w, h), ColumnX(chunk, widths, col, margin), rowTop, width, height);
                            }
                        }
                        catch (Exception caught) { Diagnostics.NoteOnce("error tolerado", caught); }
                    }
                }
                left += widths[col];
            }
        }

        private static double ColumnX(Chunk chunk, List<double> widths, int col, double margin)
        {
            double x = margin;
            foreach (int c in chunk.Columns) { if (c == col) break; x += widths[c]; }
            return x;
        }

        private static byte[] ToJpeg(Image image, out int width, out int height)
        {
            using (MemoryStream stream = new MemoryStream())
            {
                using (Bitmap copy = new Bitmap(image))
                {
                    width = copy.Width;
                    height = copy.Height;
                    copy.Save(stream, ImageFormat.Jpeg);
                }
                return stream.ToArray();
            }
        }

        private static double FontSize(CellStyle style, double maxHeight)
        {
            double size = style.FontSize > 0 ? style.FontSize * 0.75 : 9;
            return Math.Max(6, Math.Min(size, maxHeight - 3));
        }

        private static List<string> WrapLines(string text, double width, double size)
        {
            List<string> lines = new List<string>();
            if (string.IsNullOrEmpty(text)) { lines.Add(""); return lines; }
            string[] words = text.Split(' ');
            string current = "";
            foreach (string word in words)
            {
                string candidate = current.Length == 0 ? word : current + " " + word;
                if (ApproximateWidth(candidate, size) <= width || current.Length == 0) current = candidate;
                else { lines.Add(current); current = word; }
            }
            lines.Add(current);
            return lines;
        }

        private static double ApproximateWidth(string text, double size)
        {
            return (text ?? "").Length * size * 0.5;
        }

        private static double DateOffset(Sheet sheet)
        {
            return sheet.Workbook != null && sheet.Workbook.Date1904 ? 1462 : 0;
        }

        private static string Expand(string template, Sheet sheet, int page)
        {
            if (string.IsNullOrEmpty(template)) return "";
            return template.Replace("&P", page.ToString()).Replace("&F", sheet.Name ?? "")
                           .Replace("&A", "").Replace("&D", DateTime.Now.ToString("d"));
        }

        private static void DrawDecorations(PdfDoc doc, Sheet sheet, int page, double width, double height,
                                            double margin, double headerHeight, int totalGuessed)
        {
            if (!string.IsNullOrEmpty(sheet.PrintHeader))
                doc.Text(margin, margin - 12, Expand(sheet.PrintHeader, sheet, page), 9, false, false, 90, 90, 90);
            if (!string.IsNullOrEmpty(sheet.PrintFooter))
            {
                doc.Text(margin, height - margin + 4, Expand(sheet.PrintFooter, sheet, page), 8, false, false, 90, 90, 90);
                return;
            }
            doc.Line(margin, height - margin, width - margin, height - margin, 0.5, 200);
            doc.Text(margin, height - margin + 4, sheet.Name, 8, false, false, 90, 90, 90);
            string label = "Página " + page;
            doc.Text(width - margin - ApproximateWidth(label, 8), height - margin + 4, label, 8, false, false, 90, 90, 90);
        }
    }
}

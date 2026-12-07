using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

namespace CalcRapido
{
    /// <summary>Exporta hojas a PDF vectorial: celdas combinadas, ajuste de texto, imagenes y graficos.</summary>
    internal static class PdfExport
    {
        internal sealed class Options
        {
            public bool Landscape;
            public string PageSize = "A4";

            public double Width { get { return PageSize == "Carta" ? (Landscape ? 792 : 612) : (Landscape ? 841.89 : 595.28); } }
            public double Height { get { return PageSize == "Carta" ? (Landscape ? 612 : 792) : (Landscape ? 595.28 : 841.89); } }
        }

        public static int Export(Workbook wb, IEnumerable<Sheet> sheets, string path, bool landscape)
        {
            return Export(wb, sheets, path, new Options { Landscape = landscape });
        }

        public static int Export(Workbook wb, IEnumerable<Sheet> sheets, string path, Options options)
        {
            PdfDoc doc = new PdfDoc();
            doc.Title = "Mini Excel";
            int pages = 0;
            foreach (Sheet sheet in sheets) pages += Render(doc, sheet, options);
            if (pages == 0)
            {
                doc.AddPage(options.Width, options.Height);
                pages = 1;
            }
            doc.Save(path);
            return pages;
        }

        private static int Render(PdfDoc doc, Sheet sheet, Options options)
        {
            double pageWidth = options.Width, pageHeight = options.Height;
            double margin = 36, footerSpace = 22;
            int lastRow = sheet.UsedMaxRow, lastCol = sheet.UsedMaxCol;
            if (sheet.Images != null)
                foreach (SheetImage image in sheet.Images)
                    if (image != null) { if (image.FromRow > lastRow) lastRow = image.FromRow; if (image.FromCol > lastCol) lastCol = image.FromCol; }
            if (sheet.Charts != null)
                foreach (SheetChart chart in sheet.Charts)
                    if (chart != null) { if (chart.FromRow > lastRow) lastRow = chart.FromRow; if (chart.FromCol > lastCol) lastCol = chart.FromCol; }
            doc.AddPage(pageWidth, pageHeight);
            if (lastRow < 0 || lastCol < 0)
            {
                doc.Text(margin, margin, sheet.Name, 12, true, false, 60, 60, 60);
                DrawFooter(doc, sheet, 1, pageWidth, pageHeight, margin);
                return 1;
            }

            List<double> columnWidths = ColumnWidths(sheet, lastRow, lastCol, pageWidth - margin * 2);
            List<double> rowHeights = RowHeights(sheet, lastRow, lastCol, columnWidths);

            int page = 1;
            double y = margin;
            bool headerPending = false;
            int headerRow = 0;
            for (int r = 0; r <= lastRow; r++)
            {
                double rowHeight = rowHeights[r];
                double limit = pageHeight - margin - footerSpace;
                if (y + rowHeight > limit && r > 0)
                {
                    DrawFooter(doc, sheet, page, pageWidth, pageHeight, margin);
                    doc.AddPage(pageWidth, pageHeight);
                    page++;
                    y = margin;
                    headerPending = true;
                }
                if (headerPending)
                {
                    y = DrawRow(doc, sheet, headerRow, lastCol, columnWidths, rowHeights, margin, y, true);
                    headerPending = false;
                }
                y = DrawRow(doc, sheet, r, lastCol, columnWidths, rowHeights, margin, y, r == headerRow);
                DrawFloating(doc, sheet, r, columnWidths, margin, y - rowHeights[r], pageHeight);
            }
            DrawFooter(doc, sheet, page, pageWidth, pageHeight, margin);
            return page;
        }

        private static List<double> ColumnWidths(Sheet sheet, int lastRow, int lastCol, double available)
        {
            List<double> widths = new List<double>();
            double total = 0;
            for (int c = 0; c <= lastCol; c++)
            {
                int longest = 0;
                for (int r = 0; r <= lastRow && r < 400; r++)
                {
                    Cell probe = sheet.GetCell(r, c);
                    if (probe == null) continue;
                    int length = NumberFormatter.Format(probe.Value, probe.EffectiveStyle, DateOffset(sheet)).Length;
                    if (length > longest) longest = length;
                }
                double width = Math.Max(36, Math.Min(240, 10 + longest * 5.2));
                widths.Add(width);
                total += width;
            }
            if (total > available && total > 0)
            {
                double scale = available / total;
                for (int i = 0; i < widths.Count; i++) widths[i] *= scale;
            }
            return widths;
        }

        private static List<double> RowHeights(Sheet sheet, int lastRow, int lastCol, List<double> widths)
        {
            List<double> heights = new List<double>();
            for (int r = 0; r <= lastRow; r++)
            {
                double height = Math.Max(10, sheet.GetRowHeightPoints(r));
                for (int c = 0; c <= lastCol && c < widths.Count; c++)
                {
                    Cell cell = sheet.GetCell(r, c);
                    if (cell == null) continue;
                    CellStyle style = cell.EffectiveStyle;
                    if (!style.WrapText) continue;
                    string text = NumberFormatter.Format(cell.Value, style, DateOffset(sheet));
                    if (string.IsNullOrEmpty(text)) continue;
                    double size = FontSize(style, 15);
                    int lines = WrapLines(text, widths[c] - 4, size).Count;
                    if (lines > 1) height = Math.Max(height, lines * size * 1.18 + 2);
                }
                heights.Add(height);
            }
            return heights;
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
                if (ApproximateWidth(candidate, size) <= width || current.Length == 0)
                {
                    current = candidate;
                }
                else
                {
                    lines.Add(current);
                    current = word;
                }
            }
            lines.Add(current);
            return lines;
        }

        private static double DrawRow(PdfDoc doc, Sheet sheet, int row, int lastCol,
                                      List<double> widths, List<double> rowHeights,
                                      double margin, double y, bool header)
        {
            double height = rowHeights[row];
            double x = margin;
            for (int c = 0; c <= lastCol && c < widths.Count; c++)
            {
                MergeRange merge = sheet.GetMergeAt(row, c);
                if (merge != null && (merge.Row1 != row || merge.Col1 != c))
                {
                    x += widths[c];
                    continue;
                }
                double width = widths[c];
                double cellHeight = height;
                if (merge != null)
                {
                    width = 0;
                    for (int mc = merge.Col1; mc <= merge.Col2 && mc < widths.Count; mc++) width += widths[mc];
                    cellHeight = 0;
                    for (int mr = merge.Row1; mr <= merge.Row2 && mr < rowHeights.Count; mr++) cellHeight += rowHeights[mr];
                }

                Cell cell = sheet.GetCell(row, c);
                CellStyle style = cell == null ? CellStyle.Default : cell.EffectiveStyle;
                if (header) doc.FillRect(x, y, width, cellHeight, 232, 232, 232);
                else if (style.FillColor.A > 0 && !(style.FillColor.R == 255 && style.FillColor.G == 255 && style.FillColor.B == 255))
                    doc.FillRect(x, y, width, cellHeight, style.FillColor.R, style.FillColor.G, style.FillColor.B);

                string text = cell == null ? "" : NumberFormatter.Format(cell.Value, style, DateOffset(sheet));
                if (!string.IsNullOrEmpty(text))
                {
                    bool numeric = cell != null && cell.Value.Kind == ValueKind.Number;
                    double size = FontSize(style, cellHeight);
                    doc.BeginClip(x, y, width, cellHeight);
                    if (style.WrapText)
                    {
                        List<string> lines = WrapLines(text, width - 4, size);
                        double lineY = y + 1;
                        for (int i = 0; i < lines.Count; i++)
                        {
                            if (lineY + size > y + cellHeight) break;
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
                x += width;
            }
            doc.Line(margin, y + height, margin + Total(widths), y + height, 0.4, 190);
            double gx = margin;
            for (int c = 0; c <= lastCol && c < widths.Count; c++)
            {
                doc.Line(gx, y, gx, y + height, 0.4, 190);
                gx += widths[c];
            }
            doc.Line(gx, y, gx, y + height, 0.4, 190);
            return y + height;
        }

        private static void DrawFloating(PdfDoc doc, Sheet sheet, int row, List<double> widths, double margin,
                                         double rowTop, double pageHeight)
        {
            if (sheet.Images != null)
            {
                foreach (SheetImage image in sheet.Images)
                {
                    if (image == null || image.Image == null || image.FromRow != row) continue;
                    double x = ColumnX(widths, image.FromCol, margin);
                    double width = image.WidthPx > 0 ? image.WidthPx * 0.75 : 150;
                    double height = image.HeightPx > 0 ? image.HeightPx * 0.75 : 112;
                    try
                    {
                        int w, h;
                        byte[] jpeg = ToJpeg(image.Image, out w, out h);
                        int index = doc.AddImage(jpeg, w, h);
                        doc.Image(index, x, rowTop, width, height);
                    }
                    catch (Exception) { }
                }
            }
            if (sheet.Charts != null)
            {
                foreach (SheetChart chart in sheet.Charts)
                {
                    if (chart == null || chart.FromRow != row) continue;
                    double x = ColumnX(widths, chart.FromCol, margin);
                    double width = Math.Max(80, chart.WidthPx * 0.75);
                    double height = Math.Max(60, chart.HeightPx * 0.75);
                    try
                    {
                        using (Bitmap bitmap = new Bitmap(Math.Max(80, chart.WidthPx), Math.Max(60, chart.HeightPx)))
                        using (Graphics g = Graphics.FromImage(bitmap))
                        {
                            ChartRenderer.Draw(g, new RectangleF(0, 0, bitmap.Width, bitmap.Height), chart,
                                sheet.Workbook, sheet);
                            int w, h;
                            byte[] jpeg = ToJpeg(bitmap, out w, out h);
                            int index = doc.AddImage(jpeg, w, h);
                            doc.Image(index, x, rowTop, width, height);
                        }
                    }
                    catch (Exception) { }
                }
            }
        }

        private static double ColumnX(List<double> widths, int col, double margin)
        {
            double x = margin;
            for (int i = 0; i < col && i < widths.Count; i++) x += widths[i];
            return x;
        }

        private static byte[] ToJpeg(Image image, out int width, out int height)
        {
            width = image.Width;
            height = image.Height;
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

        private static double Total(List<double> widths)
        {
            double total = 0;
            for (int i = 0; i < widths.Count; i++) total += widths[i];
            return total;
        }

        private static double ApproximateWidth(string text, double size)
        {
            return (text ?? "").Length * size * 0.5;
        }

        private static double DateOffset(Sheet sheet)
        {
            return sheet.Workbook != null && sheet.Workbook.Date1904 ? 1462 : 0;
        }

        private static void DrawFooter(PdfDoc doc, Sheet sheet, int page, double width, double height, double margin)
        {
            doc.Line(margin, height - margin, width - margin, height - margin, 0.5, 200);
            doc.Text(margin, height - margin + 4, sheet.Name, 8, false, false, 90, 90, 90);
            string label = "Página " + page;
            double textWidth = ApproximateWidth(label, 8);
            doc.Text(width - margin - textWidth, height - margin + 4, label, 8, false, false, 90, 90, 90);
        }
    }
}

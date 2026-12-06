using System;
using System.Collections.Generic;

namespace CalcRapido
{
    /// <summary>Exporta hojas a PDF vectorial usando el escritor propio.</summary>
    internal static class PdfExport
    {
        public static int Export(Workbook wb, IEnumerable<Sheet> sheets, string path, bool landscape)
        {
            PdfDoc doc = new PdfDoc();
            doc.Title = "Mini Excel";
            int pages = 0;
            foreach (Sheet sheet in sheets)
            {
                pages += Render(doc, sheet, landscape);
            }
            if (pages == 0)
            {
                doc.AddPage(595.28, 841.89);
                pages = 1;
            }
            doc.Save(path);
            return pages;
        }

        private static int Render(PdfDoc doc, Sheet sheet, bool landscape)
        {
            double pageWidth = landscape ? 841.89 : 595.28;
            double pageHeight = landscape ? 595.28 : 841.89;
            double margin = 36;
            double footerSpace = 22;

            int lastRow = sheet.UsedMaxRow;
            int lastCol = sheet.UsedMaxCol;
            doc.AddPage(pageWidth, pageHeight);
            if (lastRow < 0 || lastCol < 0)
            {
                doc.Text(margin, margin, sheet.Name, 12, true, false, 60, 60, 60);
                DrawFooter(doc, sheet, 1, pageWidth, pageHeight, margin);
                return 1;
            }

            int firstRow = 0;
            List<double> columnWidths = new List<double>();
            double totalWidth = 0;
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
                columnWidths.Add(width);
                totalWidth += width;
            }
            double available = pageWidth - margin * 2;
            double scale = totalWidth > available ? available / totalWidth : 1;
            for (int i = 0; i < columnWidths.Count; i++) columnWidths[i] *= scale;

            int page = 1;
            double y = margin;
            bool headerPending = false;
            int headerRow = firstRow;
            bool firstPage = true;

            for (int r = firstRow; r <= lastRow; r++)
            {
                double rowHeight = Math.Max(10, sheet.GetRowHeightPoints(r));
                double limit = pageHeight - margin - footerSpace;
                if (y + rowHeight > limit && r > firstRow)
                {
                    DrawFooter(doc, sheet, page, pageWidth, pageHeight, margin);
                    doc.AddPage(pageWidth, pageHeight);
                    page++;
                    y = margin;
                    headerPending = true;
                }
                if (headerPending)
                {
                    // Repite la fila de encabezados en cada pagina.
                    y = DrawRow(doc, sheet, headerRow, lastCol, columnWidths, margin, y, true);
                    headerPending = false;
                }
                else if (r == headerRow && !firstPage)
                {
                    y = DrawRow(doc, sheet, headerRow, lastCol, columnWidths, margin, y, true);
                }
                y = DrawRow(doc, sheet, r, lastCol, columnWidths, margin, y, r == headerRow);
                firstPage = false;
            }
            DrawFooter(doc, sheet, page, pageWidth, pageHeight, margin);
            return page;
        }

        private static double DateOffset(Sheet sheet)
        {
            return sheet.Workbook != null && sheet.Workbook.Date1904 ? 1462 : 0;
        }

        private static double DrawRow(PdfDoc doc, Sheet sheet, int row, int lastCol,
                                      List<double> widths, double margin, double y, bool header)
        {
            double height = Math.Max(10, sheet.GetRowHeightPoints(row));
            double x = margin;
            for (int c = 0; c <= lastCol && c < widths.Count; c++)
            {
                double width = widths[c];
                Cell cell = sheet.GetCell(row, c);
                CellStyle style = cell == null ? CellStyle.Default : cell.EffectiveStyle;
                if (header)
                {
                    doc.FillRect(x, y, width, height, 232, 232, 232);
                }
                else if (style.FillColor.A > 0 && !(style.FillColor.R == 255 && style.FillColor.G == 255 && style.FillColor.B == 255))
                {
                    doc.FillRect(x, y, width, height, style.FillColor.R, style.FillColor.G, style.FillColor.B);
                }
                string text = cell == null ? "" :
                    NumberFormatter.Format(cell.Value, style, DateOffset(sheet));
                if (!string.IsNullOrEmpty(text))
                {
                    bool numeric = cell != null && cell.Value.Kind == ValueKind.Number;
                    double size = Math.Max(6, Math.Min(style.FontSize > 0 ? style.FontSize * 0.75 : 9, height - 3));
                    double textWidth = ApproximateWidth(text, size);
                    double tx = numeric ? x + width - textWidth - 2 : x + 2;
                    if (numeric && textWidth + 4 > width) tx = x + 2;
                    doc.BeginClip(x, y, width, height);
                    doc.Text(tx, y + 1, text, size, style.Bold || header, style.Italic,
                        style.FontColor.R, style.FontColor.G, style.FontColor.B);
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

        private static double Total(List<double> widths)
        {
            double total = 0;
            for (int i = 0; i < widths.Count; i++) total += widths[i];
            return total;
        }

        private static double ApproximateWidth(string text, double size)
        {
            // Helvetica: ancho medio aproximado de 0,5 em por caracter.
            return (text ?? "").Length * size * 0.5;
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

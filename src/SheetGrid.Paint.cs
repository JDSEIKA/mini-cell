using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace MiniCell
{
    public sealed partial class SheetGrid : Control
    {
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.None;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            using (SolidBrush b = new SolidBrush(Color.White)) g.FillRectangle(b, ClientRectangle);
            if (Sheet == null) return;

            Rectangle viewport = new Rectangle(_headerWidth, _headerHeight,
                Math.Max(0, _viewWidth - _headerWidth), Math.Max(0, _viewHeight - _headerHeight));
            if (viewport.Width <= 0 || viewport.Height <= 0) return;

            int firstRow = RowAtY(_scrollY);
            int firstCol = ColAtX(_scrollX);
            if (firstCol < 0) firstCol = 0;
            int maxRow = firstRow;
            while (maxRow < _rowCount - 1 &&
                   _rowTop[maxRow + 1] - _scrollY + _headerHeight < _viewHeight)
                maxRow++;
            maxRow = Math.Min(_rowCount - 1, maxRow + 2);
            int maxCol = Math.Min(_colCount - 1, firstCol + 80);

            int selRows = _selBottom - _selTop + 1;
            int selCols = _selRight - _selLeft + 1;

            // Las líneas se dibujan antes de los fondos: así una celda con relleno
            // (o una combinación) tapa las líneas interiores, como en Excel.
            if (ShowGridLines && Sheet.ShowGridLines)
            {
                using (Pen p = new Pen(Theme.GridLine, 1f))
                {
                    for (int r = firstRow; r <= maxRow + 1 && r <= _rowCount; r++)
                    {
                        if (r < _rowCount && _rowTop[r + 1] == _rowTop[r]) continue;
                        int y = _headerHeight + _rowTop[r] - _scrollY;
                        if (y >= _headerHeight && y <= _viewHeight) g.DrawLine(p, _headerWidth, y, _viewWidth, y);
                    }
                    for (int c = firstCol; c <= maxCol + 1 && c <= _colCount; c++)
                    {
                        if (c < _colCount && _colLeft[c + 1] == _colLeft[c]) continue;
                        int x = _headerWidth + _colLeft[c] - _scrollX;
                        if (x >= _headerWidth && x <= _viewWidth) g.DrawLine(p, x, _headerHeight, x, _viewHeight);
                    }
                }
            }

            // Fondos de celdas
            for (int r = firstRow; r <= maxRow; r++)
            {
                for (int c = firstCol; c <= maxCol; c++)
                {
                    MergeRange mm = Sheet.GetMergeAt(r, c);
                    if (mm != null && (mm.Row1 != r || mm.Col1 != c)) continue;
                    Cell cell = Sheet.GetCell(r, c);
                    Color fill = Color.Empty;
                    if (cell != null && cell.Style != null) fill = cell.Style.FillColor;
                    TableFormat tf = TableFormatting.Find(Sheet, r, c);
                    Color tableFill = tf == null ? Color.Empty : TableFormatting.Fill(tf, r, c);
                    if (!tableFill.IsEmpty) fill = tableFill;
                    PivotRange pivot = PivotFormatting.Find(Sheet, r, c);
                    Color pivotFill = pivot == null ? Color.Empty : PivotFormatting.Fill(pivot, r, c);
                    if (!pivotFill.IsEmpty) fill = pivotFill;
                    ConditionalRule cf = ConditionalEvaluator.Find(Sheet, r, c);
                    if (cf != null)
                    {
                        if (!cf.ScaleFill.IsEmpty) fill = cf.ScaleFill;
                        else if (cf.Style != null && !cf.Style.FillColor.IsEmpty)
                            fill = cf.Style.FillColor;
                    }
                    if (!fill.IsEmpty)
                    {
                        Rectangle cr = mm == null ? CellRect(r, c) : RectForCells(mm.Row1, mm.Col1, mm.Row2, mm.Col2);
                        using (SolidBrush b = new SolidBrush(fill)) g.FillRectangle(b, cr);
                    }
                    if (cell != null && cell.Value.Kind == ValueKind.Number)
                    {
                        foreach (ConditionalFormat cfBar in Sheet.ConditionalFormats)
                        {
                            if (r < cfBar.Row1 || r > cfBar.Row2 || c < cfBar.Col1 || c > cfBar.Col2) continue;
                            foreach (ConditionalRule bar in cfBar.Rules)
                            {
                                if (!bar.IsDataBar) continue;
                                double value = cell.Value.Number;
                                if (value <= 0) break;
                                if (value > 1) value = 1;
                                Rectangle cr = mm == null ? CellRect(r, c) : RectForCells(mm.Row1, mm.Col1, mm.Row2, mm.Col2);
                                int w = Math.Max(2, (int)(cr.Width * value));
                                using (SolidBrush b = new SolidBrush(Color.FromArgb(110, bar.DataBarColor)))
                                    g.FillRectangle(b, cr.X + 1, cr.Y + 2, w - 2, Math.Max(1, cr.Height - 5));
                                break;
                            }
                        }
                    }
                }
            }

            if (selRows > 1 || selCols > 1)
            {
                Rectangle sel = RectForCells(_selTop, _selLeft, _selBottom, _selRight);
                Rectangle clipped = Rectangle.Intersect(sel, viewport);
                if (!clipped.IsEmpty)
                {
                    using (SolidBrush b = new SolidBrush(Theme.SelectionFill)) g.FillRectangle(b, clipped);
                }
                Rectangle ac = GetDisplayRect(_activeRow, _activeCol);
                if (ac.IntersectsWith(viewport))
                {
                    Cell cell = Sheet.GetCell(_activeRow, _activeCol);
                    Color fill = cell == null || cell.Style == null || cell.Style.FillColor.IsEmpty ? Color.White : cell.Style.FillColor;
                    using (SolidBrush b = new SolidBrush(fill))
                        g.FillRectangle(b, Rectangle.Intersect(ac, viewport));
                }
            }

            g.SetClip(viewport);
            for (int r = firstRow; r <= maxRow; r++)
            {
                for (int c = firstCol; c <= maxCol; c++)
                {
                    MergeRange mm = Sheet.GetMergeAt(r, c);
                    if (mm != null && (mm.Row1 != r || mm.Col1 != c)) continue;
                    Rectangle cr = mm == null ? CellRect(r, c) : RectForCells(mm.Row1, mm.Col1, mm.Row2, mm.Col2);
                    if (cr.Width <= 0 || cr.Height <= 0) continue;
                    if (cr.Right < _headerWidth || cr.Left > _viewWidth) continue;
                    DrawCell(g, r, c, cr);
                }
            }
            g.ResetClip();

            // Bordes personales
            g.SetClip(viewport);
            for (int r = firstRow; r <= maxRow; r++)
            {
                for (int c = firstCol; c <= maxCol; c++)
                {
                    Cell cell = Sheet.GetCell(r, c);
                    if (cell == null || cell.Style == null || cell.Style.Borders == BorderFlags.None) continue;
                    ConditionalRule cfBorder = ConditionalEvaluator.Find(Sheet, r, c);
                    if (cfBorder != null &&
                        (!cfBorder.ScaleFill.IsEmpty ||
                         (cfBorder.Style != null && !cfBorder.Style.FillColor.IsEmpty)))
                        continue;
                    MergeRange mm = Sheet.GetMergeAt(r, c);
                    if (mm != null && (mm.Row1 != r || mm.Col1 != c)) continue;
                    Rectangle cr = mm == null ? CellRect(r, c) : RectForCells(mm.Row1, mm.Col1, mm.Row2, mm.Col2);
                    if (cr.Width <= 0 || cr.Height <= 0) continue;
                    using (Pen p = new Pen(Color.FromArgb(110, 110, 110), 1f))
                    {
                        if ((cell.Style.Borders & BorderFlags.Left) != 0) g.DrawLine(p, cr.Left, cr.Top, cr.Left, cr.Bottom - 1);
                        if ((cell.Style.Borders & BorderFlags.Top) != 0) g.DrawLine(p, cr.Left, cr.Top, cr.Right - 1, cr.Top);
                        if ((cell.Style.Borders & BorderFlags.Right) != 0) g.DrawLine(p, cr.Right - 1, cr.Top, cr.Right - 1, cr.Bottom - 1);
                        if ((cell.Style.Borders & BorderFlags.Bottom) != 0) g.DrawLine(p, cr.Left, cr.Bottom - 1, cr.Right - 1, cr.Bottom - 1);
                    }
                }
            }
            g.ResetClip();

            DrawFrozenPanes(g, viewport, firstRow, firstCol, maxRow, maxCol);
            DrawTableBorders(g, viewport);
            DrawImages(g, viewport);
            DrawCharts(g, viewport);
            DrawShapes(g, viewport);
            DrawSlicers(g, viewport);
            DrawChartSelection(g);
            DrawImageSelection(g);
            DrawFilterButtons(g, firstRow, firstCol, maxRow, maxCol);
            DrawHeaders(g, firstRow, firstCol, maxRow, maxCol);
            DrawFrozenHeaders(g, FreezeRows, FreezeCols);

            // Borde de selección
            g.SetClip(viewport);
            Rectangle selRect = RectForCells(_selTop, _selLeft, _selBottom, _selRight);
            selRect.Inflate(-1, -1);
            Rectangle visible = Rectangle.Intersect(selRect, viewport);
            if (!visible.IsEmpty)
            {
                using (Pen p = new Pen(Theme.Green, 2f))
                    g.DrawRectangle(p, selRect.X, selRect.Y, selRect.Width, selRect.Height);
                Rectangle handle = new Rectangle(selRect.Right - 3, selRect.Bottom - 3, 7, 7);
                if (handle.IntersectsWith(viewport))
                {
                    using (SolidBrush b = new SolidBrush(Theme.Green)) g.FillRectangle(b, handle);
                    using (Pen wp = new Pen(Color.White, 1f)) g.DrawRectangle(wp, handle);
                }
            }

            if (_clipboard != null)
            {
                Rectangle copy = RectForCells(_clipboard.R1, _clipboard.C1, _clipboard.R1 + _clipboard.Rows - 1, _clipboard.C1 + _clipboard.Cols - 1);
                if (copy.IntersectsWith(viewport))
                {
                    using (Pen p = new Pen(_blinkOn ? Color.FromArgb(70, 150, 100) : Color.FromArgb(110, 180, 135), 1.5f))
                    {
                        p.DashStyle = DashStyle.Dash;
                        p.DashOffset = _blinkOn ? 0 : 3;
                        g.DrawRectangle(p, copy.X, copy.Y, copy.Width, copy.Height);
                    }
                }
            }

            if (_drag == DragMode.Fill && (_fillTargetRow > _selBottom || _fillTargetCol > _selRight))
            {
                int bottom = Math.Max(_selBottom, _fillTargetRow);
                int right = Math.Max(_selRight, _fillTargetCol);
                Rectangle fr = RectForCells(_selTop, _selLeft, bottom, right);
                using (Pen p = new Pen(Color.FromArgb(90, 120, 100), 1.5f))
                {
                    p.DashStyle = DashStyle.Dash;
                    g.DrawRectangle(p, fr.X, fr.Y, fr.Width, fr.Height);
                }
            }

            if (_editing)
            {
                Rectangle er = GetDisplayRect(_editRow, _editCol);
                using (Pen p = new Pen(Theme.Green, 2f)) g.DrawRectangle(p, er.X, er.Y, er.Width - 1, er.Height - 1);
            }
            g.ResetClip();

            // Esquina inferior de las barras
            using (SolidBrush b = new SolidBrush(Color.FromArgb(243, 243, 243)))
                g.FillRectangle(b, _viewWidth, _viewHeight, ClientSize.Width - _viewWidth, ClientSize.Height - _viewHeight);
        
            // Flecha de la lista de validacion en la celda activa.
            if (!_editing && ValidationAt(_activeRow, _activeCol) != null)
            {
                Rectangle cellRect = CellRect(_activeRow, _activeCol);
                Rectangle arrow = new Rectangle(cellRect.Right - 17, cellRect.Bottom - 16, 16, 15);
                if (cellRect.Width > 24 && cellRect.Height > 14 && viewport.Contains(arrow))
                {
                    using (SolidBrush back = new SolidBrush(Color.FromArgb(242, 242, 242))) g.FillRectangle(back, arrow);
                    using (Pen border = new Pen(Color.FromArgb(150, 150, 150))) g.DrawRectangle(border, arrow.Left, arrow.Top, arrow.Width - 1, arrow.Height - 1);
                    Point[] triangle = { new Point(arrow.Left + 4, arrow.Top + 5), new Point(arrow.Right - 5, arrow.Top + 5), new Point(arrow.Left + arrow.Width / 2, arrow.Bottom - 4) };
                    using (SolidBrush dark = new SolidBrush(Color.FromArgb(70, 70, 70))) g.FillPolygon(dark, triangle);
                }
            }
}

        private Rectangle RectForCells(int r1, int c1, int r2, int c2)
        {
            int sx = FreezeCols > 0 && c1 < FreezeCols ? 0 : _scrollX;
            int sy = FreezeRows > 0 && r1 < FreezeRows ? 0 : _scrollY;
            int x = _headerWidth + _colLeft[Math.Max(0, Math.Min(c1, _colCount - 1))] - sx;
            int y = _headerHeight + _rowTop[Math.Max(0, Math.Min(r1, _rowCount - 1))] - sy;
            int x2 = _headerWidth + _colLeft[Math.Max(0, Math.Min(c2 + 1, _colCount))] - _scrollX;
            int y2 = _headerHeight + _rowTop[Math.Max(0, Math.Min(r2 + 1, _rowCount))] - _scrollY;
            return new Rectangle(x, y, x2 - x, y2 - y);
        }

        private bool DrawAccounting(Graphics g, string text, Font font, Color color, Rectangle cr, CellStyle st)
        {
            string code = st.CustomFormat ?? "";
            if (code.IndexOf('*') < 0 && code.IndexOf("_(", StringComparison.Ordinal) < 0) return false;
            string symbol = null;
            int at = -1;
            string[] symbols = new string[] { "$", "\u20AC", "\u00A3", "\u00A5", "S/" };
            foreach (string s in symbols)
            {
                int p = text.IndexOf(s, StringComparison.Ordinal);
                if (p >= 0 && (at < 0 || p < at)) { at = p; symbol = s; }
            }
            if (at < 0) return false;
            string amount = text.Substring(at + symbol.Length).Trim();
            int pad = 3;
            Rectangle sign = new Rectangle(cr.X + pad, cr.Y, 20, cr.Height);
            TextRenderer.DrawText(g, symbol, font, sign, color,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            Rectangle value = new Rectangle(sign.Right + 1, cr.Y, Math.Max(1, cr.Width - (sign.Width + pad * 2 + 1)), cr.Height);
            TextRenderer.DrawText(g, amount, font, value, color,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding |
                TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            return true;
        }

        private void DrawCell(Graphics g, int row, int col, Rectangle cr)
        {
            // Si la celda es ancla de un combinado, el texto se dibuja en el
            // rango completo: algunas rutas de pintado pasan el rectangulo de
            // la celda ancla y el texto quedaba recortado a una columna.
            if (Sheet != null)
            {
                MergeRange selfMerge = Sheet.GetMergeAt(row, col);
                if (selfMerge != null && selfMerge.Row1 == row && selfMerge.Col1 == col)
                    cr = RectForCells(selfMerge.Row1, selfMerge.Col1, selfMerge.Row2, selfMerge.Col2);
            }
            Cell cell = Sheet.GetCell(row, col);
            if (cell == null) return;
            bool isError = false;
            bool forceText = false;
            string text = GetDisplayText(cell, out isError, out forceText);
            if (string.IsNullOrEmpty(text)) return;
            // Excel guarda descripciones de accesibilidad detrás de segmentaciones
            // e imágenes; si no dibujamos esos objetos, mostrarlas como texto
            // produce cajas gigantes que no existen en Excel/LibreOffice.
            if (Sheet.HasSlicerPlaceholders &&
                text.StartsWith("La segmentación de datos", StringComparison.OrdinalIgnoreCase)) return;
            if (Sheet.HasPicturePlaceholders &&
                text.StartsWith("La tira de luces", StringComparison.OrdinalIgnoreCase)) return;
            if (Sheet.HasChartPlaceholders &&
                text.StartsWith("El gráfico de barras", StringComparison.OrdinalIgnoreCase)) return;
            CellStyle st = cell.EffectiveStyle;
            Color cellFill = st.FillColor;
            TableFormat tfCell = TableFormatting.Find(Sheet, row, col);
            if (tfCell != null)
            {
                Color tfFill = TableFormatting.Fill(tfCell, row, col);
                if (!tfFill.IsEmpty) cellFill = tfFill;
            }
            PivotRange pivotCell = PivotFormatting.Find(Sheet, row, col);
            if (pivotCell != null)
            {
                Color pf = PivotFormatting.Fill(pivotCell, row, col);
                if (!pf.IsEmpty) cellFill = pf;
            }
            ConditionalRule cfFill = ConditionalEvaluator.Find(Sheet, row, col);
            if (cfFill != null)
            {
                if (!cfFill.ScaleFill.IsEmpty) cellFill = cfFill.ScaleFill;
                else if (cfFill.Style != null && !cfFill.Style.FillColor.IsEmpty)
                    cellFill = cfFill.Style.FillColor;
            }
            if (!cellFill.IsEmpty)
                using (SolidBrush fb = new SolidBrush(cellFill)) g.FillRectangle(fb, cr);
            if (cell.Value.Kind == ValueKind.Number)
            {
                foreach (ConditionalFormat cfBar in Sheet.ConditionalFormats)
                {
                    if (row < cfBar.Row1 || row > cfBar.Row2 || col < cfBar.Col1 || col > cfBar.Col2) continue;
                    foreach (ConditionalRule bar in cfBar.Rules)
                    {
                        if (!bar.IsDataBar) continue;
                        double value = cell.Value.Number;
                        if (value <= 0) break;
                        if (value > 1) value = 1;
                        int w = Math.Max(2, (int)(cr.Width * value));
                        using (SolidBrush b = new SolidBrush(Color.FromArgb(100, bar.DataBarColor)))
                            g.FillRectangle(b, cr.X + 1, cr.Y + 2, w - 2, Math.Max(1, cr.Height - 5));
                        break;
                    }
                }
            }
            if (!string.IsNullOrEmpty(cell.Comment))
            {
                Point[] triangle = new Point[]
                {
                    new Point(cr.Right - 1, cr.Y + 1),
                    new Point(cr.Right - 7, cr.Y + 1),
                    new Point(cr.Right - 1, cr.Y + 7)
                };
                using (SolidBrush commentBrush = new SolidBrush(Color.FromArgb(192, 0, 0)))
                    g.FillPolygon(commentBrush, triangle);
            }
            if (cfFill != null && !string.IsNullOrEmpty(cfFill.IconGlyph) && cr.Width >= 16)
            {
                using (Font iconFont = new Font("Segoe UI Symbol",
                    Math.Max(7f, 9f * _zoom * _uiScale), FontStyle.Bold))
                using (SolidBrush iconBrush = new SolidBrush(
                    cfFill.IconColor.IsEmpty ? Color.Gray : cfFill.IconColor))
                {
                    SizeF isz = g.MeasureString(cfFill.IconGlyph, iconFont);
                    g.DrawString(cfFill.IconGlyph, iconFont, iconBrush,
                        cr.Right - isz.Width - 2, cr.Y + Math.Max(0, (cr.Height - isz.Height) / 2));
                }
            }
            bool link = !string.IsNullOrEmpty(cell.Hyperlink);
            Font font = GetFont(st, link);
            Color color = isError ? Theme.CellError : (link ? Color.FromArgb(5, 99, 193) : st.FontColor);
            ConditionalRule cfText = ConditionalEvaluator.Find(Sheet, row, col);
            if (cfText != null && cfText.Style != null && !cfText.Style.FontColor.IsEmpty)
                color = cfText.Style.FontColor;
            int align = NumberFormatter.EffectiveAlign(cell.Value, st);
            int pad = 3;
            if (!forceText && cell.Value.Kind == ValueKind.Number && st.Align < 0 &&
                DrawAccounting(g, text, font, color, cr, st)) return;
            int measuredWidth = MeasureCellText(g, text, font);
            int avail = cr.Width - pad * 2;
            if (align == 0 && measuredWidth > avail)
            {
                int endX = cr.Right - 2;
                for (int cc = col + 1; cc < _colCount && cc < col + 30; cc++)
                {
                    Rectangle nr = CellRect(row, cc);
                    if (nr.Left >= _viewWidth) break;
                    Cell neighbor = Sheet.GetCell(row, cc);
                    bool block = neighbor != null && neighbor.Value.Kind != ValueKind.Empty;
                    if (block) break;
                    endX = nr.Right - 2;
                }
                avail = Math.Max(avail, endX - (cr.X + pad));
            }
            bool dateLikeFormat = st.Format == NumberFormatKind.Date ||
                (st.Format == NumberFormatKind.Custom && !string.IsNullOrEmpty(st.CustomFormat) &&
                 (st.CustomFormat.IndexOf('y') >= 0 || st.CustomFormat.IndexOf('d') >= 0 ||
                  st.CustomFormat.IndexOf("mmm", StringComparison.Ordinal) >= 0));
            if (measuredWidth > avail && cell.Value.Kind == ValueKind.Number && !forceText &&
                dateLikeFormat)
            {
                // Excel reduce la fecha en lugar de mostrar #### en columnas
                // estrechas; hacemos lo mismo hasta 5 pt.
                float size = font.SizeInPoints;
                for (float factor = 0.9f; factor >= 0.55f; factor -= 0.1f)
                {
                    Font small = GetScaledFont(font, Math.Max(5f, size * factor));
                    int m = MeasureCellText(g, text, small);
                    if (m > avail) continue;
                    TextFormatFlags df = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine |
                        TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix;
                    if (align == 1) df |= TextFormatFlags.HorizontalCenter;
                    else if (align == 2) df |= TextFormatFlags.Right;
                    TextRenderer.DrawText(g, text, small, cr, color, df);
                    return;
                }
            }
            if (measuredWidth > avail && cell.Value.Kind == ValueKind.Number && !forceText)
            {
                text = "#####";
                measuredWidth = MeasureCellText(g, text, font);
            }
            if (st.WrapText && !isError)
            {
                Rectangle wrap = new Rectangle(cr.X + pad, cr.Y + 1,
                    Math.Max(1, cr.Width - pad * 2), Math.Max(1, cr.Height - 2));
                TextFormatFlags wf = TextFormatFlags.NoPadding | TextFormatFlags.WordBreak |
                    TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix;
                if (align == 1) wf |= TextFormatFlags.HorizontalCenter;
                else if (align == 2) wf |= TextFormatFlags.Right;
                else wf |= TextFormatFlags.Left;
                TextRenderer.DrawText(g, text, font, wrap, color, wf);
                return;
            }
            Rectangle tr = new Rectangle(cr.X + pad, cr.Y, Math.Max(1, avail), cr.Height);
            TextFormatFlags flags = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine |
                                    TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis;
            if (align == 1) flags |= TextFormatFlags.HorizontalCenter;
            else if (align == 2) flags |= TextFormatFlags.Right;
            else flags |= TextFormatFlags.Left;
            if (align == 0 && measuredWidth > cr.Width - pad * 2)
                flags &= ~TextFormatFlags.EndEllipsis;
            TextRenderer.DrawText(g, text, font, tr, color, flags);
        }

        private string GetDisplayText(Cell cell, out bool isError, out bool forceText)
        {
            isError = false;
            forceText = false;
            if (cell == null) return "";
            if (ShowFormulas && cell.IsFormula) { forceText = true; return Builtins.DisplayFormula(cell.Raw ?? ""); }
            CellValue v = cell.Value;
            if (v.Kind == ValueKind.Error) { isError = true; return v.Error; }
            if (v.Kind == ValueKind.Text) { forceText = true; return v.Text; }
            if (v.Kind == ValueKind.Array) return v.ToDisplayString();
            if (v.Kind == ValueKind.Empty) return "";
            return NumberFormatter.Format(v, cell.EffectiveStyle, Sheet.Workbook.DateOffset);
        }

        private bool TryImageRect(SheetImage image, out Rectangle rect)
        {
            rect = Rectangle.Empty;
            if (image == null || image.Image == null || Sheet == null ||
                image.FromRow < 0 || image.FromCol < 0 ||
                image.FromRow >= _rowCount || image.FromCol >= _colCount) return false;
            Rectangle from = GetDisplayRect(image.FromRow, image.FromCol);
            float z = _zoom * _uiScale;
            int x = from.Left + (int)(image.FromColOff / 9525.0 * z);
            int y = from.Top + (int)(image.FromRowOff / 9525.0 * z);
            int w, h;
            if (image.ToRow >= 0 && image.ToCol >= 0 &&
                image.ToRow < _rowCount && image.ToCol < _colCount)
            {
                Rectangle to = GetDisplayRect(image.ToRow, image.ToCol);
                w = to.Left + (int)(image.ToColOff / 9525.0 * z) - x;
                h = to.Top + (int)(image.ToRowOff / 9525.0 * z) - y;
            }
            else
            {
                w = (int)(image.WidthPx * z);
                h = (int)(image.HeightPx * z);
            }
            if (w < 4 || h < 4) return false;
            rect = new Rectangle(x, y, w, h);
            return true;
        }

        private void DrawImages(Graphics g, Rectangle viewport)
        {
            if (Sheet == null || Sheet.Images.Count == 0) return;
            foreach (SheetImage image in Sheet.Images)
            {
                Rectangle rect;
                if (!TryImageRect(image, out rect) || !rect.IntersectsWith(viewport)) continue;
                GraphicsState state = g.Save();
                try
                {
                    g.SetClip(viewport);
                    g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                    g.DrawImage(image.Image, rect);
                }
                finally { g.Restore(state); }
            }
        }

        private void DrawShapes(Graphics g, Rectangle viewport)
        {
            if (Sheet == null || Sheet.Shapes.Count == 0) return;
            foreach (SheetShape shape in Sheet.Shapes)
            {
                Rectangle rect;
                if (!TryShapeRect(shape, out rect) || !rect.IntersectsWith(viewport)) continue;
                GraphicsState state = g.Save();
                try
                {
                    g.SetClip(viewport);
                    g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    using (Pen border = new Pen(shape.BorderColor, 1f))
                    using (SolidBrush fill = new SolidBrush(shape.FillColor))
                    {
                        g.FillRectangle(fill, rect);
                        g.DrawRectangle(border, rect);
                    }
                    if (!string.IsNullOrEmpty(shape.Text) && rect.Width > 10 && rect.Height > 8)
                    {
                        using (Font font = new Font("Segoe UI", shape.FontSize * _zoom * _uiScale,
                            FontStyle.Regular))
                        using (SolidBrush text = new SolidBrush(shape.FontColor))
                        using (StringFormat format = new StringFormat())
                        {
                            format.Alignment = StringAlignment.Center;
                            format.LineAlignment = StringAlignment.Center;
                            format.Trimming = StringTrimming.EllipsisCharacter;
                            g.DrawString(shape.Text, font, text, rect, format);
                        }
                    }
                }
                finally { g.Restore(state); }
            }
        }

        private void DrawSlicers(Graphics g, Rectangle viewport)
        {
            if (Sheet == null || Sheet.Slicers.Count == 0) return;
            foreach (SheetSlicer slicer in Sheet.Slicers)
            {
                Rectangle rect;
                if (!TrySlicerRect(slicer, out rect) || !rect.IntersectsWith(viewport)) continue;
                GraphicsState state = g.Save();
                try
                {
                    g.SetClip(viewport);
                    using (SolidBrush panel = new SolidBrush(Color.White))
                        g.FillRectangle(panel, rect);
                    using (Pen border = new Pen(Color.FromArgb(166, 166, 166)))
                        g.DrawRectangle(border, rect);
                    int titleH = Math.Min(24, Math.Max(18, rect.Height / 6));
                    using (SolidBrush title = new SolidBrush(Color.FromArgb(68, 114, 196)))
                        g.FillRectangle(title, rect.Left + 1, rect.Top + 1, rect.Width - 2, titleH - 1);
                    using (Font font = new Font("Segoe UI", Math.Max(8f, 9f * _zoom * _uiScale),
                        FontStyle.Bold))
                    using (SolidBrush text = new SolidBrush(Color.White))
                    using (StringFormat sf = new StringFormat())
                    {
                        sf.Alignment = StringAlignment.Near;
                        sf.LineAlignment = StringAlignment.Center;
                        sf.Trimming = StringTrimming.EllipsisCharacter;
                        Rectangle titleRect = new Rectangle(rect.Left + 4, rect.Top + 1,
                            rect.Width - 8, titleH - 1);
                        g.DrawString(slicer.Name ?? "Segmentador", font, text, titleRect, sf);
                    }
                    PivotRange pivot;
                    int field;
                    List<string> values = SlicerItems(slicer, out pivot, out field);
                    int itemH = Math.Max(14, (int)(18 * _zoom * _uiScale));
                    int maxItems = Math.Max(1, (rect.Height - titleH - 6) / itemH);
                    int count = Math.Min(maxItems, values.Count + 1);
                    for (int i = 0; i < count; i++)
                    {
                        string value = i == 0 ? null : values[i - 1];
                        bool selected = i == 0 ? string.IsNullOrEmpty(slicer.SelectedValue) :
                            string.Equals(slicer.SelectedValue, value, StringComparison.OrdinalIgnoreCase);
                        Rectangle itemRect = new Rectangle(rect.Left + 3, rect.Top + titleH + 3 + i * itemH,
                            Math.Max(1, rect.Width - 6), itemH - 1);
                        if (selected)
                            using (SolidBrush sel = new SolidBrush(Color.FromArgb(222, 235, 247)))
                                g.FillRectangle(sel, itemRect);
                        using (Font font = new Font("Segoe UI", Math.Max(7f, 8f * _zoom * _uiScale)))
                        using (SolidBrush text = new SolidBrush(Color.FromArgb(50, 50, 50)))
                        using (StringFormat sf = new StringFormat())
                        {
                            sf.Alignment = StringAlignment.Near;
                            sf.LineAlignment = StringAlignment.Center;
                            sf.Trimming = StringTrimming.EllipsisCharacter;
                            g.DrawString(i == 0 ? "Todos" : value, font, text,
                                new Rectangle(itemRect.Left + 3, itemRect.Top, itemRect.Width - 6,
                                    itemRect.Height), sf);
                        }
                    }
                }
                finally { g.Restore(state); }
            }
        }
    }
}
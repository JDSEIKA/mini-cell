using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MiniCell
{
    /// <summary>Opciones y vista previa de la exportación a PDF.</summary>
    public sealed class ExportPdfDialog : Form
    {
        public const int ScopeActive = 0, ScopeSelection = 1, ScopeSheets = 2, ScopeAll = 3;

        public int Scope = ScopeActive;
        public readonly List<int> SheetIndices = new List<int>();
        internal PdfExport.Options Options = new PdfExport.Options();
        public bool Confirmed;

        private readonly ComboBox _scope;
        private readonly ComboBox _scale;
        private readonly ComboBox _orientation;
        private readonly ComboBox _size;
        private readonly CheckedListBox _sheets;
        private readonly NumericUpDown _left, _right, _top, _bottom;
        private readonly CheckBox _grid, _headerRow, _headerCol, _centerH, _centerV;
        private readonly PictureBox _preview;
        private readonly Sheet[] _all;
        private readonly int _activeIndex;
        private readonly int _selRow1, _selCol1, _selRow2, _selCol2;

        public ExportPdfDialog(Sheet[] sheets, int activeIndex, int row1, int col1, int row2, int col2)
        {
            _all = sheets ?? new Sheet[0];
            _activeIndex = activeIndex;
            _selRow1 = row1; _selCol1 = col1; _selRow2 = row2; _selCol2 = col2;

            Text = "Exportar a PDF";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(900, 640);
            BackColor = Color.White;
            Font = new Font("Segoe UI", 9f);

            Label title = new Label();
            title.Text = "Exportar a PDF";
            title.Font = new Font("Segoe UI", 13f, FontStyle.Bold);
            title.ForeColor = Color.FromArgb(30, 110, 60);
            title.SetBounds(14, 10, 300, 26);
            Controls.Add(title);

            AddLabel("Hojas", 14, 48);
            _scope = AddCombo(120, 45, new string[] { "Hoja activa", "Selección actual", "Hojas seleccionadas", "Todas las hojas" }, 260);
            _scope.SelectedIndexChanged += delegate { UpdateEnabled(); InvalidatePreview(); };

            _sheets = new CheckedListBox();
            _sheets.SetBounds(120, 75, 260, 100);
            _sheets.CheckOnClick = true;
            for (int i = 0; i < _all.Length; i++) _sheets.Items.Add(_all[i].Name);
            if (_activeIndex >= 0 && _activeIndex < _sheets.Items.Count) _sheets.SetItemChecked(_activeIndex, true);
            _sheets.ItemCheck += delegate { InvalidatePreview(); };
            Controls.Add(_sheets);

            AddLabel("Margen (cm)", 14, 186);
            _left = AddNumber(120, 187); _right = AddNumber(182, 187);
            _top = AddNumber(244, 187); _bottom = AddNumber(306, 187);
            AddSmall("Izq.", 120, 211); AddSmall("Der.", 182, 211);
            AddSmall("Sup.", 244, 211); AddSmall("Inf.", 306, 211);

            AddLabel("Ajuste", 14, 236);
            _scale = AddCombo(120, 233, new string[] { "Tamaño real", "Ajustar a una página", "Ajustar al ancho" }, 260);
            _scale.SelectedIndexChanged += delegate { InvalidatePreview(); };

            AddLabel("Orientación", 14, 268);
            _orientation = AddCombo(120, 265, new string[] { "Vertical", "Horizontal" }, 110);
            AddSmall("Tamaño", 240, 268);
            _size = AddCombo(296, 265, new string[] { "A4", "Carta" }, 84);
            _orientation.SelectedIndexChanged += delegate { InvalidatePreview(); };
            _size.SelectedIndexChanged += delegate { InvalidatePreview(); };

            _grid = AddCheck("Cuadrícula", 14, 298);
            _headerRow = AddCheck("Repetir fila de encabezado", 14, 326);
            _headerCol = AddCheck("Repetir columna de encabezado", 14, 354);
            _centerH = AddCheck("Centrar horizontalmente", 14, 382);
            _centerV = AddCheck("Centrar verticalmente", 14, 410);
            _headerRow.Checked = true;
            _grid.Checked = true;
            foreach (CheckBox box in new CheckBox[] { _grid, _headerRow, _headerCol, _centerH, _centerV })
                box.CheckedChanged += delegate { InvalidatePreview(); };

            GroupBox previewBox = new GroupBox();
            previewBox.Text = "Vista previa";
            previewBox.SetBounds(400, 44, 486, 520);
            Controls.Add(previewBox);
            _preview = new PictureBox();
            _preview.SetBounds(10, 20, 466, 490);
            _preview.BackColor = Color.FromArgb(232, 232, 232);
            _preview.Paint += delegate(object sender, PaintEventArgs e) { DrawPreview(e.Graphics); };
            previewBox.Controls.Add(_preview);

            Button ok = new Button();
            ok.Text = "Crear PDF";
            ok.SetBounds(700, 590, 90, 30);
            ok.DialogResult = DialogResult.OK;
            ok.Click += delegate
            {
                Confirmed = true;
                Scope = Math.Max(0, _scope.SelectedIndex);
                Options = CurrentOptions();
                SheetIndices.Clear();
                for (int i = 0; i < _sheets.Items.Count; i++)
                    if (_sheets.GetItemChecked(i)) SheetIndices.Add(i);
            };
            Controls.Add(ok);
            Button cancel = new Button();
            cancel.Text = "Cancelar";
            cancel.SetBounds(796, 590, 90, 30);
            cancel.DialogResult = DialogResult.Cancel;
            Controls.Add(cancel);
            AcceptButton = ok;
            CancelButton = cancel;

            UpdateEnabled();
            Loc.Apply(this);
        }

        private PdfExport.Options CurrentOptions()
        {
            PdfExport.Options options = new PdfExport.Options();
            options.Landscape = _orientation.SelectedIndex == 1;
            options.PageSize = _size.SelectedIndex == 1 ? "Carta" : "A4";
            options.MarginLeft = (double)_left.Value * 28.35;
            options.MarginRight = (double)_right.Value * 28.35;
            options.MarginTop = (double)_top.Value * 28.35;
            options.MarginBottom = (double)_bottom.Value * 28.35;
            options.ScaleMode = Math.Max(0, _scale.SelectedIndex);
            options.Gridlines = _grid.Checked;
            options.RepeatHeaderRow = _headerRow.Checked;
            options.RepeatHeaderColumn = _headerCol.Checked;
            options.CenterHorizontal = _centerH.Checked;
            options.CenterVertical = _centerV.Checked;
            if (_scope.SelectedIndex == ScopeSelection)
            {
                options.RangeRow1 = _selRow1;
                options.RangeCol1 = _selCol1;
                options.RangeRow2 = _selRow2;
                options.RangeCol2 = _selCol2;
            }
            return options;
        }

        private void UpdateEnabled()
        {
            _sheets.Enabled = _scope.SelectedIndex == ScopeSheets;
        }

        private void InvalidatePreview()
        {
            if (_preview != null) _preview.Invalidate();
        }

        private void AddLabel(string text, int x, int y)
        {
            Label label = new Label();
            label.Text = text;
            label.SetBounds(x, y, 104, 20);
            Controls.Add(label);
        }

        private void AddSmall(string text, int x, int y)
        {
            Label label = new Label();
            label.Text = text;
            label.SetBounds(x, y, 50, 16);
            label.ForeColor = Color.FromArgb(110, 110, 110);
            Controls.Add(label);
        }

        private ComboBox AddCombo(int x, int y, string[] items, int width)
        {
            ComboBox combo = new ComboBox();
            combo.DropDownStyle = ComboBoxStyle.DropDownList;
            combo.SetBounds(x, y, width, 22);
            combo.Items.AddRange(items);
            if (items.Length > 0) combo.SelectedIndex = 0;
            Controls.Add(combo);
            return combo;
        }

        private NumericUpDown AddNumber(int x, int y)
        {
            NumericUpDown number = new NumericUpDown();
            number.SetBounds(x, y, 56, 22);
            number.Minimum = 0; number.Maximum = 10; number.DecimalPlaces = 1; number.Increment = 0.5m;
            number.Value = 1.5m;
            number.ValueChanged += delegate { InvalidatePreview(); };
            Controls.Add(number);
            return number;
        }

        private CheckBox AddCheck(string text, int x, int y)
        {
            CheckBox box = new CheckBox();
            box.Text = text;
            box.SetBounds(x, y, 250, 22);
            Controls.Add(box);
            return box;
        }

        private Sheet PreviewSheet()
        {
            int index = _scope.SelectedIndex == ScopeSheets ? FirstChecked() : _activeIndex;
            if (index < 0 || index >= _all.Length) return null;
            return _all[index];
        }

        private int FirstChecked()
        {
            for (int i = 0; i < _sheets.Items.Count; i++) if (_sheets.GetItemChecked(i)) return i;
            return _activeIndex;
        }

        private void DrawPreview(Graphics g)
        {
            g.Clear(Color.FromArgb(232, 232, 232));
            g.SmoothingMode = SmoothingMode.AntiAlias;
            PdfExport.Options options = CurrentOptions();
            Sheet sheet = PreviewSheet();
            if (sheet == null) return;

            double pageWidth = options.Width, pageHeight = options.Height;
            double scaleToBox = Math.Min((_preview.Width - 20) / pageWidth, (_preview.Height - 20) / pageHeight);
            float pageW = (float)(pageWidth * scaleToBox);
            float pageH = (float)(pageHeight * scaleToBox);
            float pageX = (_preview.Width - pageW) / 2;
            float pageY = (_preview.Height - pageH) / 2;

            using (SolidBrush paper = new SolidBrush(Color.White)) g.FillRectangle(paper, pageX, pageY, pageW, pageH);
            using (Pen border = new Pen(Color.FromArgb(150, 150, 150))) g.DrawRectangle(border, pageX, pageY, pageW, pageH);

            int r1 = 0, c1 = 0, r2 = sheet.UsedMaxRow, c2 = sheet.UsedMaxCol;
            if (options.RangeRow1 >= 0) { r1 = options.RangeRow1; c1 = options.RangeCol1; r2 = options.RangeRow2; c2 = options.RangeCol2; }
            if (r2 < r1) return;

            List<double> widths = new List<double>();
            for (int c = c1; c <= c2; c++)
            {
                int longest = 0;
                for (int r = r1; r <= r2 && r < r1 + 200; r++)
                {
                    Cell probe = sheet.GetCell(r, c);
                    if (probe == null) continue;
                    int length = NumberFormatter.Format(probe.Value, probe.EffectiveStyle, 0).Length;
                    if (length > longest) longest = length;
                }
                widths.Add(Math.Max(30, Math.Min(200, 8 + longest * 5)));
            }
            List<double> heights = new List<double>();
            for (int r = r1; r <= r2; r++) heights.Add(Math.Max(10, sheet.GetRowHeightPoints(r)));

            double left = options.MarginLeft, right = options.MarginRight, top = options.MarginTop, bottom = options.MarginBottom;
            double availableWidth = pageWidth - left - right;
            double availableHeight = pageHeight - top - bottom;
            double totalWidth = 0, totalHeight = 0;
            for (int i = 0; i < widths.Count; i++) totalWidth += widths[i];
            for (int i = 0; i < heights.Count; i++) totalHeight += heights[i];
            double factor = 1;
            if (options.ScaleMode == 2) factor = Math.Min(1, availableWidth / Math.Max(1, totalWidth));
            else if (options.ScaleMode == 1)
                factor = Math.Min(1, Math.Min(availableWidth / Math.Max(1, totalWidth), availableHeight / Math.Max(1, totalHeight)));

            double scaledWidth = totalWidth * factor;
            double scaledHeight = totalHeight * factor;
            double offsetX = options.CenterHorizontal ? Math.Max(0, (availableWidth - scaledWidth) / 2) : 0;
            double offsetY = options.CenterVertical ? Math.Max(0, (availableHeight - scaledHeight) / 2) : 0;
            if (scaledHeight > availableHeight)
                offsetY = 0;

            double contentLeft = left + offsetX;
            double contentTop = top + offsetY;
            float x0 = pageX + (float)(contentLeft * scaleToBox);
            float y0 = pageY + (float)(contentTop * scaleToBox);

            using (Pen marginPen = new Pen(Color.FromArgb(200, 120, 120)))
            {
                marginPen.DashStyle = DashStyle.Dot;
                g.DrawRectangle(marginPen, pageX + (float)(left * scaleToBox), pageY + (float)(top * scaleToBox),
                    pageW - (float)((left + right) * scaleToBox), pageH - (float)((top + bottom) * scaleToBox));
            }

            float cellHeight = (float)(heights[0] * factor * scaleToBox);
            float fontSize = Math.Max(3.5f, (float)(9 * factor * scaleToBox));
            using (Font font = new Font("Segoe UI", fontSize))
            using (SolidBrush text = new SolidBrush(Color.FromArgb(45, 45, 45)))
            using (Pen gridPen = new Pen(Color.FromArgb(210, 210, 210)))
            {
                float y = y0;
                int drawnRows = 0;
                for (int r = r1; r <= r2; r++)
                {
                    float rowHeight = (float)(heights[r - r1] * factor * scaleToBox);
                    if (y + rowHeight > pageY + pageH - (float)(bottom * scaleToBox) + 1) break;
                    float x = x0;
                    for (int c = c1; c <= c2; c++)
                    {
                        float cellWidth = (float)(widths[c - c1] * factor * scaleToBox);
                        if (x + cellWidth > pageX + pageW - (float)(right * scaleToBox) + 1) break;
                        RectangleF cell = new RectangleF(x, y, cellWidth, rowHeight);
                        Cell value = sheet.GetCell(r, c);
                        if (value != null)
                        {
                            string content = NumberFormatter.Format(value.Value, value.EffectiveStyle, 0);
                            if (!string.IsNullOrEmpty(content))
                            {
                                g.SetClip(cell);
                                using (StringFormat sf = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
                                    g.DrawString(content, font, text, cell, sf);
                                g.ResetClip();
                            }
                        }
                        if (options.Gridlines) g.DrawRectangle(gridPen, cell.X, cell.Y, cell.Width, cell.Height);
                        x += cellWidth;
                    }
                    if (options.Gridlines) g.DrawRectangle(gridPen, x0, y, x - x0, rowHeight);
                    y += rowHeight;
                    drawnRows++;
                }
                if (drawnRows < r2 - r1 + 1)
                {
                    using (Font hint = new Font("Segoe UI", 6.5f))
                    using (SolidBrush brush = new SolidBrush(Color.FromArgb(140, 80, 80)))
                        g.DrawString(Loc.T("El contenido continúa en más páginas"), hint, brush, 8, _preview.Height - 16);
                }
            }
            using (Font caption = new Font("Segoe UI", 7f))
            using (SolidBrush captionBrush = new SolidBrush(Color.FromArgb(110, 110, 110)))
                g.DrawString(Loc.T("Vista aproximada de la primera página"), caption, captionBrush, 8, 6);
        }
    }
}

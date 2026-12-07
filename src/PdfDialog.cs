using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace CalcRapido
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
            ClientSize = new Size(860, 620);
            BackColor = Color.White;
            Font = new Font("Segoe UI", 9f);

            Label title = new Label();
            title.Text = "Exportar a PDF";
            title.Font = new Font("Segoe UI", 13f, FontStyle.Bold);
            title.ForeColor = Color.FromArgb(30, 110, 60);
            title.SetBounds(14, 10, 300, 26);
            Controls.Add(title);

            AddLabel("Hojas", 14, 48);
            _scope = AddCombo(120, 45, new string[] { "Hoja activa", "Selección actual", "Hojas seleccionadas", "Todas las hojas" });
            _scope.SelectedIndexChanged += delegate { UpdateEnabled(); InvalidatePreview(); };

            _sheets = new CheckedListBox();
            _sheets.SetBounds(120, 75, 280, 100);
            _sheets.CheckOnClick = true;
            for (int i = 0; i < _all.Length; i++) _sheets.Items.Add(_all[i].Name);
            if (_activeIndex >= 0 && _activeIndex < _sheets.Items.Count) _sheets.SetItemChecked(_activeIndex, true);
            _sheets.ItemCheck += delegate { InvalidatePreview(); };
            Controls.Add(_sheets);

            AddLabel("Margen (cm)", 14, 184);
            _left = AddNumber(120, 187); _right = AddNumber(182, 187);
            _top = AddNumber(244, 187); _bottom = AddNumber(306, 187);
            Label l1 = new Label(); l1.Text = "Izq."; l1.SetBounds(120, 211, 40, 16); Controls.Add(l1);
            Label l2 = new Label(); l2.Text = "Der."; l2.SetBounds(182, 211, 40, 16); Controls.Add(l2);
            Label l3 = new Label(); l3.Text = "Sup."; l3.SetBounds(244, 211, 40, 16); Controls.Add(l3);
            Label l4 = new Label(); l4.Text = "Inf."; l4.SetBounds(306, 211, 40, 16); Controls.Add(l4);

            AddLabel("Ajuste", 14, 228);
            _scale = AddCombo(120, 231, new string[] { "Tamaño real", "Ajustar a una página", "Ajustar al ancho" }, 260);
            _scale.SelectedIndexChanged += delegate { InvalidatePreview(); };

            _orientation = AddCombo(400, 231, new string[] { "Vertical", "Horizontal" }, 120);
            _size = AddCombo(540, 231, new string[] { "A4", "Carta" }, 110);
            Label lo = new Label(); lo.Text = "Orient."; lo.SetBounds(400, 257, 45, 16); Controls.Add(lo);
            Label ls = new Label(); ls.Text = "Tamaño"; ls.SetBounds(540, 257, 55, 16); Controls.Add(ls);
            _orientation.SelectedIndexChanged += delegate { InvalidatePreview(); };
            _size.SelectedIndexChanged += delegate { InvalidatePreview(); };

            _grid = AddCheck("Cuadrícula", 14, 290);
            _headerRow = AddCheck("Repetir fila de encabezado", 14, 318);
            _headerCol = AddCheck("Repetir columna de encabezado", 14, 346);
            _centerH = AddCheck("Centrar horizontalmente", 14, 374);
            _centerV = AddCheck("Centrar verticalmente", 14, 402);
            _headerRow.Checked = true;
            _grid.Checked = true;
            foreach (CheckBox box in new CheckBox[] { _grid, _headerRow, _headerCol, _centerH, _centerV })
                box.CheckedChanged += delegate { InvalidatePreview(); };

            GroupBox previewBox = new GroupBox();
            previewBox.Text = "Vista previa";
            previewBox.SetBounds(400, 44, 440, 520);
            Controls.Add(previewBox);
            _preview = new PictureBox();
            _preview.SetBounds(10, 20, 420, 490);
            _preview.BackColor = Color.FromArgb(232, 232, 232);
            _preview.Paint += delegate(object sender, PaintEventArgs e) { DrawPreview(e.Graphics); };
            previewBox.Controls.Add(_preview);

            Button ok = new Button();
            ok.Text = "Crear PDF";
            ok.SetBounds(660, 570, 90, 30);
            ok.DialogResult = DialogResult.OK;
            ok.Click += delegate
            {
                Confirmed = true;
                Scope = Math.Max(0, _scope.SelectedIndex);
                Options.MarginLeft = (double)_left.Value * 28.35;
                Options.MarginRight = (double)_right.Value * 28.35;
                Options.MarginTop = (double)_top.Value * 28.35;
                Options.MarginBottom = (double)_bottom.Value * 28.35;
                Options.ScaleMode = Math.Max(0, _scale.SelectedIndex);
                Options.Gridlines = _grid.Checked;
                Options.RepeatHeaderRow = _headerRow.Checked;
                Options.RepeatHeaderColumn = _headerCol.Checked;
                Options.CenterHorizontal = _centerH.Checked;
                Options.CenterVertical = _centerV.Checked;
                Options.Landscape = _orientation.SelectedIndex == 1;
                Options.PageSize = _size.SelectedIndex == 1 ? "Carta" : "A4";
                Options.RangeRow1 = Scope == ScopeSelection ? _selRow1 : -1;
                Options.RangeCol1 = Scope == ScopeSelection ? _selCol1 : -1;
                Options.RangeRow2 = Scope == ScopeSelection ? _selRow2 : -1;
                Options.RangeCol2 = Scope == ScopeSelection ? _selCol2 : -1;
                SheetIndices.Clear();
                for (int i = 0; i < _sheets.Items.Count; i++)
                    if (_sheets.GetItemChecked(i)) SheetIndices.Add(i);
            };
            Controls.Add(ok);
            Button cancel = new Button();
            cancel.Text = "Cancelar";
            cancel.SetBounds(756, 570, 90, 30);
            cancel.DialogResult = DialogResult.Cancel;
            Controls.Add(cancel);
            AcceptButton = ok;
            CancelButton = cancel;

            UpdateEnabled();
        }

        private void UpdateEnabled()
        {
            bool many = _scope.SelectedIndex == ScopeSheets;
            _sheets.Enabled = many;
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

        private ComboBox AddCombo(int x, int y, string[] items) { return AddCombo(x, y, items, 260); }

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
            box.SetBounds(x, y, 230, 22);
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
            Sheet sheet = PreviewSheet();
            if (sheet == null) return;
            double pageWidth = _scope != null ? 595.28 : 595.28;
            double pageHeight = 841.89;
            double scaleToBox = Math.Min((_preview.Width - 16) / pageWidth, (_preview.Height - 16) / pageHeight);
            float pageW = (float)(pageWidth * scaleToBox);
            float pageH = (float)(pageHeight * scaleToBox);
            float pageX = (_preview.Width - pageW) / 2;
            float pageY = (_preview.Height - pageH) / 2;
            using (SolidBrush paper = new SolidBrush(Color.White))
                g.FillRectangle(paper, pageX, pageY, pageW, pageH);
            using (Pen border = new Pen(Color.FromArgb(150, 150, 150)))
                g.DrawRectangle(border, pageX, pageY, pageW, pageH);

            double left = (double)_left.Value * 28.35;
            double top = (double)_top.Value * 28.35;
            using (Pen marginPen = new Pen(Color.FromArgb(200, 120, 120)) { DashStyle = System.Drawing.Drawing2D.DashStyle.Dot })
            {
                float lx = pageX + (float)(left * scaleToBox);
                float ty = pageY + (float)(top * scaleToBox);
                g.DrawRectangle(marginPen, lx, ty, pageW - lx + pageX - (float)(((double)_right.Value * 28.35) * scaleToBox),
                    pageH - ty + pageY - (float)(((double)_bottom.Value * 28.35) * scaleToBox));
            }

            int lastRow = sheet.UsedMaxRow, lastCol = sheet.UsedMaxCol;
            if (lastRow < 0 || lastCol < 0) return;
            int rows = Math.Min(lastRow + 1, 60);
            int cols = Math.Min(lastCol + 1, 14);
            float contentW = pageW - (float)((left + (double)_right.Value * 28.35) * scaleToBox);
            float contentH = pageH - (float)((top + (double)_bottom.Value * 28.35) * scaleToBox);
            float cellW = contentW / Math.Max(1, cols);
            float cellH = Math.Min(16f, contentH / Math.Max(1, rows));
            using (Font font = new Font("Segoe UI", 6f))
            using (SolidBrush text = new SolidBrush(Color.FromArgb(50, 50, 50)))
            using (Pen grid = new Pen(Color.FromArgb(215, 215, 215)))
            {
                float x0 = pageX + (float)(left * scaleToBox);
                float y0 = pageY + (float)(top * scaleToBox);
                for (int r = 0; r < rows; r++)
                {
                    for (int c = 0; c < cols; c++)
                    {
                        RectangleF cell = new RectangleF(x0 + c * cellW, y0 + r * cellH, cellW, cellH);
                        Cell value = sheet.GetCell(r, c);
                        if (value != null)
                        {
                            string textValue = NumberFormatter.Format(value.Value, value.EffectiveStyle, 0);
                            if (!string.IsNullOrEmpty(textValue))
                                g.DrawString(textValue, font, text, cell,
                                    new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap });
                        }
                        if (_grid.Checked) g.DrawRectangle(grid, cell.X, cell.Y, cell.Width, cell.Height);
                    }
                }
            }
            using (Font caption = new Font("Segoe UI", 7f))
            using (SolidBrush captionBrush = new SolidBrush(Color.FromArgb(110, 110, 110)))
                g.DrawString("Vista aproximada de la primera página", caption, captionBrush, 8, 6);
        }
    }
}

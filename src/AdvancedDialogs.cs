using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace MiniCell
{
    /// <summary>Diálogos de las herramientas de datos (duplicados, texto en
    /// columnas, ordenar por niveles y formato condicional).</summary>
    /// <summary>Botones Aceptar/Cancelar comunes a los diálogos de datos.</summary>
    internal static class DialogChrome
    {
        public static void AddButtons(Form form, int y)
        {
            Button ok = new Button();
            ok.Text = "Aceptar";
            ok.DialogResult = DialogResult.OK;
            ok.SetBounds(form.ClientSize.Width - 190, y, 84, 26);
            form.Controls.Add(ok);

            Button cancel = new Button();
            cancel.Text = "Cancelar";
            cancel.DialogResult = DialogResult.Cancel;
            cancel.SetBounds(form.ClientSize.Width - 100, y, 84, 26);
            form.Controls.Add(cancel);
            form.AcceptButton = ok;
            form.CancelButton = cancel;
            Loc.Apply(form);
        }
    }

    public sealed class RemoveDuplicatesDialog : Form
    {
        private readonly CheckedListBox _columns;
        private readonly CheckBox _headers;

        public bool[] Keys { get; private set; }
        public bool HasHeaders { get { return _headers.Checked; } }

        public RemoveDuplicatesDialog(string[] columnNames, bool headers)
        {
            columnNames = columnNames ?? new string[0];
            Text = "Quitar duplicados";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            Font = Theme.Font(9f);

            int rows = Math.Max(1, Math.Min(columnNames.Length, 12));
            ClientSize = new Size(360, 96 + rows * 22 + 34);

            Label hint = new Label();
            hint.Text = "Columnas que forman la clave (si no marcas ninguna se usan todas):";
            hint.SetBounds(12, 6, 336, 22);
            Controls.Add(hint);

            _headers = new CheckBox();
            _headers.Text = "Mis datos tienen encabezados";
            _headers.Checked = headers;
            _headers.SetBounds(14, 30, 300, 20);
            Controls.Add(_headers);

            _columns = new CheckedListBox();
            _columns.CheckOnClick = true;
            _columns.IntegralHeight = false;
            _columns.SetBounds(12, 56, 336, rows * 22 + 4);
            foreach (string name in columnNames) _columns.Items.Add(name);
            Controls.Add(_columns);

            DialogChrome.AddButtons(this, _columns.Bottom + 8);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            base.OnFormClosed(e);
            if (DialogResult != DialogResult.OK) return;
            Keys = new bool[_columns.Items.Count];
            for (int i = 0; i < _columns.Items.Count; i++)
                Keys[i] = _columns.GetItemChecked(i);
        }
    }

    public sealed class TextToColumnsDialog : Form
    {
        private readonly ComboBox _kind;
        private readonly TextBox _custom;

        public char Separator { get; private set; }

        public TextToColumnsDialog()
        {
            Text = "Texto en columnas";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(340, 132);
            Font = Theme.Font(9f);

            Label hint = new Label();
            hint.Text = "Separador que divide el texto:";
            hint.SetBounds(12, 12, 316, 20);
            Controls.Add(hint);

            _kind = new ComboBox();
            _kind.DropDownStyle = ComboBoxStyle.DropDownList;
            _kind.Items.AddRange(new object[] { "Tabulador", "Coma", "Punto y coma", "Espacio", "Otro" });
            _kind.SelectedIndex = 0;
            _kind.SetBounds(12, 34, 200, 24);
            Controls.Add(_kind);

            _custom = new TextBox();
            _custom.SetBounds(220, 34, 108, 24);
            _custom.Enabled = false;
            _kind.SelectedIndexChanged += delegate
            {
                _custom.Enabled = _kind.SelectedIndex == 4;
            };
            Controls.Add(_custom);

            DialogChrome.AddButtons(this, 96);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            base.OnFormClosed(e);
            if (DialogResult != DialogResult.OK) return;
            switch (_kind.SelectedIndex)
            {
                case 0: Separator = '\t'; break;
                case 1: Separator = ','; break;
                case 2: Separator = ';'; break;
                case 3: Separator = ' '; break;
                default:
                    Separator = string.IsNullOrEmpty(_custom.Text) ? '\t' : _custom.Text[0];
                    break;
            }
        }
    }

    public sealed class SortLevelsDialog : Form
    {
        private const int MaxLevels = 6;
        private const int RowHeight = 34;

        private readonly string[] _names;
        private readonly List<ComboBox> _column = new List<ComboBox>();
        private readonly List<ComboBox> _order = new List<ComboBox>();
        private readonly List<Label> _labels = new List<Label>();
        private readonly CheckBox _headers;
        private readonly Button _add;
        private Button _ok;
        private Button _cancel;

        public int[] Columns { get; private set; }
        public bool[] Ascending { get; private set; }
        public bool HasHeaders { get { return _headers.Checked; } }

        public SortLevelsDialog(string[] columnNames, bool headers)
        {
            _names = columnNames ?? new string[0];
            Text = "Ordenar por varios niveles";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(400, 220);
            Font = Theme.Font(9f);

            Label hint = new Label();
            hint.Text = "Se aplican en orden: el primer nivel manda.";
            hint.SetBounds(12, 10, 376, 20);
            Controls.Add(hint);

            _add = new Button();
            _add.Text = "+ Añadir nivel";
            _add.SetBounds(12, 0, 130, 26);
            _add.Click += delegate { AddLevel(); };
            Controls.Add(_add);

            _headers = new CheckBox();
            _headers.Text = "Mis datos tienen encabezados";
            _headers.Checked = headers;
            Controls.Add(_headers);

            AddLevel();
            AddLevel();
            LayoutDialog();
        }

        private void AddLevel()
        {
            if (_column.Count >= MaxLevels) return;
            int index = _column.Count;
            Label label = new Label();
            label.Text = Loc.T("Nivel") + " " + (index + 1).ToString() + ":";
            label.SetBounds(12, 0, 60, 20);
            Controls.Add(label);
            _labels.Add(label);

            ComboBox column = new ComboBox();
            column.Tag = "NoLocalize";
            column.DropDownStyle = ComboBoxStyle.DropDownList;
            column.Items.Add(Loc.T("(ninguna)"));
            foreach (string name in _names) column.Items.Add(name);
            column.SetBounds(76, 0, 180, 24);
            Controls.Add(column);
            _column.Add(column);
            column.SelectedIndex = 0;

            ComboBox order = new ComboBox();
            order.DropDownStyle = ComboBoxStyle.DropDownList;
            order.Items.AddRange(new object[] { Loc.T("Ascendente"), Loc.T("Descendente") });
            order.SelectedIndex = 0;
            order.SetBounds(264, 0, 124, 24);
            Controls.Add(order);
            _order.Add(order);

            if (_column.Count == 1 && column.Items.Count > 1) column.SelectedIndex = 1;
            LayoutDialog();
            Loc.Apply(this);
        }

        private void LayoutDialog()
        {
            int y = 40;
            for (int i = 0; i < _column.Count; i++)
            {
                _labels[i].Top = y + 3;
                _column[i].Top = y;
                _order[i].Top = y;
                y += RowHeight;
            }
            _headers.SetBounds(14, y + 6, 300, 20);
            _add.SetBounds(12, y + 30, 130, 26);
            y += 66;
            int width = ClientSize.Width;
            if (_ok == null)
            {
                _ok = new Button();
                _ok.Text = "Aceptar";
                _ok.DialogResult = DialogResult.OK;
                Controls.Add(_ok);
                _cancel = new Button();
                _cancel.Text = "Cancelar";
                _cancel.DialogResult = DialogResult.Cancel;
                Controls.Add(_cancel);
                AcceptButton = _ok;
                CancelButton = _cancel;
            }
            _ok.SetBounds(width - 190, y, 84, 26);
            _cancel.SetBounds(width - 100, y, 84, 26);
            ClientSize = new Size(width, y + 40);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            base.OnFormClosed(e);
            if (DialogResult != DialogResult.OK) return;
            List<int> cols = new List<int>();
            List<bool> asc = new List<bool>();
            for (int i = 0; i < _column.Count; i++)
            {
                int index = _column[i].SelectedIndex;
                if (index <= 0) continue;
                cols.Add(index - 1);
                asc.Add(_order[i].SelectedIndex == 0);
            }
            Columns = cols.ToArray();
            Ascending = asc.ToArray();
        }
    }

    public sealed class ConditionalFormatDialog : Form
    {
        private readonly ComboBox _kind;
        private readonly TextBox _value;
        private readonly Button _fill;
        private Color _fillColor = Color.FromArgb(255, 235, 156);

        public string Kind { get; private set; }
        public string Operator { get; private set; }
        public string Value { get; private set; }
        public CellStyle Style { get; private set; }

        public ConditionalFormatDialog()
        {
            Text = "Formato condicional";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(380, 170);
            Font = Theme.Font(9f);

            Label hint = new Label();
            hint.Text = "Regla para la selección:";
            hint.SetBounds(12, 10, 356, 20);
            Controls.Add(hint);

            _kind = new ComboBox();
            _kind.DropDownStyle = ComboBoxStyle.DropDownList;
            _kind.Items.AddRange(new object[]
            {
                "Es mayor que", "Es menor que", "Es igual a", "Es distinto de",
                "Contiene el texto", "Empieza por el texto"
            });
            _kind.SelectedIndex = 0;
            _kind.SetBounds(12, 34, 220, 24);
            Controls.Add(_kind);

            _value = new TextBox();
            _value.SetBounds(240, 34, 128, 24);
            Controls.Add(_value);

            Label fillLabel = new Label();
            fillLabel.Text = "Relleno:";
            fillLabel.SetBounds(12, 74, 60, 20);
            Controls.Add(fillLabel);

            _fill = new Button();
            _fill.Text = "Elegir color";
            _fill.SetBounds(76, 70, 120, 26);
            _fill.BackColor = _fillColor;
            _fill.Click += delegate
            {
                using (ColorDialog dlg = new ColorDialog())
                {
                    dlg.Color = _fillColor;
                    if (dlg.ShowDialog(this) == DialogResult.OK)
                    {
                        _fillColor = dlg.Color;
                        _fill.BackColor = _fillColor;
                    }
                }
            };
            Controls.Add(_fill);

            DialogChrome.AddButtons(this, 122);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            base.OnFormClosed(e);
            if (DialogResult != DialogResult.OK) return;
            Value = (_value.Text ?? "").Trim();
            switch (_kind.SelectedIndex)
            {
                case 0: Kind = "cellIs"; Operator = "greaterThan"; break;
                case 1: Kind = "cellIs"; Operator = "lessThan"; break;
                case 2: Kind = "cellIs"; Operator = "equal"; break;
                case 3: Kind = "cellIs"; Operator = "notEqual"; break;
                case 4: Kind = "containsText"; Operator = "containsText"; break;
                default: Kind = "beginsWith"; Operator = "beginsWith"; break;
            }
            CellStyle style = new CellStyle();
            style.SetFillColor(_fillColor);
            Style = style;
        }
    }
}

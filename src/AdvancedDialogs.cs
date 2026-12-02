using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace CalcRapido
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
        }
    }

    public sealed class RemoveDuplicatesDialog : Form
    {
        private readonly List<CheckBox> _boxes = new List<CheckBox>();

        public bool[] Keys { get; private set; }

        public RemoveDuplicatesDialog(string[] columnNames)
        {
            Text = "Quitar duplicados";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(360, 90 + Math.Min(columnNames.Length, 12) * 24);
            Font = Theme.Font(9f);

            Label hint = new Label();
            hint.Text = "Columnas que forman la clave (si no marcas ninguna se usan todas):";
            hint.SetBounds(12, 10, 336, 32);
            Controls.Add(hint);

            int y = 44;
            foreach (string name in columnNames)
            {
                if (_boxes.Count >= 12) break;
                CheckBox box = new CheckBox();
                box.Text = name;
                box.SetBounds(16, y, 320, 22);
                Controls.Add(box);
                _boxes.Add(box);
                y += 24;
            }

            DialogChrome.AddButtons(this, y + 6);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            base.OnFormClosed(e);
            if (DialogResult != DialogResult.OK) return;
            Keys = new bool[_boxes.Count];
            for (int i = 0; i < _boxes.Count; i++) Keys[i] = _boxes[i].Checked;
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
        private readonly ComboBox[] _column;
        private readonly ComboBox[] _order;

        public int[] Columns { get; private set; }
        public bool[] Ascending { get; private set; }

        public SortLevelsDialog(string[] columnNames)
        {
            Text = "Ordenar por varios niveles";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(400, 186);
            Font = Theme.Font(9f);

            Label hint = new Label();
            hint.Text = "Se aplican en orden: el primer nivel manda.";
            hint.SetBounds(12, 10, 376, 20);
            Controls.Add(hint);

            _column = new ComboBox[3];
            _order = new ComboBox[3];
            int y = 40;
            for (int i = 0; i < 3; i++)
            {
                Label label = new Label();
                label.Text = "Nivel " + (i + 1).ToString() + ":";
                label.SetBounds(12, y + 3, 60, 20);
                Controls.Add(label);

                ComboBox column = new ComboBox();
                column.DropDownStyle = ComboBoxStyle.DropDownList;
                column.Items.Add("(ninguna)");
                foreach (string name in columnNames) column.Items.Add(name);
                column.SelectedIndex = i == 0 && column.Items.Count > 1 ? 1 : 0;
                column.SetBounds(76, y, 180, 24);
                Controls.Add(column);
                _column[i] = column;

                ComboBox order = new ComboBox();
                order.DropDownStyle = ComboBoxStyle.DropDownList;
                order.Items.AddRange(new object[] { "Ascendente", "Descendente" });
                order.SelectedIndex = 0;
                order.SetBounds(264, y, 124, 24);
                Controls.Add(order);
                _order[i] = order;

                y += 34;
            }

            DialogChrome.AddButtons(this, 148);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            base.OnFormClosed(e);
            if (DialogResult != DialogResult.OK) return;
            List<int> cols = new List<int>();
            List<bool> asc = new List<bool>();
            for (int i = 0; i < 3; i++)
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
            style.FillColor = _fillColor;
            Style = style;
        }
    }
}

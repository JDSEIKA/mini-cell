using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace CalcRapido
{
    /// <summary>Elige los campos de una tabla dinamica a partir de la fila de encabezados.</summary>
    public sealed class PivotDialog : Form
    {
        public int RowField;
        public int ColField;
        public int ValueField;

        private readonly ComboBox _row;
        private readonly ComboBox _col;
        private readonly ComboBox _value;

        public PivotDialog(string[] headers, string range)
        {
            if (headers == null) headers = new string[0];
            Text = "Tabla dinámica";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(420, 220);
            BackColor = Color.White;
            Font = new Font("Segoe UI", 9f);

            Label source = new Label();
            source.Text = "Datos: " + range;
            source.SetBounds(14, 12, 390, 18);
            Controls.Add(source);

            AddLabel("Campo de fila", 14, 46);
            _row = AddCombo(130, 43, headers);

            AddLabel("Campo de columna", 14, 80);
            List<string> colItems = new List<string>();
            colItems.Add("(ninguna)");
            colItems.AddRange(headers);
            _col = AddCombo(130, 77, colItems.ToArray());

            AddLabel("Campo de valor", 14, 114);
            _value = AddCombo(130, 111, headers);
            if (headers.Length > 1) { _value.SelectedIndex = headers.Length - 1; }

            Label note = new Label();
            note.Text = "La tabla se escribe debajo de los datos y se puede actualizar con clic derecho.";
            note.SetBounds(14, 148, 390, 30);
            note.ForeColor = Color.FromArgb(90, 90, 90);
            Controls.Add(note);

            Button ok = new Button();
            ok.Text = "Aceptar";
            ok.SetBounds(236, 186, 80, 26);
            ok.DialogResult = DialogResult.OK;
            ok.Click += delegate
            {
                RowField = Math.Max(0, _row.SelectedIndex);
                ColField = _col.SelectedIndex - 1;
                ValueField = Math.Max(0, _value.SelectedIndex);
            };
            Controls.Add(ok);
            Button cancel = new Button();
            cancel.Text = "Cancelar";
            cancel.SetBounds(324, 186, 80, 26);
            cancel.DialogResult = DialogResult.Cancel;
            Controls.Add(cancel);
            AcceptButton = ok;
            CancelButton = cancel;
        }

        private void AddLabel(string text, int x, int y)
        {
            Label label = new Label();
            label.Text = text;
            label.SetBounds(x, y, 112, 20);
            Controls.Add(label);
        }

        private ComboBox AddCombo(int x, int y, string[] items)
        {
            ComboBox combo = new ComboBox();
            combo.DropDownStyle = ComboBoxStyle.DropDownList;
            combo.SetBounds(x, y, 270, 22);
            combo.Items.AddRange(items);
            if (items.Length > 0) combo.SelectedIndex = 0;
            Controls.Add(combo);
            return combo;
        }
    }
}

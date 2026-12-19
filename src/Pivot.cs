using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace MiniCell
{
    /// <summary>Elige los campos de una tabla dinamica a partir de la fila de encabezados.</summary>
    public sealed class PivotDialog : Form
    {
        public int RowField;
        public int ColField;
        public int ValueField;
        public int Aggregate;
        public int GroupKind;
        public int GroupField = -1;
        public double GroupSize = 1;

        private readonly ComboBox _row;
        private readonly ComboBox _col;
        private readonly ComboBox _value;
        private readonly ComboBox _aggregate;
        private readonly ComboBox _group;
        private readonly ComboBox _groupField;
        private readonly NumericUpDown _groupSize;

        public PivotDialog(string[] headers, string range)
        {
            if (headers == null) headers = new string[0];
            Text = "Tabla dinámica";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(420, 334);
            BackColor = Color.White;
            Font = new Font("Segoe UI", 9f);

            Label source = new Label();
            source.Text = Loc.T("Datos:") + " " + range;
            source.SetBounds(14, 12, 390, 18);
            Controls.Add(source);

            AddLabel("Campo de fila", 14, 46);
            _row = AddCombo(130, 43, headers, true);

            AddLabel("Campo de columna", 14, 80);
            List<string> colItems = new List<string>();
            colItems.Add(Loc.T("(ninguna)"));
            colItems.AddRange(headers);
            _col = AddCombo(130, 77, colItems.ToArray(), true);

            AddLabel("Campo de valor", 14, 114);
            _value = AddCombo(130, 111, headers, true);
            if (headers.Length > 1) { _value.SelectedIndex = headers.Length - 1; }

            AddLabel("Agregación", 14, 148);
            _aggregate = AddCombo(130, 145, new string[] { "Suma", "Cuenta", "Promedio", "Mínimo", "Máximo" });
            AddLabel("Agrupar", 14, 182);
            _group = AddCombo(130, 179, new string[] { "(ninguna)", "Mes", "Trimestre", "Año", "Intervalo" });
            AddLabel("Campo a agrupar", 14, 216);
            _groupField = AddCombo(130, 213, headers, true);
            AddLabel("Tamaño", 14, 250);
            _groupSize = new NumericUpDown();
            _groupSize.SetBounds(130, 247, 70, 22);
            _groupSize.Minimum = 1; _groupSize.Maximum = 1000000; _groupSize.Value = 10;
            Controls.Add(_groupSize);

            Label note = new Label();
            note.Text = "La tabla se escribe debajo de los datos y se puede actualizar con clic derecho.";
            note.SetBounds(14, 280, 390, 26);
            note.ForeColor = Color.FromArgb(90, 90, 90);
            Controls.Add(note);

            Button ok = new Button();
            ok.Text = "Aceptar";
            ok.SetBounds(236, 306, 80, 26);
            ok.DialogResult = DialogResult.OK;
            ok.Click += delegate
            {
                RowField = Math.Max(0, _row.SelectedIndex);
                ColField = _col.SelectedIndex - 1;
                ValueField = Math.Max(0, _value.SelectedIndex);
                Aggregate = Math.Max(0, _aggregate.SelectedIndex);
                GroupKind = Math.Max(0, _group.SelectedIndex);
                GroupField = _groupField.SelectedIndex;
                GroupSize = (double)_groupSize.Value;
            };
            Controls.Add(ok);
            Button cancel = new Button();
            cancel.Text = "Cancelar";
            cancel.SetBounds(324, 306, 80, 26);
            cancel.DialogResult = DialogResult.Cancel;
            Controls.Add(cancel);
            AcceptButton = ok;
            CancelButton = cancel;
            Loc.Apply(this);
        }

        private void AddLabel(string text, int x, int y)
        {
            Label label = new Label();
            label.Text = text;
            label.SetBounds(x, y, 112, 20);
            Controls.Add(label);
        }

        private ComboBox AddCombo(int x, int y, string[] items, bool noLocalize = false)
        {
            ComboBox combo = new ComboBox();
            if (noLocalize) combo.Tag = "NoLocalize";
            combo.DropDownStyle = ComboBoxStyle.DropDownList;
            combo.SetBounds(x, y, 270, 22);
            combo.Items.AddRange(items);
            if (items.Length > 0) combo.SelectedIndex = 0;
            Controls.Add(combo);
            return combo;
        }
    }

    /// <summary>Pide nombre y formula de un campo calculado.</summary>
    public sealed class CalculatedFieldDialog : Form
    {
        public string FieldName;
        public string FieldFormula;

        public CalculatedFieldDialog()
        {
            Text = "Campo calculado";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(420, 170);
            BackColor = Color.White;
            Font = new Font("Segoe UI", 9f);

            Label nameLabel = new Label();
            nameLabel.Text = "Nombre";
            nameLabel.SetBounds(14, 18, 90, 20);
            Controls.Add(nameLabel);
            TextBox name = new TextBox();
            name.SetBounds(110, 15, 294, 22);
            Controls.Add(name);

            Label formulaLabel = new Label();
            formulaLabel.Text = "Formula";
            formulaLabel.SetBounds(14, 54, 90, 20);
            Controls.Add(formulaLabel);
            TextBox formula = new TextBox();
            formula.SetBounds(110, 51, 294, 22);
            Controls.Add(formula);

            Label note = new Label();
            note.Text = "Usa los nombres de campo, por ejemplo [Ventas]*2 o [Ventas]-[Coste].";
            note.SetBounds(14, 82, 390, 32);
            note.ForeColor = Color.FromArgb(90, 90, 90);
            Controls.Add(note);

            Button ok = new Button();
            ok.Text = "Aceptar";
            ok.SetBounds(236, 126, 80, 26);
            ok.DialogResult = DialogResult.OK;
            ok.Click += delegate
            {
                FieldName = name.Text.Trim();
                FieldFormula = formula.Text.Trim();
            };
            Controls.Add(ok);
            Button cancel = new Button();
            cancel.Text = "Cancelar";
            cancel.SetBounds(324, 126, 80, 26);
            cancel.DialogResult = DialogResult.Cancel;
            Controls.Add(cancel);
            AcceptButton = ok;
            CancelButton = cancel;
            Loc.Apply(this);
        }
    }
}
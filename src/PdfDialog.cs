using System;
using System.Drawing;
using System.Windows.Forms;

namespace CalcRapido
{
    /// <summary>Opciones de exportación a PDF.</summary>
    public sealed class ExportPdfDialog : Form
    {
        public bool AllSheets;
        public bool Landscape;
        public string PageSize = "A4";

        private readonly ComboBox _scope;
        private readonly ComboBox _orientation;
        private readonly ComboBox _size;

        public ExportPdfDialog(int sheetCount)
        {
            Text = "Exportar a PDF";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(400, 190);
            BackColor = Color.White;
            Font = new Font("Segoe UI", 9f);

            AddLabel("Hojas", 14, 20);
            _scope = AddCombo(130, 17, new string[] { "Hoja activa", "Todas las hojas (" + sheetCount + ")" });

            AddLabel("Orientación", 14, 60);
            _orientation = AddCombo(130, 57, new string[] { "Vertical", "Horizontal" });

            AddLabel("Tamaño", 14, 100);
            _size = AddCombo(130, 97, new string[] { "A4", "Carta" });

            Button ok = new Button();
            ok.Text = "Aceptar";
            ok.SetBounds(216, 148, 80, 26);
            ok.DialogResult = DialogResult.OK;
            ok.Click += delegate
            {
                AllSheets = _scope.SelectedIndex == 1;
                Landscape = _orientation.SelectedIndex == 1;
                PageSize = _size.SelectedIndex == 1 ? "Carta" : "A4";
            };
            Controls.Add(ok);
            Button cancel = new Button();
            cancel.Text = "Cancelar";
            cancel.SetBounds(304, 148, 80, 26);
            cancel.DialogResult = DialogResult.Cancel;
            Controls.Add(cancel);
            AcceptButton = ok;
            CancelButton = cancel;
        }

        private void AddLabel(string text, int x, int y)
        {
            Label label = new Label();
            label.Text = text;
            label.SetBounds(x, y, 110, 20);
            Controls.Add(label);
        }

        private ComboBox AddCombo(int x, int y, string[] items)
        {
            ComboBox combo = new ComboBox();
            combo.DropDownStyle = ComboBoxStyle.DropDownList;
            combo.SetBounds(x, y, 250, 22);
            combo.Items.AddRange(items);
            if (items.Length > 0) combo.SelectedIndex = 0;
            Controls.Add(combo);
            return combo;
        }
    }
}

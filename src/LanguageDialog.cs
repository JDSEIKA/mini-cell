using System;
using System.Drawing;
using System.Windows.Forms;

namespace MiniCell
{
    public sealed class LanguageDialog : Form
    {
        private readonly ComboBox _languages;
        public string SelectedCode { get; private set; }

        public LanguageDialog()
        {
            Text = Loc.T("Idioma");
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(390, 170);
            Font = Theme.Font(9f);

            Label prompt = new Label();
            prompt.Text = Loc.T("Selecciona el idioma de la interfaz:");
            prompt.SetBounds(16, 16, 350, 22);
            Controls.Add(prompt);

            _languages = new ComboBox();
            _languages.DropDownStyle = ComboBoxStyle.DropDownList;
            _languages.SetBounds(16, 44, 358, 26);
            _languages.Tag = "NoLocalize";
            foreach (LanguageInfo info in Loc.Languages)
                _languages.Items.Add(info.NativeName + " (" + info.EnglishName + ")");
            int current = 0;
            for (int i = 0; i < Loc.Languages.Length; i++)
                if (string.Equals(Loc.Languages[i].Code, Loc.CurrentCode, StringComparison.OrdinalIgnoreCase))
                {
                    current = i;
                    break;
                }
            _languages.SelectedIndex = current;
            Controls.Add(_languages);

            Label note = new Label();
            note.Text = Loc.T("El idioma se aplicará al reiniciar Mini Cell.");
            note.ForeColor = Color.FromArgb(100, 100, 100);
            note.SetBounds(16, 78, 358, 20);
            Controls.Add(note);

            Button ok = new Button();
            ok.Text = Loc.T("Aceptar");
            ok.SetBounds(196, 122, 84, 30);
            ok.DialogResult = DialogResult.OK;
            ok.Click += delegate
            {
                int index = _languages.SelectedIndex;
                if (index >= 0 && index < Loc.Languages.Length)
                    SelectedCode = Loc.Languages[index].Code;
            };
            Controls.Add(ok);

            Button cancel = new Button();
            cancel.Text = Loc.T("Cancelar");
            cancel.SetBounds(286, 122, 84, 30);
            cancel.DialogResult = DialogResult.Cancel;
            Controls.Add(cancel);

            AcceptButton = ok;
            CancelButton = cancel;
            Loc.Apply(this);
        }
    }
}

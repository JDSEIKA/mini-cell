using System;
using System.Drawing;
using System.Windows.Forms;

namespace MiniCell
{
    /// <summary>Grabador de acciones: lista de pasos, sin lenguaje ni código.</summary>
    public sealed class ActionDialog : Form
    {
        private readonly ActionRecorder _recorder;
        private readonly Workbook _workbook;
        private readonly Func<string> _path;
        private readonly Action _changed;
        private readonly ListBox _list;
        private readonly Label _state;
        private readonly CheckBox _relative;
        private readonly Func<int[]> _activeCell;
        private readonly Action _beforeReplay;

        public ActionDialog(ActionRecorder recorder, Workbook workbook, Func<string> path, Action changed, Func<int[]> activeCell, Action beforeReplay)
        {
            _activeCell = activeCell;
            _beforeReplay = beforeReplay;
            _recorder = recorder;
            _workbook = workbook;
            _path = path;
            _changed = changed;

            Text = "Acciones grabadas";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(520, 420);
            Font = new Font("Segoe UI", 9f);

            Label title = new Label();
            title.Text = "Grabador de acciones";
            title.Font = new Font("Segoe UI", 12f, FontStyle.Bold);
            title.SetBounds(12, 10, 300, 24);
            Controls.Add(title);

            _state = new Label();
            _state.SetBounds(12, 38, 480, 20);
            _state.ForeColor = Color.FromArgb(90, 90, 90);
            Controls.Add(_state);

            _list = new ListBox();
            _list.SetBounds(12, 62, 496, 220);
            Controls.Add(_list);

            _relative = new CheckBox();
            _relative.Text = "Rangos relativos a la celda activa";
            _relative.SetBounds(12, 262, 300, 22);
            _relative.Checked = recorder.Relative;
            _relative.CheckedChanged += delegate { recorder.Relative = _relative.Checked; };
            Controls.Add(_relative);
            Button record = MakeButton("Grabar", 12, 296, 90);
            record.Click += delegate
            {
                _recorder.Start();
                RefreshList();
            };
            Button stop = MakeButton("Detener", 108, 296, 90);
            stop.Click += delegate
            {
                _recorder.Stop();
                RefreshList();
            };
            Button run = MakeButton("Ejecutar", 204, 296, 90);
            run.Click += delegate { RunSteps(); };
            Button remove = MakeButton("Borrar paso", 300, 296, 100);
            remove.Click += delegate
            {
                if (_list.SelectedIndex >= 0)
                {
                    _recorder.RemoveAt(_list.SelectedIndex);
                    RefreshList();
                }
            };
            Button clear = MakeButton("Limpiar", 406, 296, 102);
            clear.Click += delegate
            {
                _recorder.Clear();
                RefreshList();
            };

            Button save = MakeButton("Guardar", 12, 336, 90);
            save.Click += delegate
            {
                try
                {
                    _recorder.Save(_path());
                    MessageBox.Show(this, Loc.T("Acciones guardadas junto al libro."), Loc.T("Acciones"),
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, Loc.F("No se pudieron guardar: {0}", ex.Message), Loc.T("Acciones"),
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            };
            Button load = MakeButton("Cargar", 108, 336, 90);
            load.Click += delegate
            {
                try
                {
                    _recorder.Load(_path());
                    RefreshList();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, Loc.F("No se pudieron cargar: {0}", ex.Message), Loc.T("Acciones"),
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            };
            Button guide = MakeButton("Guía", 204, 336, 90);
            guide.Click += delegate { using (HelpDialog help = new HelpDialog(2)) help.ShowDialog(this); };
            Button close = MakeButton("Cerrar", 406, 336, 102);
            close.DialogResult = DialogResult.OK;
            Controls.Add(close);
            AcceptButton = close;
            CancelButton = close;

            RefreshList();
            Loc.Apply(this);
        }

        private Button MakeButton(string text, int x, int y, int width)
        {
            Button button = new Button();
            button.Text = text;
            button.SetBounds(x, y, width, 30);
            Controls.Add(button);
            return button;
        }

        private void RefreshList()
        {
            _list.BeginUpdate();
            _list.Items.Clear();
            foreach (RecordedAction action in _recorder.Steps) _list.Items.Add(action.Describe());
            _list.EndUpdate();
            _state.Text = _recorder.Recording
                ? Loc.T("Grabando… los cambios de valores, formato, orden y relleno se añaden a la lista.")
                : Loc.F("Detenido. {0} paso(s).", _recorder.Steps.Count);
        }

        private void RunSteps()
        {
            if (_recorder.Steps.Count == 0)
            {
                MessageBox.Show(this, Loc.T("No hay acciones que ejecutar."), Loc.T("Acciones"),
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (_workbook == null)
            {
                MessageBox.Show(this, Loc.T("No hay libro abierto."), Loc.T("Acciones"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (_activeCell != null)
            {
                int[] anchor = _activeCell();
                if (anchor != null && anchor.Length >= 2)
                {
                    _recorder.ReplayAnchorRow = anchor[0];
                    _recorder.ReplayAnchorCol = anchor[1];
                }
            }
            if (_beforeReplay != null) _beforeReplay();
            string error;
            int applied = _recorder.Run(_workbook, out error);
            if (_changed != null) _changed();
            MessageBox.Show(this,
                Loc.F("{0} acción(es) aplicadas.", applied) + (string.IsNullOrEmpty(error) ? "" : "\n\n" + error),
                Loc.T("Acciones"), MessageBoxButtons.OK,
                string.IsNullOrEmpty(error) ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        }
    }
}

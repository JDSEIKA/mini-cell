using System;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace MiniCell
{
    /// <summary>Estima las celdas de un libro en segundo plano, sin bloquear la interfaz.</summary>
    internal sealed class SizeCheckDialog : Form
    {
        private readonly string _path;
        private readonly Label _status;
        private readonly Button _cancel;
        private Thread _worker;
        private volatile bool _finished;

        public long Result = -1;
        public bool Cancelled;

        public SizeCheckDialog(string path)
        {
            _path = path;
            Text = "Mini Cell";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(420, 120);
            Font = new Font("Segoe UI", 9f);

            Label title = new Label();
            title.Text = "Comprobando el tamaño del libro…";
            title.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            title.SetBounds(16, 14, 380, 22);
            Controls.Add(title);

            _status = new Label();
            _status.Text = "Contando celdas en segundo plano.";
            _status.SetBounds(16, 44, 380, 20);
            _status.ForeColor = Color.FromArgb(90, 90, 90);
            Controls.Add(_status);

            _cancel = new Button();
            _cancel.Text = "Cancelar";
            _cancel.SetBounds(312, 78, 90, 28);
            _cancel.Click += delegate
            {
                Cancelled = true;
                Close();
            };
            Controls.Add(_cancel);
            CancelButton = _cancel;

            Shown += delegate { StartWorker(); };
            FormClosing += delegate
            {
                if (!_finished) Cancelled = true;
            };
            Loc.Apply(this);
        }

        private void StartWorker()
        {
            _worker = new Thread(Work);
            _worker.IsBackground = true;
            _worker.Start();
        }

        private void Work()
        {
            long result = -1;
            try { result = XlsxIO.EstimateCells(_path); }
            catch (Exception) { result = -1; }
            Result = result;
            _finished = true;
            try
            {
                BeginInvoke(new MethodInvoker(delegate
                {
                    if (!Cancelled) DialogResult = DialogResult.OK;
                    Close();
                }));
            }
            catch (Exception caught) { Diagnostics.NoteOnce("error tolerado", caught); }
        }
    }
}

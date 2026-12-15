using System;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace MiniCell
{
    /// <summary>
    /// Carga un libro en segundo plano para que el mensaje de Windows no
    /// convierta una apertura de 1M de celdas en "no responde".
    /// </summary>
    internal sealed class WorkbookLoadDialog : Form
    {
        private readonly string _path;
        private readonly ProgressBar _progress;
        private readonly Button _cancel;
        private Thread _worker;
        private readonly System.Windows.Forms.Timer _timer;
        private volatile bool _finished;
        private bool _started;

        public Workbook Result;
        public Exception Error;
        public bool Cancelled;

        public WorkbookLoadDialog(string path)
        {
            _path = path;
            Text = "Mini Cell";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(430, 138);
            Font = new Font("Segoe UI", 9f);

            Label title = new Label();
            title.Text = "Abriendo el libro…";
            title.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            title.SetBounds(16, 14, 390, 22);
            Controls.Add(title);

            Label status = new Label();
            status.Text = "Leyendo el archivo y calculando las fórmulas.";
            status.SetBounds(16, 44, 390, 20);
            status.ForeColor = Color.FromArgb(90, 90, 90);
            Controls.Add(status);

            _progress = new ProgressBar();
            _progress.Style = ProgressBarStyle.Marquee;
            _progress.MarqueeAnimationSpeed = 28;
            _progress.SetBounds(16, 72, 398, 16);
            Controls.Add(_progress);

            _cancel = new Button();
            _cancel.Text = "Cancelar";
            _cancel.SetBounds(324, 100, 90, 28);
            _cancel.Click += delegate
            {
                Cancelled = true;
                Close();
            };
            Controls.Add(_cancel);
            CancelButton = _cancel;

            _timer = new System.Windows.Forms.Timer();
            _timer.Interval = 50;
            _timer.Tick += delegate
            {
                if (!_finished) return;
                _timer.Stop();
                if (!Cancelled)
                {
                    DialogResult = DialogResult.OK;
                    Close();
                }
            };
            FormClosed += delegate { _timer.Dispose(); };
            FormClosing += delegate
            {
                if (!_finished) Cancelled = true;
            };
            Loc.Apply(this);
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            if (_started) return;
            _started = true;
            StartWorker();
            _timer.Start();
        }

        private void StartWorker()
        {
            _worker = new Thread(Work);
            _worker.IsBackground = true;
            _worker.Name = "MiniCell load";
            _worker.Start();
        }

        private void Work()
        {
            Workbook loaded = null;
            Exception failure = null;
            try
            {
                loaded = FileIO.Open(_path, delegate { return Cancelled; });
                if (loaded != null) loaded.Recalculate();
            }
            catch (Exception ex) { failure = ex; }

            if (failure != null && loaded != null)
            {
                loaded.DisposeImages();
                loaded = null;
            }
            if (Cancelled)
            {
                if (loaded != null) loaded.DisposeImages();
                return;
            }

            Result = loaded;
            Error = failure;
            _finished = true;
        }
    }
}

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace MiniCell
{
    public sealed class MainForm : Form
    {
        private Workbook _workbook;
        private string _filePath;
        private string _encryptedPath;
        private string _encryptedPassword;
        private string _plainTemp;
        private string _displayName = "Libro1";
        private bool _dirty;
        private bool _syncing;
        private bool _closing;
        private bool _formulaBarBusy;
        private Workbook _pendingCompatibilityWarning;

        private sealed class GridViewState
        {
            public string SheetName;
            public int SheetIndex;
            public int ActiveRow;
            public int ActiveCol;
            public int SelTop;
            public int SelLeft;
            public int SelBottom;
            public int SelRight;
            public int ScrollX;
            public int ScrollY;
        }
        private readonly UndoManager _undo = new UndoManager();

        private RibbonBar _ribbon;
        private SheetGrid _grid;
        private readonly ActionRecorder _actions = new ActionRecorder();
        private SheetTabs _tabs;
        private Panel _formulaPanel;
        private TextBox _nameBox;
        private TextBox _formulaBox;
        private Label _statusLabel;
        private Label _statsLabel;
        private Label _zoomLabel;
        private FindDialog _findDialog;
        private readonly List<string> _recentFiles = new List<string>();
        private Timer _recoveryTimer;
        private Timer _calcTimer;
        private DateTime _lastRecoveryAttempt = DateTime.MinValue;
        private volatile bool _recoveryBusy;
        private bool _largeRecoveryWarned;
        private const int BackgroundCalculationCellThreshold = 30000;
        private const int SmallRecalculationCellLimit = 5000;
        private const int CalculationBatchSize = 400;
        private Timer _calcPump;
        private FormulaEngine.CalculationJob _calcJob;
        private long _calcJobVersion;
        private bool _recoveryErrorWarned;
        private const long MaxRecoveryCells = 300000;
        private bool _startupComplete;

        public MainForm(string initialPath)
        {
            Text = "Libro1 - Mini Cell";
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(1280, 800);
            MinimumSize = new Size(940, 560);
            BackColor = Color.White;
            Font = Theme.Font(9f);
            KeyPreview = true;
            AutoScaleMode = AutoScaleMode.Dpi;
            // El registro OLE de DragDrop puede fallar en algunas sesiones
            // Windows. Se activa después de crear la ventana y, si falla, se
            // desactiva sin impedir el arranque de la aplicación.
            AllowDrop = false;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception caught) { Diagnostics.NoteOnce("cargar icono", caught); }

            BuildInterface();
            LoadRecentFiles();
            _ribbon.SetRecentFiles(_recentFiles);
            NewBook(false);
            if (!string.IsNullOrEmpty(initialPath))
            {
                if (File.Exists(initialPath)) OpenPath(initialPath);
                else MessageBox.Show(this, "No se encontró el archivo:\n" + initialPath, "Mini Cell",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            StartRecoveryTimer();
            FormClosing += MainFormClosing;
            Shown += delegate { if (ControlServer.IsEnabledByUser()) EnableControl(); };
            DragEnter += delegate(object s, DragEventArgs e)
            {
                if (e.Data != null && e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy;
            };
            DragDrop += delegate(object s, DragEventArgs e)
            {
                string[] files = e.Data.GetData(DataFormats.FileDrop) as string[];
                if (files != null && files.Length > 0) OpenPath(files[0]);
            };
            Shown += delegate
            {
                TryRestoreRecoveredDocument();
                _startupComplete = true;
                _grid.Focus();
                try { AllowDrop = true; }
                catch { AllowDrop = false; }
                if (_pendingCompatibilityWarning != null)
                {
                    Workbook pending = _pendingCompatibilityWarning;
                    _pendingCompatibilityWarning = null;
                    ShowCompatibilityWarning(pending);
                }
                CheckUpdatesOnStartup();
            };
        }

        private void BuildInterface()
        {
            _grid = new SheetGrid();
            _grid.Recorder = _actions;
            _grid.Dock = DockStyle.Fill;
            _grid.FormulaValidator = ValidateFormula;
            _grid.BeforeChange += delegate(object sender, BeforeChangeEventArgs e)
            {
                if (e.StructureChange) _undo.PushStructure(_workbook, _grid.Sheet);
                else PushUndo(e.FullSnapshot);
                UpdateQuickState();
            };
            _grid.Changed += delegate { GridChanged(); };
            _grid.SelectionChanged += delegate { UpdateSelectionUi(); };
            _grid.EditStateChanged += delegate { UpdateEditState(); };
            _grid.EditTextChanged += delegate(string text)
            {
                if (!_formulaBox.Focused) SetFormulaText(text);
            };
            _grid.ZoomChanged += delegate { UpdateZoomLabel(); };
            _grid.ContextMenuRequested += delegate { ShowGridContextMenu(); };

            _tabs = new SheetTabs();
            _tabs.Dock = DockStyle.Bottom;
            _tabs.SheetSelected += delegate(int idx) { SelectSheet(idx); };
            _tabs.AddRequested += delegate { AddSheet(); };
            _tabs.RenameRequested += delegate(int idx) { RenameSheet(idx); };
            _tabs.DeleteRequested += delegate(int idx) { DeleteSheet(idx); };

            Panel status = new Panel();
            status.Dock = DockStyle.Bottom;
            status.Height = 25;
            status.BackColor = Theme.StatusBack;
            status.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen p = new Pen(Theme.Border)) e.Graphics.DrawLine(p, 0, 0, status.Width, 0);
            };
            TableLayoutPanel statusLayout = new TableLayoutPanel();
            statusLayout.Dock = DockStyle.Fill;
            statusLayout.ColumnCount = 3;
            statusLayout.RowCount = 1;
            statusLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 118));
            statusLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            statusLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 146));
            statusLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            statusLayout.BackColor = Theme.StatusBack;
            status.Controls.Add(statusLayout);

            _statusLabel = new Label();
            _statusLabel.Text = "Listo";
            _statusLabel.Dock = DockStyle.Fill;
            _statusLabel.TextAlign = ContentAlignment.MiddleLeft;
            _statusLabel.Padding = new Padding(8, 0, 0, 0);
            _statusLabel.ForeColor = Color.FromArgb(75, 75, 75);
            _statusLabel.Font = Theme.Font(8.6f);
            statusLayout.Controls.Add(_statusLabel, 0, 0);

            _statsLabel = new Label();
            _statsLabel.Text = "";
            _statsLabel.Dock = DockStyle.Fill;
            _statsLabel.TextAlign = ContentAlignment.MiddleLeft;
            _statsLabel.ForeColor = Color.FromArgb(75, 75, 75);
            _statsLabel.Font = Theme.Font(8.6f);
            statusLayout.Controls.Add(_statsLabel, 1, 0);

            Panel zoomPanel = new Panel();
            zoomPanel.Dock = DockStyle.Fill;
            zoomPanel.BackColor = Theme.StatusBack;
            Button zout = new Button();
            zout.Text = "\u2212";
            zout.SetBounds(2, 2, 24, 21);
            zout.FlatStyle = FlatStyle.Flat;
            zout.FlatAppearance.BorderSize = 0;
            zout.Font = Theme.Font(11f, true);
            zout.ForeColor = Color.FromArgb(80, 80, 80);
            zout.Click += delegate { _grid.SetZoom(_grid.Zoom - 0.1f); };
            zoomPanel.Controls.Add(zout);
            _zoomLabel = new Label();
            _zoomLabel.Text = "100%";
            _zoomLabel.SetBounds(26, 0, 52, 24);
            _zoomLabel.TextAlign = ContentAlignment.MiddleCenter;
            _zoomLabel.ForeColor = Color.FromArgb(75, 75, 75);
            _zoomLabel.Font = Theme.Font(8.6f);
            zoomPanel.Controls.Add(_zoomLabel);
            Button zin = new Button();
            zin.Text = "+";
            zin.SetBounds(78, 2, 24, 21);
            zin.FlatStyle = FlatStyle.Flat;
            zin.FlatAppearance.BorderSize = 0;
            zin.Font = Theme.Font(11f, true);
            zin.ForeColor = Color.FromArgb(80, 80, 80);
            zin.Click += delegate { _grid.SetZoom(_grid.Zoom + 0.1f); };
            zoomPanel.Controls.Add(zin);
            Button z100 = new Button();
            z100.Text = "100%";
            z100.SetBounds(104, 2, 40, 21);
            z100.FlatStyle = FlatStyle.Flat;
            z100.FlatAppearance.BorderSize = 0;
            z100.Font = Theme.Font(7.8f);
            z100.ForeColor = Theme.Green;
            z100.Click += delegate { _grid.SetZoom(1f); };
            zoomPanel.Controls.Add(z100);
            statusLayout.Controls.Add(zoomPanel, 2, 0);

            _formulaPanel = new Panel();
            _formulaPanel.Dock = DockStyle.Top;
            _formulaPanel.Height = 34;
            _formulaPanel.BackColor = Color.White;
            _formulaPanel.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen p = new Pen(Theme.Border)) e.Graphics.DrawLine(p, 0, _formulaPanel.Height - 1, _formulaPanel.Width, _formulaPanel.Height - 1);
            };
            _nameBox = new TextBox();
            _nameBox.SetBounds(5, 5, 120, 24);
            _nameBox.BorderStyle = BorderStyle.FixedSingle;
            _nameBox.Font = Theme.Font(9f);
            _nameBox.CharacterCasing = CharacterCasing.Upper;
            _nameBox.KeyDown += NameBoxKeyDown;
            _nameBox.GotFocus += delegate { _nameBox.SelectAll(); };
            _nameBox.LostFocus += delegate { if (!_syncing && _grid != null) _nameBox.Text = _grid.ActiveCellName; };
            _formulaPanel.Controls.Add(_nameBox);

            Button cancel = new Button();
            cancel.Text = "\u2715";
            cancel.SetBounds(128, 4, 24, 25);
            cancel.FlatStyle = FlatStyle.Flat;
            cancel.FlatAppearance.BorderSize = 0;
            cancel.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            cancel.ForeColor = Color.FromArgb(176, 58, 58);
            cancel.Cursor = Cursors.Hand;
            cancel.TabStop = false;
            cancel.Click += delegate
            {
                if (_grid.IsEditing) _grid.CancelEdit();
                SetFormulaText(GetActiveRaw());
                _grid.Focus();
            };
            _formulaPanel.Controls.Add(cancel);

            Button accept = new Button();
            accept.Text = "\u2713";
            accept.SetBounds(152, 4, 24, 25);
            accept.FlatStyle = FlatStyle.Flat;
            accept.FlatAppearance.BorderSize = 0;
            accept.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            accept.ForeColor = Theme.Green;
            accept.Cursor = Cursors.Hand;
            accept.TabStop = false;
            accept.Click += delegate { ApplyFormulaBar(false); };
            _formulaPanel.Controls.Add(accept);

            Button fx = new Button();
            fx.Text = "fx";
            fx.SetBounds(178, 4, 26, 25);
            fx.FlatStyle = FlatStyle.Flat;
            fx.FlatAppearance.BorderSize = 0;
            fx.Font = new Font("Georgia", 10.5f, FontStyle.Italic);
            fx.ForeColor = Theme.Green;
            fx.Cursor = Cursors.Hand;
            fx.Click += delegate { InsertFunctionDialog(); };
            _formulaPanel.Controls.Add(fx);

            _formulaBox = new TextBox();
            _formulaBox.SetBounds(208, 5, 800, 24);
            _formulaBox.BorderStyle = BorderStyle.FixedSingle;
            _formulaBox.Font = Theme.Font(10f);
            _formulaBox.KeyDown += FormulaBoxKeyDown;
            _formulaBox.Leave += FormulaBoxLeave;
            _formulaBox.GotFocus += delegate { _formulaBox.SelectAll(); };
            _formulaPanel.Controls.Add(_formulaBox);
            _formulaPanel.Resize += delegate { LayoutFormulaBar(); };

            _ribbon = new RibbonBar();
            _ribbon.Dock = DockStyle.Top;
            _ribbon.Command += Execute;
            _ribbon.RecentFileSelected += OpenRecentFile;
            _ribbon.FontSizeSelected += delegate(float size)
            {
                float s = Math.Max(6f, Math.Min(72f, size));
                _grid.ApplyStyle(delegate(CellStyle st) { st.SetFontSize(s); });
            };
            _ribbon.FontNameSelected += delegate(string name)
            {
                if (string.IsNullOrEmpty(name)) return;
                _grid.ApplyStyle(delegate(CellStyle st) { st.SetFontName(name); });
            };

            Controls.Add(_grid);
            Controls.Add(_tabs);
            Controls.Add(status);
            Controls.Add(_formulaPanel);
            Controls.Add(_ribbon);
            LayoutFormulaBar();
        }

        private void LayoutFormulaBar()
        {
            if (_formulaPanel == null || _formulaBox == null) return;
            int w = _formulaPanel.ClientSize.Width - _formulaBox.Left - 8;
            _formulaBox.Width = Math.Max(80, w);
        }

        private void NewBook(bool confirm)
        {
            AbortCalculation();
            if (confirm && !ConfirmSave()) return;
            if (confirm) ClearRecovery();
            _workbook = new Workbook();
            _workbook.Recalculate();
            _filePath = null;
            _displayName = "Libro1";
            _dirty = false;
            _undo.Clear();
            BindWorkbook();
            _statusLabel.Text = "Listo";
        }

        private GridViewState CaptureView()
        {
            if (_grid == null || _grid.Sheet == null || _workbook == null) return null;
            GridViewState s = new GridViewState();
            s.SheetName = _grid.Sheet.Name;
            s.SheetIndex = _workbook.Sheets.IndexOf(_grid.Sheet);
            s.ActiveRow = _grid.ActiveRow;
            s.ActiveCol = _grid.ActiveCol;
            s.SelTop = _grid.SelectionTop;
            s.SelLeft = _grid.SelectionLeft;
            s.SelBottom = _grid.SelectionBottom;
            s.SelRight = _grid.SelectionRight;
            s.ScrollX = _grid.ScrollX;
            s.ScrollY = _grid.ScrollY;
            return s;
        }

        private void RestoreView(GridViewState state)
        {
            if (state == null || _grid == null || _workbook == null) return;
            int index = -1;
            if (!string.IsNullOrEmpty(state.SheetName))
            {
                for (int i = 0; i < _workbook.Sheets.Count; i++)
                    if (string.Equals(_workbook.Sheets[i].Name, state.SheetName, StringComparison.Ordinal))
                    {
                        index = i;
                        break;
                    }
            }
            if (index < 0 && state.SheetIndex >= 0 && state.SheetIndex < _workbook.Sheets.Count)
                index = state.SheetIndex;
            if (index < 0) index = 0;
            _workbook.ActiveSheetIndex = index;
            BindWorkbook();
            _grid.RestoreView(state.ActiveRow, state.ActiveCol,
                state.SelTop, state.SelLeft, state.SelBottom, state.SelRight,
                state.ScrollX, state.ScrollY);
            _tabs.ActiveIndex = index;
            _tabs.RefreshTabs();
        }

        private void BindWorkbook()
        {
            ConditionalEvaluator.Reset();
            if (_workbook.Sheets.Count == 0) _workbook.AddSheet("Hoja1");
            if (_workbook.ActiveSheetIndex < 0 || _workbook.ActiveSheetIndex >= _workbook.Sheets.Count)
                _workbook.ActiveSheetIndex = 0;
            _grid.Attach(_workbook, _workbook.ActiveSheetIndex);
            _tabs.Workbook = _workbook;
            _tabs.ActiveIndex = _workbook.ActiveSheetIndex;
            _tabs.RefreshTabs();
            _syncing = true;
            try
            {
                _nameBox.Text = _grid.ActiveCellName;
                SetFormulaText(GetActiveRaw());
            }
            finally { _syncing = false; }
            UpdateTitle();
            UpdateSelectionUi();
            UpdateQuickState();
        }

        private static string[] RecentFilePaths
        {
            get
            {
                return new string[]
                {
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                        "MiniCell", "recent.txt")
                };
            }
        }

        private void LoadRecentFiles()
        {
            _recentFiles.Clear();
            try
            {
                string file = null;
                foreach (string candidate in RecentFilePaths)
                    if (File.Exists(candidate)) { file = candidate; break; }
                if (file == null) return;
                foreach (string line in File.ReadAllLines(file))
                {
                    string path = (line ?? "").Trim();
                    if (path.Length == 0 || _recentFiles.Count >= 10) continue;
                    bool exists = false;
                    foreach (string old in _recentFiles)
                        if (string.Equals(old, path, StringComparison.OrdinalIgnoreCase)) { exists = true; break; }
                    if (!exists) _recentFiles.Add(path);
                }
            }
            catch (Exception caught) { Diagnostics.NoteOnce("leer archivos recientes", caught); }
        }

        private void SaveRecentFiles()
        {
            foreach (string file in RecentFilePaths)
            {
                try
                {
                    string dir = Path.GetDirectoryName(file);
                    if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                    File.WriteAllLines(file, _recentFiles.ToArray());
                    return;
                }
                catch (Exception caught) { Diagnostics.NoteOnce("guardar archivos recientes", caught); }
            }
        }

        private void AddRecentFile(string path)
        {
            if (string.IsNullOrEmpty(path)) return;
            try { path = Path.GetFullPath(path); } catch { return; }
            for (int i = _recentFiles.Count - 1; i >= 0; i--)
                if (string.Equals(_recentFiles[i], path, StringComparison.OrdinalIgnoreCase))
                    _recentFiles.RemoveAt(i);
            _recentFiles.Insert(0, path);
            while (_recentFiles.Count > 10) _recentFiles.RemoveAt(_recentFiles.Count - 1);
            SaveRecentFiles();
            if (_ribbon != null) _ribbon.SetRecentFiles(_recentFiles);
        }

        private void OpenRecentFile(string path)
        {
            if (string.IsNullOrEmpty(path)) return;
            if (!File.Exists(path))
            {
                MessageBox.Show(this, "El archivo ya no existe:\n\n" + path, "Mini Cell",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                for (int i = _recentFiles.Count - 1; i >= 0; i--)
                    if (string.Equals(_recentFiles[i], path, StringComparison.OrdinalIgnoreCase))
                        _recentFiles.RemoveAt(i);
                SaveRecentFiles();
                if (_ribbon != null) _ribbon.SetRecentFiles(_recentFiles);
                return;
            }
            OpenPath(path);
        }

        private void StartRecoveryTimer()
        {
            _recoveryTimer = new Timer();
            _recoveryTimer.Interval = 30000;
            _recoveryTimer.Tick += delegate { RecoveryTick(); };
            _recoveryTimer.Start();
            FormClosed += delegate
            {
                if (_recoveryTimer != null)
                {
                    _recoveryTimer.Stop();
                    _recoveryTimer.Dispose();
                    _recoveryTimer = null;
                }
            };
        }

        private void RecoveryTick()
        {
            if (_recoveryBusy || _closing || _syncing || _calcJob != null ||
                _workbook == null || _grid == null) return;
            if (!string.IsNullOrEmpty(RecoveryManager.LastError) && !_recoveryErrorWarned)
            {
                _recoveryErrorWarned = true;
                _statusLabel.Text = "La recuperación automática falló: " + RecoveryManager.LastError;
            }
            if (!_dirty || _grid.IsEditing) return;
            if ((DateTime.UtcNow - _lastRecoveryAttempt).TotalSeconds < 12) return;
            long cells = 0;
            foreach (Sheet sheet in _workbook.Sheets) cells += sheet.Cells.Count;
            if (cells > MaxRecoveryCells)
            {
                if (!_largeRecoveryWarned)
                {
                    _largeRecoveryWarned = true;
                    _statusLabel.Text = "Libro grande: recuperación automática desactivada (>300.000 celdas). Guarda manualmente.";
                }
                return;
            }
            SaveRecoverySnapshot();
        }

        private void SaveRecoverySnapshot()
        {
            if (_workbook == null || _recoveryBusy || _closing) return;
            _recoveryBusy = true;
            _lastRecoveryAttempt = DateTime.UtcNow;
            Workbook snapshot;
            try
            {
                snapshot = _workbook.Clone();
            }
            catch
            {
                _recoveryBusy = false;
                return;
            }
            string path = _filePath;
            string name = _displayName;
            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    if (!_closing) RecoveryManager.Save(snapshot, path, name);
                }
                catch (Exception ex)
                {
                    RecoveryManager.LastError = ex.GetType().Name + ": " + ex.Message;
                }
                finally { _recoveryBusy = false; }
            });
        }

        private void ClearRecovery()
        {
            try { RecoveryManager.Clear(); } catch (Exception caught) { Diagnostics.NoteOnce("limpiar recuperación", caught); }
        }

        private void ClearRecovery(RecoveryInfo info)
        {
            try { RecoveryManager.Clear(info); } catch (Exception caught) { Diagnostics.NoteOnce("limpiar recuperación", caught); }
        }

        private void TryRestoreRecoveredDocument()
        {
            RecoveryInfo info;
            if (!RecoveryManager.TryRead(out info))
            {
                ClearRecovery(info);
                return;
            }
            string where = string.IsNullOrEmpty(info.OriginalPath)
                ? info.DisplayName : info.OriginalPath;
            DialogResult answer = MessageBox.Show(this,
                "Mini Cell encontró cambios sin guardar de una sesión anterior.\n\n" +
                where + "\nGuardado: " + info.SavedAt.ToString("g", CultureInfo.CurrentCulture) +
                "\n\n¿Deseas recuperar el documento?",
                "Recuperar documento", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (answer != DialogResult.Yes)
            {
                ClearRecovery(info);
                return;
            }
            try
            {
                Workbook recovered = RecoveryManager.LoadSnapshot(info);
                _workbook = recovered;
                _filePath = string.IsNullOrEmpty(info.OriginalPath) ? null : info.OriginalPath;
                _displayName = string.IsNullOrEmpty(info.DisplayName) ? "Libro recuperado" : info.DisplayName;
                _dirty = true;
                _undo.Clear();
                BindWorkbook();
                ClearRecovery(info);
                _statusLabel.Text = "Documento recuperado; guárdalo para conservar los cambios";
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "No se pudo recuperar el documento:\n\n" + ex.Message,
                    "Mini Cell", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                ClearRecovery(info);
            }
        }

        private void OpenPath(string path)
        {
            AbortCalculation();
            if (!ConfirmSave()) return;
            string originalPath = path;
            if (string.Equals(Path.GetExtension(path), ".ods", StringComparison.OrdinalIgnoreCase) && OdsEncryption.IsEncrypted(path))
            {
                MessageBox.Show(this, "Este .ods está cifrado con contraseña. Mini Cell todavía no puede abrirlo; ábrelo en LibreOffice.",
                    "Mini Cell", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            bool encrypted = XlsxEncryption.IsEncrypted(path);
            if (encrypted)
            {
                string password = null;
                byte[] package = null;
                while (true)
                {
                    password = InputDialog.ShowPassword(this, "Libro protegido", "Contraseña de " + Path.GetFileName(path));
                    if (password == null) return;
                    string error;
                    if (XlsxEncryption.TryDecrypt(path, password, out package, out error)) break;
                    MessageBox.Show(this, "No se pudo abrir: " + error, "Mini Cell", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MiniCell", "Encrypted");
                Directory.CreateDirectory(dir);
                string extension = Path.GetExtension(originalPath);
                if (string.IsNullOrEmpty(extension)) extension = ".xlsx";
                string plain = Path.Combine(dir, Guid.NewGuid().ToString("N") + extension);
                File.WriteAllBytes(plain, package);
                if (_plainTemp != null) { try { File.Delete(_plainTemp); } catch (Exception caught) { Diagnostics.NoteOnce("limpieza temporal", caught); } }
                _plainTemp = plain;
                _encryptedPath = originalPath;
                _encryptedPassword = password;
                path = plain;
            }
            else
            {
                _encryptedPath = null;
                _encryptedPassword = null;
                if (_plainTemp != null) { try { File.Delete(_plainTemp); } catch (Exception caught) { Diagnostics.NoteOnce("limpieza temporal", caught); } _plainTemp = null; }
            }
            // Antes de abrir un .xlsx grande se avisa con una estimación barata:
            // leer la etiqueta dimension de cada hoja cuesta unos pocos KB.
            if (string.Equals(Path.GetExtension(path), ".xlsx", StringComparison.OrdinalIgnoreCase))
            {
                long estimate;
                using (SizeCheckDialog sizeCheck = new SizeCheckDialog(path))
                {
                    sizeCheck.ShowDialog(this);
                    if (sizeCheck.Cancelled) return;
                    estimate = sizeCheck.Result;
                }
                string question = null;
                if (estimate > XlsxIO.WarningCellCount)
                {
                    question = "El libro tiene más de " +
                        XlsxIO.WarningCellCount.ToString("N0", CultureInfo.CurrentCulture) + " celdas.\n\n" +
                        "Abrirlo puede tardar decenas de segundos y consumir más de 500 MB de memoria." +
                        "\n\n¿Continuar?";
                }
                else if (estimate < 0)
                {
                    // Sin etiqueta dimension no se puede estimar: si el archivo ya
                    // es grande, se avisa igualmente en vez de dar cero por bueno.
                    long size = 0;
                    try { size = new FileInfo(path).Length; } catch (Exception caught) { Diagnostics.NoteOnce("medir archivo", caught); }
                    if (size >= 8L * 1024 * 1024)
                    {
                        question = "No se pudo estimar el número de celdas de este libro.\n\n" +
                            "El archivo pesa " + (size / (1024 * 1024)) +
                            " MB, así que podría tardar y consumir bastante memoria.\n\n¿Continuar?";
                    }
                }
                if (question != null && MessageBox.Show(this, question, "Libro grande",
                        MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            }
            try
            {
                Workbook wb = FileIO.Open(path);
                wb.Recalculate();
                if (_workbook != null && !ReferenceEquals(_workbook, wb)) _workbook.DisposeImages();
                _workbook = wb;
                _filePath = originalPath;
                try { _actions.Load(originalPath); }
                catch (Exception actionsError) { _actions.Clear(); Diagnostics.Note("cargar acciones", actionsError); }
                _displayName = Path.GetFileNameWithoutExtension(originalPath);
                _dirty = false;
                _undo.Clear();
                BindWorkbook();
                if (_startupComplete) ClearRecovery();
                AddRecentFile(originalPath);
                _statusLabel.Text = "Listo";
                if (wb.LoadWarnings.Count > 0 || wb.UnsupportedFunctions.Count > 0)
                {
                    if (IsHandleCreated && Visible)
                        BeginInvoke(new MethodInvoker(delegate { ShowCompatibilityWarning(wb); }));
                    else
                        _pendingCompatibilityWarning = wb;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "No se pudo abrir el archivo:\n\n" + ex.Message, "Mini Cell",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ShowCompatibilityWarning(Workbook wb)
        {
            if (wb == null || IsDisposed) return;
            StringBuilder message = new StringBuilder();
            message.AppendLine("Mini Cell abrió este documento en modo de compatibilidad limitada.");
            message.AppendLine();
            message.AppendLine("Esta versión es una hoja de cálculo básica y ultraligera. " +
                "Puede abrir, editar y guardar datos, fórmulas básicas y parte del formato, " +
                "y visualizar algunos formatos simples. No es un reemplazo completo de Excel.");
            message.AppendLine();
            message.AppendLine("Se detectó:");
            int lines = 0;
            foreach (string warning in wb.LoadWarnings)
            {
                if (lines++ >= 10) break;
                message.AppendLine("• " + warning);
            }
            if (wb.UnsupportedFunctions.Count > 0)
            {
                StringBuilder list = new StringBuilder();
                int n = 0;
                foreach (string fn in wb.UnsupportedFunctions)
                {
                    if (n++ > 0) list.Append(", ");
                    list.Append(fn);
                    if (n >= 12) { list.Append(", …"); break; }
                }
                message.AppendLine("• Funciones no calculadas por esta versión: " + list + ".");
                message.AppendLine("  Si existen valores guardados por Excel, se muestran esos valores; " +
                    "al editar una fórmula no soportada puede aparecer un error.");
            }
            message.AppendLine();
            message.AppendLine("Los gráficos, imágenes y objetos avanzados pueden no mostrarse o perderse " +
                "al guardar. Guarda una copia antes de editar este archivo.");
            MessageBox.Show(this, message.ToString(), "Compatibilidad limitada",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private void ProtectStructure()
        {
            string password = InputDialog.ShowPassword(this, "Proteger estructura", "Contraseña para modificar la estructura:");
            if (password == null) return;
            if (password.Length == 0) { MessageBox.Show(this, "La contraseña no puede estar vacía.", "Mini Cell"); return; }
            string hash, salt;
            PasswordProtection.Create(password, out hash, out salt);
            _workbook.StructureProtectionHash = hash;
            _workbook.StructureProtectionSalt = salt;
            _workbook.StructureProtectionSpin = PasswordProtection.SpinCount;
            _dirty = true;
            UpdateTitle();
            _statusLabel.Text = "Estructura protegida";
        }

        private void UnprotectStructure()
        {
            if (string.IsNullOrEmpty(_workbook.StructureProtectionHash))
            {
                MessageBox.Show(this, "La estructura no está protegida.", "Mini Cell");
                return;
            }
            string password = InputDialog.ShowPassword(this, "Quitar protección", "Contraseña actual:");
            if (password == null) return;
            if (!PasswordProtection.Verify(password, _workbook.StructureProtectionHash, _workbook.StructureProtectionSalt, _workbook.StructureProtectionSpin))
            {
                MessageBox.Show(this, "La contraseña no coincide.", "Mini Cell", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            _workbook.StructureProtectionHash = null;
            _workbook.StructureProtectionSalt = null;
            _workbook.StructureProtectionSpin = 0;
            _dirty = true;
            UpdateTitle();
            _statusLabel.Text = "Protección de estructura quitada";
        }

        private bool SaveEncryptedBook()
        {
            try
            {
                _workbook.Recalculate();
                if (string.IsNullOrEmpty(_plainTemp) || !File.Exists(_plainTemp))
                    throw new InvalidOperationException("No está disponible la copia temporal del libro cifrado.");
                FileIO.Save(_workbook, _plainTemp);
                XlsxEncryption.EncryptFile(_plainTemp, _encryptedPath, _encryptedPassword);
                XlsxIO.RefreshSourceInfo(_workbook, _plainTemp);
                _dirty = false;
                ClearRecovery();
                AddRecentFile(_encryptedPath);
                try { _actions.Save(_encryptedPath); } catch (Exception caught) { Diagnostics.Note("guardar acciones cifrado", caught); }
                UpdateTitle();
                _statusLabel.Text = "Guardado cifrado";
                return true;
            }
            catch (Exception ex)
            {
                _dirty = true;
                MessageBox.Show(this, "No se pudo guardar el archivo cifrado:\n\n" + ex.Message, "Mini Cell",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        private void SaveEncryptedAs()
        {
            if (!_grid.CommitEdit()) return;
            using (SaveFileDialog dlg = new SaveFileDialog())
            {
                dlg.Title = "Guardar con contraseña";
                dlg.Filter = "Libro de Excel (*.xlsx)|*.xlsx|Libro de Mini Cell (*.crb)|*.crb";
                dlg.DefaultExt = "xlsx";
                dlg.AddExtension = true;
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                string first = InputDialog.ShowPassword(this, "Guardar con contraseña", "Contraseña:");
                if (first == null) return;
                if (first.Length < 1) { MessageBox.Show(this, "La contraseña no puede estar vacía.", "Mini Cell"); return; }
                string second = InputDialog.ShowPassword(this, "Guardar con contraseña", "Repite la contraseña:");
                if (second == null) return;
                if (first != second) { MessageBox.Show(this, "Las contraseñas no coinciden.", "Mini Cell"); return; }
                string target = dlg.FileName;
                string temp = Path.Combine(Path.GetDirectoryName(target), "~minicell-" + Guid.NewGuid().ToString("N") + ".xlsx");
                try
                {
                    _workbook.Recalculate();
                    FileIO.Save(_workbook, temp);
                    XlsxEncryption.EncryptFile(temp, target, first);
                    if (_plainTemp != null) { try { File.Delete(_plainTemp); } catch (Exception caught) { Diagnostics.NoteOnce("limpieza temporal", caught); } }
                    _plainTemp = temp;
                    _encryptedPath = target;
                    _encryptedPassword = first;
                    _filePath = target;
                    _displayName = Path.GetFileNameWithoutExtension(target);
                    if (string.Equals(Path.GetExtension(target), ".xlsx", StringComparison.OrdinalIgnoreCase))
                        XlsxIO.RefreshSourceInfo(_workbook, temp);
                    _dirty = false;
                    ClearRecovery();
                    AddRecentFile(target);
                    UpdateTitle();
                    _statusLabel.Text = "Guardado cifrado";
                }
                catch (Exception ex)
                {
                    try { if (File.Exists(temp)) File.Delete(temp); } catch (Exception caught) { Diagnostics.NoteOnce("limpieza temporal", caught); }
                    MessageBox.Show(this, "No se pudo guardar cifrado:\n\n" + ex.Message, "Mini Cell",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private bool SaveBook()
        {
            AbortCalculation();
            if (_encryptedPath != null) return SaveEncryptedBook();
            if (string.IsNullOrEmpty(_filePath)) return SaveBookAs();
            if (string.Equals(Path.GetExtension(_filePath), ".xls", StringComparison.OrdinalIgnoreCase))
            {
                _statusLabel.Text = "Los .xls se guardan como .xlsx";
                return SaveBookAs();
            }
            try
            {
                _workbook.Recalculate();
                AtomicIO.Save(_filePath, delegate(string temp)
                {
                    FileIO.Save(_workbook, temp);
                });
                XlsxIO.RefreshSourceInfo(_workbook, _filePath);
                _dirty = false;
                ClearRecovery();
                AddRecentFile(_filePath);
                try { _actions.Save(_filePath); } catch (Exception caught) { Diagnostics.Note("guardar acciones", caught); }
                UpdateTitle();
                _statusLabel.Text = "Guardado";
                return true;
            }
            catch (Exception ex)
            {
                _dirty = true;
                MessageBox.Show(this, "No se pudo guardar el archivo:\n\n" + ex.Message, "Mini Cell",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        private void ShowActions()
        {
            using (ActionDialog dlg = new ActionDialog(_actions, _workbook,
                delegate { return _filePath; },
                delegate { _dirty = true; UpdateTitle(); },
                delegate { return new int[] { _grid.ActiveRow, _grid.ActiveCol }; },
                delegate { _undo.Push(_workbook); }))
            {
                dlg.ShowDialog(this);
            }
        }

        private bool SaveBookAs()
        {
            using (SaveFileDialog dlg = new SaveFileDialog())
            {
                dlg.Title = "Guardar como";
                bool macros = _workbook != null && _workbook.HasMacros;
                dlg.Filter = macros
                    ? "Libro con macros (*.xlsm)|*.xlsm|Libro de Excel (*.xlsx)|*.xlsx|Libro de Mini Cell (*.crb)|*.crb|Libro OpenDocument (*.ods)|*.ods|Archivo CSV (*.csv)|*.csv"
                    : "Libro de Excel (*.xlsx)|*.xlsx|Libro con macros (*.xlsm)|*.xlsm|Libro de Mini Cell (*.crb)|*.crb|Libro OpenDocument (*.ods)|*.ods|Archivo CSV (*.csv)|*.csv";
                dlg.DefaultExt = macros ? "xlsm" : "xlsx";
                dlg.AddExtension = true;
                dlg.FileName = macros ? Path.GetFileNameWithoutExtension(_displayName) + ".xlsm" : _displayName;
                dlg.RestoreDirectory = true;
                if (dlg.ShowDialog(this) != DialogResult.OK) return false;
                if (macros && !string.Equals(Path.GetExtension(dlg.FileName), ".xlsm", StringComparison.OrdinalIgnoreCase))
                {
                    MessageBox.Show(this, "Este libro contiene macros: solo se conservan si lo guarda como .xlsm.",
                        "Mini Cell", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return false;
                }
                if (string.Equals(Path.GetExtension(dlg.FileName), ".xls", StringComparison.OrdinalIgnoreCase))
                {
                    MessageBox.Show(this,
                        "Mini Cell no escribe .xls. Elija un nombre .xlsx.",
                        "Mini Cell", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return false;
                }
                if (string.Equals(Path.GetExtension(dlg.FileName), ".ods", StringComparison.OrdinalIgnoreCase) &&
                    OdsIO.HasLossyContent(_workbook))
                {
                    DialogResult answer = MessageBox.Show(this,
                        "El formato ODS no conserva estilos completos, imágenes, gráficos, formas, " +
                        "tablas dinámicas ni validaciones. ¿Guardar de todos modos?",
                        "Mini Cell", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                    if (answer != DialogResult.Yes) return false;
                }
                string oldPath = _filePath;
                string oldName = _displayName;
                _filePath = dlg.FileName;
                _displayName = Path.GetFileNameWithoutExtension(dlg.FileName);
                if (SaveBook()) return true;
                _filePath = oldPath;
                _displayName = oldName;
                UpdateTitle();
                return false;
            }
        }

        private bool SaveStrictAs()
        {
            AbortCalculation();
            using (SaveFileDialog dlg = new SaveFileDialog())
            {
                dlg.Title = "Guardar copia OOXML strict";
                dlg.Filter = "Libro de Excel strict (*.xlsx)|*.xlsx";
                dlg.DefaultExt = "xlsx";
                dlg.AddExtension = true;
                dlg.FileName = _displayName + "-strict";
                dlg.RestoreDirectory = true;
                if (dlg.ShowDialog(this) != DialogResult.OK) return false;
                try
                {
                    _workbook.Recalculate();
                    AtomicIO.Save(dlg.FileName, delegate(string temp)
                    {
                        XlsxIO.SaveStrict(_workbook, temp);
                    });
                    _statusLabel.Text = "Copia OOXML strict guardada";
                    return true;
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, "No se pudo guardar la copia strict:\n\n" + ex.Message,
                        "Mini Cell", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return false;
                }
            }
        }

        private bool ExportCsv()
        {
            AbortCalculation();
            if (_workbook != null) _workbook.Recalculate();
            using (SaveFileDialog dlg = new SaveFileDialog())
            {
                dlg.Title = "Exportar a CSV";
                dlg.Filter = "Archivo CSV (*.csv)|*.csv";
                dlg.DefaultExt = "csv";
                dlg.AddExtension = true;
                dlg.FileName = _displayName;
                dlg.RestoreDirectory = true;
                if (dlg.ShowDialog(this) != DialogResult.OK) return false;
                try
                {
                    AtomicIO.Save(dlg.FileName, delegate(string temp)
                    {
                        FileIO.SaveCsv(_workbook, temp);
                    });
                    _statusLabel.Text = "CSV exportado";
                    return true;
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, "No se pudo exportar:\n\n" + ex.Message, "Mini Cell",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return false;
                }
            }
        }

        /// <summary>Crea una tabla dinamica real (con cache y refresco) debajo de los datos.</summary>
        private void InsertPivot()
        {
            if (_workbook == null) return;
            if (_grid.IsEditing && !_grid.CommitEdit()) return;
            int r1 = _grid.SelectionTop, c1 = _grid.SelectionLeft;
            int r2 = _grid.SelectionBottom, c2 = _grid.SelectionRight;
            if (r2 <= r1 || c2 <= c1)
            {
                MessageBox.Show(this, "Selecciona un rango con encabezados en la primera fila.",
                    "Tabla dinámica", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            Sheet sheet = _workbook.ActiveSheet;
            string[] headers = new string[c2 - c1 + 1];
            for (int c = c1; c <= c2; c++)
            {
                Cell cell = sheet.GetCell(r1, c);
                string name = cell == null ? "" : cell.Value.ToDisplayString();
                headers[c - c1] = string.IsNullOrEmpty(name) ? "Columna " + (c - c1 + 1) : name;
            }
            string range = AddressUtil.ColumnName(c1) + (r1 + 1) + ":" + AddressUtil.ColumnName(c2) + (r2 + 1);
            using (PivotDialog dlg = new PivotDialog(headers, range))
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                PushUndo();
                PivotCache cache = new PivotCache();
                for (int c = c1; c <= c2; c++) cache.FieldNames.Add(headers[c - c1]);
                for (int r = r1 + 1; r <= r2; r++)
                {
                    List<CellValue> record = new List<CellValue>();
                    for (int c = c1; c <= c2; c++)
                    {
                        Cell cell = sheet.GetCell(r, c);
                        record.Add(cell == null ? CellValue.Empty : cell.Value);
                    }
                    cache.Rows.Add(record);
                }
                cache.SourceSheet = sheet.Name;
                cache.SourceRef = range;
                HashSet<string> distinctRows = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                HashSet<string> distinctCols = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (List<CellValue> rec in cache.Rows)
                {
                    if (dlg.RowField < rec.Count) distinctRows.Add(rec[dlg.RowField].ToDisplayString());
                    if (dlg.ColField >= 0 && dlg.ColField < rec.Count) distinctCols.Add(rec[dlg.ColField].ToDisplayString());
                }
                int targetRow = r2 + 2;
                PivotRange pivot = new PivotRange();
                pivot.Row1 = targetRow;
                pivot.Col1 = c1;
                pivot.Row2 = targetRow + Math.Max(2, distinctRows.Count + 2);
                pivot.Col2 = c1 + (dlg.ColField >= 0 ? Math.Max(1, distinctCols.Count) + 2 : 3);
                pivot.Cache = cache;
                pivot.RowFields.Add(dlg.RowField);
                pivot.ColField = dlg.ColField;
                pivot.DataFields.Add(dlg.ValueField);
                pivot.DataNames.Add(headers[dlg.ValueField]);
                pivot.DataAggregates.Add(dlg.Aggregate);
                pivot.FirstDataCol = 1;
                if (dlg.GroupKind > 0 && dlg.GroupField >= 0 && dlg.GroupField < headers.Length)
                {
                    pivot.GroupKind = dlg.GroupKind;
                    pivot.GroupFieldName = headers[dlg.GroupField];
                    pivot.GroupSize = dlg.GroupSize;
                    pivot.Row2 += 4;
                    pivot.Col2 += 4;
                }
                sheet.PivotRanges.Add(pivot);
                if (!PivotEngine.Refresh(sheet, pivot))
                {
                    sheet.PivotRanges.Remove(pivot);
                    MessageBox.Show(this, "No se pudo crear la tabla dinámica con esos campos.",
                        "Tabla dinámica", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                _dirty = true;
                _grid.Invalidate();
                UpdateTitle();
                _statusLabel.Text = "Tabla dinámica creada en la fila " + (targetRow + 1);
            }
        }
        private void InsertChart()
        {
            if (_workbook == null) return;
            if (_grid.IsEditing && !_grid.CommitEdit()) return;
            int r1 = _grid.SelectionTop, c1 = _grid.SelectionLeft;
            int r2 = _grid.SelectionBottom, c2 = _grid.SelectionRight;
            if (r2 <= r1 && c2 <= c1)
            {
                MessageBox.Show(this, "Selecciona un rango con datos para crear el gráfico.",
                    "Insertar gráfico", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            Sheet sheet = _workbook.ActiveSheet;
            using (ChartInsertDialog dlg = new ChartInsertDialog("Gráfico"))
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                PushUndo();
                bool header = r2 > r1 && DataTools.LooksLikeHeaders(sheet, r1, c1, r2, c2);
                int dataRow1 = header ? r1 + 1 : r1;
                SheetChart chart = new SheetChart();
                chart.ThemePalette = _workbook.ThemePalette == null
                    ? null : (Color[])_workbook.ThemePalette.Clone();
                chart.Kind = dlg.Kind;
            chart.LegendTop = dlg.LegendTop;
            chart.ThemePalette = ChartPalettes.Get(dlg.PaletteIndex);
            chart.ShowDataLabels = dlg.ShowDataLabels;
            chart.AxisTitleX = dlg.AxisTitleX;
            chart.AxisTitleY = dlg.AxisTitleY;
            chart.ShowGridlines = dlg.ShowGridlines;
            chart.SecondaryAxis = dlg.SecondaryAxis;
                chart.Title = dlg.ChartTitle;
                chart.ShowLegend = dlg.ShowLegend;
                chart.ShowAxes = dlg.ShowAxes;
                chart.Stacked = dlg.Stacked;
                chart.LegendTop = dlg.LegendTop;
                chart.ThemePalette = ChartPalettes.Get(dlg.PaletteIndex);
                chart.ShowDataLabels = dlg.ShowDataLabels;
                chart.AxisTitleX = dlg.AxisTitleX;
                chart.AxisTitleY = dlg.AxisTitleY;
                chart.ShowGridlines = dlg.ShowGridlines;
                chart.SecondaryAxis = dlg.SecondaryAxis;
            chart.SecondaryAxis = dlg.SecondaryAxis;
            chart.ShowGridlines = dlg.ShowGridlines;
            chart.SecondaryAxis = dlg.SecondaryAxis;
            chart.ShowDataLabels = dlg.ShowDataLabels;
            chart.AxisTitleX = dlg.AxisTitleX;
            chart.AxisTitleY = dlg.AxisTitleY;
            chart.ShowGridlines = dlg.ShowGridlines;
            chart.SecondaryAxis = dlg.SecondaryAxis;
                chart.FromRow = r1;
                chart.FromCol = Math.Min(Limits.MaxCols - 1, c2 + 1);
                if (chart.FromCol <= c2) chart.FromCol = c1;
                chart.WidthPx = 420;
                chart.HeightPx = 260;
                chart.Dirty = true;

                string catFormula = RangeFormula(sheet, dataRow1, c1, r2, c1);
                if (c2 >= c1 + 1)
                {
                    for (int c = c1 + 1; c <= c2; c++)
                    {
                        ChartSeries s = new ChartSeries();
                        if (dlg.Kind == ChartKind.Scatter)
                        {
                            s.XValuesFormula = RangeFormula(sheet, dataRow1, c1, r2, c1);
                            s.ValuesFormula = RangeFormula(sheet, dataRow1, c, r2, c);
                        }
                        else
                        {
                            s.CategoriesFormula = catFormula;
                            s.ValuesFormula = RangeFormula(sheet, dataRow1, c, r2, c);
                        }
                        if (header) s.NameFormula = RangeFormula(sheet, r1, c, r1, c);
                        chart.Series.Add(s);
                    }
                }
                else
                {
                    ChartSeries s = new ChartSeries();
                    s.ValuesFormula = RangeFormula(sheet, dataRow1, c1, r2, c1);
                    chart.Series.Add(s);
                }
                if (chart.Series.Count == 0) return;
                sheet.Charts.Add(chart);
                sheet.ChartsDirty = true;
                _dirty = true;
                _grid.SelectChart(chart);
                UpdateTitle();
                _statusLabel.Text = "Gráfico insertado";
            }
        }

        private void CropSelectedImage()
        {
            if (!_grid.HasSelectedImage) return;
            using (CropImageDialog dlg = new CropImageDialog())
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                _grid.CropSelectedImage(dlg.LeftPercent, dlg.TopPercent,
                    dlg.RightPercent, dlg.BottomPercent);
                _dirty = true;
                UpdateTitle();
            }
        }

        private void ShowValidation()
        {
            using (ValidationDialog dlg = new ValidationDialog())
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                if (dlg.Items.Length == 0 && string.IsNullOrEmpty(dlg.SourceRange))
                {
                    MessageBox.Show(this, "Escriba valores o un rango de origen.", "Mini Cell",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                _grid.ApplyValidation(_grid.SelectionTop, _grid.SelectionLeft,
                    _grid.SelectionBottom, _grid.SelectionRight, dlg.Items, dlg.Message,
                    dlg.AllowBlank, dlg.SourceRange);
                _dirty = true;
                UpdateTitle();
                _statusLabel.Text = "Validación aplicada";
            }
        }

        /// <summary>Comprueba que la hoja activa se pueda modificar.</summary>
        private bool EnsureSheetWritable()
        {
            Sheet sheet = _workbook == null ? null : _workbook.ActiveSheet;
            if (sheet == null || !sheet.IsProtected) return true;
            MessageBox.Show(this, "La hoja está protegida. Quita la protección para cambiarla.",
                "Mini Cell", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return false;
        }

        private void HideRowsTool(bool hidden) { HideLines(hidden, true); }

        private void HideColsTool(bool hidden) { HideLines(hidden, false); }

        private void HideLines(bool hidden, bool rows)
        {
            if (_workbook == null) return;
            if (!EnsureSheetWritable()) return;
            Sheet sheet = _workbook.ActiveSheet;
            int from = rows ? _grid.SelectionTop : _grid.SelectionLeft;
            int to = rows ? _grid.SelectionBottom : _grid.SelectionRight;
            if (rows) DataTools.SetRowsHidden(sheet, from, to, hidden, _undo);
            else DataTools.SetColsHidden(sheet, from, to, hidden, _undo);
            _grid.AfterDataTool();
            _dirty = true;
            UpdateTitle();
            _statusLabel.Text = (hidden ? "Ocultas " : "Mostradas ") + (to - from + 1) +
                (rows ? " filas" : " columnas");
        }

        private void SortMultiLevelsTool()
        {
            if (_workbook == null) return;
            if (!EnsureSheetWritable()) return;
            Sheet sheet = _workbook.ActiveSheet;
            int top = _grid.SelectionTop, left = _grid.SelectionLeft;
            int bottom = _grid.SelectionBottom, right = _grid.SelectionRight;
            if (bottom <= top)
            {
                MessageBox.Show(this, "Selecciona al menos dos filas para ordenarlas.",
                    "Mini Cell", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            string[] names = new string[right - left + 1];
            for (int c = 0; c < names.Length; c++) names[c] = AddressUtil.ColumnName(left + c);
            using (SortLevelsDialog dlg = new SortLevelsDialog(names, DataTools.LooksLikeHeaders(sheet, top, left, bottom, right)))
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                if (dlg.Columns == null || dlg.Columns.Length == 0)
                {
                    MessageBox.Show(this, "Elige al menos un nivel.", "Mini Cell",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                int first = dlg.HasHeaders ? top + 1 : top;
                DataTools.SortMulti(sheet, first, left, bottom, right, dlg.Columns, dlg.Ascending, _undo);
                _grid.AfterDataTool();
                _dirty = true;
                UpdateTitle();
                _statusLabel.Text = "Ordenado por " + dlg.Columns.Length + " nivel(es)";
            }
        }

        private void RemoveDuplicatesTool()
        {
            if (_workbook == null) return;
            if (!EnsureSheetWritable()) return;
            Sheet sheet = _workbook.ActiveSheet;
            int top = _grid.SelectionTop, left = _grid.SelectionLeft;
            int bottom = _grid.SelectionBottom, right = _grid.SelectionRight;
            if (bottom <= top)
            {
                MessageBox.Show(this, "Selecciona el rango con encabezado para quitar duplicados.",
                    "Mini Cell", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            string[] names = new string[right - left + 1];
            for (int c = 0; c < names.Length; c++) names[c] = AddressUtil.ColumnName(left + c);
            using (RemoveDuplicatesDialog dlg = new RemoveDuplicatesDialog(names, DataTools.LooksLikeHeaders(sheet, top, left, bottom, right)))
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                int first = dlg.HasHeaders ? top + 1 : top;
                int removed = DataTools.RemoveDuplicates(sheet, first, left, bottom, right, dlg.Keys, _undo);
                _grid.AfterDataTool();
                _dirty = true;
                UpdateTitle();
                _statusLabel.Text = removed == 0 ? "No había duplicados" :
                    "Filas duplicadas quitadas: " + removed;
            }
        }

        private void TextToColumnsTool()
        {
            if (_workbook == null) return;
            if (!EnsureSheetWritable()) return;
            Sheet sheet = _workbook.ActiveSheet;
            int top = _grid.SelectionTop, left = _grid.SelectionLeft;
            int bottom = _grid.SelectionBottom, right = _grid.SelectionRight;
            if (left != right)
            {
                MessageBox.Show(this, "Selecciona una sola columna para dividir el texto.",
                    "Mini Cell", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            using (TextToColumnsDialog dlg = new TextToColumnsDialog())
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                int overwritten = DataTools.CountTextToColumnsOverwrites(sheet, top, left, bottom, right,
                    dlg.Separator);
                if (overwritten > 0)
                {
                    DialogResult sure = MessageBox.Show(this,
                        "Se van a sobrescribir " + overwritten + " celdas con contenido. ¿Continuar?",
                        "Mini Cell", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                    if (sure != DialogResult.Yes) return;
                }
                int changed = DataTools.TextToColumns(sheet, top, left, bottom, right, dlg.Separator, _undo);
                _grid.AfterDataTool();
                _dirty = true;
                UpdateTitle();
                _statusLabel.Text = changed == 0 ? "No se encontró el separador" :
                    "Celdas divididas: " + changed;
            }
        }

        private void ConditionalFormatTool()
        {
            if (_workbook == null) return;
            if (!EnsureSheetWritable()) return;
            Sheet sheet = _workbook.ActiveSheet;
            using (ConditionalFormatDialog dlg = new ConditionalFormatDialog())
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                if (string.IsNullOrEmpty(dlg.Value))
                {
                    MessageBox.Show(this, "Escribe el valor de la regla.", "Mini Cell",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                DataTools.AddConditionalFormat(sheet, _grid.SelectionTop, _grid.SelectionLeft,
                    _grid.SelectionBottom, _grid.SelectionRight, dlg.Kind, dlg.Operator, dlg.Value, dlg.Style, _undo);
                _dirty = true;
                _grid.Invalidate();
                UpdateTitle();
                _statusLabel.Text = "Formato condicional aplicado";
            }
        }

        private void InsertImageTool()
        {
            if (_workbook == null) return;
            if (!EnsureSheetWritable()) return;
            using (OpenFileDialog dlg = new OpenFileDialog())
            {
                dlg.Title = "Insertar imagen";
                dlg.Filter = "Imágenes|*.png;*.jpg;*.jpeg;*.bmp;*.gif|Todos los archivos|*.*";
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                Sheet sheet = _workbook.ActiveSheet;
                try
                {
                    SheetImage image = DataTools.InsertImage(sheet, dlg.FileName,
                        _grid.ActiveRow, _grid.ActiveCol, _undo);
                    if (image == null)
                    {
                        MessageBox.Show(this, "El archivo no es una imagen válida o es demasiado grande " +
                            "(máximo 40 megapíxeles y 12.000 px por lado).", "Mini Cell",
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return;
                    }
                    _grid.AfterDataTool();
                    _dirty = true;
                    UpdateTitle();
                    _statusLabel.Text = "Imagen insertada";
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, "No se pudo insertar la imagen:\n" + ex.Message,
                        "Mini Cell", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void ShowFilter()
        {
            if (_grid.SelectionTop != _grid.SelectionBottom)
            {
                _grid.SetAutoFilterSelection();
                string name = AddressUtil.ColumnName(_grid.SelectionLeft);
                using (FilterDialog dlg = new FilterDialog(name))
                {
                    if (dlg.ShowDialog(this) != DialogResult.OK) return;
                    if (dlg.ClearRequested) _grid.ClearFilter();
                    else _grid.ApplyFilter(_grid.SelectionLeft, dlg.OperatorIndex, dlg.FilterText);
                }
            }
            else
            {
                MessageBox.Show(this, "Seleccione primero el rango de datos, incluida la fila de encabezados.",
                    "Mini Cell", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void EditChartSeries()
        {
            SheetChart chart = _grid.SelectedChart;
            if (chart == null) return;
            using (ChartSeriesDialog dlg = new ChartSeriesDialog(chart))
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                PushUndo();
                chart.Series.Clear();
                foreach (ChartSeries s in dlg.Result) chart.Series.Add(s);
                chart.Dirty = true;
                _workbook.ActiveSheet.ChartsDirty = true;
                _dirty = true;
                _grid.Invalidate();
                UpdateTitle();
                _statusLabel.Text = "Series actualizadas";
            }
        }

        private void EditSelectedChart()
        {
            SheetChart chart = _grid.SelectedChart;
            if (chart == null) return;
            using (ChartInsertDialog dlg = new ChartInsertDialog(chart.Title, chart.Kind,
                chart.ShowLegend, chart.ShowAxes, chart.Stacked, chart.ShowDataLabels, chart.AxisTitleX, chart.AxisTitleY, chart.ShowGridlines, chart.SecondaryAxis))
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                PushUndo();
                chart.Kind = dlg.Kind;
            chart.LegendTop = dlg.LegendTop;
            chart.ThemePalette = ChartPalettes.Get(dlg.PaletteIndex);
            chart.ShowDataLabels = dlg.ShowDataLabels;
            chart.AxisTitleX = dlg.AxisTitleX;
            chart.AxisTitleY = dlg.AxisTitleY;
            chart.ShowGridlines = dlg.ShowGridlines;
            chart.SecondaryAxis = dlg.SecondaryAxis;
                chart.Title = dlg.ChartTitle;
                chart.ShowLegend = dlg.ShowLegend;
                chart.ShowAxes = dlg.ShowAxes;
                chart.Stacked = dlg.Stacked;
                chart.LegendTop = dlg.LegendTop;
                chart.ThemePalette = ChartPalettes.Get(dlg.PaletteIndex);
                chart.ShowDataLabels = dlg.ShowDataLabels;
                chart.AxisTitleX = dlg.AxisTitleX;
                chart.AxisTitleY = dlg.AxisTitleY;
                chart.ShowGridlines = dlg.ShowGridlines;
                chart.SecondaryAxis = dlg.SecondaryAxis;
            chart.SecondaryAxis = dlg.SecondaryAxis;
            chart.ShowGridlines = dlg.ShowGridlines;
            chart.SecondaryAxis = dlg.SecondaryAxis;
            chart.ShowDataLabels = dlg.ShowDataLabels;
            chart.AxisTitleX = dlg.AxisTitleX;
            chart.AxisTitleY = dlg.AxisTitleY;
            chart.ShowGridlines = dlg.ShowGridlines;
            chart.SecondaryAxis = dlg.SecondaryAxis;
                chart.Dirty = true;
                _workbook.ActiveSheet.ChartsDirty = true;
                _dirty = true;
                _grid.Invalidate();
                UpdateTitle();
                _statusLabel.Text = "Gráfico actualizado";
            }
        }

        private static string RangeFormula(Sheet sheet, int r1, int c1, int r2, int c2)
        {
            string name = sheet.Name ?? "";
            name = name.Replace("'", "''");
            return "'" + name + "'!$" + AddressUtil.ColumnName(c1) + "$" + (r1 + 1) +
                   (r1 == r2 && c1 == c2 ? "" :
                    ":$" + AddressUtil.ColumnName(c2) + "$" + (r2 + 1));
        }

        private void ShowPrintDialog()
        {
            if (_workbook == null) return;
            AbortCalculation();
            _workbook.Recalculate();
            if (_grid.IsEditing && !_grid.CommitEdit()) return;
            using (PrintOptionsDialog dlg = new PrintOptionsDialog(_workbook, _workbook.ActiveSheetIndex,
                _grid.SelectionTop != _grid.SelectionBottom || _grid.SelectionLeft != _grid.SelectionRight,
                AddressUtil.CellName(_grid.SelectionTop, _grid.SelectionLeft) + ":" + AddressUtil.CellName(_grid.SelectionBottom, _grid.SelectionRight)))
            {
                if (dlg.ShowDialog(this) != DialogResult.OK || dlg.Options == null) return;
                PrintOptions options = dlg.Options;
                try
                {
                    using (WorkbookPrintDocument doc = new WorkbookPrintDocument(
                        _workbook, options, _workbook.ActiveSheetIndex,
                        _grid.SelectionTop, _grid.SelectionLeft, _grid.SelectionBottom, _grid.SelectionRight))
                    {
                        if (options.PreviewRequested)
                        {
                            using (PrintPreviewForm preview = new PrintPreviewForm(doc))
                                preview.ShowDialog(this);
                        }
                        else
                        {
                            using (PrintDialog pd = new PrintDialog())
                            {
                                pd.Document = doc;
                                pd.UseEXDialog = true;
                                if (pd.ShowDialog(this) == DialogResult.OK) doc.Print();
                            }
                        }
                    }
                }
                catch (System.Drawing.Printing.InvalidPrinterException)
                {
                    MessageBox.Show(this, "No hay impresoras instaladas. Instala una impresora o exporta a PDF.",
                        "Mini Cell", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, "No se pudo imprimir:\n\n" + ex.Message,
                        "Mini Cell", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
        private ControlServer _controlServer;

        private void ToggleMcpControl()
        {
            if (_controlServer != null)
            {
                if (MessageBox.Show(this, "¿Desactivar el control MCP? El cliente de IA dejará de poder conectarse.",
                        "Control MCP", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                _controlServer.Dispose();
                _controlServer = null;
                ControlServer.SetEnabledByUser(false);
                _statusLabel.Text = "Control MCP desactivado";
                return;
            }
            if (MessageBox.Show(this, "El control MCP permite que una IA lea y edite el libro abierto.\n\n" +
                    "Solo escucha en 127.0.0.1 y guardar siempre pide confirmación.\n\n¿Activarlo?",
                    "Control MCP", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            EnableControl();
            ControlServer.SetEnabledByUser(true);
            ShowMcpInstructions();
        }

        private void ShowMcpInstructions()
        {
            string exe = Application.ExecutablePath.Replace("\\", "\\\\");
            string json = "{\n  \"mcpServers\": {\n    \"mini-cell\": {\n      \"command\": \"" + exe + "\",\n      \"args\": [\"--mcp\"]\n    }\n  }\n}";
            string path = Path.Combine(ControlServer.ConfigDirectory, "mcp-config.json");
            try
            {
                Directory.CreateDirectory(ControlServer.ConfigDirectory);
                File.WriteAllText(path, json);
                Clipboard.SetText(json);
            }
            catch (Exception caught) { Diagnostics.Note("config MCP en portapapeles", caught); }
            MessageBox.Show(this, "Control MCP activo.\n\n" +
                "La configuración para tu cliente MCP se copió al portapapeles y se guardó en:\n" + path +
                "\n\nPega ese bloque en la configuración de tu cliente de IA y reinícialo.");
        }

        internal void EnableControl()
        {
            if (_controlServer != null) return;
            try
            {
                _controlServer = ControlServer.Start(this);
                _statusLabel.Text = "Control MCP activo en 127.0.0.1";
            }
            catch (Exception ex)
            {
                _controlServer = null;
                ControlServer.SetEnabledByUser(false);
                MessageBox.Show(this, "No se pudo activar el control MCP:\n\n" + ex.Message,
                    "Control MCP", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        /// <summary>Ejecuta una orden del servidor de control. Corre en el hilo de la interfaz.</summary>
        internal object ControlCommand(string command, Dictionary<string, object> args)
        {
            if (args == null) args = new Dictionary<string, object>();
            switch (command)
            {
                case "state":
                    return new Dictionary<string, object>
                    {
                        { "file", _filePath ?? "" },
                        { "name", _displayName ?? "" },
                        { "dirty", _dirty },
                        { "activeSheet", _grid.Sheet == null ? "" : _grid.Sheet.Name },
                        { "sheets", SheetNames() },
                        { "selection", AddressUtil.CellName(_grid.SelectionTop, _grid.SelectionLeft) + ":" + AddressUtil.CellName(_grid.SelectionBottom, _grid.SelectionRight) }
                    };
                case "list_sheets":
                    return SheetNames();
                case "get_range":
                    return ReadRange(args);
                case "set_cell":
                    return WriteCell(args, false);
                case "set_formula":
                    return WriteCell(args, true);
                case "open":
                    {
                        if (_dirty) throw new InvalidOperationException("Hay cambios sin guardar; guarda antes de abrir otro libro.");
                        string openPath = args.ContainsKey("path") ? Convert.ToString(args["path"]) : "";
                        if (string.IsNullOrEmpty(openPath) || !File.Exists(openPath)) throw new InvalidOperationException("Archivo no encontrado.");
                        OpenPath(openPath);
                        return new Dictionary<string, object> { { "opened", openPath } };
                    }
                case "get_format":
                    {
                        Sheet formatSheet = ControlSheet(args);
                        string formatCell = args.ContainsKey("cell") ? Convert.ToString(args["cell"]) : "";
                        int fr, fc; bool far, fac;
                        if (!AddressUtil.TryParseCell(formatCell.Replace("$", ""), out fr, out fc, out far, out fac))
                            throw new InvalidOperationException("Celda no válida: " + formatCell);
                        Cell formatTarget = formatSheet.GetCell(fr, fc);
                        CellStyle style = formatTarget == null ? CellStyle.Default : formatTarget.EffectiveStyle;
                        return new Dictionary<string, object>
                        {
                            { "cell", formatCell },
                            { "bold", style.Bold },
                            { "italic", style.Italic },
                            { "underline", style.Underline },
                            { "fontName", style.FontName ?? "" },
                            { "fontSize", style.FontSize },
                            { "fontColor", style.FontColor.ToArgb().ToString("X8") },
                            { "fillColor", style.FillColor.ToArgb().ToString("X8") },
                            { "format", style.Format.ToString() },
                            { "customFormat", style.CustomFormat ?? "" }
                        };
                    }
                case "new":
                    NewBook(true);
                    return new Dictionary<string, object> { { "created", true } };
                case "export_pdf":
                    {
                        string pdfPath = args.ContainsKey("path") ? Convert.ToString(args["path"]) : "";
                        if (string.IsNullOrEmpty(pdfPath)) throw new InvalidOperationException("Falta la ruta del PDF.");
                        Sheet targetSheet = ControlSheet(args);
                        int pages = PdfExport.Export(_workbook, new List<Sheet> { targetSheet }, pdfPath, false);
                        return new Dictionary<string, object> { { "pages", pages }, { "path", pdfPath } };
                    }
                case "recalculate":
                    _workbook.Recalculate();
                    _grid.Invalidate();
                    return new Dictionary<string, object> { { "recalculated", true } };
                case "save":
                    if (!_dirty) return new Dictionary<string, object> { { "saved", true }, { "note", "sin cambios" } };
                    if (MessageBox.Show(this, "La IA solicita guardar el libro. ¿Permitir?", "Control MCP",
                            MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                        throw new InvalidOperationException("El usuario rechazó el guardado.");
                    bool saved = SaveBook();
                    return new Dictionary<string, object> { { "saved", saved } };
                default:
                    throw new InvalidOperationException("Comando no soportado: " + command);
            }
        }

        private object SheetNames()
        {
            List<string> names = new List<string>();
            foreach (Sheet sheet in _workbook.Sheets) names.Add(sheet.Name);
            return names;
        }

        private Sheet ControlSheet(Dictionary<string, object> args)
        {
            string name = args.ContainsKey("sheet") ? Convert.ToString(args["sheet"]) : null;
            if (string.IsNullOrEmpty(name)) return _grid.Sheet;
            foreach (Sheet sheet in _workbook.Sheets)
                if (string.Equals(sheet.Name, name, StringComparison.OrdinalIgnoreCase)) return sheet;
            int index;
            if (int.TryParse(name, out index) && index >= 1 && index <= _workbook.Sheets.Count)
                return _workbook.Sheets[index - 1];
            throw new InvalidOperationException("Hoja no encontrada: " + name);
        }

        private object ReadRange(Dictionary<string, object> args)
        {
            string reference = args.ContainsKey("range") ? Convert.ToString(args["range"]) : "";
            string sheetName = null;
            int bang = reference.LastIndexOf('!');
            if (bang >= 0) { sheetName = reference.Substring(0, bang); reference = reference.Substring(bang + 1); }
            if (sheetName != null) args["sheet"] = sheetName;
            Sheet sheet = ControlSheet(args);
            string[] parts = reference.Replace("$", "").Split(':');
            int r1, c1, r2, c2; bool ar, ac;
            if (parts.Length == 0 || !AddressUtil.TryParseCell(parts[0], out r1, out c1, out ar, out ac))
                throw new InvalidOperationException("Rango no válido: " + reference);
            r2 = r1; c2 = c1;
            if (parts.Length > 1 && !AddressUtil.TryParseCell(parts[1], out r2, out c2, out ar, out ac))
                throw new InvalidOperationException("Rango no válido: " + reference);
            List<object> rows = new List<object>();
            for (int r = r1; r <= r2; r++)
            {
                List<object> row = new List<object>();
                for (int c = c1; c <= c2; c++)
                {
                    Cell cell = sheet.GetCell(r, c);
                    CellValue value = cell == null ? CellValue.Empty : cell.Value;
                    if (value.Kind == ValueKind.Number) row.Add(value.Number);
                    else if (value.Kind == ValueKind.Bool) row.Add(value.Bool);
                    else if (value.Kind == ValueKind.Empty) row.Add(null);
                    else row.Add(value.ToDisplayString());
                }
                rows.Add(row);
            }
            return rows;
        }

        private object WriteCell(Dictionary<string, object> args, bool formula)
        {
            Sheet sheet = ControlSheet(args);
            string address = args.ContainsKey("cell") ? Convert.ToString(args["cell"]) : "";
            int row, col; bool ar, ac;
            if (!AddressUtil.TryParseCell(address.Replace("$", ""), out row, out col, out ar, out ac))
                throw new InvalidOperationException("Celda no válida: " + address);
            if (formula)
            {
                string text = args.ContainsKey("formula") ? Convert.ToString(args["formula"]) : "";
                sheet.SetInput(row, col, text.StartsWith("=", StringComparison.Ordinal) ? text : "=" + text);
            }
            else
            {
                object raw = args.ContainsKey("value") ? args["value"] : null;
                double number;
                if (raw is double || raw is int || raw is long || raw is decimal)
                    sheet.SetNumber(row, col, Convert.ToDouble(raw, System.Globalization.CultureInfo.InvariantCulture));
                else if (raw != null && double.TryParse(Convert.ToString(raw), System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out number))
                    sheet.SetNumber(row, col, number);
                else sheet.SetTextLiteral(row, col, raw == null ? "" : Convert.ToString(raw));
            }
            _workbook.Recalculate();
            _dirty = true;
            _grid.Invalidate();
            UpdateTitle();
            return new Dictionary<string, object> { { "cell", address }, { "ok", true } };
        }

        private bool ConfirmSave()
        {
            if (!_dirty) return true;
            DialogResult r = MessageBox.Show(this, "¿Deseas guardar los cambios en «" + _displayName + "»?",
                "Mini Cell", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
            if (r == DialogResult.Cancel) return false;
            if (r == DialogResult.Yes) return SaveBook();
            return true;
        }

        private void MainFormClosing(object sender, FormClosingEventArgs e)
        {
            if (_controlServer != null) { _controlServer.Dispose(); _controlServer = null; }
            if (_plainTemp != null) { try { File.Delete(_plainTemp); } catch (Exception caught) { Diagnostics.NoteOnce("limpieza temporal", caught); } _plainTemp = null; }
            AbortCalculation();
            if (_closing) return;
            if (!ConfirmSave())
            {
                e.Cancel = true;
                return;
            }
            _closing = true;
            if (_recoveryTimer != null) _recoveryTimer.Stop();
            ClearRecovery();
            if (_findDialog != null && !_findDialog.IsDisposed) _findDialog.Close();
        }

        private void UpdateTitle()
        {
            Text = _displayName + (_dirty ? " *" : "") + " - Mini Cell";
        }

        private void GridChanged()
        {
            if (_workbook == null) return;
            _undo.Commit(_workbook);
            // Una edición invalida cualquier cálculo por tandas en curso.
            if (_calcJob != null) AbortCalculation();
            if (HasFormulas(_workbook))
            {
                if (CountCells(_workbook) >= BackgroundCalculationCellThreshold)
                {
                    // Si lo afectado es pequeño, recalcular aquí mismo evita
                    // clonar el libro entero por cada edición.
                    bool done = false;
                    try { done = FormulaEngine.TryRecalculateSmall(_workbook, SmallRecalculationCellLimit); }
                    catch (Exception ex)
                    {
                        MessageBox.Show(this, "Error al recalcular:\n" + ex.Message, "Mini Cell",
                            MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                    if (!done) ScheduleCalculationDebounced();
                }
                else
                {
                    try { _workbook.Recalculate(); }
                    catch (Exception ex)
                    {
                        MessageBox.Show(this, "Error al recalcular:\n" + ex.Message, "Mini Cell",
                            MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
            _dirty = true;
            _grid.Invalidate();
            UpdateTitle();
            UpdateStats();
            UpdateRibbonState();
            UpdateQuickState();
        }

        private static long CountCells(Workbook wb)
        {
            long count = 0;
            foreach (Sheet sheet in wb.Sheets) count += sheet.Cells.Count;
            return count;
        }

        private void AbortCalculation()
        {
            if (_calcTimer != null) _calcTimer.Stop();
            if (_calcPump != null) _calcPump.Stop();
            // El trabajo se descarta, no se interrumpe: BeginCalculation usa
            // PeekDirtyCells, así que la siguiente pasada cubre lo pendiente.
            _calcJob = null;
        }

        /// <summary>
        /// Calcula por tandas sobre el propio libro: no se clona nada y la
        /// interfaz sigue respondiendo entre tanda y tanda. Antes se copiaba el
        /// libro entero (RAM duplicada) y se recalculaba sobre la copia.
        /// </summary>
        private void ScheduleCalculation()
        {
            if (_workbook == null || _closing || _calcJob != null) return;
            // El aviso se pinta antes de construir el grafo: con libros grandes
            // esa preparación tarda y antes se veía la ventana congelada.
            _statusLabel.Text = "Preparando cálculo…";
            _statusLabel.Refresh();
            try
            {
                _calcJob = FormulaEngine.BeginCalculation(_workbook);
            }
            catch (Exception ex)
            {
                _calcJob = null;
                _statusLabel.Text = "No se pudo preparar el cálculo: " + ex.Message;
                return;
            }
            if (_calcJob == null)
            {
                _statusLabel.Text = "Cálculo actualizado";
                return;
            }
            _calcJobVersion = _workbook.Version;
            _statusLabel.Text = "Calculando…";
            _statusLabel.Refresh();
            if (_calcPump == null)
            {
                _calcPump = new Timer();
                _calcPump.Interval = 30;
                _calcPump.Tick += delegate { PumpCalculation(); };
            }
            _calcPump.Start();
        }

        private void PumpCalculation()
        {
            if (_calcJob == null)
            {
                if (_calcPump != null) _calcPump.Stop();
                return;
            }
            if (_closing || IsDisposed || _workbook == null)
            {
                _calcJob = null;
                if (_calcPump != null) _calcPump.Stop();
                return;
            }
            if (_workbook.Version != _calcJobVersion)
            {
                // Hubo ediciones mientras se calculaba: se descarta la tanda y
                // se vuelve a empezar con lo que quede pendiente.
                _calcJob = null;
                if (_calcPump != null) _calcPump.Stop();
                ScheduleCalculationDebounced();
                return;
            }
            bool done;
            try { done = _calcJob.Step(CalculationBatchSize); }
            catch (Exception ex)
            {
                _calcJob = null;
                if (_calcPump != null) _calcPump.Stop();
                _workbook.MarkFullRecalc();
                _statusLabel.Text = "No se pudo completar el cálculo: " + ex.Message;
                return;
            }
            if (!done) return;
            try
            {
                _calcJob.Complete();
            }
            catch (Exception ex)
            {
                _calcJob = null;
                if (_calcPump != null) _calcPump.Stop();
                _workbook.MarkFullRecalc();
                _statusLabel.Text = "No se pudo completar el cálculo: " + ex.Message;
                return;
            }
            _calcJob = null;
            if (_calcPump != null) _calcPump.Stop();
            _grid.Invalidate();
            UpdateSelectionUi();
            UpdateStats();
            UpdateTitle();
            _statusLabel.Text = "Cálculo actualizado";
        }

        private static bool HasFormulas(Workbook wb)
        {
            // Contador mantenido por las ediciones y reparado en cada grafo: evita
            // recorrer un libro grande sin fórmulas en cada pulsación.
            if (!wb.FormulaCountDirty) return wb.FormulaCount > 0;
            long count = 0;
            foreach (Sheet sheet in wb.Sheets)
                foreach (Cell cell in sheet.Cells.Values)
                    if (cell.IsFormula) count++;
            wb.FormulaCount = (int)count;
            wb.FormulaCountDirty = false;
            return count > 0;
        }

        /// <summary>
        /// Agrupa una ráfaga de ediciones en un solo cálculo en segundo plano:
        /// antes se clonaba el libro una vez por pulsación y casi todos los
        /// resultados se descartaban.
        /// </summary>
        private void ScheduleCalculationDebounced()
        {
            if (IsDisposed) return;
            if (_calcTimer == null)
            {
                _calcTimer = new Timer();
                _calcTimer.Interval = 180;
                _calcTimer.Tick += delegate
                {
                    _calcTimer.Stop();
                    ScheduleCalculation();
                };
            }
            _calcTimer.Stop();
            _calcTimer.Start();
        }

        private void UpdateSelectionUi()
        {
            if (_workbook == null || _grid == null) return;
            _syncing = true;
            try
            {
                if (!_nameBox.Focused) _nameBox.Text = _grid.ActiveCellName;
                if (!_formulaBox.Focused && !_grid.IsEditing) SetFormulaText(GetActiveRaw());
                if (!_grid.IsEditing) _statusLabel.Text = "Listo";
            }
            finally { _syncing = false; }
            UpdateStats();
            UpdateRibbonState();
            UpdateQuickState();
        }

        private void UpdateEditState()
        {
            if (_grid.IsEditing)
            {
                _statusLabel.Text = "Editar";
                SetFormulaText(_grid.EditingText);
            }
            else
            {
                _statusLabel.Text = "Listo";
                if (!_formulaBox.Focused) SetFormulaText(GetActiveRaw());
            }
        }

        private string GetActiveRaw()
        {
            if (_workbook == null) return "";
            Cell c = _workbook.ActiveSheet.GetCell(_grid.ActiveRow, _grid.ActiveCol);
            return c == null || c.Raw == null ? "" : Builtins.DisplayFormula(c.Raw);
        }

        private void SetFormulaText(string text)
        {
            _syncing = true;
            try { _formulaBox.Text = text ?? ""; }
            finally { _syncing = false; }
        }

        private void UpdateStats()
        {
            if (_grid == null) return;
            SelectionStats st = _grid.GetSelectionStats();
            if (st.NumericCount > 0)
            {
                string sum = NumberFormatter.FormatNumber(st.Sum, 2, true);
                string avg = NumberFormatter.FormatNumber(st.Average, 2, true);
                _statsLabel.Text = "Suma: " + sum + "     Promedio: " + avg + "     Recuento: " + st.NumericCount.ToString(CultureInfo.InvariantCulture);
            }
            else if (st.NonEmptyCount > 0)
            {
                _statsLabel.Text = "Recuento: " + st.NonEmptyCount.ToString(CultureInfo.InvariantCulture);
            }
            else _statsLabel.Text = "";
        }

        private void UpdateRibbonState()
        {
            if (_ribbon == null || _grid == null) return;
            CellStyle st = _grid.GetActiveStyle();
            _ribbon.SetChecked("bold", st.Bold);
            _ribbon.SetChecked("italic", st.Italic);
            _ribbon.SetChecked("underline", st.Underline);
            _ribbon.SetChecked("alignleft", st.Align == 0);
            _ribbon.SetChecked("aligncenter", st.Align == 1);
            _ribbon.SetChecked("alignright", st.Align == 2);
            _ribbon.SetChecked("currency", st.Format == NumberFormatKind.Currency);
            _ribbon.SetChecked("percent", st.Format == NumberFormatKind.Percent);
            _ribbon.SetChecked("comma", st.Format == NumberFormatKind.Number);
            _ribbon.SetChecked("datefmt", st.Format == NumberFormatKind.Date);
            _ribbon.SetChecked("gridlines", _grid.ShowGridLines);
            _ribbon.SetChecked("showformulas", _grid.ShowFormulas);
            _ribbon.SetFontSizeValue(st.FontSize);
            _ribbon.SetFontNameValue(st.FontName);
            _ribbon.SetQuickState(_undo.CanUndo, _undo.CanRedo);
        }

        private void UpdateQuickState()
        {
            if (_ribbon != null) _ribbon.SetQuickState(_undo.CanUndo, _undo.CanRedo);
        }

        private void UpdateZoomLabel()
        {
            _zoomLabel.Text = ((int)Math.Round(_grid.Zoom * 100)).ToString(CultureInfo.InvariantCulture) + "%";
        }

        private void PushUndo()
        {
            PushUndo(true);
        }

        private void PushUndo(bool fullSnapshot)
        {
            if (_workbook == null) return;
            _undo.Push(_workbook, fullSnapshot);
            UpdateQuickState();
        }

        private void Undo()
        {
            AbortCalculation();
            if (_grid.IsEditing) _grid.CancelEdit();
            GridViewState view = CaptureView();
            Workbook prev = _undo.Undo(_workbook);
            if (prev == null) return;
            _workbook = prev;
            _workbook.Recalculate();
            _dirty = true;
            RestoreView(view);
            _statusLabel.Text = "Deshacer";
        }

        private void Redo()
        {
            AbortCalculation();
            if (_grid.IsEditing) _grid.CancelEdit();
            GridViewState view = CaptureView();
            Workbook next = _undo.Redo(_workbook);
            if (next == null) return;
            _workbook = next;
            _workbook.Recalculate();
            _dirty = true;
            RestoreView(view);
            _statusLabel.Text = "Rehacer";
        }

        private string ValidateFormula(string formula)
        {
            string error;
            if (!FormulaEngine.Validate(formula, out error)) return error;
            return null;
        }

        private void NameBoxKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                int r1, c1, r2, c2;
                if (AddressUtil.TryParseRange(_nameBox.Text, out r1, out c1, out r2, out c2))
                {
                    _grid.SelectRange(r1, c1, r2, c2);
                    _grid.Focus();
                }
                else
                {
                    _nameBox.Text = _grid.ActiveCellName;
                    _nameBox.SelectAll();
                }
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.Escape)
            {
                _nameBox.Text = _grid.ActiveCellName;
                _grid.Focus();
                e.Handled = true;
            }
        }

        private void FormulaBoxKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                ApplyFormulaBar(false);
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.Escape)
            {
                SetFormulaText(GetActiveRaw());
                _grid.Focus();
                e.Handled = true;
            }
        }

        private void FormulaBoxLeave(object sender, EventArgs e)
        {
            if (_formulaBarBusy || _syncing) return;
            if (string.Equals(_formulaBox.Text, GetActiveRaw(), StringComparison.Ordinal)) return;
            ApplyFormulaBar(true);
        }

        private void ApplyFormulaBar(bool fromLeave)
        {
            if (_syncing || _formulaBarBusy) return;
            _formulaBarBusy = true;
            try
            {
                string text = _formulaBox.Text;
                string error;
                if (!_grid.ApplyCellText(text, out error))
                {
                    MessageBox.Show(this, "La fórmula no es válida:\n\n" + error, "Mini Cell",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    BeginInvoke(new MethodInvoker(delegate
                    {
                        _formulaBox.Focus();
                        _formulaBox.SelectAll();
                    }));
                    return;
                }
                _statusLabel.Text = "Listo";
                SetFormulaText(GetActiveRaw());
                if (!fromLeave)
                {
                    _grid.Focus();
                    _grid.MoveActiveCell(1, 0);
                }
            }
            finally
            {
                _formulaBarBusy = false;
            }
        }

        private void NavigateSheet(int delta)
        {
            if (_workbook == null || _workbook.Sheets.Count < 2) return;
            int count = _workbook.Sheets.Count;
            int index = (_workbook.ActiveSheetIndex + delta + count) % count;
            SelectSheet(index);
        }

        private void InsertHyperlinkAtActiveCell()
        {
            if (_workbook == null || _workbook.ActiveSheet == null) return;
            string link = InputDialog.Show(this, "Hipervínculo",
                "Dirección http, https, mailto o referencia interna:", "https://");
            if (string.IsNullOrWhiteSpace(link)) return;
            Cell cell = _workbook.ActiveSheet.GetOrCreate(_grid.ActiveRow, _grid.ActiveCol);
            cell.SetHyperlink(link.Trim());
            cell.SetHyperlinkInternal(link.TrimStart().StartsWith("#", StringComparison.Ordinal) ||
                link.TrimStart().StartsWith("'", StringComparison.Ordinal) ||
                link.IndexOf('!') > 0);
            _dirty = true;
            _grid.Invalidate();
            UpdateTitle();
        }

        private void SelectSheet(int index)
        {
            if (_workbook == null || index < 0 || index >= _workbook.Sheets.Count) return;
            if (_grid.IsEditing) _grid.CommitEdit();
            _workbook.ActiveSheetIndex = index;
            _grid.SetSheet(_workbook.Sheets[index]);
            _tabs.ActiveIndex = index;
            _tabs.RefreshTabs();
            _syncing = true;
            try
            {
                _nameBox.Text = _grid.ActiveCellName;
                SetFormulaText(GetActiveRaw());
            }
            finally { _syncing = false; }
            UpdateStats();
            UpdateRibbonState();
        }

        private void AddSheet()
        {
            if (_grid.IsEditing) _grid.CommitEdit();
            PushUndo();
            Sheet s = _workbook.AddSheet(null);
            _workbook.ActiveSheetIndex = _workbook.Sheets.Count - 1;
            _grid.SetSheet(s);
            _tabs.Workbook = _workbook;
            _tabs.ActiveIndex = _workbook.ActiveSheetIndex;
            _tabs.RefreshTabs();
            _dirty = true;
            UpdateTitle();
            UpdateSelectionUi();
        }

        private void RenameSheet(int index)
        {
            if (_workbook == null || index < 0 || index >= _workbook.Sheets.Count) return;
            Sheet s = _workbook.Sheets[index];
            string name = InputDialog.Show(this, "Cambiar nombre de hoja", "Nuevo nombre:", s.Name);
            if (name == null) return;
            name = name.Trim();
            if (name.Length == 0) return;
            if (name.Length > 31)
            {
                MessageBox.Show(this, "El nombre de la hoja no puede superar los 31 caracteres.", "Mini Cell");
                return;
            }
            foreach (Sheet other in _workbook.Sheets)
            {
                if (other != s && string.Equals(other.Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    MessageBox.Show(this, "Ya existe una hoja con ese nombre.", "Mini Cell");
                    return;
                }
            }
            PushUndo();
            string old = s.Name;
            s.Name = name;
            foreach (Sheet sheet in _workbook.Sheets)
                foreach (Cell cell in sheet.Cells.Values)
                {
                    if (!cell.IsFormula) continue;
                    string f = FormulaEngine.RenameSheetReferences(cell.Formula, old, name);
                    if (!string.Equals(f, cell.Formula, StringComparison.Ordinal))
                    {
                        cell.SetFormula(f);
                        cell.SetRaw(f);
                        cell.ResetAst();
                    }
                }
            _workbook.Recalculate();
            _tabs.RefreshTabs();
            _dirty = true;
            UpdateTitle();
            GridChanged();
        }

        private void DeleteSheet(int index)
        {
            if (_workbook.Sheets.Count <= 1)
            {
                MessageBox.Show(this, "Un libro debe contener al menos una hoja.", "Mini Cell");
                return;
            }
            Sheet s = _workbook.Sheets[index];
            if (MessageBox.Show(this, "¿Eliminar la hoja «" + s.Name + "»?", "Mini Cell",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            AbortCalculation();
            PushUndo();
            _workbook.Sheets.RemoveAt(index);
            if (_workbook.ActiveSheetIndex >= _workbook.Sheets.Count)
                _workbook.ActiveSheetIndex = _workbook.Sheets.Count - 1;
            _grid.SetSheet(_workbook.Sheets[_workbook.ActiveSheetIndex]);
            _tabs.Workbook = _workbook;
            _tabs.ActiveIndex = _workbook.ActiveSheetIndex;
            _tabs.RefreshTabs();
            _dirty = true;
            UpdateTitle();
            UpdateSelectionUi();
        }

        private void InsertFunctionDialog()
        {
            using (FunctionDialog dlg = new FunctionDialog())
            {
                if (dlg.ShowDialog(this) == DialogResult.OK && !string.IsNullOrEmpty(dlg.SelectedFunction))
                    InsertFunctionText("=" + dlg.SelectedFunction + "(");
            }
        }

        private void InsertFunctionText(string prefix)
        {
            if (_grid.IsEditing) _grid.CommitEdit();
            SetFormulaText(prefix);
            _formulaBox.Focus();
            _formulaBox.SelectionStart = _formulaBox.TextLength;
        }

        private void ShowColorPalette(bool fill)
        {
            using (ColorPaletteForm cp = new ColorPaletteForm(fill ? "Color de relleno" : "Color de fuente", fill))
            {
                cp.StartPosition = FormStartPosition.Manual;
                Point p = Cursor.Position;
                Rectangle scr = Screen.FromPoint(p).WorkingArea;
                cp.Location = new Point(Math.Min(p.X, scr.Right - cp.Width - 4), Math.Min(p.Y, scr.Bottom - cp.Height - 4));
                if (cp.ShowDialog(this) == DialogResult.OK && cp.Accepted)
                {
                    Color color = cp.SelectedColor;
                    if (fill) _grid.ApplyStyle(delegate(CellStyle st) { st.SetFillColor(color); });
                    else _grid.ApplyStyle(delegate(CellStyle st) { st.SetFontColor(color.IsEmpty ? Color.Black : color); });
                }
            }
        }

        private void ShowBordersMenu()
        {
            ContextMenuStrip m = UiFactory.CreateMenu();
            if (_grid.Sheet != null && _grid.ValidationAt(_grid.ActiveRow, _grid.ActiveCol) != null)
            {
                m.Items.Add(UiFactory.Item("Elegir de la lista (F4)", delegate { _grid.ShowValidationList(); }));
                m.Items.Add(UiFactory.Separator());
            }
            m.Items.Add(UiFactory.Item("Todos los bordes", delegate { _grid.ApplyStyle(delegate(CellStyle s) { s.SetBorders(BorderFlags.All); }); }));
            m.Items.Add(UiFactory.Item("Borde inferior", delegate { _grid.ApplyStyle(delegate(CellStyle s) { s.SetBorders(BorderFlags.Bottom); }); }));
            m.Items.Add(UiFactory.Item("Borde superior", delegate { _grid.ApplyStyle(delegate(CellStyle s) { s.SetBorders(BorderFlags.Top); }); }));
            m.Items.Add(UiFactory.Separator());
            m.Items.Add(UiFactory.Item("Sin bordes", delegate { _grid.ApplyStyle(delegate(CellStyle s) { s.SetBorders(BorderFlags.None); }); }));
            m.Show(Cursor.Position);
        }

        private void ShowFormatCells()
        {
            using (FormatCellsDialog dlg = new FormatCellsDialog(_grid.GetActiveStyle()))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    CellStyle src = dlg.Result;
                    _grid.ApplyStyle(delegate(CellStyle dst) { CopyStyle(src, dst); });
                }
            }
        }

        private static void CopyStyle(CellStyle src, CellStyle dst)
        {
            dst.SetBold(src.Bold);
            dst.SetItalic(src.Italic);
            dst.SetUnderline(src.Underline);
            dst.SetAlign(src.Align);
            dst.SetFormatValue(src.Format);
            dst.SetDecimalsValue(src.Decimals);
            dst.SetFontColor(src.FontColor);
            dst.SetFillColor(src.FillColor);
            dst.SetBorders(src.Borders);
            dst.SetFontSize(src.FontSize);
            dst.SetFontName(src.FontName);
        }

        private void ShowGridContextMenu()
        {
            ContextMenuStrip m = UiFactory.CreateMenu();
            if (_grid.Sheet != null && _grid.ValidationAt(_grid.ActiveRow, _grid.ActiveCol) != null)
            {
                m.Items.Add(UiFactory.Item("Elegir de la lista (F4)", delegate { _grid.ShowValidationList(); }));
                m.Items.Add(UiFactory.Separator());
            }
            if (_grid.Sheet != null && _grid.Sheet.IsProtected)
            {
                m.Items.Add(UiFactory.Item("Quitar protección de hoja...",
                    delegate { UnprotectSheet(); }));
                m.Items.Add(UiFactory.Separator());
            }
            if (_grid.HasSelectedImage)
            {
                m.Items.Add(UiFactory.Item("Recortar imagen...", delegate { CropSelectedImage(); }));
                m.Items.Add(UiFactory.Item("Eliminar imagen", delegate { _grid.DeleteSelectedImage(); }));
                m.Items.Add(UiFactory.Separator());
            }
            if (_grid.HasSelectedChart)
            {
                m.Items.Add(UiFactory.Item("Editar gráfico...", delegate { EditSelectedChart(); }));
                m.Items.Add(UiFactory.Item("Editar series...", delegate { EditChartSeries(); }));
                m.Items.Add(UiFactory.Item("Eliminar gráfico", delegate { _grid.DeleteSelectedChart(); }));
                m.Items.Add(UiFactory.Separator());
            }
            m.Items.Add(UiFactory.Item("Cortar", delegate { _grid.CopySelection(true); }));
            m.Items.Add(UiFactory.Item("Copiar", delegate { _grid.CopySelection(false); }));
            m.Items.Add(UiFactory.Item("Pegar", delegate { _grid.PasteClipboard(); }));
            m.Items.Add(UiFactory.Separator());
            m.Items.Add(UiFactory.Item("Insertar fila", delegate { _grid.InsertRow(); }));
            m.Items.Add(UiFactory.Item("Insertar columna", delegate { _grid.InsertColumn(); }));
            m.Items.Add(UiFactory.Item("Eliminar fila", delegate { _grid.DeleteRow(); }));
            m.Items.Add(UiFactory.Item("Eliminar columna", delegate { _grid.DeleteColumn(); }));
            m.Items.Add(UiFactory.Separator());
            m.Items.Add(UiFactory.Item("Borrar contenido", delegate { _grid.ClearSelectionContents(); }));
            m.Items.Add(UiFactory.Item("Combinar celdas", delegate { _grid.MergeSelection(); }));
            m.Items.Add(UiFactory.Item("Separar celdas", delegate { _grid.UnmergeSelection(); }));
            m.Items.Add(UiFactory.Item("Formato de celdas...", delegate { ShowFormatCells(); }));
            PivotRange pivot = PivotFormatting.Find(_grid.Sheet, _grid.ActiveRow, _grid.ActiveCol);
            if (pivot != null)
            {
                m.Items.Add(UiFactory.Item(pivot.SortByValue ? "Ordenar por valor (activado)" : "Ordenar por valor",
                    delegate { pivot.SortByValue = !pivot.SortByValue; _dirty = true; RefreshPivot(pivot); }));
                m.Items.Add(UiFactory.Item(pivot.ShowSubtotals ? "Mostrar subtotales (activado)" : "Mostrar subtotales",
                    delegate { pivot.ShowSubtotals = !pivot.ShowSubtotals; _dirty = true; RefreshPivot(pivot); }));
                m.Items.Add(UiFactory.Item("Actualizar tabla dinámica",
                    delegate { RefreshPivot(pivot); }));
                m.Items.Add(UiFactory.Item("Añadir campo calculado...",                     delegate                     {                         using (CalculatedFieldDialog dlg = new CalculatedFieldDialog())                         {                             if (dlg.ShowDialog(this) != DialogResult.OK) return;                             if (string.IsNullOrEmpty(dlg.FieldName) || string.IsNullOrEmpty(dlg.FieldFormula)) return;                             PushUndo();                             pivot.CalculatedFields.Add(new PivotCalculated { Name = dlg.FieldName, Formula = dlg.FieldFormula });                             _dirty = true;                             RefreshPivot(pivot);                         }                     }));
            }
            m.Items.Add(UiFactory.Separator());
            m.Items.Add(UiFactory.Item("Ordenar de A a Z", delegate { _grid.SortSelection(true); }));
            m.Items.Add(UiFactory.Item("Ordenar de Z a A", delegate { _grid.SortSelection(false); }));
            m.Show(Cursor.Position);
        }


        private void ExportPdf()
        {
            if (!_grid.CommitEdit()) return;
            AbortCalculation();
            Sheet[] sheets = new Sheet[_workbook.Sheets.Count];
            for (int i = 0; i < sheets.Length; i++) sheets[i] = _workbook.Sheets[i];
            int active = _workbook.Sheets.IndexOf(_grid.Sheet);
            using (ExportPdfDialog dlg = new ExportPdfDialog(sheets, active,
                _grid.SelectionTop, _grid.SelectionLeft, _grid.SelectionBottom, _grid.SelectionRight))
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                List<Sheet> chosen = new List<Sheet>();
                if (dlg.Scope == ExportPdfDialog.ScopeAll)
                {
                    for (int i = 0; i < sheets.Length; i++) chosen.Add(sheets[i]);
                }
                else if (dlg.Scope == ExportPdfDialog.ScopeSheets)
                {
                    for (int i = 0; i < dlg.SheetIndices.Count; i++)
                    {
                        int index = dlg.SheetIndices[i];
                        if (index >= 0 && index < sheets.Length) chosen.Add(sheets[index]);
                    }
                }
                if (chosen.Count == 0 && _grid.Sheet != null) chosen.Add(_grid.Sheet);
                using (SaveFileDialog save = new SaveFileDialog())
                {
                    save.Filter = "PDF (*.pdf)|*.pdf";
                    save.FileName = "Libro.pdf";
                    if (save.ShowDialog(this) != DialogResult.OK) return;
                    try
                    {
                        int pages = PdfExport.Export(_workbook, chosen, save.FileName, dlg.Options);
                        string note = "";
                        if (PdfExport.LastUnsupportedCharacters > 0) note += " Se sustituyeron " + PdfExport.LastUnsupportedCharacters + " caracteres no latinos.";
                        if (PdfExport.LastSkippedGraphics > 0) note += " Se omitieron " + PdfExport.LastSkippedGraphics + " imágenes o gráficos.";
                        MessageBox.Show(this, "PDF creado con " + pages + " página(s)." + note, "Exportar a PDF",
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(this, "No se pudo crear el PDF: " + ex.Message, "Exportar a PDF",
                            MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                }
            }
        }

        private void UnprotectSheet()
        {
            Sheet sheet = _grid.Sheet;
            if (sheet == null || !sheet.IsProtected) return;
            if (!string.IsNullOrEmpty(sheet.ProtectionPasswordHash))
            {
                string password = InputDialog.ShowPassword(this, "Quitar protección",
                    "Contraseña de la hoja:");
                if (password == null) return;
                if (!sheet.VerifyProtectionPassword(password))
                {
                    MessageBox.Show(this, "Contraseña incorrecta.", "Mini Cell",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }
            sheet.IsProtected = false;
            _statusLabel.Text = "Protección de hoja quitada";
            _grid.Invalidate();
        }

        private void RefreshPivot(PivotRange pivot)
        {
            if (_grid.Sheet == null || pivot == null) return;
            if (_grid.Sheet.IsProtected)
            {
                MessageBox.Show(this, "La hoja está protegida. Quita la protección para actualizar la tabla.",
                    "Mini Cell", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            _grid.BeginExternalEdit();
            if (!PivotEngine.Refresh(_grid.Sheet, pivot))
            {
                MessageBox.Show(this, "No hay datos de caché suficientes para actualizar esta tabla dinámica.",
                    "Mini Cell", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            _grid.Invalidate();
            _statusLabel.Text = "Tabla dinámica actualizada";
        }

        private void ShowFind()
        {
            if (_findDialog == null || _findDialog.IsDisposed)
            {
                _findDialog = new FindDialog();
                _findDialog.SearchHandler = delegate(string text, bool matchCase, bool whole, bool formulas)
                {
                    int r, c;
                    if (_grid.FindNext(text, matchCase, whole, formulas, _grid.ActiveRow, _grid.ActiveCol, out r, out c))
                    {
                        _grid.SelectCell(r, c);
                        _grid.Focus();
                        return true;
                    }
                    return false;
                };
                _findDialog.ReplaceHandler = delegate(string find, string replace, bool matchCase,
                                                      bool whole, bool formulas)
                {
                    return _grid.ReplaceAll(find, replace, matchCase, whole, formulas);
                };
                _findDialog.Show(this);
            }
            else
            {
                _findDialog.Activate();
                _findDialog.FocusSearch();
            }
        }

        private bool _updateCheckStarted;

        private void CheckUpdatesOnStartup()
        {
            if (_updateCheckStarted) return;
            UpdateSettings settings = UpdateService.LoadSettings();
            if (!UpdateService.ShouldCheck(settings)) return;
            _updateCheckStarted = true;
            System.Threading.Tasks.Task.Factory.StartNew(delegate
            {
                UpdateCheckResult result = UpdateService.Check();
                try
                {
                    BeginInvoke(new Action(delegate
                    {
                        if (!result.Succeeded) return;
                        settings.LastCheckUtc = DateTime.UtcNow;
                        UpdateService.SaveSettings(settings);
                        if (result.IsNewer && !string.Equals(result.LatestVersion, settings.SkippedVersion,
                            StringComparison.OrdinalIgnoreCase))
                            ShowUpdates(result);
                    }));
                }
                catch (Exception caught) { Diagnostics.NoteOnce("comprobar actualizaciones", caught); }
            });
        }

        private void ShowUpdates()
        {
            using (UpdateDialog dlg = new UpdateDialog()) dlg.ShowDialog(this);
        }

        private void ShowUpdates(UpdateCheckResult result)
        {
            using (UpdateDialog dlg = new UpdateDialog(result)) dlg.ShowDialog(this);
        }

        private void Execute(string cmd)
        {
            if (cmd == null) return;
            switch (cmd)
            {
                case "get_format":
                case "new": NewBook(true); break;
                case "print": ShowPrintDialog(); break;
                case "insertchart": InsertChart(); break;
                case "insertpivot": InsertPivot(); break;
                case "open":
                    using (OpenFileDialog dlg = new OpenFileDialog())
                    {
                        dlg.Title = "Abrir libro";
                        dlg.Filter = "Libros de Excel (*.xlsx;*.xlsm;*.xls)|*.xlsx;*.xlsm;*.xls|Libros de Excel modernos (*.xlsx;*.xlsm)|*.xlsx;*.xlsm|Libros con macros (*.xlsm)|*.xlsm|Libros de Excel 97-2003 (*.xls)|*.xls|Libros de Mini Cell (*.crb)|*.crb|Libros OpenDocument (*.ods)|*.ods|Archivos CSV (*.csv)|*.csv|Todos los archivos (*.*)|*.*";
                        dlg.RestoreDirectory = true;
                        if (dlg.ShowDialog(this) == DialogResult.OK) OpenPath(dlg.FileName);
                    }
                    break;
                case "exportpdf": ExportPdf(); break;
            case "help": using (HelpDialog hd = new HelpDialog()) hd.ShowDialog(this); break;
                case "update": ShowUpdates(); break;
            case "save": SaveBook(); break;
                case "saveas": SaveBookAs(); break;
                case "savestrict": SaveStrictAs(); break;
                case "saveencrypted": SaveEncryptedAs(); break;
                case "mcpcontrol": ToggleMcpControl(); break;
                case "protectstructure": ProtectStructure(); break;
                case "unprotectstructure": UnprotectStructure(); break;
                case "exportcsv": ExportCsv(); break;
                case "exit": Close(); break;
                case "undo": Undo(); break;
                case "redo": Redo(); break;
                case "copy": _grid.CopySelection(false); break;
                case "cut": _grid.CopySelection(true); break;
                case "paste": _grid.PasteClipboard(); break;
                case "clear": _grid.ClearSelectionContents(); break;
                case "clearformat": _grid.ClearFormatting(); break;
                case "filter": ShowFilter(); break;
                case "validation": ShowValidation(); break;
                case "freeze": _grid.FreezePanesAtActive(); _dirty = true; UpdateTitle(); break;
                case "actions": ShowActions(); break;
                case "unfreeze": _grid.UnfreezePanes(); _dirty = true; UpdateTitle(); break;
                case "fontgrow":
                    _grid.ApplyStyle(delegate(CellStyle st)
                    { st.SetFontSize(Math.Min(72f, st.FontSize + 1f)); });
                    break;
                case "fontshrink":
                    _grid.ApplyStyle(delegate(CellStyle st)
                    { st.SetFontSize(Math.Max(6f, st.FontSize - 1f)); });
                    break;
                case "bold":
                    {
                        bool value = !_grid.GetActiveStyle().Bold;
                        _grid.ApplyStyle(delegate(CellStyle st) { st.SetBold(value); });
                        break;
                    }
                case "italic":
                    {
                        bool value = !_grid.GetActiveStyle().Italic;
                        _grid.ApplyStyle(delegate(CellStyle st) { st.SetItalic(value); });
                        break;
                    }
                case "underline":
                    {
                        bool value = !_grid.GetActiveStyle().Underline;
                        _grid.ApplyStyle(delegate(CellStyle st) { st.SetUnderline(value); });
                        break;
                    }
                case "alignleft": _grid.ApplyStyle(delegate(CellStyle st) { st.SetAlign(0); }); break;
                case "aligncenter": _grid.ApplyStyle(delegate(CellStyle st) { st.SetAlign(1); }); break;
                case "alignright": _grid.ApplyStyle(delegate(CellStyle st) { st.SetAlign(2); }); break;
                case "currency":
                    _grid.ApplyStyle(delegate(CellStyle st)
                    {
                        int decimals = st.Format == NumberFormatKind.General ? 0 : st.Decimals;
                        st.SetAccounting(decimals);
                    });
                    break;
                case "percent":
                    _grid.ApplyStyle(delegate(CellStyle st) { st.SetFormat(NumberFormatKind.Percent); st.SetDecimalsValue(0); });
                    break;
                case "comma":
                    _grid.ApplyStyle(delegate(CellStyle st) { st.SetFormat(NumberFormatKind.Number); st.SetDecimalsValue(2); });
                    break;
                case "datefmt":
                    _grid.ApplyStyle(delegate(CellStyle st) { st.SetFormat(NumberFormatKind.Date); });
                    break;
                case "incdec":
                    _grid.ApplyStyle(delegate(CellStyle st) { st.SetDecimals(st.Decimals + 1); });
                    break;
                case "decdec":
                    _grid.ApplyStyle(delegate(CellStyle st) { st.SetDecimals(st.Decimals - 1); });
                    break;
                case "fontcolor": ShowColorPalette(false); break;
                case "fillcolor": ShowColorPalette(true); break;
                case "borders": ShowBordersMenu(); break;
                case "formatcells": ShowFormatCells(); break;
                case "mergecells": _grid.MergeSelection(); break;
                case "unmergecells": _grid.UnmergeSelection(); break;
                case "autosum": _grid.AutoSum(); break;
                case "sortasc": _grid.SortSelection(true); break;
                case "sortdesc": _grid.SortSelection(false); break;
                case "sortmulti": SortMultiLevelsTool(); break;
                case "removedup": RemoveDuplicatesTool(); break;
                case "textcolumns": TextToColumnsTool(); break;
                case "condformat": ConditionalFormatTool(); break;
                case "hiderows": HideRowsTool(true); break;
                case "showrows": HideRowsTool(false); break;
                case "hidecols": HideColsTool(true); break;
                case "showcols": HideColsTool(false); break;
                case "insertimage": InsertImageTool(); break;
                case "formatpainter":
                    _grid.StartFormatPainter();
                    _statusLabel.Text = "Copiar formato: elige el destino";
                    break;
                case "pastvalues": _grid.PasteSpecial(true, false); break;
                case "pastformats": _grid.PasteSpecial(false, true); break;
                case "insertrow": _grid.InsertRow(); break;
                case "insertcol": _grid.InsertColumn(); break;
                case "deleterow": _grid.DeleteRow(); break;
                case "deletecol": _grid.DeleteColumn(); break;
                case "find": ShowFind(); break;
                case "insertfunction": InsertFunctionDialog(); break;
                case "fnSUM": InsertFunctionText("=SUMA("); break;
                case "fnAVERAGE": InsertFunctionText("=PROMEDIO("); break;
                case "fnIF": InsertFunctionText("=SI("); break;
                case "fnMIN": InsertFunctionText("=MIN("); break;
                case "fnMAX": InsertFunctionText("=MAX("); break;
                case "fnCOUNT": InsertFunctionText("=CONTAR("); break;
                case "recalc":
                    AbortCalculation();
                    _workbook.Recalculate();
                    _grid.Invalidate();
                    _statusLabel.Text = "Fórmulas recalculadas";
                    UpdateStats();
                    break;
                case "showformulas":
                    _grid.ShowFormulas = !_grid.ShowFormulas;
                    _grid.Invalidate();
                    UpdateRibbonState();
                    break;
                case "gridlines":
                    _grid.ShowGridLines = !_grid.ShowGridLines;
                    _grid.Invalidate();
                    UpdateRibbonState();
                    break;
                case "zoomin": _grid.SetZoom(_grid.Zoom + 0.1f); break;
                case "zoomout": _grid.SetZoom(_grid.Zoom - 0.1f); break;
                case "zoom100": _grid.SetZoom(1f); break;
                case "newsheet": AddSheet(); break;
                case "renamesheet": RenameSheet(_workbook.ActiveSheetIndex); break;
                case "deletesheet": DeleteSheet(_workbook.ActiveSheetIndex); break;
            }
        }

        private void ShowPasteSpecialMenu()
        {
            ContextMenuStrip menu = UiFactory.CreateMenu();
            menu.Items.Add(UiFactory.Item("Solo valores", delegate { _grid.PasteSpecial(true, false); }));
            menu.Items.Add(UiFactory.Item("Solo formatos", delegate { _grid.PasteSpecial(false, true); }));
            menu.Show(Cursor.Position);
        }

        private void ApplyShortcutNumberFormat(int kind)
        {
            _grid.ApplyStyle(delegate(CellStyle st)
            {
                switch (kind)
                {
                    case 1: st.SetFormat(NumberFormatKind.Number); st.SetDecimalsValue(2); break;
                    case 2: st.SetFormat(NumberFormatKind.Time); break;
                    case 3: st.SetFormat(NumberFormatKind.Date); break;
                    case 4: st.SetFormat(NumberFormatKind.Currency); st.SetDecimalsValue(2); break;
                    case 5: st.SetFormat(NumberFormatKind.Percent); st.SetDecimalsValue(0); break;
                    case 6: st.SetFormat(NumberFormatKind.Custom); st.SetCustomFormat("0.00E+00"); break;
                    default: st.SetFormat(NumberFormatKind.General); break;
                }
            });
        }

        private void ApplyShortcutBorders(bool all)
        {
            _grid.ApplyStyle(delegate(CellStyle st)
            {
                st.SetBorders(all ? BorderFlags.All : BorderFlags.None);
            });
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            Keys key = keyData & Keys.KeyCode;
            bool ctrl = (keyData & Keys.Control) != 0;
            bool shift = (keyData & Keys.Shift) != 0;
            bool alt = (keyData & Keys.Alt) != 0;
            bool textEditing = _formulaBox.Focused || _nameBox.Focused || _grid.IsEditing;

            if (ctrl && alt && key == Keys.P)
            {
                Execute("exportpdf");
                return true;
            }
            if (ctrl && alt && key == Keys.V)
            {
                ShowPasteSpecialMenu();
                return true;
            }
            if (ctrl && !alt && !shift && key == Keys.Oemtilde)
            {
                Execute("showformulas");
                return true;
            }
            if (ctrl && !alt && key == Keys.OemQuotes)
            {
                _grid.CopyFromAbove(shift);
                return true;
            }
            if (ctrl && alt && (key == Keys.OemMinus || key == Keys.Subtract))
            {
                _grid.DeleteRow();
                return true;
            }
            if (shift && key == Keys.F11 && !textEditing)
            {
                AddSheet();
                return true;
            }
            if (key == Keys.F11 && !textEditing)
            {
                InsertChart();
                return true;
            }
            if (alt && key == Keys.F1)
            {
                InsertChart();
                return true;
            }
            if (ctrl && key == Keys.W && !textEditing)
            {
                Close();
                return true;
            }
            if (ctrl && (key == Keys.F9) && (alt || shift))
            {
                Execute("recalc");
                return true;
            }
            if (alt && (key == Keys.Oemplus || key == Keys.Add))
            {
                Execute("autosum");
                return true;
            }
            if (key == Keys.F9)
            {
                Execute("recalc");
                return true;
            }
            if (key == Keys.F5 && !textEditing)
            {
                _nameBox.Focus();
                _nameBox.SelectAll();
                return true;
            }
            if (key == Keys.Delete && _grid.HasSelectedImage)
            {
                _grid.DeleteSelectedImage();
                return true;
            }
            if (key == Keys.Delete && _grid.HasSelectedChart)
            {
                _grid.DeleteSelectedChart();
                return true;
            }
            if (textEditing)
            {
                if (ctrl && key == Keys.S)
                {
                    SaveBook();
                    return true;
                }
                return base.ProcessCmdKey(ref msg, keyData);
            }
            if (ctrl && !alt)
            {
                switch (key)
                {
                    case Keys.N: NewBook(true); return true;
                    case Keys.O: Execute("open"); return true;
                    case Keys.S:
                        if (shift) SaveBookAs(); else SaveBook();
                        return true;
                    case Keys.Z:
                        if (shift) Redo(); else Undo();
                        return true;
                    case Keys.Y: Redo(); return true;
                    case Keys.PageUp:
                        NavigateSheet(-1);
                        return true;
                    case Keys.PageDown:
                        NavigateSheet(1);
                        return true;
                    case Keys.L:
                        if (shift) { _grid.ToggleAutoFilter(); return true; }
                        break;
                    case Keys.K:
                        InsertHyperlinkAtActiveCell();
                        return true;
                    case Keys.Oemplus:
                    case Keys.Add:
                        if (shift) { _grid.InsertRow(); return true; }
                        break;
                    case Keys.OemMinus:
                    case Keys.Subtract:
                        if (shift) { ApplyShortcutBorders(false); return true; }
                        break;
                    case Keys.OemPeriod:
                        if (shift) { Execute("fontgrow"); return true; }
                        break;
                    case Keys.Oemcomma:
                        if (shift) { Execute("fontshrink"); return true; }
                        break;
                    case Keys.Oemtilde:
                        if (shift) { ApplyShortcutNumberFormat(0); return true; }
                        break;
                    case Keys.B: Execute("bold"); return true;
                    case Keys.I: Execute("italic"); return true;
                    case Keys.U: Execute("underline"); return true;
                    case Keys.P:
                        if (shift) { ShowFormatCells(); return true; }
                        ShowPrintDialog(); return true;
                    case Keys.C: Execute("copy"); return true;
                    case Keys.X: Execute("cut"); return true;
                    case Keys.V: Execute("paste"); return true;
                    case Keys.F:
                        if (shift) { ShowFormatCells(); return true; }
                        ShowFind(); return true;
                    case Keys.H: ShowFind(); return true;
                    case Keys.G:
                        _nameBox.Focus();
                        _nameBox.SelectAll();
                        return true;
                    case Keys.D1:
                        if (shift) { ApplyShortcutNumberFormat(1); return true; }
                        ShowFormatCells();
                        return true;
                    case Keys.D2:
                        if (shift) { ApplyShortcutNumberFormat(2); return true; }
                        break;
                    case Keys.D3:
                        if (shift) { ApplyShortcutNumberFormat(3); return true; }
                        break;
                    case Keys.D4:
                        if (shift) { ApplyShortcutNumberFormat(4); return true; }
                        break;
                    case Keys.D5:
                        if (shift) { ApplyShortcutNumberFormat(5); return true; }
                        break;
                    case Keys.D6:
                        if (shift) { ApplyShortcutNumberFormat(6); return true; }
                        break;
                    case Keys.D7:
                        if (shift) { ApplyShortcutBorders(true); return true; }
                        break;
                    case Keys.D8:
                        if (shift) { _grid.SelectCurrentRegion(); return true; }
                        break;
                }
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }
    }
}

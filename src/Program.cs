using System;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace MiniCell
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
#if DEBUG
            if (BenchLarge.TryRun(args)) return;
#endif
            if (args != null)
            {
                foreach (string arg in args)
                    if (string.Equals(arg, "--mcp", StringComparison.OrdinalIgnoreCase))
                    {
                        Environment.ExitCode = McpBridge.Run();
                        return;
                    }
            }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Loc.Initialize();
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += delegate(object sender, ThreadExceptionEventArgs e)
            {
                ReportError(e.Exception);
            };
            AppDomain.CurrentDomain.UnhandledException += delegate(object sender, UnhandledExceptionEventArgs e)
            {
                ReportError(e.ExceptionObject as Exception);
            };

            string path = null;
            if (args != null)
            {
                foreach (string arg in args)
                {
                    if (!string.IsNullOrEmpty(arg) && !arg.StartsWith("-", StringComparison.Ordinal) && File.Exists(arg))
                    {
                        path = arg;
                        break;
                    }
                }
            }
            try
            {
                MainForm form = new MainForm(path);
                bool control = false;
                if (args != null)
                    foreach (string arg in args)
                        if (string.Equals(arg, "--control", StringComparison.OrdinalIgnoreCase)) control = true;
                if (control) form.Shown += delegate { form.EnableControl(); };
                Application.Run(form);
            }
            catch (Exception ex)
            {
                ReportError(ex);
            }
        }

        private static void ReportError(Exception ex)
        {
            if (ex == null) return;
            string logPath = null;
            try
            {
                string logDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "MiniCell", "Logs");
                Directory.CreateDirectory(logDir);
                logPath = Path.Combine(logDir, "error.log");
                FileInfo logInfo = new FileInfo(logPath);
                if (logInfo.Exists && logInfo.Length > 1024 * 1024)
                {
                    string old = logPath + ".old";
                    try { if (File.Exists(old)) File.Delete(old); File.Move(logPath, old); }
                    catch (Exception caught) { Diagnostics.NoteOnce("inicio tolerado", caught); }
                }
                File.AppendAllText(logPath,
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  v" + typeof(Program).Assembly.GetName().Version + "  " +
                    Environment.OSVersion.VersionString + "  " + ex + Environment.NewLine);
            }
            catch
            {
                try
                {
                    logPath = Path.Combine(Path.GetTempPath(), "MiniCell-error.log");
                    File.AppendAllText(logPath,
                        DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + ex + Environment.NewLine);
                }
                catch (Exception caught) { Diagnostics.NoteOnce("inicio tolerado", caught); }
            }
            string detail = ex.Message;
            if (logPath != null) detail += "\n\nDetalle en:\n" + logPath;
            MessageBox.Show("Ocurrió un error inesperado:\n\n" + detail,
                "Mini Cell", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}

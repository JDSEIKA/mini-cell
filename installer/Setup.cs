using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using Microsoft.Win32;

namespace MiniCellSetup
{
    internal static class Program
    {
        private const string AppName = "Mini Cell";

        [STAThread]
        private static void Main(string[] args)
        {
            try { File.WriteAllText(Path.Combine(Path.GetTempPath(), "setup-args.log"), string.Join("|", args)); } catch { }
            bool silent = false, uninstall = false;
            string target = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Programs", "MiniCell");
            for (int i = 0; i < args.Length; i++)
            {
                if (string.Equals(args[i], "/S", StringComparison.OrdinalIgnoreCase)) silent = true;
                else if (string.Equals(args[i], "--uninstall", StringComparison.OrdinalIgnoreCase)) uninstall = true;
                else if (args[i].StartsWith("/DIR=", StringComparison.OrdinalIgnoreCase)) target = args[i].Substring(5).Trim('"');
            }
            if (uninstall) { Uninstall(target, silent); return; }
            if (silent)
            {
                try { Install(target, false, false); }
                catch (Exception ex)
                {
                    Environment.ExitCode = 1;
                    try { File.WriteAllText(Path.Combine(Path.GetTempPath(), "miniinstall.log"), ex.ToString()); } catch { }
                }
                return;
            }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new SetupForm(target));
        }

        internal static void Install(string target, bool desktop, bool launch)
        {
            Directory.CreateDirectory(target);
            string exe = Path.Combine(target, "MiniCell.exe");
            File.WriteAllBytes(exe, ReadPayload());
            try { File.WriteAllBytes(Path.Combine(target, "LICENSE.txt"), ReadResource("LICENSE.txt")); } catch (Exception) { }
            try { File.WriteAllBytes(Path.Combine(target, "MiniCell.exe.config"), ReadResource("MiniCell.exe.config")); } catch (Exception) { }
            string uninstaller = Path.Combine(target, "Uninstall.exe");
            File.Copy(Application.ExecutablePath, uninstaller, true);

            CreateShortcut(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Mini Cell.lnk"), exe, target);
            if (desktop)
                CreateShortcut(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Mini Cell.lnk"), exe, target);

            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Uninstall\MiniCell"))
            {
                key.SetValue("DisplayName", AppName);
                key.SetValue("DisplayVersion", Version());
                key.SetValue("Publisher", "JDSEIKA");
                key.SetValue("InstallLocation", target);
                key.SetValue("DisplayIcon", exe);
                key.SetValue("UninstallString", "\"" + uninstaller + "\" --uninstall");
                key.SetValue("URLInfoAbout", "https://github.com/JDSEIKA/mini-cell");
                key.SetValue("InstallDate", DateTime.Now.ToString("yyyyMMdd"));
                long size = 0;
                try { foreach (string file in Directory.GetFiles(target)) size += new FileInfo(file).Length; } catch (Exception) { }
                key.SetValue("EstimatedSize", (int)Math.Max(1, size / 1024), RegistryValueKind.DWord);
                key.SetValue("NoModify", 1, RegistryValueKind.DWord);
                key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
            }
            if (launch) Process.Start(exe);
        }

        private static void Uninstall(string target, bool silent)
        {
            try
            {
                string shortcuts = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Mini Cell.lnk");
                string desktop = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Mini Cell.lnk");
                try { if (File.Exists(shortcuts)) File.Delete(shortcuts); } catch (Exception) { }
                try { if (File.Exists(desktop)) File.Delete(desktop); } catch (Exception) { }
                try { Registry.CurrentUser.DeleteSubKeyTree(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\MiniCell", false); } catch (Exception) { }

                string programsRoot = Path.GetFullPath(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs")).TrimEnd(Path.DirectorySeparatorChar);
                string fullTarget = Path.GetFullPath(target).TrimEnd(Path.DirectorySeparatorChar);
                bool insidePrograms = fullTarget.StartsWith(programsRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
                if (string.Equals(fullTarget, programsRoot, StringComparison.OrdinalIgnoreCase) || !insidePrograms)
                {
                    if (!silent) MessageBox.Show("La carpeta de instalación no está en Programs; no se borrará.", AppName, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                foreach (string file in Directory.GetFiles(fullTarget))
                    try { File.Delete(file); } catch (Exception) { }
                try { Directory.Delete(fullTarget, true); } catch (Exception) { }
                if (!silent) MessageBox.Show("Mini Cell se ha desinstalado.", AppName, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                if (!silent) MessageBox.Show("No se pudo desinstalar: " + ex.Message, AppName, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                else Environment.ExitCode = 1;
            }
        }

        private static byte[] ReadResource(string name)
        {
            using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
            {
                if (stream == null) throw new InvalidOperationException("Falta el recurso " + name + ".");
                using (MemoryStream memory = new MemoryStream())
                {
                    stream.CopyTo(memory);
                    return memory.ToArray();
                }
            }
        }

        private static byte[] ReadPayload() { return ReadResource("MiniCellPayload.exe"); }

        private static string Version()
        {
            try
            {
                AssemblyName name = Assembly.GetExecutingAssembly().GetName();
                return name.Version == null ? "0.0.0.0" : name.Version.ToString();
            }
            catch { return "0.0.0.0"; }
        }

        private static void CreateShortcut(string path, string target, string working)
        {
            Type type = Type.GetTypeFromProgID("WScript.Shell");
            if (type == null) return;
            object shell = Activator.CreateInstance(type);
            object shortcut = type.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { path });
            Type shortcutType = shortcut.GetType();
            shortcutType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, shortcut, new object[] { target });
            shortcutType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, shortcut, new object[] { working });
            shortcutType.InvokeMember("IconLocation", BindingFlags.SetProperty, null, shortcut, new object[] { target + ",0" });
            shortcutType.InvokeMember("Description", BindingFlags.SetProperty, null, shortcut, new object[] { AppName });
            shortcutType.InvokeMember("Save", BindingFlags.InvokeMethod, null, shortcut, null);
        }
    }

    internal sealed class SetupForm : Form
    {
        private readonly string _target;
        private readonly CheckBox _desktop;
        private readonly CheckBox _launch;
        private readonly Label _status;

        public SetupForm(string target)
        {
            _target = target;
            Text = "Instalar Mini Cell";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(460, 230);
            Font = new Font("Segoe UI", 9f);

            Label title = new Label();
            title.Text = "Mini Cell";
            title.Font = new Font("Segoe UI", 16f, FontStyle.Bold);
            title.SetBounds(20, 16, 300, 30);
            Controls.Add(title);

            Label subtitle = new Label();
            subtitle.Text = "Instalación por usuario, sin administrador.";
            subtitle.SetBounds(22, 50, 400, 20);
            Controls.Add(subtitle);

            Label folder = new Label();
            folder.Text = "Carpeta: " + target;
            folder.SetBounds(22, 78, 420, 20);
            folder.AutoEllipsis = true;
            Controls.Add(folder);

            _desktop = new CheckBox();
            _desktop.Text = "Crear acceso directo en el escritorio";
            _desktop.SetBounds(22, 104, 300, 22);
            Controls.Add(_desktop);

            _launch = new CheckBox();
            _launch.Text = "Abrir Mini Cell al terminar";
            _launch.SetBounds(22, 128, 300, 22);
            _launch.Checked = true;
            Controls.Add(_launch);

            _status = new Label();
            _status.SetBounds(22, 154, 420, 20);
            _status.ForeColor = Color.FromArgb(90, 90, 90);
            Controls.Add(_status);

            Button install = new Button();
            install.Text = "Instalar";
            install.SetBounds(250, 186, 90, 30);
            install.Click += delegate
            {
                try
                {
                    _status.Text = "Instalando…";
                    Program.Install(_target, _desktop.Checked, _launch.Checked);
                    Close();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, "No se pudo instalar: " + ex.Message, "Mini Cell",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    _status.Text = "Error.";
                }
            };
            Controls.Add(install);

            Button cancel = new Button();
            cancel.Text = "Cancelar";
            cancel.SetBounds(348, 186, 90, 30);
            cancel.DialogResult = DialogResult.Cancel;
            Controls.Add(cancel);
            AcceptButton = install;
            CancelButton = cancel;

            if (File.Exists(Path.Combine(target, "MiniCell.exe")))
                _status.Text = "Ya hay una instalación en esta carpeta; se actualizará.";
        }
    }
}

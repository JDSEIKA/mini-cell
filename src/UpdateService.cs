using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace MiniCell
{
    /// <summary>Resultado de una comprobacion de la ultima version publicada.</summary>
    public sealed class UpdateCheckResult
    {
        public string CurrentVersion;
        public string LatestVersion;
        public string ReleaseUrl;
        public string PublishedAt;
        public string Error;
        public bool IsNewer;
        public bool Succeeded { get { return string.IsNullOrEmpty(Error) && !string.IsNullOrEmpty(LatestVersion); } }
    }

    /// <summary>Preferencias de la comprobacion automatica.</summary>
    public sealed class UpdateSettings
    {
        public int IntervalDays = 7;
        public bool AutoCheck = false;
        public DateTime LastCheckUtc = DateTime.MinValue;
        public string SkippedVersion;

        public static string FilePath
        {
            get
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "MiniCell", "update.json");
            }
        }
    }

    /// <summary>Comprueba GitHub Releases sin descargar ni ejecutar nada.</summary>
    public static class UpdateService
    {
        private const string ApiUrl = "https://api.github.com/repos/JDSEIKA/mini-cell/releases/latest";
        private const string ApiFallback = "https://api.github.com/repos/JDSEIKA/mini-cell/releases?per_page=1";

        public static string CurrentVersion
        {
            get
            {
                try { return Assembly.GetExecutingAssembly().GetName().Version.ToString(); }
                catch { return "0.0.0.0"; }
            }
        }

        public static string CurrentDisplayVersion
        {
            get
            {
                Version v;
                return Version.TryParse(CurrentVersion, out v) ? v.ToString(3) : CurrentVersion;
            }
        }

        public static UpdateCheckResult Check()
        {
            UpdateCheckResult result = new UpdateCheckResult { CurrentVersion = CurrentDisplayVersion };
            try
            {
                string json = Fetch(ApiUrl);
                if (json == null)
                {
                    json = Fetch(ApiFallback);
                    if (json != null)
                    {
                        Match first = Regex.Match(json, "\"tag_name\"\\s*:\\s*\"([^\"]+)\"");
                        if (first.Success) json = "{\"tag_name\":\"" + first.Groups[1].Value + "\",\"html_url\":\"" + ReleaseUrlFrom(json) + "\"}";
                    }
                }
                if (json == null) { result.Error = Loc.T("No se pudo contactar con GitHub."); return result; }
                Match tag = Regex.Match(json, "\"tag_name\"\\s*:\\s*\"([^\"]+)\"");
                Match url = Regex.Match(json, "\"html_url\"\\s*:\\s*\"([^\"]+)\"");
                Match published = Regex.Match(json, "\"published_at\"\\s*:\\s*\"([^\"]+)\"");
                if (!tag.Success) { result.Error = Loc.T("La respuesta de GitHub no contiene una versión."); return result; }
                result.LatestVersion = Normalize(tag.Groups[1].Value);
                result.ReleaseUrl = url.Success ? url.Groups[1].Value.Replace("\\/", "/") : "https://github.com/JDSEIKA/mini-cell/releases";
                if (published.Success) result.PublishedAt = published.Groups[1].Value;
                result.IsNewer = IsNewer(result.LatestVersion, result.CurrentVersion);
                return result;
            }
            catch (Exception ex)
            {
                result.Error = ex is WebException ? Loc.T("No se pudo contactar con GitHub.") : ex.Message;
                return result;
            }
        }

        public static string Normalize(string tag)
        {
            if (string.IsNullOrEmpty(tag)) return "";
            string value = tag.Trim();
            if (value.StartsWith("v", StringComparison.OrdinalIgnoreCase)) value = value.Substring(1);
            int dash = value.IndexOf('-');
            if (dash >= 0) value = value.Substring(0, dash);
            return value;
        }

        public static bool IsNewer(string latest, string current)
        {
            Version a, b;
            if (!Version.TryParse(Normalize(latest), out a) || !Version.TryParse(Normalize(current), out b)) return false;
            return a > b;
        }

        public static bool ShouldCheck(UpdateSettings settings)
        {
            if (settings == null || !settings.AutoCheck || settings.IntervalDays <= 0) return false;
            if (settings.LastCheckUtc == DateTime.MinValue) return true;
            return DateTime.UtcNow - settings.LastCheckUtc >= TimeSpan.FromDays(settings.IntervalDays);
        }

        public static UpdateSettings LoadSettings()
        {
            UpdateSettings settings = new UpdateSettings();
            try
            {
                if (!File.Exists(UpdateSettings.FilePath)) return settings;
                string text = File.ReadAllText(UpdateSettings.FilePath);
                Match interval = Regex.Match(text, "\"intervalDays\"\\s*:\\s*([0-9]+)");
                if (interval.Success && int.TryParse(interval.Groups[1].Value, out settings.IntervalDays))
                    settings.IntervalDays = Math.Max(0, Math.Min(365, settings.IntervalDays));
                Match last = Regex.Match(text, "\"lastCheckUtc\"\\s*:\\s*\"([^\"]*)\"");
                DateTime parsed;
                if (last.Success && DateTime.TryParse(last.Groups[1].Value, CultureInfo.InvariantCulture,
                    DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out parsed)) settings.LastCheckUtc = parsed;
                Match skipped = Regex.Match(text, "\"skippedVersion\"\\s*:\\s*\"([^\"]*)\"");
                if (skipped.Success) settings.SkippedVersion = skipped.Groups[1].Value;
            }
            catch (Exception caught) { Diagnostics.NoteOnce("preferencias de actualización", caught); }
            return settings;
        }

        public static void SaveSettings(UpdateSettings settings)
        {
            if (settings == null) return;
            try
            {
                string dir = Path.GetDirectoryName(UpdateSettings.FilePath);
                Directory.CreateDirectory(dir);
                string json = "{\"intervalDays\":" + settings.IntervalDays.ToString(CultureInfo.InvariantCulture) +
                    ",\"lastCheckUtc\":\"" + settings.LastCheckUtc.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture) +
                    "\",\"skippedVersion\":\"" + Escape(settings.SkippedVersion) + "\"}";
                File.WriteAllText(UpdateSettings.FilePath, json, new UTF8Encoding(false));
            }
            catch (Exception caught) { Diagnostics.NoteOnce("preferencias de actualización", caught); }
        }

        private static string Fetch(string url)
        {
            ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url);
            request.UserAgent = "MiniCell/" + CurrentDisplayVersion;
            request.Accept = "application/vnd.github+json";
            request.Timeout = 10000;
            request.ReadWriteTimeout = 10000;
            using (WebResponse response = request.GetResponse())
            using (StreamReader reader = new StreamReader(response.GetResponseStream(), Encoding.UTF8))
                return reader.ReadToEnd();
        }

        private static string ReleaseUrlFrom(string json)
        {
            Match url = Regex.Match(json, "\"html_url\"\\s*:\\s*\"([^\"]+)\"");
            return url.Success ? url.Groups[1].Value.Replace("\\/", "/") : "https://github.com/JDSEIKA/mini-cell/releases";
        }

        private static string Escape(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            return text.Replace("\\", "\\\\").Replace("\"", "\\\"");
        }

        internal static bool IsAllowedReleaseUrl(string url, out Uri uri)
        {
            uri = null;
            if (!Uri.TryCreate(url, UriKind.Absolute, out uri)) return false;
            if (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp) return false;
            return string.Equals(uri.Host, "github.com", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(uri.Host, "www.github.com", StringComparison.OrdinalIgnoreCase);
        }
    }

    /// <summary>Dialogo de version y comprobacion manual.</summary>

    public sealed class UpdateDialog : Form
    {
        private readonly Label _current;
        private readonly Label _latest;
        private readonly Label _status;
        private readonly LinkLabel _link;
        private readonly CheckBox _auto;
        private readonly ComboBox _interval;
        private readonly Button _check;
        private UpdateCheckResult _result;

        public UpdateDialog() : this(null) { }

        public UpdateDialog(UpdateCheckResult initial)
        {
            Text = "Actualizaciones de Mini Cell";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new System.Drawing.Size(480, 245);
            Font = new System.Drawing.Font("Segoe UI", 9f);

            Label title = new Label();
            title.Text = "Mini Cell";
            title.Font = new System.Drawing.Font("Segoe UI", 14f, System.Drawing.FontStyle.Bold);
            title.SetBounds(16, 12, 440, 28);
            Controls.Add(title);

            _current = new Label();
            _current.SetBounds(16, 48, 440, 20);
            Controls.Add(_current);

            _latest = new Label();
            _latest.SetBounds(16, 72, 440, 20);
            Controls.Add(_latest);

            _status = new Label();
            _status.SetBounds(16, 100, 440, 34);
            Controls.Add(_status);

            _link = new LinkLabel();
            _link.Text = "Abrir página de descarga";
            _link.SetBounds(16, 140, 200, 20);
            _link.Enabled = false;
            _link.LinkArea = new LinkArea(0, _link.Text.Length);
            _link.LinkClicked += delegate { OpenRelease(); };
            Controls.Add(_link);

            _auto = new CheckBox();
            _auto.Text = "Buscar actualizaciones automáticamente";
            _auto.SetBounds(16, 170, 250, 22);
            Controls.Add(_auto);

            _interval = new ComboBox();
            _interval.DropDownStyle = ComboBoxStyle.DropDownList;
            _interval.Items.AddRange(new object[] { "Nunca", "Cada día", "Cada 7 días", "Cada 30 días" });
            _interval.SetBounds(270, 168, 110, 22);
            Controls.Add(_interval);

            _check = new Button();
            _check.Text = "Buscar ahora";
            _check.SetBounds(238, 205, 100, 28);
            _check.Click += delegate { CheckNow(); };
            Controls.Add(_check);

            Button close = new Button();
            close.Text = "Cerrar";
            close.SetBounds(346, 205, 100, 28);
            close.DialogResult = DialogResult.OK;
            Controls.Add(close);
            AcceptButton = _check;
            CancelButton = close;

            UpdateSettings settings = UpdateService.LoadSettings();
            _auto.Checked = settings.AutoCheck;
            _interval.SelectedIndex = settings.IntervalDays == 1 ? 1 : settings.IntervalDays == 30 ? 3 : 2;
            _current.Text = Loc.T("Versión instalada:") + " " + UpdateService.CurrentDisplayVersion;
            _latest.Text = Loc.T("Última versión: sin comprobar");
            _status.Text = Loc.T("Puedes comprobar manualmente o activar la búsqueda periódica.");
            if (initial != null) ShowResult(initial);
            Loc.Apply(this);
            _link.LinkArea = new LinkArea(0, _link.Text.Length);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            UpdateSettings settings = UpdateService.LoadSettings();
            settings.AutoCheck = _auto.Checked;
            settings.IntervalDays = _auto.Checked ? (_interval.SelectedIndex == 1 ? 1 : _interval.SelectedIndex == 3 ? 30 : 7) : 0;
            UpdateService.SaveSettings(settings);
            base.OnFormClosed(e);
        }

        private void CheckNow()
        {
            _check.Enabled = false;
            _status.Text = Loc.T("Comprobando…");
            Cursor = Cursors.WaitCursor;
            System.Threading.Tasks.Task.Factory.StartNew(delegate
            {
                UpdateCheckResult result = UpdateService.Check();
                try
                {
                    BeginInvoke(new Action(delegate
                    {
                        Cursor = Cursors.Default;
                        _check.Enabled = true;
                        ShowResult(result);
                        UpdateSettings settings = UpdateService.LoadSettings();
                        settings.LastCheckUtc = DateTime.UtcNow;
                        UpdateService.SaveSettings(settings);
                    }));
                }
                catch (Exception caught) { Diagnostics.NoteOnce("abrir actualización", caught); }
            });
        }

        private void ShowResult(UpdateCheckResult result)
        {
            _result = result;
            if (result == null) return;
            _latest.Text = Loc.T("Última versión:") + " " + (string.IsNullOrEmpty(result.LatestVersion) ? Loc.T("no disponible") : result.LatestVersion);
            if (!result.Succeeded)
            {
                _status.Text = result.Error ?? Loc.T("No se pudo comprobar la actualización.");
                _link.Enabled = false;
                return;
            }
            _status.Text = result.IsNewer ? Loc.T("Hay una versión nueva disponible.") : Loc.T("Estás usando la última versión.");
            _link.Enabled = !string.IsNullOrEmpty(result.ReleaseUrl);
        }


        private void OpenRelease()
        {
            if (_result == null || string.IsNullOrEmpty(_result.ReleaseUrl)) return;
            Uri uri;
            if (!UpdateService.IsAllowedReleaseUrl(_result.ReleaseUrl, out uri)) { MessageBox.Show(this, Loc.T("La direccion de descarga no es válida."), Loc.T("Actualizaciones"), MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            try { Process.Start(uri.AbsoluteUri); }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, Loc.T("Actualizaciones"), MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        }
    }
}

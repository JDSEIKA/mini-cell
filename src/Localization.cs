using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace MiniCell
{
    public sealed class LanguageInfo
    {
        public string Code;
        public string NativeName;
        public string EnglishName;
        public bool RightToLeft;
    }

    /// <summary>
    /// Localización de la interfaz con catálogos JSON planos. La clave es el
    /// texto fuente en español; si falta una traducción se usa inglés y, por
    /// último, el propio texto español.
    /// </summary>
    public static class Loc
    {
        public static readonly LanguageInfo[] Languages = new LanguageInfo[]
        {
            new LanguageInfo { Code = "es", NativeName = "Español", EnglishName = "Spanish" },
            new LanguageInfo { Code = "en", NativeName = "English", EnglishName = "English" },
            new LanguageInfo { Code = "zh-CN", NativeName = "简体中文", EnglishName = "Chinese (Simplified)" },
            new LanguageInfo { Code = "hi", NativeName = "हिन्दी", EnglishName = "Hindi" },
            new LanguageInfo { Code = "ar", NativeName = "العربية", EnglishName = "Arabic", RightToLeft = true },
            new LanguageInfo { Code = "pt", NativeName = "Português", EnglishName = "Portuguese" },
            new LanguageInfo { Code = "bn", NativeName = "বাংলা", EnglishName = "Bengali" },
            new LanguageInfo { Code = "ru", NativeName = "Русский", EnglishName = "Russian" },
            new LanguageInfo { Code = "ja", NativeName = "日本語", EnglishName = "Japanese" },
            new LanguageInfo { Code = "de", NativeName = "Deutsch", EnglishName = "German" },
            new LanguageInfo { Code = "fr", NativeName = "Français", EnglishName = "French" },
            new LanguageInfo { Code = "ko", NativeName = "한국어", EnglishName = "Korean" },
            new LanguageInfo { Code = "tr", NativeName = "Türkçe", EnglishName = "Turkish" },
            new LanguageInfo { Code = "vi", NativeName = "Tiếng Việt", EnglishName = "Vietnamese" },
            new LanguageInfo { Code = "it", NativeName = "Italiano", EnglishName = "Italian" },
            new LanguageInfo { Code = "id", NativeName = "Bahasa Indonesia", EnglishName = "Indonesian" },
            new LanguageInfo { Code = "nl", NativeName = "Nederlands", EnglishName = "Dutch" },
            new LanguageInfo { Code = "pl", NativeName = "Polski", EnglishName = "Polish" },
            new LanguageInfo { Code = "uk", NativeName = "Українська", EnglishName = "Ukrainian" },
            new LanguageInfo { Code = "fa", NativeName = "فارسی", EnglishName = "Persian", RightToLeft = true }
        };

        private static readonly object Gate = new object();
        private static Dictionary<string, string> _current = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private static Dictionary<string, string> _english = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private static string _code = "es";
        private static bool _initialized;

        public static string CurrentCode { get { lock (Gate) return _code; } }

        public static LanguageInfo Current
        {
            get
            {
                LanguageInfo found = Find(CurrentCode);
                return found ?? Languages[0];
            }
        }

        public static bool IsRightToLeft { get { return Current.RightToLeft; } }

        public static string SettingsPath
        {
            get
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "MiniCell", "settings.json");
            }
        }

        public static string LanguagesDirectory
        {
            get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Languages"); }
        }

        public static void Initialize()
        {
            if (_initialized) return;
            string code = null;
            try
            {
                if (File.Exists(SettingsPath))
                {
                    string text = File.ReadAllText(SettingsPath, Encoding.UTF8);
                    JavaScriptSerializer json = new JavaScriptSerializer();
                    Dictionary<string, object> data = json.Deserialize<Dictionary<string, object>>(text);
                    object value;
                    if (data != null && data.TryGetValue("uiLanguage", out value))
                        code = Normalize(Convert.ToString(value));
                }
            }
            catch (Exception caught) { Diagnostics.NoteOnce("preferencias de idioma", caught); }
            if (Find(code) == null) code = DetectFromSystem();
            SetLanguage(code ?? "es", false);
            _initialized = true;
        }

        public static string DetectFromSystem()
        {
            string name = CultureInfo.CurrentUICulture.Name;
            string normalized = Normalize(name);
            if (Find(normalized) != null) return normalized;
            if (Find(normalized.Length > 2 ? normalized.Substring(0, 2) : normalized) != null)
                return normalized.Length > 2 ? normalized.Substring(0, 2) : normalized;
            return "es";
        }

        public static LanguageInfo Find(string code)
        {
            if (string.IsNullOrEmpty(code)) return null;
            string normalized = Normalize(code);
            foreach (LanguageInfo info in Languages)
                if (string.Equals(info.Code, normalized, StringComparison.OrdinalIgnoreCase)) return info;
            return null;
        }

        public static void SetLanguage(string code, bool save)
        {
            LanguageInfo info = Find(code) ?? Languages[0];
            lock (Gate)
            {
                _code = info.Code;
                _current = LoadCatalog(info.Code);
                _english = LoadCatalog("en");
                try
                {
                    CultureInfo culture = CultureInfo.GetCultureInfo(info.Code);
                    Thread.CurrentThread.CurrentUICulture = culture;
                    CultureInfo.DefaultThreadCurrentUICulture = culture;
                }
                catch (Exception caught) { Diagnostics.NoteOnce("cultura de interfaz", caught); }
            }
            if (save) SaveLanguage(info.Code);
        }

        public static string T(string source)
        {
            if (string.IsNullOrEmpty(source)) return "";
            lock (Gate)
            {
                string value;
                if (_current != null && _current.TryGetValue(source, out value) && !string.IsNullOrEmpty(value))
                    return value;
                if (_english != null && _english.TryGetValue(source, out value) && !string.IsNullOrEmpty(value))
                    return value;
            }
            return source;
        }

        public static string F(string source, params object[] args)
        {
            return string.Format(CultureInfo.CurrentCulture, T(source), args);
        }

        /// <summary>
        /// Traduce los textos estáticos de un formulario o de sus controles.
        /// Se aplica solo a controles de texto fijo; los editables y los datos
        /// de usuario no se modifican.
        /// </summary>
        public static void Apply(Control root)
        {
            if (root == null) return;
            if (root is Form || root is TabPage || root is Label || root is Button || root is CheckBox ||
                root is RadioButton || root is GroupBox)
            {
                string text = root.Text;
                if (!string.IsNullOrEmpty(text))
                {
                    string translated = T(text);
                    if (!string.Equals(translated, text, StringComparison.Ordinal)) root.Text = translated;
                }
            }
            if (root is ComboBox)
            {
                ComboBox combo = (ComboBox)root;
                if (combo.DropDownStyle == ComboBoxStyle.DropDownList &&
                    !string.Equals(combo.Tag as string, "NoLocalize", StringComparison.Ordinal))
                    for (int i = 0; i < combo.Items.Count; i++)
                    {
                        string item = combo.Items[i] as string;
                        if (item != null) combo.Items[i] = T(item);
                    }
            }
            foreach (Control child in root.Controls) Apply(child);
        }

        private static string Normalize(string code)
        {
            if (string.IsNullOrEmpty(code)) return "";
            string value = code.Trim().Replace('_', '-');
            if (string.Equals(value, "es-CO", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(value, "es-ES", StringComparison.OrdinalIgnoreCase)) return "es";
            if (string.Equals(value, "en-US", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(value, "en-GB", StringComparison.OrdinalIgnoreCase)) return "en";
            if (string.Equals(value, "pt-BR", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(value, "pt-PT", StringComparison.OrdinalIgnoreCase)) return "pt";
            if (value.StartsWith("zh", StringComparison.OrdinalIgnoreCase)) return "zh-CN";
            if (value.StartsWith("es", StringComparison.OrdinalIgnoreCase)) return "es";
            if (value.StartsWith("en", StringComparison.OrdinalIgnoreCase)) return "en";
            if (value.StartsWith("pt", StringComparison.OrdinalIgnoreCase)) return "pt";
            return value;
        }

        private static Dictionary<string, string> LoadCatalog(string code)
        {
            Dictionary<string, string> result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                string path = Path.Combine(LanguagesDirectory, code + ".json");
                if (!File.Exists(path)) return result;
                JavaScriptSerializer json = new JavaScriptSerializer();
                json.MaxJsonLength = 4 * 1024 * 1024;
                Dictionary<string, string> data =
                    json.Deserialize<Dictionary<string, string>>(File.ReadAllText(path, Encoding.UTF8));
                if (data == null) return result;
                foreach (KeyValuePair<string, string> pair in data)
                    if (!string.IsNullOrEmpty(pair.Key)) result[pair.Key] = pair.Value ?? "";
            }
            catch (Exception caught) { Diagnostics.NoteOnce("catálogo de idioma " + code, caught); }
            return result;
        }

        private static void SaveLanguage(string code)
        {
            try
            {
                string path = SettingsPath;
                string dir = Path.GetDirectoryName(path);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                string json = "{\"uiLanguage\":\"" + (code ?? "es").Replace("\"", "\\\"") + "\"}";
                File.WriteAllText(path, json, new UTF8Encoding(false));
            }
            catch (Exception caught) { Diagnostics.NoteOnce("guardar idioma", caught); }
        }
    }
}

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.IO;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Text.RegularExpressions;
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
            if (IsTraditionalChinese(name)) return "en";
            string normalized = Normalize(name);
            if (Find(normalized) != null) return normalized;
            if (Find(normalized.Length > 2 ? normalized.Substring(0, 2) : normalized) != null)
                return normalized.Length > 2 ? normalized.Substring(0, 2) : normalized;
            return "es";
        }

        private static bool IsTraditionalChinese(string code)
        {
            if (string.IsNullOrEmpty(code)) return false;
            string value = code.Trim().Replace('_', '-').ToLowerInvariant();
            return value.StartsWith("zh-tw") || value.StartsWith("zh-hk") ||
                   value.StartsWith("zh-mo") || value.StartsWith("zh-hant");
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
            LanguageInfo info = Find(code);
            if (info == null && IsTraditionalChinese(code)) info = Find("en");
            if (info == null) info = Languages[0];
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
            ApplyRtl(root);
        }

        private static readonly ConditionalWeakTable<Control, object> MirroredControls =
            new ConditionalWeakTable<Control, object>();
        private static readonly ConditionalWeakTable<Control, object> RtlStyledControls =
            new ConditionalWeakTable<Control, object>();

        /// <summary>
        /// Refleja horizontalmente la interfaz para árabe y persa. Los controles
        /// con Dock/Anchor se dejan al layout de WinForms; los de posición fija
        /// se recolocan una sola vez respecto al ancho de su contenedor.
        /// </summary>
        public static void ApplyRtl(Control root)
        {
            if (root == null || !IsRightToLeft) return;
            ApplyRtlCore(root);
        }

        private static void ApplyRtlCore(Control control)
        {
            string typeName = control.GetType().Name;
            bool custom = typeName == "RibbonBar" || typeName == "RibbonTabStrip" ||
                          typeName == "RibbonGroup" || typeName == "SheetGrid" || typeName == "SheetTabs";
            object styleMarker;
            bool styled = RtlStyledControls.TryGetValue(control, out styleMarker);
            if (!custom && !styled)
            {
                control.RightToLeft = RightToLeft.Yes;
                if (control is TextBox)
                {
                    TextBox textBox = (TextBox)control;
                    if (textBox.TextAlign == HorizontalAlignment.Left)
                        textBox.TextAlign = HorizontalAlignment.Right;
                }
                else if (control is Label)
                {
                    Label label = (Label)control;
                    label.TextAlign = MirrorContentAlignment(label.TextAlign);
                }
                else if (control is Button || control is CheckBox || control is RadioButton)
                {
                    ButtonBase button = (ButtonBase)control;
                    button.TextAlign = MirrorContentAlignment(button.TextAlign);
                }
                RtlStyledControls.Add(control, null);
            }
            bool layoutManaged = control is TableLayoutPanel || control is FlowLayoutPanel;
            foreach (Control child in control.Controls)
            {
                if (!layoutManaged && child.Dock == DockStyle.None)
                {
                    object ignored;
                    if (!MirroredControls.TryGetValue(child, out ignored))
                    {
                        child.Left = control.ClientSize.Width - child.Right;
                        MirroredControls.Add(child, null);
                    }
                }
                ApplyRtlCore(child);
            }
        }

        private static ContentAlignment MirrorContentAlignment(ContentAlignment alignment)
        {
            switch (alignment)
            {
                case ContentAlignment.TopLeft: return ContentAlignment.TopRight;
                case ContentAlignment.TopRight: return ContentAlignment.TopLeft;
                case ContentAlignment.MiddleLeft: return ContentAlignment.MiddleRight;
                case ContentAlignment.MiddleRight: return ContentAlignment.MiddleLeft;
                case ContentAlignment.BottomLeft: return ContentAlignment.BottomRight;
                case ContentAlignment.BottomRight: return ContentAlignment.BottomLeft;
                default: return alignment;
            }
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
            if (value.StartsWith("zh", StringComparison.OrdinalIgnoreCase))
            {
                string chinese = value.ToLowerInvariant();
                if (chinese == "zh" || chinese == "zh-cn" || chinese == "zh-sg" ||
                    chinese.StartsWith("zh-hans")) return "zh-CN";
                // No hay catálogo tradicional; no presentar simplificado como si fuera Taiwan/HK.
                return value;
            }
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

        internal static string MergeLanguageSetting(string json, string code)
        {
            JavaScriptSerializer serializer = new JavaScriptSerializer();
            serializer.MaxJsonLength = 4 * 1024 * 1024;
            Dictionary<string, object> data = null;
            if (!string.IsNullOrEmpty(json))
            {
                try { data = serializer.Deserialize<Dictionary<string, object>>(json); }
                catch (Exception caught) { Diagnostics.NoteOnce("leer preferencias de idioma", caught); }
            }
            if (data == null) data = new Dictionary<string, object>();
            data["uiLanguage"] = code ?? "es";
            return serializer.Serialize(data);
        }

        private static void SaveLanguage(string code)
        {
            try
            {
                string path = SettingsPath;
                string dir = Path.GetDirectoryName(path);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                string existing = File.Exists(path) ? File.ReadAllText(path, Encoding.UTF8) : "";
                File.WriteAllText(path, MergeLanguageSetting(existing, code), new UTF8Encoding(false));
            }
            catch (Exception caught) { Diagnostics.NoteOnce("guardar idioma", caught); }
        }
    }

    internal static class LoadWarningText
    {
        public static string Translate(string warning)
        {
            if (string.IsNullOrEmpty(warning)) return warning;
            Match m;
            m = Regex.Match(warning, @"^Se descartaron (\d+) acciones inválidas o fuera de los límites\.$");
            if (m.Success) return Loc.F("Se descartaron {0} acciones inválidas o fuera de los límites.", m.Groups[1].Value);
            m = Regex.Match(warning, @"^Se omitieron (\d+) celdas con texto ilegible\.$");
            if (m.Success) return Loc.F("Se omitieron {0} celdas con texto ilegible.", m.Groups[1].Value);
            m = Regex.Match(warning, @"^Libro muy grande: (.+) celdas\. La carga puede tardar decenas de segundos y usar más de 1 GB de memoria\.$");
            if (m.Success) return Loc.F("Libro muy grande: {0} celdas. La carga puede tardar decenas de segundos y usar más de 1 GB de memoria.", m.Groups[1].Value);
            m = Regex.Match(warning, @"^Libro grande: (.+) celdas\. La carga puede usar varios cientos de MB y tardar unos segundos\.$");
            if (m.Success) return Loc.F("Libro grande: {0} celdas. La carga puede usar varios cientos de MB y tardar unos segundos.", m.Groups[1].Value);
            m = Regex.Match(warning, @"^El libro contiene (\d+) gráfico\(s\)\. Se muestran los tipos básicos; los gráficos no compatibles se conservan al guardar\.$");
            if (m.Success) return Loc.F("El libro contiene {0} gráfico(s). Se muestran los tipos básicos; los gráficos no compatibles se conservan al guardar.", m.Groups[1].Value);
            m = Regex.Match(warning, @"^El libro contiene (\d+) imagen\(es\)\. Se muestran y se pueden mover, recortar o eliminar\.$");
            if (m.Success) return Loc.F("El libro contiene {0} imagen(es). Se muestran y se pueden mover, recortar o eliminar.", m.Groups[1].Value);
            m = Regex.Match(warning, @"^La hoja «(.+)» declara (.+) celdas; se cargarán solo las presentes\.$");
            if (m.Success) return Loc.F("La hoja «{0}» declara {1} celdas; se cargarán solo las presentes.", m.Groups[1].Value, m.Groups[2].Value);
            m = Regex.Match(warning, @"^Hoja «(.+)»: referencia de celda no válida «(.+)»\.$");
            if (m.Success) return Loc.F("Hoja «{0}»: referencia de celda no válida «{1}».", m.Groups[1].Value, m.Groups[2].Value);
            m = Regex.Match(warning, @"^Hoja «(.+)»: celda duplicada ([A-Za-z]+\d+)\.$");
            if (m.Success) return Loc.F("Hoja «{0}»: celda duplicada {1}.", m.Groups[1].Value, m.Groups[2].Value);
            m = Regex.Match(warning, @"^Hoja «(.+)» celda ([A-Za-z]+\d+) tiene un valor numérico no válido; se conservó como texto\.$");
            if (m.Success) return Loc.F("Hoja «{0}» celda {1} tiene un valor numérico no válido; se conservó como texto.", m.Groups[1].Value, m.Groups[2].Value);
            m = Regex.Match(warning, @"^Hoja «(.+)» celda ([A-Za-z]+\d+) tiene un tipo de celda desconocido; se leyó como texto\.$");
            if (m.Success) return Loc.F("Hoja «{0}» celda {1} tiene un tipo de celda desconocido; se leyó como texto.", m.Groups[1].Value, m.Groups[2].Value);
            m = Regex.Match(warning, @"^Hoja «(.+)» celda ([A-Za-z]+\d+) usa un estilo inexistente \((\d+)\)\.$");
            if (m.Success) return Loc.F("Hoja «{0}» celda {1} usa un estilo inexistente ({2}).", m.Groups[1].Value, m.Groups[2].Value, m.Groups[3].Value);
            string[] exact = new string[]
            {
                "El libro contiene tablas. Se conservan al guardar, pero no se editan como tabla.",
                "El libro contiene tablas dinámicas. Se muestran y se actualizan, con agrupaciones, campos calculados y segmentadores; otras opciones avanzadas de Excel pueden no conservarse.",
                "El libro contiene macros (VBA). Mini Cell no las ejecuta ni las edita; se conservan en el .xlsm al guardar.",
                "El libro contiene vínculos externos. Se conservan, pero no se actualizan.",
                "El archivo original cambió o no se pudo conservar su contenido avanzado; se guardó un paquete nuevo.",
                "El .xls usa referencias 3D; se conserva el valor y se avisa de la limitación.",
                "Libro Excel 97-2003 (.xls): se abre en modo compatible de solo lectura. Macros, imágenes, gráficos, comentarios y formatos condicionales no se conservan al convertir. Los hipervínculos sí se leen.",
                "Se conservó el valor de una o más fórmulas .xls compartidas no reconocidas.",
                "Se conservó el valor de una o más fórmulas .xls no reconocidas.",
                "ODS importado en modo básico; estilos, gráficos y objetos avanzados pueden no conservarse.",
                "Fórmula ODS no traducida; se conservó el valor almacenado.",
                "CSV sin UTF-8 válido: se interpretó como Windows-1252."
            };
            foreach (string text in exact)
                if (string.Equals(warning, text, StringComparison.Ordinal)) return Loc.T(text);
            return warning;
        }
    }
}

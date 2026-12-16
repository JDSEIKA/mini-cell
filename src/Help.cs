using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace MiniCell
{
    /// <summary>Ayuda: atajos de teclado y catalogo de funciones.</summary>
    public sealed class HelpDialog : Form
    {
        private readonly ListBox _functions;
        private readonly TextBox _filter;
        private readonly Label _count;
        private readonly List<string> _catalog;
        internal int FunctionItemCount { get { return _functions.Items.Count; } }

        public HelpDialog(int startTab = 0)
        {
            Text = "Ayuda de Mini Cell";
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(760, 560);
            MinimumSize = new Size(560, 400);
            Font = new Font("Segoe UI", 9f);
            BackColor = Color.White;

            TabControl tabs = new TabControl();
            tabs.Dock = DockStyle.Fill;
            Controls.Add(tabs);

            TabPage shortcuts = new TabPage("Atajos de teclado");
            shortcuts.BackColor = Color.White;
            TextBox keys = new TextBox();
            keys.Multiline = true;
            keys.ReadOnly = true;
            keys.ScrollBars = ScrollBars.Vertical;
            keys.Dock = DockStyle.Fill;
            keys.BorderStyle = BorderStyle.None;
            keys.Font = new Font("Consolas", 9.5f);
            keys.Text = HelpContent.Shortcuts();
            shortcuts.Controls.Add(keys);
            tabs.TabPages.Add(shortcuts);

            TabPage functions = new TabPage("Funciones");
            functions.BackColor = Color.White;

            Panel top = new Panel();
            top.Dock = DockStyle.Top;
            top.Height = 34;
            Label label = new Label();
            label.Text = "Buscar:";
            label.SetBounds(10, 9, 55, 20);
            top.Controls.Add(label);
            _filter = new TextBox();
            _filter.SetBounds(68, 6, 320, 24);
            _filter.TextChanged += delegate { Fill(); };
            top.Controls.Add(_filter);
            _count = new Label();
            _count.SetBounds(400, 9, 330, 20);
            _count.ForeColor = Color.FromArgb(90, 90, 90);
            top.Controls.Add(_count);
            functions.Controls.Add(top);

            _functions = new ListBox();
            _functions.Dock = DockStyle.Fill;
            _functions.BorderStyle = BorderStyle.None;
            _functions.Font = new Font("Consolas", 9f);
            _functions.IntegralHeight = false;
            functions.Controls.Add(_functions);
            tabs.TabPages.Add(functions);

            TabPage recorder = new TabPage("Grabador de acciones");
            recorder.BackColor = Color.White;
            TextBox guide = new TextBox();
            guide.Multiline = true;
            guide.ReadOnly = true;
            guide.ScrollBars = ScrollBars.Vertical;
            guide.Dock = DockStyle.Fill;
            guide.BorderStyle = BorderStyle.None;
            guide.Font = new Font("Consolas", 9.5f);
            guide.Text = HelpContent.RecorderGuide();
            recorder.Controls.Add(guide);
            tabs.TabPages.Add(recorder);
            if (startTab >= 0 && startTab < tabs.TabPages.Count) tabs.SelectedIndex = startTab;
            _catalog = Builtins.CatalogLines();
            Fill();
            Loc.Apply(this);
        }

        private void Fill()
        {
            string filter = (_filter.Text ?? "").Trim();
            _functions.BeginUpdate();
            _functions.Items.Clear();
            System.Collections.Generic.HashSet<string> categories =
                new System.Collections.Generic.HashSet<string>(StringComparer.CurrentCultureIgnoreCase);
            int shown = 0;
            for (int i = 0; i < _catalog.Count; i++)
            {
                string line = _catalog[i];
                string canonical = line;
                int cut = line.IndexOf("   (", StringComparison.Ordinal);
                if (cut > 0) canonical = line.Substring(0, cut);
                string signature, description, category;
                string shownLine = line;
                if (FunctionHelp.TryGet(canonical, out signature, out description, out category))
                {
                    shownLine = line + "  -  " + NormalizeCategory(category);
                    if (filter.Length > 0 &&
                        line.IndexOf(filter, StringComparison.CurrentCultureIgnoreCase) < 0 &&
                        (signature ?? "").IndexOf(filter, StringComparison.CurrentCultureIgnoreCase) < 0 &&
                        (description ?? "").IndexOf(filter, StringComparison.CurrentCultureIgnoreCase) < 0 &&
                        (category ?? "").IndexOf(filter, StringComparison.CurrentCultureIgnoreCase) < 0)
                        continue;
                    categories.Add(category);
                }
                else
                {
                    shownLine = line + "  -  " + NormalizeCategory("");
                    if (filter.Length > 0 &&
                        line.IndexOf(filter, StringComparison.CurrentCultureIgnoreCase) < 0)
                        continue;
                }
                _functions.Items.Add(shownLine);
                shown++;
            }
            _functions.EndUpdate();
            _count.Text = Loc.F("{0} de {1} funciones - {2} categorias", shown, _catalog.Count, categories.Count);
        }


        internal static string RecorderGuideFallback() { return RecorderGuide(); }

        private static string RecorderGuide()
        {
            string[] lines =
            {
                "GRABADOR DE ACCIONES",
                "",
                "Para qué sirve",
                "  Automatiza tareas repetitivas sin escribir código: graba lo que haces",
                "  una vez y lo reproduce en la misma zona o desplazado a otra celda.",
                "",
                "Dónde está",
                "  Vista > Automatizar > Acciones...",
                "",
                "Cómo se usa",
                "  1. Pulsa Grabar.",
                "  2. Haz lo que quieras repetir: escribe valores, aplica formato,",
                "     ordena, rellena, cambia anchos, filtra o combina celdas.",
                "  3. Pulsa Detener.",
                "  4. Elige la celda o zona donde quieras el resultado.",
                "  5. Pulsa Ejecutar.",
                "",
                "Rangos relativos",
                "  Marca \"Rangos relativos a la celda activa\" para que los pasos se",
                "  apliquen desde la celda donde estés, no en la posición original.",
                "  Ejemplo: graba un formato en B2 y ejecútalo en H20: se aplica a H20.",
                "",
                "Qué se graba",
                "  - Valores y fórmulas.",
                "  - Formato uniforme del rango (fuente, colores, bordes, número).",
                "  - Ordenar y rellenar abajo/derecha.",
                "  - Ancho de columna y alto de fila.",
                "  - Filtros: referencia y filas ocultas.",
                "  - Combinar y separar celdas.",
                "",
                "Límites y seguridad",
                "  - Máximo 200 pasos y 50.000 celdas por paso.",
                "  - No ejecuta código, macros, archivos, red ni procesos.",
                "  - Al reproducir no se graba nada.",
                "  - Se guarda junto al libro en <libro>.mxactions.xml.",
                "",
                "Consejos",
                "  - Graba primero en una hoja de prueba.",
                "  - Para repetir en varias zonas, usa rangos relativos.",
                "  - Si algo sale mal, Deshacer (Ctrl+Z) revierte la reproducción completa."
            };
            return string.Join(Environment.NewLine, lines);
        }
        private static string NormalizeCategory(string category)
        {
            if (string.IsNullOrEmpty(category)) return Loc.T("Otras");
            if (category.StartsWith("Estad", StringComparison.OrdinalIgnoreCase)) return Loc.T("Estadística");
            if (category.StartsWith("Ingen", StringComparison.OrdinalIgnoreCase)) return Loc.T("Ingeniería");
            if (category.StartsWith("Matem", StringComparison.OrdinalIgnoreCase)) return Loc.T("Matemáticas");
            if (category.StartsWith("Inform", StringComparison.OrdinalIgnoreCase)) return Loc.T("Información");
            if (category.StartsWith("Fecha", StringComparison.OrdinalIgnoreCase)) return Loc.T("Fecha y hora");
            return Loc.T(category);
        }

        internal static string ShortcutsFallback() { return Shortcuts(); }

        private static string Shortcuts()
        {
            string[] lines =
            {
                "ARCHIVO",
                "  Ctrl+N            Libro nuevo",
                "  Ctrl+O            Abrir",
                "  Ctrl+S            Guardar",
                "  Ctrl+Shift+S      Guardar como",
                "  Ctrl+P            Imprimir",
                "  Ctrl+Alt+P        Exportar a PDF",
                "  Ctrl+W            Cerrar",
                "",
                "EDICION",
                "  Ctrl+Z / Ctrl+Y   Deshacer / Rehacer",
                "  Ctrl+C / X / V    Copiar, cortar, pegar",
                "  Ctrl+Alt+V        Pegado especial",
                "  Ctrl+B / I / U    Negrita, cursiva, subrayado",
                "  Ctrl+1            Formato de celdas",
                "  Ctrl+Shift+P      Formato de celdas (Fuente)",
                "  Ctrl+Shift+F      Formato de celdas (Fuente)",
                "  Ctrl+K            Insertar hipervinculo",
                "  Ctrl+F / Ctrl+H   Buscar",
                "  Ctrl+G o F5       Ir a una celda",
                "  F2                Editar celda",
                "  Retroceso         Editar celda en blanco",
                "  Supr              Borrar contenido",
                "  Alt+Enter         Salto de linea en la celda",
                "  F4                Referencia absoluta / lista de validacion",
                "  Alt+Flecha abajo  Abrir la lista de validacion",
                "  Ctrl+`            Mostrar u ocultar formulas",
                "  Ctrl+'           Copiar formula de la celda superior",
                "  Ctrl+Shift+'     Copiar valor de la celda superior",
                "  Ctrl+A            Seleccionar toda la hoja usada",
                "  Ctrl+D / Ctrl+R   Rellenar abajo / derecha",
                "  Ctrl+;            Insertar fecha",
                "  Ctrl+Shift+;      Insertar hora",
                "",
                "FORMATOS",
                "  Ctrl+Shift+1..6   Formatos numericos rapidos",
                "  Ctrl+Shift+$ % # @ ! ^   Moneda, porcentaje, fecha, hora, numero, cientifico",
                "  Ctrl+Shift+~      Formato general",
                "  Ctrl+Shift+&      Bordes",
                "  Ctrl+Shift+_      Sin bordes",
                "  Ctrl+Shift+. / ,  Aumentar / reducir fuente",
                "",
                "CALCULO",
                "  Alt+=             Autosuma",
                "  F9                Recalcular",
                "  Ctrl+Shift+F9     Recalcular todo el libro",
                "  Ctrl+Alt+F9       Recalcular todo el libro",
                "",
                "FILAS, COLUMNAS Y SELECCION",
                "  Ctrl+Inicio       Ir a A1",
                "  Ctrl+Fin          Ir a la ultima celda usada",
                "  Shift+Flechas     Ampliar la seleccion",
                "  Ctrl+Flechas      Ir al borde de datos",
                "  Shift+Espacio     Seleccionar la fila",
                "  Ctrl+Espacio      Seleccionar la columna",
                "  Ctrl+Shift+Espacio  Seleccionar toda la hoja",
                "  Ctrl+Shift+8      Seleccionar la region actual",
                "  Ctrl+Shift++      Insertar fila",
                "  Ctrl+Alt+-        Eliminar fila",
                "  Ctrl+0 / Ctrl+9   Ocultar columnas / filas (con Shift, mostrar)",
                "",
                "HOJAS, GRAFICOS Y DATOS",
                "  Shift+F11         Nueva hoja",
                "  F11 o Alt+F1      Insertar grafico",
                "  Ctrl+AvPag / RePag  Hoja siguiente / anterior",
                "  Ctrl+Shift+L      Filtro automatico",
                "  Ctrl+Shift+7      Todos los bordes",
                "",
                "El grabador de acciones esta en Vista > Automatizar > Acciones... (sin atajo)."
            };
            return string.Join(Environment.NewLine, lines);
        }
    }

    internal static class HelpContent
    {
        public static string Shortcuts()
        {
            string text = ReadSection("shortcuts", Loc.CurrentCode);
            if (text == null && !string.Equals(Loc.CurrentCode, "es", StringComparison.OrdinalIgnoreCase))
                text = ReadSection("shortcuts", "en");
            return text ?? HelpDialog.ShortcutsFallback();
        }

        public static string RecorderGuide()
        {
            string text = ReadSection("recorder", Loc.CurrentCode);
            if (text == null && !string.Equals(Loc.CurrentCode, "es", StringComparison.OrdinalIgnoreCase))
                text = ReadSection("recorder", "en");
            return text ?? HelpDialog.RecorderGuideFallback();
        }

        private static string ReadSection(string section, string code)
        {
            try
            {
                string path = Path.Combine(Loc.LanguagesDirectory, "Help", code + ".json");
                if (!File.Exists(path)) return null;
                JavaScriptSerializer json = new JavaScriptSerializer();
                json.MaxJsonLength = 2 * 1024 * 1024;
                Dictionary<string, object> data =
                    json.Deserialize<Dictionary<string, object>>(File.ReadAllText(path, Encoding.UTF8));
                object value;
                if (data != null && data.TryGetValue(section, out value) && value != null)
                {
                    string text = Convert.ToString(value);
                    if (!string.IsNullOrEmpty(text))
                        return text.Replace("\r\n", "\n").Replace("\r", "\n").Replace("\n", Environment.NewLine);
                }
            }
            catch (Exception caught) { Diagnostics.NoteOnce("contenido de ayuda " + code, caught); }
            return null;
        }
    }
}
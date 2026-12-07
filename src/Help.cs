using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace CalcRapido
{
    /// <summary>Ayuda: atajos de teclado y catalogo de funciones.</summary>
    public sealed class HelpDialog : Form
    {
        private readonly ListBox _functions;
        private readonly TextBox _filter;
        private readonly Label _count;
        private readonly List<string> _catalog;

        public HelpDialog()
        {
            Text = "Ayuda de Mini Excel";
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
            keys.Text = Shortcuts();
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

            _catalog = Builtins.CatalogLines();
            Fill();
        }

        private void Fill()
        {
            string filter = (_filter.Text ?? "").Trim();
            _functions.BeginUpdate();
            _functions.Items.Clear();
            int shown = 0;
            for (int i = 0; i < _catalog.Count; i++)
            {
                string line = _catalog[i];
                if (filter.Length > 0 && line.IndexOf(filter, StringComparison.CurrentCultureIgnoreCase) < 0) continue;
                _functions.Items.Add(line);
                shown++;
            }
            _functions.EndUpdate();
            _count.Text = shown + " de " + _catalog.Count + " funciones";
        }

        private static string Shortcuts()
        {
            string[] lines =
            {
                "Archivo",
                "  Ctrl+N          Libro nuevo",
                "  Ctrl+O          Abrir",
                "  Ctrl+S          Guardar",
                "  Ctrl+Shift+S    Guardar como",
                "  Ctrl+P          Imprimir",
                "  Ctrl+Alt+P      Exportar a PDF",
                "  Ctrl+Shift+P    Formato de celdas (pestana Fuente)",
                "",
                "Edición",
                "  Ctrl+Z / Ctrl+Y Deshacer / Rehacer",
                "  Ctrl+C / X / V  Copiar, cortar, pegar",
                "  Ctrl+B / I / U  Negrita, cursiva, subrayado",
                "  Ctrl+1          Formato de celdas",
                "  Ctrl+Shift+F    Formato de celdas (pestana Fuente)",
                "  Ctrl+`          Mostrar/ocultar formulas",
                "  Ctrl+'          Copiar fÃ³rmula de la celda superior",
                "  Ctrl+Shift+\"   Copiar valor de la celda superior",
                "  Ctrl+Alt+V      Pegado especial (valores o formatos)",
                "  Ctrl+Shift+1..6 Formatos numÃ©ricos rÃ¡pidos",
                "  Ctrl+Shift+$ % # @ ! ^  Moneda, porcentaje, fecha, hora, numero, cientifico",
                "  Ctrl+Shift+~    Formato general",
                "  Ctrl+Shift+& / _  Todos los bordes / sin bordes",
                "  Ctrl+Shift+> / <  Aumentar / reducir fuente",
                "  Ctrl+BUSCAR     Buscar (Ctrl+F)",
                "  Ctrl+G          Ir a una celda",
                "  F2              Editar celda",
                "  Supr            Borrar contenido (o grafico seleccionado)",
                "  Alt+Enter       Salto de línea dentro de la celda",
                "  F4              Referencia absoluta al editar / lista de validación",
                "  Alt+↓           Abrir la lista de validación",
                "",
                "Cálculo",
                "  Alt+=           Autosuma",
                "  F9              Recalcular",
                "  Ctrl+Shift+F9   Recalcular todo el libro",
                "",
                "Filas y columnas",
                "  Ctrl+Inicio     Ir a A1",
                "  Ctrl+Fin        Ir a la última celda usada",
                "  Shift   Ampliar la selección",
                "  Ctrl+espacio    Seleccionar la columna",
                "  Ctrl+Shiftpacio  Seleccionar toda la hoja usada",
                "  Ctrl+Shift+8    Seleccionar la region actual",
                "  Ctrl+Shift++ / Ctrl+Alt+-  Insertar / eliminar fila",
                "  Shiftpacio   Seleccionar la fila",
                "",
                "Tablas dinámicas y graficos",
                "  F11 / Alt+F1    Insertar grafico",
                "  Shift+F11       Nueva hoja",
                "  Ctrl+W          Cerrar libro",
                "  Ctrl+Alt+F9     Recalcular todo",
                "",
                "  Clic derecho     Menú de la celda, la tabla o el grafico",
                "  Doble clic       Editar el grafico seleccionado",
                "  Arrastrar        Mover el grafico; esquina para redimensionar"
            };
            return string.Join("\r\n", lines);
        }
    }
}

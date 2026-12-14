using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace MiniCell
{
    public sealed partial class MainForm : Form
    {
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
                        if (string.IsNullOrEmpty(openPath) || IsNetworkPath(openPath))
                            throw new InvalidOperationException("Solo se permiten archivos locales.");
                        if (!IsSupportedOpenPath(openPath))
                            throw new InvalidOperationException("Extensión no permitida para abrir por MCP.");
                        if (!File.Exists(openPath)) throw new InvalidOperationException("Archivo no encontrado.");
                        if (ControlConfirm("La IA solicita abrir:\n\n" + openPath +
                                "\n\n¿Permitir la apertura?", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                            throw new InvalidOperationException("El usuario rechazó la apertura.");
                        using (ControlServer.UserPrompt()) OpenPath(openPath);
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
                    using (ControlServer.UserPrompt()) NewBook(true);
                    return new Dictionary<string, object> { { "created", true } };
                case "export_pdf":
                    {
                        string pdfPath = args.ContainsKey("path") ? Convert.ToString(args["path"]) : "";
                        if (string.IsNullOrEmpty(pdfPath)) throw new InvalidOperationException("Falta la ruta del PDF.");
                        if (IsNetworkPath(pdfPath))
                            throw new InvalidOperationException("Solo se permiten rutas locales para PDF.");
                        if (!string.Equals(Path.GetExtension(pdfPath), ".pdf", StringComparison.OrdinalIgnoreCase))
                            throw new InvalidOperationException("La ruta debe terminar en .pdf.");
                        if (File.Exists(pdfPath))
                            throw new InvalidOperationException("El PDF ya existe; elige otra ruta.");
                        if (ControlConfirm("La IA solicita exportar a PDF:\n" + pdfPath + "\n\n¿Permitir?",
                                MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                            throw new InvalidOperationException("El usuario rechazó la exportación.");
                        Sheet targetSheet = ControlSheet(args);
                        int pages = PdfExport.Export(_workbook, new List<Sheet> { targetSheet }, pdfPath, new PdfExport.Options { Landscape = false, AllowOverwrite = false });
                        return new Dictionary<string, object> { { "pages", pages }, { "path", pdfPath } };
                    }
                case "recalculate":
                    _workbook.Recalculate();
                    _grid.Invalidate();
                    return new Dictionary<string, object> { { "recalculated", true } };
                case "save":
                    if (!_dirty) return new Dictionary<string, object> { { "saved", true }, { "note", "sin cambios" } };
                    if (ControlConfirm("La IA solicita guardar el libro. ¿Permitir?",
                            MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                        throw new InvalidOperationException("El usuario rechazó el guardado.");
                    bool saved;
                    using (ControlServer.UserPrompt()) saved = SaveBook();
                    return new Dictionary<string, object> { { "saved", saved } };
                default:
                    throw new InvalidOperationException("Comando no soportado: " + command);
            }
        }

        private DialogResult ControlConfirm(string text, MessageBoxButtons buttons, MessageBoxIcon icon)
        {
            using (ControlServer.UserPrompt())
                return MessageBox.Show(this, text, "Control MCP", buttons, icon);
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
            if (r1 > r2) { int swap = r1; r1 = r2; r2 = swap; }
            if (c1 > c2) { int swap = c1; c1 = c2; c2 = swap; }
            long area = (long)(r2 - r1 + 1) * (c2 - c1 + 1);
            if (area > 50000)
                throw new InvalidOperationException("El rango supera el límite de 50.000 celdas.");
            List<object> rows = new List<object>();
            long textChars = 0;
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
                    else
                    {
                        string text = value.ToDisplayString();
                        textChars += text == null ? 0 : text.Length;
                        if (textChars > 2 * 1024 * 1024)
                            throw new InvalidOperationException("La respuesta del rango supera 2 MB de texto.");
                        row.Add(text);
                    }
                }
                rows.Add(row);
            }
            return rows;
        }

        private object WriteCell(Dictionary<string, object> args, bool formula)
        {
            Sheet sheet = ControlSheet(args);
            if (sheet == null) throw new InvalidOperationException("No hay hoja activa.");
            if (sheet.IsProtected || !string.IsNullOrEmpty(_workbook.StructureProtectionHash))
                throw new InvalidOperationException("La hoja o el libro están protegidos.");
            if (_grid.IsEditing && !_grid.CommitEdit())
                throw new InvalidOperationException("No se pudo confirmar la edición activa.");
            string address = args.ContainsKey("cell") ? Convert.ToString(args["cell"]) : "";
            int row, col; bool ar, ac;
            if (!AddressUtil.TryParseCell(address.Replace("$", ""), out row, out col, out ar, out ac))
                throw new InvalidOperationException("Celda no válida: " + address);
            if (ControlConfirm("La IA solicita escribir en " + address + ".\n\n¿Permitir el cambio?",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                throw new InvalidOperationException("El usuario rechazó el cambio.");
            PushUndo(false);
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
            if (ReferenceEquals(_grid.Sheet, sheet)) _grid.Invalidate();
            UpdateTitle();
            return new Dictionary<string, object> { { "cell", address }, { "ok", true } };
        }

        private static bool IsNetworkPath(string path)
        {
            if (string.IsNullOrEmpty(path)) return false;
            if (path.StartsWith("\\\\", StringComparison.Ordinal) || path.StartsWith("//", StringComparison.Ordinal))
                return true;
            Uri uri;
            return Uri.TryCreate(path, UriKind.Absolute, out uri) && uri.IsUnc;
        }

        private static bool IsSupportedOpenPath(string path)
        {
            switch ((Path.GetExtension(path) ?? "").ToLowerInvariant())
            {
                case ".xlsx":
                case ".xlsm":
                case ".xls":
                case ".ods":
                case ".csv":
                case ".tsv":
                case ".txt":
                case ".crb":
                    return true;
                default:
                    return false;
            }
        }
    }
}
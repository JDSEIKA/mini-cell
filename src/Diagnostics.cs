using System;
using System.Collections.Generic;

namespace CalcRapido
{
    /// <summary>
    /// Registro minimo de fallos que no deben interrumpir al usuario (limpieza
    /// de temporales, recuperacion). Guarda los ultimos mensajes para poder
    /// mostrarlos o consultarlos sin llenar la pantalla de avisos.
    /// </summary>
    public static class Diagnostics
    {
        private const int MaxEntries = 20;
        private static readonly List<string> _entries = new List<string>();

        public static string LastMessage
        {
            get { return _entries.Count == 0 ? null : _entries[_entries.Count - 1]; }
        }

        public static IList<string> Entries { get { return _entries.AsReadOnly(); } }

        public static void Note(string context, Exception ex)
        {
            lock (_entries)
            {
            string text = (context ?? "operacion") + ": " +
                (ex == null ? "fallo desconocido" : ex.GetType().Name + ": " + ex.Message);
            _entries.Add(text);
            if (_entries.Count > MaxEntries) _entries.RemoveAt(0);
            }
        }

        public static void Clear() { lock (_entries) { _entries.Clear(); } }
    }
}
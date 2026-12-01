using System;
using System.Collections.Generic;

namespace CalcRapido
{
    internal sealed class CellChange
    {
        public Sheet Sheet;
        public int Row;
        public int Col;
        public Cell Before;
        public Cell After;
    }

    /// <summary>
    /// Conjunto de cambios de celdas de una operación. Guarda el estado anterior
    /// y posterior de solo las celdas tocadas, en lugar de clonar el libro.
    /// </summary>
    internal sealed class ChangeSet
    {
        private readonly Dictionary<Cell, CellChange> _byCell = new Dictionary<Cell, CellChange>();
        private readonly List<CellChange> _changes = new List<CellChange>();

        public bool IsEmpty { get { return _changes.Count == 0; } }

        public void Record(Sheet sheet, int row, int col, Cell cell)
        {
            if (sheet == null || cell == null || _byCell.ContainsKey(cell)) return;
            CellChange change = new CellChange
            {
                Sheet = sheet, Row = row, Col = col, Before = cell.Clone()
            };
            _byCell[cell] = change;
            _changes.Add(change);
        }

        public void Complete()
        {
            foreach (CellChange change in _changes)
            {
                Cell current = change.Sheet.GetCell(change.Row, change.Col);
                change.After = current == null ? new Cell() : current.Clone();
            }
        }

        public void ApplyBefore(Workbook workbook)
        {
            foreach (CellChange change in _changes)
            {
                if (change.Before == null) continue;
                change.Sheet.Cells[Sheet.Key(change.Row, change.Col)] = change.Before.Clone();
            }
            workbook.MarkFullRecalc();
        }

        public void ApplyAfter(Workbook workbook)
        {
            foreach (CellChange change in _changes)
            {
                if (change.After == null) continue;
                change.Sheet.Cells[Sheet.Key(change.Row, change.Col)] = change.After.Clone();
            }
            workbook.MarkFullRecalc();
        }
    }

    /// <summary>
    /// Deshacer por cambios: las ediciones de celdas usan deltas; las
    /// operaciones estructurales siguen usando una instantánea completa.
    /// </summary>
    public sealed class UndoManager
    {
        private sealed class UndoEntry
        {
            public ChangeSet Delta;
            public Workbook Before;
            public Workbook After;
        }

        private readonly List<UndoEntry> _undo = new List<UndoEntry>();
        private readonly List<UndoEntry> _redo = new List<UndoEntry>();
        private ChangeSet _pending;
        private Workbook _pendingWorkbook;
        public int Limit = 50;

        public bool CanUndo { get { return _undo.Count > 0 || (_pending != null && !_pending.IsEmpty); } }
        public bool CanRedo { get { return _redo.Count > 0; } }

        public void Push(Workbook current) { Push(current, true); }

        public void Push(Workbook current, bool fullSnapshot)
        {
            if (current == null) return;
            Commit(current);
            if (fullSnapshot)
            {
                long cells = 0;
                foreach (Sheet s in current.Sheets) cells += s.Cells.Count;
                if (cells > 2000000)
                {
                    _undo.Clear(); _redo.Clear(); return;
                }
                _undo.Add(new UndoEntry { Before = current.Clone() });
                Trim();
            }
            else
            {
                _pending = new ChangeSet();
                _pendingWorkbook = current;
                current.BeginChange(_pending);
            }
            _redo.Clear();
        }

        public void Commit(Workbook current)
        {
            if (_pending == null) return;
            ChangeSet change = _pending;
            _pending = null;
            _pendingWorkbook = null;
            change.Complete();
            if (current != null) current.EndChange();
            if (!change.IsEmpty) _undo.Add(new UndoEntry { Delta = change });
            Trim();
        }

        public Workbook Undo(Workbook current)
        {
            Commit(current);
            if (_undo.Count == 0) return null;
            UndoEntry entry = _undo[_undo.Count - 1];
            _undo.RemoveAt(_undo.Count - 1);
            if (entry.Delta != null)
            {
                entry.Delta.ApplyBefore(current);
                _redo.Add(new UndoEntry { Delta = entry.Delta });
                return current;
            }
            entry.After = current.Clone();
            _redo.Add(entry);
            return entry.Before;
        }

        public Workbook Redo(Workbook current)
        {
            Commit(current);
            if (_redo.Count == 0) return null;
            UndoEntry entry = _redo[_redo.Count - 1];
            _redo.RemoveAt(_redo.Count - 1);
            if (entry.Delta != null)
            {
                entry.Delta.ApplyAfter(current);
                _undo.Add(new UndoEntry { Delta = entry.Delta });
                return current;
            }
            _undo.Add(entry);
            return entry.After;
        }

        public void Clear()
        {
            if (_pendingWorkbook != null) _pendingWorkbook.EndChange();
            _pending = null; _pendingWorkbook = null;
            _undo.Clear(); _redo.Clear();
        }

        private void Trim()
        {
            while (_undo.Count > Limit) _undo.RemoveAt(0);
        }
    }
}

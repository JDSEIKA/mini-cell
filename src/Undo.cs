using System;
using System.Collections.Generic;

namespace MiniCell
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

        /// <summary>Celdas registradas (para acotar la memoria del historial).</summary>
        public int Count { get { return _changes.Count; } }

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
                if (change.Before.Value.Kind == ValueKind.Empty &&
                    string.IsNullOrEmpty(change.Before.Raw) && change.Before.Style == null)
                {
                    change.Sheet.Store.Remove(change.Row, change.Col);
                    continue;
                }
                change.Sheet.Store.Set(change.Row, change.Col, change.Before.Clone());
            }
            workbook.MarkFullRecalc();
        }

        public void ApplyAfter(Workbook workbook)
        {
            foreach (CellChange change in _changes)
            {
                if (change.After == null) continue;
                if (change.After.Value.Kind == ValueKind.Empty &&
                    string.IsNullOrEmpty(change.After.Raw) && change.After.Style == null)
                {
                    change.Sheet.Store.Remove(change.Row, change.Col);
                    continue;
                }
                change.Sheet.Store.Set(change.Row, change.Col, change.After.Clone());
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
        private sealed class FormulaSnapshot
        {
            public int SheetIndex;
            public long Key;
            public Cell Cell;
        }

        private sealed class SheetStructureState
        {
            public Dictionary<long, Cell> Cells;
            public Dictionary<int, float> RowHeights;
            public Dictionary<int, float> ColWidths;
            public List<int> HiddenRows;
            public List<int> HiddenCols;
            public List<MergeRange> Merges;
            public List<TableFormat> Tables;
            public List<ConditionalFormat> Conditionals;
            public List<PivotRange> Pivots;
            public List<DataValidationRule> Validations;
            public List<FilterSelection> Filters;
            public List<SheetImage> Images;
            public List<SheetChart> Charts;
            public List<SheetShape> Shapes;
            public List<SheetSlicer> Slicers;
            public int FreezeRows;
            public int FreezeCols;
            public string AutoFilterRef;

            public static SheetStructureState Capture(Sheet sheet)
            {
                SheetStructureState state = new SheetStructureState();
                state.Cells = new Dictionary<long, Cell>(sheet.Cells.Count);
                foreach (CellEntry entry in sheet.Cells.Entries)
                    state.Cells[CellStore.Key(entry.Row, entry.Col)] = entry.Cell.Clone();
                state.RowHeights = new Dictionary<int, float>(sheet.RowHeights);
                state.ColWidths = new Dictionary<int, float>(sheet.ColWidths);
                state.HiddenRows = new List<int>(sheet.HiddenRows);
                state.HiddenCols = new List<int>(sheet.HiddenCols);
                state.Merges = new List<MergeRange>();
                foreach (MergeRange merge in sheet.Merges) state.Merges.Add(merge.Clone());
                state.Tables = new List<TableFormat>();
                foreach (TableFormat table in sheet.TableFormats) state.Tables.Add(table.Clone());
                state.Conditionals = new List<ConditionalFormat>();
                foreach (ConditionalFormat conditional in sheet.ConditionalFormats)
                    state.Conditionals.Add(conditional.Clone());
                state.Pivots = new List<PivotRange>();
                foreach (PivotRange pivot in sheet.PivotRanges) state.Pivots.Add(pivot.Clone());
                state.Validations = new List<DataValidationRule>();
                foreach (DataValidationRule validation in sheet.Validations)
                    state.Validations.Add(validation.Clone());
                state.Filters = new List<FilterSelection>();
                foreach (FilterSelection filter in sheet.FilterSelections) state.Filters.Add(filter.Clone());
                state.Images = new List<SheetImage>();
                foreach (SheetImage image in sheet.Images) state.Images.Add(image.Clone());
                state.Charts = new List<SheetChart>();
                foreach (SheetChart chart in sheet.Charts) state.Charts.Add(chart.Clone());
                state.Shapes = new List<SheetShape>();
                foreach (SheetShape shape in sheet.Shapes) state.Shapes.Add(shape.Clone());
                state.Slicers = new List<SheetSlicer>();
                foreach (SheetSlicer slicer in sheet.Slicers) state.Slicers.Add(slicer.Clone());
                state.FreezeRows = sheet.FreezeRows;
                state.FreezeCols = sheet.FreezeCols;
                state.AutoFilterRef = sheet.AutoFilterRef;
                return state;
            }

            public void ApplyTo(Sheet sheet)
            {
                sheet.Store.Clear();
                foreach (KeyValuePair<long, Cell> pair in Cells)
                {
                    int row, col;
                    CellStore.DecodeKey(pair.Key, out row, out col);
                    sheet.Store.Set(row, col, pair.Value.Clone());
                }
                sheet.RowHeights.Clear();
                foreach (KeyValuePair<int, float> pair in RowHeights) sheet.RowHeights[pair.Key] = pair.Value;
                sheet.ColWidths.Clear();
                foreach (KeyValuePair<int, float> pair in ColWidths) sheet.ColWidths[pair.Key] = pair.Value;
                sheet.HiddenRows.Clear();
                foreach (int row in HiddenRows) sheet.HiddenRows.Add(row);
                sheet.HiddenCols.Clear();
                foreach (int col in HiddenCols) sheet.HiddenCols.Add(col);
                sheet.Merges.Clear();
                foreach (MergeRange merge in Merges) sheet.Merges.Add(merge.Clone());
                sheet.TableFormats.Clear();
                foreach (TableFormat table in Tables)
                {
                    TableFormat copy = table.Clone();
                    copy.Sheet = sheet;
                    sheet.TableFormats.Add(copy);
                }
                sheet.ConditionalFormats.Clear();
                foreach (ConditionalFormat conditional in Conditionals)
                    sheet.ConditionalFormats.Add(conditional.Clone());
                sheet.PivotRanges.Clear();
                foreach (PivotRange pivot in Pivots) sheet.PivotRanges.Add(pivot.Clone());
                sheet.Validations.Clear();
                foreach (DataValidationRule validation in Validations)
                    sheet.Validations.Add(validation.Clone());
                sheet.FilterSelections.Clear();
                foreach (FilterSelection filter in Filters) sheet.FilterSelections.Add(filter.Clone());
                sheet.Images.Clear();
                foreach (SheetImage image in Images) sheet.Images.Add(image.Clone());
                sheet.Charts.Clear();
                foreach (SheetChart chart in Charts) sheet.Charts.Add(chart.Clone());
                sheet.Shapes.Clear();
                foreach (SheetShape shape in Shapes) sheet.Shapes.Add(shape.Clone());
                sheet.Slicers.Clear();
                foreach (SheetSlicer slicer in Slicers) sheet.Slicers.Add(slicer.Clone());
                sheet.FreezeRows = FreezeRows;
                sheet.FreezeCols = FreezeCols;
                sheet.AutoFilterRef = AutoFilterRef;
                sheet.RebuildMergeLookup();
                sheet.RecalculateUsedRange();
                sheet.StructureDirty = true;
                sheet.MergesDirty = true;
                sheet.WidthsDirty = true;
                sheet.RowsDirty = true;
            }
        }

        private sealed class UndoEntry
        {
            public ChangeSet Delta;
            public Workbook Before;
            public Workbook After;
            public int SheetIndex = -1;
            public SheetStructureState BeforeState;
            public SheetStructureState AfterState;
            public List<FormulaSnapshot> BeforeFormulas;
            public List<FormulaSnapshot> AfterFormulas;
        }

        private readonly List<UndoEntry> _undo = new List<UndoEntry>();
        private readonly List<UndoEntry> _redo = new List<UndoEntry>();
        private ChangeSet _pending;
        private Workbook _pendingWorkbook;
        public int Limit = 50;
        public bool LastHistoryCleared { get; private set; }

        public bool CanUndo { get { return _undo.Count > 0 || (_pending != null && !_pending.IsEmpty); } }
        public bool CanRedo { get { return _redo.Count > 0; } }

        public void Push(Workbook current) { Push(current, true); }

        public void Push(Workbook current, bool fullSnapshot)
        {
            if (current == null) return;
            LastHistoryCleared = false;
            Commit(current);
            if (fullSnapshot)
            {
                long cells = 0;
                foreach (Sheet s in current.Sheets) cells += s.Cells.Count;
                if (cells > MaxHistoryCells)
                {
                    _undo.Clear(); _redo.Clear(); LastHistoryCleared = true; return;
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

        public bool PushStructure(Workbook current, Sheet activeSheet)
        {
            if (current == null || activeSheet == null) return false;
            Commit(current);
            int index = current.Sheets.IndexOf(activeSheet);
            if (index < 0) return false;
            UndoEntry entry = new UndoEntry
            {
                SheetIndex = index,
                BeforeState = SheetStructureState.Capture(activeSheet),
                BeforeFormulas = CaptureFormulas(current)
            };
            _undo.Add(entry);
            Trim();
            _redo.Clear();
            return true;
        }

        /// <summary>Descarta la última instantánea estructural si la operación no cambió nada.</summary>
        public void DiscardLastStructure()
        {
            if (_undo.Count == 0) return;
            UndoEntry entry = _undo[_undo.Count - 1];
            if (entry.BeforeState == null) return;
            _undo.RemoveAt(_undo.Count - 1);
        }

        private static List<FormulaSnapshot> CaptureFormulas(Workbook current)
        {
            List<FormulaSnapshot> list = new List<FormulaSnapshot>();
            for (int i = 0; i < current.Sheets.Count; i++)
            {
                Sheet sheet = current.Sheets[i];
                foreach (KeyValuePair<long, Cell> pair in sheet.Cells)
                    if (pair.Value != null && pair.Value.IsFormula)
                        list.Add(new FormulaSnapshot
                        {
                            SheetIndex = i,
                            Key = pair.Key,
                            Cell = pair.Value.Clone()
                        });
            }
            return list;
        }

        private static void RestoreFormulas(Workbook current, List<FormulaSnapshot> formulas,
                                           int skipSheetIndex)
        {
            if (formulas == null) return;
            foreach (FormulaSnapshot snapshot in formulas)
            {
                if (snapshot.SheetIndex == skipSheetIndex) continue;
                if (snapshot.SheetIndex < 0 || snapshot.SheetIndex >= current.Sheets.Count) continue;
                int row, col;
                CellStore.DecodeKey(snapshot.Key, out row, out col);
                current.Sheets[snapshot.SheetIndex].Store.Set(row, col, snapshot.Cell.Clone());
            }
        }

        private static void RestoreSheet(Workbook current, UndoEntry entry, bool before)
        {
            int index = entry.SheetIndex;
            if (index < 0 || index >= current.Sheets.Count) return;
            SheetStructureState state = before ? entry.BeforeState : entry.AfterState;
            if (state == null) return;
            state.ApplyTo(current.Sheets[index]);
            current.ActiveSheetIndex = index;
            RestoreFormulas(current, before ? entry.BeforeFormulas : entry.AfterFormulas, index);
            current.MarkFullRecalc();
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
            if (entry.SheetIndex >= 0)
            {
                entry.AfterState = SheetStructureState.Capture(current.Sheets[entry.SheetIndex]);
                entry.AfterFormulas = CaptureFormulas(current);
                RestoreSheet(current, entry, true);
                _redo.Add(entry);
                Trim();
                return current;
            }
            if (entry.Delta != null)
            {
                entry.Delta.ApplyBefore(current);
                _redo.Add(new UndoEntry { Delta = entry.Delta });
                Trim();
                return current;
            }
            entry.After = current.Clone();
            _redo.Add(entry);
            Trim();
            return entry.Before;
        }

        public Workbook Redo(Workbook current)
        {
            Commit(current);
            if (_redo.Count == 0) return null;
            UndoEntry entry = _redo[_redo.Count - 1];
            _redo.RemoveAt(_redo.Count - 1);
            if (entry.SheetIndex >= 0)
            {
                RestoreSheet(current, entry, false);
                _undo.Add(entry);
                Trim();
                return current;
            }
            if (entry.Delta != null)
            {
                entry.Delta.ApplyAfter(current);
                _undo.Add(new UndoEntry { Delta = entry.Delta });
                Trim();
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

        /// <summary>
        /// Celdas que puede retener el historial. Un pegado de 100.000 celdas
        /// guarda dos clones por celda; sin tope, varias operaciones grandes
        /// crecen sin límite.
        /// </summary>
        private const long MaxHistoryCells = 300000;

        private static long EstimateCells(UndoEntry entry)
        {
            if (entry == null) return 0;
            if (entry.Delta != null) return entry.Delta.Count;
            if (entry.BeforeState != null) return entry.BeforeState.Cells.Count;
            long cells = 0;
            if (entry.Before != null)
                foreach (Sheet sheet in entry.Before.Sheets) cells += sheet.Cells.Count;
            if (entry.After != null)
                foreach (Sheet sheet in entry.After.Sheets) cells += sheet.Cells.Count;
            return cells;
        }

        private void TrimList(List<UndoEntry> list)
        {
            while (list.Count > Limit) list.RemoveAt(0);
            long cells = 0;
            foreach (UndoEntry entry in list) cells += EstimateCells(entry);
            while (list.Count > 1 && cells > MaxHistoryCells)
            {
                cells -= EstimateCells(list[0]);
                list.RemoveAt(0);
            }
            if (list.Count == 1 && cells > MaxHistoryCells) list.Clear();
        }

        private void Trim()
        {
            TrimList(_undo);
            TrimList(_redo);
        }
    }
}

using System;
using System.Collections.Generic;

namespace CalcRapido
{
    /// <summary>
    /// Índice de precedentes de las fórmulas. Las aristas se guardan por
    /// coordenada (hoja, fila, columna) y no por objeto <see cref="Cell"/>: así
    /// una fórmula que apunta a una celda vacía se entera de cuándo esa celda
    /// se crea o se borra. Los rangos se indexan por columna y se recortan al
    /// rango usado, de modo que una referencia como A:A no obliga a un
    /// recálculo completo.
    /// </summary>
    internal sealed class DependencyGraph
    {
        private const int MaxIndexedColumnsPerRange = 1024;
        private const int MaxPrecedentRangeArea = 1000;

        internal struct CellKey : IEquatable<CellKey>
        {
            public readonly Sheet Sheet;
            public readonly int Row;
            public readonly int Col;

            public CellKey(Sheet sheet, int row, int col)
            {
                Sheet = sheet; Row = row; Col = col;
            }

            public bool Equals(CellKey other)
            {
                return ReferenceEquals(Sheet, other.Sheet) && Row == other.Row && Col == other.Col;
            }

            public override bool Equals(object obj)
            {
                return obj is CellKey && Equals((CellKey)obj);
            }

            public override int GetHashCode()
            {
                unchecked
                {
                    int hash = Sheet == null ? 0 : Sheet.GetHashCode();
                    hash = hash * 397 + Row;
                    hash = hash * 397 + Col;
                    return hash;
                }
            }
        }

        internal sealed class CellLocation
        {
            public Sheet Sheet;
            public int Row;
            public int Col;
            public Cell Cell;
            public readonly List<CellLocation> Precedents = new List<CellLocation>();
        }

        private sealed class RangeEdge
        {
            public Sheet Sheet;
            public int Row1, Col1, Row2, Col2;
            public CellLocation Target;
        }

        private readonly Dictionary<CellKey, List<CellLocation>> _cellEdges =
            new Dictionary<CellKey, List<CellLocation>>();
        private readonly Dictionary<CellKey, CellLocation> _locations =
            new Dictionary<CellKey, CellLocation>();
        private readonly Dictionary<Sheet, Dictionary<int, List<RangeEdge>>> _rangesByColumn =
            new Dictionary<Sheet, Dictionary<int, List<RangeEdge>>>();
        private readonly Dictionary<Sheet, List<RangeEdge>> _wideRanges =
            new Dictionary<Sheet, List<RangeEdge>>();
        private readonly Dictionary<Sheet, Dictionary<int, List<CellLocation>>> _formulasByColumn =
            new Dictionary<Sheet, Dictionary<int, List<CellLocation>>>();
        private readonly Dictionary<Sheet, int> _clipRows = new Dictionary<Sheet, int>();
        private readonly Dictionary<Sheet, int> _clipCols = new Dictionary<Sheet, int>();

        public readonly List<CellLocation> Formulas = new List<CellLocation>();
        public readonly List<CellLocation> Volatiles = new List<CellLocation>();
        private readonly HashSet<CellLocation> _volatileSet = new HashSet<CellLocation>();
        public bool Unsafe;

        public static DependencyGraph Build(Workbook wb)
        {
            if (wb == null) return new DependencyGraph();
            return new Builder(wb).Complete();
        }

        /// <summary>
        /// Construye el grafo por tandas: primero recorre las celdas hoja a hoja
        /// y luego extrae los precedentes fórmula a fórmula. Así la interfaz
        /// puede seguir respondiendo mientras se prepara un libro grande.
        /// </summary>
        internal sealed class Builder
        {
            private readonly Workbook _wb;
            private readonly DependencyGraph _graph = new DependencyGraph();
            private int _sheetIndex;
            private Sheet _sheet;
            private IEnumerator<CellEntry> _entries;
            private bool _locationsDone;
            private int _formulaIndex;

            public Builder(Workbook wb) { _wb = wb; }

            public int FormulaCount { get { return _graph.Formulas.Count; } }
            public int Processed { get { return _formulaIndex; } }

            /// <summary>Avanza un poco; true cuando el grafo está completo.</summary>
            public bool Step(int budget)
            {
                if (!_locationsDone)
                {
                    while (true)
                    {
                        if (_entries == null)
                        {
                            if (_sheetIndex >= _wb.Sheets.Count) break;
                            _sheet = _wb.Sheets[_sheetIndex++];
                            _graph.BeginSheet(_sheet);
                            _entries = _sheet.Cells.Entries.GetEnumerator();
                        }
                        int cellLimit = Math.Max(200, budget * 50);
                        int processed = 0;
                        while (processed < cellLimit && _entries.MoveNext())
                        {
                            _graph.AddCell(_sheet, _entries.Current);
                            processed++;
                        }
                        if (processed < cellLimit)
                        {
                            _entries.Dispose();
                            _entries = null;
                            continue;
                        }
                        return false;   // presupuesto de celdas agotado
                    }
                    _graph.SortFormulaColumns();
                    _locationsDone = true;
                }
                int limit = _formulaIndex + Math.Max(1, budget);
                while (_formulaIndex < _graph.Formulas.Count && _formulaIndex < limit)
                    _graph.CollectFormula(_graph.Formulas[_formulaIndex++]);
                return _formulaIndex >= _graph.Formulas.Count;
            }

            public DependencyGraph Complete()
            {
                while (!Step(2000)) { }
                // El grafo es la verdad: repara el contador del libro.
                if (_wb != null)
                {
                    _wb.FormulaCount = _graph.Formulas.Count;
                    _wb.FormulaCountDirty = false;
                }
                return _graph;
            }
        }

        internal void AddSheet(Sheet sheet)
        {
            BeginSheet(sheet);
            foreach (CellEntry entry in sheet.Cells.Entries) AddCell(sheet, entry);
        }

        internal void BeginSheet(Sheet sheet)
        {
            int clipRow = sheet.UsedMaxRow;
            int clipCol = sheet.UsedMaxCol;
            if (clipRow < 0) clipRow = 0;
            if (clipCol < 0) clipCol = 0;
            _clipRows[sheet] = clipRow;
            _clipCols[sheet] = clipCol;
        }

        internal void AddCell(Sheet sheet, CellEntry entry)
        {
            {
                Cell cell = entry.Cell;
                if (cell == null || !cell.IsFormula) return;
                CellLocation location = new CellLocation();
                location.Sheet = sheet;
                location.Row = entry.Row;
                location.Col = entry.Col;
                location.Cell = cell;
                Formulas.Add(location);
                _locations[new CellKey(sheet, entry.Row, entry.Col)] = location;
                Dictionary<int, List<CellLocation>> byCol;
                if (!_formulasByColumn.TryGetValue(sheet, out byCol))
                {
                    byCol = new Dictionary<int, List<CellLocation>>();
                    _formulasByColumn[sheet] = byCol;
                }
                List<CellLocation> column;
                if (!byCol.TryGetValue(entry.Col, out column))
                {
                    column = new List<CellLocation>();
                    byCol[entry.Col] = column;
                }
                column.Add(location);
            }
        }

        internal void SortFormulaColumns()
        {
            foreach (Dictionary<int, List<CellLocation>> byCol in _formulasByColumn.Values)
                foreach (List<CellLocation> column in byCol.Values)
                    column.Sort(delegate(CellLocation a, CellLocation b) { return a.Row.CompareTo(b.Row); });
        }

        /// <summary>Mayor fila del rango usado que se modeló para esa hoja.</summary>
        public int ClipRow(Sheet sheet)
        {
            int value;
            return _clipRows.TryGetValue(sheet, out value) ? value : Limits.MaxRows - 1;
        }

        public int ClipCol(Sheet sheet)
        {
            int value;
            return _clipCols.TryGetValue(sheet, out value) ? value : Limits.MaxCols - 1;
        }

        /// <summary>
        /// Cierto cuando la celda cae fuera del rango usado con el que se
        /// construyó el grafo: hay que reconstruirlo para no perder aristas.
        /// </summary>
        public bool IsOutsideModel(Sheet sheet, int row, int col)
        {
            return row > ClipRow(sheet) || col > ClipCol(sheet);
        }

        internal void CollectFormula(CellLocation target)
        {
            FormulaNode node = target.Cell.Ast;
            if (node == null)
            {
                try { node = FormulaEngine.ParseInternal(target.Cell.Formula); }
                catch { Unsafe = true; return; }
                target.Cell.Ast = node;
                target.Cell.AstReady = true;
            }
            Collect(node, target.Sheet, target);
        }

        private void AddCellEdge(CellKey key, CellLocation target)
        {
            List<CellLocation> list;
            if (!_cellEdges.TryGetValue(key, out list))
            {
                list = new List<CellLocation>();
                _cellEdges[key] = list;
            }
            list.Add(target);
        }

        private void Collect(FormulaNode node, Sheet currentSheet, CellLocation target)
        {
            if (node == null) { Unsafe = true; return; }
            RefNode reference = node as RefNode;
            if (reference != null)
            {
                Sheet sheet = string.IsNullOrEmpty(reference.SheetName)
                    ? currentSheet : target.Sheet.Workbook.FindSheet(reference.SheetName);
                if (sheet == null) { Unsafe = true; return; }
                CellKey key = new CellKey(sheet, reference.Row, reference.Col);
                AddCellEdge(key, target);
                CellLocation precedent;
                if (_locations.TryGetValue(key, out precedent)) target.Precedents.Add(precedent);
                return;
            }
            RangeNode range = node as RangeNode;
            if (range != null) { CollectRange(range, currentSheet, target); return; }
            NameNode name = node as NameNode;
            if (name != null) { Unsafe = true; return; }
            FunctionNode function = node as FunctionNode;
            if (function != null)
            {
                string upper = (function.Name ?? "").ToUpperInvariant();
                if (upper == "INDIRECT" || upper == "INDIRECTO" ||
                    upper == "OFFSET" || upper == "DESREF")
                    Unsafe = true;
                else if (IsVolatile(upper) && _volatileSet.Add(target))
                    Volatiles.Add(target);
                foreach (FormulaNode arg in function.Args) Collect(arg, currentSheet, target);
                return;
            }
            UnaryNode unary = node as UnaryNode;
            if (unary != null) { Collect(unary.Operand, currentSheet, target); return; }
            PercentNode percent = node as PercentNode;
            if (percent != null) { Collect(percent.Operand, currentSheet, target); return; }
            BinaryNode binary = node as BinaryNode;
            if (binary != null)
            {
                Collect(binary.Left, currentSheet, target);
                Collect(binary.Right, currentSheet, target);
                return;
            }
        }

        /// <summary>
        /// Funciones que Excel recalcula en cada edición. Se marcan como
        /// sucias siempre, en vez de desactivar el recálculo incremental.
        /// </summary>
        public static bool IsVolatile(string upperName)
        {
            switch (upperName)
            {
                case "HOY":
                case "TODAY":
                case "AHORA":
                case "NOW":
                case "ALEATORIO":
                case "RAND":
                case "RANDOM":
                case "ALEATORIO.ENTRE":
                case "RANDBETWEEN":
                    return true;
                default:
                    return false;
            }
        }

        private void CollectRange(RangeNode range, Sheet currentSheet, CellLocation target)
        {
            Sheet sheet = string.IsNullOrEmpty(range.SheetName)
                ? currentSheet : target.Sheet.Workbook.FindSheet(range.SheetName);
            if (sheet == null ||
                (!string.IsNullOrEmpty(range.EndSheetName) &&
                 !string.Equals(range.EndSheetName, range.SheetName, StringComparison.OrdinalIgnoreCase)))
            {
                Unsafe = true;
                return;
            }
            int row1 = Math.Max(0, Math.Min(range.R1, range.R2));
            int row2 = Math.Min(ClipRow(sheet), Math.Max(range.R1, range.R2));
            int col1 = Math.Max(0, Math.Min(range.C1, range.C2));
            int col2 = Math.Min(ClipCol(sheet), Math.Max(range.C1, range.C2));
            if (row1 > row2 || col1 > col2) return;

            RangeEdge edge = new RangeEdge();
            edge.Sheet = sheet;
            edge.Row1 = row1; edge.Col1 = col1;
            edge.Row2 = row2; edge.Col2 = col2;
            edge.Target = target;

            if (col2 - col1 + 1 <= MaxIndexedColumnsPerRange)
            {
                Dictionary<int, List<RangeEdge>> byCol;
                if (!_rangesByColumn.TryGetValue(sheet, out byCol))
                {
                    byCol = new Dictionary<int, List<RangeEdge>>();
                    _rangesByColumn[sheet] = byCol;
                }
                for (int col = col1; col <= col2; col++)
                {
                    List<RangeEdge> list;
                    if (!byCol.TryGetValue(col, out list))
                    {
                        list = new List<RangeEdge>();
                        byCol[col] = list;
                    }
                    list.Add(edge);
                }
            }
            else
            {
                List<RangeEdge> wide;
                if (!_wideRanges.TryGetValue(sheet, out wide))
                {
                    wide = new List<RangeEdge>();
                    _wideRanges[sheet] = wide;
                }
                wide.Add(edge);
            }

            // Precedentes para el orden topológico: solo las fórmulas que caen
            // dentro del rango, localizadas por columna. En un rango enorme el
            // coste sería O(fórmulas × celdas): no se registran y se confía en
            // la evaluación bajo demanda, que sigue dando el mismo resultado.
            long area = (long)(row2 - row1 + 1) * (col2 - col1 + 1);
            if (area > MaxPrecedentRangeArea) return;
            Dictionary<int, List<CellLocation>> columns;
            if (!_formulasByColumn.TryGetValue(sheet, out columns)) return;
            foreach (KeyValuePair<int, List<CellLocation>> pair in columns)
            {
                if (pair.Key < col1 || pair.Key > col2) continue;
                List<CellLocation> list = pair.Value;
                int index = LowerBound(list, row1);
                for (; index < list.Count && list[index].Row <= row2; index++)
                    target.Precedents.Add(list[index]);
            }
        }

        private static int LowerBound(List<CellLocation> list, int row)
        {
            int low = 0;
            int high = list.Count;
            while (low < high)
            {
                int mid = low + ((high - low) >> 1);
                if (list[mid].Row < row) low = mid + 1;
                else high = mid;
            }
            return low;
        }

        public List<CellLocation> TopologicalOrder(IEnumerable<CellLocation> subset)
        {
            List<CellLocation> ordered = new List<CellLocation>();
            HashSet<CellLocation> members = new HashSet<CellLocation>();
            if (subset != null) foreach (CellLocation location in subset) if (location != null) members.Add(location);
            if (members.Count == 0) return ordered;
            Dictionary<CellLocation, int> indegree = new Dictionary<CellLocation, int>();
            Dictionary<CellLocation, List<CellLocation>> next =
                new Dictionary<CellLocation, List<CellLocation>>();
            foreach (CellLocation location in members)
            {
                indegree[location] = 0;
                next[location] = new List<CellLocation>();
            }
            foreach (CellLocation location in members)
                foreach (CellLocation precedent in location.Precedents)
                {
                    if (!members.Contains(precedent)) continue;
                    indegree[location] = indegree[location] + 1;
                    next[precedent].Add(location);
                }
            Queue<CellLocation> ready = new Queue<CellLocation>();
            foreach (KeyValuePair<CellLocation, int> pair in indegree)
                if (pair.Value == 0) ready.Enqueue(pair.Key);
            while (ready.Count > 0)
            {
                CellLocation location = ready.Dequeue();
                ordered.Add(location);
                foreach (CellLocation dependent in next[location])
                {
                    indegree[dependent] = indegree[dependent] - 1;
                    if (indegree[dependent] == 0) ready.Enqueue(dependent);
                }
            }
            // Ciclos: se añaden al final para que el evaluador los trate con
            // su detección de referencias circulares.
            HashSet<CellLocation> seen = new HashSet<CellLocation>(ordered);
            foreach (CellLocation location in members)
                if (!seen.Contains(location)) ordered.Add(location);
            return ordered;
        }

        public HashSet<CellLocation> Expand(IEnumerable<CellLocation> dirty)
        {
            HashSet<CellLocation> affected = new HashSet<CellLocation>();
            Queue<CellLocation> queue = new Queue<CellLocation>();
            foreach (CellLocation location in dirty)
            {
                if (location == null) continue;
                queue.Enqueue(location);
                CellLocation own;
                if (_locations.TryGetValue(new CellKey(location.Sheet, location.Row, location.Col), out own))
                    affected.Add(own);
            }
            while (queue.Count > 0)
            {
                CellLocation dirtyCell = queue.Dequeue();
                List<CellLocation> direct;
                if (_cellEdges.TryGetValue(new CellKey(dirtyCell.Sheet, dirtyCell.Row, dirtyCell.Col), out direct))
                {
                    foreach (CellLocation target in direct)
                        if (affected.Add(target)) queue.Enqueue(target);
                }
                Dictionary<int, List<RangeEdge>> byCol;
                if (_rangesByColumn.TryGetValue(dirtyCell.Sheet, out byCol))
                {
                    List<RangeEdge> edges;
                    if (byCol.TryGetValue(dirtyCell.Col, out edges))
                    {
                        foreach (RangeEdge edge in edges)
                        {
                            if (dirtyCell.Row < edge.Row1 || dirtyCell.Row > edge.Row2) continue;
                            if (affected.Add(edge.Target)) queue.Enqueue(edge.Target);
                        }
                    }
                }
                List<RangeEdge> wide;
                if (_wideRanges.TryGetValue(dirtyCell.Sheet, out wide))
                {
                    foreach (RangeEdge edge in wide)
                    {
                        if (dirtyCell.Col < edge.Col1 || dirtyCell.Col > edge.Col2) continue;
                        if (dirtyCell.Row < edge.Row1 || dirtyCell.Row > edge.Row2) continue;
                        if (affected.Add(edge.Target)) queue.Enqueue(edge.Target);
                    }
                }
            }
            return affected;
        }
    }
}

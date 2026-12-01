using System;
using System.Collections.Generic;

namespace CalcRapido
{
    /// <summary>
    /// Índice de precedentes de las fórmulas. No guarda un nodo por celda:
    /// guarda una arista por celda referenciada y una arista por rango, de modo
    /// que una edición solo propaga el subgrafo afectado.
    /// </summary>
    internal sealed class DependencyGraph
    {
        internal sealed class CellLocation
        {
            public Sheet Sheet;
            public int Row;
            public int Col;
            public Cell Cell;
            public readonly List<Cell> PrecedentCells = new List<Cell>();
            public readonly List<CellLocation> Precedents = new List<CellLocation>();
        }

        private sealed class RangeEdge
        {
            public Sheet Sheet;
            public int Row1, Col1, Row2, Col2;
            public CellLocation Target;
        }

        private readonly Dictionary<Cell, List<CellLocation>> _cellEdges =
            new Dictionary<Cell, List<CellLocation>>();
        private readonly List<RangeEdge> _rangeEdges = new List<RangeEdge>();
        private readonly Dictionary<Cell, CellLocation> _locations =
            new Dictionary<Cell, CellLocation>();
        public readonly List<CellLocation> Formulas = new List<CellLocation>();
        public bool Unsafe;

        public static DependencyGraph Build(Workbook wb)
        {
            DependencyGraph graph = new DependencyGraph();
            if (wb == null) return graph;
            foreach (Sheet sheet in wb.Sheets)
            {
                foreach (KeyValuePair<long, Cell> pair in sheet.Cells)
                {
                    Cell cell = pair.Value;
                    if (cell == null || !cell.IsFormula) continue;
                    int row = (int)(pair.Key >> 14);
                    int col = (int)(pair.Key & 0x3FFF);
                    CellLocation location = new CellLocation
                    {
                        Sheet = sheet, Row = row, Col = col, Cell = cell
                    };
                    graph.Formulas.Add(location);
                    graph._locations[cell] = location;
                }
            }
            foreach (CellLocation location in graph.Formulas)
                graph.CollectFormula(location);
            foreach (CellLocation location in graph.Formulas)
                foreach (Cell precedent in location.PrecedentCells)
                {
                    CellLocation target;
                    if (graph._locations.TryGetValue(precedent, out target))
                        location.Precedents.Add(target);
                }
            return graph;
        }

        private void CollectFormula(CellLocation target)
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

        private void AddCellEdge(Cell cell, CellLocation target)
        {
            if (cell == null) return;
            List<CellLocation> list;
            if (!_cellEdges.TryGetValue(cell, out list))
            {
                list = new List<CellLocation>();
                _cellEdges[cell] = list;
            }
            list.Add(target);
            target.PrecedentCells.Add(cell);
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
                AddCellEdge(sheet.GetCell(reference.Row, reference.Col), target);
                return;
            }
            RangeNode range = node as RangeNode;
            if (range != null)
            {
                Sheet sheet = string.IsNullOrEmpty(range.SheetName)
                    ? currentSheet : target.Sheet.Workbook.FindSheet(range.SheetName);
                if (sheet == null || (!string.IsNullOrEmpty(range.EndSheetName) && range.EndSheetName != range.SheetName))
                {
                    Unsafe = true;
                    return;
                }
                _rangeEdges.Add(new RangeEdge
                {
                    Sheet = sheet, Row1 = range.R1, Col1 = range.C1,
                    Row2 = range.R2, Col2 = range.C2, Target = target
                });
                long area = (long)(range.R2 - range.R1 + 1) * (range.C2 - range.C1 + 1);
                if (area <= 200000)
                {
                    for (int row = range.R1; row <= range.R2; row++)
                        for (int col = range.C1; col <= range.C2; col++)
                        {
                            Cell cell = sheet.GetCell(row, col);
                            if (cell != null && cell.IsFormula) target.PrecedentCells.Add(cell);
                        }
                }
                else Unsafe = true;
                return;
            }
            NameNode name = node as NameNode;
            if (name != null) { Unsafe = true; return; }
            FunctionNode function = node as FunctionNode;
            if (function != null)
            {
                string upper = (function.Name ?? "").ToUpperInvariant();
                if (upper == "INDIRECT" || upper == "INDIRECTO" ||
                    upper == "OFFSET" || upper == "DESREF" ||
                    upper == "RAND" || upper == "RANDOM" ||
                    upper == "NOW" || upper == "AHORA" ||
                    upper == "TODAY" || upper == "HOY")
                    Unsafe = true;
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
                if (location == null || location.Cell == null) continue;
                queue.Enqueue(location);
                CellLocation own;
                if (_locations.TryGetValue(location.Cell, out own)) affected.Add(own);
            }
            while (queue.Count > 0)
            {
                CellLocation dirtyCell = queue.Dequeue();
                List<CellLocation> direct;
                if (_cellEdges.TryGetValue(dirtyCell.Cell, out direct))
                {
                    foreach (CellLocation target in direct)
                        if (affected.Add(target)) queue.Enqueue(target);
                }
                foreach (RangeEdge edge in _rangeEdges)
                {
                    if (edge.Sheet != dirtyCell.Sheet) continue;
                    if (dirtyCell.Row >= edge.Row1 && dirtyCell.Row <= edge.Row2 &&
                        dirtyCell.Col >= edge.Col1 && dirtyCell.Col <= edge.Col2)
                    {
                        if (affected.Add(edge.Target)) queue.Enqueue(edge.Target);
                    }
                }
            }
            return affected;
        }
    }
}

using System;
using System.Collections.Generic;
using Matrix = CalcRapido.Builtins.Matrix;

namespace CalcRapido
{
    /// <summary>Matrices dinamicas: LAMBDA y las funciones que la consumen.</summary>
    internal static class DynamicFunctions
    {
        private static readonly Random Rng = new Random();
        private static readonly object RngLock = new object();
        private static double NextRandom() { lock (RngLock) return Rng.NextDouble(); }

        private static CellValue Fail(CellValue err)
        {
            return err.IsError ? err : CellValue.FromError(Errors.Value);
        }

        private static bool Num(FunctionNode n, int i, EvalContext ctx, ref CellValue err, out double v)
        {
            return Builtins.GetNumber(n, i, ctx, out v, out err);
        }

        private static bool Opt(FunctionNode n, int i, EvalContext ctx, ref CellValue err, ref double v)
        {
            if (n.Args.Count <= i) return true;
            return Builtins.GetNumber(n, i, ctx, out v, out err);
        }

        private static bool TryLambda(FormulaNode node, out string[] names, out FormulaNode body)
        {
            names = null; body = null;
            FunctionNode fn = node as FunctionNode;
            if (fn == null || !string.Equals(fn.Name, "LAMBDA", StringComparison.OrdinalIgnoreCase)) return false;
            if (fn.Args.Count < 2) return false;
            names = new string[fn.Args.Count - 1];
            for (int i = 0; i < names.Length; i++)
            {
                NameNode nn = fn.Args[i] as NameNode;
                if (nn == null) return false;
                names[i] = nn.Name;
            }
            body = fn.Args[fn.Args.Count - 1];
            return true;
        }

        internal static CellValue CallLambdaPublic(string[] names, FormulaNode body, CellValue[] args, EvalContext ctx)
        {
            return CallLambda(names, body, args, ctx);
        }
        private static CellValue CallLambda(string[] names, FormulaNode body, CellValue[] args, EvalContext ctx)
        {
            Dictionary<string, CellValue> previous = new Dictionary<string, CellValue>(StringComparer.OrdinalIgnoreCase);
            try
            {
                for (int i = 0; i < names.Length && i < args.Length; i++)
                {
                    if (!previous.ContainsKey(names[i]))
                        previous[names[i]] = ctx.Variables.ContainsKey(names[i]) ? ctx.Variables[names[i]] : CellValue.Empty;
                    ctx.Variables[names[i]] = args[i];
                }
                return body.Eval(ctx);
            }
            finally
            {
                foreach (KeyValuePair<string, CellValue> kv in previous) ctx.Variables[kv.Key] = kv.Value;
            }
        }

        private static bool IsIgnored(CellValue v, double ignore)
        {
            if (ignore == 1 && v.Kind == ValueKind.Empty) return true;
            if (ignore == 2 && v.IsError) return true;
            if (ignore == 3 && (v.Kind == ValueKind.Empty || v.IsError)) return true;
            return false;
        }

        private static CellValue Filled(Matrix m, CellValue pad)
        {
            return Builtins.FromMatrix(m);
        }

        public static CellValue FnLambda(FunctionNode n, EvalContext ctx)
        {
            return CellValue.FromError(Errors.Value);
        }

        public static CellValue FnToRow(FunctionNode n, EvalContext ctx)
        {
            return Flatten(n, ctx, true);
        }

        public static CellValue FnToCol(FunctionNode n, EvalContext ctx)
        {
            return Flatten(n, ctx, false);
        }

        private static CellValue Flatten(FunctionNode n, EvalContext ctx, bool toRow)
        {
            if (Builtins.WrongArgs(n, 1, 3)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty;
            CellValue source = Builtins.Arg(n, 0, ctx);
            if (source.IsError) return source;
            Matrix m = Builtins.ToMatrix(source, ctx);
            double ignore = 0, byCol = 0;
            if (!Opt(n, 1, ctx, ref err, ref ignore)) return err;
            if (!Opt(n, 2, ctx, ref err, ref byCol)) return err;
            List<CellValue> values = new List<CellValue>();
            if (byCol != 0)
            {
                for (int c = 0; c < m.Cols; c++)
                    for (int r = 0; r < m.Rows; r++)
                    {
                        CellValue v = m.At(r, c);
                        if (!IsIgnored(v, ignore)) values.Add(v);
                    }
            }
            else
            {
                for (int r = 0; r < m.Rows; r++)
                    for (int c = 0; c < m.Cols; c++)
                    {
                        CellValue v = m.At(r, c);
                        if (!IsIgnored(v, ignore)) values.Add(v);
                    }
            }
            Matrix result = new Matrix();
            result.Rows = toRow ? 1 : values.Count;
            result.Cols = toRow ? values.Count : 1;
            result.Cells.AddRange(values);
            return Builtins.FromMatrix(result);
        }

        public static CellValue FnWrapRows(FunctionNode n, EvalContext ctx)
        {
            return Wrap(n, ctx, true);
        }

        public static CellValue FnWrapCols(FunctionNode n, EvalContext ctx)
        {
            return Wrap(n, ctx, false);
        }

        private static CellValue Wrap(FunctionNode n, EvalContext ctx, bool rows)
        {
            if (Builtins.WrongArgs(n, 2, 3)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty;
            CellValue source = Builtins.Arg(n, 0, ctx);
            if (source.IsError) return source;
            Matrix flat = Builtins.ToMatrix(source, ctx);
            double count;
            if (!Num(n, 1, ctx, ref err, out count)) return err;
            int wrap = (int)Math.Truncate(count);
            if (wrap < 1) return CellValue.FromError(Errors.Num);
            CellValue pad = CellValue.FromError(Errors.NA);
            if (n.Args.Count >= 3) pad = Builtins.Arg(n, 2, ctx);
            int total = flat.Rows * flat.Cols;
            int lines = (total + wrap - 1) / wrap;
            Matrix result = new Matrix();
            result.Rows = rows ? lines : wrap;
            result.Cols = rows ? wrap : lines;
            int line = rows ? result.Cols : result.Rows;
            int perLine = rows ? result.Rows : result.Cols;
            for (int i = 0; i < result.Rows * result.Cols; i++) result.Cells.Add(pad);
            for (int i = 0; i < total; i++)
            {
                int r0 = i / flat.Cols, c0 = i % flat.Cols;
                int pos = i;
                if (rows)
                {
                    int rr = pos % lines;
                    int cc = pos / lines;
                    result.Cells[rr * result.Cols + cc] = flat.At(r0, c0);
                }
                else
                {
                    int rr = pos % wrap;
                    int cc = pos / wrap;
                    result.Cells[rr * result.Cols + cc] = flat.At(r0, c0);
                }
            }
            return Builtins.FromMatrix(result);
        }

        public static CellValue FnChooseRows(FunctionNode n, EvalContext ctx)
        {
            return Choose(n, ctx, true);
        }

        public static CellValue FnChooseCols(FunctionNode n, EvalContext ctx)
        {
            return Choose(n, ctx, false);
        }

        private static CellValue Choose(FunctionNode n, EvalContext ctx, bool rows)
        {
            if (Builtins.WrongArgs(n, 2, 255)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty;
            CellValue source = Builtins.Arg(n, 0, ctx);
            if (source.IsError) return source;
            Matrix m = Builtins.ToMatrix(source, ctx);
            int limit = rows ? m.Rows : m.Cols;
            List<int> picks = new List<int>();
            for (int i = 1; i < n.Args.Count; i++)
            {
                double d;
                if (!Num(n, i, ctx, ref err, out d)) return err;
                int idx = (int)Math.Truncate(d);
                if (idx == 0 || Math.Abs(idx) > limit) return CellValue.FromError(Errors.Num);
                picks.Add(idx > 0 ? idx - 1 : limit + idx);
            }
            Matrix result = new Matrix();
            result.Rows = rows ? picks.Count : m.Rows;
            result.Cols = rows ? m.Cols : picks.Count;
            for (int r = 0; r < result.Rows; r++)
                for (int c = 0; c < result.Cols; c++)
                {
                    int rr = rows ? picks[r] : r;
                    int cc = rows ? c : picks[c];
                    result.Cells.Add(m.At(rr, cc));
                }
            return Builtins.FromMatrix(result);
        }

        public static CellValue FnExpand(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 2, 4)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty;
            CellValue source = Builtins.Arg(n, 0, ctx);
            if (source.IsError) return source;
            Matrix m = Builtins.ToMatrix(source, ctx);
            double rowsD, colsD = m.Cols;
            if (!Num(n, 1, ctx, ref err, out rowsD)) return err;
            if (!Opt(n, 2, ctx, ref err, ref colsD)) return err;
            int rows = (int)Math.Truncate(rowsD), cols = (int)Math.Truncate(colsD);
            if (rows < m.Rows || cols < m.Cols) return CellValue.FromError(Errors.Value);
            if ((long)rows * cols > 1000000) return CellValue.FromError(Errors.Value);
            CellValue pad = CellValue.FromError(Errors.NA);
            if (n.Args.Count >= 4) pad = Builtins.Arg(n, 3, ctx);
            Matrix result = new Matrix { Rows = rows, Cols = cols };
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < cols; c++)
                    result.Cells.Add(r < m.Rows && c < m.Cols ? m.At(r, c) : pad);
            return Builtins.FromMatrix(result);
        }

        public static CellValue FnRandArray(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 0, 5)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty;
            double rowsD = 1, colsD = 1, min = 0, max = 1, integer = 0;
            if (!Opt(n, 0, ctx, ref err, ref rowsD)) return err;
            if (!Opt(n, 1, ctx, ref err, ref colsD)) return err;
            if (!Opt(n, 2, ctx, ref err, ref min)) return err;
            if (!Opt(n, 3, ctx, ref err, ref max)) return err;
            if (!Opt(n, 4, ctx, ref err, ref integer)) return err;
            int rows = (int)Math.Truncate(rowsD), cols = (int)Math.Truncate(colsD);
            if (rows < 1 || cols < 1 || (long)rows * cols > 1000000) return CellValue.FromError(Errors.Value);
            if (min > max) return CellValue.FromError(Errors.Value);
            Matrix m = new Matrix { Rows = rows, Cols = cols };
            for (int i = 0; i < rows * cols; i++)
            {
                double v = min + NextRandom() * (max - min);
                if (integer != 0) v = Math.Floor(v);
                m.Cells.Add(CellValue.FromNumber(v));
            }
            return Builtins.FromMatrix(m);
        }

        public static CellValue FnMap(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 2, 3)) return CellValue.FromError(Errors.Value);
            string[] names; FormulaNode body;
            if (!TryLambda(n.Args[n.Args.Count - 1], out names, out body)) return CellValue.FromError(Errors.Value);
            List<CellValue> sources = new List<CellValue>();
            List<Matrix> matrices = new List<Matrix>();
            for (int i = 0; i < n.Args.Count - 1; i++)
            {
                CellValue v = Builtins.Arg(n, i, ctx);
                if (v.IsError) return v;
                sources.Add(v);
                matrices.Add(Builtins.ToMatrix(v, ctx));
            }
            Matrix first = matrices[0];
            for (int i = 1; i < matrices.Count; i++)
                if (matrices[i].Rows != first.Rows || matrices[i].Cols != first.Cols)
                    return CellValue.FromError(Errors.Value);
            Matrix result = new Matrix { Rows = first.Rows, Cols = first.Cols };
            for (int r = 0; r < first.Rows; r++)
                for (int c = 0; c < first.Cols; c++)
                {
                    CellValue[] args = new CellValue[matrices.Count];
                    for (int i = 0; i < matrices.Count; i++) args[i] = matrices[i].At(r, c);
                    CellValue v = CallLambda(names, body, args, ctx);
                    if (v.IsError) return v;
                    result.Cells.Add(v);
                }
            return Builtins.FromMatrix(result);
        }

        public static CellValue FnReduce(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 3, 3)) return CellValue.FromError(Errors.Value);
            string[] names; FormulaNode body;
            if (!TryLambda(n.Args[2], out names, out body)) return CellValue.FromError(Errors.Value);
            CellValue acc = Builtins.Arg(n, 0, ctx);
            if (acc.IsError) return acc;
            Matrix m = Builtins.ToMatrix(Builtins.Arg(n, 1, ctx), ctx);
            for (int r = 0; r < m.Rows; r++)
                for (int c = 0; c < m.Cols; c++)
                {
                    CellValue v = CallLambda(names, body, new CellValue[] { acc, m.At(r, c) }, ctx);
                    if (v.IsError) return v;
                    acc = v;
                }
            return acc;
        }

        public static CellValue FnScan(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 3, 3)) return CellValue.FromError(Errors.Value);
            string[] names; FormulaNode body;
            if (!TryLambda(n.Args[2], out names, out body)) return CellValue.FromError(Errors.Value);
            CellValue acc = Builtins.Arg(n, 0, ctx);
            if (acc.IsError) return acc;
            Matrix m = Builtins.ToMatrix(Builtins.Arg(n, 1, ctx), ctx);
            Matrix result = new Matrix { Rows = m.Rows, Cols = m.Cols };
            for (int r = 0; r < m.Rows; r++)
                for (int c = 0; c < m.Cols; c++)
                {
                    CellValue v = CallLambda(names, body, new CellValue[] { acc, m.At(r, c) }, ctx);
                    if (v.IsError) return v;
                    acc = v;
                    result.Cells.Add(acc);
                }
            return Builtins.FromMatrix(result);
        }

        public static CellValue FnMakeArray(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 3, 3)) return CellValue.FromError(Errors.Value);
            string[] names; FormulaNode body;
            if (!TryLambda(n.Args[2], out names, out body)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty;
            double rowsD, colsD;
            if (!Num(n, 0, ctx, ref err, out rowsD)) return err;
            if (!Num(n, 1, ctx, ref err, out colsD)) return err;
            int rows = (int)Math.Truncate(rowsD), cols = (int)Math.Truncate(colsD);
            if (rows < 1 || cols < 1 || (long)rows * cols > 1000000) return CellValue.FromError(Errors.Value);
            Matrix result = new Matrix { Rows = rows, Cols = cols };
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < cols; c++)
                {
                    CellValue v = CallLambda(names, body,
                        new CellValue[] { CellValue.FromNumber(r + 1), CellValue.FromNumber(c + 1) }, ctx);
                    if (v.IsError) return v;
                    result.Cells.Add(v);
                }
            return Builtins.FromMatrix(result);
        }

        public static CellValue FnIsOmitted(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 1)) return CellValue.FromError(Errors.Value);
            return CellValue.FromBool(false);
        }
        public static CellValue FnSortBy(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 3, 9)) return CellValue.FromError(Errors.Value);
            Matrix source = Builtins.ToMatrix(Builtins.Arg(n, 0, ctx), ctx);
            bool byCol = false;
            int end = n.Args.Count;
            if (end % 2 == 0)
            {
                CellValue last = Builtins.Arg(n, end - 1, ctx);
                if (last.Kind == ValueKind.Bool) { byCol = last.Bool; end--; }
                else if (last.Kind == ValueKind.Number) { byCol = last.Number != 0; end--; }
            }
            if (end < 3 || (end - 1) % 2 != 0) return CellValue.FromError(Errors.Value);
            int pairs = (end - 1) / 2;
            Matrix[] keys = new Matrix[pairs];
            int[] order = new int[pairs];
            bool[] transposed = new bool[pairs];
            CellValue err = CellValue.Empty;
            for (int p = 0; p < pairs; p++)
            {
                keys[p] = Builtins.ToMatrix(Builtins.Arg(n, 1 + p * 2, ctx), ctx);
                double dir;
                if (!Num(n, 2 + p * 2, ctx, ref err, out dir)) return err;
                order[p] = dir < 0 ? -1 : 1;
                int length = byCol ? source.Cols : source.Rows;
                if ((byCol ? keys[p].Cols : keys[p].Rows) == length) transposed[p] = false;
                else if ((byCol ? keys[p].Rows : keys[p].Cols) == length) transposed[p] = true;
                else return CellValue.FromError(Errors.Value);
            }
            int count = byCol ? source.Cols : source.Rows;
            List<int> indices = new List<int>();
            for (int i = 0; i < count; i++) indices.Add(i);
            indices.Sort(delegate(int a, int b)
            {
                for (int p = 0; p < pairs; p++)
                {
                    CellValue x = transposed[p]
                        ? (byCol ? keys[p].At(a, 0) : keys[p].At(0, a))
                        : (byCol ? keys[p].At(0, a) : keys[p].At(a, 0));
                    CellValue y = transposed[p]
                        ? (byCol ? keys[p].At(b, 0) : keys[p].At(0, b))
                        : (byCol ? keys[p].At(0, b) : keys[p].At(b, 0));
                    int cmp = CompareValues(x, y);
                    if (cmp != 0) return order[p] < 0 ? -cmp : cmp;
                }
                return a.CompareTo(b);
            });
            Matrix result = new Matrix();
            if (byCol)
            {
                result.Rows = source.Rows; result.Cols = source.Cols;
                for (int r = 0; r < source.Rows; r++)
                    for (int c = 0; c < source.Cols; c++) result.Cells.Add(source.At(r, indices[c]));
            }
            else
            {
                result.Rows = source.Rows; result.Cols = source.Cols;
                for (int r = 0; r < source.Rows; r++)
                    for (int c = 0; c < source.Cols; c++) result.Cells.Add(source.At(indices[r], c));
            }
            return Builtins.FromMatrix(result);
        }

        private static int CompareValues(CellValue a, CellValue b)
        {
            if (a.IsError || b.IsError) return 0;
            if (a.Kind == ValueKind.Number && b.Kind == ValueKind.Number) return a.Number.CompareTo(b.Number);
            if (a.Kind == ValueKind.Bool && b.Kind == ValueKind.Bool) return a.Bool.CompareTo(b.Bool);
            return string.Compare(a.ToDisplayString(), b.ToDisplayString(), StringComparison.CurrentCultureIgnoreCase);
        }

        public static CellValue FnAreas(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 1)) return CellValue.FromError(Errors.Value);
            CellValue v = Builtins.Arg(n, 0, ctx);
            if (v.IsError) return v;
            if (v.Kind != ValueKind.Error) return CellValue.FromNumber(1);
            return v;
        }

    }
}

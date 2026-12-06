using System;
using System.Collections.Generic;
using System.Globalization;
using Matrix = CalcRapido.Builtins.Matrix;

namespace CalcRapido
{
    /// <summary>Funciones que cerraban los huecos de oficina: matematicas, informacion, texto y direccion.</summary>
    internal static class ExtraFunctions
    {
        private static bool Num(FunctionNode n, int i, EvalContext ctx, ref CellValue err, out double v)
        {
            return Builtins.GetNumber(n, i, ctx, out v, out err);
        }

        public static CellValue FnProduct(FunctionNode n, EvalContext ctx)
        {
            List<double> nums; CellValue err = CellValue.Empty;
            if (!Builtins.CollectNumbers(n, ctx, true, out nums, out err)) return err;
            if (nums.Count == 0) return CellValue.FromNumber(0);
            double product = 1;
            for (int i = 0; i < nums.Count; i++) product *= nums[i];
            return CellValue.FromNumber(product);
        }

        public static CellValue FnGcd(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 255)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty;
            long result = 0;
            for (int i = 0; i < n.Args.Count; i++)
            {
                double d;
                if (!Num(n, i, ctx, ref err, out d)) return err;
                long v = (long)Math.Truncate(d);
                if (v < 0) return CellValue.FromError(Errors.Num);
                result = Gcd(result, v);
            }
            return CellValue.FromNumber(result);
        }

        public static CellValue FnLcm(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 255)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty;
            long result = 1;
            for (int i = 0; i < n.Args.Count; i++)
            {
                double d;
                if (!Num(n, i, ctx, ref err, out d)) return err;
                long v = (long)Math.Truncate(d);
                if (v < 0) return CellValue.FromError(Errors.Num);
                if (v == 0) { result = 0; continue; }
                result = result == 0 ? 0 : result / Gcd(result, v) * v;
            }
            return CellValue.FromNumber(result);
        }

        private static long Gcd(long a, long b)
        {
            while (b != 0) { long t = a % b; a = b; b = t; }
            return a;
        }

        public static CellValue FnQuotient(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 2, 2)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double a, b;
            if (!Num(n, 0, ctx, ref err, out a)) return err;
            if (!Num(n, 1, ctx, ref err, out b)) return err;
            if (b == 0) return CellValue.FromError(Errors.Div0);
            return CellValue.FromNumber(Math.Truncate(a / b));
        }

        public static CellValue FnPermut(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 2, 2)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double nd, kd;
            if (!Num(n, 0, ctx, ref err, out nd)) return err;
            if (!Num(n, 1, ctx, ref err, out kd)) return err;
            long total = (long)Math.Truncate(nd), k = (long)Math.Truncate(kd);
            if (total < 0 || k < 0 || k > total) return CellValue.FromError(Errors.Num);
            double value = 1;
            for (long i = 0; i < k; i++) value *= total - i;
            return CellValue.FromNumber(value);
        }

        public static CellValue FnIsLogical(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 1)) return CellValue.FromError(Errors.Value);
            CellValue v = Builtins.Arg(n, 0, ctx);
            return CellValue.FromBool(v.Kind == ValueKind.Bool);
        }

        public static CellValue FnIsRef(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 1)) return CellValue.FromError(Errors.Value);
            FormulaNode arg = n.Args[0];
            bool isRef = arg is RefNode || arg is RangeNode;
            return CellValue.FromBool(isRef);
        }

        public static CellValue FnType(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 1)) return CellValue.FromError(Errors.Value);
            CellValue v = Builtins.Arg(n, 0, ctx);
            switch (v.Kind)
            {
                case ValueKind.Number: return CellValue.FromNumber(1);
                case ValueKind.Text: return CellValue.FromNumber(2);
                case ValueKind.Bool: return CellValue.FromNumber(4);
                case ValueKind.Error: return CellValue.FromNumber(16);
                case ValueKind.Array: return CellValue.FromNumber(64);
                default: return CellValue.FromNumber(1);
            }
        }

        public static CellValue FnN(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 1)) return CellValue.FromError(Errors.Value);
            CellValue v = Builtins.Arg(n, 0, ctx);
            if (v.IsError) return v;
            if (v.Kind == ValueKind.Number) return v;
            if (v.Kind == ValueKind.Bool) return CellValue.FromNumber(v.Bool ? 1 : 0);
            return CellValue.FromNumber(0);
        }

        public static CellValue FnErrorType(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 1)) return CellValue.FromError(Errors.Value);
            CellValue v = Builtins.Arg(n, 0, ctx);
            if (!v.IsError) return CellValue.FromError(Errors.NA);
            string e = v.Error ?? "";
            if (e == Errors.Div0) return CellValue.FromNumber(2);
            if (e == Errors.Value) return CellValue.FromNumber(3);
            if (e == Errors.Ref) return CellValue.FromNumber(4);
            if (e == Errors.Name) return CellValue.FromNumber(5);
            if (e == Errors.Num) return CellValue.FromNumber(6);
            if (e == Errors.NA) return CellValue.FromNumber(7);
            if (e == Errors.Circular) return CellValue.FromNumber(8);
            return CellValue.FromError(Errors.NA);
        }

        public static CellValue FnAddress(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 2, 5)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty;
            double rowD, colD, absD = 1, a1D = 1;
            if (!Num(n, 0, ctx, ref err, out rowD)) return err;
            if (!Num(n, 1, ctx, ref err, out colD)) return err;
            if (n.Args.Count >= 3 && !Num(n, 2, ctx, ref err, out absD)) return err;
            if (n.Args.Count >= 4 && !Num(n, 3, ctx, ref err, out a1D)) return err;
            int row = (int)Math.Truncate(rowD), col = (int)Math.Truncate(colD);
            int absNum = (int)Math.Truncate(absD);
            if (row < 1 || col < 1 || absNum < 1 || absNum > 4) return CellValue.FromError(Errors.Value);
            bool a1 = a1D != 0;
            bool absRow = absNum == 1 || absNum == 2;
            bool absCol = absNum == 1 || absNum == 3;
            string text;
            if (a1)
            {
                text = (absCol ? "$" : "") + AddressUtil.ColumnName(col - 1) + (absRow ? "$" : "") + row.ToString(CultureInfo.InvariantCulture);
            }
            else
            {
                text = "R" + (absRow ? "" : "") + row.ToString(CultureInfo.InvariantCulture) + "C" + col.ToString(CultureInfo.InvariantCulture);
                if (absRow) text = "R" + row.ToString(CultureInfo.InvariantCulture) + "C" + col.ToString(CultureInfo.InvariantCulture);
            }
            if (n.Args.Count >= 5)
            {
                string sheet = Builtins.Arg(n, 4, ctx).ToDisplayString();
                if (!string.IsNullOrEmpty(sheet)) text = "'" + sheet.Replace("'", "''") + "'!" + text;
            }
            return CellValue.FromText(text);
        }

        public static CellValue FnNumberValue(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 3)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty;
            CellValue arg = Builtins.Arg(n, 0, ctx);
            if (arg.IsError) return arg;
            string text = arg.ToDisplayString();
            string decSep = ",", groupSep = ".";
            if (n.Args.Count >= 2)
            {
                CellValue d = Builtins.Arg(n, 1, ctx);
                if (!d.IsError && d.Kind != ValueKind.Empty) decSep = d.ToDisplayString();
            }
            if (n.Args.Count >= 3)
            {
                CellValue g = Builtins.Arg(n, 2, ctx);
                if (!g.IsError && g.Kind != ValueKind.Empty) groupSep = g.ToDisplayString();
            }
            if (decSep == groupSep) return CellValue.FromError(Errors.Value);
            bool percent = false;
            text = text.Trim();
            while (text.Length > 0 && text[text.Length - 1] == '%')
            {
                percent = true;
                text = text.Substring(0, text.Length - 1).TrimEnd();
            }
            if (!string.IsNullOrEmpty(groupSep)) text = text.Replace(groupSep, "");
            if (!string.IsNullOrEmpty(decSep) && decSep != ".") text = text.Replace(decSep, ".");
            double value;
            if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value))
                return CellValue.FromError(Errors.Value);
            if (percent) value /= 100;
            return CellValue.FromNumber(value);
        }

        public static CellValue FnTextSplit(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 2, 4)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty;
            CellValue source = Builtins.Arg(n, 0, ctx);
            if (source.IsError) return source;
            string text = source.ToDisplayString();
            List<string> colDelims = Delims(Builtins.Arg(n, 1, ctx), ctx);
            List<string> rowDelims = n.Args.Count >= 3 ? Delims(Builtins.Arg(n, 2, ctx), ctx) : new List<string>();
            bool ignoreEmpty = false;
            if (n.Args.Count >= 4)
            {
                CellValue ig = Builtins.Arg(n, 3, ctx);
                bool b; CellValue berr = CellValue.Empty;
                if (EvalUtil.TryBool(ig, ctx, out b, out berr)) ignoreEmpty = b;
            }
            if (colDelims.Count == 0) return CellValue.FromError(Errors.Value);
            string[] rows = SplitAny(text, rowDelims);
            List<string[]> cells = new List<string[]>();
            int maxCols = 0;
            for (int i = 0; i < rows.Length; i++)
            {
                string[] parts = SplitAny(rows[i], colDelims);
                List<string> keep = new List<string>();
                for (int j = 0; j < parts.Length; j++)
                    if (!ignoreEmpty || parts[j].Length > 0) keep.Add(parts[j]);
                if (keep.Count == 0 && ignoreEmpty) continue;
                cells.Add(keep.ToArray());
                if (keep.Count > maxCols) maxCols = keep.Count;
            }
            if (cells.Count == 0 || maxCols == 0) return CellValue.FromError(Errors.NA);
            Matrix m = new Matrix { Rows = cells.Count, Cols = maxCols };
            for (int r = 0; r < cells.Count; r++)
                for (int c = 0; c < maxCols; c++)
                    m.Cells.Add(c < cells[r].Length ? CellValue.FromText(cells[r][c]) : CellValue.FromError(Errors.NA));
            return Builtins.FromMatrix(m);
        }

        private static List<string> Delims(CellValue v, EvalContext ctx)
        {
            List<string> list = new List<string>();
            if (v.IsError) return list;
            if (v.Kind == ValueKind.Array && v.Values != null)
            {
                for (int i = 0; i < v.Values.Count; i++)
                    if (!v.Values[i].IsError && v.Values[i].Kind != ValueKind.Empty) list.Add(v.Values[i].ToDisplayString());
                return list;
            }
            if (v.Kind == ValueKind.Range)
            {
                foreach (CellValue cv in Builtins.RangeValues(v.Range, ctx))
                    if (!cv.IsError && cv.Kind != ValueKind.Empty) list.Add(cv.ToDisplayString());
                return list;
            }
            if (v.Kind != ValueKind.Empty) list.Add(v.ToDisplayString());
            return list;
        }

        private static string[] SplitAny(string text, List<string> delims)
        {
            if (delims.Count == 0) return new string[] { text };
            List<string> parts = new List<string>();
            int start = 0, i = 0;
            while (i < text.Length)
            {
                string hit = null;
                for (int d = 0; d < delims.Count; d++)
                {
                    string delim = delims[d];
                    if (delim.Length == 0) continue;
                    if (i + delim.Length <= text.Length && string.CompareOrdinal(text, i, delim, 0, delim.Length) == 0)
                    { hit = delim; break; }
                }
                if (hit == null) { i++; continue; }
                parts.Add(text.Substring(start, i - start));
                i += hit.Length;
                start = i;
            }
            parts.Add(text.Substring(start));
            return parts.ToArray();
        }
    }
}

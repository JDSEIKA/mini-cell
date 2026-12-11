using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Matrix = MiniCell.Builtins.Matrix;

namespace MiniCell
{
    /// <summary>Matrices, bit a bit, números romanos y utilidades varias.</summary>
    internal static class MatrixAndStatFunctions
    {
        public static CellValue FnMmult(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 2, 2)) return CellValue.FromError(Errors.Value);
            Matrix a = Builtins.ToMatrix(Builtins.Arg(n, 0, ctx), ctx);
            Matrix b = Builtins.ToMatrix(Builtins.Arg(n, 1, ctx), ctx);
            if (a.Cols != b.Rows) return CellValue.FromError(Errors.Value);
            if (a.Rows > 200 || a.Cols > 200 || b.Cols > 200) return CellValue.FromError(Errors.Num);
            Matrix result = new Matrix { Rows = a.Rows, Cols = b.Cols };
            for (int i = 0; i < a.Rows; i++)
                for (int j = 0; j < b.Cols; j++)
                {
                    double sum = 0;
                    for (int k = 0; k < a.Cols; k++)
                    {
                        CellValue left = a.At(i, k), right = b.At(k, j);
                        if (left.Kind != ValueKind.Number || right.Kind != ValueKind.Number)
                            return CellValue.FromError(Errors.Value);
                        sum += left.Number * right.Number;
                    }
                    result.Cells.Add(CellValue.FromNumber(sum));
                }
            return Builtins.FromMatrix(result);
        }

        public static CellValue FnMdeterm(FunctionNode n, EvalContext ctx)
        {
            double determinant;
            if (!Determinant(n, ctx, out determinant)) return CellValue.FromError(Errors.Value);
            return CellValue.FromNumber(determinant);
        }

        public static CellValue FnMinverse(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 1)) return CellValue.FromError(Errors.Value);
            Matrix a = Builtins.ToMatrix(Builtins.Arg(n, 0, ctx), ctx);
            if (a.Rows != a.Cols) return CellValue.FromError(Errors.Value);
            int size = a.Rows;
            double[,] work = new double[size, size * 2];
            for (int i = 0; i < size; i++)
                for (int j = 0; j < size; j++)
                {
                    CellValue v = a.At(i, j);
                    if (v.Kind != ValueKind.Number) return CellValue.FromError(Errors.Value);
                    work[i, j] = v.Number;
                    work[i, size + j] = i == j ? 1 : 0;
                }
            for (int col = 0; col < size; col++)
            {
                int pivot = col;
                for (int r = col + 1; r < size; r++)
                    if (Math.Abs(work[r, col]) > Math.Abs(work[pivot, col])) pivot = r;
                if (Math.Abs(work[pivot, col]) < 1e-12) return CellValue.FromError(Errors.Num);
                if (pivot != col)
                    for (int k = 0; k < size * 2; k++) { double t = work[col, k]; work[col, k] = work[pivot, k]; work[pivot, k] = t; }
                double divisor = work[col, col];
                for (int k = 0; k < size * 2; k++) work[col, k] /= divisor;
                for (int r = 0; r < size; r++)
                {
                    if (r == col) continue;
                    double factor = work[r, col];
                    if (factor == 0) continue;
                    for (int k = 0; k < size * 2; k++) work[r, k] -= factor * work[col, k];
                }
            }
            Matrix result = new Matrix { Rows = size, Cols = size };
            for (int i = 0; i < size; i++)
                for (int j = 0; j < size; j++) result.Cells.Add(CellValue.FromNumber(work[i, size + j]));
            return Builtins.FromMatrix(result);
        }

        private static bool Determinant(FunctionNode n, EvalContext ctx, out double determinant)
        {
            determinant = 0;
            if (Builtins.WrongArgs(n, 1, 1)) return false;
            Matrix a = Builtins.ToMatrix(Builtins.Arg(n, 0, ctx), ctx);
            if (a.Rows != a.Cols) return false;
            int size = a.Rows;
            double[,] work = new double[size, size];
            for (int i = 0; i < size; i++)
                for (int j = 0; j < size; j++)
                {
                    CellValue v = a.At(i, j);
                    if (v.Kind != ValueKind.Number) return false;
                    work[i, j] = v.Number;
                }
            double result = 1;
            for (int col = 0; col < size; col++)
            {
                int pivot = col;
                for (int r = col + 1; r < size; r++)
                    if (Math.Abs(work[r, col]) > Math.Abs(work[pivot, col])) pivot = r;
                if (Math.Abs(work[pivot, col]) < 1e-12) { determinant = 0; return true; }
                if (pivot != col)
                {
                    for (int k = 0; k < size; k++) { double t = work[col, k]; work[col, k] = work[pivot, k]; work[pivot, k] = t; }
                    result = -result;
                }
                result *= work[col, col];
                for (int r = col + 1; r < size; r++)
                {
                    double factor = work[r, col] / work[col, col];
                    for (int k = col; k < size; k++) work[r, k] -= factor * work[col, k];
                }
            }
            determinant = result;
            return true;
        }

        public static CellValue FnT(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 1)) return CellValue.FromError(Errors.Value);
            CellValue v = Builtins.Arg(n, 0, ctx);
            if (v.IsError) return v;
            return v.Kind == ValueKind.Text ? CellValue.FromText(v.Text) : CellValue.FromText("");
        }

        public static CellValue FnAverageA(FunctionNode n, EvalContext ctx)
        {
            if (n.Args.Count == 0) return CellValue.FromError(Errors.Value);
            double sum = 0;
            int count = 0;
            for (int i = 0; i < n.Args.Count; i++)
            {
                CellValue v = Builtins.Arg(n, i, ctx);
                if (v.IsError) return v;
                if (v.Kind == ValueKind.Range || v.Kind == ValueKind.Array)
                {
                    IEnumerable<CellValue> values = v.Kind == ValueKind.Range
                        ? Builtins.RangeValues(v.Range, ctx) : v.Values;
                    foreach (CellValue item in values) { sum += Numeric(item); count++; }
                }
                else { sum += Numeric(v); count++; }
            }
            if (count == 0) return CellValue.FromError(Errors.Div0);
            return CellValue.FromNumber(sum / count);
        }

        private static double Numeric(CellValue v)
        {
            if (v.Kind == ValueKind.Number) return v.Number;
            if (v.Kind == ValueKind.Bool) return v.Bool ? 1 : 0;
            return 0;
        }

        private static bool BitArg(FunctionNode n, EvalContext ctx, int index, out long value, out CellValue error)
        {
            error = CellValue.Empty;
            value = 0;
            double number;
            if (!Builtins.GetNumber(n, index, ctx, out number, out error)) return false;
            if (number < 0 || number > 281474976710655.0) { error = CellValue.FromError(Errors.Num); return false; }
            value = (long)Math.Truncate(number);
            return true;
        }

        public static CellValue FnBitAnd(FunctionNode n, EvalContext ctx) { return BitOp(n, ctx, 0); }
        public static CellValue FnBitOr(FunctionNode n, EvalContext ctx) { return BitOp(n, ctx, 1); }
        public static CellValue FnBitXor(FunctionNode n, EvalContext ctx) { return BitOp(n, ctx, 2); }

        private static CellValue BitOp(FunctionNode n, EvalContext ctx, int op)
        {
            if (Builtins.WrongArgs(n, 2, 2)) return CellValue.FromError(Errors.Value);
            long a, b; CellValue err;
            if (!BitArg(n, ctx, 0, out a, out err)) return err;
            if (!BitArg(n, ctx, 1, out b, out err)) return err;
            long result = op == 0 ? a & b : op == 1 ? a | b : a ^ b;
            return CellValue.FromNumber(result);
        }

        public static CellValue FnBitLShift(FunctionNode n, EvalContext ctx) { return Shift(n, ctx, true); }
        public static CellValue FnBitRShift(FunctionNode n, EvalContext ctx) { return Shift(n, ctx, false); }

        private static CellValue Shift(FunctionNode n, EvalContext ctx, bool left)
        {
            if (Builtins.WrongArgs(n, 2, 2)) return CellValue.FromError(Errors.Value);
            long value; CellValue err;
            if (!BitArg(n, ctx, 0, out value, out err)) return err;
            double shift;
            if (!Builtins.GetNumber(n, 1, ctx, out shift, out err)) return err;
            int bits = (int)Math.Truncate(shift);
            if (Math.Abs(bits) > 53) return CellValue.FromError(Errors.Num);
            if (left) return CellValue.FromNumber((double)(value << bits));
            return CellValue.FromNumber((double)(value >> bits));
        }

        public static CellValue FnRoman(FunctionNode n, EvalContext ctx)
        {
            double number; CellValue err = CellValue.Empty;
            if (!Builtins.GetNumber(n, 0, ctx, out number, out err)) return err;
            int form = 0;
            double formValue = 0;
            if (n.Args.Count > 1)
            {
                if (!Builtins.GetNumber(n, 1, ctx, out formValue, out err)) return err;
                form = (int)Math.Truncate(formValue);
            }
            if (form < 0 || form > 4) return CellValue.FromError(Errors.Value);
            int value = (int)Math.Truncate(number);
            if (value == 0) return CellValue.FromText("");
            if (value < 0 || value > 3999) return CellValue.FromError(Errors.Value);
            int[] values;
            string[] symbols;
            RomanTable(form, out values, out symbols);
            StringBuilder text = new StringBuilder();
            for (int i = 0; i < values.Length; i++)
                while (value >= values[i]) { text.Append(symbols[i]); value -= values[i]; }
            return CellValue.FromText(text.ToString());
        }

        private static void RomanTable(int form, out int[] values, out string[] symbols)
        {
            if (form == 0)
            {
                values = new int[] { 1000, 900, 500, 400, 100, 90, 50, 40, 10, 9, 5, 4, 1 };
                symbols = new string[] { "M", "CM", "D", "CD", "C", "XC", "L", "XL", "X", "IX", "V", "IV", "I" };
                return;
            }
            List<int> v = new List<int> { 1000 };
            List<string> s = new List<string> { "M" };
            if (form >= 1) { AddRoman(v, s, 950, "LM"); AddRoman(v, s, 450, "LD"); AddRoman(v, s, 95, "VC"); AddRoman(v, s, 45, "VL"); }
            if (form >= 2) { AddRoman(v, s, 990, "XM"); AddRoman(v, s, 490, "XD"); AddRoman(v, s, 99, "IC"); AddRoman(v, s, 49, "IL"); }
            if (form >= 3) { AddRoman(v, s, 995, "VM"); AddRoman(v, s, 495, "VD"); }
            if (form >= 4) { AddRoman(v, s, 999, "IM"); AddRoman(v, s, 499, "ID"); }
            AddRoman(v, s, 900, "CM"); AddRoman(v, s, 500, "D"); AddRoman(v, s, 400, "CD");
            AddRoman(v, s, 100, "C"); AddRoman(v, s, 90, "XC"); AddRoman(v, s, 50, "L");
            AddRoman(v, s, 40, "XL"); AddRoman(v, s, 10, "X"); AddRoman(v, s, 9, "IX");
            AddRoman(v, s, 5, "V"); AddRoman(v, s, 4, "IV"); AddRoman(v, s, 1, "I");
            List<int> order = new List<int>();
            for (int i = 0; i < v.Count; i++) order.Add(i);
            order.Sort(delegate(int a, int b) { return v[b].CompareTo(v[a]); });
            values = new int[order.Count];
            symbols = new string[order.Count];
            for (int i = 0; i < order.Count; i++) { values[i] = v[order[i]]; symbols[i] = s[order[i]]; }
        }

        private static void AddRoman(List<int> values, List<string> symbols, int value, string symbol)
        {
            if (values.Contains(value)) return;
            values.Add(value); symbols.Add(symbol);
        }


        public static CellValue FnMaxA(FunctionNode n, EvalContext ctx) { return ExtremeA(n, ctx, true); }
        public static CellValue FnMinA(FunctionNode n, EvalContext ctx) { return ExtremeA(n, ctx, false); }

        private static CellValue ExtremeA(FunctionNode n, EvalContext ctx, bool max)
        {
            if (n.Args.Count == 0) return CellValue.FromError(Errors.Value);
            double best = max ? double.MinValue : double.MaxValue;
            bool any = false;
            for (int i = 0; i < n.Args.Count; i++)
            {
                CellValue v = Builtins.Arg(n, i, ctx);
                if (v.IsError) return v;
                if (v.Kind == ValueKind.Range || v.Kind == ValueKind.Array)
                {
                    foreach (CellValue item in (v.Kind == ValueKind.Range ? Builtins.RangeValues(v.Range, ctx) : v.Values))
                    {
                        double number = Numeric(item);
                        best = max ? Math.Max(best, number) : Math.Min(best, number);
                        any = true;
                    }
                }
                else
                {
                    double number = Numeric(v);
                    best = max ? Math.Max(best, number) : Math.Min(best, number);
                    any = true;
                }
            }
            return any ? CellValue.FromNumber(best) : CellValue.FromNumber(0);
        }

        public static CellValue FnStdevA(FunctionNode n, EvalContext ctx)
        {
            if (n.Args.Count == 0) return CellValue.FromError(Errors.Value);
            double sum = 0, sum2 = 0;
            int count = 0;
            for (int i = 0; i < n.Args.Count; i++)
            {
                CellValue v = Builtins.Arg(n, i, ctx);
                if (v.IsError) return v;
                if (v.Kind == ValueKind.Range || v.Kind == ValueKind.Array)
                {
                    foreach (CellValue item in (v.Kind == ValueKind.Range ? Builtins.RangeValues(v.Range, ctx) : v.Values))
                    {
                        double number = Numeric(item);
                        sum += number; sum2 += number * number; count++;
                    }
                }
                else { double number = Numeric(v); sum += number; sum2 += number * number; count++; }
            }
            if (count < 2) return CellValue.FromError(Errors.Div0);
            double variance = (sum2 - sum * sum / count) / (count - 1);
            return CellValue.FromNumber(Math.Sqrt(Math.Max(0, variance)));
        }
        public static CellValue FnArabic(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 1)) return CellValue.FromError(Errors.Value);
            string text = Builtins.Arg(n, 0, ctx).ToDisplayString().Trim().ToUpperInvariant();
            if (text.StartsWith("-", StringComparison.Ordinal)) return CellValue.FromError(Errors.Value);
            int total = 0, previous = 0;
            for (int i = text.Length - 1; i >= 0; i--)
            {
                int value;
                switch (text[i])
                {
                    case 'I': value = 1; break;
                    case 'V': value = 5; break;
                    case 'X': value = 10; break;
                    case 'L': value = 50; break;
                    case 'C': value = 100; break;
                    case 'D': value = 500; break;
                    case 'M': value = 1000; break;
                    default: return CellValue.FromError(Errors.Value);
                }
                if (value < previous) total -= value; else { total += value; previous = value; }
            }
            return total <= 0 ? CellValue.FromError(Errors.Value) : CellValue.FromNumber(total);
        }

        public static CellValue FnDollar(FunctionNode n, EvalContext ctx)
        {
            double number; CellValue err = CellValue.Empty;
            if (!Builtins.GetNumber(n, 0, ctx, out number, out err)) return err;
            double decimals = 2;
            if (n.Args.Count >= 2 && !Builtins.GetNumber(n, 1, ctx, out decimals, out err)) return err;
            int places = (int)Math.Truncate(decimals);
            if (places < 0) places = 0;
            if (places > 20) return CellValue.FromError(Errors.Value);
            return CellValue.FromText(number.ToString("N" + places, CultureInfo.CurrentCulture) + " $");
        }
    }
}

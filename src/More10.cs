using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Matrix = MiniCell.Builtins.Matrix;

namespace MiniCell
{
    /// <summary>Funciones de la lista de auditoría que faltaban.</summary>
    internal static class EngineeringConversions
    {
        public static CellValue FnFactDouble(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 1)) return CellValue.FromError(Errors.Value);
            double value; CellValue err = CellValue.Empty;
            if (!Builtins.GetNumber(n, 0, ctx, out value, out err)) return err;
            int number = (int)Math.Truncate(value);
            if (number < 0) return CellValue.FromError(Errors.Num);
            if (number <= 1) return CellValue.FromNumber(1);
            double result = 1;
            for (int i = number; i > 0; i -= 2)
            {
                result *= i;
                if (double.IsInfinity(result)) return CellValue.FromError(Errors.Num);
            }
            return CellValue.FromNumber(result);
        }

        public static CellValue FnMunit(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 1)) return CellValue.FromError(Errors.Value);
            double value; CellValue err = CellValue.Empty;
            if (!Builtins.GetNumber(n, 0, ctx, out value, out err)) return err;
            int size = (int)Math.Truncate(value);
            if (size < 1 || size > 200) return CellValue.FromError(Errors.Value);
            Matrix matrix = new Matrix { Rows = size, Cols = size };
            for (int r = 0; r < size; r++)
                for (int c = 0; c < size; c++)
                    matrix.Cells.Add(CellValue.FromNumber(r == c ? 1 : 0));
            return Builtins.FromMatrix(matrix);
        }

        public static CellValue FnGauss(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 1)) return CellValue.FromError(Errors.Value);
            double z; CellValue err = CellValue.Empty;
            if (!Builtins.GetNumber(n, 0, ctx, out z, out err)) return err;
            return CellValue.FromNumber(0.5 * EngineeringSpecialFunctions.ErfRaw(z / Math.Sqrt(2.0)));
        }

        public static CellValue FnBin2Hex(FunctionNode n, EvalContext ctx)
        {
            return BinToBase(n, ctx, 16);
        }

        public static CellValue FnBin2Oct(FunctionNode n, EvalContext ctx)
        {
            return BinToBase(n, ctx, 8);
        }

        private static CellValue BinToBase(FunctionNode n, EvalContext ctx, int radix)
        {
            if (Builtins.WrongArgs(n, 1, 2)) return CellValue.FromError(Errors.Value);
            CellValue binary = Builtins.Arg(n, 0, ctx);
            if (binary.IsError) return binary;
            string text = binary.ToDisplayString().Trim();
            if (text.StartsWith("0b", StringComparison.OrdinalIgnoreCase)) text = text.Substring(2);
            if (text.Length == 0 || text.Length > 10) return CellValue.FromError(Errors.Num);
            long value = 0;
            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] != '0' && text[i] != '1') return CellValue.FromError(Errors.Num);
                value = (value << 1) | (text[i] == '1' ? 1L : 0L);
            }
            if (text.Length == 10 && text[0] == '1') value -= 1024;
            double placesValue = 0;
            bool hasPlaces = n.Args.Count >= 2;
            CellValue err = CellValue.Empty;
            if (hasPlaces && !Builtins.GetNumber(n, 1, ctx, out placesValue, out err)) return err;
            string digits;
            if (value < 0)
            {
                long mask = radix == 16 ? 0xFFFFFFFFFFL : 0x3FFFFFFFL;
                digits = Convert.ToString(value & mask, radix).ToUpperInvariant();
            }
            else
            {
                digits = Convert.ToString(value, radix).ToUpperInvariant();
            }
            if (hasPlaces)
            {
                int places = (int)Math.Truncate(placesValue);
                if (places < digits.Length || places > 10) return CellValue.FromError(Errors.Num);
                digits = digits.PadLeft(places, '0');
            }
            return CellValue.FromText(digits);
        }

        public static CellValue FnAsc(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 1)) return CellValue.FromError(Errors.Value);
            string text = Builtins.Arg(n, 0, ctx).ToDisplayString();
            StringBuilder result = new StringBuilder(text.Length);
            for (int i = 0; i < text.Length; i++)
            {
                char ch = text[i];
                if (ch >= '\uFF01' && ch <= '\uFF5E') result.Append((char)(ch - 0xFEE0));
                else if (ch == '\u3000') result.Append(' ');
                else result.Append(ch);
            }
            return CellValue.FromText(result.ToString());
        }


        public static CellValue FnPercentRank(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 2, 3)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double x;
            if (!Builtins.GetNumber(n, 1, ctx, out x, out err)) return err;
            double digits = 3;
            if (n.Args.Count >= 3 && !Builtins.GetNumber(n, 2, ctx, out digits, out err)) return err;
            CellValue source = Builtins.Arg(n, 0, ctx);
            if (source.IsError) return source;
            List<double> values = new List<double>();
            if (source.Kind == ValueKind.Range)
            {
                foreach (CellValue item in Builtins.RangeValues(source.Range, ctx))
                    if (item.Kind == ValueKind.Number) values.Add(item.Number);
            }
            else if (source.Kind == ValueKind.Array)
            {
                if (source.Values != null)
                    foreach (CellValue item in source.Values)
                        if (item.Kind == ValueKind.Number) values.Add(item.Number);
            }
            else if (source.Kind == ValueKind.Number) values.Add(source.Number);
            if (values.Count < 2) return CellValue.FromError(Errors.Num);
            values.Sort();
            if (x < values[0] || x > values[values.Count - 1]) return CellValue.FromError(Errors.NA);
            double rank = -1;
            for (int i = 0; i < values.Count; i++)
            {
                if (Math.Abs(values[i] - x) < 1e-12) { rank = i; break; }
                if (i + 1 < values.Count && values[i] < x && x < values[i + 1])
                {
                    rank = i + (x - values[i]) / (values[i + 1] - values[i]);
                    break;
                }
            }
            if (rank < 0) return CellValue.FromError(Errors.NA);
            double result = rank / (values.Count - 1);
            int places = Math.Max(0, (int)Math.Truncate(digits));
            return CellValue.FromNumber(Math.Round(result, Math.Min(15, places)));
        }

        public static CellValue FnVara(FunctionNode n, EvalContext ctx)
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
            return CellValue.FromNumber(Math.Max(0, variance));
        }

        private static double Numeric(CellValue value)
        {
            if (value.Kind == ValueKind.Number) return value.Number;
            if (value.Kind == ValueKind.Bool) return value.Bool ? 1 : 0;
            return 0;
        }

        public static CellValue FnIsNonText(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 1)) return CellValue.FromError(Errors.Value);
            CellValue value = Builtins.Arg(n, 0, ctx);
            if (value.IsError) return value;
            return CellValue.FromBool(value.Kind != ValueKind.Text);
        }
        public static CellValue FnIsFormula(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 1)) return CellValue.FromError(Errors.Value);
            RangeRef range;
            if (!Builtins.TryGetReference(n.Args[0], ctx, out range)) return CellValue.FromError(Errors.Value);
            Cell cell = range.Sheet.GetCell(range.Row1, range.Col1);
            return CellValue.FromBool(cell != null && cell.IsFormula);
        }
    }
}

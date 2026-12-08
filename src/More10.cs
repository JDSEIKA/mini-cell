using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Matrix = CalcRapido.Builtins.Matrix;

namespace CalcRapido
{
    /// <summary>Funciones de la lista de auditoría que faltaban.</summary>
    internal static class MoreFunctions10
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
            return CellValue.FromNumber(0.5 * MoreFunctions9.ErfRaw(z / Math.Sqrt(2.0)));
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

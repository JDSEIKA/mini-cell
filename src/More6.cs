using System;
using System.Collections.Generic;
using Matrix = MiniCell.Builtins.Matrix;

namespace MiniCell
{
    /// <summary>Recorte de rangos y porcentaje de un total.</summary>
    internal static class TrimPercentFunctions
    {
        /// <summary>Elementos de un rango o de una matriz, o null si es un valor suelto.</summary>
        internal static List<CellValue> Spread(CellValue v, EvalContext ctx)
        {
            if (v.Kind == ValueKind.Range) return new List<CellValue>(Builtins.RangeValues(v.Range, ctx));
            if (v.Kind == ValueKind.Array) return v.Values;
            return null;
        }

        public static CellValue FnTrimRange(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 3)) return CellValue.FromError(Errors.Value);
            CellValue source = Builtins.Arg(n, 0, ctx);
            if (source.IsError) return source;
            int rowsMode = Mode(n, 1, ctx, 3);
            int colsMode = Mode(n, 2, ctx, 3);
            if (rowsMode < 0 || rowsMode > 3 || colsMode < 0 || colsMode > 3) return CellValue.FromError(Errors.Value);

            if (source.Kind == ValueKind.Range)
            {
                RangeRef r = source.Range;
                int r1 = r.Row1, r2 = r.Row2, c1 = r.Col1, c2 = r.Col2;
                if ((rowsMode & 1) != 0)
                    while (r1 < r2 && RowBlank(ctx, r.Sheet, r1, c1, c2)) r1++;
                if ((rowsMode & 2) != 0)
                    while (r2 > r1 && RowBlank(ctx, r.Sheet, r2, c1, c2)) r2--;
                if ((colsMode & 1) != 0)
                    while (c1 < c2 && ColBlank(ctx, r.Sheet, c1, r1, r2)) c1++;
                if ((colsMode & 2) != 0)
                    while (c2 > c1 && ColBlank(ctx, r.Sheet, c2, r1, r2)) c2--;
                return CellValue.FromRange(new RangeRef(r.Sheet, r1, c1, r2, c2));
            }

            Matrix m = Builtins.ToMatrix(source, ctx);
            int top = 0, bottom = m.Rows - 1, left = 0, right = m.Cols - 1;
            if ((rowsMode & 1) != 0)
                while (top < bottom && ArrayRowBlank(m, top, left, right)) top++;
            if ((rowsMode & 2) != 0)
                while (bottom > top && ArrayRowBlank(m, bottom, left, right)) bottom--;
            if ((colsMode & 1) != 0)
                while (left < right && ArrayColBlank(m, left, top, bottom)) left++;
            if ((colsMode & 2) != 0)
                while (right > left && ArrayColBlank(m, right, top, bottom)) right--;
            Matrix result = new Matrix { Rows = bottom - top + 1, Cols = right - left + 1 };
            for (int i = top; i <= bottom; i++)
                for (int j = left; j <= right; j++) result.Cells.Add(m.At(i, j));
            return Builtins.FromMatrix(result);
        }

        private static int Mode(FunctionNode n, int index, EvalContext ctx, int fallback)
        {
            if (n.Args.Count <= index) return fallback;
            CellValue v = Builtins.Arg(n, index, ctx);
            if (v.Kind == ValueKind.Number) return (int)Math.Truncate(v.Number);
            if (v.Kind == ValueKind.Bool) return v.Bool ? 1 : 0;
            return fallback;
        }

        private static bool Blank(CellValue v)
        {
            return v.Kind == ValueKind.Empty || (v.Kind == ValueKind.Text && (v.Text ?? "").Length == 0);
        }

        private static bool RowBlank(EvalContext ctx, Sheet sheet, int row, int c1, int c2)
        {
            for (int c = c1; c <= c2; c++) if (!Blank(ctx.GetCell(sheet, row, c))) return false;
            return true;
        }

        private static bool ColBlank(EvalContext ctx, Sheet sheet, int col, int r1, int r2)
        {
            for (int r = r1; r <= r2; r++) if (!Blank(ctx.GetCell(sheet, r, col))) return false;
            return true;
        }

        private static bool ArrayRowBlank(Matrix m, int row, int left, int right)
        {
            for (int c = left; c <= right; c++) if (!Blank(m.At(row, c))) return false;
            return true;
        }

        private static bool ArrayColBlank(Matrix m, int col, int top, int bottom)
        {
            for (int r = top; r <= bottom; r++) if (!Blank(m.At(r, col))) return false;
            return true;
        }

        public static CellValue FnPercentOf(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 2, 2)) return CellValue.FromError(Errors.Value);
            CellValue subset = Builtins.Arg(n, 0, ctx);
            CellValue total = Builtins.Arg(n, 1, ctx);
            if (subset.IsError) return subset;
            if (total.IsError) return total;
            double part, whole;
            if (!SumOf(subset, ctx, out part)) return CellValue.FromError(Errors.Value);
            if (!SumOf(total, ctx, out whole)) return CellValue.FromError(Errors.Value);
            if (whole == 0) return CellValue.FromError(Errors.Div0);
            return CellValue.FromNumber(part / whole);
        }

        private static bool SumOf(CellValue v, EvalContext ctx, out double sum)
        {
            sum = 0;
            if (v.Kind == ValueKind.Number) { sum = v.Number; return true; }
            if (v.Kind == ValueKind.Range)
            {
                foreach (CellValue cv in Builtins.RangeValues(v.Range, ctx))
                    if (cv.Kind == ValueKind.Number) sum += cv.Number;
                return true;
            }
            if (v.Kind == ValueKind.Array)
            {
                for (int i = 0; i < v.Values.Count; i++)
                    if (v.Values[i].Kind == ValueKind.Number) sum += v.Values[i].Number;
                return true;
            }
            if (v.Kind == ValueKind.Empty) return true;
            return false;
        }
    }
}

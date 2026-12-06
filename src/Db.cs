using System;
using System.Collections.Generic;
using System.Globalization;

namespace CalcRapido
{
    internal enum DbOp { Sum, Average, Count, CountA, Get, Max, Min, Product, StDev, Var }

    /// <summary>Funciones de base de datos (BD...) con rango de criterios.</summary>
    internal static class DatabaseFunctions
    {
        public static CellValue FnDbSum(FunctionNode n, EvalContext ctx) { return Run(n, ctx, DbOp.Sum); }
        public static CellValue FnDbAverage(FunctionNode n, EvalContext ctx) { return Run(n, ctx, DbOp.Average); }
        public static CellValue FnDbCount(FunctionNode n, EvalContext ctx) { return Run(n, ctx, DbOp.Count); }
        public static CellValue FnDbCountA(FunctionNode n, EvalContext ctx) { return Run(n, ctx, DbOp.CountA); }
        public static CellValue FnDbGet(FunctionNode n, EvalContext ctx) { return Run(n, ctx, DbOp.Get); }
        public static CellValue FnDbMax(FunctionNode n, EvalContext ctx) { return Run(n, ctx, DbOp.Max); }
        public static CellValue FnDbMin(FunctionNode n, EvalContext ctx) { return Run(n, ctx, DbOp.Min); }
        public static CellValue FnDbProduct(FunctionNode n, EvalContext ctx) { return Run(n, ctx, DbOp.Product); }
        public static CellValue FnDbStDev(FunctionNode n, EvalContext ctx) { return Run(n, ctx, DbOp.StDev); }
        public static CellValue FnDbVar(FunctionNode n, EvalContext ctx) { return Run(n, ctx, DbOp.Var); }

        private static CellValue Run(FunctionNode n, EvalContext ctx, DbOp op)
        {
            if (Builtins.WrongArgs(n, 3, 3)) return CellValue.FromError(Errors.Value);
            CellValue dbv = Builtins.Arg(n, 0, ctx);
            if (dbv.IsError) return dbv;
            if (dbv.Kind != ValueKind.Range) return CellValue.FromError(Errors.Value);
            CellValue crv = Builtins.Arg(n, 2, ctx);
            if (crv.IsError) return crv;
            if (crv.Kind != ValueKind.Range) return CellValue.FromError(Errors.Value);

            RangeRef db = dbv.Range;
            RangeRef cr = crv.Range;
            int r1 = Math.Min(db.Row1, db.Row2), r2 = Math.Max(db.Row1, db.Row2);
            int c1 = Math.Min(db.Col1, db.Col2), c2 = Math.Max(db.Col1, db.Col2);
            if (r2 <= r1 || c2 < c1) return CellValue.FromError(Errors.Value);

            int fieldCol = ResolveField(n, ctx, db.Sheet, r1, c1, c2);
            if (fieldCol < 0) return CellValue.FromError(Errors.Value);

            List<double> numbers = new List<double>();
            int countA = 0;
            CellValue last = CellValue.Empty;
            int matches = 0;

            for (int r = r1 + 1; r <= r2; r++)
            {
                if (!MatchesCriteria(ctx, cr, db, r, c1, c2)) continue;
                matches++;
                CellValue v = ctx.GetCell(db.Sheet, r, fieldCol);
                last = v;
                if (v.IsError) return v;
                if (v.Kind == ValueKind.Number) numbers.Add(v.Number);
                if (!(v.Kind == ValueKind.Empty || (v.Kind == ValueKind.Text && (v.Text ?? "").Length == 0))) countA++;
            }

            if (op == DbOp.Get)
            {
                if (matches == 0) return CellValue.FromError(Errors.Value);
                if (matches > 1) return CellValue.FromError(Errors.Num);
                return last;
            }
            if (op == DbOp.Count) return CellValue.FromNumber(numbers.Count);
            if (op == DbOp.CountA) return CellValue.FromNumber(countA);
            if (numbers.Count == 0)
            {
                if (op == DbOp.Sum || op == DbOp.Product) return CellValue.FromNumber(0);
                return CellValue.FromError(Errors.Div0);
            }

            double result;
            switch (op)
            {
                case DbOp.Sum:
                    result = 0;
                    for (int i = 0; i < numbers.Count; i++) result += numbers[i];
                    break;
                case DbOp.Average:
                    result = 0;
                    for (int i = 0; i < numbers.Count; i++) result += numbers[i];
                    result /= numbers.Count;
                    break;
                case DbOp.Max:
                    result = numbers[0];
                    for (int i = 1; i < numbers.Count; i++) if (numbers[i] > result) result = numbers[i];
                    break;
                case DbOp.Min:
                    result = numbers[0];
                    for (int i = 1; i < numbers.Count; i++) if (numbers[i] < result) result = numbers[i];
                    break;
                case DbOp.Product:
                    result = 1;
                    for (int i = 0; i < numbers.Count; i++) result *= numbers[i];
                    break;
                case DbOp.Var:
                case DbOp.StDev:
                    {
                        if (numbers.Count < 2) return CellValue.FromError(Errors.Div0);
                        double mean = 0;
                        for (int i = 0; i < numbers.Count; i++) mean += numbers[i];
                        mean /= numbers.Count;
                        double sum = 0;
                        for (int i = 0; i < numbers.Count; i++) { double d = numbers[i] - mean; sum += d * d; }
                        result = sum / (numbers.Count - 1);
                        if (op == DbOp.StDev) result = Math.Sqrt(result);
                        break;
                    }
                default:
                    return CellValue.FromError(Errors.Value);
            }
            return CellValue.FromNumber(result);
        }

        private static int ResolveField(FunctionNode n, EvalContext ctx, Sheet sheet, int headerRow, int c1, int c2)
        {
            double index;
            CellValue err = CellValue.Empty;
            if (Builtins.GetNumber(n, 1, ctx, out index, out err)) return c1 + (int)Math.Truncate(index) - 1;
            CellValue name = Builtins.Arg(n, 1, ctx);
            if (name.IsError) return -1;
            string text = name.ToDisplayString();
            for (int c = c1; c <= c2; c++)
            {
                CellValue header = ctx.GetCell(sheet, headerRow, c);
                if (string.Equals(header.ToDisplayString(), text, StringComparison.CurrentCultureIgnoreCase)) return c;
            }
            return -1;
        }

        private static bool MatchesCriteria(EvalContext ctx, RangeRef criteria, RangeRef db, int row, int c1, int c2)
        {
            int cr1 = Math.Min(criteria.Row1, criteria.Row2), cr2 = Math.Max(criteria.Row1, criteria.Row2);
            int cc1 = Math.Min(criteria.Col1, criteria.Col2), cc2 = Math.Max(criteria.Col1, criteria.Col2);
            if (cr2 < cr1) return true;
            for (int r = cr1 + 1; r <= cr2; r++)
            {
                bool all = true;
                for (int c = cc1; c <= cc2 && all; c++)
                {
                    CellValue cond = ctx.GetCell(criteria.Sheet, r, c);
                    if (cond.Kind == ValueKind.Empty) continue;
                    string header = ctx.GetCell(criteria.Sheet, cr1, c).ToDisplayString();
                    int col = FindColumn(ctx, db, c1, c2, header);
                    if (col < 0) { all = false; break; }
                    CellValue value = ctx.GetCell(db.Sheet, row, col);
                    if (!Test(value, cond.ToDisplayString())) all = false;
                }
                if (all) return true;
            }
            return false;
        }

        private static int FindColumn(EvalContext ctx, RangeRef db, int c1, int c2, string header)
        {
            for (int c = c1; c <= c2; c++)
                if (string.Equals(ctx.GetCell(db.Sheet, db.Row1, c).ToDisplayString(), header,
                    StringComparison.CurrentCultureIgnoreCase)) return c;
            return -1;
        }

        private static bool Test(CellValue value, string condition)
        {
            string op = "=";
            string rest = condition.Trim();
            if (rest.StartsWith(">=", StringComparison.Ordinal)) { op = ">="; rest = rest.Substring(2).Trim(); }
            else if (rest.StartsWith("<=", StringComparison.Ordinal)) { op = "<="; rest = rest.Substring(2).Trim(); }
            else if (rest.StartsWith("<>", StringComparison.Ordinal)) { op = "<>"; rest = rest.Substring(2).Trim(); }
            else if (rest.StartsWith(">", StringComparison.Ordinal)) { op = ">"; rest = rest.Substring(1).Trim(); }
            else if (rest.StartsWith("<", StringComparison.Ordinal)) { op = "<"; rest = rest.Substring(1).Trim(); }
            else if (rest.StartsWith("=", StringComparison.Ordinal)) { op = "="; rest = rest.Substring(1).Trim(); }

            double left, right = 0;
            bool rightNumeric = double.TryParse(rest, NumberStyles.Float, CultureInfo.CurrentCulture, out right)
                             || double.TryParse(rest, NumberStyles.Float, CultureInfo.InvariantCulture, out right);
            if (value.Kind == ValueKind.Number && rightNumeric)
            {
                left = value.Number;
                switch (op)
                {
                    case "=": return left == right;
                    case "<>": return left != right;
                    case ">": return left > right;
                    case "<": return left < right;
                    case ">=": return left >= right;
                    case "<=": return left <= right;
                }
            }
            string text = value.ToDisplayString();
            bool match = Wildcard(text, rest);
            if (op == "<>") return !match;
            if (op == "=" || op == "") return match;
            return false;
        }

        private static bool Wildcard(string text, string pattern)
        {
            if (string.IsNullOrEmpty(pattern)) return text.Length == 0;
            return WildMatch(text, 0, pattern, 0);
        }

        private static bool WildMatch(string text, int ti, string pattern, int pi)
        {
            while (pi < pattern.Length)
            {
                if (pattern[pi] == '*')
                {
                    while (pi < pattern.Length && pattern[pi] == '*') pi++;
                    if (pi == pattern.Length) return true;
                    for (int k = ti; k <= text.Length; k++)
                        if (WildMatch(text, k, pattern, pi)) return true;
                    return false;
                }
                if (ti >= text.Length) return false;
                if (pattern[pi] == '?' || char.ToUpperInvariant(pattern[pi]) == char.ToUpperInvariant(text[ti]))
                { ti++; pi++; continue; }
                return false;
            }
            return ti == text.Length;
        }
    }
}

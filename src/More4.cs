using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Matrix = MiniCell.Builtins.Matrix;

namespace MiniCell
{
    /// <summary>Funciones naturales restantes y texto moderno.</summary>
    internal static class DatabaseDurationFunctions
    {
        private static bool DateArg(FunctionNode n, int i, EvalContext ctx, ref CellValue err, out DateTime dt)
        {
            dt = DateTime.MinValue;
            CellValue v = Builtins.Arg(n, i, ctx);
            if (v.IsError) { err = v; return false; }
            if (v.Kind == ValueKind.Number) return Builtins.TryDate(ctx, v.Number, out dt);
            string text = v.ToDisplayString();
            if (DateTime.TryParse(text, CultureInfo.CurrentCulture, DateTimeStyles.None, out dt)) return true;
            double serial;
            if (double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out serial) ||
                double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out serial))
                return Builtins.TryDate(ctx, serial, out dt);
            err = CellValue.FromError(Errors.Value);
            return false;
        }

        // ---------------------------------------------------- BD: desviación y varianza poblacional
        public static CellValue FnDbStDevP(FunctionNode n, EvalContext ctx) { return DbPop(n, ctx, true); }
        public static CellValue FnDbVarP(FunctionNode n, EvalContext ctx) { return DbPop(n, ctx, false); }

        private static CellValue DbPop(FunctionNode n, EvalContext ctx, bool stdev)
        {
            if (Builtins.WrongArgs(n, 3, 3)) return CellValue.FromError(Errors.Value);
            CellValue dbv = Builtins.Arg(n, 0, ctx);
            if (dbv.IsError) return dbv;
            if (dbv.Kind != ValueKind.Range) return CellValue.FromError(Errors.Value);
            CellValue crv = Builtins.Arg(n, 2, ctx);
            if (crv.IsError) return crv;
            if (crv.Kind != ValueKind.Range) return CellValue.FromError(Errors.Value);
            RangeRef db = dbv.Range;
            int r1 = Math.Min(db.Row1, db.Row2), r2 = Math.Max(db.Row1, db.Row2);
            int c1 = Math.Min(db.Col1, db.Col2), c2 = Math.Max(db.Col1, db.Col2);
            int field = FieldIndex(n, ctx, db, r1, c1, c2);
            if (field < 0) return CellValue.FromError(Errors.Value);
            List<double> values = new List<double>();
            for (int r = r1 + 1; r <= r2; r++)
            {
                bool match = false;
                RangeRef cr = crv.Range;
            for (int rr = cr.Row1 + 1; rr <= cr.Row2 && !match; rr++)
                {
                    bool all = true;
                    for (int cc = cr.Col1; cc <= cr.Col2 && all; cc++)
                    {
                        CellValue cond = ctx.GetCell(cr.Sheet, rr, cc);
                        if (cond.Kind == ValueKind.Empty) continue;
                        string header = ctx.GetCell(cr.Sheet, cr.Row1, cc).ToDisplayString();
                        int col = -1;
                        for (int k = c1; k <= c2; k++)
                            if (string.Equals(ctx.GetCell(db.Sheet, r1, k).ToDisplayString(), header, StringComparison.CurrentCultureIgnoreCase)) { col = k; break; }
                        if (col < 0) { all = false; break; }
                        CellValue value = ctx.GetCell(db.Sheet, r, col);
                        string condText = cond.ToDisplayString();
                        if (condText.StartsWith(">", StringComparison.Ordinal) || condText.StartsWith("<", StringComparison.Ordinal) ||
                            condText.StartsWith("=", StringComparison.Ordinal) || condText.StartsWith("<>", StringComparison.Ordinal))
                        {
                            if (value.Kind != ValueKind.Number) { all = false; break; }
                            string op = condText.StartsWith(">=", StringComparison.Ordinal) ? ">=" :
                                        condText.StartsWith("<=", StringComparison.Ordinal) ? "<=" :
                                        condText.StartsWith("<>", StringComparison.Ordinal) ? "<>" :
                                        condText[0].ToString();
                            double target;
                            if (!double.TryParse(condText.Substring(op.Length).Trim(), NumberStyles.Float,
                                CultureInfo.CurrentCulture, out target)) { all = false; break; }
                            double x = value.Number;
                            bool ok = op == ">=" ? x >= target : op == "<=" ? x <= target : op == "<>" ? x != target :
                                      op == ">" ? x > target : op == "<" ? x < target : x == target;
                            if (!ok) all = false;
                        }
                        else if (!string.Equals(value.ToDisplayString(), condText, StringComparison.CurrentCultureIgnoreCase))
                            all = false;
                    }
                    if (all) match = true;
                }
                if (!match) continue;
                CellValue cell = ctx.GetCell(db.Sheet, r, field);
                if (cell.IsError) return cell;
                if (cell.Kind == ValueKind.Number) values.Add(cell.Number);
            }
            if (values.Count == 0) return CellValue.FromError(Errors.Div0);
            double mean = 0;
            for (int i = 0; i < values.Count; i++) mean += values[i];
            mean /= values.Count;
            double sum = 0;
            for (int i = 0; i < values.Count; i++) { double d = values[i] - mean; sum += d * d; }
            double variance = sum / values.Count;
            return CellValue.FromNumber(stdev ? Math.Sqrt(variance) : variance);
        }

        private static int FieldIndex(FunctionNode n, EvalContext ctx, RangeRef db, int r1, int c1, int c2)
        {
            CellValue arg = Builtins.Arg(n, 1, ctx);
            if (arg.IsError) return -1;
            if (arg.Kind == ValueKind.Number) return c1 + (int)Math.Truncate(arg.Number) - 1;
            string text = arg.ToDisplayString();
            for (int c = c1; c <= c2; c++)
                if (string.Equals(ctx.GetCell(db.Sheet, r1, c).ToDisplayString(), text, StringComparison.CurrentCultureIgnoreCase)) return c;
            return -1;
        }

        // ---------------------------------------------------- MDURATION
        public static CellValue FnMDuration(FunctionNode n, EvalContext ctx)
        {
            CellValue d = BondFunctions.FnDuration(n, ctx);
            if (d.IsError) return d;
            CellValue err = CellValue.Empty;
            double freq;
            if (!Builtins.GetNumber(n, 4, ctx, out freq, out err)) return err;
            double yld;
            if (!Builtins.GetNumber(n, 3, ctx, out yld, out err)) return err;
            if (freq <= 0) return CellValue.FromError(Errors.Num);
            return CellValue.FromNumber(d.Number / (1 + yld / freq));
        }

        // ---------------------------------------------------- DISC / INTRATE
        public static CellValue FnDisc(FunctionNode n, EvalContext ctx) { return RateLike(n, ctx, true); }
        public static CellValue FnIntrate(FunctionNode n, EvalContext ctx) { return RateLike(n, ctx, false); }

        private static CellValue RateLike(FunctionNode n, EvalContext ctx, bool discount)
        {
            if (Builtins.WrongArgs(n, 4, 5)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty;
            DateTime s, m;
            if (!DateArg(n, 0, ctx, ref err, out s)) return err;
            if (!DateArg(n, 1, ctx, ref err, out m)) return err;
            if (s >= m) return CellValue.FromError(Errors.Num);
            double price, redemption, basisValue = 0;
            if (!Builtins.GetNumber(n, 2, ctx, out price, out err)) return err;
            if (!Builtins.GetNumber(n, 3, ctx, out redemption, out err)) return err;
            if (n.Args.Count >= 5 && !Builtins.GetNumber(n, 4, ctx, out basisValue, out err)) return err;
            if (price <= 0) return CellValue.FromError(Errors.Num);
            int basis = (int)Math.Truncate(basisValue);
            double days = basis == 0 || basis == 4 ? (m - s).TotalDays * 360.0 / 360.0 : (m - s).TotalDays;
            if (basis == 0 || basis == 4) days = (m.Year - s.Year) * 360 + (m.Month - s.Month) * 30 + (m.Day - s.Day);
            double yearBasis = basis == 3 ? 365 : basis == 2 ? 360 : basis == 1 ? 365 : 360;
            if (days <= 0) return CellValue.FromError(Errors.Num);
            double result = discount
                ? (redemption - price) / redemption * (yearBasis / days)
                : (redemption - price) / price * (yearBasis / days);
            return CellValue.FromNumber(result);
        }

        // ---------------------------------------------------- FORECAST.LINEAR
        public static CellValue FnForecast(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 3, 3)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty;
            double x;
            if (!Builtins.GetNumber(n, 0, ctx, out x, out err)) return err;
            CellValue yv = Builtins.Arg(n, 1, ctx);
            CellValue xv = Builtins.Arg(n, 2, ctx);
            if (yv.IsError) return yv;
            if (xv.IsError) return xv;
            List<double> ys = Values(ctx, yv), xs = Values(ctx, xv);
            int k = Math.Min(ys.Count, xs.Count);
            if (k < 2) return CellValue.FromError(Errors.Div0);
            double mx = 0, my = 0;
            for (int i = 0; i < k; i++) { mx += xs[i]; my += ys[i]; }
            mx /= k; my /= k;
            double sxy = 0, sxx = 0;
            for (int i = 0; i < k; i++) { double dx = xs[i] - mx; sxy += dx * (ys[i] - my); sxx += dx * dx; }
            if (sxx <= 0) return CellValue.FromError(Errors.Div0);
            return CellValue.FromNumber(my + sxy / sxx * (x - mx));
        }

        private static List<double> Values(EvalContext ctx, CellValue v)
        {
            List<double> list = new List<double>();
            if (v.Kind == ValueKind.Range)
                foreach (CellValue cv in Builtins.RangeValues(v.Range, ctx))
                    if (cv.Kind == ValueKind.Number) list.Add(cv.Number);
            return list;
        }

        // ---------------------------------------------------- texto moderno
        public static CellValue FnValueToText(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 2)) return CellValue.FromError(Errors.Value);
            CellValue v = Builtins.Arg(n, 0, ctx);
            if (v.IsError) return v;
            double mode = 1;
            CellValue err = CellValue.Empty;
            if (n.Args.Count >= 2 && !Builtins.GetNumber(n, 1, ctx, out mode, out err)) return err;
            if (v.Kind == ValueKind.Text && mode == 0) return CellValue.FromText("\"" + v.Text + "\"");
            if (v.Kind == ValueKind.Range) return CellValue.FromText(v.Range.Rows + "x" + v.Range.Cols);
            return CellValue.FromText(v.ToDisplayString());
        }

        public static CellValue FnArrayToText(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 2)) return CellValue.FromError(Errors.Value);
            CellValue v = Builtins.Arg(n, 0, ctx);
            if (v.IsError) return v;
            double mode = 1;
            CellValue err = CellValue.Empty;
            if (n.Args.Count >= 2 && !Builtins.GetNumber(n, 1, ctx, out mode, out err)) return err;
            Matrix m = Builtins.ToMatrix(v, ctx);
            StringBuilder sb = new StringBuilder();
            sb.Append("{");
            for (int r = 0; r < m.Rows; r++)
            {
                if (r > 0) sb.Append(";");
                for (int c = 0; c < m.Cols; c++)
                {
                    if (c > 0) sb.Append(",");
                    CellValue cell = m.At(r, c);
                    if (mode == 0 && cell.Kind == ValueKind.Text) sb.Append("\"").Append(cell.Text).Append("\"");
                    else sb.Append(cell.ToDisplayString());
                }
            }
            sb.Append("}");
            return CellValue.FromText(sb.ToString());
        }
    }
}

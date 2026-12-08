using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using Matrix = MiniCell.Builtins.Matrix;

namespace MiniCell
{
    /// <summary>Expresiones regulares y ajustes de tendencia.</summary>
    internal static class RegexRegressionFunctions
    {
        private static readonly TimeSpan RegexBudget = TimeSpan.FromMilliseconds(250);

        private static int Mode(FunctionNode n, int index, EvalContext ctx, int fallback)
        {
            if (n.Args.Count <= index) return fallback;
            CellValue v = Builtins.Arg(n, index, ctx);
            if (v.Kind == ValueKind.Number) return (int)Math.Truncate(v.Number);
            if (v.Kind == ValueKind.Bool) return v.Bool ? 1 : 0;
            return fallback;
        }

        private static string Text(FunctionNode n, int index, EvalContext ctx)
        {
            CellValue v = Builtins.Arg(n, index, ctx);
            return v.ToDisplayString();
        }

        private static Regex Compile(string pattern, bool caseSensitive)
        {
            RegexOptions options = RegexOptions.CultureInvariant;
            if (!caseSensitive) options |= RegexOptions.IgnoreCase;
            return new Regex(pattern, options, RegexBudget);
        }

        public static CellValue FnRegexTest(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 2, 3)) return CellValue.FromError(Errors.Value);
            string subject = Text(n, 0, ctx);
            string pattern = Text(n, 1, ctx);
            bool caseSensitive = Mode(n, 2, ctx, 0) != 0;
            try
            {
                return CellValue.FromBool(Compile(pattern, caseSensitive).IsMatch(subject));
            }
            catch (ArgumentException) { return CellValue.FromError(Errors.Value); }
            catch (RegexMatchTimeoutException) { return CellValue.FromError(Errors.Value); }
        }

        public static CellValue FnRegexExtract(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 2, 4)) return CellValue.FromError(Errors.Value);
            string subject = Text(n, 0, ctx);
            string pattern = Text(n, 1, ctx);
            int mode = Mode(n, 2, ctx, 0);
            bool caseSensitive = Mode(n, 3, ctx, 0) != 0;
            try
            {
                Regex regex = Compile(pattern, caseSensitive);
                Match match = regex.Match(subject);
                if (mode == 1)
                {
                    List<CellValue> all = new List<CellValue>();
                    for (Match m = match; m.Success; m = m.NextMatch()) all.Add(CellValue.FromText(Group(regex, m)));
                    if (all.Count == 0) return CellValue.FromError(Errors.NA);
                    return Builtins.FromMatrix(Column(all));
                }
                if (!match.Success) return CellValue.FromError(Errors.NA);
                if (mode == 2)
                {
                    List<CellValue> groups = new List<CellValue>();
                    for (int i = 0; i < match.Groups.Count; i++) groups.Add(CellValue.FromText(match.Groups[i].Value));
                    return Builtins.FromMatrix(Column(groups));
                }
                return CellValue.FromText(Group(regex, match));
            }
            catch (ArgumentException) { return CellValue.FromError(Errors.Value); }
            catch (RegexMatchTimeoutException) { return CellValue.FromError(Errors.Value); }
        }

        private static string Group(Regex regex, Match match)
        {
            if (regex.GetGroupNumbers().Length > 1 && match.Groups.Count > 1) return match.Groups[1].Value;
            return match.Value;
        }

        private static Matrix Column(List<CellValue> values)
        {
            Matrix m = new Matrix { Rows = Math.Max(1, values.Count), Cols = 1 };
            m.Cells.AddRange(values);
            return m;
        }

        public static CellValue FnRegexReplace(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 3, 5)) return CellValue.FromError(Errors.Value);
            string subject = Text(n, 0, ctx);
            string pattern = Text(n, 1, ctx);
            string replacement = Text(n, 2, ctx);
            int occurrence = Mode(n, 3, ctx, 0);
            bool caseSensitive = Mode(n, 4, ctx, 0) != 0;
            try
            {
                Regex regex = Compile(pattern, caseSensitive);
                if (occurrence <= 0) return CellValue.FromText(regex.Replace(subject, replacement));
                Match match = regex.Match(subject);
                for (int i = 1; i < occurrence && match.Success; i++) match = match.NextMatch();
                if (!match.Success) return CellValue.FromText(subject);
                string head = subject.Substring(0, match.Index);
                string tail = subject.Substring(match.Index + match.Length);
                return CellValue.FromText(head + match.Result(replacement) + tail);
            }
            catch (ArgumentException) { return CellValue.FromError(Errors.Value); }
            catch (RegexMatchTimeoutException) { return CellValue.FromError(Errors.Value); }
        }

        // ------------------------------------------------ TREND / GROWTH
        public static CellValue FnTrend(FunctionNode n, EvalContext ctx) { return Fit(n, ctx, false); }
        public static CellValue FnGrowth(FunctionNode n, EvalContext ctx) { return Fit(n, ctx, true); }

        private static CellValue Fit(FunctionNode n, EvalContext ctx, bool exponential)
        {
            if (Builtins.WrongArgs(n, 1, 4)) return CellValue.FromError(Errors.Value);
            CellValue yv = Builtins.Arg(n, 0, ctx);
            if (yv.IsError) return yv;
            Matrix ym = Builtins.ToMatrix(yv, ctx);
            bool horizontal = ym.Rows == 1 && ym.Cols > 1;
            List<double> ys = Flatten(ym);
            List<double> xs = new List<double>();
            if (n.Args.Count >= 2)
            {
                CellValue xv = Builtins.Arg(n, 1, ctx);
                if (xv.IsError) return xv;
                if (xv.Kind != ValueKind.Empty) xs = Flatten(Builtins.ToMatrix(xv, ctx));
            }
            if (xs.Count == 0) for (int i = 0; i < ys.Count; i++) xs.Add(i + 1);
            int k = Math.Min(ys.Count, xs.Count);
            if (k < 2) return CellValue.FromError(Errors.Div0);
            bool withConst = true;
            if (n.Args.Count >= 4)
            {
                CellValue cv = Builtins.Arg(n, 3, ctx);
                if (!cv.IsError && cv.Kind != ValueKind.Empty)
                    withConst = cv.Kind == ValueKind.Bool ? cv.Bool : cv.ToDisplayString() != "0";
            }
            for (int i = 0; i < k; i++)
                if (exponential && ys[i] <= 0) return CellValue.FromError(Errors.Num);

            List<double> model = new List<double>();
            for (int i = 0; i < k; i++) model.Add(exponential ? Math.Log(ys[i]) : ys[i]);
            double mx = 0, my = 0;
            for (int i = 0; i < k; i++) { mx += xs[i]; my += model[i]; }
            mx /= k; my /= k;
            double sxy = 0, sxx = 0;
            for (int i = 0; i < k; i++) { double dx = xs[i] - mx; sxy += dx * (model[i] - my); sxx += dx * dx; }
            if (sxx <= 0) return CellValue.FromError(Errors.Div0);
            double slope = sxy / sxx;
            double intercept = withConst ? my - slope * mx : 0;

            List<double> newX = xs;
            if (n.Args.Count >= 3)
            {
                CellValue nx = Builtins.Arg(n, 2, ctx);
                if (nx.IsError) return nx;
                if (nx.Kind != ValueKind.Empty)
                {
                    newX = Flatten(Builtins.ToMatrix(nx, ctx));
                    horizontal = Builtins.ToMatrix(nx, ctx).Rows == 1 && newX.Count > 1;
                }
            }
            List<CellValue> result = new List<CellValue>();
            for (int i = 0; i < newX.Count; i++)
            {
                double value = intercept + slope * newX[i];
                result.Add(CellValue.FromNumber(exponential ? Math.Exp(value) : value));
            }
            Matrix m = horizontal
                ? new Matrix { Rows = 1, Cols = Math.Max(1, result.Count) }
                : new Matrix { Rows = Math.Max(1, result.Count), Cols = 1 };
            m.Cells.AddRange(result);
            return Builtins.FromMatrix(m);
        }

        private static List<double> Flatten(Matrix m)
        {
            List<double> list = new List<double>();
            for (int i = 0; i < m.Cells.Count; i++)
                if (m.Cells[i].Kind == ValueKind.Number) list.Add(m.Cells[i].Number);
            return list;
        }
    }
}

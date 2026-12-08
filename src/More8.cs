using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace MiniCell
{
    /// <summary>Funciones matemáticas y de texto de la fase 1 del plan.</summary>
    internal static class CombinatoricsFunctions
    {
        private static bool Num(FunctionNode n, int i, EvalContext ctx, ref CellValue err, out double v)
        {
            return Builtins.GetNumber(n, i, ctx, out v, out err);
        }

        private static bool Opt(FunctionNode n, int i, EvalContext ctx, ref CellValue err, ref double v)
        {
            if (n.Args.Count <= i) return true;
            return Builtins.GetNumber(n, i, ctx, out v, out err);
        }

        private static CellValue FnError(CellValue error)
        {
            return error.IsError ? error : CellValue.FromError(Errors.Value);
        }

        public static CellValue FnCombina(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 2, 2)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double nd, kd;
            if (!Num(n, 0, ctx, ref err, out nd) || !Num(n, 1, ctx, ref err, out kd)) return FnError(err);
            long n0 = (long)Math.Truncate(nd), k = (long)Math.Truncate(kd);
            if (n0 < 0 || k < 0 || n0 > 1000000000 || k > 1000000000) return CellValue.FromError(Errors.Num);
            if (n0 == 0) return CellValue.FromNumber(k == 0 ? 1 : 0);
            double result = 1;
            for (long i = 1; i <= k; i++)
            {
                result *= (n0 + i - 1) / (double)i;
                if (double.IsInfinity(result)) return CellValue.FromError(Errors.Num);
            }
            return CellValue.FromNumber(result);
        }

        public static CellValue FnPermutationA(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 2, 2)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double nd, kd;
            if (!Num(n, 0, ctx, ref err, out nd) || !Num(n, 1, ctx, ref err, out kd)) return FnError(err);
            long n0 = (long)Math.Truncate(nd), k = (long)Math.Truncate(kd);
            if (n0 < 0 || k < 0 || n0 > 1000000000 || k > 1000000000) return CellValue.FromError(Errors.Num);
            double result = Math.Pow(n0, k);
            return double.IsNaN(result) || double.IsInfinity(result)
                ? CellValue.FromError(Errors.Num) : CellValue.FromNumber(result);
        }

        public static CellValue FnMultinomial(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, -1)) return CellValue.FromError(Errors.Value);
            double sum = 0;
            List<double> values = new List<double>();
            for (int i = 0; i < n.Args.Count; i++)
            {
                CellValue err = CellValue.Empty; double v;
                if (!Num(n, i, ctx, ref err, out v)) return FnError(err);
                if (v < 0 || v > 170) return CellValue.FromError(Errors.Num);
                values.Add(Math.Truncate(v));
                sum += Math.Truncate(v);
            }
            if (sum > 170) return CellValue.FromError(Errors.Num);
            double logResult = LogFactorial(sum);
            foreach (double v in values) logResult -= LogFactorial(v);
            double result = Math.Exp(logResult);
            return double.IsNaN(result) || double.IsInfinity(result)
                ? CellValue.FromError(Errors.Num) : CellValue.FromNumber(result);
        }

        private static double LogFactorial(double value)
        {
            double result = 0;
            for (long i = 2; i <= (long)value; i++) result += Math.Log(i);
            return result;
        }

        public static CellValue FnSqrtPi(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 1)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double v;
            if (!Num(n, 0, ctx, ref err, out v)) return FnError(err);
            if (v < 0) return CellValue.FromError(Errors.Num);
            return CellValue.FromNumber(Math.Sqrt(Math.PI * v));
        }

        public static CellValue FnSeriesSum(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 4, 4)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double x, start, step;
            if (!Num(n, 0, ctx, ref err, out x) || !Num(n, 1, ctx, ref err, out start) ||
                !Num(n, 2, ctx, ref err, out step)) return FnError(err);
            Builtins.Matrix coefficients = Builtins.ToMatrix(Builtins.Arg(n, 3, ctx), ctx);
            double total = 0;
            for (int i = 0; i < coefficients.Cells.Count; i++)
            {
                CellValue cv = coefficients.Cells[i];
                if (cv.Kind != ValueKind.Number) return CellValue.FromError(Errors.Value);
                total += cv.Number * Math.Pow(x, start + i * step);
            }
            return CellValue.FromNumber(total);
        }

        public static CellValue FnSumX2MY2(FunctionNode n, EvalContext ctx) { return SumX2(n, ctx, -1); }
        public static CellValue FnSumX2PY2(FunctionNode n, EvalContext ctx) { return SumX2(n, ctx, 1); }
        public static CellValue FnSumXMY2(FunctionNode n, EvalContext ctx) { return SumX2(n, ctx, 0); }

        private static CellValue SumX2(FunctionNode n, EvalContext ctx, int mode)
        {
            if (Builtins.WrongArgs(n, 2, 2)) return CellValue.FromError(Errors.Value);
            Builtins.Matrix a = Builtins.ToMatrix(Builtins.Arg(n, 0, ctx), ctx);
            Builtins.Matrix b = Builtins.ToMatrix(Builtins.Arg(n, 1, ctx), ctx);
            if (a.Rows != b.Rows || a.Cols != b.Cols) return CellValue.FromError(Errors.NA);
            double total = 0;
            for (int i = 0; i < a.Cells.Count; i++)
            {
                CellValue av = a.Cells[i], bv = b.Cells[i];
                if (av.Kind != ValueKind.Number || bv.Kind != ValueKind.Number)
                    return CellValue.FromError(Errors.Value);
                double x = av.Number, y = bv.Number;
                total += mode < 0 ? x * x - y * y : mode > 0 ? x * x + y * y : (x - y) * (x - y);
            }
            return CellValue.FromNumber(total);
        }

        public static CellValue FnCeilingPrecise(FunctionNode n, EvalContext ctx) { return Precise(n, ctx, true); }
        public static CellValue FnFloorPrecise(FunctionNode n, EvalContext ctx) { return Precise(n, ctx, false); }
        public static CellValue FnIsoCeiling(FunctionNode n, EvalContext ctx) { return Precise(n, ctx, true); }

        private static CellValue Precise(FunctionNode n, EvalContext ctx, bool ceiling)
        {
            if (Builtins.WrongArgs(n, 1, 2)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double number, significance = 1;
            if (!Num(n, 0, ctx, ref err, out number) || !Opt(n, 1, ctx, ref err, ref significance)) return FnError(err);
            if (significance == 0) return CellValue.FromNumber(0);
            significance = Math.Abs(significance);
            double scaled = number / significance;
            double rounded = ceiling ? Math.Ceiling(scaled) : Math.Floor(scaled);
            return CellValue.FromNumber(rounded * significance);
        }

        public static CellValue FnBase(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 2, 3)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double number, radix, minimum = 0;
            if (!Num(n, 0, ctx, ref err, out number) || !Num(n, 1, ctx, ref err, out radix) ||
                !Opt(n, 2, ctx, ref err, ref minimum)) return FnError(err);
            long value = (long)Math.Truncate(number), r = (long)Math.Truncate(radix);
            long min = (long)Math.Truncate(minimum);
            if (value < 0 || r < 2 || r > 36 || min < 0 || min > 255) return CellValue.FromError(Errors.Num);
            const string digits = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ";
            if (value == 0) return CellValue.FromText(min <= 1 ? "0" : new string('0', (int)min));
            StringBuilder sb = new StringBuilder();
            while (value > 0)
            {
                sb.Insert(0, digits[(int)(value % r)]);
                value /= r;
            }
            while (sb.Length < min) sb.Insert(0, '0');
            return CellValue.FromText(sb.ToString());
        }

        public static CellValue FnDecimal(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 2, 2)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; string text; double radix;
            CellValue tv = Builtins.Arg(n, 0, ctx);
            text = EvalUtil.ToText(tv, ctx, out err);
            if (err.IsError) return err;
            if (!Num(n, 1, ctx, ref err, out radix)) return err;
            int r = (int)Math.Truncate(radix);
            if (r < 2 || r > 36 || string.IsNullOrEmpty(text)) return CellValue.FromError(Errors.Num);
            double result = 0;
            foreach (char ch in text.Trim())
            {
                int digit = ch >= '0' && ch <= '9' ? ch - '0' :
                    ch >= 'A' && ch <= 'Z' ? ch - 'A' + 10 :
                    ch >= 'a' && ch <= 'z' ? ch - 'a' + 10 : -1;
                if (digit < 0 || digit >= r) return CellValue.FromError(Errors.Num);
                result = result * r + digit;
            }
            return CellValue.FromNumber(result);
        }

        public static CellValue FnUnichar(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 1)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double d;
            if (!Num(n, 0, ctx, ref err, out d)) return err;
            int code = (int)Math.Truncate(d);
            if (code <= 0 || code > 0x10FFFF || (code >= 0xD800 && code <= 0xDFFF))
                return CellValue.FromError(Errors.Value);
            return CellValue.FromText(char.ConvertFromUtf32(code));
        }

        public static CellValue FnUnicode(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 1)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty;
            string text = EvalUtil.ToText(Builtins.Arg(n, 0, ctx), ctx, out err);
            if (err.IsError) return err;
            if (text.Length == 0) return CellValue.FromError(Errors.Value);
            return CellValue.FromNumber(char.ConvertToUtf32(text, 0));
        }

        private static List<string> Pieces(string text)
        {
            List<string> pieces = new List<string>();
            for (int i = 0; i < text.Length; i++)
            {
                if (char.IsHighSurrogate(text[i]) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
                {
                    pieces.Add(text.Substring(i, 2)); i++;
                }
                else pieces.Add(text.Substring(i, 1));
            }
            return pieces;
        }

        private static int ByteLength(string piece) { return Encoding.UTF8.GetByteCount(piece); }

        private static int PieceCountForBytes(List<string> pieces, int bytes, bool fromEnd)
        {
            int count = 0, total = 0;
            if (fromEnd)
                for (int i = pieces.Count - 1; i >= 0; i--)
                    if (total + ByteLength(pieces[i]) <= bytes) { total += ByteLength(pieces[i]); count++; }
                    else break;
            else
                for (int i = 0; i < pieces.Count; i++)
                    if (total + ByteLength(pieces[i]) <= bytes) { total += ByteLength(pieces[i]); count++; }
                    else break;
            return count;
        }

        private static CellValue TextArg(FunctionNode n, int i, EvalContext ctx, out string text, out CellValue err)
        {
            text = EvalUtil.ToText(Builtins.Arg(n, i, ctx), ctx, out err);
            return err.IsError ? err : CellValue.Empty;
        }

        public static CellValue FnLenB(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 1)) return CellValue.FromError(Errors.Value);
            string text; CellValue err; CellValue e = TextArg(n, 0, ctx, out text, out err);
            return e.IsError ? e : CellValue.FromNumber(Encoding.UTF8.GetByteCount(text));
        }

        public static CellValue FnLeftB(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 2, 2)) return CellValue.FromError(Errors.Value);
            string text; CellValue err; CellValue e = TextArg(n, 0, ctx, out text, out err);
            if (e.IsError) return e;
            double bytes; if (!Num(n, 1, ctx, ref err, out bytes)) return err;
            int count = PieceCountForBytes(Pieces(text), Math.Max(0, (int)Math.Truncate(bytes)), false);
            List<string> pieces = Pieces(text);
            return CellValue.FromText(string.Concat(pieces.GetRange(0, Math.Min(count, pieces.Count))));
        }

        public static CellValue FnRightB(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 2, 2)) return CellValue.FromError(Errors.Value);
            string text; CellValue err; CellValue e = TextArg(n, 0, ctx, out text, out err);
            if (e.IsError) return e;
            double bytes; if (!Num(n, 1, ctx, ref err, out bytes)) return err;
            List<string> pieces = Pieces(text);
            int count = PieceCountForBytes(pieces, Math.Max(0, (int)Math.Truncate(bytes)), true);
            return CellValue.FromText(string.Concat(pieces.GetRange(pieces.Count - count, count)));
        }

        public static CellValue FnMidB(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 3, 3)) return CellValue.FromError(Errors.Value);
            string text; CellValue err; CellValue e = TextArg(n, 0, ctx, out text, out err);
            if (e.IsError) return e;
            double startD, lengthD;
            if (!Num(n, 1, ctx, ref err, out startD) || !Num(n, 2, ctx, ref err, out lengthD)) return err;
            int skip = Math.Max(0, (int)Math.Truncate(startD) - 1);
            int remaining = Math.Max(0, (int)Math.Truncate(lengthD));
            StringBuilder sb = new StringBuilder();
            foreach (string piece in Pieces(text))
            {
                int len = ByteLength(piece);
                if (skip >= len) { skip -= len; continue; }
                if (remaining <= 0) break;
                sb.Append(piece);
                remaining -= len;
            }
            return CellValue.FromText(sb.ToString());
        }

        public static CellValue FnFindB(FunctionNode n, EvalContext ctx, bool matchCase)
        {
            if (Builtins.WrongArgs(n, 2, 3)) return CellValue.FromError(Errors.Value);
            string find, within, errText; CellValue err;
            CellValue e = TextArg(n, 0, ctx, out find, out err);
            if (e.IsError) return e;
            e = TextArg(n, 1, ctx, out within, out err);
            if (e.IsError) return e;
            double start = 1; if (n.Args.Count >= 3 && !Num(n, 2, ctx, ref err, out start)) return err;
            int pos = Math.Max(1, (int)Math.Truncate(start)) - 1;
            if (pos > within.Length) return CellValue.FromError(Errors.Value);
            int at = within.IndexOf(find, pos, matchCase ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase);
            if (at < 0) return CellValue.FromError(Errors.Value);
            return CellValue.FromNumber(Encoding.UTF8.GetByteCount(within.Substring(0, at)) + 1);
        }

        public static CellValue FnReplaceB(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 4, 4)) return CellValue.FromError(Errors.Value);
            string text, replacement; CellValue err;
            CellValue e = TextArg(n, 0, ctx, out text, out err);
            if (e.IsError) return e;
            e = TextArg(n, 3, ctx, out replacement, out err);
            if (e.IsError) return e;
            double startD, lengthD;
            if (!Num(n, 1, ctx, ref err, out startD) || !Num(n, 2, ctx, ref err, out lengthD)) return err;
            int start = Math.Max(1, (int)Math.Truncate(startD));
            int length = Math.Max(0, (int)Math.Truncate(lengthD));
            List<string> pieces = Pieces(text);
            int consumed = 0, begin = pieces.Count, end = pieces.Count;
            for (int i = 0; i < pieces.Count; i++)
            {
                int len = ByteLength(pieces[i]);
                if (begin == pieces.Count && consumed + len >= start) begin = i;
                if (consumed + len >= start + length) { end = i; break; }
                consumed += len;
            }
            if (begin == pieces.Count) begin = pieces.Count;
            if (end < begin) end = begin;
            return CellValue.FromText(string.Concat(pieces.GetRange(0, begin)) + replacement +
                string.Concat(pieces.GetRange(end, pieces.Count - end)));
        }
    }
}

using System;
using System.Collections.Generic;

namespace MiniCell
{
    /// <summary>Distribuciones, pruebas de hipotesis y estadistica descriptiva.</summary>
    internal static class StatisticalFunctions
    {
        private static readonly double[] Lanczos = {
            0.99999999999980993, 676.5203681218851, -1259.1392167224028, 771.32342877765313,
            -176.61502916214059, 12.507343278686905, -0.13857109526572012,
            9.9843695780195716e-6, 1.5056327351493116e-7 };

        private static bool Num(FunctionNode n, int i, EvalContext ctx, ref CellValue err, out double v)
        {
            return Builtins.GetNumber(n, i, ctx, out v, out err);
        }

        private static bool Opt(FunctionNode n, int i, EvalContext ctx, ref CellValue err, ref double v)
        {
            if (n.Args.Count <= i) return true;
            return Builtins.GetNumber(n, i, ctx, out v, out err);
        }

        private static List<double> Collect(FunctionNode n, int i, EvalContext ctx, ref CellValue err)
        {
            List<double> list = new List<double>();
            CellValue arg = Builtins.Arg(n, i, ctx);
            if (arg.IsError) { err = arg; return null; }
            if (arg.Kind == ValueKind.Range)
            {
                foreach (CellValue cv in Builtins.RangeValues(arg.Range, ctx))
                {
                    if (cv.IsError) { err = cv; return null; }
                    if (cv.Kind == ValueKind.Number) list.Add(cv.Number);
                }
            }
            else if (arg.Kind == ValueKind.Number) list.Add(arg.Number);
            else if (arg.Kind == ValueKind.Array && arg.Values != null)
            {
                foreach (CellValue cv in arg.Values)
                {
                    if (cv.IsError) { err = cv; return null; }
                    if (cv.Kind == ValueKind.Number) list.Add(cv.Number);
                }
            }
            else { err = CellValue.FromError(Errors.Value); return null; }
            return list;
        }

        private static double LogGamma(double x)
        {
            if (x <= 0 && x == Math.Floor(x)) return double.NaN;
            if (x < 0.5) return Math.Log(Math.PI / Math.Sin(Math.PI * x)) - LogGamma(1 - x);
            x -= 1;
            double a = Lanczos[0];
            for (int i = 1; i < 9; i++) a += Lanczos[i] / (x + i);
            double t = x + 7.5;
            return 0.5 * Math.Log(2 * Math.PI) + (x + 0.5) * Math.Log(t) - t + Math.Log(a);
        }

        private static double Gamma(double x)
        {
            double lg = LogGamma(x);
            return double.IsNaN(lg) ? double.NaN : Math.Exp(lg);
        }

        private static double ErfSeries(double x)
        {
            double x2 = x * x, term = x, sum = x;
            for (int n = 1; n < 300; n++)
            {
                term *= -x2 / n;
                double add = term / (2 * n + 1);
                sum += add;
                if (Math.Abs(add) < 1e-18 * Math.Abs(sum)) break;
            }
            return 2.0 / Math.Sqrt(Math.PI) * sum;
        }

        private static double ErfcCf(double x)
        {
            double tiny = 1e-300;
            double f = x, c = x, d = 0;
            for (int n = 1; n < 300; n++)
            {
                double an = n / 2.0;
                d = x + an * d;
                if (Math.Abs(d) < tiny) d = tiny;
                c = x + an / c;
                if (Math.Abs(c) < tiny) c = tiny;
                d = 1 / d;
                double delta = c * d;
                f *= delta;
                if (Math.Abs(delta - 1) < 1e-16) break;
            }
            return Math.Exp(-x * x) / Math.Sqrt(Math.PI) / f;
        }

        private static double Erf(double x)
        {
            if (Math.Abs(x) < 2.0) return ErfSeries(x);
            return x > 0 ? 1 - ErfcCf(x) : ErfcCf(-x) - 1;
        }

        private static double NormCdf(double z)
        {
            return 0.5 * (1 + Erf(z / Math.Sqrt(2)));
        }

        private static double NormPdf(double z)
        {
            return Math.Exp(-0.5 * z * z) / Math.Sqrt(2 * Math.PI);
        }

        private static double NormInv(double p)
        {
            if (p <= 0 || p >= 1) return double.NaN;
            double[] a = { -3.969683028665376e+01, 2.209460984245205e+02, -2.759285104469687e+02,
                           1.383577518672690e+02, -3.066479806614716e+01, 2.506628277459239e+00 };
            double[] b = { -5.447609879822406e+01, 1.615858368580409e+02, -1.556989798598866e+02,
                           6.680131188771972e+01, -1.328068155288572e+01 };
            double[] c = { -7.784894002430293e-03, -3.223964580411365e-01, -2.400758277161838e+00,
                           -2.549732539343734e+00, 4.374664141464968e+00, 2.938163982698783e+00 };
            double[] d = { 7.784695709041462e-03, 3.224671290700398e-01, 2.445134137142996e+00,
                           3.754408661907416e+00 };
            double plow = 0.02425, phigh = 1 - plow, q, r, x;
            if (p < plow)
            {
                q = Math.Sqrt(-2 * Math.Log(p));
                x = (((((c[0] * q + c[1]) * q + c[2]) * q + c[3]) * q + c[4]) * q + c[5]) /
                    ((((d[0] * q + d[1]) * q + d[2]) * q + d[3]) * q + 1);
            }
            else if (p <= phigh)
            {
                q = p - 0.5; r = q * q;
                x = (((((a[0] * r + a[1]) * r + a[2]) * r + a[3]) * r + a[4]) * r + a[5]) * q /
                    (((((b[0] * r + b[1]) * r + b[2]) * r + b[3]) * r + b[4]) * r + 1);
            }
            else
            {
                q = Math.Sqrt(-2 * Math.Log(1 - p));
                x = -(((((c[0] * q + c[1]) * q + c[2]) * q + c[3]) * q + c[4]) * q + c[5]) /
                     ((((d[0] * q + d[1]) * q + d[2]) * q + d[3]) * q + 1);
            }
            double e = NormCdf(x) - p;
            x -= e / NormPdf(x);
            return x;
        }

        private static double GammaP(double a, double x)
        {
            if (x <= 0) return 0;
            if (x < a + 1)
            {
                double sum = 1.0 / a, del = sum, ap = a;
                for (int n = 1; n < 500; n++)
                {
                    ap += 1; del *= x / ap; sum += del;
                    if (Math.Abs(del) < Math.Abs(sum) * 1e-16) break;
                }
                return sum * Math.Exp(-x + a * Math.Log(x) - LogGamma(a));
            }
            return 1 - GammaQ(a, x);
        }

        private static double GammaQ(double a, double x)
        {
            if (x <= 0) return 1;
            if (x < a + 1) return 1 - GammaP(a, x);
            double tiny = 1e-300;
            double b = x + 1 - a, c = 1 / tiny, d = 1 / b, h = d;
            for (int i = 1; i < 500; i++)
            {
                double an = -i * (i - a);
                b += 2;
                d = an * d + b; if (Math.Abs(d) < tiny) d = tiny;
                c = b + an / c; if (Math.Abs(c) < tiny) c = tiny;
                d = 1 / d;
                double del = d * c;
                h *= del;
                if (Math.Abs(del - 1) < 1e-16) break;
            }
            return Math.Exp(-x + a * Math.Log(x) - LogGamma(a)) * h;
        }

        private static double BetaCf(double a, double b, double x)
        {
            double tiny = 1e-300;
            double qab = a + b, qap = a + 1, qam = a - 1;
            double c = 1, d = 1 - qab * x / qap;
            if (Math.Abs(d) < tiny) d = tiny;
            d = 1 / d;
            double h = d;
            for (int m = 1; m < 500; m++)
            {
                int m2 = 2 * m;
                double aa = m * (b - m) * x / ((qam + m2) * (a + m2));
                d = 1 + aa * d; if (Math.Abs(d) < tiny) d = tiny;
                c = 1 + aa / c; if (Math.Abs(c) < tiny) c = tiny;
                d = 1 / d; h *= d * c;
                aa = -(a + m) * (qab + m) * x / ((a + m2) * (qap + m2));
                d = 1 + aa * d; if (Math.Abs(d) < tiny) d = tiny;
                c = 1 + aa / c; if (Math.Abs(c) < tiny) c = tiny;
                d = 1 / d;
                double del = d * c;
                h *= del;
                if (Math.Abs(del - 1) < 1e-16) break;
            }
            return h;
        }

        private static double BetaI(double a, double b, double x)
        {
            if (x <= 0) return 0;
            if (x >= 1) return 1;
            double bt = Math.Exp(LogGamma(a + b) - LogGamma(a) - LogGamma(b) + a * Math.Log(x) + b * Math.Log(1 - x));
            if (x < (a + 1) / (a + b + 2)) return bt * BetaCf(a, b, x) / a;
            return 1 - bt * BetaCf(b, a, 1 - x) / b;
        }

        private static double Invert(Func<double, double> cdf, double p, double lo, double hi)
        {
            for (int i = 0; i < 220; i++)
            {
                double mid = (lo + hi) / 2;
                if (cdf(mid) < p) lo = mid; else hi = mid;
            }
            return (lo + hi) / 2;
        }

        private static double TCdf(double t, double df)
        {
            double x = df / (df + t * t);
            double tail = 0.5 * BetaI(df / 2, 0.5, x);
            return t >= 0 ? 1 - tail : tail;
        }

        private static double ChiCdf(double x, double df)
        {
            return x <= 0 ? 0 : GammaP(df / 2, x / 2);
        }

        private static double FCdf(double x, double d1, double d2)
        {
            if (x <= 0) return 0;
            return BetaI(d1 / 2, d2 / 2, d1 * x / (d1 * x + d2));
        }

        private static double BetaPdf(double x, double a, double b)
        {
            if (x <= 0 || x >= 1) return 0;
            return Math.Exp(LogGamma(a + b) - LogGamma(a) - LogGamma(b) + (a - 1) * Math.Log(x) + (b - 1) * Math.Log(1 - x));
        }

        public static CellValue FnGamma(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 1)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double x;
            if (!Num(n, 0, ctx, ref err, out x)) return err;
            if (x <= 0 && x == Math.Floor(x)) return CellValue.FromError(Errors.Num);
            return CellValue.FromNumber(Gamma(x));
        }

        public static CellValue FnGammaLn(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 1)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double x;
            if (!Num(n, 0, ctx, ref err, out x)) return err;
            if (x <= 0) return CellValue.FromError(Errors.Num);
            return CellValue.FromNumber(LogGamma(x));
        }

        public static CellValue FnNormDist(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 3, 4)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double x, mean, sd, cum = 1;
            if (!Num(n, 0, ctx, ref err, out x)) return err;
            if (!Num(n, 1, ctx, ref err, out mean)) return err;
            if (!Num(n, 2, ctx, ref err, out sd)) return err;
            if (!Opt(n, 3, ctx, ref err, ref cum)) return err;
            if (sd <= 0) return CellValue.FromError(Errors.Num);
            double z = (x - mean) / sd;
            return CellValue.FromNumber(cum != 0 ? NormCdf(z) : NormPdf(z) / sd);
        }

        public static CellValue FnNormInv(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 2, 3)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double p, mean = 0, sd = 1;
            if (!Num(n, 0, ctx, ref err, out p)) return err;
            if (!Opt(n, 1, ctx, ref err, ref mean)) return err;
            if (!Opt(n, 2, ctx, ref err, ref sd)) return err;
            if (p <= 0 || p >= 1 || sd <= 0) return CellValue.FromError(Errors.Num);
            return CellValue.FromNumber(mean + sd * NormInv(p));
        }

        public static CellValue FnNormSDist(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 2)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double z, cum = 1;
            if (!Num(n, 0, ctx, ref err, out z)) return err;
            if (!Opt(n, 1, ctx, ref err, ref cum)) return err;
            return CellValue.FromNumber(cum != 0 ? NormCdf(z) : NormPdf(z));
        }

        public static CellValue FnNormSInv(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 1)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double p;
            if (!Num(n, 0, ctx, ref err, out p)) return err;
            if (p <= 0 || p >= 1) return CellValue.FromError(Errors.Num);
            return CellValue.FromNumber(NormInv(p));
        }
        public static CellValue FnLogNormDist(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 3, 4)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double x, mean, sd, cum = 1;
            if (!Num(n, 0, ctx, ref err, out x)) return err;
            if (!Num(n, 1, ctx, ref err, out mean)) return err;
            if (!Num(n, 2, ctx, ref err, out sd)) return err;
            if (!Opt(n, 3, ctx, ref err, ref cum)) return err;
            if (x <= 0 || sd <= 0) return CellValue.FromError(Errors.Num);
            double z = (Math.Log(x) - mean) / sd;
            return CellValue.FromNumber(cum != 0 ? NormCdf(z) : NormPdf(z) / (x * sd));
        }

        public static CellValue FnLogNormInv(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 3, 3)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double p, mean, sd;
            if (!Num(n, 0, ctx, ref err, out p)) return err;
            if (!Num(n, 1, ctx, ref err, out mean)) return err;
            if (!Num(n, 2, ctx, ref err, out sd)) return err;
            if (p <= 0 || p >= 1 || sd <= 0) return CellValue.FromError(Errors.Num);
            return CellValue.FromNumber(Math.Exp(mean + sd * NormInv(p)));
        }

        public static CellValue FnTDist(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 3, 3)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double x, df, cum;
            if (!Num(n, 0, ctx, ref err, out x)) return err;
            if (!Num(n, 1, ctx, ref err, out df)) return err;
            if (!Num(n, 2, ctx, ref err, out cum)) return err;
            if (df < 1) return CellValue.FromError(Errors.Num);
            if (cum != 0) return CellValue.FromNumber(TCdf(x, df));
            double c = Math.Exp(LogGamma((df + 1) / 2) - LogGamma(df / 2)) / Math.Sqrt(df * Math.PI);
            return CellValue.FromNumber(c * Math.Pow(1 + x * x / df, -(df + 1) / 2));
        }

        public static CellValue FnTDist2T(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 2, 2)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double x, df;
            if (!Num(n, 0, ctx, ref err, out x)) return err;
            if (!Num(n, 1, ctx, ref err, out df)) return err;
            if (df < 1 || x < 0) return CellValue.FromError(Errors.Num);
            return CellValue.FromNumber(2 * (1 - TCdf(x, df)));
        }

        public static CellValue FnTDistRt(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 2, 2)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double x, df;
            if (!Num(n, 0, ctx, ref err, out x)) return err;
            if (!Num(n, 1, ctx, ref err, out df)) return err;
            if (df < 1) return CellValue.FromError(Errors.Num);
            return CellValue.FromNumber(1 - TCdf(x, df));
        }

        public static CellValue FnTInv(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 2, 2)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double p, df;
            if (!Num(n, 0, ctx, ref err, out p)) return err;
            if (!Num(n, 1, ctx, ref err, out df)) return err;
            if (p <= 0 || p >= 1 || df < 1) return CellValue.FromError(Errors.Num);
            return CellValue.FromNumber(Invert(delegate(double t) { return TCdf(t, df); }, p, -1e6, 1e6));
        }

        public static CellValue FnTInv2T(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 2, 2)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double p, df;
            if (!Num(n, 0, ctx, ref err, out p)) return err;
            if (!Num(n, 1, ctx, ref err, out df)) return err;
            if (p <= 0 || p >= 1 || df < 1) return CellValue.FromError(Errors.Num);
            double target = 1 - p / 2;
            return CellValue.FromNumber(Invert(delegate(double t) { return TCdf(t, df); }, target, 0, 1e6));
        }

        public static CellValue FnChiDist(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 2, 3)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double x, df, cum = 1;
            if (!Num(n, 0, ctx, ref err, out x)) return err;
            if (!Num(n, 1, ctx, ref err, out df)) return err;
            if (!Opt(n, 2, ctx, ref err, ref cum)) return err;
            if (x < 0 || df < 1) return CellValue.FromError(Errors.Num);
            if (cum != 0) return CellValue.FromNumber(ChiCdf(x, df));
            double pdf = Math.Exp((df / 2 - 1) * Math.Log(x) - x / 2 - LogGamma(df / 2) - (df / 2) * Math.Log(2));
            return CellValue.FromNumber(pdf);
        }

        public static CellValue FnChiDistRt(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 2, 2)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double x, df;
            if (!Num(n, 0, ctx, ref err, out x)) return err;
            if (!Num(n, 1, ctx, ref err, out df)) return err;
            if (x < 0 || df < 1) return CellValue.FromError(Errors.Num);
            return CellValue.FromNumber(GammaQ(df / 2, x / 2));
        }

        public static CellValue FnChiInv(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 2, 2)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double p, df;
            if (!Num(n, 0, ctx, ref err, out p)) return err;
            if (!Num(n, 1, ctx, ref err, out df)) return err;
            if (p <= 0 || p >= 1 || df < 1) return CellValue.FromError(Errors.Num);
            return CellValue.FromNumber(Invert(delegate(double x) { return ChiCdf(x, df); }, p, 0, 1e6));
        }

        public static CellValue FnChiInvRt(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 2, 2)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double p, df;
            if (!Num(n, 0, ctx, ref err, out p)) return err;
            if (!Num(n, 1, ctx, ref err, out df)) return err;
            if (p <= 0 || p >= 1 || df < 1) return CellValue.FromError(Errors.Num);
            return CellValue.FromNumber(Invert(delegate(double x) { return ChiCdf(x, df); }, 1 - p, 0, 1e6));
        }

        public static CellValue FnFDist(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 3, 4)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double x, d1, d2, cum = 1;
            if (!Num(n, 0, ctx, ref err, out x)) return err;
            if (!Num(n, 1, ctx, ref err, out d1)) return err;
            if (!Num(n, 2, ctx, ref err, out d2)) return err;
            if (!Opt(n, 3, ctx, ref err, ref cum)) return err;
            if (x < 0 || d1 < 1 || d2 < 1) return CellValue.FromError(Errors.Num);
            if (cum != 0) return CellValue.FromNumber(FCdf(x, d1, d2));
            double pdf = Math.Exp(LogGamma((d1 + d2) / 2) - LogGamma(d1 / 2) - LogGamma(d2 / 2) +
                                  (d1 / 2) * Math.Log(d1 / d2) + (d1 / 2 - 1) * Math.Log(x) -
                                  ((d1 + d2) / 2) * Math.Log(1 + d1 * x / d2));
            return CellValue.FromNumber(pdf);
        }

        public static CellValue FnFDistRt(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 3, 3)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double x, d1, d2;
            if (!Num(n, 0, ctx, ref err, out x)) return err;
            if (!Num(n, 1, ctx, ref err, out d1)) return err;
            if (!Num(n, 2, ctx, ref err, out d2)) return err;
            if (x < 0 || d1 < 1 || d2 < 1) return CellValue.FromError(Errors.Num);
            return CellValue.FromNumber(1 - FCdf(x, d1, d2));
        }

        public static CellValue FnFInv(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 3, 3)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double p, d1, d2;
            if (!Num(n, 0, ctx, ref err, out p)) return err;
            if (!Num(n, 1, ctx, ref err, out d1)) return err;
            if (!Num(n, 2, ctx, ref err, out d2)) return err;
            if (p <= 0 || p >= 1 || d1 < 1 || d2 < 1) return CellValue.FromError(Errors.Num);
            return CellValue.FromNumber(Invert(delegate(double x) { return FCdf(x, d1, d2); }, p, 0, 1e7));
        }

        public static CellValue FnFInvRt(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 3, 3)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double p, d1, d2;
            if (!Num(n, 0, ctx, ref err, out p)) return err;
            if (!Num(n, 1, ctx, ref err, out d1)) return err;
            if (!Num(n, 2, ctx, ref err, out d2)) return err;
            if (p <= 0 || p >= 1 || d1 < 1 || d2 < 1) return CellValue.FromError(Errors.Num);
            return CellValue.FromNumber(Invert(delegate(double x) { return FCdf(x, d1, d2); }, 1 - p, 0, 1e7));
        }

        public static CellValue FnBetaDist(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 3, 6)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double x, a, b, cum = 1, lo = 0, hi = 1;
            if (!Num(n, 0, ctx, ref err, out x)) return err;
            if (!Num(n, 1, ctx, ref err, out a)) return err;
            if (!Num(n, 2, ctx, ref err, out b)) return err;
            if (!Opt(n, 3, ctx, ref err, ref cum)) return err;
            bool scaled = n.Args.Count >= 6;
            if (!Opt(n, 4, ctx, ref err, ref lo)) return err;
            if (!Opt(n, 5, ctx, ref err, ref hi)) return err;
            if (a <= 0 || b <= 0) return CellValue.FromError(Errors.Num);
            if (scaled && hi <= lo) return CellValue.FromError(Errors.Num);
            if (x < lo || x > hi) return CellValue.FromError(Errors.Num);
            double z = scaled ? (x - lo) / (hi - lo) : x;
            if (cum != 0) return CellValue.FromNumber(BetaI(a, b, z));
            return CellValue.FromNumber(scaled ? BetaPdf(z, a, b) / (hi - lo) : BetaPdf(z, a, b));
        }

        public static CellValue FnBetaInv(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 3, 5)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double p, a, b, lo = 0, hi = 1;
            if (!Num(n, 0, ctx, ref err, out p)) return err;
            if (!Num(n, 1, ctx, ref err, out a)) return err;
            if (!Num(n, 2, ctx, ref err, out b)) return err;
            if (!Opt(n, 3, ctx, ref err, ref lo)) return err;
            if (!Opt(n, 4, ctx, ref err, ref hi)) return err;
            if (p <= 0 || p >= 1 || a <= 0 || b <= 0 || hi <= lo) return CellValue.FromError(Errors.Num);
            double z = Invert(delegate(double t) { return BetaI(a, b, t); }, p, 0, 1);
            return CellValue.FromNumber(lo + z * (hi - lo));
        }

        public static CellValue FnGammaDist(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 3, 4)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double x, a, b, cum = 1;
            if (!Num(n, 0, ctx, ref err, out x)) return err;
            if (!Num(n, 1, ctx, ref err, out a)) return err;
            if (!Num(n, 2, ctx, ref err, out b)) return err;
            if (!Opt(n, 3, ctx, ref err, ref cum)) return err;
            if (x < 0 || a <= 0 || b <= 0) return CellValue.FromError(Errors.Num);
            if (cum != 0) return CellValue.FromNumber(GammaP(a, x / b));
            double pdf = Math.Exp((a - 1) * Math.Log(x) - x / b - LogGamma(a) - a * Math.Log(b));
            return CellValue.FromNumber(pdf);
        }

        public static CellValue FnGammaInv(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 3, 3)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double p, a, b;
            if (!Num(n, 0, ctx, ref err, out p)) return err;
            if (!Num(n, 1, ctx, ref err, out a)) return err;
            if (!Num(n, 2, ctx, ref err, out b)) return err;
            if (p <= 0 || p >= 1 || a <= 0 || b <= 0) return CellValue.FromError(Errors.Num);
            return CellValue.FromNumber(b * Invert(delegate(double x) { return GammaP(a, x); }, p, 0, 1e7));
        }

        public static CellValue FnExponDist(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 2, 3)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double x, lambda, cum = 1;
            if (!Num(n, 0, ctx, ref err, out x)) return err;
            if (!Num(n, 1, ctx, ref err, out lambda)) return err;
            if (!Opt(n, 2, ctx, ref err, ref cum)) return err;
            if (x < 0 || lambda <= 0) return CellValue.FromError(Errors.Num);
            return CellValue.FromNumber(cum != 0 ? 1 - Math.Exp(-lambda * x) : lambda * Math.Exp(-lambda * x));
        }

        public static CellValue FnPoisson(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 2, 3)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double x, mean, cum = 1;
            if (!Num(n, 0, ctx, ref err, out x)) return err;
            if (!Num(n, 1, ctx, ref err, out mean)) return err;
            if (!Opt(n, 2, ctx, ref err, ref cum)) return err;
            if (x < 0 || mean <= 0) return CellValue.FromError(Errors.Num);
            if (cum != 0) return CellValue.FromNumber(GammaQ(Math.Floor(x) + 1, mean));
            double pdf = Math.Exp(-mean + Math.Floor(x) * Math.Log(mean) - LogGamma(Math.Floor(x) + 1));
            return CellValue.FromNumber(pdf);
        }

        public static CellValue FnBinomDist(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 3, 4)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double k, trials, p, cum = 1;
            if (!Num(n, 0, ctx, ref err, out k)) return err;
            if (!Num(n, 1, ctx, ref err, out trials)) return err;
            if (!Num(n, 2, ctx, ref err, out p)) return err;
            if (!Opt(n, 3, ctx, ref err, ref cum)) return err;
            int x = (int)Math.Floor(k), nn = (int)Math.Floor(trials);
            if (x < 0 || nn < 0 || x > nn || p < 0 || p > 1) return CellValue.FromError(Errors.Num);
            if (cum != 0) return CellValue.FromNumber(x == nn ? 1 : BetaI(nn - x, x + 1, 1 - p));
            return CellValue.FromNumber(BinomPdf(x, nn, p));
        }

        private static double BinomPdf(int x, int nn, double p)
        {
            if (p <= 0) return x == 0 ? 1 : 0;
            if (p >= 1) return x == nn ? 1 : 0;
            return Math.Exp(LogGamma(nn + 1) - LogGamma(x + 1) - LogGamma(nn - x + 1) +
                            x * Math.Log(p) + (nn - x) * Math.Log(1 - p));
        }

        public static CellValue FnBinomInv(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 3, 3)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double trials, p, alpha;
            if (!Num(n, 0, ctx, ref err, out trials)) return err;
            if (!Num(n, 1, ctx, ref err, out p)) return err;
            if (!Num(n, 2, ctx, ref err, out alpha)) return err;
            int nn = (int)Math.Floor(trials);
            if (nn < 0 || p < 0 || p > 1 || alpha <= 0 || alpha >= 1) return CellValue.FromError(Errors.Num);
            double acc = 0;
            for (int x = 0; x <= nn; x++)
            {
                acc += BinomPdf(x, nn, p);
                if (acc >= alpha) return CellValue.FromNumber(x);
            }
            return CellValue.FromNumber(nn);
        }

        public static CellValue FnNegBinom(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 3, 4)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double f, s, p, cum = 1;
            if (!Num(n, 0, ctx, ref err, out f)) return err;
            if (!Num(n, 1, ctx, ref err, out s)) return err;
            if (!Num(n, 2, ctx, ref err, out p)) return err;
            if (!Opt(n, 3, ctx, ref err, ref cum)) return err;
            if (f < 0 || s < 1 || p <= 0 || p > 1) return CellValue.FromError(Errors.Num);
            if (cum != 0) return CellValue.FromNumber(BetaI(p, s, f + 1));
            return CellValue.FromNumber(Math.Exp(LogGamma(f + s) - LogGamma(s) - LogGamma(f + 1) +
                                                 s * Math.Log(p) + f * Math.Log(1 - p)));
        }

        public static CellValue FnHypGeom(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 4, 5)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double k, draws, succ, pop, cum = 0;
            if (!Num(n, 0, ctx, ref err, out k)) return err;
            if (!Num(n, 1, ctx, ref err, out draws)) return err;
            if (!Num(n, 2, ctx, ref err, out succ)) return err;
            if (!Num(n, 3, ctx, ref err, out pop)) return err;
            if (!Opt(n, 4, ctx, ref err, ref cum)) return err;
            int x = (int)Math.Floor(k), nn = (int)Math.Floor(draws), ss = (int)Math.Floor(succ), pp = (int)Math.Floor(pop);
            if (x < 0 || nn < 0 || ss < 0 || pp < 1 || nn > pp || ss > pp) return CellValue.FromError(Errors.Num);
            if (cum != 0)
            {
                double acc = 0;
                for (int i = 0; i <= x; i++) acc += HypPdf(i, nn, ss, pp);
                return CellValue.FromNumber(acc);
            }
            return CellValue.FromNumber(HypPdf(x, nn, ss, pp));
        }

        private static double HypPdf(int x, int draws, int succ, int pop)
        {
            if (x < 0 || x > draws || x > succ || draws - x > pop - succ) return 0;
            return Math.Exp(LogGamma(succ + 1) - LogGamma(x + 1) - LogGamma(succ - x + 1) +
                            LogGamma(pop - succ + 1) - LogGamma(draws - x + 1) - LogGamma(pop - succ - draws + x + 1) -
                            (LogGamma(pop + 1) - LogGamma(draws + 1) - LogGamma(pop - draws + 1)));
        }

        public static CellValue FnWeibull(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 3, 4)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double x, alpha, beta, cum = 1;
            if (!Num(n, 0, ctx, ref err, out x)) return err;
            if (!Num(n, 1, ctx, ref err, out alpha)) return err;
            if (!Num(n, 2, ctx, ref err, out beta)) return err;
            if (!Opt(n, 3, ctx, ref err, ref cum)) return err;
            if (x < 0 || alpha <= 0 || beta <= 0) return CellValue.FromError(Errors.Num);
            if (cum != 0) return CellValue.FromNumber(1 - Math.Exp(-Math.Pow(x / beta, alpha)));
            return CellValue.FromNumber(alpha / Math.Pow(beta, alpha) * Math.Pow(x, alpha - 1) * Math.Exp(-Math.Pow(x / beta, alpha)));
        }

        public static CellValue FnConfidenceNorm(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 3, 3)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double alpha, sd, size;
            if (!Num(n, 0, ctx, ref err, out alpha)) return err;
            if (!Num(n, 1, ctx, ref err, out sd)) return err;
            if (!Num(n, 2, ctx, ref err, out size)) return err;
            if (alpha <= 0 || alpha >= 1 || sd <= 0 || size < 1) return CellValue.FromError(Errors.Num);
            return CellValue.FromNumber(NormInv(1 - alpha / 2) * sd / Math.Sqrt(Math.Floor(size)));
        }

        public static CellValue FnConfidenceT(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 3, 3)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double alpha, sd, size;
            if (!Num(n, 0, ctx, ref err, out alpha)) return err;
            if (!Num(n, 1, ctx, ref err, out sd)) return err;
            if (!Num(n, 2, ctx, ref err, out size)) return err;
            if (alpha <= 0 || alpha >= 1 || sd <= 0 || size < 2) return CellValue.FromError(Errors.Num);
            double df = Math.Floor(size) - 1;
            double t = Invert(delegate(double x) { return TCdf(x, df); }, 1 - alpha / 2, 0, 1e6);
            return CellValue.FromNumber(t * sd / Math.Sqrt(Math.Floor(size)));
        }

        private static double Mean(List<double> v)
        {
            double s = 0;
            for (int i = 0; i < v.Count; i++) s += v[i];
            return v.Count == 0 ? 0 : s / v.Count;
        }

        private static double Variance(List<double> v)
        {
            if (v.Count < 2) return 0;
            double m = Mean(v), s = 0;
            for (int i = 0; i < v.Count; i++) { double d = v[i] - m; s += d * d; }
            return s / (v.Count - 1);
        }

        public static CellValue FnTTest(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 4, 4)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double tails, type;
            List<double> a = Collect(n, 0, ctx, ref err); if (a == null) return err;
            List<double> b = Collect(n, 1, ctx, ref err); if (b == null) return err;
            if (!Num(n, 2, ctx, ref err, out tails)) return err;
            if (!Num(n, 3, ctx, ref err, out type)) return err;
            if (a.Count < 2 || b.Count < 2) return CellValue.FromError(Errors.Div0);
            double t, df;
            if ((int)type == 1)
            {
                if (a.Count != b.Count) return CellValue.FromError(Errors.NA);
                int k = a.Count;
                double sum = 0, sum2 = 0;
                for (int i = 0; i < k; i++) { double d = a[i] - b[i]; sum += d; sum2 += d * d; }
                double mean = sum / k;
                double var = (sum2 - k * mean * mean) / (k - 1);
                if (var <= 0) return CellValue.FromError(Errors.Div0);
                t = mean / Math.Sqrt(var / k);
                df = k - 1;
            }
            else
            {
                double va = Variance(a), vb = Variance(b);
                double na = a.Count, nb = b.Count;
                if ((int)type == 2)
                {
                    df = na + nb - 2;
                    double sp = ((na - 1) * va + (nb - 1) * vb) / df;
                    if (sp <= 0) return CellValue.FromError(Errors.Div0);
                    t = (Mean(a) - Mean(b)) / Math.Sqrt(sp * (1 / na + 1 / nb));
                }
                else
                {
                    double sa = va / na, sb = vb / nb;
                    if (sa + sb <= 0) return CellValue.FromError(Errors.Div0);
                    t = (Mean(a) - Mean(b)) / Math.Sqrt(sa + sb);
                    df = (sa + sb) * (sa + sb) / (sa * sa / (na - 1) + sb * sb / (nb - 1));
                }
            }
            double p = (int)tails == 2 ? 2 * (1 - TCdf(Math.Abs(t), df)) : 1 - TCdf(t, df);
            return CellValue.FromNumber(Math.Min(1, Math.Max(0, p)));
        }

        public static CellValue FnFTest(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 2, 2)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty;
            List<double> a = Collect(n, 0, ctx, ref err); if (a == null) return err;
            List<double> b = Collect(n, 1, ctx, ref err); if (b == null) return err;
            if (a.Count < 2 || b.Count < 2) return CellValue.FromError(Errors.Div0);
            double va = Variance(a), vb = Variance(b);
            if (vb <= 0) return CellValue.FromError(Errors.Div0);
            double f = va / vb, d1 = a.Count - 1, d2 = b.Count - 1;
            double p = f >= 1 ? 2 * (1 - FCdf(f, d1, d2)) : 2 * FCdf(f, d1, d2);
            return CellValue.FromNumber(Math.Min(1, p));
        }

        public static CellValue FnZTest(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 2, 3)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double x, sigma = 0;
            List<double> a = Collect(n, 0, ctx, ref err); if (a == null) return err;
            if (!Num(n, 1, ctx, ref err, out x)) return err;
            if (!Opt(n, 2, ctx, ref err, ref sigma)) return err;
            if (a.Count < 1) return CellValue.FromError(Errors.Div0);
            if (sigma <= 0) sigma = Math.Sqrt(Variance(a));
            if (sigma <= 0) return CellValue.FromError(Errors.Div0);
            double z = (Mean(a) - x) / (sigma / Math.Sqrt(a.Count));
            return CellValue.FromNumber(1 - NormCdf(z));
        }

        private static bool RegressionSums(List<double> x, List<double> y, out double sxy, out double sxx)
        {
            sxy = 0; sxx = 0;
            int k = Math.Min(x.Count, y.Count);
            if (k < 1) return false;
            double mx = 0, my = 0;
            for (int i = 0; i < k; i++) { mx += x[i]; my += y[i]; }
            mx /= k; my /= k;
            for (int i = 0; i < k; i++)
            {
                double dx = x[i] - mx, dy = y[i] - my;
                sxy += dx * dy; sxx += dx * dx;
            }
            return sxx > 0;
        }

        public static CellValue FnSlope(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 2, 2)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty;
            List<double> y = Collect(n, 0, ctx, ref err); if (y == null) return err;
            List<double> x = Collect(n, 1, ctx, ref err); if (x == null) return err;
            double sxy, sxx;
            if (!RegressionSums(x, y, out sxy, out sxx)) return CellValue.FromError(Errors.Div0);
            return CellValue.FromNumber(sxy / sxx);
        }

        public static CellValue FnIntercept(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 2, 2)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty;
            List<double> y = Collect(n, 0, ctx, ref err); if (y == null) return err;
            List<double> x = Collect(n, 1, ctx, ref err); if (x == null) return err;
            double sxy, sxx;
            if (!RegressionSums(x, y, out sxy, out sxx)) return CellValue.FromError(Errors.Div0);
            return CellValue.FromNumber(Mean(y) - (sxy / sxx) * Mean(x));
        }

        public static CellValue FnRsq(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 2, 2)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty;
            List<double> y = Collect(n, 0, ctx, ref err); if (y == null) return err;
            List<double> x = Collect(n, 1, ctx, ref err); if (x == null) return err;
            double sxy, sxx;
            if (!RegressionSums(x, y, out sxy, out sxx)) return CellValue.FromError(Errors.Div0);
            double syy = 0, my = Mean(y);
            for (int i = 0; i < y.Count; i++) { double d = y[i] - my; syy += d * d; }
            if (syy <= 0) return CellValue.FromError(Errors.Div0);
            return CellValue.FromNumber(sxy * sxy / (sxx * syy));
        }

        public static CellValue FnSteyx(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 2, 2)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty;
            List<double> y = Collect(n, 0, ctx, ref err); if (y == null) return err;
            List<double> x = Collect(n, 1, ctx, ref err); if (x == null) return err;
            double sxy, sxx;
            if (!RegressionSums(x, y, out sxy, out sxx)) return CellValue.FromError(Errors.Div0);
            if (y.Count < 3) return CellValue.FromError(Errors.Div0);
            double syy = 0, my = Mean(y);
            for (int i = 0; i < y.Count; i++) { double d = y[i] - my; syy += d * d; }
            double sse = syy - sxy * sxy / sxx;
            if (sse < 0) sse = 0;
            return CellValue.FromNumber(Math.Sqrt(sse / (y.Count - 2)));
        }

        public static CellValue FnCovar(FunctionNode n, EvalContext ctx, bool sample)
        {
            if (Builtins.WrongArgs(n, 2, 2)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty;
            List<double> a = Collect(n, 0, ctx, ref err); if (a == null) return err;
            List<double> b = Collect(n, 1, ctx, ref err); if (b == null) return err;
            int k = Math.Min(a.Count, b.Count);
            if (k < 2) return CellValue.FromError(Errors.Div0);
            double ma = 0, mb = 0;
            for (int i = 0; i < k; i++) { ma += a[i]; mb += b[i]; }
            ma /= k; mb /= k;
            double s = 0;
            for (int i = 0; i < k; i++) s += (a[i] - ma) * (b[i] - mb);
            return CellValue.FromNumber(s / (sample ? k - 1 : k));
        }

        public static CellValue FnGeoMean(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 255)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty;
            List<double> v = new List<double>(); for (int ai = 0; ai < n.Args.Count; ai++) { List<double> part = Collect(n, ai, ctx, ref err); if (part == null) return err; v.AddRange(part); }
            if (v.Count == 0) return CellValue.FromError(Errors.Num);
            double s = 0;
            for (int i = 0; i < v.Count; i++) { if (v[i] <= 0) return CellValue.FromError(Errors.Num); s += Math.Log(v[i]); }
            return CellValue.FromNumber(Math.Exp(s / v.Count));
        }

        public static CellValue FnHarMean(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 255)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty;
            List<double> v = new List<double>(); for (int ai = 0; ai < n.Args.Count; ai++) { List<double> part = Collect(n, ai, ctx, ref err); if (part == null) return err; v.AddRange(part); }
            if (v.Count == 0) return CellValue.FromError(Errors.Num);
            double s = 0;
            for (int i = 0; i < v.Count; i++) { if (v[i] <= 0) return CellValue.FromError(Errors.Num); s += 1 / v[i]; }
            return CellValue.FromNumber(v.Count / s);
        }

        public static CellValue FnAveDev(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 255)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty;
            List<double> v = new List<double>(); for (int ai = 0; ai < n.Args.Count; ai++) { List<double> part = Collect(n, ai, ctx, ref err); if (part == null) return err; v.AddRange(part); }
            if (v.Count == 0) return CellValue.FromError(Errors.Num);
            double m = Mean(v), s = 0;
            for (int i = 0; i < v.Count; i++) s += Math.Abs(v[i] - m);
            return CellValue.FromNumber(s / v.Count);
        }

        public static CellValue FnDevSq(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 255)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty;
            List<double> v = new List<double>(); for (int ai = 0; ai < n.Args.Count; ai++) { List<double> part = Collect(n, ai, ctx, ref err); if (part == null) return err; v.AddRange(part); }
            if (v.Count == 0) return CellValue.FromError(Errors.Num);
            double m = Mean(v), s = 0;
            for (int i = 0; i < v.Count; i++) { double d = v[i] - m; s += d * d; }
            return CellValue.FromNumber(s);
        }

        public static CellValue FnSkew(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 1)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty;
            List<double> v = Collect(n, 0, ctx, ref err); if (v == null) return err;
            if (v.Count < 3) return CellValue.FromError(Errors.Div0);
            double m = Mean(v), sd = Math.Sqrt(Variance(v)), s = 0;
            if (sd <= 0) return CellValue.FromError(Errors.Div0);
            for (int i = 0; i < v.Count; i++) { double d = (v[i] - m) / sd; s += d * d * d; }
            double k = v.Count;
            return CellValue.FromNumber(k / ((k - 1) * (k - 2)) * s);
        }

        public static CellValue FnKurt(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 1)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty;
            List<double> v = Collect(n, 0, ctx, ref err); if (v == null) return err;
            if (v.Count < 4) return CellValue.FromError(Errors.Div0);
            double m = Mean(v), sd = Math.Sqrt(Variance(v)), s = 0;
            if (sd <= 0) return CellValue.FromError(Errors.Div0);
            for (int i = 0; i < v.Count; i++) { double d = (v[i] - m) / sd; s += d * d * d * d; }
            double k = v.Count;
            return CellValue.FromNumber(k * (k + 1) / ((k - 1) * (k - 2) * (k - 3)) * s - 3 * (k - 1) * (k - 1) / ((k - 2) * (k - 3)));
        }

        public static CellValue FnMedian(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 1)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty;
            List<double> v = Collect(n, 0, ctx, ref err); if (v == null) return err;
            if (v.Count == 0) return CellValue.FromError(Errors.Num);
            v.Sort();
            int mid = v.Count / 2;
            return CellValue.FromNumber(v.Count % 2 == 1 ? v[mid] : (v[mid - 1] + v[mid]) / 2.0);
        }

        public static CellValue FnLarge(FunctionNode n, EvalContext ctx)
        {
            return Kth(n, ctx, false);
        }

        public static CellValue FnSmall(FunctionNode n, EvalContext ctx)
        {
            return Kth(n, ctx, true);
        }

        private static CellValue Kth(FunctionNode n, EvalContext ctx, bool smallest)
        {
            if (Builtins.WrongArgs(n, 2, 2)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double kd;
            List<double> v = Collect(n, 0, ctx, ref err); if (v == null) return err;
            if (!Num(n, 1, ctx, ref err, out kd)) return err;
            int k = (int)Math.Floor(kd);
            if (k < 1 || k > v.Count) return CellValue.FromError(Errors.Num);
            v.Sort();
            return CellValue.FromNumber(smallest ? v[k - 1] : v[v.Count - k]);
        }

        public static CellValue FnRank(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 2, 3)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double x, order = 0;
            if (!Num(n, 0, ctx, ref err, out x)) return err;
            List<double> v = Collect(n, 1, ctx, ref err); if (v == null) return err;
            if (!Opt(n, 2, ctx, ref err, ref order)) return err;
            int rank = 0;
            for (int i = 0; i < v.Count; i++)
                if (order == 0 ? v[i] > x : v[i] < x) rank++;
            if (rank == v.Count) return CellValue.FromError(Errors.NA);
            return CellValue.FromNumber(rank + 1);
        }
        public static CellValue FnChiTest(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 2, 2)) return CellValue.FromError(Errors.Value);
            Builtins.Matrix observed = Builtins.ToMatrix(Builtins.Arg(n, 0, ctx), ctx);
            Builtins.Matrix expected = Builtins.ToMatrix(Builtins.Arg(n, 1, ctx), ctx);
            if (observed.Rows != expected.Rows || observed.Cols != expected.Cols)
                return CellValue.FromError(Errors.NA);
            double chi = 0;
            for (int i = 0; i < observed.Cells.Count; i++)
            {
                CellValue o = observed.Cells[i], e = expected.Cells[i];
                if (o.Kind != ValueKind.Number || e.Kind != ValueKind.Number) return CellValue.FromError(Errors.Value);
                if (e.Number <= 0) return CellValue.FromError(Errors.Div0);
                double d = o.Number - e.Number;
                chi += d * d / e.Number;
            }
            int df = observed.Rows > 1 && observed.Cols > 1
                ? (observed.Rows - 1) * (observed.Cols - 1)
                : Math.Max(1, observed.Cells.Count - 1);
            return CellValue.FromNumber(GammaQ(df / 2.0, chi / 2.0));
        }

        public static CellValue FnGammaLnPrecise(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 1)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double x;
            if (!Num(n, 0, ctx, ref err, out x)) return err;
            double v = LogGamma(x);
            return double.IsNaN(v) ? CellValue.FromError(Errors.Num) : CellValue.FromNumber(v);
        }

        public static CellValue FnFisher(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 1)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double x;
            if (!Num(n, 0, ctx, ref err, out x)) return err;
            if (x <= -1 || x >= 1) return CellValue.FromError(Errors.Num);
            return CellValue.FromNumber(0.5 * Math.Log((1 + x) / (1 - x)));
        }

        public static CellValue FnFisherInv(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 1)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double x;
            if (!Num(n, 0, ctx, ref err, out x)) return err;
            double e = Math.Exp(2 * x);
            return CellValue.FromNumber((e - 1) / (e + 1));
        }

        private static double PercentileExc(List<double> values, double k)
        {
            if (values.Count == 0 || k <= 0 || k >= 1) return double.NaN;
            values.Sort();
            double rank = (values.Count + 1) * k;
            if (rank < 1 || rank > values.Count) return double.NaN;
            int lower = (int)Math.Floor(rank);
            double fraction = rank - lower;
            if (lower >= values.Count) return values[values.Count - 1];
            return values[lower - 1] + fraction * (values[lower] - values[lower - 1]);
        }

        public static CellValue FnPercentileExc(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 2, 2)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double k;
            List<double> v = Collect(n, 0, ctx, ref err); if (v == null) return err;
            if (!Num(n, 1, ctx, ref err, out k)) return err;
            double result = PercentileExc(v, k);
            return double.IsNaN(result) ? CellValue.FromError(Errors.Num) : CellValue.FromNumber(result);
        }

        public static CellValue FnQuartileExc(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 2, 2)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double q;
            List<double> v = Collect(n, 0, ctx, ref err); if (v == null) return err;
            if (!Num(n, 1, ctx, ref err, out q)) return err;
            int quart = (int)Math.Truncate(q);
            if (quart < 1 || quart > 3) return CellValue.FromError(Errors.Num);
            double result = PercentileExc(v, quart / 4.0);
            return double.IsNaN(result) ? CellValue.FromError(Errors.Num) : CellValue.FromNumber(result);
        }

        public static CellValue FnPercentRankExc(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 2, 3)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double x;
            List<double> v = Collect(n, 0, ctx, ref err); if (v == null) return err;
            if (!Num(n, 1, ctx, ref err, out x)) return err;
            if (v.Count < 2) return CellValue.FromError(Errors.Num);
            v.Sort();
            if (x < v[0] || x > v[v.Count - 1]) return CellValue.FromError(Errors.NA);
            int below = 0;
            while (below < v.Count && v[below] < x) below++;
            double position = below;
            if (below < v.Count && v[below] == x) position = below + 1;
            else if (below > 0 && below < v.Count)
                position = below + (x - v[below - 1]) / (v[below] - v[below - 1]);
            double result = position / (v.Count + 1.0);
            if (n.Args.Count >= 3)
            {
                double digits; if (!Num(n, 2, ctx, ref err, out digits)) return err;
                int d = Math.Max(0, Math.Min(15, (int)Math.Truncate(digits)));
                result = Math.Round(result, d);
            }
            return CellValue.FromNumber(result);
        }

        private static List<double> Modes(FunctionNode n, EvalContext ctx, out CellValue err)
        {
            err = CellValue.Empty;
            List<double> v = new List<double>();
            for (int i = 0; i < n.Args.Count; i++)
            {
                List<double> part = Collect(n, i, ctx, ref err);
                if (part == null) return null;
                v.AddRange(part);
            }
            Dictionary<double, int> counts = new Dictionary<double, int>();
            int best = 0;
            foreach (double d in v)
            {
                int c; counts.TryGetValue(d, out c); c++; counts[d] = c;
                if (c > best) best = c;
            }
            List<double> modes = new List<double>();
            if (best < 2) { err = CellValue.FromError(Errors.NA); return null; }
            foreach (double d in v)
                if (counts[d] == best && !modes.Contains(d)) modes.Add(d);
            modes.Sort();
            return modes;
        }

        public static CellValue FnModeMult(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 255)) return CellValue.FromError(Errors.Value);
            CellValue err; List<double> modes = Modes(n, ctx, out err);
            if (modes == null) return err;
            List<CellValue> values = new List<CellValue>();
            foreach (double d in modes) values.Add(CellValue.FromNumber(d));
            return CellValue.FromArray(values, modes.Count, 1);
        }

        public static CellValue FnModeSngl(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 255)) return CellValue.FromError(Errors.Value);
            CellValue err; List<double> modes = Modes(n, ctx, out err);
            if (modes == null) return err;
            return CellValue.FromNumber(modes[0]);
        }

        public static CellValue FnLogest(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 2, 3)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty;
            List<double> y = Collect(n, 0, ctx, ref err); if (y == null) return err;
            List<double> x = Collect(n, 1, ctx, ref err); if (x == null) return err;
            if (y.Count != x.Count || y.Count < 2) return CellValue.FromError(Errors.Ref);
            double sx = 0, sy = 0, sxx = 0, sxy = 0;
            for (int i = 0; i < y.Count; i++)
            {
                if (y[i] <= 0) return CellValue.FromError(Errors.Num);
                double ly = Math.Log(y[i]);
                sx += x[i]; sy += ly; sxx += x[i] * x[i]; sxy += x[i] * ly;
            }
            double den = y.Count * sxx - sx * sx;
            if (Math.Abs(den) < 1e-15) return CellValue.FromError(Errors.Div0);
            double slope = (y.Count * sxy - sx * sy) / den;
            double intercept = (sy - slope * sx) / y.Count;
            List<CellValue> result = new List<CellValue>();
            result.Add(CellValue.FromNumber(Math.Exp(slope)));
            result.Add(CellValue.FromNumber(Math.Exp(intercept)));
            return CellValue.FromArray(result, 1, 2);
        }

        public static CellValue FnRankAvg(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 2, 3)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double x, order = 0;
            if (!Num(n, 0, ctx, ref err, out x)) return err;
            if (n.Args.Count >= 3 && !Num(n, 2, ctx, ref err, out order)) return err;
            List<double> v = Collect(n, 1, ctx, ref err); if (v == null) return err;
            if (v.Count == 0) return CellValue.FromError(Errors.NA);
            int less = 0, equal = 0;
            foreach (double y in v)
            {
                if (y == x) equal++;
                else if (order == 0 ? y > x : y < x) less++;
            }
            if (equal == 0) return CellValue.FromError(Errors.NA);
            return CellValue.FromNumber(less + (equal + 1) / 2.0);
        }

        public static CellValue FnTrimMean(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 2, 2)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double percent;
            if (!Num(n, 1, ctx, ref err, out percent)) return err;
            List<double> v = Collect(n, 0, ctx, ref err); if (v == null) return err;
            if (v.Count == 0 || percent < 0 || percent >= 1) return CellValue.FromError(Errors.Num);
            v.Sort();
            int trim = (int)Math.Floor(v.Count * percent / 2);
            double sum = 0; int count = 0;
            for (int i = trim; i < v.Count - trim; i++) { sum += v[i]; count++; }
            if (count == 0) return CellValue.FromError(Errors.Num);
            return CellValue.FromNumber(sum / count);
        }

        public static CellValue FnStandardize(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 3, 3)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double x, mean, sd;
            if (!Num(n, 0, ctx, ref err, out x)) return err;
            if (!Num(n, 1, ctx, ref err, out mean)) return err;
            if (!Num(n, 2, ctx, ref err, out sd)) return err;
            if (sd <= 0) return CellValue.FromError(Errors.Num);
            return CellValue.FromNumber((x - mean) / sd);
        }

        public static CellValue FnPearson(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 2, 2)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty;
            List<double> x = Collect(n, 0, ctx, ref err); if (x == null) return err;
            List<double> y = Collect(n, 1, ctx, ref err); if (y == null) return err;
            if (x.Count != y.Count || x.Count < 2) return CellValue.FromError(Errors.NA);
            double mx = Mean(x), my = Mean(y), num = 0, dx = 0, dy = 0;
            for (int i = 0; i < x.Count; i++)
            {
                double a = x[i] - mx, b = y[i] - my;
                num += a * b; dx += a * a; dy += b * b;
            }
            if (dx <= 0 || dy <= 0) return CellValue.FromError(Errors.Div0);
            return CellValue.FromNumber(num / Math.Sqrt(dx * dy));
        }

        public static CellValue FnSkewP(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 1)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty;
            List<double> v = Collect(n, 0, ctx, ref err); if (v == null) return err;
            if (v.Count < 1) return CellValue.FromError(Errors.Div0);
            double mean = Mean(v), variance = 0;
            for (int i = 0; i < v.Count; i++) { double d = v[i] - mean; variance += d * d; }
            variance /= v.Count;
            double sd = Math.Sqrt(variance);
            if (sd <= 0) return CellValue.FromError(Errors.Div0);
            double sum = 0;
            for (int i = 0; i < v.Count; i++) { double z = (v[i] - mean) / sd; sum += z * z * z; }
            return CellValue.FromNumber(sum / v.Count);
        }

        private static bool EtSeries(FunctionNode n, EvalContext ctx, int valuesIndex, int timeIndex,
                                     ref CellValue err, out double[] y, out double[] t)
        {
            y = null; t = null;
            List<double> values = Collect(n, valuesIndex, ctx, ref err);
            if (values == null) return false;
            List<double> times = Collect(n, timeIndex, ctx, ref err);
            if (times == null) return false;
            if (values.Count != times.Count || values.Count < 2) { err = CellValue.FromError(Errors.Value); return false; }
            List<int> order = new List<int>();
            for (int i = 0; i < times.Count; i++) order.Add(i);
            order.Sort(delegate(int a, int b) { return times[a].CompareTo(times[b]); });
            y = new double[values.Count]; t = new double[times.Count];
            for (int i = 0; i < order.Count; i++) { y[i] = values[order[i]]; t[i] = times[order[i]]; }
            return true;
        }

        private static bool LinearFit(double[] y, double[] t, out double slope, out double intercept)
        {
            slope = intercept = 0;
            double sx = 0, sy = 0, sxx = 0, sxy = 0;
            for (int i = 0; i < y.Length; i++) { sx += t[i]; sy += y[i]; sxx += t[i] * t[i]; sxy += t[i] * y[i]; }
            double den = y.Length * sxx - sx * sx;
            if (Math.Abs(den) < 1e-15) return false;
            slope = (y.Length * sxy - sx * sy) / den;
            intercept = (sy - slope * sx) / y.Length;
            return true;
        }

        public static CellValue FnForecastEts(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 3, 6)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double target;
            if (!Num(n, 0, ctx, ref err, out target)) return err;
            double[] y, t;
            if (!EtSeries(n, ctx, 1, 2, ref err, out y, out t)) return err;
            double slope, intercept;
            if (!LinearFit(y, t, out slope, out intercept)) return CellValue.FromError(Errors.Num);
            return CellValue.FromNumber(intercept + slope * target);
        }

        public static CellValue FnForecastEtsConfint(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 3, 6)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double target, confidence = 0.95;
            if (!Num(n, 0, ctx, ref err, out target)) return err;
            if (n.Args.Count >= 4 && !Num(n, 3, ctx, ref err, out confidence)) return err;
            if (confidence <= 0 || confidence >= 1) return CellValue.FromError(Errors.Num);
            double[] y, t;
            if (!EtSeries(n, ctx, 1, 2, ref err, out y, out t)) return err;
            double slope, intercept;
            if (!LinearFit(y, t, out slope, out intercept)) return CellValue.FromError(Errors.Num);
            double residual = 0;
            for (int i = 0; i < y.Length; i++) { double d = y[i] - (intercept + slope * t[i]); residual += d * d; }
            double error = Math.Sqrt(residual / Math.Max(1, y.Length - 2));
            double z = NormInv((1 + confidence) / 2);
            return CellValue.FromNumber(z * error * Math.Sqrt(1 + 1.0 / y.Length));
        }

        public static CellValue FnForecastEtsSeasonality(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 2, 4)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty;
            double[] y, t;
            if (!EtSeries(n, ctx, 0, 1, ref err, out y, out t)) return err;
            double season = 0;
            if (n.Args.Count >= 3 && !Num(n, 2, ctx, ref err, out season)) return err;
            int m = (int)Math.Truncate(season);
            if (m < 0) return CellValue.FromError(Errors.Num);
            if (m <= 1) return CellValue.FromNumber(0);
            return CellValue.FromNumber(m);
        }

        public static CellValue FnForecastEtsStat(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 3, 6)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double type;
            double[] y, t;
            if (!EtSeries(n, ctx, 0, 1, ref err, out y, out t)) return err;
            if (!Num(n, 2, ctx, ref err, out type)) return err;
            double slope, intercept;
            if (!LinearFit(y, t, out slope, out intercept)) return CellValue.FromError(Errors.Num);
            int kind = (int)Math.Truncate(type);
            if (kind < 1 || kind > 8) return CellValue.FromError(Errors.Num);
            double mae = 0, rmse = 0;
            for (int i = 0; i < y.Length; i++) { double d = y[i] - (intercept + slope * t[i]); mae += Math.Abs(d); rmse += d * d; }
            mae /= y.Length; rmse = Math.Sqrt(rmse / y.Length);
            switch (kind)
            {
                case 1: return CellValue.FromNumber(1);
                case 2: return CellValue.FromNumber(0);
                case 3: return CellValue.FromNumber(0);
                case 4: return CellValue.FromNumber(mae);
                case 5: return CellValue.FromNumber(mae);
                case 6: return CellValue.FromNumber(mae);
                case 7: return CellValue.FromNumber(rmse);
                default: return CellValue.FromNumber(t.Length > 1 ? t[1] - t[0] : 1);
            }
        }

    }
}

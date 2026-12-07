using System;
using System.Collections.Generic;

namespace CalcRapido
{
    internal static class MoreFunctions9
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

        private static CellValue ErfValue(double x)
        {
            double t = 1.0 / (1.0 + 0.3275911 * Math.Abs(x));
            double y = 1.0 - (((((1.061405429 * t - 1.453152027) * t) + 1.421413741) * t - 0.284496736) * t + 0.254829592) * t * Math.Exp(-x * x);
            return CellValue.FromNumber(x >= 0 ? y : -y);
        }

        private static double ErfRaw(double x) { return ErfValue(x).Number; }

        public static CellValue FnErf(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 2)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double lower, upper = 0;
            if (!Num(n, 0, ctx, ref err, out lower)) return err;
            if (n.Args.Count >= 2 && !Num(n, 1, ctx, ref err, out upper)) return err;
            double value = n.Args.Count >= 2 ? ErfRaw(upper) - ErfRaw(lower) : ErfRaw(lower);
            return CellValue.FromNumber(value);
        }

        public static CellValue FnErfc(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 1)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double x;
            if (!Num(n, 0, ctx, ref err, out x)) return err;
            return CellValue.FromNumber(1 - ErfRaw(x));
        }

        public static CellValue FnDelta(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 2)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double a, b = 0;
            if (!Num(n, 0, ctx, ref err, out a) || !Opt(n, 1, ctx, ref err, ref b)) return err;
            return CellValue.FromNumber(Math.Abs(a - b) < 1e-15 ? 1 : 0);
        }

        public static CellValue FnGESTEP(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 2)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double x, step = 0;
            if (!Num(n, 0, ctx, ref err, out x) || !Opt(n, 1, ctx, ref err, ref step)) return err;
            return CellValue.FromNumber(x >= step ? 1 : 0);
        }

        private static double BesselJ0(double x)
        {
            double sum = 1, term = 1, x2 = x * x / 4;
            for (int k = 1; k < 100; k++) { term *= -x2 / (k * k); sum += term; if (Math.Abs(term) < 1e-16 * Math.Abs(sum)) break; }
            return sum;
        }

        private static double BesselJ1(double x)
        {
            double sum = x / 2, term = sum, x2 = x * x / 4;
            for (int k = 1; k < 100; k++) { term *= -x2 / (k * (k + 1)); sum += term; if (Math.Abs(term) < 1e-16 * Math.Abs(sum)) break; }
            return sum;
        }

        private static double BesselJ(double x, int order)
        {
            if (order == 0) return BesselJ0(x);
            if (order == 1) return BesselJ1(x);
            double j0 = BesselJ0(x), j1 = BesselJ1(x), jn = 0;
            for (int k = 1; k < order; k++) { jn = 2 * k / x * j1 - j0; j0 = j1; j1 = jn; }
            return jn;
        }

        private static double BesselI(double x, int order)
        {
            double sum = 0, term = 1;
            for (int k = 0; k < 200; k++)
            {
                if (k > 0) term *= (x * x / 4) / (k * (k + order));
                sum += term;
                if (Math.Abs(term) < 1e-16 * Math.Abs(sum)) break;
            }
            if (order == 0) return sum;
            // I_n(x) = sum (x/2)^(2k+n)/(k!(k+n)!)
            return sum * Math.Pow(x / 2, order);
        }

        private static double BesselK(double x, int order)
        {
            if (x <= 0) return double.NaN;
            double t = 2 / x;
            // K0/K1 approximation (Abramowitz & Stegun), good enough for spreadsheet use.
            double k0 = Math.Exp(-x) * Math.Sqrt(Math.PI / (2 * x)) *
                (1 + 1 / (8 * x) + 9 / (128 * x * x) - 225 / (3072 * x * x * x));
            double k1 = Math.Exp(-x) * Math.Sqrt(Math.PI / (2 * x)) *
                (1 + 3 / (8 * x) - 15 / (128 * x * x) + 105 / (1024 * x * x * x));
            if (order == 0) return k0;
            if (order == 1) return k1;
            double a = k0, b = k1, c = 0;
            for (int k = 1; k < order; k++) { c = 2 * k / x * b + a; a = b; b = c; }
            return c;
        }

        private static double BesselY(double x, int order)
        {
            if (x <= 0) return double.NaN;
            // Y0/Y1 series/asymptotic approximation.
            double y0 = Math.Sqrt(2 / (Math.PI * x)) * Math.Sin(x - Math.PI / 4);
            double y1 = Math.Sqrt(2 / (Math.PI * x)) * Math.Sin(x - 3 * Math.PI / 4);
            if (order == 0) return y0;
            if (order == 1) return y1;
            double a = y0, b = y1, c = 0;
            for (int k = 1; k < order; k++) { c = 2 * k / x * b - a; a = b; b = c; }
            return c;
        }

        private static CellValue Bessel(FunctionNode n, EvalContext ctx, int kind)
        {
            if (Builtins.WrongArgs(n, 2, 2)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double x, orderD;
            if (!Num(n, 0, ctx, ref err, out x) || !Num(n, 1, ctx, ref err, out orderD)) return err;
            int order = (int)Math.Truncate(orderD);
            if (order < 0 || x < 0 || (kind >= 2 && x <= 0)) return CellValue.FromError(Errors.Num);
            double value = kind == 0 ? BesselJ(x, order) : kind == 1 ? BesselI(x, order) :
                kind == 2 ? BesselK(x, order) : BesselY(x, order);
            return double.IsNaN(value) || double.IsInfinity(value) ? CellValue.FromError(Errors.Num) : CellValue.FromNumber(value);
        }

        public static CellValue FnBesselJ(FunctionNode n, EvalContext ctx) { return Bessel(n, ctx, 0); }
        public static CellValue FnBesselI(FunctionNode n, EvalContext ctx) { return Bessel(n, ctx, 1); }
        public static CellValue FnBesselK(FunctionNode n, EvalContext ctx) { return Bessel(n, ctx, 2); }
        public static CellValue FnBesselY(FunctionNode n, EvalContext ctx) { return Bessel(n, ctx, 3); }
    }
}

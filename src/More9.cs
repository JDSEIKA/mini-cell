using System;
using System.Collections.Generic;

namespace MiniCell
{
    internal static class EngineeringSpecialFunctions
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

        private static double ErfSeries(double x)
        {
            double x2 = x * x, term = x, sum = x;
            for (int n = 1; n < 400; n++)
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
            for (int n = 1; n < 400; n++)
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

        internal static double ErfRaw(double x)
        {
            if (Math.Abs(x) < 2.0) return ErfSeries(x);
            return x > 0 ? 1 - ErfcCf(x) : ErfcCf(-x) - 1;
        }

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
            double factorial = 1;
            for (int i = 2; i <= order; i++) factorial *= i;
            double term = Math.Pow(x / 2, order) / factorial;
            double sum = term;
            for (int k = 1; k < 200; k++)
            {
                term *= (x * x / 4) / (k * (k + order));
                sum += term;
                if (Math.Abs(term) < 1e-16 * Math.Abs(sum)) break;
            }
            return sum;
        }

        private static double BesselK(double x, int order)
        {
            if (x <= 0) return double.NaN;
            double y = x * x / 4;
            double k0, k1;
            if (x <= 2)
            {
                k0 = -Math.Log(x / 2) * BesselI(x, 0) +
                    (-0.57721566 + y * (0.42278420 + y * (0.23069756 + y * (0.03488590 +
                    y * (0.00262698 + y * (0.00010750 + y * 0.00000740))))));
                k1 = Math.Log(x / 2) * BesselI(x, 1) +
                    (1.0 / x) * (1 + y * (0.15443144 + y * (-0.67278579 + y * (-0.18156897 +
                    y * (-0.01919402 + y * (-0.00110404 + y * -0.00004686))))));
            }
            else
            {
                double z = 2 / x;
                double poly0 = 1.25331414 + z * (-0.07832358 + z * (0.02189568 + z * (-0.01062446 +
                    z * (0.00587872 + z * (-0.00251540 + z * 0.00053208)))));
                double poly1 = 1.25331414 + z * (0.23498619 + z * (-0.03655620 + z * (0.01504268 +
                    z * (-0.00780353 + z * (0.00325614 + z * -0.00068245)))));
                double factor = Math.Exp(-x) / Math.Sqrt(x);
                k0 = factor * poly0;
                k1 = factor * poly1;
            }
            if (order == 0) return k0;
            if (order == 1) return k1;
            double a = k0, b = k1, c = 0;
            for (int k = 1; k < order; k++) { c = 2 * k / x * b + a; a = b; b = c; }
            return c;
        }

        private static double BesselY0(double x)
        {
            if (x <= 0) return double.NaN;
            double j0 = BesselJ0(x);
            double sum = 0, harmonic = 0, term = 1;
            for (int k = 1; k < 500; k++)
            {
                harmonic += 1.0 / k;
                double factor = Math.Pow(x / 2, 2 * k) / (Math.Pow(Factorial(k), 2));
                term = (k % 2 == 1 ? 1 : -1) * harmonic * factor;
                sum += term;
                if (Math.Abs(term) < 1e-16) break;
            }
            return (2 / Math.PI) * (Math.Log(x / 2) + 0.5772156649015329) * j0 + (2 / Math.PI) * sum;
        }

        private static double Factorial(int n)
        {
            double f = 1;
            for (int i = 2; i <= n; i++) f *= i;
            return f;
        }

        private static double BesselY(double x, int order)
        {
            if (x <= 0) return double.NaN;
            double y0 = BesselY0(x);
            if (order == 0) return y0;
            double h = 1e-6;
            double y1 = -(BesselY0(x + h) - BesselY0(x - h)) / (2 * h);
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
        public static CellValue FnAsech(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 1)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double x;
            if (!EngineeringSpecialFunctions.Num(n, 0, ctx, ref err, out x)) return err;
            if (x <= 0 || x > 1) return CellValue.FromError(Errors.Num);
            return CellValue.FromNumber(Math.Log((1 + Math.Sqrt(1 - x * x)) / x));
        }

        public static CellValue FnFloorMath(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 3)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double x, sig = 1, mode = 0;
            if (!EngineeringSpecialFunctions.Num(n, 0, ctx, ref err, out x)) return err;
            if (n.Args.Count >= 2 && !EngineeringSpecialFunctions.Num(n, 1, ctx, ref err, out sig)) return err;
            if (n.Args.Count >= 3 && !EngineeringSpecialFunctions.Num(n, 2, ctx, ref err, out mode)) return err;
            if (sig == 0) return CellValue.FromNumber(0);
            return CellValue.FromNumber(Math.Floor(x / sig) * sig);
        }

        public static CellValue FnCeilingMath(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 3)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double x, sig = 1, mode = 0;
            if (!EngineeringSpecialFunctions.Num(n, 0, ctx, ref err, out x)) return err;
            if (n.Args.Count >= 2 && !EngineeringSpecialFunctions.Num(n, 1, ctx, ref err, out sig)) return err;
            if (n.Args.Count >= 3 && !EngineeringSpecialFunctions.Num(n, 2, ctx, ref err, out mode)) return err;
            if (sig == 0) return CellValue.FromNumber(0);
            return CellValue.FromNumber(Math.Ceiling(x / sig) * sig);
        }

    }
}

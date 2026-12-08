using System;
using System.Globalization;
using System.Numerics;
using System.Text;

namespace MiniCell
{
    /// <summary>Funciones de numeros complejos (familia IM.*).</summary>
    internal static class ComplexFunctions
    {
        private static string Format(Complex value)
        {
            double re = value.Real, im = value.Imaginary;
            if (Math.Abs(re) < 1e-14) re = 0;
            if (Math.Abs(im) < 1e-14) im = 0;
            string reText = re.ToString("G15", CultureInfo.InvariantCulture);
            string imText = Math.Abs(im).ToString("G15", CultureInfo.InvariantCulture);
            if (im == 0) return reText;
            string tail = Math.Abs(im) == 1 ? "i" : imText + "i";
            if (re == 0) return (im < 0 ? "-" : "") + tail;
            return reText + (im < 0 ? "-" : "+") + tail;
        }

        private static bool TryParse(string text, out Complex value)
        {
            value = Complex.Zero;
            if (string.IsNullOrEmpty(text)) return false;
            string s = text.Trim().Replace(" ", "");
            bool negative = false;
            int sign = s.LastIndexOfAny(new char[] { '+', '-' });
            if (sign > 0)
            {
                negative = s[sign] == '-';
                string left = s.Substring(0, sign);
                string right = s.Substring(sign + 1);
                double re, im;
                if (!double.TryParse(left, NumberStyles.Float, CultureInfo.InvariantCulture, out re)) return false;
                if (!ParseImaginary(right, out im)) return false;
                value = new Complex(re, negative ? -im : im);
                return true;
            }
            double imaginary;
            if (ParseImaginary(s, out imaginary)) { value = new Complex(0, imaginary); return true; }
            double real;
            if (double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out real)) { value = new Complex(real, 0); return true; }
            return false;
        }

        private static bool ParseImaginary(string text, out double value)
        {
            value = 0;
            if (text.Length == 0) return false;
            if (text == "i" || text == "+i") { value = 1; return true; }
            if (text == "-i") { value = -1; return true; }
            if (text[text.Length - 1] != 'i') return false;
            string number = text.Substring(0, text.Length - 1);
            if (number.Length == 0) { value = 1; return true; }
            if (number == "-") { value = -1; return true; }
            return double.TryParse(number, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        }

        private static bool Arg(FunctionNode n, EvalContext ctx, int index, out Complex value, out CellValue error)
        {
            error = CellValue.Empty;
            value = Complex.Zero;
            CellValue v = Builtins.Arg(n, index, ctx);
            if (v.IsError) { error = v; return false; }
            if (!TryParse(v.ToDisplayString(), out value))
            {
                error = CellValue.FromError(Errors.Num);
                return false;
            }
            return true;
        }

        private static CellValue Unary(FunctionNode n, EvalContext ctx, Func<Complex, Complex> fn)
        {
            if (Builtins.WrongArgs(n, 1, 1)) return CellValue.FromError(Errors.Value);
            Complex value; CellValue err;
            if (!Arg(n, ctx, 0, out value, out err)) return err;
            return CellValue.FromText(Format(Safe(fn, value)));
        }

        private static Complex Safe(Func<Complex, Complex> fn, Complex value)
        {
            try { return fn(value); }
            catch (Exception) { return new Complex(double.NaN, double.NaN); }
        }

        public static CellValue FnComplex(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 2, 3)) return CellValue.FromError(Errors.Value);
            double re, im; CellValue err;
            if (!Builtins.GetNumber(n, 0, ctx, out re, out err)) return err;
            if (!Builtins.GetNumber(n, 1, ctx, out im, out err)) return err;
            if (n.Args.Count >= 3)
            {
                string suffix = Builtins.Arg(n, 2, ctx).ToDisplayString();
                if (suffix != "i" && suffix != "j") return CellValue.FromError(Errors.Value);
                string text = Format(new Complex(re, im));
                if (suffix == "j") text = text.Replace('i', 'j');
                return CellValue.FromText(text);
            }
            return CellValue.FromText(Format(new Complex(re, im)));
        }

        public static CellValue FnImReal(FunctionNode n, EvalContext ctx)
        {
            Complex value; CellValue err;
            if (Builtins.WrongArgs(n, 1, 1)) return CellValue.FromError(Errors.Value);
            if (!Arg(n, ctx, 0, out value, out err)) return err;
            return CellValue.FromNumber(value.Real);
        }

        public static CellValue FnImImaginary(FunctionNode n, EvalContext ctx)
        {
            Complex value; CellValue err;
            if (Builtins.WrongArgs(n, 1, 1)) return CellValue.FromError(Errors.Value);
            if (!Arg(n, ctx, 0, out value, out err)) return err;
            return CellValue.FromNumber(value.Imaginary);
        }

        public static CellValue FnImAbs(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 1)) return CellValue.FromError(Errors.Value);
            Complex value; CellValue err;
            if (!Arg(n, ctx, 0, out value, out err)) return err;
            return CellValue.FromNumber(value.Magnitude);
        }
        public static CellValue FnImArgument(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 1)) return CellValue.FromError(Errors.Value);
            Complex value; CellValue err;
            if (!Arg(n, ctx, 0, out value, out err)) return err;
            return CellValue.FromNumber(Math.Atan2(value.Imaginary, value.Real));
        }
        public static CellValue FnImConjugate(FunctionNode n, EvalContext ctx) { return Unary(n, ctx, Complex.Conjugate); }
        public static CellValue FnImExp(FunctionNode n, EvalContext ctx) { return Unary(n, ctx, Complex.Exp); }
        public static CellValue FnImLn(FunctionNode n, EvalContext ctx) { return Unary(n, ctx, Complex.Log); }
        public static CellValue FnImLog10(FunctionNode n, EvalContext ctx) { return Unary(n, ctx, delegate(Complex z) { return z.Imaginary == 0 && z.Real > 0 ? new Complex(Math.Log10(z.Real), 0) : Complex.Log10(z); }); }
        public static CellValue FnImLog2(FunctionNode n, EvalContext ctx) { return Unary(n, ctx, delegate(Complex z) { return Complex.Log(z) / Math.Log(2); }); }
        public static CellValue FnImSqrt(FunctionNode n, EvalContext ctx) { return Unary(n, ctx, Complex.Sqrt); }
        public static CellValue FnImSin(FunctionNode n, EvalContext ctx) { return Unary(n, ctx, Complex.Sin); }
        public static CellValue FnImCos(FunctionNode n, EvalContext ctx) { return Unary(n, ctx, Complex.Cos); }
        public static CellValue FnImTan(FunctionNode n, EvalContext ctx) { return Unary(n, ctx, Complex.Tan); }
        public static CellValue FnImSinh(FunctionNode n, EvalContext ctx) { return Unary(n, ctx, Complex.Sinh); }
        public static CellValue FnImCosh(FunctionNode n, EvalContext ctx) { return Unary(n, ctx, Complex.Cosh); }
        public static CellValue FnImTanh(FunctionNode n, EvalContext ctx) { return Unary(n, ctx, Complex.Tanh); }
        public static CellValue FnImSec(FunctionNode n, EvalContext ctx) { return Unary(n, ctx, delegate(Complex z) { return Complex.One / Complex.Cos(z); }); }
        public static CellValue FnImCsc(FunctionNode n, EvalContext ctx) { return Unary(n, ctx, delegate(Complex z) { return Complex.One / Complex.Sin(z); }); }
        public static CellValue FnImCot(FunctionNode n, EvalContext ctx) { return Unary(n, ctx, delegate(Complex z) { return Complex.One / Complex.Tan(z); }); }
        public static CellValue FnImSech(FunctionNode n, EvalContext ctx) { return Unary(n, ctx, delegate(Complex z) { return Complex.One / Complex.Cosh(z); }); }
        public static CellValue FnImCsch(FunctionNode n, EvalContext ctx) { return Unary(n, ctx, delegate(Complex z) { return Complex.One / Complex.Sinh(z); }); }
        public static CellValue FnImCoth(FunctionNode n, EvalContext ctx) { return Unary(n, ctx, delegate(Complex z) { return Complex.One / Complex.Tanh(z); }); }
        public static CellValue FnImAsin(FunctionNode n, EvalContext ctx) { return Unary(n, ctx, Complex.Asin); }
        public static CellValue FnImAcos(FunctionNode n, EvalContext ctx) { return Unary(n, ctx, Complex.Acos); }
        public static CellValue FnImAtan(FunctionNode n, EvalContext ctx) { return Unary(n, ctx, Complex.Atan); }
        public static CellValue FnImAsinh(FunctionNode n, EvalContext ctx)
        {
            return Unary(n, ctx, delegate(Complex z) { return Complex.Log(z + Complex.Sqrt(z * z + 1)); });
        }
        public static CellValue FnImAcosh(FunctionNode n, EvalContext ctx)
        {
            return Unary(n, ctx, delegate(Complex z)
            {
                return Complex.Log(z + Complex.Sqrt(z + 1) * Complex.Sqrt(z - 1));
            });
        }
        public static CellValue FnImAtanh(FunctionNode n, EvalContext ctx)
        {
            return Unary(n, ctx, delegate(Complex z)
            {
                return 0.5 * (Complex.Log(1 + z) - Complex.Log(1 - z));
            });
        }

        public static CellValue FnImSum(FunctionNode n, EvalContext ctx) { return Aggregate(n, ctx, true); }
        public static CellValue FnImSub(FunctionNode n, EvalContext ctx) { return Aggregate(n, ctx, false); }

        private static CellValue Aggregate(FunctionNode n, EvalContext ctx, bool sum)
        {
            Complex total = Complex.Zero;
            if (n.Args.Count == 0) return CellValue.FromError(Errors.Value);
            for (int i = 0; i < n.Args.Count; i++)
            {
                Complex value; CellValue err;
                if (!Arg(n, ctx, i, out value, out err)) return err;
                total = i == 0 ? value : sum ? total + value : total - value;
            }
            return CellValue.FromText(Format(total));
        }

        public static CellValue FnImProduct(FunctionNode n, EvalContext ctx)
        {
            if (n.Args.Count == 0) return CellValue.FromError(Errors.Value);
            Complex total = Complex.One;
            for (int i = 0; i < n.Args.Count; i++)
            {
                Complex value; CellValue err;
                if (!Arg(n, ctx, i, out value, out err)) return err;
                total *= value;
            }
            return CellValue.FromText(Format(total));
        }

        public static CellValue FnImDiv(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 2, 2)) return CellValue.FromError(Errors.Value);
            Complex a, b; CellValue err;
            if (!Arg(n, ctx, 0, out a, out err)) return err;
            if (!Arg(n, ctx, 1, out b, out err)) return err;
            if (b == Complex.Zero) return CellValue.FromError(Errors.Num);
            return CellValue.FromText(Format(a / b));
        }

        public static CellValue FnImPower(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 2, 2)) return CellValue.FromError(Errors.Value);
            Complex a; CellValue err;
            if (!Arg(n, ctx, 0, out a, out err)) return err;
            double power;
            if (!Builtins.GetNumber(n, 1, ctx, out power, out err)) return err;
            return CellValue.FromText(Format(Complex.Pow(a, power)));
        }
    }
}

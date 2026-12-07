using System;

namespace CalcRapido
{
    /// <summary>Trigonometria completa y funciones de hoja.</summary>
    internal static class TrigFunctions
    {
        private static bool Num(FunctionNode n, EvalContext ctx, int index, out double value, out CellValue error)
        {
            error = CellValue.Empty;
            value = 0;
            return Builtins.GetNumber(n, index, ctx, out value, out error);
        }

        private static CellValue Unary(FunctionNode n, EvalContext ctx, Func<double, double> fn)
        {
            if (Builtins.WrongArgs(n, 1, 1)) return CellValue.FromError(Errors.Value);
            double x; CellValue err;
            if (!Num(n, ctx, 0, out x, out err)) return err;
            return CellValue.FromNumber(fn(x));
        }

        private static CellValue Checked(FunctionNode n, EvalContext ctx, double low, double high, Func<double, double> fn)
        {
            if (Builtins.WrongArgs(n, 1, 1)) return CellValue.FromError(Errors.Value);
            double x; CellValue err;
            if (!Num(n, ctx, 0, out x, out err)) return err;
            if (x < low || x > high) return CellValue.FromError(Errors.Num);
            return CellValue.FromNumber(fn(x));
        }

        public static CellValue FnSin(FunctionNode n, EvalContext ctx) { return Unary(n, ctx, Math.Sin); }
        public static CellValue FnCos(FunctionNode n, EvalContext ctx) { return Unary(n, ctx, Math.Cos); }
        public static CellValue FnTan(FunctionNode n, EvalContext ctx) { return Unary(n, ctx, Math.Tan); }
        public static CellValue FnSinh(FunctionNode n, EvalContext ctx) { return Unary(n, ctx, Math.Sinh); }
        public static CellValue FnCosh(FunctionNode n, EvalContext ctx) { return Unary(n, ctx, Math.Cosh); }
        public static CellValue FnTanh(FunctionNode n, EvalContext ctx) { return Unary(n, ctx, Math.Tanh); }
        public static CellValue FnAsin(FunctionNode n, EvalContext ctx) { return Checked(n, ctx, -1, 1, Math.Asin); }
        public static CellValue FnAcos(FunctionNode n, EvalContext ctx) { return Checked(n, ctx, -1, 1, Math.Acos); }
        public static CellValue FnAtan(FunctionNode n, EvalContext ctx) { return Unary(n, ctx, Math.Atan); }
        public static CellValue FnAtan2(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 2, 2)) return CellValue.FromError(Errors.Value);
            double x, y; CellValue err;
            if (!Num(n, ctx, 0, out x, out err)) return err;
            if (!Num(n, ctx, 1, out y, out err)) return err;
            if (x == 0 && y == 0) return CellValue.FromError(Errors.Div0);
            return CellValue.FromNumber(Math.Atan2(y, x));
        }
        public static CellValue FnAsinh(FunctionNode n, EvalContext ctx) { return Unary(n, ctx, delegate(double x) { return Math.Log(x + Math.Sqrt(x * x + 1)); }); }
        public static CellValue FnAcosh(FunctionNode n, EvalContext ctx)
        {
            return AsinhHelper(n, ctx, true);
        }
        public static CellValue FnAtanh(FunctionNode n, EvalContext ctx)
        {
            return AsinhHelper(n, ctx, false);
        }
        private static CellValue AsinhHelper(FunctionNode n, EvalContext ctx, bool acosh)
        {
            if (Builtins.WrongArgs(n, 1, 1)) return CellValue.FromError(Errors.Value);
            double x; CellValue err;
            if (!Num(n, ctx, 0, out x, out err)) return err;
            if (acosh)
            {
                if (x < 1) return CellValue.FromError(Errors.Num);
                return CellValue.FromNumber(Math.Log(x + Math.Sqrt(x * x - 1)));
            }
            if (x <= -1 || x >= 1) return CellValue.FromError(Errors.Num);
            return CellValue.FromNumber(0.5 * Math.Log((1 + x) / (1 - x)));
        }
        public static CellValue FnCot(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 1)) return CellValue.FromError(Errors.Value);
            double x; CellValue err;
            if (!Num(n, ctx, 0, out x, out err)) return err;
            double tan = Math.Tan(x);
            if (tan == 0) return CellValue.FromError(Errors.Div0);
            return CellValue.FromNumber(1 / tan);
        }
        public static CellValue FnSec(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 1)) return CellValue.FromError(Errors.Value);
            double x; CellValue err;
            if (!Num(n, ctx, 0, out x, out err)) return err;
            double cos = Math.Cos(x);
            if (cos == 0) return CellValue.FromError(Errors.Div0);
            return CellValue.FromNumber(1 / cos);
        }
        public static CellValue FnCsc(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 1)) return CellValue.FromError(Errors.Value);
            double x; CellValue err;
            if (!Num(n, ctx, 0, out x, out err)) return err;
            double sin = Math.Sin(x);
            if (sin == 0) return CellValue.FromError(Errors.Div0);
            return CellValue.FromNumber(1 / sin);
        }
        public static CellValue FnAcot(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 1)) return CellValue.FromError(Errors.Value);
            double x; CellValue err;
            if (!Num(n, ctx, 0, out x, out err)) return err;
            if (x == 0) return CellValue.FromNumber(Math.PI / 2);
            return CellValue.FromNumber(Math.Atan(1 / x));
        }
        public static CellValue FnDegrees(FunctionNode n, EvalContext ctx) { return Unary(n, ctx, delegate(double x) { return x * 180.0 / Math.PI; }); }
        public static CellValue FnRadians(FunctionNode n, EvalContext ctx) { return Unary(n, ctx, delegate(double x) { return x * Math.PI / 180.0; }); }

        public static CellValue FnSheet(FunctionNode n, EvalContext ctx)
        {
            if (n.Args.Count == 0) return CellValue.FromNumber(1);
            RefNode refNode = n.Args[0] as RefNode;
            RangeNode rangeNode = n.Args[0] as RangeNode;
            string name = refNode != null ? refNode.SheetName : rangeNode != null ? rangeNode.SheetName : null;
            Sheet sheet = ctx.ResolveSheet(name);
            if (sheet == null || sheet.Workbook == null) return CellValue.FromError(Errors.Ref);
            for (int i = 0; i < sheet.Workbook.Sheets.Count; i++)
                if (sheet.Workbook.Sheets[i] == sheet) return CellValue.FromNumber(i + 1);
            return CellValue.FromError(Errors.Ref);
        }

        public static CellValue FnSheets(FunctionNode n, EvalContext ctx)
        {
            RefNode refNode = n.Args.Count > 0 ? n.Args[0] as RefNode : null;
            RangeNode rangeNode = n.Args.Count > 0 ? n.Args[0] as RangeNode : null;
            Sheet sheet = ctx.ResolveSheet(refNode != null ? refNode.SheetName : rangeNode != null ? rangeNode.SheetName : null);
            if (sheet == null || sheet.Workbook == null) return CellValue.FromError(Errors.Ref);
            return CellValue.FromNumber(sheet.Workbook.Sheets.Count);
        }

        public static CellValue FnSech(FunctionNode n, EvalContext ctx)
        {
            return Unary(n, ctx, delegate(double x) { double c = Math.Cosh(x); return c == 0 ? double.NaN : 1 / c; });
        }
        public static CellValue FnCsch(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 1)) return CellValue.FromError(Errors.Value);
            double x; CellValue err;
            if (!Num(n, ctx, 0, out x, out err)) return err;
            double s = Math.Sinh(x);
            if (s == 0) return CellValue.FromError(Errors.Div0);
            return CellValue.FromNumber(1 / s);
        }
        public static CellValue FnCoth(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 1)) return CellValue.FromError(Errors.Value);
            double x; CellValue err;
            if (!Num(n, ctx, 0, out x, out err)) return err;
            double t = Math.Tanh(x);
            if (t == 0) return CellValue.FromError(Errors.Div0);
            return CellValue.FromNumber(1 / t);
        }
        public static CellValue FnAsech(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 1)) return CellValue.FromError(Errors.Value);
            double x; CellValue err;
            if (!Num(n, ctx, 0, out x, out err)) return err;
            if (x <= 0 || x > 1) return CellValue.FromError(Errors.Num);
            return CellValue.FromNumber(Math.Log((1 + Math.Sqrt(1 - x * x)) / x));
        }
        public static CellValue FnAcsch(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 1)) return CellValue.FromError(Errors.Value);
            double x; CellValue err;
            if (!Num(n, ctx, 0, out x, out err)) return err;
            if (x == 0) return CellValue.FromError(Errors.Div0);
            return CellValue.FromNumber(Math.Log(1 / x + Math.Sqrt(1 / (x * x) + 1)));
        }
        public static CellValue FnAcoth(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 1)) return CellValue.FromError(Errors.Value);
            double x; CellValue err;
            if (!Num(n, ctx, 0, out x, out err)) return err;
            if (Math.Abs(x) <= 1) return CellValue.FromError(Errors.Num);
            return CellValue.FromNumber(0.5 * Math.Log((x + 1) / (x - 1)));
    }
}
}

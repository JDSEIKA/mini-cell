using System;
using System.Collections.Generic;
using System.Globalization;
using Matrix = MiniCell.Builtins.Matrix;

namespace MiniCell
{
    /// <summary>Información de celda, regresión simple, bonos y funciones por filas/columnas.</summary>
    internal static class InformationLookupFunctions
    {
        // ---------------------------------------------------------------- CELL / INFO
        public static CellValue FnCell(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 2)) return CellValue.FromError(Errors.Value);
            string kind = Builtins.Arg(n, 0, ctx).ToDisplayString().ToLowerInvariant();
            int row = -1, col = -1;
            Sheet sheet = null;
            RefNode refNode = n.Args.Count > 1 ? n.Args[1] as RefNode : null;
            RangeNode rangeNode = n.Args.Count > 1 ? n.Args[1] as RangeNode : null;
            if (refNode != null) { row = refNode.Row; col = refNode.Col; }
            else if (rangeNode != null) { row = rangeNode.R1; col = rangeNode.C1; }
            else return CellValue.FromError(Errors.Value);
            // Direccion, fila y columna no necesitan resolver la hoja.
            switch (kind)
            {
                case "direccion": kind = "address"; break;
                case "fila": kind = "row"; break;
                case "columna": kind = "col"; break;
                case "contenido": kind = "contents"; break;
                case "tipo": kind = "type"; break;
                case "nombrearchivo": kind = "filename"; break;
                case "ancho": kind = "width"; break;
                case "formato": kind = "format"; break;
                case "prefijo": kind = "prefix"; break;
            }
            if (kind == "address") return CellValue.FromText("$" + AddressUtil.ColumnName(col) + "$" + (row + 1));
            if (kind == "row") return CellValue.FromNumber(row + 1);
            if (kind == "col") return CellValue.FromNumber(col + 1);
            sheet = ctx.ResolveSheet(refNode != null ? refNode.SheetName : rangeNode.SheetName);
            if (sheet == null) return CellValue.FromError(Errors.Ref);
            switch (kind)
            {
                case "contents":
                    return ctx.GetCell(sheet, row, col);
                case "type":
                    {
                        CellValue v = ctx.GetCell(sheet, row, col);
                        if (v.Kind == ValueKind.Empty) return CellValue.FromText("b");
                        if (v.Kind == ValueKind.Text) return CellValue.FromText("l");
                        return CellValue.FromText("v");
                    }
                case "filename":
                    return CellValue.FromText("");
                case "width":
                    return CellValue.FromNumber(8);
                case "format":
                    return CellValue.FromText("G");
                case "prefix":
                    return CellValue.FromText("");
            }
            return CellValue.FromError(Errors.Value);
        }

        public static CellValue FnInfo(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 1)) return CellValue.FromError(Errors.Value);
            string kind = Builtins.Arg(n, 0, ctx).ToDisplayString().ToLowerInvariant();
            switch (kind)
            {
                case "numfile":
                    return CellValue.FromNumber(1);
                case "recalc":
                    return CellValue.FromText("Automático");
                case "release":
                    return CellValue.FromText("0.0.86");
                case "system":
                    return CellValue.FromText("pcdos");
                case "osversion":
                    return CellValue.FromText(Environment.OSVersion.VersionString);
                case "directory":
                case "memavail":
                case "memused":
                case "totmem":
                    return CellValue.FromText(kind == "directory" ? "" : "0");
            }
            return CellValue.FromError(Errors.Value);
        }

        // ---------------------------------------------------------------- LINEST
        public static CellValue FnLinest(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 4)) return CellValue.FromError(Errors.Value);
            CellValue yv = Builtins.Arg(n, 0, ctx);
            if (yv.IsError) return yv;
            if (yv.Kind != ValueKind.Range) return CellValue.FromError(Errors.Value);
            CellValue xv = n.Args.Count >= 2 ? Builtins.Arg(n, 1, ctx) : yv;
            if (xv.IsError) return xv;
            bool withConst = true;
            if (n.Args.Count >= 3)
            {
                CellValue cv = Builtins.Arg(n, 2, ctx);
                if (!cv.IsError && cv.Kind != ValueKind.Empty) withConst = cv.Kind == ValueKind.Bool ? cv.Bool : cv.ToDisplayString() != "0";
            }
            List<double> ys = Numbers(ctx, yv);
            List<double> xs = xv.Kind == ValueKind.Range ? Numbers(ctx, xv) : new List<double>();
            int k = Math.Min(ys.Count, xs.Count);
            if (k < 2) return CellValue.FromError(Errors.Div0);
            double mx = 0, my = 0;
            for (int i = 0; i < k; i++) { mx += xs[i]; my += ys[i]; }
            mx /= k; my /= k;
            double sxy = 0, sxx = 0;
            for (int i = 0; i < k; i++) { double dx = xs[i] - mx; sxy += dx * (ys[i] - my); sxx += dx * dx; }
            if (withConst && sxx <= 0) return CellValue.FromError(Errors.Div0);
            double slope = withConst ? sxy / sxx : sxy / sxx;
            double intercept = withConst ? my - slope * mx : 0;
            Matrix m = new Matrix { Rows = 1, Cols = 2 };
            m.Cells.Add(CellValue.FromNumber(slope));
            m.Cells.Add(CellValue.FromNumber(intercept));
            return Builtins.FromMatrix(m);
        }

        private static List<double> Numbers(EvalContext ctx, CellValue v)
        {
            List<double> list = new List<double>();
            if (v.Kind == ValueKind.Range)
                foreach (CellValue cv in Builtins.RangeValues(v.Range, ctx))
                    if (cv.Kind == ValueKind.Number) list.Add(cv.Number);
            return list;
        }

        // ---------------------------------------------------------------- BYROW / BYCOL
        public static CellValue FnByRow(FunctionNode n, EvalContext ctx) { return By(n, ctx, true); }
        public static CellValue FnByCol(FunctionNode n, EvalContext ctx) { return By(n, ctx, false); }

        private static CellValue By(FunctionNode n, EvalContext ctx, bool rows)
        {
            if (Builtins.WrongArgs(n, 2, 2)) return CellValue.FromError(Errors.Value);
            CellValue src = Builtins.Arg(n, 0, ctx);
            if (src.IsError) return src;
            Matrix m = Builtins.ToMatrix(src, ctx);
            FunctionNode lambda = n.Args[1] as FunctionNode;
            if (lambda == null || !string.Equals(lambda.Name, "LAMBDA", StringComparison.OrdinalIgnoreCase)) return CellValue.FromError(Errors.Value);
            string[] names = new string[lambda.Args.Count - 1];
            for (int i = 0; i < names.Length; i++)
            {
                NameNode nn = lambda.Args[i] as NameNode;
                if (nn == null) return CellValue.FromError(Errors.Value);
                names[i] = nn.Name;
            }
            FormulaNode body = lambda.Args[lambda.Args.Count - 1];
            int lines = rows ? m.Rows : m.Cols;
            Matrix result = new Matrix { Rows = rows ? lines : 1, Cols = rows ? 1 : lines };
            for (int line = 0; line < lines; line++)
            {
                List<CellValue> values = new List<CellValue>();
                if (rows)
                    for (int c = 0; c < m.Cols; c++) values.Add(m.At(line, c));
                else
                    for (int r = 0; r < m.Rows; r++) values.Add(m.At(r, line));
                CellValue arg = CellValue.FromArray(values, 1, Math.Max(1, values.Count));
                CellValue v = DynamicFunctions.CallLambdaPublic(names, body, new CellValue[] { arg }, ctx);
                if (v.IsError) return v;
                result.Cells.Add(v);
            }
            return Builtins.FromMatrix(result);
        }
    }
    /// <summary>Precio, rendimiento y duración de bonos (base 30/360 o actual).</summary>
    internal static class BondFunctions
    {
        private static bool DateArg2(FunctionNode n, int i, EvalContext ctx, ref CellValue err, out DateTime dt)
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

        private static double D360(DateTime a, DateTime b) { return (b.Year - a.Year) * 360 + (b.Month - a.Month) * 30 + (b.Day - a.Day); }
        private static double Days(DateTime a, DateTime b, int basis) { return basis == 0 || basis == 4 ? D360(a, b) : (b - a).TotalDays; }
        private static int Freq(double f) { int q = (int)Math.Truncate(f); return q == 1 || q == 2 || q == 4 ? q : 0; }
        private static int Basis(double b) { int v = (int)Math.Truncate(b); return v >= 0 && v <= 4 ? v : -1; }
        private static bool Schedule(DateTime settlement, DateTime maturity, int freq, int basis,
            out int n, out double a, out double e, out double dsc)
        {
            n = 0; a = 0; e = 0; dsc = 0;
            int step = 12 / freq;
            DateTime prev = maturity;
            while (prev > settlement) prev = prev.AddMonths(-step);
            DateTime next = prev.AddMonths(step);
            if (next > maturity) next = maturity;
            e = Days(prev, next, basis);
            a = Days(prev, settlement, basis);
            dsc = e - a;
            DateTime c = next;
            while (c <= maturity) { n++; if (c == maturity) break; c = c.AddMonths(step); if (c > maturity) c = maturity; }
            return e > 0 && n > 0;
        }
        private static bool Args(FunctionNode n, EvalContext ctx, out DateTime settlement, out DateTime maturity,
            out double rate, out double yld, out double redemption, out int freq, out int basis, out CellValue err, bool yieldMode)
        {
            settlement = DateTime.MinValue; maturity = DateTime.MinValue;
            rate = yld = redemption = 0; freq = 0; basis = 0; err = CellValue.Empty;
            if (Builtins.WrongArgs(n, 5, 7)) { err = CellValue.FromError(Errors.Value); return false; }
            if (!DateArg2(n, 0, ctx, ref err, out settlement)) return false;
            if (!DateArg2(n, 1, ctx, ref err, out maturity)) return false;
            if (settlement >= maturity) { err = CellValue.FromError(Errors.Num); return false; }
            double r, p, red, f, b = 0;
            if (!Builtins.GetNumber(n, 2, ctx, out r, out err)) return false;
            if (!Builtins.GetNumber(n, 3, ctx, out p, out err)) return false;
            if (!Builtins.GetNumber(n, 4, ctx, out red, out err)) return false;
            if (!Builtins.GetNumber(n, 5, ctx, out f, out err)) return false;
            if (n.Args.Count >= 7 && !Builtins.GetNumber(n, 6, ctx, out b, out err)) return false;
            freq = Freq(f); basis = Basis(b);
            rate = r; yld = p; redemption = red;
            if (freq == 0 || basis < 0) { err = CellValue.FromError(Errors.Num); return false; }
            return true;
        }
        private static double Price(DateTime settlement, DateTime maturity, double rate, double yld,
            double redemption, int freq, int basis)
        {
            int n; double a, e, dsc;
            if (!Schedule(settlement, maturity, freq, basis, out n, out a, out e, out dsc)) return double.NaN;
            double coupon = 100 * rate / freq;
            double y = yld / freq;
            double sum = 0;
            for (int k = 1; k <= n; k++) sum += coupon / Math.Pow(1 + y, k - 1 + dsc / e);
            sum += redemption / Math.Pow(1 + y, n - 1 + dsc / e);
            sum -= coupon * a / e;
            return sum;
        }
        public static CellValue FnPrice(FunctionNode n, EvalContext ctx)
        {
            DateTime s, m; double rate, yld, red; int freq, basis; CellValue err;
            if (!Args(n, ctx, out s, out m, out rate, out yld, out red, out freq, out basis, out err, false)) return err;
            double p = Price(s, m, rate, yld, red, freq, basis);
            return double.IsNaN(p) ? CellValue.FromError(Errors.Num) : CellValue.FromNumber(p);
        }
        public static CellValue FnYield(FunctionNode n, EvalContext ctx)
        {
            DateTime s, m; double rate, price, red; int freq, basis; CellValue err;
            if (!Args(n, ctx, out s, out m, out rate, out price, out red, out freq, out basis, out err, true)) return err;
            double lo = -0.999, hi = 9;
            double flo = Price(s, m, rate, lo, red, freq, basis) - price;
            double fhi = Price(s, m, rate, hi, red, freq, basis) - price;
            if (double.IsNaN(flo) || double.IsNaN(fhi) || flo * fhi > 0) return CellValue.FromError(Errors.Num);
            for (int i = 0; i < 200; i++)
            {
                double mid = (lo + hi) / 2;
                double fm = Price(s, m, rate, mid, red, freq, basis) - price;
                if (Math.Abs(fm) < 1e-10) return CellValue.FromNumber(mid);
                if (flo * fm <= 0) { hi = mid; fhi = fm; } else { lo = mid; flo = fm; }
            }
            return CellValue.FromNumber((lo + hi) / 2);
        }
        public static CellValue FnDuration(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 5, 6)) return CellValue.FromError(Errors.Value);
            DateTime s, m; CellValue err = CellValue.Empty;
            if (!DateArg2(n, 0, ctx, ref err, out s)) return CellValue.FromError(Errors.Value);
            if (!DateArg2(n, 1, ctx, ref err, out m)) return CellValue.FromError(Errors.Value);
            if (s >= m) return CellValue.FromError(Errors.Num);
            double rate, yld, fv, bv = 0;
            if (!Builtins.GetNumber(n, 2, ctx, out rate, out err)) return err;
            if (!Builtins.GetNumber(n, 3, ctx, out yld, out err)) return err;
            if (!Builtins.GetNumber(n, 4, ctx, out fv, out err)) return err;
            if (n.Args.Count >= 6 && !Builtins.GetNumber(n, 5, ctx, out bv, out err)) return err;
            int freq = Freq(fv), basis = Basis(bv);
            double red = 100;
            if (freq == 0 || basis < 0) return CellValue.FromError(Errors.Num);
            int count; double a, e, dsc;
            if (!Schedule(s, m, freq, basis, out count, out a, out e, out dsc)) return CellValue.FromError(Errors.Num);
            double coupon = 100 * rate / freq;
            double y = yld / freq;
            double weighted = 0, pv = 0;
            for (int k = 1; k <= count; k++)
            {
                double t = (k - 1 + dsc / e) / freq;
                double flow = coupon + (k == count ? red : 0);
                double value = flow / Math.Pow(1 + y, k - 1 + dsc / e);
                weighted += t * value;
                pv += value;
            }
            if (pv <= 0) return CellValue.FromError(Errors.Num);
            return CellValue.FromNumber(weighted / pv);
        }
        private static bool CouponDates(DateTime settlement, DateTime maturity, int freq, int basis,
                                        out DateTime previous, out DateTime next, out double periodDays,
                                        out double daysBefore, out double daysAfter)
        {
            previous = DateTime.MinValue; next = DateTime.MinValue;
            periodDays = daysBefore = daysAfter = 0;
            if (freq <= 0 || settlement >= maturity) return false;
            int step = 12 / freq;
            next = maturity;
            while (next.AddMonths(-step) > settlement) next = next.AddMonths(-step);
            previous = next.AddMonths(-step);
            periodDays = Days(previous, next, basis);
            daysBefore = Days(previous, settlement, basis);
            daysAfter = Days(settlement, next, basis);
            return periodDays > 0 && daysBefore >= 0 && daysAfter >= 0;
        }

        private static bool CouponArgs(FunctionNode n, EvalContext ctx, out DateTime settlement,
                                       out DateTime maturity, out int freq, out int basis, out CellValue err)
        {
            settlement = maturity = DateTime.MinValue; freq = 0; basis = 0; err = CellValue.Empty;
            if (Builtins.WrongArgs(n, 3, 4)) { err = CellValue.FromError(Errors.Value); return false; }
            if (!DateArg2(n, 0, ctx, ref err, out settlement)) return false;
            if (!DateArg2(n, 1, ctx, ref err, out maturity)) return false;
            double f, b = 0;
            if (!Builtins.GetNumber(n, 2, ctx, out f, out err)) return false;
            if (n.Args.Count >= 4 && !Builtins.GetNumber(n, 3, ctx, out b, out err)) return false;
            freq = Freq(f); basis = Basis(b);
            if (freq == 0 || basis < 0 || settlement >= maturity) { err = CellValue.FromError(Errors.Num); return false; }
            return true;
        }

        public static CellValue FnCoupPcd(FunctionNode n, EvalContext ctx)
        {
            DateTime s, m, prev, next; int f, b; CellValue err; double p, before, after;
            if (!CouponArgs(n, ctx, out s, out m, out f, out b, out err)) return err;
            if (!CouponDates(s, m, f, b, out prev, out next, out p, out before, out after)) return CellValue.FromError(Errors.Num);
            return CellValue.FromNumber(Builtins.ToSerial(ctx, prev));
        }

        public static CellValue FnCoupNcd(FunctionNode n, EvalContext ctx)
        {
            DateTime s, m, prev, next; int f, b; CellValue err; double p, before, after;
            if (!CouponArgs(n, ctx, out s, out m, out f, out b, out err)) return err;
            if (!CouponDates(s, m, f, b, out prev, out next, out p, out before, out after)) return CellValue.FromError(Errors.Num);
            return CellValue.FromNumber(Builtins.ToSerial(ctx, next));
        }

        public static CellValue FnCoupNum(FunctionNode n, EvalContext ctx)
        {
            DateTime s, m; int f, b; CellValue err;
            if (!CouponArgs(n, ctx, out s, out m, out f, out b, out err)) return err;
            int step = 12 / f, count = 0;
            DateTime d = m;
            while (d > s) { count++; d = d.AddMonths(-step); }
            return CellValue.FromNumber(count);
        }

        public static CellValue FnCoupDays(FunctionNode n, EvalContext ctx)
        {
            DateTime s, m, prev, next; int f, b; CellValue err; double p, before, after;
            if (!CouponArgs(n, ctx, out s, out m, out f, out b, out err)) return err;
            if (!CouponDates(s, m, f, b, out prev, out next, out p, out before, out after)) return CellValue.FromError(Errors.Num);
            return CellValue.FromNumber(p);
        }

        public static CellValue FnCoupDaysBs(FunctionNode n, EvalContext ctx)
        {
            DateTime s, m, prev, next; int f, b; CellValue err; double p, before, after;
            if (!CouponArgs(n, ctx, out s, out m, out f, out b, out err)) return err;
            if (!CouponDates(s, m, f, b, out prev, out next, out p, out before, out after)) return CellValue.FromError(Errors.Num);
            return CellValue.FromNumber(before);
        }

        public static CellValue FnCoupDaysNc(FunctionNode n, EvalContext ctx)
        {
            DateTime s, m, prev, next; int f, b; CellValue err; double p, before, after;
            if (!CouponArgs(n, ctx, out s, out m, out f, out b, out err)) return err;
            if (!CouponDates(s, m, f, b, out prev, out next, out p, out before, out after)) return CellValue.FromError(Errors.Num);
            return CellValue.FromNumber(after);
        }

        public static CellValue FnAccrint(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 6, 8)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty;
            DateTime issue, first, settlement; double rate, par, f, b = 0;
            if (!DateArg2(n, 0, ctx, ref err, out issue)) return err;
            if (!DateArg2(n, 1, ctx, ref err, out first)) return err;
            if (!DateArg2(n, 2, ctx, ref err, out settlement)) return err;
            if (!Builtins.GetNumber(n, 3, ctx, out rate, out err)) return err;
            if (!Builtins.GetNumber(n, 4, ctx, out par, out err)) return err;
            if (!Builtins.GetNumber(n, 5, ctx, out f, out err)) return err;
            if (n.Args.Count >= 7 && !Builtins.GetNumber(n, 6, ctx, out b, out err)) return err;
            int freq = Freq(f), basis = Basis(b);
            if (freq == 0 || basis < 0 || issue >= settlement || rate <= 0 || par <= 0) return CellValue.FromError(Errors.Num);
            double days = Days(issue, settlement, basis);
            double year = DaysInYearBasis(issue, settlement, basis);
            return CellValue.FromNumber(par * rate * days / year);
        }

        private static double DaysInYearBasis(DateTime a, DateTime b, int basis)
        {
            if (basis == 0 || basis == 2 || basis == 4) return 360;
            if (basis == 3) return 365;
            return (b - a).TotalDays > 365 ? 366 : 365;
        }

        public static CellValue FnAccrintM(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 4, 5)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; DateTime issue, maturity; double rate, par, b = 0;
            if (!DateArg2(n, 0, ctx, ref err, out issue)) return err;
            if (!DateArg2(n, 1, ctx, ref err, out maturity)) return err;
            if (!Builtins.GetNumber(n, 2, ctx, out rate, out err)) return err;
            if (!Builtins.GetNumber(n, 3, ctx, out par, out err)) return err;
            if (n.Args.Count >= 5 && !Builtins.GetNumber(n, 4, ctx, out b, out err)) return err;
            int basis = Basis(b);
            if (basis < 0 || issue >= maturity || rate <= 0 || par <= 0) return CellValue.FromError(Errors.Num);
            return CellValue.FromNumber(par * rate * Days(issue, maturity, basis) / DaysInYearBasis(issue, maturity, basis));
        }

        public static CellValue FnTbillEq(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 3, 3)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; DateTime settlement, maturity; double discount;
            if (!DateArg2(n, 0, ctx, ref err, out settlement)) return err;
            if (!DateArg2(n, 1, ctx, ref err, out maturity)) return err;
            if (!Builtins.GetNumber(n, 2, ctx, out discount, out err)) return err;
            double days = (maturity - settlement).TotalDays;
            if (days <= 0 || days > 366 || discount <= 0 || discount >= 1) return CellValue.FromError(Errors.Num);
            if (days <= 182)
                return CellValue.FromNumber(365 * discount / (360 - discount * days));
            int yearBase = 365;
            for (int year = settlement.Year; year <= maturity.Year; year++)
                if (DateTime.IsLeapYear(year))
                {
                    DateTime leap = new DateTime(year, 2, 29);
                    if (leap >= settlement && leap <= maturity) { yearBase = 366; break; }
                }
            double ratio = days / yearBase;
            double denom = discount * days - 360;
            double value = (-ratio + Math.Sqrt(ratio * ratio - (2 * ratio - 1) * (discount * days / denom))) / (ratio - 0.5);
            return CellValue.FromNumber(value);
        }

    }
}
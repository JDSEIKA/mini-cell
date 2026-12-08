using System;
using System.Collections.Generic;
using System.Globalization;

namespace MiniCell
{
    /// <summary>Conversiones de unidades y de base numérica.</summary>
    internal static class EngineeringFunctions
    {
        private sealed class Unit
        {
            public string Category;
            public double Factor;
            public Unit(string category, double factor) { Category = category; Factor = factor; }
        }

        private static readonly Dictionary<string, Unit> Units = BuildUnits();

        private static Dictionary<string, Unit> BuildUnits()
        {
            Dictionary<string, Unit> u = new Dictionary<string, Unit>(StringComparer.OrdinalIgnoreCase);
            // Longitud (base: metro)
            u["m"] = new Unit("length", 1); u["km"] = new Unit("length", 1000); u["hm"] = new Unit("length", 100);
            u["dam"] = new Unit("length", 10); u["dm"] = new Unit("length", 0.1); u["cm"] = new Unit("length", 0.01);
            u["mm"] = new Unit("length", 0.001); u["um"] = new Unit("length", 1e-6); u["nm"] = new Unit("length", 1e-9);
            u["mi"] = new Unit("length", 1609.344); u["Nmi"] = new Unit("length", 1852); u["in"] = new Unit("length", 0.0254);
            u["ft"] = new Unit("length", 0.3048); u["yd"] = new Unit("length", 0.9144); u["ang"] = new Unit("length", 1e-10);
            u["pica"] = new Unit("length", 0.0042333333); u["Picapt"] = new Unit("length", 0.00035277778);
            u["ly"] = new Unit("length", 9.4607304725808e15); u["parsec"] = new Unit("length", 3.08567758149137e16);
            u["survey_mi"] = new Unit("length", 1609.34721869444);
            // Masa (base: gramo)
            u["g"] = new Unit("mass", 1); u["kg"] = new Unit("mass", 1000); u["hg"] = new Unit("mass", 100);
            u["dag"] = new Unit("mass", 10); u["dg"] = new Unit("mass", 0.1); u["cg"] = new Unit("mass", 0.01);
            u["mg"] = new Unit("mass", 0.001); u["ug"] = new Unit("mass", 1e-6);
            u["lbm"] = new Unit("mass", 453.59237); u["ozm"] = new Unit("mass", 28.349523125);
            u["stone"] = new Unit("mass", 6350.29318); u["ton"] = new Unit("mass", 907184.74);
            u["grain"] = new Unit("mass", 0.06479891); u["cwt"] = new Unit("mass", 45359.237);
            u["sg"] = new Unit("mass", 14593.9029); u["u"] = new Unit("mass", 1.66053886e-24);
            // Tiempo (base: segundo)
            u["sec"] = new Unit("time", 1); u["s"] = new Unit("time", 1); u["min"] = new Unit("time", 60);
            u["hr"] = new Unit("time", 3600); u["day"] = new Unit("time", 86400); u["yr"] = new Unit("time", 31557600);
            // Volumen (base: litro)
            u["l"] = new Unit("volume", 1); u["ml"] = new Unit("volume", 0.001); u["cl"] = new Unit("volume", 0.01);
            u["dl"] = new Unit("volume", 0.1); u["gal"] = new Unit("volume", 3.785411784);
            u["qt"] = new Unit("volume", 0.946352946); u["pt"] = new Unit("volume", 0.473176473);
            u["cup"] = new Unit("volume", 0.2365882365); u["oz"] = new Unit("volume", 0.0295735295625);
            u["tbsp"] = new Unit("volume", 0.01478676478125); u["tsp"] = new Unit("volume", 0.00492892159375);
            u["m3"] = new Unit("volume", 1000); u["ft3"] = new Unit("volume", 28.316846592);
            u["in3"] = new Unit("volume", 0.016387064);
            // Área (base: metro cuadrado)
            u["m2"] = new Unit("area", 1); u["cm2"] = new Unit("area", 0.0001); u["ft2"] = new Unit("area", 0.09290304);
            u["in2"] = new Unit("area", 0.00064516); u["mi2"] = new Unit("area", 2589988.110336);
            u["acre"] = new Unit("area", 4046.8564224); u["ha"] = new Unit("area", 10000);
            // Velocidad (base: m/s)
            u["m/s"] = new Unit("speed", 1); u["m/sec"] = new Unit("speed", 1);
            u["mph"] = new Unit("speed", 0.44704); u["kn"] = new Unit("speed", 0.514444444);
            u["ft/s"] = new Unit("speed", 0.3048); u["km/h"] = new Unit("speed", 0.277777778);
            // Energía (base: julio)
            u["J"] = new Unit("energy", 1); u["cal"] = new Unit("energy", 4.1868);
            u["eV"] = new Unit("energy", 1.602176487e-19); u["BTU"] = new Unit("energy", 1055.05585262);
            u["Wh"] = new Unit("energy", 3600); u["kWh"] = new Unit("energy", 3600000);
            u["erg"] = new Unit("energy", 1e-7);
            // Potencia (base: vatio)
            u["W"] = new Unit("power", 1); u["HP"] = new Unit("power", 745.699872); u["PS"] = new Unit("power", 735.49875);
            // Presión (base: pascal)
            u["Pa"] = new Unit("pressure", 1); u["atm"] = new Unit("pressure", 101325);
            u["mmHg"] = new Unit("pressure", 133.322); u["psi"] = new Unit("pressure", 6894.757293168);
            u["Torr"] = new Unit("pressure", 133.322368);
            // Fuerza (base: newton)
            u["N"] = new Unit("force", 1); u["dyn"] = new Unit("force", 1e-5);
            u["lbf"] = new Unit("force", 4.4482216152605); u["pond"] = new Unit("force", 0.00980665);
            // Informacion (base: bit)
            u["bit"] = new Unit("information", 1); u["byte"] = new Unit("information", 8);
            u["kbit"] = new Unit("information", 1000); u["KB"] = new Unit("information", 8000);
            u["MB"] = new Unit("information", 8e6); u["GB"] = new Unit("information", 8e9);
            u["TB"] = new Unit("information", 8e12);
            // Volumen adicional
            u["yd3"] = new Unit("volume", 764.554857984); u["barrel"] = new Unit("volume", 158.987294928);
            u["bushel"] = new Unit("volume", 35.23907016688); u["tbs"] = new Unit("volume", 0.01478676478125);
            // Area adicional
            u["yd2"] = new Unit("area", 0.83612736); u["ar"] = new Unit("area", 100);
            // Velocidad adicional
            u["admkn"] = new Unit("speed", 0.514773333);
            // Presion adicional
            u["bar"] = new Unit("pressure", 100000); u["at"] = new Unit("pressure", 98066.5);
            // Energia adicional
            u["HPh"] = new Unit("energy", 2684519.537696); u["flb"] = new Unit("energy", 1.3558179483314);
            // Longitud adicional
            u["fathom"] = new Unit("length", 1.8288); u["chain"] = new Unit("length", 20.1168);
            u["furlong"] = new Unit("length", 201.168); u["rod"] = new Unit("length", 5.0292);
            u["ell"] = new Unit("length", 1.143);
            return u;
        }

        private static bool IsTemperature(string unit)
        {
            return string.Equals(unit, "C", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(unit, "cel", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(unit, "F", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(unit, "fah", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(unit, "K", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(unit, "kel", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(unit, "Rank", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(unit, "Reau", StringComparison.OrdinalIgnoreCase);
        }

        private static double ToKelvin(double value, string unit)
        {
            switch (unit.ToUpperInvariant())
            {
                case "C": case "CEL": return value + 273.15;
                case "F": case "FAH": return (value - 32) * 5 / 9 + 273.15;
                case "K": case "KEL": return value;
                case "RANK": return value * 5 / 9;
                case "REAU": return value * 1.25 + 273.15;
            }
            return value;
        }

        private static double FromKelvin(double kelvin, string unit)
        {
            switch (unit.ToUpperInvariant())
            {
                case "C": case "CEL": return kelvin - 273.15;
                case "F": case "FAH": return (kelvin - 273.15) * 9 / 5 + 32;
                case "K": case "KEL": return kelvin;
                case "RANK": return kelvin * 9 / 5;
                case "REAU": return (kelvin - 273.15) * 0.8;
            }
            return kelvin;
        }

        public static CellValue FnConvert(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 3, 3)) return CellValue.FromError(Errors.Value);
            double value;
            CellValue err = CellValue.Empty;
            if (!Builtins.GetNumber(n, 0, ctx, out value, out err)) return err;
            CellValue from = Builtins.Arg(n, 1, ctx);
            CellValue to = Builtins.Arg(n, 2, ctx);
            if (from.IsError) return from;
            if (to.IsError) return to;
            string a = from.ToDisplayString(), b = to.ToDisplayString();
            if (IsTemperature(a) && IsTemperature(b)) return CellValue.FromNumber(FromKelvin(ToKelvin(value, a), b));
            Unit ua, ub;
            if (!Units.TryGetValue(a, out ua) || !Units.TryGetValue(b, out ub)) return CellValue.FromError(Errors.NA);
            if (!string.Equals(ua.Category, ub.Category, StringComparison.Ordinal)) return CellValue.FromError(Errors.NA);
            return CellValue.FromNumber(value * ua.Factor / ub.Factor);
        }

        public static CellValue FnDec2Bin(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 2)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty;
            double dv; double places = 0;
            if (!Builtins.GetNumber(n, 0, ctx, out dv, out err)) return err;
            if (n.Args.Count >= 2 && !Builtins.GetNumber(n, 1, ctx, out places, out err)) return err;
            long value = (long)Math.Truncate(dv);
            int p = (int)Math.Truncate(places);
            if (value < -512 || value > 511 || p < 0 || p > 10) return CellValue.FromError(Errors.Num);
            string text = value < 0
                ? Convert.ToString(value + 1024, 2)
                : Convert.ToString(value, 2);
            if (p > text.Length) text = new string('0', p - text.Length) + text;
            return CellValue.FromText(text);
        }

        public static CellValue FnBin2Dec(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 1)) return CellValue.FromError(Errors.Value);
            CellValue arg = Builtins.Arg(n, 0, ctx);
            if (arg.IsError) return arg;
            string text = arg.ToDisplayString().Trim();
            if (text.Length == 0 || text.Length > 10) return CellValue.FromError(Errors.Num);
            long value = 0;
            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] != '0' && text[i] != '1') return CellValue.FromError(Errors.Num);
                value = value * 2 + (text[i] - '0');
            }
            if (text.Length == 10 && text[0] == '1') value -= 1024;
            return CellValue.FromNumber(value);
        }

        public static CellValue FnDec2Hex(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 2)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty;
            double dv; double places = 0;
            if (!Builtins.GetNumber(n, 0, ctx, out dv, out err)) return err;
            if (n.Args.Count >= 2 && !Builtins.GetNumber(n, 1, ctx, out places, out err)) return err;
            long value = (long)Math.Truncate(dv);
            int p = (int)Math.Truncate(places);
            if (value < -549755813888L || value > 549755813887L || p < 0 || p > 10) return CellValue.FromError(Errors.Num);
            string text = value < 0
                ? (value + 1099511627776L).ToString("X", CultureInfo.InvariantCulture)
                : value.ToString("X", CultureInfo.InvariantCulture);
            if (p > text.Length) text = new string('0', p - text.Length) + text;
            return CellValue.FromText(text);
        }

        public static CellValue FnHex2Dec(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 1)) return CellValue.FromError(Errors.Value);
            CellValue arg = Builtins.Arg(n, 0, ctx);
            if (arg.IsError) return arg;
            string text = arg.ToDisplayString().Trim();
            if (text.Length == 0 || text.Length > 10) return CellValue.FromError(Errors.Num);
            long value;
            if (!long.TryParse(text, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out value))
                return CellValue.FromError(Errors.Num);
            if (text.Length == 10 && "89ABCDEFabcdef".IndexOf(text[0]) >= 0) value -= 1099511627776L;
            return CellValue.FromNumber(value);
        }

        public static CellValue FnDec2Oct(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 2)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty;
            double dv; double places = 0;
            if (!Builtins.GetNumber(n, 0, ctx, out dv, out err)) return err;
            if (n.Args.Count >= 2 && !Builtins.GetNumber(n, 1, ctx, out places, out err)) return err;
            long value = (long)Math.Truncate(dv);
            int p = (int)Math.Truncate(places);
            if (value < -536870912L || value > 536870911L || p < 0 || p > 10) return CellValue.FromError(Errors.Num);
            string text = value < 0
                ? Convert.ToString(value + 1073741824L, 8)
                : Convert.ToString(value, 8);
            if (p > text.Length) text = new string('0', p - text.Length) + text;
            return CellValue.FromText(text);
        }

        public static CellValue FnOct2Dec(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 1)) return CellValue.FromError(Errors.Value);
            CellValue arg = Builtins.Arg(n, 0, ctx);
            if (arg.IsError) return arg;
            string text = arg.ToDisplayString().Trim();
            if (text.Length == 0 || text.Length > 10) return CellValue.FromError(Errors.Num);
            long value = 0;
            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] < '0' || text[i] > '7') return CellValue.FromError(Errors.Num);
                value = value * 8 + (text[i] - '0');
            }
            if (text.Length == 10 && text[0] >= '4') value -= 1073741824L;
            return CellValue.FromNumber(value);
        }

        public static CellValue FnHex2Oct(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 2)) return CellValue.FromError(Errors.Value);
            CellValue arg = Builtins.Arg(n, 0, ctx);
            if (arg.IsError) return arg;
            string text = arg.ToDisplayString().Trim();
            if (text.Length == 0 || text.Length > 10) return CellValue.FromError(Errors.Num);
            long value = 0;
            for (int i = 0; i < text.Length; i++)
            {
                int digit = HexDigit(text[i]);
                if (digit < 0) return CellValue.FromError(Errors.Num);
                value = value * 16 + digit;
            }
            if (text.Length == 10 && HexDigit(text[0]) >= 8) value -= 1099511627776L;
            if (value < -536870912L || value > 536870911L) return CellValue.FromError(Errors.Num);
            string digits = Convert.ToString(value < 0 ? value & 0x3FFFFFFFL : value, 8);
            double places;
            if (n.Args.Count >= 2)
            {
                CellValue perr = CellValue.Empty;
                if (!Builtins.GetNumber(n, 1, ctx, out places, out perr)) return perr;
                int width = (int)Math.Truncate(places);
                if (width < digits.Length || width > 10) return CellValue.FromError(Errors.Num);
                digits = digits.PadLeft(width, '0');
            }
            return CellValue.FromText(digits);
        }

        public static CellValue FnOct2Hex(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 1, 2)) return CellValue.FromError(Errors.Value);
            CellValue arg = Builtins.Arg(n, 0, ctx);
            if (arg.IsError) return arg;
            string text = arg.ToDisplayString().Trim();
            if (text.Length == 0 || text.Length > 10) return CellValue.FromError(Errors.Num);
            long value = 0;
            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] < '0' || text[i] > '7') return CellValue.FromError(Errors.Num);
                value = value * 8 + (text[i] - '0');
            }
            if (text.Length == 10 && text[0] >= '4') value -= 1073741824L;
            if (value < -549755813888L || value > 549755813887L) return CellValue.FromError(Errors.Num);
            string digits = Convert.ToString(value < 0 ? value & 0xFFFFFFFFFFL : value, 16).ToUpperInvariant();
            double places;
            if (n.Args.Count >= 2)
            {
                CellValue perr = CellValue.Empty;
                if (!Builtins.GetNumber(n, 1, ctx, out places, out perr)) return perr;
                int width = (int)Math.Truncate(places);
                if (width < digits.Length || width > 10) return CellValue.FromError(Errors.Num);
                digits = digits.PadLeft(width, '0');
            }
            return CellValue.FromText(digits);
        }

        private static int HexDigit(char ch)
        {
            if (ch >= '0' && ch <= '9') return ch - '0';
            if (ch >= 'a' && ch <= 'f') return ch - 'a' + 10;
            if (ch >= 'A' && ch <= 'F') return ch - 'A' + 10;
            return -1;
        }
    }
}

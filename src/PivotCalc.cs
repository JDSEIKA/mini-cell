using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace CalcRapido
{
    /// <summary>Campo calculado de una tabla dinamica: nombre y expresion.</summary>
    public sealed class PivotCalculated
    {
        public string Name;
        public string Formula;

        public PivotCalculated Clone() { return new PivotCalculated { Name = Name, Formula = Formula }; }
    }

    /// <summary>Evalua expresiones aritmeticas sobre los campos de un registro.</summary>
    /// <summary>Agregacion de un campo de datos.</summary>
    public enum PivotAggregate { Sum = 0, Count = 1, Average = 2, Min = 3, Max = 4 }

    /// <summary>Acumula los valores de un grupo para calcular su agregacion.</summary>
    public sealed class PivotAccumulator
    {
        public int Count;
        public double Sum;
        public double Min = double.PositiveInfinity;
        public double Max = double.NegativeInfinity;

        public void Add(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value)) return;
            Count++; Sum += value;
            if (value < Min) Min = value;
            if (value > Max) Max = value;
        }

        public void Merge(PivotAccumulator other)
        {
            if (other == null) return;
            Count += other.Count; Sum += other.Sum;
            if (other.Min < Min) Min = other.Min;
            if (other.Max > Max) Max = other.Max;
        }

        public double Value(int aggregate)
        {
            if (aggregate == 1) return Count;
            if (Count == 0) return 0;
            if (aggregate == 2) return Sum / Count;
            if (aggregate == 3) return Min;
            if (aggregate == 4) return Max;
            return Sum;
        }
    }

    internal static class PivotCalc
    {
        public static int Count(PivotRange pivot)
        {
            return pivot.DataFields.Count + pivot.CalculatedFields.Count;
        }

        public static int AggregateAt(PivotRange pivot, int index)
        {
            if (pivot == null || pivot.DataAggregates == null || index < 0 || index >= pivot.DataAggregates.Count) return 0;
            return pivot.DataAggregates[index];
        }

        public static PivotAccumulator[] NewAccumulators(PivotRange pivot)
        {
            PivotAccumulator[] result = new PivotAccumulator[Math.Max(1, Count(pivot))];
            for (int i = 0; i < result.Length; i++) result[i] = new PivotAccumulator();
            return result;
        }

        public static void MergeInto(PivotAccumulator[] target, PivotAccumulator[] source)
        {
            for (int i = 0; i < target.Length && i < source.Length; i++) target[i].Merge(source[i]);
        }

        public static string NameAt(PivotRange pivot, int index)
        {
            if (index < pivot.DataFields.Count)
                return index < pivot.DataNames.Count ? pivot.DataNames[index] : "Valor";
            return pivot.CalculatedFields[index - pivot.DataFields.Count].Name;
        }

        /// <summary>Suma los campos calculados del registro en las posiciones finales.</summary>
        public static void AccumulateCalculated(PivotRange pivot, List<CellValue> record, double[] sums)
        {
            if (pivot.CalculatedFields.Count == 0) return;
            for (int j = 0; j < pivot.CalculatedFields.Count; j++)
            {
                int index = pivot.DataFields.Count + j;
                if (index >= sums.Length) break;
                PivotCalculated field = pivot.CalculatedFields[j];
                if (field == null || string.IsNullOrEmpty(field.Formula)) continue;
                double value;
                if (TryEvaluate(field.Formula, pivot, record, out value)) sums[index] += value;
            }
        }

        public static void AccumulateCalculated(PivotRange pivot, List<CellValue> record, PivotAccumulator[] sums)
        {
            if (pivot.CalculatedFields.Count == 0) return;
            for (int j = 0; j < pivot.CalculatedFields.Count; j++)
            {
                int index = pivot.DataFields.Count + j;
                if (index >= sums.Length) break;
                PivotCalculated field = pivot.CalculatedFields[j];
                if (field == null || string.IsNullOrEmpty(field.Formula)) continue;
                double value;
                if (TryEvaluate(field.Formula, pivot, record, out value)) sums[index].Add(value);
            }
        }

        public static bool TryEvaluate(string formula, PivotRange pivot, List<CellValue> record, out double result)
        {
            result = 0;
            if (string.IsNullOrEmpty(formula)) return false;
            Parser parser = new Parser(formula, pivot, record);
            try
            {
                double value = parser.ParseExpression();
                parser.SkipSpaces();
                if (!parser.AtEnd) return false;
                if (double.IsNaN(value) || double.IsInfinity(value)) return false;
                result = value;
                return true;
            }
            catch (FormatException) { return false; }
            catch (InvalidOperationException) { return false; }
        }

        private sealed class Parser
        {
            private readonly string _text;
            private readonly PivotRange _pivot;
            private readonly List<CellValue> _record;
            private int _pos;
            private int _depth;

            public Parser(string text, PivotRange pivot, List<CellValue> record)
            {
                _text = text;
                _pivot = pivot;
                _record = record;
            }

            public bool AtEnd { get { return _pos >= _text.Length; } }

            public void SkipSpaces()
            {
                while (_pos < _text.Length && char.IsWhiteSpace(_text[_pos])) _pos++;
            }

            public double ParseExpression()
            {
                if (++_depth > 200) { _depth--; throw new FormatException("expresión demasiado profunda"); }
                try
                {
                double value = ParseTerm();
                while (true)
                {
                    SkipSpaces();
                    if (_pos >= _text.Length) return value;
                    char op = _text[_pos];
                    if (op != '+' && op != '-') return value;
                    _pos++;
                    double right = ParseTerm();
                    value = op == '+' ? value + right : value - right;
                }
                }
                finally { _depth--; }
            }

            private double ParseTerm()
            {
                double value = ParseFactor();
                while (true)
                {
                    SkipSpaces();
                    if (_pos >= _text.Length) return value;
                    char op = _text[_pos];
                    if (op != '*' && op != '/') return value;
                    _pos++;
                    double right = ParseFactor();
                    if (op == '/' && right == 0) throw new InvalidOperationException("división por cero");
                    value = op == '*' ? value * right : value / right;
                }
            }

            private double ParseFactor()
            {
                if (++_depth > 200) { _depth--; throw new FormatException("expresión demasiado profunda"); }
                try
                {
                double value = ParseUnary();
                SkipSpaces();
                if (_pos < _text.Length && _text[_pos] == '^')
                {
                    _pos++;
                    double exponent = ParseFactor();
                    value = Math.Pow(value, exponent);
                }
                return value;
                }
                finally { _depth--; }
            }

            private double ParseUnary()
            {
                if (++_depth > 200) { _depth--; throw new FormatException("expresión demasiado profunda"); }
                try
                {
                SkipSpaces();
                if (_pos < _text.Length && (_text[_pos] == '+' || _text[_pos] == '-'))
                {
                    char sign = _text[_pos];
                    _pos++;
                    double value = ParseUnary();
                    return sign == '-' ? -value : value;
                }
                return ParsePrimary();
                }
                finally { _depth--; }
            }

            private double ParsePrimary()
            {
                SkipSpaces();
                if (_pos >= _text.Length) throw new FormatException("falta un valor");
                if (_text[_pos] == '(')
                {
                    _pos++;
                    double value = ParseExpression();
                    SkipSpaces();
                    if (_pos >= _text.Length || _text[_pos] != ')') throw new FormatException("falta cerrar paréntesis");
                    _pos++;
                    return value;
                }
                if (_text[_pos] == '[')
                {
                    int end = _text.IndexOf(']', _pos);
                    if (end < 0) throw new FormatException("falta cerrar corchete");
                    string name = _text.Substring(_pos + 1, end - _pos - 1);
                    _pos = end + 1;
                    return FieldValue(name);
                }
                if (char.IsDigit(_text[_pos]) || _text[_pos] == '.' || _text[_pos] == ',')
                    return Number();
                if (char.IsLetter(_text[_pos]) || _text[_pos] == '_')
                {
                    int start = _pos;
                    while (_pos < _text.Length &&
                           (char.IsLetterOrDigit(_text[_pos]) || _text[_pos] == '_' || _text[_pos] == '.'))
                        _pos++;
                    string name = _text.Substring(start, _pos - start);
                    SkipSpaces();
                    // "Mes 1" no: solo nombres de campo completos
                    return FieldValue(name);
                }
                throw new FormatException("carácter inesperado");
            }

            private double Number()
            {
                int start = _pos;
                while (_pos < _text.Length && (char.IsDigit(_text[_pos]) || _text[_pos] == '.' ||
                       _text[_pos] == ',' || _text[_pos] == 'e' || _text[_pos] == 'E' ||
                       ((_text[_pos] == '+' || _text[_pos] == '-') && _pos > start &&
                        (_text[_pos - 1] == 'e' || _text[_pos - 1] == 'E'))))
                    _pos++;
                string text = _text.Substring(start, _pos - start);
                double value;
                if (double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out value)) return value;
                if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value)) return value;
                throw new FormatException("número no válido");
            }

            private double FieldValue(string name)
            {
                for (int i = 0; i < _pivot.Cache.FieldNames.Count && i < _record.Count; i++)
                {
                    string field = _pivot.Cache.FieldNames[i];
                    if (!string.Equals(field, name, StringComparison.CurrentCultureIgnoreCase)) continue;
                    CellValue value = _record[i];
                    if (value.Kind == ValueKind.Number) return value.Number;
                    double number;
                    if (value.Kind == ValueKind.Text &&
                        (double.TryParse(value.Text, NumberStyles.Float, CultureInfo.CurrentCulture, out number) ||
                         double.TryParse(value.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out number)))
                        return number;
                    return 0;
                }
                throw new FormatException("campo desconocido");
            }
        }
    }
}

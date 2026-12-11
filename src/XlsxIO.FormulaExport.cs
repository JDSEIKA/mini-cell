using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace MiniCell
{
    internal static class FormulaExport
    {
        private static readonly HashSet<string> Modern = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "FILTER","SORT","SORTBY","UNIQUE","SEQUENCE","RANDARRAY","XLOOKUP","XMATCH","LET","LAMBDA",
            "IFS","SWITCH","TEXTJOIN","CONCAT","MAXIFS","MINIFS","IFNA","DAYS","NUMBERVALUE",
            "UNICHAR","UNICODE","TEXTBEFORE","TEXTAFTER","TEXTSPLIT","VSTACK","HSTACK","TOCOL","TOROW",
            "WRAPROWS","WRAPCOLS","TAKE","DROP","CHOOSEROWS","CHOOSECOLS","EXPAND","BYROW","BYCOL",
            "MAP","REDUCE","SCAN","MAKEARRAY","ISOMITTED","ARRAYTOTEXT","VALUETOTEXT","PERCENTOF",
            "TRIMRANGE","REGEXTEST","REGEXEXTRACT","REGEXREPLACE",
            "NORM.DIST","NORM.INV","NORM.S.DIST","NORM.S.INV","T.DIST","T.DIST.2T","T.DIST.RT","T.INV","T.INV.2T",
            "CHISQ.DIST","CHISQ.DIST.RT","CHISQ.INV","CHISQ.INV.RT","CHISQ.TEST","F.DIST","F.DIST.RT","F.INV",
            "F.INV.RT","F.TEST","BETA.DIST","BETA.INV","GAMMA.DIST","GAMMA.INV","BINOM.DIST","BINOM.INV",
            "POISSON.DIST","EXPON.DIST","WEIBULL.DIST","COVARIANCE.P","COVARIANCE.S","STDEV.S","STDEV.P",
            "VAR.S","VAR.P","MODE.SNGL","MODE.MULT","RANK.EQ","RANK.AVG","PERCENTILE.INC","PERCENTILE.EXC",
            "QUARTILE.INC","QUARTILE.EXC","PERCENTRANK.INC","PERCENTRANK.EXC","CEILING.MATH","FLOOR.MATH",
            "CEILING.PRECISE","FLOOR.PRECISE","ISO.CEILING","FORECAST.LINEAR","TRIMMEAN","ERF.PRECISE","GAMMALN.PRECISE"
        };

        public static string ToExcel(string formula)
        {
            if (string.IsNullOrEmpty(formula)) return "";
            string f = formula;
            if (f.StartsWith("=", StringComparison.Ordinal)) f = f.Substring(1);
            try
            {
                FormulaLexer lexer = new FormulaLexer(f);
                List<Token> tokens = lexer.Tokenize();
                StringBuilder sb = new StringBuilder();
                for (int i = 0; i < tokens.Count; i++)
                {
                    Token t = tokens[i];
                    if (t.Kind == TokenKind.End) break;
                    if (t.Kind == TokenKind.Ident)
                    {
                        bool isFunction = i + 1 < tokens.Count && tokens[i + 1].Kind == TokenKind.LParen;
                        if (isFunction)
                        {
                            string canonical = Builtins.Canonical(t.Text);
                            string name = canonical ?? t.Text;
                            if (Modern.Contains(name)) sb.Append("_xlfn.");
                            sb.Append(name);
                        }
                        else
                        {
                            string u = t.Text.ToUpperInvariant();
                            if (u == "VERDADERO") sb.Append("TRUE");
                            else if (u == "FALSO") sb.Append("FALSE");
                            else sb.Append(t.Text);
                        }
                    }
                    else if (t.Kind == TokenKind.Comma) sb.Append(',');
                    else if (t.Kind == TokenKind.Text) sb.Append('"').Append((t.Text ?? "").Replace("\"", "\"\"")).Append('"');
                    else if (t.Kind == TokenKind.QuotedSheet) sb.Append('\'').Append((t.Text ?? "").Replace("'", "''")).Append('\'');
                    else if (t.Kind == TokenKind.ErrorValue) sb.Append(ToEnglishError(t.Text));
                    else if (t.Kind == TokenKind.Array) sb.Append('{').Append(t.Text ?? "").Append('}');
                    else if (t.Kind == TokenKind.Number) sb.Append(t.Text);
                    else sb.Append(t.Text);
                }
                return sb.ToString();
            }
            catch
            {
                return f;
            }
        }

        private static string ToEnglishError(string e)
        {
            if (e == Errors.Div0) return "#DIV/0!";
            if (e == Errors.Value) return "#VALUE!";
            if (e == Errors.Name) return "#NAME?";
            if (e == Errors.Ref) return "#REF!";
            if (e == Errors.NA) return "#N/A";
            if (e == Errors.Num) return "#NUM!";
            return "#VALUE!";
        }
    }
}
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace MiniCell
{
    internal static class Builtins
    {
        private static readonly Random Rng = new Random(Environment.TickCount);
        private static readonly object RngLock = new object();

        internal static double NextRandomDouble()
        {
            lock (RngLock) return Rng.NextDouble();
        }
        private static readonly Dictionary<string, string> DisplayNames =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, string> Aliases = BuildAliases();



        /// <summary>Catalogo de funciones con su nombre en espanol, para la ayuda.</summary>
        internal static List<string> CatalogLines()
        {
            List<string> lines = new List<string>();
            foreach (KeyValuePair<string, string> pair in DisplayNames)
            {
                string line = pair.Key;
                if (!string.Equals(pair.Value, pair.Key, StringComparison.Ordinal))
                    line += "   (" + pair.Value + ")";
                lines.Add(line);
            }
            lines.Sort(StringComparer.Ordinal);
            return lines;
        }

        private static void AddAlias(Dictionary<string, string> d, string canonical, params string[] aliases)
        {
            d[canonical] = canonical;
            foreach (string a in aliases) d[a] = canonical;
            DisplayNames[canonical] = aliases.Length > 0 ? aliases[0] : canonical;
        }

        public static string DisplayFormula(string formula)
        {
            if (string.IsNullOrEmpty(formula)) return formula;
            StringBuilder sb = new StringBuilder(formula.Length + 8);
            int i = 0;
            while (i < formula.Length)
            {
                char ch = formula[i];
                if (ch == '"')
                {
                    int j = i + 1;
                    while (j < formula.Length)
                    {
                        if (formula[j] == '"')
                        {
                            if (j + 1 < formula.Length && formula[j + 1] == '"') { j += 2; continue; }
                            j++;
                            break;
                        }
                        j++;
                    }
                    int end = Math.Min(j, formula.Length);
                    sb.Append(formula.Substring(i, end - i));
                    i = end;
                    continue;
                }
                if (ch == '\'')
                {
                    int j = i + 1;
                    while (j < formula.Length)
                    {
                        if (formula[j] == '\'')
                        {
                            if (j + 1 < formula.Length && formula[j + 1] == '\'') { j += 2; continue; }
                            j++;
                            break;
                        }
                        j++;
                    }
                    int end = Math.Min(j, formula.Length);
                    sb.Append(formula.Substring(i, end - i));
                    i = end;
                    continue;
                }
                if (ch == '[')
                {
                    int depth = 0;
                    int j = i;
                    while (j < formula.Length)
                    {
                        if (formula[j] == '[') depth++;
                        else if (formula[j] == ']')
                        {
                            depth--;
                            if (depth == 0) { j++; break; }
                        }
                        j++;
                    }
                    sb.Append(formula.Substring(i, j - i));
                    i = j;
                    continue;
                }
                if (char.IsLetter(ch) || ch == '_')
                {
                    int start = i;
                    i++;
                    while (i < formula.Length && (char.IsLetterOrDigit(formula[i]) || formula[i] == '_' || formula[i] == '.'))
                        i++;
                    string token = formula.Substring(start, i - start);
                    if (token.StartsWith("_XLFN.", StringComparison.OrdinalIgnoreCase))
                        token = token.Substring(6);
                    else if (token.StartsWith("_XLWS.", StringComparison.OrdinalIgnoreCase))
                        token = token.Substring(6);
                    int k = i;
                    while (k < formula.Length && formula[k] == ' ') k++;
                    if (k < formula.Length && formula[k] == '(')
                    {
                        string display;
                        if (DisplayNames.TryGetValue(token, out display)) sb.Append(display);
                        else sb.Append(token);
                    }
                    else sb.Append(token);
                    continue;
                }
                if (ch == ',') sb.Append(';');
                else sb.Append(ch);
                i++;
            }
            return sb.ToString();
        }

        private static Dictionary<string, string> BuildAliases()
        {
            Dictionary<string, string> d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            AddAlias(d, "SUM", "SUMA");
            AddAlias(d, "AVERAGE", "PROMEDIO", "MEDIA");
            AddAlias(d, "MIN");
            AddAlias(d, "MAX");
            AddAlias(d, "COUNT", "CONTAR");
            AddAlias(d, "COUNTA", "CONTARA");
            AddAlias(d, "COUNTBLANK", "CONTAR.BLANCO");
                AddAlias(d, "STDEV", "DESVEST", "DESVEST.M", "DESVEST.MUESTRAL", "STDEV.S");
            AddAlias(d, "STDEVP", "DESVESTP", "DESVEST.P", "DESVEST.POBLACIONAL", "STDEV.P");
            AddAlias(d, "VAR", "VAR.M", "VAR.MUESTRAL", "VAR.S");
            AddAlias(d, "VARP", "VAR.P", "VAR.POBLACIONAL");
            AddAlias(d, "ROUND", "REDONDEAR");
            AddAlias(d, "ROUNDUP", "REDONDEAR.MAS", "REDONDEAR.ARRIBA");
            AddAlias(d, "ROUNDDOWN", "REDONDEAR.MENOS", "REDONDEAR.ABAJO");
            AddAlias(d, "FIXED", "FIJO");
            AddAlias(d, "COMBINA", "COMBINATIVA");
            AddAlias(d, "PERMUTATIONA", "PERMUTACIONA");
            AddAlias(d, "MULTINOMIAL", "MULTINOMIAL");
            AddAlias(d, "SQRTPI", "RAIZ.PI");
            AddAlias(d, "SERIESSUM", "SUMA.SERIES");
            AddAlias(d, "SUMX2MY2", "SUMA.X2.MENOS.Y2");
            AddAlias(d, "SUMX2PY2", "SUMA.X2.MAS.Y2");
            AddAlias(d, "SUMXMY2", "SUMA.XMENOSY2");
            AddAlias(d, "CEILING.PRECISE", "MULTIPLO.SUPERIOR.EXACTO");
            AddAlias(d, "FLOOR.PRECISE", "MULTIPLO.INFERIOR.EXACTO");
            AddAlias(d, "ISO.CEILING", "MULTIPLO.SUPERIOR.ISO");
            AddAlias(d, "BASE", "BASE");
            AddAlias(d, "DECIMAL", "DECIMAL");
            AddAlias(d, "UNICHAR", "UNICAR");
            AddAlias(d, "UNICODE", "UNICODE");
            AddAlias(d, "LEFTB", "IZQUIERDA.B");
            AddAlias(d, "MIDB", "EXTRAE.B");
            AddAlias(d, "RIGHTB", "DERECHA.B");
            AddAlias(d, "FINDB", "ENCONTRAR.B");
            AddAlias(d, "SEARCHB", "HALLAR.B");
            AddAlias(d, "REPLACEB", "REEMPLAZAR.B");
            AddAlias(d, "LENB", "LARGO.B");
            AddAlias(d, "CHISQ.TEST", "PRUEBA.CHICUADRADO");
            AddAlias(d, "GAMMALN.PRECISE", "GAMMA.LN.PRECISA");
            AddAlias(d, "FISHER", "FISHER");
            AddAlias(d, "FISHERINV", "FISHERINV");
            AddAlias(d, "PERCENTILE.EXC", "PERCENTIL.EXC");
            AddAlias(d, "QUARTILE.EXC", "CUARTIL.EXC");
            AddAlias(d, "PERCENTRANK.EXC", "RANGO.PERCENTIL.EXC");
            AddAlias(d, "MODE.MULT", "MODA.MULT");
            AddAlias(d, "MODE.SNGL", "MODA.UNICA");
            AddAlias(d, "SORTBY", "ORDENAR.POR");
            AddAlias(d, "AREAS", "AREAS");
            AddAlias(d, "BESSELJ", "BESSELJ");
            AddAlias(d, "BESSELI", "BESSELI");
            AddAlias(d, "BESSELK", "BESSELK");
            AddAlias(d, "BESSELY", "BESSELY");
            AddAlias(d, "ERF", "FUNC.ERROR");
            AddAlias(d, "ERF.PRECISE", "FUNC.ERROR.PRECISA");
            AddAlias(d, "ERFC", "FUNC.ERROR.COMP");
            AddAlias(d, "ERFC.PRECISE", "FUNC.ERROR.COMP.PRECISA");
            AddAlias(d, "DELTA", "DELTA");
        AddAlias(d, "FACTDOUBLE", "FACT.DOBLE");
        AddAlias(d, "MUNIT", "M.UNITARIA");
        AddAlias(d, "GAUSS", "GAUSS");
        AddAlias(d, "BIN2HEX", "BIN.A.HEX");
        AddAlias(d, "BIN2OCT", "BIN.A.OCT");
        AddAlias(d, "ASC", "ASC");
        AddAlias(d, "ISFORMULA", "ESFORMULA");
        AddAlias(d, "PERCENTRANK", "RANGO.PERCENTIL");
        AddAlias(d, "VARA", "VARA");
        AddAlias(d, "ISNONTEXT", "NOESTEXTO");
            AddAlias(d, "GESTEP", "MAYOR.O.IGUAL");
            AddAlias(d, "LOGEST", "EST.LOG");
            AddAlias(d, "SKEW.P", "COEF.ASIMETRIA.P");
            AddAlias(d, "TRIMMEAN", "MEDIA.RECORTADA");
            AddAlias(d, "STANDARDIZE", "TIPIFICAR");
            AddAlias(d, "PEARSON", "PEARSON");
            AddAlias(d, "FORECAST.ETS", "PRONOSTICO.ETS");
            AddAlias(d, "FORECAST.ETS.CONFINT", "PRONOSTICO.ETS.INTERVALO");
            AddAlias(d, "FORECAST.ETS.SEASONALITY", "PRONOSTICO.ETS.ESTACIONALIDAD");
            AddAlias(d, "FORECAST.ETS.STAT", "PRONOSTICO.ETS.ESTADISTICA");
            AddAlias(d, "ACCRINT", "INTERES.ACUM");
            AddAlias(d, "ACCRINTM", "INTERES.ACUM.VENC");
            AddAlias(d, "COUPPCD", "CUPON.ANT");
            AddAlias(d, "COUPNCD", "CUPON.SIG");
            AddAlias(d, "COUPNUM", "NUM.CUPONES");
            AddAlias(d, "COUPDAYS", "DIAS.CUPON");
            AddAlias(d, "COUPDAYBS", "DIAS.CUPON.ANT");
            AddAlias(d, "COUPDAYSNC", "DIAS.CUPON.SIG");
            AddAlias(d, "TBILLEQ", "LETRA.REND.EQ");
            AddAlias(d, "MIRR", "TIR.M");
            AddAlias(d, "PDURATION", "DURACION.P");
            AddAlias(d, "RRI", "TASA.REND");
            AddAlias(d, "MROUND", "REDONDEAR.MULTIPLO");
            AddAlias(d, "COMBIN", "COMBINAT");
            AddAlias(d, "EVEN", "REDONDEAR.PAR");
            AddAlias(d, "ODD", "REDONDEAR.IMPAR");
            AddAlias(d, "INT", "ENTERO");
            AddAlias(d, "TRUNC", "TRUNCAR");
            AddAlias(d, "ABS");
            AddAlias(d, "MOD", "RESIDUO");
            AddAlias(d, "SQRT", "RAIZ");
            AddAlias(d, "POWER", "POTENCIA");
            AddAlias(d, "EXP");
            AddAlias(d, "LN");
            AddAlias(d, "LOG");
            AddAlias(d, "LOG10");
            AddAlias(d, "PI");
            AddAlias(d, "RAND", "ALEATORIO");
            AddAlias(d, "RANDBETWEEN", "ALEATORIO.ENTRE");
            AddAlias(d, "SIGN", "SIGNO");
            AddAlias(d, "CEILING", "MULTIPLO.SUPERIOR");
            AddAlias(d, "FLOOR", "MULTIPLO.INFERIOR");
            AddAlias(d, "SUMIF", "SUMAR.SI");
            AddAlias(d, "COUNTIF", "CONTAR.SI");
            AddAlias(d, "AVERAGEIF", "PROMEDIO.SI");
            AddAlias(d, "SUMIFS", "SUMAR.SI.CONJUNTO");
            AddAlias(d, "COUNTIFS", "CONTAR.SI.CONJUNTO");
            AddAlias(d, "AVERAGEIFS", "PROMEDIO.SI.CONJUNTO");
            AddAlias(d, "MAXIFS", "MAX.SI.CONJUNTO");
            AddAlias(d, "MINIFS", "MIN.SI.CONJUNTO");
            AddAlias(d, "SUBTOTAL", "SUBTOTALES");
            AddAlias(d, "AGGREGATE", "AGREGAR");
            AddAlias(d, "SUMPRODUCT", "SUMAPRODUCTO");
            AddAlias(d, "IF", "SI");
            AddAlias(d, "IFS", "SI.CONJUNTO");
            AddAlias(d, "SWITCH", "CAMBIAR");
            AddAlias(d, "AND", "Y");
            AddAlias(d, "OR", "O");
            AddAlias(d, "XOR", "XO");
            AddAlias(d, "NOT", "NO");
            AddAlias(d, "IFERROR", "SI.ERROR");
            AddAlias(d, "IFNA", "SI.ND");
            AddAlias(d, "TRUE", "VERDADERO");
            AddAlias(d, "FALSE", "FALSO");
            AddAlias(d, "ISBLANK", "ESBLANCO");
            AddAlias(d, "ISNUMBER", "ESNUMERO");
            AddAlias(d, "ISTEXT", "ESTEXTO");
            AddAlias(d, "ISERROR", "ESERROR");
            AddAlias(d, "ISNA", "ESNOD");
            AddAlias(d, "ISERR", "ESERR");
            AddAlias(d, "ISEVEN", "ES.PAR");
            AddAlias(d, "ISODD", "ES.IMPAR");
            AddAlias(d, "NA", "NOD");
            AddAlias(d, "CONCATENATE", "CONCATENAR");
            AddAlias(d, "CONCAT");
            AddAlias(d, "TEXTJOIN", "UNIRTEXTO");
            AddAlias(d, "TEXTBEFORE", "TEXTOANTES");
            AddAlias(d, "TEXTAFTER", "TEXTODESPUES");
            AddAlias(d, "LEN", "LARGO");
            AddAlias(d, "LEFT", "IZQUIERDA");
            AddAlias(d, "RIGHT", "DERECHA");
            AddAlias(d, "MID", "EXTRAE");
            AddAlias(d, "UPPER", "MAYUSC", "MAYUSCULAS");
            AddAlias(d, "LOWER", "MINUSC", "MINUSCULAS");
            AddAlias(d, "TRIM", "ESPACIOS");
            AddAlias(d, "PROPER", "NOMPROPIO");
            AddAlias(d, "TEXT", "TEXTO");
            AddAlias(d, "FORMULATEXT", "FORMULATEXTO");
            AddAlias(d, "VALUE", "VALOR");
            AddAlias(d, "REPT", "REPETIR");
            AddAlias(d, "SUBSTITUTE", "SUSTITUIR");
            AddAlias(d, "REPLACE", "REEMPLAZAR");
            AddAlias(d, "CLEAN", "LIMPIAR");
            AddAlias(d, "FACT");
            AddAlias(d, "ISOWEEKNUM", "NUM.DE.SEMANA.ISO");
            AddAlias(d, "FIND", "ENCONTRAR");
            AddAlias(d, "SEARCH", "HALLAR");
            AddAlias(d, "EXACT", "IGUAL");
            AddAlias(d, "CHAR", "CARACTER");
            AddAlias(d, "CODE", "CODIGO");
            AddAlias(d, "TODAY", "HOY");
            AddAlias(d, "NOW", "AHORA");
            AddAlias(d, "DATE", "FECHA");
            AddAlias(d, "TIME", "NSHORA");
            AddAlias(d, "TIMEVALUE", "HORA.NUMERO");
            AddAlias(d, "DAYS", "DIAS");
            AddAlias(d, "DATEDIF", "SIFECHA");
            AddAlias(d, "NETWORKDAYS", "DIAS.LAB");
            AddAlias(d, "NETWORKDAYS.INTL", "DIAS.LAB.INTL");
            AddAlias(d, "WORKDAY.INTL", "DIA.LAB.INTL");
            AddAlias(d, "WORKDAY", "DIA.LAB");
            AddAlias(d, "YEARFRAC", "FRAC.AÑO", "FRAC.ANO");
                AddAlias(d, "RANK.EQ", "JERARQUIA.EQ");
            AddAlias(d, "RANK.AVG", "JERARQUIA.MEDIA");
            AddAlias(d, "KURT", "CURTOSIS");
            AddAlias(d, "PERCENTILE", "PERCENTIL");
            AddAlias(d, "PERCENTILE.INC", "PERCENTIL.INC");
            AddAlias(d, "QUARTILE", "CUARTIL");
            AddAlias(d, "QUARTILE.INC", "CUARTIL.INC");
            AddAlias(d, "CEILING.MATH", "MULTIPLO.SUPERIOR.MAT");
            AddAlias(d, "FLOOR.MATH", "MULTIPLO.INFERIOR.MAT");
            AddAlias(d, "YEAR", "A\u00D1O", "ANO");
            AddAlias(d, "MONTH", "MES");
            AddAlias(d, "DAY", "DIA");
            AddAlias(d, "HOUR", "HORA");
            AddAlias(d, "MINUTE", "MINUTO");
            AddAlias(d, "SECOND", "SEGUNDO");
            AddAlias(d, "WEEKDAY", "DIASEM");
            AddAlias(d, "DATEVALUE", "FECHANUMERO");
            AddAlias(d, "EDATE", "FECHA.MES");
            AddAlias(d, "EOMONTH", "FIN.MES");
            AddAlias(d, "VLOOKUP", "BUSCARV");
            AddAlias(d, "HLOOKUP", "BUSCARH");
            AddAlias(d, "XLOOKUP", "BUSCARX");
            AddAlias(d, "XMATCH", "COINCIDIRX");
            AddAlias(d, "INDEX", "INDICE");
            AddAlias(d, "MATCH", "COINCIDIR");
                    AddAlias(d, "LOOKUP", "BUSCAR");
            AddAlias(d, "TRANSPOSE", "TRANSPONER");
            AddAlias(d, "PMT", "PAGO");
            AddAlias(d, "PV", "VA");
            AddAlias(d, "FV", "VF");
            AddAlias(d, "NPV", "VNA");
            AddAlias(d, "IRR", "TIR");
            AddAlias(d, "INDIRECT", "INDIRECTO");
            AddAlias(d, "OFFSET", "DESREF");
            AddAlias(d, "HYPERLINK", "HIPERVINCULO");
            AddAlias(d, "MODE", "MODA");
            AddAlias(d, "WEEKNUM", "NUM.DE.SEMANA");
            AddAlias(d, "RATE", "TASA");
        AddAlias(d, "NPER", "NPER");
        AddAlias(d, "IPMT", "PAGOINT");
        AddAlias(d, "PPMT", "PAGOPRIN");
        AddAlias(d, "CUMIPMT", "PAGOINT.ACUM");
        AddAlias(d, "CUMPRINC", "PAGOPRIN.ACUM");
        AddAlias(d, "ISPMT", "ISPMT");
        AddAlias(d, "FVSCHEDULE", "VF.PLAN");
        AddAlias(d, "XNPV", "VNA.NO.PER");
        AddAlias(d, "XIRR", "TIR.NO.PER");
        AddAlias(d, "SLN", "SLN");
        AddAlias(d, "SYD", "SYD");
        AddAlias(d, "DB", "DB");
        AddAlias(d, "DDB", "DDB");
        AddAlias(d, "VDB", "VDB");
        AddAlias(d, "EFFECT", "TASA.EFECTIVA");
        AddAlias(d, "NOMINAL", "TASA.NOMINAL");
        AddAlias(d, "DOLLARDE", "MONEDA.DEC");
        AddAlias(d, "DOLLARFR", "MONEDA.FRAC");
        AddAlias(d, "TBILLPRICE", "LETRA.PRECIO");
        AddAlias(d, "TBILLYIELD", "LETRA.REND");
        AddAlias(d, "RECEIVED", "RECIBIDO");
        AddAlias(d, "PRICEDISC", "PRECIO.DESC");
        AddAlias(d, "YIELDDISC", "RENDTO.DESC");
        AddAlias(d, "MEDIAN", "MEDIANA");
        AddAlias(d, "LARGE", "K.ESIMO.MAYOR");
        AddAlias(d, "SMALL", "K.ESIMO.MENOR");
        AddAlias(d, "RANK", "JERARQUIA");
        AddAlias(d, "LAMBDA", "LAMBDA");
        AddAlias(d, "MAP", "MAP");
        AddAlias(d, "REDUCE", "REDUCIR");
        AddAlias(d, "SCAN", "EXAMINAR");
        AddAlias(d, "MAKEARRAY", "MATRIZ.HACER");
        AddAlias(d, "RANDARRAY", "MATRIZ.ALEATORIA");
        AddAlias(d, "TOROW", "A.FILA");
        AddAlias(d, "TOCOL", "A.COL");
        AddAlias(d, "WRAPROWS", "AJUSTAR.FILAS");
        AddAlias(d, "WRAPCOLS", "AJUSTAR.COLUMNAS");
        AddAlias(d, "CHOOSEROWS", "ELEGIR.FILAS");
        AddAlias(d, "CHOOSECOLS", "ELEGIR.COLUMNAS");
        AddAlias(d, "EXPAND", "EXPANDIR");
        AddAlias(d, "ISOMITTED", "ES.OMITIDO");
        AddAlias(d, "PRODUCT", "PRODUCTO");
        AddAlias(d, "GCD", "M.C.D");
        AddAlias(d, "LCM", "M.C.M");
        AddAlias(d, "QUOTIENT", "COCIENTE");
        AddAlias(d, "PERMUT", "PERMUTACIONES");
        AddAlias(d, "ISLOGICAL", "ESLOGICO");
        AddAlias(d, "ISREF", "ESREF");
        AddAlias(d, "TYPE", "TIPO");
        AddAlias(d, "N", "N");
        AddAlias(d, "ERROR.TYPE", "TIPO.DE.ERROR");
        AddAlias(d, "ADDRESS", "DIRECCION");
        AddAlias(d, "TEXTSPLIT", "DIVIDIRTEXTO");
        AddAlias(d, "NUMBERVALUE", "VALOR.NUMERO");
        AddAlias(d, "DSUM", "BDSUMA");
        AddAlias(d, "DAVERAGE", "BDPROMEDIO");
        AddAlias(d, "DCOUNT", "BDCONTAR");
        AddAlias(d, "DCOUNTA", "BDCONTAR.A");
        AddAlias(d, "DGET", "BDEXTRAER");
        AddAlias(d, "DMAX", "BDMAX");
        AddAlias(d, "DMIN", "BDMIN");
        AddAlias(d, "DPRODUCT", "BDPRODUCTO");
        AddAlias(d, "DSTDEV", "BDDESVEST");
        AddAlias(d, "DVAR", "BDVAR");
        AddAlias(d, "CONVERT", "CONVERTIR");
        AddAlias(d, "DEC2BIN", "DEC.A.BIN");
        AddAlias(d, "BIN2DEC", "BIN.A.DEC");
        AddAlias(d, "DEC2HEX", "DEC.A.HEX");
        AddAlias(d, "HEX2DEC", "HEX.A.DEC");
        AddAlias(d, "DEC2OCT", "DEC.A.OCT");
        AddAlias(d, "HEX2OCT", "HEX.A.OCT");
        AddAlias(d, "OCT2HEX", "OCT.A.HEX");
        AddAlias(d, "OCT2DEC", "OCT.A.DEC");
        AddAlias(d, "CELL", "CELDA");
        AddAlias(d, "INFO", "INFO");
        AddAlias(d, "LINEST", "ESTIMACION.LINEAL");
        AddAlias(d, "BYROW", "PORFILA");
        AddAlias(d, "BYCOL", "PORCOLUMNA");
        AddAlias(d, "PRICE", "PRECIO");
        AddAlias(d, "YIELD", "RENDTO");
        AddAlias(d, "DURATION", "DURACION");
        AddAlias(d, "DSTDEVP", "BDDESVESTP");
        AddAlias(d, "DVARP", "BDVARP");
        AddAlias(d, "MDURATION", "MDURACION");
        AddAlias(d, "DISC", "TASA.DESC");
        AddAlias(d, "INTRATE", "TASA.INT");
        AddAlias(d, "FORECAST.LINEAR", "PRONOSTICO.LINEAL");
        AddAlias(d, "VALUETOTEXT", "VALORATEXTO");
        AddAlias(d, "ARRAYTOTEXT", "MATRIZATEXTO");
        AddAlias(d, "REGEXTEST", "PRUEBA.REGEX");
        AddAlias(d, "REGEXEXTRACT", "EXTRAER.REGEX");
        AddAlias(d, "REGEXREPLACE", "REEMPLAZAR.REGEX");
        AddAlias(d, "TREND", "TENDENCIA");
        AddAlias(d, "GROWTH", "CRECIMIENTO");
        AddAlias(d, "TRIMRANGE", "RECORTAR.RANGO");
        AddAlias(d, "PERCENTOF", "PORCENTAJE.DE");
        AddAlias(d, "MMULT", "MMULT");
        AddAlias(d, "MDETERM", "MDETERM");
        AddAlias(d, "MINVERSE", "MINVERSA");
        AddAlias(d, "T", "T");
        AddAlias(d, "AVERAGEA", "PROMEDIOA");
        AddAlias(d, "MAXA", "MAXA");
        AddAlias(d, "MINA", "MINA");
        AddAlias(d, "STDEVA", "DESVESTA");
        AddAlias(d, "BITAND", "BIT.Y");
        AddAlias(d, "BITOR", "BIT.O");
        AddAlias(d, "BITXOR", "BIT.XO");
        AddAlias(d, "BITLSHIFT", "BIT.DESPLIZQDA");
        AddAlias(d, "BITRSHIFT", "BIT.DESPLDER");
        AddAlias(d, "ROMAN", "NUMERO.ROMANO");
        AddAlias(d, "ARABIC", "NUMERO.ARABE");
        AddAlias(d, "DOLLAR", "MONEDA");
        AddAlias(d, "SIN", "SENO");
        AddAlias(d, "COS", "COS");
        AddAlias(d, "TAN", "TAN");
        AddAlias(d, "ASIN", "ASENO");
        AddAlias(d, "ACOS", "ACOS");
        AddAlias(d, "ATAN", "ATAN");
        AddAlias(d, "ATAN2", "ATAN2");
        AddAlias(d, "SINH", "SENOH");
        AddAlias(d, "COSH", "COSH");
        AddAlias(d, "TANH", "TANH");
        AddAlias(d, "ASINH", "ASENOH");
        AddAlias(d, "ACOSH", "ACOSH");
        AddAlias(d, "ATANH", "ATANH");
        AddAlias(d, "COT", "COT");
        AddAlias(d, "SEC", "SEC");
        AddAlias(d, "CSC", "CSC");
        AddAlias(d, "ACOT", "ACOT");
        AddAlias(d, "DEGREES", "GRADOS");
        AddAlias(d, "RADIANS", "RADIANES");
        AddAlias(d, "SHEET", "HOJA");
        AddAlias(d, "SHEETS", "HOJAS");
        AddAlias(d, "COMPLEX", "COMPLEJO");
        AddAlias(d, "IMREAL", "IM.REAL");
        AddAlias(d, "IMAGINARY", "IM.AGINARIO");
        AddAlias(d, "IMABS", "IM.ABS");
        AddAlias(d, "IMARGUMENT", "IM.ANGULO");
        AddAlias(d, "IMCONJUGATE", "IM.CONJUGADA");
        AddAlias(d, "IMSUM", "IM.SUMA");
        AddAlias(d, "IMSUB", "IM.RESTA");
        AddAlias(d, "IMPRODUCT", "IM.PRODUCTO");
        AddAlias(d, "IMDIV", "IM.COCIENTE");
        AddAlias(d, "IMPOWER", "IM.POTENCIA");
        AddAlias(d, "IMSQRT", "IM.RAIZ2");
        AddAlias(d, "IMEXP", "IM.EXP");
        AddAlias(d, "IMLN", "IM.LN");
        AddAlias(d, "IMLOG10", "IM.LOG10");
        AddAlias(d, "IMLOG2", "IM.LOG2");
        AddAlias(d, "IMSIN", "IM.SENO");
        AddAlias(d, "IMCOS", "IM.COS");
        AddAlias(d, "IMTAN", "IM.TAN");
        AddAlias(d, "IMSEC", "IM.SEC");
        AddAlias(d, "IMCSC", "IM.CSC");
        AddAlias(d, "IMCOT", "IM.COT");
        AddAlias(d, "IMSINH", "IM.SENOH");
        AddAlias(d, "IMCOSH", "IM.COSH");
        AddAlias(d, "IMTANH", "IM.TANH");
        AddAlias(d, "IMSECH", "IM.SECH");
        AddAlias(d, "IMCSCH", "IM.CSCH");
        AddAlias(d, "IMCOTH", "IM.COTH");
        AddAlias(d, "IMASIN", "IM.ASENO");
        AddAlias(d, "IMACOS", "IM.ACOS");
        AddAlias(d, "IMATAN", "IM.ATAN");
        AddAlias(d, "IMASINH", "IM.ASENOH");
        AddAlias(d, "IMACOSH", "IM.ACOSH");
        AddAlias(d, "IMATANH", "IM.ATANH");
        AddAlias(d, "SECH", "SECH");
        AddAlias(d, "CSCH", "CSCH");
        AddAlias(d, "COTH", "COTH");
        AddAlias(d, "ASECH", "ASECH");
        AddAlias(d, "ACSCH", "ACSCH");
        AddAlias(d, "ACOTH", "ACOTH");
        AddAlias(d, "NORM.DIST", "DISTR.NORM");
        AddAlias(d, "NORM.DIST", "NORMDIST");
        AddAlias(d, "NORM.INV", "INV.NORM");
        AddAlias(d, "NORM.S.DIST", "DISTR.NORM.ESTAND");
        AddAlias(d, "NORM.S.INV", "INV.NORM.ESTAND");
        AddAlias(d, "LOGNORM.DIST", "DISTR.LOG.NORM");
        AddAlias(d, "LOGNORM.INV", "INV.LOG.NORM");
        AddAlias(d, "T.DIST", "DISTR.T");
        AddAlias(d, "T.DIST.2T", "DISTR.T.2C");
        AddAlias(d, "T.DIST.RT", "DISTR.T.COLA.DER");
        AddAlias(d, "T.INV", "INV.T");
        AddAlias(d, "T.INV.2T", "INV.T.2C");
        AddAlias(d, "CHISQ.DIST", "DISTR.CHICUAD");
        AddAlias(d, "CHISQ.DIST.RT", "DISTR.CHICUAD.CD");
        AddAlias(d, "CHISQ.INV", "INV.CHICUAD");
        AddAlias(d, "CHISQ.INV.RT", "INV.CHICUAD.CD");
        AddAlias(d, "F.DIST", "DISTR.F");
        AddAlias(d, "F.DIST.RT", "DISTR.F.CD");
        AddAlias(d, "F.INV", "INV.F");
        AddAlias(d, "F.INV.RT", "INV.F.CD");
        AddAlias(d, "BETA.DIST", "DISTR.BETA");
        AddAlias(d, "BETA.INV", "INV.BETA");
        AddAlias(d, "GAMMA", "GAMMA");
        AddAlias(d, "GAMMALN", "GAMMA.LN");
        AddAlias(d, "GAMMA.DIST", "DISTR.GAMMA");
        AddAlias(d, "GAMMA.INV", "INV.GAMMA");
        AddAlias(d, "EXPON.DIST", "DISTR.EXP");
        AddAlias(d, "POISSON.DIST", "DISTR.POISSON");
        AddAlias(d, "BINOM.DIST", "DISTR.BINOM");
        AddAlias(d, "BINOM.INV", "INV.BINOM");
        AddAlias(d, "NEGBINOM.DIST", "DISTR.NEGBINOM");
        AddAlias(d, "HYPGEOM.DIST", "DISTR.HIPERGEOM");
        AddAlias(d, "WEIBULL.DIST", "DISTR.WEIBULL");
        AddAlias(d, "CONFIDENCE.NORM", "INTERVALO.CONFIANZA");
        AddAlias(d, "CONFIDENCE.T", "INTERVALO.CONFIANZA.T");
        AddAlias(d, "T.TEST", "PRUEBA.T");
        AddAlias(d, "F.TEST", "PRUEBA.F");
        AddAlias(d, "Z.TEST", "PRUEBA.Z");
        AddAlias(d, "SLOPE", "PENDIENTE");
        AddAlias(d, "INTERCEPT", "INTERSECCION");
        AddAlias(d, "RSQ", "COEFICIENTE.R2");
        AddAlias(d, "STEYX", "ERROR.TIPICO.XY");
        AddAlias(d, "COVARIANCE.S", "COVARIANZA.M");
        AddAlias(d, "COVARIANCE.P", "COVARIANZA.P");
        AddAlias(d, "GEOMEAN", "MEDIA.GEOM");
        AddAlias(d, "HARMEAN", "MEDIA.ARMO");
        AddAlias(d, "AVEDEV", "DESVPROM");
        AddAlias(d, "DEVSQ", "DESVIA2");
        AddAlias(d, "SKEW", "COEFICIENTE.ASIMETRIA");
        AddAlias(d, "KURT", "CURTOSIS");
            AddAlias(d, "DAYS360", "DIAS360");
            AddAlias(d, "FREQUENCY", "FRECUENCIA");
            AddAlias(d, "FORECAST", "PRONOSTICO");
                AddAlias(d, "SUMSQ", "SUMA.CUADRADOS");
            AddAlias(d, "CORREL", "COEF.DE.CORREL");
            AddAlias(d, "CHOOSE", "ELEGIR");
            AddAlias(d, "ROW", "FILA");
            AddAlias(d, "COLUMN", "COLUMNA");
            AddAlias(d, "ROWS", "FILAS");
            AddAlias(d, "COLUMNS", "COLUMNAS");
            AddAlias(d, "FILTER", "FILTRAR");
            AddAlias(d, "SORT", "ORDENAR");
            AddAlias(d, "UNIQUE", "UNICOS", "UNICAS");
            AddAlias(d, "SEQUENCE", "SECUENCIA");
            AddAlias(d, "LET", "LET");
            AddAlias(d, "TAKE", "TOMAR");
            AddAlias(d, "DROP", "DESCARTAR");
            AddAlias(d, "HSTACK", "APILARH");
            AddAlias(d, "VSTACK", "APILARV");
            return d;
        }

        public static string Canonical(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            string n = name.Trim().ToUpperInvariant();
            if (n.StartsWith("_XLFN.", StringComparison.Ordinal)) n = n.Substring(6);
            if (n.StartsWith("_XLWS.", StringComparison.Ordinal)) n = n.Substring(6);
            string c;
            return Aliases.TryGetValue(n, out c) ? c : null;
        }

        internal static CellValue Arg(FunctionNode n, int i, EvalContext ctx)
        {
            if (i < 0 || i >= n.Args.Count) return CellValue.Empty;
            return n.Args[i].Eval(ctx);
        }

        internal static bool WrongArgs(FunctionNode n, int min, int max)
        {
            return n.Args.Count < min || (max >= 0 && n.Args.Count > max);
        }

        private const long MaxRangeCells = 2000000;

        private static RangeRef ClampRange(RangeRef r)
        {
            int r1 = r.Row1, c1 = r.Col1, r2 = r.Row2, c2 = r.Col2;
            long area = (long)(r2 - r1 + 1) * (c2 - c1 + 1);
            if (area > 200000)
            {
                r2 = Math.Min(r2, Math.Max(r1, r.Sheet.UsedMaxRow));
                c2 = Math.Min(c2, Math.Max(c1, r.Sheet.UsedMaxCol));
                area = (long)(r2 - r1 + 1) * (c2 - c1 + 1);
            }
            if (area > MaxRangeCells)
                throw new InvalidOperationException("El rango de la fórmula es demasiado grande.");
            return new RangeRef(r.Sheet, r1, c1, r2, c2);
        }

        internal static IEnumerable<CellValue> RangeValues(RangeRef range, EvalContext ctx)
        {
            RangeRef r = ClampRange(range);
            for (int row = r.Row1; row <= r.Row2; row++)
                for (int col = r.Col1; col <= r.Col2; col++)
                    yield return ctx.GetCell(r.Sheet, row, col);
        }

        internal static bool CollectNumbers(FunctionNode n, EvalContext ctx, bool includeDirectText,
                                           out List<double> numbers, out CellValue error)
        {
            numbers = new List<double>();
            error = CellValue.Empty;
            for (int i = 0; i < n.Args.Count; i++)
            {
                CellValue v = n.Args[i].Eval(ctx);
                if (v.Kind == ValueKind.Range)
                {
                    foreach (CellValue cv in RangeValues(v.Range, ctx))
                    {
                        if (cv.IsError) { error = cv; return false; }
                        if (cv.Kind == ValueKind.Number) numbers.Add(cv.Number);
                    }
                }
                else if (v.Kind == ValueKind.Array && v.Values != null)
                {
                    foreach (CellValue cv in v.Values)
                    {
                        if (cv.IsError) { error = cv; return false; }
                        if (cv.Kind == ValueKind.Number) numbers.Add(cv.Number);
                    }
                }
                else
                {
                    if (v.IsError) { error = v; return false; }
                    if (v.Kind == ValueKind.Number) numbers.Add(v.Number);
                    else if (v.Kind == ValueKind.Bool) numbers.Add(v.Bool ? 1.0 : 0.0);
                    else if (v.Kind == ValueKind.Text && includeDirectText)
                    {
                        double d;
                        if (NumberParser.TryParse(v.Text, out d)) numbers.Add(d);
                    }
                }
            }
            return true;
        }

        internal static bool GetNumber(FunctionNode n, int index, EvalContext ctx, out double value, out CellValue error)
        {
            CellValue v = Arg(n, index, ctx);
            return EvalUtil.TryNumber(v, ctx, out value, out error);
        }

        private static bool GetText(FunctionNode n, int index, EvalContext ctx, out string value, out CellValue error)
        {
            CellValue v = Arg(n, index, ctx);
            value = EvalUtil.ToText(v, ctx, out error);
            return !error.IsError;
        }

        private static bool GetBool(FunctionNode n, int index, EvalContext ctx, out bool value, out CellValue error)
        {
            CellValue v = Arg(n, index, ctx);
            return EvalUtil.TryBool(v, ctx, out value, out error);
        }

        internal static CellValue Invoke(FunctionNode n, EvalContext ctx)
        {
            string name = Canonical(n.Name);
                        if (name == null) return CellValue.FromError(Errors.Name);

            switch (name)
            {
                case "IF": return FnIf(n, ctx);
                case "IFS": return FnIfs(n, ctx);
                case "SWITCH": return FnSwitch(n, ctx);
                case "FILTER": return FnFilter(n, ctx);
                case "SORT": return FnSort(n, ctx);
            case "SORTBY": return DynamicFunctions.FnSortBy(n, ctx);
            case "AREAS": return DynamicFunctions.FnAreas(n, ctx);
            case "BESSELJ": return EngineeringSpecialFunctions.FnBesselJ(n, ctx);
            case "BESSELI": return EngineeringSpecialFunctions.FnBesselI(n, ctx);
            case "BESSELK": return EngineeringSpecialFunctions.FnBesselK(n, ctx);
            case "BESSELY": return EngineeringSpecialFunctions.FnBesselY(n, ctx);
            case "ERF": return EngineeringSpecialFunctions.FnErf(n, ctx);
            case "ERF.PRECISE": return EngineeringSpecialFunctions.FnErf(n, ctx);
            case "ERFC": return EngineeringSpecialFunctions.FnErfc(n, ctx);
            case "ERFC.PRECISE": return EngineeringSpecialFunctions.FnErfc(n, ctx);
            case "DELTA": return EngineeringSpecialFunctions.FnDelta(n, ctx);
            case "FACTDOUBLE": return EngineeringConversions.FnFactDouble(n, ctx);
            case "MUNIT": return EngineeringConversions.FnMunit(n, ctx);
            case "GAUSS": return EngineeringConversions.FnGauss(n, ctx);
            case "BIN2HEX": return EngineeringConversions.FnBin2Hex(n, ctx);
            case "BIN2OCT": return EngineeringConversions.FnBin2Oct(n, ctx);
            case "ASC": return EngineeringConversions.FnAsc(n, ctx);
            case "ISFORMULA": return EngineeringConversions.FnIsFormula(n, ctx);
            case "PERCENTRANK": return EngineeringConversions.FnPercentRank(n, ctx);
            case "VARA": return EngineeringConversions.FnVara(n, ctx);
            case "ISNONTEXT": return EngineeringConversions.FnIsNonText(n, ctx);
            case "GESTEP": return EngineeringSpecialFunctions.FnGESTEP(n, ctx);
                case "UNIQUE": return FnUnique(n, ctx);
                case "SEQUENCE": return FnSequence(n, ctx);
                case "LET": return FnLet(n, ctx);
                case "TAKE": return FnTakeDrop(n, ctx, true);
                case "DROP": return FnTakeDrop(n, ctx, false);
                case "HSTACK": return FnStack(n, ctx, false);
                case "VSTACK": return FnStack(n, ctx, true);
                case "IFERROR": return FnIfError(n, ctx, false);
                case "IFNA": return FnIfError(n, ctx, true);
                case "AND": return FnAndOr(n, ctx, true);
                case "OR": return FnAndOr(n, ctx, false);
                case "XOR": return FnXor(n, ctx);
                case "NOT":
                    {
                        bool b; CellValue err = CellValue.Empty;
                        if (WrongArgs(n, 1, 1) || !GetBool(n, 0, ctx, out b, out err)) return err.IsError ? err : CellValue.FromError(Errors.Value);
                        return CellValue.FromBool(!b);
                    }
                case "TRUE": return CellValue.FromBool(true);
                case "FALSE": return CellValue.FromBool(false);
                case "ISBLANK":
                    {
                        if (WrongArgs(n, 1, 1)) return CellValue.FromError(Errors.Value);
                        CellValue v = Arg(n, 0, ctx);
                        return CellValue.FromBool(v.Kind == ValueKind.Empty);
                    }
                case "ISNUMBER":
                    {
                        if (WrongArgs(n, 1, 1)) return CellValue.FromError(Errors.Value);
                        CellValue v = Arg(n, 0, ctx);
                        v = EvalUtil.Deref(v, ctx);
                        return CellValue.FromBool(v.Kind == ValueKind.Number);
                    }
                case "ISTEXT":
                    {
                        if (WrongArgs(n, 1, 1)) return CellValue.FromError(Errors.Value);
                        CellValue v = Arg(n, 0, ctx);
                        v = EvalUtil.Deref(v, ctx);
                        return CellValue.FromBool(v.Kind == ValueKind.Text);
                    }
                case "ISNA":
                    {
                        if (WrongArgs(n, 1, 1)) return CellValue.FromError(Errors.Value);
                        CellValue v = Arg(n, 0, ctx);
                        return CellValue.FromBool(v.IsError && v.Error == Errors.NA);
                    }
                case "ISERR":
                    {
                        if (WrongArgs(n, 1, 1)) return CellValue.FromError(Errors.Value);
                        CellValue v = Arg(n, 0, ctx);
                        return CellValue.FromBool(v.IsError && v.Error != Errors.NA);
                    }
                case "ISERROR":
                    {
                        if (WrongArgs(n, 1, 1)) return CellValue.FromError(Errors.Value);
                        CellValue v = Arg(n, 0, ctx);
                        return CellValue.FromBool(v.IsError);
                    }
                case "ISEVEN":
                case "ISODD":
                    {
                        double d; CellValue err = CellValue.Empty;
                        if (WrongArgs(n, 1, 1) || !GetNumber(n, 0, ctx, out d, out err)) return err.IsError ? err : CellValue.FromError(Errors.Value);
                        bool even = Math.Abs(Math.Truncate(d) % 2) < 0.5;
                        return CellValue.FromBool(name == "ISEVEN" ? even : !even);
                    }
                case "NA": return CellValue.FromError(Errors.NA);
                case "CHOOSE": return FnChoose(n, ctx);
                case "ROW":
                case "COLUMN": return FnRowColumn(n, ctx, name == "ROW");
                case "ROWS":
                case "COLUMNS": return FnRowsColumns(n, ctx, name == "ROWS");
                case "SUM": return FnSum(n, ctx);
                case "AVERAGE": return FnAverage(n, ctx);
                case "MIN":
                case "MAX": return FnMinMax(n, ctx, name == "MAX");
                case "COUNT": return FnCount(n, ctx, false);
                case "COUNTA": return FnCount(n, ctx, true);
                case "COUNTBLANK": return FnCountBlank(n, ctx);
                case "MEDIAN": return FnMedian(n, ctx);
                case "STDEV":
                case "STDEVP":
                case "VAR":
                case "VARP": return FnVariance(n, ctx, name);
                case "ROUND":
                case "ROUNDUP":
                case "ROUNDDOWN": return FnRound(n, ctx, name);
                case "FIXED": return FnFixed(n, ctx);
                case "MROUND": return FnMRound(n, ctx);
                case "COMBIN": return FnCombin(n, ctx);
                case "EVEN":
                case "ODD": return FnEvenOdd(n, ctx, name == "EVEN");
                case "INT": return FnUnaryMath(n, ctx, "INT");
                case "TRUNC": return FnTrunc(n, ctx);
                case "ABS": return FnUnaryMath(n, ctx, "ABS");
                case "SIGN": return FnUnaryMath(n, ctx, "SIGN");
                case "SQRT": return FnUnaryMath(n, ctx, "SQRT");
                case "EXP": return FnUnaryMath(n, ctx, "EXP");
                case "LN": return FnUnaryMath(n, ctx, "LN");
                case "LOG10": return FnUnaryMath(n, ctx, "LOG10");
                case "LOG": return FnLog(n, ctx);
                case "MOD": return FnMod(n, ctx);
                case "POWER": return FnPower(n, ctx);
                case "PI": return CellValue.FromNumber(Math.PI);
                case "RAND": return CellValue.FromNumber(NextRandomDouble());
                case "RANDBETWEEN": return FnRandBetween(n, ctx);
                case "CEILING":
                case "FLOOR": return FnCeilingFloor(n, ctx, name == "CEILING");
                case "SUMPRODUCT": return FnSumProduct(n, ctx);
                case "SUMIF": return FnConditionalAggregate(n, ctx, 0);
                case "COUNTIF": return FnConditionalAggregate(n, ctx, 1);
                case "AVERAGEIF": return FnConditionalAggregate(n, ctx, 2);
                case "SUMIFS": return FnMultiAggregate(n, ctx, 0);
                case "COUNTIFS": return FnMultiAggregate(n, ctx, 1);
                case "AVERAGEIFS": return FnMultiAggregate(n, ctx, 2);
                case "MAXIFS": return FnMultiAggregate(n, ctx, 3);
                case "MINIFS": return FnMultiAggregate(n, ctx, 4);
                case "SUBTOTAL": return FnSubtotal(n, ctx);
                case "AGGREGATE": return FnAggregate(n, ctx);
                case "CONCATENATE":
                case "CONCAT": return FnConcat(n, ctx);
                case "TEXTJOIN": return FnTextJoin(n, ctx);
                case "TEXTBEFORE": return FnTextBeforeAfter(n, ctx, true);
                case "TEXTAFTER": return FnTextBeforeAfter(n, ctx, false);
                case "LEN": return FnTextLength(n, ctx);
                case "LEFT":
                case "RIGHT": return FnLeftRight(n, ctx, name == "LEFT");
                case "MID": return FnMid(n, ctx);
                case "UPPER":
                case "LOWER": return FnUpperLower(n, ctx, name == "UPPER");
                case "TRIM": return FnTrim(n, ctx);
                case "PROPER": return FnProper(n, ctx);
                case "TEXT": return FnText(n, ctx);
                case "FORMULATEXT": return FnFormulaText(n, ctx);
                case "VALUE": return FnValue(n, ctx);
                case "REPT": return FnRept(n, ctx);
                case "SUBSTITUTE": return FnSubstitute(n, ctx);
                case "REPLACE": return FnReplace(n, ctx);
                case "CLEAN": return FnClean(n, ctx);
                case "FACT": return FnFact(n, ctx);
                case "ISOWEEKNUM": return FnIsoWeekNum(n, ctx);
                case "FIND": return FnFind(n, ctx, true);
                case "SEARCH": return FnFind(n, ctx, false);
                case "EXACT": return FnExact(n, ctx);
                case "CHAR": return FnChar(n, ctx);
                case "CODE": return FnCode(n, ctx);
                case "TODAY": return CellValue.FromNumber(ToSerial(ctx, DateTime.Today));
                case "NOW": return CellValue.FromNumber(ToSerial(ctx, DateTime.Now));
                case "DATE": return FnDate(n, ctx);
                case "TIME": return FnTime(n, ctx);
                case "TIMEVALUE": return FnTimeValue(n, ctx);
                case "DAYS": return FnDays(n, ctx);
                case "DATEDIF": return FnDateDif(n, ctx);
                case "NETWORKDAYS": return FnNetworkDays(n, ctx);
                case "WORKDAY": return FnWorkday(n, ctx);
                case "NETWORKDAYS.INTL": return FnNetworkDaysIntl(n, ctx);
                case "WORKDAY.INTL": return FnWorkdayIntl(n, ctx);
                case "YEARFRAC": return FnYearFrac(n, ctx);
                case "RANK":
                case "RANK.EQ": return FnRank(n, ctx);
                case "PERCENTILE":
                case "PERCENTILE.INC": return FnPercentile(n, ctx);
                case "QUARTILE":
                case "QUARTILE.INC": return FnQuartile(n, ctx);
                case "CEILING.MATH":
                case "FLOOR.MATH": return FnCeilingMath(n, ctx, name == "CEILING.MATH");
                case "YEAR":
                case "MONTH":
                case "DAY":
                case "HOUR":
                case "MINUTE":
                case "SECOND": return FnDatePart(n, ctx, name);
                case "WEEKDAY": return FnWeekday(n, ctx);
                case "DATEVALUE": return FnDateValue(n, ctx);
                case "EDATE": return FnEDate(n, ctx);
                case "EOMONTH": return FnEOMonth(n, ctx);
                case "VLOOKUP": return FnVLookup(n, ctx, true);
                case "HLOOKUP": return FnVLookup(n, ctx, false);
                case "XLOOKUP": return FnXLookup(n, ctx);
                case "XMATCH": return FnXMatch(n, ctx);
                case "INDEX": return FnIndex(n, ctx);
                case "MATCH": return FnMatch(n, ctx);
                case "LARGE":
                case "SMALL": return FnLargeSmall(n, ctx, name == "LARGE");
                case "LOOKUP": return FnLookup(n, ctx);
                case "TRANSPOSE": return FnTranspose(n, ctx);
                case "PMT":
                case "PV":
                case "FV": return FnFinancial(n, ctx, name);
                case "NPV": return FnNpv(n, ctx);
                case "IRR": return FnIrr(n, ctx);
                case "INDIRECT": return FnIndirect(n, ctx);
                case "OFFSET": return FnOffset(n, ctx);
                case "HYPERLINK": return FnHyperlink(n, ctx);
                case "MODE": return FnMode(n, ctx);
                case "WEEKNUM": return FnWeekNum(n, ctx);
                case "RATE": return FnRate(n, ctx);
            case "NPER": return FinancialFunctions.FnNper(n, ctx);
            case "IPMT": return FinancialFunctions.FnIpmt(n, ctx);
            case "PPMT": return FinancialFunctions.FnPpmt(n, ctx);
            case "CUMIPMT": return FinancialFunctions.FnCumIpmt(n, ctx);
            case "CUMPRINC": return FinancialFunctions.FnCumPrinc(n, ctx);
            case "ISPMT": return FinancialFunctions.FnIspmt(n, ctx);
            case "FVSCHEDULE": return FinancialFunctions.FnFvSchedule(n, ctx);
            case "XNPV": return FinancialFunctions.FnXnpv(n, ctx);
            case "XIRR": return FinancialFunctions.FnXirr(n, ctx);
            case "SLN": return FinancialFunctions.FnSln(n, ctx);
            case "SYD": return FinancialFunctions.FnSyd(n, ctx);
            case "DB": return FinancialFunctions.FnDb(n, ctx);
            case "DDB": return FinancialFunctions.FnDdb(n, ctx);
            case "VDB": return FinancialFunctions.FnVdb(n, ctx);
            case "EFFECT": return FinancialFunctions.FnEffect(n, ctx);
            case "NOMINAL": return FinancialFunctions.FnNominal(n, ctx);
            case "DOLLARDE": return FinancialFunctions.FnDollarDe(n, ctx);
            case "DOLLARFR": return FinancialFunctions.FnDollarFr(n, ctx);
            case "TBILLPRICE": return FinancialFunctions.FnTBillPrice(n, ctx);
            case "TBILLYIELD": return FinancialFunctions.FnTBillYield(n, ctx);
            case "DISC": return FinancialFunctions.FnDisc(n, ctx);
            case "INTRATE": return FinancialFunctions.FnIntrate(n, ctx);
            case "RECEIVED": return FinancialFunctions.FnReceived(n, ctx);
            case "PRICEDISC": return FinancialFunctions.FnPriceDisc(n, ctx);
            case "YIELDDISC": return FinancialFunctions.FnYieldDisc(n, ctx);
            case "NORM.DIST": return StatisticalFunctions.FnNormDist(n, ctx);
            case "NORM.INV": return StatisticalFunctions.FnNormInv(n, ctx);
            case "NORM.S.DIST": return StatisticalFunctions.FnNormSDist(n, ctx);
            case "NORM.S.INV": return StatisticalFunctions.FnNormSInv(n, ctx);
            case "LOGNORM.DIST": return StatisticalFunctions.FnLogNormDist(n, ctx);
            case "LOGNORM.INV": return StatisticalFunctions.FnLogNormInv(n, ctx);
            case "T.DIST": return StatisticalFunctions.FnTDist(n, ctx);
            case "T.DIST.2T": return StatisticalFunctions.FnTDist2T(n, ctx);
            case "T.DIST.RT": return StatisticalFunctions.FnTDistRt(n, ctx);
            case "T.INV": return StatisticalFunctions.FnTInv(n, ctx);
            case "T.INV.2T": return StatisticalFunctions.FnTInv2T(n, ctx);
            case "CHISQ.DIST": return StatisticalFunctions.FnChiDist(n, ctx);
            case "CHISQ.DIST.RT": return StatisticalFunctions.FnChiDistRt(n, ctx);
            case "CHISQ.INV": return StatisticalFunctions.FnChiInv(n, ctx);
            case "CHISQ.INV.RT": return StatisticalFunctions.FnChiInvRt(n, ctx);
            case "F.DIST": return StatisticalFunctions.FnFDist(n, ctx);
            case "F.DIST.RT": return StatisticalFunctions.FnFDistRt(n, ctx);
            case "F.INV": return StatisticalFunctions.FnFInv(n, ctx);
            case "F.INV.RT": return StatisticalFunctions.FnFInvRt(n, ctx);
            case "BETA.DIST": return StatisticalFunctions.FnBetaDist(n, ctx);
            case "BETA.INV": return StatisticalFunctions.FnBetaInv(n, ctx);
            case "GAMMA": return StatisticalFunctions.FnGamma(n, ctx);
            case "GAMMALN": return StatisticalFunctions.FnGammaLn(n, ctx);
            case "GAMMA.DIST": return StatisticalFunctions.FnGammaDist(n, ctx);
            case "GAMMA.INV": return StatisticalFunctions.FnGammaInv(n, ctx);
            case "EXPON.DIST": return StatisticalFunctions.FnExponDist(n, ctx);
            case "POISSON.DIST": return StatisticalFunctions.FnPoisson(n, ctx);
            case "BINOM.DIST": return StatisticalFunctions.FnBinomDist(n, ctx);
            case "BINOM.INV": return StatisticalFunctions.FnBinomInv(n, ctx);
            case "NEGBINOM.DIST": return StatisticalFunctions.FnNegBinom(n, ctx);
            case "HYPGEOM.DIST": return StatisticalFunctions.FnHypGeom(n, ctx);
            case "WEIBULL.DIST": return StatisticalFunctions.FnWeibull(n, ctx);
            case "CONFIDENCE.NORM": return StatisticalFunctions.FnConfidenceNorm(n, ctx);
            case "CONFIDENCE.T": return StatisticalFunctions.FnConfidenceT(n, ctx);
            case "T.TEST": return StatisticalFunctions.FnTTest(n, ctx);
            case "F.TEST": return StatisticalFunctions.FnFTest(n, ctx);
            case "Z.TEST": return StatisticalFunctions.FnZTest(n, ctx);
            case "SLOPE": return StatisticalFunctions.FnSlope(n, ctx);
            case "INTERCEPT": return StatisticalFunctions.FnIntercept(n, ctx);
            case "RSQ": return StatisticalFunctions.FnRsq(n, ctx);
            case "STEYX": return StatisticalFunctions.FnSteyx(n, ctx);
            case "COVARIANCE.S": return StatisticalFunctions.FnCovar(n, ctx, true);
            case "COVARIANCE.P": return StatisticalFunctions.FnCovar(n, ctx, false);
            case "LAMBDA": return DynamicFunctions.FnLambda(n, ctx);
            case "MAP": return DynamicFunctions.FnMap(n, ctx);
            case "REDUCE": return DynamicFunctions.FnReduce(n, ctx);
            case "SCAN": return DynamicFunctions.FnScan(n, ctx);
            case "MAKEARRAY": return DynamicFunctions.FnMakeArray(n, ctx);
            case "RANDARRAY": return DynamicFunctions.FnRandArray(n, ctx);
            case "TOROW": return DynamicFunctions.FnToRow(n, ctx);
            case "TOCOL": return DynamicFunctions.FnToCol(n, ctx);
            case "WRAPROWS": return DynamicFunctions.FnWrapRows(n, ctx);
            case "WRAPCOLS": return DynamicFunctions.FnWrapCols(n, ctx);
            case "CHOOSEROWS": return DynamicFunctions.FnChooseRows(n, ctx);
            case "CHOOSECOLS": return DynamicFunctions.FnChooseCols(n, ctx);
            case "EXPAND": return DynamicFunctions.FnExpand(n, ctx);
            case "ISOMITTED": return DynamicFunctions.FnIsOmitted(n, ctx);
            case "PRODUCT": return ExtraFunctions.FnProduct(n, ctx);
            case "GCD": return ExtraFunctions.FnGcd(n, ctx);
            case "LCM": return ExtraFunctions.FnLcm(n, ctx);
            case "QUOTIENT": return ExtraFunctions.FnQuotient(n, ctx);
            case "PERMUT": return ExtraFunctions.FnPermut(n, ctx);
            case "ISLOGICAL": return ExtraFunctions.FnIsLogical(n, ctx);
            case "ISREF": return ExtraFunctions.FnIsRef(n, ctx);
            case "TYPE": return ExtraFunctions.FnType(n, ctx);
            case "N": return ExtraFunctions.FnN(n, ctx);
            case "ERROR.TYPE": return ExtraFunctions.FnErrorType(n, ctx);
            case "ADDRESS": return ExtraFunctions.FnAddress(n, ctx);
            case "TEXTSPLIT": return ExtraFunctions.FnTextSplit(n, ctx);
            case "NUMBERVALUE": return ExtraFunctions.FnNumberValue(n, ctx);
            case "DSUM": return DatabaseFunctions.FnDbSum(n, ctx);
            case "DAVERAGE": return DatabaseFunctions.FnDbAverage(n, ctx);
            case "DCOUNT": return DatabaseFunctions.FnDbCount(n, ctx);
            case "DCOUNTA": return DatabaseFunctions.FnDbCountA(n, ctx);
            case "DGET": return DatabaseFunctions.FnDbGet(n, ctx);
            case "DMAX": return DatabaseFunctions.FnDbMax(n, ctx);
            case "DMIN": return DatabaseFunctions.FnDbMin(n, ctx);
            case "DPRODUCT": return DatabaseFunctions.FnDbProduct(n, ctx);
            case "DSTDEV": return DatabaseFunctions.FnDbStDev(n, ctx);
            case "DVAR": return DatabaseFunctions.FnDbVar(n, ctx);
            case "CONVERT": return EngineeringFunctions.FnConvert(n, ctx);
            case "DEC2BIN": return EngineeringFunctions.FnDec2Bin(n, ctx);
            case "BIN2DEC": return EngineeringFunctions.FnBin2Dec(n, ctx);
            case "DEC2HEX": return EngineeringFunctions.FnDec2Hex(n, ctx);
            case "HEX2DEC": return EngineeringFunctions.FnHex2Dec(n, ctx);
            case "DEC2OCT": return EngineeringFunctions.FnDec2Oct(n, ctx);
            case "HEX2OCT": return EngineeringFunctions.FnHex2Oct(n, ctx);
            case "OCT2HEX": return EngineeringFunctions.FnOct2Hex(n, ctx);
            case "OCT2DEC": return EngineeringFunctions.FnOct2Dec(n, ctx);
            case "CELL": return InformationLookupFunctions.FnCell(n, ctx);
            case "INFO": return InformationLookupFunctions.FnInfo(n, ctx);
            case "LINEST": return InformationLookupFunctions.FnLinest(n, ctx);
            case "BYROW": return InformationLookupFunctions.FnByRow(n, ctx);
            case "BYCOL": return InformationLookupFunctions.FnByCol(n, ctx);
            case "PRICE": return BondFunctions.FnPrice(n, ctx);
            case "ACCRINT": return BondFunctions.FnAccrint(n, ctx);
            case "ACCRINTM": return BondFunctions.FnAccrintM(n, ctx);
            case "COUPPCD": return BondFunctions.FnCoupPcd(n, ctx);
            case "COUPNCD": return BondFunctions.FnCoupNcd(n, ctx);
            case "COUPNUM": return BondFunctions.FnCoupNum(n, ctx);
            case "COUPDAYS": return BondFunctions.FnCoupDays(n, ctx);
            case "COUPDAYBS": return BondFunctions.FnCoupDaysBs(n, ctx);
            case "COUPDAYSNC": return BondFunctions.FnCoupDaysNc(n, ctx);
            case "TBILLEQ": return BondFunctions.FnTbillEq(n, ctx);
            case "MIRR": return FinancialFunctions.FnMirr(n, ctx);
            case "PDURATION": return FinancialFunctions.FnPduration(n, ctx);
            case "RRI": return FinancialFunctions.FnRri(n, ctx);
            case "YIELD": return BondFunctions.FnYield(n, ctx);
            case "DURATION": return BondFunctions.FnDuration(n, ctx);
            case "DSTDEVP": return DatabaseDurationFunctions.FnDbStDevP(n, ctx);
            case "DVARP": return DatabaseDurationFunctions.FnDbVarP(n, ctx);
            case "MDURATION": return DatabaseDurationFunctions.FnMDuration(n, ctx);
            case "VALUETOTEXT": return DatabaseDurationFunctions.FnValueToText(n, ctx);
            case "ARRAYTOTEXT": return DatabaseDurationFunctions.FnArrayToText(n, ctx);
            case "REGEXTEST": return RegexRegressionFunctions.FnRegexTest(n, ctx);
            case "REGEXEXTRACT": return RegexRegressionFunctions.FnRegexExtract(n, ctx);
            case "REGEXREPLACE": return RegexRegressionFunctions.FnRegexReplace(n, ctx);
            case "TREND": return RegexRegressionFunctions.FnTrend(n, ctx);
            case "GROWTH": return RegexRegressionFunctions.FnGrowth(n, ctx);
            case "TRIMRANGE": return TrimPercentFunctions.FnTrimRange(n, ctx);
            case "PERCENTOF": return TrimPercentFunctions.FnPercentOf(n, ctx);
            case "MMULT": return MatrixAndStatFunctions.FnMmult(n, ctx);
            case "MDETERM": return MatrixAndStatFunctions.FnMdeterm(n, ctx);
            case "MINVERSE": return MatrixAndStatFunctions.FnMinverse(n, ctx);
            case "T": return MatrixAndStatFunctions.FnT(n, ctx);
            case "AVERAGEA": return MatrixAndStatFunctions.FnAverageA(n, ctx);
            case "MAXA": return MatrixAndStatFunctions.FnMaxA(n, ctx);
            case "MINA": return MatrixAndStatFunctions.FnMinA(n, ctx);
            case "STDEVA": return MatrixAndStatFunctions.FnStdevA(n, ctx);
            case "BITAND": return MatrixAndStatFunctions.FnBitAnd(n, ctx);
            case "BITOR": return MatrixAndStatFunctions.FnBitOr(n, ctx);
            case "BITXOR": return MatrixAndStatFunctions.FnBitXor(n, ctx);
            case "BITLSHIFT": return MatrixAndStatFunctions.FnBitLShift(n, ctx);
            case "BITRSHIFT": return MatrixAndStatFunctions.FnBitRShift(n, ctx);
            case "ROMAN": return MatrixAndStatFunctions.FnRoman(n, ctx);
            case "ARABIC": return MatrixAndStatFunctions.FnArabic(n, ctx);
            case "DOLLAR": return MatrixAndStatFunctions.FnDollar(n, ctx);
            case "COMBINA": return CombinatoricsFunctions.FnCombina(n, ctx);
            case "PERMUTATIONA": return CombinatoricsFunctions.FnPermutationA(n, ctx);
            case "MULTINOMIAL": return CombinatoricsFunctions.FnMultinomial(n, ctx);
            case "SQRTPI": return CombinatoricsFunctions.FnSqrtPi(n, ctx);
            case "SERIESSUM": return CombinatoricsFunctions.FnSeriesSum(n, ctx);
            case "SUMX2MY2": return CombinatoricsFunctions.FnSumX2MY2(n, ctx);
            case "SUMX2PY2": return CombinatoricsFunctions.FnSumX2PY2(n, ctx);
            case "SUMXMY2": return CombinatoricsFunctions.FnSumXMY2(n, ctx);
            case "CEILING.PRECISE": return CombinatoricsFunctions.FnCeilingPrecise(n, ctx);
            case "FLOOR.PRECISE": return CombinatoricsFunctions.FnFloorPrecise(n, ctx);
            case "ISO.CEILING": return CombinatoricsFunctions.FnIsoCeiling(n, ctx);
            case "BASE": return CombinatoricsFunctions.FnBase(n, ctx);
            case "DECIMAL": return CombinatoricsFunctions.FnDecimal(n, ctx);
            case "UNICHAR": return CombinatoricsFunctions.FnUnichar(n, ctx);
            case "UNICODE": return CombinatoricsFunctions.FnUnicode(n, ctx);
            case "LEFTB": return CombinatoricsFunctions.FnLeftB(n, ctx);
            case "MIDB": return CombinatoricsFunctions.FnMidB(n, ctx);
            case "RIGHTB": return CombinatoricsFunctions.FnRightB(n, ctx);
            case "FINDB": return CombinatoricsFunctions.FnFindB(n, ctx, true);
            case "SEARCHB": return CombinatoricsFunctions.FnFindB(n, ctx, false);
            case "REPLACEB": return CombinatoricsFunctions.FnReplaceB(n, ctx);
            case "LENB": return CombinatoricsFunctions.FnLenB(n, ctx);
            case "CHISQ.TEST": return StatisticalFunctions.FnChiTest(n, ctx);
            case "GAMMALN.PRECISE": return StatisticalFunctions.FnGammaLnPrecise(n, ctx);
            case "FISHER": return StatisticalFunctions.FnFisher(n, ctx);
            case "FISHERINV": return StatisticalFunctions.FnFisherInv(n, ctx);
            case "PERCENTILE.EXC": return StatisticalFunctions.FnPercentileExc(n, ctx);
            case "QUARTILE.EXC": return StatisticalFunctions.FnQuartileExc(n, ctx);
            case "PERCENTRANK.EXC": return StatisticalFunctions.FnPercentRankExc(n, ctx);
            case "MODE.MULT": return StatisticalFunctions.FnModeMult(n, ctx);
            case "MODE.SNGL": return StatisticalFunctions.FnModeSngl(n, ctx);
            case "LOGEST": return StatisticalFunctions.FnLogest(n, ctx);
            case "SKEW.P": return StatisticalFunctions.FnSkewP(n, ctx);
            case "RANK.AVG": return StatisticalFunctions.FnRankAvg(n, ctx);
            case "TRIMMEAN": return StatisticalFunctions.FnTrimMean(n, ctx);
            case "STANDARDIZE": return StatisticalFunctions.FnStandardize(n, ctx);
            case "PEARSON": return StatisticalFunctions.FnPearson(n, ctx);
            case "FORECAST.ETS": return StatisticalFunctions.FnForecastEts(n, ctx);
            case "FORECAST.ETS.CONFINT": return StatisticalFunctions.FnForecastEtsConfint(n, ctx);
            case "FORECAST.ETS.SEASONALITY": return StatisticalFunctions.FnForecastEtsSeasonality(n, ctx);
            case "FORECAST.ETS.STAT": return StatisticalFunctions.FnForecastEtsStat(n, ctx);
            case "SIN": return TrigFunctions.FnSin(n, ctx);
            case "COS": return TrigFunctions.FnCos(n, ctx);
            case "TAN": return TrigFunctions.FnTan(n, ctx);
            case "ASIN": return TrigFunctions.FnAsin(n, ctx);
            case "ACOS": return TrigFunctions.FnAcos(n, ctx);
            case "ATAN": return TrigFunctions.FnAtan(n, ctx);
            case "ATAN2": return TrigFunctions.FnAtan2(n, ctx);
            case "SINH": return TrigFunctions.FnSinh(n, ctx);
            case "COSH": return TrigFunctions.FnCosh(n, ctx);
            case "TANH": return TrigFunctions.FnTanh(n, ctx);
            case "ASINH": return TrigFunctions.FnAsinh(n, ctx);
            case "ACOSH": return TrigFunctions.FnAcosh(n, ctx);
            case "ATANH": return TrigFunctions.FnAtanh(n, ctx);
            case "COT": return TrigFunctions.FnCot(n, ctx);
            case "SEC": return TrigFunctions.FnSec(n, ctx);
            case "CSC": return TrigFunctions.FnCsc(n, ctx);
            case "ACOT": return TrigFunctions.FnAcot(n, ctx);
            case "DEGREES": return TrigFunctions.FnDegrees(n, ctx);
            case "RADIANS": return TrigFunctions.FnRadians(n, ctx);
            case "SHEET": return TrigFunctions.FnSheet(n, ctx);
            case "SHEETS": return TrigFunctions.FnSheets(n, ctx);
            case "COMPLEX": return ComplexFunctions.FnComplex(n, ctx);
            case "IMREAL": return ComplexFunctions.FnImReal(n, ctx);
            case "IMAGINARY": return ComplexFunctions.FnImImaginary(n, ctx);
            case "IMABS": return ComplexFunctions.FnImAbs(n, ctx);
            case "IMARGUMENT": return ComplexFunctions.FnImArgument(n, ctx);
            case "IMCONJUGATE": return ComplexFunctions.FnImConjugate(n, ctx);
            case "IMEXP": return ComplexFunctions.FnImExp(n, ctx);
            case "IMLN": return ComplexFunctions.FnImLn(n, ctx);
            case "IMLOG10": return ComplexFunctions.FnImLog10(n, ctx);
            case "IMLOG2": return ComplexFunctions.FnImLog2(n, ctx);
            case "IMSQRT": return ComplexFunctions.FnImSqrt(n, ctx);
            case "IMSIN": return ComplexFunctions.FnImSin(n, ctx);
            case "IMCOS": return ComplexFunctions.FnImCos(n, ctx);
            case "IMTAN": return ComplexFunctions.FnImTan(n, ctx);
            case "IMSINH": return ComplexFunctions.FnImSinh(n, ctx);
            case "IMCOSH": return ComplexFunctions.FnImCosh(n, ctx);
            case "IMTANH": return ComplexFunctions.FnImTanh(n, ctx);
            case "IMSEC": return ComplexFunctions.FnImSec(n, ctx);
            case "IMCSC": return ComplexFunctions.FnImCsc(n, ctx);
            case "IMCOT": return ComplexFunctions.FnImCot(n, ctx);
            case "IMSECH": return ComplexFunctions.FnImSech(n, ctx);
            case "IMCSCH": return ComplexFunctions.FnImCsch(n, ctx);
            case "IMCOTH": return ComplexFunctions.FnImCoth(n, ctx);
            case "IMASIN": return ComplexFunctions.FnImAsin(n, ctx);
            case "IMACOS": return ComplexFunctions.FnImAcos(n, ctx);
            case "IMATAN": return ComplexFunctions.FnImAtan(n, ctx);
            case "IMASINH": return ComplexFunctions.FnImAsinh(n, ctx);
            case "IMACOSH": return ComplexFunctions.FnImAcosh(n, ctx);
            case "IMATANH": return ComplexFunctions.FnImAtanh(n, ctx);
            case "IMSUM": return ComplexFunctions.FnImSum(n, ctx);
            case "IMSUB": return ComplexFunctions.FnImSub(n, ctx);
            case "IMPRODUCT": return ComplexFunctions.FnImProduct(n, ctx);
            case "IMDIV": return ComplexFunctions.FnImDiv(n, ctx);
            case "IMPOWER": return ComplexFunctions.FnImPower(n, ctx);
            case "SECH": return TrigFunctions.FnSech(n, ctx);
            case "CSCH": return TrigFunctions.FnCsch(n, ctx);
            case "COTH": return TrigFunctions.FnCoth(n, ctx);
            case "ASECH": return TrigFunctions.FnAsech(n, ctx);
            case "ACSCH": return TrigFunctions.FnAcsch(n, ctx);
            case "ACOTH": return TrigFunctions.FnAcoth(n, ctx);
            case "GEOMEAN": return StatisticalFunctions.FnGeoMean(n, ctx);
            case "HARMEAN": return StatisticalFunctions.FnHarMean(n, ctx);
            case "AVEDEV": return StatisticalFunctions.FnAveDev(n, ctx);
            case "DEVSQ": return StatisticalFunctions.FnDevSq(n, ctx);
            case "SKEW": return StatisticalFunctions.FnSkew(n, ctx);
            case "KURT": return StatisticalFunctions.FnKurt(n, ctx);
                case "DAYS360": return FnDays360(n, ctx);
                case "FREQUENCY": return FnFrequency(n, ctx);
                case "FORECAST":
                case "FORECAST.LINEAR": return FnForecast(n, ctx);
                case "SUMSQ": return FnSumSq(n, ctx);
                case "CORREL": return FnCorrel(n, ctx);
                default: return CellValue.FromError(Errors.Name);
            }
        }

        /// <summary>
        /// REEMPLAZAR(texto; posición; núm_caracteres; nuevo_texto)
        /// </summary>
        private static CellValue FnReplace(FunctionNode n, EvalContext ctx)
        {
            string text, newText;
            double start, count;
            CellValue err = CellValue.Empty;
            if (WrongArgs(n, 4, 4) ||
                !GetText(n, 0, ctx, out text, out err) ||
                !GetNumber(n, 1, ctx, out start, out err) ||
                !GetNumber(n, 2, ctx, out count, out err) ||
                !GetText(n, 3, ctx, out newText, out err))
                return err.IsError ? err : CellValue.FromError(Errors.Value);
            int position = (int)Math.Truncate(start);
            int length = (int)Math.Truncate(count);
            if (position < 1 || length < 0) return CellValue.FromError(Errors.Value);
            int index = Math.Min(position - 1, text.Length);
            int remove = Math.Min(length, text.Length - index);
            return CellValue.FromText(text.Substring(0, index) + newText + text.Substring(index + remove));
        }

        /// <summary>LIMPIAR(texto): quita los caracteres de control (0-31).</summary>
        private static CellValue FnClean(FunctionNode n, EvalContext ctx)
        {
            string text;
            CellValue err = CellValue.Empty;
            if (WrongArgs(n, 1, 1) || !GetText(n, 0, ctx, out text, out err))
                return err.IsError ? err : CellValue.FromError(Errors.Value);
            StringBuilder sb = new StringBuilder(text.Length);
            for (int i = 0; i < text.Length; i++)
                if (text[i] >= 32) sb.Append(text[i]);
            return CellValue.FromText(sb.ToString());
        }

        /// <summary>FACT(número): factorial exacto hasta 170.</summary>
        private static CellValue FnFact(FunctionNode n, EvalContext ctx)
        {
            double value;
            CellValue err = CellValue.Empty;
            if (WrongArgs(n, 1, 1) || !GetNumber(n, 0, ctx, out value, out err))
                return err.IsError ? err : CellValue.FromError(Errors.Value);
            int k = (int)Math.Truncate(value);
            if (k < 0 || k > 170) return CellValue.FromError(Errors.Num);
            double result = 1;
            for (int i = 2; i <= k; i++) result *= i;
            return CellValue.FromNumber(result);
        }

        /// <summary>NUM.DE.SEMANA.ISO(fecha): semana ISO 8601 (lunes a domingo).</summary>
        private static CellValue FnIsoWeekNum(FunctionNode n, EvalContext ctx)
        {
            double serial;
            CellValue err = CellValue.Empty;
            if (WrongArgs(n, 1, 1) || !GetNumber(n, 0, ctx, out serial, out err))
                return err.IsError ? err : CellValue.FromError(Errors.Value);
            double day = Math.Floor(serial);
            DateTime weekDate;
            if (!TryDate(ctx, day, out weekDate)) return CellValue.FromError(Errors.Num);
            return CellValue.FromNumber(IsoWeekNumber(weekDate));
        }

        private static int IsoWeekNumber(DateTime date)
        {
            int dow = ((int)date.DayOfWeek + 6) % 7;              // lunes = 0
            DateTime thursday = date.AddDays(3 - dow);            // el jueves fija la semana
            DateTime firstJanuary = new DateTime(thursday.Year, 1, 1);
            int firstDow = ((int)firstJanuary.DayOfWeek + 6) % 7;
            DateTime firstThursday = firstJanuary.AddDays((3 - firstDow + 7) % 7);
            return ((thursday - firstThursday).Days / 7) + 1;
        }

        private static CellValue FnIf(FunctionNode n, EvalContext ctx)
        {
            if (WrongArgs(n, 2, 3)) return CellValue.FromError(Errors.Value);
            bool cond; CellValue err = CellValue.Empty;
            if (!GetBool(n, 0, ctx, out cond, out err)) return err;
            if (cond) return Arg(n, 1, ctx);
            if (n.Args.Count >= 3) return Arg(n, 2, ctx);
            return CellValue.FromBool(false);
        }

        private static CellValue FnIfs(FunctionNode n, EvalContext ctx)
        {
            if (n.Args.Count < 2 || (n.Args.Count % 2) != 0) return CellValue.FromError(Errors.Value);
            for (int i = 0; i < n.Args.Count; i += 2)
            {
                bool cond; CellValue err = CellValue.Empty;
                if (!GetBool(n, i, ctx, out cond, out err)) return err;
                if (cond) return Arg(n, i + 1, ctx);
            }
            return CellValue.FromError(Errors.NA);
        }

        private static CellValue FnSwitch(FunctionNode n, EvalContext ctx)
        {
            if (n.Args.Count < 3) return CellValue.FromError(Errors.Value);
            CellValue expr = Arg(n, 0, ctx);
            if (expr.IsError) return expr;
            int i = 1;
            while (i + 1 < n.Args.Count)
            {
                CellValue candidate = Arg(n, i, ctx);
                if (!candidate.IsError && ValuesEqual(expr, candidate)) return Arg(n, i + 1, ctx);
                i += 2;
            }
            if (i < n.Args.Count) return Arg(n, i, ctx);
            return CellValue.FromError(Errors.NA);
        }

        private static CellValue FnIfError(FunctionNode n, EvalContext ctx, bool onlyNA)
        {
            if (WrongArgs(n, 2, 2)) return CellValue.FromError(Errors.Value);
            CellValue v = Arg(n, 0, ctx);
            if (v.IsError && (!onlyNA || v.Error == Errors.NA))
                return Arg(n, 1, ctx);
            return v;
        }

        private static CellValue FnAndOr(FunctionNode n, EvalContext ctx, bool isAnd)
        {
            if (n.Args.Count == 0) return CellValue.FromError(Errors.Value);
            bool any = false;
            bool result = isAnd;
            for (int i = 0; i < n.Args.Count; i++)
            {
                CellValue v = n.Args[i].Eval(ctx);
                if (v.Kind == ValueKind.Range)
                {
                    foreach (CellValue cv in RangeValues(v.Range, ctx))
                    {
                        if (cv.IsError) return cv;
                        if (cv.Kind == ValueKind.Bool) { any = true; result = isAnd ? (result && cv.Bool) : (result || cv.Bool); }
                        else if (cv.Kind == ValueKind.Number) { any = true; result = isAnd ? (result && cv.Number != 0) : (result || cv.Number != 0); }
                    }
                }
                else
                {
                    if (v.IsError) return v;
                    if (v.Kind == ValueKind.Empty) continue;
                    bool b; CellValue err = CellValue.Empty;
                    if (!EvalUtil.TryBool(v, ctx, out b, out err)) return err;
                    any = true;
                    result = isAnd ? (result && b) : (result || b);
                }
            }
            if (!any) return CellValue.FromBool(false);
            return CellValue.FromBool(result);
        }

        private static CellValue FnXor(FunctionNode n, EvalContext ctx)
        {
            if (n.Args.Count == 0) return CellValue.FromError(Errors.Value);
            bool any = false;
            bool result = false;
            for (int i = 0; i < n.Args.Count; i++)
            {
                CellValue v = n.Args[i].Eval(ctx);
                if (v.Kind == ValueKind.Range)
                {
                    foreach (CellValue cv in RangeValues(v.Range, ctx))
                    {
                        if (cv.IsError) return cv;
                        if (cv.Kind == ValueKind.Bool) { any = true; result ^= cv.Bool; }
                        else if (cv.Kind == ValueKind.Number) { any = true; result ^= cv.Number != 0; }
                    }
                }
                else
                {
                    if (v.IsError) return v;
                    if (v.Kind == ValueKind.Empty) continue;
                    bool b;
                    CellValue err = CellValue.Empty;
                    if (!EvalUtil.TryBool(v, ctx, out b, out err)) return err;
                    any = true;
                    result ^= b;
                }
            }
            return CellValue.FromBool(any && result);
        }

        internal sealed class Matrix
        {
            public int Rows;
            public int Cols;
            public List<CellValue> Cells = new List<CellValue>();
            public CellValue At(int row, int col)
            {
                int i = row * Cols + col;
                return i >= 0 && i < Cells.Count ? Cells[i] : CellValue.Empty;
            }
        }

        internal static Matrix ToMatrix(CellValue value, EvalContext ctx)
        {
            Matrix m = new Matrix();
            if (value.Kind == ValueKind.Range)
            {
                RangeRef r = ClampRange(value.Range);
                m.Rows = r.Rows;
                m.Cols = r.Cols;
                foreach (CellValue v in RangeValues(r, ctx)) m.Cells.Add(v);
                return m;
            }
            if (value.Kind == ValueKind.Array)
            {
                m.Rows = value.ArrayRows > 0 ? value.ArrayRows : 1;
                m.Cols = value.ArrayCols > 0 ? value.ArrayCols : Math.Max(1, value.Values == null ? 0 : value.Values.Count);
                if (value.Values != null) m.Cells.AddRange(value.Values);
                return m;
            }
            m.Rows = 1; m.Cols = 1;
            m.Cells.Add(value);
            return m;
        }

        internal static CellValue FromMatrix(Matrix m)
        {
            return CellValue.FromArray(m.Cells, m.Rows, m.Cols);
        }

        private static CellValue FnFilter(FunctionNode n, EvalContext ctx)
        {
            if (WrongArgs(n, 2, 3)) return CellValue.FromError(Errors.Value);
            CellValue source = Arg(n, 0, ctx);
            if (source.IsError) return source;
            Matrix m = ToMatrix(source, ctx);
            CellValue maskValue = Arg(n, 1, ctx);
            if (maskValue.IsError) return maskValue;
            Matrix mask = ToMatrix(maskValue, ctx);
            bool filterRows = mask.Rows == m.Rows || mask.Cells.Count == m.Rows;
            bool filterCols = !filterRows && mask.Rows == 1 && mask.Cols == m.Cols;
            if (!filterRows && !filterCols) return CellValue.FromError(Errors.Value);
            List<int> selected = new List<int>();
            int count = filterRows ? m.Rows : m.Cols;
            for (int i = 0; i < count; i++)
            {
                CellValue v = filterRows ? mask.At(i, 0) : mask.At(0, i);
                bool b; CellValue err = CellValue.Empty;
                if (!EvalUtil.TryBool(v, ctx, out b, out err)) return err;
                if (b) selected.Add(i);
            }
            if (selected.Count == 0)
            {
                if (n.Args.Count >= 3) return Arg(n, 2, ctx);
                return CellValue.FromError(Errors.NA);
            }
            Matrix result = new Matrix();
            if (filterRows)
            {
                result.Rows = selected.Count; result.Cols = m.Cols;
                foreach (int r in selected)
                    for (int c = 0; c < m.Cols; c++) result.Cells.Add(m.At(r, c));
            }
            else
            {
                result.Rows = m.Rows; result.Cols = selected.Count;
                for (int r = 0; r < m.Rows; r++)
                    foreach (int c in selected) result.Cells.Add(m.At(r, c));
            }
            return FromMatrix(result);
        }

        private static CellValue FnSort(FunctionNode n, EvalContext ctx)
        {
            if (WrongArgs(n, 1, 4)) return CellValue.FromError(Errors.Value);
            CellValue source = Arg(n, 0, ctx);
            if (source.IsError) return source;
            Matrix m = ToMatrix(source, ctx);
            double indexD = 1, orderD = 1;
            CellValue err = CellValue.Empty;
            if (n.Args.Count >= 2 && !GetNumber(n, 1, ctx, out indexD, out err)) return err;
            if (n.Args.Count >= 3 && !GetNumber(n, 2, ctx, out orderD, out err)) return err;
            int index = (int)Math.Truncate(indexD);
            int order = orderD < 0 ? -1 : 1;
            if (index < 1 || index > m.Cols) return CellValue.FromError(Errors.Value);
            List<int> rows = new List<int>();
            for (int r = 0; r < m.Rows; r++) rows.Add(r);
            rows.Sort(delegate(int a, int b)
            {
                int cmp = CompareCells(m.At(a, index - 1), m.At(b, index - 1), ctx);
                return order * cmp;
            });
            Matrix result = new Matrix { Rows = m.Rows, Cols = m.Cols };
            foreach (int r in rows)
                for (int c = 0; c < m.Cols; c++) result.Cells.Add(m.At(r, c));
            return FromMatrix(result);
        }

        private static int CompareCells(CellValue a, CellValue b, EvalContext ctx)
        {
            if (a.Kind == ValueKind.Number && b.Kind == ValueKind.Number)
                return a.Number.CompareTo(b.Number);
            bool ba, bb; CellValue err = CellValue.Empty;
            if (EvalUtil.TryBool(a, ctx, out ba, out err) && EvalUtil.TryBool(b, ctx, out bb, out err))
                return ba.CompareTo(bb);
            return EvalUtil.TextComparer.Compare(a.ToDisplayString(), b.ToDisplayString());
        }

        private static CellValue FnUnique(FunctionNode n, EvalContext ctx)
        {
            if (WrongArgs(n, 1, 2)) return CellValue.FromError(Errors.Value);
            CellValue source = Arg(n, 0, ctx);
            if (source.IsError) return source;
            Matrix m = ToMatrix(source, ctx);
            HashSet<string> seen = new HashSet<string>(EvalUtil.TextComparer);
            Matrix result = new Matrix { Rows = 0, Cols = m.Cols };
            for (int r = 0; r < m.Rows; r++)
            {
                StringBuilder key = new StringBuilder();
                for (int c = 0; c < m.Cols; c++)
                {
                    key.Append(m.At(r, c).Kind).Append(':')
                        .Append(m.At(r, c).ToDisplayString()).Append('\u001f');
                }
                if (!seen.Add(key.ToString())) continue;
                result.Rows++;
                for (int c = 0; c < m.Cols; c++) result.Cells.Add(m.At(r, c));
            }
            return FromMatrix(result);
        }

        private static CellValue FnSequence(FunctionNode n, EvalContext ctx)
        {
            if (WrongArgs(n, 1, 4)) return CellValue.FromError(Errors.Value);
            double rowsD, colsD = 1, startD = 1, stepD = 1;
            CellValue err = CellValue.Empty;
            if (!GetNumber(n, 0, ctx, out rowsD, out err)) return err;
            if (n.Args.Count >= 2 && !GetNumber(n, 1, ctx, out colsD, out err)) return err;
            if (n.Args.Count >= 3 && !GetNumber(n, 2, ctx, out startD, out err)) return err;
            if (n.Args.Count >= 4 && !GetNumber(n, 3, ctx, out stepD, out err)) return err;
            int rows = (int)Math.Truncate(rowsD);
            int cols = (int)Math.Truncate(colsD);
            if (rows < 1 || cols < 1 || (long)rows * cols > 100000) return CellValue.FromError(Errors.Value);
            Matrix m = new Matrix { Rows = rows, Cols = cols };
            double value = startD;
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < cols; c++)
                {
                    m.Cells.Add(CellValue.FromNumber(value));
                    value += stepD;
                }
            return FromMatrix(m);
        }

        private static CellValue FnLet(FunctionNode n, EvalContext ctx)
        {
            if (n.Args.Count < 3 || n.Args.Count % 2 == 0) return CellValue.FromError(Errors.Value);
            int pairs = (n.Args.Count - 1) / 2;
            Dictionary<string, CellValue> previous = new Dictionary<string, CellValue>(StringComparer.OrdinalIgnoreCase);
            List<string> assigned = new List<string>();
            for (int i = 0; i < pairs; i++)
            {
                NameNode nameNode = n.Args[i * 2] as NameNode;
                if (nameNode == null) return CellValue.FromError(Errors.Name);
                string name = nameNode.Name;
                CellValue value = n.Args[i * 2 + 1].Eval(ctx);
                if (value.IsError) return value;
                if (!previous.ContainsKey(name)) previous[name] = ctx.Variables.ContainsKey(name)
                    ? ctx.Variables[name] : CellValue.Empty;
                ctx.Variables[name] = value;
                assigned.Add(name);
            }
            CellValue result;
            try { result = n.Args[n.Args.Count - 1].Eval(ctx); }
            finally
            {
                foreach (string name in assigned)
                    if (previous.ContainsKey(name)) ctx.Variables[name] = previous[name];
            }
            return result;
        }

        private static CellValue FnTakeDrop(FunctionNode n, EvalContext ctx, bool take)
        {
            if (WrongArgs(n, 2, 3)) return CellValue.FromError(Errors.Value);
            CellValue source = Arg(n, 0, ctx);
            if (source.IsError) return source;
            Matrix m = ToMatrix(source, ctx);
            double countD; CellValue err = CellValue.Empty;
            if (!GetNumber(n, 1, ctx, out countD, out err)) return err;
            int count = (int)Math.Truncate(countD);
            int start = 0, end = m.Rows;
            if (take)
            {
                if (count >= 0) end = Math.Min(m.Rows, count);
                else start = Math.Max(0, m.Rows + count);
            }
            else
            {
                if (count >= 0) start = Math.Min(m.Rows, count);
                else end = Math.Max(start, m.Rows + count);
            }
            if (end < start) end = start;
            Matrix result = new Matrix { Rows = end - start, Cols = m.Cols };
            for (int r = start; r < end; r++)
                for (int c = 0; c < m.Cols; c++) result.Cells.Add(m.At(r, c));
            return FromMatrix(result);
        }

        private static CellValue FnStack(FunctionNode n, EvalContext ctx, bool vertical)
        {
                        if (n.Args.Count == 0) return CellValue.FromError(Errors.Value);
            List<Matrix> all = new List<Matrix>();
            foreach (FormulaNode arg in n.Args)
            {
                CellValue v = arg.Eval(ctx);
                if (v.IsError) return v;
                all.Add(ToMatrix(v, ctx));
            }
            int rows = 0, cols = 0;
            if (vertical)
            {
                foreach (Matrix m in all) { rows += m.Rows; cols = Math.Max(cols, m.Cols); }
            }
            else
            {
                foreach (Matrix m in all) { cols += m.Cols; rows = Math.Max(rows, m.Rows); }
            }
            if ((long)rows * cols > 100000) return CellValue.FromError(Errors.Value);
            Matrix result = new Matrix { Rows = rows, Cols = cols };
            for (int i = 0; i < result.Rows * result.Cols; i++) result.Cells.Add(CellValue.Empty);
            int rowOffset = 0, colOffset = 0;
            foreach (Matrix m in all)
            {
                int rr = vertical ? rowOffset : 0;
                int cc = vertical ? 0 : colOffset;
                for (int r = 0; r < m.Rows; r++)
                    for (int c = 0; c < m.Cols; c++)
                        result.Cells[(rr + r) * cols + (cc + c)] = m.At(r, c);
                if (vertical) rowOffset += m.Rows; else colOffset += m.Cols;
            }
            return FromMatrix(result);
        }

        private static CellValue FnChoose(FunctionNode n, EvalContext ctx)
        {
            if (n.Args.Count < 2) return CellValue.FromError(Errors.Value);
            double d; CellValue err = CellValue.Empty;
            if (!GetNumber(n, 0, ctx, out d, out err)) return err;
            int idx = (int)Math.Truncate(d);
            if (idx < 1 || idx >= n.Args.Count) return CellValue.FromError(Errors.Value);
            return Arg(n, idx, ctx);
        }

        private static CellValue FnRowColumn(FunctionNode n, EvalContext ctx, bool row)
        {
            if (n.Args.Count == 0)
                return CellValue.FromNumber(row ? ctx.CurrentRow + 1 : ctx.CurrentCol + 1);
            FunctionNode fn = n.Args[0] as FunctionNode;
            RefNode rn = n.Args[0] as RefNode;
            RangeNode rng = n.Args[0] as RangeNode;
            if (rn != null) return CellValue.FromNumber(row ? rn.Row + 1 : rn.Col + 1);
            if (rng != null) return CellValue.FromNumber(row ? rng.R1 + 1 : rng.C1 + 1);
            CellValue v = n.Args[0].Eval(ctx);
            if (v.Kind == ValueKind.Range)
                return CellValue.FromNumber(row ? v.Range.Row1 + 1 : v.Range.Col1 + 1);
            return CellValue.FromError(Errors.Value);
        }

        private static CellValue FnRowsColumns(FunctionNode n, EvalContext ctx, bool rows)
        {
            if (WrongArgs(n, 1, 1)) return CellValue.FromError(Errors.Value);
            CellValue v = Arg(n, 0, ctx);
            if (v.Kind == ValueKind.Range)
                return CellValue.FromNumber(rows ? v.Range.Rows : v.Range.Cols);
            return CellValue.FromNumber(1);
        }

        private static CellValue FnSum(FunctionNode n, EvalContext ctx)
        {
            List<double> nums; CellValue err = CellValue.Empty;
            if (!CollectNumbers(n, ctx, true, out nums, out err)) return err;
            double sum = 0;
            foreach (double d in nums) sum += d;
            return CellValue.FromNumber(sum);
        }

        private static CellValue FnAverage(FunctionNode n, EvalContext ctx)
        {
            List<double> nums; CellValue err = CellValue.Empty;
            if (!CollectNumbers(n, ctx, true, out nums, out err)) return err;
            if (nums.Count == 0) return CellValue.FromError(Errors.Div0);
            double sum = 0;
            foreach (double d in nums) sum += d;
            return CellValue.FromNumber(sum / nums.Count);
        }

        private static CellValue FnMinMax(FunctionNode n, EvalContext ctx, bool max)
        {
            List<double> nums; CellValue err = CellValue.Empty;
            if (!CollectNumbers(n, ctx, true, out nums, out err)) return err;
            if (nums.Count == 0) return CellValue.FromNumber(0);
            double v = nums[0];
            for (int i = 1; i < nums.Count; i++)
            {
                if (max ? nums[i] > v : nums[i] < v) v = nums[i];
            }
            return CellValue.FromNumber(v);
        }

        private static CellValue FnCount(FunctionNode n, EvalContext ctx, bool countAll)
        {
            int count = 0;
            for (int i = 0; i < n.Args.Count; i++)
            {
                CellValue v = n.Args[i].Eval(ctx);
                if (v.Kind == ValueKind.Range)
                {
                    foreach (CellValue cv in RangeValues(v.Range, ctx)) count += CountOne(cv, countAll);
                }
                else if (v.Kind == ValueKind.Array && v.Values != null)
                {
                    foreach (CellValue cv in v.Values) count += CountOne(cv, countAll);
                }
                else if (countAll)
                {
                    if (v.Kind != ValueKind.Empty) count++;
                }
                else if (v.Kind == ValueKind.Number) count++;
                else if (v.Kind == ValueKind.Text)
                {
                    double d;
                    if (NumberParser.TryParse(v.Text, out d) &&
                        !double.IsNaN(d) && !double.IsInfinity(d)) count++;
                }
            }
            return CellValue.FromNumber(count);
        }

        private static int CountOne(CellValue cv, bool countAll)
        {
            if (countAll) return cv.Kind != ValueKind.Empty ? 1 : 0;
            return cv.Kind == ValueKind.Number ? 1 : 0;
        }

        private static CellValue FnCountBlank(FunctionNode n, EvalContext ctx)
        {
            if (WrongArgs(n, 1, 1)) return CellValue.FromError(Errors.Value);
            CellValue v = Arg(n, 0, ctx);
            if (v.Kind != ValueKind.Range)
                return CellValue.FromNumber(v.Kind == ValueKind.Empty ||
                    (v.Kind == ValueKind.Text && (v.Text ?? "").Length == 0) ? 1 : 0);
            RangeRef full = v.Range;
            int fr1 = Math.Min(full.Row1, full.Row2), fr2 = Math.Max(full.Row1, full.Row2);
            int fc1 = Math.Min(full.Col1, full.Col2), fc2 = Math.Max(full.Col1, full.Col2);
            long total = (long)(fr2 - fr1 + 1) * (fc2 - fc1 + 1);
            RangeRef r = ClampRange(full);
            long filled = 0;
            for (int row = r.Row1; row <= r.Row2; row++)
            for (int col = r.Col1; col <= r.Col2; col++)
            {
                CellValue cv = ctx.GetCell(r.Sheet, row, col);
                if (!(cv.Kind == ValueKind.Empty ||
                      (cv.Kind == ValueKind.Text && (cv.Text ?? "").Length == 0))) filled++;
            }
            return CellValue.FromNumber(total - filled);
        }

        private static CellValue FnMedian(FunctionNode n, EvalContext ctx)
        {
            List<double> nums; CellValue err = CellValue.Empty;
            if (!CollectNumbers(n, ctx, true, out nums, out err)) return err;
            if (nums.Count == 0) return CellValue.FromError(Errors.Num);
            nums.Sort();
            int mid = nums.Count / 2;
            if ((nums.Count % 2) == 1) return CellValue.FromNumber(nums[mid]);
            return CellValue.FromNumber((nums[mid - 1] + nums[mid]) / 2.0);
        }

        private static CellValue FnVariance(FunctionNode n, EvalContext ctx, string kind)
        {
            List<double> nums; CellValue err = CellValue.Empty;
            if (!CollectNumbers(n, ctx, true, out nums, out err)) return err;
            bool population = kind == "STDEVP" || kind == "VARP";
            if (nums.Count < (population ? 1 : 2)) return CellValue.FromError(Errors.Div0);
            double mean = 0;
            foreach (double d in nums) mean += d;
            mean /= nums.Count;
            double sum = 0;
            foreach (double d in nums) { double diff = d - mean; sum += diff * diff; }
            double variance = sum / (population ? nums.Count : nums.Count - 1);
            if (kind.StartsWith("STDEV", StringComparison.Ordinal)) return CellValue.FromNumber(Math.Sqrt(variance));
            return CellValue.FromNumber(variance);
        }

        private static CellValue FnRound(FunctionNode n, EvalContext ctx, string kind)
        {
            if (WrongArgs(n, 1, 2)) return CellValue.FromError(Errors.Value);
            double d, digits = 0; CellValue err = CellValue.Empty;
            if (!GetNumber(n, 0, ctx, out d, out err)) return err;
            if (n.Args.Count >= 2 && !GetNumber(n, 1, ctx, out digits, out err)) return err;
            int dec = (int)Math.Truncate(digits);
            dec = Math.Max(-15, Math.Min(15, dec));
            double factor = Math.Pow(10, dec);
            double scaled = d * factor;
            double r;
            if (kind == "ROUND") r = Math.Round(scaled, 0, MidpointRounding.AwayFromZero);
            else if (kind == "ROUNDUP") r = scaled >= 0 ? Math.Ceiling(scaled) : Math.Floor(scaled);
            else r = scaled >= 0 ? Math.Floor(scaled) : Math.Ceiling(scaled);
            double result = r / factor;
            if (double.IsNaN(result) || double.IsInfinity(result)) return CellValue.FromError(Errors.Num);
            return CellValue.FromNumber(result);
        }

        private static CellValue FnMRound(FunctionNode n, EvalContext ctx)
        {
            double d, multiple; CellValue err = CellValue.Empty;
            if (WrongArgs(n, 2, 2) || !GetNumber(n, 0, ctx, out d, out err) || !GetNumber(n, 1, ctx, out multiple, out err))
                return err.IsError ? err : CellValue.FromError(Errors.Value);
            if (multiple == 0) return CellValue.FromError(Errors.Div0);
            if ((d > 0) != (multiple > 0)) return CellValue.FromError(Errors.Num);
            return CellValue.FromNumber(Math.Round(d / multiple, 0, MidpointRounding.AwayFromZero) * multiple);
        }

        private static CellValue FnCombin(FunctionNode n, EvalContext ctx)
        {
            double nd, kd; CellValue err = CellValue.Empty;
            if (WrongArgs(n, 2, 2) || !GetNumber(n, 0, ctx, out nd, out err) ||
                !GetNumber(n, 1, ctx, out kd, out err)) return err;
            long n0 = (long)Math.Truncate(nd), k0 = (long)Math.Truncate(kd);
            if (n0 < 0 || k0 < 0 || k0 > n0 || n0 > 1000) return CellValue.FromError(Errors.Num);
            double result = 1;
            for (long i = 1; i <= k0; i++)
            {
                result = result * (n0 - k0 + i) / i;
                if (double.IsNaN(result) || double.IsInfinity(result)) return CellValue.FromError(Errors.Num);
            }
            return CellValue.FromNumber(Math.Round(result, 0, MidpointRounding.AwayFromZero));
        }

        private static CellValue FnEvenOdd(FunctionNode n, EvalContext ctx, bool even)
        {
            double d; CellValue err = CellValue.Empty;
            if (WrongArgs(n, 1, 1) || !GetNumber(n, 0, ctx, out d, out err)) return err;
            double a = Math.Abs(d);
            double r = Math.Ceiling(a / 2.0) * 2.0;
            if (even)
            {
                if (Math.Abs(a - Math.Truncate(a)) < 1e-12 && ((long)Math.Truncate(a) % 2) == 0) r = a;
            }
            else
            {
                r = Math.Ceiling((a - 1) / 2.0) * 2.0 + 1.0;
                if (Math.Abs(a - Math.Truncate(a)) < 1e-12 && ((long)Math.Truncate(a) % 2) == 1) r = a;
            }
            return CellValue.FromNumber(d < 0 ? -r : r);
        }

        private static CellValue FnFixed(FunctionNode n, EvalContext ctx)
        {
            double d, digits = 2;
            CellValue err = CellValue.Empty;
            if (WrongArgs(n, 1, 3) || !GetNumber(n, 0, ctx, out d, out err)) return err;
            if (n.Args.Count >= 2 && !GetNumber(n, 1, ctx, out digits, out err)) return err;
            bool noCommas = false;
            if (n.Args.Count >= 3 && !GetBool(n, 2, ctx, out noCommas, out err)) return err;
            int dec = Math.Max(-15, Math.Min(15, (int)Math.Truncate(digits)));
            double rounded = d;
            if (dec >= 0) rounded = Math.Round(d, dec, MidpointRounding.AwayFromZero);
            else
            {
                double factor = Math.Pow(10, -dec);
                rounded = Math.Round(d / factor, 0, MidpointRounding.AwayFromZero) * factor;
                dec = 0;
            }
            if (double.IsNaN(rounded) || double.IsInfinity(rounded))
                return CellValue.FromError(Errors.Num);
            return CellValue.FromText(NumberFormatter.FormatNumber(rounded, dec, !noCommas));
        }

        private static CellValue FnUnaryMath(FunctionNode n, EvalContext ctx, string kind)
        {
            double d; CellValue err = CellValue.Empty;
            if (WrongArgs(n, 1, 1) || !GetNumber(n, 0, ctx, out d, out err))
                return err.IsError ? err : CellValue.FromError(Errors.Value);
            double r;
            switch (kind)
            {
                case "INT": r = Math.Floor(d); break;
                case "ABS": r = Math.Abs(d); break;
                case "SIGN": r = Math.Sign(d); break;
                case "SQRT":
                    if (d < 0) return CellValue.FromError(Errors.Num);
                    r = Math.Sqrt(d); break;
                case "EXP": r = Math.Exp(d); break;
                case "LN":
                    if (d <= 0) return CellValue.FromError(Errors.Num);
                    r = Math.Log(d); break;
                case "LOG10":
                    if (d <= 0) return CellValue.FromError(Errors.Num);
                    r = Math.Log10(d); break;
                default: return CellValue.FromError(Errors.Value);
            }
            if (double.IsNaN(r) || double.IsInfinity(r)) return CellValue.FromError(Errors.Num);
            return CellValue.FromNumber(r);
        }

        private static CellValue FnTrunc(FunctionNode n, EvalContext ctx)
        {
            double d, digits = 0; CellValue err = CellValue.Empty;
            if (WrongArgs(n, 1, 2) || !GetNumber(n, 0, ctx, out d, out err)) return err.IsError ? err : CellValue.FromError(Errors.Value);
            if (n.Args.Count >= 2 && !GetNumber(n, 1, ctx, out digits, out err)) return err;
            int dec = Math.Max(-15, Math.Min(15, (int)Math.Truncate(digits)));
            double factor = Math.Pow(10, dec);
            double result = Math.Truncate(d * factor) / factor;
            if (double.IsNaN(result) || double.IsInfinity(result)) return CellValue.FromError(Errors.Num);
            return CellValue.FromNumber(result);
        }

        private static CellValue FnLog(FunctionNode n, EvalContext ctx)
        {
            double d, baseValue = 10; CellValue err = CellValue.Empty;
            if (WrongArgs(n, 1, 2) || !GetNumber(n, 0, ctx, out d, out err)) return err.IsError ? err : CellValue.FromError(Errors.Value);
            if (n.Args.Count >= 2 && !GetNumber(n, 1, ctx, out baseValue, out err)) return err;
            if (d <= 0 || baseValue <= 0 || baseValue == 1) return CellValue.FromError(Errors.Num);
            return CellValue.FromNumber(Math.Log(d, baseValue));
        }

        private static CellValue FnMod(FunctionNode n, EvalContext ctx)
        {
            double a, b; CellValue err = CellValue.Empty;
            if (WrongArgs(n, 2, 2) || !GetNumber(n, 0, ctx, out a, out err) || !GetNumber(n, 1, ctx, out b, out err))
                return err.IsError ? err : CellValue.FromError(Errors.Value);
            if (b == 0) return CellValue.FromError(Errors.Div0);
            return CellValue.FromNumber(a - b * Math.Floor(a / b));
        }

        private static CellValue FnPower(FunctionNode n, EvalContext ctx)
        {
            double a, b; CellValue err = CellValue.Empty;
            if (WrongArgs(n, 2, 2) || !GetNumber(n, 0, ctx, out a, out err) || !GetNumber(n, 1, ctx, out b, out err))
                return err.IsError ? err : CellValue.FromError(Errors.Value);
            double r = Math.Pow(a, b);
            if (double.IsNaN(r) || double.IsInfinity(r)) return CellValue.FromError(Errors.Num);
            return CellValue.FromNumber(r);
        }

        private static CellValue FnRandBetween(FunctionNode n, EvalContext ctx)
        {
            double a, b; CellValue err = CellValue.Empty;
            if (WrongArgs(n, 2, 2) || !GetNumber(n, 0, ctx, out a, out err) || !GetNumber(n, 1, ctx, out b, out err))
                return err.IsError ? err : CellValue.FromError(Errors.Value);
            double loD = Math.Ceiling(a), hiD = Math.Floor(b);
            if (loD > hiD || loD < int.MinValue || hiD > int.MaxValue || hiD - loD > int.MaxValue)
                return CellValue.FromError(Errors.Num);
            long lo = (long)loD, hi = (long)hiD;
            if (lo == hi) return CellValue.FromNumber(lo);
            double span = (double)(hi - lo + 1);
            return CellValue.FromNumber(lo + Math.Floor(NextRandomDouble() * span));
        }

        private static CellValue FnCeilingFloor(FunctionNode n, EvalContext ctx, bool ceiling)
        {
            double d, sig; CellValue err = CellValue.Empty;
            if (WrongArgs(n, 2, 2) || !GetNumber(n, 0, ctx, out d, out err) || !GetNumber(n, 1, ctx, out sig, out err))
                return err.IsError ? err : CellValue.FromError(Errors.Value);
            if (sig == 0) return CellValue.FromNumber(0);
            double r = ceiling ? Math.Ceiling(d / sig) * sig : Math.Floor(d / sig) * sig;
            return CellValue.FromNumber(r);
        }

        private static CellValue FnSumProduct(FunctionNode n, EvalContext ctx)
        {
            if (n.Args.Count == 0) return CellValue.FromError(Errors.Value);
            List<CellValue> vals = new List<CellValue>();
            foreach (FormulaNode node in n.Args) vals.Add(node.Eval(ctx));
            bool hasRange = false;
            int rows = 1, cols = 1;
            foreach (CellValue v in vals)
            {
                if (v.IsError) return v;
                if (v.Kind == ValueKind.Range)
                {
                    RangeRef rr = ClampRange(v.Range);
                    hasRange = true; rows = rr.Rows; cols = rr.Cols; break;
                }
            }
            if (!hasRange)
            {
                double product = 1;
                foreach (CellValue v in vals)
                {
                    double d; CellValue err = CellValue.Empty;
                    if (!EvalUtil.TryNumber(v, ctx, out d, out err)) return err;
                    product *= d;
                }
                return CellValue.FromNumber(product);
            }
            double sum = 0;
            for (int row = 0; row < rows; row++)
            {
                for (int col = 0; col < cols; col++)
                {
                    double product = 1;
                    bool bad = false;
                    foreach (CellValue v in vals)
                    {
                        double d = 0;
                        if (v.Kind == ValueKind.Range)
                        {
                            RangeRef rr = ClampRange(v.Range);
                            if (rr.Rows != rows || rr.Cols != cols) return CellValue.FromError(Errors.Value);
                            CellValue cv = ctx.GetCell(rr.Sheet, rr.Row1 + row, rr.Col1 + col);
                            if (cv.IsError) return cv;
                            if (cv.Kind == ValueKind.Number) d = cv.Number;
                        }
                        else
                        {
                            CellValue err = CellValue.Empty;
                            if (!EvalUtil.TryNumber(v, ctx, out d, out err)) return err;
                        }
                        product *= d;
                    }
                    if (!bad) sum += product;
                }
            }
            return CellValue.FromNumber(sum);
        }

        private const int AggregateIndexThreshold = 512;
        private const int AggregateIndexMaxCells = 200000;
        private static readonly List<int> EmptyPositions = new List<int>();

        /// <summary>
        /// Posiciones del rango que pueden casar con un criterio de igualdad, o
        /// null si el criterio no es indexable (comodines, &lt;&gt;, etc.). El
        /// índice se construye una vez por pasada y convierte el barrido de cada
        /// SUMAR.SI/CONTAR.SI en una búsqueda directa.
        /// </summary>
        private static List<int> MatchPositions(EvalContext ctx, RangeRef r, Criteria criteria)
        {
            bool numericKey;
            string key;
            if (!criteria.TryIndexKey(out numericKey, out key)) return null;
            long area = (long)(r.Row2 - r.Row1 + 1) * (r.Col2 - r.Col1 + 1);
            if (area < AggregateIndexThreshold || area > AggregateIndexMaxCells) return null;
            string cacheKey = "ci|" + (r.Sheet == null ? "" : r.Sheet.Name) + "|" +
                r.Row1 + "," + r.Col1 + "," + r.Row2 + "," + r.Col2 + "|" + (numericKey ? "n" : "t");
            Dictionary<string, List<int>> index = ctx.ValueIndex(cacheKey,
                delegate { return BuildAggregateIndex(ctx, r, numericKey); }, 32);
            if (index == null) return null;
            List<int> list;
            return index.TryGetValue(key, out list) ? list : EmptyPositions;
        }

        /// <summary>
        /// Construye el índice del rango con la misma proyección que usa el
        /// criterio: numérica (número, vacío como 0, lógico como 1/0) o textual
        /// (texto tal cual, número formateado, VERDADERO/FALSO).
        /// </summary>
        private static Dictionary<string, List<int>> BuildAggregateIndex(EvalContext ctx, RangeRef r, bool numeric)
        {
            Dictionary<string, List<int>> index = new Dictionary<string, List<int>>(EvalUtil.TextComparer);
            int flat = 0;
            int cols = r.Col2 - r.Col1 + 1;
            for (int row = r.Row1; row <= r.Row2; row++)
            {
                for (int col = r.Col1; col <= r.Col2; col++)
                {
                    CellValue v = ctx.GetCell(r.Sheet, row, col);
                    string key = null;
                    if (!v.IsError)
                    {
                        if (numeric)
                        {
                            double d = double.NaN;
                            if (v.Kind == ValueKind.Number) d = v.Number;
                            else if (v.Kind == ValueKind.Empty) d = 0;
                            else if (v.Kind == ValueKind.Bool) d = v.Bool ? 1 : 0;
                            if (!double.IsNaN(d))
                            {
                                double canonical = EvalUtil.Canonical(d);
                                if (canonical == 0) canonical = 0;
                                key = "n" + canonical.ToString("R", CultureInfo.InvariantCulture);
                            }
                        }
                        else
                        {
                            string text;
                            if (v.Kind == ValueKind.Text) text = v.Text ?? "";
                            else if (v.Kind == ValueKind.Empty) text = "";
                            else if (v.Kind == ValueKind.Number) text = NumberFormatter.FormatGeneral(v.Number);
                            else text = v.Bool ? "VERDADERO" : "FALSO";
                            key = "t" + text;
                        }
                    }
                    if (key != null)
                    {
                        List<int> list;
                        if (!index.TryGetValue(key, out list))
                        {
                            list = new List<int>(4);
                            index[key] = list;
                        }
                        list.Add(flat);
                    }
                    flat++;
                }
            }
            return index;
        }

        private static CellValue FnConditionalAggregate(FunctionNode n, EvalContext ctx, int kind)
        {
            int min = kind == 1 ? 2 : 2;
            int max = kind == 1 ? 2 : 3;
            if (WrongArgs(n, min, max)) return CellValue.FromError(Errors.Value);
            CellValue critRangeValue = Arg(n, 0, ctx);
            if (critRangeValue.IsError) return critRangeValue;
            if (critRangeValue.Kind != ValueKind.Range) return CellValue.FromError(Errors.Value);
            CellValue criteriaValue = Arg(n, 1, ctx);
            Criteria criteria = new Criteria(criteriaValue);
            RangeRef cr = ClampRange(critRangeValue.Range);
            RangeRef sr = cr;
            if (kind != 1 && n.Args.Count >= 3)
            {
                CellValue sv = Arg(n, 2, ctx);
                if (sv.Kind != ValueKind.Range) return CellValue.FromError(Errors.Value);
                sr = ClampRange(sv.Range);
            }
            double sum = 0;
            int matches = 0;
            int numeric = 0;
            int cols = cr.Col2 - cr.Col1 + 1;
            List<int> positions = MatchPositions(ctx, cr, criteria);
            if (positions != null)
            {
                for (int i = 0; i < positions.Count; i++)
                {
                    int flat = positions[i];
                    int row = cr.Row1 + flat / cols;
                    int col = cr.Col1 + flat % cols;
                    CellValue cv = ctx.GetCell(cr.Sheet, row, col);
                    if (cv.IsError) continue;
                    if (!criteria.Matches(cv)) continue;
                    matches++;
                    if (kind == 1) continue;
                    int srRow = sr.Row1 + (row - cr.Row1);
                    int srCol = sr.Col1 + (col - cr.Col1);
                    if (srRow > sr.Row2 || srCol > sr.Col2) continue;
                    CellValue sv = ctx.GetCell(sr.Sheet, srRow, srCol);
                    if (sv.IsError) return sv;
                    if (sv.Kind == ValueKind.Number) { sum += sv.Number; numeric++; }
                }
            }
            else
            {
                for (int row = cr.Row1; row <= cr.Row2; row++)
                {
                    for (int col = cr.Col1; col <= cr.Col2; col++)
                    {
                        CellValue cv = ctx.GetCell(cr.Sheet, row, col);
                        if (cv.IsError) continue;
                        if (!criteria.Matches(cv)) continue;
                        matches++;
                        if (kind == 1) continue;
                        int srRow = sr.Row1 + (row - cr.Row1);
                        int srCol = sr.Col1 + (col - cr.Col1);
                        if (srRow > sr.Row2 || srCol > sr.Col2) continue;
                        CellValue sv = ctx.GetCell(sr.Sheet, srRow, srCol);
                        if (sv.IsError) return sv;
                        if (sv.Kind == ValueKind.Number) { sum += sv.Number; numeric++; }
                    }
                }
            }
            if (kind == 1) return CellValue.FromNumber(matches);
            if (kind == 2)
            {
                if (numeric == 0) return CellValue.FromError(Errors.Div0);
                return CellValue.FromNumber(sum / numeric);
            }
            return CellValue.FromNumber(sum);
        }

        private static CellValue FnMultiAggregate(FunctionNode n, EvalContext ctx, int kind)
        {
            bool countOnly = kind == 1;
            int min = countOnly ? 2 : 3;
            if (WrongArgs(n, min, -1)) return CellValue.FromError(Errors.Value);
            int criteriaStart = countOnly ? 0 : 1;
            int pairs = n.Args.Count - criteriaStart;
            if (pairs < 2 || (pairs % 2) != 0) return CellValue.FromError(Errors.Value);

            RangeRef sumRange = default(RangeRef);
            if (!countOnly)
            {
                CellValue sv = Arg(n, 0, ctx);
                if (sv.IsError) return sv;
                if (sv.Kind != ValueKind.Range) return CellValue.FromError(Errors.Value);
                sumRange = ClampRange(sv.Range);
            }

            List<RangeRef> ranges = new List<RangeRef>();
            List<Criteria> criteria = new List<Criteria>();
            for (int i = criteriaStart; i < n.Args.Count; i += 2)
            {
                CellValue rv = Arg(n, i, ctx);
                if (rv.IsError) return rv;
                if (rv.Kind != ValueKind.Range) return CellValue.FromError(Errors.Value);
                RangeRef rr = ClampRange(rv.Range);
                if (ranges.Count > 0 && (rr.Rows != ranges[0].Rows || rr.Cols != ranges[0].Cols))
                    return CellValue.FromError(Errors.Value);
                ranges.Add(rr);
                criteria.Add(new Criteria(Arg(n, i + 1, ctx)));
            }
            if (!countOnly && (sumRange.Rows != ranges[0].Rows || sumRange.Cols != ranges[0].Cols))
                return CellValue.FromError(Errors.Value);

            double sum = 0, minValue = double.MaxValue, maxValue = double.MinValue;
            int matches = 0, numeric = 0;
            RangeRef cr = ranges[0];
            // Con criterios de igualdad se parte de la lista más corta y se
            // comprueban los demás encima: deja de recorrerse el rango entero por
            // cada fila.
            List<int> candidates = null;
            for (int k = 0; k < ranges.Count; k++)
            {
                List<int> positions = MatchPositions(ctx, ranges[k], criteria[k]);
                if (positions == null) { candidates = null; break; }
                if (candidates == null || positions.Count < candidates.Count) candidates = positions;
            }
            if (candidates != null)
            {
                for (int i = 0; i < candidates.Count; i++)
                {
                    int row = candidates[i] / cr.Cols;
                    int col = candidates[i] % cr.Cols;
                    bool all = true;
                    for (int k = 0; k < ranges.Count; k++)
                    {
                        RangeRef rr = ranges[k];
                        CellValue cv = ctx.GetCell(rr.Sheet, rr.Row1 + row, rr.Col1 + col);
                        if (cv.IsError || !criteria[k].Matches(cv)) { all = false; break; }
                    }
                    if (!all) continue;
                    matches++;
                    if (countOnly) continue;
                    CellValue sv = ctx.GetCell(sumRange.Sheet, sumRange.Row1 + row, sumRange.Col1 + col);
                    if (sv.IsError) return sv;
                    if (sv.Kind != ValueKind.Number) continue;
                    numeric++;
                    sum += sv.Number;
                    if (sv.Number < minValue) minValue = sv.Number;
                    if (sv.Number > maxValue) maxValue = sv.Number;
                }
            }
            else
            {
                for (int row = 0; row < cr.Rows; row++)
                {
                    for (int col = 0; col < cr.Cols; col++)
                    {
                        bool all = true;
                        for (int k = 0; k < ranges.Count; k++)
                        {
                            RangeRef rr = ranges[k];
                            CellValue cv = ctx.GetCell(rr.Sheet, rr.Row1 + row, rr.Col1 + col);
                            if (cv.IsError || !criteria[k].Matches(cv)) { all = false; break; }
                        }
                        if (!all) continue;
                        matches++;
                        if (countOnly) continue;
                        CellValue sv = ctx.GetCell(sumRange.Sheet, sumRange.Row1 + row, sumRange.Col1 + col);
                        if (sv.IsError) return sv;
                        if (sv.Kind != ValueKind.Number) continue;
                        numeric++;
                        sum += sv.Number;
                        if (sv.Number < minValue) minValue = sv.Number;
                        if (sv.Number > maxValue) maxValue = sv.Number;
                    }
                }
            }
            if (kind == 1) return CellValue.FromNumber(matches);
            if (kind == 2)
            {
                if (numeric == 0) return CellValue.FromError(Errors.Div0);
                return CellValue.FromNumber(sum / numeric);
            }
            if (kind == 3) return CellValue.FromNumber(numeric == 0 ? 0 : maxValue);
            if (kind == 4) return CellValue.FromNumber(numeric == 0 ? 0 : minValue);
            return CellValue.FromNumber(sum);
        }

        private static CellValue FnSubtotal(FunctionNode n, EvalContext ctx)
        {
            if (n.Args.Count < 2) return CellValue.FromError(Errors.Value);
            double codeD;
            CellValue err = CellValue.Empty;
            if (!GetNumber(n, 0, ctx, out codeD, out err)) return err;
            int code = (int)Math.Truncate(codeD);
            int fn = code >= 100 ? code - 100 : code;
            if (fn < 1 || fn > 11) return CellValue.FromError(Errors.Value);
            List<double> numbers = new List<double>();
            int nonEmpty = 0;
            for (int i = 1; i < n.Args.Count; i++)
            {
                CellValue v = Arg(n, i, ctx);
                if (v.Kind != ValueKind.Range)
                {
                    if (v.IsError) return v;
                    if (v.Kind != ValueKind.Empty) nonEmpty++;
                    double d;
                    if (EvalUtil.TryNumber(v, ctx, out d, out err)) numbers.Add(d);
                    continue;
                }
                RangeRef r = ClampRange(v.Range);
                for (int row = r.Row1; row <= r.Row2; row++)
                {
                    if ((code >= 100) && r.Sheet.HiddenRows.Contains(row)) continue;
                    for (int col = r.Col1; col <= r.Col2; col++)
                    {
                        CellValue cv = ctx.GetCell(r.Sheet, row, col);
                        if (cv.IsError) continue;
                        if (cv.Kind != ValueKind.Empty) nonEmpty++;
                        if (cv.Kind == ValueKind.Number) numbers.Add(cv.Number);
                    }
                }
            }
            switch (fn)
            {
                case 1:
                    if (numbers.Count == 0) return CellValue.FromError(Errors.Div0);
                    double avg = 0; foreach (double d in numbers) avg += d;
                    return CellValue.FromNumber(avg / numbers.Count);
                case 2: return CellValue.FromNumber(numbers.Count);
                case 3: return CellValue.FromNumber(nonEmpty);
                case 4:
                case 5:
                    if (numbers.Count == 0) return CellValue.FromNumber(0);
                    double best = numbers[0];
                    for (int i = 1; i < numbers.Count; i++)
                        best = fn == 4 ? Math.Max(best, numbers[i]) : Math.Min(best, numbers[i]);
                    return CellValue.FromNumber(best);
                case 6:
                    double product = 1; foreach (double d in numbers) product *= d;
                    return CellValue.FromNumber(numbers.Count == 0 ? 0 : product);
                case 7:
                case 8:
                case 9:
                case 10:
                case 11:
                    {
                        if (fn == 9)
                        {
                            double total = 0; foreach (double d in numbers) total += d;
                            return CellValue.FromNumber(total);
                        }
                        bool sample = fn == 7 || fn == 10;
                        if (numbers.Count < (sample ? 2 : 1)) return CellValue.FromError(Errors.Div0);
                        double mean = 0; foreach (double d in numbers) mean += d;
                        mean /= numbers.Count;
                        double ss = 0; foreach (double d in numbers) { double q = d - mean; ss += q * q; }
                        double variance = ss / (sample ? numbers.Count - 1 : numbers.Count);
                        bool stdev = fn == 7 || fn == 8;
                        return CellValue.FromNumber(stdev ? Math.Sqrt(variance) : variance);
                    }
            }
            return CellValue.FromError(Errors.Value);
        }

        private static CellValue FnAggregate(FunctionNode n, EvalContext ctx)
        {
            if (n.Args.Count < 3) return CellValue.FromError(Errors.Value);
            double fnD, optD; CellValue err = CellValue.Empty;
            if (!GetNumber(n, 0, ctx, out fnD, out err) || !GetNumber(n, 1, ctx, out optD, out err)) return err;
            int fn = (int)Math.Truncate(fnD), options = (int)Math.Truncate(optD);
            if (options < 0 || options > 7) return CellValue.FromError(Errors.Value);
            bool ignoreErrors = (options & 4) != 0;
            bool ignoreHidden = (options & 1) != 0;
            List<double> nums = new List<double>();
            int nonEmpty = 0;
            for (int i = 2; i < n.Args.Count; i++)
            {
                CellValue v = Arg(n, i, ctx);
                if (v.Kind != ValueKind.Range)
                {
                    if (v.IsError && !ignoreErrors) return v;
                    if (v.Kind != ValueKind.Empty) nonEmpty++;
                    if (v.Kind == ValueKind.Number) nums.Add(v.Number);
                    continue;
                }
                RangeRef r = ClampRange(v.Range);
                for (int row = r.Row1; row <= r.Row2; row++)
                {
                    if (ignoreHidden && r.Sheet.HiddenRows.Contains(row)) continue;
                    for (int col = r.Col1; col <= r.Col2; col++)
                    {
                        CellValue cv = ctx.GetCell(r.Sheet, row, col);
                        if (cv.IsError) { if (ignoreErrors) continue; return cv; }
                        if (cv.Kind != ValueKind.Empty) nonEmpty++;
                        if (cv.Kind == ValueKind.Number) nums.Add(cv.Number);
                    }
                }
            }
            switch (fn)
            {
                case 1: return nums.Count == 0 ? CellValue.FromError(Errors.Div0)
                    : CellValue.FromNumber(nums.Sum() / nums.Count);
                case 2: return CellValue.FromNumber(nums.Count);
                case 3: return CellValue.FromNumber(nonEmpty);
                case 4: return nums.Count == 0 ? CellValue.FromNumber(0) : CellValue.FromNumber(nums.Max());
                case 5: return nums.Count == 0 ? CellValue.FromNumber(0) : CellValue.FromNumber(nums.Min());
                case 6:
                    double product = 1; foreach (double d in nums) product *= d;
                    return CellValue.FromNumber(nums.Count == 0 ? 0 : product);
                case 7:
                case 8:
                case 10:
                case 11:
                    {
                        if (nums.Count < ((fn == 7 || fn == 10) ? 2 : 1))
                            return CellValue.FromError(Errors.Div0);
                        double mean = nums.Sum() / nums.Count;
                        double ss = 0; foreach (double d in nums) { double q = d - mean; ss += q * q; }
                        double variance = ss / ((fn == 7 || fn == 10) ? nums.Count - 1 : nums.Count);
                        bool stdev = fn == 7 || fn == 8;
                        return CellValue.FromNumber(stdev ? Math.Sqrt(variance) : variance);
                    }
                case 9: return CellValue.FromNumber(nums.Sum());
                case 12:
                    if (nums.Count == 0) return CellValue.FromError(Errors.Num);
                    nums.Sort();
                    return CellValue.FromNumber(nums.Count % 2 == 1 ? nums[nums.Count / 2]
                        : (nums[nums.Count / 2 - 1] + nums[nums.Count / 2]) / 2.0);
                default: return CellValue.FromError(Errors.Value);
            }
        }

        private static CellValue FnConcat(FunctionNode n, EvalContext ctx)
        {
            StringBuilder sb = new StringBuilder();
            foreach (FormulaNode node in n.Args)
            {
                CellValue v = node.Eval(ctx);
                if (v.Kind == ValueKind.Range)
                {
                    foreach (CellValue cv in RangeValues(v.Range, ctx))
                    {
                        if (cv.IsError) return cv;
                        if (cv.Kind == ValueKind.Empty) continue;
                        sb.Append(cv.ToDisplayString());

                    }
                }
                else
                {
                    if (v.IsError) return v;
                    if (v.Kind == ValueKind.Empty) continue;
                    CellValue err = CellValue.Empty;
                    string s = EvalUtil.ToText(v, ctx, out err);
                    if (err.IsError) return err;
                    sb.Append(s);

                }
            }
        return CellValue.FromText(sb.Length > 32767 ? sb.ToString(0, 32767) : sb.ToString());   // Excel recorta al limite de celda
        }

        private static CellValue FnTextJoin(FunctionNode n, EvalContext ctx)
        {
            if (n.Args.Count < 3) return CellValue.FromError(Errors.Value);
            string delim; CellValue err = CellValue.Empty;
            if (!GetText(n, 0, ctx, out delim, out err)) return err;
            bool ignoreEmpty;
            if (!GetBool(n, 1, ctx, out ignoreEmpty, out err)) return err;
            StringBuilder sb = new StringBuilder();
            bool first = true;
            for (int i = 2; i < n.Args.Count; i++)
            {
                CellValue v = Arg(n, i, ctx);
                if (v.Kind == ValueKind.Range)
                {
                    foreach (CellValue cv in RangeValues(v.Range, ctx))
                    {
                        if (cv.IsError) return cv;
                        if (cv.Kind == ValueKind.Empty) { if (ignoreEmpty) continue; }
                        string s = cv.ToDisplayString();
                        if (ignoreEmpty && s.Length == 0) continue;
                        if (!first) sb.Append(delim);
                        sb.Append(s); first = false;
                        if (sb.Length > 32767) return CellValue.FromError(Errors.Value);
                    }
                }
                else
                {
                    if (v.IsError) return v;
                    if (v.Kind == ValueKind.Empty && ignoreEmpty) continue;
                    string s; if (!GetText(n, i, ctx, out s, out err)) return err;
                    if (ignoreEmpty && s.Length == 0) continue;
                    if (!first) sb.Append(delim);
                    sb.Append(s); first = false;
                    if (sb.Length > 32767) return CellValue.FromError(Errors.Value);
                }
            }
            return CellValue.FromText(sb.ToString());
        }

        private static CellValue FnTextBeforeAfter(FunctionNode n, EvalContext ctx, bool before)
        {
            if (WrongArgs(n, 2, 6)) return CellValue.FromError(Errors.Value);
            string text, delimiter; CellValue err = CellValue.Empty;
            if (!GetText(n, 0, ctx, out text, out err)) return err;
            if (!GetText(n, 1, ctx, out delimiter, out err)) return err;
            int instance = 1;
            if (n.Args.Count >= 3)
            {
                double d;
                if (!GetNumber(n, 2, ctx, out d, out err)) return err;
                instance = (int)Math.Truncate(d);
            }
            bool caseInsensitive = false;
            if (n.Args.Count >= 4)
            {
                double d;
                if (!GetNumber(n, 3, ctx, out d, out err)) return err;
                caseInsensitive = ((int)Math.Truncate(d) & 1) == 0;
            }
            StringComparison cmp = caseInsensitive ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
            int pos = -1, start = 0;
            int count = Math.Max(1, Math.Abs(instance));
            for (int i = 0; i < count; i++)
            {
                pos = text.IndexOf(delimiter, start, cmp);
                if (pos < 0) break;
                start = pos + Math.Max(1, delimiter.Length);
            }
            if (pos < 0)
            {
                if (n.Args.Count >= 6) return Arg(n, 5, ctx);
                return CellValue.FromError(Errors.NA);
            }
            return CellValue.FromText(before ? text.Substring(0, pos)
                                             : text.Substring(pos + delimiter.Length));
        }

        private static CellValue FnTextLength(FunctionNode n, EvalContext ctx)
        {
            string s; CellValue err = CellValue.Empty;
            if (WrongArgs(n, 1, 1) || !GetText(n, 0, ctx, out s, out err)) return err.IsError ? err : CellValue.FromError(Errors.Value);
            return CellValue.FromNumber(s.Length);
        }

        private static CellValue FnLeftRight(FunctionNode n, EvalContext ctx, bool left)
        {
            if (WrongArgs(n, 1, 2)) return CellValue.FromError(Errors.Value);
            string s; CellValue err = CellValue.Empty;
            if (!GetText(n, 0, ctx, out s, out err)) return err;
            double count = 1;
            if (n.Args.Count >= 2 && !GetNumber(n, 1, ctx, out count, out err)) return err;
            int c = (int)Math.Truncate(count);
            if (c < 0) return CellValue.FromError(Errors.Value);
            if (c >= s.Length) return CellValue.FromText(s);
            return CellValue.FromText(left ? s.Substring(0, c) : s.Substring(s.Length - c));
        }

        private static CellValue FnMid(FunctionNode n, EvalContext ctx)
        {
            string s; CellValue err = CellValue.Empty; double start, count;
            if (WrongArgs(n, 3, 3) || !GetText(n, 0, ctx, out s, out err) ||
                !GetNumber(n, 1, ctx, out start, out err) || !GetNumber(n, 2, ctx, out count, out err))
                return err.IsError ? err : CellValue.FromError(Errors.Value);
            int st = (int)Math.Truncate(start);
            int ct = (int)Math.Truncate(count);
            if (st < 1 || ct < 0) return CellValue.FromError(Errors.Value);
            if (st > s.Length) return CellValue.FromText("");
            int len = Math.Min(ct, s.Length - (st - 1));
            return CellValue.FromText(s.Substring(st - 1, len));
        }

        private static CellValue FnUpperLower(FunctionNode n, EvalContext ctx, bool upper)
        {
            string s; CellValue err = CellValue.Empty;
            if (WrongArgs(n, 1, 1) || !GetText(n, 0, ctx, out s, out err)) return err.IsError ? err : CellValue.FromError(Errors.Value);
            return CellValue.FromText(upper ? s.ToUpper(CultureInfo.CurrentCulture) : s.ToLower(CultureInfo.CurrentCulture));
        }

        private static CellValue FnTrim(FunctionNode n, EvalContext ctx)
        {
            string s; CellValue err = CellValue.Empty;
            if (WrongArgs(n, 1, 1) || !GetText(n, 0, ctx, out s, out err)) return err.IsError ? err : CellValue.FromError(Errors.Value);
            StringBuilder sb = new StringBuilder();
            bool lastSpace = false;
            foreach (char ch in s.Trim())
            {
                if (ch == ' ')
                {
                    if (!lastSpace) sb.Append(ch);
                    lastSpace = true;
                }
                else
                {
                    sb.Append(ch);
                    lastSpace = false;
                }
            }
            return CellValue.FromText(sb.ToString());
        }

        private static CellValue FnProper(FunctionNode n, EvalContext ctx)
        {
            string s; CellValue err = CellValue.Empty;
            if (WrongArgs(n, 1, 1) || !GetText(n, 0, ctx, out s, out err)) return err.IsError ? err : CellValue.FromError(Errors.Value);
            StringBuilder sb = new StringBuilder(s.Length);
            bool newWord = true;
            foreach (char ch in s)
            {
                if (char.IsLetter(ch))
                {
                    sb.Append(newWord ? char.ToUpper(ch, CultureInfo.CurrentCulture) : char.ToLower(ch, CultureInfo.CurrentCulture));
                    newWord = false;
                }
                else
                {
                    sb.Append(ch);
                    newWord = true;
                }
            }
            return CellValue.FromText(sb.ToString());
        }

        private static CellValue FnFormulaText(FunctionNode n, EvalContext ctx)
        {
            if (WrongArgs(n, 1, 1)) return CellValue.FromError(Errors.Value);
            Cell cell = null;
            RefNode rn = n.Args.Count > 0 ? n.Args[0] as RefNode : null;
            if (rn != null)
            {
                Sheet sh = ctx.ResolveSheet(rn.SheetName);
                if (sh != null) cell = sh.GetCell(rn.Row, rn.Col);
            }
            if (cell == null)
            {
                CellValue v = Arg(n, 0, ctx);
                if (v.Kind == ValueKind.Range && v.Range != null &&
                    v.Range.Row1 == v.Range.Row2 && v.Range.Col1 == v.Range.Col2)
                    cell = v.Range.Sheet.GetCell(v.Range.Row1, v.Range.Col1);
            }
            if (cell == null || !cell.IsFormula || string.IsNullOrEmpty(cell.Raw))
                return CellValue.FromError(Errors.NA);
            return CellValue.FromText(cell.Raw.StartsWith("=", StringComparison.Ordinal)
                ? cell.Raw : "=" + cell.Raw);
        }

        private static CellValue FnText(FunctionNode n, EvalContext ctx)
        {
            double d; string fmt; CellValue err = CellValue.Empty;
            if (WrongArgs(n, 2, 2) || !GetNumber(n, 0, ctx, out d, out err) || !GetText(n, 1, ctx, out fmt, out err))
                return err.IsError ? err : CellValue.FromError(Errors.Value);
            string lower = fmt.ToLowerInvariant();
            CellStyle st = new CellStyle();
            bool dateLike = lower.IndexOf("yy", StringComparison.Ordinal) >= 0 ||
                            lower.IndexOf("dd", StringComparison.Ordinal) >= 0 ||
                            lower.IndexOf("ddd", StringComparison.Ordinal) >= 0 ||
                            lower.IndexOf("mmm", StringComparison.Ordinal) >= 0 ||
                            lower.IndexOf("d/", StringComparison.Ordinal) >= 0 ||
                            lower.IndexOf("d-", StringComparison.Ordinal) >= 0 ||
                            lower.Trim() == "d";
            if (dateLike)
                return CellValue.FromText(ExcelNumberFormat.Format(d, fmt, EvalUtil.DateOffset(ctx)));
            if (lower.IndexOf("hh:") >= 0 || lower.IndexOf("mm:") >= 0)
            {
                st.SetFormatValue(NumberFormatKind.Time);
                return CellValue.FromText(NumberFormatter.Format(CellValue.FromNumber(d), st, EvalUtil.DateOffset(ctx)));
            }
            int decimals = 0;
            int dot = lower.LastIndexOf('.');
            if (dot >= 0)
                for (int i = dot + 1; i < lower.Length && (lower[i] == '0' || lower[i] == '#'); i++) decimals++;
            st.SetDecimalsValue(decimals);
            if (lower.IndexOf('%') >= 0) st.SetFormatValue(NumberFormatKind.Percent);
            else if (lower.IndexOf('$') >= 0) st.SetFormatValue(NumberFormatKind.Currency);
            else if (lower.IndexOf('#') >= 0 || lower.IndexOf('0') >= 0) st.SetFormatValue(NumberFormatKind.Number);
            else return CellValue.FromText(NumberFormatter.FormatGeneral(d));
            return CellValue.FromText(NumberFormatter.Format(CellValue.FromNumber(d), st, EvalUtil.DateOffset(ctx)));
        }

        private static CellValue FnValue(FunctionNode n, EvalContext ctx)
        {
            string s; CellValue err = CellValue.Empty;
            if (WrongArgs(n, 1, 1) || !GetText(n, 0, ctx, out s, out err)) return err.IsError ? err : CellValue.FromError(Errors.Value);
            double d;
            if (NumberParser.TryParse(s, out d)) return CellValue.FromNumber(d);
            DateTime dt;
            if (DateTime.TryParse(s, CultureInfo.CurrentCulture, DateTimeStyles.None, out dt) ||
                DateTime.TryParse(s, CultureInfo.GetCultureInfo("es-CO"), DateTimeStyles.None, out dt) ||
                DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.None, out dt))
                return CellValue.FromNumber(ToSerial(ctx, dt));
            return CellValue.FromError(Errors.Value);
        }

        private static CellValue FnRept(FunctionNode n, EvalContext ctx)
        {
            string s; CellValue err = CellValue.Empty; double times;
            if (WrongArgs(n, 2, 2) || !GetText(n, 0, ctx, out s, out err) || !GetNumber(n, 1, ctx, out times, out err))
                return err.IsError ? err : CellValue.FromError(Errors.Value);
            if (times < 0 || times > 32767) return CellValue.FromError(Errors.Value);
            if (s.Length == 0) return CellValue.FromText("");
            int count = (int)Math.Truncate(times);
            if ((long)s.Length * count > 32767) return CellValue.FromError(Errors.Value);
            StringBuilder sb = new StringBuilder(s.Length * count);
            for (int i = 0; i < count; i++) sb.Append(s);
            return CellValue.FromText(sb.ToString());
        }

        private static CellValue FnSubstitute(FunctionNode n, EvalContext ctx)
        {
            string text, oldText, newText; CellValue err = CellValue.Empty;
            if (WrongArgs(n, 3, 4) || !GetText(n, 0, ctx, out text, out err) ||
                !GetText(n, 1, ctx, out oldText, out err) || !GetText(n, 2, ctx, out newText, out err))
                return err.IsError ? err : CellValue.FromError(Errors.Value);
            if (oldText.Length == 0) return CellValue.FromText(text);
            if (n.Args.Count == 4)
            {
                double inst; 
                if (!GetNumber(n, 3, ctx, out inst, out err)) return err;
                int instance = (int)Math.Truncate(inst);
                if (instance < 1) return CellValue.FromError(Errors.Value);
                int pos = -1, seen = 0;
                for (int i = 0; i <= text.Length - oldText.Length; i++)
                {
                    if (string.CompareOrdinal(text, i, oldText, 0, oldText.Length) == 0)
                    {
                        seen++;
                        if (seen == instance) { pos = i; break; }
                        i += oldText.Length - 1;
                    }
                }
                if (pos < 0) return CellValue.FromText(text);
                return CellValue.FromText(text.Substring(0, pos) + newText + text.Substring(pos + oldText.Length));
            }
            return CellValue.FromText(text.Replace(oldText, newText));
        }

        private static CellValue FnFind(FunctionNode n, EvalContext ctx, bool caseSensitive)
        {
            string find, within; CellValue err = CellValue.Empty; double start = 1;
            if (WrongArgs(n, 2, 3) || !GetText(n, 0, ctx, out find, out err) ||
                !GetText(n, 1, ctx, out within, out err))
                return err.IsError ? err : CellValue.FromError(Errors.Value);
            if (n.Args.Count >= 3 && !GetNumber(n, 2, ctx, out start, out err)) return err;
            int st = (int)Math.Truncate(start);
            if (st < 1 || st > within.Length + 1) return CellValue.FromError(Errors.Value);
            int index = within.IndexOf(find, st - 1,
                caseSensitive ? StringComparison.Ordinal : StringComparison.CurrentCultureIgnoreCase);
            if (index < 0) return CellValue.FromError(Errors.Value);
            return CellValue.FromNumber(index + 1);
        }

        private static CellValue FnExact(FunctionNode n, EvalContext ctx)
        {
            string a, b; CellValue err = CellValue.Empty;
            if (WrongArgs(n, 2, 2) || !GetText(n, 0, ctx, out a, out err) || !GetText(n, 1, ctx, out b, out err))
                return err.IsError ? err : CellValue.FromError(Errors.Value);
            return CellValue.FromBool(string.Equals(a, b, StringComparison.Ordinal));
        }

        private static CellValue FnChar(FunctionNode n, EvalContext ctx)
        {
            double d; CellValue err = CellValue.Empty;
            if (WrongArgs(n, 1, 1) || !GetNumber(n, 0, ctx, out d, out err)) return err.IsError ? err : CellValue.FromError(Errors.Value);
            int code = (int)Math.Truncate(d);
            if (code < 1 || code > 65535) return CellValue.FromError(Errors.Value);
            return CellValue.FromText(((char)code).ToString());
        }

        private static CellValue FnCode(FunctionNode n, EvalContext ctx)
        {
            string s; CellValue err = CellValue.Empty;
            if (WrongArgs(n, 1, 1) || !GetText(n, 0, ctx, out s, out err)) return err.IsError ? err : CellValue.FromError(Errors.Value);
            if (s.Length == 0) return CellValue.FromError(Errors.Value);
            return CellValue.FromNumber((int)s[0]);
        }

        private static bool TryDateAt(double serial, out DateTime dt)
        {
            dt = DateTime.MinValue;
            if (serial < 0 || serial > 2958465) return false;
            try { dt = DateTime.FromOADate(serial < 60 ? serial + 1 : serial); return true; }
            catch { return false; }
        }

        /// <summary>
        /// Serial del libro → fecha. En los libros de 1904 el serial se cuenta
        /// desde el 1/1/1904; se pasa al calendario 1900 solo aquí.
        /// </summary>
        internal static bool TryDate(EvalContext ctx, double serial, out DateTime dt)
        {
            return TryDateAt(serial + EvalUtil.DateOffset(ctx), out dt);
        }

        /// <summary>Fecha → serial del libro (revierte el desplazamiento 1904).</summary>
        internal static double ToSerial(EvalContext ctx, DateTime dt)
        {
            return (dt < new DateTime(1900, 3, 1) ? dt.ToOADate() + 1 : dt.ToOADate()) - EvalUtil.DateOffset(ctx);
        }

        private static CellValue FnDate(FunctionNode n, EvalContext ctx)
        {
            double y, m, d; CellValue err = CellValue.Empty;
            if (WrongArgs(n, 3, 3) || !GetNumber(n, 0, ctx, out y, out err) ||
                !GetNumber(n, 1, ctx, out m, out err) || !GetNumber(n, 2, ctx, out d, out err))
                return err.IsError ? err : CellValue.FromError(Errors.Value);
            int year = (int)Math.Truncate(y);
            int month = (int)Math.Truncate(m);
            int day = (int)Math.Truncate(d);
            if (year < 0 || year > 9999) return CellValue.FromError(Errors.Num);
            if (year < 1900) year += 1900;
            try
            {
                DateTime dt = new DateTime(year, 1, 1).AddMonths(month - 1).AddDays(day - 1);
                return CellValue.FromNumber(ToSerial(ctx, dt));
            }
            catch { return CellValue.FromError(Errors.Num); }
        }

        private static CellValue FnTime(FunctionNode n, EvalContext ctx)
        {
            double h, m, s; CellValue err = CellValue.Empty;
            if (WrongArgs(n, 3, 3) || !GetNumber(n, 0, ctx, out h, out err) ||
                !GetNumber(n, 1, ctx, out m, out err) || !GetNumber(n, 2, ctx, out s, out err))
                return err.IsError ? err : CellValue.FromError(Errors.Value);
            double total = Math.Truncate(h) * 3600 + Math.Truncate(m) * 60 + Math.Truncate(s);
            if (total < 0 || double.IsNaN(total) || double.IsInfinity(total))
                return CellValue.FromError(Errors.Num);
            return CellValue.FromNumber((total % 86400.0) / 86400.0);
        }

        private static CellValue FnTimeValue(FunctionNode n, EvalContext ctx)
        {
            string s; CellValue err = CellValue.Empty;
            if (WrongArgs(n, 1, 1) || !GetText(n, 0, ctx, out s, out err)) return err;
            DateTime dt;
            string[] formats = new string[] { "H:mm", "H:mm:ss", "HH:mm", "HH:mm:ss", "h:mm tt", "h:mm:ss tt" };
            if (DateTime.TryParseExact(s.Trim(), formats, CultureInfo.CurrentCulture,
                DateTimeStyles.None, out dt) ||
                DateTime.TryParseExact(s.Trim(), formats, CultureInfo.GetCultureInfo("es-CO"),
                DateTimeStyles.None, out dt) ||
                DateTime.TryParse(s, CultureInfo.CurrentCulture, DateTimeStyles.None, out dt) ||
                DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.None, out dt))
                return CellValue.FromNumber(dt.TimeOfDay.TotalDays);
            return CellValue.FromError(Errors.Value);
        }

        private static CellValue FnDays(FunctionNode n, EvalContext ctx)
        {
            double end, start; CellValue err = CellValue.Empty;
            if (WrongArgs(n, 2, 2) || !GetNumber(n, 0, ctx, out end, out err) ||
                !GetNumber(n, 1, ctx, out start, out err)) return err;
            DateTime a, b;
            if (!TryDate(ctx, end, out a) || !TryDate(ctx, start, out b)) return CellValue.FromError(Errors.Num);
            return CellValue.FromNumber((a.Date - b.Date).TotalDays);
        }

        private static CellValue FnDateDif(FunctionNode n, EvalContext ctx)
        {
            double start, end; string unit; CellValue err = CellValue.Empty;
            if (WrongArgs(n, 3, 3) || !GetNumber(n, 0, ctx, out start, out err) ||
                !GetNumber(n, 1, ctx, out end, out err) || !GetText(n, 2, ctx, out unit, out err))
                return err;
            DateTime a, b;
            if (!TryDate(ctx, start, out a) || !TryDate(ctx, end, out b) || b < a) return CellValue.FromError(Errors.Num);
            string u = (unit ?? "").Trim().ToUpperInvariant();
            int years = b.Year - a.Year;
            int months = years * 12 + b.Month - a.Month;
            if (b.Day < a.Day) months--;
            int days = (int)(b.Date - a.Date).TotalDays;
            if (u == "Y") return CellValue.FromNumber(months / 12);
            if (u == "M") return CellValue.FromNumber(months);
            if (u == "D") return CellValue.FromNumber(days);
            if (u == "YM") return CellValue.FromNumber(months % 12);
            if (u == "MD")
            {
                int d = b.Day - a.Day;
                if (d < 0)
                {
                    DateTime prev = b.AddMonths(-1);
                    d = (b.Date - new DateTime(prev.Year, prev.Month, a.Day)).Days;
                }
                return CellValue.FromNumber(d);
            }
            if (u == "YD")
            {
                DateTime anniversary = new DateTime(b.Year, a.Month, Math.Min(a.Day, DateTime.DaysInMonth(b.Year, a.Month)));
                if (anniversary > b) anniversary = anniversary.AddYears(-1);
                return CellValue.FromNumber((b.Date - anniversary).Days);
            }
            return CellValue.FromError(Errors.Num);
        }

        private static HashSet<int> HolidaySerials(FunctionNode n, int index, EvalContext ctx)
        {
            HashSet<int> holidays = new HashSet<int>();
            if (index >= n.Args.Count) return holidays;
            CellValue v = Arg(n, index, ctx);
            if (v.Kind == ValueKind.Range)
            {
                foreach (CellValue cv in RangeValues(v.Range, ctx))
                    if (cv.Kind == ValueKind.Number) holidays.Add((int)Math.Floor(cv.Number));
            }
            else if (v.Kind == ValueKind.Number) holidays.Add((int)Math.Floor(v.Number));
            return holidays;
        }

        private static CellValue FnNetworkDays(FunctionNode n, EvalContext ctx)
        {
            if (WrongArgs(n, 2, 3)) return CellValue.FromError(Errors.Value);
            double start, end; CellValue err = CellValue.Empty;
            if (!GetNumber(n, 0, ctx, out start, out err) || !GetNumber(n, 1, ctx, out end, out err)) return err;
            DateTime a, b;
            if (!TryDate(ctx, start, out a) || !TryDate(ctx, end, out b)) return CellValue.FromError(Errors.Num);
            if (b < a) { DateTime t = a; a = b; b = t; }
            HashSet<int> holidays = HolidaySerials(n, 2, ctx);
            int count = 0;
            for (DateTime d = a.Date; d <= b.Date; d = d.AddDays(1))
                if (d.DayOfWeek != DayOfWeek.Saturday && d.DayOfWeek != DayOfWeek.Sunday &&
                    !holidays.Contains((int)ToSerial(ctx, d))) count++;
            return CellValue.FromNumber(count);
        }

        private static CellValue FnWorkday(FunctionNode n, EvalContext ctx)
        {
            if (WrongArgs(n, 2, 3)) return CellValue.FromError(Errors.Value);
            double start, daysD; CellValue err = CellValue.Empty;
            if (!GetNumber(n, 0, ctx, out start, out err) || !GetNumber(n, 1, ctx, out daysD, out err)) return err;
            DateTime d;
            if (!TryDate(ctx, start, out d)) return CellValue.FromError(Errors.Num);
            int days = (int)Math.Truncate(daysD);
            HashSet<int> holidays = HolidaySerials(n, 2, ctx);
            if (days == 0) return CellValue.FromNumber(ToSerial(ctx, d));
            int step = days > 0 ? 1 : -1;
            int left = Math.Abs(days);
            for (int guard = 0; guard < 2000000 && left > 0; guard++)
            {
                d = d.AddDays(step);
                if (d.DayOfWeek == DayOfWeek.Saturday || d.DayOfWeek == DayOfWeek.Sunday) continue;
                if (holidays.Contains((int)ToSerial(ctx, d))) continue;
                left--;
            }
            if (left != 0) return CellValue.FromError(Errors.Num);
            return CellValue.FromNumber(ToSerial(ctx, d));
        }

        private static bool WeekendMask(FunctionNode n, int index, EvalContext ctx,
                                        out bool[] mask, out CellValue error)
        {
            mask = new bool[7];
            error = CellValue.Empty;
            if (index >= n.Args.Count)
            {
                mask[5] = true; mask[6] = true;
                return true;
            }
            CellValue v = Arg(n, index, ctx);
            if (v.IsError) { error = v; return false; }
            if (v.Kind == ValueKind.Number)
            {
                int code = (int)Math.Truncate(v.Number);
                if (code >= 1 && code <= 7)
                {
                    mask = new bool[7];
                    int[] starts = { 5, 6, 0, 1, 2, 3, 4 };
                    mask[starts[code - 1]] = true;
                    mask[(starts[code - 1] + 1) % 7] = true;
                    return true;
                }
                if (code >= 11 && code <= 17)
                {
                    mask = new bool[7];
                    mask[(code - 11 + 6) % 7] = true;
                    return true;
                }
                error = CellValue.FromError(Errors.Num);
                return false;
            }
            string text = EvalUtil.ToText(v, ctx, out error);
            if (error.IsError) return false;
            if (text.Length != 7) { error = CellValue.FromError(Errors.Value); return false; }
            mask = new bool[7];
            for (int i = 0; i < 7; i++)
            {
                if (text[i] != '0' && text[i] != '1') { error = CellValue.FromError(Errors.Value); return false; }
                mask[i] = text[i] == '1';
            }
            return true;
        }

        private static bool WeekendDay(DateTime date, bool[] mask)
        {
            int index = ((int)date.DayOfWeek + 6) % 7;
            return index >= 0 && index < mask.Length && mask[index];
        }

        private static CellValue FnNetworkDaysIntl(FunctionNode n, EvalContext ctx)
        {
            if (WrongArgs(n, 2, 4)) return CellValue.FromError(Errors.Value);
            double start, end; CellValue err = CellValue.Empty;
            if (!GetNumber(n, 0, ctx, out start, out err) || !GetNumber(n, 1, ctx, out end, out err)) return err;
            DateTime a, b;
            if (!TryDate(ctx, start, out a) || !TryDate(ctx, end, out b)) return CellValue.FromError(Errors.Num);
            bool[] mask; if (!WeekendMask(n, 2, ctx, out mask, out err)) return err;
            HashSet<int> holidays = HolidaySerials(n, 3, ctx);
            if (b < a) { DateTime t = a; a = b; b = t; }
            int count = 0;
            for (DateTime d = a.Date; d <= b.Date; d = d.AddDays(1))
                if (!WeekendDay(d, mask) && !holidays.Contains((int)ToSerial(ctx, d))) count++;
            return CellValue.FromNumber(count);
        }

        private static CellValue FnWorkdayIntl(FunctionNode n, EvalContext ctx)
        {
            if (WrongArgs(n, 2, 4)) return CellValue.FromError(Errors.Value);
            double start, daysD; CellValue err = CellValue.Empty;
            if (!GetNumber(n, 0, ctx, out start, out err) || !GetNumber(n, 1, ctx, out daysD, out err)) return err;
            DateTime d;
            if (!TryDate(ctx, start, out d)) return CellValue.FromError(Errors.Num);
            bool[] mask; if (!WeekendMask(n, 2, ctx, out mask, out err)) return err;
            HashSet<int> holidays = HolidaySerials(n, 3, ctx);
            int days = (int)Math.Truncate(daysD);
            if (days == 0) return CellValue.FromNumber(ToSerial(ctx, d));
            int step = days > 0 ? 1 : -1;
            int left = Math.Abs(days);
            for (int guard = 0; guard < 4000000 && left > 0; guard++)
            {
                d = d.AddDays(step);
                if (WeekendDay(d, mask)) continue;
                if (holidays.Contains((int)ToSerial(ctx, d))) continue;
                left--;
            }
            if (left != 0) return CellValue.FromError(Errors.Num);
            return CellValue.FromNumber(ToSerial(ctx, d));
        }

        private static CellValue FnYearFrac(FunctionNode n, EvalContext ctx)
        {
            if (WrongArgs(n, 2, 3)) return CellValue.FromError(Errors.Value);
            double start, end; CellValue err = CellValue.Empty;
            if (!GetNumber(n, 0, ctx, out start, out err) || !GetNumber(n, 1, ctx, out end, out err)) return err;
            DateTime a, b;
            if (!TryDate(ctx, start, out a) || !TryDate(ctx, end, out b)) return CellValue.FromError(Errors.Num);
            double basis = 0;
            if (n.Args.Count >= 3 && !GetNumber(n, 2, ctx, out basis, out err)) return err;
            int bs = Math.Max(0, Math.Min(4, (int)Math.Truncate(basis)));
            if (a == b) return CellValue.FromNumber(0);
            double days = (b.Date - a.Date).TotalDays;
            switch (bs)
            {
                // Base 0: 30/360 estadounidense, no días reales entre 365/366.
                case 0: return CellValue.FromNumber(Days360(a, b, false) / 360.0);
                // Base 1: actual/actual (año real dentro de un año, media entre años).
                case 1: return CellValue.FromNumber(YearFracActual(a, b, days));
                case 2: return CellValue.FromNumber(days / 360.0);
                case 3: return CellValue.FromNumber(days / 365.0);
                // Base 4: 30/360 europeo.
                default: return CellValue.FromNumber(Days360(a, b, true) / 360.0);
            }
        }

        /// <summary>
        /// Base 1 de Excel: dentro de un mismo año, la duración real de ese año;
        /// entre años, la media de los años abarcados. Dividir siempre por 365
        /// falla en los bisiestos.
        /// </summary>
        private static double YearFracActual(DateTime a, DateTime b, double days)
        {
            if (a.Year == b.Year)
                return days / (DateTime.IsLeapYear(a.Year) ? 366.0 : 365.0);
            if (days <= 366.0)
            {
                // Menos de un año entre dos años distintos: Excel usa 366 solo si
                // el 29 de febrero cae dentro del periodo; si no, 365.
                return days / (ContainsLeapDay(a, b) ? 366.0 : 365.0);
            }
            double full = (new DateTime(b.Year, 1, 1) - new DateTime(a.Year, 1, 1)).TotalDays;
            double span = full + (DateTime.IsLeapYear(b.Year) ? 366 : 365);
            double years = b.Year - a.Year + 1;
            if (years < 1 || span <= 0) return days / 365.0;
            return days / (span / years);
        }

        /// <summary>¿Hay un 29 de febrero en [a, b)?</summary>
        private static bool ContainsLeapDay(DateTime a, DateTime b)
        {
            for (int year = a.Year; year <= b.Year; year++)
            {
                if (!DateTime.IsLeapYear(year)) continue;
                DateTime leapDay = new DateTime(year, 2, 29);
                if (leapDay >= a.Date && leapDay < b.Date) return true;
            }
            return false;
        }

        /// <summary>
        /// Días entre dos fechas con año de 360 días, método estadounidense
        /// (european = false) o europeo. Lo comparten DIAS360 y FRAC.AÑO.
        /// </summary>
        private static int Days360(DateTime start, DateTime end, bool european)
        {
            int startDay = start.Day;
            int endDay = end.Day;
            if (european)
            {
                if (startDay == 31) startDay = 30;
                if (endDay == 31) endDay = 30;
            }
            else
            {
                bool startIsLast = startDay == DateTime.DaysInMonth(start.Year, start.Month);
                bool endIsLast = endDay == DateTime.DaysInMonth(end.Year, end.Month);
                bool startIsLastFeb = start.Month == 2 && startIsLast;
                bool endIsLastFeb = end.Month == 2 && endIsLast;
                if (startIsLast) startDay = 30;
                // Regla NASD: si fin es el último día de febrero y el inicio
                // también, el fin pasa a 30; si no, el 31 pasa a 30 solo cuando
                // el inicio ya era 30.
                if (endIsLastFeb && startIsLastFeb) endDay = 30;
                else if (endDay == 31 && startDay >= 30) endDay = 30;
            }
            return (end.Year - start.Year) * 360 + (end.Month - start.Month) * 30 + (endDay - startDay);
        }

        private static CellValue FnRank(FunctionNode n, EvalContext ctx)
        {
            if (WrongArgs(n, 2, 3)) return CellValue.FromError(Errors.Value);
            double value, order = 0; CellValue err = CellValue.Empty;
            if (!GetNumber(n, 0, ctx, out value, out err)) return err;
            if (n.Args.Count >= 3 && !GetNumber(n, 2, ctx, out order, out err)) return err;
            CellValue range = Arg(n, 1, ctx);
            if (range.Kind != ValueKind.Range) return CellValue.FromError(Errors.Value);
            List<double> nums = new List<double>();
            foreach (CellValue cv in RangeValues(range.Range, ctx))
                if (cv.Kind == ValueKind.Number) nums.Add(cv.Number);
            bool found = false;
            int rank = 1;
            foreach (double d in nums)
            {
                if (Math.Abs(d - value) < 1e-12) { found = true; continue; }
                if (order == 0 ? d > value : d < value) rank++;
            }
            if (!found) return CellValue.FromError(Errors.NA);
            return CellValue.FromNumber(rank);
        }

        private static List<double> NumericRange(FunctionNode n, int index, EvalContext ctx, out CellValue error)
        {
            List<double> nums = new List<double>();
            error = CellValue.Empty;
            CellValue v = Arg(n, index, ctx);
            if (v.Kind != ValueKind.Range) { error = CellValue.FromError(Errors.Value); return nums; }
            foreach (CellValue cv in RangeValues(v.Range, ctx))
            {
                if (cv.IsError) { error = cv; return nums; }
                if (cv.Kind == ValueKind.Number) nums.Add(cv.Number);
            }
            return nums;
        }

        private static CellValue FnPercentile(FunctionNode n, EvalContext ctx)
        {
            if (WrongArgs(n, 2, 2)) return CellValue.FromError(Errors.Value);
            CellValue err;
            List<double> nums = NumericRange(n, 0, ctx, out err);
            if (err.IsError) return err;
            double p; err = CellValue.Empty;
            if (!GetNumber(n, 1, ctx, out p, out err)) return err;
            if (p < 0 || p > 1 || nums.Count == 0) return CellValue.FromError(Errors.Num);
            nums.Sort();
            return CellValue.FromNumber(PercentileValue(nums, p));
        }

        private static double PercentileValue(List<double> sorted, double p)
        {
            double pos = p * (sorted.Count - 1);
            int lo = (int)Math.Floor(pos);
            int hi = (int)Math.Ceiling(pos);
            if (lo == hi) return sorted[lo];
            double frac = pos - lo;
            return sorted[lo] * (1 - frac) + sorted[hi] * frac;
        }

        private static CellValue FnQuartile(FunctionNode n, EvalContext ctx)
        {
            if (WrongArgs(n, 2, 2)) return CellValue.FromError(Errors.Value);
            double q; CellValue err = CellValue.Empty;
            if (!GetNumber(n, 1, ctx, out q, out err)) return err;
            int qi = (int)Math.Truncate(q);
            if (qi < 0 || qi > 4) return CellValue.FromError(Errors.Num);
            List<double> nums = NumericRange(n, 0, ctx, out err);
            if (err.IsError) return err;
            if (nums.Count == 0) return CellValue.FromError(Errors.Num);
            nums.Sort();
            return CellValue.FromNumber(PercentileValue(nums, qi / 4.0));
        }

        private static CellValue FnCeilingMath(FunctionNode n, EvalContext ctx, bool ceiling)
        {
            if (WrongArgs(n, 1, 3)) return CellValue.FromError(Errors.Value);
            double value, sig = 1; CellValue err = CellValue.Empty;
            if (!GetNumber(n, 0, ctx, out value, out err)) return err;
            if (n.Args.Count >= 2 && !GetNumber(n, 1, ctx, out sig, out err)) return err;
            sig = Math.Abs(sig);
            if (sig == 0) return CellValue.FromNumber(0);
            double q = value / sig;
            double r = ceiling ? Math.Ceiling(q) * sig : Math.Floor(q) * sig;
            return CellValue.FromNumber(r);
        }

        private static CellValue FnDatePart(FunctionNode n, EvalContext ctx, string part)
        {
            double serial; CellValue err = CellValue.Empty;
            if (WrongArgs(n, 1, 1) || !GetNumber(n, 0, ctx, out serial, out err)) return err.IsError ? err : CellValue.FromError(Errors.Value);
            DateTime dt;
            if (!TryDate(ctx, serial, out dt)) return CellValue.FromError(Errors.Num);
            switch (part)
            {
                case "YEAR": return CellValue.FromNumber(dt.Year);
                case "MONTH": return CellValue.FromNumber(dt.Month);
                case "DAY": return CellValue.FromNumber(dt.Day);
                case "HOUR": return CellValue.FromNumber(dt.Hour);
                case "MINUTE": return CellValue.FromNumber(dt.Minute);
                default: return CellValue.FromNumber(dt.Second);
            }
        }

        private static CellValue FnWeekday(FunctionNode n, EvalContext ctx)
        {
            double serial, type = 1; CellValue err = CellValue.Empty;
            if (WrongArgs(n, 1, 2) || !GetNumber(n, 0, ctx, out serial, out err)) return err.IsError ? err : CellValue.FromError(Errors.Value);
            if (n.Args.Count >= 2 && !GetNumber(n, 1, ctx, out type, out err)) return err;
            DateTime dt;
            if (!TryDate(ctx, serial, out dt)) return CellValue.FromError(Errors.Num);
            int dow = (int)dt.DayOfWeek;
            switch ((int)Math.Truncate(type))
            {
                case 1: return CellValue.FromNumber(dow + 1);
                case 2: return CellValue.FromNumber(((dow + 6) % 7) + 1);
                case 3: return CellValue.FromNumber((dow + 6) % 7);
                default: return CellValue.FromError(Errors.Num);
            }
        }

        private static CellValue FnDateValue(FunctionNode n, EvalContext ctx)
        {
            string s; CellValue err = CellValue.Empty;
            if (WrongArgs(n, 1, 1) || !GetText(n, 0, ctx, out s, out err)) return err.IsError ? err : CellValue.FromError(Errors.Value);
            DateTime dt;
            string[] formats = new string[] { "d/M/yyyy", "dd/MM/yyyy", "d-M-yyyy", "yyyy-M-d", "yyyy/MM/dd", "d/M/yy" };
            if (DateTime.TryParseExact(s, formats, CultureInfo.CurrentCulture, DateTimeStyles.None, out dt) ||
                DateTime.TryParseExact(s, formats, CultureInfo.GetCultureInfo("es-CO"), DateTimeStyles.None, out dt) ||
                DateTime.TryParse(s, CultureInfo.CurrentCulture, DateTimeStyles.None, out dt) ||
                DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.None, out dt))
                return CellValue.FromNumber(ToSerial(ctx, dt.Date));
            return CellValue.FromError(Errors.Value);
        }

        private static CellValue FnEDate(FunctionNode n, EvalContext ctx)
        {
            double serial, months; CellValue err = CellValue.Empty;
            if (WrongArgs(n, 2, 2) || !GetNumber(n, 0, ctx, out serial, out err) || !GetNumber(n, 1, ctx, out months, out err))
                return err.IsError ? err : CellValue.FromError(Errors.Value);
            DateTime dt;
            if (!TryDate(ctx, serial, out dt)) return CellValue.FromError(Errors.Num);
            try { return CellValue.FromNumber(ToSerial(ctx, dt.AddMonths((int)Math.Truncate(months)))); }
            catch { return CellValue.FromError(Errors.Num); }
        }

        private static CellValue FnEOMonth(FunctionNode n, EvalContext ctx)
        {
            double serial, months; CellValue err = CellValue.Empty;
            if (WrongArgs(n, 2, 2) || !GetNumber(n, 0, ctx, out serial, out err) || !GetNumber(n, 1, ctx, out months, out err))
                return err.IsError ? err : CellValue.FromError(Errors.Value);
            DateTime dt;
            if (!TryDate(ctx, serial, out dt)) return CellValue.FromError(Errors.Num);
            try
            {
                DateTime first = new DateTime(dt.Year, dt.Month, 1).AddMonths((int)Math.Truncate(months) + 1).AddDays(-1);
                return CellValue.FromNumber(ToSerial(ctx, first));
            }
            catch { return CellValue.FromError(Errors.Num); }
        }

        private static CellValue FnLargeSmall(FunctionNode n, EvalContext ctx, bool largest)
        {
            if (WrongArgs(n, 2, 2)) return CellValue.FromError(Errors.Value);
            CellValue source = Arg(n, 0, ctx);
            if (source.IsError) return source;
            Matrix m = ToMatrix(source, ctx);
            List<double> nums = new List<double>();
            foreach (CellValue v in m.Cells) if (v.Kind == ValueKind.Number) nums.Add(v.Number);
            double kd; CellValue err = CellValue.Empty;
            if (!GetNumber(n, 1, ctx, out kd, out err)) return err;
            int k = (int)Math.Truncate(kd);
            if (nums.Count == 0 || k < 1 || k > nums.Count) return CellValue.FromError(Errors.Num);
            nums.Sort();
            return CellValue.FromNumber(largest ? nums[nums.Count - k] : nums[k - 1]);
        }

        private static CellValue FnLookup(FunctionNode n, EvalContext ctx)
        {
            if (WrongArgs(n, 2, 3)) return CellValue.FromError(Errors.Value);
            CellValue lookup = Arg(n, 0, ctx);
            if (lookup.IsError) return lookup;
            CellValue keysValue = Arg(n, 1, ctx);
            if (keysValue.IsError) return keysValue;
            Matrix keys = ToMatrix(keysValue, ctx);
            Matrix result = null;
            if (n.Args.Count >= 3)
            {
                CellValue resultValue = Arg(n, 2, ctx);
                if (resultValue.IsError) return resultValue;
                result = ToMatrix(resultValue, ctx);
            }
            bool vertical;
            int count;
            if (keys.Cols == 1) { vertical = true; count = keys.Rows; }
            else if (keys.Rows == 1) { vertical = false; count = keys.Cols; }
            else
            {
                // Forma matricial: primera columna/fila como clave y última como resultado.
                vertical = true; count = keys.Rows;
                if (!(keys.Cols >= 2)) return CellValue.FromError(Errors.NA);
            }
            if (result != null && (result.Rows * result.Cols) < count)
                return CellValue.FromError(Errors.NA);
            int best = -1;
            for (int i = 0; i < count; i++)
            {
                CellValue key = vertical ? keys.At(i, 0) : keys.At(0, i);
                int cmp = EvalUtil.Compare(key, lookup);
                if (cmp <= 0) best = i;
                else if (best >= 0) break;
            }
            if (best < 0) return CellValue.FromError(Errors.NA);
            if (result != null)
                return vertical ? result.At(best, 0) : result.At(0, best);
            if (vertical && keys.Cols > 1) return keys.At(best, keys.Cols - 1);
            if (!vertical && keys.Rows > 1) return keys.At(keys.Rows - 1, best);
            return vertical ? keys.At(best, 0) : keys.At(0, best);
        }

        private static CellValue FnTranspose(FunctionNode n, EvalContext ctx)
        {
            if (WrongArgs(n, 1, 1)) return CellValue.FromError(Errors.Value);
            CellValue source = Arg(n, 0, ctx);
            if (source.IsError) return source;
            Matrix m = ToMatrix(source, ctx);
            Matrix result = new Matrix { Rows = m.Cols, Cols = m.Rows };
            for (int c = 0; c < m.Cols; c++)
                for (int r = 0; r < m.Rows; r++)
                    result.Cells.Add(m.At(r, c));
            return FromMatrix(result);
        }

        private static bool FinanceArg(FunctionNode n, int index, EvalContext ctx, double fallback,
                                       out double value, out CellValue error)
        {
            value = fallback;
            error = CellValue.Empty;
            if (index >= n.Args.Count) return true;
            return GetNumber(n, index, ctx, out value, out error);
        }

        private static CellValue FnFinancial(FunctionNode n, EvalContext ctx, string kind)
        {
            double rate, nper, pmt = 0, pv = 0, fv = 0, type = 0;
            CellValue err = CellValue.Empty;
            if (!FinanceArg(n, 0, ctx, 0, out rate, out err)) return err;
            if (!FinanceArg(n, 1, ctx, 0, out nper, out err)) return err;
            if (kind == "PMT")
            {
                if (!FinanceArg(n, 2, ctx, 0, out pv, out err) ||
                    !FinanceArg(n, 3, ctx, 0, out fv, out err) ||
                    !FinanceArg(n, 4, ctx, 0, out type, out err)) return err;
            }
            else if (kind == "PV")
            {
                if (!FinanceArg(n, 2, ctx, 0, out pmt, out err) ||
                    !FinanceArg(n, 3, ctx, 0, out fv, out err) ||
                    !FinanceArg(n, 4, ctx, 0, out type, out err)) return err;
            }
            else
            {
                if (!FinanceArg(n, 2, ctx, 0, out pmt, out err) ||
                    !FinanceArg(n, 3, ctx, 0, out pv, out err) ||
                    !FinanceArg(n, 4, ctx, 0, out type, out err)) return err;
            }
            if (nper <= 0 || double.IsNaN(rate) || rate <= -1) return CellValue.FromError(Errors.Num);
            bool due = Math.Abs(type) > 0.5;
            double result;
            if (Math.Abs(rate) < FinanceTolerance.ZeroRate)
            {
                if (kind == "PMT") result = -(pv + fv) / nper;
                else if (kind == "PV") result = -(fv + pmt * nper);
                else result = -(pv + pmt * nper);
            }
            else
            {
                double factor = Math.Pow(1 + rate, nper);
                if (kind == "PMT")
                    result = -(pv * factor + fv) * rate / ((factor - 1) * (due ? 1 + rate : 1));
                else if (kind == "PV")
                    result = -(fv + pmt * (due ? 1 + rate : 1) * (factor - 1) / rate) / factor;
                else
                    result = -(pv * factor + pmt * (due ? 1 + rate : 1) * (factor - 1) / rate);
            }
            return CellValue.FromNumber(result);
        }

        private static CellValue FnNpv(FunctionNode n, EvalContext ctx)
        {
            if (n.Args.Count < 2) return CellValue.FromError(Errors.Value);
            double rate; CellValue err = CellValue.Empty;
            if (!GetNumber(n, 0, ctx, out rate, out err)) return err;
            if (rate <= -1) return CellValue.FromError(Errors.Num);
            double sum = 0;
            int period = 1;
            for (int i = 1; i < n.Args.Count; i++)
            {
                CellValue v = Arg(n, i, ctx);
                if (v.IsError) return v;
                Matrix m = ToMatrix(v, ctx);
                foreach (CellValue cv in m.Cells)
                {
                    if (cv.Kind != ValueKind.Number) continue;
                    sum += cv.Number / Math.Pow(1 + rate, period++);
                }
            }
            return CellValue.FromNumber(sum);
        }

        private static CellValue FnIrr(FunctionNode n, EvalContext ctx)
        {
            if (WrongArgs(n, 1, 2)) return CellValue.FromError(Errors.Value);
            CellValue source = Arg(n, 0, ctx);
            if (source.IsError) return source;
            Matrix m = ToMatrix(source, ctx);
            List<double> flows = new List<double>();
            foreach (CellValue v in m.Cells)
                if (v.Kind == ValueKind.Number) flows.Add(v.Number);
            if (flows.Count < 2) return CellValue.FromError(Errors.Num);
            double guess = 0.1; CellValue err = CellValue.Empty;
            if (n.Args.Count >= 2 && !GetNumber(n, 1, ctx, out guess, out err)) return err;
            double rate = guess;
            for (int i = 0; i < 50; i++)
            {
                double f = NpvAt(flows, rate);
                double df = (NpvAt(flows, rate + FinanceTolerance.DerivativeStep) -
                             NpvAt(flows, rate - FinanceTolerance.DerivativeStep)) /
                            (2 * FinanceTolerance.DerivativeStep);
                if (Math.Abs(f) < FinanceTolerance.IrrRoot) return CellValue.FromNumber(rate);
                if (Math.Abs(df) < FinanceTolerance.DerivativeFloor) break;
                double next = rate - f / df;
                if (double.IsNaN(next) || next <= -1 || next > 1e9) break;
                rate = next;
            }
            double lo = -0.9999, hi = 1.0;
            double flo = NpvAt(flows, lo), fhi = NpvAt(flows, hi);
            if (flo * fhi > 0) return CellValue.FromError(Errors.Num);
            for (int i = 0; i < 100; i++)
            {
                double mid = (lo + hi) / 2;
                double fm = NpvAt(flows, mid);
                if (Math.Abs(fm) < FinanceTolerance.IrrRoot) return CellValue.FromNumber(mid);
                if (flo * fm <= 0) { hi = mid; fhi = fm; }
                else { lo = mid; flo = fm; }
            }
            return CellValue.FromNumber((lo + hi) / 2);
        }

        private static double NpvAt(List<double> flows, double rate)
        {
            double value = 0;
            for (int i = 0; i < flows.Count; i++) value += flows[i] / Math.Pow(1 + rate, i);
            return value;
        }

        internal static bool TryGetReference(FormulaNode arg, EvalContext ctx, out RangeRef range)
        {
            range = null;
            RangeNode rn = arg as RangeNode;
            if (rn != null)
            {
                Sheet sheet = ctx.ResolveSheet(rn.SheetName);
                if (sheet == null) return false;
                if (!string.IsNullOrEmpty(rn.EndSheetName) &&
                    ctx.ResolveSheet(rn.EndSheetName) != sheet) return false;
                range = new RangeRef(sheet, rn.R1, rn.C1, rn.R2, rn.C2);
                return true;
            }
            RefNode rfn = arg as RefNode;
            if (rfn != null)
            {
                Sheet sheet = ctx.ResolveSheet(rfn.SheetName);
                if (sheet == null) return false;
                range = new RangeRef(sheet, rfn.Row, rfn.Col, rfn.Row, rfn.Col);
                return true;
            }
            CellValue value = arg.Eval(ctx);
            if (value.Kind == ValueKind.Range) { range = value.Range; return true; }
            return false;
        }

        private static CellValue FnIndirect(FunctionNode n, EvalContext ctx)
        {
            if (WrongArgs(n, 1, 2)) return CellValue.FromError(Errors.Value);
            string text; CellValue err = CellValue.Empty;
            if (!GetText(n, 0, ctx, out text, out err)) return err;
            text = (text ?? "").Trim();
            if (text.StartsWith("=", StringComparison.Ordinal)) text = text.Substring(1);
            if (text.Length == 0) return CellValue.FromError(Errors.Ref);
            try
            {
                FormulaNode node = FormulaEngine.ParseInternal(text);
                RangeRef range;
                if (TryGetReference(node, ctx, out range))
                {
                    if (range.Rows == 1 && range.Cols == 1)
                        return ctx.GetCell(range.Sheet, range.Row1, range.Col1);
                    return CellValue.FromRange(range);
                }
            }
            catch (FormulaParseException) { }
            return CellValue.FromError(Errors.Ref);
        }

        private static CellValue FnOffset(FunctionNode n, EvalContext ctx)
        {
            if (WrongArgs(n, 3, 5)) return CellValue.FromError(Errors.Value);
            RangeRef baseRange;
            if (!TryGetReference(n.Args[0], ctx, out baseRange))
                return CellValue.FromError(Errors.Ref);
            double rows, cols, height = 0, width = 0;
            CellValue err = CellValue.Empty;
            if (!GetNumber(n, 1, ctx, out rows, out err) ||
                !GetNumber(n, 2, ctx, out cols, out err)) return err;
            int h = baseRange.Rows, w = baseRange.Cols;
            if (n.Args.Count >= 4 && !GetNumber(n, 3, ctx, out height, out err)) return err;
            if (n.Args.Count >= 5 && !GetNumber(n, 4, ctx, out width, out err)) return err;
            if (n.Args.Count >= 4) h = (int)Math.Truncate(height);
            if (n.Args.Count >= 5) w = (int)Math.Truncate(width);
            int r1 = baseRange.Row1 + (int)Math.Truncate(rows);
            int c1 = baseRange.Col1 + (int)Math.Truncate(cols);
            if (h <= 0 || w <= 0 || r1 < 0 || c1 < 0 ||
                r1 + h > Limits.MaxRows || c1 + w > Limits.MaxCols)
                return CellValue.FromError(Errors.Ref);
            if (h == 1 && w == 1) return ctx.GetCell(baseRange.Sheet, r1, c1);
            return CellValue.FromRange(new RangeRef(baseRange.Sheet, r1, c1, r1 + h - 1, c1 + w - 1));
        }

        private static CellValue FnHyperlink(FunctionNode n, EvalContext ctx)
        {
            if (WrongArgs(n, 1, 2)) return CellValue.FromError(Errors.Value);
            string link, label; CellValue err = CellValue.Empty;
            if (!GetText(n, 0, ctx, out link, out err)) return err;
            if (n.Args.Count >= 2)
            {
                if (!GetText(n, 1, ctx, out label, out err)) return err;
            }
            else label = link;
            if (ctx.CurrentSheet != null)
            {
                Cell cell = ctx.CurrentSheet.GetCell(ctx.CurrentRow, ctx.CurrentCol);
                if (cell != null) cell.SetHyperlink(link);
            }
            return CellValue.FromText(label ?? "");
        }

        private static CellValue FnMode(FunctionNode n, EvalContext ctx)
        {
            if (WrongArgs(n, 1, 255)) return CellValue.FromError(Errors.Value);
            Dictionary<double, int> counts = new Dictionary<double, int>();
            for (int i = 0; i < n.Args.Count; i++)
            {
                CellValue v = Arg(n, i, ctx);
                if (v.IsError) return v;
                Matrix m = ToMatrix(v, ctx);
                foreach (CellValue cv in m.Cells)
                    if (cv.Kind == ValueKind.Number)
                    {
                        int count;
                        counts.TryGetValue(cv.Number, out count);
                        counts[cv.Number] = count + 1;
                    }
            }
            double best = 0; int bestCount = 0;
            foreach (KeyValuePair<double, int> pair in counts)
                if (pair.Value > bestCount) { best = pair.Key; bestCount = pair.Value; }
            if (bestCount < 2) return CellValue.FromError(Errors.NA);
            return CellValue.FromNumber(best);
        }

        private static CellValue FnWeekNum(FunctionNode n, EvalContext ctx)
        {
            if (WrongArgs(n, 1, 2)) return CellValue.FromError(Errors.Value);
            double serial, typeD = 1; CellValue err = CellValue.Empty;
            if (!GetNumber(n, 0, ctx, out serial, out err)) return err;
            if (n.Args.Count >= 2 && !GetNumber(n, 1, ctx, out typeD, out err)) return err;
            try
            {
                DateTime date;
                if (!TryDate(ctx, serial, out date)) return CellValue.FromError(Errors.Num);
                int type = (int)Math.Truncate(typeD);
                Calendar cal = CultureInfo.CurrentCulture.Calendar;
                CalendarWeekRule rule = CalendarWeekRule.FirstDay;
                DayOfWeek first = DayOfWeek.Sunday;
                if (type == 21) { rule = CalendarWeekRule.FirstFourDayWeek; first = DayOfWeek.Monday; }
                else if (type == 2) first = DayOfWeek.Monday;
                return CellValue.FromNumber(cal.GetWeekOfYear(date, rule, first));
            }
            catch { return CellValue.FromError(Errors.Num); }
        }

        private static CellValue FnSumSq(FunctionNode n, EvalContext ctx)
        {
            List<double> nums; CellValue err = CellValue.Empty;
            if (!CollectNumbers(n, ctx, true, out nums, out err)) return err;
            double sum = 0;
            foreach (double d in nums) sum += d * d;
            return CellValue.FromNumber(sum);
        }

        private static CellValue FnCorrel(FunctionNode n, EvalContext ctx)
        {
            if (WrongArgs(n, 2, 2)) return CellValue.FromError(Errors.Value);
            CellValue a = Arg(n, 0, ctx), b = Arg(n, 1, ctx);
            if (a.IsError) return a;
            if (b.IsError) return b;
            Matrix ma = ToMatrix(a, ctx), mb = ToMatrix(b, ctx);
            if (ma.Cells.Count != mb.Cells.Count) return CellValue.FromError(Errors.NA);
            double sx = 0, sy = 0;
            int count = 0;
            for (int i = 0; i < ma.Cells.Count; i++)
                if (ma.Cells[i].Kind == ValueKind.Number && mb.Cells[i].Kind == ValueKind.Number)
                { sx += ma.Cells[i].Number; sy += mb.Cells[i].Number; count++; }
            if (count < 2) return CellValue.FromError(Errors.NA);
            double mx = sx / count, my = sy / count, num = 0, dx = 0, dy = 0;
            for (int i = 0; i < ma.Cells.Count; i++)
                if (ma.Cells[i].Kind == ValueKind.Number && mb.Cells[i].Kind == ValueKind.Number)
                {
                    double x = ma.Cells[i].Number - mx, y = mb.Cells[i].Number - my;
                    num += x * y; dx += x * x; dy += y * y;
                }
            if (dx <= 0 || dy <= 0) return CellValue.FromError(Errors.Div0);
            return CellValue.FromNumber(num / Math.Sqrt(dx * dy));
        }

        /// <summary>TASA(nper; pago; va; [vf]; [tipo]; [estimación]): tipo de interés por periodo.</summary>
        private static CellValue FnRate(FunctionNode n, EvalContext ctx)
        {
            if (WrongArgs(n, 3, 6)) return CellValue.FromError(Errors.Value);
            double nper, pmt, pv, fv = 0, type = 0, guess = 0.1;
            CellValue err = CellValue.Empty;
            if (!GetNumber(n, 0, ctx, out nper, out err) ||
                !GetNumber(n, 1, ctx, out pmt, out err) ||
                !GetNumber(n, 2, ctx, out pv, out err))
                return err.IsError ? err : CellValue.FromError(Errors.Value);
            if (n.Args.Count >= 4 && !GetNumber(n, 3, ctx, out fv, out err)) return err;
            if (n.Args.Count >= 5 && !GetNumber(n, 4, ctx, out type, out err)) return err;
            if (n.Args.Count >= 6 && !GetNumber(n, 5, ctx, out guess, out err)) return err;
            if (nper <= 0) return CellValue.FromError(Errors.Num);
            double rate;
            if (!TrySolveRate(nper, pmt, pv, fv, type, guess, out rate))
                return CellValue.FromError(Errors.Num);
            return CellValue.FromNumber(rate);
        }

        private static double RateEquation(double rate, double nper, double pmt, double pv, double fv, double type)
        {
            if (Math.Abs(rate) < FinanceTolerance.ZeroRate) return pv + pmt * nper + fv;
            double growth = Math.Pow(1 + rate, nper);
            return pv * growth + pmt * (1 + rate * type) * (growth - 1) / rate + fv;
        }

        private static bool TrySolveRate(double nper, double pmt, double pv, double fv, double type,
                                         double guess, out double rate)
        {
            rate = guess;
            if (rate <= -0.999999 || double.IsNaN(rate)) rate = 0.1;
            // Newton con derivada numérica.
            for (int i = 0; i < 80; i++)
            {
                double f = RateEquation(rate, nper, pmt, pv, fv, type);
                if (double.IsNaN(f) || double.IsInfinity(f)) break;
                if (Math.Abs(f) < FinanceTolerance.RateRoot) return true;
                double step = Math.Max(FinanceTolerance.RateStepFloor, Math.Abs(rate) * FinanceTolerance.RateStepRelative);
                double f2 = RateEquation(rate + step, nper, pmt, pv, fv, type);
                double derivative = (f2 - f) / step;
                if (double.IsNaN(derivative) || Math.Abs(derivative) < FinanceTolerance.RateDerivativeFloor) break;
                double next = rate - f / derivative;
                if (next <= -0.999999) next = (rate - 0.999999) / 2;
                if (double.IsNaN(next) || double.IsInfinity(next)) break;
                bool converged = Math.Abs(next - rate) < FinanceTolerance.RateConverged;
                rate = next;
                if (converged) return Math.Abs(RateEquation(rate, nper, pmt, pv, fv, type)) < FinanceTolerance.RateResidual;
            }
            // Bisección de respaldo entre -99,99 % y un valor absurdo alto.
            double low = -0.999999, high = 1.0;
            double fLow = RateEquation(low, nper, pmt, pv, fv, type);
            double fHigh = RateEquation(high, nper, pmt, pv, fv, type);
            for (int i = 0; i < 32 && !(fLow < 0 != fHigh < 0); i++)
            {
                high *= 10;
                fHigh = RateEquation(high, nper, pmt, pv, fv, type);
            }
            if (double.IsNaN(fLow) || double.IsNaN(fHigh) || (fLow < 0) == (fHigh < 0)) return false;
            for (int i = 0; i < 200; i++)
            {
                double mid = (low + high) / 2;
                double fMid = RateEquation(mid, nper, pmt, pv, fv, type);
                if (Math.Abs(fMid) < FinanceTolerance.RateRoot) { rate = mid; return true; }
                if ((fMid < 0) == (fLow < 0)) { low = mid; fLow = fMid; }
                else { high = mid; fHigh = fMid; }
            }
            rate = (low + high) / 2;
            return Math.Abs(RateEquation(rate, nper, pmt, pv, fv, type)) < FinanceTolerance.RateResidual;
        }

        /// <summary>DIAS360(inicio; fin; [método]): días entre fechas con año de 360 días.</summary>
        private static CellValue FnDays360(FunctionNode n, EvalContext ctx)
        {
            if (WrongArgs(n, 2, 3)) return CellValue.FromError(Errors.Value);
            double startSerial, endSerial;
            bool european = false;
            CellValue err = CellValue.Empty;
            if (!GetNumber(n, 0, ctx, out startSerial, out err) ||
                !GetNumber(n, 1, ctx, out endSerial, out err))
                return err.IsError ? err : CellValue.FromError(Errors.Value);
            if (n.Args.Count >= 3 && !GetBool(n, 2, ctx, out european, out err)) return err;
            DateTime start, end;
            if (!TryDate(ctx, Math.Floor(startSerial), out start) ||
                !TryDate(ctx, Math.Floor(endSerial), out end))
                return CellValue.FromError(Errors.Num);
            return CellValue.FromNumber(Days360(start, end, european));
        }

        /// <summary>FRECUENCIA(datos; grupos): cuenta valores por intervalos (matriz vertical).</summary>
        private static CellValue FnFrequency(FunctionNode n, EvalContext ctx)
        {
            if (WrongArgs(n, 2, 2)) return CellValue.FromError(Errors.Value);
            CellValue data = Arg(n, 0, ctx);
            if (data.IsError) return data;
            CellValue binsValue = Arg(n, 1, ctx);
            if (binsValue.IsError) return binsValue;
            Matrix dataMatrix = ToMatrix(data, ctx);
            Matrix binsMatrix = ToMatrix(binsValue, ctx);
            List<double> values = new List<double>();
            foreach (CellValue v in dataMatrix.Cells)
                if (v.Kind == ValueKind.Number) values.Add(v.Number);
            List<double> bounds = new List<double>();
            foreach (CellValue v in binsMatrix.Cells)
                if (v.Kind == ValueKind.Number) bounds.Add(v.Number);
            if (bounds.Count == 0 || bounds.Count > 1000) return CellValue.FromError(Errors.Value);
            bounds.Sort();
            List<CellValue> result = new List<CellValue>(bounds.Count + 1);
            for (int i = 0; i <= bounds.Count; i++)
            {
                double low = i == 0 ? double.NegativeInfinity : bounds[i - 1];
                double high = i == bounds.Count ? double.PositiveInfinity : bounds[i];
                int count = 0;
                foreach (double v in values)
                    if (v > low && v <= high) count++;
                result.Add(CellValue.FromNumber(count));
            }
            return CellValue.FromArray(result, result.Count, 1);
        }

        /// <summary>PRONOSTICO(x; valores_y_conocidos; valores_x_conocidos): regresión lineal.</summary>
        private static CellValue FnForecast(FunctionNode n, EvalContext ctx)
        {
            if (WrongArgs(n, 3, 3)) return CellValue.FromError(Errors.Value);
            double x;
            CellValue err = CellValue.Empty;
            if (!GetNumber(n, 0, ctx, out x, out err))
                return err.IsError ? err : CellValue.FromError(Errors.Value);
            CellValue ysValue = Arg(n, 1, ctx);
            if (ysValue.IsError) return ysValue;
            CellValue xsValue = Arg(n, 2, ctx);
            if (xsValue.IsError) return xsValue;
            Matrix ys = ToMatrix(ysValue, ctx);
            Matrix xs = ToMatrix(xsValue, ctx);
            if (ys.Cells.Count != xs.Cells.Count) return CellValue.FromError(Errors.NA);
            double sumX = 0, sumY = 0, sumXY = 0, sumXX = 0;
            int count = 0;
            for (int i = 0; i < ys.Cells.Count; i++)
            {
                if (ys.Cells[i].Kind != ValueKind.Number || xs.Cells[i].Kind != ValueKind.Number) continue;
                double xv = xs.Cells[i].Number, yv = ys.Cells[i].Number;
                sumX += xv; sumY += yv; sumXY += xv * yv; sumXX += xv * xv;
                count++;
            }
            if (count < 2) return CellValue.FromError(Errors.NA);
            double denominator = count * sumXX - sumX * sumX;
            if (Math.Abs(denominator) < 1e-12) return CellValue.FromError(Errors.Div0);
            double slope = (count * sumXY - sumX * sumY) / denominator;
            double intercept = (sumY - slope * sumX) / count;
            return CellValue.FromNumber(slope * x + intercept);
        }

        private static bool ValuesEqual(CellValue a, CellValue b)
        {
            if (a.IsError || b.IsError) return false;
            return EvalUtil.Compare(a, b) == 0;
        }

        private static CellValue FnXLookup(FunctionNode n, EvalContext ctx)
        {
            if (WrongArgs(n, 3, 6)) return CellValue.FromError(Errors.Value);
            CellValue lookup = Arg(n, 0, ctx);
            if (lookup.IsError) return lookup;
            CellValue lookupRange = Arg(n, 1, ctx);
            CellValue returnRange = Arg(n, 2, ctx);
            if (lookupRange.Kind != ValueKind.Range || returnRange.Kind != ValueKind.Range)
                return CellValue.FromError(Errors.Value);
            RangeRef lr = ClampRange(lookupRange.Range);
            RangeRef rr = ClampRange(returnRange.Range);
            bool vertical;
            int count;
            if (lr.Cols == 1 && (lr.Rows > 1 || rr.Rows > 1))
            {
                vertical = true; count = lr.Rows;
                if (rr.Rows != count || rr.Cols != 1) return CellValue.FromError(Errors.Value);
            }
            else if (lr.Rows == 1)
            {
                vertical = false; count = lr.Cols;
                if (rr.Cols != count || rr.Rows != 1) return CellValue.FromError(Errors.Value);
            }
            else return CellValue.FromError(Errors.Value);

            int matchMode = 0, searchMode = 1;
            CellValue err = CellValue.Empty;
            if (n.Args.Count >= 5)
            {
                double d;
                if (!GetNumber(n, 4, ctx, out d, out err)) return err;
                matchMode = (int)Math.Truncate(d);
            }
            if (n.Args.Count >= 6)
            {
                double d;
                if (!GetNumber(n, 5, ctx, out d, out err)) return err;
                searchMode = (int)Math.Truncate(d);
            }
            if (matchMode == 0 && searchMode == 1)
            {
                if (lookup.Kind == ValueKind.Empty)
                {
                    for (int k = 0; k < count; k++)
                    {
                        CellValue key = vertical ? ctx.GetCell(lr.Sheet, lr.Row1 + k, lr.Col1)
                                                 : ctx.GetCell(lr.Sheet, lr.Row1, lr.Col1 + k);
                        if (key.IsError) continue;
                        if (!ValuesEqual(key, lookup)) continue;
                        return vertical ? ctx.GetCell(rr.Sheet, rr.Row1 + k, rr.Col1)
                                        : ctx.GetCell(rr.Sheet, rr.Row1, rr.Col1 + k);
                    }
                    if (n.Args.Count >= 4) return Arg(n, 3, ctx);
                    return CellValue.FromError(Errors.NA);
                }
                // Coincidencia exacta desde el principio: mismo índice que BUSCARV.
                // Antes recorría el rango entero en cada llamada.
                Dictionary<string, int> cache = ctx.LookupIndex(
                    "x|" + (lr.Sheet == null ? "" : lr.Sheet.Name) + "|" + lr.Row1 + "," + lr.Col1 +
                    "," + lr.Rows + "," + lr.Cols + "|" + (vertical ? "c" : "r"),
                    delegate { return BuildLookupIndex(ctx, lr, vertical, count); });
                string lookupKey = EvalUtil.LookupKey(lookup);
                int hit;
                if (lookupKey != null && cache.TryGetValue(lookupKey, out hit))
                    return vertical ? ctx.GetCell(rr.Sheet, rr.Row1 + hit, rr.Col1)
                                    : ctx.GetCell(rr.Sheet, rr.Row1, rr.Col1 + hit);
                if (n.Args.Count >= 4) return Arg(n, 3, ctx);
                return CellValue.FromError(Errors.NA);
            }
            int best = -1;
            bool exact = false;
            int start = searchMode < 0 ? count - 1 : 0;
            int step = searchMode < 0 ? -1 : 1;
            for (int k = 0; k < count; k++)
            {
                int i = start + k * step;
                CellValue key = vertical ? ctx.GetCell(lr.Sheet, lr.Row1 + i, lr.Col1)
                                         : ctx.GetCell(lr.Sheet, lr.Row1, lr.Col1 + i);
                if (key.IsError) continue;
                int cmp = EvalUtil.Compare(key, lookup);
                if (cmp == 0) { best = i; exact = true; break; }
                if (matchMode == -1 && cmp < 0 && (best < 0 || cmp >= 0)) best = i;
                else if (matchMode == 1 && cmp > 0 && (best < 0 || cmp <= 0)) best = i;
            }
            if (best < 0)
            {
                if (n.Args.Count >= 4) return Arg(n, 3, ctx);
                return CellValue.FromError(Errors.NA);
            }
            if (!exact && matchMode == 0)
            {
                if (n.Args.Count >= 4) return Arg(n, 3, ctx);
                return CellValue.FromError(Errors.NA);
            }
            return vertical ? ctx.GetCell(rr.Sheet, rr.Row1 + best, rr.Col1)
                            : ctx.GetCell(rr.Sheet, rr.Row1, rr.Col1 + best);
        }

        private static CellValue FnXMatch(FunctionNode n, EvalContext ctx)
        {
            if (WrongArgs(n, 2, 4)) return CellValue.FromError(Errors.Value);
            CellValue lookup = Arg(n, 0, ctx);
            if (lookup.IsError) return lookup;
            CellValue rangeValue = Arg(n, 1, ctx);
            if (rangeValue.Kind != ValueKind.Range) return CellValue.FromError(Errors.Value);
            RangeRef r = ClampRange(rangeValue.Range);
            bool vertical = r.Cols == 1;
            if (!vertical && r.Rows != 1) return CellValue.FromError(Errors.Value);
            int count = vertical ? r.Rows : r.Cols;
            int matchMode = 0, searchMode = 1;
            CellValue err = CellValue.Empty;
            if (n.Args.Count >= 3)
            {
                double d;
                if (!GetNumber(n, 2, ctx, out d, out err)) return err;
                matchMode = (int)Math.Truncate(d);
            }
            if (n.Args.Count >= 4)
            {
                double d;
                if (!GetNumber(n, 3, ctx, out d, out err)) return err;
                searchMode = (int)Math.Truncate(d);
            }
            int best = -1;
            bool exact = false;
            int start = searchMode < 0 ? count - 1 : 0;
            int step = searchMode < 0 ? -1 : 1;
            for (int k = 0; k < count; k++)
            {
                int i = start + k * step;
                CellValue key = vertical ? ctx.GetCell(r.Sheet, r.Row1 + i, r.Col1)
                                         : ctx.GetCell(r.Sheet, r.Row1, r.Col1 + i);
                if (key.IsError) continue;
                int cmp = EvalUtil.Compare(key, lookup);
                if (cmp == 0) { best = i; exact = true; break; }
                if (matchMode == -1 && cmp < 0) best = i;
                else if (matchMode == 1 && cmp > 0 && (best < 0 || cmp <= 0)) best = i;
            }
            if (best < 0 || (!exact && matchMode == 0)) return CellValue.FromError(Errors.NA);
            return CellValue.FromNumber(best + 1);
        }

        /// <summary>
        /// Índice valor → primera posición de la columna (o fila) buscada, para
        /// coincidencias exactas. Distingue tipo y texto, y se guarda en la
        /// pasada de cálculo: se reutiliza entre fórmulas y se descarta al final.
        /// </summary>
        private static Dictionary<string, int> BuildLookupIndex(EvalContext ctx, RangeRef r,
                                                                bool vertical, int limit)
        {
            Dictionary<string, int> index = new Dictionary<string, int>(EvalUtil.TextComparer);
            for (int k = 0; k < limit; k++)
            {
                CellValue value = vertical ? ctx.GetCell(r.Sheet, r.Row1 + k, r.Col1)
                                           : ctx.GetCell(r.Sheet, r.Row1, r.Col1 + k);
                if (value.IsError) continue;
                string key = EvalUtil.LookupKey(value);
                if (key != null && !index.ContainsKey(key)) index[key] = k;
                if (value.Kind == ValueKind.Empty)
                {
                    // Excel compara la celda vacía con 0, con "" y con FALSO;
                    // se indexa también bajo esas claves para no perder esas
                    // coincidencias.
                    if (!index.ContainsKey("n0")) index["n0"] = k;
                    if (!index.ContainsKey("t")) index["t"] = k;
                    if (!index.ContainsKey("b0")) index["b0"] = k;
                }
            }
            return index;
        }

        private static CellValue FnVLookup(FunctionNode n, EvalContext ctx, bool vertical)
        {
            if (WrongArgs(n, 3, 4)) return CellValue.FromError(Errors.Value);
            CellValue lookup = Arg(n, 0, ctx);
            if (lookup.IsError) return lookup;
            CellValue tableValue = Arg(n, 1, ctx);
            if (tableValue.IsError) return tableValue;
            if (tableValue.Kind != ValueKind.Range) return CellValue.FromError(Errors.Value);
            double indexDouble; CellValue err = CellValue.Empty;
            if (!GetNumber(n, 2, ctx, out indexDouble, out err)) return err;
            int index = (int)Math.Truncate(indexDouble);
            if (index < 1) return CellValue.FromError(Errors.Value);
            bool approximate = true;
            if (n.Args.Count >= 4)
            {
                bool b;
                if (!GetBool(n, 3, ctx, out b, out err)) return err;
                approximate = b;
            }
            RangeRef r = ClampRange(tableValue.Range);
            int limit = vertical ? r.Rows : r.Cols;
            int indexLimit = vertical ? r.Cols : r.Rows;
            if (index > indexLimit) return CellValue.FromError(Errors.Ref);
            if (!approximate)
            {
                if (lookup.Kind == ValueKind.Empty)
                {
                    // Una referencia vacía casa con vacíos, 0, "" y FALSO: no se
                    // indexa para no multiplicar claves.
                    for (int k = 0; k < limit; k++)
                    {
                        CellValue key = vertical ? ctx.GetCell(r.Sheet, r.Row1 + k, r.Col1)
                                                 : ctx.GetCell(r.Sheet, r.Row1, r.Col1 + k);
                        if (key.IsError) continue;
                        if (!ValuesEqual(key, lookup)) continue;
                        if (vertical) return ctx.GetCell(r.Sheet, r.Row1 + k, r.Col1 + index - 1);
                        return ctx.GetCell(r.Sheet, r.Row1 + index - 1, r.Col1 + k);
                    }
                    return CellValue.FromError(Errors.NA);
                }
                string pattern = lookup.Kind == ValueKind.Text ? (lookup.Text ?? "") : null;
                if (pattern != null && Criteria.HasWildcards(pattern))
                {
                    // Con comodines no hay índice: barrido con la misma rutina
                    // que CONTAR.SI. Solo casa contra celdas de texto, como Excel.
                    for (int k = 0; k < limit; k++)
                    {
                        CellValue key = vertical ? ctx.GetCell(r.Sheet, r.Row1 + k, r.Col1)
                                                 : ctx.GetCell(r.Sheet, r.Row1, r.Col1 + k);
                        if (key.IsError || key.Kind != ValueKind.Text) continue;
                        if (!Criteria.WildcardMatch(pattern, key.Text ?? "")) continue;
                        if (vertical) return ctx.GetCell(r.Sheet, r.Row1 + k, r.Col1 + index - 1);
                        return ctx.GetCell(r.Sheet, r.Row1 + index - 1, r.Col1 + k);
                    }
                    return CellValue.FromError(Errors.NA);
                }
                // Búsqueda exacta con índice de primera aparición. La clave ya
                // está redondeada a 15 cifras, así que si no está es #N/A seguro:
                // no hace falta recorrer la tabla otra vez.
                Dictionary<string, int> cache = ctx.LookupIndex(
                    "v|" + (r.Sheet == null ? "" : r.Sheet.Name) + "|" + r.Row1 + "," + r.Col1 +
                    "," + r.Rows + "," + r.Cols + "|" + (vertical ? "c" : "r"),
                    delegate { return BuildLookupIndex(ctx, r, vertical, limit); });
                string lookupKey = EvalUtil.LookupKey(lookup);
                int hit;
                if (lookupKey != null && cache.TryGetValue(lookupKey, out hit))
                {
                    if (vertical) return ctx.GetCell(r.Sheet, r.Row1 + hit, r.Col1 + index - 1);
                    return ctx.GetCell(r.Sheet, r.Row1 + index - 1, r.Col1 + hit);
                }
                return CellValue.FromError(Errors.NA);
            }
            int best = -1;
            for (int k = 0; k < limit; k++)
            {
                CellValue key = vertical ? ctx.GetCell(r.Sheet, r.Row1 + k, r.Col1)
                                         : ctx.GetCell(r.Sheet, r.Row1, r.Col1 + k);
                if (key.IsError) return key;
                {
                    int cmp = EvalUtil.Compare(key, lookup);
                    if (cmp <= 0) best = k;
                    else break;
                }
            }
            if (best < 0) return CellValue.FromError(Errors.NA);
            if (vertical)
                return ctx.GetCell(r.Sheet, r.Row1 + best, r.Col1 + index - 1);
            return ctx.GetCell(r.Sheet, r.Row1 + index - 1, r.Col1 + best);
        }

        private static CellValue FnIndex(FunctionNode n, EvalContext ctx)
        {
            if (WrongArgs(n, 2, 3)) return CellValue.FromError(Errors.Value);
            CellValue tableValue = Arg(n, 0, ctx);
            if (tableValue.IsError) return tableValue;
            double rowD, colD = 1; CellValue err = CellValue.Empty;
            if (!GetNumber(n, 1, ctx, out rowD, out err)) return err;
            int rowArg = (int)Math.Truncate(rowD);
            int colArg = 1;
            if (n.Args.Count >= 3 && !GetNumber(n, 2, ctx, out colD, out err)) return err;
            colArg = (int)Math.Truncate(colD);
            if (tableValue.Kind == ValueKind.Array)
            {
                List<CellValue> array = tableValue.Values ?? new List<CellValue>();
                int rows = tableValue.ArrayRows > 0 ? tableValue.ArrayRows : 1;
                int cols = tableValue.ArrayCols > 0 ? tableValue.ArrayCols : Math.Max(1, array.Count);
                if (n.Args.Count < 3)
                {
                    if (cols > 1 && rows == 1) { colArg = rowArg; rowArg = 1; }
                    else colArg = 1;
                }
                if (rowArg < 1 || colArg < 1 || rowArg > rows || colArg > cols)
                    return CellValue.FromError(Errors.Ref);
                int index = (rowArg - 1) * cols + (colArg - 1);
                if (index < 0 || index >= array.Count) return CellValue.FromError(Errors.Ref);
                return array[index];
            }
            if (tableValue.Kind != ValueKind.Range) return CellValue.FromError(Errors.Value);
            RangeRef r = ClampRange(tableValue.Range);
            if (n.Args.Count < 3)
            {
                if (r.Rows == 1 && r.Cols > 1) { colArg = rowArg; rowArg = 1; }
                else colArg = 1;
            }
            if (rowArg == 0 || colArg == 0)
            {
                // Excel: 0 en fila devuelve la columna entera; 0 en columna, la fila entera.
                if (rowArg == 0 && colArg == 0) return CellValue.FromRange(r);
                if (rowArg == 0)
                {
                    if (colArg > r.Cols) return CellValue.FromError(Errors.Ref);
                    return CellValue.FromRange(new RangeRef(r.Sheet, r.Row1, r.Col1 + colArg - 1, r.Row2, r.Col1 + colArg - 1));
                }
                if (rowArg > r.Rows) return CellValue.FromError(Errors.Ref);
                return CellValue.FromRange(new RangeRef(r.Sheet, r.Row1 + rowArg - 1, r.Col1, r.Row1 + rowArg - 1, r.Col2));
            }
            if (rowArg < 1 || colArg < 1) return CellValue.FromError(Errors.Value);
            if (rowArg > r.Rows || colArg > r.Cols) return CellValue.FromError(Errors.Ref);
            return ctx.GetCell(r.Sheet, r.Row1 + rowArg - 1, r.Col1 + colArg - 1);
        }

        private static CellValue FnMatch(FunctionNode n, EvalContext ctx)
        {
            if (WrongArgs(n, 2, 3)) return CellValue.FromError(Errors.Value);
            CellValue lookup = Arg(n, 0, ctx);
            if (lookup.IsError) return lookup;
            CellValue rangeValue = Arg(n, 1, ctx);
            if (rangeValue.IsError) return rangeValue;
            if (rangeValue.Kind != ValueKind.Range) return CellValue.FromError(Errors.Value);
            double typeD = 1; CellValue err = CellValue.Empty;
            if (n.Args.Count >= 3 && !GetNumber(n, 2, ctx, out typeD, out err)) return err;
            int type = (int)Math.Truncate(typeD);
            RangeRef r = ClampRange(rangeValue.Range);
            bool vertical = r.Cols == 1;
            if (!vertical && r.Rows != 1) return CellValue.FromError(Errors.NA);
            int limit = vertical ? r.Rows : r.Cols;
            if (type == 0)
            {
                if (lookup.Kind == ValueKind.Empty)
                {
                    for (int k = 0; k < limit; k++)
                    {
                        CellValue v = vertical ? ctx.GetCell(r.Sheet, r.Row1 + k, r.Col1)
                                               : ctx.GetCell(r.Sheet, r.Row1, r.Col1 + k);
                        if (v.IsError) continue;
                        if (ValuesEqual(v, lookup)) return CellValue.FromNumber(k + 1);
                    }
                    return CellValue.FromError(Errors.NA);
                }
                string pattern = lookup.Kind == ValueKind.Text ? (lookup.Text ?? "") : null;
                if (pattern != null && Criteria.HasWildcards(pattern))
                {
                    for (int k = 0; k < limit; k++)
                    {
                        CellValue v = vertical ? ctx.GetCell(r.Sheet, r.Row1 + k, r.Col1)
                                               : ctx.GetCell(r.Sheet, r.Row1, r.Col1 + k);
                        if (v.IsError || v.Kind != ValueKind.Text) continue;
                        if (Criteria.WildcardMatch(pattern, v.Text ?? ""))
                            return CellValue.FromNumber(k + 1);
                    }
                    return CellValue.FromError(Errors.NA);
                }
                // Coincidencia exacta: mismo índice que BUSCARV. Si la clave no
                // está, es #N/A definitivo.
                Dictionary<string, int> cache = ctx.LookupIndex(
                    "m|" + (r.Sheet == null ? "" : r.Sheet.Name) + "|" + r.Row1 + "," + r.Col1 +
                    "," + r.Rows + "," + r.Cols + "|" + (vertical ? "c" : "r"),
                    delegate { return BuildLookupIndex(ctx, r, vertical, limit); });
                string lookupKey = EvalUtil.LookupKey(lookup);
                int hit;
                if (lookupKey != null && cache.TryGetValue(lookupKey, out hit))
                    return CellValue.FromNumber(hit + 1);
                return CellValue.FromError(Errors.NA);
            }
            int best = -1;
            for (int k = 0; k < limit; k++)
            {
                CellValue v = vertical ? ctx.GetCell(r.Sheet, r.Row1 + k, r.Col1)
                                       : ctx.GetCell(r.Sheet, r.Row1, r.Col1 + k);
                if (v.IsError) continue;
                if (type > 0)
                {
                    if (EvalUtil.Compare(v, lookup) <= 0) best = k;
                    else break;
                }
                else
                {
                    if (EvalUtil.Compare(v, lookup) >= 0) best = k;
                    else break;
                }
            }
            if (best >= 0) return CellValue.FromNumber(best + 1);
            return CellValue.FromError(Errors.NA);
        }

        private sealed class Criteria
        {
            private readonly string _op;
            private readonly bool _numeric;
            private readonly double _number;
            private readonly string _text;
            private readonly bool _blank;
            private readonly Regex _regex;

            public Criteria(CellValue value)
            {
                _op = "=";
                _numeric = false; _number = 0; _text = ""; _blank = false;
                if (value.IsError) return;
                if (value.Kind == ValueKind.Number)
                {
                    _numeric = true; _number = value.Number;
                    return;
                }
                if (value.Kind == ValueKind.Bool)
                {
                    _text = value.Bool ? "VERDADERO" : "FALSO";
                    return;
                }
                string s = value.Kind == ValueKind.Empty ? "" : (value.Text ?? "");
                if (s.Length > 0 && (s[0] == '=' || s[0] == '<' || s[0] == '>'))
                {
                    if (s.StartsWith(">=", StringComparison.Ordinal) || s.StartsWith("<=", StringComparison.Ordinal) ||
                        s.StartsWith("<>", StringComparison.Ordinal))
                    {
                        _op = s.Substring(0, 2);
                        s = s.Substring(2);
                    }
                    else
                    {
                        _op = s.Substring(0, 1);
                        s = s.Substring(1);
                    }
                }
                s = s.Trim();
                if (s.Length == 0)
                {
                    _blank = true;
                    _text = "";
                }
                else
                {
                    double n;
                    if (NumberParser.TryParse(s, out n) && s.IndexOf('*') < 0 && s.IndexOf('?') < 0)
                    {
                        _numeric = true; _number = n;
                    }
                    else
                    {
                        _text = s;
                        if (s.IndexOf('*') >= 0 || s.IndexOf('?') >= 0)
                            if (s.Length <= 512)
                            {
                                _regex = new Regex("^" + WildcardToRegex(s) + "$",
                                    RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
                                    TimeSpan.FromMilliseconds(250));
                            }
                    }
                }
            }

            private static string WildcardToRegex(string s)
            {
                StringBuilder sb = new StringBuilder();
                for (int i = 0; i < s.Length; i++)
                {
                    char c = s[i];
                    if (c == '~' && i + 1 < s.Length) { i++; sb.Append(Regex.Escape(s[i].ToString())); }
                    else if (c == '*') sb.Append(".*");
                    else if (c == '?') sb.Append(".");
                    else sb.Append(Regex.Escape(c.ToString()));
                }
                return sb.ToString();
            }

            /// <summary>¿El texto trae comodines de Excel (* o ?)?</summary>
            internal static bool HasWildcards(string s)
            {
                if (string.IsNullOrEmpty(s)) return false;
                for (int i = 0; i < s.Length; i++)
                    if (s[i] == '*' || s[i] == '?') return true;
                return false;
            }

            /// <summary>
            /// Comodines de Excel sobre texto: * cualquier secuencia, ? un
            /// carácter, ~ escapa el siguiente. Sin distinguir mayúsculas.
            /// </summary>
            internal static bool WildcardMatch(string pattern, string text)
            {
                if (pattern == null) return string.IsNullOrEmpty(text);
                if (text == null) text = "";
                int p = 0, t = 0, star = -1, mark = 0;
                while (t < text.Length)
                {
                    if (p < pattern.Length)
                    {
                        char pc = pattern[p];
                        if (pc == '~' && p + 1 < pattern.Length)
                        {
                            if (SameChar(pattern[p + 1], text[t])) { p += 2; t++; continue; }
                        }
                        else if (pc == '?') { p++; t++; continue; }
                        else if (pc == '*') { star = p++; mark = t; continue; }
                        else if (SameChar(pc, text[t])) { p++; t++; continue; }
                    }
                    if (star >= 0) { p = star + 1; t = ++mark; continue; }
                    return false;
                }
                while (p < pattern.Length && pattern[p] == '*') p++;
                return p == pattern.Length;
            }

            private static bool SameChar(char a, char b)
            {
                return char.ToUpperInvariant(a) == char.ToUpperInvariant(b);
            }

            /// <summary>
            /// Clave para el índice de agregados, o false si el criterio no es una
            /// igualdad indexable (comodines, &lt;&gt;, etc.).
            /// </summary>
            internal bool TryIndexKey(out bool numeric, out string key)
            {
                numeric = _numeric;
                key = null;
                if (_regex != null || _op != "=") return false;
                if (_numeric)
                {
                    double canonical = EvalUtil.Canonical(_number);
                    if (canonical == 0) canonical = 0;
                    key = "n" + canonical.ToString("R", CultureInfo.InvariantCulture);
                    return true;
                }
                key = "t" + (_text ?? "");
                return true;
            }

            public bool Matches(CellValue v)
            {
                if (v.IsError) return false;
                if (_blank)
                {
                    bool blank = v.Kind == ValueKind.Empty || (v.Kind == ValueKind.Text && (v.Text ?? "").Length == 0);
                    return _op == "<>" ? !blank : blank;
                }
                if (_numeric)
                {
                    double d;
                    if (v.Kind == ValueKind.Number) d = v.Number;
                    else if (v.Kind == ValueKind.Empty) d = 0;
                    else if (v.Kind == ValueKind.Bool) d = v.Bool ? 1 : 0;
                    else return _op == "<>";
                    int cmp = EvalUtil.CompareNumbers(d, _number);
                    return Apply(cmp);
                }
                string text;
                if (v.Kind == ValueKind.Text) text = v.Text ?? "";
                else if (v.Kind == ValueKind.Empty) text = "";
                else if (v.Kind == ValueKind.Number) text = NumberFormatter.FormatGeneral(v.Number);
                else text = v.Bool ? "VERDADERO" : "FALSO";
                if (_regex != null)
                {
                    try
                    {
                        bool m = _regex.IsMatch(text);
                        return _op == "<>" ? !m : m;
                    }
                    catch (RegexMatchTimeoutException)
                    {
                        return false;
                    }
                }
                int c = EvalUtil.TextComparer.Compare(text, _text);
                return Apply(c);
            }

            private bool Apply(int cmp)
            {
                switch (_op)
                {
                    case "=": return cmp == 0;
                    case "<>": return cmp != 0;
                    case "<": return cmp < 0;
                    case ">": return cmp > 0;
                    case "<=": return cmp <= 0;
                    default: return cmp >= 0;
                }
            }
        }
    }

    public sealed class FunctionInfo
    {
        public readonly string Name;
        public readonly string Signature;
        public readonly string Category;
        public readonly string Description;

        public FunctionInfo(string name, string signature, string category, string description)
        {
            Name = name; Signature = signature; Category = category; Description = description;
        }

        public override string ToString()
        {
            return Name + "   " + Signature;
        }
    }

    public static class FunctionCatalog
    {
        private static readonly List<FunctionInfo> _all = Build();

        public static List<FunctionInfo> All { get { return _all; } }

        private static void Add(List<FunctionInfo> list, string name, string sig, string cat, string desc)
        {
            list.Add(new FunctionInfo(name, sig, cat, desc));
        }

        private static void CompleteCatalog(List<FunctionInfo> list)
        {
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int k = 0; k < list.Count; k++) seen.Add(Normalize(list[k].Name));
            List<string> catalog = Builtins.CatalogLines();
            for (int i = 0; i < catalog.Count; i++)
            {
                string line = catalog[i];
                string canonical = line;
                string display = line;
                int marker = line.IndexOf("   (");
                if (marker > 0)
                {
                    canonical = line.Substring(0, marker).Trim();
                    display = line.Substring(marker + 4).Trim().TrimEnd(new char[] { ')' }).Trim();
                }
                if (seen.Contains(Normalize(canonical)) || seen.Contains(Normalize(display))) continue;
                string name = string.IsNullOrEmpty(display) ? canonical : display;
                seen.Add(Normalize(name));
                string signature = name + "(...)";
                string category = CategoryFor(canonical);
                string description = "Función de Mini Cell. Al escribir = y el nombre aparecen los argumentos.";
                string helpSignature, helpDescription, helpCategory;
                if (FunctionHelp.TryGet(canonical, out helpSignature, out helpDescription, out helpCategory) ||
                    FunctionHelp.TryGet(display, out helpSignature, out helpDescription, out helpCategory))
                {
                    signature = helpSignature;
                    description = helpDescription;
                    category = helpCategory;
                }
                list.Add(new FunctionInfo(name, signature, category, description));
            }
        }

        private static bool IsDatabase(string name)
        {
            switch (name)
            {
                case "DSUM": case "DAVERAGE": case "DCOUNT": case "DCOUNTA": case "DGET":
                case "DMAX": case "DMIN": case "DPRODUCT": case "DSTDEV": case "DVAR":
                case "DSTDEVP": case "DVARP": return true;
            }
            return false;
        }

        private static string CategoryFor(string canonical)
        {
            string name = (canonical ?? "").ToUpperInvariant();
            if (name.StartsWith("IM") && name.Length > 2) return "Complejos";
            if (IsDatabase(name)) return "Base de datos";
            if (name.StartsWith("DEC.A.") || name.StartsWith("BIN.A.") || name.StartsWith("HEX.A.") ||
                name.StartsWith("OCT.A.") || name == "CONVERT") return "Ingeniería";
            if (name == "PRICE" || name == "YIELD" || name == "DURATION" || name == "MDURATION" ||
                name == "DISC" || name == "INTRATE" || name.StartsWith("TASA")) return "Financieras";
            if (name.StartsWith("REGEX") || name.Length == 0) return "Texto";
            return "Otras";
        }

        private static string Normalize(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            string upper = text.Trim().ToUpperInvariant().Replace('Ñ', 'N');
            return upper;
        }

        private static List<FunctionInfo> Build()
        {
            List<FunctionInfo> l = new List<FunctionInfo>();
            Add(l, "SUMA", "SUMA(número1; [número2]; ...)", "Matemáticas", "Suma todos los números de un rango o lista.");
            Add(l, "PROMEDIO", "PROMEDIO(número1; [número2]; ...)", "Estadística", "Calcula la media aritmética de los números.");
            Add(l, "MIN", "MIN(número1; [número2]; ...)", "Estadística", "Devuelve el valor mínimo.");
            Add(l, "MAX", "MAX(número1; [número2]; ...)", "Estadística", "Devuelve el valor máximo.");
            Add(l, "CONTAR", "CONTAR(valor1; [valor2]; ...)", "Estadística", "Cuenta las celdas que contienen números.");
            Add(l, "CONTARA", "CONTARA(valor1; [valor2]; ...)", "Estadística", "Cuenta las celdas no vacías.");
            Add(l, "SI", "SI(prueba; valor_si_verdadero; [valor_si_falso])", "Lógica", "Devuelve un valor u otro según una condición.");
            Add(l, "Y", "Y(condición1; [condición2]; ...)", "Lógica", "Devuelve VERDADERO si todas las condiciones son verdaderas.");
            Add(l, "O", "O(condición1; [condición2]; ...)", "Lógica", "Devuelve VERDADERO si alguna condición es verdadera.");
            Add(l, "SI.ERROR", "SI.ERROR(valor; valor_si_error)", "Lógica", "Devuelve una alternativa cuando hay un error.");
            Add(l, "REDONDEAR", "REDONDEAR(número; núm_decimales)", "Matemáticas", "Redondea un número al número de decimales indicado.");
            Add(l, "ENTERO", "ENTERO(número)", "Matemáticas", "Redondea un número hacia abajo hasta el entero más próximo.");
            Add(l, "RESIDUO", "RESIDUO(número; divisor)", "Matemáticas", "Devuelve el resto de una división.");
            Add(l, "RAIZ", "RAIZ(número)", "Matemáticas", "Devuelve la raíz cuadrada positiva.");
            Add(l, "POTENCIA", "POTENCIA(número; exponente)", "Matemáticas", "Eleva un número a una potencia.");
            Add(l, "SUMAPRODUCTO", "SUMAPRODUCTO(matriz1; [matriz2]; ...)", "Matemáticas", "Multiplica los elementos correspondientes y suma los productos.");
            Add(l, "SUMAR.SI", "SUMAR.SI(rango; criterio; [rango_suma])", "Matemáticas", "Suma las celdas que cumplen un criterio.");
            Add(l, "CONTAR.SI", "CONTAR.SI(rango; criterio)", "Estadística", "Cuenta las celdas que cumplen un criterio.");
            Add(l, "BUSCARV", "BUSCARV(valor; tabla; índice_col; [aproximado])", "Búsqueda", "Busca un valor en la primera columna de una tabla.");
            Add(l, "BUSCARH", "BUSCARH(valor; tabla; índice_fila; [aproximado])", "Búsqueda", "Busca un valor en la primera fila de una tabla.");
            Add(l, "INDICE", "INDICE(matriz; fila; [columna])", "Búsqueda", "Devuelve el valor de una posición de una matriz.");
            Add(l, "COINCIDIR", "COINCIDIR(valor; matriz; [tipo])", "Búsqueda", "Devuelve la posición de un valor en una matriz.");
            Add(l, "ELEGIR", "ELEGIR(índice; valor1; [valor2]; ...)", "Búsqueda", "Elige un valor de una lista según su posición.");
            Add(l, "LARGO", "LARGO(texto)", "Texto", "Devuelve el número de caracteres de un texto.");
            Add(l, "IZQUIERDA", "IZQUIERDA(texto; [núm_caracteres])", "Texto", "Devuelve los primeros caracteres de un texto.");
            Add(l, "DERECHA", "DERECHA(texto; [núm_caracteres])", "Texto", "Devuelve los últimos caracteres de un texto.");
            Add(l, "EXTRAE", "EXTRAE(texto; posición; núm_caracteres)", "Texto", "Devuelve caracteres de un texto a partir de una posición.");
            Add(l, "MAYUSC", "MAYUSC(texto)", "Texto", "Convierte el texto a mayúsculas.");
            Add(l, "MINUSC", "MINUSC(texto)", "Texto", "Convierte el texto a minúsculas.");
            Add(l, "CONCATENAR", "CONCATENAR(texto1; [texto2]; ...)", "Texto", "Une varios textos en uno solo.");
            Add(l, "TEXTO", "TEXTO(valor; formato)", "Texto", "Convierte un valor en texto con formato.");
            Add(l, "HOY", "HOY()", "Fecha", "Devuelve la fecha actual.");
            Add(l, "AHORA", "AHORA()", "Fecha", "Devuelve la fecha y hora actuales.");
            Add(l, "FECHA", "FECHA(año; mes; día)", "Fecha", "Construye una fecha a partir de año, mes y día.");
            Add(l, "AÑO", "AÑO(fecha)", "Fecha", "Extrae el año de una fecha.");
            Add(l, "MES", "MES(fecha)", "Fecha", "Extrae el mes de una fecha.");
            Add(l, "DIA", "DIA(fecha)", "Fecha", "Extrae el día de una fecha.");
            Add(l, "K.ESIMO.MAYOR", "K.ESIMO.MAYOR(matriz; k)", "Estadística", "Devuelve el k-ésimo valor mayor.");
            Add(l, "K.ESIMO.MENOR", "K.ESIMO.MENOR(matriz; k)", "Estadística", "Devuelve el k-ésimo valor menor.");
            Add(l, "BUSCAR", "BUSCAR(valor; vector; [resultado])", "Búsqueda", "Busca un valor en un vector.");
            Add(l, "TRANSPONER", "TRANSPONER(matriz)", "Matriz", "Intercambia filas y columnas.");
            Add(l, "PAGO", "PAGO(tasa; nper; va; [vf]; [tipo])", "Financiera", "Calcula el pago de un préstamo.");
            Add(l, "VA", "VA(tasa; nper; pago; [vf]; [tipo])", "Financiera", "Calcula el valor actual.");
            Add(l, "VF", "VF(tasa; nper; pago; [va]; [tipo])", "Financiera", "Calcula el valor futuro.");
            Add(l, "VNA", "VNA(tasa; valor1; ...)", "Financiera", "Calcula el valor actual neto.");
            Add(l, "TIR", "TIR(valores; [estimación])", "Financiera", "Calcula la tasa interna de retorno.");
            Add(l, "INDIRECTO", "INDIRECTO(ref; [a1])", "Búsqueda", "Convierte un texto en referencia.");
            Add(l, "DESREF", "DESREF(ref; filas; columnas; [alto]; [ancho])", "Búsqueda", "Desplaza una referencia.");
            Add(l, "HIPERVINCULO", "HIPERVINCULO(enlace; [texto])", "Búsqueda", "Crea un enlace.");
            Add(l, "MODA", "MODA(número1; ...)", "Estadística", "Devuelve el valor más frecuente.");
            Add(l, "NUM.DE.SEMANA", "NUM.DE.SEMANA(fecha; [tipo])", "Fecha", "Devuelve el número de semana.");
            Add(l, "SUMA.CUADRADOS", "SUMA.CUADRADOS(número1; ...)", "Matemáticas", "Suma los cuadrados.");
            Add(l, "COEF.DE.CORREL", "COEF.DE.CORREL(matriz1; matriz2)", "Estadística", "Calcula la correlación.");
            Add(l, "REEMPLAZAR", "REEMPLAZAR(texto; posición; núm_caracteres; nuevo_texto)", "Texto", "Sustituye caracteres de un texto por otro texto.");
            Add(l, "LIMPIAR", "LIMPIAR(texto)", "Texto", "Quita del texto los caracteres no imprimibles.");
            Add(l, "FACT", "FACT(número)", "Matemáticas", "Devuelve el factorial de un número.");
            Add(l, "NUM.DE.SEMANA.ISO", "NUM.DE.SEMANA.ISO(fecha)", "Fecha", "Devuelve el número de semana ISO 8601.");
            Add(l, "TASA", "TASA(nper; pago; va; [vf]; [tipo]; [estimación])", "Financiera", "Calcula el tipo de interés de una inversión.");
            Add(l, "DIAS360", "DIAS360(inicio; fin; [método])", "Fecha", "Días entre fechas con año de 360 días.");
            Add(l, "FRECUENCIA", "FRECUENCIA(datos; grupos)", "Estadística", "Cuenta valores por intervalos.");
            Add(l, "PRONOSTICO", "PRONOSTICO(x; valores_y; valores_x)", "Estadística", "Calcula un valor por regresión lineal.");
            CompleteCatalog(l);
            l.Sort(delegate(FunctionInfo a, FunctionInfo b)
            {
                return string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase);
            });
            return l;
        }
    }

    /// <summary>
    /// Tolerancias y pasos de las funciones financieras (TIR/TASA y las que
    /// comparten la fórmula límite de tasa cero). Antes eran números sueltos
    /// repartidos por el código; aquí quedan con nombre y con su papel.
    /// </summary>
    internal static class FinanceTolerance
    {
        /// <summary>|tasa| por debajo de esto se usa la fórmula límite (PAGO/VA/VF/TASA).</summary>
        public const double ZeroRate = 1e-12;

        /// <summary>Paso de la derivada numérica de la TIR.</summary>
        public const double DerivativeStep = 1e-6;

        /// <summary>|VNA| que se acepta como raíz de la TIR.</summary>
        public const double IrrRoot = 1e-9;

        /// <summary>Derivada casi nula en la TIR: se abandona Newton y se biseca.</summary>
        public const double DerivativeFloor = 1e-12;

        /// <summary>|ecuación| que se acepta como raíz de la TASA.</summary>
        public const double RateRoot = 1e-10;

        /// <summary>Paso mínimo de la derivada numérica de la TASA.</summary>
        public const double RateStepFloor = 1e-7;

        /// <summary>Paso relativo de la derivada numérica de la TASA.</summary>
        public const double RateStepRelative = 1e-6;

        /// <summary>Cambio de tasa que cuenta como convergencia en la TASA.</summary>
        public const double RateConverged = 1e-12;

        /// <summary>Derivada casi nula en la TASA: se abandona Newton.</summary>
        public const double RateDerivativeFloor = 1e-14;

        /// <summary>Residuo aceptable tras converger en la TASA.</summary>
        public const double RateResidual = 1e-6;
    }
}

namespace MiniCell
{
    /// <summary>Funciones financieras: valor del dinero, depreciacion y descuentos.</summary>
    internal static class FinancialFunctions
    {
        private const double Eps = 1e-12;

        private static bool Num(FunctionNode n, int i, EvalContext ctx, ref CellValue err, out double v)
        {
            return Builtins.GetNumber(n, i, ctx, out v, out err);
        }

        private static bool Opt(FunctionNode n, int i, EvalContext ctx, ref CellValue err, ref double v)
        {
            if (n.Args.Count <= i) return true;
            return Builtins.GetNumber(n, i, ctx, out v, out err);
        }

        private static CellValue Fail(CellValue err)
        {
            return err.IsError ? err : CellValue.FromError(Errors.Value);
        }

        private static double Payment(double rate, double nper, double pv, double fv, double type)
        {
            if (Math.Abs(rate) < Eps) return -(pv + fv) / nper;
            double g = Math.Pow(1 + rate, nper);
            return -(rate * (pv * g + fv)) / ((1 + rate * type) * (g - 1));
        }

        private static double FutureValue(double rate, double nper, double pmt, double pv, double type)
        {
            if (Math.Abs(rate) < Eps) return -(pv + pmt * nper);
            double g = Math.Pow(1 + rate, nper);
            return -(pv * g + pmt * (1 + rate * type) * (g - 1) / rate);
        }

        private static bool Amortize(double rate, int per, int nper, double pv, double fv, double type,
                                     out double interest, out double principal)
        {
            interest = 0; principal = 0;
            if (nper <= 0 || per < 1 || per > nper) return false;
            double pmt = Payment(rate, nper, pv, fv, type);
            double balance = pv;
            for (int i = 1; i <= per; i++)
            {
                interest = (type == 1 && i == 1) ? 0 : -balance * rate;
                principal = pmt - interest;
                balance += principal;
            }
            return true;
        }

        private static bool ReadVector(FunctionNode n, int i, EvalContext ctx, ref CellValue err, out double[] items)
        {
            items = null;
            CellValue arg = Builtins.Arg(n, i, ctx);
            if (arg.IsError) { err = arg; return false; }
            List<double> list = new List<double>();
            if (arg.Kind == ValueKind.Range)
            {
                foreach (CellValue cv in Builtins.RangeValues(arg.Range, ctx))
                {
                    if (cv.IsError) { err = cv; return false; }
                    if (cv.Kind == ValueKind.Empty) continue;
                    if (cv.Kind != ValueKind.Number) { err = CellValue.FromError(Errors.Value); return false; }
                    list.Add(cv.Number);
                }
            }
            else if (arg.Kind == ValueKind.Array && arg.Values != null)
            {
                foreach (CellValue cv in arg.Values)
                {
                    if (cv.IsError) { err = cv; return false; }
                    if (cv.Kind == ValueKind.Empty) continue;
                    if (cv.Kind != ValueKind.Number) { err = CellValue.FromError(Errors.Value); return false; }
                    list.Add(cv.Number);
                }
            }
            else
            {
                if (arg.Kind != ValueKind.Number) { err = CellValue.FromError(Errors.Value); return false; }
                list.Add(arg.Number);
            }
            items = list.ToArray();
            return items.Length > 0;
        }

        private static bool ReadPairs(FunctionNode n, int vi, int di, EvalContext ctx, ref CellValue err,
                                      out double[] values, out double[] days)
        {
            values = null; days = null;
            double[] v, d;
            if (!ReadVector(n, vi, ctx, ref err, out v)) return false;
            if (!ReadVector(n, di, ctx, ref err, out d)) return false;
            if (v.Length != d.Length) { err = CellValue.FromError(Errors.Num); return false; }
            DateTime first = DateTime.MinValue;
            days = new double[v.Length];
            for (int i = 0; i < v.Length; i++)
            {
                DateTime dt;
                if (!Builtins.TryDate(ctx, d[i], out dt)) { err = CellValue.FromError(Errors.Num); return false; }
                if (i == 0) first = dt;
                days[i] = (dt - first).TotalDays;
            }
            values = v;
            return true;
        }

        private static double XnpvAt(double rate, double[] values, double[] days)
        {
            double total = 0;
            for (int i = 0; i < values.Length; i++)
                total += values[i] / Math.Pow(1 + rate, days[i] / 365.0);
            return total;
        }

        private static double SolveXirr(double[] values, double[] days, double guess)
        {
            double rate = guess;
            for (int i = 0; i < 60; i++)
            {
                double f = XnpvAt(rate, values, days);
                double h = 1e-7;
                double df = (XnpvAt(rate + h, values, days) - f) / h;
                if (Math.Abs(df) < 1e-14) break;
                double next = rate - f / df;
                if (next <= -0.999999 || double.IsNaN(next)) break;
                if (Math.Abs(next - rate) < 1e-11) return next;
                rate = next;
            }
            double lo = -0.999999, hi = 10;
            double flo = XnpvAt(lo, values, days), fhi = XnpvAt(hi, values, days);
            if (double.IsNaN(flo) || double.IsNaN(fhi) || flo * fhi > 0) return double.NaN;
            for (int i = 0; i < 200; i++)
            {
                double mid = (lo + hi) / 2;
                double fm = XnpvAt(mid, values, days);
                if (Math.Abs(fm) < 1e-9) return mid;
                if (flo * fm <= 0) { hi = mid; fhi = fm; } else { lo = mid; flo = fm; }
            }
            return (lo + hi) / 2;
        }

        private static int Days360(DateTime a, DateTime b, bool european)
        {
            int d1 = a.Day, d2 = b.Day;
            if (european)
            {
                if (d1 == 31) d1 = 30;
                if (d2 == 31) d2 = 30;
            }
            else
            {
                if (d1 == 31) d1 = 30;
                if (d2 == 31 && d1 == 30) d2 = 30;
            }
            return (b.Year - a.Year) * 360 + (b.Month - a.Month) * 30 + (d2 - d1);
        }

        private static bool HasLeapDay(DateTime a, DateTime b)
        {
            for (int y = a.Year; y <= b.Year; y++)
            {
                if (!DateTime.IsLeapYear(y)) continue;
                DateTime d = new DateTime(y, 2, 29);
                if (d >= a && d <= b) return true;
            }
            return false;
        }

        private static double DaysInYear(DateTime a, DateTime b, int basis)
        {
            if (basis == 0 || basis == 2 || basis == 4) return 360;
            if (basis == 3) return 365;
            return HasLeapDay(a, b) ? 366 : 365;
        }

        private static double YearFraction(DateTime a, DateTime b, int basis)
        {
            if (basis == 0) return Days360(a, b, false) / 360.0;
            if (basis == 4) return Days360(a, b, true) / 360.0;
            double days = (b - a).TotalDays;
            if (basis == 2) return days / 360.0;
            if (basis == 3) return days / 365.0;
            return days / DaysInYear(a, b, 1);
        }

        internal static bool DateArg(FunctionNode n, int i, EvalContext ctx, ref CellValue err, out DateTime dt)
        {
            dt = DateTime.MinValue;
            double serial;
            if (!Num(n, i, ctx, ref err, out serial)) return false;
            if (!Builtins.TryDate(ctx, serial, out dt)) { err = CellValue.FromError(Errors.Num); return false; }
            return true;
        }

        private static bool BasisArg(FunctionNode n, int i, EvalContext ctx, ref CellValue err, out int basis)
        {
            basis = 0;
            if (n.Args.Count <= i) return true;
            double v;
            if (!Num(n, i, ctx, ref err, out v)) return false;
            basis = (int)Math.Round(v);
            if (basis < 0 || basis > 4) { err = CellValue.FromError(Errors.Num); return false; }
            return true;
        }

        public static CellValue FnNper(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 3, 5)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty;
            double rate, pmt, pv, fv = 0, type = 0;
            if (!Num(n, 0, ctx, ref err, out rate)) return err;
            if (!Num(n, 1, ctx, ref err, out pmt)) return err;
            if (!Num(n, 2, ctx, ref err, out pv)) return err;
            if (!Opt(n, 3, ctx, ref err, ref fv)) return err;
            if (!Opt(n, 4, ctx, ref err, ref type)) return err;
            if (Math.Abs(rate) < Eps)
            {
                if (Math.Abs(pmt) < Eps) return CellValue.FromError(Errors.Num);
                return CellValue.FromNumber(-(pv + fv) / pmt);
            }
            double k = pmt * (1 + rate * type) / rate;
            double arg = (k - fv) / (pv + k);
            if (arg <= 0) return CellValue.FromError(Errors.Num);
            return CellValue.FromNumber(Math.Log(arg) / Math.Log(1 + rate));
        }

        public static CellValue FnIpmt(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 4, 6)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty;
            double rate, per, nper, pv, fv = 0, type = 0;
            if (!Num(n, 0, ctx, ref err, out rate)) return err;
            if (!Num(n, 1, ctx, ref err, out per)) return err;
            if (!Num(n, 2, ctx, ref err, out nper)) return err;
            if (!Num(n, 3, ctx, ref err, out pv)) return err;
            if (!Opt(n, 4, ctx, ref err, ref fv)) return err;
            if (!Opt(n, 5, ctx, ref err, ref type)) return err;
            if (rate <= -1 || nper <= 0) return CellValue.FromError(Errors.Num);
            double interest, principal;
            if (!Amortize(rate, (int)Math.Round(per), (int)Math.Round(nper), pv, fv, type, out interest, out principal))
                return CellValue.FromError(Errors.Num);
            return CellValue.FromNumber(interest);
        }

        public static CellValue FnPpmt(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 4, 6)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty;
            double rate, per, nper, pv, fv = 0, type = 0;
            if (!Num(n, 0, ctx, ref err, out rate)) return err;
            if (!Num(n, 1, ctx, ref err, out per)) return err;
            if (!Num(n, 2, ctx, ref err, out nper)) return err;
            if (!Num(n, 3, ctx, ref err, out pv)) return err;
            if (!Opt(n, 4, ctx, ref err, ref fv)) return err;
            if (!Opt(n, 5, ctx, ref err, ref type)) return err;
            if (rate <= -1 || nper <= 0) return CellValue.FromError(Errors.Num);
            double interest, principal;
            if (!Amortize(rate, (int)Math.Round(per), (int)Math.Round(nper), pv, fv, type, out interest, out principal))
                return CellValue.FromError(Errors.Num);
            return CellValue.FromNumber(principal);
        }

        public static CellValue FnCumIpmt(FunctionNode n, EvalContext ctx)
        {
            return Cumulative(n, ctx, true);
        }

        public static CellValue FnCumPrinc(FunctionNode n, EvalContext ctx)
        {
            return Cumulative(n, ctx, false);
        }

        private static CellValue Cumulative(FunctionNode n, EvalContext ctx, bool interestPart)
        {
            if (Builtins.WrongArgs(n, 6, 6)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty;
            double rate, nper, pv, start, end, type;
            if (!Num(n, 0, ctx, ref err, out rate)) return err;
            if (!Num(n, 1, ctx, ref err, out nper)) return err;
            if (!Num(n, 2, ctx, ref err, out pv)) return err;
            if (!Num(n, 3, ctx, ref err, out start)) return err;
            if (!Num(n, 4, ctx, ref err, out end)) return err;
            if (!Num(n, 5, ctx, ref err, out type)) return err;
            int s = (int)Math.Round(start), e = (int)Math.Round(end);
            if (rate <= 0 || nper <= 0 || pv <= 0 || s < 1 || e > nper || s > e || (type != 0 && type != 1))
                return CellValue.FromError(Errors.Num);
            double total = 0;
            for (int per = s; per <= e; per++)
            {
                double interest, principal;
                if (!Amortize(rate, per, (int)Math.Round(nper), pv, 0, type, out interest, out principal))
                    return CellValue.FromError(Errors.Num);
                total += interestPart ? interest : principal;
            }
            return CellValue.FromNumber(total);
        }

        public static CellValue FnIspmt(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 4, 4)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty;
            double rate, per, nper, pv;
            if (!Num(n, 0, ctx, ref err, out rate)) return err;
            if (!Num(n, 1, ctx, ref err, out per)) return err;
            if (!Num(n, 2, ctx, ref err, out nper)) return err;
            if (!Num(n, 3, ctx, ref err, out pv)) return err;
            if (nper == 0) return CellValue.FromError(Errors.Num);
            return CellValue.FromNumber(pv * rate * (per / nper - 1));
        }

        public static CellValue FnFvSchedule(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 2, 2)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty;
            double principal;
            if (!Num(n, 0, ctx, ref err, out principal)) return err;
            double[] rates;
            if (!ReadVector(n, 1, ctx, ref err, out rates)) return err;
            double value = principal;
            for (int i = 0; i < rates.Length; i++) value *= 1 + rates[i];
            return CellValue.FromNumber(value);
        }

        public static CellValue FnXnpv(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 3, 3)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty;
            double rate;
            if (!Num(n, 0, ctx, ref err, out rate)) return err;
            double[] values, days;
            if (!ReadPairs(n, 1, 2, ctx, ref err, out values, out days)) return err;
            if (rate <= -1) return CellValue.FromError(Errors.Num);
            return CellValue.FromNumber(XnpvAt(rate, values, days));
        }

        public static CellValue FnXirr(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 2, 3)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty;
            double[] values, days;
            if (!ReadPairs(n, 0, 1, ctx, ref err, out values, out days)) return err;
            if (values.Length < 2) return CellValue.FromError(Errors.Num);
            double guess = 0.1;
            if (!Opt(n, 2, ctx, ref err, ref guess)) return err;
            double rate = SolveXirr(values, days, guess);
            if (double.IsNaN(rate)) return CellValue.FromError(Errors.Num);
            return CellValue.FromNumber(rate);
        }

        public static CellValue FnSln(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 3, 3)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty;
            double cost, salvage, life;
            if (!Num(n, 0, ctx, ref err, out cost)) return err;
            if (!Num(n, 1, ctx, ref err, out salvage)) return err;
            if (!Num(n, 2, ctx, ref err, out life)) return err;
            if (life == 0) return CellValue.FromError(Errors.Num);
            return CellValue.FromNumber((cost - salvage) / life);
        }

        public static CellValue FnSyd(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 4, 4)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty;
            double cost, salvage, life, per;
            if (!Num(n, 0, ctx, ref err, out cost)) return err;
            if (!Num(n, 1, ctx, ref err, out salvage)) return err;
            if (!Num(n, 2, ctx, ref err, out life)) return err;
            if (!Num(n, 3, ctx, ref err, out per)) return err;
            if (life <= 0 || per <= 0 || per > life) return CellValue.FromError(Errors.Num);
            return CellValue.FromNumber((cost - salvage) * (life - per + 1) * 2 / (life * (life + 1)));
        }

        public static CellValue FnDb(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 4, 5)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty;
            double cost, salvage, life, period, month = 12;
            if (!Num(n, 0, ctx, ref err, out cost)) return err;
            if (!Num(n, 1, ctx, ref err, out salvage)) return err;
            if (!Num(n, 2, ctx, ref err, out life)) return err;
            if (!Num(n, 3, ctx, ref err, out period)) return err;
            if (!Opt(n, 4, ctx, ref err, ref month)) return err;
            if (cost <= 0 || life <= 0 || period <= 0 || period > life + 1) return CellValue.FromError(Errors.Num);
            double rate = Math.Round(1 - Math.Pow(salvage / cost, 1 / life), 3);
            int p = (int)Math.Round(period);
            double total = 0, dep = 0;
            for (int i = 1; i <= p; i++)
            {
                if (i == 1) dep = cost * rate * month / 12;
                else if (i == life + 1) dep = (cost - total) * rate * (12 - month) / 12;
                else dep = (cost - total) * rate;
                total += dep;
            }
            return CellValue.FromNumber(dep);
        }

        public static CellValue FnDdb(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 4, 5)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty;
            double cost, salvage, life, period, factor = 2;
            if (!Num(n, 0, ctx, ref err, out cost)) return err;
            if (!Num(n, 1, ctx, ref err, out salvage)) return err;
            if (!Num(n, 2, ctx, ref err, out life)) return err;
            if (!Num(n, 3, ctx, ref err, out period)) return err;
            if (!Opt(n, 4, ctx, ref err, ref factor)) return err;
            if (cost < 0 || salvage < 0 || life <= 0 || period <= 0 || period > life) return CellValue.FromError(Errors.Num);
            double rate = factor / life;
            if (rate >= 1) rate = 1;
            double total = 0, dep = 0;
            for (int i = 1; i <= (int)Math.Round(period); i++)
            {
                dep = (cost - total) * rate;
                if (dep > cost - salvage - total) dep = cost - salvage - total;
                if (dep < 0) dep = 0;
                total += dep;
            }
            return CellValue.FromNumber(dep);
        }

        public static CellValue FnVdb(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 5, 7)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty;
            double cost, salvage, life, start, end, factor = 2, noSwitch = 0;
            if (!Num(n, 0, ctx, ref err, out cost)) return err;
            if (!Num(n, 1, ctx, ref err, out salvage)) return err;
            if (!Num(n, 2, ctx, ref err, out life)) return err;
            if (!Num(n, 3, ctx, ref err, out start)) return err;
            if (!Num(n, 4, ctx, ref err, out end)) return err;
            if (!Opt(n, 5, ctx, ref err, ref factor)) return err;
            if (!Opt(n, 6, ctx, ref err, ref noSwitch)) return err;
            if (cost < 0 || salvage < 0 || life <= 0 || start < 0 || end < start) return CellValue.FromError(Errors.Num);
            double total = 0;
            for (int i = (int)Math.Floor(start) + 1; i <= (int)Math.Ceiling(end); i++)
            {
                double dep = DdbPeriod(cost, salvage, life, i, factor, noSwitch != 0);
                total += dep;
            }
            return CellValue.FromNumber(total);
        }

        private static double DdbPeriod(double cost, double salvage, double life, int period, double factor, bool noSwitch)
        {
            double rate = factor / life;
            if (rate >= 1) rate = 1;
            double total = 0, dep = 0;
            for (int i = 1; i <= period; i++)
            {
                dep = (cost - total) * rate;
                if (!noSwitch)
                {
                    double straight = (cost - salvage - total) / Math.Max(1, life - (i - 1));
                    if (straight > dep) dep = straight;
                }
                if (dep > cost - salvage - total) dep = cost - salvage - total;
                if (dep < 0) dep = 0;
                total += dep;
            }
            return dep;
        }

        public static CellValue FnEffect(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 2, 2)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty;
            double nominal, periods;
            if (!Num(n, 0, ctx, ref err, out nominal)) return err;
            if (!Num(n, 1, ctx, ref err, out periods)) return err;
            if (nominal <= 0 || periods < 1) return CellValue.FromError(Errors.Num);
            int k = (int)Math.Round(periods);
            return CellValue.FromNumber(Math.Pow(1 + nominal / k, k) - 1);
        }

        public static CellValue FnNominal(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 2, 2)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty;
            double effect, periods;
            if (!Num(n, 0, ctx, ref err, out effect)) return err;
            if (!Num(n, 1, ctx, ref err, out periods)) return err;
            if (effect <= 0 || periods < 1) return CellValue.FromError(Errors.Num);
            int k = (int)Math.Round(periods);
            return CellValue.FromNumber(k * (Math.Pow(1 + effect, 1.0 / k) - 1));
        }

        public static CellValue FnDollarDe(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 2, 2)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty;
            double dollar, fraction;
            if (!Num(n, 0, ctx, ref err, out dollar)) return err;
            if (!Num(n, 1, ctx, ref err, out fraction)) return err;
            if (fraction < 1) return CellValue.FromError(Errors.Num);
            double sign = dollar < 0 ? -1 : 1;
            double abs = Math.Abs(dollar);
            double intPart = Math.Floor(abs);
            double frac = abs - intPart;
            return CellValue.FromNumber(sign * (intPart + frac * 100 / fraction));
        }

        public static CellValue FnDollarFr(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 2, 2)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty;
            double dollar, fraction;
            if (!Num(n, 0, ctx, ref err, out dollar)) return err;
            if (!Num(n, 1, ctx, ref err, out fraction)) return err;
            if (fraction < 1) return CellValue.FromError(Errors.Num);
            double sign = dollar < 0 ? -1 : 1;
            double abs = Math.Abs(dollar);
            double intPart = Math.Floor(abs);
            double frac = abs - intPart;
            return CellValue.FromNumber(sign * (intPart + frac * fraction / 100));
        }

        public static CellValue FnTBillPrice(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 3, 3)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty;
            DateTime settlement, maturity;
            double discount;
            if (!DateArg(n, 0, ctx, ref err, out settlement)) return err;
            if (!DateArg(n, 1, ctx, ref err, out maturity)) return err;
            if (!Num(n, 2, ctx, ref err, out discount)) return err;
            double days = (maturity - settlement).TotalDays;
            if (discount <= 0 || days <= 0 || days > 365) return CellValue.FromError(Errors.Num);
            return CellValue.FromNumber(100 * (1 - discount * days / 360));
        }

        public static CellValue FnTBillYield(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 3, 3)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty;
            DateTime settlement, maturity;
            double price;
            if (!DateArg(n, 0, ctx, ref err, out settlement)) return err;
            if (!DateArg(n, 1, ctx, ref err, out maturity)) return err;
            if (!Num(n, 2, ctx, ref err, out price)) return err;
            double days = (maturity - settlement).TotalDays;
            if (price <= 0 || days <= 0 || days > 365) return CellValue.FromError(Errors.Num);
            return CellValue.FromNumber((100 - price) / price * 360 / days);
        }

        public static CellValue FnDisc(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 4, 5)) return CellValue.FromError(Errors.Value);
            return RateOfDiscount(n, ctx, false);
        }

        public static CellValue FnIntrate(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 4, 5)) return CellValue.FromError(Errors.Value);
            return RateOfDiscount(n, ctx, true);
        }

        private static CellValue RateOfDiscount(FunctionNode n, EvalContext ctx, bool investment)
        {
            CellValue err = CellValue.Empty;
            DateTime settlement, maturity;
            double price, redemption;
            int basis;
            if (!DateArg(n, 0, ctx, ref err, out settlement)) return err;
            if (!DateArg(n, 1, ctx, ref err, out maturity)) return err;
            if (!Num(n, 2, ctx, ref err, out price)) return err;
            if (!Num(n, 3, ctx, ref err, out redemption)) return err;
            if (!BasisArg(n, 4, ctx, ref err, out basis)) return err;
            double days = (maturity - settlement).TotalDays;
            if (price <= 0 || redemption <= 0 || days <= 0) return CellValue.FromError(Errors.Num);
            double year = DaysInYear(settlement, maturity, basis);
            double unit = investment ? price : redemption;
            return CellValue.FromNumber((redemption - price) / unit * year / days);
        }

        public static CellValue FnReceived(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 4, 5)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty;
            DateTime settlement, maturity;
            double investment, discount;
            int basis;
            if (!DateArg(n, 0, ctx, ref err, out settlement)) return err;
            if (!DateArg(n, 1, ctx, ref err, out maturity)) return err;
            if (!Num(n, 2, ctx, ref err, out investment)) return err;
            if (!Num(n, 3, ctx, ref err, out discount)) return err;
            if (!BasisArg(n, 4, ctx, ref err, out basis)) return err;
            double days = (maturity - settlement).TotalDays;
            if (investment <= 0 || discount <= 0 || days <= 0) return CellValue.FromError(Errors.Num);
            double year = DaysInYear(settlement, maturity, basis);
            double denom = 1 - discount * days / year;
            if (denom <= 0) return CellValue.FromError(Errors.Num);
            return CellValue.FromNumber(investment / denom);
        }

        public static CellValue FnPriceDisc(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 4, 5)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty;
            DateTime settlement, maturity;
            double discount, redemption;
            int basis;
            if (!DateArg(n, 0, ctx, ref err, out settlement)) return err;
            if (!DateArg(n, 1, ctx, ref err, out maturity)) return err;
            if (!Num(n, 2, ctx, ref err, out discount)) return err;
            if (!Num(n, 3, ctx, ref err, out redemption)) return err;
            if (!BasisArg(n, 4, ctx, ref err, out basis)) return err;
            double days = (maturity - settlement).TotalDays;
            if (discount <= 0 || redemption <= 0 || days <= 0) return CellValue.FromError(Errors.Num);
            double year = DaysInYear(settlement, maturity, basis);
            return CellValue.FromNumber(redemption - discount * redemption * days / year);
        }

        public static CellValue FnYieldDisc(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 4, 5)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty;
            DateTime settlement, maturity;
            double price, redemption;
            int basis;
            if (!DateArg(n, 0, ctx, ref err, out settlement)) return err;
            if (!DateArg(n, 1, ctx, ref err, out maturity)) return err;
            if (!Num(n, 2, ctx, ref err, out price)) return err;
            if (!Num(n, 3, ctx, ref err, out redemption)) return err;
            if (!BasisArg(n, 4, ctx, ref err, out basis)) return err;
            double days = (maturity - settlement).TotalDays;
            if (price <= 0 || redemption <= 0 || days <= 0) return CellValue.FromError(Errors.Num);
            double year = DaysInYear(settlement, maturity, basis);
            return CellValue.FromNumber((redemption - price) / price * year / days);
        }
        public static CellValue FnMirr(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 3, 3)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty;
            double[] values;
            if (!ReadVector(n, 0, ctx, ref err, out values)) return err;
            double finance, reinvest;
            if (!Num(n, 1, ctx, ref err, out finance) || !Num(n, 2, ctx, ref err, out reinvest)) return err;
            if (values.Length < 2) return CellValue.FromError(Errors.Num);
            double negative = 0, positive = 0;
            for (int i = 0; i < values.Length; i++)
            {
                if (values[i] < 0) negative += values[i] / Math.Pow(1 + finance, i);
                else if (values[i] > 0) positive += values[i] * Math.Pow(1 + reinvest, values.Length - 1 - i);
            }
            if (negative >= 0 || positive <= 0) return CellValue.FromError(Errors.Num);
            return CellValue.FromNumber(Math.Pow(positive / -negative, 1.0 / (values.Length - 1)) - 1);
        }

        public static CellValue FnPduration(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 3, 3)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double rate, pv, fv;
            if (!Num(n, 0, ctx, ref err, out rate) || !Num(n, 1, ctx, ref err, out pv) ||
                !Num(n, 2, ctx, ref err, out fv)) return err;
            if (rate <= 0 || pv <= 0 || fv <= 0) return CellValue.FromError(Errors.Num);
            return CellValue.FromNumber(Math.Log(fv / pv) / Math.Log(1 + rate));
        }

        public static CellValue FnRri(FunctionNode n, EvalContext ctx)
        {
            if (Builtins.WrongArgs(n, 3, 3)) return CellValue.FromError(Errors.Value);
            CellValue err = CellValue.Empty; double nper, pv, fv;
            if (!Num(n, 0, ctx, ref err, out nper) || !Num(n, 1, ctx, ref err, out pv) ||
                !Num(n, 2, ctx, ref err, out fv)) return err;
            if (nper <= 0 || pv <= 0 || fv <= 0) return CellValue.FromError(Errors.Num);
            return CellValue.FromNumber(Math.Pow(fv / pv, 1.0 / nper) - 1);
        }

    }
}

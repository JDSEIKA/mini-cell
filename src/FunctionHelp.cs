using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;

namespace MiniCell
{
    /// <summary>Descripciones redactadas de las funciones, para el cuadro Insertar función.</summary>
    internal static class FunctionHelp
    {
        private static readonly Dictionary<string, string[]> Map = Build();
        private static Dictionary<string, Dictionary<string, string>> _localized;
        private static string _localizedCode;
        private static readonly object LocalizedGate = new object();

        public static bool TryGet(string name, out string signature, out string description, out string category)
        {
            signature = null; description = null; category = null;
            if (string.IsNullOrEmpty(name)) return false;
            string[] entry;
            if (!Map.TryGetValue(name.Trim(), out entry)) return false;
            signature = entry[0]; category = entry[1]; description = entry[2];
            Dictionary<string, string> overrideEntry;
            if (TryGetLocalized(name.Trim(), out overrideEntry))
            {
                string value;
                if (overrideEntry.TryGetValue("signature", out value) && !string.IsNullOrEmpty(value)) signature = value;
                if (overrideEntry.TryGetValue("category", out value) && !string.IsNullOrEmpty(value)) category = value;
                if (overrideEntry.TryGetValue("description", out value) && !string.IsNullOrEmpty(value)) description = value;
            }
            return true;
        }

        private static bool TryGetLocalized(string name, out Dictionary<string, string> entry)
        {
            entry = null;
            string code = Loc.CurrentCode;
            lock (LocalizedGate)
            {
                if (!string.Equals(_localizedCode, code, StringComparison.OrdinalIgnoreCase))
                {
                    _localized = LoadLocalized(code);
                    _localizedCode = code;
                }
                if (_localized != null) _localized.TryGetValue(name, out entry);
            }
            return entry != null;
        }

        private static Dictionary<string, Dictionary<string, string>> LoadLocalized(string code)
        {
            try
            {
                string path = Path.Combine(Loc.LanguagesDirectory, "Help", code + ".json");
                if (!File.Exists(path)) return null;
                JavaScriptSerializer json = new JavaScriptSerializer();
                json.MaxJsonLength = 2 * 1024 * 1024;
                Dictionary<string, object> data =
                    json.Deserialize<Dictionary<string, object>>(File.ReadAllText(path, Encoding.UTF8));
                object functions;
                if (data == null || !data.TryGetValue("functions", out functions)) return null;
                Dictionary<string, object> raw = functions as Dictionary<string, object>;
                if (raw == null) return null;
                Dictionary<string, Dictionary<string, string>> result =
                    new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
                foreach (KeyValuePair<string, object> pair in raw)
                {
                    Dictionary<string, object> item = pair.Value as Dictionary<string, object>;
                    if (item == null) continue;
                    Dictionary<string, string> fields = new Dictionary<string, string>();
                    foreach (KeyValuePair<string, object> field in item)
                        if (field.Value != null) fields[field.Key] = Convert.ToString(field.Value);
                    result[pair.Key] = fields;
                }
                return result;
            }
            catch (Exception caught) { Diagnostics.NoteOnce("fichas de funciones " + code, caught); return null; }
        }

        private static void Add(Dictionary<string, string[]> d, string name, string signature, string category, string description)
        {
            d[name] = new string[] { signature, category, description };
        }

        private static Dictionary<string, string[]> Build()
        {
            Dictionary<string, string[]> d = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);

            // Trigonometría
            Add(d, "SIN", "SENO(número)", "Matemáticas", "Seno de un ángulo expresado en radianes.");
            Add(d, "COS", "COS(número)", "Matemáticas", "Coseno de un ángulo expresado en radianes.");
            Add(d, "TAN", "TAN(número)", "Matemáticas", "Tangente de un ángulo expresado en radianes.");
            Add(d, "ASIN", "ASENO(número)", "Matemáticas", "Ángulo cuyo seno es el número indicado; el número debe estar entre -1 y 1.");
            Add(d, "ACOS", "ACOS(número)", "Matemáticas", "Ángulo cuyo coseno es el número indicado; el número debe estar entre -1 y 1.");
            Add(d, "ATAN", "ATAN(número)", "Matemáticas", "Ángulo cuya tangente es el número indicado.");
            Add(d, "ATAN2", "ATAN2(coordenada_x; coordenada_y)", "Matemáticas", "Ángulo de la recta desde el origen hasta el punto indicado.");
            Add(d, "SINH", "SENOH(número)", "Matemáticas", "Seno hiperbólico de un número.");
            Add(d, "COSH", "COSH(número)", "Matemáticas", "Coseno hiperbólico de un número.");
            Add(d, "TANH", "TANH(número)", "Matemáticas", "Tangente hiperbólica de un número.");
            Add(d, "ASINH", "ASENOH(número)", "Matemáticas", "Inversa del seno hiperbólico.");
            Add(d, "ACOSH", "ACOSH(número)", "Matemáticas", "Inversa del coseno hiperbólico; el número debe ser mayor o igual que 1.");
            Add(d, "ATANH", "ATANH(número)", "Matemáticas", "Inversa de la tangente hiperbólica; el número debe estar entre -1 y 1.");
            Add(d, "SEC", "SEC(número)", "Matemáticas", "Secante de un ángulo: uno dividido por el coseno.");
            Add(d, "CSC", "CSC(número)", "Matemáticas", "Cosecante de un ángulo: uno dividido por el seno.");
            Add(d, "COT", "COT(número)", "Matemáticas", "Cotangente de un ángulo: uno dividido por la tangente.");
            Add(d, "SECH", "SECH(número)", "Matemáticas", "Secante hiperbólica: uno dividido por el coseno hiperbólico.");
            Add(d, "CSCH", "CSCH(número)", "Matemáticas", "Cosecante hiperbólica: uno dividido por el seno hiperbólico.");
            Add(d, "COTH", "COTH(número)", "Matemáticas", "Cotangente hiperbólica: uno dividido por la tangente hiperbólica.");
            Add(d, "ASECH", "ASECH(número)", "Matemáticas", "Inversa de la secante hiperbólica; el número debe estar entre 0 y 1.");
            Add(d, "ACSCH", "ACSCH(número)", "Matemáticas", "Inversa de la cosecante hiperbólica.");
            Add(d, "ACOT", "ACOT(número)", "Matemáticas", "Inversa de la cotangente.");
            Add(d, "ACOTH", "ACOTH(número)", "Matemáticas", "Inversa de la cotangente hiperbólica; el valor absoluto debe ser mayor que 1.");
            Add(d, "DEGREES", "GRADOS(radianes)", "Matemáticas", "Convierte radianes en grados sexagesimales.");
            Add(d, "RADIANS", "RADIANES(grados)", "Matemáticas", "Convierte grados sexagesimales en radianes.");

            // Aritmética y redondeo
            Add(d, "ABS", "ABS(número)", "Matemáticas", "Valor absoluto de un número, sin signo.");
            Add(d, "SIGN", "SIGNO(número)", "Matemáticas", "Devuelve 1 si el número es positivo, -1 si es negativo y 0 si es cero.");
            Add(d, "INT", "ENTERO(número)", "Matemáticas", "Parte entera de un número, redondeando hacia abajo.");
            Add(d, "TRUNC", "TRUNCAR(número; [decimales])", "Matemáticas", "Quita los decimales sin redondear.");
            Add(d, "ROUND", "REDONDEAR(número; decimales)", "Matemáticas", "Redondea al número de decimales indicado.");
            Add(d, "ROUNDUP", "REDONDEAR.MAS(número; decimales)", "Matemáticas", "Redondea siempre hacia arriba.");
            Add(d, "ROUNDDOWN", "REDONDEAR.MENOS(número; decimales)", "Matemáticas", "Redondea siempre hacia abajo.");
            Add(d, "MROUND", "REDOND.MULT(número; múltiplo)", "Matemáticas", "Redondea al múltiplo más cercano.");
            Add(d, "CEILING", "MULTIPLO.SUPERIOR(número; cifra)", "Matemáticas", "Redondea al múltiplo superior más cercano.");
            Add(d, "FLOOR", "MULTIPLO.INFERIOR(número; cifra)", "Matemáticas", "Redondea al múltiplo inferior más cercano.");
            Add(d, "MOD", "RESIDUO(número; divisor)", "Matemáticas", "Resto de dividir un número entre otro.");
            Add(d, "QUOTIENT", "COCIENTE(número; divisor)", "Matemáticas", "Parte entera de una división.");
            Add(d, "POWER", "POTENCIA(número; exponente)", "Matemáticas", "Eleva un número a una potencia.");
            Add(d, "SQRT", "RAIZ(número)", "Matemáticas", "Raíz cuadrada de un número.");
            Add(d, "EXP", "EXP(número)", "Matemáticas", "Número e elevado a la potencia indicada.");
            Add(d, "LN", "LN(número)", "Matemáticas", "Logaritmo natural de un número.");
            Add(d, "LOG", "LOG(número; [base])", "Matemáticas", "Logaritmo en la base indicada; si se omite, base 10.");
            Add(d, "LOG10", "LOG10(número)", "Matemáticas", "Logaritmo decimal de un número.");
            Add(d, "FACT", "FACT(número)", "Matemáticas", "Factorial de un número entero no negativo.");
            Add(d, "COMBIN", "COMBINAT(número; tamaño)", "Matemáticas", "Número de combinaciones sin repetición.");
            Add(d, "PERMUT", "PERMUTACIONES(número; tamaño)", "Matemáticas", "Número de permutaciones sin repetición.");
            Add(d, "GCD", "M.C.D(número1; número2)", "Matemáticas", "Máximo común divisor de dos o más números.");
            Add(d, "LCM", "M.C.M(número1; número2)", "Matemáticas", "Mínimo común múltiplo de dos o más números.");
            Add(d, "PRODUCT", "PRODUCTO(número1; [número2]; ...)", "Matemáticas", "Multiplica todos los números indicados.");
            Add(d, "SUMPRODUCT", "SUMAPRODUCTO(matriz1; matriz2; ...)", "Matemáticas", "Multiplica los elementos correspondientes de las matrices y suma los resultados.");
            Add(d, "SUMIF", "SUMAR.SI(rango; criterio; [rango_suma])", "Matemáticas", "Suma las celdas que cumplen un criterio.");
            Add(d, "SUMIFS", "SUMAR.SI.CONJUNTO(rango_suma; rango1; criterio1; ...)", "Matemáticas", "Suma las celdas que cumplen varios criterios a la vez.");
            Add(d, "COUNTIF", "CONTAR.SI(rango; criterio)", "Estadística", "Cuenta las celdas que cumplen un criterio.");
            Add(d, "COUNTIFS", "CONTAR.SI.CONJUNTO(rango1; criterio1; ...)", "Estadística", "Cuenta las celdas que cumplen varios criterios a la vez.");
            Add(d, "AVERAGEIF", "PROMEDIO.SI(rango; criterio; [rango_promedio])", "Estadística", "Promedio de las celdas que cumplen un criterio.");
            Add(d, "AVERAGEIFS", "PROMEDIO.SI.CONJUNTO(rango_promedio; rango1; criterio1; ...)", "Estadística", "Promedio de las celdas que cumplen varios criterios.");
            Add(d, "SUBTOTAL", "SUBTOTAL(núm_función; ref1; ...)", "Matemáticas", "Aplica una función de agregación a las filas visibles de una lista.");
            Add(d, "AGGREGATE", "AGREGAR(núm_función; opciones; ref1; ...)", "Matemáticas", "Agrega datos ignorando errores y filas ocultas.");

            // Estadística
            Add(d, "STDEV", "DESVEST(número1; [número2]; ...)", "Estadística", "Desviación estándar de una muestra.");
            Add(d, "STDEVP", "DESVESTP(número1; [número2]; ...)", "Estadística", "Desviación estándar de una población completa.");
            Add(d, "VAR", "VAR(número1; [número2]; ...)", "Estadística", "Varianza de una muestra.");
            Add(d, "VARP", "VARP(número1; [número2]; ...)", "Estadística", "Varianza de una población completa.");
            Add(d, "MEDIAN", "MEDIANA(número1; [número2]; ...)", "Estadística", "Valor central de un conjunto de números.");
            Add(d, "MODE", "MODA(número1; [número2]; ...)", "Estadística", "Valor que más se repite.");
            Add(d, "LARGE", "K.ESIMO.MAYOR(matriz; k)", "Estadística", "K-ésimo valor mayor de un conjunto.");
            Add(d, "SMALL", "K.ESIMO.MENOR(matriz; k)", "Estadística", "K-ésimo valor menor de un conjunto.");
            Add(d, "RANK", "JERARQUIA(número; ref; [orden])", "Estadística", "Posición de un número dentro de una lista.");
            Add(d, "PERCENTILE", "PERCENTIL(matriz; k)", "Estadística", "Valor que deja por debajo el porcentaje indicado.");
            Add(d, "QUARTILE", "CUARTIL(matriz; cuartil)", "Estadística", "Cuartil de un conjunto de datos.");
            Add(d, "PERCENTRANK", "RANGO.PERCENTIL(matriz; valor)", "Estadística", "Porcentaje de valores menores o iguales que el indicado.");
            Add(d, "CORREL", "COEF.DE.CORREL(matriz1; matriz2)", "Estadística", "Coeficiente de correlación entre dos conjuntos.");
            Add(d, "COVARIANCE.S", "COVARIANZA.M(matriz1; matriz2)", "Estadística", "Covarianza de una muestra.");
            Add(d, "COVARIANCE.P", "COVARIANZA.P(matriz1; matriz2)", "Estadística", "Covarianza de una población.");
            Add(d, "SLOPE", "PENDIENTE(datos_y; datos_x)", "Estadística", "Pendiente de la recta de regresión lineal.");
            Add(d, "INTERCEPT", "INTERSECCION.EJE(datos_y; datos_x)", "Estadística", "Punto de corte de la recta de regresión con el eje Y.");
            Add(d, "RSQ", "COEFICIENTE.R2(datos_y; datos_x)", "Estadística", "Coeficiente de determinación de la regresión.");
            Add(d, "STEYX", "ERROR.TIPICO.XY(datos_y; datos_x)", "Estadística", "Error típico de la estimación en una regresión.");
            Add(d, "NORM.DIST", "DISTR.NORM(x; media; desv_estándar; acumulado)", "Estadística", "Distribución normal para la media y desviación indicadas.");
            Add(d, "NORM.INV", "INV.NORM(probabilidad; media; desv_estándar)", "Estadística", "Valor de la distribución normal para una probabilidad.");
            Add(d, "NORM.S.DIST", "DISTR.NORM.ESTAND(z; acumulado)", "Estadística", "Distribución normal estándar.");
            Add(d, "NORM.S.INV", "INV.NORM.ESTAND(probabilidad)", "Estadística", "Valor de la normal estándar para una probabilidad.");
            Add(d, "T.DIST", "DISTR.T(x; grados_libertad; acumulado)", "Estadística", "Distribución t de Student.");
            Add(d, "T.INV", "INV.T(probabilidad; grados_libertad)", "Estadística", "Valor de la distribución t para una probabilidad.");
            Add(d, "CHISQ.DIST", "DISTR.CHICUAD(x; grados_libertad; acumulado)", "Estadística", "Distribución chi cuadrado.");
            Add(d, "CHISQ.INV", "INV.CHICUAD(probabilidad; grados_libertad)", "Estadística", "Valor de la chi cuadrado para una probabilidad.");
            Add(d, "F.DIST", "DISTR.F(x; grados_libertad1; grados_libertad2; acumulado)", "Estadística", "Distribución F de Fisher.");
            Add(d, "F.INV", "INV.F(probabilidad; grados_libertad1; grados_libertad2)", "Estadística", "Valor de la distribución F para una probabilidad.");
            Add(d, "BINOM.DIST", "DISTR.BINOM(núm_éxitos; ensayos; probabilidad; acumulado)", "Estadística", "Distribución binomial.");
            Add(d, "POISSON.DIST", "POISSON(x; media; acumulado)", "Estadística", "Distribución de Poisson.");
            Add(d, "EXPON.DIST", "DISTR.EXP(x; lambda; acumulado)", "Estadística", "Distribución exponencial.");
            Add(d, "GAMMA.DIST", "DISTR.GAMMA(x; alfa; beta; acumulado)", "Estadística", "Distribución gamma.");
            Add(d, "BETA.DIST", "DISTR.BETA(x; alfa; beta; acumulado)", "Estadística", "Distribución beta.");
            Add(d, "GEOMEAN", "MEDIA.GEOM(número1; ...)", "Estadística", "Media geométrica de un conjunto de números positivos.");
            Add(d, "HARMEAN", "MEDIA.ARMO(número1; ...)", "Estadística", "Media armónica de un conjunto de números.");
            Add(d, "AVEDEV", "DESVPROM(número1; ...)", "Estadística", "Desviación media absoluta respecto a la media.");
            Add(d, "DEVSQ", "DESVIA2(número1; ...)", "Estadística", "Suma de los cuadrados de las desviaciones.");
            Add(d, "T.TEST", "PRUEBA.T(matriz1; matriz2; colas; tipo)", "Estadística", "Prueba t de Student para comparar dos muestras.");
            Add(d, "F.TEST", "PRUEBA.F(matriz1; matriz2)", "Estadística", "Prueba F para comparar varianzas.");
            Add(d, "Z.TEST", "PRUEBA.Z(matriz; valor)", "Estadística", "Prueba Z de una muestra.");
            Add(d, "FREQUENCY", "FRECUENCIA(datos; grupos)", "Estadística", "Cuenta cuántos valores caen en cada intervalo.");

            // Texto
            Add(d, "TRIM", "ESPACIOS(texto)", "Texto", "Quita los espacios sobrantes al principio, al final y entre palabras.");
            Add(d, "CLEAN", "LIMPIAR(texto)", "Texto", "Elimina los caracteres de control no imprimibles.");
            Add(d, "CODE", "CODIGO(texto)", "Texto", "Código numérico del primer carácter.");
            Add(d, "CHAR", "CARACTER(número)", "Texto", "Carácter correspondiente a un código numérico.");
            Add(d, "CONCAT", "CONCAT(texto1; [texto2]; ...)", "Texto", "Une textos y rangos en una sola cadena.");
            Add(d, "TEXTJOIN", "UNIRTEXTO(delimitador; ignorar_vacías; texto1; ...)", "Texto", "Une textos separándolos con un delimitador.");
            Add(d, "LEFT", "IZQUIERDA(texto; caracteres)", "Texto", "Primeros caracteres de un texto, empezando por la izquierda.");
            Add(d, "RIGHT", "DERECHA(texto; caracteres)", "Texto", "Últimos caracteres de un texto.");
            Add(d, "MID", "EXTRAE(texto; posición; caracteres)", "Texto", "Caracteres intermedios a partir de una posición.");
            Add(d, "FIND", "HALLAR(texto_buscado; dentro; [posición])", "Texto", "Posición de un texto, distinguiendo mayúsculas de minúsculas.");
            Add(d, "SEARCH", "ENCONTRAR(texto_buscado; dentro; [posición])", "Texto", "Posición de un texto sin distinguir mayúsculas; admite comodines.");
            Add(d, "SUBSTITUTE", "SUSTITUIR(texto; antiguo; nuevo; [n])", "Texto", "Reemplaza un texto por otro, opcionalmente solo la n-ésima vez.");
            Add(d, "REPLACE", "REEMPLAZAR(texto; posición; caracteres; nuevo)", "Texto", "Reemplaza caracteres de un texto por otro a partir de una posición.");
            Add(d, "UPPER", "MAYUSC(texto)", "Texto", "Convierte el texto a mayúsculas.");
            Add(d, "LOWER", "MINUSC(texto)", "Texto", "Convierte el texto a minúsculas.");
            Add(d, "PROPER", "NOMPROPIO(texto)", "Texto", "Pone en mayúscula la primera letra de cada palabra.");
            Add(d, "REPT", "REPETIR(texto; veces)", "Texto", "Repite un texto el número de veces indicado.");
            Add(d, "TEXT", "TEXTO(valor; formato)", "Texto", "Convierte un número o fecha en texto con el formato indicado.");
            Add(d, "VALUE", "VALOR(texto)", "Texto", "Convierte un texto que representa un número en número.");
            Add(d, "TEXTBEFORE", "TEXTODESPUES(texto; delimitador; [n])", "Texto", "Parte del texto anterior a un delimitador.");
            Add(d, "TEXTAFTER", "TEXTOANTES(texto; delimitador; [n])", "Texto", "Parte del texto posterior a un delimitador.");
            Add(d, "TEXTSPLIT", "DIVIDIRTEXTO(texto; delimitador)", "Texto", "Divide un texto en varias celdas usando un delimitador.");
            Add(d, "NUMBERVALUE", "VALOR.NUMERO(texto; [separador_decimal]; [separador_miles])", "Texto", "Convierte texto en número indicando los separadores.");
            Add(d, "UNICHAR", "UNICAR(número)", "Texto", "Carácter Unicode correspondiente al código.");
            Add(d, "UNICODE", "UNICODE(texto)", "Texto", "Código Unicode del primer carácter.");
            Add(d, "DOLLAR", "MONEDA(número; [decimales])", "Texto", "Convierte un número en texto con formato de moneda.");
            Add(d, "FIXED", "DECIMAL(número; [decimales]; [sin_separador])", "Texto", "Redondea y da formato al número con separador de miles opcional.");
            Add(d, "VALUETOTEXT", "VALORATEXTO(valor; [formato])", "Texto", "Convierte cualquier valor en texto.");
            Add(d, "ARRAYTOTEXT", "MATRIZATEXTO(matriz; [formato])", "Texto", "Convierte una matriz en una representación de texto.");
            Add(d, "REGEXTEST", "PRUEBA.REGEX(texto; patrón; [mayúsculas])", "Texto", "Comprueba si el texto coincide con una expresión regular.");
            Add(d, "REGEXEXTRACT", "EXTRAER.REGEX(texto; patrón; [modo]; [mayúsculas])", "Texto", "Extrae la coincidencia o los grupos de una expresión regular.");
            Add(d, "REGEXREPLACE", "REEMPLAZAR.REGEX(texto; patrón; sustitución; [aparición])", "Texto", "Reemplaza coincidencias de una expresión regular.");

            // Fecha y hora
            Add(d, "TODAY", "HOY()", "Fecha", "Fecha actual del sistema, sin hora.");
            Add(d, "NOW", "AHORA()", "Fecha", "Fecha y hora actuales del sistema.");
            Add(d, "DATE", "FECHA(año; mes; día)", "Fecha", "Construye una fecha a partir de sus componentes.");
            Add(d, "DATEVALUE", "FECHANUMERO(texto)", "Fecha", "Convierte un texto con fecha en número de serie.");
            Add(d, "DAY", "DIA(fecha)", "Fecha", "Día del mes de una fecha.");
            Add(d, "MONTH", "MES(fecha)", "Fecha", "Mes de una fecha, de 1 a 12.");
            Add(d, "YEAR", "AÑO(fecha)", "Fecha", "Año de una fecha.");
            Add(d, "WEEKDAY", "DIASEM(fecha; [tipo])", "Fecha", "Día de la semana de una fecha.");
            Add(d, "WEEKNUM", "NUM.DE.SEMANA(fecha; [tipo])", "Fecha", "Número de semana del año.");
            Add(d, "ISOWEEKNUM", "ISO.NUM.DE.SEMANA(fecha)", "Fecha", "Número de semana según la norma ISO 8601.");
            Add(d, "EDATE", "FECHA.MES(fecha; meses)", "Fecha", "Fecha desplazada un número de meses.");
            Add(d, "EOMONTH", "FIN.MES(fecha; meses)", "Fecha", "Último día del mes desplazado.");
            Add(d, "WORKDAY", "DIA.LAB(fecha; días; [festivos])", "Fecha", "Fecha laborable sumando días, sin contar fines de semana.");
            Add(d, "NETWORKDAYS", "DIA.LAB.INT(fecha_inicial; fecha_final; [festivos])", "Fecha", "Días laborables entre dos fechas.");
            Add(d, "YEARFRAC", "FRAC.AÑO(fecha_inicial; fecha_final; [base])", "Fecha", "Fracción de año entre dos fechas.");
            Add(d, "DATEDIF", "SIFECHA(fecha_inicial; fecha_final; unidad)", "Fecha", "Diferencia entre fechas en días, meses o años.");
            Add(d, "DAYS", "DIAS(fecha_final; fecha_inicial)", "Fecha", "Número de días entre dos fechas.");
            Add(d, "DAYS360", "DIAS360(fecha_inicial; fecha_final; [método])", "Fecha", "Días entre fechas con año de 360 días.");
            Add(d, "TIME", "NSHORA(hora; minuto; segundo)", "Fecha", "Construye una hora a partir de sus componentes.");
            Add(d, "TIMEVALUE", "HORANUMERO(texto)", "Fecha", "Convierte un texto con hora en número de serie.");
            Add(d, "HOUR", "HORA(hora)", "Fecha", "Hora de un valor de fecha y hora.");
            Add(d, "MINUTE", "MINUTO(hora)", "Fecha", "Minutos de un valor de fecha y hora.");
            Add(d, "SECOND", "SEGUNDO(hora)", "Fecha", "Segundos de un valor de fecha y hora.");

            // Búsqueda y referencia
            Add(d, "VLOOKUP", "BUSCARV(valor; tabla; índice; [aproximado])", "Búsqueda", "Busca un valor en la primera columna de una tabla.");
            Add(d, "HLOOKUP", "BUSCARH(valor; tabla; índice; [aproximado])", "Búsqueda", "Busca un valor en la primera fila de una tabla.");
            Add(d, "LOOKUP", "BUSCAR(valor; vector; [resultado])", "Búsqueda", "Busca un valor en un vector y devuelve el de otra posición.");
            Add(d, "INDEX", "INDICE(matriz; fila; [columna])", "Búsqueda", "Devuelve el valor de una posición de una matriz.");
            Add(d, "MATCH", "COINCIDIR(valor; matriz; [tipo])", "Búsqueda", "Posición de un valor dentro de una matriz.");
            Add(d, "XLOOKUP", "BUSCARX(valor; matriz_buscada; matriz_devuelta; [no_encontrado])", "Búsqueda", "Busca un valor y devuelve el correspondiente de otra matriz.");
            Add(d, "XMATCH", "COINCIDIRX(valor; matriz; [modo]; [búsqueda])", "Búsqueda", "Posición de un valor permitiendo coincidencia exacta o aproximada.");
            Add(d, "OFFSET", "DESREF(ref; filas; columnas; [alto]; [ancho])", "Búsqueda", "Devuelve un rango desplazado respecto a otro.");
            Add(d, "INDIRECT", "INDIRECTO(ref_texto)", "Búsqueda", "Convierte un texto en una referencia.");
            Add(d, "ROW", "FILA([ref])", "Búsqueda", "Número de fila de una referencia.");
            Add(d, "ROWS", "FILAS(matriz)", "Búsqueda", "Número de filas de un rango o matriz.");
            Add(d, "COLUMN", "COLUMNA([ref])", "Búsqueda", "Número de columna de una referencia.");
            Add(d, "COLUMNS", "COLUMNAS(matriz)", "Búsqueda", "Número de columnas de un rango o matriz.");
            Add(d, "CHOOSE", "ELEGIR(índice; valor1; [valor2]; ...)", "Búsqueda", "Elige un valor de una lista según su posición.");
            Add(d, "ADDRESS", "DIRECCION(fila; columna; [abs]; [a1]; [hoja])", "Búsqueda", "Construye la referencia de una celda como texto.");
            Add(d, "TRANSPOSE", "TRANSPONER(matriz)", "Búsqueda", "Intercambia filas y columnas de una matriz.");

            // Información y lógica
            Add(d, "IF", "SI(prueba; valor_si_verdadero; [valor_si_falso])", "Lógica", "Devuelve un valor u otro según se cumpla una condición.");
            Add(d, "IFERROR", "SI.ERROR(valor; valor_si_error)", "Lógica", "Devuelve una alternativa cuando el valor produce error.");
            Add(d, "IFNA", "SI.ND(valor; valor_si_no_disponible)", "Lógica", "Devuelve una alternativa solo cuando el error es #N/A.");
            Add(d, "AND", "Y(condición1; [condición2]; ...)", "Lógica", "Verdadero si todas las condiciones son verdaderas.");
            Add(d, "OR", "O(condición1; [condición2]; ...)", "Lógica", "Verdadero si alguna condición es verdadera.");
            Add(d, "NOT", "NO(condición)", "Lógica", "Invierte el valor lógico.");
            Add(d, "XOR", "XO(condición1; [condición2]; ...)", "Lógica", "Verdadero si un número impar de condiciones es verdadero.");
            Add(d, "TRUE", "VERDADERO()", "Lógica", "Devuelve el valor lógico verdadero.");
            Add(d, "FALSE", "FALSO()", "Lógica", "Devuelve el valor lógico falso.");
            Add(d, "IFS", "SI.CONJUNTO(condición1; valor1; ...)", "Lógica", "Evalúa varias condiciones y devuelve el primer valor que cumpla.");
            Add(d, "SWITCH", "CAMBIAR(expresión; valor1; resultado1; ...; [predeterminado])", "Lógica", "Compara una expresión con varios valores y devuelve el resultado correspondiente.");
            Add(d, "ISBLANK", "ESBLANCO(valor)", "Información", "Verdadero si la celda está vacía.");
            Add(d, "ISNUMBER", "ESNUMERO(valor)", "Información", "Verdadero si el valor es numérico.");
            Add(d, "ISTEXT", "ESTEXTO(valor)", "Información", "Verdadero si el valor es texto.");
            Add(d, "ISERROR", "ESERROR(valor)", "Información", "Verdadero si el valor es cualquier error.");
            Add(d, "ISERR", "ESERR(valor)", "Información", "Verdadero si el valor es un error distinto de #N/A.");
            Add(d, "ISNA", "ESNOD(valor)", "Información", "Verdadero si el error es #N/A.");
            Add(d, "ISLOGICAL", "ESLOGICO(valor)", "Información", "Verdadero si el valor es lógico.");
            Add(d, "ISEVEN", "ES.PAR(número)", "Información", "Verdadero si el número es par.");
            Add(d, "ISODD", "ES.IMPAR(número)", "Información", "Verdadero si el número es impar.");
            Add(d, "ISREF", "ESREF(valor)", "Información", "Verdadero si el valor es una referencia.");
            Add(d, "TYPE", "TIPO(valor)", "Información", "Código del tipo de dato del valor.");
            Add(d, "N", "N(valor)", "Información", "Convierte un valor en número.");
            Add(d, "NA", "NOD()", "Información", "Devuelve el error #N/A.");
            Add(d, "ERROR.TYPE", "TIPO.DE.ERROR(valor)", "Información", "Número que identifica el tipo de error.");
            Add(d, "CELL", "CELDA(tipo_info; [referencia])", "Información", "Información sobre el formato, la posición o el contenido de una celda.");
            Add(d, "INFO", "INFO(tipo_info)", "Información", "Información sobre el entorno de trabajo.");
            Add(d, "SHEET", "HOJA([valor])", "Información", "Número de la hoja indicada.");
            Add(d, "SHEETS", "HOJAS([ref])", "Información", "Número de hojas del libro.");

            // Matrices dinámicas
            Add(d, "LET", "LET(nombre1; valor1; ...; cálculo)", "Matriz", "Asigna nombres a valores intermedios para simplificar la fórmula.");
            Add(d, "LAMBDA", "LAMBDA(parámetro1; ...; cálculo)", "Matriz", "Crea una función reutilizable con sus propios parámetros.");
            Add(d, "FILTER", "FILTRAR(matriz; incluir; [si_vacío])", "Matriz", "Devuelve las filas que cumplen una condición.");
            Add(d, "SORT", "ORDENAR(matriz; [índice]; [orden])", "Matriz", "Ordena las filas de una matriz.");
            Add(d, "SORTBY", "ORDENARPOR(matriz; matriz_orden; [orden]; ...)", "Matriz", "Ordena una matriz según los valores de otra.");
            Add(d, "UNIQUE", "UNICOS(matriz; [por_columna]; [solo_una_vez])", "Matriz", "Devuelve los valores sin repetir.");
            Add(d, "SEQUENCE", "SECUENCIA(filas; [columnas]; [inicio]; [paso])", "Matriz", "Genera una secuencia de números.");
            Add(d, "MAP", "MAP(matriz; LAMBDA(valor))", "Matriz", "Aplica una función a cada elemento de la matriz.");
            Add(d, "REDUCE", "REDUCIR(acumulador_inicial; matriz; LAMBDA(acumulador; valor))", "Matriz", "Reduce una matriz a un único valor acumulando.");
            Add(d, "SCAN", "EXAMINAR(inicial; matriz; LAMBDA(acumulador; valor))", "Matriz", "Devuelve el acumulado tras cada elemento de la matriz.");
            Add(d, "BYROW", "PORFILA(matriz; LAMBDA(fila))", "Matriz", "Aplica una función a cada fila y devuelve una columna.");
            Add(d, "BYCOL", "PORCOLUMNA(matriz; LAMBDA(columna))", "Matriz", "Aplica una función a cada columna y devuelve una fila.");
            Add(d, "MAKEARRAY", "MATRIZ.HACER(filas; columnas; LAMBDA(fila; columna))", "Matriz", "Genera una matriz calculando cada celda.");
            Add(d, "RANDARRAY", "MATRIZ.ALEATORIA([filas]; [columnas]; [mín]; [máx]; [entero])", "Matriz", "Genera una matriz de números aleatorios.");
            Add(d, "TOROW", "A.FILA(matriz)", "Matriz", "Coloca una matriz en una sola fila.");
            Add(d, "TOCOL", "A.COL(matriz)", "Matriz", "Coloca una matriz en una sola columna.");
            Add(d, "WRAPROWS", "AJUSTAR.FILAS(vector; columnas)", "Matriz", "Reparte un vector en filas de tamaño fijo.");
            Add(d, "WRAPCOLS", "AJUSTAR.COLUMNAS(vector; filas)", "Matriz", "Reparte un vector en columnas de tamaño fijo.");
            Add(d, "CHOOSEROWS", "ELEGIR.FILAS(matriz; fila1; ...)", "Matriz", "Devuelve las filas indicadas de una matriz.");
            Add(d, "CHOOSECOLS", "ELEGIR.COLUMNAS(matriz; columna1; ...)", "Matriz", "Devuelve las columnas indicadas de una matriz.");
            Add(d, "EXPAND", "EXPANDIR(matriz; filas; [columnas]; [relleno])", "Matriz", "Amplía una matriz al tamaño indicado.");
            Add(d, "TAKE", "TOMAR(matriz; filas; [columnas])", "Matriz", "Toma las primeras o últimas filas y columnas.");
            Add(d, "DROP", "OMITIR(matriz; filas; [columnas])", "Matriz", "Quita las primeras o últimas filas y columnas.");
            Add(d, "HSTACK", "APILARH(matriz1; matriz2; ...)", "Matriz", "Une matrices una al lado de otra.");
            Add(d, "VSTACK", "APILARV(matriz1; matriz2; ...)", "Matriz", "Une matrices una debajo de otra.");
            Add(d, "TRIMRANGE", "RECORTAR.RANGO(rango; [filas]; [columnas])", "Matriz", "Quita filas y columnas vacías de los bordes de un rango.");
            Add(d, "PERCENTOF", "PORCENTAJE.DE(subconjunto; total)", "Matriz", "Parte que representa un subconjunto sobre un total.");

            // Base de datos
            Add(d, "DSUM", "BDSUMA(base_datos; campo; criterios)", "Base de datos", "Suma los valores de un campo que cumplen los criterios.");
            Add(d, "DAVERAGE", "BDPROMEDIO(base_datos; campo; criterios)", "Base de datos", "Promedio de los valores que cumplen los criterios.");
            Add(d, "DCOUNT", "BDCONTAR(base_datos; campo; criterios)", "Base de datos", "Cuenta las celdas numéricas que cumplen los criterios.");
            Add(d, "DCOUNTA", "BDCONTARA(base_datos; campo; criterios)", "Base de datos", "Cuenta las celdas no vacías que cumplen los criterios.");
            Add(d, "DGET", "BDEXTRAER(base_datos; campo; criterios)", "Base de datos", "Devuelve el único valor que cumple los criterios.");
            Add(d, "DMAX", "BDMAX(base_datos; campo; criterios)", "Base de datos", "Valor máximo de los que cumplen los criterios.");
            Add(d, "DMIN", "BDMIN(base_datos; campo; criterios)", "Base de datos", "Valor mínimo de los que cumplen los criterios.");
            Add(d, "DPRODUCT", "BDPRODUCTO(base_datos; campo; criterios)", "Base de datos", "Producto de los valores que cumplen los criterios.");
            Add(d, "DSTDEV", "BDDESVEST(base_datos; campo; criterios)", "Base de datos", "Desviación estándar de una muestra filtrada.");
            Add(d, "DVAR", "BDVAR(base_datos; campo; criterios)", "Base de datos", "Varianza de una muestra filtrada.");
            Add(d, "DSTDEVP", "BDDESVESTP(base_datos; campo; criterios)", "Base de datos", "Desviación estándar de una población filtrada.");
            Add(d, "DVARP", "BDVARP(base_datos; campo; criterios)", "Base de datos", "Varianza de una población filtrada.");

            // Ingeniería
            Add(d, "CONVERT", "CONVERTIR(número; desde_unidad; a_unidad)", "Ingeniería", "Convierte un valor entre unidades de medida.");
            Add(d, "DEC2BIN", "DEC.A.BIN(número; [posiciones])", "Ingeniería", "Convierte un número decimal en binario.");
            Add(d, "BIN2DEC", "BIN.A.DEC(número_binario)", "Ingeniería", "Convierte un número binario en decimal.");
            Add(d, "DEC2HEX", "DEC.A.HEX(número; [posiciones])", "Ingeniería", "Convierte un número decimal en hexadecimal.");
            Add(d, "HEX2DEC", "HEX.A.DEC(número_hexadecimal)", "Ingeniería", "Convierte un número hexadecimal en decimal.");
            Add(d, "DEC2OCT", "DEC.A.OCT(número; [posiciones])", "Ingeniería", "Convierte un número decimal en octal.");
            Add(d, "OCT2DEC", "OCT.A.DEC(número_octal)", "Ingeniería", "Convierte un número octal en decimal.");

            // Financieras
            Add(d, "PMT", "PAGO(tasa; nper; va; [vf]; [tipo])", "Financieras", "Pago periódico de un préstamo o inversión.");
            Add(d, "PV", "VA(tasa; nper; pago; [vf]; [tipo])", "Financieras", "Valor actual de una serie de pagos.");
            Add(d, "FV", "VF(tasa; nper; pago; [va]; [tipo])", "Financieras", "Valor futuro de una inversión o préstamo.");
            Add(d, "NPER", "NPER(tasa; pago; va; [vf]; [tipo])", "Financieras", "Número de periodos necesarios para amortizar o acumular.");
            Add(d, "RATE", "TASA(nper; pago; va; [vf]; [tipo])", "Financieras", "Tasa de interés por periodo.");
            Add(d, "IRR", "TIR(valores; [estimar])", "Financieras", "Tasa interna de retorno de una serie de flujos.");
            Add(d, "XIRR", "TIR.NO.PER(valores; fechas; [estimar])", "Financieras", "Tasa interna de retorno con fechas reales.");
            Add(d, "NPV", "VNA(tasa; valor1; ...)", "Financieras", "Valor actual neto de una serie de flujos periódicos.");
            Add(d, "XNPV", "VNA.NO.PER(tasa; valores; fechas)", "Financieras", "Valor actual neto con fechas reales.");
            Add(d, "IPMT", "PAGOINT(tasa; periodo; nper; va; [vf]; [tipo])", "Financieras", "Parte de interés de un pago concreto.");
            Add(d, "PPMT", "PAGOPRIN(tasa; periodo; nper; va; [vf]; [tipo])", "Financieras", "Parte de principal de un pago concreto.");
            Add(d, "CUMIPMT", "PAGOINT.ACUM(tasa; nper; va; inicio; fin; tipo)", "Financieras", "Intereses acumulados entre dos periodos.");
            Add(d, "CUMPRINC", "PAGOPRIN.ACUM(tasa; nper; va; inicio; fin; tipo)", "Financieras", "Principal acumulado entre dos periodos.");
            Add(d, "SLN", "SLN(coste; valor_residual; vida_útil)", "Financieras", "Depreciación lineal de un activo.");
            Add(d, "SYD", "SYD(coste; residual; vida; periodo)", "Financieras", "Depreciación por suma de dígitos de los años.");
            Add(d, "DB", "DB(coste; residual; vida; periodo; [meses])", "Financieras", "Depreciación con el método de saldo decreciente fijo.");
            Add(d, "DDB", "DDB(coste; residual; vida; periodo; [factor])", "Financieras", "Depreciación con el método de doble saldo decreciente.");
            Add(d, "VDB", "VDB(coste; residual; vida; inicio; fin; [factor]; [sin_ cambio])", "Financieras", "Depreciación entre dos periodos con saldo decreciente.");
            Add(d, "EFFECT", "INT.EFECTIVO(tasa_nominal; periodos)", "Financieras", "Tasa de interés efectiva anual.");
            Add(d, "NOMINAL", "TASA.NOMINAL(tasa_efectiva; periodos)", "Financieras", "Tasa nominal anual a partir de la efectiva.");
            Add(d, "PRICE", "PRECIO(liquidación; vencimiento; tasa; rendimiento; reembolso; frecuencia; [base])", "Financieras", "Precio de un bono por cada 100 de valor nominal.");
            Add(d, "YIELD", "RENDTO(liquidación; vencimiento; tasa; precio; reembolso; frecuencia; [base])", "Financieras", "Rendimiento de un bono a partir de su precio.");
            Add(d, "DURATION", "DURACION(liquidación; vencimiento; cupón; rendimiento; frecuencia; [base])", "Financieras", "Duración de Macaulay de un bono.");
            Add(d, "MDURATION", "MDURACION(liquidación; vencimiento; cupón; rendimiento; frecuencia; [base])", "Financieras", "Duración modificada de un bono.");
            Add(d, "DISC", "TASA.DESC(liquidación; vencimiento; precio; reembolso; [base])", "Financieras", "Tasa de descuento de un valor.");
            Add(d, "INTRATE", "TASA.INT(liquidación; vencimiento; inversión; reembolso; [base])", "Financieras", "Tasa de interés de un valor con descuento.");

            // Números complejos
            Add(d, "COMPLEX", "COMPLEJO(real; imaginario; [sufijo])", "Complejos", "Construye un número complejo como texto, por ejemplo 3+4i.");
            Add(d, "IMREAL", "IM.REAL(complejo)", "Complejos", "Parte real de un número complejo.");
            Add(d, "IMAGINARY", "IM.AGINARIO(complejo)", "Complejos", "Coeficiente imaginario de un número complejo.");
            Add(d, "IMABS", "IM.ABS(complejo)", "Complejos", "Módulo o valor absoluto de un número complejo.");
            Add(d, "IMARGUMENT", "IM.ANGULO(complejo)", "Complejos", "Argumento o ángulo de un número complejo en radianes.");
            Add(d, "IMCONJUGATE", "IM.CONJUGADA(complejo)", "Complejos", "Conjugado de un número complejo.");
            Add(d, "IMSUM", "IM.SUMA(complejo1; complejo2; ...)", "Complejos", "Suma de números complejos.");
            Add(d, "IMSUB", "IM.RESTA(complejo1; complejo2)", "Complejos", "Resta de números complejos.");
            Add(d, "IMPRODUCT", "IM.PRODUCTO(complejo1; complejo2; ...)", "Complejos", "Producto de números complejos.");
            Add(d, "IMDIV", "IM.COCIENTE(complejo1; complejo2)", "Complejos", "Cociente de dos números complejos.");
            Add(d, "IMPOWER", "IM.POTENCIA(complejo; exponente)", "Complejos", "Potencia entera de un número complejo.");
            Add(d, "IMSQRT", "IM.RAIZ2(complejo)", "Complejos", "Raíz cuadrada de un número complejo.");
            Add(d, "IMEXP", "IM.EXP(complejo)", "Complejos", "Exponencial de un número complejo.");
            Add(d, "IMLN", "IM.LN(complejo)", "Complejos", "Logaritmo natural de un número complejo.");
            Add(d, "IMLOG10", "IM.LOG10(complejo)", "Complejos", "Logaritmo decimal de un número complejo.");
            Add(d, "IMLOG2", "IM.LOG2(complejo)", "Complejos", "Logaritmo en base 2 de un número complejo.");
            Add(d, "IMSIN", "IM.SENO(complejo)", "Complejos", "Seno de un número complejo.");
            Add(d, "IMCOS", "IM.COS(complejo)", "Complejos", "Coseno de un número complejo.");
            Add(d, "IMTAN", "IM.TAN(complejo)", "Complejos", "Tangente de un número complejo.");
            Add(d, "IMSEC", "IM.SEC(complejo)", "Complejos", "Secante de un número complejo.");
            Add(d, "IMCSC", "IM.CSC(complejo)", "Complejos", "Cosecante de un número complejo.");
            Add(d, "IMCOT", "IM.COT(complejo)", "Complejos", "Cotangente de un número complejo.");
            Add(d, "IMSINH", "IM.SENOH(complejo)", "Complejos", "Seno hiperbólico de un número complejo.");
            Add(d, "IMCOSH", "IM.COSH(complejo)", "Complejos", "Coseno hiperbólico de un número complejo.");
            Add(d, "IMTANH", "IM.TANH(complejo)", "Complejos", "Tangente hiperbólica de un número complejo.");
            Add(d, "IMSECH", "IM.SECH(complejo)", "Complejos", "Secante hiperbólica de un número complejo.");
            Add(d, "IMCSCH", "IM.CSCH(complejo)", "Complejos", "Cosecante hiperbólica de un número complejo.");
            Add(d, "IMCOTH", "IM.COTH(complejo)", "Complejos", "Cotangente hiperbólica de un número complejo.");
            Add(d, "IMASIN", "IM.ASENO(complejo)", "Complejos", "Arcoseno de un número complejo.");
            Add(d, "IMACOS", "IM.ACOS(complejo)", "Complejos", "Arcocoseno de un número complejo.");
            Add(d, "IMATAN", "IM.ATAN(complejo)", "Complejos", "Arcotangente de un número complejo.");
            Add(d, "IMASINH", "IM.ASENOH(complejo)", "Complejos", "Arcoseno hiperbólico de un número complejo.");
            Add(d, "IMACOSH", "IM.ACOSH(complejo)", "Complejos", "Arcocoseno hiperbólico de un número complejo.");
            Add(d, "IMATANH", "IM.ATANH(complejo)", "Complejos", "Arcotangente hiperbólica de un número complejo.");

            // Fichas por nombre en español de funciones estadísticas y financieras
            Add(d, "ALEATORIO", "ALEATORIO()", "Matemáticas", "Número aleatorio entre 0 y 1.");
            Add(d, "ALEATORIO.ENTRE", "ALEATORIO.ENTRE(inferior; superior)", "Matemáticas", "Número entero aleatorio entre dos límites.");
            Add(d, "PI", "PI()", "Matemáticas", "Valor de pi, 3,14159265358979.");
            Add(d, "COEFICIENTE.ASIMETRIA", "COEFICIENTE.ASIMETRIA(número1; ...)", "Estadística", "Asimetría de una distribución respecto a su media.");
            Add(d, "CURTOSIS", "CURTOSIS(número1; ...)", "Estadística", "Curtosis de una distribución.");
            Add(d, "CONTAR.BLANCO", "CONTAR.BLANCO(rango)", "Estadística", "Cuenta las celdas vacías de un rango.");
            Add(d, "CRECIMIENTO", "CRECIMIENTO(datos_y; [datos_x]; [nuevos_x]; [const])", "Estadística", "Predicciones con un ajuste exponencial.");
            Add(d, "TENDENCIA", "TENDENCIA(datos_y; [datos_x]; [nuevos_x]; [const])", "Estadística", "Predicciones con un ajuste lineal por mínimos cuadrados.");
            Add(d, "ESTIMACION.LINEAL", "ESTIMACION.LINEAL(datos_y; [datos_x]; [const]; [estadística])", "Estadística", "Pendiente e intercepto de la recta de regresión.");
            Add(d, "PRONOSTICO.LINEAL", "PRONOSTICO.LINEAL(x; datos_y; datos_x)", "Estadística", "Valor previsto para x según una regresión lineal.");
            Add(d, "PERCENTIL.INC", "PERCENTIL.INC(matriz; k)", "Estadística", "Percentil incluyendo los extremos del conjunto.");
            Add(d, "CUARTIL.INC", "CUARTIL.INC(matriz; cuartil)", "Estadística", "Cuartil incluyendo los extremos del conjunto.");
            Add(d, "MAX.SI.CONJUNTO", "MAX.SI.CONJUNTO(rango_máx; rango1; criterio1; ...)", "Estadística", "Valor máximo que cumple varios criterios.");
            Add(d, "MIN.SI.CONJUNTO", "MIN.SI.CONJUNTO(rango_mín; rango1; criterio1; ...)", "Estadística", "Valor mínimo que cumple varios criterios.");
            Add(d, "DISTR.T.2C", "DISTR.T.2C(x; grados_libertad)", "Estadística", "Cola bilateral de la distribución t.");
            Add(d, "DISTR.T.COLA.DER", "DISTR.T.COLA.DER(x; grados_libertad)", "Estadística", "Cola derecha de la distribución t.");
            Add(d, "INV.T.2C", "INV.T.2C(probabilidad; grados_libertad)", "Estadística", "Inversa bilateral de la distribución t.");
            Add(d, "DISTR.CHICUAD.CD", "DISTR.CHICUAD.CD(x; grados_libertad)", "Estadística", "Cola derecha de la chi cuadrado.");
            Add(d, "INV.CHICUAD.CD", "INV.CHICUAD.CD(probabilidad; grados_libertad)", "Estadística", "Inversa de la cola derecha de la chi cuadrado.");
            Add(d, "DISTR.F.CD", "DISTR.F.CD(x; grados_libertad1; grados_libertad2)", "Estadística", "Cola derecha de la distribución F.");
            Add(d, "INV.F.CD", "INV.F.CD(probabilidad; grados_libertad1; grados_libertad2)", "Estadística", "Inversa de la cola derecha de la distribución F.");
            Add(d, "DISTR.HIPERGEOM", "DISTR.HIPERGEOM.MUESTRA(x; n_muestra; éxitos; tamaño)", "Estadística", "Distribución hipergeométrica.");
            Add(d, "DISTR.LOG.NORM", "DISTR.LOG.NORM(x; media; desv; acumulado)", "Estadística", "Distribución logarítmica normal.");
            Add(d, "INV.LOG.NORM", "INV.LOG.NORM(probabilidad; media; desv)", "Estadística", "Inversa de la distribución logarítmica normal.");
            Add(d, "DISTR.NEGBINOM", "DISTR.NEGBINOM(núm_fracasos; núm_éxitos; probabilidad)", "Estadística", "Distribución binomial negativa.");
            Add(d, "DISTR.WEIBULL", "DISTR.WEIBULL(x; alfa; beta; acumulado)", "Estadística", "Distribución de Weibull.");
            Add(d, "GAMMA", "GAMMA(número)", "Estadística", "Función gamma de un número.");
            Add(d, "GAMMA.LN", "GAMMA.LN(número)", "Estadística", "Logaritmo natural de la función gamma.");
            Add(d, "INV.BETA", "INV.BETA(probabilidad; alfa; beta)", "Estadística", "Inversa de la distribución beta.");
            Add(d, "INV.BINOM", "INV.BINOM(n; probabilidad; alfa)", "Estadística", "Menor valor cuya binomial acumulada supera alfa.");
            Add(d, "INV.GAMMA", "INV.GAMMA(probabilidad; alfa; beta)", "Estadística", "Inversa de la distribución gamma.");
            Add(d, "INTERVALO.CONFIANZA", "INTERVALO.CONFIANZA(alfa; desv; tamaño)", "Estadística", "Margen de confianza para una media con desviación conocida.");
            Add(d, "INTERVALO.CONFIANZA.T", "INTERVALO.CONFIANZA.T(alfa; desv; tamaño)", "Estadística", "Margen de confianza usando la distribución t.");
            Add(d, "IGUAL", "IGUAL(texto1; texto2)", "Texto", "Verdadero si dos textos son idénticos, distinguiendo mayúsculas.");
            Add(d, "ES.OMITIDO", "ES.OMITIDO(valor)", "Información", "Verdadero si el argumento se omitió en la llamada.");
            Add(d, "FORMULATEXTO", "FORMULATEXTO(referencia)", "Información", "Devuelve como texto la fórmula de la celda indicada.");
            Add(d, "REDONDEAR.PAR", "REDONDEAR.PAR(número)", "Matemáticas", "Redondea al entero par más cercano.");
            Add(d, "REDONDEAR.IMPAR", "REDONDEAR.IMPAR(número)", "Matemáticas", "Redondea al entero impar más cercano.");
            Add(d, "MULTIPLO.SUPERIOR.MAT", "MULTIPLO.SUPERIOR.MAT(número; [cifra]; [modo])", "Matemáticas", "Redondea hacia arriba al múltiplo indicado, con signo configurable.");
            Add(d, "MULTIPLO.INFERIOR.MAT", "MULTIPLO.INFERIOR.MAT(número; [cifra]; [modo])", "Matemáticas", "Redondea hacia abajo al múltiplo indicado, con signo configurable.");
            Add(d, "ISPMT", "ISPMT(tasa; periodo; nper; va)", "Financieras", "Interés pagado en un periodo con amortización constante de principal.");
            Add(d, "JERARQUIA.EQ", "JERARQUIA.EQ(número; ref; [orden])", "Estadística", "Posición de un número en una lista, sin saltos por empates.");
            Add(d, "LETRA.PRECIO", "LETRA.PRECIO(liquidación; vencimiento; descuento)", "Financieras", "Precio de una letra del Tesoro.");
            Add(d, "LETRA.REND", "LETRA.REND(liquidación; vencimiento; precio)", "Financieras", "Rendimiento de una letra del Tesoro.");
            Add(d, "PRECIO.DESC", "PRECIO.DESC(liquidación; vencimiento; descuento; reembolso; [base])", "Financieras", "Precio de un valor con descuento.");
            Add(d, "RENDTO.DESC", "RENDTO.DESC(liquidación; vencimiento; precio; reembolso; [base])", "Financieras", "Rendimiento de un valor con descuento.");
            Add(d, "RECIBIDO", "RECIBIDO(liquidación; vencimiento; inversión; descuento; [base])", "Financieras", "Importe recibido al vencimiento de una inversión con descuento.");
            Add(d, "MONEDA.DEC", "MONEDA.DEC(precio; fracción)", "Financieras", "Convierte un precio expresado en fracciones en decimal.");
            Add(d, "MONEDA.FRAC", "MONEDA.FRAC(precio; fracción)", "Financieras", "Convierte un precio decimal en fracciones.");
            Add(d, "COMBINA", "COMBINA(n; k)", "Matematicas", "Combinaciones con repeticion.");
            Add(d, "PERMUTATIONA", "PERMUTATIONA(n; k)", "Matematicas", "Permutaciones con repeticion.");
            Add(d, "MULTINOMIAL", "MULTINOMIAL(valor1; ...)", "Matematicas", "Coeficiente multinomial.");
            Add(d, "SQRTPI", "SQRTPI(numero)", "Matematicas", "Raiz cuadrada de pi por el numero.");
            Add(d, "SERIESSUM", "SERIESSUM(x; n; m; coeficientes)", "Matematicas", "Suma de una serie de potencias.");
            Add(d, "SUMX2MY2", "SUMX2MY2(matriz_x; matriz_y)", "Matematicas", "Suma de x al cuadrado menos y al cuadrado.");
            Add(d, "SUMX2PY2", "SUMX2PY2(matriz_x; matriz_y)", "Matematicas", "Suma de x al cuadrado mas y al cuadrado.");
            Add(d, "SUMXMY2", "SUMXMY2(matriz_x; matriz_y)", "Matematicas", "Suma de (x menos y) al cuadrado.");
            Add(d, "CEILING.PRECISE", "CEILING.PRECISE(numero; [cifra])", "Matematicas", "Redondea hacia arriba con signo preciso.");
            Add(d, "FLOOR.PRECISE", "FLOOR.PRECISE(numero; [cifra])", "Matematicas", "Redondea hacia abajo con signo preciso.");
            Add(d, "ISO.CEILING", "ISO.CEILING(numero; [cifra])", "Matematicas", "Redondeo ISO hacia arriba.");
            Add(d, "BASE", "BASE(numero; base; [longitud])", "Matematicas", "Convierte un numero a texto en otra base.");
            Add(d, "DECIMAL", "DECIMAL(texto; base)", "Matematicas", "Convierte texto en base a numero decimal.");
            Add(d, "UNICHAR", "UNICHAR(numero)", "Texto", "Caracter Unicode del codigo indicado.");
            Add(d, "UNICODE", "UNICODE(texto)", "Texto", "Codigo Unicode del primer caracter.");
            Add(d, "LEFTB", "LEFTB(texto; bytes)", "Texto", "Primeros bytes de un texto.");
            Add(d, "MIDB", "MIDB(texto; inicio; bytes)", "Texto", "Bytes intermedios de un texto.");
            Add(d, "RIGHTB", "RIGHTB(texto; bytes)", "Texto", "Ultimos bytes de un texto.");
            Add(d, "FINDB", "FINDB(texto_buscado; texto; [inicio])", "Texto", "Posicion en bytes, distinguiendo mayusculas.");
            Add(d, "SEARCHB", "SEARCHB(texto_buscado; texto; [inicio])", "Texto", "Posicion en bytes, sin distinguir mayusculas.");
            Add(d, "REPLACEB", "REPLACEB(texto; inicio; bytes; nuevo)", "Texto", "Reemplaza bytes de un texto.");
            Add(d, "LENB", "LENB(texto)", "Texto", "Longitud en bytes.");
            Add(d, "NETWORKDAYS.INTL", "NETWORKDAYS.INTL(inicio; fin; [fin_semana]; [festivos])", "Fecha", "Dias laborables con fin de semana personalizado.");
            Add(d, "WORKDAY.INTL", "WORKDAY.INTL(inicio; dias; [fin_semana]; [festivos])", "Fecha", "Fecha laboral con fin de semana personalizado.");
            Add(d, "CHISQ.TEST", "CHISQ.TEST(observados; esperados)", "Estadistica", "Prueba chi cuadrado de independencia.");
            Add(d, "GAMMALN.PRECISE", "GAMMALN.PRECISE(x)", "Estadistica", "Logaritmo gamma con precision.");
            Add(d, "FISHER", "FISHER(x)", "Estadistica", "Transformacion z de Fisher.");
            Add(d, "FISHERINV", "FISHERINV(y)", "Estadistica", "Inversa de la transformacion de Fisher.");
            Add(d, "PERCENTILE.EXC", "PERCENTILE.EXC(matriz; k)", "Estadistica", "Percentil con interpolacion exclusiva.");
            Add(d, "QUARTILE.EXC", "QUARTILE.EXC(matriz; cuartil)", "Estadistica", "Cuartil con interpolacion exclusiva.");
            Add(d, "PERCENTRANK.EXC", "PERCENTRANK.EXC(matriz; x; [digitos])", "Estadistica", "Rango percentil exclusivo.");
            Add(d, "MODE.MULT", "MODE.MULT(valor1; ...)", "Estadistica", "Todas las modas de un conjunto.");
            Add(d, "MODE.SNGL", "MODE.SNGL(valor1; ...)", "Estadistica", "Moda unica de un conjunto.");
            Add(d, "LOGEST", "LOGEST(valores_y; valores_x; [const])", "Estadistica", "Ajuste exponencial por regresion.");
            Add(d, "SKEW.P", "SKEW.P(valor1; ...)", "Estadistica", "Asimetria poblacional.");
            Add(d, "RANK.AVG", "RANK.AVG(valor; matriz; [orden])", "Estadística", "Rango promedio, con empates compartidos.");
            Add(d, "KURT", "KURT(valor1; ...)", "Estadística", "Curtosis de una muestra.");
            Add(d, "TRIMMEAN", "TRIMMEAN(matriz; porcentaje)", "Estadística", "Media recortada de un conjunto.");
            Add(d, "ACSCH", "ACSCH(valor)", "Matemáticas", "Arcoseno hiperbólico inverso.");
            Add(d, "ASECH", "ASECH(valor)", "Matemáticas", "Arcosecante hiperbólica inversa.");
            Add(d, "FLOOR.MATH", "FLOOR.MATH(valor; [multiplo]; [modo])", "Matemáticas", "Redondea hacia abajo al múltiplo.");
            Add(d, "CEILING.MATH", "CEILING.MATH(valor; [multiplo]; [modo])", "Matemáticas", "Redondea hacia arriba al múltiplo.");
            Add(d, "STANDARDIZE", "STANDARDIZE(valor; media; desviacion)", "Estadística", "Valor normalizado de una distribución.");
            Add(d, "PEARSON", "PEARSON(matriz1; matriz2)", "Estadística", "Coeficiente de correlación de Pearson.");
            Add(d, "ACCRINT", "ACCRINT(emision; primer_cupon; liquidacion; tasa; nominal; frecuencia; [base]; [metodo])", "Financieras", "Interes acumulado de un bono.");
            Add(d, "ACCRINTM", "ACCRINTM(emision; vencimiento; tasa; nominal; [base])", "Financieras", "Interes acumulado al vencimiento.");
            Add(d, "COUPPCD", "COUPPCD(liquidacion; vencimiento; frecuencia; [base])", "Financieras", "Cupon anterior a la liquidacion.");
            Add(d, "COUPNCD", "COUPNCD(liquidacion; vencimiento; frecuencia; [base])", "Financieras", "Cupon siguiente a la liquidacion.");
            Add(d, "COUPNUM", "COUPNUM(liquidacion; vencimiento; frecuencia; [base])", "Financieras", "Numero de cupones pendientes.");
            Add(d, "COUPDAYS", "COUPDAYS(liquidacion; vencimiento; frecuencia; [base])", "Financieras", "Dias del periodo de cupon.");
            Add(d, "COUPDAYBS", "COUPDAYBS(liquidacion; vencimiento; frecuencia; [base])", "Financieras", "Dias desde el cupon anterior.");
            Add(d, "COUPDAYSNC", "COUPDAYSNC(liquidacion; vencimiento; frecuencia; [base])", "Financieras", "Dias hasta el cupon siguiente.");
            Add(d, "TBILLEQ", "TBILLEQ(liquidacion; vencimiento; descuento)", "Financieras", "Rendimiento equivalente de una letra.");
            Add(d, "MIRR", "MIRR(valores; tasa_financiacion; tasa_reinversion)", "Financieras", "Tasa interna de retorno modificada.");
            Add(d, "PDURATION", "PDURATION(tasa; va; vf)", "Financieras", "Periodos para alcanzar un valor futuro.");
            Add(d, "RRI", "RRI(nper; va; vf)", "Financieras", "Tasa de rendimiento por periodo.");
            Add(d, "SORTBY", "SORTBY(matriz; por_matriz1; orden1; ...)", "Matrices", "Ordena una matriz por una o varias claves.");
            Add(d, "AREAS", "AREAS(referencia)", "Busqueda", "Numero de areas de una referencia.");
            Add(d, "BESSELJ", "BESSELJ(x; n)", "Ingenieria", "Funcion de Bessel de primera especie.");
            Add(d, "BESSELI", "BESSELI(x; n)", "Ingenieria", "Funcion de Bessel modificada de primera especie.");
            Add(d, "BESSELK", "BESSELK(x; n)", "Ingenieria", "Funcion de Bessel modificada de segunda especie.");
            Add(d, "BESSELY", "BESSELY(x; n)", "Ingenieria", "Funcion de Bessel de segunda especie.");
            Add(d, "ERF", "ERF(limite_inferior; [limite_superior])", "Ingeniería", "Función de error.");
        Add(d, "FACTDOUBLE", "FACT.DOBLE(número)", "Matemáticas", "Doble factorial: n×(n-2)×(n-4)…");
        Add(d, "MUNIT", "M.UNITARIA(dimensión)", "Matemáticas", "Matriz identidad del tamaño indicado.");
        Add(d, "GAUSS", "GAUSS(z)", "Estadística", "Distribución normal estándar acumulada menos 0,5.");
        Add(d, "BIN2HEX", "BIN.A.HEX(número; [lugares])", "Ingeniería", "Convierte un número binario a hexadecimal.");
        Add(d, "BIN2OCT", "BIN.A.OCT(número; [lugares])", "Ingeniería", "Convierte un número binario a octal.");
        Add(d, "ASC", "ASC(texto)", "Texto", "Convierte caracteres de ancho completo a medio ancho.");
        Add(d, "ISFORMULA", "ESFORMULA(ref)", "Información", "Verdadero si la celda contiene una fórmula.");
            Add(d, "ERF.PRECISE", "ERF.PRECISE(x)", "Ingenieria", "Funcion de error.");
            Add(d, "ERFC", "ERFC(x)", "Ingenieria", "Funcion de error complementaria.");
            Add(d, "ERFC.PRECISE", "ERFC.PRECISE(x)", "Ingenieria", "Funcion de error complementaria.");
            Add(d, "DELTA", "DELTA(numero1; [numero2])", "Ingenieria", "Verdadero si dos numeros son iguales.");
            Add(d, "GESTEP", "GESTEP(numero; [paso])", "Ingenieria", "Verdadero si el numero es mayor o igual al paso.");
            Add(d, "FORECAST.ETS", "FORECAST.ETS(objetivo; valores; cronologia; [estacionalidad]; ...)", "Estadistica", "Pronostico con suavizado exponencial simplificado.");
            Add(d, "FORECAST.ETS.CONFINT", "FORECAST.ETS.CONFINT(objetivo; valores; cronologia; [confianza]; ...)", "Estadistica", "Intervalo de confianza del pronostico.");
            Add(d, "FORECAST.ETS.SEASONALITY", "FORECAST.ETS.SEASONALITY(valores; cronologia; ...)", "Estadistica", "Periodo estacional detectado.");
            Add(d, "FORECAST.ETS.STAT", "FORECAST.ETS.STAT(valores; cronologia; tipo; ...)", "Estadistica", "Estadistica del modelo de pronostico.");
            Add(d, "VF.PLAN", "VF.PLAN(principal; programa)", "Financieras", "Valor futuro aplicando una serie de tasas.");

            Add(d, "ARABIC", "ARABIC(texto)", "Matematicas", "Convierte un numero romano a numero arabigo.");
            Add(d, "AVERAGE", "AVERAGE(num1; [num2]; ...)", "Estadistica", "Media aritmetica de los numeros.");
            Add(d, "AVERAGEA", "AVERAGEA(valor1; ...)", "Estadistica", "Media con texto como 0 y booleanos como 1/0.");
            Add(d, "BETA.INV", "BETA.INV(prob; alfa; beta; [A]; [B])", "Estadistica", "Inversa de la distribucion beta.");
            Add(d, "BINOM.INV", "BINOM.INV(ensayos; prob; alfa)", "Estadistica", "Menor k cuya binomial acumulada alcanza alfa.");
            Add(d, "BITAND", "BITAND(num1; num2)", "Ingenieria", "Conjuncion bit a bit.");
            Add(d, "BITLSHIFT", "BITLSHIFT(num; desplazamiento)", "Ingenieria", "Desplaza bits a la izquierda.");
            Add(d, "BITOR", "BITOR(num1; num2)", "Ingenieria", "Disyuncion bit a bit.");
            Add(d, "BITRSHIFT", "BITRSHIFT(num; desplazamiento)", "Ingenieria", "Desplaza bits a la derecha.");
            Add(d, "BITXOR", "BITXOR(num1; num2)", "Ingenieria", "O exclusivo bit a bit.");
            Add(d, "CHISQ.DIST.RT", "CHISQ.DIST.RT(x; grados)", "Estadistica", "Cola derecha de chi cuadrado.");
            Add(d, "CHISQ.INV.RT", "CHISQ.INV.RT(prob; grados)", "Estadistica", "Inversa de la cola derecha de chi cuadrado.");
            Add(d, "CONCATENATE", "CONCATENATE(texto1; ...)", "Texto", "Une varios textos en uno.");
            Add(d, "CONFIDENCE.NORM", "CONFIDENCE.NORM(alfa; desv; n)", "Estadistica", "Intervalo de confianza normal.");
            Add(d, "CONFIDENCE.T", "CONFIDENCE.T(alfa; desv; n)", "Estadistica", "Intervalo de confianza con distribucion t.");
            Add(d, "COUNT", "COUNT(valor1; ...)", "Estadistica", "Cuenta los numeros.");
            Add(d, "COUNTA", "COUNTA(valor1; ...)", "Estadistica", "Cuenta las celdas no vacias.");
            Add(d, "COUNTBLANK", "COUNTBLANK(rango)", "Estadistica", "Cuenta las celdas vacias.");
            Add(d, "DOLLARDE", "DOLLARDE(precio; fraccion)", "Financieras", "Precio decimal a fraccionario.");
            Add(d, "DOLLARFR", "DOLLARFR(precio; fraccion)", "Financieras", "Precio fraccionario a decimal.");
            Add(d, "EVEN", "EVEN(numero)", "Matematicas", "Redondea al entero par mas cercano hacia arriba.");
            Add(d, "EXACT", "EXACT(texto1; texto2)", "Texto", "Compara dos textos distinguiendo mayusculas.");
            Add(d, "F.DIST.RT", "F.DIST.RT(x; grados1; grados2)", "Estadistica", "Cola derecha de la distribucion F.");
            Add(d, "F.INV.RT", "F.INV.RT(prob; grados1; grados2)", "Estadistica", "Inversa de la cola derecha F.");
            Add(d, "FORECAST", "FORECAST(x; conocidos_y; conocidos_x)", "Estadistica", "Prediccion lineal.");
            Add(d, "FORECAST.LINEAR", "FORECAST.LINEAR(x; conocidos_y; conocidos_x)", "Estadistica", "Prediccion lineal; equivalente a FORECAST.");
            Add(d, "FORMULATEXT", "FORMULATEXT(ref)", "Informacion", "Devuelve el texto de la formula de la celda.");
            Add(d, "FVSCHEDULE", "FVSCHEDULE(principal; tasas)", "Financieras", "Valor futuro con tasas variables.");
            Add(d, "GAMMA.INV", "GAMMA.INV(prob; alfa; beta)", "Estadistica", "Inversa de la distribucion gamma.");
            Add(d, "GAMMALN", "GAMMALN(x)", "Estadistica", "Logaritmo de la funcion gamma.");
            Add(d, "GROWTH", "GROWTH(y; [x]; [x_nuevos]; [const])", "Estadistica", "Crecimiento exponencial.");
            Add(d, "HYPERLINK", "HYPERLINK(url; [texto])", "Busqueda", "Crea un vinculo a una direccion.");
            Add(d, "HYPGEOM.DIST", "HYPGEOM.DIST(x; n; exitos; poblacion; [acum])", "Estadistica", "Distribucion hipergeometrica.");
            Add(d, "ISNONTEXT", "ISNONTEXT(valor)", "Informacion", "Verdadero si el valor no es texto.");
            Add(d, "ISOMITTED", "ISOMITTED(argumento)", "Informacion", "Verdadero si falta el argumento (LAMBDA).");
            Add(d, "LEN", "LEN(texto)", "Texto", "Longitud del texto.");
            Add(d, "LINEST", "LINEST(y; [x]; [const]; [estad])", "Estadistica", "Coeficientes de regresion lineal.");
            Add(d, "LOGNORM.DIST", "LOGNORM.DIST(x; media; desv; [acum])", "Estadistica", "Distribucion lognormal.");
            Add(d, "LOGNORM.INV", "LOGNORM.INV(prob; media; desv)", "Estadistica", "Inversa de la distribucion lognormal.");
            Add(d, "MAX", "MAX(num1; ...)", "Estadistica", "Valor maximo.");
            Add(d, "MAXA", "MAXA(valor1; ...)", "Estadistica", "Maximo con texto como 0 y booleanos como 1/0.");
            Add(d, "MAXIFS", "MAXIFS(rango_max; rango1; criterio1; ...)", "Estadistica", "Maximo con condiciones.");
            Add(d, "MDETERM", "MDETERM(matriz)", "Matriz", "Determinante de una matriz.");
            Add(d, "MIN", "MIN(num1; ...)", "Estadistica", "Valor minimo.");
            Add(d, "MINA", "MINA(valor1; ...)", "Estadistica", "Minimo con texto como 0 y booleanos como 1/0.");
            Add(d, "MINIFS", "MINIFS(rango_min; rango1; criterio1; ...)", "Estadistica", "Minimo con condiciones.");
            Add(d, "MINVERSE", "MINVERSE(matriz)", "Matriz", "Matriz inversa.");
            Add(d, "MMULT", "MMULT(matriz1; matriz2)", "Matriz", "Producto de matrices.");
            Add(d, "NEGBINOM.DIST", "NEGBINOM.DIST(f; r; p; [acum])", "Estadistica", "Distribucion binomial negativa.");
            Add(d, "ODD", "ODD(numero)", "Matematicas", "Redondea al entero impar mas cercano hacia arriba.");
            Add(d, "PERCENTILE.INC", "PERCENTILE.INC(matriz; k)", "Estadistica", "Percentil inclusivo.");
            Add(d, "PRICEDISC", "PRICEDISC(liquidacion; vencimiento; descuento; reembolso; [base])", "Financieras", "Precio de un titulo descontado.");
            Add(d, "QUARTILE.INC", "QUARTILE.INC(matriz; cuartil)", "Estadistica", "Cuartil inclusivo.");
            Add(d, "RAND", "RAND()", "Matematicas", "Numero aleatorio entre 0 y 1.");
            Add(d, "RANDBETWEEN", "RANDBETWEEN(min; max)", "Matematicas", "Entero aleatorio entre dos valores.");
            Add(d, "RANK.EQ", "RANK.EQ(numero; ref; [orden])", "Estadistica", "Posicion de un numero en una lista.");
            Add(d, "RECEIVED", "RECEIVED(liquidacion; vencimiento; inversion; descuento; [base])", "Financieras", "Importe recibido al vencimiento.");
            Add(d, "ROMAN", "ROMAN(numero; [forma])", "Matematicas", "Convierte un numero arabigo a romano.");
            Add(d, "SKEW", "SKEW(num1; ...)", "Estadistica", "Asimetria de la distribucion.");
            Add(d, "STDEVA", "STDEVA(valor1; ...)", "Estadistica", "Desviacion estandar con texto 0.");
            Add(d, "SUM", "SUM(num1; ...)", "Matematicas", "Suma de numeros.");
            Add(d, "SUMSQ", "SUMSQ(num1; ...)", "Matematicas", "Suma de los cuadrados.");
            Add(d, "T", "T(valor)", "Texto", "Devuelve el texto o vacio si no es texto.");
            Add(d, "T.DIST.2T", "T.DIST.2T(x; grados)", "Estadistica", "Cola bilateral de la distribucion t.");
            Add(d, "T.DIST.RT", "T.DIST.RT(x; grados)", "Estadistica", "Cola derecha de la distribucion t.");
            Add(d, "T.INV.2T", "T.INV.2T(prob; grados)", "Estadistica", "Inversa bilateral de la distribucion t.");
            Add(d, "TBILLPRICE", "TBILLPRICE(liquidacion; vencimiento; descuento)", "Financieras", "Precio de una letra del Tesoro.");
            Add(d, "TBILLYIELD", "TBILLYIELD(liquidacion; vencimiento; precio)", "Financieras", "Rendimiento de una letra del Tesoro.");
            Add(d, "TREND", "TREND(y; [x]; [x_nuevos]; [const])", "Estadistica", "Tendencia lineal por minimos cuadrados.");
            Add(d, "VARA", "VARA(valor1; ...)", "Estadistica", "Varianza con texto 0 y booleanos 1/0.");
            Add(d, "WEIBULL.DIST", "WEIBULL.DIST(x; alfa; beta; [acum])", "Estadistica", "Distribucion de Weibull.");
            Add(d, "YIELDDISC", "YIELDDISC(liquidacion; vencimiento; precio; reembolso; [base])", "Financieras", "Rendimiento de un titulo descontado.");
            Add(d, "HEX2OCT", "HEX.A.OCT(numero; [lugares])", "Ingenieria", "Convierte hexadecimal a octal.");
            Add(d, "OCT2HEX", "OCT.A.HEX(numero; [lugares])", "Ingenieria", "Convierte octal a hexadecimal.");
            return d;
        }
    }
}

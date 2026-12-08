using System;
using System.Collections.Generic;
using System.Text;

namespace CalcRapido
{
    /// <summary>
    /// Convierte texto árabe y hebreo a la forma que se dibuja: formas contextuales
    /// (presentation forms) para árabe y orden visual de derecha a izquierda.
    /// No usa GSUB: se apoya en los caracteres U+FE70..U+FEFF, que Segoe UI incluye.
    /// </summary>
    internal static class TextShaper
    {
        private const int Iso = 0, Fin = 1, Ini = 2, Med = 3;
        private static readonly Dictionary<int, int[]> Forms = new Dictionary<int, int[]>();
        private static readonly HashSet<int> RightJoining = new HashSet<int>();

        static TextShaper()
        {
            Add(0x0621, 0xFE80, 0, 0, 0);
            Add(0x0622, 0xFE81, 0xFE82, 0, 0);
            Add(0x0623, 0xFE83, 0xFE84, 0, 0);
            Add(0x0624, 0xFE85, 0xFE86, 0, 0);
            Add(0x0625, 0xFE87, 0xFE88, 0, 0);
            Add(0x0626, 0xFE89, 0xFE8A, 0xFE8B, 0xFE8C);
            Add(0x0627, 0xFE8D, 0xFE8E, 0, 0);
            Add(0x0628, 0xFE8F, 0xFE90, 0xFE91, 0xFE92);
            Add(0x0629, 0xFE93, 0xFE94, 0, 0);
            Add(0x062A, 0xFE95, 0xFE96, 0xFE97, 0xFE98);
            Add(0x062B, 0xFE99, 0xFE9A, 0xFE9B, 0xFE9C);
            Add(0x062C, 0xFE9D, 0xFE9E, 0xFE9F, 0xFEA0);
            Add(0x062D, 0xFEA1, 0xFEA2, 0xFEA3, 0xFEA4);
            Add(0x062E, 0xFEA5, 0xFEA6, 0xFEA7, 0xFEA8);
            Add(0x062F, 0xFEA9, 0xFEAA, 0, 0);
            Add(0x0630, 0xFEAB, 0xFEAC, 0, 0);
            Add(0x0631, 0xFEAD, 0xFEAE, 0, 0);
            Add(0x0632, 0xFEAF, 0xFEB0, 0, 0);
            Add(0x0633, 0xFEB1, 0xFEB2, 0xFEB3, 0xFEB4);
            Add(0x0634, 0xFEB5, 0xFEB6, 0xFEB7, 0xFEB8);
            Add(0x0635, 0xFEB9, 0xFEBA, 0xFEBB, 0xFEBC);
            Add(0x0636, 0xFEBD, 0xFEBE, 0xFEBF, 0xFEC0);
            Add(0x0637, 0xFEC1, 0xFEC2, 0xFEC3, 0xFEC4);
            Add(0x0638, 0xFEC5, 0xFEC6, 0xFEC7, 0xFEC8);
            Add(0x0639, 0xFEC9, 0xFECA, 0xFECB, 0xFECC);
            Add(0x063A, 0xFECD, 0xFECE, 0xFECF, 0xFED0);
            Add(0x0641, 0xFED1, 0xFED2, 0xFED3, 0xFED4);
            Add(0x0642, 0xFED5, 0xFED6, 0xFED7, 0xFED8);
            Add(0x0643, 0xFED9, 0xFEDA, 0xFEDB, 0xFEDC);
            Add(0x0644, 0xFEDD, 0xFEDE, 0xFEDF, 0xFEE0);
            Add(0x0645, 0xFEE1, 0xFEE2, 0xFEE3, 0xFEE4);
            Add(0x0646, 0xFEE5, 0xFEE6, 0xFEE7, 0xFEE8);
            Add(0x0647, 0xFEE9, 0xFEEA, 0xFEEB, 0xFEEC);
            Add(0x0648, 0xFEED, 0xFEEE, 0, 0);
            Add(0x0649, 0xFEEF, 0xFEF0, 0, 0);
            Add(0x064A, 0xFEF1, 0xFEF2, 0xFEF3, 0xFEF4);
        }

        private static void Add(int code, int iso, int fin, int ini, int med)
        {
            Forms[code] = new int[] { iso, fin, ini, med };
            if (ini == 0) RightJoining.Add(code);
        }

        private static bool IsArabic(int code) { return code >= 0x0600 && code <= 0x06FF; }
        private static bool IsHebrew(int code) { return code >= 0x0590 && code <= 0x05FF; }
        private static bool IsRtl(int code) { return IsArabic(code) || IsHebrew(code); }
        private static bool IsMark(int code)
        {
            return (code >= 0x064B && code <= 0x065F) || code == 0x0670 ||
                   (code >= 0x0610 && code <= 0x061A) || (code >= 0x06D6 && code <= 0x06ED);
        }

        /// <summary>Prepara el texto para dibujarlo: forma contextual y orden visual.</summary>
        public static string Prepare(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            StringBuilder result = new StringBuilder(text.Length);
            int i = 0;
            while (i < text.Length)
            {
                int code = text[i];
                if (IsArabic(code))
                {
                    int start = i;
                    while (i < text.Length && (IsArabic(text[i]) || IsMark(text[i]) || IsDigitChar(text[i]))) i++;
                    result.Append(VisualizeRtl(text.Substring(start, i - start)));
                    continue;
                }
                if (IsHebrew(code))
                {
                    int start = i;
                    while (i < text.Length && IsHebrew(text[i])) i++;
                    char[] chars = text.Substring(start, i - start).ToCharArray();
                    Array.Reverse(chars);
                    result.Append(chars);
                    continue;
                }
                result.Append(text[i]);
                i++;
            }
            return result.ToString();
        }


        /// <summary>Invierte el tramo árabe conservando los números en orden de lectura.</summary>
        private static string VisualizeRtl(string run)
        {
            List<string> segments = new List<string>();
            int i = 0;
            while (i < run.Length)
            {
                int start = i;
                if (IsDigitChar(run[i]))
                {
                    while (i < run.Length && IsDigitChar(run[i])) i++;
                    segments.Add(run.Substring(start, i - start));
                }
                else
                {
                    while (i < run.Length && !IsDigitChar(run[i])) i++;
                    char[] chars = ShapeArabic(run.Substring(start, i - start)).ToCharArray();
                    Array.Reverse(chars);
                    segments.Add(new string(chars));
                }
            }
            StringBuilder visual = new StringBuilder(run.Length);
            for (int k = segments.Count - 1; k >= 0; k--) visual.Append(segments[k]);
            return visual.ToString();
        }

        private static bool IsDigitChar(char ch)
        {
            return (ch >= '0' && ch <= '9') || (ch >= '\u0660' && ch <= '\u0669') || (ch >= '\u06F0' && ch <= '\u06F9');
        }
        private static string ShapeArabic(string run)
        {
            List<int> codes = new List<int>();
            for (int i = 0; i < run.Length; i++) codes.Add(run[i]);
            StringBuilder output = new StringBuilder(codes.Count);

            for (int i = 0; i < codes.Count; i++)
            {
                int code = codes[i];
                int[] forms;
                if (!Forms.TryGetValue(code, out forms)) { output.Append((char)code); continue; }
                int next = NextLetter(codes, i);
                int prev = PrevLetter(codes, i);
                bool prevJoins = prev >= 0 && Forms.ContainsKey(prev) && !RightJoining.Contains(prev);
                bool nextJoins = next >= 0 && Forms.ContainsKey(next);

                // Ligadura lam + alef.
                if (code == 0x0644 && next >= 0 && (next == 0x0622 || next == 0x0623 || next == 0x0625 || next == 0x0627))
                {
                    int ligature = next == 0x0622 ? 0xFEF5 : next == 0x0623 ? 0xFEF7 : next == 0x0625 ? 0xFEF9 : 0xFEFB;
                    if (prevJoins) ligature += 1;
                    output.Append((char)ligature);
                    // saltar el alef y las marcas intermedias
                    i = SkipTo(codes, i + 1);
                    continue;
                }

                int form = Iso;
                if (prevJoins && nextJoins) form = Med;
                else if (prevJoins) form = Fin;
                else if (nextJoins) form = Ini;
                int mapped = forms[form];
                if (mapped == 0) mapped = prevJoins && forms[Fin] != 0 ? forms[Fin] : forms[Iso];
                output.Append((char)mapped);
            }
            return output.ToString();
        }

        private static int SkipTo(List<int> codes, int i)
        {
            while (i < codes.Count && IsMark(codes[i])) i++;
            return i;
        }

        private static int NextLetter(List<int> codes, int i)
        {
            for (int k = i + 1; k < codes.Count; k++) if (!IsMark(codes[k])) return codes[k];
            return -1;
        }

        private static int PrevLetter(List<int> codes, int i)
        {
            for (int k = i - 1; k >= 0; k--) if (!IsMark(codes[k])) return codes[k];
            return -1;
        }
    }
}

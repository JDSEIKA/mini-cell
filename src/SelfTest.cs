using System;
using System.Drawing;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace MiniCell
{
    public static class SelfTest
    {
        private static int _passed;
        private static int _failed;
        private static readonly List<string> _failures = new List<string>();

        public static int Run()
        {
            return Run(null);
        }

        /// <summary>
        /// Ejecuta la batería. Cada prueba va aislada: un fallo inesperado se
        /// anota y la tanda sigue. <paramref name="filter"/> permite ejecutar
        /// solo las pruebas cuyo método contenga ese texto.
        /// </summary>
        public static int Run(string filter)
        {
            _passed = 0; _failed = 0; _failures.Clear();
            Action[] tests =
            {
                TestArithmetic, TestAggregates, TestLogic, TestText, TestLookup, TestDates,
                TestPivotRoundTrip, TestParityGolden, TestParityDispositions, TestIncrementalCalculation, TestIncrementalMatchesFull, TestSpillBlockedPaths,
                TestSpillBlockersCleanup, TestNumericFidelity, TestYearFracBases,
                TestLookupIndex, TestLookupFidelity, TestAggregateIndex, TestYearFracEdges,
                TestSortComparer, TestCalculationJob, TestFullGraphBuildJob, TestSpillRetention,
                TestOdsTrailingEmptyRows, TestCompatibilityScanner, TestFormulaCounter, TestDiagnostics, TestDeepFormulaGuard, TestDate1900Serials, TestConcatLimit, TestDenormals, TestPowerAssoc, TestTextLengths, TestCorruptFiles, TestFinance, TestStats, TestDynamic, TestExtra, TestPivot, TestPivotAggregates, TestPivotColumns, TestPivotColumnAggregates, TestPivotNativeWrite, TestPivotNativeWriteColumn, TestPivotNativeMultipleData, TestPivotReload, TestPivotHeal, TestPivotGroup, TestPivotCalc, TestPivotSort, TestPdf, TestPdfAdvanced, TestPdfSetup, TestTrig, TestComplex, TestChartXml, TestHelp, TestCatalog, TestPdfOptions, TestMore7, TestCycleError, TestPdfUnicode, TestShape, TestLimits, TestPdfStream, TestStreamLoad, TestCancellation, TestErrorLiteral, TestAuditFixes, TestAuditFixes2, TestFontCache, TestStyleOwnership, TestFuzzRoundTrip, TestCrossSheetStyles, TestUpdates, TestXlsHyperlink, TestSharedStringNoWarning, TestMacroPreservation, TestActions, TestActionsV2, TestAuditFunctions, TestHelpCoverage, TestFunctionCoverage, TestPendingAudit, TestFileSafety, TestSaveRegressions, TestControlCharacters, TestRangeSpill, TestFunctionFixes, TestEncryption, TestCfbHardening, TestCfbAggregate, TestOdsPasswordWarning, TestDynamicFunctions, TestFinancialFunctions, TestTextDateFunctions, TestStatsMathFunctions, TestEngineeringFunctions, TestMoreFinancialDateText, TestMiscFunctions, TestSigns, TestSaveToBytes, TestCountBlank, TestDbEngBond, TestMore4, TestRegexTrend, TestTrimPercent, TestValidation,
                TestNewFunctions, TestFinancialAndRangeFunctions, TestFinanceReference,
                TestHeaderDetection, TestPhase1Functions, TestPhase2Functions, TestPhase3Functions, TestPhase4Functions, TestPhase5Functions, TestDataTools, TestCsvDate1904, TestCsvInjection,
                TestCsvRoundTrip, TestCsvMultiline, TestLargeBookEstimate, TestSparseEstimate, TestChartSheetEstimate,
                TestDate1904, TestDeltaUndo, TestStructuralUndo, TestErrorsAndCycles,
                TestLocalization, TestCrbV8NoTemp, TestFunctionAritySmoke, TestRefsAndTranslation, TestFormatting, TestConditionalWrite, TestXlsFormulaFuzz, TestParsing, TestIo, TestOdsIo,
                TestCellStoreApi, TestAuditFixes, TestStylePersistence, TestDataToolsUndo
            };
            int executed = 0;
            foreach (Action test in tests)
            {
                string name = test.Method.Name;
                if (!string.IsNullOrEmpty(filter) &&
                    name.IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0) continue;
                executed++;
                try
                {
                    test();
                }
                catch (Exception ex)
                {
                    _failed++;
                    _failures.Add(name + " lanzó " + ex.GetType().Name + ": " + ex.Message);
                }
            }
            Console.WriteLine();
            Console.WriteLine("Pruebas: " + _passed + " correctas, " + _failed + " fallidas." +
                (string.IsNullOrEmpty(filter) ? "" : " (" + executed + " de " + tests.Length + " ejecutadas)"));
            foreach (string f in _failures) Console.WriteLine("  FALLO: " + f);
            return _failed == 0 ? 0 : 1;
        }

        private static Workbook Book()
        {
            Workbook wb = new Workbook();
            wb.Sheets[0].Name = "Hoja1";
            return wb;
        }

        private static void Set(Sheet s, string addr, string text)
        {
            int r, c; bool ar, ac;
            if (!AddressUtil.TryParseCell(addr, out r, out c, out ar, out ac)) throw new Exception("Dirección mala: " + addr);
            s.SetInput(r, c, text);
        }

        private static CellValue Calc(Workbook wb, string formula)
        {
            // Se pasa por Sheet.SetInput (no por Cell.SetInput) para que el
            // grafo de dependencias se entere del cambio de fórmula.
            wb.ActiveSheet.SetInput(500, 20, formula);
            wb.Recalculate();
            return wb.ActiveSheet.GetCell(500, 20).Value;
        }

        private static void Check(string name, string expected, string actual)
        {
            if (string.Equals(expected, actual, StringComparison.Ordinal))
            {
                _passed++;
            }
            else
            {
                _failed++;
                _failures.Add(name + " -> esperado [" + expected + "] obtenido [" + actual + "]");
            }
        }

        private static void CheckNum(string name, double expected, CellValue v)
        {
            if (v.Kind == ValueKind.Number && Math.Abs(v.Number - expected) < 1e-8)
                _passed++;
            else
            {
                _failed++;
                _failures.Add(name + " -> esperado [" + expected.ToString("G", CultureInfo.InvariantCulture) + "] obtenido [" + v.ToDisplayString() + "]");
            }
        }

        private static void CheckErr(string name, string expected, CellValue v)
        {
            if (v.Kind == ValueKind.Error && v.Error == expected) _passed++;
            else
            {
                _failed++;
                _failures.Add(name + " -> esperado error [" + expected + "] obtenido [" + v.ToDisplayString() + "]");
            }
        }

        private static void CheckClose(string name, double expected, CellValue v, double tolerance)
        {
            if (v.Kind == ValueKind.Number && Math.Abs(v.Number - expected) <= tolerance) _passed++;
            else
            {
                _failed++;
                _failures.Add(name + " -> esperado [" + expected.ToString("G", CultureInfo.InvariantCulture) +
                              " ± " + tolerance.ToString("G", CultureInfo.InvariantCulture) + "] obtenido [" +
                              v.ToDisplayString() + "]");
            }
        }

        private static void TestArithmetic()
        {
            Workbook wb = Book();
            CheckNum("precedencia", 7, Calc(wb, "=1+2*3"));
            CheckNum("paréntesis", 9, Calc(wb, "=(1+2)*3"));
            CheckNum("potencia", 8, Calc(wb, "=2^3"));
            CheckNum("porcentaje", 0.5, Calc(wb, "=50%"));
            CheckNum("negativo", -9, Calc(wb, "=-(4+5)"));
            CheckNum("división", 2.5, Calc(wb, "=5/2"));
            Check("comparación", "VERDADERO", Calc(wb, "=2>1").ToDisplayString());
        }

        private static void TestAggregates()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            Set(s, "A1", "1"); Set(s, "A2", "2"); Set(s, "A3", "3"); Set(s, "A4", "4");
            CheckNum("SUMA", 10, Calc(wb, "=SUMA(A1:A4)"));
            CheckNum("SUM", 10, Calc(wb, "=SUM(A1:A4)"));
            CheckNum("PROMEDIO", 2.5, Calc(wb, "=PROMEDIO(A1:A4)"));
            CheckNum("MIN", 1, Calc(wb, "=MIN(A1:A4)"));
            CheckNum("MAX", 4, Calc(wb, "=MAX(A1:A4)"));
            CheckNum("CONTAR", 4, Calc(wb, "=CONTAR(A1:A4)"));
            CheckNum("SUMAR.SI", 7, Calc(wb, "=SUMAR.SI(A1:A4;\">2\")"));
            CheckNum("CONTAR.SI", 2, Calc(wb, "=CONTAR.SI(A1:A4;\">2\")"));
            CheckNum("PROMEDIO.SI", 3.5, Calc(wb, "=PROMEDIO.SI(A1:A4;\">2\")"));
            CheckNum("REDONDEAR", 3.46, Calc(wb, "=REDONDEAR(3.456;2)"));
            CheckNum("ENTERO", 3, Calc(wb, "=ENTERO(3.9)"));
            CheckNum("RESIDUO", 1, Calc(wb, "=RESIDUO(7;3)"));
            CheckNum("RAIZ", 3, Calc(wb, "=RAIZ(9)"));
            CheckNum("SUMAPRODUCTO", 30, Calc(wb, "=SUMAPRODUCTO(A1:A4;A1:A4)"));
            CheckNum("columna completa", 10, Calc(wb, "=SUMA(A:A)"));
            CheckNum("función con punto y coma", 3, Calc(wb, "=SUMA(1;2)"));
            CheckNum("COUNTBLANK escalar", 1, Calc(wb, "=COUNTBLANK(Z1)"));
            CheckNum("TEXT porcentaje", 0, Calc(wb, "=SI(TEXTO(0,5;\"0%\")=\"50%\";0;1)"));
            CheckNum("AVERAGEIF", 3.5, Calc(wb, "=PROMEDIO.SI(A1:A4;\">2\")"));
        }

        private static void TestLogic()
        {
            Workbook wb = Book();
            Set(wb.Sheets[0], "A1", "10");
            Check("SI verdadero", "sí", Calc(wb, "=SI(A1>5;\"sí\";\"no\")").Text);
            Check("SI falso", "no", Calc(wb, "=SI(A1<5;\"sí\";\"no\")").Text);
            Check("SI.ERROR", "99", Calc(wb, "=SI.ERROR(1/0;99)").ToDisplayString());
            Check("Y", "FALSO", Calc(wb, "=Y(A1>5;A1<20;A1=9)").ToDisplayString());
            Check("O", "VERDADERO", Calc(wb, "=O(A1=10;A1=0)").ToDisplayString());
            Check("NO", "FALSO", Calc(wb, "=NO(VERDADERO)").ToDisplayString());
            Check("ESBLANCO", "VERDADERO", Calc(wb, "=ESBLANCO(Z1)").ToDisplayString());
        }

        private static void TestText()
        {
            Workbook wb = Book();
            Check("MAYUSC", "HOLA", Calc(wb, "=MAYUSC(\"hola\")").Text);
            Check("IZQUIERDA", "ab", Calc(wb, "=IZQUIERDA(\"abcdef\";2)").Text);
            Check("DERECHA", "ef", Calc(wb, "=DERECHA(\"abcdef\";2)").Text);
            Check("EXTRAE", "cde", Calc(wb, "=EXTRAE(\"abcdef\";3;3)").Text);
            Check("CONCATENAR", "A2", Calc(wb, "=CONCATENAR(\"A\";1+1)").Text);
            Check("LARGO", "5", Calc(wb, "=LARGO(\"hoja \")").ToDisplayString());
            Check("TEXTO", "1.234,50", Calc(wb, "=TEXTO(1234.5;\"#,##0.00\")").Text);
            Check("HALLAR", "3", Calc(wb, "=HALLAR(\"c\";\"abc\")").ToDisplayString());
        }

        private static void TestLookup()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            Set(s, "A1", "a"); Set(s, "B1", "10");
            Set(s, "A2", "b"); Set(s, "B2", "20");
            Set(s, "A3", "c"); Set(s, "B3", "30");
            CheckNum("BUSCARV exacto", 20, Calc(wb, "=BUSCARV(\"b\";A1:B3;2;FALSO)"));
            CheckNum("BUSCARV aprox", 30, Calc(wb, "=BUSCARV(\"c\";A1:B3;2)"));
            CheckNum("COINCIDIR", 2, Calc(wb, "=COINCIDIR(\"b\";A1:A3;0)"));
            CheckNum("INDICE", 30, Calc(wb, "=INDICE(B1:B3;3)"));
            CheckNum("ELEGIR", 9, Calc(wb, "=ELEGIR(2;7;9;11)"));
        }

        private static void TestDates()
        {
            Workbook wb = Book();
            CheckNum("AÑO", 2026, Calc(wb, "=AÑO(FECHA(2026;11;9))"));
            CheckNum("MES", 11, Calc(wb, "=MES(FECHA(2026;11;9))"));
            CheckNum("DIA", 9, Calc(wb, "=DIA(FECHA(2026;11;9))"));
            CellValue v = Calc(wb, "=HOY()");
            Check("HOY es fecha", "True", (v.Kind == ValueKind.Number && v.Number > 40000).ToString());
        }

        private static void TestIncrementalCalculation()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            s.SetNumber(0, 0, 1);
            s.SetInput(0, 1, "=A1+1");
            s.SetInput(0, 2, "=B1+1");
            wb.Recalculate();
            CheckNum("incremental: valor inicial", 3, s.GetCell(0, 2).Value);
            s.SetNumber(0, 0, 10);
            wb.Recalculate();
            CheckNum("incremental: dependencia encadenada", 12, s.GetCell(0, 2).Value);
            s.SetInput(0, 1, "=A1*2");
            wb.Recalculate();
            CheckNum("incremental: fórmula editada", 21, s.GetCell(0, 2).Value);
        }

        private static void TestDeltaUndo()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            s.SetInput(0, 0, "uno");
            s.RowHeights[0] = 31f;
            s.Merges.Add(new MergeRange(0, 0, 0, 1));
            s.FreezeRows = 1;
            UndoManager undo = new UndoManager();
            undo.Push(wb, false);
            s.SetInput(0, 0, "dos");
            undo.Commit(wb);
            undo.Undo(wb);
            Check("undo delta: valor anterior", "uno", s.GetCell(0, 0).Value.Text);
            undo.Redo(wb);
            Check("redo delta: valor posterior", "dos", s.GetCell(0, 0).Value.Text);
        }

        private static void TestStructuralUndo()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            s.SetInput(0, 0, "uno");
            s.RowHeights[0] = 31f;
            s.Merges.Add(new MergeRange(0, 0, 0, 1));
            s.FreezeRows = 1;
            UndoManager undo = new UndoManager();
            undo.PushStructure(wb, s);
            wb.Sheets[0].SetInput(1, 0, "dos");
            undo.Undo(wb);
            Check("undo estructural: estado anterior", "uno", wb.Sheets[0].GetCell(0, 0).Value.Text);
            Check("undo estructural: alto", "True", wb.Sheets[0].RowHeights.ContainsKey(0).ToString());
            if (wb.Sheets[0].RowHeights.ContainsKey(0))
                CheckNum("undo estructural: valor alto", 31, CellValue.FromNumber(wb.Sheets[0].RowHeights[0]));
            Check("undo estructural: combinación", "1", wb.Sheets[0].Merges.Count.ToString());
            Check("undo estructural: panel", "1", wb.Sheets[0].FreezeRows.ToString());
            Cell nuevo = wb.Sheets[0].GetCell(1, 0);
            Check("undo estructural: fila nueva fuera", "",
                nuevo == null ? "" : nuevo.Value.ToDisplayString());
            undo.Redo(wb);
            Check("redo estructural: estado posterior", "dos", wb.Sheets[0].GetCell(1, 0).Value.Text);
        }

        private static void TestCellStoreApi()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            s.SetNumber(2, 3, 7);
            s.SetNumber(4, 3, 9);
            Cell value;
            Check("cellstore: TryGet coordenadas", "True", s.Cells.TryGet(2, 3, out value).ToString());
            CheckNum("cellstore: valor", 7, value.Value);
            Check("cellstore: Get ausente", "True", (s.Cells.Get(0, 0) == null).ToString());
            long key = CellStore.Key(4, 3);
            Check("cellstore: clave", key.ToString(CultureInfo.InvariantCulture),
                s.Store.Keys.Contains(key) ? key.ToString(CultureInfo.InvariantCulture) : "no");
            int rows = 0;
            s.Cells.ForEachInRange(0, 0, 10, 10, delegate(int row, int col, Cell cell) { rows++; });
            Check("cellstore: rango", "2", rows.ToString(CultureInfo.InvariantCulture));
            IReadOnlyCellStore readOnlyCells = s.Cells;
            Check("cellstore: solo lectura", "True",
                readOnlyCells.TryGetValue(CellStore.Key(2, 3), out value).ToString());
            ICellStore primary = s.Store;
            primary.Set(9, 9, new Cell());
            Check("cellstore: ICellStore", "1", primary.Get(9, 9) == null ? "0" : "1");
        }

        private static void TestAuditFixes()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            s.SetTextLiteral(0, 0, "=1+1;texto");
            DataTools.TextToColumns(s, 0, 0, 0, 0, ';', null);
            Check("texto en columnas: no fórmula", "False", s.GetCell(0, 0).IsFormula.ToString());
            Check("texto en columnas: texto intacto", "=1+1", s.GetCell(0, 0).Raw ?? "");
            Check("texto en columnas: segunda parte", "texto", s.GetCell(0, 1).Value.Text);

            Diagnostics.Clear();
            System.Threading.Tasks.Parallel.For(0, 100, delegate(int i)
            {
                Diagnostics.Note("prueba " + i, new InvalidOperationException("x"));
            });
            Check("diagnóstico: tope", "True",
                (Diagnostics.Entries.Count <= 20 && Diagnostics.Entries.Count > 0).ToString());
            Check("diagnóstico: último mensaje", "True", (Diagnostics.LastMessage != null).ToString());
        }

        private static void TestStylePersistence()
        {

            string dir = AppDomain.CurrentDomain.BaseDirectory;
            string crb = Path.Combine(dir, "style-" + Guid.NewGuid().ToString("N") + ".crb");
            string xlsx = Path.Combine(dir, "style-" + Guid.NewGuid().ToString("N") + ".xlsx");
            try
            {
                Workbook wb = Book();
                Sheet s = wb.Sheets[0];
                CellStyle style = new CellStyle();
                style.SetBold(true);
                style.SetFormatValue(NumberFormatKind.Date);
                s.SetInput(0, 0, "15/03/2020");
                s.SetStyle(0, 0, style);
                s.GetOrCreate(0, 0).SetComment("nota nativa");
                ConditionalFormat cf = new ConditionalFormat { Row1 = 0, Col1 = 0, Row2 = 0, Col2 = 0 };
                ConditionalRule cr = new ConditionalRule { Kind = "iconSet", IconSetName = "3TrafficLights1" };
                cr.ThresholdTypes.Add("percent"); cr.Thresholds.Add(0);
                cr.ThresholdTypes.Add("percent"); cr.Thresholds.Add(50);
                cf.Rules.Add(cr); s.ConditionalFormats.Add(cf);
                DataValidationRule vr = new DataValidationRule { Row1 = 0, Col1 = 1, Row2 = 0, Col2 = 1, Type = "whole", Operator = "between", SourceRange = "1", Formula2 = "10" };
                s.Validations.Add(vr);
                FileIO.SaveNative(wb, crb);
                Workbook native = FileIO.Open(crb);
                FileIO.Save(native, xlsx);
                Workbook back = FileIO.Open(xlsx);
                Cell c = back.Sheets[0].GetCell(0, 0);
                Check("estilo .crb->xlsx: negrita", "True", (c != null && c.EffectiveStyle.Bold).ToString());
                Check("estilo .crb->xlsx: fecha", "Date",
                    c == null ? "null" : c.EffectiveStyle.Format.ToString());
                Check("estilo .crb->xlsx: comentario", "nota nativa", native.Sheets[0].GetCell(0, 0).Comment);
                Check("estilo .crb->xlsx: formato condicional", "1", native.Sheets[0].ConditionalFormats.Count.ToString());
                Check("estilo .crb->xlsx: validación avanzada", "whole/between/10", native.Sheets[0].Validations.Count > 0 ? native.Sheets[0].Validations[0].Type + "/" + native.Sheets[0].Validations[0].Operator + "/" + native.Sheets[0].Validations[0].Formula2 : "");
                Check("estilo .crb->xlsx: valor fecha", "True",
                    (c != null && c.Value.Kind == ValueKind.Number).ToString());
            }
            finally
            {
                try { if (File.Exists(crb)) File.Delete(crb); } catch (Exception caught) { Diagnostics.NoteOnce("limpieza de prueba", caught); }
                try { if (File.Exists(xlsx)) File.Delete(xlsx); } catch (Exception caught) { Diagnostics.NoteOnce("limpieza de prueba", caught); }
            }

            Workbook wb2 = Book();
            Sheet s2 = wb2.Sheets[0];
            s2.SetInput(0, 0, "'15/03/2020");
            Check("apóstrofo: sigue texto", "Text", s2.GetCell(0, 0).Value.Kind.ToString());
            s2.SetInput(0, 1, "15/03/2020");
            Check("fecha escrita: marca estilo", "True", s2.GetCell(0, 1).StyleDirty.ToString());

            Workbook wb1904 = Book();
            wb1904.Date1904 = true;
            Sheet s1904 = wb1904.Sheets[0];
            s1904.SetInput(0, 0, "=VALUE(\"15/03/2020\")");
            wb1904.Recalculate();
            double expected = new DateTime(2020, 3, 15).ToOADate() - 1462; // 15/03/2020
            CheckNum("VALUE en libro 1904", expected, s1904.GetCell(0, 0).Value);

            string emojiCsv = Path.Combine(dir, "emoji-" + Guid.NewGuid().ToString("N") + ".csv");
            try
            {
                File.WriteAllText(emojiCsv, "\uD83D\uDE00,dos\n", new UTF8Encoding(false));
                Workbook emoji = FileIO.Open(emojiCsv);
                Check("csv emoji", "\uD83D\uDE00", emoji.Sheets[0].GetCell(0, 0).Value.Text);
            }
            finally
            {
                try { if (File.Exists(emojiCsv)) File.Delete(emojiCsv); } catch (Exception caught) { Diagnostics.NoteOnce("limpieza de prueba", caught); }
            }

            string fixture = Path.GetFullPath(Path.Combine(dir, "..", "..", "Prueba_1904.xls"));
            if (File.Exists(fixture))
            {
                string fromXls = Path.Combine(dir, "xls-" + Guid.NewGuid().ToString("N") + ".xlsx");
                try
                {
                    Workbook xls = FileIO.Open(fixture);
                    int dateRow = -1, dateCol = -1;
                    foreach (CellEntry entry in xls.Sheets[0].Cells.Entries)
                        if (entry.Cell.EffectiveStyle.Format == NumberFormatKind.Date)
                        { dateRow = entry.Row; dateCol = entry.Col; break; }
                    if (dateRow >= 0)
                    {
                        FileIO.Save(xls, fromXls);
                        Workbook back = FileIO.Open(fromXls);
                        Cell dateCell = back.Sheets[0].GetCell(dateRow, dateCol);
                        Check("estilo .xls->xlsx: fecha", "Date",
                            dateCell == null ? "null" : dateCell.EffectiveStyle.Format.ToString());
                    }
                }
                finally
                {
                    try { if (File.Exists(fromXls)) File.Delete(fromXls); } catch (Exception caught) { Diagnostics.NoteOnce("limpieza de prueba", caught); }
                }
            }
        }

        private static void TestDataToolsUndo()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            s.SetInput(1, 0, "uno"); s.SetNumber(1, 1, 1);
            s.SetInput(2, 0, "dos"); s.SetNumber(2, 1, 2);
            s.SetInput(3, 0, "uno"); s.SetNumber(3, 1, 3);
            UndoManager undo = new UndoManager();
            DataTools.RemoveDuplicates(s, 1, 0, 3, 1, new bool[] { true, false }, undo);
            undo.Undo(wb);
            Check("DataTools undo: fila restaurada", "uno", s.GetCell(3, 0).Value.Text);

            DataTools.SetRowsHidden(s, 0, 1, true, undo);
            Check("DataTools undo: fila oculta", "True", s.HiddenRows.Contains(0).ToString());
            undo.Undo(wb);
            Check("DataTools undo: fila visible", "False", s.HiddenRows.Contains(0).ToString());

            string imagePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "undo-" + Guid.NewGuid().ToString("N") + ".png");
            try
            {
                using (System.Drawing.Bitmap bmp = new System.Drawing.Bitmap(2, 2))
                    bmp.Save(imagePath, System.Drawing.Imaging.ImageFormat.Png);
                DataTools.InsertImage(s, imagePath, 0, 0, undo);
                Check("DataTools undo: imagen insertada", "1", s.Images.Count.ToString());
                undo.Undo(wb);
                Check("DataTools undo: imagen eliminada", "0", s.Images.Count.ToString());
            }
            finally
            {
                try { if (File.Exists(imagePath)) File.Delete(imagePath); } catch (Exception caught) { Diagnostics.NoteOnce("error tolerado", caught); }
            }

            Workbook noop = Book();
            Sheet ns = noop.Sheets[0];
            ns.HiddenRows.Add(0);
            UndoManager noopUndo = new UndoManager();
            DataTools.SetRowsHidden(ns, 0, 0, true, noopUndo);
            Check("DataTools sin cambio: ocultar", "False", noopUndo.CanUndo.ToString());
            ns.SetInput(0, 0, "a"); ns.SetInput(1, 0, "b");
            Cell beforeSort = ns.GetCell(0, 0);
            noopUndo.Clear();
            DataTools.SortMulti(ns, 0, 0, 1, 0, new int[] { 0 }, new bool[] { true }, noopUndo);
            Check("DataTools sin cambio: ordenar", "False", noopUndo.CanUndo.ToString());
            Check("DataTools sin cambio: misma celda", "True",
                object.ReferenceEquals(beforeSort, ns.GetCell(0, 0)).ToString());
            noopUndo.Clear();
            DataTools.RemoveDuplicates(ns, 0, 0, 1, 0, new bool[] { true }, noopUndo);
            Check("DataTools sin cambio: duplicados", "False", noopUndo.CanUndo.ToString());
        }

        private static void TestErrorsAndCycles()
        {
            Workbook wb = Book();
            CheckErr("div cero", Errors.Div0, Calc(wb, "=1/0"));
            CheckErr("nombre", Errors.Name, Calc(wb, "=NOEXISTE(1)"));
            string err;
            Check("sintaxis inválida", "False", FormulaEngine.Validate("=SUM(1;2", out err).ToString());
            Check("sintaxis válida", "True", FormulaEngine.Validate("=SUM(1;2)", out err).ToString());

            Sheet s = wb.Sheets[0];
            Set(s, "A1", "=A2");
            Set(s, "A2", "=A1");
            wb.Recalculate();
            CheckErr("circular", Errors.Circular, s.GetCell(0, 0).Value);
        }

        private static void TestRefsAndTranslation()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            Set(s, "B1", "5");
            CheckNum("absoluta", 6, Calc(wb, "=$B$1+1"));
            Sheet s2 = wb.AddSheet("Hoja2");
            Set(s2, "A1", "7");
            CheckNum("otra hoja", 14, Calc(wb, "=Hoja2!A1*2"));

            string t = FormulaEngine.TranslateFormula("=SUM($A1:B2)+C$3", 1, 1);
            Check("traslado", "=SUM($A2:C3)+D$3", t);

            string sh = FormulaEngine.ShiftFormula("=A5+B3", "Hoja1", "Hoja1", true, true, 3, 1);
            Check("insertar fila", "=A6+B3", sh);
            string sh2 = FormulaEngine.ShiftFormula("=A5+B1", "Hoja1", "Hoja1", false, true, 2, 2);
            Check("eliminar filas", "=A3+B1", sh2);
            Check("renombrar hoja", "=HojaNueva!A1+SUMA(HojaNueva!A2:A3)",
                FormulaEngine.RenameSheetReferences("=Hoja2!A1+SUMA(Hoja2!A2:A3)", "Hoja2", "HojaNueva"));
            Check("renombrar hoja con espacios", "='Otra Hoja'!A1",
                FormulaEngine.RenameSheetReferences("='Mi Hoja'!A1", "Mi Hoja", "Otra Hoja"));
        }

        private static void TestConditionalWrite()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            for (int r = 0; r < 5; r++) s.SetNumber(r, 0, r);
            ConditionalFormat cf = new ConditionalFormat { Row1 = 0, Col1 = 0, Row2 = 4, Col2 = 0 };
            ConditionalRule rule = new ConditionalRule();
            rule.Kind = "iconSet";
            rule.IconSetName = "3TrafficLights1";
            rule.ThresholdTypes.Add("percent"); rule.Thresholds.Add(0);
            rule.ThresholdTypes.Add("percent"); rule.Thresholds.Add(33);
            rule.ThresholdTypes.Add("percent"); rule.Thresholds.Add(67);
            cf.Rules.Add(rule);
            s.ConditionalFormats.Add(cf);
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
                "cf-write-" + Guid.NewGuid().ToString("N") + ".xlsx");
            try
            {
                XlsxIO.Save(wb, path);
                using (ZipArchive zip = ZipFile.OpenRead(path))
                using (StreamReader reader = new StreamReader(zip.GetEntry("xl/worksheets/sheet1.xml").Open()))
                {
                    string xml = reader.ReadToEnd();
                    Check("formato condicional: XML iconos", "si",
                        xml.Contains("conditionalFormatting") && xml.Contains("iconSet") ? "si" : "no");
                }
                Workbook loaded = XlsxIO.Load(path);
                Check("formato condicional: relee", "1", loaded.Sheets[0].ConditionalFormats.Count.ToString());
            }
            finally { try { if (File.Exists(path)) File.Delete(path); } catch (Exception caught) { Diagnostics.NoteOnce("error tolerado", caught); } }
        }

        private static void TestXlsFormulaFuzz()
        {
            Random random = new Random(12345);
            List<string> sheets = new List<string> { "Hoja1", "Hoja2" };
            List<string> names = new List<string> { "Nombre1" };
            int crashes = 0;
            for (int i = 0; i < 5000; i++)
            {
                byte[] data = new byte[random.Next(1, 48)];
                random.NextBytes(data);
                try { XlsFormula.Read(data, 0, data.Length, sheets, names, 0, 0); }
                catch (Exception ex) { crashes++; if (crashes == 1) _failures.Add("fuzz: " + ex.GetType().Name + ": " + ex.Message); }
            }
            Check("xls: fuzz de fórmulas sin excepción", "0", crashes.ToString());
            byte[] ref3d = new byte[] { 0x1A, 0, 0, 0, 0, 0, 0 };
            string threeD = XlsFormula.Read(ref3d, 0, ref3d.Length, sheets, names, 0, 0,
                new List<string> { "Hoja2" });
            Check("xls: referencia 3D", "'Hoja1:Hoja2'!$A$1", threeD);
        }

        private static void TestParsing()
        {
            double d;
            Check("número 10", "True", NumberParser.TryParse("10", out d).ToString());
            CheckNum("valor 10", 10, CellValue.FromNumber(d));
            Check("número es-CO", "True", NumberParser.TryParse("1.234,56", out d).ToString());
            CheckNum("valor 1.234,56", 1234.56, CellValue.FromNumber(d));
            Check("número en-US", "True", NumberParser.TryParse("1,234.56", out d).ToString());
            CheckNum("valor 1,234.56", 1234.56, CellValue.FromNumber(d));
            Check("porcentaje literal", "True", NumberParser.TryParse("50%", out d).ToString());
            CheckNum("valor 50%", 0.5, CellValue.FromNumber(d));
            Check("negativo paréntesis", "True", NumberParser.TryParse("(123)", out d).ToString());
            CheckNum("valor (123)", -123, CellValue.FromNumber(d));

            Workbook wb = Book();
            Set(wb.Sheets[0], "A1", "12,5%");
            Cell c = wb.Sheets[0].GetCell(0, 0);
            CheckNum("porcentaje automático", 0.125, c.Value);
            Check("formato porcentaje automático", "Percent", c.EffectiveStyle.Format.ToString());
            Check("decimales porcentaje", "1", c.EffectiveStyle.Decimals.ToString());
            Check("texto porcentaje", "12,5%", NumberFormatter.Format(c.Value, c.EffectiveStyle, 0.0));
        }

        private static void TestIo()
        {
            string dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "MiniCellTest_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                Workbook wb = new Workbook();
                Sheet s = wb.Sheets[0];
                s.Name = "Datos";
                Set(s, "A1", "Hola");
                Set(s, "A2", "10");
                Set(s, "B1", "=A2*2");
                CellStyle st = new CellStyle();
                st.SetBold(true);
                st.SetFormatValue(NumberFormatKind.Currency);
                st.SetFillColor(System.Drawing.Color.FromArgb(255, 240, 200));
                s.SetStyle(1, 1, st);
                s.SetColWidth(0, 160);
                wb.AddSheet("Otra");
                Set(wb.Sheets[1], "A1", "=Datos!A2+5");
                wb.Recalculate();

                string native = Path.Combine(dir, "prueba.crb");
                FileIO.SaveNative(wb, native);
                Workbook back = FileIO.LoadNative(native);
                Check("nativo: hojas", "2", back.Sheets.Count.ToString());
                Check("nativo: nombre", "Datos", back.Sheets[0].Name);
                Check("nativo: texto", "Hola", back.Sheets[0].GetCell(0, 0).Value.Text);
                CheckNum("nativo: fórmula", 20, back.Sheets[0].GetCell(0, 1).Value);
                Check("nativo: negrita", "True", back.Sheets[0].GetCell(1, 1).EffectiveStyle.Bold.ToString());
                CheckNum("nativo: otra hoja", 15, back.Sheets[1].GetCell(0, 0).Value);
                CheckNum("nativo: ancho", 160, CellValue.FromNumber(back.Sheets[0].GetColWidth(0)));

                string csv = Path.Combine(dir, "prueba.csv");
                FileIO.SaveCsv(wb, csv);
                Workbook fromCsv = FileIO.LoadCsv(csv);
                Check("csv: texto", "Hola", fromCsv.Sheets[0].GetCell(0, 0).Value.Text);
                CheckNum("csv: número", 10, fromCsv.Sheets[0].GetCell(1, 0).Value);
                CheckNum("csv: fórmula exportada", 20, fromCsv.Sheets[0].GetCell(0, 1).Value);

                string xlsx = Path.Combine(dir, "prueba.xlsx");
                FileIO.Save(wb, xlsx);
                Workbook fromXlsx = FileIO.Open(xlsx);
                Check("xlsx: texto", "Hola", fromXlsx.Sheets[0].GetCell(0, 0).Value.Text);
                CheckNum("xlsx: fórmula", 20, fromXlsx.Sheets[0].GetCell(0, 1).Value);
            }
            catch (Exception ex)
            {
                _failed++;
                _failures.Add("IO: " + ex.Message);
            }
            finally
            {
                try { Directory.Delete(dir, true); } catch (Exception caught) { Diagnostics.NoteOnce("limpieza de prueba", caught); }
            }
        }

        private static void TestOdsIo()
        {
            string dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "mini-ods-" + Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(dir);
                string path = Path.Combine(dir, "prueba.ods");
                Workbook wb = Book();
                Sheet s = wb.Sheets[0];
                s.SetTextLiteral(0, 0, "Hola");
                s.SetNumber(1, 0, 10);
                s.SetInput(0, 1, "=A2*2");
                s.SetInput(3, 0, "=SUM(A1:A2)");
                s.SetInput(3, 1, "=\"A1\"");
                s.Merges.Add(new MergeRange(2, 0, 2, 1));
                s.SetTextLiteral(2, 1, "BajoCombinacion");
                DataValidationRule validation = new DataValidationRule();
                validation.Row1 = validation.Row2 = 0; validation.Col1 = validation.Col2 = 0;
                validation.Items.Add("A"); validation.Items.Add("B");
                s.Validations.Add(validation);
                wb.Recalculate();
                OdsIO.Save(wb, path);
                Workbook loaded = OdsIO.Load(path);
                Check("ods: texto", "Hola", loaded.Sheets[0].GetCell(0, 0).Value.Text);
                CheckNum("ods: fórmula", 20, loaded.Sheets[0].GetCell(0, 1).Value);
                Check("ods: combinación", "1", loaded.Sheets[0].Merges.Count.ToString());
                Check("ods: contenido bajo combinación", "BajoCombinacion", loaded.Sheets[0].GetCell(2, 1).Value.Text);
                Check("ods: validación lista", "2", loaded.Sheets[0].Validations.Count > 0 && loaded.Sheets[0].Validations[0].Items.Count == 2 ? "2" : "0");
                string odsXml;
                using (ZipArchive z = ZipFile.OpenRead(path))
                using (StreamReader reader = new StreamReader(z.GetEntry("content.xml").Open()))
                    odsXml = reader.ReadToEnd();
                Check("ods: rango de fórmula", "True", odsXml.Contains("of:=SUM([.A1:.A2])").ToString());
                Check("ods: texto que parece celda", "True", odsXml.Contains("of:=&quot;A1&quot;").ToString());
                Check("ods: sin referencias anidadas", "False", odsXml.Contains("[.[.").ToString());

                Workbook hugeOds = Book();
                hugeOds.Sheets[0].SetTextLiteral(100000, 100, "x");
                bool areaLimited = false;
                try { OdsIO.Save(hugeOds, Path.Combine(dir, "huge.ods")); }
                catch (FileFormatException) { areaLimited = true; }
                Check("ods: límite de área", "True", areaLimited.ToString());
            }
            catch (Exception ex)
            {
                _failed++;
                _failures.Add("ODS: " + ex.Message);
            }
            finally
            {
                try { Directory.Delete(dir, true); } catch (Exception caught) { Diagnostics.NoteOnce("limpieza de prueba", caught); }
            }
        }

        /// <summary>
        /// Hallazgo 2 de la auditoría: una edición ajena no debe borrar los
        /// resultados derramados de otras fórmulas.
        /// </summary>
        private static void TestSpillRetention()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            s.SetInput(0, 0, "=SECUENCIA(3)");
            s.SetNumber(0, 3, 10);
            s.SetInput(1, 3, "=D1+1");
            wb.Recalculate();
            Check("derrame: primera celda", "1", s.GetCell(0, 0).Value.ToDisplayString());
            CheckNum("derrame: segunda celda", 2, s.GetCell(1, 0).Value);
            CheckNum("derrame: tercera celda", 3, s.GetCell(2, 0).Value);
            s.SetNumber(0, 3, 20);
            wb.Recalculate();
            CheckNum("derrame: sobrevive a una edición ajena", 3, s.GetCell(2, 0).Value);
            CheckNum("derrame: fórmula ajena recalculada", 21, s.GetCell(1, 3).Value);
            s.SetNumber(1, 0, 99);
            wb.Recalculate();
            CheckErr("derrame: escribir encima avisa del conflicto", Errors.Spill, s.GetCell(0, 0).Value);
        }

        /// <summary>
        /// El cálculo por tandas (el que usa la ventana para libros grandes) debe
        /// dar exactamente lo mismo que un recálculo completo.
        /// </summary>
        private static void TestCalculationJob()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            for (int r = 0; r < 10; r++) s.SetNumber(r, 0, r + 1);
            s.SetInput(0, 1, "=A1*2");
            s.SetInput(1, 1, "=SUMA(A1:A10)");
            s.SetInput(2, 1, "=B1+B2");
            s.SetInput(3, 1, "=B3*3");
            wb.Recalculate();
            s.SetNumber(4, 0, 100);
            FormulaEngine.CalculationJob job = FormulaEngine.BeginCalculation(wb);
            Check("job: se prepara", "True", (job != null).ToString());
            if (job != null)
            {
                int guard = 0;
                bool finished = false;
                while (!finished && guard++ < 1000) finished = job.Step(2);
                job.Complete();
            }
            Workbook copy = wb.Clone();
            copy.Recalculate();
            Check("job == recálculo completo", Snapshot(copy), Snapshot(wb));

            Workbook wb2 = Book();
            Sheet s2 = wb2.Sheets[0];
            s2.SetNumber(0, 0, 1);
            s2.SetInput(0, 1, "=A1+1");
            wb2.Recalculate();
            s2.SetNumber(0, 0, 5);
            FormulaEngine.CalculationJob pending = FormulaEngine.BeginCalculation(wb2);
            if (pending != null) pending.Step(0);
            wb2.Recalculate();
            CheckNum("job cancelado y recalculado", 6, s2.GetCell(0, 1).Value);
        }

        /// <summary>
        /// Hallazgo 1: tras ediciones aleatorias el resultado incremental debe
        /// ser idéntico al del recálculo completo.
        /// </summary>
        private static void TestIncrementalMatchesFull()
        {
            int mismatches = 0;
            string firstMismatch = null;
            for (int seed = 0; seed < 25 && firstMismatch == null; seed++)
            {
                Workbook wb = Book();
                Sheet s = wb.Sheets[0];
                for (int row = 0; row < 8; row++)
                    for (int col = 0; col < 4; col++)
                        s.SetNumber(row, col, (row + 1) * 10 + col);
                s.SetInput(0, 5, "=A1*2");
                s.SetInput(1, 5, "=A9+1");
                s.SetInput(2, 5, "=SUMA(A1:A20)");
                s.SetInput(3, 5, "=SUMA(A:A)");
                s.SetInput(4, 5, "=F1+F2+F3+F4");
                s.SetInput(7, 7, "=SECUENCIA(3)");
                wb.Recalculate();
                Random random = new Random(seed);
                for (int step = 0; step < 60; step++)
                {
                    int row = random.Next(0, 24);
                    int col = random.Next(0, 4);
                    int kind = random.Next(6);
                    if (kind == 0) s.SetInput(row, col, "");
                    else if (kind == 1)
                    {
                        // También se editan fórmulas: cubre la reconstrucción
                        // del grafo y el caso de celdas vacías. El bucle incluye
                        // a propósito una fórmula que derrama (SECUENCIA(2)+A1),
                        // que es la que provoca derrames bloqueados.
                        string[] formulas = { "=A1+1", "=SUMA(A1:A6)", "=B1*2", "=SECUENCIA(2)+A1", "=A2&\"x\"" };
                        s.SetInput(row, col, formulas[random.Next(formulas.Length)]);
                    }
                    else s.SetNumber(row, col, random.Next(0, 100));
                    wb.Recalculate();
                    string incremental = Snapshot(wb);
                    Workbook copy = wb.Clone();
                    copy.Recalculate();
                    string full = Snapshot(copy);
                    if (incremental != full)
                    {
                        mismatches++;
                        firstMismatch = "semilla " + seed + ", paso " + step +
                            "\n    incremental: " + incremental +
                            "\n    completo:    " + full;
                        break;
                    }
                }
            }
            Check("incremental == completo", "0", mismatches.ToString());
            if (firstMismatch != null) _failures.Add("incremental == completo -> " + firstMismatch);
        }

        private static Workbook SpillBlockedBook()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            s.SetInput(0, 0, "=SECUENCIA(3)");   // derrama A1:A3
            wb.Recalculate();
            s.SetInput(0, 5, "=A3+1");           // F1 depende de una celda derramada
            wb.Recalculate();
            return wb;
        }

        /// <summary>
        /// Al bloquearse un derrame sus celdas se retiran y los dependientes
        /// deben recalcularse en las tres rutas, no solo en el completo. Antes de
        /// 0.0.23 la bandera SpillBlocked lo tapaba en Recalculate y las otras dos
        /// rutas se quedaban con el valor viejo.
        /// </summary>
        private static void TestSpillBlockedPaths()
        {
            Workbook wb1 = SpillBlockedBook();
            wb1.Sheets[0].SetInput(1, 0, "99");
            wb1.Recalculate();
            Workbook full1 = wb1.Clone();
            full1.Recalculate();
            Check("derrame bloqueado: Recalculate == completo", Snapshot(full1), Snapshot(wb1));

            Workbook wb2 = SpillBlockedBook();
            wb2.Sheets[0].SetInput(1, 0, "99");
            FormulaEngine.TryRecalculateSmall(wb2, 5000);
            Workbook full2 = wb2.Clone();
            full2.Recalculate();
            Check("derrame bloqueado: TryRecalculateSmall == completo", Snapshot(full2), Snapshot(wb2));

            Workbook wb3 = SpillBlockedBook();
            wb3.Sheets[0].SetInput(1, 0, "99");
            FormulaEngine.CalculationJob job = FormulaEngine.BeginCalculation(wb3);
            if (job != null)
            {
                while (!job.Step(1000)) { }
                job.Complete();
            }
            Workbook full3 = wb3.Clone();
            full3.Recalculate();
            Check("derrame bloqueado: por tandas == completo", Snapshot(full3), Snapshot(wb3));
        }

        private static void TestSpillBlockersCleanup()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            s.SetNumber(1, 0, 5);                 // A2 ocupada: el derrame se bloquea
            s.SetInput(0, 0, "=SECUENCIA(3)");
            wb.Recalculate();
            Check("bloqueadores: se registran", "True", (s.SpillBlockerCount > 0).ToString());
            wb.MarkFullRecalc();
            wb.Recalculate();
            Check("bloqueadores: un completo no los acumula", "1", s.SpillBlockerCount.ToString());
            s.SetInput(1, 0, "");                  // se libera el bloqueo
            wb.Recalculate();
            Check("bloqueadores: se limpian al liberar", "0", s.SpillBlockerCount.ToString());
        }

        /// <summary>
        /// Excel compara con 15 cifras significativas y redondea las
        /// cancelaciones: 0,1+0,2 es 0,3 y 0,1+0,2-0,3 es 0.
        /// </summary>
        private static void TestNumericFidelity()
        {
            Workbook wb = Book();
            Check("0,1+0,2 = 0,3", "VERDADERO", Calc(wb, "=0,1+0,2=0,3").ToDisplayString());
            Check("0,1+0,2-0,3 = 0", "VERDADERO", Calc(wb, "=(0.1+0.2-0.3)=0").ToDisplayString());
            Check("comparación de 15 cifras", "VERDADERO", Calc(wb, "=1/3*3=1").ToDisplayString());
            CheckErr("0^0", Errors.Num, Calc(wb, "=0^0"));
            CheckErr("0^-1", Errors.Div0, Calc(wb, "=0^-1"));
            CheckErr("negativo^fracción", Errors.Num, Calc(wb, "=(-2)^0,5"));
            CheckNum("potencia normal", 8, Calc(wb, "=2^3"));
        }

        /// <summary>
        /// FRAC.AÑO: la base 0 es 30/360 estadounidense (no días/365), la 4 es
        /// 30/360 europea y la 1 usa el año real en los bisiestos.
        /// </summary>
        private static void TestYearFracBases()
        {
            Workbook wb = Book();
            CheckNum("FRAC.AÑO base 0 (30/360 EE.UU.)", 0.5,
                Calc(wb, "=FRAC.AÑO(DATE(2020;1;1);DATE(2020;7;1);0)"));
            CheckNum("FRAC.AÑO base 4 (30/360 europeo)", 0.5,
                Calc(wb, "=FRAC.AÑO(DATE(2020;1;1);DATE(2020;7;1);4)"));
            CheckNum("FRAC.AÑO base 1 (bisiesto)", 182.0 / 366.0,
                Calc(wb, "=FRAC.AÑO(DATE(2020;1;1);DATE(2020;7;1);1)"));
            CheckNum("FRAC.AÑO base 1 (año normal)", 181.0 / 365.0,
                Calc(wb, "=FRAC.AÑO(DATE(2026;1;1);DATE(2026;7;1);1)"));
            CheckNum("DIAS360 no cambia", 180,
                Calc(wb, "=DIAS360(DATE(2020;1;1);DATE(2020;7;1))"));
        }

        /// <summary>
        /// BUSCARV/COINCIDIR exactos usan un índice por rango; debe devolver lo
        /// mismo que el barrido (primera aparición, texto y número, y #N/A).
        /// </summary>
        private static void TestLookupIndex()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            for (int r = 0; r < 500; r++)
            {
                s.SetTextLiteral(r, 0, "cod" + r.ToString());
                s.SetNumber(r, 1, r * 10);
                s.SetNumber(r, 3, r);
                s.SetNumber(r, 4, r * 100);
            }
            s.SetInput(0, 6, "=BUSCARV(\"cod317\";A1:B500;2;FALSO)");
            s.SetInput(1, 6, "=COINCIDIR(\"cod450\";A1:A500;0)");
            s.SetInput(2, 6, "=BUSCARV(230;D1:E500;2;FALSO)");
            s.SetInput(3, 6, "=COINCIDIR(230;D1:D500;0)");
            s.SetInput(4, 6, "=BUSCARV(\"noexiste\";A1:B500;2;FALSO)");
            wb.Recalculate();
            CheckNum("BUSCARV exacto: texto", 3170, s.GetCell(0, 6).Value);
            CheckNum("COINCIDIR exacto: texto", 451, s.GetCell(1, 6).Value);
            CheckNum("BUSCARV exacto: número", 23000, s.GetCell(2, 6).Value);
            CheckNum("COINCIDIR exacto: número", 231, s.GetCell(3, 6).Value);
            CheckErr("BUSCARV exacto: no está", Errors.NA, s.GetCell(4, 6).Value);

            // Primera aparición, como Excel.
            Workbook wb2 = Book();
            Sheet s2 = wb2.Sheets[0];
            s2.SetTextLiteral(0, 0, "x"); s2.SetNumber(0, 1, 1);
            s2.SetTextLiteral(1, 0, "x"); s2.SetNumber(1, 1, 2);
            s2.SetInput(0, 2, "=BUSCARV(\"x\";A1:B2;2;FALSO)");
            wb2.Recalculate();
            CheckNum("BUSCARV exacto: primera aparición", 1, s2.GetCell(0, 2).Value);

            // La aproximada sigue usando el barrido ordenado.
            Workbook wb3 = Book();
            Sheet s3 = wb3.Sheets[0];
            for (int r = 0; r < 5; r++) { s3.SetNumber(r, 0, r * 10); s3.SetNumber(r, 1, r); }
            s3.SetInput(0, 3, "=BUSCARV(25;A1:B5;2)");
            wb3.Recalculate();
            CheckNum("BUSCARV aproximado", 2, s3.GetCell(0, 3).Value);
        }

        /// <summary>
        /// El índice numérico usa 15 cifras (una búsqueda fallida es definitiva) y
        /// la coincidencia exacta acepta comodines como Excel. BUSCARX entra por
        /// el mismo índice.
        /// </summary>
        private static void TestLookupFidelity()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            s.SetInput(0, 0, "=0.1+0.2");            // 0,30000000000000004
            s.SetNumber(0, 1, 42);
            s.SetInput(0, 3, "=BUSCARV(0.3;A1:B1;2;FALSO)");
            wb.Recalculate();
            CheckNum("BUSCARV exacto: 0,3 encuentra 0,1+0,2", 42, s.GetCell(0, 3).Value);

            // Comodines * y ? en la coincidencia exacta.
            Workbook wb2 = Book();
            Sheet s2 = wb2.Sheets[0];
            s2.SetTextLiteral(0, 0, "cod-100"); s2.SetNumber(0, 1, 1);
            s2.SetTextLiteral(1, 0, "cod-200"); s2.SetNumber(1, 1, 2);
            s2.SetTextLiteral(2, 0, "otro");    s2.SetNumber(2, 1, 3);
            s2.SetInput(0, 3, "=BUSCARV(\"cod-*2*\";A1:B3;2;FALSO)");
            s2.SetInput(1, 3, "=COINCIDIR(\"cod-2??\";A1:A3;0)");
            s2.SetInput(2, 3, "=BUSCARV(\"nada*\";A1:B3;2;FALSO)");
            s2.SetInput(3, 3, "=COINCIDIR(\"cod-1?0\";A1:A3;0)");
            wb2.Recalculate();
            CheckNum("BUSCARV con comodín", 2, s2.GetCell(0, 3).Value);
            CheckNum("COINCIDIR con ?", 2, s2.GetCell(1, 3).Value);
            CheckErr("BUSCARV con comodín sin coincidencia", Errors.NA, s2.GetCell(2, 3).Value);
            CheckNum("COINCIDIR con ? (fila 1)", 1, s2.GetCell(3, 3).Value);

            // Una celda vacía se compara con 0 y con "": el índice debe seguir
            // encontrándola.
            Workbook wb4 = Book();
            Sheet s4 = wb4.Sheets[0];
            s4.SetTextLiteral(0, 0, "a"); s4.SetNumber(0, 1, 10);
            s4.SetNumber(1, 1, 20);                     // A2 queda vacía
            s4.SetTextLiteral(2, 0, "b"); s4.SetNumber(2, 1, 30);
            s4.SetInput(0, 3, "=BUSCARV(0;A1:B3;2;FALSO)");
            s4.SetInput(1, 3, "=COINCIDIR(\"\";A1:A3;0)");
            s4.SetInput(2, 3, "=BUSCARV(0.1+0.2;D1:E1;2;FALSO)");
            s4.SetNumber(0, 4, 99);
            wb4.Recalculate();
            CheckNum("BUSCARV 0 encuentra la celda vacía", 20, s4.GetCell(0, 3).Value);
            CheckNum("COINCIDIR \"\" encuentra la celda vacía", 2, s4.GetCell(1, 3).Value);
            CheckErr("BUSCARV 0,3 no inventa coincidencias", Errors.NA, s4.GetCell(2, 3).Value);

            // BUSCARX exacto por índice y con valor si no encuentra.
            Workbook wb3 = Book();
            Sheet s3 = wb3.Sheets[0];
            for (int r = 0; r < 600; r++) { s3.SetTextLiteral(r, 0, "k" + r); s3.SetNumber(r, 1, r); }
            s3.SetInput(0, 3, "=BUSCARX(\"k321\";A1:A600;B1:B600)");
            s3.SetInput(1, 3, "=BUSCARX(\"zz\";A1:A600;B1:B600;\"no\")");
            wb3.Recalculate();
            CheckNum("BUSCARX exacto", 321, s3.GetCell(0, 3).Value);
            Check("BUSCARX sin coincidencia", "no", s3.GetCell(1, 3).Value.ToDisplayString());
        }

        /// <summary>
        /// SUMAR.SI/CONTAR.SI y sus variantes con varios criterios usan un índice
        /// por rango. Deben dar exactamente lo mismo que el barrido.
        /// </summary>
        private static void TestAggregateIndex()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            string[] cats = { "norte", "sur", "este", "oeste" };
            for (int r = 0; r < 600; r++)
            {
                s.SetTextLiteral(r, 0, cats[r % 4]);
                s.SetNumber(r, 1, r + 1);
            }
            s.SetInput(0, 3, "=SUMAR.SI(A1:A600;\"sur\";B1:B600)");
            s.SetInput(1, 3, "=CONTAR.SI(A1:A600;\"sur\")");
            s.SetInput(2, 3, "=SUMAR.SI(A1:A600;\"NORTE\";B1:B600)");
            s.SetInput(3, 3, "=SUMAR.SI.CONJUNTO(B1:B600;A1:A600;\"este\";B1:B600;\">300\")");
            s.SetInput(4, 3, "=CONTAR.SI.CONJUNTO(A1:A600;\"oeste\";B1:B600;\">100\")");
            s.SetInput(5, 3, "=SUMAR.SI(B1:B600;\">500\")");
            wb.Recalculate();

            double surSum = 0, norteSum = 0, esteSum = 0, bigSum = 0;
            int surCount = 0, oesteCount = 0;
            for (int r = 0; r < 600; r++)
            {
                int v = r + 1;
                if (r % 4 == 0) norteSum += v;
                if (r % 4 == 1) { surSum += v; surCount++; }
                if (r % 4 == 2 && v > 300) esteSum += v;
                if (r % 4 == 3 && v > 100) oesteCount++;
                if (v > 500) bigSum += v;
            }
            CheckNum("SUMAR.SI con índice", surSum, s.GetCell(0, 3).Value);
            CheckNum("CONTAR.SI con índice", surCount, s.GetCell(1, 3).Value);
            CheckNum("SUMAR.SI sin distinguir mayúsculas", norteSum, s.GetCell(2, 3).Value);
            CheckNum("SUMAR.SI.CONJUNTO con índice", esteSum, s.GetCell(3, 3).Value);
            CheckNum("CONTAR.SI.CONJUNTO con índice", oesteCount, s.GetCell(4, 3).Value);
            CheckNum("SUMAR.SI con criterio de comparación", bigSum, s.GetCell(5, 3).Value);
        }

        /// <summary>
        /// FRAC.AÑO: la base 1 usa 366 solo si el 29 de febrero cae en el periodo
        /// (cuando cruza de año sin llegar a un año) y la base 0 aplica la regla
        /// del último día de febrero.
        /// </summary>
        private static void TestYearFracEdges()
        {
            Workbook wb = Book();
            CheckNum("FRAC.AÑO base 1: 29-feb dentro", 91.0 / 366.0,
                Calc(wb, "=FRAC.AÑO(DATE(2019;12;1);DATE(2020;3;1);1)"));
            CheckNum("FRAC.AÑO base 1: sin 29-feb", 122.0 / 365.0,
                Calc(wb, "=FRAC.AÑO(DATE(2019;9;1);DATE(2020;1;1);1)"));
            CheckNum("FRAC.AÑO base 0: inicio último día de febrero", 30.0 / 360.0,
                Calc(wb, "=FRAC.AÑO(DATE(2020;2;29);DATE(2020;3;31);0)"));
            CheckNum("DIAS360: inicio último día de febrero", 30,
                Calc(wb, "=DIAS360(DATE(2020;2;29);DATE(2020;3;31))"));
        }

        /// <summary>Al ordenar, 0,1+0,2 y 0,3 son el mismo valor y el orden es estable.</summary>
        private static void TestSortComparer()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            s.SetInput(0, 0, "=0.1+0.2"); s.SetTextLiteral(0, 1, "primero");
            s.SetNumber(1, 0, 0.3);       s.SetTextLiteral(1, 1, "segundo");
            s.SetNumber(2, 0, 0.1);       s.SetTextLiteral(2, 1, "tercero");
            wb.Recalculate();
            DataTools.SortMulti(s, 0, 0, 2, 1, new int[] { 0 }, new bool[] { true }, null);
            Check("ordenar: el menor primero", "tercero", s.GetCell(0, 1).Value.ToDisplayString());
            Check("ordenar: empate estable 1", "primero", s.GetCell(1, 1).Value.ToDisplayString());
            Check("ordenar: empate estable 2", "segundo", s.GetCell(2, 1).Value.ToDisplayString());
        }

        private static string Snapshot(Workbook wb)
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            foreach (Sheet sheet in wb.Sheets)
            {
                sb.Append(sheet.Name).Append('|');
                foreach (CellEntry entry in sheet.Cells.Entries)
                {
                    string text = entry.Cell.Value.ToDisplayString();
                    if (text.Length == 0) continue;
                    sb.Append(entry.Row).Append(',').Append(entry.Col).Append('=').Append(text).Append(';');
                }
            }
            return sb.ToString();
        }

        /// <summary>
        /// Hallazgo 3: LibreOffice termina las hojas con filas vacías
        /// repetidas; no deben agotar el presupuesto de celdas del lector.
        /// </summary>
        private static void TestOdsTrailingEmptyRows()
        {
            string dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "mini-ods-" + Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(dir);
                string path = Path.Combine(dir, "repetido.ods");
                string xml = "<?xml version=\"1.0\" encoding=\"UTF-8\"?>" +
                    "<office:document-content xmlns:office=\"urn:oasis:names:tc:opendocument:xmlns:office:1.0\"" +
                    " xmlns:table=\"urn:oasis:names:tc:opendocument:xmlns:table:1.0\"" +
                    " xmlns:text=\"urn:oasis:names:tc:opendocument:xmlns:text:1.0\" office:version=\"1.2\">" +
                    "<office:body><office:spreadsheet><table:table table:name=\"Hoja1\">" +
                    "<table:table-row><table:table-cell office:value-type=\"float\" office:value=\"42\">" +
                    "<text:p>42</text:p></table:table-cell></table:table-row>" +
                    "<table:table-row table:number-rows-repeated=\"1048576\">" +
                    "<table:table-cell table:number-columns-repeated=\"16384\"/></table:table-row>" +
                    "</table:table></office:spreadsheet></office:body></office:document-content>";
                using (System.IO.Compression.ZipArchive zip =
                    System.IO.Compression.ZipFile.Open(path, System.IO.Compression.ZipArchiveMode.Create))
                {
                    System.IO.Compression.ZipArchiveEntry entry = zip.CreateEntry("content.xml");
                    using (Stream stream = entry.Open())
                    {
                        byte[] bytes = System.Text.Encoding.UTF8.GetBytes(xml);
                        stream.Write(bytes, 0, bytes.Length);
                    }
                }
                Workbook loaded = OdsIO.Load(path);
                CheckNum("ods: filas vacías repetidas no agotan el tope", 42,
                    loaded.Sheets[0].GetCell(0, 0).Value);
            }
            catch (Exception ex)
            {
                _failed++;
                _failures.Add("ODS filas repetidas: " + ex.Message);
            }
            finally
            {
                try { Directory.Delete(dir, true); } catch (Exception caught) { Diagnostics.NoteOnce("limpieza de prueba", caught); }
            }
        }

        /// <summary>
        /// Funciones que faltaban según la auditoría: REEMPLAZAR, LIMPIAR,
        /// FACT y NUM.DE.SEMANA.ISO.
        /// </summary>
        private static void TestNewFunctions()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            Check("REEMPLAZAR en medio", "aXef", Calc(wb, "=REEMPLAZAR(\"abcdef\";2;3;\"X\")").ToDisplayString());
            Check("REEMPLAZAR al final", "abcx", Calc(wb, "=REEMPLAZAR(\"abc\";5;1;\"x\")").ToDisplayString());
            Check("REEMPLAZAR borrando", "adef", Calc(wb, "=REEMPLAZAR(\"abcdef\";2;2;\"\")").ToDisplayString());
            s.SetTextLiteral(10, 0, "a\tb\nc");
            Check("LIMPIAR", "abc", Calc(wb, "=LIMPIAR(A11)").ToDisplayString());
            CheckNum("FACT 5", 120, Calc(wb, "=FACT(5)"));
            CheckNum("FACT 0", 1, Calc(wb, "=FACT(0)"));
            CheckErr("FACT negativo", Errors.Num, Calc(wb, "=FACT(-1)"));
            CheckNum("semana ISO 2021-01-03", 53, Calc(wb, "=NUM.DE.SEMANA.ISO(FECHA(2021;1;3))"));
            CheckNum("semana ISO 2021-01-04", 1, Calc(wb, "=NUM.DE.SEMANA.ISO(FECHA(2021;1;4))"));
            CheckNum("semana ISO 2022-01-01", 52, Calc(wb, "=NUM.DE.SEMANA.ISO(FECHA(2022;1;1))"));
        }

        /// <summary>
        /// El CSV no debe corregir el calendario 1904 solo en las fórmulas: en
        /// memoria los seriales ya están en el calendario de 1900.
        /// </summary>
        private static void TestCsvDate1904()
        {
            Workbook wb = Book();
            wb.Date1904 = true;
            Sheet s = wb.Sheets[0];
            CellStyle date = new CellStyle();
            date.SetFormatValue(NumberFormatKind.Date);
            // En un libro de 1904 el serial 0 es el 1/1/1904 (no 1462).
            s.SetNumber(0, 0, 0);
            s.SetStyle(0, 0, date);
            s.SetInput(1, 0, "=A1+1");
            s.SetStyle(1, 0, date);
            wb.Recalculate();
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
                "mini-1904-" + Guid.NewGuid().ToString("N") + ".csv");
            try
            {
                FileIO.Save(wb, path);
                string[] lines = File.ReadAllLines(path);
                Check("csv 1904: fecha literal", "1904-01-01", lines.Length > 0 ? lines[0] : "");
                Check("csv 1904: fórmula de fecha", "1904-01-02", lines.Length > 1 ? lines[1] : "");
            }
            finally
            {
                try { if (File.Exists(path)) File.Delete(path); } catch (Exception caught) { Diagnostics.NoteOnce("limpieza de prueba", caught); }
            }
        }

        /// <summary>
        /// Calendario 1904: los seriales se guardan en el calendario del libro y
        /// solo se convierten al mostrar o interpretar fechas. Las fórmulas que
        /// operan con el serial (B*24, +1) deben dar lo mismo que en Excel.
        /// </summary>
        private static void TestDate1904()
        {
            Workbook wb = Book();
            wb.Date1904 = true;
            Sheet s = wb.Sheets[0];
            s.SetNumber(0, 0, 0);                    // 1904-01-01
            s.SetNumber(1, 0, 0.5);                  // 1904-01-01 12:00
            s.SetInput(0, 1, "=A1+1");
            s.SetInput(1, 1, "=A2*24");
            s.SetInput(2, 1, "=YEAR(A1)");
            s.SetInput(3, 1, "=MONTH(A1)");
            s.SetInput(4, 1, "=DATE(1904;1;1)");
            s.SetInput(5, 1, "=FRAC.AÑO(DATE(1904;1;1);DATE(1904;7;1);0)");
            wb.Recalculate();
            CheckNum("1904: +1 día", 1, s.GetCell(0, 1).Value);
            CheckNum("1904: serial por 24", 12, s.GetCell(1, 1).Value);
            CheckNum("1904: YEAR del serial 0", 1904, s.GetCell(2, 1).Value);
            CheckNum("1904: MONTH del serial 0", 1, s.GetCell(3, 1).Value);
            CheckNum("1904: DATE(1904;1;1) es 0", 0, s.GetCell(4, 1).Value);
            CheckNum("1904: FRAC.AÑO con fechas del libro", 0.5, s.GetCell(5, 1).Value);
        }

        /// <summary>
        /// La detección de encabezados no debe depender de que la segunda fila
        /// traiga números: en tablas solo de texto mandan el formato y la
        /// repetición de valores debajo.
        /// </summary>
        private static void TestHeaderDetection()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            s.SetTextLiteral(0, 0, "Producto"); s.SetTextLiteral(0, 1, "Ventas");
            s.SetTextLiteral(1, 0, "A"); s.SetNumber(1, 1, 10);
            s.SetTextLiteral(2, 0, "B"); s.SetNumber(2, 1, 20);
            Check("encabezados: texto y números", "True",
                DataTools.LooksLikeHeaders(s, 0, 0, 2, 1).ToString());

            Workbook wb2 = Book();
            Sheet s2 = wb2.Sheets[0];
            s2.SetTextLiteral(0, 0, "Nombre"); s2.SetTextLiteral(0, 1, "Ciudad");
            s2.SetTextLiteral(1, 0, "Ana"); s2.SetTextLiteral(1, 1, "Bogotá");
            s2.SetTextLiteral(2, 0, "Luis"); s2.SetTextLiteral(2, 1, "Cali");
            s2.SetTextLiteral(3, 0, "Ana"); s2.SetTextLiteral(3, 1, "Medellín");
            Check("encabezados: solo texto con repetición", "True",
                DataTools.LooksLikeHeaders(s2, 0, 0, 3, 1).ToString());

            Workbook wb3 = Book();
            Sheet s3 = wb3.Sheets[0];
            s3.SetTextLiteral(0, 0, "Ana"); s3.SetTextLiteral(0, 1, "Bogotá");
            s3.SetTextLiteral(1, 0, "Luis"); s3.SetTextLiteral(1, 1, "Cali");
            s3.SetTextLiteral(2, 0, "Eva"); s3.SetTextLiteral(2, 1, "Pasto");
            Check("encabezados: texto único sin formato", "False",
                DataTools.LooksLikeHeaders(s3, 0, 0, 2, 1).ToString());

            Workbook wb4 = Book();
            Sheet s4 = wb4.Sheets[0];
            CellStyle bold = new CellStyle(); bold.SetBold(true);
            s4.SetTextLiteral(0, 0, "Nombre"); s4.SetTextLiteral(0, 1, "Ciudad");
            s4.SetStyle(0, 0, bold); s4.SetStyle(0, 1, bold);
            s4.SetTextLiteral(1, 0, "Ana"); s4.SetTextLiteral(1, 1, "Bogotá");
            Check("encabezados: negrita manda", "True",
                DataTools.LooksLikeHeaders(s4, 0, 0, 1, 1).ToString());

            Workbook wb5 = Book();
            Sheet s5 = wb5.Sheets[0];
            s5.SetTextLiteral(0, 0, "Nombre");
            s5.SetTextLiteral(1, 0, "Ana"); s5.SetTextLiteral(1, 1, "Bogotá");
            Check("encabezados: hueco descarta", "False",
                DataTools.LooksLikeHeaders(s5, 0, 0, 1, 1).ToString());
        }

        /// <summary>
        /// Batería de referencia de las funciones financieras con los ejemplos
        /// publicados de Excel. Fija el comportamiento que regulan las constantes
        /// de FinanceTolerance.
        /// </summary>
        private static void TestFinanceReference()
        {
            Workbook wb = Book();
            CheckClose("VNA: ejemplo de Excel", 1188.44,
                Calc(wb, "=NPV(0.1;-10000;3000;4200;6800)"), 0.01);
            CheckClose("PAGO: ejemplo de Excel", -1037.03,
                Calc(wb, "=PMT(0.08/12;10;10000)"), 0.01);
            CheckClose("VF: ejemplo de Excel", 2581.40,
                Calc(wb, "=FV(0.06/12;10;-200;-500;1)"), 0.01);
            CheckClose("VA: ejemplo de Excel", -59777.15,
                Calc(wb, "=PV(0.08/12;240;500)"), 0.01);
            CheckClose("PAGO con tasa 0", -100,
                Calc(wb, "=PMT(0;10;1000)"), 1e-9);
            CheckClose("TIR: ejemplo de Excel", 0.08663,
                Calc(wb, "=IRR({-70000;12000;15000;18000;21000;26000})"), 1e-4);
            CheckClose("TIR: segundo flujo", 0.2488833,
                Calc(wb, "=IRR({-1000;300;400;500;600})"), 1e-6);
            CheckClose("TASA: ejemplo de Excel", 0.0077015,
                Calc(wb, "=RATE(48;-200;8000)"), 1e-6);

            // La TIR devuelta debe anular el VNA, y la TASA su ecuación.
            CellValue irr = Calc(wb, "=IRR({-70000;12000;15000;18000;21000;26000})");
            if (irr.Kind == ValueKind.Number)
            {
                double[] flows = { -70000, 12000, 15000, 18000, 21000, 26000 };
                double npv = 0;
                for (int i = 0; i < flows.Length; i++) npv += flows[i] / Math.Pow(1 + irr.Number, i);
                CheckClose("TIR: residuo del VNA", 0, CellValue.FromNumber(npv), 1e-6);
            }
            else
            {
                _failed++;
                _failures.Add("TIR: residuo del VNA -> no devolvió número");
            }

            CellValue rate = Calc(wb, "=RATE(48;-200;8000)");
            if (rate.Kind == ValueKind.Number)
            {
                double growth = Math.Pow(1 + rate.Number, 48);
                double equation = 8000 * growth + (-200) * (growth - 1) / rate.Number;
                CheckClose("TASA: residuo de la ecuación", 0, CellValue.FromNumber(equation), 1e-6);
            }
            else
            {
                _failed++;
                _failures.Add("TASA: residuo de la ecuación -> no devolvió número");
            }

            // Un préstamo que se devuelve justo (suma 0) da tasa 0.
            CellValue zero = Calc(wb, "=RATE(10;-100;1000)");
            CheckClose("TASA: préstamo sin interés", 0, zero, 1e-6);
        }

        /// <summary>
        /// Guardar y volver a cargar un CSV no debe cambiar el texto: la misma
        /// regla protege al exportar y desprotege al importar.
        /// </summary>
        private static void TestCsvRoundTrip()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            string[] values =
            {
                "=1+1", " =1+1", "\t=1+1", "+1", " -5", "@SUM(A1)",
                "normal", "con \"comillas\"", "texto ' suelto",
                "'=1+1", "''texto", "'texto", "'"
            };
            for (int i = 0; i < values.Length; i++) s.SetTextLiteral(i, 0, values[i]);
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
                "mini-rt-" + Guid.NewGuid().ToString("N") + ".csv");
            try
            {
                FileIO.Save(wb, path);
                Workbook back = FileIO.LoadCsv(path);
                Sheet b = back.Sheets[0];
                for (int i = 0; i < values.Length; i++)
                    Check("csv ida y vuelta " + (i + 1), values[i], b.GetCell(i, 0).Value.ToDisplayString());
            }
            finally
            {
                try { if (File.Exists(path)) File.Delete(path); } catch (Exception caught) { Diagnostics.NoteOnce("limpieza de prueba", caught); }
            }
        }

        /// <summary>
        /// Una parte sin sheetData (hoja de gráfico, de diálogo o de macros) no
        /// debe hacer que la estimación sea «desconocida»: cuenta 0 y el libro
        /// sigue estimándose por sus hojas de cálculo.
        /// </summary>
        private static void TestChartSheetEstimate()
        {
            Workbook wb = Book();
            wb.Sheets[0].SetNumber(0, 0, 1);
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
                "mini-chart-" + Guid.NewGuid().ToString("N") + ".xlsx");
            string charted = Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
                "mini-chart2-" + Guid.NewGuid().ToString("N") + ".xlsx");
            try
            {
                XlsxIO.Save(wb, path);
                using (ZipArchive input = ZipFile.OpenRead(path))
                using (ZipArchive output = ZipFile.Open(charted, ZipArchiveMode.Create))
                {
                    foreach (ZipArchiveEntry entry in input.Entries)
                    {
                        ZipArchiveEntry copy = output.CreateEntry(entry.FullName);
                        using (Stream source = entry.Open())
                        using (Stream target = copy.Open())
                        {
                            if (entry.FullName == "xl/worksheets/sheet1.xml")
                            {
                                byte[] replacement = Encoding.UTF8.GetBytes(
                                    "<?xml version=\"1.0\" encoding=\"UTF-8\"?>" +
                                    "<chartsheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\">" +
                                    "<sheetPr/></chartsheet>");
                                target.Write(replacement, 0, replacement.Length);
                            }
                            else source.CopyTo(target);
                        }
                    }
                }
                Check("estimación con hoja de gráfico", "0", XlsxIO.EstimateCells(charted).ToString());
            }
            finally
            {
                try { if (File.Exists(path)) File.Delete(path); } catch (Exception caught) { Diagnostics.NoteOnce("limpieza de prueba", caught); }
                try { if (File.Exists(charted)) File.Delete(charted); } catch (Exception caught) { Diagnostics.NoteOnce("limpieza de prueba", caught); }
            }
        }

        /// <summary>
        /// Un recálculo completo construye el grafo por tandas: el trabajo debe
        /// avanzar en varios pasos y dejar el mismo resultado que el completo.
        /// </summary>
        private static void TestFullGraphBuildJob()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            for (int r = 0; r < 60; r++) s.SetNumber(r, 0, r + 1);
            for (int r = 0; r < 60; r++) s.SetInput(r, 1, "=A" + (r + 1) + "*2+1");
            // Libro recién creado: ForceFullRecalc sigue activo, así que el
            // trabajo empieza por construir el grafo.
            FormulaEngine.CalculationJob job = FormulaEngine.BeginCalculation(wb);
            Check("grafo por tandas: trabajo creado", "True", (job != null).ToString());
            int steps = 0;
            bool done = false;
            while (!done && steps++ < 2000) done = job.Step(3);
            Check("grafo por tandas: termina", "True", done.ToString());
            Check("grafo por tandas: varias tandas", "True", (steps > 1).ToString());
            if (done) job.Complete();
            Workbook copy = wb.Clone();
            copy.Recalculate();
            Check("grafo por tandas == recálculo completo", Snapshot(copy), Snapshot(wb));
        }

        /// <summary>
        /// El lector por filas respeta comillas, saltos de línea dentro de un
        /// campo y el separador, sin cargar el archivo entero en memoria.
        /// </summary>
        private static void TestCsvMultiline()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            string[] values = { "linea1\nlinea2", "con \"comillas\" y ; separador", "simple" };
            for (int i = 0; i < values.Length; i++) s.SetTextLiteral(i, 0, values[i]);
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
                "mini-ml-" + Guid.NewGuid().ToString("N") + ".csv");
            try
            {
                FileIO.Save(wb, path);
                Workbook back = FileIO.LoadCsv(path);
                Sheet b = back.Sheets[0];
                for (int i = 0; i < values.Length; i++)
                    Check("csv multilínea " + (i + 1), values[i], b.GetCell(i, 0).Value.ToDisplayString());
            }
            finally
            {
                try { if (File.Exists(path)) File.Delete(path); } catch (Exception caught) { Diagnostics.NoteOnce("limpieza de prueba", caught); }
            }
        }

        /// <summary>
        /// Una cadena de miles de operaciones no debe desbordar la pila al
        /// evaluar: se rechaza como formula no calculable, sin colgar el libro.
        /// </summary>
        private static void TestDeepFormulaGuard()
        {
            StringBuilder large = new StringBuilder("=1");
            for (int i = 0; i < 4000; i++) large.Append("+1");
            Workbook wb = Book();
            wb.Sheets[0].SetInput(0, 0, large.ToString());
            wb.Recalculate();
            Check("formula de 4000 sumandos", "4001", wb.Sheets[0].GetCell(0, 0).Value.ToDisplayString());

            StringBuilder normal = new StringBuilder("=1");
            for (int i = 0; i < 300; i++) normal.Append("+1");
            wb.Sheets[0].SetInput(1, 0, normal.ToString());
            wb.Recalculate();
            Check("formula larga normal: calcula", "301",
                wb.Sheets[0].GetCell(1, 0).Value.ToDisplayString());
        }
        /// <summary>
        /// Excel cuenta un 29-feb-1900 inexistente: los seriales 1..59 van un dia
        /// por delante de FromOADate y el 60 es ese dia falso.
        /// </summary>
        private static void TestDate1900Serials()
        {
            Check("serial 0", "00/01/1900", NumberFormatter.FormatDate(0, false, 0));
            Check("serial 1", "01/01/1900", NumberFormatter.FormatDate(1, false, 0));
            Check("serial 59", "28/02/1900", NumberFormatter.FormatDate(59, false, 0));
            Check("serial 60", "29/02/1900", NumberFormatter.FormatDate(60, false, 0));
            Check("serial 61", "01/03/1900", NumberFormatter.FormatDate(61, false, 0));
            Check("serial negativo", "####", NumberFormatter.FormatDate(-1, false, 0));
        }
        /// <summary>El registro de fallos silenciosos guarda contexto y mensaje.</summary>
        /// <summary>Una concatenacion mayor que el limite se recorta a 32.767, como Excel.</summary>
        private static void TestConcatLimit()
        {
            Workbook wb = Book();
            wb.Sheets[0].SetInput(0, 0, "=CONCATENATE(REPT(" + (char)34 + "x" + (char)34 + ",30000),REPT(" + (char)34 + "y" + (char)34 + ",30000))");
            wb.Recalculate();
            CellValue v = wb.Sheets[0].GetCell(0, 0).Value;
            Check("concat: es texto", "Text", v.Kind.ToString());
            Check("concat: recortado", "32767", v.Kind == ValueKind.Text ? v.Text.Length.ToString() : "-1");
        }

        /// <summary>Excel no representa denormales: el minimo positivo normal es 2,2251E-308.</summary>
        private static void TestDenormals()
        {
            Workbook wb = Book();
            wb.Sheets[0].SetInput(0, 0, "4.94E-324");
            wb.Sheets[0].SetInput(1, 0, "1E-300");
            wb.Recalculate();
            Check("denormal: queda 0", "0", wb.Sheets[0].GetCell(0, 0).Value.ToDisplayString());
            Check("normal pequeno: se conserva", "1E-300", wb.Sheets[0].GetCell(1, 0).Value.ToDisplayString());
        }

        /// <summary>Excel evalua ^ de izquierda a derecha: 2^3^2 = 64.</summary>
        private static void TestPowerAssoc()
        {
            Workbook wb = Book();
            wb.Sheets[0].SetInput(0, 0, "=2^3^2");
            wb.Sheets[0].SetInput(1, 0, "=2^-2^2");
            wb.Sheets[0].SetInput(2, 0, "=-2^2");
            wb.Recalculate();
            Check("2^3^2", "64", wb.Sheets[0].GetCell(0, 0).Value.ToDisplayString());
            Check("2^-2^2", "0,0625", wb.Sheets[0].GetCell(1, 0).Value.ToDisplayString());
            Check("-2^2", "4", wb.Sheets[0].GetCell(2, 0).Value.ToDisplayString());
        }

        /// <summary>
        /// LEN con caracteres extremos, verificado contra Excel: los saltos de
        /// linea cuentan, cada emoji son dos unidades UTF-16 y un error se
        /// propaga.
        /// </summary>
        private static void TestTextLengths()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            s.SetInput(0, 0, "=LEN(REPT(CHAR(10);1000)&\"fin\")");
            string cara = "\U0001F600\U0001F389\U0001F680";
            string familia = "\U0001F468\u200D\U0001F469\u200D\U0001F467\u200D\U0001F466";
            s.SetInput(1, 0, "=LEN(\"" + cara + familia + "\")");
            s.SetError(2, 0, "#REF!");
            s.SetInput(3, 0, "=LEN(A3)");
            wb.Recalculate();
            Check("LEN con saltos de linea", "1003", s.GetCell(0, 0).Value.ToDisplayString());
            Check("LEN con emoji", "17", s.GetCell(1, 0).Value.ToDisplayString());
            Check("LEN de un error", Errors.Ref, s.GetCell(3, 0).Value.ToDisplayString());
        }

        /// <summary>
        /// Abre los archivos corruptos de tests\fixtures\corruptos: los no
        /// recuperables deben rechazarse con mensaje y el resto abrirse sin
        /// colgarse, avisando cuando se omiten celdas.
        /// </summary>
        private static void TestCorruptFiles()
        {
            string dir = FindCorruptFixtures();
            if (dir == null)
            {
                Check("archivos corruptos: carpeta de ejemplos", "si", "no");
                return;
            }
            string[] rechazar = { "00_", "01_", "02_", "03_", "04_", "05_", "15_", "16_", "17_", "20_", "21_", "23_" };
            foreach (string file in Directory.GetFiles(dir))
            {
                string name = Path.GetFileName(file);
                if (name.StartsWith("LEEME", StringComparison.OrdinalIgnoreCase)) continue;
                bool debeFallar = false;
                foreach (string prefix in rechazar)
                    if (name.StartsWith(prefix, StringComparison.Ordinal)) { debeFallar = true; break; }
                System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();
                Workbook wb = null;
                Exception fallo = null;
                try { wb = FileIO.Open(file); }
                catch (Exception ex) { fallo = ex; }
                sw.Stop();
                Check("corrupto " + name + ": responde rapido", "si", sw.ElapsedMilliseconds < 15000 ? "si" : "no");
                if (debeFallar)
                {
                    Check("corrupto " + name + ": se rechaza", "si", fallo != null ? "si" : "no");
                    Check("corrupto " + name + ": mensaje claro", "si",
                        (fallo != null && fallo.Message != null && fallo.Message.Length > 10) ? "si" : "no");
                }
                else
                {
                    Check("corrupto " + name + ": abre", "si", wb != null ? "si" : "no");
                    if (wb != null)
                    {
                        Check("corrupto " + name + ": tiene hoja", "si", wb.Sheets.Count > 0 ? "si" : "no");
                        if (name.StartsWith("07_", StringComparison.Ordinal) || name.StartsWith("22_", StringComparison.Ordinal))
                            Check("corrupto " + name + ": avisa de celdas omitidas", "si", wb.LoadWarnings.Count > 0 ? "si" : "no");
                        if (name.StartsWith("11_", StringComparison.Ordinal))
                        {
                            long cells = 0;
                            foreach (Sheet sh in wb.Sheets) cells += sh.Cells.Count;
                            Check("corrupto " + name + ": no infla celdas", "si", cells <= 20 ? "si" : "no");
                        }
                    }
                }
            }
            Check("zip slip: nada fuera de la carpeta", "si",
                File.Exists(Path.Combine(Path.GetTempPath(), "PRUEBA_ZIP_SLIP.txt")) ? "no" : "si");
        }

        private static string FindCorruptFixtures()
        {
            string dir = AppDomain.CurrentDomain.BaseDirectory;
            for (int i = 0; i < 8 && !string.IsNullOrEmpty(dir); i++)
            {
                string a = Path.Combine(dir, "tests", "fixtures", "corruptos");
                if (Directory.Exists(a)) return a;
                string b = Path.Combine(dir, "fixtures", "corruptos");
                if (Directory.Exists(b)) return b;
                dir = Path.GetDirectoryName(dir);
            }
            return null;
        }

        private static void CheckNear(string name, double expected, double actual, double tolerance)
        {
            bool ok = !double.IsNaN(actual) && Math.Abs(actual - expected) <= tolerance;
            Check(name, "si", ok ? "si" : "no");
        }

        /// <summary>Funciones financieras contra los ejemplos de la documentacion de Excel.</summary>
        private static void TestFinance()
        {
            string[] formulas = {
                "=PAGOINT(0.1;1;10;1000)",
                "=PAGOPRIN(0.1;1;10;1000)",
                "=NPER(0.05;-100;1000)",
                "=PAGOINT.ACUM(0.09/12;360;125000;13;24;0)",
                "=PAGOPRIN.ACUM(0.09/12;360;125000;13;24;0)",
                "=SLN(10000;1000;9)",
                "=SYD(10000;1000;9;1)",
                "=DB(1000000;100000;6;1;7)",
                "=DDB(2400;300;10;1)",
                "=TASA.EFECTIVA(0.0525;4)",
                "=TASA.NOMINAL(0.053543;4)",
                "=MONEDA.DEC(1.02;16)",
                "=MONEDA.FRAC(1.125;16)",
                "=LETRA.PRECIO(DATE(2008;3;31);DATE(2008;6;1);0.09)",
                "=TASA.DESC(DATE(2007;1;25);DATE(2007;6;15);97.975;100;1)",
                "=TASA.INT(DATE(2008;2;15);DATE(2008;5;15);1000000;1014420;2)",
                "=RECIBIDO(DATE(2008;2;15);DATE(2008;5;15);1000000;0.0575;2)"
            };
            double[] expected = {
                -100, -62.7453948825, 14.2066990829, -11135.2321307508, -934.1071234209,
                1000, 1800, 186083.333333333, 480, 0.0535426674, 0.0525003199,
                1.125, 1.02, 98.45, 0.0524202128, 0.05768, 1014584.6544071
            };
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            for (int i = 0; i < formulas.Length; i++) s.SetInput(i, 0, formulas[i]);
            wb.Recalculate();
            for (int i = 0; i < formulas.Length; i++)
            {
                CellValue v = s.GetCell(i, 0).Value;
                double actual = v.Kind == ValueKind.Number ? v.Number : double.NaN;
                CheckNear("financiera " + (i + 1), expected[i], actual, Math.Abs(expected[i]) * 1e-6 + 1e-9);
            }
        }

        /// <summary>Estadisticas contra valores conocidos de Excel.</summary>
        private static void TestStats()
        {
            string[] formulas = {
                "=DISTR.NORM.ESTAND(1;VERDADERO)", "=INV.NORM.ESTAND(0.975)", "=DISTR.T(1;10;VERDADERO)",
                "=INV.T.2C(0.05;10)", "=DISTR.CHICUAD(2;3;VERDADERO)", "=INV.CHICUAD.CD(0.05;10)",
                "=INV.F.CD(0.05;5;10)", "=DISTR.BETA(0.5;2;3;VERDADERO)", "=INV.BETA(0.6875;2;3)",
                "=GAMMA(5)", "=GAMMA.LN(4)", "=DISTR.EXP(1;2;VERDADERO)", "=DISTR.POISSON(2;3;FALSO)",
                "=DISTR.BINOM(6;10;0.5;FALSO)", "=INV.BINOM(10;0.5;0.75)", "=DISTR.WEIBULL(105;20;100;VERDADERO)",
                "=INTERVALO.CONFIANZA(0.05;2.5;50)", "=INTERVALO.CONFIANZA.T(0.05;1;50)",
                "=MEDIA.GEOM(F1:F7)", "=MEDIA.ARMO(F1:F7)",
                "=PRUEBA.T(A1:A9;B1:B9;2;1)"
            };
            double[] expected = {
                0.8413447461, 1.9599639845, 0.8295534338, 2.228138852, 0.4275932955, 18.3070380533,
                3.3258345304, 0.6875, 0.5, 24, 1.7917594692, 0.8646647168, 0.2240418077,
                0.205078125, 6, 0.9295813901, 0.6929519122, 0.2841968555,
                5.4769869697, 5.0283759621, 0.1960157849
            };
            double[] d1 = { 3, 4, 5, 8, 9, 1, 2, 4, 5 };
            double[] d2 = { 6, 19, 3, 2, 14, 4, 5, 17, 1 };
            double[] g = { 4, 5, 8, 7, 11, 4, 3 };
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            for (int i = 0; i < d1.Length; i++) { s.SetNumber(i, 0, d1[i]); s.SetNumber(i, 1, d2[i]); }
            for (int i = 0; i < g.Length; i++) s.SetNumber(i, 5, g[i]);
            for (int i = 0; i < formulas.Length; i++) s.SetInput(i, 7, formulas[i]);
            wb.Recalculate();
            for (int i = 0; i < formulas.Length; i++)
            {
                CellValue v = s.GetCell(i, 7).Value;
                double actual = v.Kind == ValueKind.Number ? v.Number : double.NaN;
                CheckNear("estadistica " + (i + 1), expected[i], actual, Math.Abs(expected[i]) * 1e-6 + 1e-9);
            }
        }

        /// <summary>Matrices dinamicas y LAMBDA.</summary>
        private static void TestDynamic()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            s.SetNumber(0, 0, 1); s.SetNumber(0, 1, 2);
            s.SetNumber(1, 0, 3); s.SetNumber(1, 1, 4);
            string[] formulas = {
                "=SUM(SEQUENCE(3))", "=SUM(TOROW(A1:B2))", "=SUM(TOCOL(A1:B2))",
                "=COUNT(EXPAND(A1:B2;3;3))", "=SUM(CHOOSECOLS(A1:B2;2))", "=SUM(CHOOSEROWS(A1:B2;2))",
                "=SUM(MAP(A1:B2;LAMBDA(x;x*2)))", "=REDUCE(0;A1:B2;LAMBDA(a;x;a+x))",
                "=SUM(SCAN(0;A1:B2;LAMBDA(a;x;a+x)))", "=SUM(MAKEARRAY(2;3;LAMBDA(r;c;r*c)))",
                "=COUNT(RANDARRAY(4;5))", "=SUM(MAP(A1:B2;A1:B2;LAMBDA(x;y;x*y)))"
            };
            double[] expected = { 6, 10, 10, 4, 6, 7, 20, 10, 20, 18, 20, 30 };
            for (int i = 0; i < formulas.Length; i++) s.SetInput(i, 3, formulas[i]);
            wb.Recalculate();
            for (int i = 0; i < formulas.Length; i++)
            {
                CellValue v = s.GetCell(i, 3).Value;
                double actual = v.Kind == ValueKind.Number ? v.Number : double.NaN;
                CheckNear("dinamica " + (i + 1), expected[i], actual, 1e-9);
            }
        }

        /// <summary>Funciones que cerraban huecos de oficina.</summary>
        private static void TestExtra()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            s.SetNumber(0, 0, 2); s.SetNumber(1, 0, 3); s.SetNumber(2, 0, 4);
            string[] nums = {
                "=PRODUCTO(A1:A3)", "=M.C.D(24;36)", "=M.C.M(4;6)", "=COCIENTE(7;2)",
                "=PERMUTACIONES(5;2)", "=TIPO(1/0)", "=N(VERDADERO)", "=TIPO.DE.ERROR(1/0)",
                "=VALOR.NUMERO(" + (char)34 + "1.234,56" + (char)34 + ";" + (char)34 + "," + (char)34 + ";" + (char)34 + "." + (char)34 + ")",
            };
            double[] expected = { 24, 12, 12, 3, 20, 16, 1, 2, 1234.56 };
            for (int i = 0; i < nums.Length; i++) s.SetInput(i, 3, nums[i]);
            s.SetInput(20, 3, "=ESLOGICO(VERDADERO)");
            s.SetInput(21, 3, "=ESREF(A1)");
            s.SetInput(22, 3, "=DIRECCION(1;1)");
            s.SetInput(23, 3, "=INDICE(DIVIDIRTEXTO(" + (char)34 + "a,b,c" + (char)34 + ";" + (char)34 + "," + (char)34 + ");1;3)");
            wb.Recalculate();
            for (int i = 0; i < nums.Length; i++)
            {
                CellValue v = s.GetCell(i, 3).Value;
                double actual = v.Kind == ValueKind.Number ? v.Number : double.NaN;
                CheckNear("extra " + (i + 1), expected[i], actual, 1e-9);
            }
            Check("ESLOGICO", "VERDADERO", s.GetCell(20, 3).Value.ToDisplayString());
            Check("ESREF", "VERDADERO", s.GetCell(21, 3).Value.ToDisplayString());
            Check("DIRECCION", "$A$1", s.GetCell(22, 3).Value.ToDisplayString());
            Check("DIVIDIRTEXTO", "c", s.GetCell(23, 3).Value.ToDisplayString());
        }

        /// <summary>Tabla dinamica: cache, refresco y totales.</summary>
        private static void TestPivot()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            s.SetTextLiteral(0, 0, "Zona"); s.SetTextLiteral(0, 1, "Ventas");
            s.SetTextLiteral(1, 0, "Norte"); s.SetNumber(1, 1, 10);
            s.SetTextLiteral(2, 0, "Norte"); s.SetNumber(2, 1, 20);
            s.SetTextLiteral(3, 0, "Sur"); s.SetNumber(3, 1, 5);
            PivotCache cache = new PivotCache();
            cache.FieldNames.Add("Zona"); cache.FieldNames.Add("Ventas");
            for (int r = 1; r <= 3; r++)
            {
                List<CellValue> rec = new List<CellValue>();
                rec.Add(s.GetCell(r, 0).Value);
                rec.Add(s.GetCell(r, 1).Value);
                cache.Rows.Add(rec);
            }
            PivotRange pivot = new PivotRange();
            pivot.Row1 = 6; pivot.Col1 = 0; pivot.Row2 = 12; pivot.Col2 = 3;
            pivot.Cache = cache;
            pivot.RowFields.Add(0);
            pivot.ColField = -1;
            pivot.DataFields.Add(1);
            pivot.DataNames.Add("Ventas");
            pivot.FirstDataCol = 1;
            s.PivotRanges.Add(pivot);
            Check("pivote: refresca", "si", PivotEngine.Refresh(s, pivot) ? "si" : "no");
            Check("pivote: fila 1", "Norte", s.GetCell(7, 0).Value.ToDisplayString());
            Check("pivote: suma Norte", "30", s.GetCell(7, 1).Value.ToDisplayString());
            Check("pivote: suma Sur", "5", s.GetCell(8, 1).Value.ToDisplayString());
            Check("pivote: total", "35", s.GetCell(9, 1).Value.ToDisplayString());
        }

        private static void TestPivotAggregates()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            s.SetTextLiteral(0, 0, "Zona"); s.SetTextLiteral(0, 1, "Ventas");
            s.SetTextLiteral(1, 0, "Norte"); s.SetNumber(1, 1, 10);
            s.SetTextLiteral(2, 0, "Norte"); s.SetNumber(2, 1, 20);
            s.SetTextLiteral(3, 0, "Sur"); s.SetNumber(3, 1, 5);
            PivotCache cache = new PivotCache();
            cache.FieldNames.Add("Zona"); cache.FieldNames.Add("Ventas");
            for (int r = 1; r <= 3; r++)
            {
                List<CellValue> rec = new List<CellValue>();
                rec.Add(s.GetCell(r, 0).Value); rec.Add(s.GetCell(r, 1).Value); cache.Rows.Add(rec);
            }
            PivotRange pivot = new PivotRange();
            pivot.Row1 = 6; pivot.Col1 = 0; pivot.Row2 = 12; pivot.Col2 = 3;
            pivot.Cache = cache; pivot.RowFields.Add(0); pivot.ColField = -1;
            pivot.DataFields.Add(1); pivot.DataNames.Add("Ventas"); pivot.FirstDataCol = 1;
            s.PivotRanges.Add(pivot);
            int[] kinds = { 1, 2, 3, 4 };
            string[] names = { "cuenta", "promedio", "minimo", "maximo" };
            string[] wants = { "2", "15", "10", "20" };
            for (int i = 0; i < kinds.Length; i++)
            {
                pivot.DataAggregates.Clear(); pivot.DataAggregates.Add(kinds[i]);
                Check("pivote agregado " + names[i] + ": refresca", "si", PivotEngine.Refresh(s, pivot) ? "si" : "no");
                Check("pivote agregado " + names[i], wants[i], CellText(s, 7, 1));
            }
        }

        /// <summary>Lista de validacion resuelta desde un rango de origen.</summary>
        private static void TestValidation()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            s.SetTextLiteral(0, 0, "Uno"); s.SetTextLiteral(1, 0, "Dos"); s.SetTextLiteral(2, 0, "Tres");
            DataValidationRule rule = new DataValidationRule();
            rule.SourceRange = "A1:A3";
            List<string> items = rule.ResolveItems(s);
            Check("validacion: 3 items", "3", items.Count.ToString());
            Check("validacion: segundo", "Dos", items.Count > 1 ? items[1] : "-");
            rule.SourceRange = "$A$2:$A$3";
            Check("validacion: rango absoluto", "2", rule.ResolveItems(s).Count.ToString());
            rule.Items.Add("Fijo");
            Check("validacion: items manuales ganan", "1", rule.ResolveItems(s).Count.ToString());
        }

        private static string CellText(Sheet sheet, int row, int col)
        {
            Cell cell = sheet.GetCell(row, col);
            return cell == null ? "" : cell.Value.ToDisplayString();
        }

        /// <summary>Pivote con campo de columna: totales y refresco estable.</summary>
        private static void TestPivotColumns()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            s.SetTextLiteral(0, 0, "Suma de Ventas"); s.SetTextLiteral(0, 1, "Mes");
            s.SetTextLiteral(1, 0, "Zona"); s.SetTextLiteral(1, 1, "Ene");
            s.SetTextLiteral(1, 2, "Feb"); s.SetTextLiteral(1, 3, "Mar");
            s.SetTextLiteral(1, 4, "Total general");
            PivotCache cache = new PivotCache();
            cache.FieldNames.Add("Zona"); cache.FieldNames.Add("Mes"); cache.FieldNames.Add("Ventas");
            string[,] data = { { "Este", "Ene", "10" }, { "Este", "Feb", "20" }, { "Este", "Mar", "15" }, { "Sur", "Ene", "5" } };
            for (int i = 0; i < 4; i++)
            {
                List<CellValue> rec = new List<CellValue>();
                rec.Add(CellValue.FromText(data[i, 0]));
                rec.Add(CellValue.FromText(data[i, 1]));
                rec.Add(CellValue.FromNumber(double.Parse(data[i, 2], CultureInfo.InvariantCulture)));
                cache.Rows.Add(rec);
            }
            PivotRange p = new PivotRange();
            p.Row1 = 0; p.Col1 = 0; p.Row2 = 6; p.Col2 = 4;
            p.Cache = cache;
            p.RowFields.Add(0);
            p.ColField = 1;
            p.DataFields.Add(2);
            p.DataNames.Add("Ventas");
            p.FirstDataCol = 1;
            s.PivotRanges.Add(p);
            Check("pivote cols: refresca", "si", PivotEngine.Refresh(s, p) ? "si" : "no");
            Check("pivote cols: total de fila", "45", CellText(s, 2, 4));
            Check("pivote cols: total de columna", "15", CellText(s, 4, 1));
            Check("pivote cols: gran total", "50", CellText(s, 4, 4));
            PivotEngine.Refresh(s, p);
            Check("pivote cols: estable", "50", CellText(s, 4, 4));
            Check("pivote cols: cabecera intacta", "Zona", CellText(s, 1, 0));
        }

        private static void TestPivotNativeWrite()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            s.SetTextLiteral(0, 0, "Zona"); s.SetTextLiteral(0, 1, "Ventas");
            s.SetTextLiteral(1, 0, "Norte"); s.SetNumber(1, 1, 10);
            s.SetTextLiteral(2, 0, "Norte"); s.SetNumber(2, 1, 20);
            s.SetTextLiteral(3, 0, "Sur"); s.SetNumber(3, 1, 5);
            PivotCache cache = new PivotCache();
            cache.FieldNames.Add("Zona"); cache.FieldNames.Add("Ventas");
            cache.SourceSheet = s.Name; cache.SourceRef = "A1:B4";
            for (int r = 1; r <= 3; r++)
            {
                List<CellValue> rec = new List<CellValue>();
                rec.Add(s.GetCell(r, 0).Value); rec.Add(s.GetCell(r, 1).Value); cache.Rows.Add(rec);
            }
            PivotRange p = new PivotRange();
            p.Row1 = 6; p.Col1 = 0; p.Row2 = 9; p.Col2 = 2;
            p.Cache = cache; p.RowFields.Add(0); p.ColField = -1;
            p.DataFields.Add(1); p.DataNames.Add("Ventas"); p.FirstDataCol = 1;
            p.StyleName = "PivotStyleMedium9"; p.ShowRowStripes = true;
            s.PivotRanges.Add(p);
            PivotEngine.Refresh(s, p);
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "pivot-native-" + Guid.NewGuid().ToString("N") + ".xlsx");
            try
            {
                XlsxIO.Save(wb, path);
                using (System.IO.Compression.ZipArchive zip = System.IO.Compression.ZipFile.OpenRead(path))
                {
                    Check("pivote nativo: tabla", "si", zip.GetEntry("xl/pivotTables/pivotTable1.xml") != null ? "si" : "no");
                    Check("pivote nativo: cache", "si", zip.GetEntry("xl/pivotCache/pivotCacheDefinition1.xml") != null ? "si" : "no");
                    Check("pivote nativo: registros", "si", zip.GetEntry("xl/pivotCache/pivotCacheRecords1.xml") != null ? "si" : "no");
                    using (StreamReader styleReader = new StreamReader(zip.GetEntry("xl/pivotTables/pivotTable1.xml").Open()))
                    {
                        string styleXml = styleReader.ReadToEnd();
                        Check("pivote nativo: estilo", "si", styleXml.Contains("PivotStyleMedium9") && styleXml.Contains("showRowStripes") ? "si" : "no");
                    }
                }
                Workbook reopened = FileIO.Open(path);
                Check("pivote nativo: relee", "si", reopened.Sheets[0].PivotRanges.Count > 0 ? "si" : "no");
            }
            finally { try { if (File.Exists(path)) File.Delete(path); } catch (Exception caught) { Diagnostics.NoteOnce("error tolerado", caught); } }
        }

        private static void TestPivotNativeMultipleData()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            s.SetTextLiteral(0, 0, "Zona"); s.SetTextLiteral(0, 1, "Ventas"); s.SetTextLiteral(0, 2, "Costos");
            s.SetTextLiteral(1, 0, "Norte"); s.SetNumber(1, 1, 10); s.SetNumber(1, 2, 4);
            s.SetTextLiteral(2, 0, "Norte"); s.SetNumber(2, 1, 20); s.SetNumber(2, 2, 8);
            s.SetTextLiteral(3, 0, "Sur"); s.SetNumber(3, 1, 5); s.SetNumber(3, 2, 2);
            PivotCache cache = new PivotCache();
            cache.FieldNames.Add("Zona"); cache.FieldNames.Add("Ventas"); cache.FieldNames.Add("Costos");
            cache.SourceSheet = s.Name; cache.SourceRef = "A1:C4";
            for (int r = 1; r <= 3; r++)
            {
                List<CellValue> rec = new List<CellValue>();
                for (int j = 0; j < 3; j++) rec.Add(s.GetCell(r, j).Value);
                cache.Rows.Add(rec);
            }
            PivotRange p = new PivotRange();
            p.Row1 = 6; p.Col1 = 0; p.Row2 = 9; p.Col2 = 3; p.Cache = cache;
            p.RowFields.Add(0); p.ColField = -1;
            p.DataFields.Add(1); p.DataFields.Add(2);
            p.DataNames.Add("Ventas"); p.DataNames.Add("Costos"); p.FirstDataCol = 1;
            s.PivotRanges.Add(p); PivotEngine.Refresh(s, p);
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "pivot-multi-" + Guid.NewGuid().ToString("N") + ".xlsx");
            try
            {
                XlsxIO.Save(wb, path);
                using (System.IO.Compression.ZipArchive zip = System.IO.Compression.ZipFile.OpenRead(path))
                using (System.IO.StreamReader reader = new System.IO.StreamReader(zip.GetEntry("xl/pivotTables/pivotTable1.xml").Open()))
                {
                    string xml = reader.ReadToEnd();
                    int count = 0; int at = 0;
                    while ((at = xml.IndexOf("<dataField ", at, StringComparison.Ordinal)) >= 0) { count++; at++; }
                    Check("pivote nativo multi: 2 campos", "2", count.ToString());
                    Check("pivote nativo multi: columna sintetica", "si", xml.IndexOf(@"x=""-2""", StringComparison.Ordinal) >= 0 ? "si" : "no");
                }
                Workbook reopened = FileIO.Open(path);
                Check("pivote nativo multi: relee", "si", reopened.Sheets[0].PivotRanges.Count > 0 ? "si" : "no");
            }
            finally { try { if (File.Exists(path)) File.Delete(path); } catch (Exception caught) { Diagnostics.NoteOnce("error tolerado", caught); } }
        }

        private static void TestPivotNativeWriteColumn()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            s.SetTextLiteral(0, 0, "Zona"); s.SetTextLiteral(0, 1, "Mes"); s.SetTextLiteral(0, 2, "Ventas");
            string[,] data = { { "Este", "Ene", "10" }, { "Este", "Feb", "20" }, { "Sur", "Ene", "5" } };
            for (int i = 0; i < 3; i++)
            {
                s.SetTextLiteral(i + 1, 0, data[i, 0]); s.SetTextLiteral(i + 1, 1, data[i, 1]);
                s.SetNumber(i + 1, 2, double.Parse(data[i, 2], CultureInfo.InvariantCulture));
            }
            PivotCache cache = new PivotCache();
            cache.FieldNames.Add("Zona"); cache.FieldNames.Add("Mes"); cache.FieldNames.Add("Ventas");
            cache.SourceSheet = s.Name; cache.SourceRef = "A1:C4";
            for (int r = 1; r <= 3; r++)
            {
                List<CellValue> rec = new List<CellValue>();
                for (int j = 0; j < 3; j++) rec.Add(s.GetCell(r, j).Value);
                cache.Rows.Add(rec);
            }
            PivotRange p = new PivotRange();
            p.Row1 = 5; p.Col1 = 0; p.Row2 = 9; p.Col2 = 4; p.Cache = cache;
            p.RowFields.Add(0); p.ColField = 1; p.DataFields.Add(2); p.DataNames.Add("Ventas"); p.FirstDataCol = 1;
            s.PivotRanges.Add(p); PivotEngine.Refresh(s, p);
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "pivot-col-" + Guid.NewGuid().ToString("N") + ".xlsx");
            try
            {
                XlsxIO.Save(wb, path);
                using (System.IO.Compression.ZipArchive zip = System.IO.Compression.ZipFile.OpenRead(path))
                using (System.IO.StreamReader reader = new System.IO.StreamReader(zip.GetEntry("xl/pivotTables/pivotTable1.xml").Open()))
                {
                    string xml = reader.ReadToEnd();
                    Check("pivote nativo col: axisCol", "si", xml.IndexOf("axisCol", StringComparison.Ordinal) >= 0 ? "si" : "no");
                    Check("pivote nativo col: colFields", "si", xml.IndexOf("colFields", StringComparison.Ordinal) >= 0 ? "si" : "no");
                }
                Workbook reopened = FileIO.Open(path);
                Check("pivote nativo col: relee", "si", reopened.Sheets[0].PivotRanges.Count > 0 ? "si" : "no");
            }
            finally { try { if (File.Exists(path)) File.Delete(path); } catch (Exception caught) { Diagnostics.NoteOnce("error tolerado", caught); } }
        }

        private static void TestPivotColumnAggregates()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            s.SetTextLiteral(0, 0, "Suma de Ventas"); s.SetTextLiteral(0, 1, "Mes");
            s.SetTextLiteral(1, 0, "Zona"); s.SetTextLiteral(1, 1, "Ene");
            s.SetTextLiteral(1, 2, "Feb"); s.SetTextLiteral(1, 3, "Mar");
            s.SetTextLiteral(1, 4, "Total general");
            PivotCache cache = new PivotCache();
            cache.FieldNames.Add("Zona"); cache.FieldNames.Add("Mes"); cache.FieldNames.Add("Ventas");
            string[,] data = { { "Este", "Ene", "10" }, { "Este", "Feb", "20" }, { "Este", "Mar", "15" }, { "Sur", "Ene", "5" } };
            for (int i = 0; i < 4; i++)
            {
                List<CellValue> rec = new List<CellValue>();
                rec.Add(CellValue.FromText(data[i, 0])); rec.Add(CellValue.FromText(data[i, 1]));
                rec.Add(CellValue.FromNumber(double.Parse(data[i, 2], CultureInfo.InvariantCulture)));
                cache.Rows.Add(rec);
            }
            PivotRange p = new PivotRange();
            p.Row1 = 0; p.Col1 = 0; p.Row2 = 6; p.Col2 = 4; p.Cache = cache;
            p.RowFields.Add(0); p.ColField = 1; p.DataFields.Add(2); p.DataNames.Add("Ventas"); p.FirstDataCol = 1;
            s.PivotRanges.Add(p);
            p.DataAggregates.Add(1);
            Check("pivote cols cuenta: refresca", "si", PivotEngine.Refresh(s, p) ? "si" : "no");
            Check("pivote cols cuenta fila", "3", CellText(s, 2, 4));
            Check("pivote cols cuenta columna", "2", CellText(s, 4, 1));
            Check("pivote cols cuenta total", "4", CellText(s, 4, 4));
            p.DataAggregates.Clear(); p.DataAggregates.Add(2);
            PivotEngine.Refresh(s, p);
            Check("pivote cols promedio total", "12,5", CellText(s, 4, 4));
        }

        /// <summary>El refresco vuelve a leer el rango de origen.</summary>
        private static void TestPivotReload()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            s.SetTextLiteral(0, 0, "Zona"); s.SetTextLiteral(0, 1, "Mes"); s.SetTextLiteral(0, 2, "Ventas");
            s.SetTextLiteral(1, 0, "Este"); s.SetTextLiteral(1, 1, "Ene"); s.SetNumber(1, 2, 10);
            s.SetTextLiteral(2, 0, "Sur"); s.SetTextLiteral(2, 1, "Ene"); s.SetNumber(2, 2, 5);
            PivotCache cache = new PivotCache();
            cache.FieldNames.Add("Zona"); cache.FieldNames.Add("Mes"); cache.FieldNames.Add("Ventas");
            cache.SourceRef = "A1:C3";
            PivotRange p = new PivotRange();
            p.Row1 = 5; p.Col1 = 0; p.Row2 = 10; p.Col2 = 2;
            p.Cache = cache;
            p.RowFields.Add(0);
            p.ColField = -1;
            p.DataFields.Add(2);
            p.DataNames.Add("Ventas");
            p.FirstDataCol = 1;
            s.PivotRanges.Add(p);
            Check("pivote recarga: refresca", "si", PivotEngine.Refresh(s, p) ? "si" : "no");
            Check("pivote recarga: total 15", "15", CellText(s, 8, 1));
            s.SetNumber(1, 2, 110);
            PivotEngine.Refresh(s, p);
            Check("pivote recarga: ve el cambio", "115", CellText(s, 8, 1));
        }

        /// <summary>Un pivote sin campo de valor lo deduce al refrescar.</summary>
        private static void TestPivotHeal()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            s.SetTextLiteral(0, 0, "Zona"); s.SetTextLiteral(0, 1, "Ventas");
            s.SetTextLiteral(1, 0, "Norte"); s.SetNumber(1, 1, 30);
            s.SetTextLiteral(2, 0, "Sur"); s.SetNumber(2, 1, 20);
            PivotCache cache = new PivotCache();
            cache.FieldNames.Add("Zona"); cache.FieldNames.Add("Ventas");
            cache.SourceRef = "A1:B3";
            PivotRange p = new PivotRange();
            p.Row1 = 5; p.Col1 = 0; p.Row2 = 9; p.Col2 = 2;
            p.Cache = cache;
            p.RowField = 0;
            p.ColField = -1;
            p.FirstDataCol = 1;
            s.PivotRanges.Add(p);
            Check("pivote heal: refresca", "si", PivotEngine.Refresh(s, p) ? "si" : "no");
            Check("pivote heal: deduce el valor", "50", CellText(s, 8, 1));
            Check("pivote heal: nombre del campo", "Ventas", p.DataNames.Count > 0 ? p.DataNames[0] : "-");
        }

        /// <summary>Miles de signos no deben agotar la pila del analizador.</summary>
        private static void TestSigns()
        {
            Workbook wb = Book();
            StringBuilder sb = new StringBuilder("=");
            for (int i = 0; i < 3000; i++) sb.Append(i % 2 == 0 ? '-' : '+');
            sb.Append('1');
            wb.Sheets[0].SetInput(0, 0, sb.ToString());
            wb.Recalculate();
            CellValue v = wb.Sheets[0].GetCell(0, 0).Value;
            Check("signos: es numero", "Number", v.Kind.ToString());
            Check("signos: valor", "1", v.ToDisplayString());
        }

        /// <summary>Guardar en memoria sirve para recuperacion sin tocar disco.</summary>
        private static void TestSaveToBytes()
        {
            Workbook wb = Book();
            wb.Sheets[0].SetNumber(0, 0, 42);
            byte[] bytes = XlsxIO.SaveToBytes(wb);
            Check("memoria: genera bytes", "si", bytes != null && bytes.Length > 100 ? "si" : "no");
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "mem-" + Guid.NewGuid().ToString("N") + ".xlsx");
            try
            {
                File.WriteAllBytes(path, bytes);
                Workbook back = XlsxIO.Load(path);
                Check("memoria: valor", "42", back.Sheets[0].GetCell(0, 0).Value.ToDisplayString());
                byte[] again = XlsxIO.SaveToBytes(back);
                Check("memoria: libro abierto tambien se guarda", "si", again != null && again.Length > 100 ? "si" : "no");
                string path2 = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "mem2-" + Guid.NewGuid().ToString("N") + ".xlsx");
                try
                {
                    File.WriteAllBytes(path2, again);
                    Workbook back2 = XlsxIO.Load(path2);
                    Check("memoria: conserva el valor", "42", back2.Sheets[0].GetCell(0, 0).Value.ToDisplayString());
                }
                finally { try { if (File.Exists(path2)) File.Delete(path2); } catch (Exception caught) { Diagnostics.NoteOnce("error tolerado", caught); } }
            }
            finally
            {
                try { if (File.Exists(path)) File.Delete(path); } catch (Exception caught) { Diagnostics.NoteOnce("error tolerado", caught); }
            }
        }

        /// <summary>COUNTBLANK cuenta la columna completa, como Excel.</summary>
        private static void TestCountBlank()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            s.SetNumber(0, 0, 5);
            s.SetInput(1, 1, "=CONTAR.BLANCO(A:A)");
            s.SetInput(2, 1, "=CONTAR.BLANCO(A1:A10)");
            wb.Recalculate();
            Check("contar.blanco: columna completa", "1048575", s.GetCell(1, 1).Value.ToDisplayString());
            Check("contar.blanco: rango corto", "9", s.GetCell(2, 1).Value.ToDisplayString());
        }

        /// <summary>Base de datos, ingenieria y bonos.</summary>
        private static void TestDbEngBond()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            s.SetTextLiteral(0, 0, "Zona"); s.SetTextLiteral(0, 1, "Mes"); s.SetTextLiteral(0, 2, "Ventas");
            s.SetTextLiteral(1, 0, "Este"); s.SetTextLiteral(1, 1, "Ene"); s.SetNumber(1, 2, 100);
            s.SetTextLiteral(2, 0, "Oeste"); s.SetTextLiteral(2, 1, "Ene"); s.SetNumber(2, 2, 200);
            s.SetTextLiteral(0, 4, "Zona"); s.SetTextLiteral(1, 4, "Este");
            s.SetInput(0, 6, "=BDSUMA(A1:C3;\"Ventas\";E1:E2)");
            s.SetInput(1, 6, "=BDPROMEDIO(A1:C3;\"Ventas\";E1:E2)");
            s.SetInput(2, 6, "=BDCONTAR(A1:C3;\"Ventas\";E1:E2)");
            s.SetInput(3, 6, "=BDEXTRAER(A1:C3;\"Ventas\";E1:E2)");
            s.SetInput(4, 6, "=CONVERTIR(100;\"km\";\"mi\")");
            s.SetInput(5, 6, "=BIN.A.DEC(\"1111111111\")");
            s.SetInput(6, 6, "=PRECIO(FECHA(2008;2;15);FECHA(2017;11;15);0,0575;0,065;100;2;0)");
            s.SetInput(7, 6, "=CELDA(\"direccion\";B3)");
            wb.Recalculate();
            Check("bd suma", "100", s.GetCell(0, 6).Value.ToDisplayString());
            Check("bd promedio", "100", s.GetCell(1, 6).Value.ToDisplayString());
            Check("bd contar", "1", s.GetCell(2, 6).Value.ToDisplayString());
            Check("bd extraer", "100", s.GetCell(3, 6).Value.ToDisplayString());
            CheckClose("convertir km a mi", 62.1371192237, s.GetCell(4, 6).Value, 1e-6);
            Check("bin a dec negativo", "-1", s.GetCell(5, 6).Value.ToDisplayString());
            CheckClose("precio bono", 94.63436162, s.GetCell(6, 6).Value, 1e-6);
            Check("celda direccion", "$B$3", s.GetCell(7, 6).Value.ToDisplayString());
        }

        /// <summary>Funciones naturales restantes y texto moderno.</summary>
        private static void TestMore4()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            s.SetTextLiteral(0, 0, "Zona"); s.SetTextLiteral(0, 1, "Ventas");
            s.SetTextLiteral(1, 0, "Este"); s.SetNumber(1, 1, 100);
            s.SetTextLiteral(2, 0, "Este"); s.SetNumber(2, 1, 200);
            s.SetTextLiteral(0, 3, "Zona"); s.SetTextLiteral(1, 3, "Este");
            s.SetInput(0, 5, "=BDDESVESTP(A1:B3;\"Ventas\";D1:D2)");
            s.SetInput(1, 5, "=BDVARP(A1:B3;\"Ventas\";D1:D2)");
            s.SetInput(2, 5, "=MDURACION(FECHA(2018;1;1);FECHA(2048;1;1);0,08;0,09;2;1)");
            s.SetInput(3, 5, "=VALORATEXTO(5)");
            s.SetInput(4, 5, "=MATRIZATEXTO(A1:B2)");
            wb.Recalculate();
            Check("bd desvestp", "50", s.GetCell(0, 5).Value.ToDisplayString());
            Check("bd varp", "2500", s.GetCell(1, 5).Value.ToDisplayString());
            Check("mduration es numero", "Number", s.GetCell(2, 5).Value.Kind.ToString());
            Check("valora texto", "5", s.GetCell(3, 5).Value.ToDisplayString());
            Check("matriz a texto", "si", s.GetCell(4, 5).Value.ToDisplayString().IndexOf((char)123) >= 0 ? "si" : "no");
        }

        /// <summary>Expresiones regulares y tendencia.</summary>
        private static void TestRegexTrend()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            for (int i = 0; i < 3; i++) { s.SetNumber(i, 0, i + 1); s.SetNumber(i, 1, i + 1); }
            s.SetNumber(0, 2, 4);
            s.SetNumber(4, 0, 2); s.SetNumber(5, 0, 4); s.SetNumber(6, 0, 8);
            s.SetInput(0, 3, "=SI(PRUEBA.REGEX(\"abc123\";\"[0-9]+\");1;0)");
            s.SetInput(1, 3, "=EXTRAER.REGEX(\"abc123\";\"[0-9]+\")");
            s.SetInput(2, 3, "=REEMPLAZAR.REGEX(\"a1b2\";\"[0-9]\";\"#\")");
            s.SetInput(3, 3, "=TENDENCIA(A1:A3;B1:B3;C1)");
            s.SetInput(4, 3, "=CRECIMIENTO(A5:A7;B1:B3;C1)");
            wb.Recalculate();
            Check("regex test", "1", s.GetCell(0, 3).Value.ToDisplayString());
            Check("regex extract", "123", s.GetCell(1, 3).Value.ToDisplayString());
            Check("regex replace", "a#b#", s.GetCell(2, 3).Value.ToDisplayString());
            Check("tendencia", "4", s.GetCell(3, 3).Value.ToDisplayString());
            Check("crecimiento", "16", s.GetCell(4, 3).Value.ToDisplayString());
        }

        /// <summary>Recorte de rangos y porcentaje del total.</summary>
        private static void TestTrimPercent()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            s.SetNumber(1, 1, 5); s.SetNumber(1, 2, 6);
            s.SetNumber(2, 1, 7); s.SetNumber(2, 2, 8);
            s.SetNumber(0, 4, 10); s.SetNumber(1, 4, 100);
            s.SetInput(0, 6, "=SUMA(RECORTAR.RANGO(A1:C3))");
            s.SetInput(1, 6, "=FILAS(RECORTAR.RANGO(A1:C3))");
            s.SetInput(2, 6, "=COLUMNAS(RECORTAR.RANGO(A1:C3))");
            s.SetInput(3, 6, "=PORCENTAJE.DE(E1;E2)");
            wb.Recalculate();
            Check("trimrange suma", "26", s.GetCell(0, 6).Value.ToDisplayString());
            Check("trimrange filas", "2", s.GetCell(1, 6).Value.ToDisplayString());
            Check("trimrange columnas", "2", s.GetCell(2, 6).Value.ToDisplayString());
            Check("percentof", "0,1", s.GetCell(3, 6).Value.ToDisplayString());
        }

        /// <summary>Agrupacion de fechas por mes en una tabla dinamica.</summary>
        private static void TestPivotGroup()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            s.SetTextLiteral(0, 0, "Zona"); s.SetTextLiteral(0, 1, "Fecha"); s.SetTextLiteral(0, 2, "Ventas");
            DateTime d1 = new DateTime(2024, 1, 15), d2 = new DateTime(2024, 1, 20), d3 = new DateTime(2024, 2, 5);
            s.SetTextLiteral(1, 0, "Este"); s.SetNumber(1, 1, d1.ToOADate() - 1); s.SetNumber(1, 2, 10);
            s.SetTextLiteral(2, 0, "Este"); s.SetNumber(2, 1, d2.ToOADate() - 1); s.SetNumber(2, 2, 20);
            s.SetTextLiteral(3, 0, "Este"); s.SetNumber(3, 1, d3.ToOADate() - 1); s.SetNumber(3, 2, 30);
            PivotCache cache = new PivotCache();
            cache.FieldNames.Add("Zona"); cache.FieldNames.Add("Fecha"); cache.FieldNames.Add("Ventas");
            for (int r = 1; r <= 3; r++)
            {
                List<CellValue> rec = new List<CellValue>();
                for (int c = 0; c <= 2; c++) rec.Add(s.GetCell(r, c).Value);
                cache.Rows.Add(rec);
            }
            PivotRange p = new PivotRange();
            p.Row1 = 6; p.Col1 = 0; p.Row2 = 12; p.Col2 = 5;
            p.Cache = cache;
            p.RowField = 0; p.RowFields.Add(0);
            p.ColField = 1;
            p.DataFields.Add(2); p.DataNames.Add("Ventas");
            p.FirstDataCol = 1;
            p.GroupKind = 1; p.GroupFieldName = "Fecha";
            s.PivotRanges.Add(p);
            Check("pivote agrupado: refresca", "si", PivotEngine.Refresh(s, p) ? "si" : "no");
            int thirties = 0; bool totalOk = false;
            for (int r = 6; r <= 12; r++)
                for (int c = 0; c <= 5; c++)
                {
                    Cell cell = s.GetCell(r, c);
                    if (cell == null || cell.Value.Kind != ValueKind.Number) continue;
                    if (cell.Value.Number == 30) thirties++;
                    if (cell.Value.Number == 60) totalOk = true;
                }
            Check("pivote agrupado: dos columnas de 30", "si", thirties >= 2 ? "si" : "no");
            Check("pivote agrupado: total 60", "si", totalOk ? "si" : "no");

        }

        /// <summary>Campo calculado en una tabla dinamica.</summary>
        private static void TestPivotCalc()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            s.SetTextLiteral(0, 0, "Zona"); s.SetTextLiteral(0, 1, "Ventas");
            s.SetTextLiteral(1, 0, "Este"); s.SetNumber(1, 1, 10);
            s.SetTextLiteral(2, 0, "Oeste"); s.SetNumber(2, 1, 20);
            s.SetTextLiteral(3, 0, "Sur"); s.SetNumber(3, 1, 30);
            PivotCache cache = new PivotCache();
            cache.FieldNames.Add("Zona"); cache.FieldNames.Add("Ventas");
            for (int r = 1; r <= 3; r++)
            {
                List<CellValue> rec = new List<CellValue>();
                for (int c = 0; c <= 1; c++) rec.Add(s.GetCell(r, c).Value);
                cache.Rows.Add(rec);
            }
            PivotRange p = new PivotRange();
            p.Row1 = 6; p.Col1 = 0; p.Row2 = 14; p.Col2 = 4;
            p.Cache = cache;
            p.RowField = 0; p.RowFields.Add(0);
            p.ColField = -1;
            p.DataFields.Add(1); p.DataNames.Add("Ventas");
            p.CalculatedFields.Add(new PivotCalculated { Name = "Doble", Formula = "[Ventas]*2" });
            p.FirstDataCol = 1;
            s.PivotRanges.Add(p);
            Check("campo calculado: refresca", "si", PivotEngine.Refresh(s, p) ? "si" : "no");
            bool header = false, total = false;
            for (int r = 6; r <= 14; r++)
                for (int c = 0; c <= 4; c++)
                {
                    string text = CellText(s, r, c);
                    if (string.Equals(text, "Doble", StringComparison.OrdinalIgnoreCase)) header = true;
                    Cell cell = s.GetCell(r, c);
                    if (cell != null && cell.Value.Kind == ValueKind.Number && cell.Value.Number == 120) total = true;
                }
            Check("campo calculado: encabezado", "si", header ? "si" : "no");
            Check("campo calculado: total", "si", total ? "si" : "no");
        }

        /// <summary>El PDF propio tiene cabecera, xref, texto y paginacion.</summary>
        private static void TestPdf()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            s.SetTextLiteral(0, 0, "Hola");
            s.SetNumber(1, 0, 42);
            for (int r = 0; r < 120; r++) s.SetNumber(r, 1, r);
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "pdf-" + Guid.NewGuid().ToString("N") + ".pdf");
            try
            {
                int pages = PdfExport.Export(wb, new Sheet[] { s }, path, false);
                byte[] bytes = File.ReadAllBytes(path);
                string head = Encoding.ASCII.GetString(bytes, 0, 8);
                string all = Encoding.GetEncoding(1252).GetString(bytes);
                Check("pdf: cabecera", "%PDF-1.4", head);
                Check("pdf: tiene xref y fin", "si", all.Contains("xref") && all.Contains("%%EOF") ? "si" : "no");
                Check("pdf: texto presente", "si", all.Contains("Tj") ? "si" : "no");
                Check("pdf: pagina declarada", "si", all.Contains("/Type /Page") ? "si" : "no");
                Check("pdf: mas de una pagina", "si", pages > 1 ? "si" : "no");
                long before = new FileInfo(path).Length;
                bool rejected = false;
                try { PdfExport.Export(wb, new Sheet[] { s }, path, new PdfExport.Options { AllowOverwrite = false }); }
                catch (IOException) { rejected = true; }
                Check("pdf: no sobrescribe", "si", rejected ? "si" : "no");
                Check("pdf: archivo intacto", "si", new FileInfo(path).Length == before ? "si" : "no");
            }
            finally
            {
                try { if (File.Exists(path)) File.Delete(path); } catch (Exception caught) { Diagnostics.NoteOnce("error tolerado", caught); }
            }
        }

        /// <summary>Trigonometria completa.</summary>
        private static void TestTrig()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            s.SetInput(0, 0, "=SENO(0)");
            s.SetInput(1, 0, "=ACOS(1)");
            s.SetInput(2, 0, "=GRADOS(PI())");
            s.SetInput(3, 0, "=GRADOS(ASENO(1))");
            s.SetInput(4, 0, "=COT(PI()/4)");
            s.SetInput(5, 0, "=HOJAS()");
            wb.Recalculate();
            Check("seno", "0", s.GetCell(0, 0).Value.ToDisplayString());
            Check("acos", "0", s.GetCell(1, 0).Value.ToDisplayString());
            CheckClose("grados", 180, s.GetCell(2, 0).Value, 1e-9);
            CheckClose("aseno", 90, s.GetCell(3, 0).Value, 1e-9);
            CheckClose("cot", 1, s.GetCell(4, 0).Value, 1e-9);
            Check("hojas", "1", s.GetCell(5, 0).Value.ToDisplayString());
        }

        /// <summary>Orden por valor y subtotales por grupo.</summary>
        private static void TestPivotSort()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            s.SetTextLiteral(0, 0, "Zona"); s.SetTextLiteral(0, 1, "Mes"); s.SetTextLiteral(0, 2, "Ventas");
            s.SetTextLiteral(1, 0, "Este"); s.SetTextLiteral(1, 1, "Ene"); s.SetNumber(1, 2, 10);
            s.SetTextLiteral(2, 0, "Oeste"); s.SetTextLiteral(2, 1, "Ene"); s.SetNumber(2, 2, 30);
            s.SetTextLiteral(3, 0, "Sur"); s.SetTextLiteral(3, 1, "Ene"); s.SetNumber(3, 2, 20);
            PivotCache cache = new PivotCache();
            cache.FieldNames.Add("Zona"); cache.FieldNames.Add("Mes"); cache.FieldNames.Add("Ventas");
            for (int r = 1; r <= 3; r++)
            {
                List<CellValue> rec = new List<CellValue>();
                for (int c = 0; c <= 2; c++) rec.Add(s.GetCell(r, c).Value);
                cache.Rows.Add(rec);
            }
            PivotRange p = new PivotRange();
            p.Row1 = 6; p.Col1 = 0; p.Row2 = 16; p.Col2 = 6;
            p.Cache = cache;
            p.RowField = 0; p.RowFields.Add(0);
            p.ColField = 1;
            p.DataFields.Add(2); p.DataNames.Add("Ventas");
            p.FirstDataCol = 1;
            p.SortByValue = true;
            s.PivotRanges.Add(p);
            Check("pivote ordenado: refresca", "si", PivotEngine.Refresh(s, p) ? "si" : "no");
            string firstRowLabel = "";
            for (int r = 7; r <= 16; r++)
            {
                string text = CellText(s, r, 0);
                if (!string.IsNullOrEmpty(text) && !text.StartsWith("Total", StringComparison.OrdinalIgnoreCase))
                {
                    firstRowLabel = text;
                    break;
                }
            }
            Check("pivote ordenado: mayor primero", "Oeste", firstRowLabel);
            p.SortByValue = false;
            p.RowFields.Clear(); p.RowFields.Add(0); p.RowFields.Add(1);
            p.FirstDataCol = 2;
            p.ShowSubtotals = true;
            p.Row2 = 24;
            Check("pivote subtotales: refresca", "si", PivotEngine.Refresh(s, p) ? "si" : "no");
            bool subtotal = false;
            for (int r = 7; r <= 24; r++)
                if (CellText(s, r, 0).StartsWith("Total ", StringComparison.OrdinalIgnoreCase)) subtotal = true;
            Check("pivote subtotales: fila total", "si", subtotal ? "si" : "no");
        }

        /// <summary>PDF con celdas combinadas e imagen embebida.</summary>
        private static void TestPdfAdvanced()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            s.SetTextLiteral(0, 0, "Titulo combinado");
            s.Merges.Add(new MergeRange(0, 0, 0, 2));
            s.SetTextLiteral(1, 0, "dato");
            s.SetNumber(2, 0, 99);
            using (Bitmap bmp = new Bitmap(24, 16))
            {
                using (Graphics g = Graphics.FromImage(bmp)) { g.Clear(Color.Red); }
                SheetImage image = new SheetImage();
                image.Image = bmp;
                image.FromRow = 3; image.FromCol = 0;
                image.WidthPx = 60; image.HeightPx = 40;
                s.Images.Add(image);
                string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "pda-" + Guid.NewGuid().ToString("N") + ".pdf");
                try
                {
                    PdfExport.Options options = new PdfExport.Options();
                    options.PageSize = "A4";
                    PdfExport.Export(wb, new Sheet[] { s }, path, options);
                    string all = Encoding.GetEncoding(1252).GetString(File.ReadAllBytes(path));
                    Check("pdf: texto combinado", "si", all.Contains("Tj") ? "si" : "no");
                    Check("pdf: imagen DCTDecode", "si", all.Contains("/DCTDecode") ? "si" : "no");
                    Check("pdf: xobject", "si", all.Contains("/XObject") ? "si" : "no");
                }
                finally { s.Images.Clear(); try { if (File.Exists(path)) File.Delete(path); } catch (Exception caught) { Diagnostics.NoteOnce("error tolerado", caught); } }
            }
        }

        /// <summary>Area de impresion, saltos, titulos y encabezado en el PDF.</summary>
        private static void TestPdfSetup()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            for (int r = 0; r < 40; r++)
            {
                s.SetTextLiteral(r, 0, "Fila" + r);
                s.SetNumber(r, 1, r);
                s.SetNumber(r, 2, r * 2);
            }
            s.SetTextLiteral(0, 5, "FUERA");
            s.PrintArea = "A1:C40";
            s.PrintHeader = "Informe &P";
            s.PrintRowBreaks.Add(20);
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "pdfs-" + Guid.NewGuid().ToString("N") + ".pdf");
            try
            {
                int pages = PdfExport.Export(wb, new Sheet[] { s }, path, false);
                string all = Encoding.GetEncoding(1252).GetString(File.ReadAllBytes(path));
                Check("pdf area: excluye fuera", "si", all.Contains("FUERA") ? "no" : "si");
                Check("pdf area: encabezado", "si", all.Contains("Tj") ? "si" : "no");
                Check("pdf area: salto manual", "si", pages >= 2 ? "si" : "no");
                string titlePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "pdft-" + Guid.NewGuid().ToString("N") + ".pdf");
                try
                {
                    Workbook wide = Book();
                    Sheet w = wide.Sheets[0];
                    for (int c = 0; c < 25; c++) w.SetTextLiteral(0, c, "Col" + c);
                    for (int r = 1; r < 6; r++) { w.SetTextLiteral(r, 0, "etiqueta"); for (int c = 1; c < 25; c++) w.SetNumber(r, c, r * c); }
                    w.PrintTitleCols = "A:A";
                    int widePages = PdfExport.Export(wide, new Sheet[] { w }, titlePath, false);
                    string wideText = Encoding.GetEncoding(1252).GetString(File.ReadAllBytes(titlePath));
                    int repeats = 0;
                    int from = 0;
                    while ((from = wideText.IndexOf("Tj", from, StringComparison.Ordinal)) >= 0) { repeats++; from += 2; }
                    Check("pdf titulos: varias paginas", "si", widePages >= 2 ? "si" : "no");
                    Check("pdf titulos: columna repetida", "si", repeats >= 2 ? "si" : "no");
                }
                finally { try { if (File.Exists(titlePath)) File.Delete(titlePath); } catch (Exception caught) { Diagnostics.NoteOnce("error tolerado", caught); } }
            }
            finally { try { if (File.Exists(path)) File.Delete(path); } catch (Exception caught) { Diagnostics.NoteOnce("error tolerado", caught); } }
        }

        /// <summary>Numeros complejos y reciprocas hiperbolicas.</summary>
        private static void TestComplex()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            s.SetInput(0, 0, "=IM.REAL(\"3+4i\")");
            s.SetInput(1, 0, "=IM.ABS(\"3+4i\")");
            s.SetInput(2, 0, "=IM.SUMA(\"1+i\";\"1-i\")");
            s.SetInput(3, 0, "=IM.COCIENTE(\"1+i\";\"1-i\")");
            s.SetInput(4, 0, "=IM.RAIZ2(\"-1\")");
            s.SetInput(5, 0, "=IM.SENO(\"0\")");
            s.SetInput(6, 0, "=SECH(0)");
            s.SetInput(7, 0, "=COTH(1)");
            s.SetInput(8, 0, "=ACSCH(1)");
            wb.Recalculate();
            Check("complejo real", "3", s.GetCell(0, 0).Value.ToDisplayString());
            Check("complejo abs", "5", s.GetCell(1, 0).Value.ToDisplayString());
            Check("complejo suma", "2", s.GetCell(2, 0).Value.ToDisplayString());
            Check("complejo division", "i", s.GetCell(3, 0).Value.ToDisplayString());
            Check("complejo raiz", "i", s.GetCell(4, 0).Value.ToDisplayString());
            Check("complejo seno", "0", s.GetCell(5, 0).Value.ToDisplayString());
            CheckClose("sech", 1, s.GetCell(6, 0).Value, 1e-9);
            CheckClose("coth", 1.3130352855, s.GetCell(7, 0).Value, 1e-6);
            CheckClose("acsch", 0.8813735870, s.GetCell(8, 0).Value, 1e-6);
        }

        /// <summary>El XML del grafico refleja los cambios del editor.</summary>
        private static void TestChartXml()
        {
            SheetChart chart = new SheetChart();
            chart.Kind = ChartKind.Column;
            chart.Title = "Ventas";
            chart.LegendTop = true;
            chart.ShowDataLabels = true;
            chart.AxisTitleX = "Meses";
            chart.AxisTitleY = "Total";
            chart.ThemePalette = new Color[] { Color.FromArgb(1, 2, 3) };
            ChartSeries serie = new ChartSeries();
            serie.Name = "Serie 1";
            serie.ValuesFormula = "Hoja!$B$1:$B$3";
            chart.Series.Add(serie);
            string xml = ChartWriter.ChartXml(chart).ToString();
            Check("xml grafico: titulo", "si", xml.Contains("Ventas") ? "si" : "no");
            Check("xml grafico: leyenda arriba", "si", xml.Contains("legendPos") && xml.Contains("\"t\"") ? "si" : "no");
            Check("xml grafico: etiquetas", "si", xml.Contains("dLbls") ? "si" : "no");
            Check("xml grafico: eje X", "si", xml.Contains("Meses") ? "si" : "no");
            Check("xml grafico: eje Y", "si", xml.Contains("Total") ? "si" : "no");
            Check("xml grafico: paleta", "si", xml.Contains("010203") ? "si" : "no");
            SheetChart two = new SheetChart();             two.Kind = ChartKind.Column;             two.SecondaryAxis = true;             two.Series.Add(new ChartSeries { Name = "A", ValuesFormula = "Hoja!$B$1:$B$3" });             two.Series.Add(new ChartSeries { Name = "B", ValuesFormula = "Hoja!$C$1:$C$3" });             string secondaryXml = ChartWriter.ChartXml(two).ToString();             Check("xml grafico: eje secundario", "si", secondaryXml.Contains("300") ? "si" : "no");             Check("xml grafico: dos grupos", "si", secondaryXml.Split(new string[] { "Chart>" }, StringSplitOptions.None).Length > 2 ? "si" : "no");
            SheetChart pie = new SheetChart(); pie.Kind = ChartKind.Pie;
            pie.Series.Add(new ChartSeries { Name = "A", ValuesFormula = "Hoja!$B$1:$B$3" });
            string pieXml = ChartWriter.ChartXml(pie).ToString();
            Check("xml grafico: pastel sin ejes", "si", !pieXml.Contains("axId") ? "si" : "no");
        }

        /// <summary>El catalogo de ayuda lista todas las funciones.</summary>
        private static void TestHelp()
        {
            List<string> lines = Builtins.CatalogLines();
            Check("ayuda: muchas funciones", "si", lines.Count > 300 ? "si" : "no");
            bool xlookup = false;
            for (int i = 0; i < lines.Count; i++)
                if (lines[i].StartsWith("XLOOKUP", StringComparison.Ordinal)) xlookup = true;
            Check("ayuda: incluye XLOOKUP", "si", xlookup ? "si" : "no");
        }

        /// <summary>El cuadro Insertar funcion incluye todas las funciones.</summary>
        private static void TestCatalog()
        {
            HashSet<string> names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (FunctionInfo info in FunctionCatalog.All) names.Add(info.Name);
            int catalogue = Builtins.CatalogLines().Count;
            Check("catalogo: cubre todas", "si", names.Count >= catalogue ? "si" : "no");
            Check("catalogo: incluye BDSUMA", "si", names.Contains("BDSUMA") ? "si" : "no");
            Check("catalogo: incluye PRECIO", "si", names.Contains("PRECIO") ? "si" : "no");
            Check("catalogo: incluye IM.SENO", "si", names.Contains("IM.SENO") ? "si" : "no");
            string signature, description, category;             Check("fichas: DSUM descrita", "si", FunctionHelp.TryGet("DSUM", out signature, out description, out category) && description.Length > 20 ? "si" : "no");             Check("fichas: PRICE descrita", "si", FunctionHelp.TryGet("PRICE", out signature, out description, out category) ? "si" : "no");             int described = 0;             foreach (FunctionInfo info in FunctionCatalog.All)                 if (info.Description != null && info.Description.Length > 25) described++;             Check("catalogo: fichas redactadas", "si", described > 320 ? "si" : "no");
        }

        /// <summary>Opciones de PDF: margenes, escala, cuadricula y rango.</summary>
        private static void TestPdfOptions()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            for (int r = 0; r < 30; r++) for (int c = 0; c < 3; c++) s.SetNumber(r, c, r + c);
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "pdfo-" + Guid.NewGuid().ToString("N") + ".pdf");
            try
            {
                PdfExport.Options options = new PdfExport.Options();
                options.MarginLeft = 72; options.MarginTop = 56; options.MarginBottom = 40; options.MarginRight = 48;
                options.ScaleMode = 2;
                options.Gridlines = false;
                options.CenterHorizontal = true;
                options.RangeRow1 = 0; options.RangeRow2 = 5; options.RangeCol1 = 0; options.RangeCol2 = 2;
                int pages = PdfExport.Export(wb, new Sheet[] { s }, path, options);
                byte[] bytes = File.ReadAllBytes(path);
                string all = Encoding.GetEncoding(1252).GetString(bytes);
                Check("pdf opciones: se genera", "si", bytes.Length > 500 ? "si" : "no");
                Check("pdf opciones: paginas", "si", pages >= 1 ? "si" : "no");
                Check("pdf opciones: cabecera", "si", all.StartsWith("%PDF-1.4") ? "si" : "no");
            }
            finally { try { if (File.Exists(path)) File.Delete(path); } catch (Exception caught) { Diagnostics.NoteOnce("error tolerado", caught); } }
        }

        /// <summary>Matrices, romanos, bits y OFFSET suelto.</summary>
        private static void TestMore7()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            s.SetNumber(0, 0, 1); s.SetNumber(0, 1, 2);
            s.SetNumber(1, 0, 3); s.SetNumber(1, 1, 4);
            s.SetNumber(0, 3, 7);
            s.SetInput(3, 0, "=MDETERM(A1:B2)");
            s.SetInput(4, 0, "=ROMAN(2024)");
            s.SetInput(5, 0, "=ARABIC(\"MMXXIV\")");
            s.SetInput(6, 0, "=BITAND(12;10)");
            s.SetInput(7, 0, "=OFFSET(D1;0;0)");
            s.SetInput(9, 0, "=MMULT(A1:B1;A1:A2)");
            s.SetInput(10, 0, "=MINVERSE(A1:B2)");
            wb.Recalculate();
            Check("mdeterm", "-2", s.GetCell(3, 0).Value.ToDisplayString());
            Check("romano", "MMXXIV", s.GetCell(4, 0).Value.ToDisplayString());
            Check("arabe", "2024", s.GetCell(5, 0).Value.ToDisplayString());
            Check("bitand", "8", s.GetCell(6, 0).Value.ToDisplayString());
            s.SetInput(20, 0, "=MAXA(1;2;\"x\")");
            s.SetInput(21, 0, "=MINA(1;2;\"x\")");
            s.SetInput(22, 0, "=STDEVA(1;2;3)");
            s.SetInput(23, 0, "=ROMAN(0)");
            s.SetInput(24, 0, "=ROMAN(499;1)");
            s.SetInput(25, 0, "=ROMAN(499;2)");
            s.SetInput(26, 0, "=ROMAN(499;3)");
            s.SetInput(27, 0, "=ROMAN(499;4)");
            wb.Recalculate();
            Check("offset suelto", "7", s.GetCell(7, 0).Value.ToDisplayString());
            Check("mmult", "7", s.GetCell(9, 0).Value.ToDisplayString());
            Check("minverse", "-2", s.GetCell(10, 0).Value.ToDisplayString());
            Check("maxa", "2", s.GetCell(20, 0).Value.ToDisplayString());
            Check("mina", "0", s.GetCell(21, 0).Value.ToDisplayString());
            Check("stdeva", "1", s.GetCell(22, 0).Value.ToDisplayString());
            Check("romano cero", "", s.GetCell(23, 0).Value.ToDisplayString());
            Check("romano forma 1", "LDVLIV", s.GetCell(24, 0).Value.ToDisplayString());
            Check("romano forma 2", "XDIX", s.GetCell(25, 0).Value.ToDisplayString());
            Check("romano forma 3", "VDIV", s.GetCell(26, 0).Value.ToDisplayString());
            Check("romano forma 4", "ID", s.GetCell(27, 0).Value.ToDisplayString());
            CheckNum("round decimal 1,005", 1.01, Calc(wb, "=ROUND(1,005;2)"));
            CheckNum("mround cero", 0, Calc(wb, "=MROUND(0;5)"));
            CheckNum("weekday tipo 11", 1, Calc(wb, "=WEEKDAY(DATE(2024;1;1);11)"));
            CheckNum("date 1900", 1, Calc(wb, "=DATE(1900;1;1)"));
            CheckNum("sumproduct matriz", 20, Calc(wb, "=SUMPRODUCT({1;2;3}*{2;3;4})"));
            s.SetNumber(30, 0, 1); s.SetNumber(31, 0, 2); s.SetNumber(32, 0, 3);
            s.SetNumber(33, 0, 4); s.SetNumber(34, 0, 5);
            s.SetNumber(30, 1, 10); s.SetNumber(31, 1, 20); s.SetNumber(32, 1, 30);
            s.SetNumber(33, 1, 40); s.SetNumber(34, 1, 50);
            CheckNum("xlookup menor o igual", 30, Calc(wb, "=XLOOKUP(3,5;A31:A35;B31:B35;0;-1)"));
        }

        /// <summary>Un anillo largo de referencias da #¡CIRC!, no #¡VALOR!.</summary>
        private static void TestCycleError()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            for (int r = 0; r < 600; r++)
                s.SetInput(r, 0, "=A" + ((r + 1) % 600 + 1));
            wb.Recalculate();
            Check("ciclo largo: es circular", "si", s.GetCell(0, 0).Value.IsError && s.GetCell(0, 0).Value.Error == Errors.Circular ? "si" : "no");
        }

        /// <summary>PDF con chino y árabe: fuente embebida y aviso en cero.</summary>
        private static void TestPdfUnicode()
        {
            string fontDir = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
            if (!File.Exists(System.IO.Path.Combine(fontDir, "segoeui.ttf")) ||
                !File.Exists(System.IO.Path.Combine(fontDir, "msyh.ttc")))
            {
                Check("pdf unicode: fuentes del sistema", "omitida", "omitida");
                return;
            }
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            s.SetTextLiteral(0, 0, "Hola 世界");
            s.SetTextLiteral(1, 0, "日本語テスト");
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "pdfu-" + Guid.NewGuid().ToString("N") + ".pdf");
            try
            {
                PdfExport.Export(wb, new Sheet[] { s }, path, new PdfExport.Options());
                byte[] bytes = File.ReadAllBytes(path);
                string all = Encoding.GetEncoding(1252).GetString(bytes);
                Check("pdf unicode: sin aviso", "0", PdfExport.LastUnsupportedCharacters.ToString());
                Check("pdf unicode: Type0", "si", all.Contains("/Type0") ? "si" : "no");
                Check("pdf unicode: FontFile2", "si", all.Contains("/FontFile2") ? "si" : "no");
                Check("pdf unicode: Identity-H", "si", all.Contains("/Identity-H") ? "si" : "no");
                Check("pdf unicode: ToUnicode", "si", all.Contains("beginbfchar") ? "si" : "no");
                Check("pdf unicode: mapa CID a glifo", "si", all.Contains("/CIDToGIDMap") ? "si" : "no");
                int refs = 0, type0 = 0;
                foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(all, "/FU\\\\d+ (\\\\d+) 0 R"))
                {
                    refs++;
                    int obj = int.Parse(m.Groups[1].Value);
                    int p = all.IndexOf("\\n" + obj + " 0 obj");
                    if (p >= 0 && all.Substring(p, 120).Contains("/Type0")) type0++;
                }
                Check("pdf unicode: cada FU apunta a Type0", refs.ToString(), type0.ToString());
                Check("pdf unicode: tamaño razonable", "si", bytes.Length < 3 * 1024 * 1024 ? "si" : "no");
                Workbook rtl = Book();
                rtl.Sheets[0].SetTextLiteral(0, 0, "مرحبا");
                rtl.Sheets[0].SetTextLiteral(1, 0, "שלום");
                string rtlPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "pdfr-" + Guid.NewGuid().ToString("N") + ".pdf");
                try
                {
                    PdfExport.Export(rtl, new Sheet[] { rtl.Sheets[0] }, rtlPath, new PdfExport.Options());
                    Check("pdf árabe: se dibuja", "0", PdfExport.LastUnsupportedCharacters.ToString());
                }
                finally { try { if (File.Exists(rtlPath)) File.Delete(rtlPath); } catch (Exception caught) { Diagnostics.NoteOnce("error tolerado", caught); } }
            }
            finally { try { if (File.Exists(path)) File.Delete(path); } catch (Exception caught) { Diagnostics.NoteOnce("error tolerado", caught); } }
            Workbook ascii = Book();
            ascii.Sheets[0].SetTextLiteral(0, 0, "Solo texto latino 123");
            string plain = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "pdfa-" + Guid.NewGuid().ToString("N") + ".pdf");
            try
            {
                PdfExport.Export(ascii, new Sheet[] { ascii.Sheets[0] }, plain, new PdfExport.Options());
                string text = Encoding.GetEncoding(1252).GetString(File.ReadAllBytes(plain));
                Check("pdf latino: con fuente embebida", "si", text.Contains("/FontFile2") ? "si" : "no");
            }
            finally { try { if (File.Exists(plain)) File.Delete(plain); } catch (Exception caught) { Diagnostics.NoteOnce("error tolerado", caught); } }
        }

        /// <summary>Formas contextuales árabes y orden visual hebreo.</summary>
        private static void TestShape()
        {
            string arabic = TextShaper.Prepare("مرحبا");
            Check("arabe: formas", "FE8E FE92 FEA3 FEAE FEE3",
                ((int)arabic[0]).ToString("X4") + " " + ((int)arabic[1]).ToString("X4") + " " +
                ((int)arabic[2]).ToString("X4") + " " + ((int)arabic[3]).ToString("X4") + " " +
                ((int)arabic[4]).ToString("X4"));
            string hebrew = TextShaper.Prepare("שלום");
            Check("hebreo: invertido", "05DD", ((int)hebrew[0]).ToString("X4"));
        }

        /// <summary>Rangos completos y cadenas largas de sumandos.</summary>
        private static void TestLimits()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            for (int r = 0; r < 100; r++) s.SetNumber(r, 0, 1);
            s.SetInput(0, 2, "=SUM(A:A)");
            s.SetInput(1, 2, "=SUMPRODUCT(A1:A100;A1:A100)");
            System.Text.StringBuilder chain = new System.Text.StringBuilder("=1");
            for (int i = 0; i < 3999; i++) chain.Append("+1");
            s.SetInput(2, 2, chain.ToString());
            wb.Recalculate();
            Check("sum columna completa", "100", s.GetCell(0, 2).Value.ToDisplayString());
            Check("sumproduct filas", "100", s.GetCell(1, 2).Value.ToDisplayString());
            Check("cadena de 4000 sumandos", "4000", s.GetCell(2, 2).Value.ToDisplayString());
        }

        /// <summary>PDF: escritura por flujo y tope de páginas.</summary>
        private static void TestPdfStream()
        {
            PdfDoc doc = new PdfDoc();
            doc.AddPage(595, 842);
            doc.Text(40, 40, "hola", 12, false, false, 0, 0, 0);
            byte[] direct = doc.Build();
            using (System.IO.MemoryStream stream = new System.IO.MemoryStream())
            {
                doc.BuildTo(stream);
                Check("pdf flujo: mismo tamaño", direct.Length.ToString(), stream.Length.ToString());
            }
            PdfDoc capped = new PdfDoc();
            capped.MaxPages = 1;
            capped.AddPage(595, 842);
            bool threw = false;
            try { capped.AddPage(595, 842); } catch (InvalidOperationException) { threw = true; }
            Check("pdf: tope de páginas", "si", threw ? "si" : "no");
        }

        /// <summary>Carga por flujo: configuración de página y fórmulas compartidas.</summary>
        private static void TestStreamLoad()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            for (int r = 0; r < 6000; r++) { s.SetNumber(r, 0, r); s.SetNumber(r, 1, r * 2); }
            s.PrintLandscape = true;
            s.PrintHeader = "&CPágina &P";
            s.PrintFooter = "&F";
            s.PrintGridLines = true;
            s.PrintMarginMm = 20;
            s.SetInput(0, 2, "=SUM(A1:A6000)");
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "stream-" + Guid.NewGuid().ToString("N") + ".xlsx");
            try
            {
                XlsxIO.Save(wb, path);
                bool sizeOk = new FileInfo(path).Length > 64 * 1024;
                Workbook loaded = XlsxIO.Load(path);
                Sheet ls = loaded.Sheets[0];
                Check("carga flujo: archivo grande", "si", sizeOk ? "si" : "no");
                Check("carga flujo: horizontal", "si", ls.PrintLandscape ? "si" : "no");
                Check("carga flujo: encabezado", "&CPágina &P", ls.PrintHeader ?? "");
                Check("carga flujo: pie", "&F", ls.PrintFooter ?? "");
                Check("carga flujo: margen", "20", Math.Round(ls.PrintMarginMm).ToString());
                Check("carga flujo: suma", "17997000", ls.GetCell(0, 2).Value.ToDisplayString());
            }
            finally { try { if (File.Exists(path)) File.Delete(path); } catch (Exception caught) { Diagnostics.NoteOnce("error tolerado", caught); } }
        }

        /// <summary>La carga se cancela antes de construir el modelo.</summary>
        private static void TestCancellation()
        {
            Workbook wb = Book();
            wb.Sheets[0].SetNumber(0, 0, 42);
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "cancel-" + Guid.NewGuid().ToString("N") + ".xlsx");
            try
            {
                XlsxIO.Save(wb, path);
                bool cancelled = false;
                try { XlsxIO.Load(path, delegate { return true; }); }
                catch (OperationCanceledException) { cancelled = true; }
                Check("cancelación: carga detenida", "si", cancelled ? "si" : "no");
                Workbook loaded = XlsxIO.Load(path, delegate { return false; });
                Check("cancelación: sin cancelar carga", "42", loaded.Sheets[0].GetCell(0, 0).Value.ToDisplayString());
            }
            finally { try { if (File.Exists(path)) File.Delete(path); } catch (Exception caught) { Diagnostics.NoteOnce("error tolerado", caught); } }
        }

        /// <summary>Un error literal #REF! se conserva al guardar y abrir.</summary>
        private static void TestErrorLiteral()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            s.SetError(0, 0, "#REF!");
            s.SetError(1, 0, "#DIV/0!");
            s.SetInput(2, 0, "=LEN(A1)");
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "err-" + Guid.NewGuid().ToString("N") + ".xlsx");
            try
            {
                XlsxIO.Save(wb, path);
                Workbook loaded = XlsxIO.Load(path);
                Sheet ls = loaded.Sheets[0];
                Check("error REF al abrir", Errors.Ref, ls.GetCell(0, 0).Value.ToDisplayString());
                Check("error DIV0 al abrir", Errors.Div0, ls.GetCell(1, 0).Value.ToDisplayString());
                Check("error REF usado", Errors.Ref, ls.GetCell(2, 0).Value.ToDisplayString());
            }
            finally { try { if (File.Exists(path)) File.Delete(path); } catch (Exception caught) { Diagnostics.NoteOnce("error tolerado", caught); } }
        }

        /// <summary>Regresiones de la auditoría: estilo compartido, cuadrícula y vacíos.</summary>
        private static void TestAuditFixes2()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            CellStyle shared = new CellStyle();
            shared.SetFontName("Arial");
            s.SetStyle(0, 0, shared);
            s.SetStyle(1, 0, shared);
            s.SetInput(0, 0, "1/1/2026");
            Check("estilo compartido intacto", "General", s.GetCell(1, 0).EffectiveStyle.Format.ToString());
            s.SetNumber(2, 0, 5);
            s.SetStyle(2, 0, null);
            Check("numero no se borra al quitar estilo", "5", s.GetCell(2, 0).Value.ToDisplayString());

            Workbook grid = Book();
            grid.Sheets[0].SetNumber(0, 0, 1);
            grid.Sheets[0].ShowGridLines = false;
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "grid-" + Guid.NewGuid().ToString("N") + ".xlsx");
            try
            {
                XlsxIO.Save(grid, path);
                Workbook loaded = XlsxIO.Load(path);
                Check("cuadricula oculta al guardar", "no", loaded.Sheets[0].ShowGridLines ? "si" : "no");
                string again = path + ".2.xlsx";
                XlsxIO.Save(loaded, again);
                Workbook reloaded = XlsxIO.Load(again);
                Check("cuadricula oculta al conservar", "no", reloaded.Sheets[0].ShowGridLines ? "si" : "no");
                try { File.Delete(again); } catch (Exception caught) { Diagnostics.NoteOnce("error tolerado", caught); }
            }
            finally { try { if (File.Exists(path)) File.Delete(path); } catch (Exception caught) { Diagnostics.NoteOnce("error tolerado", caught); } }
        }

        /// <summary>La caché de fuentes se puede liberar por presupuesto.</summary>
        private static void TestFontCache()
        {
            string file = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "segoeui.ttf");
            if (!File.Exists(file)) { Check("cache de fuentes: fuente disponible", "omitida", "omitida"); return; }
            UnicodeFonts.Trim(0);
            TrueTypeFace face = UnicodeFonts.Load(file, false);
            Check("cache de fuentes: carga", "si", face != null ? "si" : "no");
            Check("cache de fuentes: contabiliza", "si", UnicodeFonts.CachedBytes > 0 ? "si" : "no");
            UnicodeFonts.Trim(0);
            Check("cache de fuentes: libera", "0", UnicodeFonts.CachedBytes.ToString());
        }

        /// <summary>Propiedad de estilos: copia al asignar y compartición al cargar.</summary>
        private static void TestStyleOwnership()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            CellStyle plain = new CellStyle();
            plain.SetFontName("Arial");
            s.SetStyle(0, 0, plain);
            s.SetStyle(1, 0, plain);
            plain.SetFontName("Times New Roman");
            Check("estilo ajeno: copia A", "Arial", s.GetCell(0, 0).EffectiveStyle.FontName);
            Check("estilo ajeno: copia B", "Arial", s.GetCell(1, 0).EffectiveStyle.FontName);
            CellStyle shared = new CellStyle();
            shared.SetFontName("Courier New");
            shared.Shared = true;
            s.SetStyle(2, 0, shared);
            s.SetStyle(3, 0, shared);
            Check("estilo compartido: misma instancia", "si",
                ReferenceEquals(s.GetCell(2, 0).Style, s.GetCell(3, 0).Style) ? "si" : "no");
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "own-" + Guid.NewGuid().ToString("N") + ".xlsx");
            try
            {
                XlsxIO.Save(wb, path);
                Workbook loaded = XlsxIO.Load(path);
                Check("estilo compartido al cargar", "si",
                    ReferenceEquals(loaded.Sheets[0].GetCell(2, 0).Style, loaded.Sheets[0].GetCell(3, 0).Style) ? "si" : "no");
            }
            finally { try { if (File.Exists(path)) File.Delete(path); } catch (Exception caught) { Diagnostics.NoteOnce("error tolerado", caught); } }
        }

        /// <summary>Fuzz determinista: ida y vuelta de libros generados al azar.</summary>
        private static void TestFuzzRoundTrip()
        {
            Random random = new Random(20261207);
            int mismatches = 0;
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "fuzz-" + Guid.NewGuid().ToString("N") + ".xlsx");
            try
            {
                for (int round = 0; round < 15; round++)
                {
                    Workbook wb = Book();
                    Sheet s = wb.Sheets[0];
                    int rows = random.Next(1, 40);
                    int cols = random.Next(1, 15);
                    for (int r = 0; r < rows; r++)
                        for (int c = 0; c < cols; c++)
                        {
                            int dice = random.Next(0, 10);
                            if (dice < 4) s.SetNumber(r, c, Math.Round(random.NextDouble() * 2000 - 1000, 3));
                            else if (dice < 7) s.SetTextLiteral(r, c, "texto " + random.Next(0, 50));
                            else if (dice < 8) s.SetError(r, c, random.Next(0, 2) == 0 ? Errors.Ref : Errors.Div0);
                            else if (dice < 9) s.SetNumber(r, c, random.Next(1, 100));
                            if (random.Next(0, 6) == 0)
                            {
                                CellStyle style = new CellStyle();
                                style.SetBold(true);
                                s.SetStyle(r, c, style);
                            }
                        }
                    s.SetInput(0, Math.Min(cols, 20), "=SUM(A1:A" + Math.Max(1, rows) + ")");
                    wb.Recalculate();
                    XlsxIO.Save(wb, path);
                    Workbook loaded = XlsxIO.Load(path);
                    Sheet ls = loaded.Sheets[0];
                    for (int r = 0; r < rows; r++)
                        for (int c = 0; c < cols; c++)
                        {
                            Cell a = s.GetCell(r, c);
                            Cell b = ls.GetCell(r, c);
                            if (a == null || a.Value.Kind == ValueKind.Empty) continue;
                            if (b == null) { mismatches++; continue; }
                            if (a.Value.Kind != b.Value.Kind) { mismatches++; continue; }
                            if (a.Value.Kind == ValueKind.Number && Math.Abs(a.Value.Number - b.Value.Number) > 1e-9) mismatches++;
                            if (a.Value.Kind == ValueKind.Text && a.Value.Text != b.Value.Text) mismatches++;
                            if (a.Value.Kind == ValueKind.Error && a.Value.Error != b.Value.Error) mismatches++;
                        }
                }
                Check("fuzz ida y vuelta: sin diferencias", "0", mismatches.ToString());
            }
            finally { try { if (File.Exists(path)) File.Delete(path); } catch (Exception caught) { Diagnostics.NoteOnce("error tolerado", caught); } }
        }

        /// <summary>El mismo índice de estilo se comparte entre hojas al cargar.</summary>
        private static void TestCrossSheetStyles()
        {
            Workbook wb = Book();
            Sheet a = wb.Sheets[0];
            a.SetNumber(0, 0, 1);
            CellStyle style = new CellStyle();
            style.SetBold(true);
            a.SetStyle(0, 0, style);
            Sheet b = wb.AddSheet("Otra");
            b.SetNumber(0, 0, 2);
            CellStyle same = new CellStyle();
            same.SetBold(true);
            b.SetStyle(0, 0, same);
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "multi-" + Guid.NewGuid().ToString("N") + ".xlsx");
            try
            {
                XlsxIO.Save(wb, path);
                Workbook loaded = XlsxIO.Load(path);
                Check("estilos entre hojas: misma instancia", "si",
                    ReferenceEquals(loaded.Sheets[0].GetCell(0, 0).Style, loaded.Sheets[1].GetCell(0, 0).Style) ? "si" : "no");
            }
            finally { try { if (File.Exists(path)) File.Delete(path); } catch (Exception caught) { Diagnostics.NoteOnce("error tolerado", caught); } }
        }

        /// <summary>Un .xlsm conserva el proyecto VBA al abrir y guardar.</summary>
        private static void TestUpdates()
        {
            Check("update: normaliza", "0.0.171", UpdateService.Normalize("v0.0.171-beta"));
            Check("update: nueva", "si", UpdateService.IsNewer("0.0.171", "0.0.170") ? "si" : "no");
            Check("update: misma", "no", UpdateService.IsNewer("0.0.170", "0.0.170") ? "si" : "no");
            UpdateSettings settings = new UpdateSettings { IntervalDays = 7, AutoCheck = true, LastCheckUtc = DateTime.MinValue };
            Check("update: primera comprobacion", "si", UpdateService.ShouldCheck(settings) ? "si" : "no");
            settings.IntervalDays = 0;
            Check("update: nunca", "no", UpdateService.ShouldCheck(settings) ? "si" : "no");
        }

        private static void TestXlsHyperlink()
        {
            string dir = AppDomain.CurrentDomain.BaseDirectory;
            string fixture = null;
            for (int i = 0; i < 8 && !string.IsNullOrEmpty(dir); i++)
            {
                string candidate = Path.Combine(dir, "tests", "corpus", "hyperlink.xls");
                if (File.Exists(candidate)) { fixture = candidate; break; }
                candidate = Path.Combine(dir, "corpus", "hyperlink.xls");
                if (File.Exists(candidate)) { fixture = candidate; break; }
                dir = Path.GetDirectoryName(dir);
            }
            if (fixture == null) return;
            Workbook wb = FileIO.Open(fixture);
            Cell title = wb.Sheets[0].GetCell(0, 0);
            Check("xls: hipervínculo", "https://example.com/mini", title.Hyperlink);
            Check("xls: texto del vínculo", "Sitio de ejemplo", title.Value.ToDisplayString());
            Check("xls: hipervínculo externo", "no", title.HyperlinkInternal ? "si" : "no");
            Check("xls: número", "42", wb.Sheets[0].GetCell(1, 0).Value.ToDisplayString());
        }

        private static void TestSharedStringNoWarning()
        {
            string dir = AppDomain.CurrentDomain.BaseDirectory;
            string fixture = null;
            for (int i = 0; i < 8 && !string.IsNullOrEmpty(dir); i++)
            {
                string candidate = Path.Combine(dir, "tests", "corpus", "macro-shared-strings.xlsm");
                if (File.Exists(candidate)) { fixture = candidate; break; }
                candidate = Path.Combine(dir, "corpus", "macro-shared-strings.xlsm");
                if (File.Exists(candidate)) { fixture = candidate; break; }
                dir = Path.GetDirectoryName(dir);
            }
            if (fixture == null) return;
            Workbook wb = FileIO.Open(fixture);
            Check("texto compartido: A1", "Mini Excel - Libro de prueba de macros", wb.Sheets[0].GetCell(0, 0).Value.ToDisplayString());
            bool unknown = false;
            foreach (string warning in wb.LoadWarnings)
                if (warning.IndexOf("tipo de celda desconocido", StringComparison.OrdinalIgnoreCase) >= 0) unknown = true;
            Check("texto compartido: sin aviso falso", "si", unknown ? "no" : "si");
            Check("texto compartido: macros", "si", wb.HasMacros ? "si" : "no");
        }

        private static void TestMacroPreservation()
        {
            Workbook wb = Book();
            wb.Sheets[0].SetNumber(0, 0, 42);
            string xlsx = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "m-" + Guid.NewGuid().ToString("N") + ".xlsx");
            string xlsm = Path.ChangeExtension(xlsx, ".xlsm");
            string outPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "mout-" + Guid.NewGuid().ToString("N") + ".xlsm");
            try
            {
                XlsxIO.Save(wb, xlsx);
                MakeMacroPackage(xlsx, xlsm);
                Workbook loaded = FileIO.Open(xlsm);
                Check("xlsm: detecta macros", "si", loaded.HasMacros ? "si" : "no");
                bool warned = false;
                foreach (string warning in loaded.LoadWarnings)
                    if (warning.IndexOf("macro", StringComparison.OrdinalIgnoreCase) >= 0) warned = true;
                Check("xlsm: avisa de macros", "si", warned ? "si" : "no");
                FileIO.Save(loaded, outPath);
                byte[] beforeMacro, afterMacro;
                using (System.IO.Compression.ZipArchive zip = System.IO.Compression.ZipFile.OpenRead(xlsm))
                using (System.IO.Stream stream = zip.GetEntry("xl/vbaProject.bin").Open())
                using (System.IO.MemoryStream memory = new System.IO.MemoryStream())
                {
                    stream.CopyTo(memory);
                    beforeMacro = memory.ToArray();
                }
                using (System.IO.Compression.ZipArchive zip = System.IO.Compression.ZipFile.OpenRead(outPath))
                using (System.IO.Stream stream = zip.GetEntry("xl/vbaProject.bin").Open())
                using (System.IO.MemoryStream memory = new System.IO.MemoryStream())
                {
                    stream.CopyTo(memory);
                    afterMacro = memory.ToArray();
                }
                bool sameMacro = beforeMacro.Length == afterMacro.Length;
                for (int i = 0; sameMacro && i < beforeMacro.Length; i++)
                    if (beforeMacro[i] != afterMacro[i]) sameMacro = false;
                Check("xlsm: conserva bytes VBA", "si", sameMacro ? "si" : "no");
                byte[] beforeSignature, afterSignature;
                using (System.IO.Compression.ZipArchive zip = System.IO.Compression.ZipFile.OpenRead(xlsm))
                using (System.IO.Stream stream = zip.GetEntry("xl/vbaProjectSignature.bin").Open())
                using (System.IO.MemoryStream memory = new System.IO.MemoryStream())
                { stream.CopyTo(memory); beforeSignature = memory.ToArray(); }
                using (System.IO.Compression.ZipArchive zip = System.IO.Compression.ZipFile.OpenRead(outPath))
                using (System.IO.Stream stream = zip.GetEntry("xl/vbaProjectSignature.bin").Open())
                using (System.IO.MemoryStream memory = new System.IO.MemoryStream())
                { stream.CopyTo(memory); afterSignature = memory.ToArray(); }
                bool sameSignature = beforeSignature.Length == afterSignature.Length;
                for (int i = 0; sameSignature && i < beforeSignature.Length; i++)
                    if (beforeSignature[i] != afterSignature[i]) sameSignature = false;
                Check("xlsm: conserva bytes de firma", "si", sameSignature ? "si" : "no");
                bool refused = false;
                try { FileIO.Save(loaded, Path.ChangeExtension(outPath, ".xlsx")); }
                catch (Exception) { refused = true; }
                Check("xlsm: rechaza guardar como xlsx", "si", refused ? "si" : "no");
            }
            finally
            {
                try { if (File.Exists(xlsx)) File.Delete(xlsx); } catch (Exception caught) { Diagnostics.NoteOnce("error tolerado", caught); }
                try { if (File.Exists(xlsm)) File.Delete(xlsm); } catch (Exception caught) { Diagnostics.NoteOnce("error tolerado", caught); }
                try { if (File.Exists(outPath)) File.Delete(outPath); } catch (Exception caught) { Diagnostics.NoteOnce("error tolerado", caught); }
            }
        }

        /// <summary>Añade un vbaProject.bin mínimo a un .xlsx para probar la conservación.</summary>
        private static void MakeMacroPackage(string source, string target)
        {
            byte[] macro = new byte[] { 0xCC, 0x61, 0x00, 0x00 };
            using (System.IO.Compression.ZipArchive input = System.IO.Compression.ZipFile.OpenRead(source))
            using (System.IO.FileStream fs = System.IO.File.Create(target))
            using (System.IO.Compression.ZipArchive output = new System.IO.Compression.ZipArchive(fs, System.IO.Compression.ZipArchiveMode.Create))
            {
                foreach (System.IO.Compression.ZipArchiveEntry entry in input.Entries)
                {
                    System.IO.Compression.ZipArchiveEntry created = output.CreateEntry(entry.FullName);
                    using (System.IO.Stream from = entry.Open())
                    using (System.IO.Stream to = created.Open())
                    {
                        if (entry.FullName == "[Content_Types].xml")
                        {
                            using (System.IO.StreamReader reader = new System.IO.StreamReader(from))
                            using (System.IO.StreamWriter writer = new System.IO.StreamWriter(to))
                                writer.Write(reader.ReadToEnd().Replace("</Types>",
                                    "<Override PartName=\"/xl/vbaProject.bin\" ContentType=\"application/vnd.ms-office.vbaProject\"/></Types>"));
                        }
                        else if (entry.FullName == "xl/_rels/workbook.xml.rels")
                        {
                            using (System.IO.StreamReader reader = new System.IO.StreamReader(from))
                            using (System.IO.StreamWriter writer = new System.IO.StreamWriter(to))
                                writer.Write(reader.ReadToEnd().Replace("</Relationships>",
                                    "<Relationship Id=\"rIdVba\" Type=\"http://schemas.microsoft.com/office/2006/relationships/vbaProject\" Target=\"vbaProject.bin\"/></Relationships>"));
                        }
                        else from.CopyTo(to);
                    }
                }
                System.IO.Compression.ZipArchiveEntry macroEntry = output.CreateEntry("xl/vbaProject.bin");
                using (System.IO.Stream to = macroEntry.Open()) to.Write(macro, 0, macro.Length);
                byte[] signature = new byte[] { 0x01, 0x02, 0x03, 0x04 };
                System.IO.Compression.ZipArchiveEntry signatureEntry = output.CreateEntry("xl/vbaProjectSignature.bin");
                using (System.IO.Stream to = signatureEntry.Open()) to.Write(signature, 0, signature.Length);
            }
        }

        /// <summary>Grabador de acciones: reproducir, persistir y no grabar al reproducir.</summary>
        private static void TestActions()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            ActionRecorder recorder = new ActionRecorder();
            recorder.Start();
            s.SetInput(2, 0, "9");
            recorder.RecordValues(s, 2, 0, 2, 0);
            CellStyle bold = new CellStyle();
            bold.SetBold(true);
            s.SetStyle(0, 0, bold);
            recorder.RecordStyle(s, 0, 0, 0, 0);
            s.SetColWidth(1, 140);
            recorder.RecordColumnWidth(s, 1, 140);
            recorder.Stop();
            Check("acciones: tres pasos", "3", recorder.Steps.Count.ToString());
            Workbook target = Book();
            string error;
            int applied = recorder.Run(target, out error);
            Sheet ts = target.Sheets[0];
            Check("acciones: aplicadas", "3", applied.ToString());
            Check("acciones: valor", "9", ts.GetCell(2, 0).Value.ToDisplayString());
            Check("acciones: estilo", "si", ts.GetCell(0, 0).EffectiveStyle.Bold ? "si" : "no");
            Check("acciones: ancho", "140", ((int)ts.GetColWidth(1)).ToString());
            Check("acciones: sin error", "", error ?? "");
            string basePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "act-" + Guid.NewGuid().ToString("N"));
            try
            {
                recorder.Save(basePath);
                ActionRecorder reloaded = new ActionRecorder();
                reloaded.Load(basePath);
                Check("acciones: guardar y cargar", "3", reloaded.Steps.Count.ToString());
                string limitPath = basePath + "-limit";
                File.WriteAllText(limitPath + ".mxactions.xml",
                    "<Actions><Action kind=\"Values\" sheet=\"Hoja1\" r1=\"0\" c1=\"0\" r2=\"100000\" c2=\"100000\" payload=\"x\" /></Actions>");
                ActionRecorder limited = new ActionRecorder();
                limited.Load(limitPath);
                Check("acciones: límite de celdas al cargar", "0", limited.Steps.Count.ToString());
                try { File.Delete(limitPath + ".mxactions.xml"); } catch (Exception caught) { Diagnostics.NoteOnce("error tolerado", caught); }
            }
            finally
            {
                try { File.Delete(basePath + ".mxactions.xml"); } catch (Exception caught) { Diagnostics.NoteOnce("error tolerado", caught); }
            }
            recorder.Start();
            recorder.Run(target, out error);
            recorder.Stop();
            Check("acciones: no graba al reproducir", "0", recorder.Steps.Count.ToString());
            Workbook textSource = Book();
            textSource.Sheets[0].SetTextLiteral(5, 0, "=1+1");
            ActionRecorder textRecorder = new ActionRecorder();
            textRecorder.Start();
            textRecorder.RecordValues(textSource.Sheets[0], 5, 0, 5, 0);
            textRecorder.Stop();
            Workbook textTarget = Book();
            textRecorder.Run(textTarget, out error);
            Check("acciones: conserva texto con =", "=1+1", textTarget.Sheets[0].GetCell(5, 0).Value.ToDisplayString());
        }

        /// <summary>Funciones añadidas de la lista de auditoría.</summary>
        private static void TestAuditFunctions()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            s.SetInput(0, 0, "=FACTDOUBLE(7)");
            s.SetInput(1, 0, "=FACTDOUBLE(6)");
            s.SetInput(2, 0, "=GAUSS(1)");
            s.SetInput(3, 0, "=BIN2HEX(1111111111)");
            s.SetInput(4, 0, "=BIN2HEX(1111;8)");
            s.SetInput(5, 0, "=BIN2OCT(1111111111)");
            s.SetInput(6, 0, "=ASC(\"ＡＢＣ１２３\")");
            s.SetInput(7, 0, "=ISFORMULA(A1)");
            s.SetInput(8, 0, "=ISFORMULA(B9)");
            s.SetInput(9, 0, "=MUNIT(2)");
            s.SetInput(15, 0, "=HEX2OCT(\"FFFFFFFFFF\")");
            s.SetInput(16, 0, "=OCT2HEX(\"7777777777\")");
            s.SetInput(17, 0, "=HEX2OCT(\"1F\")");
            s.SetInput(30, 0, "=PERCENTRANK({1;2;3};2)");
            s.SetInput(31, 0, "=VARA(1;2)");
            s.SetInput(32, 0, "=ISNONTEXT(\"x\")");
            wb.Recalculate();
            Check("factdouble 7", "105", s.GetCell(0, 0).Value.ToDisplayString());
            Check("factdouble 6", "48", s.GetCell(1, 0).Value.ToDisplayString());
            Check("gauss", "0,3413447461", s.GetCell(2, 0).Value.ToDisplayString());
            Check("bin2hex negativo", "FFFFFFFFFF", s.GetCell(3, 0).Value.ToDisplayString());
            Check("bin2hex lugares", "0000000F", s.GetCell(4, 0).Value.ToDisplayString());
            Check("bin2oct negativo", "7777777777", s.GetCell(5, 0).Value.ToDisplayString());
            Check("asc", "ABC123", s.GetCell(6, 0).Value.ToDisplayString());
            Check("esformula si", "VERDADERO", s.GetCell(7, 0).Value.ToDisplayString());
            Check("esformula no", "FALSO", s.GetCell(8, 0).Value.ToDisplayString());
            Check("munit 2x2", "1", s.GetCell(9, 0).Value.ToDisplayString());
            Check("munit esquina", "0", s.GetCell(9, 1).Value.ToDisplayString());
            Check("hex2oct negativo", "7777777777", s.GetCell(15, 0).Value.ToDisplayString());
            Check("oct2hex negativo", "FFFFFFFFFF", s.GetCell(16, 0).Value.ToDisplayString());
            Check("hex2oct simple", "37", s.GetCell(17, 0).Value.ToDisplayString());
            Check("percentrank", "0,5", s.GetCell(30, 0).Value.ToDisplayString());
            Check("vara", "0,5", s.GetCell(31, 0).Value.ToDisplayString());
            Check("isnontext", "FALSO", s.GetCell(32, 0).Value.ToDisplayString());
        }

        /// <summary>Toda función del catálogo debe tener ficha de ayuda.</summary>
        private static void TestHelpCoverage()
        {
            int missing = 0;
            foreach (string line in Builtins.CatalogLines())
            {
                string canonical = line;
                int cut = line.IndexOf("   (", StringComparison.Ordinal);
                if (cut > 0) canonical = line.Substring(0, cut);
                string signature, description, category;
                if (!FunctionHelp.TryGet(canonical, out signature, out description, out category)) missing++;
            }
            Check("ayuda: todas las funciones tienen ficha", "0", missing.ToString());
        }

        /// <summary>Comparativa automática: la cobertura por categoría no puede bajar.</summary>
        private static void TestCrbV8NoTemp()
        {
            string dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "crb-mem-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            string crb = Path.Combine(dir, "mem.crb");
            try
            {
                Workbook wb = Book();
                wb.Sheets[0].SetNumber(0, 0, 42);
                FileIO.SaveNative(wb, crb);
                Check("crb v8: sin temporal al guardar", "0",
                    Directory.GetFiles(dir, "~minicell-crb-*.xlsx").Length.ToString());
                Workbook loaded = FileIO.LoadNative(crb);
                Check("crb v8: carga en memoria", "42", loaded.Sheets[0].GetCell(0, 0).Value.ToDisplayString());
                Check("crb v8: sin temporal al abrir", "0",
                    Directory.GetFiles(dir, "~minicell-crb-load-*.xlsx").Length.ToString());
            }
            finally
            {
                try { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
                catch (Exception caught) { Diagnostics.NoteOnce("limpieza de prueba crb", caught); }
            }
        }
        private static void TestLocalization()
        {
            Check("idiomas: catálogo de 20", "20", Loc.Languages.Length.ToString());
            int missingFiles = 0;
            foreach (LanguageInfo info in Loc.Languages)
                if (!File.Exists(Path.Combine(Loc.LanguagesDirectory, info.Code + ".json"))) missingFiles++;
            Check("idiomas: archivos de catálogo", "0", missingFiles.ToString());
            JavaScriptSerializer languageJson = new JavaScriptSerializer();
            Dictionary<string, string> baseCatalog = languageJson.Deserialize<Dictionary<string, string>>(
                File.ReadAllText(Path.Combine(Loc.LanguagesDirectory, "en.json"), Encoding.UTF8));
            int missingKeys = 0;
            foreach (LanguageInfo info in Loc.Languages)
            {
                Dictionary<string, string> catalog = languageJson.Deserialize<Dictionary<string, string>>(
                    File.ReadAllText(Path.Combine(Loc.LanguagesDirectory, info.Code + ".json"), Encoding.UTF8));
                foreach (string key in baseCatalog.Keys) if (!catalog.ContainsKey(key)) missingKeys++;
            }
            Check("idiomas: catálogos completos", "0", missingKeys.ToString());
            int spacedKeys = 0;
            foreach (string key in baseCatalog.Keys) if (key != key.Trim()) spacedKeys++;
            Check("idiomas: claves sin espacios extremos", "0", spacedKeys.ToString());
            Loc.SetLanguage("en", false);
            Check("idiomas: inglés", "File", Loc.T("Archivo"));
            Check("idiomas: inglés inicio", "Home", Loc.T("Inicio"));
            Check("idiomas: fallback de clave", "clave-inexistente", Loc.T("clave-inexistente"));
            Check("idiomas: inglés menú completo", "Save with password...", Loc.T("Guardar con contraseña..."));
            Loc.SetLanguage("ar", false);
            Check("idiomas: árabe pestaña", "ملف", Loc.T("Archivo"));
            Check("idiomas: árabe ribbon", "لصق", Loc.T("Pegar"));
            Check("idiomas: árabe hoja", "ورقة1", Loc.T("Hoja1"));
            Loc.SetLanguage("ko", false);
            Check("idiomas: coreano pestaña", "파일", Loc.T("Archivo"));
            Check("idiomas: coreano cinta", "붙여넣기", Loc.T("Pegar"));
            Check("idiomas: coreano menú", "암호를 사용하여 저장...", Loc.T("Guardar con contraseña..."));
            Check("idiomas: coreano hoja", "시트1", Loc.T("Hoja1"));
            Check("idiomas: coreano buscar", "찾기:", Loc.T("Buscar:"));
            Loc.SetLanguage("de", false);
            Check("idiomas: alemán aplicar", "Anwenden", Loc.T("Aplicar"));
            Check("idiomas: alemán buscar", "Suchen:", Loc.T("Buscar:"));
            Loc.SetLanguage("fr", false);
            Check("idiomas: francés formato", "Format de cellule", Loc.T("Formato de celdas"));
            Check("idiomas: francés filtro", "Contient", Loc.T("Contiene"));
            Check("idiomas: francés separador", "Tabulation", Loc.T("Tabulador"));
            Check("idiomas: francés regla", "Est supérieur à", Loc.T("Es mayor que"));
            Check("idiomas: francés gráfico", "Colonnes", Loc.T("Columnas"));
            Check("idiomas: francés tipo gráfico", "Type :", Loc.T("Tipo:"));
            Check("idiomas: francés PDF", "Exporter au format PDF", Loc.T("Exportar a PDF"));
            Check("idiomas: francés hoja activa", "Feuille active", Loc.T("Hoja activa"));
            Check("idiomas: francés actualización", "Mises à jour de Mini Cell", Loc.T("Actualizaciones de Mini Cell"));
            Check("idiomas: francés buscar ahora", "Vérifier maintenant", Loc.T("Buscar ahora"));
            Check("idiomas: francés campo calculado", "Champ calculé", Loc.T("Campo calculado"));
            Check("idiomas: francés tabla dinámica", "Champ de ligne", Loc.T("Campo de fila"));
            Check("idiomas: francés acciones", "Enregistreur d'actions", Loc.T("Grabador de acciones"));
            Check("idiomas: francés ejecutar", "Exécuter", Loc.T("Ejecutar"));
            Check("idiomas: francés cargando", "Ouverture du classeur…", Loc.T("Abriendo el libro…"));
            Check("idiomas: francés tamaño", "Vérification de la taille du classeur…", Loc.T("Comprobando el tamaño del libro…"));
            Check("idiomas: francés ayuda", "Aide de Mini Cell", Loc.T("Ayuda de Mini Cell"));
            Check("idiomas: francés atajos", "Raccourcis clavier", Loc.T("Atajos de teclado"));
            Check("idiomas: francés archivo no encontrado", "Fichier introuvable :\n{0}", Loc.T("No se encontró el archivo:\n{0}"));
            Check("idiomas: francés contraseña vacía", "Le mot de passe ne peut pas être vide.", Loc.T("La contraseña no puede estar vacía."));
            Check("idiomas: francés compatibilidad", "formule non reconnue", Loc.T("fórmula no reconocida"));
            Check("idiomas: francés impresión", "Imprimer", Loc.T("Imprimir"));
            Check("idiomas: francés vista previa", "Aperçu avant impression - Mini Cell", Loc.T("Vista previa de impresión - Mini Cell"));
            Check("idiomas: francés renombrar hoja", "Renommer...", Loc.T("Cambiar nombre..."));
            Check("idiomas: francés acerca de", "À propos de Mini Cell", Loc.T("Acerca de Mini Cell"));
            Check("idiomas: francés compatibilidad UI", "Avertissements de compatibilité", Loc.T("Avisos de compatibilidad"));
            Loc.SetLanguage("en", false);
            Check("idiomas: ayuda EN", "True", HelpContent.Shortcuts().StartsWith("FILE").ToString());
            Loc.SetLanguage("pt", false);
            Check("idiomas: ajuda PT", "True", HelpContent.Shortcuts().StartsWith("ARQUIVO").ToString());
            Loc.SetLanguage("fr", false);
            Check("idiomas: aide FR", "True", HelpContent.Shortcuts().StartsWith("FICHIER").ToString());
            Loc.SetLanguage("de", false);
            Check("idiomas: Hilfe DE", "True", HelpContent.Shortcuts().StartsWith("DATEI").ToString());
            Loc.SetLanguage("it", false);
            Check("idiomas: aiuto IT", "True", HelpContent.Shortcuts().StartsWith("FILE").ToString());
            Loc.SetLanguage("id", false);
            Check("idiomas: bantuan ID", "True", HelpContent.Shortcuts().StartsWith("BERKAS").ToString());
            Loc.SetLanguage("nl", false);
            Check("idiomas: hulp NL", "True", HelpContent.Shortcuts().StartsWith("BESTAND").ToString());
            Loc.SetLanguage("pl", false);
            Check("idiomas: pomoc PL", "True", HelpContent.Shortcuts().StartsWith("PLIK").ToString());
            Loc.SetLanguage("zh-CN", false);
            Check("idiomas: ayuda ZH", "True", HelpContent.Shortcuts().StartsWith("文件").ToString());
            Loc.SetLanguage("ja", false);
            Check("idiomas: ヘルプ JA", "True", HelpContent.Shortcuts().StartsWith("ファイル").ToString());
            Loc.SetLanguage("ko", false);
            Check("idiomas: 도움말 KO", "True", HelpContent.Shortcuts().StartsWith("파일").ToString());
            Loc.SetLanguage("ru", false);
            Check("idiomas: справка RU", "True", HelpContent.Shortcuts().StartsWith("ФАЙЛ").ToString());
            Loc.SetLanguage("tr", false);
            Check("idiomas: yardım TR", "True", HelpContent.Shortcuts().StartsWith("DOSYA").ToString());
            Loc.SetLanguage("vi", false);
            Check("idiomas: trợ giúp VI", "True", HelpContent.Shortcuts().StartsWith("TỆP").ToString());
            Loc.SetLanguage("uk", false);
            Check("idiomas: довідка UK", "True", HelpContent.Shortcuts().StartsWith("ФАЙЛ").ToString());
            Loc.SetLanguage("bn", false);
            Check("idiomas: সহায়তা BN", "True", HelpContent.Shortcuts().StartsWith("ফাইল").ToString());
            Loc.SetLanguage("ar", false);
            Check("idiomas: مساعدة AR", "True", HelpContent.Shortcuts().StartsWith("ملف").ToString());
            Loc.SetLanguage("fa", false);
            Check("idiomas: راهنما FA", "True", HelpContent.Shortcuts().StartsWith("فایل").ToString());
            Loc.SetLanguage("hi", false);
            Check("idiomas: सहायता HI", "True", HelpContent.Shortcuts().StartsWith("फ़ाइल").ToString());
            Loc.SetLanguage("es", false);
            Check("idiomas: ayuda ES", "True", HelpContent.Shortcuts().StartsWith("ARCHIVO").ToString());
            Loc.SetLanguage("en", false);
            string fsig, fdesc, fcat;
            FunctionHelp.TryGet("SUM", out fsig, out fdesc, out fcat);
            Check("idiomas: ficha EN funct", "Sum of numbers.", fdesc ?? "");
            Loc.SetLanguage("es", false);
            int untranslatedCore = 0;
            foreach (LanguageInfo info in Loc.Languages)
            {
                Loc.SetLanguage(info.Code, false);
                if (string.IsNullOrEmpty(Loc.T("Aceptar"))) untranslatedCore++;
            }
            Check("idiomas: núcleo traducido", "0", untranslatedCore.ToString());
            Loc.SetLanguage("es", false);
            Loc.SetLanguage("fr", false);
            Check("idiomas: categoría función", "Mathématiques", Loc.T("Matemáticas"));
            Loc.SetLanguage("es", false);
            int missingFichas = 0;
            foreach (LanguageInfo info in Loc.Languages)
            {
                Loc.SetLanguage(info.Code, false);
                string s, d, c;
                if (!FunctionHelp.TryGet("SUM", out s, out d, out c) || string.IsNullOrWhiteSpace(d) || !s.StartsWith("SUM(")) missingFichas++;
            }
            Check("idiomas: fichas en 20 idiomas", "0", missingFichas.ToString());
            string merged = Loc.MergeLanguageSetting("{\"theme\":\"dark\",\"uiLanguage\":\"es\",\"count\":3}", "fr");
            Check("idiomas: conserva ajustes", "True", (merged.Contains("\"theme\":\"dark\"") && merged.Contains("\"uiLanguage\":\"fr\"") && merged.Contains("\"count\":3")).ToString());
            Check("idiomas: zh-TW no simplificado", "False", (Loc.Find("zh-TW") != null).ToString());
            Check("idiomas: zh-Hans simplificado", "zh-CN", Loc.Find("zh-Hans") == null ? "" : Loc.Find("zh-Hans").Code);
            string projectRoot = Environment.CurrentDirectory;
            for (int up = 0; projectRoot != null && up < 6; up++)
            {
                if (Directory.Exists(Path.Combine(projectRoot, "src")) &&
                    Directory.Exists(Path.Combine(projectRoot, "Languages"))) break;
                DirectoryInfo parent = Directory.GetParent(projectRoot);
                projectRoot = parent == null ? null : parent.FullName;
            }
            if (projectRoot != null)
            {
                HashSet<string> enKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                Dictionary<string, string> enCatalog = languageJson.Deserialize<Dictionary<string, string>>(
                    File.ReadAllText(Path.Combine(Loc.LanguagesDirectory, "en.json"), Encoding.UTF8));
                foreach (string key in enCatalog.Keys) enKeys.Add(key);
                Regex locCall = new Regex(@"Loc\.(?:T|F)\(\s*""((?:[^""\\]|\\.)*)""", RegexOptions.Compiled);
                int missingCodeKeys = 0;
                foreach (string file in Directory.GetFiles(Path.Combine(projectRoot, "src"), "*.cs"))
                {
                    if (string.Equals(Path.GetFileName(file), "SelfTest.cs", StringComparison.OrdinalIgnoreCase)) continue;
                    string code = File.ReadAllText(file, Encoding.UTF8);
                    foreach (Match call in locCall.Matches(code))
                    {
                        string key = Regex.Unescape(call.Groups[1].Value);
                        if (!enKeys.Contains(key)) missingCodeKeys++;
                    }
                }
                Check("idiomas: claves usadas por el código", "0", missingCodeKeys.ToString());
                int markerErrors = 0; int emptyValues = 0;
                foreach (LanguageInfo info in Loc.Languages)
                {
                    Dictionary<string, string> catalog = languageJson.Deserialize<Dictionary<string, string>>(
                        File.ReadAllText(Path.Combine(Loc.LanguagesDirectory, info.Code + ".json"), Encoding.UTF8));
                    foreach (KeyValuePair<string, string> pair in catalog)
                    {
                        if (string.IsNullOrEmpty(pair.Value)) emptyValues++;
                        foreach (Match marker in Regex.Matches(pair.Key, @"\{[0-9]+\}"))
                            if (pair.Value == null || !pair.Value.Contains(marker.Value)) markerErrors++;
                    }
                }
                Check("idiomas: marcadores de formato", "0", markerErrors.ToString());
                Check("idiomas: valores no vacíos", "0", emptyValues.ToString());
            }
            string originalWarning = "Hoja «Hoja1» celda C2 tiene un valor numérico no válido; se conservó como texto.";
            Loc.SetLanguage("fr", false);
            string translatedWarning = LoadWarningText.Translate(originalWarning);
            Check("idiomas: aviso de carga", "True", (translatedWarning != originalWarning && translatedWarning.Contains("C2")).ToString());
            string bigWarning = "Libro grande: 1 000 celdas. La carga puede usar varios cientos de MB y tardar unos segundos.";
            string translatedBig = LoadWarningText.Translate(bigWarning);
            Check("idiomas: aviso grande", "True", (translatedBig != bigWarning && translatedBig.Contains("1 000")).ToString());
            Loc.SetLanguage("ar", false);
            Check("idiomas: compatibilidad AR", "تحذيرات التوافق", Loc.T("Avisos de compatibilidad"));
            string arabicWarning = LoadWarningText.Translate(originalWarning);
            Check("idiomas: aviso de carga AR", "True", (arabicWarning != originalWarning && arabicWarning.Contains("C2")).ToString());
            string arabicStats = Loc.T("Recuento: {0}");
            Check("idiomas: estadísticas árabes", "True", (!arabicStats.StartsWith("Recuento") && arabicStats.Contains("{0}")).ToString());
            Loc.SetLanguage("es", false);
            Check("idiomas: ayuda multilínea", "True", (HelpContent.Shortcuts().IndexOf(Environment.NewLine) >= 0).ToString());
            int visibleFunctions = 0;
            using (HelpDialog helpDialog = new HelpDialog(1)) visibleFunctions = helpDialog.FunctionItemCount;
            Check("ayuda: funciones listadas", "True", (visibleFunctions > 400).ToString());
            Loc.SetLanguage("ar", false);
            using (Form rtlForm = new Form())
            {
                rtlForm.ClientSize = new Size(400, 300);
                Button rtlButton = new Button();
                rtlButton.SetBounds(10, 10, 80, 30);
                Label rtlLabel = new Label();
                rtlLabel.SetBounds(10, 50, 80, 20);
                rtlLabel.TextAlign = ContentAlignment.MiddleLeft;
                rtlForm.Controls.Add(rtlButton);
                rtlForm.Controls.Add(rtlLabel);
                Loc.Apply(rtlForm);
                Check("rtl: formulario", "Yes", rtlForm.RightToLeft.ToString());
                Check("rtl: botón espejado", "310", rtlButton.Left.ToString());
                Check("rtl: etiqueta espejada", "MiddleRight", rtlLabel.TextAlign.ToString());
            }
            Loc.SetLanguage("es", false);
        }
        private static void TestFunctionAritySmoke()
        {
            Workbook wb = Book();
            Sheet sheet = wb.Sheets[0];
            int crashes = 0;
            foreach (string line in Builtins.CatalogLines())
            {
                string name = line;
                int cut = line.IndexOf("   (", StringComparison.Ordinal);
                if (cut > 0) name = line.Substring(0, cut);
                foreach (string formula in new string[] { "=" + name + "()", "=" + name + "(1;2)" })
                {
                    try
                    {
                        sheet.SetInput(0, 0, formula);
                        wb.Recalculate();
                    }
                    catch (Exception ex)
                    {
                        crashes++;
                        if (crashes <= 5) _failures.Add("función " + name + ": " + ex.GetType().Name + ": " + ex.Message);
                    }
                }
            }
            Check("funciones: aridad 0/2 sin excepción", "0", crashes.ToString());
        }
        private static void TestFunctionCoverage()
        {
            Dictionary<string, int> counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            int total = 0;
            foreach (string line in Builtins.CatalogLines())
            {
                string canonical = line;
                int cut = line.IndexOf("   (", StringComparison.Ordinal);
                if (cut > 0) canonical = line.Substring(0, cut);
                total++;
                string signature, description, category;
                if (!FunctionHelp.TryGet(canonical, out signature, out description, out category)) category = "Otras";
                string group = Group(category);
                int count;
                counts.TryGetValue(group, out count);
                counts[group] = count + 1;
            }
            int engineering; counts.TryGetValue("Ingenieria", out engineering);
            int statistics; counts.TryGetValue("Estadistica", out statistics);
            int mathematics; counts.TryGetValue("Matematicas", out mathematics);
            int financial; counts.TryGetValue("Financieras", out financial);
            int matrix; counts.TryGetValue("Matriz", out matrix);
            int text; counts.TryGetValue("Texto", out text);
            int info; counts.TryGetValue("Informacion", out info);
            int dates; counts.TryGetValue("Fecha", out dates);
            int lookup; counts.TryGetValue("Busqueda", out lookup);
            int logic; counts.TryGetValue("Logica", out logic);
            int database; counts.TryGetValue("Base de datos", out database);
            int complex; counts.TryGetValue("Complejos", out complex);
            Check("cobertura total >= 457", "si", total >= 457 ? "si" : "no (" + total + ")");
            Check("cobertura ingenieria >= 26", "si", engineering >= 26 ? "si" : "no (" + engineering + ")");
            Check("cobertura estadistica >= 100", "si", statistics >= 100 ? "si" : "no (" + statistics + ")");
            Check("cobertura matematicas >= 80", "si", mathematics >= 80 ? "si" : "no (" + mathematics + ")");
            Check("cobertura financieras >= 40", "si", financial >= 40 ? "si" : "no (" + financial + ")");
            Check("cobertura matrices >= 25", "si", matrix >= 25 ? "si" : "no (" + matrix + ")");
            Check("cobertura texto >= 40", "si", text >= 40 ? "si" : "no (" + text + ")");
            Check("cobertura informacion >= 18", "si", info >= 18 ? "si" : "no (" + info + ")");
            Check("cobertura fechas >= 20", "si", dates >= 20 ? "si" : "no (" + dates + ")");
            Check("cobertura busqueda >= 15", "si", lookup >= 15 ? "si" : "no (" + lookup + ")");
            Check("cobertura logica >= 10", "si", logic >= 10 ? "si" : "no (" + logic + ")");
            Check("cobertura base de datos >= 10", "si", database >= 10 ? "si" : "no (" + database + ")");
            Check("cobertura complejos >= 30", "si", complex >= 30 ? "si" : "no (" + complex + ")");
        }

        private static string Group(string category)
        {
            if (category.StartsWith("Matem", StringComparison.OrdinalIgnoreCase)) return "Matematicas";
            if (category.StartsWith("Matriz", StringComparison.OrdinalIgnoreCase)) return "Matriz";
            if (category.StartsWith("Estad", StringComparison.OrdinalIgnoreCase)) return "Estadistica";
            if (category.StartsWith("Ingen", StringComparison.OrdinalIgnoreCase)) return "Ingenieria";
            if (category.StartsWith("Inform", StringComparison.OrdinalIgnoreCase)) return "Informacion";
            if (category.StartsWith("Base de datos", StringComparison.OrdinalIgnoreCase)) return "Base de datos";
            if (category.StartsWith("B", StringComparison.OrdinalIgnoreCase)) return "Busqueda";
            if (category.StartsWith("L", StringComparison.OrdinalIgnoreCase)) return "Logica";
            if (category.StartsWith("Fecha", StringComparison.OrdinalIgnoreCase)) return "Fecha";
            if (category.StartsWith("Financ", StringComparison.OrdinalIgnoreCase)) return "Financieras";
            if (category.StartsWith("Texto", StringComparison.OrdinalIgnoreCase)) return "Texto";
            if (category.StartsWith("Complej", StringComparison.OrdinalIgnoreCase)) return "Complejos";
            return category;
        }

        /// <summary>Pendientes de auditoría: dígitos árabes, unidades y PDF/A.</summary>
        private static void TestPendingAudit()
        {
            string visual = TextShaper.Prepare("\u0639" + "123" + "\u0631");
            Check("arabe: digitos en orden", "si", visual.IndexOf("123", StringComparison.Ordinal) >= 0 ? "si" : "no");
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            s.SetInput(0, 0, "=CONVERT(1;\"N\";\"lbf\")");
            s.SetInput(1, 0, "=CONVERT(1;\"byte\";\"bit\")");
            s.SetInput(2, 0, "=CONVERT(1;\"bar\";\"Pa\")");
            s.SetInput(3, 0, "=CONVERT(1;\"yd3\";\"m3\")");
            wb.Recalculate();
            CheckClose("convert fuerza", 0.2248089431, s.GetCell(0, 0).Value, 1e-6);
            CheckClose("convert informacion", 8, s.GetCell(1, 0).Value, 1e-9);
            CheckClose("convert presion", 100000, s.GetCell(2, 0).Value, 1e-6);
            CheckClose("convert volumen", 0.764554858, s.GetCell(3, 0).Value, 1e-6);
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "pdfa-" + Guid.NewGuid().ToString("N") + ".pdf");
            try
            {
                s.SetTextLiteral(5, 0, "Informe");
                PdfExport.Export(wb, new Sheet[] { s }, path, false);
                string text = System.Text.Encoding.ASCII.GetString(File.ReadAllBytes(path));
                string iccPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System),
                    "spool\\drivers\\color\\sRGB Color Space Profile.icm");
                bool hasIcc = File.Exists(iccPath);
                string expectedPdfA = hasIcc ? "si" : "no";
                Check("pdf: metadatos PDF/A", expectedPdfA, text.IndexOf("pdfaid:part", StringComparison.Ordinal) >= 0 ? "si" : "no");
                Check("pdf: intent de salida", expectedPdfA, text.IndexOf("OutputIntent", StringComparison.Ordinal) >= 0 ? "si" : "no");
            }
            finally { try { if (File.Exists(path)) File.Delete(path); } catch (Exception caught) { Diagnostics.NoteOnce("error tolerado", caught); } }
        }

        /// <summary>Límites de imagen y estimación sin confiar en la dimensión.</summary>
        private static void TestFileSafety()
        {
            Check("limite pixeles por imagen", "8000000", XlsxIO.ImagePixelLimit.ToString());
            Check("limite imagenes por hoja", "100", XlsxIO.ImagesPerSheetLimit.ToString());
            Check("limite pixeles totales", "40000000", XlsxIO.TotalImagePixelLimit.ToString());
            Check("formato nativo v8", "8", FileIO.NativeFormatVersion.ToString());
            Uri uri;
            Check("update: https github", "si", UpdateService.IsAllowedReleaseUrl("https://github.com/JDSEIKA/mini-cell/releases/tag/v1.0.0", out uri) ? "si" : "no");
            Check("update: rechaza file", "no", UpdateService.IsAllowedReleaseUrl("file:///C:/Windows/System32/calc.exe", out uri) ? "si" : "no");
            Check("update: rechaza otro host", "no", UpdateService.IsAllowedReleaseUrl("https://evil.example/x", out uri) ? "si" : "no");
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            for (int r = 0; r < 100; r++)
                for (int c = 0; c < 10; c++)
                    s.SetNumber(r, c, r + c);
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "fake-" + Guid.NewGuid().ToString("N") + ".xlsx");
            try
            {
                XlsxIO.Save(wb, path);
                string fake = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "fake2-" + Guid.NewGuid().ToString("N") + ".xlsx");
                try
                {
                    using (System.IO.Compression.ZipArchive input = System.IO.Compression.ZipFile.OpenRead(path))
                    using (System.IO.Compression.ZipArchive output = System.IO.Compression.ZipFile.Open(fake, System.IO.Compression.ZipArchiveMode.Create))
                    {
                        foreach (System.IO.Compression.ZipArchiveEntry entry in input.Entries)
                        {
                            System.IO.Compression.ZipArchiveEntry created = output.CreateEntry(entry.FullName);
                            using (System.IO.Stream from = entry.Open())
                            using (System.IO.Stream to = created.Open())
                            {
                                if (entry.FullName == "xl/worksheets/sheet1.xml")
                                {
                                    using (System.IO.StreamReader reader = new System.IO.StreamReader(from))
                                    {
                                        string xml = System.Text.RegularExpressions.Regex.Replace(reader.ReadToEnd(),
                                            "<dimension ref=\"[^\"]*\"", "<dimension ref=\"A1\"");
                                        byte[] data = System.Text.Encoding.UTF8.GetBytes(xml);
                                        to.Write(data, 0, data.Length);
                                    }
                                }
                                else from.CopyTo(to);
                            }
                        }
                    }
                    long estimated = XlsxIO.EstimateCells(fake);
                    Check("estimacion ignora dimension falsa", "1000", estimated.ToString());
                }
                finally { try { if (File.Exists(fake)) File.Delete(fake); } catch (Exception caught) { Diagnostics.NoteOnce("error tolerado", caught); } }
            }
            finally { try { if (File.Exists(path)) File.Delete(path); } catch (Exception caught) { Diagnostics.NoteOnce("error tolerado", caught); } }
        }

        /// <summary>Grabador v2: filtros, combinaciones y rangos relativos.</summary>
        private static void TestActionsV2()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            s.AutoFilterRef = "A1:B10";
            s.HiddenRows.Add(3);
            ActionRecorder filter = new ActionRecorder();
            filter.Start();
            filter.RecordFilter(s);
            filter.Stop();
            Workbook target = Book();
            string error;
            filter.Run(target, out error);
            Check("acciones v2: filtro ref", "A1:B10", target.Sheets[0].AutoFilterRef ?? "");
            Check("acciones v2: fila oculta", "si", target.Sheets[0].HiddenRows.Contains(3) ? "si" : "no");
            ActionRecorder merge = new ActionRecorder();
            merge.Start();
            merge.RecordMerge(s, new MergeRange(0, 0, 1, 1), true);
            merge.Stop();
            Workbook target2 = Book();
            merge.Run(target2, out error);
            Check("acciones v2: combinar", "1", target2.Sheets[0].Merges.Count.ToString());
            ActionRecorder relative = new ActionRecorder();
            relative.Relative = true;
            relative.Start();
            relative.SetAnchor(0, 0);
            s.SetInput(0, 0, "7");
            relative.RecordValues(s, 0, 0, 0, 0);
            relative.Stop();
            relative.ReplayAnchorRow = 2;
            relative.ReplayAnchorCol = 1;
            Workbook target3 = Book();
            relative.Run(target3, out error);
            Check("acciones v2: relativo", "7", target3.Sheets[0].GetCell(2, 1).Value.ToDisplayString());
        }

        /// <summary>Regresiones de guardado: ruta final, macros en Clone e imágenes.</summary>
        private static void TestSaveRegressions()
        {
            Workbook wb = Book();
            wb.Sheets[0].SetNumber(0, 0, 5);
            string dir = AppDomain.CurrentDomain.BaseDirectory;
            string temp = Path.Combine(dir, "atomic-" + Guid.NewGuid().ToString("N") + ".xlsx");
            string final = Path.Combine(dir, "final-" + Guid.NewGuid().ToString("N") + ".xlsx");
            try
            {
                XlsxIO.Save(wb, temp);
                File.Move(temp, final);
                XlsxIO.RefreshSourceInfo(wb, final);
                wb.Sheets[0].SetNumber(1, 0, 6);
                XlsxIO.Save(wb, final);
                Check("guardado: dos veces seguidas", "si", File.Exists(final) ? "si" : "no");
            }
            finally
            {
                try { if (File.Exists(temp)) File.Delete(temp); } catch (Exception caught) { Diagnostics.NoteOnce("error tolerado", caught); }
                try { if (File.Exists(final)) File.Delete(final); } catch (Exception caught) { Diagnostics.NoteOnce("error tolerado", caught); }
            }
            Workbook macro = Book();
            macro.HasMacros = true;
            Check("clone: conserva macros", "si", macro.Clone().HasMacros ? "si" : "no");
            Workbook withImage = Book();
            using (Bitmap bmp = new Bitmap(10, 10))
            {
                SheetImage image = new SheetImage();
                image.Image = new Bitmap(bmp);
                image.FromRow = 0; image.FromCol = 0; image.ToRow = 0; image.ToCol = 0;
                withImage.Sheets[0].Images.Add(image);
                bool kept = false;
                string imgPath = Path.Combine(dir, "img-" + Guid.NewGuid().ToString("N") + ".xlsx");
                try
                {
                    XlsxIO.SaveNew(withImage, imgPath);
                    Workbook back = XlsxIO.Load(imgPath);
                    kept = back.Sheets[0].Images.Count == 1 && back.Sheets[0].Images[0].Image != null;
                }
                catch (Exception) { kept = false; }
                finally { try { if (File.Exists(imgPath)) File.Delete(imgPath); } catch (Exception caught) { Diagnostics.NoteOnce("error tolerado", caught); } }
                Check("guardar nuevo: conserva imágenes", "si", kept ? "si" : "no");
            }
        }

        /// <summary>Caracteres de control: XLSX los escapa, ODS no falla.</summary>
        private static void TestControlCharacters()
        {
            Workbook wb = Book();
            string text = "a" + (char)0x0B + "b" + (char)0 + "c";
            wb.Sheets[0].SetTextLiteral(0, 0, text);
            wb.Sheets[0].SetTextLiteral(1, 0, "_x0041_");
            string xlsx = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ctrl-" + Guid.NewGuid().ToString("N") + ".xlsx");
            string ods = Path.ChangeExtension(xlsx, ".ods");
            try
            {
                bool odsOk = true;
                try { OdsIO.Save(wb, ods); }
                catch (Exception) { odsOk = false; }
                Check("control: ods guarda sin excepcion", "si", odsOk ? "si" : "no");
                wb.Sheets[0].SetInput(2, 0, "=A1" + (char)0 + "+1");
                XlsxIO.Save(wb, xlsx);
                Workbook back = XlsxIO.Load(xlsx);
                Check("control: xlsx conserva el texto", text, back.Sheets[0].GetCell(0, 0).Value.ToDisplayString());
                Check("control: literal _xHHHH_", "_x0041_", back.Sheets[0].GetCell(1, 0).Value.ToDisplayString());
                Check("control: fórmula con NUL", "=A1+1", back.Sheets[0].GetCell(2, 0).Formula ?? "");
            }
            finally
            {
                try { if (File.Exists(xlsx)) File.Delete(xlsx); } catch (Exception caught) { Diagnostics.NoteOnce("error tolerado", caught); }
                try { if (File.Exists(ods)) File.Delete(ods); } catch (Exception caught) { Diagnostics.NoteOnce("error tolerado", caught); }
            }
        }

        /// <summary>Un rango suelto se derrama como en Excel 365.</summary>
        private static void TestRangeSpill()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            s.SetNumber(0, 0, 1);
            s.SetNumber(1, 0, 2);
            s.SetInput(0, 2, "=A1:A2");
            wb.Recalculate();
            Check("derrame: primera celda", "1", s.GetCell(0, 2).Value.ToDisplayString());
            Check("derrame: segunda celda", "2", s.GetCell(1, 2).Value.ToDisplayString());
            s.SetInput(4, 2, "=SUM(A:A)");
            s.SetNumber(9, 0, 5);
            s.SetNumber(9, 1, 6);
            s.SetInput(10, 2, "=SUM(10:10)");
            wb.Recalculate();
            Check("suma columna completa", "8", s.GetCell(4, 2).Value.ToDisplayString());
            Check("suma fila completa", "11", s.GetCell(10, 2).Value.ToDisplayString());
        }

        /// <summary>Correcciones puntuales de la auditoría de funciones.</summary>
        /// <summary>Cifrado Agile en XLSX y CRB.</summary>
        /// <summary>Matrices dinámicas modernas: SORT, UNIQUE y XLOOKUP.</summary>
        private static void TestMiscFunctions()
        {
            Workbook wb = Book(); Sheet s = wb.Sheets[0];
            for (int i = 0; i < 5; i++) s.SetNumber(i, 0, i + 1);
            s.SetTextLiteral(0, 1, "a"); s.SetTextLiteral(1, 1, "b"); s.SetTextLiteral(2, 1, "c");
            s.SetInput(0, 3, "=CHOOSE(2;\"a\";\"b\")");
            s.SetInput(1, 3, "=MODE.SNGL(1;2;2)");
            s.SetInput(2, 3, "=NORM.S.INV(0.5)");
            s.SetInput(3, 3, "=FISHER(0.5)");
            s.SetInput(4, 3, "=TRIMMEAN(A1:A5;0.4)");
            s.SetInput(5, 3, "=ERROR.TYPE(1/0)");
            s.SetInput(6, 3, "=FORMULATEXT(D1)");
            s.SetInput(7, 3, "=HLOOKUP(\"a\";A1:C2;2;FALSO)");
            s.SetInput(9, 3, "=ROW()");
            s.SetInput(10, 3, "=COLUMN()");
            wb.Recalculate();
            Check("CHOOSE", "b", s.GetCell(0, 3).Value.ToDisplayString());
            Check("MODE.SNGL", "2", s.GetCell(1, 3).Value.ToDisplayString());
            Check("NORM.S.INV", "0", s.GetCell(2, 3).Value.ToDisplayString());
            Check("FISHER", "si", Math.Abs(s.GetCell(3, 3).Value.Number - 0.549306144334055) < 1e-12 ? "si" : "no");
            Check("TRIMMEAN", "3", s.GetCell(4, 3).Value.ToDisplayString());
            Check("ERROR.TYPE", "2", s.GetCell(5, 3).Value.ToDisplayString());
            Check("FORMULATEXT", "si", s.GetCell(6, 3).Value.ToDisplayString().Contains("CHOOSE") ? "si" : "no");
            Check("HLOOKUP", "b", s.GetCell(7, 3).Value.ToDisplayString());
            Check("ROW()", "10", s.GetCell(9, 3).Value.ToDisplayString());
            Check("COLUMN()", "4", s.GetCell(10, 3).Value.ToDisplayString());
        }

        private static void TestMoreFinancialDateText()
        {
            Workbook wb = Book(); Sheet s = wb.Sheets[0];
            s.SetInput(0, 0, "=DATE(2020;1;1)"); s.SetInput(1, 0, "=DATE(2020;6;1)"); s.SetInput(2, 0, "=DATE(2021;1;1)");
            s.SetNumber(0, 1, -1000); s.SetNumber(1, 1, 300); s.SetNumber(2, 1, 800);
            s.SetTextLiteral(0, 2, "abc"); s.SetTextLiteral(1, 2, "abcdef");
            s.SetInput(0, 3, "=IPMT(0,05/12;1;360;200000)");
            s.SetInput(1, 3, "=PPMT(0,05/12;1;360;200000)");
            s.SetInput(2, 3, "=ISPMT(0,05/12;1;360;200000)");
            s.SetInput(3, 3, "=DB(10000;1000;5;1)");
            s.SetInput(4, 3, "=VDB(10000;1000;5;0;1)");
            s.SetInput(5, 3, "=XIRR(B1:B3;A1:A3)");
            s.SetInput(6, 3, "=XNPV(0,1;B1:B3;A1:A3)");
            s.SetInput(7, 3, "=MIRR(B1:B3;0,1;0,12)");
            s.SetInput(8, 3, "=DAYS360(DATE(2020;1;1);DATE(2021;1;1))");
            s.SetInput(9, 3, "=YEARFRAC(DATE(2020;1;1);DATE(2021;1;1);0)");
            s.SetInput(10, 3, "=WEEKNUM(DATE(2020;1;1);2)");
            s.SetInput(11, 3, "=FIND(\"b\";\"abc\")");
            s.SetInput(12, 3, "=SEARCH(\"B\";\"abc\")");
            s.SetInput(13, 3, "=REPLACE(\"abcdef\";2;3;\"XY\")");
            s.SetInput(14, 3, "=EXACT(\"a\";\"A\")");
            s.SetInput(15, 3, "=CHAR(65)");
            s.SetInput(16, 3, "=CODE(\"A\")");
            s.SetInput(17, 3, "=UNICHAR(8364)");
            s.SetInput(18, 3, "=UNICODE(\"€\")");
            s.SetInput(19, 3, "=ADDRESS(2;3)");
            s.SetInput(20, 3, "=OFFSET(A1;1;1)");
            s.SetInput(21, 3, "=INDIRECT(\"B2\")");
            wb.Recalculate();
            Check("IPMT", "si", Math.Abs(s.GetCell(0, 3).Value.Number + 833.333333333333) < 1e-6 ? "si" : "no");
            Check("PPMT", "si", Math.Abs(s.GetCell(1, 3).Value.Number + 240.309912690945) < 1e-6 ? "si" : "no");
            Check("ISPMT", "si", Math.Abs(s.GetCell(2, 3).Value.Number + 831.018518518519) < 1e-6 ? "si" : "no");
            Check("DB", "3690", s.GetCell(3, 3).Value.ToDisplayString());
            Check("VDB", "4000", s.GetCell(4, 3).Value.ToDisplayString());
            Check("XIRR", "si", Math.Abs(s.GetCell(5, 3).Value.Number - 0.12031461596489) < 1e-7 ? "si" : "no");
            Check("XNPV", "si", Math.Abs(s.GetCell(6, 3).Value.Number - 15.4088080048289) < 1e-6 ? "si" : "no");
            Check("MIRR", "si", Math.Abs(s.GetCell(7, 3).Value.Number - 0.0658330075579381) < 1e-9 ? "si" : "no");
            Check("DAYS360", "360", s.GetCell(8, 3).Value.ToDisplayString());
            Check("YEARFRAC", "1", s.GetCell(9, 3).Value.ToDisplayString());
            Check("WEEKNUM", "1", s.GetCell(10, 3).Value.ToDisplayString());
            Check("FIND", "2", s.GetCell(11, 3).Value.ToDisplayString());
            Check("SEARCH", "2", s.GetCell(12, 3).Value.ToDisplayString());
            Check("REPLACE", "aXYef", s.GetCell(13, 3).Value.ToDisplayString());
            Check("EXACT", "si", s.GetCell(14, 3).Value.ToDisplayString().ToUpperInvariant().Contains("FALSO") || s.GetCell(14, 3).Value.ToDisplayString().ToUpperInvariant().Contains("FALSE") ? "si" : "no");
            Check("CHAR", "A", s.GetCell(15, 3).Value.ToDisplayString());
            Check("CODE", "65", s.GetCell(16, 3).Value.ToDisplayString());
            Check("UNICHAR", "€", s.GetCell(17, 3).Value.ToDisplayString());
            Check("UNICODE", "8364", s.GetCell(18, 3).Value.ToDisplayString());
            Check("ADDRESS", "$C$2", s.GetCell(19, 3).Value.ToDisplayString());
            Check("OFFSET", "300", s.GetCell(20, 3).Value.ToDisplayString());
            Check("INDIRECT", "300", s.GetCell(21, 3).Value.ToDisplayString());
        }

        private static void TestEngineeringFunctions()
        {
            Workbook wb = Book(); Sheet s = wb.Sheets[0];
            s.SetNumber(0, 0, 1); s.SetNumber(0, 1, 2); s.SetNumber(1, 0, 3); s.SetNumber(1, 1, 4);
            s.SetNumber(0, 2, 5); s.SetNumber(0, 3, 6); s.SetNumber(1, 2, 7); s.SetNumber(1, 3, 8);
            s.SetInput(0, 5, "=BESSELJ(1;2)");
            s.SetInput(1, 5, "=BESSELI(1;2)");
            s.SetInput(2, 5, "=BESSELK(1;2)");
            s.SetInput(3, 5, "=BESSELY(1;2)");
            s.SetInput(4, 5, "=ERF(1)");
            s.SetInput(5, 5, "=ERFC(1)");
            s.SetInput(6, 5, "=IMABS(\"3+4i\")");
            s.SetInput(7, 5, "=IMSUM(\"1+i\";\"2+2i\")");
            s.SetInput(8, 5, "=IMPRODUCT(\"1+i\";\"1-i\")");
            s.SetInput(9, 5, "=IMLOG10(\"2\")");
            s.SetInput(10, 5, "=IMSQRT(\"-1\")");
            s.SetInput(11, 5, "=IMPOWER(\"1+i\";2)");
            s.SetInput(12, 5, "=MDETERM(A1:B2)");
            s.SetInput(13, 5, "=INDEX(MMULT(A1:B2;C1:D2);1;1)");
            s.SetInput(14, 5, "=INDEX(MMULT(A1:B2;C1:D2);2;2)");
            s.SetInput(15, 5, "=BASE(10;2)");
            s.SetInput(16, 5, "=DECIMAL(\"1010\";2)");
            s.SetInput(17, 5, "=BIN2DEC(\"1010\")");
            s.SetInput(18, 5, "=HEX2DEC(\"FF\")");
            wb.Recalculate();
            Check("BESSELJ", "si", Math.Abs(s.GetCell(0, 5).Value.Number - 0.114903484992469) < 1e-9 ? "si" : "no");
            Check("BESSELI", "si", Math.Abs(s.GetCell(1, 5).Value.Number - 0.135747666580699) < 1e-7 ? "si" : "no");
            Check("BESSELK", "si", Math.Abs(s.GetCell(2, 5).Value.Number - 1.62483888441723) < 1e-7 ? "si" : "no");
            Check("BESSELY", "si", Math.Abs(s.GetCell(3, 5).Value.Number + 1.65068261330395) < 1e-7 ? "si" : "no");
            Check("ERF", "si", Math.Abs(s.GetCell(4, 5).Value.Number - 0.842700792949715) < 1e-12 ? "si" : "no");
            Check("ERFC", "si", Math.Abs(s.GetCell(5, 5).Value.Number - 0.157299207050285) < 1e-12 ? "si" : "no");
            Check("IMABS", "5", s.GetCell(6, 5).Value.ToDisplayString());
            Check("IMSUM", "si", s.GetCell(7, 5).Value.ToDisplayString().Replace(" ", "").Contains("3+3i") ? "si" : "no");
            Check("IMPRODUCT", "2", s.GetCell(8, 5).Value.ToDisplayString());
            Check("IMLOG10", "si", s.GetCell(9, 5).Value.ToDisplayString().StartsWith("0.3010299956") ? "si" : "no");
            Check("IMSQRT", "si", s.GetCell(10, 5).Value.ToDisplayString().Contains("i") ? "si" : "no");
            Check("IMPOWER", "si", s.GetCell(11, 5).Value.ToDisplayString().Contains("2i") ? "si" : "no");
            Check("MDETERM", "-2", s.GetCell(12, 5).Value.ToDisplayString());
            Check("MMULT 1", "19", s.GetCell(13, 5).Value.ToDisplayString());
            Check("MMULT 2", "50", s.GetCell(14, 5).Value.ToDisplayString());
            Check("BASE", "1010", s.GetCell(15, 5).Value.ToDisplayString());
            Check("DECIMAL", "10", s.GetCell(16, 5).Value.ToDisplayString());
            Check("BIN2DEC", "10", s.GetCell(17, 5).Value.ToDisplayString());
            Check("HEX2DEC", "255", s.GetCell(18, 5).Value.ToDisplayString());
        }

        private static void TestStatsMathFunctions()
        {
            Workbook wb = Book(); Sheet s = wb.Sheets[0];
            for (int i = 0; i < 5; i++) { s.SetNumber(i, 0, i + 1); s.SetNumber(i, 1, (i + 1) * 10); }
            s.SetInput(0, 3, "=AVERAGE(A1:A5)");
            s.SetInput(1, 3, "=MEDIAN(A1:A5)");
            s.SetInput(2, 3, "=STDEV.S(A1:A5)");
            s.SetInput(3, 3, "=VAR.S(A1:A5)");
            s.SetInput(4, 3, "=PERCENTILE.INC(A1:A5;0,25)");
            s.SetInput(5, 3, "=QUARTILE.INC(A1:A5;3)");
            s.SetInput(6, 3, "=RANK.EQ(4;A1:A5)");
            s.SetInput(7, 3, "=CORREL(A1:A5;B1:B5)");
            s.SetInput(8, 3, "=SLOPE(B1:B5;A1:A5)");
            s.SetInput(9, 3, "=INTERCEPT(B1:B5;A1:A5)");
            s.SetInput(10, 3, "=FORECAST.LINEAR(6;B1:B5;A1:A5)");
            s.SetInput(11, 3, "=SUMPRODUCT(A1:A5;B1:B5)");
            s.SetInput(12, 3, "=SUMIFS(B1:B5;A1:A5;\">=3\")");
            s.SetInput(13, 3, "=COUNTIFS(A1:A5;\">=3\")");
            s.SetInput(14, 3, "=AVERAGEIFS(B1:B5;A1:A5;\">=3\")");
            s.SetInput(15, 3, "=MAXIFS(B1:B5;A1:A5;\">=3\")");
            s.SetInput(16, 3, "=MINIFS(B1:B5;A1:A5;\">=3\")");
            s.SetInput(17, 3, "=ROUND(2,675;2)");
            s.SetInput(18, 3, "=MROUND(7;3)");
            s.SetInput(19, 3, "=CEILING(7,1;3)");
            s.SetInput(20, 3, "=FLOOR(7,9;3)");
            s.SetInput(21, 3, "=GCD(24;36)");
            s.SetInput(22, 3, "=LCM(4;6)");
            s.SetInput(23, 3, "=FACT(5)");
            s.SetInput(24, 3, "=COMBIN(5;2)");
            s.SetInput(25, 3, "=PERMUT(5;2)");
            s.SetInput(26, 3, "=SUMSQ(1;2;3)");
            wb.Recalculate();
            Check("AVERAGE", "3", s.GetCell(0, 3).Value.ToDisplayString());
            Check("MEDIAN", "3", s.GetCell(1, 3).Value.ToDisplayString());
            Check("STDEV.S", "si", Math.Abs(s.GetCell(2, 3).Value.Number - 1.58113883008419) < 1e-12 ? "si" : "no");
            Check("VAR.S", "2,5", s.GetCell(3, 3).Value.ToDisplayString());
            Check("PERCENTILE.INC", "2", s.GetCell(4, 3).Value.ToDisplayString());
            Check("QUARTILE.INC", "4", s.GetCell(5, 3).Value.ToDisplayString());
            Check("RANK.EQ", "2", s.GetCell(6, 3).Value.ToDisplayString());
            Check("CORREL", "1", s.GetCell(7, 3).Value.ToDisplayString());
            Check("SLOPE", "10", s.GetCell(8, 3).Value.ToDisplayString());
            Check("INTERCEPT", "0", s.GetCell(9, 3).Value.ToDisplayString());
            Check("FORECAST", "60", s.GetCell(10, 3).Value.ToDisplayString());
            Check("SUMPRODUCT", "550", s.GetCell(11, 3).Value.ToDisplayString());
            Check("SUMIFS", "120", s.GetCell(12, 3).Value.ToDisplayString());
            Check("COUNTIFS", "3", s.GetCell(13, 3).Value.ToDisplayString());
            Check("AVERAGEIFS", "40", s.GetCell(14, 3).Value.ToDisplayString());
            Check("MAXIFS", "50", s.GetCell(15, 3).Value.ToDisplayString());
            Check("MINIFS", "30", s.GetCell(16, 3).Value.ToDisplayString());
            Check("ROUND", "2,68", s.GetCell(17, 3).Value.ToDisplayString());
            Check("MROUND", "6", s.GetCell(18, 3).Value.ToDisplayString());
            Check("CEILING", "9", s.GetCell(19, 3).Value.ToDisplayString());
            Check("FLOOR", "6", s.GetCell(20, 3).Value.ToDisplayString());
            Check("GCD", "12", s.GetCell(21, 3).Value.ToDisplayString());
            Check("LCM", "12", s.GetCell(22, 3).Value.ToDisplayString());
            Check("FACT", "120", s.GetCell(23, 3).Value.ToDisplayString());
            Check("COMBIN", "10", s.GetCell(24, 3).Value.ToDisplayString());
            Check("PERMUT", "20", s.GetCell(25, 3).Value.ToDisplayString());
            Check("SUMSQ", "14", s.GetCell(26, 3).Value.ToDisplayString());
        }

        private static void TestTextDateFunctions()
        {
            Workbook wb = Book(); Sheet s = wb.Sheets[0];
            s.SetNumber(0, 0, 1); s.SetNumber(1, 0, 2); s.SetNumber(2, 0, 3);
            s.SetTextLiteral(0, 1, "uno"); s.SetTextLiteral(1, 1, "dos"); s.SetTextLiteral(2, 1, "tres");
            s.SetInput(0, 3, "=TEXTJOIN(\",\";VERDADERO;\"a\";\"b\")");
            s.SetInput(1, 3, "=CONCAT(\"a\";\"b\")");
            s.SetInput(2, 3, "=DATEVALUE(\"2020-01-01\")");
            s.SetInput(3, 3, "=EDATE(DATE(2020;1;31);1)");
            s.SetInput(4, 3, "=EOMONTH(DATE(2020;2;10);0)");
            s.SetInput(5, 3, "=NETWORKDAYS(DATE(2020;1;1);DATE(2020;1;31))");
            s.SetInput(6, 3, "=WORKDAY(DATE(2020;1;1);10)");
            s.SetInput(7, 3, "=INDEX(A1:B3;2;2)");
            s.SetInput(8, 3, "=MATCH(2;A1:A3;0)");
            s.SetInput(9, 3, "=VLOOKUP(2;A1:B3;2;FALSO)");
            s.SetInput(10, 3, "=SUBSTITUTE(\"a-b-c\";\"-\";\"+\";2)");
            s.SetInput(11, 3, "=MID(\"abcdef\";2;3)");
            s.SetInput(12, 3, "=PROPER(\"hola mundo\")");
            s.SetInput(13, 3, "=TRIM(\"  a   b  \")");
            wb.Recalculate();
            Check("TEXTJOIN", "a,b", s.GetCell(0, 3).Value.ToDisplayString());
            Check("CONCAT", "ab", s.GetCell(1, 3).Value.ToDisplayString());
            Check("DATEVALUE", "43831", s.GetCell(2, 3).Value.ToDisplayString());
            Check("EDATE", "43890", s.GetCell(3, 3).Value.ToDisplayString());
            Check("EOMONTH", "43890", s.GetCell(4, 3).Value.ToDisplayString());
            Check("NETWORKDAYS", "23", s.GetCell(5, 3).Value.ToDisplayString());
            Check("WORKDAY", "43845", s.GetCell(6, 3).Value.ToDisplayString());
            Check("INDEX", "dos", s.GetCell(7, 3).Value.ToDisplayString());
            Check("MATCH", "2", s.GetCell(8, 3).Value.ToDisplayString());
            Check("VLOOKUP", "dos", s.GetCell(9, 3).Value.ToDisplayString());
            Check("SUBSTITUTE pos", "a-b+c", s.GetCell(10, 3).Value.ToDisplayString());
            Check("MID", "bcd", s.GetCell(11, 3).Value.ToDisplayString());
            Check("PROPER", "Hola Mundo", s.GetCell(12, 3).Value.ToDisplayString());
            Check("TRIM", "a b", s.GetCell(13, 3).Value.ToDisplayString());
        }

        private static void TestFinancialFunctions()
        {
            Workbook wb = Book(); Sheet s = wb.Sheets[0];
            s.SetNumber(0, 0, -1000); s.SetNumber(1, 0, 300); s.SetNumber(2, 0, 400); s.SetNumber(3, 0, 500);
            s.SetInput(0, 2, "=PMT(0,05/12;360;-200000)");
            s.SetInput(1, 2, "=FV(0,05/12;360;-1000)");
            s.SetInput(2, 2, "=PV(0,05;10;-1000)");
            s.SetInput(3, 2, "=NPV(0,1;100;200;300)");
            s.SetInput(4, 2, "=IRR(A1:A4)");
            s.SetInput(5, 2, "=SLN(10000;1000;5)");
            s.SetInput(6, 2, "=SYD(10000;1000;5;2)");
            s.SetInput(7, 2, "=DDB(10000;1000;5;2)");
            s.SetInput(8, 2, "=RATE(360;-1000;200000)");
            s.SetInput(9, 2, "=EFFECT(0,1;12)");
            s.SetInput(10, 2, "=NOMINAL(0,1;12)");
            s.SetInput(11, 2, "=CUMIPMT(0,05/12;360;200000;1;12;0)");
            s.SetInput(12, 2, "=CUMPRINC(0,05/12;360;200000;1;12;0)");
            wb.Recalculate();
            Check("PMT", "si", Math.Abs(s.GetCell(0, 2).Value.Number - 1073.64324602428) < 0.01 ? "si" : "no");
            Check("FV", "si", Math.Abs(s.GetCell(1, 2).Value.Number - 832258.635361477) < 0.1 ? "si" : "no");
            Check("PV", "si", Math.Abs(s.GetCell(2, 2).Value.Number - 7721.73492918481) < 0.1 ? "si" : "no");
            Check("NPV", "si", Math.Abs(s.GetCell(3, 2).Value.Number - 481.592787377911) < 1e-6 ? "si" : "no");
            Check("IRR", "si", Math.Abs(s.GetCell(4, 2).Value.Number - 0.0889633946933499) < 1e-9 ? "si" : "no");
            Check("SLN", "1800", s.GetCell(5, 2).Value.ToDisplayString());
            Check("SYD", "2400", s.GetCell(6, 2).Value.ToDisplayString());
            Check("DDB", "2400", s.GetCell(7, 2).Value.ToDisplayString());
            Check("RATE", "si", Math.Abs(s.GetCell(8, 2).Value.Number - 0.00365592795236275) < 1e-10 ? "si" : "no");
            Check("EFFECT", "si", Math.Abs(s.GetCell(9, 2).Value.Number - 0.104713067441297) < 1e-10 ? "si" : "no");
            Check("NOMINAL", "si", Math.Abs(s.GetCell(10, 2).Value.Number - 0.0956896851468452) < 1e-10 ? "si" : "no");
            Check("CUMIPMT", "si", Math.Abs(s.GetCell(11, 2).Value.Number + 9932.98826115638) < 0.1 ? "si" : "no");
            Check("CUMPRINC", "si", Math.Abs(s.GetCell(12, 2).Value.Number + 2950.73069113496) < 0.1 ? "si" : "no");
        }

        private static void TestDynamicFunctions()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            s.SetNumber(0, 0, 3); s.SetNumber(1, 0, 1); s.SetNumber(2, 0, 2);
            s.SetNumber(0, 4, 10); s.SetNumber(1, 4, 20); s.SetNumber(2, 4, 30);
            s.SetInput(0, 2, "=SORT(A1:A3)");
            s.SetInput(0, 5, "=UNIQUE(A1:A3)");
            s.SetInput(0, 7, "=XLOOKUP(2;A1:A3;E1:E3)");
            wb.Recalculate();
            Check("SORT 1", "1", s.GetCell(0, 2).Value.ToDisplayString());
            Check("SORT 2", "2", s.GetCell(1, 2).Value.ToDisplayString());
            Check("SORT 3", "3", s.GetCell(2, 2).Value.ToDisplayString());
            Check("UNIQUE conserva", "3", s.GetCell(0, 5).Value.ToDisplayString());
            Check("XLOOKUP", "30", s.GetCell(0, 7).Value.ToDisplayString());
            Sheet t = wb.Sheets[0];
            t.SetInput(30, 0, "=TBILLEQ(DATE(2020;1;1);DATE(2021;1;1);0,1)");
            t.SetInput(30, 1, "=TBILLPRICE(DATE(2020;1;1);DATE(2021;1;1);0,1)");
            t.SetInput(30, 2, "=TBILLEQ(DATE(2020;1;1);DATE(2020;6;1);0,1)");
            wb.Recalculate();
            Check("TBILLEQ largo", "si", Math.Abs(t.GetCell(30, 0).Value.Number - 0.11013984535999) < 1e-10 ? "si" : "no");
            Check("TBILLPRICE largo", "si", Math.Abs(t.GetCell(30, 1).Value.Number - 89.8333333333333) < 1e-9 ? "si" : "no");
            Check("TBILLEQ corto", "si", Math.Abs(t.GetCell(30, 2).Value.Number - 0.105858468677494) < 1e-10 ? "si" : "no");
            Sheet modern = Book().Sheets[0];
            modern.SetNumber(0, 0, 1); modern.SetNumber(1, 0, 2);
            modern.SetInput(0, 2, "=SEQUENCE(2;2)");
            modern.SetInput(0, 5, "=TEXTSPLIT(\"a,b\";\",\")");
            modern.SetInput(0, 8, "=VSTACK(A1:A2;A1:A2)");
            modern.Workbook.Recalculate();
            Check("SEQUENCE 1", "1", modern.GetCell(0, 2).Value.ToDisplayString());
            Check("SEQUENCE 2", "2", modern.GetCell(0, 3).Value.ToDisplayString());
            Check("SEQUENCE 3", "3", modern.GetCell(1, 2).Value.ToDisplayString());
            Check("TEXTSPLIT a", "a", modern.GetCell(0, 5).Value.ToDisplayString());
            Check("TEXTSPLIT b", "b", modern.GetCell(0, 6).Value.ToDisplayString());
            Check("VSTACK 4", "2", modern.GetCell(3, 8).Value.ToDisplayString());
        }

        private static void TestOdsPasswordWarning()
        {
            string encrypted = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "minicell-ods-" + Guid.NewGuid().ToString("N") + ".ods");
            string plain = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "minicell-ods-" + Guid.NewGuid().ToString("N") + ".ods");
            try
            {
                using (FileStream fs = File.Create(encrypted))
                using (ZipArchive zip = new ZipArchive(fs, ZipArchiveMode.Create))
                {
                    using (StreamWriter w = new StreamWriter(zip.CreateEntry("mimetype").Open())) w.Write("application/vnd.oasis.opendocument.spreadsheet");
                    using (StreamWriter w = new StreamWriter(zip.CreateEntry("META-INF/manifest.xml").Open()))
                        w.Write("<manifest:manifest xmlns:manifest=\"urn:oasis:names:tc:opendocument:xmlns:manifest:1.0\"><manifest:file-entry><manifest:encryption-data/></manifest:file-entry></manifest:manifest>");
                }
                using (FileStream fs = File.Create(plain))
                using (ZipArchive zip = new ZipArchive(fs, ZipArchiveMode.Create))
                using (StreamWriter w = new StreamWriter(zip.CreateEntry("META-INF/manifest.xml").Open()))
                    w.Write("<manifest:manifest xmlns:manifest=\"urn:oasis:names:tc:opendocument:xmlns:manifest:1.0\"/>");
                Check("ods con contraseña se detecta", "si", OdsEncryption.IsEncrypted(encrypted) ? "si" : "no");
                Check("ods normal no se marca", "no", OdsEncryption.IsEncrypted(plain) ? "si" : "no");
            }
            finally
            {
                try { File.Delete(encrypted); File.Delete(plain); } catch (Exception caught) { Diagnostics.NoteOnce("limpieza ODS de prueba", caught); }
            }
        }
        private static void TestCfbAggregate()
        {
            bool many = false, total = false, filter = false;
            try { CfbReader.Read(BuildCfbStreams(65, 4096)); }
            catch (FileFormatException) { many = true; }
            try { CfbReader.Read(BuildCfbStreams(49, 4u * 1024 * 1024)); }
            catch (FileFormatException) { total = true; }
            try
            {
                Dictionary<string, byte[]> selected = CfbReader.Read(BuildCfbStreams(2, 4096), "S1");
                filter = selected.Count == 1 && selected.ContainsKey("S1");
            }
            catch (FileFormatException) { filter = false; }
            Check("CFB demasiados flujos rechazado", "si", many ? "si" : "no");
            Check("CFB total de flujos rechazado", "si", total ? "si" : "no");
            Check("CFB filtro de flujos solicitado", "si", filter ? "si" : "no");
        }

        private static byte[] BuildCfbStreams(int count, uint size)
        {
            int dirSectors = ((count + 1) * 128 + 511) / 512;
            int dataSector = 1 + dirSectors;
            int sectorCount = dataSector + 1;
            byte[] data = new byte[(sectorCount + 1) * 512];
            byte[] sig = { 0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1 };
            Buffer.BlockCopy(sig, 0, data, 0, sig.Length);
            Put16(data, 30, 9); Put16(data, 32, 6);
            Put32(data, 44, 1); Put32(data, 48, 1); Put32(data, 56, 4096);
            Put32(data, 60, 0xFFFFFFFE); Put32(data, 64, 0);
            Put32(data, 68, 0xFFFFFFFE); Put32(data, 72, 0);
            for (int i = 0; i < 109; i++) Put32(data, 76 + i * 4, 0xFFFFFFFF);
            Put32(data, 76, 0);
            for (int i = 0; i < 128; i++) Put32(data, 512 + i * 4, 0xFFFFFFFF);
            Put32(data, 512, 0xFFFFFFFD);
            for (int i = 1; i <= dirSectors; i++)
                Put32(data, 512 + i * 4, i == dirSectors ? (uint)dataSector : (uint)(i + 1));
            Put32(data, 512 + dataSector * 4, 0xFFFFFFFE);
            int dir = 1024;
            WriteCfbEntry(data, dir, 0, "Root Entry", 5, 0xFFFFFFFE, 0);
            for (int i = 0; i < count; i++)
                WriteCfbEntry(data, dir + (i + 1) * 128, i + 1, "S" + i, 2, (uint)dataSector, size);
            return data;
        }

        private static void WriteCfbEntry(byte[] data, int offset, int index, string name, byte type, uint start, uint size)
        {
            for (int i = 0; i < name.Length; i++) Put16(data, offset + i * 2, name[i]);
            Put16(data, offset + 64, (name.Length + 1) * 2);
            data[offset + 66] = type; data[offset + 67] = 1;
            Put32(data, offset + 68, 0xFFFFFFFF); Put32(data, offset + 72, 0xFFFFFFFF); Put32(data, offset + 76, 0xFFFFFFFF);
            Put32(data, offset + 116, start); Put32(data, offset + 120, size);
        }

        private static void TestCfbHardening()
        {
            byte[] data = new byte[8 * 512];
            byte[] sig = { 0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1 };
            Buffer.BlockCopy(sig, 0, data, 0, sig.Length);
            Put16(data, 30, 9); Put16(data, 32, 6);
            Put32(data, 44, 1); Put32(data, 48, 0); Put32(data, 56, 4096);
            Put32(data, 60, 0xFFFFFFFE); Put32(data, 64, 0);
            Put32(data, 68, 0); Put32(data, 72, 2);
            for (int i = 0; i < 109; i++) Put32(data, 76 + i * 4, 0xFFFFFFFF);
            Put32(data, 76, 1);
            for (int i = 0; i < 127; i++) Put32(data, 512 + i * 4, 0xFFFFFFFF);
            Put32(data, 512 + 127 * 4, 0);
            bool rejected = false;
            try { CfbReader.Read(data); }
            catch (FileFormatException) { rejected = true; }
            Check("CFB DIFAT cíclica rechazada", "si", rejected ? "si" : "no");
        }

        private static void Put16(byte[] data, int offset, int value)
        { data[offset] = (byte)value; data[offset + 1] = (byte)(value >> 8); }

        private static void Put32(byte[] data, int offset, uint value)
        { data[offset] = (byte)value; data[offset + 1] = (byte)(value >> 8); data[offset + 2] = (byte)(value >> 16); data[offset + 3] = (byte)(value >> 24); }

        private static void TestEncryption()
        {
            string dir = AppDomain.CurrentDomain.BaseDirectory;
            string plain = Path.Combine(dir, "enc-plain-" + Guid.NewGuid().ToString("N") + ".xlsx");
            string encrypted = Path.ChangeExtension(plain, ".enc.xlsx");
            try
            {
                Workbook wb = Book();
                wb.Sheets[0].SetTextLiteral(0, 0, "secreto");
                XlsxIO.SaveNew(wb, plain);
                XlsxEncryption.EncryptFile(plain, encrypted, "clave123");
                Check("cifrado: contenedor OLE2", "si", XlsxEncryption.IsEncrypted(encrypted) ? "si" : "no");
                byte[] package; string error;
                bool ok = XlsxEncryption.TryDecrypt(encrypted, "clave123", out package, out error);
                Check("cifrado: descifra", "si", ok ? "si" : "no");
                string decoded = Path.Combine(dir, "enc-dec-" + Guid.NewGuid().ToString("N") + ".xlsx");
                File.WriteAllBytes(decoded, package);
                Workbook back = XlsxIO.Load(decoded);
                Check("cifrado: contenido", "secreto", back.Sheets[0].GetCell(0, 0).Value.ToDisplayString());
                Check("cifrado: rechaza clave", "no", XlsxEncryption.TryDecrypt(encrypted, "mala", out package, out error) ? "si" : "no");
                Check("cifrado: rechaza contraseña vacía", "no", XlsxEncryption.TryDecrypt(encrypted, "", out package, out error) ? "si" : "no");
                string protHash, protSalt; PasswordProtection.Create("clave", out protHash, out protSalt);
                Workbook protBook = Book(); protBook.StructureProtectionHash = protHash; protBook.StructureProtectionSalt = protSalt; protBook.StructureProtectionSpin = PasswordProtection.SpinCount;
                string protFile = Path.Combine(dir, "prot-" + Guid.NewGuid().ToString("N") + ".xlsx");
                try
                {
                    XlsxIO.SaveNew(protBook, protFile);
                    Workbook protBack = XlsxIO.Load(protFile);
                    Check("estructura: vuelve", "si", protBack.StructureProtectionHash == protHash ? "si" : "no");
                    Check("estructura: verifica", "si", PasswordProtection.Verify("clave", protBack.StructureProtectionHash, protBack.StructureProtectionSalt, protBack.StructureProtectionSpin) ? "si" : "no");
                    Check("estructura: rechaza hash vacío", "no", PasswordProtection.Verify("x", "", "", 100000) ? "si" : "no");
                }
                finally { try { if (File.Exists(protFile)) File.Delete(protFile); } catch (Exception caught) { Diagnostics.NoteOnce("error tolerado", caught); } }
                string crbPlain = Path.Combine(dir, "enc-" + Guid.NewGuid().ToString("N") + ".crb");
                string crbEnc = crbPlain + ".enc";
                try
                {
                    FileIO.Save(wb, crbPlain);
                    XlsxEncryption.EncryptFile(crbPlain, crbEnc, "clave123");
                    byte[] crbBytes; string crbError;
                    Check("cifrado: crb descifra", "si", XlsxEncryption.TryDecrypt(crbEnc, "clave123", out crbBytes, out crbError) ? "si" : "no");
                    string crbBack = Path.Combine(dir, "enc-crb-" + Guid.NewGuid().ToString("N") + ".crb");
                    File.WriteAllBytes(crbBack, crbBytes);
                    Workbook crbWorkbook = FileIO.Open(crbBack);
                    Check("cifrado: crb contenido", "secreto", crbWorkbook.Sheets[0].GetCell(0, 0).Value.ToDisplayString());
                    try { File.Delete(crbBack); } catch (Exception caught) { Diagnostics.NoteOnce("error tolerado", caught); }
                }
                finally { try { if (File.Exists(crbPlain)) File.Delete(crbPlain); } catch (Exception caught) { Diagnostics.NoteOnce("error tolerado", caught); } try { if (File.Exists(crbEnc)) File.Delete(crbEnc); } catch (Exception caught) { Diagnostics.NoteOnce("error tolerado", caught); } }
                try { File.Delete(decoded); } catch (Exception caught) { Diagnostics.NoteOnce("error tolerado", caught); }
            }
            finally
            {
                try { if (File.Exists(plain)) File.Delete(plain); } catch (Exception caught) { Diagnostics.NoteOnce("error tolerado", caught); }
                try { if (File.Exists(encrypted)) File.Delete(encrypted); } catch (Exception caught) { Diagnostics.NoteOnce("error tolerado", caught); }
            }
        }

        private static void TestFunctionFixes()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            s.SetInput(0, 0, "=AVEDEV(1;2)");
            s.SetInput(1, 0, "=DEVSQ(1;2)");
            s.SetInput(2, 0, "=GEOMEAN(1;4)");
            s.SetInput(3, 0, "=HARMEAN(1;2)");
            s.SetInput(4, 0, "=HEX2OCT(\"2\";2)");
            s.SetInput(5, 0, "=OCT2HEX(\"2\";2)");
            s.SetInput(6, 0, "=IMLOG10(\"2\")");
            wb.Recalculate();
            Check("AVEDEV escalares", "0,5", s.GetCell(0, 0).Value.ToDisplayString());
            Check("DEVSQ escalares", "0,5", s.GetCell(1, 0).Value.ToDisplayString());
            Check("GEOMEAN escalares", "2", s.GetCell(2, 0).Value.ToDisplayString());
            Check("HARMEAN escalares", "1,3333333333", s.GetCell(3, 0).Value.ToDisplayString());
            Check("HEX2OCT ancho", "02", s.GetCell(4, 0).Value.ToDisplayString());
            Check("OCT2HEX ancho", "02", s.GetCell(5, 0).Value.ToDisplayString());
            double log10;
            Check("IMLOG10 precision", "si", double.TryParse(s.GetCell(6, 0).Value.ToDisplayString(), NumberStyles.Float, CultureInfo.InvariantCulture, out log10) && Math.Abs(log10 - Math.Log10(2)) < 1e-15 ? "si" : "no");
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "filter-" + Guid.NewGuid().ToString("N") + ".xlsx");
            try
            {
                Workbook filter = Book();
                Sheet fs = filter.Sheets[0];
                fs.SetNumber(0, 0, 1); fs.SetNumber(1, 0, 2); fs.SetNumber(2, 0, 3);
                fs.SetInput(0, 1, "=FILTER(A1:A3;A1:A3>1)");
                filter.Recalculate();
                XlsxIO.Save(filter, path);
                bool prefixed = false, hasMetadata = false, hasArray = false, hasCm = false;
                using (System.IO.Compression.ZipArchive zip = System.IO.Compression.ZipFile.OpenRead(path))
                {
                    System.IO.Compression.ZipArchiveEntry entry = zip.GetEntry("xl/worksheets/sheet1.xml");
                    using (StreamReader reader = new StreamReader(entry.Open()))
                    {
                        string sheetXml = reader.ReadToEnd();
                        prefixed = sheetXml.IndexOf("_xlfn.FILTER", StringComparison.Ordinal) >= 0;
                        hasArray = sheetXml.IndexOf("t=\"array\"", StringComparison.Ordinal) >= 0;
                        hasCm = sheetXml.IndexOf("cm=\"1\"", StringComparison.Ordinal) >= 0;
                    }
                    System.IO.Compression.ZipArchiveEntry meta = zip.GetEntry("xl/metadata.xml");
                    if (meta != null)
                        using (StreamReader reader = new StreamReader(meta.Open()))
                            hasMetadata = reader.ReadToEnd().IndexOf("XLDAPR", StringComparison.Ordinal) >= 0;
                }
                Check("FILTER se guarda con _xlfn", "si", prefixed ? "si" : "no");
                Check("FILTER con metadatos dinamicos", "si", hasMetadata ? "si" : "no");
                Check("FILTER con t=array", "si", hasArray ? "si" : "no");
                Check("FILTER con cm=1", "si", hasCm ? "si" : "no");
                Workbook back = XlsxIO.Load(path);
                Check("FILTER se vuelve a leer", "2", back.Sheets[0].GetCell(0, 1).Value.ToDisplayString());
            Sheet pref = Book().Sheets[0];
            pref.SetNumber(20, 0, 1); pref.SetNumber(21, 0, 2);
            pref.SetInput(20, 2, "=_xlfn._xlws.FILTER(A21:A22;A21:A22>0)");
            pref.Workbook.Recalculate();
            Check("FILTER prefijo doble", "1", pref.GetCell(20, 2).Value.ToDisplayString());
            Check("FILTER prefijo doble 2", "2", pref.GetCell(21, 2).Value.ToDisplayString());
            }
            finally { try { if (File.Exists(path)) File.Delete(path); } catch (Exception caught) { Diagnostics.NoteOnce("error tolerado", caught); } }
        }

        private static void TestDiagnostics()
        {
            Diagnostics.Clear();
            Diagnostics.Note("limpieza", new InvalidOperationException("no se pudo borrar"));
            Check("diagnostico: guarda el mensaje", "True",
                (Diagnostics.LastMessage != null && Diagnostics.LastMessage.Contains("no se pudo borrar")).ToString());
            Diagnostics.Clear();
            Check("diagnostico: se limpia", "0", Diagnostics.Entries.Count.ToString());
        }

        /// <summary>
        /// El contador de fórmulas sigue a las ediciones y se repara con el
        /// grafo: es lo que permite responder «¿hay fórmulas?» sin recorrer el
        /// libro en cada pulsación.
        /// </summary>
        private static void TestFormulaCounter()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            for (int r = 0; r < 20; r++) s.SetNumber(r, 0, r);
            Check("contador: sin fórmulas", "0", wb.FormulaCount.ToString());
            s.SetInput(0, 1, "=A1*2");
            Check("contador: al añadir", "1", wb.FormulaCount.ToString());
            s.SetInput(1, 1, "=A2*2");
            Check("contador: al añadir otra", "2", wb.FormulaCount.ToString());
            s.SetInput(0, 1, "=A1*3");
            Check("contador: al reemplazar fórmula", "2", wb.FormulaCount.ToString());
            s.SetTextLiteral(1, 1, "texto");
            Check("contador: al quitar fórmula", "1", wb.FormulaCount.ToString());
            s.ClearContents(0, 1);
            Check("contador: al limpiar", "0", wb.FormulaCount.ToString());
            wb.Recalculate();
            Check("contador: reparado por el grafo", "0", wb.FormulaCount.ToString());
            s.SetInput(2, 1, "=A3+1");
            wb.Recalculate();
            Check("contador: reparado al añadir", "1", wb.FormulaCount.ToString());
            wb.MarkFullRecalc();
            Check("contador: sucio tras operación estructural", "True", wb.FormulaCountDirty.ToString());
        }

        /// <summary>
        /// El aviso de compatibilidad recorre el AST (ya cacheado por el
        /// recálculo) y detecta funciones desconocidas anidadas.
        /// </summary>
        private static void TestCompatibilityScanner()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            s.SetInput(0, 0, "=FOOBAR(1)");
            s.SetInput(1, 0, "=SUMA(FOOBAR(1);2)");
            s.SetInput(2, 0, "=SI(A1>0;FOOBAR(2);1)");
            CompatibilityScanner.ScanFormulas(wb);
            Check("compatibilidad: detecta función desconocida", "True",
                wb.UnsupportedFunctions.Contains("FOOBAR").ToString());
            Check("compatibilidad: no marca las conocidas", "False",
                wb.UnsupportedFunctions.Contains("SUMA").ToString());
        }

        /// <summary>
        /// La estimación no debe dispararse con hojas dispersas: cuando el área
        /// de dimension pasa del umbral se cuentan las celdas reales del XML.
        /// </summary>
        private static void TestSparseEstimate()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            s.SetNumber(0, 0, 1);
            s.SetNumber(1048575, 16383, 2);   // A1 y XFD1048576: área enorme, 2 celdas
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
                "mini-sparse-" + Guid.NewGuid().ToString("N") + ".xlsx");
            try
            {
                XlsxIO.Save(wb, path);
                long estimate = XlsxIO.EstimateCells(path);
                Check("estimación dispersa: cuenta celdas reales", "2", estimate.ToString());
            }
            finally
            {
                try { if (File.Exists(path)) File.Delete(path); } catch (Exception caught) { Diagnostics.NoteOnce("limpieza de prueba", caught); }
            }
        }

        /// <summary>
        /// La estimación previa de celdas (para avisar antes de abrir un libro
        /// grande) lee la etiqueta dimension y debe coincidir con lo guardado.
        /// </summary>
        private static void TestLargeBookEstimate()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            for (int r = 0; r < 100; r++)
                for (int c = 0; c < 20; c++)
                    s.SetNumber(r, c, r + c);
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
                "mini-est-" + Guid.NewGuid().ToString("N") + ".xlsx");
            try
            {
                XlsxIO.Save(wb, path);
                Check("estimación de celdas al abrir", "2000", XlsxIO.EstimateCells(path).ToString());
                long otherThread = -2;
                System.Threading.Thread thread = new System.Threading.Thread(
                    new System.Threading.ThreadStart(delegate { otherThread = XlsxIO.EstimateCells(path); }));
                thread.Start();
                thread.Join();
                Check("estimación de celdas en otro hilo", "2000", otherThread.ToString());
                Workbook loaded = null;
                System.Threading.Thread loader = new System.Threading.Thread(
                    new System.Threading.ThreadStart(delegate { loaded = XlsxIO.Load(path); }));
                loader.Start();
                loader.Join();
                XlsxIO.RefreshSourceInfo(loaded, path);
                Check("origen XLSX tras carga en otro hilo", "si", loaded != null && loaded.XlsxSource != null ? "si" : "no");
            }
            finally
            {
                try { if (File.Exists(path)) File.Delete(path); } catch (Exception caught) { Diagnostics.NoteOnce("limpieza de prueba", caught); }
            }
        }

        /// <summary>
        /// Al exportar CSV, un texto que pueda leerse como fórmula se protege con
        /// apóstrofo aunque empiece por espacios o tabuladores; los números no se
        /// tocan.
        /// </summary>
        private static void TestCsvInjection()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            string[] values = { "=1+1", " =1+1", "\t=1+1", "+1", " -5", "@SUM(A1)", "normal", "123" };
            for (int i = 0; i < values.Length; i++) s.SetTextLiteral(i, 0, values[i]);
            s.SetNumber(values.Length, 0, -5);
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
                "mini-csv-" + Guid.NewGuid().ToString("N") + ".csv");
            try
            {
                FileIO.Save(wb, path);
                string[] lines = File.ReadAllLines(path);
                Check("csv: =1+1", "'=1+1", lines[0]);
                Check("csv: espacio y =", "' =1+1", lines[1]);
                Check("csv: tabulador y =", "\"'\t=1+1\"", lines[2]);
                Check("csv: +1", "'+1", lines[3]);
                Check("csv: espacio y -5", "' -5", lines[4]);
                Check("csv: @", "'@SUM(A1)", lines[5]);
                Check("csv: texto normal", "normal", lines[6]);
                Check("csv: texto numérico", "123", lines[7]);
                Check("csv: número negativo intacto", "-5", lines[8]);
            }
            finally
            {
                try { if (File.Exists(path)) File.Delete(path); } catch (Exception caught) { Diagnostics.NoteOnce("limpieza de prueba", caught); }
            }
        }

        /// <summary>
        /// TASA, DIAS360, FRECUENCIA y PRONOSTICO, las que faltaban según la
        /// auditoría.
        /// </summary>
        private static void TestFinancialAndRangeFunctions()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            s.SetNumber(20, 0, 12);
            s.SetInput(20, 1, "=PAGO(0.03;12;1000)");
            s.SetNumber(20, 2, 1000);
            CheckNum("TASA recupera el 3 %", 0.03, Calc(wb, "=TASA(A21;B21;C21)"));
            CheckNum("DIAS360 31-ene a 31-mar", 60,
                Calc(wb, "=DIAS360(FECHA(2024;1;31);FECHA(2024;3;31))"));
            CheckNum("DIAS360 EE. UU. 29-feb a 31-mar", 30,
                Calc(wb, "=DIAS360(FECHA(2024;2;29);FECHA(2024;3;31))"));
            CheckNum("DIAS360 europeo 29-feb a 31-mar", 31,
                Calc(wb, "=DIAS360(FECHA(2024;2;29);FECHA(2024;3;31);1)"));

            Workbook wb2 = Book();
            Sheet s2 = wb2.Sheets[0];
            for (int i = 0; i < 6; i++) s2.SetNumber(i, 1, i + 1);
            s2.SetNumber(0, 2, 2);
            s2.SetNumber(1, 2, 4);
            s2.SetInput(0, 4, "=FRECUENCIA(B1:B6;C1:C2)");
            for (int i = 0; i < 4; i++)
            {
                s2.SetNumber(i, 6, i + 1);
                s2.SetNumber(i, 7, (i + 1) * 2);
            }
            wb2.Recalculate();
            Check("FRECUENCIA: primer grupo", "2", s2.GetCell(0, 4).Value.ToDisplayString());
            CheckNum("FRECUENCIA: segundo grupo", 2, s2.GetCell(1, 4).Value);
            CheckNum("FRECUENCIA: tercer grupo", 2, s2.GetCell(2, 4).Value);
            CheckNum("PRONOSTICO", 10, Calc(wb2, "=PRONOSTICO(5;H1:H4;G1:G4)"));
        }

        /// <summary>
        /// Herramientas de datos: quitar duplicados, texto en columnas, ordenar
        /// por varios niveles, ocultar filas y crear formato condicional.
        /// </summary>
        private static string FindParityDir()
        {
            string dir = AppDomain.CurrentDomain.BaseDirectory;
            for (int i = 0; i < 8 && !string.IsNullOrEmpty(dir); i++)
            {
                string candidate = Path.Combine(dir, "tests", "parity");
                if (Directory.Exists(candidate)) return candidate;
                candidate = Path.Combine(dir, "parity");
                if (Directory.Exists(candidate)) return candidate;
                dir = Path.GetDirectoryName(dir);
            }
            return null;
        }

        private static void TestPivotRoundTrip()
        {
            string dir = AppDomain.CurrentDomain.BaseDirectory;
            string fixture = null;
            for (int i = 0; i < 8 && !string.IsNullOrEmpty(dir); i++)
            {
                string candidate = Path.Combine(dir, "tests", "corpus", "pivot.xlsx");
                if (File.Exists(candidate)) { fixture = candidate; break; }
                candidate = Path.Combine(dir, "corpus", "pivot.xlsx");
                if (File.Exists(candidate)) { fixture = candidate; break; }
                dir = Path.GetDirectoryName(dir);
            }
            if (fixture == null) return;
            string output = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "pivot-rt-" + Guid.NewGuid().ToString("N") + ".xlsx");
            try
            {
                Workbook loaded = FileIO.Open(fixture);
                Check("pivote: lee tabla de Excel", "si", loaded.Sheets[0].PivotRanges.Count > 0 ? "si" : "no");
                FileIO.Save(loaded, output);
                Workbook reloaded = FileIO.Open(output);
                Check("pivote: conserva tabla al guardar", "si", reloaded.Sheets[0].PivotRanges.Count > 0 ? "si" : "no");
                using (System.IO.Compression.ZipArchive zip = System.IO.Compression.ZipFile.OpenRead(output))
                {
                    bool table = false, cache = false;
                    foreach (System.IO.Compression.ZipArchiveEntry e in zip.Entries)
                    {
                        if (e.FullName.StartsWith("xl/pivotTables/", StringComparison.OrdinalIgnoreCase)) table = true;
                        if (e.FullName.StartsWith("xl/pivotCache/", StringComparison.OrdinalIgnoreCase)) cache = true;
                    }
                    Check("pivote: parte OOXML", "si", table ? "si" : "no");
                    Check("pivote: cache OOXML", "si", cache ? "si" : "no");
                }
            }
            finally
            {
                try { if (File.Exists(output)) File.Delete(output); } catch (Exception caught) { Diagnostics.NoteOnce("error tolerado", caught); }
            }
        }

        private static void TestParityGolden()
        {
            string dir = FindParityDir();
            if (dir == null) return;
            string casesPath = Path.Combine(dir, "cases.tsv");
            string goldenPath = Path.Combine(dir, "excel.tsv");
            if (!File.Exists(casesPath) || !File.Exists(goldenPath)) return;
            Workbook wb = Book();
            Sheet s = wb.ActiveSheet;
            for (int i = 0; i < 10; i++) { s.SetNumber(i, 0, i + 1); s.SetNumber(i, 1, 2 * (i + 1)); }
            int[] c = { 2, 4, 8 }; for (int i = 0; i < 3; i++) s.SetNumber(i, 2, c[i]);
            int[] d = { 1, 2, 3 }; for (int i = 0; i < 3; i++) s.SetNumber(i, 3, d[i]);
            int[] e = { 10, 20, 30 }; for (int i = 0; i < 3; i++) s.SetNumber(i, 4, e[i]);
            int[] f = { 15, 15, 30 }; for (int i = 0; i < 3; i++) s.SetNumber(i, 5, f[i]);
            int[] g = { 1, 2, 2, 3, 3 }; for (int i = 0; i < 5; i++) s.SetNumber(i, 6, g[i]);
            int[] h = { 1, 2, 3, 4 }; for (int i = 0; i < 4; i++) s.SetNumber(i, 7, h[i]);
            int[] j = { -1000, 300, 400, 500 }; for (int i = 0; i < 4; i++) s.SetNumber(i, 9, j[i]);
            int[] k = { 3, 1, 2 }; for (int i = 0; i < 3; i++) s.SetNumber(i, 10, k[i]);
            s.SetTextLiteral(0, 11, "Zona"); s.SetTextLiteral(0, 12, "Ventas"); s.SetTextLiteral(0, 13, "Coste");
            s.SetTextLiteral(1, 11, "Norte"); s.SetNumber(1, 12, 10); s.SetNumber(1, 13, 4);
            s.SetTextLiteral(2, 11, "Sur"); s.SetNumber(2, 12, 5); s.SetNumber(2, 13, 2);
            s.SetTextLiteral(3, 11, "Norte"); s.SetNumber(3, 12, 20); s.SetNumber(3, 13, 8);
            s.SetTextLiteral(5, 11, "Zona"); s.SetTextLiteral(6, 11, "Norte");
            s.SetTextLiteral(7, 11, "Zona"); s.SetTextLiteral(8, 11, "Sur");
            s.SetNumber(30, 0, 1); s.SetNumber(30, 1, 2); s.SetNumber(31, 0, 3); s.SetNumber(31, 1, 4);
            s.SetNumber(30, 2, 45292); s.SetNumber(31, 2, 45383); s.SetNumber(32, 2, 45474); s.SetNumber(33, 2, 45566);
            string[] cases = File.ReadAllLines(casesPath);
            string[] golden = File.ReadAllLines(goldenPath);
            Dictionary<string, string[]> expected = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
            foreach (string line in golden)
            {
                string[] parts = line.Split('	');
                if (parts.Length >= 3) expected[parts[0].TrimStart('﻿')] = parts;
            }
            foreach (string line in cases)
            {
                if (string.IsNullOrEmpty(line) || line.StartsWith("name	", StringComparison.Ordinal)) continue;
                string[] parts = line.Split('	');
                if (parts.Length != 2) continue;
                string name = parts[0], formula = parts[1];
                string[] exp;
                if (!expected.TryGetValue(name, out exp)) continue;
                for (int r = 0; r < 20; r++)
                    for (int col = 14; col < 20; col++) s.SetInput(r, col, "");
                s.SetInput(0, 14, "=" + formula);
                wb.Recalculate();
                CellValue v = s.GetCell(0, 14).Value;
                string kind = exp[1], text = exp.Length > 2 ? exp[2] : "";
                bool ok = false;
                if (kind == "number")
                {
                    double want;
                    if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out want))
                    {
                        double got = v.Kind == ValueKind.Array && v.Values != null && v.Values.Count > 0 ? v.Values[0].Number : v.Number;
                        ok = v.Kind == ValueKind.Number || (v.Kind == ValueKind.Array && v.Values != null && v.Values.Count > 0);
                        ok = ok && Math.Abs(got - want) <= Math.Max(1e-7, Math.Abs(want) * 2e-6);
                    }
                }
                else if (kind == "text") ok = v.Kind == ValueKind.Text && string.Equals(v.Text ?? "", text, StringComparison.Ordinal);
                else if (kind == "error") ok = v.IsError;
                else if (kind == "bool") ok = v.Kind == ValueKind.Bool;
                Check("paridad: " + name, "si", ok ? "si" : "no");
            }
        }

        private static void TestParityDispositions()
        {
            string dir = FindParityDir();
            if (dir == null) return;
            string funcPath = Path.Combine(dir, "functions-canonical.tsv");
            string casePath = Path.Combine(dir, "cases.tsv");
            string dispPath = Path.Combine(dir, "dispositions.tsv");
            if (!File.Exists(funcPath) || !File.Exists(casePath) || !File.Exists(dispPath)) return;
            HashSet<string> functions = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string line in File.ReadAllLines(funcPath, Encoding.Default))
            {
                string[] p = line.Split('	');
                if (p.Length >= 2 && p[1].Length > 0) functions.Add(p[1]);
            }
            HashSet<string> cases = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string line in File.ReadAllLines(casePath))
            {
                if (line.StartsWith("name	", StringComparison.Ordinal)) continue;
                string[] p = line.Split('	');
                if (p.Length == 2) cases.Add(p[0]);
            }
            HashSet<string> dispositions = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string line in File.ReadAllLines(dispPath))
            {
                if (line.StartsWith("name	", StringComparison.Ordinal)) continue;
                string[] p = line.Split('	');
                if (p.Length >= 2) dispositions.Add(p[0]);
            }
            int unclassified = 0;
            foreach (string name in functions)
                if (!cases.Contains(name) && !dispositions.Contains(name)) unclassified++;
            Check("paridad: inventario 442", "442", functions.Count.ToString());
            Check("paridad: todas clasificadas", "si", unclassified == 0 ? "si" : "no");
            Check("paridad: disposiciones", "50", dispositions.Count.ToString());
        }

        private static void TestPhase1Functions()
        {
            Workbook wb = Book();
            CheckNum("COMBINA", 15, Calc(wb, "=COMBINA(5;2)"));
            CheckNum("PERMUTATIONA", 9, Calc(wb, "=PERMUTATIONA(3;2)"));
            CheckNum("MULTINOMIAL", 10, Calc(wb, "=MULTINOMIAL(2;3)"));
            CheckClose("SQRTPI", Math.Sqrt(Math.PI * 4), Calc(wb, "=SQRTPI(4)"), 1e-9);
            CheckNum("SERIESSUM", 34, Calc(wb, "=SERIESSUM(2;1;1;{1;2;3})"));
            CheckNum("SUMX2MY2", -20, Calc(wb, "=SUMX2MY2({1;2};{3;4})"));
            CheckNum("SUMX2PY2", 30, Calc(wb, "=SUMX2PY2({1;2};{3;4})"));
            CheckNum("SUMXMY2", 8, Calc(wb, "=SUMXMY2({1;2};{3;4})"));
            CheckNum("CEILING.PRECISE negativo", -4, Calc(wb, "=CEILING.PRECISE(-4.3;2)"));
            CheckNum("FLOOR.PRECISE negativo", -6, Calc(wb, "=FLOOR.PRECISE(-4.3;2)"));
            Check("BASE", "FF", Calc(wb, "=BASE(255;16)").ToDisplayString());
            CheckNum("DECIMAL", 255, Calc(wb, "=DECIMAL(\"FF\";16)"));
            Check("UNICHAR", "A", Calc(wb, "=UNICHAR(65)").ToDisplayString());
            CheckNum("UNICODE", 65, Calc(wb, "=UNICODE(\"A\")"));
            CheckNum("LENB", 2, Calc(wb, "=LENB(\"AB\")"));
            Check("LEFTB", "A", Calc(wb, "=LEFTB(\"AB\";1)").ToDisplayString());
            Check("MIDB", "BC", Calc(wb, "=MIDB(\"ABCD\";2;2)").ToDisplayString());
            Check("RIGHTB", "CD", Calc(wb, "=RIGHTB(\"ABCD\";2)").ToDisplayString());
            CheckNum("FINDB", 2, Calc(wb, "=FINDB(\"B\";\"ABC\")"));
            Check("REPLACEB", "AXC", Calc(wb, "=REPLACEB(\"ABC\";2;1;\"X\")").ToDisplayString());
            CheckNum("NETWORKDAYS.INTL fin de semana", 5,
                Calc(wb, "=NETWORKDAYS.INTL(DATE(2024;1;1);DATE(2024;1;7);1)"));
            CheckNum("NETWORKDAYS.INTL solo domingo", 6,
                Calc(wb, "=NETWORKDAYS.INTL(DATE(2024;1;1);DATE(2024;1;7);11)"));
            Check("NETWORKDAYS.INTL mascara", "5",
                Calc(wb, "=NETWORKDAYS.INTL(DATE(2024;1;1);DATE(2024;1;7);\"0000011\")").ToDisplayString());
            Check("WORKDAY.INTL", "8",
                Calc(wb, "=DAY(WORKDAY.INTL(DATE(2024;1;5);1;1))").ToDisplayString());
            Check("WORKDAY.INTL solo domingo", "6",
                Calc(wb, "=DAY(WORKDAY.INTL(DATE(2024;1;5);1;11))").ToDisplayString());
        }

        private static void TestPhase2Functions()
        {
            Workbook wb = Book();
            CheckClose("FISHER", 0.5493061443340549, Calc(wb, "=FISHER(0.5)"), 1e-10);
            CheckClose("FISHERINV", 0.5, Calc(wb, "=FISHERINV(0.5493061443340549)"), 1e-10);
            CheckClose("GAMMALN.PRECISE", Math.Log(24), Calc(wb, "=GAMMALN.PRECISE(5)"), 1e-10);
            CheckNum("PERCENTILE.EXC", 2.5, Calc(wb, "=PERCENTILE.EXC({1;2;3;4};0.5)"));
            CheckNum("QUARTILE.EXC", 2.5, Calc(wb, "=QUARTILE.EXC({1;2;3;4};2)"));
            CheckClose("PERCENTRANK.EXC", 0.4, Calc(wb, "=PERCENTRANK.EXC({1;2;3;4};2)"), 1e-10);
            CellValue mode = Calc(wb, "=MODE.MULT({1;2;2;3;3})");
            Check("MODE.MULT", "2", mode.Kind == ValueKind.Array && mode.Values.Count == 2 ? mode.Values[0].ToDisplayString() : "?");
            CheckNum("MODE.SNGL", 2, Calc(wb, "=MODE.SNGL({1;2;2;3;3})"));
            CellValue logest = Calc(wb, "=LOGEST({2;4;8};{1;2;3})");
            if (logest.Kind == ValueKind.Array && logest.Values != null && logest.Values.Count >= 2)
            {
                CheckClose("LOGEST m", 2, logest.Values[0], 1e-9);
                CheckClose("LOGEST b", 1, logest.Values[1], 1e-9);
            }
            else Check("LOGEST", "matriz", logest.ToDisplayString());
            CheckNum("SKEW.P", 0, Calc(wb, "=SKEW.P({1;2;3})"));
            CheckClose("CHISQ.TEST", 0.1888756028, Calc(wb, "=CHISQ.TEST({10;20;30};{15;15;30})"), 1e-5);
        }

        private static void TestPhase3Functions()
        {
            Workbook wb = Book();
            CheckClose("PDURATION", Math.Log(2) / Math.Log(1.1), Calc(wb, "=PDURATION(0.1;1000;2000)"), 1e-9);
            CheckClose("RRI", 0.1, Calc(wb, "=RRI(2;1000;1210)"), 1e-9);
            CheckClose("MIRR", 0.0981, Calc(wb, "=MIRR({-1000;300;400;500};0.1;0.12)"), 1e-3);
            CheckNum("ACCRINTM", 25, Calc(wb, "=ACCRINTM(DATE(2024;1;1);DATE(2024;7;1);0.05;1000;0)"));
            CheckNum("COUPDAYS", 180, Calc(wb, "=COUPDAYS(DATE(2024;1;15);DATE(2025;1;1);2;0)"));
            CheckNum("COUPDAYBS", 14, Calc(wb, "=COUPDAYBS(DATE(2024;1;15);DATE(2025;1;1);2;0)"));
            CheckNum("COUPDAYSNC", 166, Calc(wb, "=COUPDAYSNC(DATE(2024;1;15);DATE(2025;1;1);2;0)"));
            CheckNum("COUPNUM", 2, Calc(wb, "=COUPNUM(DATE(2024;1;15);DATE(2025;1;1);2;0)"));
            Check("COUPPCD", "1", Calc(wb, "=DAY(COUPPCD(DATE(2024;1;15);DATE(2025;1;1);2;0))").ToDisplayString());
            Check("COUPNCD", "1", Calc(wb, "=DAY(COUPNCD(DATE(2024;1;15);DATE(2025;1;1);2;0))").ToDisplayString());
        }

        private static void TestPhase4Functions()
        {
            Workbook wb = Book();
            Sheet s = wb.ActiveSheet;
            s.SetNumber(0, 0, 3); s.SetNumber(1, 0, 1); s.SetNumber(2, 0, 2);
            s.SetNumber(0, 1, 3); s.SetNumber(1, 1, 1); s.SetNumber(2, 1, 2);
            CellValue sorted = Calc(wb, "=SORTBY(A1:A3;B1:B3;1)");
            CellValue sortedDesc = Calc(wb, "=SORTBY(A1:A3;B1:B3;-1)");
            Check("SORTBY descendente", "3", sortedDesc.Values[0].ToDisplayString());
            CheckNum("AREAS", 1, Calc(wb, "=AREAS(A1)"));
            CheckClose("BESSELJ", 0.7651976866, Calc(wb, "=BESSELJ(1;0)"), 1e-8);
            CheckClose("BESSELI", 1.2660658778, Calc(wb, "=BESSELI(1;0)"), 1e-8);
            CheckClose("BESSELK", 0.421024421083418, Calc(wb, "=BESSELK(1;0)"), 1e-7);
            CheckClose("BESSELY", 0.0882569713977081, Calc(wb, "=BESSELY(1;0)"), 1e-8);
            CheckClose("ERF", 0.8427007929497149, Calc(wb, "=ERF(1)"), 1e-12);
            CheckClose("ERFC", 0.1572992070502851, Calc(wb, "=ERFC(1)"), 1e-12);
            CheckNum("DELTA", 1, Calc(wb, "=DELTA(5;5)"));
            CheckNum("GESTEP", 1, Calc(wb, "=GESTEP(5;4)"));
            Check("BESSELK finito", "si", Calc(wb, "=BESSELK(1;0)").Kind == ValueKind.Number ? "si" : "no");
            Check("BESSELY finito", "si", Calc(wb, "=BESSELY(1;0)").Kind == ValueKind.Number ? "si" : "no");
        }

        private static void TestPhase5Functions()
        {
            Workbook wb = Book();
            CheckNum("FORECAST.ETS", 5, Calc(wb, "=FORECAST.ETS(5;{1;2;3;4};{1;2;3;4})"));
            CellValue conf = Calc(wb, "=FORECAST.ETS.CONFINT(5;{1;2;3;4};{1;2;3;4})");
            Check("FORECAST.ETS.CONFINT", "positivo", conf.Kind == ValueKind.Number && conf.Number >= 0 ? "positivo" : "no");
            CheckNum("FORECAST.ETS.SEASONALITY", 0, Calc(wb, "=FORECAST.ETS.SEASONALITY({1;2;3;4};{1;2;3;4};1)"));
            CheckClose("FORECAST.ETS.STAT RMSE", 0, Calc(wb, "=FORECAST.ETS.STAT({1;2;3;4};{1;2;3;4};7)"), 1e-9);
        }

        private static void TestDataTools()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            s.SetInput(1, 0, "uno"); s.SetNumber(1, 1, 1);
            s.SetInput(2, 0, "dos"); s.SetNumber(2, 1, 2);
            s.SetInput(3, 0, "uno"); s.SetNumber(3, 1, 3);
            int removed = DataTools.RemoveDuplicates(s, 1, 0, 3, 1, new bool[] { true, false }, null);
            Check("duplicados: filas quitadas", "1", removed.ToString());
            Check("duplicados: queda la primera", "uno", s.GetCell(1, 0).Value.ToDisplayString());
            Check("duplicados: la tercera sube", "dos", s.GetCell(2, 0).Value.ToDisplayString());

            Workbook wb2 = Book();
            Sheet s2 = wb2.Sheets[0];
            s2.SetInput(0, 0, "Luis;32;Bogotá");
            s2.SetInput(1, 0, "Ana;28;Cali");
            int split = DataTools.TextToColumns(s2, 0, 0, 1, 0, ';', null);
            Check("texto en columnas: celdas", "2", split.ToString());
            Check("texto en columnas: tercera parte", "Bogotá", s2.GetCell(0, 2).Value.Text);

            Workbook wb3 = Book();
            Sheet s3 = wb3.Sheets[0];
            s3.SetInput(0, 0, "b"); s3.SetNumber(0, 1, 2);
            s3.SetInput(1, 0, "a"); s3.SetNumber(1, 1, 2);
            s3.SetInput(2, 0, "a"); s3.SetNumber(2, 1, 1);
            DataTools.SortMulti(s3, 0, 0, 2, 1, new int[] { 0, 1 }, new bool[] { true, true }, null);
            Check("orden multinivel: primera", "a", s3.GetCell(0, 0).Value.ToDisplayString());
            Check("orden multinivel: segunda", "a", s3.GetCell(1, 0).Value.ToDisplayString());
            Check("orden multinivel: tercera", "b", s3.GetCell(2, 0).Value.ToDisplayString());
            CheckNum("orden multinivel: clave numérica", 1, s3.GetCell(0, 1).Value);

            DataTools.SetRowsHidden(s3, 0, 1, true, null);
            Check("ocultar filas", "True",
                (s3.HiddenRows.Contains(0) && s3.HiddenRows.Contains(1)).ToString());
            DataTools.SetRowsHidden(s3, 0, 1, false, null);
            Check("mostrar filas", "False", s3.HiddenRows.Contains(0).ToString());

            DataTools.SetColsHidden(s3, 1, 1, true, null);
            Check("ocultar columna", "True", s3.HiddenCols.Contains(1).ToString());
            DataTools.SetColsHidden(s3, 1, 1, false, null);

            ConditionalFormat cf = DataTools.AddConditionalFormat(s3, 0, 0, 2, 0,
                "cellIs", "greaterThan", "5", null, null);
            Check("formato condicional: creado", "True",
                (cf != null && s3.ConditionalFormats.Count == 1).ToString());
            Check("formato condicional: operador", "greaterThan",
                s3.ConditionalFormats[0].Rules[0].Operator);

            // Dependiente de un derrame (solo celdas derramadas, sin el ancla).
            Workbook wb4 = Book();
            Sheet s4 = wb4.Sheets[0];
            s4.SetInput(0, 3, "=SECUENCIA(3)");
            s4.SetInput(0, 4, "=SUMA(D2:D3)");
            wb4.Recalculate();
            CheckNum("derrame: dependiente de las celdas derramadas", 5, s4.GetCell(0, 4).Value);
            s4.SetInput(0, 3, "=SECUENCIA(3)+10");
            wb4.Recalculate();
            CheckNum("derrame: dependiente tras cambiar el dueño", 25, s4.GetCell(0, 4).Value);

            // Ordenar y quitar duplicados traducen las fórmulas.
            Workbook wb5 = Book();
            Sheet s5 = wb5.Sheets[0];
            s5.SetNumber(0, 0, 3); s5.SetInput(0, 1, "=A1*10");
            s5.SetNumber(1, 0, 1); s5.SetInput(1, 1, "=A2*10");
            s5.SetNumber(2, 0, 2); s5.SetInput(2, 1, "=A3*10");
            wb5.Recalculate();
            DataTools.SortMulti(s5, 0, 0, 2, 1, new int[] { 0 }, new bool[] { true }, null);
            wb5.Recalculate();
            CheckNum("ordenar: fórmula traducida 1", 10, s5.GetCell(0, 1).Value);
            CheckNum("ordenar: fórmula traducida 2", 20, s5.GetCell(1, 1).Value);
            CheckNum("ordenar: fórmula traducida 3", 30, s5.GetCell(2, 1).Value);

            Workbook wb6 = Book();
            Sheet s6 = wb6.Sheets[0];
            s6.SetInput(0, 0, "x"); s6.SetInput(0, 1, "=A1&\"!\"");
            s6.SetInput(1, 0, "x"); s6.SetInput(1, 1, "=A2&\"!\"");
            s6.SetInput(2, 0, "y"); s6.SetInput(2, 1, "=A3&\"!\"");
            wb6.Recalculate();
            int quitadas = DataTools.RemoveDuplicates(s6, 0, 0, 2, 1, new bool[] { true, false }, null);
            wb6.Recalculate();
            Check("duplicados: una fila", "1", quitadas.ToString());
            Check("duplicados: fórmula traducida", "y!", s6.GetCell(1, 1).Value.ToDisplayString());

            // Texto en columnas no toca las fórmulas.
            Workbook wb7 = Book();
            Sheet s7 = wb7.Sheets[0];
            s7.SetInput(0, 0, "=SUMA(1;2)");
            s7.SetInput(1, 0, "Luis;32");
            wb7.Recalculate();
            DataTools.TextToColumns(s7, 0, 0, 1, 0, ';', null);
            Check("texto en columnas: fórmula intacta", "=SUMA(1;2)", s7.GetCell(0, 0).Raw ?? "");
            Check("texto en columnas: se dividió", "32", s7.GetCell(1, 1).Value.ToDisplayString());

            // Protección de hoja.
            Workbook wb8 = Book();
            Sheet s8 = wb8.Sheets[0];
            s8.SetNumber(0, 0, 2); s8.SetNumber(1, 0, 1);
            s8.IsProtected = true;
            string protegida = "sin error";
            try { DataTools.SortMulti(s8, 0, 0, 1, 0, new int[] { 0 }, new bool[] { true }, null); }
            catch (InvalidOperationException) { protegida = "bloqueado"; }
            Check("protección: herramienta bloqueada", "bloqueado", protegida);

            // Derrames: borrar una celda derramada, al dueño o con ClearRange.
            Workbook wb9 = Book();
            Sheet s9 = wb9.Sheets[0];
            s9.SetInput(0, 0, "=SECUENCIA(3)");
            wb9.Recalculate();
            s9.SetInput(1, 0, "");
            wb9.Recalculate();
            Workbook copia9 = wb9.Clone();
            copia9.Recalculate();
            Check("derrame + borrado: incremental == completo", Snapshot(copia9), Snapshot(wb9));

            Workbook wb10 = Book();
            Sheet s10 = wb10.Sheets[0];
            s10.SetInput(0, 0, "=SECUENCIA(3)");
            wb10.Recalculate();
            s10.SetInput(0, 0, "");
            wb10.Recalculate();
            Workbook copia10 = wb10.Clone();
            copia10.Recalculate();
            Check("derrame + borrar dueño: incremental == completo", Snapshot(copia10), Snapshot(wb10));

            Workbook wb11 = Book();
            Sheet s11 = wb11.Sheets[0];
            s11.SetInput(0, 0, "=SECUENCIA(3)");
            wb11.Recalculate();
            s11.ClearRange(0, 0, 2, 0);
            wb11.Recalculate();
            Workbook copia11 = wb11.Clone();
            copia11.Recalculate();
            Check("derrame + ClearRange: incremental == completo", Snapshot(copia11), Snapshot(wb11));
        }

        private static void TestFormatting()
        {
            CellValue v = CellValue.FromNumber(1234.5);
            CellStyle c = new CellStyle(); c.SetFormatValue(NumberFormatKind.Currency); c.SetDecimalsValue(2);
            Check("moneda", "$ 1.234,50", NumberFormatter.Format(v, c, 0.0));
            c = new CellStyle(); c.SetFormatValue(NumberFormatKind.Percent); c.SetDecimalsValue(1);
            Check("porcentaje", "50,0%", NumberFormatter.Format(CellValue.FromNumber(0.5), c, 0.0));
            c = new CellStyle(); c.SetFormatValue(NumberFormatKind.Number); c.SetDecimalsValue(0);
            Check("miles", "12.346", NumberFormatter.Format(CellValue.FromNumber(12345.6), c, 0.0));
        }
    }
}

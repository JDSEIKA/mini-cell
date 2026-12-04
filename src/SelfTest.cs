using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace CalcRapido
{
    public static class SelfTest
    {
        private static int _passed;
        private static int _failed;
        private static readonly List<string> _failures = new List<string>();

        public static int Run()
        {
            _passed = 0; _failed = 0; _failures.Clear();
            TestArithmetic();
            TestAggregates();
            TestLogic();
            TestText();
            TestLookup();
            TestDates();
            TestIncrementalCalculation();
            TestIncrementalMatchesFull();
            TestCalculationJob();
            TestSpillRetention();
            TestOdsTrailingEmptyRows();
            TestNewFunctions();
            TestFinancialAndRangeFunctions();
            TestDataTools();
            TestCsvDate1904();
            TestDeltaUndo();
            TestStructuralUndo();
            TestErrorsAndCycles();
            TestRefsAndTranslation();
            TestFormatting();
            TestParsing();
            TestIo();
            TestOdsIo();
            TestCellStoreApi();
            Console.WriteLine();
            Console.WriteLine("Pruebas: " + _passed + " correctas, " + _failed + " fallidas.");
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
            IReadOnlyDictionary<long, Cell> readOnly = s.Store;
            Check("cellstore: IReadOnlyDictionary", "2", readOnly.Count.ToString(CultureInfo.InvariantCulture));
            IReadOnlyCellStore readOnlyCells = s.Cells;
            Check("cellstore: solo lectura", "True",
                readOnlyCells.TryGetValue(CellStore.Key(2, 3), out value).ToString());
            ICellStore primary = s.Store;
            primary.Set(9, 9, new Cell());
            Check("cellstore: ICellStore", "1", primary.Get(9, 9) == null ? "0" : "1");
            IDictionary<long, Cell> adapter = s.Store.AsDictionary();
            Check("cellstore: adaptador", "1",
                adapter[CellStore.Key(9, 9)] == null ? "0" : "1");
            adapter.Remove(CellStore.Key(9, 9));
            Check("cellstore: adaptador elimina", "True", (s.Cells.Get(9, 9) == null).ToString());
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
            Check("texto porcentaje", "12,5%", NumberFormatter.Format(c.Value, c.EffectiveStyle));
        }

        private static void TestIo()
        {
            string dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "CalcRapidoTest_" + Guid.NewGuid().ToString("N"));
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
                st.Bold = true;
                st.Format = NumberFormatKind.Currency;
                st.FillColor = System.Drawing.Color.FromArgb(255, 240, 200);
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
                try { Directory.Delete(dir, true); } catch { }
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
                s.Merges.Add(new MergeRange(2, 0, 2, 1));
                wb.Recalculate();
                OdsIO.Save(wb, path);
                Workbook loaded = OdsIO.Load(path);
                Check("ods: texto", "Hola", loaded.Sheets[0].GetCell(0, 0).Value.Text);
                CheckNum("ods: fórmula", 20, loaded.Sheets[0].GetCell(0, 1).Value);
                Check("ods: combinación", "1", loaded.Sheets[0].Merges.Count.ToString());
            }
            catch (Exception ex)
            {
                _failed++;
                _failures.Add("ODS: " + ex.Message);
            }
            finally
            {
                try { Directory.Delete(dir, true); } catch { }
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
            if (pending != null) pending.Cancel();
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
                        // del grafo y el caso de celdas vacías.
                        // Fórmulas sin derrame: el caso derrame + borrado sigue
                        // abierto y se reproduce por separado.
                        // Sin derrames en el bucle aleatorio: el caso derrame
                        // bloqueado + borrado se reproduce aparte (ver notas).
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
                try { Directory.Delete(dir, true); } catch { }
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
            date.Format = NumberFormatKind.Date;
            s.SetNumber(0, 0, 1462);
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
                try { if (File.Exists(path)) File.Delete(path); } catch { }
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
        private static void TestDataTools()
        {
            Workbook wb = Book();
            Sheet s = wb.Sheets[0];
            s.SetInput(1, 0, "uno"); s.SetNumber(1, 1, 1);
            s.SetInput(2, 0, "dos"); s.SetNumber(2, 1, 2);
            s.SetInput(3, 0, "uno"); s.SetNumber(3, 1, 3);
            int removed = DataTools.RemoveDuplicates(s, 1, 0, 3, 1, new bool[] { true, false });
            Check("duplicados: filas quitadas", "1", removed.ToString());
            Check("duplicados: queda la primera", "uno", s.GetCell(1, 0).Value.ToDisplayString());
            Check("duplicados: la tercera sube", "dos", s.GetCell(2, 0).Value.ToDisplayString());

            Workbook wb2 = Book();
            Sheet s2 = wb2.Sheets[0];
            s2.SetInput(0, 0, "Luis;32;Bogotá");
            s2.SetInput(1, 0, "Ana;28;Cali");
            int split = DataTools.TextToColumns(s2, 0, 0, 1, 0, ';');
            Check("texto en columnas: celdas", "2", split.ToString());
            Check("texto en columnas: tercera parte", "Bogotá", s2.GetCell(0, 2).Value.Text);

            Workbook wb3 = Book();
            Sheet s3 = wb3.Sheets[0];
            s3.SetInput(0, 0, "b"); s3.SetNumber(0, 1, 2);
            s3.SetInput(1, 0, "a"); s3.SetNumber(1, 1, 2);
            s3.SetInput(2, 0, "a"); s3.SetNumber(2, 1, 1);
            DataTools.SortMulti(s3, 0, 0, 2, 1, new int[] { 0, 1 }, new bool[] { true, true });
            Check("orden multinivel: primera", "a", s3.GetCell(0, 0).Value.ToDisplayString());
            Check("orden multinivel: segunda", "a", s3.GetCell(1, 0).Value.ToDisplayString());
            Check("orden multinivel: tercera", "b", s3.GetCell(2, 0).Value.ToDisplayString());
            CheckNum("orden multinivel: clave numérica", 1, s3.GetCell(0, 1).Value);

            DataTools.SetRowsHidden(s3, 0, 1, true);
            Check("ocultar filas", "True",
                (s3.HiddenRows.Contains(0) && s3.HiddenRows.Contains(1)).ToString());
            DataTools.SetRowsHidden(s3, 0, 1, false);
            Check("mostrar filas", "False", s3.HiddenRows.Contains(0).ToString());

            DataTools.SetColsHidden(s3, 1, 1, true);
            Check("ocultar columna", "True", s3.HiddenCols.Contains(1).ToString());
            DataTools.SetColsHidden(s3, 1, 1, false);

            ConditionalFormat cf = DataTools.AddConditionalFormat(s3, 0, 0, 2, 0,
                "cellIs", "greaterThan", "5", null);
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
            DataTools.SortMulti(s5, 0, 0, 2, 1, new int[] { 0 }, new bool[] { true });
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
            int quitadas = DataTools.RemoveDuplicates(s6, 0, 0, 2, 1, new bool[] { true, false });
            wb6.Recalculate();
            Check("duplicados: una fila", "1", quitadas.ToString());
            Check("duplicados: fórmula traducida", "y!", s6.GetCell(1, 1).Value.ToDisplayString());

            // Texto en columnas no toca las fórmulas.
            Workbook wb7 = Book();
            Sheet s7 = wb7.Sheets[0];
            s7.SetInput(0, 0, "=SUMA(1;2)");
            s7.SetInput(1, 0, "Luis;32");
            wb7.Recalculate();
            DataTools.TextToColumns(s7, 0, 0, 1, 0, ';');
            Check("texto en columnas: fórmula intacta", "=SUMA(1;2)", s7.GetCell(0, 0).Raw ?? "");
            Check("texto en columnas: se dividió", "32", s7.GetCell(1, 1).Value.ToDisplayString());

            // Protección de hoja.
            Workbook wb8 = Book();
            Sheet s8 = wb8.Sheets[0];
            s8.SetNumber(0, 0, 2); s8.SetNumber(1, 0, 1);
            s8.IsProtected = true;
            string protegida = "sin error";
            try { DataTools.SortMulti(s8, 0, 0, 1, 0, new int[] { 0 }, new bool[] { true }); }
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
            CellStyle c = new CellStyle(); c.Format = NumberFormatKind.Currency; c.Decimals = 2;
            Check("moneda", "$ 1.234,50", NumberFormatter.Format(v, c));
            c = new CellStyle(); c.Format = NumberFormatKind.Percent; c.Decimals = 1;
            Check("porcentaje", "50,0%", NumberFormatter.Format(CellValue.FromNumber(0.5), c));
            c = new CellStyle(); c.Format = NumberFormatKind.Number; c.Decimals = 0;
            Check("miles", "12.346", NumberFormatter.Format(CellValue.FromNumber(12345.6), c));
        }
    }
}

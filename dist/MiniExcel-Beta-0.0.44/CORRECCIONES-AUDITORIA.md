# Correcciones de la auditoría estricta

Fecha: 2026-12-04
Base: Mini Excel Beta 0.0.30 (cambios posteriores en `main`)

## Ronda Beta 0.0.31 — deshacer acotado (D4) y contador de fórmulas (D12)

- `UndoManager.Trim` limita además las **celdas** retenidas por el historial
  (300.000): un pegado grande guarda dos clones por celda y varias operaciones
  seguidas podían crecer sin tope. `ChangeSet.Count` expone cuántas celdas
  guarda cada entrada.
- No cambia la semántica de deshacer: solo se descartan las entradas más
  antiguas cuando el historial excede el presupuesto.

## Ronda Beta 0.0.30 — CSV en streaming (C5)

- `LoadCsv` ya no hace `ReadAllBytes` + cadena + `List<List<string>>`: decide la
  codificación por BOM o muestra de 64 KB y parsea con `ReadRows` fila a fila
  sobre un `StreamReader`, escribiendo las celdas directamente.
- `DetectCsvEncoding` conserva el aviso de Windows-1252 cuando la muestra no es
  UTF-8 válida. Prueba nueva con saltos de línea y comillas dentro de un campo.

## Ronda Beta 0.0.29 — aviso de compatibilidad sobre el AST (C6)

- `FormulaNode.CollectFunctions` recorre el árbol (función, operandos y
  binarias) y `CompatibilityScanner` lo usa en vez de volver a lexear cada
  fórmula: la carga ya dejó el AST cacheado al recalcular. Detecta igual las
  funciones desconocidas anidadas. Prueba nueva.

## Ronda Beta 0.0.28 — grafo de dependencias por tandas (B3)

- `DependencyGraph.Builder` construye el grafo en dos fases reanudables: una
  hoja por paso (localización de fórmulas) y bloques de fórmulas por paso
  (extracción de precedentes). `CalculationJob` lo avanza con el mismo `Timer`
  que evalúa, así que preparar un recálculo completo ya no bloquea la interfaz.
- Medido con 20.000 fórmulas: `BeginCalculation` 382 ms → **11 ms**; 100 pasos
  de 400 con un peor paso de **30 ms**.
- `DependencyGraph.Build` queda como envoltorio (`Builder.Complete`) para el
  resto de llamadas.
- Prueba nueva: un recálculo completo por tandas da el mismo resultado que el
  completo y avanza en varios pasos.

## Ronda Beta 0.0.27 — auditoría de implementación (rondas A y E)

- **CSV reversible:** `CsvGuard.Protect` duplica el apóstrofo inicial y
  `TryUnprotect` lo recupera; `'=1+1`, `''texto`, `'texto` y `'` vuelven
  idénticos. Pruebas nuevas en el ciclo completo.
- **Estimación de celdas sin recortes heurísticos:** si el área de `dimension`
  cabe bajo el umbral se usa como cota superior; si no (o falta), se cuentan los
  elementos `<c>` de la hoja con `XmlReader` hasta el umbral, sin construir el
  modelo. Devuelve el umbral+1 cuando se supera, y el aviso dice «más de un
  millón de celdas». Las hojas de gráfico siguen contando 0.
- **Formato cacheado (A1):** `Model.cs` guarda los patrones por decimales.
  Medido: moneda 232 B/971 ns → 48 B/789 ns; porcentaje 152 B → 48 B por celda.
- **Pintado (A2):** `SheetGrid` cachea el ancho de cada texto por fuente
  (`MeasureCellText`) y las fuentes reducidas de fechas estrechas; antes medía
  cada celda en cada frame.
- **Pruebas aisladas y con filtro (E11):** cada prueba va en su `try/catch` y
  `SelfTest.Run(filtro)` permite ejecutar un subconjunto.
- **`CellStyle.Default` pasa a `internal` (E9)**: ya no se puede mutar el estilo
  por defecto desde fuera del ensamblado.

## Ronda Beta 0.0.26 — hojas de gráfico en la estimación

- `EstimateSheetCells` distingue una hoja de cálculo sin `dimension`
  («desconocido») de una parte que no es hoja de cálculo: si el XML termina sin
  `sheetData` (hoja de gráfico, de diálogo o de macros) cuenta 0 y la estimación
  sigue adelante. Antes, un libro con un gráfico quedaba como «desconocido» y
  solo se avisaba por tamaño. Prueba nueva con una parte reescrita sin
  `sheetData`.

## Ronda Beta 0.0.25 — ida y vuelta de CSV y estimación de libros

- **CSV:** exportación e importación comparten `CsvGuard` (misma regla: primer
  carácter no blanco). Al importar, un valor protegido se carga como texto, así
  que `" =1+1"` vuelve idéntico y `"=1+1"` no se convierte en fórmula. Los
  campos con tabulador se entrecomillan para que la detección de separador no
  los tome por un TSV. Pruebas nuevas: 9 de ida y vuelta.
- **Estimación de celdas:** `XlsxIO.EstimateCells` resuelve las hojas por las
  relaciones del libro (no por la ruta `xl/worksheets`), localiza `dimension`
  con `XmlReader` (prefijos y comillas simples incluidas) y devuelve −1
  (desconocido) cuando no puede saberlo; la interfaz, en ese caso, avisa por
  tamaño del archivo (≥ 8 MB) en lugar de interpretar el cero como «pequeño».
- **Hojas dispersas:** el área de `dimension` se recorta con el tamaño del XML
  de la hoja (una celda ocupa al menos ~20 bytes), para no avisar de un libro
  enorme cuando solo hay unas pocas celdas separadas. Prueba nueva.

## Ronda Beta 0.0.24 — CSV y libros grandes

- **CSV:** la protección contra inyección de fórmulas mira el primer carácter
  que no sea espacio, no solo `text[0]`. Comprobado abriendo el CSV con Excel
  2007 (COM) y con LibreOffice headless: sin la corrección, `" +1"` y `" -5"`
  entraban como fórmula y como número; con ella, todos los casos son texto.
  Prueba nueva: 9 variantes exportadas.
- **Libros grandes:** medido con hojas densas de números en este equipo
  (200.000 → 189 MB y 1,3 s; 500.000 → 277 MB y 2,7 s; 1.000.000 → 486 MB y
  5,9 s; 2.000.000 → 922 MB y 12,7 s). El aviso de >500.000 decía «puede
  superar 1 GB», que era falso a ese tamaño; ahora hay dos niveles (>500.000 y
  >1.000.000) con cifras reales. Además, `XlsxIO.EstimateCells` lee la etiqueta
  `dimension` de cada hoja (unos pocos KB) y la interfaz pregunta antes de
  abrir un `.xlsx` de más de un millón de celdas.
- **Prueba nueva:** la estimación previa coincide con las celdas guardadas.

## Ronda Beta 0.0.23 — deuda estructural

- **Un solo evaluador:** se eliminó `FormulaProgram` (RPN) y `Cell.Program`; el
  AST cacheado por celda es la única ruta de evaluación. Además de quitar la
  duplicación, la medida dio mejor: 20.000 fórmulas `=A+B*C` bajan de ~800 ms a
  ~650 ms (el programa asignaba instrucciones y una pila por evaluación).
- **Encabezados:** `DataTools.LooksLikeHeaders` ya no exige números en la
  segunda fila. Descarta filas con huecos, acepta formato de cabecera (negrita,
  relleno o borde inferior en la mayoría) y, en tablas solo de texto, acepta si
  la primera fila es única y alguna columna repite valores debajo. La creación
  de gráficos usa la misma heurística (antes miraba solo la primera celda).
- **Tolerancias financieras:** los valores sueltos (1e-6, 1e-7, 1e-9, 1e-10,
  1e-12, 1e-14) pasan a `FinanceTolerance` con nombre y comentario. Se añadió
  una batería de referencia con los ejemplos de Excel: VNA 1188,44; TIR 8,66 %;
  TASA 0,77 %; PAGO -1037,03; VF 2581,40; VA -59777,15, más los residuos de TIR
  y TASA y el caso de tasa cero (PAGO(0;10;1000) = -100).
- **Pruebas nuevas (16):** 5 de encabezados y 11 financieras.

## Ronda Beta 0.0.23 — calendario 1904 y formatos de fecha

- **Calendario 1904:** los lectores ya no desplazan los seriales 1462 días al
  abrir. El valor se guarda en el calendario del libro y el desplazamiento se
  aplica solo al mostrar (`NumberFormatter`/`ExcelNumberFormat`) y al
  interpretar fechas (`TryDate`/`ToSerial`), incluidas `AÑO`, `MES`, `DÍA`,
  `HOY`, `AHORA`, `FECHA`, `FECHANUMERO`, `DIA.LAB`, `DIAS.LAB`, `FIN.MES`,
  `FECHA.MES`, `NUM.DE.SEMANA`, `DIAS360` y `FRAC.AÑO`. Así `=B9*24` sobre un
  serial 0,5 da 12 y no 35100, y las fechas siguen saliendo bien. Se ajustaron
  también `.xls`, `.xlsx`, `.ods`, CSV, formato condicional y el botón de fecha
  rápida.
- **`mm` en formatos:** `dd/mm/yyyy hh:mm` pintaba el minuto como mes (18:04 en
  vez de 18:00, 12:01 en vez de 12:00). Ahora `m` es minuto detrás de la hora o
  delante de los segundos, y mes en el resto.
- **Pruebas nuevas (6):** serial 0 → 1/1/1904, `+1`, `*24`, `AÑO`, `MES`,
  `FECHA(1904;1;1)=0` y `FRAC.AÑO` con fechas del libro; más el CSV de 1904
  corregido a la semántica nueva.

## Ronda Beta 0.0.23 — pendientes menores (segunda pasada)

- **Búsquedas fallidas:** el índice numérico usa la misma canónica de 15 cifras
  que la comparación, así que una clave ausente es `#N/A` definitivo y se quitó
  el barrido de respaldo. `SI.ERROR(BUSCARV(…);"")` sobre tablas grandes deja de
  costar un recorrido por fórmula.
- **Comodines:** `BUSCARV`/`COINCIDIR` exactos aceptan `*`, `?` y `~` sobre texto
  (misma semántica que `CONTAR.SI`, ahora sin regex por comparación).
- **Agregados con índice:** `SUMAR.SI`, `CONTAR.SI`, `PROMEDIO.SI`,
  `SUMAR.SI.CONJUNTO`, `CONTAR.SI.CONJUNTO`, `MIN/MAX.SI.CONJUNTO` y `BUSCARX`
  exacto construyen un índice valor → posiciones por rango y pasada. Medido:
  2.000 fórmulas sobre 20.000 filas, 175 ms el primer recálculo y 58 ms el
  siguiente (antes eran decenas de millones de comparaciones).
- **Comparador único también al ordenar:** `DataTools.CompareValues` usa
  `CompareNumbers` y `TextComparer`; los vacíos siguen al final. La canónica es
  un redondeo, no una tolerancia, así que el orden es transitivo y `List.Sort` no
  puede quedar inconsistente.
- **`FRAC.AÑO` fino:** base 1 usa 366 solo si el 29 de febrero cae en el periodo
  cuando cruza de año sin llegar a un año; base 0 aplica la regla NASD del último
  día de febrero (compartida con `DIAS360`).
- **Pruebas nuevas (20):** comodines, índice numérico de 15 cifras, `BUSCARX`,
  agregados indexados (incluidos varios criterios), orden estable con empates
  numéricos y bordes de `FRAC.AÑO`.

## Ronda Beta 0.0.23 — correcciones de la revisión

- **Derrames bloqueados en las tres rutas:** al retirarse las celdas de un
  derrame, sus dependientes se recalculan en `Recalculate`, en
  `TryRecalculateSmall` y en el cálculo por tandas, no solo en el completo.
  `SpillBlocked` se limpia tras cada recálculo completo y `_spillBlockers` se
  reconstruye en cada uno, así que un derrame bloqueado ya no obliga a repetir
  el cálculo completo en cada edición.
- **Matrices evaluadas como precedente:** una fórmula matricial que se evalúa
  porque otra la referencia se derrama al final de la pasada
  (`FlushPendingSpills`). Era la causa de que el incremental mostrara el primer
  elemento donde el completo avisaba con `#¡DESBORDAMIENTO!`; la prueba aleatoria
  no lo veía porque el completo de rescate lo tapaba en cada paso.
- **Comparación numérica:** `EvalUtil.CompareNumbers` compara con 15 cifras
  significativas y `Apply` lleva a cero las cancelaciones de suma y resta, así
  `=0,1+0,2=0,3` es VERDADERO y `=(0,1+0,2-0,3)=0` también.
- **`FRAC.AÑO`:** las bases 0 y 4 reutilizan la rutina de `DIAS360` (30/360
  estadounidense y europea) y la base 1 usa el año real o la media de los años
  abarcados.
- **`0^0` = `#¡NUM!` y `0^-1` = `#¡DIV/0!`**, como Excel.
- **BUSCARV/COINCIDIR exactos:** índice de primera aparición por rango en
  `EvalContext` (se descarta al cambiar un derrame), con barrido de respaldo
  cuando la igualdad depende de la tolerancia de 15 cifras.
- **Comparador de texto único** (`EvalUtil.TextComparer`) en comparaciones,
  orden y `UNICOS`.
- **Pruebas nuevas (25):** tres rutas de derrame contra el completo, limpieza de
  bloqueadores, comparación de 15 cifras, `FRAC.AÑO` 0/1/4, índice de búsqueda
  (texto, número, primera aparición, aproximado y `#N/A`) y potencias.

## Ronda Beta 0.0.22 — derrames bloqueados

- El dueño de un derrame bloqueado se recalcula al liberar la celda que lo
  bloquea y cuando otro derrame escribe sobre el bloqueador.
- Limitación conocida: con derrames solapados, incremental y completo pueden
  discrepar; el completo es el que avisa con #¡DESBORDAMIENTO!. (Corregido en
  0.0.23: los dependientes y las matrices evaluadas como precedente se
  recalculan en la misma pasada.)

## Ronda Beta 0.0.21 — segunda auditoría de hallazgos

- Dependientes de celdas derramadas: se invalida la caché de evaluación antes
  de reevaluarlos.
- Orden de un nivel estable (desempate por índice original).
- Protección de hoja en todas las herramientas de datos.
- Texto en columnas: no parte fórmulas, avisa antes de sobrescribir y exige una
  sola columna.
- Pegado especial sincronizado con el portapapeles; imágenes con tope de tamaño.
- Precedentes de rangos grandes fuera del grafo; aviso antes de preparar el
  cálculo.
- Pruebas nuevas: derrames, fórmulas al ordenar y quitar duplicados, texto en
  columnas con fórmulas y protección.
- Invalidación en bloque antes de reevaluar los dependientes de un derrame.
- Detección sencilla de encabezados (primera fila de texto y segunda con números).
- Decisión documentada: al mover filas solo se desplazan las referencias
  relativas de la propia hoja; las de otras hojas no cambian porque esas hojas
  no se han movido.

## Ronda Beta 0.0.20 — auditoría de 0.0.19 y parches propuestos

- **Recálculo incremental con celdas vacías:** el grafo de dependencias guarda
  aristas por coordenada (hoja, fila, columna), así que crear o borrar una celda
  propaga el cambio a las fórmulas que la referenciaban estando vacía.
- **Derrames:** cada fórmula dueña tiene su propio índice de desbordes; solo se
  limpian los de las fórmulas recalculadas y escribir encima avisa con
  `#¡DESBORDAMIENTO!`.
- **`.ods` de LibreOffice:** las filas y columnas vacías repetidas se saltan y no
  consumen el presupuesto de 2.000.000 de celdas.
- **Incremental con `A:A` y volátiles:** los rangos se recortan al área usada y se
  indexan por columna; `HOY()`, `AHORA()` y `ALEATORIO()` se recalculan siempre sin
  desactivar el incremental.
- **Libros grandes:** el cálculo largo se hace por tandas sobre el propio libro
  (sin clonarlo) y el incremental en vivo cubre hasta 5.000 fórmulas afectadas.
- **CSV:** decimal acorde con el separador y sin el ajuste de calendario 1904
  aplicado solo a las fórmulas.
- **Funciones nuevas:** `REEMPLAZAR`, `LIMPIAR`, `FACT`, `NUM.DE.SEMANA.ISO`,
  `TASA`, `DIAS360`, `FRECUENCIA` y `PRONOSTICO`.
- **Herramientas de datos:** quitar duplicados, texto en columnas, ordenar por
  varios niveles, formato condicional, ocultar/mostrar filas y columnas, copiar
  formato, pegado especial e insertar imágenes.

## Corregido

### Protección de hoja

Se centralizó la comprobación de escritura:

- `ApplyCellText` ya no modifica hojas protegidas.
- Insertar/eliminar filas y columnas.
- Pegar.
- Borrar selección.
- Combinar/separar.
- Ordenar.
- Rellenar.
- Segmentadores.
- Actualización de tablas dinámicas.

Prueba:

```text
Hoja protegida: sí
ApplyCellText("HACKEADO") -> false
Valor final de A1: x
```

### Undo en tablas dinámicas

`RefreshPivot` y el filtrado del segmentador toman una instantánea de undo antes de reescribir la tabla. También se bloquean si la hoja está protegida.

### HSTACK y VSTACK

El fallo era un `foreach (FunctionNode arg in n.Args)` que lanzaba una conversión inválida para literales y rangos. Se cambió a `FormulaNode`.

Prueba:

```text
HSTACK -> matriz 2×2
VSTACK -> matriz 2×2
```

### Formato condicional

Se añadió una caché de estadísticas por rango con versión de datos:

- mínimo/máximo;
- lista ordenada para Top/Bottom;
- invalidación al cambiar celdas o recalcular.

Se evita recorrer el rango completo para cada celda.

### Límites de objetos

Nuevos topes:

```text
Imágenes:    2.000
Gráficos:      500
Formas:      2.000
Segmentadores: 500
Comentarios: 100.000
```

### Tablas

- El rango de tabla se guarda en el XML de tabla.
- Se actualiza `ref` y `autoFilter ref`.
- Se ajustan las columnas de tabla al ampliar a la derecha.
- Se mantiene el estilo después de recargar.

Prueba:

```text
tabla inicial: A1:F61
tras editar:   A1:G62
tras guardar y recargar: A1:G62
```

### Impresión

- `SaveStrict` usa un temporal único.

### Visual

- Botones de filtro de tabla visibles en la fila de encabezado de la hoja 2.
- Torta principal + torta secundaria.
- Etiquetas de la torta secundaria a la derecha.
- Etiquetas dibujadas en dos pasadas para que los sectores no las tapen.
- Colisión vertical de etiquetas corregida.
- `bar-of-pie` dibuja barras de detalle.

## Pendiente de la auditoría

1. `StopIfTrue` no se aplica completamente.
2. El tema de gráficos sigue siendo global.
3. La recuperación no está cifrada.
4. Los tipos avanzados de gráfico siguen siendo aproximaciones.
5. Las macros no se editan ni ejecutan.
6. Los vínculos externos no se actualizan.

## Verificación

```text
Pruebas:     91 correctas
Warnings:     4 correctas
Gráficos:     7 correctas
Features:    22 correctas
GridLogic:   51 correctas
Total:      330 comprobaciones, 0 fallidas
```

## Artefactos

```text
MiniExcel.exe
595.456 bytes
SHA-256: 6C1486D058952571A367DB75B1F24266E32EBC2C017141981A8876018C38F173

MiniExcel-Beta-0.0.11.zip
303152 bytes
SHA-256: 15517FD3591C94D4CC6692A7B8008739000874942B1CD9BE375FDF1F81ED540F
```


## Segunda ronda de correcciones de auditoría

- Protección añadida a `ClearFormatting`, `AutoSum`, filtros, `SetAutoFilterSelection`, validaciones, recorte/borrado de imágenes, borrado de gráficos, corte y reemplazo.
- `SaveStrict` con temporal único, reemplazo atómico y respaldo; `ReplaceAtomically` restaura el destino si falla la copia.
- Clon profundo de imágenes, formas, pivotes, cachés y segmentadores; presupuesto de celdas para undo.
- Recuperación cifrada con DPAPI, metadatos cifrados, carga compatible con snapshots antiguos y guardado en segundo plano.
- Caché de expresiones limitada a 2.048 entradas y reinicio al abrir libro.
- Paleta de gráficos por libro/gráfico.
- Diagnóstico visible y `LastError` en gráficos no representables.
- `LastSaveError` y propagación de errores de guardado.
- Persistencia de criterios de filtro en `filterColumn`/`filters` y recarga verificada.
- Pruebas de aislamiento de clones añadidas: 330 comprobaciones.


## Ronda Beta 0.0.19 — auditoría de 0.0.5

- H1: CSV ya no antepone apóstrofo a números negativos; se añadieron pruebas con -5 y -1234,5.
- H2: recuperación por sesión con PID, exclusión de sesiones activas y borrado de la sesión restaurada/descartada.
- H3/H4: cifrado temporal y presupuesto de lectura aislados por hilo; `Load` limpia el presupuesto en `finally`.
- H5: CSV exporta valores numéricos crudos y fechas en ISO 8601 en lugar de texto formateado.
- H6: separador CSV según `TextInfo.ListSeparator`.
- H7: captura de `RegexMatchTimeoutException` en fórmulas compartidas de `.xls`.
- H9: exportación CSV rechaza una carpeta de destino inexistente.
- H10: solo los teléfonos con espacios/guiones se fuerzan a texto; `+5` sigue siendo numérico.
- Pendiente: P1 (límite 512), P2 (DOM XML), P3 (trabajo pesado en UI), P4 (guardado nativo no unificado).


## Auditoría Beta 0.0.19 — cierre de encapsulación

- `CellStore` y `CellDictionaryAdapter` pasan a `internal`; ya no se puede obtener una instancia mutable desde `Sheet.Cells`.
- `Sheet.Cells` queda como `IReadOnlyCellStore`.
- Se eliminaron métodos privados muertos: `BuildSheetXml`, `CopyStream`, `ParseKind` y `KindElement`.
- Se añadió invalidación del cálculo en segundo plano a abrir, exportar CSV, imprimir, guardar strict y recalcular.
- La recuperación automática se omite mientras hay cálculo en segundo plano.
- `GetOrCreate` usa la API por coordenadas.
- 330 comprobaciones.


## Ronda Beta 0.0.44 — correcciones de auditoría

- `Diagnostics.LastMessage` y `Diagnostics.Entries` son seguros entre hilos; `Entries` devuelve una copia.
- Texto en columnas conserva como texto las partes que empiezan por `=`.
- `TryRecalculateSmall` marca recálculo completo si falla después de consumir las celdas sucias.
- `CalculationJob.Complete` está protegido en el timer de cálculo.
- `Cell` y `CellStyle` tienen setters internos; ya no se pueden mutar desde fuera del ensamblado.
- Eliminados `ParseDelimited`, `EvaluateValues`, `ReplaceCells`, `AdjustDate1904`, el adaptador `IDictionary` y la sobrecarga de rango sin coordenadas.
- Documentado el cálculo por tandas y el límite de 12 columnas de Quitar duplicados.
- 512 comprobaciones.

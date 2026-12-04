# Auditoría de implementación — Mini Excel Beta 0.0.26

Fecha: 2026-12-03
Alcance: `src/` completo (32 archivos, 31.161 líneas)
Método: lectura del código, medición con pruebas propias y contraste con la
batería de 478 comprobaciones.

## Veredicto

La arquitectura de base es **mejor que la media** de un proyecto de este tamaño:
el almacén columnar, el grafo de dependencias por columna, el evaluador único
con AST cacheado y la batería de pruebas están bien pensados y se nota que
detrás hubo auditorías previas. Los problemas no son de diseño estructural sino
de **trabajo por celda en rutas calientes** (formateo y pintado), de **algunas
decisiones de compromiso** que conviene revisar (deshacer por celda, CSV en
memoria) y de **detalles de robustez** (estado estático, capturas vacías).

Nada de lo encontrado es un fallo de corrección demostrado; todo son
oportunidades de mejora con impacto medible o mantenibilidad.

## Lo que está bien y no conviene tocar

- **Almacén columnar** (`CellStore.cs`): bloques de 256 filas por columna, solo
  se asigna lo que tiene celdas. Un libro denso de 1 M de celdas pesa ~490 MB
  cargado, coherente con esto y mejor que un `Dictionary<long, Cell>` plano.
- **Grafo de dependencias** (`Calculation.cs:14`): aristas por coordenada, índice
  de rangos por columna y recorte al rango usado; una referencia `A:A` no obliga
  a recalcular el libro entero.
- **Un solo evaluador** con AST cacheado por celda y cálculo por tandas en el
  hilo de UI sin clonar el libro (`FormulaEngine.cs:1596`): el compromiso
  memoria/responsividad está bien elegido.
- **Seguridad de lectura**: `SafeXml` sin DTD y con tope de caracteres, topes de
  zip/entrada/descomprimido, límites de imagen, vínculos con lista blanca
  (`SheetGrid.cs:1807`), guardado atómico (`AtomicIO`) y recuperación con
  autoguardado desactivado por encima de 300.000 celdas.
- **Pruebas**: 478 comprobaciones, con valores de referencia de Excel para las
  funciones financieras, calendario 1904, ida y vuelta de CSV y estimación.

## Hallazgos

### P1 — Rutas calientes de uso normal

**1. El formato de número se reconstruye en cada llamada**
`Model.cs:811-820`: para moneda y porcentaje se hace `new string('0', decimals)`
y concatenaciones por celda formateada. Medido con 200.000 llamadas:

| Formato | Tiempo | Memoria |
|---|---|---|
| General | 853 ns | 48 B |
| Moneda | 971 ns | **232 B** |
| Porcentaje | 889 ns | 152 B |
| `string.Format` con el formato ya hecho | 182 ns | 96 B |

Es decir, ~136 B y ~700 ns por celda se van en **construir la cadena de
formato**, no en formatear. En un pintado de ~700 celdas visibles son ~160 KB de
basura por frame y ~0,6 ms solo de formateo.
*Mejora:* cachear las cadenas de formato por `(Format, Decimals, CustomFormat)`
en una tabla estática (3-4 entradas típicas), o escribir un formateador directo
para los tres casos comunes. Esfuerzo bajo, ganancia alta.

**2. La rejilla mide el texto de cada celda en cada pintado**
`SheetGrid.cs:3650` y `:3698`: `TextRenderer.MeasureText(g, text, font,
new Size(int.MaxValue, int.MaxValue), …)` por celda, con la sobrecarga más cara.
Además, para fechas estrechas se crean `Font` temporales en un bucle (`:3682`).
Con ~700 celdas visibles son ~700 medidas GDI por frame, y se repiten al
desplazar.
*Mejora:* caché acotada `(font, text) → ancho`, reutilizar el ancho de columna
cuando la alineación es izquierda, y medir con la sobrecarga simple. Esfuerzo
medio.

**3. El grafo de dependencias se construye entero en el hilo de UI**
`FormulaEngine.cs:1596-1623`: medido **382 ms y 24 MB** con 20.000 fórmulas
(extrapolado, ~2 s con 100.000). La ventana solo alcanza a pintar «Preparando
cálculo…» antes de congelarse.
*Mejora:* construir el grafo por tandas, igual que la evaluación (un
`BuildJob` que avanza con el mismo `Timer`), o al menos mostrar un diálogo de
progreso cancelable. Esfuerzo medio-alto; la variante por tandas es la que menos
toca el diseño actual.

### P2 — Compromisos que se pueden afinar

**4. Deshacer clona dos veces cada celda tocada**
`Undo.cs:29` y `:43`: `Before.Clone()` y `After.Clone()` por cambio. Un pegado de
100.000 celdas son 200.000 clones (~30-50 MB) más el diccionario. En ediciones
normales es correcto y barato; el problema es el pegado masivo.
*Mejora:* por encima de un umbral (p. ej. 5.000 celdas), guardar una instantánea
por rango o del bloque del `CellStore` en vez de por celda. Esfuerzo medio.

**5. La carga de CSV vive entera en memoria**
`FileIO.cs:645-652`: `ReadAllBytes` + cadena decodificada + `List<List<string>>`
≈ 3-4× el tamaño del archivo; con el tope de 50 MB el pico ronda 200 MB.
*Mejora:* parsear desde un `TextReader` fila a fila (el separador ya se detecta
sobre una muestra). Esfuerzo medio.

**6. El aviso de compatibilidad vuelve a lexear todas las fórmulas**
`Compatibility.cs:11-30`: recorre el libro y tokeniza cada fórmula para buscar
funciones desconocidas, después de que el motor ya las haya parseado al
recalcular. En un libro con 20.000 fórmulas es una segunda pasada completa.
*Mejora:* recoger los nombres durante el parseo (el `Parser` ya ve los
identificadores) o recorrer el AST. Esfuerzo bajo-medio.

**7. `CellValue` es un struct de ~72 bytes**
`Model.cs:135-145`: `Kind`, `double`, tres `string`, `RangeRef`, `List<>` y dos
`int`. Se copia en cada retorno de función y en cada `GetCell`.
*Mejora:* sacar los casos array/rango a una clase aparte o reducir campos. Es
una refactorización que toca todo el motor: **no la haría ahora**, pero conviene
tenerla anotada si alguna vez el rendimiento del motor vuelve a ser el cuello.

**8. La paleta de gráficos viaja por estado estático**
`XlsxIO.cs:105` asigna `ChartData.ThemePalette` al cargar; los gráficos creados
después usan la última paleta cargada. Con un solo libro abierto funciona, pero
acopla `Charts` a `XlsxIO` y rompe si algún día hay dos libros o pruebas en
paralelo.
*Mejora:* llevar la paleta en `Workbook` y pasarla como parámetro al crear el
gráfico. Esfuerzo bajo.

### P3 — Robustez y mantenibilidad

**9. `CellStyle.Default` es un estático público mutable** (`Model.cs:242`).
Cualquier código puede escribir en el estilo por defecto de todo el libro. Hoy
nadie lo hace (las mutaciones van por copia), pero es una trampa esperando.
*Mejora:* exponer solo una copia de lectura o bajarlo a `internal`.

**10. 43 `catch { }` vacíos repartidos en 12 archivos.** La mayoría son
limpiezas legítimas (borrar el temporal, el icono de la ventana, temporizadores)
y están bien así. Los que conviene revisar son los de las rutas de guardado y
recuperación, donde un fallo al borrar o sustituir se pierde sin dejar rastro.
*Mejora:* dejar el aviso en la barra de estado cuando la operación importa.

**10b. El resultado del guardado viaja por propiedades estáticas**
(`XlsxIO.LastSavePreserved`, `LastSaveError`, `XlsxIO.cs:2330-2331`), protegidas
por `SaveGate`. Funciona, pero es un canal fuera de banda: quien llama tiene que
acordarse de leerlas, y no se puede guardar dos libros a la vez.
*Mejora:* devolver un objeto de resultado (o lanzar) y dejar las propiedades como
envoltorio de compatibilidad. Esfuerzo bajo.

**11. El arnés de pruebas no aísla los fallos** (`SelfTest.cs:17-60`): una
excepción inesperada aborta las 265 comprobaciones del motor. Además no hay
filtro para ejecutar una sola.
*Mejora:* envolver cada `TestXxx` en `try/catch` que registre el fallo y siga, y
aceptar `--filtro texto`. Esfuerzo bajo.

**12. `HasFormulas` recorre el libro cuando el grafo está sucio**
(`MainForm.cs:1395-1404`). Con el grafo al día responde en O(1); tras una
edición estructural en un libro grande sin fórmulas cuesta O(n) por pulsación.
*Mejora:* mantener un contador de fórmulas en el libro. Esfuerzo bajo.

### Deuda estructural (no urgente)

- **Archivos grandes**: `XlsxIO` 4.688 líneas (lectura, escritura, estilos,
  gráficos, comentarios, tablas, segmentadores), `SheetGrid` 4.251 y
  `Functions` 3.641. Partirlos en archivos por responsabilidad no cambia el
  comportamiento y facilita revisar. `Functions` es el más mecánico: el
  `switch (name)` es eficiente, solo está de más en un archivo.
- **Dos serializadores propios** (`.xlsx` y `.crb`): cada función nueva de
  formato hay que mantenerla en dos sitios. Si el `.crb` es solo recuperación
  interna, congelarlo como formato de solo lectura ahorraría trabajo futuro.

## Plan sugerido

| Ronda | Contenido | Esfuerzo | Ganancia |
|---|---|---|---|
| A | Formato cacheado (1) + medición de texto (2) | Bajo-medio | Pintado más fluido, menos GC |
| B | Grafo por tandas (3) | Medio-alto | Sin congelación al editar libros grandes |
| C | CSV en streaming (5) + escáner sobre el AST (6) | Medio | Carga con menos memoria y una sola pasada |
| D | Deshacer por rangos (4) + contador de fórmulas (12) | Medio | Pegados grandes sin picos |
| E | Limpieza (8, 9, 10, 11) | Bajo | Menos trampas y mejores diagnósticos |

La ronda A es la de mejor relación ganancia/esfuerzo y no toca el modelo de
datos: se puede hacer y medir con la misma batería de pruebas.

## Estado de implementación (Beta 0.0.27)

Hecho en esta ronda:

- **A1** formato cacheado por decimales: moneda 232 B/971 ns → **48 B/789 ns**
  por celda (medido); porcentaje 152 B → 48 B.
- **A2** caché de ancho de texto por fuente y de fuentes reducidas en
  `SheetGrid`.
- **B3** grafo de dependencias por tandas: `BeginCalculation` 382 ms → **11 ms**
  y el trabajo en pasos de ~30 ms con 20.000 fórmulas (medido).
- **C5** CSV en streaming: `LoadCsv` lee fila a fila; sin `ReadAllBytes` ni la
  lista completa de filas.
- **C6** aviso de compatibilidad sobre el AST cacheado, con respaldo al lexer
  para fórmulas no analizables (LAMBDA).
- **E9** `CellStyle.Default` pasa a `internal`.
- **E11** pruebas aisladas (un fallo no aborta la tanda) y filtro por nombre.
- Además, los dos hallazgos del ciclo CSV: apóstrofo literal reversible y
  estimación por conteo de celdas en vez de recorte por bytes.
- **E8** ya estaba cubierto: la creación de gráficos asigna la paleta del libro
  (`MainForm.cs`), y la estática queda solo como respaldo.

Pendiente: **D4** (deshacer por rangos), **D12** (contador de fórmulas) y
**E10** (registro de capturas vacías). Los tres tocan caminos con muchas
variantes (pegado, corte, autorrelleno, IO, deshacer) y merecen su propia ronda
con pruebas específicas.

## Anexo: cómo se midió

- Formato: `NumberFormatter.Format` con 200.000 llamadas, midiendo
  `GC.GetAllocatedBytesForCurrentThread()` y cronómetro; contraste con
  `string.Format` usando una cadena de formato precalculada.
- Grafo: libro con 20.000 fórmulas `=A1+B1*2`, `FormulaEngine.BeginCalculation`
  cronometrado y memoria antes/después.
- Carga: libros sintéticos de 200.000 a 2.000.000 de celdas (ver
  `CORRECCIONES-AUDITORIA.md`, ronda 0.0.24).

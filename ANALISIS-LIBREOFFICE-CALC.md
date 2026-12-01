# Análisis de LibreOffice Calc y opciones de mejora para Mini Excel

Fecha: 2026-12-01  
Mini Excel analizado: Beta 0.0.10, commit `539916c`  
LibreOffice analizado: `LibreOffice/core`, commit `fe2b90ec4bb3d6adde67bcfe18adae350399380b` (2026-12-01)

## 1. Resumen ejecutivo

LibreOffice Calc no es una hoja de cálculo pequeña con más funciones: es una arquitectura de documento, cálculo, interfaz y filtros separados, construida durante décadas. Su ventaja principal no está en una función concreta, sino en:

- un modelo de documento independiente de la interfaz;
- almacenamiento de celdas orientado a columnas y comprimido;
- fórmulas compiladas a tokens/RPN, no árboles interpretados recursivamente;
- seguimiento de dependencias mediante áreas de escucha (*broadcast areas*);
- grupos de fórmulas compartidas y cálculo vectorizado;
- acciones de deshacer basadas en cambios, no en copias completas del libro;
- filtros de importación/exportación separados del motor;
- una batería enorme de pruebas de comportamiento.

Mini Excel tiene una virtud distinta: es compacto, nativo, arranca rápido y no depende de terceros. No conviene convertirlo en un clon de LibreOffice. Conviene **adoptar sus ideas arquitectónicas** sin copiar su código.

La mejora de mayor impacto no es añadir más funciones: es **cambiar el modelo de recálculo, el almacenamiento de celdas y el deshacer**. Eso habilita el resto.

## 2. Método y alcance

Se descargó el repositorio oficial:

- https://github.com/LibreOffice/core
- clon superficial y *sparse checkout* de `sc`, `formula`, `oox`, `xmloff` y cabeceras de interfaz.
- 2.862 archivos, ~36 MB, ~848.000 líneas en el subconjunto revisado.
- `sc`: 1.446 archivos, 557.725 líneas.
- `formula`: 20 archivos, 10.220 líneas.
- `oox`: 366 archivos, 116.764 líneas.
- `xmloff`: 669 archivos, 163.386 líneas.

El análisis es estático: se leyó el código y los encabezados; no se compiló LibreOffice ni se ejecutó Calc. Las cifras de líneas corresponden al subconjunto descargado, no a todo el repositorio de LibreOffice.

Mini Excel se midió directamente:

- 24 archivos `.cs`, ~25.500 líneas.
- 304 pruebas automatizadas.
- ejecutable de 547.840 bytes.
- `.xlsx`, `.xls` de solo lectura y `.csv`; `.crb` nativo.

## 3. Cómo está construido LibreOffice Calc

### 3.1 Modelo de documento en capas

La unidad central es `ScDocument` ([document.hxx](../../research/libreoffice-core/sc/inc/document.hxx)). Contiene:

- `std::vector<ScTableUniquePtr> maTabs`: las hojas.
- configuración de cálculo `ScCalcConfig`.
- gestor de deshacer.
- áreas de escucha y *broadcasters*.
- contexto de grupos de fórmulas.
- estado de recálculo completo (`HardRecalcState`).

Cada hoja es `ScTable` ([table.hxx](../../research/libreoffice-core/sc/inc/table.hxx)) y cada columna es `ScColumn` ([column.hxx](../../research/libreoffice-core/sc/inc/column.hxx)). `ScColumn` no guarda un `Dictionary<celda>`: usa almacenes comprimidos por bloques (`maCells`, `CellStoreType`), con estructuras separadas para valores, atributos de texto y notas. Las celdas vacías no ocupan una entrada por celda.

Esta separación permite:

- iterar por columnas y rangos sin recorrer un diccionario global;
- comprimir bloques vacíos;
- mantener atributos y valores en almacenes independientes;
- que la interfaz consulte el documento sin ser dueña del cálculo.

### 3.2 Fórmulas: compilador, tokens y grupos

El recorrido es:

1. `ScCompiler::CompileString()` ([compiler.cxx](../../research/libreoffice-core/sc/source/core/tool/compiler.cxx)) convierte el texto en un `ScTokenArray`/RPN.
2. `ScFormulaCell` guarda el código compilado y su resultado ([formulacell.hxx](../../research/libreoffice-core/sc/inc/formulacell.hxx)).
3. `ScInterpreter` ejecuta los tokens ([interpre.hxx](../../research/libreoffice-core/sc/source/core/inc/interpre.hxx)).
4. El intérprete despacha cientos de operaciones en `interpr1.cxx` a `interpr8.cxx`; se contaron **490 etiquetas `case oc...`** en esos archivos, no 490 funciones únicas, pero sí una cobertura de operaciones muy superior a la de Mini Excel.
5. Las fórmulas compartidas se agrupan en `ScFormulaCellGroup`; el grupo comparte código y puede calcularse en bloque. Existe cálculo paralelo y una implementación OpenCL (`sc/source/core/opencl/formulagroupcl.cxx`).

La compilación a tokens tiene tres ventajas frente a interpretar un árbol recursivo:

- el coste de parseo se paga una vez;
- la evaluación es iterativa sobre una pila;
- las referencias y dependencias se pueden inspeccionar sin volver a recorrer el AST.

### 3.3 Dependencias y recálculo

LibreOffice no recalcula todo el libro desde la interfaz. Mantiene:

- `SvtBroadcaster` y `ScBroadcastAreaSlotMachine` para saber qué fórmulas escuchan cada área ([bcaslot.cxx](../../research/libreoffice-core/sc/source/core/data/bcaslot.cxx)).
- `ScDocument::SetDirty()`, `TrackFormulas()` y `CalcAll()` ([documen7.cxx](../../research/libreoffice-core/sc/source/core/data/documen7.cxx)).
- bits de suciedad por celda y propagación por áreas.
- `ScRecursionHelper` para detectar ciclos, distinguir una referencia circular real y aplicar iteración cuando está configurada ([recursionhelper.cxx](../../research/libreoffice-core/sc/source/core/tool/recursionhelper.cxx)).
- cálculo por grupos y posibilidad de paralelismo/OpenCL.

El detalle importante es que el recálculo es **incremental por áreas**, no “recorrer todas las celdas dos veces”.

### 3.4 Interfaz, edición y deshacer

La interfaz está separada del documento:

- `ScTabView` ([tabview.hxx](../../research/libreoffice-core/sc/source/ui/inc/tabview.hxx)) coordina la vista de la hoja.
- `ScGridWindow` ([gridwin.hxx](../../research/libreoffice-core/sc/source/ui/inc/gridwin.hxx)) dibuja y captura la interacción.
- `ScViewFunc` ([viewfunc.hxx](../../research/libreoffice-core/sc/source/ui/inc/viewfunc.hxx)) implementa comandos de edición.
- `PasteFromClip()` recibe *flags* de qué pegar: valores, formatos, fórmulas, comentarios, anchos, etc. Es la base de “pegado especial”.
- El deshacer usa acciones (`ScUndo...`) que guardan el cambio, no una copia completa del libro.

### 3.5 Importación y exportación

Calc separa el motor de los filtros:

- `oox`: infraestructura OOXML genérica (paquetes, relaciones, estilos, dibujos, tablas dinámicas).
- `sc/source/filter/oox`: buffers y fragmentos específicos de hoja de cálculo (`formulaparser.cxx`, `stylesbuffer.cxx`, `worksheetfragment.cxx`, `pivottablebuffer.cxx`, `condformatbuffer.cxx`, `autofilterbuffer.cxx`).
- `sc/source/filter/excel`: filtros BIFF/XLS y apoyo a Excel.
- `xmloff`: filtros ODF/XML.
- `sc/source/filter/xml`: integración de Calc con ODF.

Esto permite conservar partes desconocidas, aplicar formatos por tablas de estilos y mantener un mismo modelo para XLSX, XLS y ODS.

### 3.6 Pruebas

Calc tiene pruebas unitarias y de integración en `sc/qa/unit` y pruebas de filtros en otros módulos. No se descargó ese subconjunto completo, pero la estructura existe y es una de las diferencias más importantes con Mini Excel: el comportamiento se prueba por casos, no solo por “compila y abre un archivo”.

## 4. Cómo está construido Mini Excel

### 4.1 Modelo

- `Workbook` contiene una `List<Sheet>`.
- `Sheet.Cells` es un `Dictionary<long, Cell>` ([Model.cs](src/Model.cs)).
- Cada `Cell` guarda valor, fórmula, estilo, comentario e hipervínculo.
- La clave es `(row << 14) | col`.

Ventajas: implementación simple, acceso directo y buen rendimiento en hojas pequeñas.

Problemas:

- un objeto `Cell` y una entrada de diccionario por celda no vacía;
- no hay almacenamiento columnar ni bloques comprimidos;
- iterar rangos recorre el diccionario completo;
- los estilos se guardan por celda, no por tabla de estilos compartida;
- el modelo y la interfaz están acoplados en la práctica.

### 4.2 Fórmulas

- Parser propio en `FormulaEngine.cs`.
- AST interpretado recursivamente.
- `MaxEvalDepth = 512`.
- `Recalculate()` recorre todas las hojas y hace **dos pasadas completas** por hoja ([FormulaEngine.cs](src/FormulaEngine.cs)).
- `GetCell()` evalúa fórmulas bajo demanda y usa `_visiting` para ciclos.
- No hay grafo de dependencias persistente ni grupos de fórmulas compartidas.
- Las funciones se despachan con un `switch`: 171 casos y 155 alias.

### 4.3 Interfaz y deshacer

- `MainForm` y `SheetGrid` contienen gran parte de la lógica de edición.
- `UndoManager` guarda `Workbook.Clone()` completos ([Model.cs](src/Model.cs)).
- Límite de 50 pasos, reducido según el número de celdas; por encima de 250.000 celdas baja a 5; por encima de 2 millones se desactiva.
- El clonado se hace en el hilo de interfaz al editar y en la recuperación periódica.

### 4.4 XLSX/XLS/CSV

- `XlsxIO.cs` contiene lectura, escritura, estilos, gráficos, imágenes, tablas dinámicas y recuperación de partes.
- `ReadXmlIfExists()` lee la parte completa en memoria y la carga con `XDocument`; límites actuales: 60 MB por entrada, 256 MB descomprimidos, 64 millones de caracteres XML.
- `XlsIO.cs` lee BIFF8; no escribe `.xls`.
- `FileIO.cs` contiene `.crb` y CSV.
- No hay ODS.

### 4.5 Pruebas

- 304 comprobaciones repartidas en motor, compatibilidad básica, funciones modernas, `.xls`, avisos, impresión, gráficos, reemplazo, features, cuadrícula y regresión.
- Son pruebas valiosas, pero no equivalentes a un corpus de conformidad de Excel/ODS.

## 5. Comparación directa

| Dimensión | LibreOffice Calc | Mini Excel 0.0.10 | Lectura |
|---|---|---|---|
| Modelo de documento | `ScDocument` → `ScTable` → `ScColumn` | `Workbook` → `Sheet` → `Dictionary<long, Cell>` | LO separa y comprime; Mini simplifica |
| Almacenamiento | Columnas, bloques comprimidos, almacenes separados | Diccionario global por hoja | LO escala mejor |
| Fórmulas | Compilador + tokens/RPN + intérprete | Parser + AST + evaluación recursiva | LO evita recursión y reutiliza código |
| Cobertura de operaciones | 490 etiquetas `oc` en el intérprete | 171 casos de despacho, 155 alias | Brecha grande y visible |
| Dependencias | Broadcasters por área y dirty tracking | Sin grafo; recálculo completo | Principal brecha de rendimiento |
| Recálculo | Incremental por áreas, grupos y paralelo | Dos pasadas completas por hoja, en UI | Principal brecha arquitectónica |
| Fórmulas compartidas | Grupos con código compartido | Se expanden a fórmulas normales | LO ahorra memoria y cálculo |
| Arrays dinámicos | Matrices, grupos, OpenCL | Derrame básico, tope de 100.000 celdas | Mini tiene un subconjunto |
| Deshacer | Acciones de cambio | Clon completo del libro | LO escala; Mini consume memoria |
| XLSX | Filtros OOXML por partes | `XlsxIO` monolítico, DOM | Mini conserva mucho, pero con memoria alta |
| XLS | BIFF lectura/escritura | Solo lectura BIFF8 | Mini no escribe `.xls` |
| ODS | Completo | No soportado | Brecha de interoperabilidad |
| Tablas dinámicas | Motor y filtros completos | Refresco básico | Mini conserva las existentes, no las crea |
| Gráficos | Motor de gráficos completo | Subconjunto GDI+ | Suficiente para casos simples |
| Pegado especial | Flags de valores/fórmulas/formatos | Pegado normal | Comando ausente |
| Macros/UNO | Basic, UNO, API, extensiones | Sin macros; no ejecuta VBA | Diferencia de ecosistema |
| Pruebas | Miles de casos y filtros | 304 comprobaciones | Mini necesita corpus |
| Memoria 1M celdas | Diseño columnar y comprimido | ~790–825 MB documentados | Mini tiene riesgo en 32 bits |
| Licencia | MPL 2.0 | MIT | No se puede copiar código sin cumplir MPL |

## 6. Brechas priorizadas

### P0 — Bloquean el salto de calidad

1. **Grafo de dependencias y recálculo incremental.**  
   Sin esto, cada edición recorre el libro y el límite de 512 niveles sigue siendo un parche.

2. **Almacenamiento columnar o por bloques.**  
   Reduce memoria, acelera rangos y permite iterar solo lo usado.

3. **Cálculo fuera del hilo de interfaz, con cancelación y progreso.**  
   Hoy abrir, recalcular y clonar bloquean la ventana.

4. **Deshacer por diferencias, no por `Workbook.Clone()`.**  
   Necesario para libros grandes y para que el límite de pasos no dependa de la memoria.

5. **Lectura/escritura XLSX en streaming.**  
   `XDocument` sobre 60 MB por parte es el mayor riesgo de memoria al abrir.

### P1 — Funcionalidad de oficina

6. **Ampliar el catálogo de funciones y compartir implementaciones.**  
   Empezar por las que más usan los libros reales; usar una tabla de funciones, no un `switch` gigante.

7. **Pegado especial y comandos de edición.**  
   Valores, fórmulas, formatos, anchos, comentarios; ocultar/mostrar filas y columnas; quitar duplicados; texto en columnas; ordenar por varios niveles.

8. **ODS de importación/exportación.**  
   Es la vía natural para interoperar con LibreOffice sin depender de `.xlsx`.

9. **Fórmulas compartidas y matriciales de verdad.**  
   Grupos de código compartido, matrices declaradas y derrame controlado.

10. **Corpus de conformidad.**  
    Casos de Excel/LibreOffice, archivos reales, ida y vuelta, locale es-CO, fechas 1900/1904.

### P2 — Características avanzadas

11. Tablas dinámicas completas (agrupar, campos calculados, estilos).
12. Gráficos avanzados y fidelidad visual.
13. Macros/automatización y API de extensión.
14. Firma Authenticode, CI, fuzzing continuo y análisis estático.

## 7. Opciones de mejora

### Opción A — Refactor arquitectónico inspirado en LibreOffice (recomendada)

No copiar código; adoptar cinco patrones:

1. **Separar `CalcDocument`/`CalcEngine` de `MainForm`/`SheetGrid`.**
   La interfaz solo envía comandos y consulta resultados; el motor no depende de WinForms.

2. **Compilar fórmulas a tokens/RPN.**
   Mantener el parser actual, pero producir una secuencia evaluable con pila y un registro de funciones. Esto elimina la recursión y el límite de 512.

3. **Índice de dependencias por áreas.**
   Cada fórmula registra sus precedentes; al editar se marcan solo las celdas dependientes. Un cálculo topológico resuelve el orden; los ciclos se detectan con SCC y, si se configura, se iteran.

4. **Almacenamiento columnar por bloques.**
   Empezar con `Dictionary<int, Cell>` por columna y bloques de filas; después comprimir rangos vacíos. No hace falta implementar mdds.

5. **Deshacer por transacciones.**
   Guardar rango, valores anteriores, estilos anteriores y estructura; aplicar/revertir. El libro completo deja de clonarse.

**Esfuerzo estimado:** 3–5 meses para un equipo pequeño, por fases.  
**Impacto:** alto en memoria, recálculo, undo y estabilidad.

### Opción B — Mejoras incrementales sin refactor

- streaming de XLSX;
- recálculo en segundo plano;
- undo por diferencias;
- pegado especial;
- más funciones;
- ODS.

**Esfuerzo:** 6–10 semanas.  
**Riesgo:** menor, pero el límite de 512, el recálculo completo y el consumo de memoria siguen ahí.

### Opción C — Usar LibreOffice headless como motor externo

No encaja con el objetivo de un ejecutable pequeño, sin instalación y sin dependencias. Además, obligaría a distribuir LibreOffice o exigir su instalación. Se puede ofrecer como “modo compatibilidad” opcional, nunca como base.

### Opción D — Adoptar una biblioteca de fórmulas/hojas

Añade dependencias, licencias y memoria; contradice la filosofía actual. Solo tendría sentido para un producto distinto.

## 8. Plan recomendado por fases

### Fase 0 — Medición y red de seguridad (1–2 semanas)

- Medir con 10–20 libros reales: apertura, memoria, recálculo, guardado.
- Congelar casos de referencia: fórmulas, fechas, CSV es-CO, XLSX con estilos, tablas y gráficos.
- Añadir pruebas de rendimiento y memoria al build.

### Fase 1 — Núcleo de cálculo (4–6 semanas)

- Extraer `CalcEngine` sin WinForms.
- Compilar a tokens/RPN.
- Índice de precedentes/dependientes por hoja.
- Cola topológica, detección de ciclos e iteración opcional.
- Eliminar `MaxEvalDepth = 512`.
- Mover el recálculo a un hilo de trabajo con cancelación.

**Criterio de aceptación:** una edición localizada recalcula solo su subgrafo; una cadena de 5.000 dependencias no desborda ni bloquea la UI.

### Fase 2 — Memoria y E/S (3–5 semanas)

- `XmlReader`/`XmlWriter` para `sheetData`, shared strings y estilos.
- Escritura por streaming de partes grandes.
- Almacenamiento columnar por bloques.
- Importación/exportación ODS básica.
- Límites por parte y por libro medidos, no solo declarados.

**Criterio:** abrir un libro de 1M celdas sin superar un presupuesto de memoria definido y sin cargar partes completas como DOM.

### Fase 3 — Edición y deshacer (3–4 semanas)

- Undo por transacciones.
- Pegado especial con flags.
- Ocultar/mostrar filas y columnas.
- Quitar duplicados, texto en columnas, orden multi-nivel.
- Historial de acciones con etiquetas.

### Fase 4 — Cobertura funcional (continuo)

- Lotes de funciones por uso real.
- Fórmulas compartidas/matriciales.
- Tablas dinámicas y gráficos avanzados.
- Macros/automatización solo si el producto lo justifica.

## 9. Qué adoptar de LibreOffice y qué no

### Adoptar

- Separación modelo/vista/controlador.
- Almacenamiento columnar comprimido.
- Compilación a tokens/RPN.
- Dirty tracking por áreas.
- Grupos de fórmulas compartidas.
- Acciones de undo.
- Filtros separados por formato.
- Configuración de cálculo (wildcards/regex, iteración, fecha 1900/1904, conversión de texto).
- Corpus de pruebas por comportamiento.

### No adoptar

- UNO, salvo que se quiera un ecosistema de extensiones.
- El modelo de hojas de LibreOffice completo.
- La compilación C++/autotools para un producto WinForms.
- Copiar código MPL a un proyecto MIT.
- Perseguir fidelidad pixel-perfect de gráficos y filtros.

## 10. Licencia

LibreOffice core se distribuye bajo **Mozilla Public License 2.0**; el sitio oficial lo indica en https://www.libreoffice.org/licenses/ y el repositorio incluye `COPYING.MPL`.

Mini Excel es **MIT**. No se debe copiar código de LibreOffice a Mini Excel sin cumplir MPL y sin revisar la compatibilidad de licencias. La estrategia correcta es:

- estudiar arquitectura y comportamiento;
- escribir una implementación independiente;
- usar los documentos y pruebas como referencia de comportamiento, no como código fuente;
- conservar la trazabilidad de las decisiones.

## 11. Recomendación final

No intentar “hacer un LibreOffice pequeño”. LibreOffice ganó por arquitectura y años de pruebas, no por tener más botones.

Para Mini Excel, el orden correcto es:

1. **grafo de dependencias + tokens/RPN + recálculo en segundo plano**;
2. **streaming XLSX + almacenamiento columnar**;
3. **undo por diferencias**;
4. **pegado especial y ODS**;
5. **más funciones y corpus de conformidad**.

Ese orden ataca los límites que hoy impiden llamarla “suficiente para oficina”: el límite de 512, el consumo de memoria, el bloqueo de la UI y el coste de deshacer. Añadir funciones sin resolver eso solo aumenta la superficie de un motor que ya está al límite.

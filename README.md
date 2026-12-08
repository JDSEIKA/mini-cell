# Mini Excel

> **Mini Excel Beta 0.0.189**

> Ruta a la 1.0, auditoría y pendientes: [PENDIENTES-1.0.md](PENDIENTES-1.0.md).
> Seguridad de apertura: ver [SEGURIDAD.md](SEGURIDAD.md). — vista previa, no estable 1.0. Ver `PRUEBAS-COMPATIBILIDAD.md` para
> los límites de `.xls`, fórmulas compartidas, imágenes y objetos avanzados.

## Novedades de la Beta 0.0.188

- **Grabador v3:** la reproducción se agrupa en **un solo paso de deshacer** (Ctrl+Z revierte toda la ejecución, no paso a paso).
- **Guía del grabador en la Ayuda:** nueva pestaña *Grabador de acciones* con qué hace, cómo se usa, rangos relativos, qué se graba, límites y consejos. También hay un botón **Guía** dentro del diálogo de Acciones.
## Novedades de la Beta 0.0.187

- **Grabador v2:** graba y reproduce también **filtros** (referencia y filas ocultas), **combinar/separar celdas** y permite **rangos relativos a la celda activa** (casilla en el diálogo). Un filtro grabado se reaplica con su `AutoFilterRef` y sus filas ocultas; una combinación se reproduce en el mismo rango o desplazada si se usan rangos relativos.
- Pruebas nuevas de filtro, combinación y desplazamiento relativo.
## Novedades de la Beta 0.0.186

- **PDF/A-3b validado:** veraPDF 1.30.4 sobre un PDF generado por Mini Excel da **146 reglas correctas y 0 fallidas**. El cambio clave fue conservar los GID originales en el subconjunto de fuente y usar `/CIDToGIDMap /Identity`, además de incrustar todo el texto, el intent de salida sRGB y el `/ID` del trailer.
## Novedades de la Beta 0.0.185

- **PDF:** todo el texto usa fuentes incrustadas (subset por glifo), no solo el Unicode; se corrigió el recuento de objetos del intent de salida ICC y se añadió `/ID` al trailer.
- **PDF/A-3b:** validado con veraPDF 1.30.4: **143 de 146 reglas correctas**. Quedan 3 reglas de fuentes (glifos/anchuras y `.notdef`) que requieren rehacer el subsetting; no se anuncia PDF/A válido todavía.
## Novedades de la Beta 0.0.184

- **Límites de imagen más estrictos:** **8 millones de píxeles** por imagen, **100 por hoja** y **40 millones** por libro (~160 MB descomprimidos).
- **Estimación en segundo plano:** al abrir un `.xlsx`, el conteo de celdas se hace en un hilo aparte con diálogo de progreso y botón Cancelar; la interfaz ya no se congela antes del aviso.
## Novedades de la Beta 0.0.183

- **Imágenes:** máximo **12 millones de píxeles** por imagen, **200 imágenes por hoja** y un presupuesto agregado de **80 millones de píxeles** por libro (~320 MB descomprimidos). Las imágenes repetidas se decodifican una sola vez y se comparten.
- **Estimación de celdas:** ya no confía en la dimensión declarada en el XLSX; cuenta celdas reales con un tope, así que un archivo que declare `A1` y traiga millones de celdas no evita el aviso.
- **Recuperación:** el temporal de restauración se crea ya cifrado con EFS; si el cifrado no está disponible, la recuperación falla de forma segura en vez de dejar un `.xlsx` en claro. El snapshot tampoco se guarda si su temporal quedó sin cifrar.
## Novedades de la Beta 0.0.182

- **Instalador por usuario sin administrador:** ya no usa la carpeta temporal ni SetupLdr. Escribe directamente en `%LOCALAPPDATA%\Programs\MiniExcel`, crea accesos directos y registro de desinstalación HKCU. Se puede ejecutar desde cualquier carpeta normal.
- **Textos corregidos:** la interfaz mostraba `FÃ³rmulas`, `cÃ¡lculo` y similares por doble codificación en los fuentes; se repararon todos los literales y el título de Acerca de.
- **Compilación robusta:** `build.ps1` fija el directorio raíz, así las pruebas de validación encuentran su corpus aunque se invoque desde otra carpeta.
## Novedades de la Beta 0.0.181

- **PDF/A-3b:** el PDF incluye metadatos XMP (`pdfaid:part=3`, `conformance=B`) e intent de salida sRGB con perfil ICC cuando Windows lo tiene. También se limita una página a 64 MB de contenido.
- **Árabe con números:** los dígitos dentro de un tramo árabe conservan el orden de lectura (123 no se convierte en 321).
- **CONVERT ampliado:** fuerza (N, dyn, lbf, pond), información (bit, byte, kbit, KB, MB, GB, TB), volumen (yd3, barrel, bushel, tbs), área (yd2, ar), velocidad (admkn), presión (bar, at), energía (HPh, flb) y longitud (fathom, chain, furlong, rod, ell).
## Novedades de la Beta 0.0.180

- **Ingeniería:** añadidas HEX2OCT y OCT2HEX (complemento a dos de 40/30 bits). El catálogo sube a **457 funciones**.
- **Comparativa automática:** una prueba mide las funciones por categoría y falla si la cobertura baja (total, matemáticas, estadística, ingeniería, financieras, matrices, texto, información, fechas, búsqueda, lógica, base de datos y complejos).
- **About del repositorio:** la descripción ya se actualiza sola en cada publicación.
## Novedades de la Beta 0.0.179

- **Ficha de ayuda para las 72 funciones que no la tenían:** SUM, MAX, MIN, COUNT, MMULT, ROMAN, las distribuciones estadísticas y las financieras de descuento, entre otras. El catálogo queda con **455 funciones, todas con descripción**.
- **Prueba de cobertura:** una comprobación falla si alguna función del catálogo se queda sin ficha.
- **Ayuda → Funciones** muestra categoría, buscador y contador; **Ayuda → Atajos** está revisada contra el código real.

### Comparativa de funciones frente a Excel

Conteos por nombre, aproximados en Excel y medidos en Mini Excel. La cobertura de nombres no equivale a comportamiento idéntico.

| Categoría | Excel (aprox.) | Mini Excel | Cobertura |
|---|---:|---:|---:|
| Matemáticas y trigonometría | 80 | 80 | 100 % |
| Estadística | 110 | 108 | 98 % |
| Texto | 30 | 44 | 147 % |
| Fecha y hora | 25 | 25 | 100 % |
| Búsqueda y referencia | 20 | 18 | 90 % |
| Información | 20 | 22 | 110 % |
| Lógica | 10 | 11 | 110 % |
| Financieras | 55 | 47 | 85 % |
| Ingeniería | 55 | 26 | 47 % |
| Base de datos | 12 | 12 | 100 % |
| Matrices y dinámicas | 10 | 30 | 300 % |
| Números complejos | 25 | 34 | 136 % |
| **Total de nombres** | **~500** | **457** | **91 %** |

## Novedades de la Beta 0.0.177

- Las 40 funciones de la lista de auditoría se reconocen: añadidas FACTDOUBLE, MUNIT, GAUSS, BIN2HEX, BIN2OCT, ASC, ISFORMULA, PERCENTRANK, VARA e ISNONTEXT; las demás ya existían desde 0.0.173.
## Novedades de la Beta 0.0.176

- **Funciones de la lista de auditoría:** las 40 se reconocen. Añadidas FACTDOUBLE, MUNIT, GAUSS, BIN2HEX, BIN2OCT, ASC, ISFORMULA, PERCENTRANK, VARA e ISNONTEXT; las demás ya existían tras 0.0.173.
- Con esto, los 40 nombres de la lista se reconocen y tienen ayuda integrada.
## Novedades de la Beta 0.0.175

- **Grabador de acciones** (Vista → Automatizar → Acciones…): graba lo que haces (valores, formato, ordenar, rellenar, ancho de columna y alto de fila) y lo reproduce. No ejecuta código: la lista de pasos es cerrada y validada.
- Los pasos se guardan junto al libro en `<libro>.mxactions.xml` y se cargan al abrir.
- Límites: 200 pasos, 50.000 celdas por paso. Al reproducir no se graba nada.
## Novedades de la Beta 0.0.174

- **Tablas dinámicas:** el evaluador de campos calculados limita la profundidad a 200 y devuelve error en vez de tumbar la aplicación con millones de paréntesis, potencias o signos.
- **Rangos en celdas:** `=F1:G2` y `=OFFSET(...)` muestran su primera celda en lugar de quedar en blanco; `INDEX` acepta 0 para fila o columna (devuelve la fila o columna completa).
- **Funciones:** añadidas MAXA, MINA y STDEVA. `ROMAN(0)` devuelve vacío como Excel.
- **Matrices:** MMULT, MDETERM y MINVERSE rechazan matrices de más de 200×200 en vez de bloquearse.
- **Impresión:** los saltos de página se consultan con un conjunto (ya no es cuadrático) y la escala al abrir se limita a 10–400 %.
- **Números:** al guardar se usa el formato de ida y vuelta (`R`), que no redondea valores extremos.
- **Pruebas:** la suite de archivos corruptos falla si no encuentra los ejemplos; las pruebas de PDF se omiten cuando faltan las fuentes del sistema y el exportador busca fuentes de reserva.
## Novedades de la Beta 0.0.173

- `.xls`: lectura de hipervínculos URL, archivos, rutas UNC y enlaces internos.
- «Acerca de» muestra la versión y el tamaño reales del ejecutable, sin cifras fijas.
- El icono de Autosuma es más grande y verde para destacar en la cinta.
- Pruebas: 1.355 comprobaciones.

## Novedades de la Beta 0.0.172

- Instalador básico x64 para Windows, con instalación por usuario, accesos directos y desinstalador.
- Pruebas: 1.355 comprobaciones.

## Novedades de la Beta 0.0.171

- Comprobación de actualizaciones desde la app (GitHub Releases), manual y periódica.
- No descarga ni reemplaza el ejecutable; solo avisa y abre la página de descarga.
- Primer paquete MSIX x64 de revisión.
- Pruebas: 1.355 comprobaciones.

## Novedades de la Beta 0.0.170

- Corregido el aviso falso de «tipo de celda desconocido» para `t="s"`, `t="inlineStr"` y `t="str"`.
- Prueba de regresión con el `.xlsm` que contiene texto compartido en A1.
- Pruebas: 1.346 comprobaciones.

## Novedades de la Beta 0.0.169

- Auditoría de paridad cerrada por inventario: 442/442 funciones clasificadas.
- 392 funciones con caso dorado de Excel y 50 con disposición documentada.
- Pruebas: 1.343 comprobaciones.

## Novedades de la Beta 0.0.168

- Paridad ampliada a 398 casos con las 12 funciones de base de datos: `DSUM`, `DCOUNT`, `DAVERAGE`, `DGET`, etc.
- Pruebas: 1.340 comprobaciones.

## Novedades de la Beta 0.0.167

- Paridad ampliada a 386 casos: regresión, frecuencias, fechas, LET y texto.
- Pruebas: 1.328 comprobaciones.

## Novedades de la Beta 0.0.166

- Paridad ampliada a 373 casos con funciones de números complejos.
- Pruebas: 1.315 comprobaciones.

## Novedades de la Beta 0.0.165

- Paridad ampliada a 354 casos; finanzas, texto moderno y matrices dinámicas.
- Casos no soportados por Excel se retiraron del corpus y quedan documentados como diferencias.
- Pruebas: 1.296 comprobaciones.

## Novedades de la Beta 0.0.164

- Paridad ampliada a 334 casos de Excel: distribuciones estadísticas y pruebas de hipótesis.
- Arnés de Excel corregido para no confundir `##########` con un error.
- Pruebas: 1.276 comprobaciones.

## Novedades de la Beta 0.0.163

- Paridad ampliada a 306 casos de Excel: funciones inversas, ingeniería, estadística y matrices.
- Corregidos casos de `FLOOR.MATH`, `CEILING.MATH` y `KURT` en el corpus.
- Pruebas: 1.248 comprobaciones.

## Novedades de la Beta 0.0.162

- Paridad ampliada a 278 casos de Excel: trigonometría inversa, ingeniería, bits y matrices.
- Pruebas: 1.220 comprobaciones.

## Novedades de la Beta 0.0.161

- Paridad ampliada a 247 casos de Excel: trigonometría, combinatoria, texto y fechas.
- CI verificada de nuevo en GitHub Actions.
- Pruebas: 1.189 comprobaciones.

## Novedades de la Beta 0.0.160

- Nueva función `RANK.AVG` y alias `NORMDIST`.
- Paridad ampliada a 227 casos de Excel.
- Pruebas: 1.169 comprobaciones.

## Novedades de la Beta 0.0.159

- Nuevas funciones `TRIMMEAN`, `STANDARDIZE` y `PEARSON`.
- Paridad ampliada a 197 casos de Excel.
- Pruebas: 1.139 comprobaciones.

## Novedades de la Beta 0.0.158

- Paridad ampliada a 173 casos de Excel: lógica, información, matemáticas, trigonometría y fechas.
- Pruebas: 1.115 comprobaciones.

## Novedades de la Beta 0.0.157

- Prueba de preservación de la firma VBA (`vbaProjectSignature.bin`), además del proyecto.
- Pruebas: 1.075 comprobaciones.

## Novedades de la Beta 0.0.156

- Tablas dinámicas nativas con varios campos de datos y columna sintética de datos.
- Pruebas: 1.074 comprobaciones.

## Novedades de la Beta 0.0.155

- Tablas dinámicas nativas también con campo de columna; validadas al abrirlas con Excel.
- Pruebas: 1.071 comprobaciones.

## Novedades de la Beta 0.0.154

- Las tablas dinámicas nuevas se guardan como OOXML nativo: `pivotTables`, `pivotCacheDefinition` y `pivotCacheRecords`.
- Excel reconoce la tabla al abrir el archivo y puede refrescarla.
- Pruebas: 1.068 comprobaciones.

## Novedades de la Beta 0.0.153

- Paridad ampliada a 133 casos dorados de Excel: condicionales, fechas, finanzas, búsqueda y matrices dinámicas.
- Pruebas: 1.064 comprobaciones.

## Novedades de la Beta 0.0.152

- Paridad ampliada de 63 a 92 casos dorados de Excel, incluyendo funciones básicas de suma, búsqueda, redondeo, estadística y texto.
- Pruebas: 1.023 comprobaciones.

## Novedades de la Beta 0.0.151

- Agregaciones de tabla dinámica también con campos de columna.
- Selector de agregación en el diálogo de tabla dinámica: suma, cuenta, promedio, mínimo y máximo.
- Pruebas: 994 comprobaciones.

## Novedades de la Beta 0.0.150

- Agregaciones de tabla dinámica por filas: suma, cuenta, promedio, mínimo y máximo.
- Pruebas: 989 comprobaciones.

## Novedades de la Beta 0.0.149

- Se rechaza guardar un `.xlsm` con macros usando extensión `.xlsx`.
- La prueba de macros comprueba que `vbaProject.bin` se conserva byte a byte.
- Pruebas: 981 comprobaciones.

## Novedades de la Beta 0.0.148

- Arnés de paridad permanente con 63 casos dorados de Excel.
- Prueba de ida y vuelta de tablas dinámicas creadas por Excel.
- Prueba de preservación de macros `.xlsm`.
- Pruebas: 979 comprobaciones.

## Novedades de la Beta 0.0.147

- Auditoría automática de paridad de las 63 funciones nuevas frente a Excel y LibreOffice.
- Corregidas las aproximaciones de `BESSELK`, `BESSELY`, `ERF` y `ERFC`.
- `FORECAST.ETS.SEASONALITY` devuelve 0 cuando no hay estacionalidad.
- Pruebas: 913 comprobaciones.

## Novedades de la Beta 0.0.146

- Fase 5: `FORECAST.ETS`, `FORECAST.ETS.CONFINT`, `FORECAST.ETS.SEASONALITY` y `FORECAST.ETS.STAT`.
- El plan de 63 funciones esenciales queda completo.
- Pruebas: 911 comprobaciones.

## Novedades de la Beta 0.0.145

- Fase 4: `SORTBY`, `AREAS` y 10 funciones de ingeniería.
- `BESSELJ`, `BESSELI`, `BESSELK`, `BESSELY`, `ERF`, `ERF.PRECISE`, `ERFC`, `ERFC.PRECISE`, `DELTA` y `GESTEP`.
- Pruebas: 907 comprobaciones.

## Novedades de la Beta 0.0.144

- Fase 3: 12 funciones financieras nuevas.
- `ACCRINT`, `ACCRINTM`, `COUPPCD`, `COUPNCD`, `COUPNUM`, `COUPDAYS`, `COUPDAYBS`, `COUPDAYSNC`, `TBILLEQ`, `MIRR`, `PDURATION` y `RRI`.
- Pruebas: 897 comprobaciones.

## Novedades de la Beta 0.0.143

- Fase 2: 11 funciones estadísticas nuevas.
- `CHISQ.TEST`, `GAMMALN.PRECISE`, `FISHER`, `FISHERINV`, `PERCENTILE.EXC`, `QUARTILE.EXC`, `PERCENTRANK.EXC`, `MODE.MULT`, `MODE.SNGL`, `LOGEST` y `SKEW.P`.
- Pruebas: 887 comprobaciones.

## Novedades de la Beta 0.0.142

- Fase 1 del plan de funciones: 24 funciones nuevas de matemáticas, texto y fechas.
- Matemáticas: `COMBINA`, `PERMUTATIONA`, `MULTINOMIAL`, `SQRTPI`, `SERIESSUM`, `SUMX2MY2`, `SUMX2PY2`, `SUMXMY2`, `CEILING.PRECISE`, `FLOOR.PRECISE`, `ISO.CEILING`, `BASE` y `DECIMAL`.
- Texto: `UNICHAR`, `UNICODE`, `LEFTB`, `MIDB`, `RIGHTB`, `FINDB`, `SEARCHB`, `REPLACEB` y `LENB`.
- Fechas: `NETWORKDAYS.INTL` y `WORKDAY.INTL`.
- Pruebas: 875 comprobaciones.

## Novedades de la Beta 0.0.141

- Atajos de Excel añadidos: mostrar fórmulas, copiar fórmula/valor de arriba, formatos rápidos, bordes, tamaño de fuente, región actual, selección completa, pegado especial, gráfico, nueva hoja y cierre.
- `Ctrl+Shift+P` vuelve a Formato de celdas; la exportación a PDF pasa a `Ctrl+Alt+P`.
- `Ctrl+Shift+-` queda para quitar bordes; eliminar fila pasa a `Ctrl+Alt+-`.

## Novedades de la Beta 0.0.140

- CSV con comillas sin cerrar se rechaza con mensaje claro.
- XLSX con partes ZIP duplicadas se rechaza al abrir.
- La paleta de gráficos deja de usar el estado global compartido.
- Documentación de seguridad y límites actualizada; el ZIP incluye la guía de seguridad.
- La guía de compilación aclara que `build.ps1` está en el repositorio fuente.

## Novedades de la Beta 0.0.139

- **Libros con macros (`.xlsm`):** se abren y se guardan conservando el proyecto VBA y su firma. Mini Excel **no ejecuta ni edita** las macros; avisa al abrir y, al guardar como, obliga a usar `.xlsm` para no perderlas. Un guardado que las perdería se rechaza con un mensaje en vez de hacerlo en silencio.
## Novedades de la Beta 0.0.138

- **Estilos compartidos también entre hojas:** al cargar un libro, el mismo índice de estilo usa una sola instancia en todas las hojas, no una por hoja. Ahorra memoria en libros con muchas pestañas.
## Novedades de la Beta 0.0.137

- **Prueba de ida y vuelta generativa:** 15 libros aleatorios con números, textos, errores, estilos y fórmulas se guardan, se abren y se comparan celda a celda. Detecta regresiones silenciosas como las que encontró la auditoría (estilos compartidos, cuadrícula, errores literales).
## Novedades de la Beta 0.0.136

- **Guardado más rápido:** las celdas se escriben directamente con `XmlWriter` en la hoja por flujo, sin crear un `XElement` por celda. En el libro de 1.000.000 de celdas, guardar pasa de 2,69 s a **2,11 s** (−21 %) y el archivo queda igual (4.709 KB).
## Novedades de la Beta 0.0.135

- **Tabla de cadenas compartidas: evaluada y descartada.** Se implementó y se midió con el libro de 1.000.000 de celdas (200.000 textos repetidos): el archivo pasó de 4.709 a 4.776 KB. La compresión deflate ya deduplica el texto repetido, así que la tabla solo añadía índices. El código queda desactivado y documentado para poder activarlo por hoja si algún caso lo justifica.
## Novedades de la Beta 0.0.134

- **Apertura más rápida:** el lector por flujo ya no crea un árbol XML por fila; lee las celdas directamente con XmlReader. En el libro de 1.000.000 de celdas, abrir pasa de 5,48 s a 4,15–4,49 s (≈20 % menos) con la misma memoria retenida.
## Novedades de la Beta 0.0.133

- **Propiedad de estilos:** `SetStyle` guarda una copia si el estilo no es una instancia recién creada, así que un llamador no puede alterar por accidente el formato de varias celdas. Los estilos que vienen de un `.xlsx` se comparten a propósito (una instancia por índice) y se marcan como tales.
- **Pruebas:** estilo ajeno copiado, estilo compartido con la misma instancia y compartición conservada tras abrir un archivo.
## Novedades de la Beta 0.0.132

- **Seguridad de apertura:** el presupuesto del ZIP baja a 128 MB por parte y 384 MB en total, y cualquier parte de más de 1 MB debe comprimir como máximo 500:1. Eso sigue admitiendo libros de un millón de filas y corta los archivos preparados para agotar memoria.
- **Caché de fuentes:** se contabiliza el tamaño de las fuentes cargadas y se libera al terminar la exportación si supera 32 MB, así un PDF con chino no deja 20 MB retenidos toda la sesión.
- **Limpieza interna:** `RowHeightFor` ya no arrastra parámetros muertos y la caché de fuentes está sincronizada.
## Novedades de la Beta 0.0.131

- **Estilos compartidos seguros:** escribir una fecha en una celda ya no cambia el formato de las demás celdas que comparten ese estilo (la auditoría lo detectó y se clona antes de mutar).
- **Cuadrícula:** la opción de ocultar las líneas de cuadrícula se guarda y se conserva al abrir (antes se perdía en silencio).
- **Vaciar estilo:** quitar el formato a una celda numérica ya no borra su valor.
- **PDF:** si una imagen o un gráfico no se puede incrustar, el mensaje final lo indica en vez de dar el PDF por bueno.
## Novedades de la Beta 0.0.130

- **PDF multilingüe:** el exportador incrusta fuentes Unicode por subconjunto (Type0/CIDFontType2) para chino, japonés, coreano, árabe y hebreo. El árabe se escribe con formas contextuales y orden RTL; el hebreo en orden visual. Solo se embeben los glifos usados.
- **Límites de fórmulas:** cadenas de hasta 4.000 sumandos (evaluación iterativa), `SUM(A:A)` y `SUMPRODUCT` sobre filas o columnas completas recortando al área usada, y `#¡CIRC!` correcto en anillos largos.
- **Rendimiento con 1.000.000 de celdas:** guardar un libro abierto pasó de 7,2 s a 2,7 s; el pico de memoria de 1.283 MB a 377 MB; abrir por flujo desde 64 KB. Los libros de un millón de filas en una columna ya se abren.
- **Impresión:** la configuración de página (orientación, papel, escala, encabezado, pie y márgenes en mm) se guarda en el `.xlsx` y la vista previa respeta el margen del diálogo.
- **Errores literales:** `#REF!`, `#DIV/0!`, `#NAME?` y `#NUM!` conservan su código al guardar y abrir.
- **Auditoría:** corregido el valor guardado que ocultaba errores, el `OFFSET` suelto, los registros de depuración en el paquete, los avisos al abrir valores inválidos y 13 funciones nuevas (MMULT, MDETERM, MINVERSE, T, AVERAGEA, BITAND, BITOR, BITXOR, BITLSHIFT, BITRSHIFT, NUMERO.ROMANO, NUMERO.ARABE, MONEDA).
Hoja de cálculo nativa para Windows, pensada para **arrancar rápido y ocupar poco**, con una
interfaz y unos comandos deliberadamente parecidos a Excel. Forma parte de la idea **Mini Office**:
un programa de pocos cientos de KB que puede abrir, editar y guardar los `.xlsx` que envían otras
suites, sin arrastrar una instalación de varios cientos de MB.

- **Un solo ejecutable de 881 KB** (881.152 bytes), sin instalador, sin Electron y sin
  dependencias de terceros.
- **Arranque medido: 228–365 ms** según la caché del sistema; en caliente ronda los 230–240 ms
  (Windows 10 x64, .NET Framework 4.8).
- **Memoria en reposo: ~32 MB** de working set.
- **`.xlsx` es el formato principal de lectura y guardado.** También conserva el formato nativo
  `.crb` y exporta `.csv`.
- **Guardado atómico y recuperación:** cada guardado escribe primero un archivo temporal y
  solo sustituye el destino cuando termina correctamente. Además se crea una copia de
  recuperación periódica (por sesión, cifrada con DPAPI y EFS cuando está disponible) y al
  reiniciar se ofrece restaurarla tras un cierre inesperado.
- **Avisos al abrir**: si el documento trae funciones no soportadas, gráficos, imágenes,
  tablas, tablas dinámicas o macros, se muestra un aviso de compatibilidad y se explican
  los límites de esta versión.
- **Impresión y vista previa**: `Ctrl+P` abre opciones para imprimir la selección, la hoja
  activa, varias hojas o todo el libro; permite orientación, papel, márgenes, cuadrícula,
  encabezados, ajuste a una página o una página de ancho, encabezados/pies personalizados
  del documento y **vista previa desplazable con la rueda del mouse**. La selección se ajusta completa aunque incluya filas o
  columnas vacías fuera de los datos.
- **Tipos avanzados de gráfico:** histograma, cascada, embudo, mapa de árbol, sunburst, superficie, acciones y cajas se muestran con una representación compatible de columnas/líneas/área.
- **Pie of pie:** los gráficos de torta con desglose muestran la torta principal y la secundaria, incluida la porción «Otros».
- **Gráficos combinados:** barras/columnas y líneas en el mismo gráfico; los ejes secundarios se comparten por ahora.
- **Gráficos**: lee y muestra los tipos básicos de gráficos de Excel, los conserva al
  guardar y permite crear columnas, barras, líneas, áreas, circulares y dispersión.
  Los gráficos nuevos se escriben como ChartML editable en `.xlsx` y también se
  imprimen y se guardan en `.crb`. Un gráfico se puede seleccionar con el mouse,
  mover, redimensionar desde la esquina inferior derecha y eliminar con `Supr` o
  con el menú contextual. También se editan las series desde el menú contextual.
- **Paneles inmovilizados**: botones Inmovilizar/Movilizar en Vista; las filas y
  columnas superiores quedan fijas al desplazarse.
- **Datos**: autofiltro de hoja y **controles de filtro de tabla** en la fila de encabezado; autofiltro básico por columna y validación con listas desplegables
  (`F4` o `Alt+Abajo` para elegir un valor).
- **Imágenes**: se muestran, imprimen, mueven, recortan y eliminan; el formato
  nativo `.crb` las conserva.
- **Formato condicional avanzado**: escalas de color, barras de datos, conjuntos de
  iconos, reglas de valor, texto, fechas, duplicados y Top/Bottom.
- **Botones y formas enlazadas**: los botones con hipervínculo del dibujo se muestran y
  se pueden pulsar para navegar a la hoja o URL de destino.
- **OOXML strict**: se puede generar una copia strict desde Archivo; se probó su
  apertura en Excel.
- **Tablas editables:** al escribir en la fila/columna inmediatamente inferior o derecha, el rango de tabla se amplía y conserva su estilo.
- **Vínculos externos:** se detectan y se avisa de que se conservan sin actualizar.
- **Segmentadores funcionales:** al pulsar un elemento se filtra la tabla dinámica y se recalcula su resumen.
- **Tablas dinámicas con campos de columna:** se genera una matriz de filas × valores de columna.
- **Tablas dinámicas con varios campos de fila:** se respeta `firstDataCol` para decidir cuántos niveles de fila mostrar.
- **Tablas dinámicas actualizables:** el menú contextual reconstruye la tabla desde su caché (suma de campos de datos) y los segmentadores aplican un filtro básico. No implementa agrupaciones, campos calculados ni estilos avanzados de Excel.
- **Hojas protegidas:** se abren en modo de solo lectura y bloquean la edición.
- **Títulos de impresión:** se repiten filas y columnas de título en cada página.
 las filas configuradas como título se repiten en cada página.
- **Fórmulas dinámicas:** `SEQUENCE`, `FILTER`, `SORT`, `UNIQUE`, `LET`, `TAKE`,
  `DROP`, `HSTACK` y `VSTACK`, con derrame de resultados en celdas vecinas.
- **Funciones modernas**: `SUMIFS`, `COUNTIFS`, `AVERAGEIFS`, `MAXIFS`, `MINIFS`,
  `SUBTOTAL`, `TIME`, `TIMEVALUE`, `XLOOKUP`, `XMATCH`, `TEXTJOIN`, `SWITCH`,
  `DAYS`, `DATEDIF`, `NETWORKDAYS`, `WORKDAY`, `YEARFRAC`, `RANK.EQ`,
  `PERCENTILE.INC`, `QUARTILE.INC`, `CEILING.MATH`/`FLOOR.MATH`, `AGGREGATE`,
  `TEXTBEFORE` y `TEXTAFTER`.

![Mini Excel con la hoja de cuentas de ejemplo](capturas/cuentas-sample4.png)

## Novedades de la Beta 0.0.52

- El historial cuenta también las instantáneas completas y las limita por presupuesto, incluyendo redo.
- La conversión de fórmulas a ODS respeta rangos, referencias absolutas y cadenas entre comillas.
- Exportar ODS rechaza áreas desproporcionadas y limita tamaño/entradas del ZIP al abrir.
- Guardar ODS advierte si se pierden estilos, imágenes, gráficos, formas, tablas dinámicas o validaciones.
- Al importar una fórmula ODS no traducible se registra una advertencia.

## Novedades de la Beta 0.0.50

- Ordenar una selección ya ordenada regresa antes de reemplazar celdas: conserva identidad y no crea undo.
- `UndoManager.PushStructure` informa si añadió la instantánea; `RunEdit` solo descarta la suya.
- Contextos de `NoteOnce` más específicos en XLSX y recuperación.

## Novedades de la Beta 0.0.49

- `DataTools` descarta la instantánea de undo cuando la operación termina sin cambios.
- Ocultar filas ya ocultas, ordenar una selección ya ordenada o quitar duplicados inexistentes ya no dejan un paso de undo vacío.
- Se añadieron pruebas para esos tres casos.

## Novedades de la Beta 0.0.48

- `DataTools` ejecuta cada operación dentro de `RunEdit`.
- Si la mutación falla, se deshace automáticamente la instantánea estructural antes de propagar la excepción.
- Se mantiene el undo gráfico de imágenes, gráficos, formas y segmentadores.

## Novedades de la Beta 0.0.47

- El undo estructural captura imágenes, gráficos, formas y segmentadores.
- Insertar una imagen se puede deshacer y se añadió una prueba de regresión.
- `DataTools` solo crea la instantánea cuando la operación ya pasó las validaciones básicas.

## Novedades de la Beta 0.0.46

- `DataTools` recibe el `UndoManager` y crea la instantánea estructural antes de mutar.
- La UI ya no duplica `PushStructure`; la transacción vive junto a la operación.
- Se añadieron pruebas de undo para Quitar duplicados y Ocultar filas.

## Novedades de la Beta 0.0.45

- `CellStyle` usa setters privados; la edición pasa por métodos internos (`SetBold`, `SetFillColor`, etc.).
- La UI, XLSX, XLS, ODS y las pruebas se actualizaron a esa API.
- `CellStyle.Default` sigue siendo inmutable.

## Novedades de la Beta 0.0.44

- `Cell.Ast` y `Cell.AstReady` son privados; el AST se asigna/resetea mediante `SetAst` y `ResetAst`.
- Se mantiene el recálculo completo de recuperación tras fallos del cálculo por tandas.
- Workflow y pruebas siguen en verde.

## Novedades de la Beta 0.0.43

- Los setters de `Cell` son privados; las mutaciones pasan por métodos internos controlados.
- Un fallo en el cálculo por tandas fuerza un recálculo completo antes de abandonar.
- Los avisos tolerados usan contextos por operación (icono, recientes, recuperación, archivo).
- El workflow usa `actions/checkout@v5` y `actions/upload-artifact@v5`.
- Las pruebas ya no tienen `catch { }` vacíos.

## Novedades de la Beta 0.0.42

- La batería de pruebas fija su propia cultura `es-CO`; ya no falla en runners con locale `en-US`.
- El ejecutable y la aplicación siguen usando la cultura del sistema.
- Se corrige la compilación de CI sin cambiar el comportamiento de la aplicación.

## Novedades de la Beta 0.0.41

- No quedan `catch { }` vacíos: cada fallo tolerado se anota una vez con `Diagnostics.NoteOnce`.
- El registro limita el ruido de errores repetidos de dibujo, portapapeles o limpieza temporal.
- `Clear()` reinicia también el registro de avisos únicos.

## Novedades de la Beta 0.0.40

- El formato de números y fechas usa `CultureInfo.CurrentCulture`; ya no fija `es-CO`.
- Los porcentajes de gráficos y el tamaño de fuente de la cinta usan la cultura actual.
- `CellStyle.Default` sigue siendo inmutable.
- Se mantienen las pruebas de persistencia de estilo y fechas.

## Novedades de la Beta 0.0.39

- La cultura actual se prueba antes que `es-CO` al reconocer fechas y horas; `es-CO` queda como respaldo.
- `VALUE`, `TIMEVALUE` y `DATEVALUE` también prueban la cultura actual.
- `CellStyle.Default` es ahora de solo lectura: mutarlo lanza una excepción y no contamina el estilo de todas las celdas vacías.
- Se mantienen las pruebas de persistencia de estilo y fechas de 0.0.38.

## Novedades de la Beta 0.0.38

- `Cell` inicializa `SourceStyleIndex` en `-1`; los estilos de `.xls` y `.crb` se conservan al guardar como `.xlsx`.
- `VALUE` usa el serial del libro y respeta el calendario 1904.
- Un apóstrofo inicial impide la conversión automática de texto a fecha.
- La conversión automática de fecha marca el estilo como sucio, para que se guarde.
- El detector de codificación CSV reserva margen para caracteres UTF-8 de 4 bytes.
- Pruebas de ida y vuelta de estilos `.crb`/`.xls` a `.xlsx`, fechas escritas, apóstrofo, `VALUE` 1904 y CSV con emoji.

## Novedades de la Beta 0.0.37

- El diálogo de Quitar duplicados usa una lista con desplazamiento y admite todas las columnas; desaparece el límite de 12.
- `CalculationJob.Cancel` se eliminó: abortar descarta el trabajo, sin un método vacío que prometía cancelación.
- `DataTools` pasó a ser interno; la API pública ya no puede saltarse el undo de la interfaz.
- Los fallos al releer un XLSX guardado o al cargar una imagen se registran en `Diagnostics`.

## Novedades de la Beta 0.0.36

- `Diagnostics` protege también sus lectores: `LastMessage` y `Entries` usan bloqueo y `Entries` devuelve una copia estable.
- Texto en columnas ya no convierte una parte que empieza por `=` en fórmula.
- `TryRecalculateSmall` fuerza un recálculo completo si el cálculo falla después de consumir las celdas sucias.
- El cierre de un cálculo por tandas está protegido y limpia el trabajo si `Complete` falla.
- `Cell` y `CellStyle` exponen sus datos como propiedades de solo lectura; los setters y métodos de mutación son internos.
- Se eliminaron métodos y el adaptador `IDictionary` sin uso.
- Quitar duplicados muestra todas las columnas en una lista con desplazamiento; ya no hay límite de 12.

## Novedades de la Beta 0.0.33

- **Grafo por lotes de celdas:** la construcción del grafo avanza por bloques dentro de una hoja, no de hoja en hoja.

## Novedades de la Beta 0.0.32

- **Diagnóstico:** los fallos que no deben interrumpir (limpiar temporales, recuperación) se anotan en `Diagnostics` en vez de perderse.

## Novedades de la Beta 0.0.31

- **Contador de fórmulas:** el libro mantiene cuántas fórmulas tiene y se repara en cada grafo; editar datos en un libro grande sin fórmulas ya no recorre todas las celdas en cada pulsación.

## Novedades de la Beta 0.0.30

- **CSV en streaming:** la carga lee el archivo fila a fila en vez de guardar
  bytes, cadena y todas las filas en memoria. La codificación se decide por el
  BOM o por una muestra de 64 KB. Mismo comportamiento con comillas, saltos de
  línea dentro de un campo y protección de fórmulas.

## Novedades de la Beta 0.0.29

- **Aviso de compatibilidad sin doble pasada:** se recorre el árbol de fórmulas
  que la carga ya dejó cacheado, en vez de lexear otra vez cada fórmula. Detecta
  igual las funciones desconocidas anidadas (`=SUMA(FOOBAR(1);2)`).

## Novedades de la Beta 0.0.28

- **Grafo de dependencias por tandas:** preparar un recálculo completo ya no
  congela la ventana. Con 20.000 fórmulas, `BeginCalculation` pasa de 382 ms a
  11 ms y el trabajo se reparte en pasos de ~30 ms (medido; antes era un bloque
  único).

## Novedades de la Beta 0.0.27

- **CSV reversible:** un apóstrofo literal al principio se duplica al exportar y
  se recupera al importar, así que `'=1+1`, `''texto` y `'` vuelven idénticos.
- **Estimación de libros grandes sin heurísticas:** si el área de `dimension` es
  pequeña se usa como cota; si no, se cuentan las celdas reales del XML hasta el
  umbral. Ya no hay un recorte por bytes que pudiera quedarse corto, y el aviso
  dice «más de un millón de celdas» en vez de «hasta N».
- **Pintado más ligero:** los patrones de formato se cachean por decimales
  (moneda pasa de 232 B a 48 B por celda) y el ancho de cada texto se mide una
  sola vez por fuente y contenido.
- **Pruebas aisladas:** un fallo inesperado se anota y la tanda sigue; `--filtro`
  permite ejecutar solo las pruebas que interesan.

## Novedades de la Beta 0.0.26

- **Estimación con hojas de gráfico:** una parte sin `sheetData` (hoja de
  gráfico, de diálogo o de macros) cuenta 0 celdas en vez de dejar la estimación
  entera como «desconocida». Así un libro con gráficos y una hoja grande sigue
  avisando por número de celdas, no solo por tamaño del archivo. Si una hoja de
  cálculo no declara `dimension`, se mantiene «desconocido» a propósito.

## Novedades de la Beta 0.0.25

- **CSV de ida y vuelta:** la misma regla protege al exportar y desprotege al
  importar, así que `" =1+1"` vuelve tal cual en vez de quedarse el apóstrofo. Los
  valores protegidos se cargan como texto: antes, al quitar el apóstrofo,
  `"=1+1"` se evaluaba como fórmula.
- **Estimación de libros grandes más fiable:** las hojas se resuelven por las
  relaciones del libro y el XML se lee con `XmlReader`; si falta `dimension` la
  respuesta es «desconocido» (−1) y la interfaz avisa por tamaño en vez de dar
  cero por bueno. En hojas dispersas el área se recorta con el tamaño del XML
  para no pedir confirmación por un libro que en realidad es pequeño.

## Novedades de la Beta 0.0.24

- **CSV más seguro:** la protección contra fórmulas al exportar mira el primer
  carácter que no sea espacio, así que `" =1+1"`, `" +1"` y `" -5"` también salen con
  apóstrofo (Excel 2007 los evaluaba como fórmula o como número).
- **Libros grandes:** al abrir un `.xlsx` de más de un millón de celdas se avisa
  antes, con una estimación leída de la etiqueta `dimension` (unos pocos KB), y
  los avisos de carga usan cifras medidas en vez de «puede superar 1 GB» a
  partir de 500.000 celdas.

## Novedades de la Beta 0.0.23

- **Derrames bloqueados en las tres rutas:** al bloquearse un derrame, sus celdas
  se retiran y los dependientes se recalculan también en el cálculo en vivo y en
  el cálculo por tandas, no solo en el recálculo completo. La bandera ya no se
  queda pegada: no se repite un cálculo completo en cada edición.
- **Matrices evaluadas como precedente:** una fórmula matricial que se evalúa
  porque otra la referencia también se derrama (o avisa con
  `#¡DESBORDAMIENTO!`), en vez de mostrar su primer elemento.
- **Comparación numérica:** se compara con 15 cifras significativas, así
  `=0,1+0,2=0,3` es VERDADERO, y las cancelaciones (`=0,1+0,2-0,3`) dan 0.
- **`FRAC.AÑO`:** las bases 0 y 4 usan 30/360 (EE.UU. y europea) y la base 1
  respeta los años bisiestos.
- **`0^0`** da `#¡NUM!` y **`0^-1`** da `#¡DIV/0!`, como Excel.
- **BUSCARV/COINCIDIR exactos:** índice por rango; dejan de recorrer la tabla
  entera en cada búsqueda. Una búsqueda fallida es directa (#N/A) y no cuesta un
  barrido: los números se indexan ya redondeados a 15 cifras.
- **Comodines en la coincidencia exacta:** `BUSCARV("cod3*";…;FALSO)` y
  `COINCIDIR` con tipo 0 aceptan `*`, `?` y `~`, como Excel.
- **Índice en los agregados:** `SUMAR.SI`, `CONTAR.SI`, `SUMAR.SI.CONJUNTO`,
  `CONTAR.SI.CONJUNTO` y `BUSCARX` exactos usan un índice por rango; 2.000
  fórmulas sobre 20.000 filas pasan de segundos a milisegundos.
- **`FRAC.AÑO` en los bordes:** base 1 con el 29 de febrero dentro del periodo y
  base 0 con la regla del último día de febrero.
- **Calendario 1904 de Excel:** los libros con `date1904` guardan los seriales
  en su propio calendario y solo se convierten al mostrar o interpretar fechas,
  así que `=B9*24`, `=B2+1`, `AÑO`, `FECHA` y `FRAC.AÑO` dan lo mismo que en
  Excel (antes se desplazaban 1462 días al abrir y las fórmulas cambiaban).
- **Formatos con `mm`:** en `dd/mm/yyyy hh:mm` el primer `mm` es mes y el
  segundo minuto, como en Excel (antes el minuto se pintaba como mes).
- **Un solo evaluador de fórmulas:** se retiró el programa RPN y el AST es la
  única ruta de cálculo (además resultó algo más rápido: 20.000 fórmulas pasan
  de ~800 ms a ~650 ms).
- **Encabezados en tablas solo de texto:** la casilla «Mis datos tienen
  encabezados» ya no exige números debajo; mira el formato (negrita, relleno,
  borde), los huecos y si la primera fila es única y abajo se repite algo.
- **Tolerancias financieras centralizadas:** TIR y TASA usan constantes con
  nombre (`FinanceTolerance`) y una batería de 11 casos con los ejemplos de
  Excel (VNA, TIR, TASA, PAGO, VF, VA) para que un cambio no mueva los
  resultados sin avisar.
- **Comparador de texto único** en todo el motor (orden incluido) y registro de
  bloqueadores de derrame sin fugas.

## Novedades de la Beta 0.0.22

- **Derrames bloqueados:** el dueño se recalcula al liberar la celda que lo
  bloqueaba, y también cuando otro derrame escribe encima del bloqueador.
- **Limitación conocida:** con dos derrames que se solapan, el recálculo
  incremental y el completo pueden discrepar (el completo avisa con
  `#¡DESBORDAMIENTO!`); se corrige en la próxima ronda.

## Novedades de la Beta 0.0.21

- **Derrames:** los dependientes de celdas derramadas se recalculan de verdad
  (antes podían quedarse con el valor viejo por la caché de evaluación).
- **Ordenar:** el orden de un nivel es estable; las filas con la misma clave ya
  no se rebarajan.
- **Fórmulas al mover filas:** ordenar y quitar duplicados desplazan las
  referencias relativas de la propia hoja.
- **Protección de hoja:** todas las herramientas de datos la respetan.
- **Texto en columnas:** no parte fórmulas, avisa antes de pisar y exige una
  sola columna.
- **Rendimiento:** los rangos grandes ya no registran precedentes (adiós al
  crecimiento cuadrático de memoria) y el aviso de cálculo se pinta antes.
- **Pegado especial** con el portapapeles sincronizado e **imágenes** con límite
  de tamaño y escala al insertarlas.

## Novedades de la Beta 0.0.20

- **Corrección:** el recálculo incremental ya no deja resultados viejos cuando
  una fórmula apunta a una celda vacía (grafo de dependencias por coordenada).
- **Corrección:** los resultados derramados sobreviven a ediciones ajenas; ya no
  se borran todos los derrames del libro en cada recálculo.
- **Corrección:** los `.ods` guardados por LibreOffice abren (las filas vacías
  repetidas ya no agotan el tope de celdas).
- **Rendimiento:** el incremental sigue activo con `A:A`, `HOY()` y libros
  grandes; el cálculo largo se hace por tandas sobre el propio libro, sin clonarlo.
- **Funciones nuevas:** `REEMPLAZAR`, `LIMPIAR`, `FACT`, `NUM.DE.SEMANA.ISO`,
  `TASA`, `DIAS360`, `FRECUENCIA` y `PRONOSTICO`.
- **Herramientas de datos:** quitar duplicados (lista con desplazamiento para cualquier número de columnas), texto en columnas, ordenar por
  varios niveles, crear formato condicional, ocultar y mostrar filas o columnas,
  copiar formato, pegado especial (valores o formato) e insertar imágenes.

## Inicio rápido

1. Ejecuta `MiniExcel.exe` (en este repositorio, `dist\MiniExcel.exe`). No requiere instalación.
2. Escribe en la celda activa y pulsa `Enter`, o utiliza la barra de fórmulas.
3. Prueba `=SUMA(A1:A10)`, `=PROMEDIO(B2:B8)`, `=SI(A1>0;"Sí";"No")`.
4. Abre `Ejemplo.xlsx`, que acompaña al ejecutable, para ver formato, moneda, fechas, una tabla,
   una imagen y un gráfico creados por otra suite.

También puedes abrir un archivo desde la línea de comandos:

```bat
MiniExcel.exe "C:\ruta\libro.xlsx"
```

## Rendimiento con libros grandes

Prueba realizada con 100.000 filas × 10 columnas (1.000.000 de celdas y
99.999 fórmulas):

```text
Carga:            8,8 s
Recalcular:       0,2 s
Guardar:          9,5 s
Recargar:        10,2 s
RAM tras cargar:  ~790 MB
```

La interfaz abre el mismo libro en ~9,2 s con ~825 MB de working set. Un libro
de 2.000.000 de celdas se rechaza con un error controlado por el límite de
512 MB de contenido descomprimido; no se cierra la aplicación.

Para libros de más de 500.000 celdas se recomienda tener al menos 2 GB de RAM
libre y guardar con frecuencia.

La recuperación automática se desactiva por encima de **300.000 celdas** para no
duplicar un libro grande en memoria. En ese caso la aplicación avisa y el usuario
debe guardar manualmente. Un fallo de la recuperación en segundo plano se muestra
en la barra de estado; no se descarta silenciosamente.

El hash PE del ejecutable puede variar entre compilaciones aunque el código y el
tamaño coincidan; para verificar una publicación use la versión de archivo, el
tamaño y el hash anunciado en el release.

## Compatibilidad XLSX (Nivel 2)

Mini Excel no vuelve a generar el libro desde cero cuando guarda un `.xlsx` abierto: **copia el
paquete original y parchea solo las partes que han cambiado** (hoja, libro, estilos, relaciones y
tipos de contenido). Así conserva lo que la aplicación no edita.

### Se lee, se muestra y se guarda

- Hojas, celdas, fórmulas, valores, estilos y anchos de columna.
- **Celdas combinadas**, con selección y edición sobre el rango combinado.
- **Altos de fila**, filas ocultas y columnas ocultas.
- **Paneles inmovilizados** con vista fija de filas y columnas y botones Inmovilizar/Movilizar.
- Colores de tema, colores indexados, formatos de número personalizados y fechas del sistema
  **1904** de Mac.
- **Nombres definidos** y referencias a nombres en fórmulas.
- **Hipervínculos** externos e internos: se muestran en azul, se abren con `Ctrl+clic` y se
  reconstruyen al guardar.
- **Tablas de Excel**: sus columnas se traducen para calcular fórmulas como
  `=SUMA(TablaVentas[Importe])`; al guardar se conserva la fórmula original.
- Fórmulas compartidas: se expanden a fórmulas normales válidas.

### Se conserva aunque no se edite

- Imágenes, gráficos, dibujos y VML.
- Tablas, autofiltros y estilos de tabla.
- Formato condicional y validación de datos.
- Comentarios y sus dibujos.
- Configuración de página, área de impresión y márgenes.
- Otras partes y relaciones desconocidas del paquete.

La prueba de ida y vuelta abre un `.xlsx` creado con `openpyxl` que contiene imagen, gráfico,
tabla, filtro, formato condicional, validación, comentarios, hipervínculo, combinación, altos de
fila, filas/columnas ocultas, nombres definidos y formato personalizado; edita celdas y estilos,
añade una hoja, guarda, vuelve a abrir y comprueba que todo sigue ahí.

## Compatibilidad con Excel 97-2003 (`.xls`)

Mini Excel incluye un lector propio de **BIFF8**, el formato binario de Excel 97-2003. No usa
Excel, LibreOffice ni bibliotecas externas.

- Lee libros OLE2 con flujo `Workbook`, varias hojas y cadenas compartidas.
- Lee valores numéricos, texto, fechas, estilos básicos (fuente, relleno, bordes y alineación),
  formatos de número, combinaciones, anchos, altos, filas/columnas ocultas y paneles.
- Traduce fórmulas comunes (`SUMA`, `SI`, referencias, operadores, rangos y referencias 3D),
  nombres definidos y fórmulas compartidas simples al motor interno.
- Los `.xls` se abren en modo compatible; al guardar, Mini Excel pide **Guardar como `.xlsx`**,
  porque la escritura BIFF8 todavía no está implementada.
- Se leen hipervínculos URL, archivos locales, rutas UNC y enlaces internos del libro.
- No se leen macros/VBA, imágenes, gráficos, comentarios ni formatos condicionales de `.xls`;
  eso se pierde al convertir a `.xlsx`.
- Solo se admiten libros BIFF8 (Excel 97-2003). Los BIFF5/Excel 95 y los archivos protegidos con
  contraseña se rechazan con un mensaje.

## Lo que ya hace

### Interfaz tipo Excel

- Cinta con pestañas **Inicio, Insertar, Fórmulas, Datos y Vista**, grupos y botones con
  descripciones emergentes.
- Cuadro de nombres, botones `✕`/`✓`, `fx`, barra de fórmulas y edición directa en la celda.
- Fórmulas visibles en español en la barra (`=SUMA`, `=SI`, separador `;`), aunque el archivo
  `.xlsx` guarde los nombres canónicos de Excel.
- Cuadrícula virtual con encabezados oscuros A, B, C… y 1, 2, 3…, selección por rango, arrastre y
  tirador de relleno.
- Pestañas de hojas en la parte inferior, con crear, renombrar (doble clic) y eliminar.
- Barra de estado con modos (`Listo`, `Editar`), suma/promedio/recuento de la selección y zoom.
- Copiar/cortar con borde discontinuo, pegar, deshacer/rehacer y menú contextual.

### Edición y comandos

| Comando | Cómo |
|---|---|
| Editar celda | Doble clic, `F2` o empezar a escribir |
| Confirmar / cancelar | `Enter` / `Esc` |
| Moverse | Flechas, `Tab`, `Enter`, `Inicio`, `Fin`, `RePág`, `AvPág` |
| Ir a una celda | `Ctrl+G`, escribe `B12` o `A1:C20` y pulsa `Enter` |
| Copiar / cortar / pegar | `Ctrl+C`, `Ctrl+X`, `Ctrl+V` |
| Deshacer / rehacer | `Ctrl+Z`, `Ctrl+Y` |
| Autosuma | `Alt+=` o botón Σ; con una selección, suma el rango seleccionado |
| Recalcular | `F9` |
| Buscar | `Ctrl+F` |
| Formato de celdas | `Ctrl+1` |
| Negrita / cursiva / subrayado | `Ctrl+B`, `Ctrl+I`, `Ctrl+U` |
| Combinar / separar celdas | Grupo **Alineación** o menú contextual |
| Insertar / eliminar filas o columnas | Grupo **Celdas** o menú contextual |
| Ordenar selección | Botones A-Z / Z-A |
| Rellenar abajo / derecha | `Ctrl+D`, `Ctrl+R` |
| Mostrar fórmulas | Pestaña **Vista** |
| Zoom | `Ctrl+rueda`, botones de la barra de estado o pestaña **Vista** |
| Cambiar de hoja | `Ctrl+RePág` / `Ctrl+AvPág` |
| Seleccionar columna / fila | `Ctrl+Espacio` / `Shift+Espacio` |
| Fecha / hora actuales | `Ctrl+;` / `Ctrl+Shift+;` |
| Rellenar la selección | `Ctrl+Enter` |
| Salto de línea en la celda | `Alt+Enter` |
| Seleccionar hasta A1 / última celda | `Ctrl+Shift+Inicio` / `Ctrl+Shift+Fin` |
| Alternar referencia absoluta | `F4` dentro del editor de fórmulas |
| Ir a una celda | `F5` o `Ctrl+G` |
| Activar/desactivar autofiltro | `Ctrl+Shift+L` |
| Insertar hipervínculo | `Ctrl+K` |
| Rehacer | `Ctrl+Y` o `Ctrl+Shift+Z` |
| Ocultar/mostrar columnas | `Ctrl+0` / `Ctrl+Shift+0` |
| Ocultar/mostrar filas | `Ctrl+9` / `Ctrl+Shift+9` |
| Mostrar/ocultar fórmulas | ``Ctrl+` `` |
| Copiar fórmula de arriba | `Ctrl+'` |
| Copiar valor de arriba | `Ctrl+Shift+"` |
| Pegado especial | `Ctrl+Alt+V` |
| Formato de celdas (Fuente) | `Ctrl+Shift+F` o `Ctrl+Shift+P` |
| Formatos rápidos | `Ctrl+Shift+1` a `6` |
| Moneda / porcentaje / fecha / hora / número / científico | `Ctrl+Shift+$`, `%`, `#`, `@`, `!`, `^` |
| Formato general | `Ctrl+Shift+~` |
| Bordes / sin bordes | `Ctrl+Shift+&` / `Ctrl+Shift+_` |
| Fuente más grande / más pequeña | `Ctrl+Shift+>` / `<` |
| Insertar gráfico | `F11` o `Alt+F1` |
| Nueva hoja | `Shift+F11` |
| Cerrar libro | `Ctrl+W` |
| Seleccionar toda la hoja usada | `Ctrl+Shift+Espacio` |
| Seleccionar región actual | `Ctrl+Shift+8` |
| Recalcular todo | `Ctrl+Alt+F9` |
| Exportar a PDF | `Ctrl+Alt+P` |
| Insertar fila / eliminar fila | `Ctrl+Shift++` / `Ctrl+Alt+-` |

`Ctrl+Shift+P` queda reservado para **Formato de celdas**, como en Excel. La exportación a PDF se movió a `Ctrl+Alt+P`.

**Autosuma** no vuelve a sumar las operaciones de bloques anteriores: si encuentra un subtotal
previo (`SUMA`, `SUM`, `SUBTOTAL`), lo incluye como saldo de partida y se detiene ahí. Si hay una
selección de varias celdas, inserta la suma del rango seleccionado justo debajo o a la derecha.

### Formato

- Negrita, cursiva, subrayado y tamaño de fuente.
- Alineación izquierda, centro y derecha.
- Colores de fuente y de relleno.
- Bordes completos, inferior o superior.
- Formatos de número, moneda, porcentaje, fecha, hora y texto, con 0–10 decimales.
- Formatos personalizados de Excel, incluidos literales como `#,##0.00 "kg"` y fecha con hora.
- **Formatos contables de Excel**: el botón `$` aplica contabilidad con el símbolo `$` (o `€`, `£`,
  `¥`, `S/`) a la izquierda, importe a la derecha, negativos entre paréntesis y decimales exactos,
  como en la hoja de cuentas de ejemplo.
- **Aumentar/disminuir decimales** reescribe también los formatos personalizados y contables, sin
  convertirlos a texto ni perder secciones de negativos/ceros.
- El diálogo **Formato de celdas** incluye la categoría **Personalizado** y ya no falla al abrir
  celdas con formatos creados por Excel.
- Diálogo **Formato de celdas** con vista previa y borrado de formato.
- Ancho de columnas ajustable; doble clic en el borde del encabezado para ajustar al contenido.

### Hojas y estructura

- Varias hojas por libro, con nombres únicos y referencias entre hojas (`Hoja2!A1`).
- Insertar/eliminar filas y columnas desplazando celdas, estilos, fórmulas, combinaciones,
  altos de fila, columnas ocultas e hipervínculos.
- Las fórmulas se ajustan al insertar o eliminar filas/columnas.
- Al cambiar el nombre de una hoja se actualizan las fórmulas que la referencian.

### Fórmulas

Referencias relativas y absolutas (`A1`, `$A$1`, `$A1`, `A$1`), rangos (`A1:B10`, `A:A`, `1:1`),
referencias a otras hojas (`Hoja2!A1`, `'Mi Hoja'!B2`), operadores `+ - * / ^ %`, concatenación `&`,
comparaciones `= <> < > <= >=`, paréntesis y cadenas entre comillas.

**Funciones implementadas** (se aceptan nombres en español y en inglés):

- **Matemáticas:** SUMA/SUM, PROMEDIO/AVERAGE, MIN, MAX, CONTAR/COUNT, CONTARA/COUNTA,
  CONTAR.BLANCO, MEDIANA, DESVEST/STDEV, DESVESTP, VAR, VARP, REDONDEAR/ROUND,
  REDONDEAR.MAS, REDONDEAR.MENOS, REDONDEAR.MULTIPLO, ENTERO/INT, TRUNCAR, ABS, RESIDUO/MOD,
  RAIZ/SQRT, POTENCIA/POWER, EXP, LN, LOG, LOG10, PI, ALEATORIO/RAND, ALEATORIO.ENTRE,
  SIGNO, MULTIPLO.SUPERIOR/CEILING, MULTIPLO.INFERIOR/FLOOR, SUMAPRODUCTO/SUMPRODUCT.
- **Lógica:** SI/IF, SI.CONJUNTO/IFS, Y/AND, O/OR, NO/NOT, SI.ERROR/IFERROR, SI.ND/IFNA,
  VERDADERO, FALSO, ESBLANCO, ESNUMERO, ESTEXTO, ESERROR, ES.PAR, ES.IMPAR, NOD/NA.
- **Texto:** CONCATENAR, CONCAT, LARGO, IZQUIERDA, DERECHA, EXTRAE, MAYUSC, MINUSC, ESPACIOS,
  NOMPROPIO, TEXTO, VALOR, REPETIR, SUSTITUIR, ENCONTRAR, HALLAR, IGUAL, CARACTER, CODIGO.
- **Fecha y hora:** HOY, AHORA, FECHA, AÑO, MES, DIA, HORA, MINUTO, SEGUNDO, DIASEM,
  FECHANUMERO, FECHA.MES, FIN.MES.
- **Búsqueda:** BUSCARV/VLOOKUP, BUSCARH/HLOOKUP, INDICE/INDEX, COINCIDIR/MATCH, ELEGIR/CHOOSE,
  FILA/ROW, COLUMNA/COLUMN, FILAS/ROWS, COLUMNAS/COLUMNS.
- **Condicionales:** SUMAR.SI, CONTAR.SI, PROMEDIO.SI.

Las funciones con rango aceptan referencias completas a columnas (`A:A`) sin recorrer un millón
de filas vacías: internamente se limita el cálculo a la zona usada.

> **Separadores:** usa preferentemente `;` entre argumentos (`=SI(A1>0;"Sí";"No")`). También se
> acepta `,` como separador, salvo cuando va pegado a dígitos (en ese caso se interpreta como
> coma decimal, igual que en Excel en español).

## Archivos

| Formato | Leer | Guardar | Notas |
|---|---|---|---|
| `.xlsx` | Sí | Sí | **Formato principal.** Ida y vuelta con conservación de partes avanzadas. |
| `.xls` (Excel 97-2003) | Sí | No | **Solo lectura BIFF8.** Se convierte a `.xlsx` al guardar. Lee celdas, fórmulas comunes, nombres definidos, fórmulas compartidas simples, estilos, combinaciones, anchos, altos, ocultos, paneles e hipervínculos. |
| `.crb` (nativo) | Sí | Sí | Conserva hojas, fórmulas, estilos, anchos, altos, ocultos, combinaciones, paneles, hipervínculos, `Date1904`, nombres definidos y gráficos. Conserva también imágenes en el formato nativo. No conserva tablas, formato condicional ni comentarios. |
| `.ods` | Sí | Sí | Importación/exportación básica: hojas, valores, fórmulas simples, fechas, horas y combinaciones. No conserva estilos avanzados, gráficos, tablas dinámicas ni macros. |
| `.csv` | Sí | Sí | Solo la hoja activa; pierde fórmulas, estilos y formato. Al importar detecta UTF-8 y Windows-1252; al exportar usa el separador regional y protege fórmulas/inyección. |

- Al guardar un `.xlsx` abierto se usa el archivo original como base y se parchean las partes
  necesarias.
- Si el archivo original cambió fuera de Mini Excel entre abrir y guardar (tamaño o fecha de
  modificación distintos), se regenera el paquete y las partes avanzadas pueden perderse.
- En `.xlsx` se convierten los nombres de función y los separadores al formato inglés de Excel.
- Al abrir `.xlsx` se convierten las fórmulas a la sintaxis interna y se recalculan.

## Límites y diferencias con Excel

Mini Excel es deliberadamente pequeño. Lo que **no** hace todavía:

- Editar tablas, formato condicional o comentarios desde la interfaz; se conservan al guardar.
- Macros/VBA, complementos, colaboración, nubes o actualización de vínculos externos.
- Abrir archivos cifrados con contraseña.
- Escritura `.xls`: los libros 97-2003 se abren en modo compatible y se guardan como `.xlsx`.
- Tablas dinámicas avanzadas: agrupaciones, campos calculados y estilos exactos de Excel.
- Algunos tipos de gráfico se aproximan con columnas, líneas, áreas o tortas.

Al insertar o eliminar filas/columnas se reajustan celdas, combinaciones, altos de fila,
columnas ocultas, hipervínculos, tablas y fórmulas. El formato condicional, las validaciones,
los comentarios y los nombres definidos pueden quedar desplazados respecto a los datos.

Las fórmulas que el motor no entiende se conservan en el archivo y Excel las recalcula; en
Mini Excel pueden mostrarse como error de sintaxis o de nombre. Las fórmulas de tabla estructurada
se traducen para el cálculo interno y se guardan con su texto original.

El evaluador limita las cadenas de dependencia a **512 niveles** y comprueba el espacio de pila
antes de cada recursión: un libro con dependencias más profundas muestra un error controlado en
lugar de cerrar la aplicación. Excel no tiene ese límite.

Límites de hoja: 1.048.576 filas × 16.384 columnas, 32.767 caracteres por celda. La cuadrícula
inicial muestra 256 columnas y crece al navegar o pegar datos.

## Arquitectura de cálculo

- **`CellStore` columnar por bloques:** almacena las celdas en columnas y bloques de 256 filas; las zonas vacías no asignan bloques ni entradas por celda.
- **API de celdas:** `ICellStore` es la API primaria por coordenadas (`Get/TryGet/Set/Remove`, `Entries`, rangos). `Sheet.Cells` expone solo `IReadOnlyCellStore`; `CellStore` es interno y el adaptador `IDictionary` también. La API pública no permite mutar el almacén: las escrituras pasan por los métodos de `Sheet`.
- **Un solo evaluador de fórmulas:** el AST se evalúa directamente (con el árbol ya analizado y cacheado por celda). Antes convivía con un programa RPN compilado que duplicaba la semántica; se retiró porque además resultaba algo más lento por instrucción y pila.
- **`DependencyGraph`:** registra precedentes por celda y por rango. Un cambio marca solo el subgrafo dependiente y se recalcula en orden topológico; las cadenas de 1.200 dependencias ya no chocan con el límite de 512.
- **`UndoManager`:** las ediciones de celdas guardan solo las celdas tocadas; las operaciones estructurales usan una instantánea completa como respaldo.
- El núcleo (`Model`, `CellStore`, `Calculation`, `FormulaEngine`, `Functions`) no depende de WinForms.
- **Cálculo por tandas:** por encima de 30.000 celdas, el grafo se construye por pasos y el cálculo se avanza en un `Timer` de UI con presupuesto acotado. La ventana responde entre tandas; no es un hilo de trabajo independiente y la preparación del grafo incremental puede tardar en libros muy grandes.
- **Undo estructural:** insertar/eliminar filas y columnas guarda el estado de celdas y metadatos de la hoja afectada (altos, anchos, combinaciones, tablas, validaciones y paneles) y las fórmulas de las demás hojas; no reemplaza la hoja ni clona el libro. Agregar/eliminar hojas conserva la instantánea completa.

## Rendimiento y tamaño

| Métrica | Valor |
|---|---|
| Ejecutable | 595.456 bytes (582 KB) |
| Arranque hasta ventana | 228–365 ms según caché; ~230–240 ms en caliente |
| Working set en reposo | ~32 MB |
| Dependencias de terceros | Ninguna |
| Motor de fórmulas | Pruebas: 1134 correctas |
| Compatibilidad de funciones básicas | Pruebas: 47 correctas |
| Funciones modernas | Pruebas: 33 correctas |
| Nombres y fórmulas .xls | Pruebas: 7 correctas |
| Avisos de compatibilidad | Pruebas: 4 correctas |
| Impresión y paginación | Pruebas: 5 correctas |
| Gráficos XLSX/CRB e imágenes | Pruebas: 7 correctas |
| Validación, autofiltro, funcionales y OOXML strict | Pruebas: 22 correctas |
| Buscar y reemplazar | Pruebas: 5 correctas |
| Cuadrícula, filtro, atajos y freeze | Pruebas: 51 correctas |
| Regresión de seguridad, clones y guardado | Pruebas: 32 correctas |
| **Total** | **1.355 comprobaciones** |

El ejecutable usa **WinForms sobre .NET Framework 4.8** (incluido en Windows 10/11), sin runtime
adicional, sin instalador y sin archivos que acompañen al `.exe`. La cuadrícula dibuja solo las
celdas visibles y el modelo guarda únicamente celdas con contenido o formato. El soporte `.xlsx`
es propio: `ZipArchive`, `XDocument` y un escritor OOXML pequeño, sin bibliotecas de terceros.

## Compilar y probar

Requisitos: Windows 10/11 y .NET Framework 4.8 (el compilador `csc.exe` viene con Windows).

El ZIP de descarga contiene el ejecutable y la documentación de uso, no el árbol fuente. Para compilar y ejecutar las pruebas hay que usar el repositorio de GitHub, donde están `build.ps1`, `src/`, `assets/` y `tests/`.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

El script:

1. Compila `dist\MiniExcel.exe` con icono y manifiesto DPI.
2. Compila y ejecuta las pruebas del motor (fórmulas, formatos, `.crb`, `.xlsx`, `.csv`).
3. Compila y ejecuta las pruebas de regresión de seguridad, fórmulas, `.xls`, `.crb` y
   guardado no destructivo.
4. Compila y ejecuta las pruebas de la cuadrícula (insertar/eliminar, ordenar, autosuma,
   copiar/pegar, rellenar, estilos y combinaciones).

El estado de la revisión de seguridad está documentado en
`AUDITORIA-ESTRICTA-2026-11-17.md`, la comparación funcional en
`COMPATIBILIDAD-FUNCIONES.md` y las pruebas con archivos reales en
`PRUEBAS-COMPATIBILIDAD.md`.

Las pruebas que quedan en el repositorio están en `tests\*.cs`. Los fixtures de
regresión están en `tests\bin` y `tests\corpus`; `build.ps1` los utiliza para las
pruebas de `.xls`, avisos, gráficos, impresión y regresión.

Para regenerar el icono:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\make-icon.ps1
```

## Estructura del proyecto

```
proyectos/hoja-calculo/
  src/
    Program.cs          Punto de entrada y registro de errores
    MainForm.cs         Ventana principal, comandos, archivos, deshacer
    Ribbon.cs           Cinta, pestañas, botones, paleta de colores
    SheetGrid.cs        Cuadrícula virtual, edición, selección, combinaciones
    SheetTabs.cs        Pestañas de hojas
    Model.cs            Libro, hoja, celdas, estilos, números, formatos, deshacer
    FormulaEngine.cs    Lexer, parser, AST, referencias, recálculo, nombres definidos
    Functions.cs        Funciones integradas y catálogo
    FileIO.cs           Formato nativo .crb y CSV
    XlsxIO.cs           Lectura, escritura y ida y vuelta .xlsx (OOXML)
    OdsIO.cs            Importación y exportación ODS básica
    Dialogs.cs          Buscar, formato de celdas, insertar función
    Theme.cs            Colores, iconos vectoriales y estilo
    SelfTest.cs         Pruebas del motor
  tests/                Arneses de prueba y generación de ejemplos
  assets/               Icono y manifiesto
  dist/                 Ejecutable y ejemplos
  capturas/             Capturas para la documentación
```

## Licencia

MIT. Consulta [LICENSE](LICENSE).

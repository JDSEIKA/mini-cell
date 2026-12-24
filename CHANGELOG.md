# Historial de cambios

## 1.2.121 — Prueba de caché de fuentes portable

- La prueba de caché de fuentes ahora omite su comprobación cuando no existe la fuente de Windows `segoeui.ttf`, en lugar de fallar en Linux/Mono.
- 1477 comprobaciones en Windows (1465 en Mono con la comprobación omitida como correcta).

## 1.2.120 — Limpieza documental y clave sin uso

- Eliminada la clave de catálogo no usada `Libro1 - Mini Cell` en los 20 idiomas (450 claves).
- Actualizado `AUDITORIA-ERRORES-OCULTOS.md` a 1.2.120, sin mezclar correcciones históricas con pendientes actuales.
- `COMPARATIVA-RENDIMIENTO.md` marcado como histórico de 1.2.36; `--bench-large` solo en compilaciones de depuración desde 1.2.39.
- Corregidos los datos obsoletos de `PENDIENTES.md` (1477 pruebas; estado de idiomas y RTL).
- 1477 comprobaciones.

## 1.2.119 — Claves sin espacios, estadísticas y PDF/A portable

- Eliminados los 8 espacios iniciales/finales de claves de catálogo; el código concatena el espacio donde corresponde.
- Nueva comprobación que falla si aparece una clave con espacios extremos.
- Barra de estado: Suma, Promedio y Recuento ahora salen del catálogo; “Recuento” traducido al árabe.
- Pruebas PDF/A portables: sin perfil ICC de Windows se espera ausencia de metadatos PDF/A en lugar de fallar.
- `.crb`: una sola pasada sobre las celdas para recoger comentarios al guardar.
- 1477 comprobaciones.

## 1.2.118 — Menú Archivo en RTL

- En árabe y persa el menú Archivo se abre bajo la pestaña Archivo, en el borde derecho, en lugar de la esquina izquierda.
- El posicionamiento usa el borde de la pestaña y `ToolStripDropDownDirection.BelowLeft` en RTL; LTR conserva `BelowRight`.
- 1475 comprobaciones.

## 1.2.117 — RTL: diálogo de idioma y paleta de color

- `LanguageDialog` aplica el espejo RTL.
- La paleta de color se refleja en RTL, conserva la selección por índice y localiza título, botones y textos.
- Añadidas las claves de paleta en los 20 idiomas (449 claves).
- Pruebas RTL de formulario, botón y etiqueta.
- 1475 comprobaciones.

## 1.2.116 — Espejo RTL para árabe y persa

- La interfaz se refleja horizontalmente cuando el idioma activo es árabe o persa.
- La cinta, pestañas, grupos, botones, barra de fórmulas, pestañas de hojas y menús contextuales se colocan de derecha a izquierda.
- Los diálogos estándar se reflejan al aplicar `Loc.Apply`; los controles absolutos se recolocan y los textos se alinean a la derecha.
- La cuadrícula y las fórmulas permanecen de izquierda a derecha para no cambiar coordenadas ni interpretación de datos.
- Pruebas de espejo de formulario, botón y etiqueta.
- 1475 comprobaciones.

## 1.2.115 — Revisión de los 20 idiomas

- Revisados todos los archivos de ayuda y fichas de funciones de los 20 idiomas: sin claves duplicadas, valores vacíos, controles ni marcadores rotos.
- `LoadWarningText` acepta conteos con separadores de miles (`1 000`, `1.000`) en los avisos de libro grande.
- Prueba de aviso grande en francés.
- 1472 comprobaciones.

## 1.2.114 — Ayuda: saltos de línea y lista de funciones

- Corregido el texto de ayuda importado de JSON: normaliza `\n` a saltos de línea de Windows.
- Restaurada la lista de funciones en `HelpDialog`; cada función vuelve a añadirse al `ListBox` y el filtro busca en nombre, firma, descripción y categoría.
- Pruebas de ayuda multilínea y de que el diálogo lista las funciones.
- 1471 comprobaciones.

## 1.2.113 — Auditoría de idiomas y preferencias

- `SaveLanguage` conserva el resto de campos de `settings.json`; solo actualiza `uiLanguage`.
- Variantes de chino: `zh`, `zh-CN`, `zh-SG` y `zh-Hans` usan chino simplificado; `zh-TW`, `zh-HK`, `zh-MO` y `zh-Hant` ya no se presentan como simplificado y caen a inglés.
- Pruebas automáticas nuevas: claves `Loc.T`/`Loc.F` del código presentes en catálogo, marcadores `{n}` por catálogo, ausencia de traducciones vacías, conservación de ajustes y variantes de chino.
- Verificación árabe del aviso de compatibilidad y de avisos dinámicos.
- 1469 comprobaciones.

## 1.2.112 — Fase 3: avisos de carga localizados

- Nuevo `LoadWarningText` que traduce en tiempo de presentación los avisos dinámicos de XLSX/XLS/ODS/CSV.
- El motor conserva los textos internos en español para validaciones y detección de duplicados; la interfaz los muestra en el idioma activo.
- Añadidos 24 mensajes de aviso a los 20 catálogos.
- Prueba de aviso de carga en francés.
- 1461 comprobaciones.

## 1.2.111 — Fase 3: fichas de funciones en los 20 idiomas

- Traducidas las descripciones de las 504 fichas únicas de funciones a los 19 idiomas no españoles.
- Traducidas las firmas de funciones conservando el nombre canónico de Excel y los separadores `;`.
- Categorías, descripciones y firmas se cargan desde `Languages/Help/<idioma>.json`.
- Pruebas de que las 20 lenguas cargan una ficha de función utilizable.
- Traducciones automáticas: requieren revisión por hablantes nativos.
- 1460 comprobaciones.

## 1.2.110 — Fase 3: categorías de funciones localizadas

- Traducidas las categorías de funciones en los 20 idiomas (Base de datos, Búsqueda, Complejos, Estadística, Fecha y hora, Financieras, Información, Ingeniería, Lógica, Matemáticas, Matrices, Matriz, Otras, Texto).
- El cuadro Insertar función usa FunctionHelp para mostrar categoría y descripción localizadas.
- HelpDialog normaliza y localiza las categorías.
- Catálogo principal: 422 claves.
- 1459 comprobaciones.

## 1.2.109 — Fase 3: ayuda completa en los 20 idiomas

- Traducidos atajos y guía del grabador al hindi (`Help/hi.json`).
- Cobertura completa: los 20 idiomas tienen `Languages/Help/<idioma>.json`.
- Pruebas de contenido de ayuda para hindi.
- 1458 comprobaciones.

## 1.2.108 — Fase 3: ayuda en árabe y persa

- Traducidos atajos y guía del grabador al árabe (`Help/ar.json`) y al persa (`Help/fa.json`).
- Sin espejo RTL, según el alcance de la fase.
- Pruebas de contenido de ayuda para ambos idiomas.
- 1457 comprobaciones.

## 1.2.107 — Fase 3: ayuda en ucraniano y bengalí

- Traducidos atajos y guía del grabador al ucraniano (`Help/uk.json`) y al bengalí (`Help/bn.json`).
- Pruebas de contenido de ayuda para ambos idiomas.
- 1455 comprobaciones.

## 1.2.106 — Fase 3: ayuda en turco y vietnamita

- Traducidos atajos y guía del grabador al turco (`Help/tr.json`) y al vietnamita (`Help/vi.json`).
- Pruebas de contenido de ayuda para ambos idiomas.
- 1453 comprobaciones.

## 1.2.105 — Fase 3: ayuda en coreano y ruso

- Traducidos atajos y guía del grabador al coreano (`Help/ko.json`) y al ruso (`Help/ru.json`).
- Pruebas de contenido de ayuda para ambos idiomas.
- 1451 comprobaciones.

## 1.2.104 — Fase 3: ayuda en chino y japonés

- Traducidos atajos y guía del grabador al chino simplificado (`Help/zh-CN.json`) y al japonés (`Help/ja.json`).
- Pruebas de contenido de ayuda para ambos idiomas.
- 1449 comprobaciones.

## 1.2.103 — Fase 3: ayuda en neerlandés y polaco

- Traducidos atajos y guía del grabador al neerlandés (`Help/nl.json`) y al polaco (`Help/pl.json`).
- Pruebas de contenido de ayuda para ambos idiomas.
- 1447 comprobaciones.

## 1.2.102 — Fase 3: ayuda en italiano e indonesio

- Traducidos atajos y guía del grabador al italiano (`Help/it.json`) y al indonesio (`Help/id.json`).
- Pruebas de contenido de ayuda para ambos idiomas.
- 1445 comprobaciones.

## 1.2.101 — Fase 3: ayuda en francés y alemán

- Traducidos atajos y guía del grabador al francés (`Help/fr.json`) y al alemán (`Help/de.json`).
- Pruebas de contenido de ayuda en francés y alemán.
- 1443 comprobaciones.

## 1.2.100 — Fase 3: ayuda en español y portugués

- Extraído el contenido español a `Languages/Help/es.json`.
- Traducidos atajos y guía del grabador al portugués en `Languages/Help/pt.json`.
- Prueba de contenido de ayuda en español, inglés y portugués.
- 1441 comprobaciones.

## 1.2.99 — Fase 3: fichas de funciones localizables

- `FunctionHelp` admite fichas por idioma en `Languages/Help/<idioma>.json` con la sección `functions`.
- Fallback a las fichas españolas cuando no hay override.
- Añadidas fichas inglesas de ejemplo para SUM, AVERAGE, COUNT, IF y VLOOKUP.
- Corregido `HelpContent` para leer archivos que también contienen la sección `functions`.
- 1440 comprobaciones.

## 1.2.98 — Fase 3: contenido de ayuda externalizado

- Nuevo `HelpContent` que carga `Languages/Help/<idioma>.json` con fallback a español para español y a inglés para otros idiomas.
- Ayuda de atajos y guía del grabador disponible en `Help/en.json`.
- `HelpDialog` usa el contenido localizado; el resto de idiomas cae a inglés hasta traducir su archivo.
- Help incluido en build/dist/MSIX.
- 1439 comprobaciones.

## 1.2.97 — auditoría de localization: datos de usuario protegidos

- Corregido `Loc.Apply`: ya no traduce automáticamente los elementos de listas desplegables que contienen datos del usuario.
- Ordenar por niveles y Tabla dinámica marcan sus combos de campos como `NoLocalize`; los encabezados de la hoja se muestran sin alterar.
- `PdfDialog` aplica `Loc.Apply`.
- Auditoría de CRB v8: apertura 100 % en memoria y 0 referencias a temporales de carga.
- 410 claves de catálogo.
- 1437 comprobaciones.

## 1.2.96 — Fase 2: PDF, Acerca de y avisos de compatibilidad

- `PdfDialog` ahora aplica `Loc.Apply`; el diálogo de exportación a PDF se traduce en los 20 idiomas.
- Diálogo “Acerca de Mini Cell” localizado: descripción, formatos, tamaño, atajos y botón.
- Marco del diálogo de avisos de compatibilidad localizado: título, introducción, detección y nota de objetos avanzados.
- Tamaño de ejecutable desconocido localizado.
- `SizeCheck` ahora aplica `Loc.Apply`.
- 410 claves de catálogo.
- 1437 comprobaciones.

## 1.2.95 — CRB v8: apertura en memoria sin temporales

- `XlsxIO.LoadFromBytes` carga el paquete XLSX interno directamente desde memoria.
- `.crb` v8 ya no crea `~minicell-crb-load-*.xlsx` al abrir; no depende de EFS ni de NTFS.
- Eliminados los ayudantes de temporal cifrado/plano de la apertura CRB.
- Prueba de regresión que verifica 0 temporales al guardar y al abrir.
- 1435 comprobaciones.

## 1.2.94 — Fase 2: menú contextual de hojas completo

- Traducida la entrada “Cambiar nombre...” del menú de hojas en los 20 idiomas.
- 396 claves de catálogo.
- 1432 comprobaciones.

## 1.2.93 — Fase 2: diálogo y vista previa de impresión localizados

- Traducidas en los 20 idiomas 22 cadenas de impresión: vista previa, zoom, preparación, opciones, papel, márgenes, ajuste, cuadrícula, encabezados y avisos.
- Pie de página y contador de páginas localizados.
- 395 claves de catálogo.
- 1431 comprobaciones.

## 1.2.92 — Fase 2: avisos de compatibilidad localizados

- Traducidos en los 20 idiomas el aviso de funciones no calculadas y la etiqueta de fórmula no reconocida.
- 373 claves de catálogo.
- 1429 comprobaciones.

## 1.2.91 — Fase 2: mensajes principales de la ventana localizados

- Traducidas en los 20 idiomas 22 cadenas de mensajes de MainForm: archivo no encontrado, errores de apertura/guardado, contraseña, fórmula, confirmaciones, hojas protegidas, PDF, impresión, gráficos y tablas dinámicas.
- 371 claves de catálogo.
- 1428 comprobaciones.

## 1.2.90 — Fase 2: interfaz del diálogo de ayuda localizada

- Traducidos en los 20 idiomas el título, las pestañas Atajos/Funciones/Grabador, Buscar, contador y “Otras”.
- El contenido extenso de ayuda y la descripción de funciones queda para la Fase 3.
- 344 claves de catálogo.
- 1426 comprobaciones.

## 1.2.89 — Fase 2: carga y comprobación de tamaño localizadas

- Traducidas en los 20 idiomas 4 cadenas de los diálogos de carga y comprobación de tamaño.
- Apertura del libro, lectura/cálculo, comprobación de tamaño y conteo en segundo plano.
- 339 claves de catálogo.
- 1424 comprobaciones.

## 1.2.88 — Fase 2: grabador de acciones localizado

- Traducidas en los 20 idiomas 19 cadenas del Grabador de acciones.
- Botones Grabar, Detener, Ejecutar, Borrar paso, Limpiar, Cargar, Guía y Cerrar.
- Estados de grabación, ejecución, guardado/carga y mensajes de error.
- 335 claves de catálogo.
- 1422 comprobaciones.

## 1.2.87 — Fase 2: diálogos de tabla dinámica localizados

- Traducidas en los 20 idiomas 22 cadenas de Tabla dinámica y Campo calculado.
- Campos de fila/columna/valor, agregación, agrupación, intervalos, notas y botones.
- 316 claves de catálogo.
- 1420 comprobaciones.

## 1.2.86 — Fase 2: diálogo de actualizaciones localizado

- Traducidas en los 20 idiomas 21 cadenas de Actualizaciones: título, enlace, intervalos, estados y errores.
- Mensajes de error de contacto con GitHub localizados.
- El enlace de descarga recalcula su zona activa tras traducirse.
- 294 claves de catálogo.
- 1418 comprobaciones.

## 1.2.85 — Fase 2: diálogo de exportación a PDF localizado

- Traducidas en los 20 idiomas 30 cadenas de Exportar a PDF.
- Hojas, selección, márgenes, ajuste, orientación, tamaño, encabezados, centrado, vista previa y botón Crear PDF.
- Textos de la vista previa dibujada y aviso de páginas adicionales localizados.
- 273 claves de catálogo.
- 1416 comprobaciones.

## 1.2.84 — Fase 2: diálogos de gráficos localizados

- Traducidas en los 20 idiomas 35 cadenas de Insertar gráfico y Series del gráfico.
- Tipos de gráfico, paletas, título, ejes, leyenda, etiquetas, referencias y botones.
- Series nuevas y “(sin nombre)” localizados.
- 243 claves de catálogo.
- 1414 comprobaciones.

## 1.2.83 — Fase 2: diálogos de datos localizados

- Traducidas en los 20 idiomas las 24 cadenas de Quitar duplicados, Texto en columnas, Ordenar por niveles y Formato condicional.
- `Loc.Apply` aplicado a los botones comunes y a los niveles añadidos dinámicamente.
- 208 claves de catálogo.
- 1412 comprobaciones.

## 1.2.82 — Fase 2: diálogos de edición localizados

- Traducidas en los 20 idiomas las 39 cadenas de Validación de datos, Recortar imagen, Autofiltro, Formato de celdas e Insertar función.
- `Loc.Apply` traduce también los elementos de listas desplegables.
- Etiqueta dinámica “Columna:” localizada.
- 184 claves de catálogo.
- 1410 comprobaciones.

## 1.2.81 — Fase 2: primeros diálogos localizados

- Nuevo `Loc.Apply` para traducir textos estáticos de formularios y controles.
- Buscar/Reemplazar localizado en los 20 idiomas: etiquetas, botones y mensajes de estado.
- Entrada de texto y confirmaciones usan `Loc.Apply`.
- Aplicado `Loc.Apply` a Validación, Recortar imagen, Autofiltro, Formato de celdas e Insertar función.
- 15 claves nuevas de Buscar/Reemplazar traducidas en los 20 idiomas.
- 1408 comprobaciones.

## 1.2.80 — traducción nativa de los 20 idiomas

- Los 20 catálogos tienen las 129 claves traducidas a su idioma; ya no quedan textos del menú, cinta, título u hojas en inglés como respaldo.
- Completadas las traducciones de zh-CN, hi, pt, bn, ru, ja, de, fr, ko, tr, vi, it, id, nl, pl, uk y fa.
- Pruebas de coreano, inglés y árabe en pestaña, cinta, menú y hoja.
- 1405 comprobaciones.

## 1.2.79 — cobertura de idioma en la interfaz

- Añadidas las claves que faltaban en el menú Archivo; antes caían a español.
- Árabe traducido en las 129 claves: pestañas, cinta, menú, título y hoja nueva.
- Título inicial y nombre de hoja nueva/localizada; “Libro1” y “Hoja1” ya no quedan en español al cambiar de idioma.
- Pruebas de inglés completo y árabe en pestaña, cinta y hoja.
- 1401 comprobaciones.

## 1.2.78 — catálogos de idioma completos

- Los 20 catálogos contienen las 116 claves; los idiomas distintos de español/inglés conservan su núcleo nativo y usan inglés como respaldo.
- Prueba de paridad de claves de los 20 catálogos.
- 1397 comprobaciones.

## 1.2.77 — idiomas: catálogos completos y release reproducible

- Catálogos de los 20 idiomas versionados en `Languages/`.
- Español e inglés con 116 claves; el resto usa el núcleo traducido y fallback inglés.
- Selector `Idioma...` en Archivo; pestañas y cinta localizadas.
- `settings.json` guarda `uiLanguage`.
- Catálogos incluidos en build, instalador y MSIX.
- 1396 comprobaciones.

## 1.2.76 — integración de idiomas

- 20 catálogos JSON en `Languages/`.
- `Loc` con español fuente, inglés completo y fallback por idioma.
- Selector “Idioma...” en el menú Archivo; se aplica al reiniciar.
- Persistencia en `%APPDATA%\MiniCell\settings.json`.
- Pestañas, menú Archivo, grupos/botones comunes y diálogo de idioma localizados.
- Catálogos incluidos en ZIP, instalador y MSIX.
- 1396 comprobaciones.

## 1.2.75

- Release reproducible: la prueba E2E del puente MCP queda versionada y el CI del tag vuelve a compilar.
- 1390 comprobaciones.

## 1.2.74 — cierre de hallazgos MCP y robustez

- MCP: el puente lee `tokenProtected` con DPAPI y conserva `token` como respaldo; prueba E2E real contra un servidor local.
- MCP: el plazo de 15 s se pausa mientras hay un diálogo de confirmación abierto.
- XLSX: las fórmulas con caracteres de control se sanean antes de escribir XML; un `.xls` dañado ya no impide guardar como `.xlsx`.
- `.crb`: el paquete interno se construye en memoria al guardar; al abrir, el temporal intenta EFS y se elimina siempre.
- 1390 comprobaciones.

## 1.2.73 — auditoría función por función

- Añadida prueba de aridad para las 457 funciones del catálogo (0 y 2 argumentos, sin excepciones).
- Corregida la matriz de comparación con LibreOffice: alineación de filas y separador decimal.
- Resultado de la matriz: 312 OK, 4 diferencias explicadas, 82 errores de argumentos de prueba, 52 funciones no soportadas por LibreOffice.
- 1390 comprobaciones.

## 1.2.72 — aviso de compatibilidad

- El aviso ya no describe Mini Cell como una hoja «básica» ni dice que las fórmulas son básicas.
- Aclara que solo se listan las funciones no soportadas y que los objetos avanzados no soportados pueden perderse; los gráficos e imágenes compatibles no se incluyen en esa advertencia.
- Título: «Avisos de compatibilidad».
- 1388 comprobaciones.

## 1.2.71 — corrección del error ContextMenuStrip

- Los menús contextuales ya no se desechan dentro de `Closed`: el dispose se aplaza al siguiente mensaje de la UI. Evita `ObjectDisposedException` al pulsar una opción del menú.
- 1388 comprobaciones.

## 1.2.70 — correctivos de auditoría

- `.crb`: sin pérdida silenciosa de formas/segmentadores; se rechaza con un mensaje claro y se sugiere `.xlsx`.
- `.crb`: lectura desde carpetas de solo lectura con temporal alternativo.
- 1388 comprobaciones.

## 1.2.69 — correctivos de auditoría

- `.crb` v8: paquete XLSX interno; conserva formatos condicionales, comentarios, validaciones avanzadas y estructuras compatibles con XLSX.
- MCP: token protegido con DPAPI, no en texto plano; fallback de compatibilidad para configuraciones antiguas.
- Firma: contraseña PFX importada temporalmente, nunca en la línea de comandos.
- Manifiesto Win32: identidad `MiniCell.app`.
- 1388 comprobaciones y compilación estricta sin avisos.

## 1.2.68 — auditoría de construcción

- MCP: conexión al control local con límite de 5 s/30 s; ya no puede quedar bloqueada indefinidamente.
- `.crb`: volcado durable antes del reemplazo.
- Compilación estricta `/warnaserror+`: 0 errores y 0 avisos.
- 1385 comprobaciones.

## 1.2.67 — auditoría de construcción

- `.crb`: volcado durable (`Flush(true)`) antes de reemplazar el archivo nativo.
- Revisión de compilación con `/warnaserror+`: 0 errores y 0 avisos.
- 1385 comprobaciones.

## 1.2.66

- Accesibilidad: descripción dinámica de celda/selección para lectores de pantalla.
- Cierre de la matriz P0/P1; 1385 comprobaciones.

## 1.2.65

- XLS: referencias 3D conservadas como `'Hoja1:Hoja3'!A1` en lugar de degradarse a una sola hoja.
- Prueba de referencia 3D (`ref3d`) y aviso de limitación de cálculo.
- 1385 comprobaciones.

## 1.2.64

- XLS: aviso explícito cuando el libro usa referencias 3D, en vez de conservarlas como si fueran de una sola hoja.
- 1384 comprobaciones.

## 1.2.63

- Fuzz de fórmulas XLS ampliado a 5.000 casos; sin excepciones.
- 1384 comprobaciones.

## 1.2.62

- XLS: límites en tokens de cadena, error, booleano, entero y número; un `.xls` corrupto ya no puede lanzar `IndexOutOfRangeException`.
- Prueba de fuzz de 800 fórmulas aleatorias.
- 1384 comprobaciones.

## 1.2.61

- Prueba de ida y vuelta para formato condicional de iconos; confirma el XML y la relectura.
- 1383 comprobaciones.

## 1.2.60

- XLSX: escritura de formato condicional de iconos, escalas de color y barras de datos; orden de hijos de hoja corregido en paquetes nuevos.
- 1381 comprobaciones.

## 1.2.59

- Prueba de round-trip del estilo de tabla dinámica (`PivotStyleMedium9`, rayas).
- 1381 comprobaciones.

## 1.2.58

- MCP: límite de 32 órdenes pendientes para no acumular trabajo si la UI está bloqueada.
- 1380 comprobaciones.

## 1.2.57

- Pivotes: `pivotTableStyleInfo` conserva nombre de estilo, encabezados y rayas del modelo.
- XLS: aridad de INFO y más funciones fijas.
- Documentación de compatibilidad actualizada.
- 1380 comprobaciones.

## 1.2.56

- XLS: más aridades fijas (DB, FREQUENCY, TRIMMEAN, HYPERLINK, PHONETIC) para recuperar fórmulas.
- PDF: StringFormat del previsualizador liberado.
- 1380 comprobaciones.

## 1.2.55

- XLS: si una fórmula compartida o normal no se puede reconstruir, se avisa al abrir en vez de perderla en silencio.
- 1380 comprobaciones.

## 1.2.54

- MCP: `control.json` queda con permisos solo para el usuario actual.
- Accesibilidad: nombres descriptivos para hoja, barra de fórmulas y cuadro de nombre.
- 1380 comprobaciones.

## 1.2.53

- Validación/editor: una edición inválida cancela la edición y cierra el bucle de foco en vez de repetir el aviso.
- 1380 comprobaciones.

## 1.2.52 — estabilización P0/P1 (cuarta tanda)

- ODS: condiciones de validación completas preservadas, no solo listas.
- XLS: `refErr3d`/`areaErr3d` ya no se interpretan como referencias válidas.
- Formato condicional: juegos de 4 y 5 iconos con escalas propias.
- Búsqueda: índice de claves cacheado por versión de hoja.
- 1380 comprobaciones.

## 1.2.51 — estabilización P0/P1 (tercera tanda)

- ODS: validaciones de lista con round-trip y contenido bajo combinaciones.
- XLSX: validaciones conservan tipo, operador y fórmula2.
- XLS: aridades de DATEDIF/LOOKUP/INDEX/DOLLAR y SHRFMLA protegido.
- Recuperación: generación de snapshot para no resucitar un estado anterior a Clear.
- MCP: exportación PDF con confirmación.
- GDI+: fuentes de la paleta liberadas.
- 1380 comprobaciones.

## 1.2.50 — estabilización P0/P1 (segunda tanda)

- Recuperación serializada con el guardado para evitar snapshots obsoletos.
- XLS: aridades corregidas de DATEDIF, LOOKUP, INDEX y DOLLAR.
- Impresión: imágenes y gráficos desplazados por los títulos repetidos.
- ODS: contenido bajo combinaciones y errores preservados.
- Undo: sin celdas fantasma ni redo fuera de límite.
- Cifrado con volcado durable y limpieza de temporales.
- Pivotes: sin truncamiento silencioso ni ceros revertidos.
- 1379 comprobaciones.

## 1.2.49 — estabilización P0/P1 (primera tanda)

- XLSX: dibujos e imágenes comparten una sola parte; no se duplican al guardar.
- XLSX: si cambia el archivo de origen, se escribe un paquete nuevo en lugar de bloquear el guardado para siempre.
- ODS: se conserva el contenido bajo celdas combinadas y los errores vuelven como errores.
- Undo: se eliminan celdas fantasma, se recorta el redo y se avisa cuando el historial se reinicia por tamaño.
- Cifrado: `Flush(true)` antes de reemplazar el archivo.
- Recuperación: limpieza de temporales descifrados con más de un día.
- Pivotes: no se truncan en silencio; los ceros legítimos ya no se revierten.
- Impresión: encabezados de columnas/filas alineados con títulos repetidos.
- Acciones: recalculan e invalidan la cuadrícula tras el replay.
- UI: Escape ya no borra el portapapeles; la barra de fórmulas no selecciona todo al enfocar.
- MCP: exportación PDF pide confirmación.
- 1379 comprobaciones.

## 1.2.48 — fórmulas modernas y compatibilidad

- `SUMPRODUCT` acepta matrices y operaciones booleanas.
- Fechas anteriores a 1900 corregidas en serial y `DATE`.
- `ROUND`/`ROUNDUP`/`ROUNDDOWN` con corrección decimal; `MROUND(0;n)`.
- `WRAPROWS` con orden por filas.
- `XLOOKUP` con coincidencia aproximada `-1`/`1`.
- `DATEDIF` MD sin excepción en meses cortos.
- `WEEKDAY` tipos 11–17.
- Constantes matriciales conservadas al exportar y al convertir separadores.
- Fórmulas compartidas diferidas en carga por streaming.
- 1378 comprobaciones.

## 1.2.47 — revisión integral y compatibilidad

- **Gráficos:** XML válido para pastel/anillo (sin ejes), eje secundario completo, dispersión con dos ejes de valores, categorías de texto y unidades automáticas.
- **Gráficos:** recorte al área, anillo con agujero, colores de leyenda coherentes, área negativa desde cero.
- **Tablas dinámicas:** caché numérica con ítems, nombres de campo según agregación, fechas 1900/1904 y orden cronológico.
- **Fórmulas:** SUMPRODUCT con matrices, fechas anteriores a 1900, WRAPROWS, XLOOKUP aproximado, ROUND decimal, MROUND(0), DATEDIF MD y matrices literales al exportar.
- **XLSX:** fórmulas compartidas diferidas, constantes matriciales, filas ocultas/altura al desocultar, anchos de columna estables y columnas ocultas sin ancho.
- **PDF:** páginas contadas una vez, área de impresión con prefijo de hoja, anchos de columna reales, imágenes nulas y xref de fuentes en orden.
- **Impresión:** títulos alineados y sin páginas en blanco por columnas ocultas.
- **UI:** Ctrl+S confirma la edición, Nuevo limpia el estado cifrado, Guardar como actualiza la ruta cifrada, borrar hoja ajusta el índice activo, desproteger es undoable y las acciones recalculan.
- **MCP:** timeout que no ejecuta la orden abandonada, `id` preservado, campos `required`, protección de hoja y rangos invertidos.
- **Datos:** rollback de DataTools solo si se apiló, CSV 4.000 columnas, .crb rechaza más de 4M celdas y ODS acepta su propio límite.
- **GDI+:** menús contextuales, región de impresión, pinceles y fuentes.
- 1377 comprobaciones.

## 1.2.46 — tablas y gráficos

- **Gráficos:** las barras y columnas usan el cero real como línea base; los valores negativos ya no salen del área.
- **Gráficos:** el diálogo guarda leyenda arriba, paleta, etiquetas, títulos de eje, líneas de división y eje secundario.
- **Tablas dinámicas:** agrupación de fechas corregida (sin +1 día y con soporte 1904); meses/trimestres se ordenan cronológicamente.
- **Tablas dinámicas:** se eliminó una recarga duplicada de caché que podía producir refrescos oscilantes.
- **Formato condicional:** percentil real sobre los valores del rango, no interpolación lineal.
- **Impresión/PDF:** las columnas de título ya tienen ancho; cursiva PDF sintética; subconjuntos TrueType con cotas.
- **Filas:** se conservan las propiedades de filas vacías al guardar.
- **GDI+:** se liberan pinceles y StringFormat del dibujo de gráficos.
- **AtomicIO:** `Flush(true)` antes del reemplazo.
- **ROMAN:** formas 1–4.
- **WEEKNUM:** calendario gregoriano y domingo correcto.
- 1371 comprobaciones.

## 1.2.45

- **Release:** `release.ps1` valida `TEMP` antes de preparar el ZIP; ya no puede resolver una ruta relativa si `TEMP` está vacío.
- 1367 comprobaciones.

## 1.2.44 — cierre de pendientes conscientes

- **Guardado durante una carga:** `Save` no espera al candado; devuelve un error claro en vez de congelar la UI.
- **MCP:** `ControlServer` usa `BeginInvoke` con espera máxima de 15 s y no borra el `control.json` de otra instancia.
- **Fórmulas:** `ConvertExcelSeparators` respeta nombres de hoja entre comillas simples y referencias estructuradas con comas.
- **XLS:** si se alcanza el millón de registros y quedan datos, se rechaza con un mensaje en vez de truncar.
- **Formato condicional:** máximo de 1.000 bloques por hoja.
- **Firma:** `signtool` usa `/tr` y `/td SHA256`.
- **CSV y ODS:** límites de lectura/escritura alineados.
- 1367 comprobaciones.

## 1.2.43 — segunda pasada de errores ocultos

- **ODS:** el lector acepta 192 MB por `content.xml`, alineado con el escritor de 1M–2M de celdas.
- **Cancelación:** `.xls` y `.crb` ya propagan `OperationCanceledException` en vez de convertirla en `FileFormatException`.
- **Estilos:** fuentes y formatos numéricos se limpian de caracteres XML inválidos antes de guardar.
- **Acciones:** los valores conservan su tipo (texto, número, booleano, error, fórmula) al reproducir; se avisa de pasos descartados y se rechazan atributos inválidos.
- **MCP:** los errores de `Invoke` desempaquetan `InnerException`.
- **Cifrado:** `EncryptionInfo` se limita a 4 MB antes de parsear.
- **CFB/OLE2:** el nombre del directorio se acota a 64 bytes.
- **Imágenes:** se liberan también las imágenes de `DeletedImages`.
- **CSV:** una carga con más filas que el máximo se rechaza en vez de truncarse.
- **Combinaciones:** máximo de 10.000 por hoja.
- **Firma:** `signtool` usa `/tr` y `/td SHA256`.
- 1367 comprobaciones.

## 1.2.42 — auditoría de errores ocultos

- **Cifrado:** cerrar un libro cifrado ya no borra `_plainTemp` antes de `ConfirmSave`; guardar vuelve a funcionar.
- **Cifrado:** al guardar con contraseña, la copia en claro se crea en `%LOCALAPPDATA%\MiniCell\Encrypted`, no junto al archivo de destino.
- **Carga:** el presupuesto de lectura solo se aplica durante una carga activa; `RefreshSourceInfo` y `EstimateCells` ya no fallan por el valor 0 del `[ThreadStatic]` en hilos nuevos.
- **XML:** un literal `_xHHHH_` se escapa como `_x005F_xHHHH_` y sobrevive al guardar/reabrir.
- **Fechas:** una fecha válida con año < 100 ya no aborta la apertura; se conserva como texto.
- **ODS:** se reconstruye el índice de combinaciones al cargar.
- **XLS:** los hipervínculos con área enorme se limitan a 10.000 celdas.
- **CSV:** exportar una hoja fuera de los límites ya no la trunca en silencio; se rechaza con un mensaje.
- **Imágenes:** se comprueba el tamaño del archivo antes de leerlo para insertar una imagen.
- **Celdas dispersas:** los bloques de `CellStore` bajan de 256 a 8 filas para reducir la amplificación de memoria.
- **Acciones:** límite de 50.000 celdas al cargar un sidecar.
- **Release:** `git tag` comprueba su código de salida; `release.ps1` firma el ejecutable antes de compilar el instalador.
- 1366 comprobaciones.

## 1.2.41

- **Aviso de libros grandes:** `EstimateCells` inicializa el presupuesto de lectura a `-1` antes de leer. El campo `[ThreadStatic]` vale 0 en el hilo de `SizeCheck`, lo que hacía que la estimación devolviera siempre `-1` y nunca apareciera el aviso de celdas.
- Prueba nueva: la estimación se ejecuta en un hilo distinto y devuelve el número real de celdas.
- 1364 comprobaciones.

## 1.2.40

- **Otros formatos:** cancelación cooperativa en `.ods`, `.xls`, `.csv` y `.crb`; cada uno comprueba la cancelación durante su carga.
- **Acciones:** el sidecar `.mxactions.xml` rechaza pasos con más de 50.000 celdas al cargar, igual que al grabar.
- **Instalador:** se eliminó `UninstallDelete Type: filesandordirs; Name: "{app}"`.
- **Instalador:** se eliminó `Setup.cs` y `build-setup.ps1`, que no se usaban.
- **Release:** el ejecutable se firma antes de crear el instalador y el ZIP; el instalador se firma antes de los hashes y del release.
- 1363 comprobaciones.

## 1.2.39

- **Aviso de tamaño:** la confirmación de libros de más de 1M de celdas explica el límite de 2M por hoja antes de abrirlos.
- **Límite XML documentado:** 256M caracteres XML para `.xlsx`.
- 1362 comprobaciones.

## 1.2.38

- **Cancelación en hojas con formato avanzado:** también se comprueba durante la carga DOM de hojas con hipervínculos, dibujos o tablas.
- Cierre del diálogo de carga mediante temporizador y arranque en `OnLoad`.
- 1362 comprobaciones.

## 1.2.37 — cargas concurrentes y cancelación

- **Cargas y guardados de `.xlsx` serializados:** un candado compartido impide mezclar `_imageCache`, presupuesto ZIP y contadores entre dos cargas; un guardado ya no reinicia el presupuesto de lectura.
- **Cancelación cooperativa:** la carga comprueba la cancelación durante el parseo; cancelar ya no deja el hilo trabajando hasta el final.
- **Diálogo de carga robusto:** inicia el hilo en `OnLoad` y se cierra con un temporizador de interfaz, sin depender de `Shown` ni `BeginInvoke`.
- **Límite XML alineado:** `MaxCharactersInDocument` se elevó a 256 M para que el límite real sea el de 2 M de celdas por hoja, no un error XML prematuro.
- **BenchLarge fuera del ejecutable de producción:** queda bajo `#if DEBUG` y con tope de 10 M de celdas.
- **Errores XML:** se restaura el mensaje "XML dañado dentro del .xlsx" para `XmlException`.
- 1362 comprobaciones.

## 1.2.36 — libros grandes

- **Carga más rápida y ligera:** `sharedStrings.xml` con `XmlReader`, `XlsxCell` como struct y setters de carga que no formatean números ni disparan undo por celda.
- **1M de celdas:** de 4,0 s a 2,4 s y de 218 MB a 129 MB gestionados; 2M de 8,5 s a 4,9 s y de 440 MB a 258 MB.
- **Interfaz:** la carga de cualquier libro se ejecuta en segundo plano con diálogo cancelable.
- **Undo:** no clona libros de más de 300.000 celdas; las escrituras MCP usan delta.
- **Auditoría de funciones:** matriz corregida; 457 funciones, 340 OK, 0 diferencias de valor, 84 errores compartidos por argumentos, 2 casos de arnés y 24 diferencias de LibreOffice.
- 1360 pruebas y todas las sondas verdes.

## 1.2.35

- **MCP:** el servidor ya no arranca automáticamente al reiniciar Mini Cell; sigue siendo opt-in por sesión. `--control` sigue disponible para pruebas.
- El diálogo de consentimiento y la documentación reflejan que el control dura solo la ventana actual.
- 1360 comprobaciones.

## 1.2.34

- **PDF MCP:** exportación sin sobrescritura real (`File.Move` con destino nuevo); se elimina la carrera entre `File.Exists` y `File.Replace`.
- Prueba de que un PDF existente no se modifica al exportar con `AllowOverwrite = false`.
- 1360 comprobaciones.

## 1.2.33

- **Contraseñas:** el verificador exige la longitud completa del hash y compara en tiempo constante; una contraseña vacía o un hash vacío se rechazan.
- **MCP:** `set_cell`/`set_formula` piden confirmación y registran deshacer; `open` pide confirmación, solo abre extensiones soportadas y rechaza rutas UNC; `export_pdf` rechaza UNC; límite de 16 conexiones, 2 MB de texto por lectura y respuesta serializada dentro del control de errores.
- **Documentación:** MCP.md actualizado a 11 herramientas; SEGURIDAD y diálogo de consentimiento avisan de abrir, exportar y persistencia del control.
- 1358 comprobaciones.

## 1.2.32

- **Instalador:** la migración ya no copia el ejecutable ni la configuración antiguos sobre los nuevos. Renombra `Programs\MiniExcel` a `MiniExcel.pre-migracion`; si no puede, no borra nada.
- **Release beta:** se publica con `--prerelease` y `--latest=false`; una beta ya no puede quedar como versión principal ni ser ofrecida por el actualizador.
- 1356 comprobaciones.

## 1.2.31

- **CFB/OLE2:** se aplica de verdad el filtro de flujos solicitados y el total declarado de 64 flujos / 192 MB.
- Las entradas no solicitadas no se copian a memoria; las cadenas compartidas dejan de multiplicar el trabajo.
- Pruebas de regresión con un CFB válido: 65 flujos, 49 flujos de 4 MB compartiendo sectores y filtro de flujo solicitado; 1356 comprobaciones.

## 1.2.30

- **CFB/OLE2:** límite agregado de 64 flujos, 192 MB y 4.096 entradas de directorio; las cadenas compartidas ya no se copian sin control.
- **Detección de cifrado:** solo extrae `EncryptionInfo` y `EncryptedPackage`.
- Pruebas de regresión para exceso de flujos y tamaño acumulado; 1355 comprobaciones.

## 1.2.29

- **CFB/OLE2:** detección de ciclos DIFAT/FAT, rechazo de sectores repetidos, límites de 160 MB por flujo, 16 MB de directorio y 8 millones de entradas FAT.
- **MCP:** máximo de 4 MB y 30 segundos por petición; una línea enorme o lenta cierra la conexión.
- Prueba de regresión de DIFAT cíclica; 1353 comprobaciones.

## 1.2.28

- **Cifrado:** se verifica el HMAC-SHA512 antes de descifrar; un paquete alterado se rechaza. El tamaño declarado se limita a 128 MB antes de reservar memoria.
- **`.crb` cifrado:** el temporal se guarda con el formato nativo `.crb`, no como XLSX; se puede reabrir con su contraseña.
- **Protección de estructura:** añadir, renombrar y eliminar hojas exige la contraseña.
- **Spin count:** limitado a 200.000 al cargar y verificar, para evitar bloqueos.
- **MCP:** lecturas limitadas a 50.000 celdas; `export_pdf` exige `.pdf` y no sobrescribe archivos.
- **SEGURIDAD.md:** límites y afirmaciones corregidos.
- 1352 comprobaciones.

## 1.2.27

- Reauditoría: detección de `.ods` limita a 120 MB y 10.000 entradas, igual que el lector ODS.
- `PENDIENTES.md` sincronizado con el estado real: MCP, migración, refactor y cifrado.
- 1352 comprobaciones.

## 1.2.26

- Reauditoría: lectura del manifiesto `.ods` limitada a 1 MB para evitar bombas ZIP al detectar contraseña.
- `SEGURIDAD.md` corregido: `.crb` sí admite contraseña; `.ods` no por decisión de alcance.
- Comentario explícito en el `catch` de referencias inválidas; cero `catch` vacíos.
- 1352 comprobaciones.

## 1.2.25

- Decisión de alcance: **`.ods` no admite contraseña**.
- Un `.ods` protegido muestra un aviso de **formato no soportado** y no intenta abrirlo.
- Prueba de detección de `.ods` cifrado; 1352 comprobaciones.

## 1.2.24

- `AUDITORIA-FUNCIONES.md` incluido en el repositorio y en el instalador.
- Sin cambios de código.

## 1.2.23

- Auditoría de la matriz cerrada y documentada en `AUDITORIA-FUNCIONES.md` (457 funciones, 312 coincidencias, 4 diferencias explicadas).
- Refactor previo: `MainForm.Mcp.cs`, `SheetGrid.Paint.cs` y `Functions.Lookup.cs`.
- 1350 comprobaciones.

## 1.2.22

- **Refactor:** `MainForm` pasa a clase parcial y el bloque MCP se mueve a `MainForm.Mcp.cs`.
- **Refactor:** el dibujo de `SheetGrid` se mueve a `SheetGrid.Paint.cs`.
- **Refactor:** `Builtins` pasa a clase parcial y `FnVLookup` se mueve a `Functions.Lookup.cs`.
- Sin cambios de comportamiento; 1350 comprobaciones.

## 1.2.21

- **MODE.SNGL** acepta varios argumentos, como Excel (antes solo un rango).
- Auditoría de funciones varias: CHOOSE, MODE.SNGL, NORM.S.INV, FISHER, TRIMMEAN, ERROR.TYPE, FORMULATEXT y HLOOKUP.
- 1348 comprobaciones, todas correctas.

## 1.2.20

- Auditoría de 22 funciones financieras, de fecha y texto contra Excel: IPMT, PPMT, ISPMT, DB, VDB, XIRR, XNPV, MIRR, DAYS360, YEARFRAC, WEEKNUM, FIND, SEARCH, REPLACE, EXACT, CHAR, CODE, UNICHAR, UNICODE, ADDRESS, OFFSET e INDIRECT.
- 1340 comprobaciones, todas correctas.

## 1.2.19

- **BESSELI corregida:** faltaba dividir por el factorial del orden; ahora coincide con Excel.
- Auditoría de 19 funciones de ingeniería y matrices: BESSELJ/I/K/Y, ERF, ERFC, IMABS, IMSUM, IMPRODUCT, IMLOG10, IMSQRT, IMPOWER, MDETERM, MMULT, BASE, DECIMAL, BIN2DEC y HEX2DEC.
- 1318 comprobaciones, todas correctas.

## 1.2.18

- Auditoría de 27 funciones estadísticas y matemáticas contra Excel: AVERAGE, MEDIAN, STDEV.S, VAR.S, PERCENTILE.INC, QUARTILE.INC, RANK.EQ, CORREL, SLOPE, INTERCEPT, FORECAST.LINEAR, SUMPRODUCT, SUMIFS, COUNTIFS, AVERAGEIFS, MAXIFS, MINIFS, ROUND, MROUND, CEILING, FLOOR, GCD, LCM, FACT, COMBIN, PERMUT y SUMSQ.
- 1299 comprobaciones, todas correctas.

## 1.2.17

- Auditoría de 14 funciones de texto, fecha y búsqueda contra Excel: TEXTJOIN, CONCAT, DATEVALUE, EDATE, EOMONTH, NETWORKDAYS, WORKDAY, INDEX, MATCH, VLOOKUP, SUBSTITUTE, MID, PROPER y TRIM.
- 1272 comprobaciones, todas correctas.

## 1.2.16

- Auditoría de 13 funciones financieras contra Excel: PMT, FV, PV, NPV, IRR, SLN, SYD, DDB, RATE, EFFECT, NOMINAL, CUMIPMT y CUMPRINC.
- 1258 comprobaciones, todas correctas.

## 1.2.15

- **Refactor:** `FormulaExport` sale de `XlsxIO` a `XlsxIO.FormulaExport.cs`. Sin cambios de comportamiento.
- 1245 comprobaciones.

## 1.2.14

- **Refactor de `XlsxIO`:** los metadatos de matrices dinámicas se movieron a `XlsxIO.Metadata.cs` mediante clase parcial. Sin cambios de comportamiento.
- `XlsxIO` queda algo más pequeño; cifrado, imágenes y metadatos ya están en archivos separados.

## 1.2.13

- **Detección de `.ods` cifrados:** Mini Cell avisa claramente de que ese formato cifrado aún no se puede abrir, en vez de fallar con un error de formato.
- No cambia la compatibilidad: `.xlsx` y `.crb` siguen admitiendo contraseña.

## 1.2.12

- **Cero `catch` vacíos:** los 66 bloques que descartaban la excepción ahora registran el fallo en el log con `Diagnostics.NoteOnce`.
- Sin cambios funcionales visibles.

## 1.2.11

- **Protección de estructura para `.xlsx`:** hash moderno SHA-512 con sal y 100.000 iteraciones, formato que Excel acepta. Verificado abriendo y desprotegiendo el archivo en Excel.
- Menú **Archivo → Proteger estructura…** y **Quitar protección de estructura…**.
- 1245 comprobaciones.

## 1.2.10

- Los fallos al limpiar temporales, preferencias de actualización, recuperación y sidecar se registran en el log en vez de perderse.
- Sin cambios de comportamiento visibles.

## 1.2.9

- **MCP:** nueva herramienta `minicell_get_format` para consultar negrita, cursiva, fuente, colores y formato numérico de una celda.
- Los errores al guardar el sidecar de acciones y al copiar la configuración MCP ya se registran en el log en vez de perderse.

## 1.2.8

- **MCP:** nueva herramienta `minicell_new` para crear un libro.
- Pruebas de `SEQUENCE`, `TEXTSPLIT` y `VSTACK`; 1243 comprobaciones.

## 1.2.7

- Avisos de carga con nombre de hoja: referencia de celda inválida, estilo inexistente, dimensión declarada gigante y celdas duplicadas.
- Los mensajes de número o tipo inválido ahora indican la hoja y la celda.

## 1.2.6

- **TBILLEQ** corregido para vencimientos de más de 182 días: usa la fórmula cuadrática y año base 366 cuando el intervalo incluye el 29 de febrero. Coincide con Excel (`0,11013984535999` para 2020-01-01 → 2021-01-01).
- **TBILLPRICE** acepta vencimientos de hasta 366 días y coincide con Excel (`89,8333333333333`).
- Pruebas contra valores reales de Excel; 1237 comprobaciones.

## 1.2.5

- **Contraseña para `.crb`:** el formato nativo se puede cifrar con el mismo contenedor Agile; se abre desde Mini Cell pidiendo la contraseña.
- **MCP:** nuevas herramientas `minicell_open` y `minicell_export_pdf`.
- Detección de cifrado corregida para no confundir un `.xls` normal con un contenedor cifrado.
- Pruebas de ida y vuelta de `.crb` cifrado; 1234 comprobaciones.

## 1.2.4

- **Guardar imágenes en paquetes nuevos:** `SaveNew` escribe `xl/media`, `xl/drawings`, relaciones y tipos de contenido. Verificado abriendo el archivo en Excel: 1 imagen.
- Pruebas de `SORT`, `UNIQUE` y `XLOOKUP` (1232 comprobaciones).
- Compilación sin avisos.

## 1.2.3

- Eliminados los avisos del compilador de variables sin usar.
- Pruebas nuevas de matrices dinámicas `SORT`, `UNIQUE` y `XLOOKUP`; 1232 comprobaciones.
- Confirmado que `XLOOKUP(2; A1:A3; E1:E3)` devuelve la fila correcta.

## 1.2.2

- **MCP:** la escritura de `control.json` reintenta, limpia temporales y ya no muestra el diálogo de excepción no controlada si `%APPDATA%\MiniCell` está bloqueado; el error se informa y el control queda desactivado.
- **Instalador:** migra `Programs\MiniExcel` a `Programs\Mini Cell` y elimina la clave antigua de desinstalación.
- **Desinstalador:** valida el límite de carpeta y no permite borrar `Programs` ni `ProgramsBackup`.
- **MSIX:** contraseña del PFX por ejecución y limpieza garantizada en `finally`.
- **Documentación:** README actualizado a 1.2.2, límites de SEGURIDAD.md alineados con el código, nuevo PENDIENTES.md.

## 1.2.1

- **Control MCP desde la interfaz:** Archivo → Control MCP… activa o desactiva el servidor, guarda la preferencia y copia la configuración del cliente al portapapeles.
- Si el control está activado, se inicia automáticamente al abrir Mini Cell.

## 1.2.0

- **Guardar con contraseña compatible con Excel:** cifrado ECMA-376 Agile, AES-256-CBC y SHA-512 con 100.000 iteraciones, dentro de un contenedor OLE2 con `EncryptionInfo` y `EncryptedPackage`.
- **Abrir libros cifrados:** Mini Cell pide la contraseña, descifra a una copia temporal y vuelve a cifrar al guardar. Verificado con Excel: abre el archivo generado pidiendo la contraseña y con un archivo cifrado por Excel.
- Menú **Archivo → Guardar con contraseña…**.
- Pruebas: ida y vuelta, rechazo de contraseña incorrecta; 1227 comprobaciones.

## 1.1.1

- **CI:** los fixtures `text-types.xlsx` y `numbers.xls` estaban en `tests/bin` (ignorado) y no llegaban a GitHub; ahora viven en `tests/corpus` y se versionan. La acción «Compilar y probar» vuelve a pasar.
- Documentación del servidor MCP incluida en el repositorio (`MCP.md`).

## 1.1.0

- **Servidor MCP local opt-in:** `MiniCell.exe --control` expone la instancia en 127.0.0.1 con token; `MiniCell.exe --mcp` actúa como servidor MCP por stdio para clientes de IA.
- Herramientas: estado, hojas, leer rango, escribir celda, escribir fórmula, recalcular y guardar con confirmación.
- Documentación en `MCP.md`.
- El guardado con contraseña queda para la siguiente entrega.

## 1.0.9

- **La celda dueña de una matriz dinámica ya muestra su primer valor.** El motor calculaba bien FILTER, pero la cuadrícula no pintaba valores de tipo matriz y B1 aparecía vacío aunque B2 sí mostraba el derrame.
- Con el libro guardado por Excel: `B1=2`, `B2=9`.

## 1.0.8

- **Abrir FILTER guardado por Excel:** Excel escribe `_xlfn._xlws.FILTER`; el lector ahora quita los prefijos `_xlfn.` y `_xlws.` repetidos. Antes la función quedaba como desconocida y B1 salía vacío.
- Verificado con un libro real guardado por Excel: `B1=2`, `B2=9` tras cambiar E3 a 9.
- Repositorio: `dist` conserva solo la versión actual (sin instaladores ni zips antiguos); se eliminan también los restos del nombre MiniExcel.
- 1223 comprobaciones automáticas.

## 1.0.7

- **Abrir matrices dinámicas guardadas por Excel:** al cargar una fórmula `t="array"` se vacían las celdas hijas que Excel dejó como valores; así Mini Cell vuelve a derramar y no muestra `#¡DESBORDAMIENTO!`.
- Verificado con un libro guardado por Excel: `B1=2`, `B2=9` tras recalcular.

## 1.0.6

- **FILTER y matrices dinámicas compatibles con Excel 365:** la fórmula se guarda con `cm="1"`, `t="array" ref="B1:B2"` y el paquete incluye `xl/metadata.xml` (XLDAPR) con su relación y tipo de contenido. Excel ya no añade `@` ni devuelve solo el primer valor; derrama y recalcula al editar.
- Prueba verificada en Excel 365: `B1=2`, `B2=9` tras cambiar `E3` a 9 y volver a abrir, sin reparación.
- 1221 comprobaciones automáticas.

## 1.0.5

- `AVEDEV`, `DEVSQ`, `GEOMEAN` y `HARMEAN` aceptan números repetidos (`=GEOMEAN(1;4)`).
- `HEX2OCT` y `OCT2HEX` aplican el ancho mínimo del segundo argumento (`=HEX2OCT("2";2)` → `02`).
- Las funciones modernas se guardan con prefijo `_xlfn.` (FILTER, SORT, UNIQUE, XLOOKUP…), se leen de vuelta y no se escriben las celdas hijas del derrame: evita la advertencia de recuperación de Excel.
- `IMLOG10` usa `Math.Log10` para reales positivos, con precisión completa.
- Pruebas nuevas: 1218 comprobaciones.

## 1.0.4

- **`.xls` dañado:** los desbordamientos internos se convierten en "archivo dañado" en español.
- **Caracteres de control:** XLSX los guarda como `_xHHHH_` y los recupera al leer; ODS los sustituye en vez de lanzar `ArgumentException`.
- **Impresión sin impresoras:** mensaje claro en vez de "error inesperado".
- **PDF/A:** solo se declara si existe el perfil ICC sRGB; si falta, el PDF sale como PDF normal.
- **Actualizaciones:** desactivadas hasta que el usuario las active; intervalo acotado 0–365; "Buscar ahora" en segundo plano.
- **Rangos:** `=A1:A2` y los rangos devueltos por `INDEX` se derraman; `SUM(A:A)` y `SUM(1:1)` funcionan.
- **Validación:** se rechaza un `.xlsx` sin `[Content_Types].xml`.
- **Repositorio:** acciones de GitHub fijadas por SHA, artefacto `MiniCell.exe`, sin `pivot-log.txt`, y clases `MoreN` renombradas por dominio (InformationLookupFunctions, MatrixAndStatFunctions, EngineeringConversions…).

## 1.0.3

- Arnés de auditoría corregido: filas espaciadas para matrices dinámicas, datos en columnas libres, argumentos por función (fechas, probabilidades, binarios, finanzas) y comparación de fechas.
- Informe actualizado: 313 coincidencias, 87 errores en ambos, 47 funciones que LibreOffice no soporta y 2 diferencias pendientes (`ROW` del arnés y `TBILLEQ`).

## 1.0.2

- **Renombrado a Mini Cell** en la aplicación, el ejecutable, el instalador, la documentación y el repositorio (`mini-cell`).
- **Auditoría de las 457 funciones** con comparación automática contra LibreOffice: 312 coinciden, 106 con error en ambos, 28 no existen en LibreOffice y 1 diferencia de formato. Informe en `FUNCIONES-AUDITORIA.md`.
- Arnés independiente `tests/FunctionMatrix.cs` para repetir la comparación.


## 1.0.1

- Instalador completo para todos los usuarios (Program Files, administrador), con licencia, privacidad, README y DPI.
- Imágenes: se liberan al cerrar el libro y la caché ya no comparte bitmaps liberados.
- `.crb`: presupuesto agregado de 40 MP y 8 MP por imagen.
- `.ods`: archivo máximo 120 MB, total 384 MB, ratio de compresión y XML de 16 MB.
- Glob de criterios sin retroceso exponencial.
- `RAND`/`RANDBETWEEN`/`RANDARRAY` con bloqueo de hilo.
- TrueType con límite de 64 MB y lecturas fuera de rango seguras.
- PDF: temporal de salida eliminado en `finally`.
- Exportar PDF confirma la edición y aborta el cálculo; borrar hoja también aborta el cálculo.
- Sidecar de acciones: máximo 4 MB, XML sin DTD, validación de tipos y coordenadas.


## 1.0.0

Primera versión estable.

- Apertura y guardado de `.xlsx`, `.xlsm` (conservando macros), `.xls`, `.ods`, `.csv` y `.crb`.
- Fórmulas, tablas dinámicas, gráficos, imágenes, impresión y exportación a PDF/A-3b validada con veraPDF.
- Grabador de acciones con filtros, combinaciones, rangos relativos, deshacer agrupado y guía en la ayuda.
- 457 funciones con ayuda integrada y comparativa frente a Excel.
- Instalador por usuario sin administrador, con versión, licencia y desinstalación.

### Correcciones de la auditoría 1.0

- Segundo guardado tras un reemplazo atómico.
- Carga tolerante del sidecar de acciones y escritura atómica.
- Pegado que no cabe en la hoja ya no borra el origen.
- Guardar un paquete nuevo con imágenes se rechaza con aviso en vez de perderlas.
- `Workbook.Clone` conserva el estado de macros.
- Límites de imagen 8 MP / 100 por hoja / 40 MP por libro.
- Validación de la URL de actualización y `SHA256SUMS.txt`.
- DPI PerMonitorV2, licencia en la instalación y metadatos del instalador.
- Poda de recuperaciones antiguas y desinstalación sin `cmd`.
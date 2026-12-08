# Pendientes y ruta a la versión 1.0

Estado: **1.0.1** · 63 archivos, 46.287 líneas · 1.196 comprobaciones propias + probes (motor, impresión, gráficos, paridad).

## Estado de los 11 ciclos (1.0.0)

| # | Ciclo | Estado |
|---|---|---|
| 1 | Pérdida de datos I: ruta final, `MarkSaved`, `Clone` con macros | ✅ |
| 2 | Pérdida de datos II: sidecar atómico/tolerante, pegado validado, imágenes rechazadas en paquete nuevo | ✅ |
| 3 | Pruebas de regresión (guardado doble, clone, imágenes, límites, URL) | ✅ 1.203 comprobaciones |
| 4 | Empaquetado: un instalador, versión 1.0.0.0, LICENSE, ARP, desinstalación sin `cmd`, poda de recuperación | ✅ |
| 5 | Firma Authenticode + SHA256SUMS | ⚠️ Pipeline y hashes listos; **falta comprar/usar certificado** (`MCEX_SIGN_CERT`) |
| 6 | Privacidad, rutas de datos, log con contexto | ✅ PRIVACIDAD.md, log con versión/SO |
| 7 | DPI PerMonitorV2 y accesibilidad mínima | ✅ app.config incluido en zip e instalador; `AccessibleName` en la hoja |
| 8 | Actualización: URL validada, arranque asíncrono | ✅ (host github.com, solo http/https) |
| 9 | Formatos: `.crb` v7 congelado y documentado | ✅ versión expuesta y prueba; asociaciones opt-in pendientes |
| 10 | Marca y docs 1.0: versión 1.0.0, CHANGELOG, About sin Beta | ✅ |
| 11 | RC con beta cerrada de 20–30 usuarios | ⏳ Depende de usuarios reales; no ejecutable desde el repositorio |

**1.0.1:** se corrigieron los hallazgos restantes de recursos (imágenes, CRB, ODS, glob, Random, TrueType, PDF, sidecar) y se restauró el instalador completo con administrador. Bloqueantes externos restantes: certificado de firma y beta cerrada con usuarios.

## Grabador de acciones

| Versión | Estado |
|---|---|
| v1 (valores, formato, orden, relleno, tamaños) | ✅ publicado |
| v2 (filtros, combinar/separar, rangos relativos) | ✅ publicado |
| v3 (deshacer agrupado + guía en Ayuda) | ✅ **completado en 0.0.188** |

Pendiente para un v4:

- Insertar/eliminar filas y columnas (la lógica vive en `SheetGrid`).
- Grabar gráficos e imágenes.
- Filtros multicriterio (hoy se guarda el resultado: filas ocultas + referencia).
- Formato no uniforme dentro del rango (hoy se guarda un estilo único).

## Auditoría completa (3 revisiones + análisis local)

Sin hallazgos de ejecución remota demostrada. Los problemas graves son de **pérdida de datos**, **empaquetado** y **confianza del usuario**.

### Crítico — pérdida de datos

1. **El segundo guardado falla** (`XlsxIO.cs:2595`, `MainForm.cs:720-723`, `AtomicIO.cs:33-48`): `RefreshSourceInfo` se hace con la ruta temporal; tras el reemplazo atómico, `XlsxSource.Path` apunta a un archivo borrado y el siguiente guardado lanza "el archivo original cambió". Reproducido.
2. **Sidecar corrupto desincroniza la UI** (`MainForm.cs:643-651`, `Actions.cs:404-412`): se asigna el libro nuevo antes de cargar `.mxactions.xml`; si falla, la ventana sigue mostrando el libro anterior y Guardar escribe el nuevo. Además el sidecar se escribe sin atomicidad.
3. **Pegar cerca del borde borra el origen y pierde celdas** (`SheetGrid.cs:2172-2200`): el destino se valida celda a celda después de limpiar el origen.
4. **`SaveNew` no escribe imágenes** (`XlsxIO.cs:4069-4099`, `:4393-4439`): un libro nuevo o guardado como `.xlsx` desde `.crb/.ods/.csv` pierde las imágenes sin aviso.
5. **`RefreshSourceInfo` degrada a `SaveNew` en silencio** (`XlsxIO.cs:3863-3868`): si falla, el siguiente guardado reconstruye el paquete y descarta contenido no soportado.
6. **`MarkSaved` antes del reemplazo atómico** (`XlsxIO.cs:3167-3168`): si el reemplazo falla, el modelo queda como guardado y los índices de estilo apuntan a un `styles.xml` inexistente.

### Alto — seguridad y recursos

7. **URL de actualización sin validar** (`UpdateService.cs:306-310`): `Process.Start` con la URL del JSON de GitHub, sin esquema/host permitido; un `file:///`, UNC o handler registrado se abriría con un clic.
8. **Caché de imágenes sin liberar y bitmap compartido** (`XlsxIO.cs:96-97`, `:2139-2160`): se sustituye el diccionario sin disponer las imágenes; un fallo de anclaje hace `Dispose` de un bitmap que sigue en caché; `SheetImage.Image` nunca se libera al cerrar el libro.
9. **`.crb` y `.ods` sin presupuesto real de memoria**: `.crb` no limita píxeles totales y decodifica dos veces (`FileIO.cs:465-496`); ODS confía en tamaños del ZIP y admite 512 MB con DOM de 64 M caracteres (`OdsIO.cs:24-51,115-119`).
10. **Sidecar XML sin límites** (`Actions.cs:412-424`): `XDocument.Load` sin `SafeXml`, sin tamaño máximo y `Enum.Parse`/casts sin validar; un archivo grande provoca OOM y un kind inválido aborta la apertura.
11. **Guardado de acciones con `catch` vacío** (`MainForm.cs:727`): pérdida silenciosa del sidecar.
12. **PDF descarta imágenes/gráficos en silencio** (`PdfExport.cs:316-343`): contadores `LastSkippedGraphics` no se muestran.
13. **Imágenes insertadas sin validar cabecera** (`DataTools.cs:473-493`): `ReadAllBytes` hasta 40 MB y doble decodificación.
14. **TrueType sin límites** (`TrueType.cs:29-101`): offset corrupto lanza `IndexOutOfRange` al exportar PDF.
15. **`WildMatch` con retroceso exponencial** (`Db.cs:196-220`): patrón `*a*a*a…*b` puede colgar el cálculo.
16. **`Random` compartido sin sincronización** (`Functions.cs:12`, `Dynamic.cs:10`): resultados incorrectos con recálculo en segundo plano.
17. **`UpdateSettings` sin acotar** (`UpdateService.cs:116-131`): `intervalDays` enorme lanza `OverflowException` en el arranque.

### Alto — empaquetado y 1.0

18. **Instalador sin versión**: `MiniExcel-Setup-0.0.188.exe` declara `FileVersion 0.0.0.0` y sin Company/Description; el ARP mostrará 0.0.0.0.
19. **La instalación no incluye LICENSE** (MIT) ni avisos de terceros: solo `MiniExcel.exe` y `Uninstall.exe`.
20. **Dos scripts de instalador** (`release.ps1` usa `build-setup.ps1`; `installer/build-installer.ps1` sigue con Inno y el `.iss` va por 0.0.173): riesgo de generar artefactos distintos con el mismo nombre.
21. **Binarios sin firma Authenticode** (app y setup `NotSigned`): SmartScreen "Editor desconocido"; sin SHA-256 publicado.
22. **Snapshots de recuperación sin poda** (`Recovery.cs:66-78`): crecen indefinidamente en `%APPDATA%`; el desinstalador no ofrece borrarlos.
23. **Desinstalador con `cmd /c rmdir`** y el `/DIR=` del usuario (`Setup.cs:91-93`): inyección de comandos local si se pasa una ruta con metacaracteres.
24. **Sin `app.config` PerMonitorV2**: el manifiesto lo declara, pero WinForms 4.8 no reescala; la app se ve borrosa al mover entre monitores.
25. **Actualización bloquea la UI** hasta 10-20 s (`UpdateService.cs:282`) y usa regex sobre JSON.

### Medio — correctitud y pruebas

26. **Pruebas que se omiten contando como éxito** (`SelfTest.cs:2579-2583` y otros): sin `msyh.ttc` se saltan 10 aserciones; fixtures ausentes hacen `return` sin `Check`.
27. **Sin pruebas de guardado/recuperación/portapapeles**: eso ocultó el fallo crítico nº 1.
28. **Límites que truncan sin aviso**: CSV recorta a 200.000×1.000 (`FileIO.cs:523-526`); ODS, XLS y comentarios/gráficos XLSX también recortan.
29. **Límite de 32.767 caracteres solo en la UI**: pegar/importar/reproducir pueden escribir celdas fuera del límite de Excel.
30. **`DeleteSheet` no aborta el cálculo** y no invalida versión (`MainForm.cs:1922-1943`).
31. **`ExportPdf` no confirma edición ni recalcula** (`MainForm.cs:2080-2110`): exporta valores obsoletos.
32. **`_recoveryBusy`/`_closing` sin sincronización** (`MainForm.cs:523-549`).
33. **`EvaluateOne` convierte cualquier excepción en `#¡VALOR!`** (`FormulaEngine.cs:1881-1884`): oculta bugs del motor.
34. **Deshacer miente**: con >2M celdas borra el historial sin aviso; tras borrar una hoja, "Deshacer" no hace nada (`Undo.cs:226-232,304-313`).
35. **`Workbook.Clone` no copia `HasMacros`**: tras deshacer, guardar como `.xlsx` puede perder el aviso de macros.

### Bajo — mantenibilidad y soporte

36. **XlsxIO tiene 5.177 líneas y estado estático mutable** (`_imageCache`, `_imagePixelsUsed`, `_skippedCells`): dos cargas simultáneas comparten contadores.
37. **Tests duplicados** en la lista (`TestAuditFixes` dos veces) y `Run(filter)` devuelve 0 si no ejecutó nada.
38. **Diagnósticos solo en memoria**: no hay forma de verlos en la app.
39. **Documentación desfasada**: `SEGURIDAD.md` en 0.0.140 con límites antiguos; README con changelog al frente; 7 auditorías históricas en la raíz.
40. **Código muerto/duplicado**: `AddAlias("KURT")` repetido, `NORM.DIST` duplicado, 2 variables sin uso, `More3..More10` por número.

## Qué falta para lanzar 1.0

### Bloqueantes

1. Corregir los **6 fallos críticos de pérdida de datos** y añadir pruebas de regresión (guardar dos veces, sidecar corrupto, pegar en el borde, SaveNew con imágenes).
2. **Un solo instalador** reproducible: versión estampada (hoy 0.0.0.0), LICENSE/terceros incluidos, sin `cmd` inyectable, desinstalación que ofrezca borrar datos.
3. **Firma Authenticode + SHA-256 publicado** (comprar certificado; sin esto SmartScreen frena la adopción).
4. **DPI real** (`app.config` PerMonitorV2) probado a 100/150/200 % y multimonitor.
5. **Política de datos**: poda de snapshots, rutas unificadas (`LocalAppData`), PRIVACIDAD.md y crash log con contexto/consentimiento.
6. **Decisión de actualización**: automática verificada (hash/firma) o manual documentada.
7. **Congelar `.crb` v7** y publicar matriz de preservación por formato; asociaciones opt-in.
8. **Versión 1.0.0 y marca única**: quitar "Beta", alinear LICENSE/AssemblyInfo/publisher/MSIX; About con licencia y privacidad.

### No bloqueante, declarable como límite

- Accesibilidad (hoy 1 `AccessibleName`) e i18n (solo español, sin `.resx`).
- Refactor de `XlsxIO`/`SheetGrid`/`MainForm` (recomendado, no imprescindible si se congela la interfaz y se elimina el estado estático compartido).
- Historial de git con binarios (147 MB): dejar de versionar `dist` y publicar solo assets.

## Prioridad recomendada (11 ciclos, 10–14 con colchón)

| # | Ciclo | Contenido | Est. |
|---|---|---|---|
| 1 | **Pérdida de datos I** | Guardado atómico/ruta final, `MarkSaved` después, `Workbook.Clone` con macros | 1 |
| 2 | **Pérdida de datos II** | Sidecar atómico y carga antes de mutar UI; pegar con validación previa; SaveNew con imágenes | 1 |
| 3 | **Pruebas de regresión** | Guardar dos veces, destino bloqueado, sidecar corrupto, pegado en bordes, SaveNew con imagen, omisiones contadas como fallo | 1 |
| 4 | **Empaquetado** | Un instalador, versión estampada, LICENSE/terceros, ARP completo, desinstalación segura, poda de Recovery | 1–2 |
| 5 | **Firma** | Certificado, `signtool`, SHA256SUMS, checklist de release | 1–2 |
| 6 | **Datos y privacidad** | Rutas unificadas, PRIVACIDAD.md, logs con contexto, borrado de datos del usuario | 1 |
| 7 | **DPI y accesibilidad mínima** | `app.config` PerMonitorV2, pruebas multimonitor, `AccessibleName`/TabIndex básicos | 2 |
| 8 | **Actualización** | JSON real, `async`, verificación o decisión manual | 1 |
| 9 | **Formatos** | `.crb` v8/upgrader, asociaciones opt-in, matriz de preservación | 2 |
| 10 | **Marca y docs 1.0** | Versión 1.0.0, CHANGELOG, limpiar auditorías viejas, About | 1 |
| 11 | **RC** | Beta cerrada 20–30 usuarios, corregir top crashes, notas y rollback | 1–2 |

Total: **~12 ciclos** hasta RC. El ciclo 5 depende de comprar el certificado; el resto es trabajo interno.

## Orden si hay poco tiempo

1. Crashes/pérdidas de datos (ciclos 1–3).
2. Instalador con versión y LICENSE (ciclo 4).
3. Firma (ciclo 5) — sin ella, 1.0 se percibe como software sospechoso.
4. DPI (ciclo 7) — visible en portátiles modernos.
5. Lo demás puede salir como 1.1.

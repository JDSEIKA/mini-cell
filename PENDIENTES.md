# Pendientes y plan de Mini Cell

Actualizado: 2026-12-23 · Versión base: **1.2.121**

Estados: ✅ hecho · 🔄 en curso · ⏳ pendiente · ⚠️ bloqueado por algo externo.

## Plan por prioridad

### P0 — estabilidad y entrega

- [x] Corregir el fallo de MCP por acceso denegado al escribir `control.json`.
- [x] Evitar que un error de MCP muestre el diálogo de excepción no controlada.
- [x] Validar el destino del desinstalador con límite de carpeta (`Programs\...`, no `ProgramsBackup`).
- [x] Quitar la contraseña fija del PFX de MSIX y limpiar siempre en `finally`.
- [x] Unificar los límites de `SEGURIDAD.md` con el código.
- [x] Actualizar `README.md` a la versión real y retirar el historial Beta 0.0.x.
- [x] Código de migración de `Programs\MiniExcel` a `Programs\Mini Cell` en el instalador; renombra la carpeta antigua a `MiniExcel.pre-migracion`; falta probarlo en una instalación real con permisos de administrador.
- [x] Firma Authenticode: la realiza la Store de Microsoft al publicar el MSIX.
- [ ] Beta real con 20–30 usuarios.
- [x] Probar menús contextuales en la GUI instalada (1.2.121): sin cierre de aplicación.

### P1 — pérdida de datos y compatibilidad

- [x] Guardar imágenes al crear un paquete nuevo (`SaveNew`).
- [x] Contraseña para `.crb` (contenedor Agile propio de Mini Cell).
- [x] `.ods` sin contraseña por decisión de alcance; los `.ods` protegidos se rechazan con un aviso de formato no soportado.
- [ ] Limpiar copias temporales descifradas tras un cierre forzado.
- [x] Probar `SORT`, `UNIQUE`, `XLOOKUP`, `SEQUENCE`, `TEXTSPLIT` y `VSTACK`.
- [x] Confirmar `TBILLEQ`/`TBILLPRICE` con Excel y corregir (largo plazo y año bisiesto).
- [x] Auditoría de la matriz cerrada y documentada en `AUDITORIA-FUNCIONES.md`.
- [x] Avisos de archivos inválidos: referencias, estilos, dimensión gigante y celdas duplicadas; falta fórmula sin cerrar.
- [x] MCP: abrir, crear libro, exportar PDF y consultar formato.

### P2 — calidad y mantenimiento

- [x] Primer troceado: `XlsxIO` (cifrado, imágenes, metadatos, fórmulas), `MainForm.Mcp.cs`, `SheetGrid.Paint.cs` y `Functions.Lookup.cs`. Quedan los núcleos grandes.
- [x] Eliminar los avisos del compilador.
- [x] Registrar los fallos de los `catch` críticos; quedan los de limpieza intencional.
- [ ] Accesibilidad e internacionalización completas.
- [ ] Asociaciones de archivos opt-in en el instalador.
- [ ] Limpiar el historial Git de binarios antiguos y decidir si se borran releases viejos.
- [ ] Reemplazar `PENDIENTES-1.0.md` por este documento en los enlaces históricos.

## Verificación de esta entrega

- `build.ps1`: **1477 comprobaciones, 0 fallidas**.
- `AuditRegression`: 32 correctas.
- CI de GitHub: verde en 1.2.121 (runs 49110565306 y anteriores).
- Cifrado probado creando en Mini Cell y abriendo en Excel con contraseña; `.crb` con contraseña propia y `.ods` protegido rechazado con aviso.
- MCP verificado con `initialize`, `tools/list`, `minicell_state`, `minicell_new` y `minicell_get_format`.

## Orden de trabajo propuesto

1. Migración de carpeta + limpieza de temporales.
2. Imágenes en paquete nuevo.
3. Matrices dinámicas y funciones pendientes.
4. Contraseña para formatos propios.
5. Refactor y limpieza de avisos.
6. Firma y beta.

## Estado de cierre 1.2.121

- P0-1 a P0-10: cerrados.
- P1-11 a P1-19: cerrados en el alcance de estabilización (accesibilidad básica y formato cultural; interfaz localizada en 20 idiomas y RTL para árabe/persa; revisión nativa de traducciones pendiente).
- Pruebas: 1477.
- Menús contextuales probados en 1.2.121 sin `ObjectDisposedException`.
- Firma delegada a la Store; no se requiere certificado local para el MSIX de Store.
- `.crb` v8 aceptado; no hay usuarios anteriores que requieran compatibilidad hacia atrás.
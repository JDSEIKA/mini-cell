# Pendientes y plan de Mini Cell

Actualizado: 2026-12-08 · Versión base: **1.2.2**

Estados: ✅ hecho · 🔄 en curso · ⏳ pendiente · ⚠️ bloqueado por algo externo.

## Plan por prioridad

### P0 — estabilidad y entrega

- [x] Corregir el fallo de MCP por acceso denegado al escribir `control.json`.
- [x] Evitar que un error de MCP muestre el diálogo de excepción no controlada.
- [x] Validar el destino del desinstalador con límite de carpeta (`Programs\...`, no `ProgramsBackup`).
- [x] Quitar la contraseña fija del PFX de MSIX y limpiar siempre en `finally`.
- [x] Unificar los límites de `SEGURIDAD.md` con el código.
- [x] Actualizar `README.md` a la versión real y retirar el historial Beta 0.0.x.
- [ ] Migrar la carpeta de instalación de `Programs\MiniExcel` a `Programs\MiniCell`.
- [ ] Firma Authenticode (certificado externo).
- [ ] Beta real con 20–30 usuarios.

### P1 — pérdida de datos y compatibilidad

- [ ] Guardar imágenes al crear un paquete nuevo (`SaveNew`) en vez de rechazar el guardado.
- [ ] Contraseña para `.crb` y `.ods`, o protección de estructura para libros no cifrados.
- [ ] Limpiar copias temporales descifradas tras un cierre forzado.
- [ ] Probar en Excel `SORT`, `UNIQUE`, `XLOOKUP`, `SEQUENCE`, `TEXTSPLIT` y demás matrices dinámicas.
- [ ] Confirmar `TBILLEQ`/`TBILLPRICE` con Excel y corregir si difieren.
- [ ] Completar la auditoría de las 87 funciones que hoy fallan con argumentos genéricos.
- [ ] Avisos de archivos inválidos: referencias, estilos, dimensión gigante y filas duplicadas.
- [ ] Añadir al MCP: abrir/crear libro, exportar PDF y consultar formato.

### P2 — calidad y mantenimiento

- [ ] Trocear `XlsxIO.cs`, `Functions.cs`, `SheetGrid.cs` y `MainForm.cs`.
- [ ] Eliminar los 33 avisos del compilador (3 únicos).
- [ ] Revisar los 62 `catch` vacíos y registrar los fallos que importan.
- [ ] Accesibilidad e internacionalización completas.
- [ ] Asociaciones de archivos opt-in en el instalador.
- [ ] Limpiar el historial Git de binarios antiguos y decidir si se borran releases viejos.
- [ ] Reemplazar `PENDIENTES-1.0.md` por este documento en los enlaces históricos.

## Verificación de esta entrega

- `build.ps1`: **1227 comprobaciones, 0 fallidas**.
- `AuditRegression`: 32 correctas.
- CI de GitHub: verde en 1.2.1.
- Cifrado probado creando en Mini Cell y abriendo en Excel con contraseña.
- MCP verificado con `initialize`, `tools/list` y `minicell_state`.

## Orden de trabajo propuesto

1. Migración de carpeta + limpieza de temporales.
2. Imágenes en paquete nuevo.
3. Matrices dinámicas y funciones pendientes.
4. Contraseña para formatos propios.
5. Refactor y limpieza de avisos.
6. Firma y beta.

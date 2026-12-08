# Historial de cambios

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
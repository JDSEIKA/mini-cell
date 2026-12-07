# Plan inmediato de compatibilidad — estado 0.0.148

Fecha: 2026-12-07

## Completado

- Arnés de paridad reutilizable con 392 casos + 50 disposiciones dorados de Excel.
- Prueba automática `TestParityGolden`: ejecuta los 392 casos + 50 disposiciones en Mini Excel y los compara con la salida guardada de Excel.
- Matriz permanente en `tests/parity/cases.tsv` y `tests/parity/excel.tsv`.
- Prueba de ida y vuelta de una tabla dinámica real creada por Excel:
  - se abre el `.xlsx`;
  - se detecta la tabla;
  - se guarda;
  - se vuelve a abrir;
  - se comprueban las partes `pivotTables` y `pivotCache`.
- Prueba de preservación de macros: `.xlsm`, `vbaProject.bin` y aviso de macros.
- 1.343 comprobaciones en total.

## Completado en 0.0.150

- Agregaciones de tabla dinámica por filas y columnas: suma, cuenta, promedio, mínimo y máximo.
- `.xlsm` solo se guarda con extensión `.xlsm`; prueba de bytes de `vbaProject.bin`.

## Completado en 0.0.154

- Escritura OOXML nativa de tablas dinámicas nuevas: tabla, caché y registros.
- Excel abre la tabla y la reconoce, también con campo de columna y varios campos de datos.

## Pendiente de P0

1. Extender el arnés de 63 a las 438 funciones.
2. Implementar agregaciones de tabla dinámica distintas de suma: cuenta, promedio, mínimo y máximo.
3. Escribir tablas dinámicas nuevas como OOXML nativo (`pivotTables` y `pivotCache`), no solo conservar las de Excel.
4. Probar la firma digital de macros con un `.xlsm` firmado real.
5. Añadir pruebas de filtros, agrupaciones, subtotales y campos calculados contra Excel.

## Decisión sobre macros

Se mantiene la política actual:

- conservar el proyecto VBA;
- conservar la firma cuando no se modifica el proyecto;
- no ejecutar ni editar macros;
- avisar y rechazar guardados que las perderían.

No se implementará un runtime VBA propio en el corto plazo.

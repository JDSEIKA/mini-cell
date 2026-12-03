# Correcciones de la auditoría estricta

Fecha: 2026-12-01
Base: Mini Excel Beta 0.0.22

## Ronda Beta 0.0.22 — derrames bloqueados

- El dueño de un derrame bloqueado se recalcula al liberar la celda que lo
  bloquea y cuando otro derrame escribe sobre el bloqueador.
- Limitación conocida: con derrames solapados, incremental y completo pueden
  discrepar; el completo es el que avisa con #¡DESBORDAMIENTO!.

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

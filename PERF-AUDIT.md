# Optimización 1M/2M — resultados y auditoría

Rama: `perf/1m-cells` (worktree `MINIEXCEL-perf`), basada en `v1.2.35`.

## Resultados

Medición con `MiniCell.exe --bench-large N --bench-out ...`, hojas densas de números.

| Celdas | Antes: abrir | Después: abrir | Antes: managed | Después: managed | Antes: WS | Después: WS |
|---:|---:|---:|---:|---:|---:|---:|
| 1.000.000 | 4.031 ms | **2.402 ms** | 218 MB | **129 MB** | 290 MB | **179 MB** |
| 2.000.000 | 8.478 ms | **4.920 ms** | 440 MB | **258 MB** | 490 MB | **295 MB** |

Otros perfiles:

| Escenario | Abrir | Managed |
|---|---:|---:|
| 250.000 celdas de texto | 763 ms | 47 MB |
| 100.000 fórmulas | 1.068 ms | 73 MB |

La interfaz carga en segundo plano con diálogo cancelable. Un libro de 1M se abrió con ~199 MB de working set y la ventana respondió.

## Fases

- **Fase 0:** banco `BenchLarge` y línea base.
- **Fase 1:** `sharedStrings` con `XmlReader`, `XlsxCell` como struct, setters de carga sin formato/undo por celda.
- **Fase 2:** modelo compacto **no necesario** con estas métricas; queda documentado como reserva.
- **Fase 3:** undo no clona libros de más de 300.000 celdas; escrituras MCP usan delta.
- **Fase 4:** carga asíncrona y cancelable; cálculo y pintura sin cambios porque las mediciones no muestran regresión.
- **Fase 5:** estrés y auditoría.

## Pruebas

```
MiniCell.Tests:        1360 correctas, 0 fallidas
AuditRegression:         32 correctas, 0 fallidas
BasicCompat:             47 correctas, 0 fallidas
GridLogic:               55 correctas, 0 fallidas
Features:                21 correctas, 0 fallidas
ModernFunctions:         33 correctas, 0 fallidas
Charts:                   6 correctas, 0 fallidas
Print / Replace / Warning / XlsNames: 20 correctas, 0 fallidas
```

## Auditoría de funciones

`FunctionMatrix` corregido: leía la fila equivocada del CSV de LibreOffice. Resultado final:

```
Funciones catalogadas: 457
OK:                   340
DIFERENTE:              0
AMBOS-ERROR:           84
SOLO-ERROR-MINI:        2
SOLO-ERROR-LO:         24
VOLATIL/OMITIDA:        7
```

Los dos `SOLO-ERROR-MINI` son `LET` y `VSTACK` con los argumentos genéricos del arnés, no regresiones del motor. Los 84 errores compartidos son argumentos inválidos para ambos. Los 24 de LibreOffice son funciones que el motor resuelve y LibreOffice rechaza con esos argumentos. No hay diferencias de valor en 340 funciones.

Informe completo: `tests/bin/matrix/FUNCIONES-AUDITORIA.tsv`.

## Limitaciones

- El modelo compacto de celdas no se implementó; el objetivo se cumplió sin ese riesgo.
- Libros con 1M de fórmulas siguen siendo mucho más caros que números; el perfil de 100.000 fórmulas es 1,07 s y 73 MB.
- La carga de 2M sigue tardando ~5 s de API; la interfaz muestra el diálogo de progreso y, por encima de 1M, la confirmación de tamaño.
- No se sustituyó el motor de guardado; guardar 1M tarda ~2,6 s.

# Rendimiento de libros grandes — rama `perf/1m-cells`

Banco: `MiniCell.exe --bench-large N --bench-kind number|text|formula --bench-out archivo.txt`.
Equipo de desarrollo actual. Los valores son orientativos.

## Antes de la Fase 1

| Celdas | Crear | Guardar | Abrir | Managed tras abrir | Working set | Pico |
|---:|---:|---:|---:|---:|---:|---:|
| 1.000.000 | 1.659 ms | 2.374 ms | 4.031 ms | 218 MB | 290 MB | 433 MB |
| 2.000.000 | 3.437 ms | 4.630 ms | 8.478 ms | 440 MB | 490 MB | 736 MB |

## Después de la Fase 1

| Celdas | Crear | Guardar | Abrir | Managed tras abrir | Working set |
|---:|---:|---:|---:|---:|---:|
| 1.000.000 | 1.602 ms | 2.352 ms | **2.456 ms** | **129 MB** | **177 MB** |
| 2.000.000 | 3.503 ms | 4.690 ms | **4.963 ms** | **258 MB** | **295 MB** |

Cambios aplicados:

- `sharedStrings.xml` se lee con `XmlReader`, sin `XDocument`.
- `XlsxCell` pasó de clase a estructura y se aplica por referencia.
- Carga usa `SetNumberLoaded`/`SetTextLiteralLoaded`: no formatea números a texto, no dispara undo ni invalidación por celda durante la carga.
- `Undo` no clona el libro completo si supera el presupuesto de 300.000 celdas.
- Pruebas: 1360 correctas.

## Otros perfiles

| Escenario | Abrir | Managed tras abrir |
|---|---:|---:|
| 250.000 texto | 763 ms | 47 MB |
| 100.000 fórmulas | 1.068 ms | 73 MB |

## Decisión de Fase 2

El modelo compacto de celdas **no se aplica por ahora**: con la Fase 1, 1M queda en 129 MB gestionados y 2,46 s, por debajo del objetivo de 250 MB y cerca de los 3 s. El refactor compacto queda como reserva si aparecen libros con más estilos, fórmulas o columnas dispersas.

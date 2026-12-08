# Auditoría de funciones

Fecha: 2026-12-08. Matriz generada con `tests/FunctionMatrix.cs` y contraste con LibreOffice Calc; los valores dudosos se verificaron además con Excel.

## Resultado de la matriz

| Estado | Funciones |
|---|---:|
| Coinciden | 312 |
| Diferencias | 4 |
| Ambos devuelven error | 86 |
| Solo LibreOffice devuelve error | 48 |
| Volátiles u omitidas | 7 |
| **Total** | **457** |

## Diferencias revisadas

| Función | Mini Cell | LibreOffice | Conclusión |
|---|---:|---:|---|
| `BESSELI(1;2)` | 0,1357476698 | 0,2714953395 | Excel devuelve 0,1357476666. Mini Cell es correcto; LibreOffice interpreta el orden de otra forma. |
| `TBILLEQ(2020-01-01;2021-01-01;0,1)` | 0,1101398454 | 0,1014170603 | Excel devuelve 0,1101398454. Mini Cell es correcto; LibreOffice usa la fórmula corta. |
| `TBILLPRICE(2020-01-01;2021-01-01;0,1)` | 89,8333333333 | 99,9722222222 | Excel devuelve 89,8333333333. Mini Cell es correcto. |
| `ROW()` en la matriz | 2125 | 355 | Artefacto del CSV: LibreOffice omite filas vacías y la matriz escribe cada 6 filas. La prueba directa `ROW()` en `SelfTest` pasa. |

## Errores compartidos o de argumentos

Las 86 funciones con error en ambos programas usan los argumentos genéricos de la matriz, que no siempre son válidos:

- `CHOOSE(2;1)` necesita al menos dos valores.
- `DCOUNT`, `DSUM`, etc. reciben un rango sin encabezados ni criterios de base de datos.
- `IRR` recibe cuatro valores positivos; no hay cambio de signo.
- `MDETERM`, `MINVERSE` y `MMULT` reciben un rango vertical, no una matriz cuadrada.
- `MODE`, `MODE.SNGL` y `MODE.MULT` reciben valores únicos; no hay moda.
- `COUPDAYBS`, `COUPDAYS`, etc. reciben una firma incompleta.
- `BYCOL`, `BYROW`, `MAP`, `REDUCE`, `SCAN` y `MAKEARRAY` necesitan una función lambda, no un número.
- `FIND` y `SEARCH` reciben el texto y la posición en orden incorrecto.
- `PERCENTILE` recibe `k = 2`, fuera de 0..1.

No se han encontrado funciones ausentes en el catálogo; los fallos son de argumentos de la matriz o de semántica de LibreOffice.

## Correcciones reales encontradas por la auditoría

| Versión | Función | Corrección |
|---|---|---|
| 1.2.6 | `TBILLEQ` / `TBILLPRICE` | Fórmula larga, año bisiesto y vencimiento de 366 días, verificados con Excel |
| 1.2.19 | `BESSELI` | Faltaba dividir por el factorial del orden |
| 1.2.21 | `MODE.SNGL` | Acepta varios argumentos, no solo un rango |

## Limitaciones

- La matriz usa argumentos genéricos derivados de la ayuda; no sustituye una prueba funcional por caso.
- LibreOffice no es autoridad para `BESSELI`, `TBILLEQ` ni `TBILLPRICE`; en esos casos se usó Excel.
- Las pruebas permanentes están en `SelfTest.cs` (1350 comprobaciones) y cubren las funciones auditadas con valores de Excel.

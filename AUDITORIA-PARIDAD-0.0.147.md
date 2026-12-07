# Auditoría de paridad — Mini Excel 0.0.147

Fecha: 2026-12-07

## Alcance

Primera pasada automática sobre las **63 funciones nuevas** del plan de funciones esenciales.

Casos: 63 fórmulas representativas, una por función.

Referencias:

- Microsoft Excel 16.0, COM local.
- LibreOffice Calc 26.8, UNO local.
- Mini Excel 0.0.147, motor propio.

La matriz completa de fórmulas se ejecutó en los tres motores y se comparó el primer valor del resultado, con tolerancia relativa de 2e-6.

## Resultado global

| Comparación | Coincidencias | Diferencias |
|---|---:|---:|
| Excel frente a Mini Excel | 63/63 | 0 |
| Excel frente a LibreOffice | 55/63 | 8 |
| Mini Excel frente a LibreOffice | 55/63 | 8 |

Las diferencias están concentradas en funciones que LibreOffice no implementa o implementa con otra convención.

## Diferencias Excel–LibreOffice

| Función | Excel | LibreOffice | Diagnóstico |
|---|---|---|---|
| `SKEW.P` | 0 | `#525` | LibreOffice no reconoce el nombre |
| `TBILLEQ` | 0,0520091194 | 0,0520017096 | Diferencia de convención de días |
| `PDURATION` | 7,2725408973 | `#525` | No disponible en esta versión |
| `RRI` | 0,1 | `#525` | No disponible en esta versión |
| `FORECAST.ETS` | 5 | `#525` | No disponible en esta versión |
| `FORECAST.ETS.CONFINT` | 0 | `#525` | No disponible en esta versión |
| `FORECAST.ETS.SEASONALITY` | 0 | 1 | Distinta detección de estacionalidad |
| `FORECAST.ETS.STAT` | 0 | `#525` | No disponible en esta versión |

## Diferencias Mini Excel–Excel

En la primera pasada aparecieron diferencias en:

- `BESSELK` y `BESSELY`: aproximaciones asintóticas imprecisas.
- `ERF` y `ERFC`: error de aproximación de aproximadamente 1e-7.
- `FORECAST.ETS.SEASONALITY`: devolvía 1 en lugar de 0 cuando no había estacionalidad.

Se corrigieron las tres áreas:

- `BESSELK`/`BESSELY` usan serie y recurrencia; ahora coinciden con Excel en el caso de prueba.
- `ERF`/`ERFC` usan serie y fracción continua; coinciden a 1e-12.
- `SEASONALITY` devuelve 0 cuando no hay estacionalidad.

Tras las correcciones, las 63 funciones coinciden con Excel en el caso probado.

## Funciones con resultado matricial

`MODE.MULT`, `LOGEST` y `SORTBY` devuelven matrices. La comparación automática tomó el primer valor; las pruebas del motor comprueban además la forma y el contenido:

- `MODE.MULT` devuelve las dos modas.
- `LOGEST` devuelve pendiente e intercepto.
- `SORTBY` devuelve la matriz reordenada.

## Limitaciones de esta auditoría

No cubre todavía:

- todas las sobrecargas de cada función;
- todos los errores y valores límite;
- diferencias de formato y texto;
- comportamiento con fechas 1900/1904 en todos los casos;
- DBCS real para las funciones `*B`;
- uniones de referencias para `AREAS`;
- paridad completa de `FORECAST.ETS` con el modelo Holt-Winters de Excel;
- rendimiento en rangos grandes.

## Conclusión

La paridad inicial es alta: **63/63 casos frente a Excel**.

Las diferencias restantes son de **LibreOffice** en funciones no disponibles o con otra convención, no fallos de Mini Excel.

La deuda principal es la **paridad profunda**, no la existencia de las funciones:

1. Completar `FORECAST.ETS` con un modelo ETS real.
2. Revisar `TBILLEQ` y las bases de días frente a LibreOffice.
3. Implementar uniones de referencia para `AREAS`.
4. Definir DBCS para las funciones `*B`.
5. Ampliar la matriz a todas las sobrecargas y errores.

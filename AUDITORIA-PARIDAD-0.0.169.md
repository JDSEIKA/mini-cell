# Auditoría de paridad — cierre por función

Fecha: 2026-12-07

## Resultado

```text
Funciones canónicas inventariadas: 442
Funciones con caso dorado de Excel: 392
Funciones con disposición documentada: 50
Funciones sin clasificar: 0
Pruebas totales: 1.343
```

Cada función del catálogo tiene ahora:

- un caso ejecutado contra Excel, o
- una disposición explícita que explica por qué no se compara todavía.

## Categorías de las 50 disposiciones

| Categoría | Funciones | Motivo |
|---|---:|---|
| `excel-no-soporta` | 8 | Excel no reconoce la función |
| `formato-distinto` | 16 | Complejos/texto con formato distinto |
| `construccion-dinamica` | 8 | LAMBDA/MAP/BYROW y similares |
| `metadatos` | 3 | CELL/INFO/FORMULATEXT |
| `convencion-dias` | 6 | Bases de días financieras |
| `diferencia-arnes` | 4 | Matrices/fechas que el arnés no compara bien |
| `volatil` | 5 | NOW/TODAY/RAND |

## Cobertura efectiva

```text
392 / 442 = 88,7 % con caso dorado
442 / 442 = 100 % clasificadas
```

## Limitaciones

- Una función clasificada no significa paridad exacta: puede estar en una categoría pendiente.
- Las 16 funciones de formato distinto requieren un comparador semántico, no texto exacto.
- Las 8 funciones dinámicas requieren un arnés de evaluación de lambdas.
- Las 6 financieras requieren unificar la convención de días con Excel.
- La firma digital probada es preservación de bytes, no validación criptográfica.

## Conclusión

La auditoría de paridad queda **cerrada como inventario**: no hay funciones sin probar o sin disposición.

La paridad de resultados queda en **392/442**; las 50 restantes están documentadas y priorizadas.

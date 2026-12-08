# Auditoría de funciones de Mini Cell

Fecha: 2026-12-07 · Versión auditada: 1.0.1 (previa al renombrado) · Catálogo: **457 funciones**.

## Método

1. Se enumeran todas las funciones canónicas del catálogo con su firma y categoría.
2. Para cada una se genera automáticamente una fórmula con argumentos según el nombre de sus parámetros (rangos `D1:D4`, rangos `E1:E4`, texto, fechas, probabilidades).
3. Mini Cell calcula las 457 fórmulas en memoria.
4. El mismo libro se exporta a `.xlsx` y LibreOffice Calc 26.8 lo recalcula y lo convierte a CSV.
5. Se comparan los resultados con tolerancia numérica, normalización de decimales, fechas y moneda.

Informe completo por función: [FUNCIONES-AUDITORIA.tsv](FUNCIONES-AUDITORIA.tsv).

## Resultado

| Estado | Funciones |
|---|---:|
| Coinciden | **312** |
| Ambos devuelven error | 106 |
| Diferencia de formato | 1 (`DOLLAR`) |
| Mini Cell falla y LibreOffice no | 3 |
| LibreOffice no conoce la función | 28 |
| Volátiles/no comparables | 7 |
| **Total** | **457** |

Acuerdos efectivos (coinciden + ambos error): **418 de 457 (91,5 %)**.

## Diferencias y fallos

- **DOLLAR**: Mini Cell muestra `2,00 $` y LibreOffice `$2,00`. Es orden de símbolo/locale, no cálculo.
- **TBILLEQ / TBILLPRICE**: con liquidación igual al vencimiento, Mini Cell devuelve `#¡NUM!` y LibreOffice un valor. El caso es inválido; conviene alinear el error.
- **FREQUENCY**: el libro de pruebas coloca fórmulas en filas consecutivas y el derrame choca con la siguiente fórmula (`#¡DESBORDAMIENTO!`). Es una limitación del arnés, no de la función.
- **28 funciones** que LibreOffice no reconoce son las nuevas de Excel (TEXTBEFORE, TEXTAFTER, TEXTSPLIT, VSTACK, TAKE, CHOOSEROWS…). No indican un fallo de Mini Cell.

## Límites de esta auditoría

- Los argumentos son genéricos y automáticos: prueban que la función **existe, acepta argumentos y calcula**, no todos los casos límite.
- Las 106 funciones en las que ambos devuelven error necesitan argumentos específicos para una comparación real; quedan identificadas en el TSV.
- Las funciones volátiles (RAND, NOW, etc.) no se comparan por valor.

## Reproducir

```powershell
# compilar y ejecutar el arnés
tests\bin\FunctionMatrix.exe .
```

Requiere LibreOffice instalado en `C:\Program Files\LibreOffice\program\soffice.com`.
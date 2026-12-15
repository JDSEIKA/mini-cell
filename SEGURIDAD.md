# Seguridad al abrir archivos

Fecha: 2026-12-08
Alcance: lectores `.xlsx`, `.xlsm`, `.xls`, `.ods`, `.crb` y CSV de Mini Cell 1.2.103.

## Modelo de amenaza

Mini Cell trata cada archivo como **no confiable**. Los riesgos considerados son:

- ZIP bombs y paquetes con partes descomprimidas enormes;
- XML con DTD, entidades o documentos gigantes;
- rutas `../` dentro del ZIP;
- hojas, celdas, cadenas o gráficos en cantidades abusivas;
- imágenes con dimensiones descompuestas enormes;
- macros/VBA y objetos incrustados;
- enlaces externos y protocolos peligrosos;
- fórmulas maliciosas o excesivamente largas;
- contenedores OLE2/BIFF truncados o con cadenas circulares.

## Contramedidas implementadas

### Paquete ZIP

| Control | Valor |
|---|---:|
| Archivo comprimido máximo | 120 MB |
| Entradas máximas | 10.000 |
| Parte individual descomprimida | 128 MB |
| Total descomprimido declarado | 384 MB |
| Presupuesto real leído por carga | 384 MB |
| Ratio de compresión máximo | 500:1 en partes grandes |
| Archivo ODS comprimido máximo | 120 MB |
| Entradas ODS máximas | 10.000 |

- Se rechazan rutas absolutas y segmentos `../`.
- El presupuesto real se descuenta mientras se leen las partes, aunque el ZIP declare tamaños falsos.
- Una parte con compresión no válida o ratio excesivo se rechaza antes de descomprimirla.

### XML

- `DtdProcessing = Prohibit`.
- `XmlResolver = null`.
- `MaxCharactersFromEntities = 0`.
- `MaxCharactersInDocument = 64M`.
- Las entidades externas y los bombardeos de entidades quedan bloqueados.

### Imágenes

- Tamaño máximo: **20 MB** por imagen.
- Dimensiones máximas: **12.000 × 12.000**.
- Píxeles máximos: **8 millones por imagen** y **40 millones por libro**.
- Antes de `Image.FromStream` se valida la cabecera PNG, JPEG, GIF o BMP.
- Formatos vectoriales o desconocidos se omiten.
- Máximo **100 imágenes por hoja**.
- La misma validación se aplica a imágenes de `.crb` y `.xlsx`.

### Macros y código

- Las macros se **detectan y avisan**.
- No existe ejecución de VBA, macros, complementos, DDE ni `Process.Start` desde fórmulas.
- Los objetos incrustados no se cargan ni ejecutan.
- Al guardar, el contenido no ejecutado se conserva o se descarta según el modo de guardado; nunca se ejecuta.

### Enlaces

- Solo se abren `http`, `https` y `mailto` mediante el navegador/cliente del sistema.
- `file:`, `javascript:`, `shell:` y otros esquemas se rechazan.
- Los vínculos externos del libro no se descargan al abrir.
- Se avisa de que no se actualizan.

### Fórmulas y OLE2

- Límite de fórmula: 8.192 caracteres.
- Profundidad de evaluación limitada.
- Lector OLE2 con límites de archivo, flujo, sectores, cadenas y detección de cadenas circulares.
- Libros `.xls` se abren en modo compatible de solo lectura.

### Cifrado con contraseña

- Los `.xlsx` se pueden guardar con contraseña mediante **ECMA-376 Agile**, AES-256-CBC, SHA-512 y 100.000 iteraciones.
- El contenedor es OLE2 con `EncryptionInfo` y `EncryptedPackage`; Excel y LibreOffice piden la contraseña.
- No hay recuperación si se olvida la contraseña.
- Al abrir un libro cifrado se descifra a una copia temporal en `%LOCALAPPDATA%\MiniCell\Encrypted`, que se borra al cerrar.
- `.crb` admite contraseña con el mismo contenedor OLE2/Agile que `.xlsx`.
- `.ods` **no admite contraseña por decisión de alcance**; un `.ods` protegido se rechaza con un aviso de formato no soportado.
- `.csv` no admite contraseña.

### Protección de hoja

La contraseña de protección de hoja se guarda con el mecanismo compatible con Excel. Sirve para evitar cambios accidentales desde la interfaz y para interoperar con otros programas, pero **no es seguridad criptográfica**: alguien que pueda inspeccionar o modificar el archivo puede alterar o quitar la protección. No debe usarse para proteger información confidencial.

### Escritura y recuperación

- Guardado atómico mediante archivo temporal y reemplazo; si el reemplazo falla se conserva el original.
- La recuperación usa nombres por sesión, DPAPI y, cuando el volumen lo permite, EFS para el temporal.
- No se aceptan metadatos ni snapshots de recuperación en texto plano.
- Si EFS no está disponible, el temporal existe brevemente antes de cifrarse y borrarse; no se considera una protección completa contra acceso físico.

## Límites de seguridad

- La aplicación **no está firmada** con Authenticode.
- **No hay sandbox del sistema operativo**: se ejecuta con los permisos del usuario.
- Los límites de lectura reducen el riesgo de archivos malformados, pero no convierten a Mini Cell en una barrera para abrir archivos hostiles.
- Para documentos no confiables, use una máquina virtual o un usuario aislado y mantenga antivirus/SmartScreen activos.

## Evidencia de pruebas

Se generaron archivos de prueba locales:

```text
security-bomb.xlsx       -> rechazado: compresión sospechosa
security-dtd.xlsx        -> rechazado: DTD prohibida
security-traversal.xlsx  -> rechazado: ruta no válida
security-macro.xlsx      -> abierto con 5 avisos; macros no ejecutadas
security-image.xlsx      -> cabecera de 20.000 × 20.000 rechazada
```

Comportamiento esperado:

```text
FAIL security-bomb.xlsx     "compresión sospechosa"
FAIL security-dtd.xlsx      "DTD está prohibida"
FAIL security-traversal.xlsx "ruta no válida"
OK   security-macro.xlsx    aviso de macros, sin ejecución
```

Los archivos de prueba no forman parte del paquete distribuible.

## Exportación CSV

- Un texto que pueda interpretarse como fórmula se exporta con un apóstrofo
  delante: se mira el primer carácter que no sea espacio, así que `=...`,
  `+...`, `-...`, `@...` y sus variantes con espacios o tabuladores iniciales
  quedan protegidas. Los números no se tocan.
- La **importación usa la misma regla**: quita ese apóstrofo y carga el valor
  como texto, de modo que guardar y volver a cargar no cambia el dato (ni
  convierte en fórmula lo que era texto). Un apóstrofo literal al principio se
  duplica al exportar (`'=1+1` → `''=1+1`) para que el ciclo sea reversible. Los
  campos con tabulador se entrecomillan para que no se confundan con un archivo
  separado por tabuladores.
- Comprobado con Excel 2007 y LibreOffice: sin la protección, `=1+1` se evalúa
  (2) y `" +1"` / `" -5"` entran como fórmula o como número; con ella, todos los
  casos se importan como texto (el apóstrofo queda visible en la celda).
- La exportación CSV es explícita: no se sobrescribe el libro original.

## Libros grandes

- Límites de lectura:
  - `.xlsx`: 120 MB de archivo, 128 MB por entrada, 384 MB descomprimidos, 10.000 entradas y 256 M caracteres XML.
  - `.ods`: 120 MB de archivo, 60 MB por entrada, 384 MB descomprimidos, 10.000 entradas.
  - 4.000.000 de celdas en total y 2.000.000 por hoja (`.xlsx`); `.ods` limita a 2.000.000.
- Medido con hojas densas de números: 500.000 celdas ≈ 280 MB y 2,7 s;
  1.000.000 ≈ 490 MB y 6 s; 2.000.000 ≈ 920 MB y 13 s. A partir de 500.000 se
  avisa al abrir y, por encima de un millón, la interfaz pide confirmación
  antes de cargar.
- La estimación previa sale de la etiqueta `dimension` de cada hoja (resuelta
  por las relaciones del libro) y, si esa cota no basta (área grande, dispersa o
  ausente), se cuentan las celdas reales del XML hasta el umbral. Las partes que
  no son hojas de cálculo (gráfico, diálogo, macros) cuentan 0. Si no se puede
  estimar, se devuelve «desconocido» y se avisa por tamaño del archivo (≥ 8 MB).

### Contenedor OLE2

- El lector CFB/OLE2 valida el tamaño de sector, el número de tablas y cada sector contra el archivo real.
- Rechaza cadenas DIFAT/FAT cíclicas, sectores repetidos y flujos que superen 160 MB (16 MB para el directorio).
- Máximo 64 flujos, 192 MB acumulados y 4.096 entradas de directorio; al detectar cifrado solo se extraen `EncryptionInfo` y `EncryptedPackage`.
- La tabla FAT se limita a 8 millones de entradas antes de reservar memoria.

### Cargas y guardados simultáneos

- Las cargas y guardados de `.xlsx` se serializan con un candado compartido; dos cargas no comparten `_imageCache`, presupuesto ZIP ni contadores de celdas omitidas.
- La cancelación de una carga es cooperativa: se comprueba durante el parseo y no se espera a que termine el archivo.
- El diálogo de carga arranca su hilo en `OnLoad` y se cierra mediante un temporizador de interfaz, sin depender de `Shown` ni de `BeginInvoke`.
### Servidor MCP

- Cada petición se limita a 4 MB y 30 segundos de lectura; una línea excesiva o lenta cierra la conexión.
- Máximo 16 conexiones simultáneas.
- Las lecturas se limitan a 50.000 celdas y 2 MB de texto; la exportación PDF no sobrescribe archivos.
- Abrir pide confirmación y solo admite rutas locales y extensiones soportadas; se rechazan las rutas UNC.
- `set_cell` y `set_formula` piden confirmación y se pueden deshacer.
- Si el usuario activa MCP, el servidor vive solo mientras la ventana esté abierta; no se inicia solo en el siguiente arranque.

### Integridad del cifrado

- El paquete `.xlsx`/`.crb` cifrado incluye un HMAC-SHA512 que se verifica antes de descifrar; un byte alterado se rechaza.
- El tamaño declarado del paquete se valida contra un máximo de 128 MB antes de reservar memoria.
- El contador de iteraciones de la protección de estructura se limita a 200.000 al cargar y al verificar.

### Protección de estructura

- La contraseña de estructura usa SHA-512 con sal y 100.000 iteraciones; impide añadir, renombrar o eliminar hojas desde la interfaz.
- No es cifrado: alguien con acceso al archivo puede quitarla o modificarlo.

## Limitaciones de seguridad

- El proceso no está en un sandbox del sistema operativo.
- No se escanea con antivirus ni se verifica firma digital.
- Las imágenes se validan por cabecera y tamaño, pero GDI+ sigue siendo el decodificador final.
- El lector `.xls` no es un parser formalmente verificado.
- Los `.xlsx` y `.crb` cifrados se abren pidiendo la contraseña; los `.ods` protegidos no se abren porque ese formato no está soportado.
- No hay aislamiento de red: la aplicación no descarga enlaces, pero el sistema operativo puede abrirlos si el usuario pulsa un hipervínculo permitido.
- La mejor defensa sigue siendo abrir archivos de origen desconocido en una cuenta o máquina aislada.

## Recomendaciones

1. Abrir archivos no confiables con un usuario sin privilegios.
2. Mantener Windows y .NET Framework actualizados.
3. No habilitar macros manualmente: Mini Cell no las ejecuta.
4. Revisar los avisos de apertura antes de guardar.
5. Usar copia de seguridad antes de abrir libros de origen desconocido.
6. Si se distribuye la aplicación, firmar el ejecutable y publicar hashes SHA-256.

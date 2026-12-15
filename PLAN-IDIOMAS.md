# Plan de integración de idiomas

## Objetivo

Integrar 20 idiomas en Mini Cell con:

- catálogos JSON en la carpeta `Languages`;
- español como idioma fuente;
- inglés como primera traducción completa;
- servicio `Loc` con fallback `idioma actual → inglés → español`;
- selección de idioma desde la interfaz gráfica;
- persistencia en `%APPDATA%\MiniCell\settings.json`;
- el idioma se aplica al reiniciar la aplicación.

## Idiomas incluidos

| Código | Idioma | ISO | RTL |
|---|---|---|---|
| es | Español | es | No |
| en | English | en | No |
| zh-CN | 简体中文 | zh | No |
| hi | हिन्दी | hi | No |
| ar | العربية | ar | Sí |
| pt | Português | pt | No |
| bn | বাংলা | bn | No |
| ru | Русский | ru | No |
| ja | 日本語 | ja | No |
| de | Deutsch | de | No |
| fr | Français | fr | No |
| ko | 한국어 | ko | No |
| tr | Türkçe | tr | No |
| vi | Tiếng Việt | vi | No |
| it | Italiano | it | No |
| id | Bahasa Indonesia | id | No |
| nl | Nederlands | nl | No |
| pl | Polski | pl | No |
| uk | Українська | uk | No |
| fa | فارسی | fa | Sí |

## Fases

### Fase 0 — Infraestructura
- [x] `Localization.cs` con `Loc.T`, `Loc.F`, `Loc.SetLanguage` y detección del idioma del sistema.
- [x] Carpeta `Languages` con un JSON por idioma.
- [x] Lectura al arrancar desde `settings.json`.
- [x] Fallback a inglés y español.
- [x] Selector gráfico `LanguageDialog`.

### Fase 1 — Navegación principal
- [x] Menú Archivo: abrir, guardar, imprimir, exportar, salir, idioma.
- [x] Pestañas del ribbon: Inicio, Insertar, Fórmulas, Datos, Vista.
- [x] Grupos y botones comunes del ribbon mediante `Loc.T`.
- [x] Diálogo de idioma y aviso de reinicio.
- [x] Menú “Idioma...” en Archivo.
- [x] Español, inglés y núcleo de navegación en los 18 idiomas restantes.
- Los textos sin traducción usan inglés y después español.

### Fase 2 — Diálogos y mensajes
- Extraer las cadenas de `MainForm`, `Ribbon`, `Dialogs`, `AdvancedDialogs`, `Charts`, `PdfDialog`, `UpdateService` y `SheetTabs`.
- Envolver mensajes de error de usuario, no los mensajes técnicos de excepciones.
- Añadir pruebas de paridad de claves.
- Revisar layout de diálogos con textos largos.

### Fase 3 — Ayuda y funciones
- Traducción de las fichas de `FunctionHelp` completada en los 20 idiomas (504 claves únicas; las traducciones son automáticas y requieren revisión nativa).
- Atajos, guía del grabador, categorías, firmas y descripciones cargados desde `Languages/Help`.
- Avisos dinámicos de carga localizados en tiempo de presentación.
- Mantener las fórmulas guardadas en nombres canónicos de Excel.
- No traducir los tokens `#VALUE!`, `#REF!`, `#N/A`.
- Traducir solo alias de entrada y descripciones de interfaz.

### Fase 4 — Instalador, MSIX y Store
- Incluir `Languages` en ZIP, instalador Inno y MSIX.
- Añadir idiomas del instalador.
- Recursos localizados de MSIX/Store.
- Documentación de idiomas.

### Fase 5 — Calidad
- Pruebas con `CultureInfo` de español, inglés, alemán y francés.
- Pseudo-localización para detectar textos cortados.
- Pruebas de DPI 100/125/150%.
- Revisión RTL de árabe y persa.

## Contrato técnico

- `Loc.T("Español")` busca la traducción del texto fuente.
- La clave es el texto fuente en español; se usa así para extraer cadenas sin inventar claves.
- `es.json` contiene el catálogo fuente.
- Los catálogos restantes pueden compartir valores en inglés para textos aún no traducidos.
- No se cambia `CurrentCulture` de formato al cambiar solo el idioma de interfaz.
- La selección se guarda como `uiLanguage`.
- El cambio se aplica al reiniciar; no se reconstruyen controles en caliente.

## Criterios de aceptación

1. La aplicación arranca en español si no hay configuración.
2. El menú Archivo permite elegir cualquiera de los 20 idiomas.
3. La elección persiste y se vuelve a aplicar al reiniciar.
4. Los textos de navegación cambian al idioma elegido.
5. Una clave inexistente cae al inglés y luego al español sin fallar.
6. Los catálogos están incluidos en ZIP, instalador y MSIX.
7. Las pruebas existentes y nuevas pasan.

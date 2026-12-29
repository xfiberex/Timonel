# Área 10 · Ortografía y redacción · hallazgos provisionales

**Revisado:** se leyeron completos los 295 literales `T("…", "…")` de `src/**/*.cs` y los 214 `{controls:T Es=…, En=…}` de `src/**/*.xaml` (listados enteros, y leídos en contexto los que tienen varias líneas o interpolación). Se leyeron enteros `installer/installer.iss`, `README.md`, `CHANGELOG.md`, `CHANGELOG.en.md`, `CONTEXT.md`, `ROADMAP.md`, `CLAUDE.md`, y la cabecera de los 8 `.ps1` (las 25 primeras líneas). Se leyeron las 679 palabras distintas que contienen los textos de interfaz, para la ortografía. Por muestra: el cuerpo de los ViewModels y las páginas, solo en los bloques con texto; y `tests/Timonel.Tests/TextsTests.cs` solo en sus nombres y criterios. No se abrió: `bin/`, `obj/`, `installer/Output/`, `LICENSE`, `installer/license.*.txt` y `THIRD-PARTY-NOTICES.txt` (texto legal, excluido), ni `release.ps1` ni `tools/measure.ps1` completos.

**Herramientas ejecutadas:** `grep` (búsqueda de texto, Git Bash) sobre el código, con filtros de `bin/` y `obj/`; `git log --decorate` (solo lectura, para la fecha y el sentido de los textos). No hay corrector ortográfico en la máquina (`aspell` y `hunspell` no están), así que la ortografía se revisó leyendo las palabras extraídas. Un comando de `git` fue bloqueado por el guardia de la skill (`git tag`); no hizo falta, porque las etiquetas salen de `git log --decorate`.

**Modelo:** Haiku 5.5 (`claude-haiku-5-5`) · esfuerzo: medium (encargo).

## Resumen y cobertura

- **Hallazgos abiertos:** 0 Crítico · 0 Alto · 0 Medio · 3 Bajo.
- **Propuestas (Tier 4):** ninguna.
- **Puntuación:** **9,5 (solo estática)**. Parte de 10, resta 3 × 0,1 = 9,7 y redondea a medio punto. Sin topes. Primera auditoría del área: no hay Δ.
- **Profundidad:** exhaustiva. **Verificación en ejecución:** no se hizo (ver «Pendiente de verificar en ejecución»).

Lo que se comprobó y está bien (detalle en «Puntos fuertes»): ortografía y acentos en todos los textos leídos; signos de apertura en las preguntas; «» en español y “ ” en inglés; tuteo uniforme; unidades con espacio; los dos idiomas de cada confirmación dicen lo mismo; no hay textos fijos en español sin traducir en el código (los que aparecen por búsqueda están dentro de `T(…)` multilínea).

Ya registrado y no repetido: «Finalizar» frente a «Cerrar» para procesos (P-06-13).

## Hallazgos

### P-10-01 · «Arranque» significa dos cosas en la app, y el botón de Servicios usa el mismo nombre que la sección
**Área:** Redacción · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `src/Timonel/Pages/ServicesPage.xaml:64` (botón) y `:120` (cabecera de columna); `src/Timonel.Core/ViewModels/ServicesViewModel.cs:93` y `:205`; `src/Timonel.Core/ViewModels/ServiceMessages.cs:36`. Frente a `src/Timonel/Pages/StartupPage.xaml:22` (sección).
**Estado:** nuevo
**Problema:**
- «Arranque» es la sección de programas que se abren al iniciar sesión (`StartupPage.xaml:22`, `Es='Arranque', En='Startup'`).
- En Servicios, «Arranque» es el modo de inicio de un servicio: el botón de `ServicesPage.xaml:64` (`Es='Arranque', En='Startup'`) abre un menú con Con Windows, Manual y Deshabilitado; la cabecera de columna de `ServicesPage.xaml:120` dice lo mismo; `ServicesViewModel.cs:93` lo usa en el nombre accesible («arranque»); `ServicesViewModel.cs:205` dice «Cambiando el arranque de…»; `ServiceMessages.cs:36` dice «Cambia antes su arranque a Manual».
- Además, iniciar un servicio se llama «Arrancar» (`ServicesPage.xaml:47`). Son tres usos próximos de la misma palabra para cosas distintas.
- Lo que en Arranque es «Desactivar» (`StartupPage.xaml:39`) en Servicios es «Deshabilitar» (`ServicesPage.xaml.cs:138` y `:142`) y «Deshabilitado» (`ServiceMessages.cs:18`). La diferencia de sentido es correcta (en Servicios el servicio no puede arrancar nunca; en Arranque solo deja de abrirse al iniciar sesión) y los textos la explican, pero el nombre compartido no ayuda.
**Impacto:** quien quiere cambiar qué se abre al iniciar sesión puede entrar en Servicios por «Arranque», y al revés. No hay pérdida de datos: el riesgo es elegir mal. La confirmación de `ServicesPage.xaml.cs:135-142` aclara el efecto de deshabilitar, así que la consecuencia es baja.
**Evidencia:** lectura de los `Es=` de `ServicesPage.xaml`, `StartupPage.xaml` y de los textos de `ServicesViewModel.cs`, `ServiceMessages.cs`, búsqueda de «arranque», «Arrancar», «Deshabilitar» y «Desactivar» en `src/`.
**Solución propuesta:** en Servicios, llamar «Tipo de inicio» (EN «Startup type», el nombre que muestra `services.msc`) al botón y a la cabecera (`ServicesPage.xaml:64` y `:120`); en `ServiceMessages.cs:36` poner «cambia antes su tipo de inicio a Manual»; en `ServicesViewModel.cs:205` poner «Cambiando el tipo de inicio de…» / «Changing the startup type of…». Dejar «Arranque» solo para la sección. «Modo de inicio» también sirve; comprobar en ejecución qué nombre usa `services.msc` en español antes de elegir.
**Criterio de aceptación:** en Servicios no aparece «Arranque» como modo; la sección se sigue llamando Arranque; ES y EN dicen lo mismo en los cuatro sitios.

### P-10-02 · La confirmación de borrar datos al desinstalar no nombra los cambios de servicios que se pueden deshacer
**Área:** Redacción · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `installer/installer.iss:78-79` (mensaje `DeleteData`), y su uso en `installer/installer.iss:58-61`.
**Estado:** nuevo
**Problema:** el texto dice «¿Borrar también tus ajustes y tus historiales de Timonel?» (ES) y «Delete your Timonel settings and history too?» (EN). Borra `%LocalAppData%\Timonel` entero (`installer.iss:58-61`), que incluye `services.json`: los cambios de tipo de inicio de servicios que Timonel puede deshacer desde Servicios (`AppServices.cs:66`, `ServicesViewModel.cs:133`, `ServiceChangesDialog`). Ninguno de los dos idiomas lo menciona. Los dos idiomas coinciden entre sí; el problema es lo que callan.
**Impacto:** quien responde «sí» pierde la lista para deshacer esos cambios. Los servicios se quedan como los dejó Timonel (por ejemplo, Deshabilitado) y ya no se pueden revertir desde la app. Se pueden revertir a mano en `services.msc`, por lo que la consecuencia es acotada.
**Evidencia:** `installer.iss:78-79` y `:58-61`; `AppServices.cs:66` (`services.json` con `ServiceChange`); `ServicesPage.xaml.cs` (botón «Deshacer cambios»).
**Solución propuesta:** ES: «¿Borrar también tus ajustes, tus historiales y los cambios de servicios que podías deshacer desde Timonel?». EN: «Delete your settings, your history, and the service changes you could undo from Timonel?». Mantener `%n%nEstán en:%n%1`.
**Criterio de aceptación:** el texto menciona los cambios de servicios en los dos idiomas; `installer/test.ps1` sigue pasando (el mensaje no se muestra en modo silencioso).

### P-10-03 · «No se pudo con X» no es una frase natural en español
**Área:** Redacción · **Severidad:** Bajo · **Confianza:** Media · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `src/Timonel.Core/ViewModels/ProgramWorker.cs:186` y `:187`.
**Estado:** nuevo
**Problema:** `T($"No se pudo con {failed[0]}: el motivo está en su fila.", $"{failed[0]} failed: its row says why.")` y `T($"No se pudo con {List(failed)}: el motivo de cada uno está en su fila.", …)`. «No se pudo con» solo se entiende como «no pudo con» (no pudo manejar), y aquí significa «falló la actualización, instalación o desinstalación de X». El inglés («X failed») está bien.
**Impacto:** un mensaje que debe decir qué pasó se lee con dificultad en español. Sin consecuencia de datos.
**Evidencia:** lectura de `ProgramWorker.cs:183-191`; el texto aparece en el resumen de un trabajo de Programas.
**Solución propuesta:** ES: `Falló {X}: el motivo está en su fila.` y, para varios, `Fallaron {lista}: el motivo de cada uno está en su fila.` EN sin cambios.
**Criterio de aceptación:** un fallo con uno y con varios programas muestra la frase nueva en ES, y el EN no cambia.

## Propuestas

Ninguna.

## Hipótesis por verificar

Ninguna adicional. Los posibles problemas de terminología que quedan a la vista (por ejemplo, «Parar» para medir consumo y «Detener» para servicios) son distintos conceptos y no se anotan.

## Pendiente de verificar en ejecución

- **Textos de error de winget** (`src/Timonel.Core/Programs/Winget.cs:160-188`): verlos en la pestaña Programas con un caso real, para comprobar que la traducción se entiende y que cabe.
- **Textos largos en inglés** en diálogos de ancho fijo (`HiddenUpdatesDialog.xaml:15`, `LeftoversDialog.xaml:18`, `ProtectedDialog.xaml:14`): comprobar que no se cortan a 380 px.
- **Nombre del tipo de inicio** que usa `services.msc` en español, antes de aplicar P-10-01.
- **Menús de la bandeja** (`src/Timonel/Shell/Notifier.cs:133-135`): «Abrir Timonel» y «Salir» en los dos idiomas.
- **Tecla Supr** en el menú (`src/Timonel/Pages/ProcessesPage.xaml.cs:287`, «Supr»/«Del»): comprobar que la etiqueta aparece donde se espera.

## Para otras áreas

- **Área 2 (seguridad):** el valor de un argumento desconocido de la línea de comandos se guarda en `history.json` y se muestra en «Historial de cierres» (`src/Timonel.Core/Processes/ProcessKiller.cs:75` y `:95`, `src/Timonel/Dialogs/HistoryDialog.xaml.cs:30-31`). La parte documental está en P-11-01 (área 11); el dato guardado es un asunto de código.

## Puntos fuertes

- **Textos bilingües en la misma línea**, con `TextsTests` (`tests/Timonel.Tests/TextsTests.cs`) que ya comprueba que no haya textos en un solo idioma en C# ni en XAML, y que los pares coinciden en puntuación y valores. La regla de CONTEXT.md se cumple en el código revisado.
- **Confirmaciones con paridad**: las de cerrar procesos (`CloseMessages.cs`), servicios (`ServicesPage.xaml.cs`), limpieza (`TemporaryPage.xaml.cs`), archivos grandes (`LargeFilesPage.xaml.cs`), desinstalar (`InstalledPage.xaml.cs`), actualizar (`UpdatesPage.xaml.cs`) e instalar (`CataloguePage.xaml.cs`) dicen lo mismo en los dos idiomas, incluida la advertencia de que no va a la papelera o de que lo no guardado se pierde.
- **Plurales** resueltos con cuidado (`LargeFilesViewModel.cs:160-167`, `CleanupViewModel.cs`, `ProgramWorker.cs:191-197`): «1 archivo» y «N archivos», concordancia de género («Conectada», «Cerrada», «Desconocida»).
- **Ortografía y acentos** en las 679 palabras revisadas, incluidas «ciérralo», «finalízalos», «quítales», «detén», «vacíala», «descárgala», «Mayús», «caché».
- **Comillas y signos**: «» en español (`InstalledViewModel.cs:153`, `ServicesPage.xaml.cs:140`) y “ ” en inglés; ¿? en todas las preguntas; puntos suspensivos «…» en los textos de espera; espacio antes de «%» (`Format.cs:12`).
- **Tuteo uniforme** en todo el texto de interfaz, documentación y mensajes del instalador.
- **Unidades y formatos**: «100 MB» con espacio en todo el código.
- **Instalador bilingüe** (`installer/installer.iss:67-79`): cada mensaje tiene su par `es.`/`en.`, con la misma estructura.

## Para escalar

- **Revisión de inglés por hablante nativo** de los textos largos (los de tooltips, diálogos y los dos instaladores). Esta pasada revisó corrección y paridad, no el tono ni la naturalidad.

## Qué se revisó y qué no

- **Revisado entero:** los 295 `T(…)` de C#, los 214 `Es=` de XAML (listados completos), `installer/installer.iss`, `README.md`, `CHANGELOG.md`, `CHANGELOG.en.md`, `CONTEXT.md`, `ROADMAP.md`, `CLAUDE.md`, las cabeceras de los `.ps1`.
- **Por muestra:** cuerpos de ViewModels y páginas (solo los bloques con texto); `TextsTests.cs` (nombres y criterios).
- **No abierto:** `bin/`, `obj/`, `installer/Output/`, `LICENSE`, `installer/license.*.txt`, `THIRD-PARTY-NOTICES.txt` (excluidos por el encargo); `release.ps1` y `tools/measure.ps1` completos (solo cabeceras).
- **No se ejecutó** nada del proyecto; la ortografía de los textos que solo se ven en ejecución queda en «Pendiente de verificar en ejecución».

## Modelo real con el que trabajaste

Haiku 5.5 (`claude-haiku-5-5`), esfuerzo medium, según el encargo y el entorno de esta sesión.

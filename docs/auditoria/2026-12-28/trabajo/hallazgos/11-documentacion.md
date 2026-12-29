# Área 11 · Documentación · hallazgos provisionales

**Revisado:** se leyeron enteros `README.md` (108 líneas), `CONTEXT.md` (167), `ROADMAP.md` (88), `CHANGELOG.md` y `CHANGELOG.en.md` (41 cada uno), `CLAUDE.md` (12), `installer/installer.iss` (completo) y las cabeceras de `verify.ps1`, `release.ps1`, `installer/build.ps1`, `installer/test.ps1`, `tools/measure.ps1`, `tools/run-hidden.ps1` y `tools/new-icon.ps1`. Se comprobaron contra el código, con búsqueda y lectura de las piezas citadas: identificadores de CONTEXT (`Sections`, `ProcessKiller.Close`, `CloseDevelopment`, `ServiceCommand.Parse`, `ProgramOrder.Parse`, `AppRelease.Parse`, `Notifier.Ending`, `IsKept`, `SingleInstance`, `DialogGate`, `Heartbeat`, `ServiceWorker`, `MeterWorker`, `Gpus_HaveSensibleFigures`, `TextsTests`…), variables de entorno (`TIMONEL_*`), rutas de datos, valores por defecto de `AppSettings`, comandos de la tabla de desarrollo, y el historial git (etiquetas `v0.1.0`, `v0.2.0`, `v0.3.0` y sus fechas). Por muestra: el resto de comentarios `///` (se leyeron solo los que afirman algo absoluto: «nunca», «siempre», «solo»). No se abrieron los archivos de prueba completos ni `bin/`, `obj/`, `LICENSE` ni `THIRD-PARTY-NOTICES.txt`. Un comando de `git` fue bloqueado por el guardia de la skill (`git tag`); las etiquetas se leyeron de `git log --decorate`.

**Herramientas ejecutadas:** `grep` (Git Bash), `git log --decorate` y `git show <commit> --stat` (solo lectura). Sin ejecución de la app ni del proyecto. Sin compilar.

**Modelo:** Haiku 5.5 (`claude-haiku-5-5`) · esfuerzo: medium (encargo).

## Resumen y cobertura

- **Hallazgos abiertos:** 0 Crítico · 0 Alto · 1 Medio · 10 Bajo.
- **Propuestas (Tier 4):** ninguna.
- **Puntuación:** **8,5 (solo estática)**. Parte de 10, resta 0,5 (Medio) + 10 × 0,1 (Bajo) = 8,4 y redondea a medio punto. Sin topes. Primera auditoría del área: no hay Δ.
- **Profundidad:** exhaustiva. **Verificación en ejecución:** no se hizo (ver «Pendiente de verificar en ejecución»).

Cobertura por lo pedido en el encargo:
- **README:** qué hace cada sección, la tabla de comandos (todos los archivos y parámetros existen: `verify.ps1 -Full`, `tools/measure.ps1`, `tools/new-icon.ps1`, `installer/build.ps1`, `installer/test.ps1`, `release.ps1 -Version -DryRun`), requisitos (Windows 10 19041 coincide con `installer.iss:57`), enlaces internos (todos existen), «En construcción», «Lo que Timonel lee de tus procesos» y «Lo que Timonel pide a internet» (P-11-01 y P-11-02). Las dos pistas que pidió el encargo: `history.json` (P-11-01) y la fila de UI tests (P-11-03).
- **CONTEXT:** se comprobaron todos los identificadores y las reglas con código, salvo las ya registradas (P-01-03, P-02-03, P-02-04, P-02-06). Encontré tres reglas que no describen el código (P-11-04, P-11-05 y P-11-06) y un comentario que contradice al código (P-11-07).
- **CHANGELOG:** las fechas y versiones coinciden con las etiquetas (`v0.1.0` en `9a0445c`, `v0.2.0` en `500de2d`, `v0.3.0` en `db4c73d`; todas del 2026-12-28); los dos idiomas cuentan lo mismo (P-11-08 trata lo que falta); una afirmación de 0.2.0 no encaja con su commit (ver «Hipótesis»).
- **ROADMAP:** coherencia interna y con el CHANGELOG: sin hallazgos. La tabla de costes no se tocó.
- **Lo que le falta a quien llega de fuera:** P-11-09, P-11-10 y P-11-11. La forma de avisar de un problema de seguridad queda en el área 12 y no se repite.

## Hallazgos

### P-11-01 · El README avisa de que un valor de la línea de comandos puede enseñarse como script, pero no de que además queda en `history.json`
**Área:** Documentación · **Severidad:** Medio · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `README.md:53-56` («Lo que Timonel lee de tus procesos»). Lo que omite: `src/Timonel.Core/Processes/ProcessKiller.cs:75` y `:95`; `src/Timonel.Core/Processes/ProcessSnapshot.cs:44`; `src/Timonel.Core/Processes/CloseHistory.cs:24`; `src/Timonel/Shell/AppServices.cs:56`; `src/Timonel/Dialogs/HistoryDialog.xaml.cs:30-31`.
**Estado:** nuevo
**Problema:** el README dice: «La línea entera no se enseña ni se guarda, porque puede llevar claves. Una excepción que no se puede evitar: en `node --token abc server.js`, con una opción que Timonel no conoce y su valor aparte, se enseñaría `abc` como script.» El código guarda, en `history.json` y para cada cierre, la etiqueta del proceso (`ProcessSnapshot.Label`, que es «proyecto · script»). Con el caso del README, esa etiqueta incluye `abc`. Pasa siempre en los cierres en lote, con el atajo y con Auto-Kill; al cerrar a mano, solo si es un único proceso (`ProcessKiller.cs:33`). El diálogo «Historial de cierres» la muestra después por su nombre (`HistoryDialog.xaml.cs:30-31`, `record.Name`).
**Impacto:** el valor que el README presenta como algo que solo se enseña queda escrito en texto plano en `%LocalAppData%\Timonel\history.json`, y sigue visible en el historial aunque el proceso ya no exista. El README no se contradice, porque habla de la línea entera; le falta decir esto. El historial guarda 200 entradas como mucho, no sale del equipo y se puede vaciar.
**Evidencia:** lectura de `ProcessKiller.cs:33` (`name = first.Label`), `:75` (`new CloseRecord(…, name, …)`), `:95` (`new CloseRecord(…, process.Label, …)`), `CloseHistory.cs:24` (el registro) y `AppServices.cs:56` (archivo `history.json`). No se ejecutó: la traza es de lectura, con alta confianza porque no hay otra lectura posible del código.
**Solución propuesta:** en `README.md:55-56`, decir dónde queda: «…se enseñaría `abc` como script, y ese nombre se guarda en `history.json`, que muestra «Historial de cierres». Con `--token=abc` no pasa.» Si el autor prefiere que el valor no se guarde, la corrección es de código (área 2; ver «Para otras áreas»), y el README se actualiza después.
**Criterio de aceptación:** el README dice que el valor queda en `history.json` (o deja de ser cierto tras el cambio de código). Un revisor que lea el README sabe qué queda en disco.

### P-11-02 · El README dice que, fuera de Programas, winget no se consulta, y el aviso de actualizaciones sí lo hace
**Área:** Documentación · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `README.md:60-62` («Lo que Timonel pide a internet»: «Lo demás lo hace winget, cuando usas Programas.»). Lo que contradice: `src/Timonel/Pages/SettingsPage.xaml:332` (texto de «Avisar de las actualizaciones»: «Pregunta a winget una vez al día…») y `src/Timonel/Shell/UpdateReminder.cs` (el reloj que lo lanza, también minimizado).
**Estado:** nuevo
**Problema:** con «Avisar de las actualizaciones» encendido, winget se consulta una vez al día aunque no se haya abierto Programas, y también con la ventana minimizada o en la bandeja.
**Impacto:** una persona que confía en que winget solo habla cuando abre Programas no se espera esa consulta de fondo. Está apagado por defecto y la opción lo dice en Ajustes, así que la consecuencia es acotada.
**Evidencia:** `SettingsPage.xaml:332`; `UpdateReminder.cs:32-36` (el temporizador llama a `watch.CheckAsync()` y a `app.CheckAutomaticallyAsync()`); `AppSettings.cs:80` (`NotifyUpdates`, por defecto `false`).
**Solución propuesta:** en `README.md:62`: «Lo demás lo hace winget: cuando usas Programas, y una vez al día si enciendes «Avisar de las actualizaciones» en Ajustes.»
**Criterio de aceptación:** el README nombra las dos vías por las que se consulta winget.

### P-11-03 · Las filas de los UI tests no dicen que las ventanas aparecen en el escritorio del usuario ni que el comando es seguro solo en Debug
**Área:** Documentación · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `README.md:92` («Lo mismo, y además abrir la app y recorrerla», para `.\verify.ps1 -Full`) y `README.md:93` («Ver las ventanas mientras corren los UI tests», para `dotnet test tests\Timonel.UiTests`).
**Estado:** nuevo
**Problema:**
- La fila 92 dice que `-Full` «abre la app y la recorre». `verify.ps1:5-7` dice que los UI tests corren en un escritorio aparte, «no se ven, no quitan el foco y no mueven el ratón». La app se abre, pero no se ve.
- La fila 93 no avisa de que, con la ventana visible, la app ocupa el escritorio y mueve el foco mientras corre. No avisa tampoco de que las protecciones de prueba (`TIMONEL_WINGET` y `TIMONEL_REGISTRY`) solo existen en Debug (`AppServices.cs:114`, `:127`, `:170`). `dotnet test` usa Debug por defecto, así que la fila es segura tal como está escrita. Pero con `-c Release` la app ignora esas variables y usaría el winget y el registro reales. El README no propone `-c Release`, y el riesgo viene de la configuración de quien lo lance: es el hallazgo P-08-01 (área 8). Este hallazgo es la falta de la advertencia en la documentación.
**Impacto:** quien lee la fila 92 espera ver la app, y la fila 93 no le avisa de que mientras corren los tests no debe usar el equipo. Consecuencia baja, porque la fila por defecto es segura.
**Evidencia:** `verify.ps1:5-7`; `AppServices.cs:114`, `:127`, `:170` (guardas `#if DEBUG`); `tools/run-hidden.ps1:6-7` (el escritorio aparte y «para ver las ventanas, se ejecuta sin este script»).
**Solución propuesta:** `README.md:92`: «Lo mismo, y además los UI tests, en un escritorio aparte (no se ven las ventanas).» `README.md:93`: añadir: «Las ventanas aparecen en tu escritorio y mueven el foco mientras corren: no uses el equipo. Lánzalo en Debug (el por defecto): solo entonces usa un winget y un registro de prueba.»
**Criterio de aceptación:** las dos filas dicen qué se ve y qué no, y la de la ventana advierte de Debug.

### P-11-04 · CONTEXT dice que el aviso de versiones nuevas está apagado en la práctica, pero viene encendido y corre minimizado
**Área:** Documentación · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `CONTEXT.md:85-87` («Las excepciones vienen apagadas: `DevelopmentWatch` (Auto-Kill y Zombie Finder) y `UpdateReminder`, que pregunta a winget una vez al día.»). Lo que contradice: `src/Timonel.Core/Storage/AppSettings.cs:33` (`CheckForNewVersion = true`); `src/Timonel/Shell/UpdateReminder.cs:51-55`; `src/Timonel.Core/ViewModels/AppUpdateViewModel.cs:47-49`. Y lo que dice CONTEXT en otro sitio: `CONTEXT.md:162` («Avisar de versiones nuevas viene encendido»).
**Estado:** nuevo
**Problema:** `UpdateReminder` se para solo si están apagados los dos avisos (`NotifyUpdates` y `CheckForNewVersion`). Con los valores por defecto, `CheckForNewVersion` está encendido, y el temporizador llama a `app.CheckAutomaticallyAsync()` cada hora, también con la ventana minimizada: consulta GitHub una vez al día. CONTEXT lo presenta como una excepción apagada y, en la misma sección, dice que está encendido.
**Impacto:** quien mantiene el código (o usa CONTEXT para revisarlo) cree que no hay ninguna consulta de fondo por defecto, y no es así. Hace que una revisión de «nada trabaja minimizado» dé una conclusión falsa.
**Evidencia:** `AppSettings.cs:33`; `UpdateReminder.cs:32-36` (`_timer.Tick` llama a `CheckAutomaticallyAsync`) y `:51-55`; `AppUpdateViewModel.cs:49` (sale si `!settings.CheckForNewVersion`).
**Solución propuesta:** en `CONTEXT.md:86-87`: «Las excepciones apagadas por defecto son `DevelopmentWatch` (Auto-Kill y Zombie Finder) y la consulta de winget de `UpdateReminder` (`NotifyUpdates`). La consulta a GitHub de `UpdateReminder` (`CheckForNewVersion`) viene encendida y también corre minimizada: una vez al día.»
**Criterio de aceptación:** CONTEXT no dice que `UpdateReminder` está apagado por defecto, y coincide con `AppSettings.cs:33`.

### P-11-05 · CONTEXT y el instalador dicen que Timonel «se vuelve a abrir como administrador», pero solo se eleva un proceso auxiliar
**Área:** Documentación · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `CONTEXT.md:104-105` («Timonel se instala en Program Files. Se vuelve a abrir a sí mismo como administrador, y en una carpeta del usuario cualquier programa podría cambiarle el ejecutable antes.»); `installer/installer.iss:34` (el mismo argumento en un comentario). Lo que contradice: `CONTEXT.md:44` («Sin administrador por defecto. La app corre como el usuario.») y `src/Timonel.Native/Elevation.cs:25-28` y `:54` (lanza `Environment.ProcessPath` con `runas`).
**Estado:** nuevo
**Problema:** Timonel nunca se eleva. Lanza su propio ejecutable como proceso auxiliar con `runas` (`ServiceWorker`, el cierre elevado y el winget elevado), como dice el propio CONTEXT en `:44-46`. La frase de `:104-105` y del comentario de `installer.iss:34` describe otra cosa.
**Impacto:** quien lee la razón de Program Files cree que la app entera corre con permisos de administrador, y eso cambia cómo se evalúa lo que cada parte puede tocar. El razonamiento de fondo (que un programa de una carpeta de usuario podría cambiar el ejecutable que luego se ejecuta elevado) sigue siendo válido.
**Evidencia:** `Elevation.cs:25-28` (`Verb = asAdministrator ? "runas" : ""` sobre `Environment.ProcessPath`), `:54` (`start.Verb = "runas"`); `CONTEXT.md:44-46`.
**Solución propuesta:** en `CONTEXT.md:104-105`: «Timonel se instala en Program Files. Los procesos que necesitan permisos son el mismo ejecutable lanzado como administrador (`ServiceWorker`, cierre elevado, winget elevado); la app no se eleva. Por eso el ejecutable no puede estar en una carpeta del usuario, donde cualquier programa podría cambiarlo antes.» Igual en `installer.iss:34`.
**Criterio de aceptación:** ni CONTEXT ni el instalador dicen que la app se abre como administrador.

### P-11-06 · CONTEXT enumera menos archivos de datos y menos variables de entorno de las que usa el código
**Área:** Documentación · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `CONTEXT.md:17-19` (lista de datos en `%LocalAppData%\Timonel`, y `TIMONEL_DATA`); `CONTEXT.md:58` y `:83` (`TIMONEL_REGISTRY` y `TIMONEL_WINGET`). Lo que falta: `src/Timonel/Shell/AppServices.cs:148` (carpeta `update`), `:137` (`TIMONEL_TRAFFIC`, en `#if DEBUG` línea 136) y `:152` (`TIMONEL_RELEASES`, en `#if DEBUG` línea 149).
**Estado:** nuevo
**Problema:**
- La lista de datos omite la carpeta `update`, donde se guarda el instalador descargado de la actualización (`AppServices.cs:148`). Su problema (el archivo se queda cogido) está en P-02-04, y no se repite aquí; esto es solo que la carpeta no aparece en la lista.
- El código usa cinco variables `TIMONEL_*`: `TIMONEL_DATA`, `TIMONEL_REGISTRY`, `TIMONEL_WINGET`, `TIMONEL_TRAFFIC` y `TIMONEL_RELEASES`. CONTEXT documenta tres. Faltan `TIMONEL_TRAFFIC` (medidor de red de mentira) y `TIMONEL_RELEASES` (carpeta que hace de GitHub). Las dos solo existen en Debug.
**Impacto:** quien prepara los UI tests o una prueba propia no sabe que hay dos hooks más, y puede pensar que la red de la app no se puede simular. Sin consecuencia en el uso normal.
**Evidencia:** `grep -rhoE "TIMONEL_[A-Z_]+" src tests` (las cinco variables, con su número de apariciones); `AppServices.cs:136-137`, `:148-152`.
**Solución propuesta:** en `CONTEXT.md:17-19`, añadir «y la carpeta `update` (la descarga de una versión nueva)». En `CONTEXT.md:58` o en una línea nueva: «Los UI tests usan además `TIMONEL_TRAFFIC` (medidor de red de prueba) y `TIMONEL_RELEASES` (carpeta que hace de GitHub); las cuatro variables de prueba solo existen en Debug.»
**Criterio de aceptación:** CONTEXT lista las cinco variables y la carpeta `update`, con la nota de Debug.

### P-11-07 · El comentario de `CrashLog` dice que nunca sobrescribe, y el código reescribe el archivo al pasar de 256 KB
**Área:** Documentación · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `src/Timonel/Shell/CrashLog.cs:6` (`/// … Añade; nunca sobrescribe.`). Lo que contradice: `CrashLog.cs:9` (`MaxBytes = 256 * 1024`), `:22-27` (si el archivo pasa de ese tamaño, lo reescribe con la mitad más reciente).
**Estado:** nuevo
**Problema:** el propio método, dos líneas más abajo, dice «Se conserva la mitad más reciente». Son dos comentarios que no se pueden leer a la vez.
**Impacto:** quien revisa la política de registros de fallos cree que el archivo solo crece. Al pasar de 256 KB se pierde la mitad más antigua sin aviso. Consecuencia baja: el registro es de diagnóstico y el tamaño está limitado a propósito.
**Evidencia:** `CrashLog.cs:6`, `:9`, `:22-27`.
**Solución propuesta:** `CrashLog.cs:6`: «/// Registro de fallos no controlados, en <c>%LocalAppData%\Timonel\crash.log</c>. Añade; si pasa de 256 KB, conserva solo la mitad más reciente.»
**Criterio de aceptación:** el resumen de la clase dice lo mismo que el código.

### P-11-08 · El CHANGELOG de la 0.1.0 deja fuera funciones que el README presenta como «Qué hace ya»
**Área:** Documentación · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `CHANGELOG.md:28-40` (sección `[0.1.0]`) y `CHANGELOG.en.md:28-39` (idem en inglés). Lo que falta, según `README.md:21-23`, `:17-18`, `:30-33` y `:39-40`: el **Zombie Finder**, el **Auto-Kill** y el **atajo global**; el **historial de cierres** y el de actualizaciones; cerrar **procesos elevados o de otros usuarios** (fase 8); **Detalles y Usuarios** (fase 6b); **abrirse con Windows** (fase 7c; solo se menciona de pasada como «puede quedarse junto al reloj»); el **permiso único** y la **instalación en silencio**; el **aviso de actualizaciones** de programas, que es distinto del de Timonel (la línea de Timonel sí aparece).
**Estado:** nuevo
**Problema:** la 0.1.0 incluye todo lo que hay hasta la fase 11 (la etiqueta `v0.1.0` está en `9a0445c`, después de la fase 11). La lista de cambios de esa versión describe la app como si tuviera menos funciones de las que trae. El encargo pide que lo que nota el usuario esté: aquí faltan varias cosas que sí notará.
**Impacto:** quien lee el CHANGELOG para decidir si actualizar o qué probar no se entera de las funciones de automatización ni de los cierres elevados. No hay riesgo de uso.
**Evidencia:** `git log --decorate` (`9a0445c` es `tag: v0.1.0`, con los commits de las fases 1-11 por debajo); `README.md` «Qué hace ya».
**Solución propuesta:** ampliar la lista de 0.1.0 con una línea por función que falte, en los dos idiomas. Como mínimo: «Zombie Finder, Auto-Kill y atajo global, apagados de fábrica», «Historial de cierres», «Cierre de procesos elevados o de otros usuarios, con permiso», «Abrirse con Windows», «Aviso de actualizaciones de programas (apagado de fábrica)». Mantener la frase «La primera versión de Timonel».
**Criterio de aceptación:** cada línea de «Qué hace ya» que se entregó en 0.1.0 aparece en el CHANGELOG, en los dos idiomas.

### P-11-09 · Quien tiene un fallo no sabe dónde avisar ni qué archivo mirar
**Área:** Documentación · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `README.md` (no contiene ningún enlace a incidencias ni menciona el registro de fallos). Existen: `installer/installer.iss:43` (`AppSupportURL={#Url}/issues`), `src/Timonel/Shell/CrashLog.cs:6` y `:13` (`%LocalAppData%\Timonel\crash.log`).
**Estado:** nuevo
**Problema:** el instalador enlaza «Soporte» a las incidencias de GitHub, y la app guarda los fallos no controlados en `crash.log`, pero el README no dice ninguna de las dos cosas. Quien llega desde el README no sabe dónde avisar de un error ni qué adjuntar.
**Impacto:** los fallos llegan menos, o llegan sin el registro que los explica. Consecuencia de soporte, no de uso.
**Evidencia:** `installer.iss:43`; `CrashLog.cs:6`, `:13`; búsqueda de `issues`, `crash.log` y «incidencia» en `README.md`: sin resultados.
**Solución propuesta:** en el README, después de «Instalar» o al final de «Desarrollo», una sección corta: «**Si algo falla.** Avisa en las [incidencias de GitHub](https://github.com/xfiberex/Timonel/issues). Si Timonel se cierra solo, el detalle está en `%LocalAppData%\Timonel\crash.log`; adjúntalo a la incidencia, sin líneas que no quieras compartir. Los problemas de seguridad se tratan aparte (ver el área 12 de la auditoría).» Quitar la última frase cuando el área 12 tenga su propia pauta publicada.
**Criterio de aceptación:** el README enlaza las incidencias y nombra `crash.log`.

### P-11-10 · El README no explica cómo desinstalar, dónde quedan los datos ni cómo actualizar desde dentro
**Área:** Documentación · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `README.md:64-74` («Instalar»), sin sección de desinstalación ni de datos. Lo que existe y no se dice: `installer/installer.iss:78-79` (el desinstalador pregunta si se borran los ajustes y los historiales), `installer.iss:58-61` (la carpeta de datos está en `%LocalAppData%\Timonel`), `src/Timonel/Pages/SettingsPage.xaml:371-376` (botones «Buscar versión nueva» y «Actualizar» en Ajustes → Acerca de).
**Estado:** nuevo
**Problema:** el README explica cómo instalar y no cómo quitar ni cómo actualizar. Tampoco dice que los datos (ajustes, historiales, lista de cierres, `crash.log`) quedan en `%LocalAppData%\Timonel` al desinstalar, salvo que se confirme el borrado.
**Impacto:** quien quiere quitar Timonel no sabe si quedan rastros, y quien quiere actualizar puede volver a la página de descargas en lugar de usar el botón de la app. Consecuencia baja: el desinstalador ya pregunta, y el botón está en la app.
**Evidencia:** `installer.iss:78-79` y `:58-61`; `SettingsPage.xaml:371-376`; el README no contiene «desinstal», «datos», «actualizar» ni «Ajustes → Acerca de» en las secciones de instalación.
**Solución propuesta:** tres frases bajo «Instalar»: «**Actualizar.** En Ajustes, «Buscar versión nueva» y «Actualizar»: Timonel descarga la versión, la comprueba y se reabre. **Desinstalar.** Desde Aplicaciones de Windows, como cualquier programa; el desinstalador pregunta si se borran también tus ajustes e historiales, que están en `%LocalAppData%\Timonel`.»
**Criterio de aceptación:** el README dice cómo actualizar, cómo desinstalar y dónde quedan los datos.

### P-11-11 · Dos frases del README no dicen lo que hace la app: el idioma se aplica al reabrir, y la lista guardada lleva también el nombre
**Área:** Documentación · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `README.md:47` y `README.md:34-35`. En detalle:
- `README.md:47` («Sigue el idioma de Windows, y se puede cambiar en Ajustes.»). Lo que falta: `src/Timonel/Pages/SettingsPage.xaml:41` («El cambio se aplica al volver a abrir Timonel.») y `CONTEXT.md:154` (decisión «El idioma se aplica al volver a abrir»).
- `README.md:34-35` («Es el formato de `winget export`.»). Lo que matiza: `CONTEXT.md:141` («Listas en el formato de `winget export`, con el nombre añadido»).
**Estado:** nuevo
**Problema:** el README omite que el cambio de idioma no se nota hasta reabrir. Y dice que la lista es el formato de `winget export`, cuando además lleva un campo con el nombre del programa, que `winget` ignora.
**Impacto:** quien cambia el idioma y no ve nada cree que no funciona. Quien usa la lista con `winget import` no tiene problema (ignora el campo), así que la consecuencia es de expectativas.
**Evidencia:** `SettingsPage.xaml:41`; `CONTEXT.md:141`, `:154`.
**Solución propuesta:** `README.md:47`: «…y se puede cambiar en Ajustes; se aplica al volver a abrir Timonel.». `README.md:34-35`: «Es el formato de `winget export`, con un campo de nombre más que `winget` ignora.»
**Criterio de aceptación:** el README dice cuándo se aplica el idioma y qué lleva la lista.

## Propuestas

Ninguna. Las carencias de documentación que quedan (guía de contribución, idioma de las ADR) se anotan en «Hipótesis», porque ninguna resuelve una duda concreta hoy.

## Hipótesis por verificar

- **H-11-a · El CHANGELOG de 0.2.0 dice «si empezabas a medir con el teclado», pero el commit describe otro disparador** (`CHANGELOG.md:26`, `CHANGELOG.en.md:26`). `git show 4883bf6` (commit «la lista de Conexiones no se ordenaba al empezar a medir») dice que al pulsar «Medir consumo», el botón se desactivaba y el foco pasaba a la lista, y Timonel lo leía como uso con teclado. El disparador es pulsar el botón, con cualquier entrada, no solo el teclado. Confianza **Media**: la frase del CHANGELOG puede ser una simplificación. Para confirmarlo: leer `src/Timonel/Pages/ConnectionsPage.xaml` (cambio de `AllowFocusWhenDisabled`) y probar en ejecución con ratón y con teclado. Si se confirma, la frase sería «si pulsabas «Medir consumo»».
- **H-11-b · «En construcción» y «Lo que falta está en la hoja de ruta» (`README.md:7`).** `ROADMAP.md` tiene todas las fases marcadas como hechas y sus pendientes en «Pendiente dentro de lo ya hecho» y «Aplazado». La frase es verdadera en lo esencial, pero el banner puede dar a entender lo contrario. Es una decisión de tono del autor; no hay error de hecho.
- **H-11-c · No hay guía de contribución** (`CONTRIBUTING.md`). Para una app GPL pública, quien quiera aportar no sabe si se aceptan PRs ni qué criterios siguen. El README ya explica cómo compilar y verificar. Falta saber la política, que solo el autor puede escribir; no se propone por costumbre.
- **H-11-d · Las ADR no existen como carpeta.** La arquitectura y las decisiones están en `CONTEXT.md` (tabla de decisiones). Es una forma aceptada por el encargo («ADR o `CONTEXT.md`»). No hay duda concreta que resolver.

## Pendiente de verificar en ejecución

- **P-11-01:** abrir «Historial de cierres» tras cerrar un proceso de desarrollo cuyo script contenga un argumento desconocido con valor (`node --token abc server.js`), para confirmar que `abc` aparece en el historial y en `%LocalAppData%\Timonel\history.json`.
- **P-11-03:** ejecutar `.\verify.ps1 -Full` y confirmar que no aparece ninguna ventana; ejecutar `dotnet test tests\Timonel.UiTests` y ver que las ventanas aparecen y mueven el foco.
- **P-11-04:** con los ajustes por defecto y la ventana minimizada, comprobar en red (sin datos personales) que la app consulta GitHub una vez al día.
- **P-11-10:** desinstalar en un equipo de prueba y ver qué queda en `%LocalAppData%\Timonel` según la respuesta a la pregunta de borrar datos.
- **P-11-11:** cambiar el idioma en Ajustes y confirmar que el cambio se aplica al reabrir.
- **H-11-a:** reproducir el disparador de «Medir consumo» con ratón y con teclado.

## Para otras áreas

- **Área 2 (seguridad):** el valor de un argumento desconocido de la línea de comandos se guarda en claro en `history.json` (`src/Timonel.Core/Processes/ProcessKiller.cs:75` y `:95`, `CloseHistory.cs:24`). La decisión de guardarlo o no es de código; P-11-01 es solo la parte documental.
- **Área 8 (QA):** `-c Release` en la fila de UI tests (P-08-01). Ver P-11-03 para lo que el README debe decir mientras tanto.
- **Área 12 (seguridad y reporte de vulnerabilidades):** la forma de avisar de un problema de seguridad no se repite aquí (P-11-09 solo cubre los fallos normales).
- **Área 10 (redacción):** P-10-01 y P-10-02 de `10-redaccion.md` tocan los mismos textos de Servicios y del desinstalador que P-11-06 y P-11-10; su redacción debe coordinarse con estas propuestas.

## Puntos fuertes

- **Comandos y rutas del README**: todos los archivos y parámetros de la tabla existen (`verify.ps1 -Full`, `tools/measure.ps1`, `tools/new-icon.ps1`, `installer/build.ps1`, `installer/test.ps1`, `release.ps1 -Version -DryRun`).
- **Requisitos**: «Windows 10 (19041) u 11 de 64 bits» coincide con `installer.iss:57` (`MinVersion=10.0.19041`) y con `Directory.Build.props:17`.
- **Enlaces internos**: `CONTEXT.md`, `ROADMAP.md`, `LICENSE`, `LICENSE-EXCEPTION.md`, `THIRD-PARTY-NOTICES.txt` y `CHANGELOG.en.md` existen.
- **Valores por defecto**: `AutoKill`, `ZombieFinder`, `Hotkey`, `SinglePermission`, `NotifyUpdates` y `KeepInTray` vienen apagados (`AppSettings.cs`), como dice el README («apagado de fábrica»; «viene apagado»).
- **Lo que no pide Timonel**: «No envía nada tuyo» y «no instala nada sin que lo pidas» se cumplen con lo que se pudo leer (`AppUpdateViewModel.cs`, `release.ps1`, `AppRelease.cs`).
- **Identificadores de CONTEXT**: todos los nombres citados existen en el código (`Sections`, `ProcessKiller.Close`, `CloseDevelopment`, `ServiceCommand.Parse`, `ProgramOrder.Parse`, `AppRelease.Parse`, `Notifier.Ending`, `IsKept`, `SingleInstance`, `DialogGate`, `Heartbeat`, `ServiceWorker`, `MeterWorker`, `Gpus_HaveSensibleFigures`, `TextsTests`, `D3DKMTQueryStatistics`, `NtQuerySystemInformation`).
- **Reglas de CONTEXT sobre el cierre y el permiso**: «CloseDevelopment nunca pide permiso» se cumple (`ProcessKiller.cs:109-114`, usa el cierre no elevado).
- **CHANGELOG**: las fechas y versiones coinciden con las etiquetas; los dos idiomas cuentan lo mismo; los títulos `## [Sin publicar]` y `## [Unreleased]` coinciden con `release.ps1:61-62` y con `Get-Notes` (`release.ps1:77` (función `Get-Notes`)).
- **Notas de versión**: los títulos `## English` y `## Descarga / Download` de `release.ps1:182-186` coinciden con `AppRelease.cs:25`.
- **ROADMAP**: las fases 1-13 coinciden con los commits y con las etiquetas; la tabla de costes se declara histórica y se explica su equipo.
- **Scripts**: todos los `.ps1` tienen BOM (CLAUDE.md, «Los `.ps1` van con BOM»), y sus cabeceras describen lo que hacen.

## Para escalar

- **Decisión sobre guardar argumentos de la línea de comandos** (P-11-01): si el autor quiere que los valores de opciones desconocidas no se guarden, es un cambio de código del área 2 y de la lógica de `LaunchSummary`. Requiere criterio de producto, no solo de redacción.
- **Política de contribuciones** (H-11-c): decisión del autor.

## Qué se revisó y qué no

- **Revisado entero:** `README.md`, `CONTEXT.md`, `ROADMAP.md`, `CHANGELOG.md`, `CHANGELOG.en.md`, `CLAUDE.md`, `installer/installer.iss`.
- **Por muestra:** cabeceras de los `.ps1` (las 25 primeras líneas de cada uno); comentarios `///` con afirmaciones absolutas (`grep` de «nunca», «siempre», «solo»); los pasos de `release.ps1` solo en lo que afecta al CHANGELOG.
- **Consultado en el código:** identificadores de CONTEXT, variables `TIMONEL_*`, valores de `AppSettings`, rutas de datos, `history.json` y `CloseRecord`, `CrashLog`, `UpdateReminder`, `Elevation.cs`, `TextsTests.cs` (criterios).
- **No abierto:** `tests/**` completo (solo `TextsTests.cs`), `bin/`, `obj/`, `installer/Output/`, `LICENSE`, `THIRD-PARTY-NOTICES.txt`.
- **No se ejecutó** nada del proyecto; las trazas son de lectura. Lo que requiere la app corriendo está en «Pendiente de verificar en ejecución».
- **Sin API ni OpenAPI**: la app es de escritorio, no aplica.

## Modelo real con el que trabajaste

Haiku 5.5 (`claude-haiku-5-5`), esfuerzo medium, según el encargo y el entorno de esta sesión.

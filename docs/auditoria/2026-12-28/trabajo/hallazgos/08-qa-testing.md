# Área 08 · QA y testing · hallazgos provisionales

## Resumen y cobertura

La suite es buena: aserciones de comportamiento, fixtures contra Windows real con recursos propios, `FakeTime` en lugar de relojes y pruebas negativas para casi todas las reglas que protegen de pérdidas. No he encontrado ninguna ruta crítica completa sin ninguna prueba con consecuencia suficiente para ser Alto. Los huecos son de tres tipos: aislamiento de las pruebas de interfaz, reglas fijadas a medias y código de la capa WinUI o del canal de actualización que ninguna suite ejecuta.

Hallazgos: Crítico 0 · Alto 0 · Medio 5 · Bajo 3. Propuestas: 3. No hay medición de cobertura y no se estima ningún porcentaje.

Revisado: ver «Qué se revisó y qué no». Herramientas ejecutadas: ninguna de análisis ni suites (línea base: 512 unitarias y 57 de interfaz en verde, 0 omitidas). Solo lectura de código, `reg query` de `HKCU\Software\Timonel.Tests` (sin subclaves residuales) y listado de `%TEMP%` (sin carpetas `timonel-*` residuales). Skill de apoyo: `dotnet-test:test-anti-patterns`, solo como lista de comprobación.
Modelo: Sonnet 5.6 (`claude-sonnet-5-6`) · esfuerzo medium. Profundidad: exhaustiva. Verificación: estática.

## Mapa de riesgo

| Ruta crítica | Código | Pruebas que la cubren | Qué fallaría sin que nadie lo notara |
|---|---|---|---|
| Cierre de procesos (críticos, protegidos, PID reutilizado, lote sin permiso) | `ProcessGuard`, `ProcessKiller`, `AutoKill` | `ProcessesViewModelTests`, `ElevatedCloseTests`, `DevelopmentTests`, `NativeProcessTests`, UI `Processes`/`Development` | Que no se **guarden** los protegidos (P-08-03) |
| Cierre elevado | `CloseWorker`, `CloseCommand`, `ElevatedCloser` | `ElevatedCloseTests` (críticos, PID, encargo), UI `DeniedProcess_…` sin permiso | La rama `HostsEssential` de `CloseWorker` (P-08-07). UAC real: manual |
| Servicios | `ServiceRules`, `ServiceCommand`, `ServiceWorker`, `ServiceManager` | `ServicesTests` (rechazos, deshacer, reglas), UI `ServicesTests` | La ejecución real de `ServiceWorker` (`Configure`, `Restart`): exige administrador, manual |
| Arranque y tareas | `StartupList`, `LogonTasks` | `StartupTests` (registro de prueba, tarea real propia), UI `StartupTests` | Poco. Escritura en HKLM real: manual |
| Limpieza de temporales y cachés (irreversible) | `Cleaner`, `CleanupCategory` | `CleanupTests`, UI `CleanupTests` | La antigüedad mínima y dos de los tres `Blocker` (P-08-02) |
| Archivos grandes y papelera | `LargeFileFinder`, `RecycleBin` | `CleanupTests`, `CatalogueTests.RecycleBin_KeepsTheFolder` (papelera real) | `node_modules`/`.git` fuera del perfil (ver «Para otras áreas»), `$Recycle.Bin`, archivos solo en la nube |
| Restos de desinstalación | `LeftoverFinder`, `LeftoversDialog` | `CatalogueTests` (muy completo), UI `Uninstall_…` solo con «Dejarlo todo» | Que el diálogo envíe lo no marcado (P-08-03) |
| Lote elevado de winget | `ProgramOrder`, `WingetWorker`, `ElevatedWinget` | `BatchTests` (tubería real, repetidos, cancelación), UI `SinglePermission_…` | Poco |
| winget (tablas, fases, cancelar) | `WingetClient`, `WingetOutput`, `ProgramWorker` | `ProgramsTests`, `CatalogueTests`, `BatchTests`, UI `ProgramsTests` | Reentrada de `ProgramWorker` y negativa a cerrar Windows con instalación en marcha (P-08-07) |
| Actualización propia | `AppRelease`, `AppUpdater`, `AppUpdateViewModel` | `AppUpdateTests` (unitarias y UI) | |
| Actualización propia: red y lanzamiento | `GitHubReleases` | **Ninguna** | P-08-04 |
| Persistencia JSON | `JsonFile`, `CloseHistory`, `UpdateHistory`, `ServiceManager`, `AppSettings` | Historial (ida y vuelta, `.bad`, tope), deshacer de servicios, mínimos de ajustes | Ida y vuelta de `settings.json` (P-08-03) |
| ViewModels | `Timonel.Core/ViewModels` | Procesos, Conexiones, Rendimiento, Inicio, Programas, Limpieza, Arranque, Servicios, Actualización | `SettingsViewModel` solo por UI (números vacíos, errores de arranque) |
| Capa WinUI (`Shell`, diálogos, code-behind) | `src/Timonel` | Solo lo que recorren los UI tests | `CrashLog`, `UpdateReminder`, `DialogGate`: sin prueba directa, consecuencia baja |

Rutas sin ninguna prueba: `GitHubReleases` (consulta, descarga y lanzamiento), guardado de los protegidos (`AppServices.SetProtectedAsync`), aceptar en el diálogo de restos, y las ramas que solo existen con UAC real (`ServiceElevator`, ejecución de `ServiceWorker`).

## Hallazgos

### P-08-01 · El aislamiento de los UI tests respecto al equipo real no se comprueba
**Área:** QA y testing · **Severidad:** Medio · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `tests/Timonel.UiTests/AppSession.cs:116-127` (`string configuration = output.Parent!.Name;`), `src/Timonel/Shell/AppServices.cs:43-47,114-122,128-130,169-174` (`#if DEBUG`), `tests/Timonel.UiTests/DevelopmentTests.cs:43` y `:126`
**Estado:** nuevo
**Problema:** la causa es una sola: el aislamiento descansa en supuestos que ninguna prueba ni el fixture verifican.
1. `TIMONEL_WINGET`, `TIMONEL_REGISTRY` y la papelera de mentira solo existen en Debug. El fixture toma la configuración con la que se compilaron las pruebas y abre el `Timonel.exe` correspondiente. Con `dotnet test tests\Timonel.UiTests -c Release` abre una app que ignora esas variables: winget real, registro real, papelera real y limpieza real (`TestFolder` queda en `null`). `TIMONEL_DATA` sí se respeta.
2. La protección de los procesos del usuario es una copia a mano de la lista de fábrica (`new[] { "node", "nodejs", "dotnet", … "bunx" }`, hoy igual a `DevPrograms.cs:16`). Si se añade un ejecutable de fábrica y no se copia aquí, `Hotkey_WarnsFirst_…` cerraría los del usuario: la aserción del aviso solo mira el prefijo «…Pulsa otra vez» (`:126`), no cuántos son. `CloseAll_…` sí comprueba el número antes de confirmar.

**Impacto:** con `-c Release`, `Selected_AreUpdatedOneByOne_…` actualizaría dos programas de verdad si quien la lanza tiene exactamente 3 actualizaciones pendientes, y `OpenWithWindows_…` escribiría en `HKCU\…\Run` real. Requiere una orden poco habitual (`verify.ps1` usa Debug), por eso Medio. Incumple las reglas de `CONTEXT.md` sobre registro, winget y procesos de quien lanza las pruebas.
**Evidencia:** lectura de las rutas anteriores. No se ejecutó.
**Solución propuesta:** en el constructor de `AppSession`, lanzar si la configuración no es `Debug`. Para la lista, una unitaria que recorra los nombres protegidos por el UI test contra una colección pública `DevPrograms.BuiltIn` (usada por ambos), y en el test del atajo exigir «2 procesos» en el aviso.
**Criterio de aceptación:** `dotnet test tests\Timonel.UiTests -c Release` falla antes de abrir la app. Añadir un nombre de fábrica no deja sin proteger ninguno.

### P-08-02 · La antigüedad mínima de los temporales y los bloqueos de Edge y Brave no están fijados
**Área:** QA y testing · **Severidad:** Medio · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `tests/Timonel.Tests/CleanupTests.cs:32-39`; código en `src/Timonel.Core/Cleanup/CleanupCategory.cs:50` (`MinimumAge = TimeSpan.FromDays(7)`) y `:68-70`
**Estado:** nuevo
**Problema:** las fechas usadas son 30 días (se borra), 2 días y 1 día (se conserva). Cualquier `MinimumAge` de 2 a menos de 30 días deja la prueba en verde; el UI test usa también 30 días. Además solo Chrome prueba el `Blocker` (`OpenBrowsers_AreNotCleaned`): cambiar `"msedge.exe"` o `"brave.exe"` no rompe nada.
**Impacto:** `CONTEXT.md` dice «solo tras una semana sin cambios» y lo borrado no vuelve. Una regresión a 2 días borraría temporales en uso de instalaciones recientes sin que ninguna prueba avise.
**Evidencia:** cálculo sobre `Cleaner.IsAbandoned` (`Cleaner.cs:91-95`): el archivo de 2 días no es «viejo» mientras el límite sea `>= 2`.
**Solución propuesta:** añadir un archivo de 6 días (se conserva) y otro de 8 (se borra), y un `Theory` por navegador que afirme que con su ejecutable abierto no se limpia.
**Criterio de aceptación:** cambiar `FromDays(7)` a 3 o a 14, o cualquier `Blocker`, hace fallar una prueba.

### P-08-03 · Dos decisiones de pérdida viven en la capa WinUI y ninguna prueba las ejercita
**Área:** QA y testing · **Severidad:** Medio · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `src/Timonel/Shell/AppServices.cs:246-252` (`_settings.ProtectedPrograms = [.. Guard.ProtectedNames]; return SaveAsync();`), `src/Timonel/Dialogs/LeftoversDialog.xaml.cs:37`; pruebas en `tests/Timonel.UiTests/ProcessesTests.cs:87` y `ProgramsTests.cs:150-154`
**Estado:** nuevo
**Problema:** `ProtectedProgram_CannotBeClosedUntilItIsReleased` comprueba la protección solo en la sesión en curso: no lee `settings.json` ni reabre la app (los UI tests solo leen la lista protegida que ellos escriben antes de arrancar). El diálogo de restos solo se prueba con «Dejarlo todo»: nunca se marca una carpeta y se acepta.
**Impacto:** si se perdiera el guardado, lo protegido dejaría de estarlo al reabrir y el Auto-Kill o el atajo podrían cerrarlo. Si el diálogo enviara `_lines` en vez de `SelectedItems`, irían a la papelera carpetas que el usuario no marcó, salidas de una coincidencia de nombres.
**Evidencia:** `grep` de `ProtectedPrograms` y `LeftoverList` en `tests/`; `Timonel.Tests` no referencia el proyecto `Timonel`.
**Solución propuesta:** en el UI test de protección, esperar `"PING"` en `settings.json` y reabrir la app. En el de restos, crear dos carpetas, marcar una, aceptar y comprobar que solo esa está en `papelera` (la papelera de prueba usa `File.Move`, hay que admitir carpetas en `TestRecycleBin.Send`, `src/Timonel/Shell/TestRecycleBin.cs:19`).
**Criterio de aceptación:** quitar la línea de guardado o enviar todas las filas hace fallar un UI test.

### P-08-04 · La consulta, la descarga y el lanzamiento de la actualización real no tienen ninguna prueba
**Área:** QA y testing · **Severidad:** Medio · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Medio
**Ubicación:** `src/Timonel.Native/GitHubReleases.cs:17-101` (en particular `:72` `"/SILENT /NORESTART /update=1"` y `:85` `UserAgent.ParseAdd("Timonel")`); `release.ps1:178-189`; `tests/Timonel.Tests/AppUpdateTests.cs:17`
**Estado:** nuevo
**Problema:** las unitarias usan `FakeSource` y los UI tests `TestReleases`, así que `GitHubReleases` no se ejecuta en ninguna suite: ni la dirección, ni el `User-Agent` que exige GitHub, ni 404 → `null`, ni la traducción de errores a `IOException`, ni el tope de tamaño, ni los argumentos de `Launch`. `installer/test.ps1` prueba `/update=1` con sus propios argumentos, no con los de la app. El contrato de las notas entre `release.ps1` y `AppRelease` se prueba contra un cuerpo escrito a mano en el test.
**Impacto:** un fallo aquí deja a las copias instaladas sin actualizaciones y en silencio, porque la comprobación automática no dice nada cuando falla; el arreglo solo llegaría descargando a mano. No es Alto: el diseño es corto, falla sin ejecutar nada y «Buscar» en Ajustes sí avisa.
**Evidencia:** `grep -w GitHubReleases tests/` sin resultados.
**Solución propuesta:** admitir un `HttpMessageHandler` en el constructor y probar 200, 404, 500, sin red, tope y cabecera. Separar la construcción del `ProcessStartInfo` de `Launch` y afirmar sus argumentos. En una prueba, leer los dos títulos de `release.ps1` y comprobar que son los de `AppRelease`.
**Criterio de aceptación:** cambiar los argumentos, el `User-Agent` o un título hace fallar una prueba.

### P-08-05 · La verificación no tiene tiempo máximo y puede quedarse colgada sin ver nada
**Área:** QA y testing · **Severidad:** Medio · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `tools/run-hidden.ps1:53` (`WaitForSingleObject(info.Process, uint.MaxValue)`), `verify.ps1:47` (`$jobs | Wait-Job`), `verify.ps1:26,43` (sin `--blame-hang-timeout`), `tests/Timonel.UiTests/ProcessesTests.cs:124-125` (`do name = SelectedName(); while (name != SelectedName());`)
**Estado:** nuevo
**Problema:** ninguna capa pone un límite, y hay al menos un bucle sin tope en una prueba. Los UI tests corren en un escritorio invisible y su salida va a un archivo temporal que solo se lee al terminar.
**Impacto:** un cuelgue (selección inestable, ventana modal, proceso que no sale) detiene `verify -Full` y con él `release.ps1` sin indicar qué prueba fue. Al abortar a mano no se ejecutan los `Dispose`: quedan procesos `ping` o `Timonel` ocultos, claves en `HKCU\Software\Timonel.Tests` y carpetas temporales. No se ha observado.
**Evidencia:** lectura.
**Solución propuesta:** `--blame-hang-timeout 5m` en los dos `dotnet test`, `Wait-Job -Timeout` con parada y error, y sustituir el bucle por `AppSession.Until`.
**Criterio de aceptación:** una prueba con `Thread.Sleep(Timeout.Infinite)` hace que `verify.ps1` falle nombrándola.

### P-08-06 · Se puede dar verde sin haber probado lo que dice el nombre
**Área:** QA y testing · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `tests/Timonel.UiTests/TrayTests.cs:153`, `tests/Timonel.UiTests/ServicesTests.cs:25`, `verify.ps1:26`. Lista completa:
- Retornos tempranos que cuentan como superados: `tests/Timonel.UiTests/TrayTests.cs:153` y `:195` (`if (_taskbar.IsReal) return;`), `ConnectionsTests.cs` (`MeterTests`, `if (Environment.IsPrivilegedProcess) return;`), `NavigationTests.cs:44`, `tests/Timonel.Tests/TrafficTests.cs:59` (`if (session is null)`).
- Aserciones que dependen de lo instalado: `tests/Timonel.UiTests/ServicesTests.cs:25,31`. Sin un servicio de desarrollo detenido o en marcha, «detener pregunta antes» no se comprueba.
- Aserciones que no fallan con una lectura vacía: `CleanupTests.cs:211` (`Files >= 0`), `ConnectionsTests.cs:199` y `StartupTests.cs:157` (`Assert.All`), `SystemReaderTests.cs:49` (GPU).
- `verify.ps1:26,43`: solo mira el código de salida. `dotnet test` devuelve 0 si no descubre ninguna prueba o el filtro no encuentra ninguna, y no se cuentan ni omitidas ni totales.

**Problema:** el informe («512 y 57, 0 omitidas») no distingue lo comprobado de lo saltado.
**Impacto:** `README.md:93` propone lanzar los UI tests a la vista, y ahí las dos de bandeja pasan sin probar nada. En una cuenta que no está en «Usuarios del registro de rendimiento», la entrega de `TraceSession` nunca se prueba. Un fallo del adaptador (por ejemplo al migrar a xunit v3) dejaría 0 pruebas y verde. En la forma normal (`verify -Full`, escritorio oculto) las de bandeja sí se ejecutan.
**Evidencia:** lectura. Los filtros por grupos no pierden clases al renombrar, porque el cuarto grupo es el complemento.
**Solución propuesta:** `TreatNoTestsAsError=true` (`-- RunConfiguration.TreatNoTestsAsError=true`), un mínimo de pruebas leído del `.trx` y omisiones declaradas con motivo (ver P-08-P1).
**Criterio de aceptación:** un filtro sin coincidencias hace fallar `verify.ps1`, y las pruebas saltadas salen como omitidas.

### P-08-07 · Otras reglas sin una prueba que fallaría si se rompieran
**Área:** QA y testing · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `src/Timonel/MainWindow.xaml.cs:62`, `src/Timonel.Core/ViewModels/ProgramWorker.cs:124`. Lista completa:
1. `src/Timonel/MainWindow.xaml.cs:62` y `Shell/Notifier.cs:164`: «con una instalación en marcha dice que no» a `WM_QUERYENDSESSION`. Ninguna prueba envía ese mensaje.
2. `src/Timonel.Core/ViewModels/ProgramWorker.cs:124` (`if (IsRunning || …) return "";`): «un trabajo de winget a la vez». Nadie llama a `RunAsync` con otro en marcha.
3. `src/Timonel.Native/CloseWorker.cs:36` (`|| ServiceRules.HostsEssential(…)`): solo se prueba la función, no que el proceso elevado la llame (los críticos sí).
4. `src/Timonel.Core/Cleanup/LargeFiles.cs:25,29`: `$Recycle.Bin`, `System Volume Information`, archivos solo en la nube y atributo de sistema.
5. `src/Timonel.Core/Services/ServiceRules.cs:27,40`: ningún caso con el sufijo de sesión en mayúsculas (`_691B0`). Todos los de `ServicesTests.cs` son en minúsculas.

**Problema:** se puede quitar cada una de esas condiciones con las dos suites en verde.
**Impacto:** acotado; la 3 es casi redundante con la lista de críticos (la mayoría de esos servicios corren en procesos críticos).
**Solución propuesta:** un caso por regla (la 1 con `SendMessage` desde el UI test que ya deja una actualización en marcha; la 2 con un `FakeWinget.During` que reentre).
**Criterio de aceptación:** cada mutación anterior rompe una prueba.

### P-08-08 · Una unitaria usa la papelera real del usuario
**Área:** QA y testing · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `tests/Timonel.Tests/CatalogueTests.cs:210-225` (`Directory.GetFiles(bin, "$I*")` y `File.ReadAllText` de cada uno)
**Estado:** nuevo
**Problema:** es la única que verifica que `RecycleBin.Send` recicla y no borra, y eso vale. Pero escribe en la papelera de quien la lanza, lee los metadatos de todo lo que tenga borrado y solo limpia si todas las aserciones pasan. Depende de que la papelera esté activada en la unidad de `%TEMP%`.
**Impacto:** residuos en la papelera tras un fallo y un fallo dependiente del equipo.
**Solución propuesta:** limpiar `$R`/`$I` en un `finally` y filtrar los `$I` por fecha de creación. Mantener la prueba.
**Criterio de aceptación:** con una aserción forzada a fallar no queda nada en la papelera.

## Propuestas

### P-08-P1 · Migrar a xunit v3 para declarar omisiones y límites
**Área:** QA y testing · **Tipo:** Propuesta · **Retorno:** Medio · **Esfuerzo:** Medio
**Ubicación:** `Directory.Packages.props`, ambos proyectos de prueba
**Problema:** xunit 2.9.3 está marcado como heredado y no tiene `Assert.Skip`.
**Impacto:** resuelve los retornos silenciosos de P-08-06 con `Assert.SkipWhen(…, motivo)` y permite límites de tiempo por prueba. Hacer antes el control de «0 pruebas» para detectar un problema de adaptador.

### P-08-P2 · Lista de comprobación manual de lo que exige UAC
**Área:** QA y testing · **Tipo:** Propuesta · **Retorno:** Alto · **Esfuerzo:** Bajo
**Ubicación:** documentación del repositorio y `release.ps1`
**Problema:** no hay lista escrita de lo que ninguna suite puede probar: cambiar y reiniciar un servicio, cerrar un proceso elevado, lote de winget elevado, medir la red, marcar arranque de todos los usuarios, decir «No» a UAC y actualizarse desde la versión anterior publicada.
**Impacto:** son justo las rutas con permisos; hoy dependen de que se recuerde probarlas antes de publicar.

### P-08-P3 · Medir cobertura sin imponer umbral
**Área:** QA y testing · **Tipo:** Propuesta · **Retorno:** Bajo · **Esfuerzo:** Bajo
**Ubicación:** `tests/Timonel.Tests`
**Problema:** no hay medición; el mapa de riesgo se ha hecho a mano.
**Impacto:** `--collect "XPlat Code Coverage"` (paquete `coverlet.collector`) permitiría ver ramas sin recorrer en `Core` y `Native`.

## Hipótesis por verificar

- `installer/test.ps1`, «No se desinstala con Timonel abierto»: se comprueba nada más terminar el proceso `unins000.exe`. Si el desinstalador de Inno Setup delega en una copia temporal y el primero sale antes, la comprobación pasaría sin que hubiera hecho nada. Confirmar ejecutando el ensayo con la guarda `InitializeUninstall` quitada.
- `tests/Timonel.UiTests/DevelopmentTests.cs:115-128`: entre la primera y la segunda pulsación hay 1,5 s de `Sleep` más las aserciones, y la ventana de `DoublePress` es de 3 s. Con los cuatro grupos en paralelo en un equipo lento podría fallar de forma intermitente. No se ha observado.
- `LanguageTests.ScrollBars_FollowTheLanguageOfTheApp` se declara a sí misma dependiente de la suerte (hasta 90 s). Posible intermitente.
- `verify.ps1` «Dependencias vulnerables»: si NuGet no puede obtener los datos de vulnerabilidades y `dotnet list` devuelve 0 con solo un aviso, el paso saldría verde. Confirmar sin red.

## Pendiente de verificar en ejecución

- `dotnet test --filter "FullyQualifiedName~NoExiste"`: comprobar que sale con 0 (P-08-06).
- Mutaciones de P-08-02 y P-08-07 para confirmar que las suites siguen en verde.
- `dotnet test tests\Timonel.UiTests` a la vista: confirmar que las dos de bandeja pasan sin probar.
- Lo que exige UAC (ver P-08-P2).

## Para otras áreas

- `src/Timonel.Core/Cleanup/LargeFiles.cs:118` (`if (!IsInside(path, userFolder)) return false;`): fuera del perfil, `node_modules` y las carpetas que empiezan por punto no se marcan, contra la regla de `CONTEXT.md`. Ninguna prueba lo cubre: la única (`CleanupTests.cs:159-180`) los pone dentro de `usuario`, y `.git` no aparece en ninguna.
- `src/Timonel.Core/Services/ServiceRules.cs:40` (`@"_[0-9a-f]{4,8}\z"`): no admite mayúsculas y no hay prueba de ese caso. Si Windows genera sufijos en mayúsculas es algo que no he comprobado.

## Puntos fuertes

- Las entradas que llegan a los procesos elevados (`ServiceCommand`, `CloseCommand`, `ProgramOrder`, `StartupCommand`, `MeterCommand`) tienen `Theory` amplios de rechazo.
- El lote elevado y la medición se prueban con tuberías, procesos y códigos de salida reales, sin permisos.
- `LeftoverFinder` cubre salirse de la carpeta, enlaces, carpetas compartidas y programas en uso.
- Actualización propia: nombre, dirección, hash, versión y archivo cogido, en unitarias y en UI.
- Aislamiento en la forma normal: datos, registro y papelera propios, idioma fijado, víctimas con nombre propio y colección sin paralelismo para lo que cambia el idioma.
- Relojes inyectados (`TimeProvider`), sin dependencia de la hora en la lógica.
- `TextsTests` vigila el código y el XAML en busca de textos sin traducir.
- `run-hidden.ps1` propaga el código de salida y los trabajos fallidos se cuentan por estado; `installer/test.ps1` acota la espera de cada instalador y cuenta los fallos.
- No quedaban claves ni carpetas de pruebas residuales en este equipo.

## Para escalar

Nada. La hipótesis sobre el desinstalador se resuelve ejecutando el ensayo, no con más análisis.

## Qué se revisó y qué no

- Leído entero: todos los `.cs` de `tests/Timonel.Tests` y `tests/Timonel.UiTests`, `verify.ps1`, `tools/run-hidden.ps1`, `installer/test.ps1`, `installer/common.ps1`, `CONTEXT.md`, `ROADMAP.md`.
- Código de `src/` leído entero en las rutas críticas: Limpieza, restos, papelera, actualización propia, `ProcessGuard`/`Killer`/`AutoKill`, `ServiceRules`/`Command`/`Worker`, `CloseWorker`, `ElevatedCloser`, `ElevatedWinget`, `WingetWorker`/`Client`, `JsonFile`, `AppSettings`, `ProgramWorker`. Parcial o por búsqueda: `StartupList`, `release.ps1` (desde la línea 60), `AppServices`, `installer.iss` (solo las guardas).
- No revisado: el resto de `src/` (lecturas nativas, páginas y XAML) salvo para buscar si alguna suite lo recorre; las capturas; no se ejecutó nada.

## Modelo real con el que se trabajó

Sonnet 5.6 (`claude-sonnet-5-6`), esfuerzo medium.

# Superficie de entrada (área 2, seguridad) · datos recogidos
Encargo: inventario de puntos de entrada en `src/`, `installer/`, `release.ps1`, `tools/` (excluidos `bin/`, `obj/`, `installer/Output/`, `tests/`). Solo lectura y recuento; sin valoraciones.
Modelo: Haiku 5.5 (claude-haiku-5-5)

Rutas relativas a la raíz del proyecto. «Protección visible» = solo lo que aparece en la línea o en el método que la contiene. Búsquedas hechas con `Grep` sobre `src/` y patrones fijos sobre `installer/`, `tools/` y `release.ps1`. `git status --porcelain` igual antes y después (solo `?? docs/`, sin cambios en archivos versionados).

## Resultados

| ID | Tipo | Nombre o modo | archivo:línea | Protección visible en la declaración |
|---|---|---|---|---|
| E-01 | 1 Argumento CLI | `--service` (`ServiceCommand.Switch`) | `src/Timonel/Program.cs:20`; `src/Timonel.Native/ServiceWorker.cs:19,22,24`; `src/Timonel.Core/Services/ServiceCommand.cs:44,68` | ServiceCommand.Parse |
| E-02 | 1 Argumento CLI | `--startup` | `src/Timonel/Program.cs:22`; `src/Timonel.Native/StartupList.cs:43,48`; `src/Timonel.Core/Startup/StartupEntry.cs:104,129` | StartupCommand.Parse (nº de argumentos y valores exactos) |
| E-03 | 1 Argumento CLI | `--close` | `src/Timonel/Program.cs:23`; `src/Timonel.Native/CloseWorker.cs:15,20`; `src/Timonel.Core/Processes/CloseCommand.cs:41,61` | CloseCommand.Parse |
| E-04 | 1 Argumento CLI | `--measure` (`MeterWorker`) | `src/Timonel/Program.cs:24`; `src/Timonel.Native/MeterWorker.cs:32,37`; `src/Timonel.Core/Connections/MeterCommand.cs:12,20` | MeterCommand.Parse (regex del nombre de tubería) |
| E-05 | 1 Argumento CLI | `--programs` (`WingetWorker`) | `src/Timonel/Program.cs:25`; `src/Timonel.Native/WingetWorker.cs:34,39,41`; `src/Timonel.Core/Programs/ProgramOrder.cs:19,55` | ProgramOrder.Parse (IDs de catálogo, máximo, regex de tubería) |
| E-06 | 1 Argumento CLI | `--background` (`OwnStartup.Argument`) | `src/Timonel/Program.cs:27`; `src/Timonel.Native/OwnStartup.cs:13` | ninguna visible (solo cambia el modo de arranque) |
| E-07 | 1 Argumentos sin modo / arranque normal | `Main(string[] arguments)` | `src/Timonel/Program.cs:13,27,28` | ninguna visible (`SingleInstance.TryClaim`, línea 28, no valida argumentos) |
| E-08 | 2 Elevación `runas` | Servicio (`ServiceElevator.Run`) | `src/Timonel.Native/ServiceElevator.cs:10,12`; `src/Timonel.Native/Elevation.cs:22,28` | ninguna visible (`asAdministrator` por defecto, `Elevation.cs:22`) |
| E-09 | 2 Elevación `runas` | Arranque (`StartupList`) | `src/Timonel.Native/StartupList.cs:36` | ninguna visible |
| E-10 | 2 Elevación `runas` | Cierre de procesos (`ElevatedCloser`) | `src/Timonel.Native/ElevatedCloser.cs:14,17,46`; `src/Timonel.Core/Processes/ProcessKiller.cs:50,62` | ninguna visible (`AsAdministrator`, línea 14) |
| E-11 | 2 Elevación `runas` | Pedidos winget (`ElevatedWinget`) | `src/Timonel.Native/ElevatedWinget.cs:26,27,30,57,61` | ninguna visible en esas líneas (la tubería, E-14, sí tiene protección) |
| E-12 | 2 Elevación `runas` | Medidor de red (`TrafficMeter`) | `src/Timonel.Native/TrafficMeter.cs:24,25`; `src/Timonel.Native/Elevation.cs:49,51-60` | ninguna visible (`Elevation.Open`, `asAdministrator: true`) |
| E-13 | 3 Tubería con nombre | Medición (`timonel-<32 hex>`) | servidor `src/Timonel.Native/TrafficMeter.cs:38-40`; cliente `src/Timonel.Native/MeterWorker.cs:40` | `PipeOptions.CurrentUserOnly, FirstPipeInstance` (`TrafficMeter.cs:40`); cliente: MeterCommand.Parse (`MeterWorker.cs:37`) |
| E-14 | 3 Tubería con nombre | Pedidos winget | servidor `src/Timonel.Native/ElevatedWinget.cs:37-38`; cliente `src/Timonel.Native/WingetWorker.cs:45` | `PipeOptions.CurrentUserOnly, FirstPipeInstance` (`ElevatedWinget.cs:38`); cliente: ProgramOrder.Parse (`WingetWorker.cs:41`) |
| E-15 | 3 Mutex | Instancia única `Local\Timonel` | `src/Timonel/Shell/SingleInstance.cs:51` | ninguna visible (espacio `Local\`) |
| E-16 | 3 Evento | Llamada a la instancia ya abierta `Local\Timonel-{carpeta}` | `src/Timonel/Shell/SingleInstance.cs:28` | ninguna visible (espacio `Local\`) |
| E-17 | 3 Atajo global | `RegisterHotKey` | `src/Timonel/Shell/GlobalHotkey.cs:40`; `src/Timonel/Shell/DevelopmentWatch.cs:51` | ninguna visible |
| E-18 | 3 Mensaje de ventana | `RegisterWindowMessage("TaskbarCreated")` | `src/Timonel/Shell/Notifier.cs:33` | ninguna visible |
| E-19 | 4 Red | HttpClient a GitHub (últimas versiones, `.sha256`, notas) | `src/Timonel.Native/GitHubReleases.cs:19,34,41,81-84`; URLs `src/Timonel.Core/Updating/AppRelease.cs:10,12` | límite de 4 MB y tiempo máximo (`GitHubReleases.cs:84`) |
| E-20 | 4 Red / descarga | Descarga del instalador de actualización | `src/Timonel.Core/Updating/AppUpdater.cs:51-66` | comprueba SHA-256 (`AppUpdater.cs:65-66`, lanza `TamperedSetupException`) |
| E-21 | 4 Ejecutar descarga | Lanzar el instalador de la versión nueva | `src/Timonel.Native/GitHubReleases.cs:68,72`; `src/Timonel/Shell/TestReleases.cs:26,28` (solo DEBUG, `AppServices.cs:149-154`) | ninguna visible en la línea (`UseShellExecute = true`) |
| E-22 | 4 Abrir URL | Catálogo winget en el navegador | `src/Timonel/Pages/Programs/UpdatesPage.xaml.cs:135-137` | ninguna visible (URL con `Uri.EscapeDataString`, línea 136) |
| E-23 | 4 URL de origen | Fuentes winget (constantes) | `src/Timonel.Core/Programs/ProgramList.cs:25,26,51` | ninguna visible (constantes; sin llamada en la línea) |
| E-24 | 5 Proceso externo | `winget` sin elevar y lectura de su salida | `src/Timonel.Native/WingetClient.cs:18,102-104,118,121,128-132` | `UseShellExecute = false` (`WingetClient.cs:104`); cancelación con `Kill` (`:118`, `:142-146`) |
| E-25 | 5 Proceso externo | `explorer.exe /select` | `src/Timonel/Pages/Cleanup/LargeFilesPage.xaml.cs:75` | ninguna visible |
| E-26 | 5 Proceso externo | `explorer.exe /select` (procesos) | `src/Timonel/Pages/ProcessesPage.xaml.cs:307` | `UseShellExecute = false` |
| E-27 | 6 Archivo leído | `settings.json` | `src/Timonel/Shell/AppServices.cs:30`; `src/Timonel/App.xaml.cs:29`; `src/Timonel.Core/Storage/JsonFile.cs:17-21` | ninguna visible (`?? new T()` ante null) |
| E-28 | 6 Archivo leído | `history.json` | `src/Timonel/Shell/AppServices.cs:56`; `src/Timonel.Core/Processes/CloseHistory.cs:37-40` | ninguna visible |
| E-29 | 6 Archivo leído | `services.json` | `src/Timonel/Shell/AppServices.cs:66`; `src/Timonel.Core/Services/ServiceManager.cs:79,85` | ninguna visible |
| E-30 | 6 Archivo leído | `updates.json` | `src/Timonel/Shell/AppServices.cs:78`; `src/Timonel.Core/Programs/UpdateHistory.cs:14,19` | ninguna visible |
| E-31 | 6 Archivo elegido por el usuario | Listas importadas (selector, lectura y escritura) | `src/Timonel/Shell/ListFile.cs:16-18,41-44,48` | selector en Documentos (`ListFile.cs:18`); la lectura (`:44`) no valida contenido |
| E-32 | 6 Archivo de verificación | `.sha256` del instalador | `src/Timonel.Core/Updating/AppRelease.cs:42,45` | comprueba que exista el `.sha256` (`AppRelease.cs:42`) |
| E-33 | 7 Variable de entorno | `TIMONEL_DATA` (carpeta de datos) | `src/Timonel/Shell/AppServices.cs:102` | ninguna visible (fuera de `#if DEBUG`) |
| E-34 | 7 Variable de entorno | `TIMONEL_REGISTRY` (clave de registro) | `src/Timonel/Shell/AppServices.cs:115,128` | solo en DEBUG (`#if` en líneas 114 y 127) |
| E-35 | 7 Variable de entorno | `TIMONEL_TRAFFIC` (medidor falso) | `src/Timonel/Shell/AppServices.cs:137` | solo en DEBUG (`#if` en línea 136) |
| E-36 | 7 Variable de entorno | `TIMONEL_RELEASES` (carpeta de versiones) | `src/Timonel/Shell/AppServices.cs:152` | solo en DEBUG (`#if` en línea 149) |
| E-37 | 7 Variable de entorno | `TIMONEL_WINGET` (ruta de winget) | `src/Timonel/Shell/AppServices.cs:171` | solo en DEBUG (`#if` en línea 170) |
| E-38 | 8 Registro (escritura) | `HKCU\...\Run` y `StartupApproved` de Timonel | `src/Timonel.Native/OwnStartup.cs:24,25,31,36,37,40,41` | ninguna visible (`throwOnMissingValue: false`) |
| E-39 | 8 Registro (escritura) | Marcas de inicio (binario) | `src/Timonel.Native/StartupList.cs:165` | ninguna visible |
| E-40 | 8 Registro (escritura) | Estado de inicio de apps de Store | `src/Timonel.Native/StoreStartup.cs:41-49` | ninguna visible |
| E-41 | 8 Registro (lectura) | Claves de inicio del usuario y de la máquina | `src/Timonel.Native/StartupList.cs:118-127`; `src/Timonel.Native/StoreStartup.cs:18` | ninguna visible |
| E-42 | 8 Registro (instalador) | Borrado de `Run` al desinstalar | `installer/installer.iss:200-203` | `RegQueryStringValue` previo y comprobación de que apunta a `{app}` (`:201`) |
| E-43 | 9 Irreversible | Borrado de archivos y carpetas vacías (limpieza) | `src/Timonel.Core/Cleanup/Cleaner.cs:41,49,52,127-132,142-147` | ninguna visible en la línea (`EnumerationOptions` excluye puntos de reparse, `Cleaner.cs:24`) |
| E-44 | 9 Irreversible | Borrado recursivo de la carpeta de descargas | `src/Timonel.Core/Updating/AppUpdater.cs:82` | comprueba `Directory.Exists` (`:82`) |
| E-45 | 9 Irreversible (reversible en papelera) | Enviar a la papelera (`SHFileOperationW`) | `src/Timonel.Native/RecycleBin.cs:25`; `src/Timonel.Core/ViewModels/LargeFilesViewModel.cs:111`; `src/Timonel/Dialogs/LeftoversDialog.xaml.cs:38` | ninguna en la línea; el método de la página tiene diálogo de confirmación (`LargeFilesPage.xaml.cs:78-93`; `LeftoversDialog.xaml.cs:31`) |
| E-46 | 9 Irreversible | Vaciar la papelera (`SHEmptyRecycleBinW`) | `src/Timonel.Native/RecycleBin.cs:22`; `src/Timonel.Core/ViewModels/CleanupViewModel.cs:125` | ninguna visible (`EmptyWithoutAsking`, `RecycleBin.cs:22`, omite la pregunta de Windows) |
| E-47 | 9 Terminar procesos | `TerminateProcess` | `src/Timonel.Native/ProcessCloser.cs:18,33,36,39`; llamadas `src/Timonel.Core/Processes/ProcessKiller.cs:109,113` | comprueba `StartTime` (`ProcessCloser.cs:33`) y proceso crítico (`:36`); protección de programas en `ProcessKiller.cs:109` |
| E-48 | 9 Control de servicio | Parar y reiniciar (`ControlService`) | `src/Timonel.Native/ServiceWorker.cs:50-53` | ninguna en la línea; `ServiceCommand.Parse` previo (`ServiceWorker.cs:24`) |
| E-49 | 9 Control de servicio | Iniciar (`StartService`) | `src/Timonel.Native/ServiceWorker.cs:47-48` | ninguna en la línea; `ServiceCommand.Parse` previo (`:24`) |
| E-50 | 9 Control de servicio | Tipo de arranque (`ChangeServiceConfig`, `ChangeServiceConfig2`) | `src/Timonel.Native/ServiceWorker.cs:79,84` | ninguna en la línea; `ServiceCommand.Parse` previo (`:24`) |
| E-51 | 9 Tarea programada (COM) | Activar o desactivar tarea de inicio (`LogonTasks.Set`) | `src/Timonel.Native/LogonTasks.cs:41,49,64-66` | rechaza tareas de Windows o ajenas (`LogonTasks.cs:49`) |
| E-52 | 9 Instalar/actualizar | `winget install` y `winget upgrade` | `src/Timonel.Native/WingetClient.cs:32,36`; permiso en `src/Timonel.Core/Programs/SinglePermission.cs:73` | permiso de administrador previo (`SinglePermission.cs:73`) |
| E-53 | 10 Datos de otro proceso | Línea de comandos y carpeta de trabajo (`ReadProcessMemory`) | `src/Timonel.Native/LaunchReader.cs:26-28,62-64,72,73,82,94` | ninguna visible (`QueryInformation \| ReadMemory`, línea 64) |
| E-54 | 10 Datos de otro proceso | Lista de procesos (`NtQuerySystemInformation`) | `src/Timonel.Native/ProcessReader.cs:86,139,183` | ninguna visible |
| E-55 | 10 Datos de otro proceso | Propietario y sesión de procesos (`advapi32`, `wtsapi32`) | `src/Timonel.Native/ProcessOwners.cs:79-98` | ninguna visible |
| E-56 | 10 ETW | Traza de red (`StartTraceW`, `EnableTraceEx2`) | `src/Timonel.Native/TraceSession.cs:49-57,74`; `src/Timonel.Native/NetworkTrace.cs:30` | ninguna visible |
| E-57 | 11 Instalador `[Run]` | Lanzar la app al terminar (self-update y postinstall) | `installer/installer.iss:104,107,117` | `Check: IsSelfUpdate` (`:104`); `skipifsilent` (`:107`) |
| E-58 | 11 Instalador `[InstallDelete]` | Borrado de `{app}\*` antes de instalar | `installer/installer.iss:84-86` | ninguna visible (`Type: filesandordirs`, `:86`) |
| E-59 | 11 Instalador `[Code]` | Descarga y ejecución de .NET (`/install /quiet /norestart`) | `installer/installer.iss:23,154,159` | SHA-256 pasado a `Page.Add` (`:154`, `DotNetHash` de `:23`) |
| E-60 | 11 Script de herramientas | `tools/run-hidden.ps1` ejecuta un comando recibido | `tools/run-hidden.ps1:10,40,51,68` | ninguna visible (`[Parameter(Mandatory)]`, línea 10) |
| E-61 | 11 Script de instalador | `installer/test.ps1` lanza instalador, desinstalador y `--background`; cambia `Run` | `installer/test.ps1:39,54,71,76,86-88` | restaura el valor previo (`:87`) |
| E-62 | 11 Script de instalador | `dotnet publish` con argumentos fijos | `installer/common.ps1:14` | ninguna visible |
| E-63 | 11 Script de publicación | `git commit`, `git tag`, `git push`, `gh release create` | `release.ps1:45,240,251,255,261` | `Die` si hay cambios (`:158`), si GitHub va por delante (`:162`) o la etiqueta existe (`:163`) |
| E-64 | 11 Script de publicación | Consulta a la API de GitHub y `gh release download` | `release.ps1:99,109,110,121` | `gh auth status` (`:99-100`) |
| E-65 | 11 Script de herramientas | `tools/measure.ps1`: `dotnet publish`, lanza `Timonel.exe`, borra la carpeta de salida | `tools/measure.ps1:59,60,65,103` | ninguna visible |
| E-66 | 11 Script de instalador | `installer/build.ps1` borra la carpeta de publicación | `installer/build.ps1:19` | ninguna visible (`-Recurse -Force`) |

#### Añadidos en la revisión de la conversación principal

| ID | Tipo | Nombre o modo | archivo:línea | Protección visible en la declaración |
|---|---|---|---|---|
| E-67 | 3 Mensaje de ventana | Subclase de ventana del atajo global | `src/Timonel/Shell/GlobalHotkey.cs:24,40` | sin determinar |
| E-68 | 3 Mensaje de ventana | Subclase de ventana de la bandeja y del cierre (`Notifier`) | `src/Timonel/Shell/Notifier.cs:52` | sin determinar |
| E-69 | 9 Desinstalar | `winget uninstall` | `src/Timonel.Native/WingetClient.cs:60` | sin determinar |
| E-70 | 10 Datos de otros programas | Lectura de iconos de ejecutables ajenos | `src/Timonel/Controls/IconCache.cs` | sin determinar |
| E-71 | 2 Procesos elevados | Búsqueda del winget que ejecuta el proceso elevado | `src/Timonel.Native/PackagedWinget.cs`; `src/Timonel/Program.cs:25` | sin determinar |
| E-72 | 9 Irreversible | Carpetas que se ofrecen como restos (`LeftoverFinder`) | `src/Timonel.Core/Programs/LeftoverFinder.cs` | sin determinar |

Total tras la revisión: **72**. La nota de abajo que dice que no hay manejadores de mensajes propios es errónea (E-67 y E-68).

### Totales por tipo

| Tipo | Filas |
|---|---|
| 1 Argumento CLI | 7 (E-01 a E-07) |
| 2 Procesos elevados | 5 (E-08 a E-12) |
| 3 Comunicación entre procesos | 6 (E-13 a E-18) |
| 4 Red y descargas | 5 (E-19 a E-23) |
| 5 Procesos externos | 3 (E-24 a E-26) |
| 6 Archivos leídos | 6 (E-27 a E-32) |
| 7 Variables de entorno | 5 (E-33 a E-37) |
| 8 Registro | 5 (E-38 a E-42) |
| 9 Operaciones irreversibles o sensibles | 10 (E-43 a E-52) |
| 10 Datos de otros procesos | 4 (E-53 a E-56) |
| 11 Instalador y scripts | 10 (E-57 a E-66) |
| **Total general** | **66** |

## No se pudo completar

- `Launcher` y `ms-settings:`: sin coincidencias en `src/`. No hay entrada de ese tipo.
- Mensajes de ventana `WM_*` y subclases de ventana: sin coincidencias de `WM_` ni de `WndProc` como manejadores propios; solo aparecen `RegisterWindowMessage` (E-18) y `SetForegroundWindow` en `src/Timonel/MainWindow.xaml.cs:262-267`, que no se clasificó como entrada.
- Iconos de procesos o aplicaciones: no hay patrón concreto en el encargo que encontrara coincidencias; no se listó.
- Desinstalación de programas por winget: no se buscó un patrón específico de `uninstall`; solo se cubrió `install`/`upgrade` (E-52).
- Creación de tareas programadas (`RegisterTask`): sin coincidencias; solo activar/desactivar (E-51).
- `[UninstallRun]` y `[Registry]` del instalador: no existen en `installer/installer.iss`.
- `tools/new-icon.ps1`: ninguno de los patrones del encargo coincide.
- El análisis de JSON de winget (`ProgramList.cs:69`, `WingetTable.Parse`) se considera salida de procesos externos (E-24) y no se listó aparte.
- Los números de línea y las protecciones son los de la búsqueda; no se verificaron llamadas indirectas más allá de las citadas.

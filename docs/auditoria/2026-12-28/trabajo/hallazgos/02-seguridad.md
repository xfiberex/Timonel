# Área 02 · Seguridad · hallazgos provisionales

Revisado: commit `bf33003`, revisión estática. El detalle de lo leído y lo no abierto está en «Qué se revisó y qué no».
Herramientas ejecutadas: solo lectura (`cat`, `grep`, `sed`, `git ls-files`, `git log`, `git status`, lectura de los targets del SDK 11.0.101 y de `runtimeconfig.json` ya compilados). Skill de apoyo `dotnet-advanced:dotnet-pinvoke` como lista de comprobación de las declaraciones nativas. No se repitió el análisis de dependencias ni la búsqueda de secretos (ya hechos en la línea base, sin hallazgos). No se compiló, no se ejecutó la app ni ningún modo elevado.
Modelo: Sonnet 5.6 (`claude-sonnet-5-6`) · esfuerzo high.

## Resumen y cobertura

| Severidad | Nº | IDs |
|---|---|---|
| Crítico | 0 | — |
| Alto | 1 | P-02-01 |
| Medio | 1 | P-02-02 |
| Bajo | 7 | P-02-03 a P-02-09 |
| Propuestas (Tier 4) | 3 | P-02-10 a P-02-12 |

Cobertura de la superficie: **72 de 72** puntos de entrada revisados. Veredictos: 47 correcta, 16 falta, 2 no se pudo determinar, 7 no aplica.

En una frase: la validación de los encargos que llegan al proceso elevado es buena, pero el propio proceso elevado se puede secuestrar antes de que llegue a ejecutar una sola línea de esa validación, mediante variables de entorno del usuario (P-02-01).

## Matriz de autorización

En una app de escritorio sin cuentas, «quién debería» es quién puede provocar la entrada. Abreviaturas: **UI** = la persona en la ventana; **MU** = otro programa del mismo usuario, sin permisos; **OU** = otro usuario del equipo; **Dev** = quien desarrolla o publica. Rutas relativas a `src/`: `App/` = `Timonel/`, `Native/` = `Timonel.Native/`, `Core/` = `Timonel.Core/`.

| ID | Punto de entrada | Quién puede provocarlo | Validación (archivo:línea) | Veredicto |
|---|---|---|---|---|
| E-01 | `--service` | MU con la aprobación de Windows; UI | `Core/Services/ServiceCommand.cs:68-80` (verbo exacto), `:57` y `Core/Services/ServiceRules.cs:27` (intocables); `Native/ServiceWorker.cs:24` | falta (P-02-03) |
| E-02 | `--startup` | MU con aprobación; UI | `Core/Startup/StartupEntry.cs:129-136`; `Native/StartupList.cs:48-55` (solo nombres que ya están); `Native/LogonTasks.cs:49` | correcta |
| E-03 | `--close` | MU con aprobación; UI | `Core/Processes/CloseCommand.cs:61-78`; `Native/CloseWorker.cs:20,36`; `Native/ProcessCloser.cs:33,36` | correcta |
| E-04 | `--measure` | MU con aprobación; UI | `Core/Connections/MeterCommand.cs:20-24`; `Native/MeterWorker.cs:37,40` (cliente anónimo) | correcta (no comprueba quién es el servidor: P-02-10) |
| E-05 | `--programs` | MU con aprobación; UI | `Core/Programs/ProgramOrder.cs:55-66,69`; `Native/WingetWorker.cs:41,69` (cada puesto una vez) | correcta |
| E-06 | `--background` | Windows al iniciar sesión, MU | `App/Program.cs:27` (argumento exacto y único; no da privilegios) | no aplica |
| E-07 | Arranque sin modo | UI, MU | `App/Program.cs:27-28` (no se interpretan argumentos) | no aplica |
| E-08 | `runas` · servicio | UI | `Native/Elevation.cs:25-32` (`ProcessPath` y `ArgumentList`); el entorno heredado no se controla | falta (P-02-01) |
| E-09 | `runas` · arranque | UI | `Native/StartupList.cs:36` | falta (P-02-01) |
| E-10 | `runas` · cierre | UI (nunca automático: `Core/Processes/ProcessKiller.cs`, `CloseDevelopment` no eleva) | `Native/ElevatedCloser.cs:46`; máximo 64 (`Core/Processes/CloseCommand.cs:44`) | falta (P-02-01) |
| E-11 | `runas` · winget | UI, con el permiso único encendido y cuenta de administrador limitada | `Native/ElevatedWinget.cs:27,36` | falta (P-02-01) |
| E-12 | `runas` · medidor | UI | `Native/TrafficMeter.cs:44`; `Native/Elevation.cs:49-60` | falta (P-02-01) |
| E-13 | Tubería de medición | MU; OU no | `Native/TrafficMeter.cs:39-40` (`CurrentUserOnly`, `FirstPipeInstance`, una instancia, nombre aleatorio); `Native/MeterWorker.cs:40` | correcta (sin comprobar el PID del otro extremo: solo afecta a MU) |
| E-14 | Tubería de winget | MU; OU no | `Native/ElevatedWinget.cs:37-38`; `Native/WingetWorker.cs:45,69` (por ella solo llegan un puesto o «stop») | correcta (ídem; `ElevatedWinget.cs:92` no tolera una línea mal formada) |
| E-15 | Mutex `Local\Timonel` | MU de la misma sesión | `App/Shell/SingleInstance.cs:51` (solo presencia) | no aplica |
| E-16 | Evento de instancia | MU de la misma sesión | `App/Shell/SingleInstance.cs:28,40`; lo único que provoca es enseñar la ventana | correcta |
| E-17 | Atajo global | UI, MU | `App/Shell/GlobalHotkey.cs:40,46`; doble pulsación `App/Shell/DevelopmentWatch.cs:80`; solo cierra lo de desarrollo | correcta |
| E-18 | `TaskbarCreated` | MU | `App/Shell/Notifier.cs:33,167` (solo vuelve a poner el icono) | correcta |
| E-19 | HttpClient a GitHub | Respuesta de GitHub | `Native/GitHubReleases.cs:84` (HTTPS, 20 s, 4 MB), `:56` (500 MB) | correcta |
| E-20 | Descarga del instalador | Respuesta de GitHub; MU sobre la carpeta | `Core/Updating/AppUpdater.cs:53-66` (hash sobre el archivo cogido) | falta (P-02-04) |
| E-21 | Ejecutar el instalador | UI; MU sobre la carpeta | `Native/GitHubReleases.cs:72`; `App/Shell/TestReleases.cs` solo en Debug | falta (P-02-04) |
| E-22 | Abrir ficha del catálogo | UI; id de la salida de winget | `App/Pages/Programs/UpdatesPage.xaml.cs:135-136` (prefijo `https` fijo y escapado) | correcta |
| E-23 | Orígenes de winget (constantes) | nadie: solo se escriben al exportar | `Core/Programs/ProgramList.cs:25-26` | no aplica |
| E-24 | `winget` sin elevar | UI; salida de winget | `Native/WingetClient.cs:18` (ruta completa), `:102-104` (`ArgumentList`, sin shell), `:72` (`--exact`) | correcta |
| E-25 | `explorer /select` (archivos) | UI; nombre de archivo | `App/Pages/Cleanup/LargeFilesPage.xaml.cs:75` (ruta completa) | correcta |
| E-26 | `explorer /select` (procesos) | UI; ruta de un proceso | `App/Pages/ProcessesPage.xaml.cs:307` (sin ruta completa) | falta (P-02-07) |
| E-27 | `settings.json` | MU | `Core/Storage/JsonFile.cs:17-31`; mínimos en `Core/Storage/AppSettings.cs`. No cruza privilegios | correcta |
| E-28 | `history.json` | MU | solo se muestra | correcta |
| E-29 | `services.json` | MU | ninguna sobre `Name` frente a `DisplayName`: `Core/Services/ServiceManager.cs:85`; `App/Dialogs/ServiceChangesDialog.xaml.cs:13`; `App/Pages/ServicesPage.xaml.cs:156` | falta (P-02-02) |
| E-30 | `updates.json` | MU | solo se muestra | correcta |
| E-31 | Listas importadas | Quien haga llegar el archivo | `Core/Programs/ProgramList.cs:66-95` (origen e id); `App/Shell/ListFile.cs:43` (tamaño). El nombre no se limpia (`ProgramList.cs:83`) | falta (P-02-05) |
| E-32 | `.sha256` | Respuesta de GitHub | `Core/Updating/AppRelease.cs:42,54`; `Core/Updating/AppUpdater.cs:64-66` | correcta (mismo origen: decidido) |
| E-33 | `TIMONEL_DATA` | MU | ninguna, también en Release (`App/Shell/AppServices.cs:102`); el elevado la usa para `crash.log` | no se pudo determinar (H-02-1) |
| E-34 | `TIMONEL_REGISTRY` | Dev | `App/Shell/AppServices.cs:114,127` (solo Debug) | correcta |
| E-35 | `TIMONEL_TRAFFIC` | Dev | `App/Shell/AppServices.cs:136` (solo Debug) | correcta |
| E-36 | `TIMONEL_RELEASES` | Dev | `App/Shell/AppServices.cs:149` (solo Debug) | correcta |
| E-37 | `TIMONEL_WINGET` | Dev | `App/Shell/AppServices.cs:170` (solo Debug; en Release `IsWingetFake` es siempre falso, `:176`) | correcta |
| E-38 | `Run` de Timonel | UI | `Native/OwnStartup.cs:17` (ruta entre comillas), `:36-41` | correcta |
| E-39 | Marcas de inicio | UI | `Native/StartupList.cs:157-165` | correcta |
| E-40 | Inicio de apps de Store | UI | `Native/StoreStartup.cs:43-49` (HKCU, respeta directivas) | correcta |
| E-41 | Lectura de claves de inicio | datos del registro | `Native/StartupList.cs:111-120`; sin elevar | correcta |
| E-42 | Borrado de `Run` al desinstalar | desinstalador | `installer/installer.iss:200-204` (solo si apunta a `{app}`) | correcta |
| E-43 | Borrado de Limpieza | UI | confirmación `App/Pages/Cleanup/TemporaryPage.xaml.cs:76`; `Core/Cleanup/Cleaner.cs:24,28,70` (no sigue enlaces) | correcta (ver H-02-5) |
| E-44 | Borrado de la carpeta de descargas | actualización | `Core/Updating/AppUpdater.cs:82` (sin elevar; una unión se quita, no se sigue) | correcta |
| E-45 | Enviar a la papelera | UI | confirmación `App/Pages/Cleanup/LargeFilesPage.xaml.cs:82`; filtro `Core/ViewModels/LargeFilesViewModel.cs:105`; restos: selección manual `App/Dialogs/LeftoversDialog.xaml.cs:38` | correcta (candidatos: P-02-06) |
| E-46 | Vaciar la papelera | UI | confirmación `App/Pages/Cleanup/TemporaryPage.xaml.cs:76` | correcta |
| E-47 | `TerminateProcess` | UI, Auto-Kill, atajo | `Core/Processes/ProcessKiller.cs` (`CloseOne`, guardia); `Native/ProcessCloser.cs:33,36` | correcta |
| E-48 | `ControlService` | proceso elevado | `Native/ServiceWorker.cs:24,53`; hereda el fallo de `ServiceRules` | falta (P-02-03) |
| E-49 | `StartService` | proceso elevado | `Native/ServiceWorker.cs:24,48` (arrancar no vulnera la regla en la práctica) | correcta |
| E-50 | `ChangeServiceConfig` | proceso elevado | `Native/ServiceWorker.cs:24,79,84` | falta (P-02-03) |
| E-51 | Activar o desactivar tarea | UI; proceso elevado | `Native/LogonTasks.cs:45-51` (ruta que da Windows, fuera de `\Microsoft\Windows`, con desencadenador de inicio) | correcta |
| E-52 | `winget install` / `upgrade` | UI | confirmación `App/Pages/Programs/CataloguePage.xaml.cs:78`; `Native/WingetClient.cs:69-75` | correcta |
| E-53 | Memoria de otros procesos | procesos con nombre de desarrollo | `Native/LaunchReader.cs:79-82` (longitud tomada del otro proceso) | falta (P-02-08) |
| E-54 | Lista de procesos | Windows y nombres de proceso | `Native/ProcessReader.cs:86-97,139` (reintento por tamaño) | correcta |
| E-55 | Propietario y sesión | Windows | `Native/ProcessOwners.cs:25-33` | correcta |
| E-56 | Traza ETW | solo el proceso elevado | `Native/NetworkTrace.cs:44` (longitud comprobada); `Native/TraceSession.cs:51` | correcta |
| E-57 | `[Run]` del instalador | instalador | `installer/installer.iss:104,107` (`runasoriginaluser`) | correcta |
| E-58 | `[InstallDelete]` | instalador | `installer/installer.iss:47,179` (carpeta no elegible en la ventana; con `/DIR=` exige que haya `Timonel.exe`) | correcta (la guarda es solo por nombre de archivo) |
| E-59 | Descarga e instalación de .NET | instalador | `installer/installer.iss:154` (SHA-256 fijo), `:159` | no se pudo determinar (H-02-2) |
| E-60 | `tools/run-hidden.ps1` | Dev | recibe la orden de `verify.ps1`; no es entrada de terceros | no aplica |
| E-61 | `installer/test.ps1` | Dev | `installer/test.ps1:87` (restaura `Run`) | no aplica |
| E-62 | `dotnet publish` | Dev | argumentos fijos (`installer/common.ps1:14`), sin lockfile | falta (P-02-09) |
| E-63 | `git` y `gh release create` | Dev | `release.ps1:146,157-166` | correcta |
| E-64 | API de GitHub y descarga de comprobación | Dev | `release.ps1:99-100,121` | correcta |
| E-65 | `tools/measure.ps1` | Dev | borra solo su carpeta temporal (`:59,103`) | no aplica |
| E-66 | `installer/build.ps1` | Dev | `installer/build.ps1:19` (carpeta de nombre aleatorio creada por el script) | correcta |
| E-67 | Subclase de ventana del atajo | MU (UIPI impide integridad inferior) | `App/Shell/GlobalHotkey.cs:24,46` | correcta |
| E-68 | Subclase de la bandeja y el cierre | MU | `App/Shell/Notifier.cs:52,156-167` | correcta |
| E-69 | `winget uninstall` | UI | confirmación `App/Pages/Programs/InstalledPage.xaml.cs:84`; `Native/WingetClient.cs:60`; nunca con el permiso único | correcta |
| E-70 | Iconos de ejecutables ajenos | rutas de procesos y del registro | `App/Controls/IconCache.cs:78-79` (sin elevar, con la miniatura de Windows) | correcta |
| E-71 | winget del proceso elevado | proceso elevado | `Native/PackagedWinget.cs:27,35` (solo bajo `Program Files\WindowsApps`); `App/Shell/AppServices.cs:163` | correcta |
| E-72 | Carpetas ofrecidas como restos | nombres escritos por instaladores ajenos | `Core/Programs/LeftoverFinder.cs:56,86-89,100` | falta (P-02-06) |

### Correcciones al inventario

- E-31: la lectura sí valida el contenido, en `Core/Programs/ProgramList.cs:60-99` (la llama `CatalogueViewModel.cs:112`).
- E-46: sí hay confirmación, en `App/Pages/Cleanup/TemporaryPage.xaml.cs:76`.
- E-52: instalar y actualizar no exigen «permiso de administrador previo». Por defecto corren sin elevar; solo van por el elevado con el ajuste de permiso único y más de un identificador (`Core/Programs/SinglePermission.cs:45-54`). La línea 73 es donde se abre ese lote, no una comprobación previa.
- E-67, E-68, E-69, E-70, E-71, E-72: «sin determinar» queda resuelto en la tabla.
- La tabla «Totales por tipo» sigue sumando 66; con las seis filas añadidas son 72.

## Hallazgos

### P-02-01 · Un programa sin permisos puede ejecutar su código dentro del Timonel elevado con variables de entorno de .NET
**Área:** Seguridad · **Severidad:** Alto · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Alto (a: Bajo; b: más de un día)
**Ubicación:** `src/Timonel/Timonel.csproj:10` (`<SelfContained>false</SelfContained>`, sin `AppHostDotNetSearch` ni `StartupHookSupport`); `src/Timonel.Native/Elevation.cs:25-30` y `:51-57` (relanzamiento con `runas` de ese mismo apphost).
**Estado:** nuevo
**Problema:** los cinco modos elevados son el mismo ejecutable .NET dependiente del runtime. Al elevar, Windows construye el entorno del proceso con las variables persistentes del usuario (`HKCU\Environment`), que cualquier programa sin permisos puede escribir. El host de .NET las obedece antes de llegar a `Main`, es decir, antes de cualquier `Parse`:

- `DOTNET_ROOT` / `DOTNET_ROOT_X64`: de qué carpeta se carga `hostfxr.dll` y el runtime.
- `DOTNET_STARTUP_HOOKS`: un ensamblado que se ejecuta antes de `Main`. El `runtimeconfig.json` compilado (`bin/Release/.../Timonel.runtimeconfig.json`) no lleva `System.StartupHookProvider.IsSupported`, así que está permitido.
- `CORECLR_ENABLE_PROFILING`, `CORECLR_PROFILER`, `CORECLR_PROFILER_PATH`: una DLL nativa que el runtime carga como perfilador.
- `DOTNET_DiagnosticPorts`: el runtime se conecta a una tubería ajena, desde la que se puede adjuntar un perfilador (conocimiento general, sin probar).

**Impacto:** un programa que corre como el usuario, sin permisos, fija una de esas variables y espera a que la persona use en Timonel algo que pida permiso (parar un servicio, cerrar un proceso elevado, medir la red), o lanza él mismo `Timonel.exe --measure …` con `runas`. La persona aprueba un aviso de Windows de Timonel, instalado en Program Files, y lo que corre como administrador es código del atacante. Es control completo del equipo. Deja sin efecto dos reglas de `CONTEXT.md`: «El proceso elevado no se fía de quien lo llama» e instalar en Program Files para que no le cambien el ejecutable. Condiciones: cuenta de administrador con UAC (con una cuenta estándar, el elevado corre con el entorno del otro administrador y no le afecta) y una aprobación de la persona. Microsoft no considera UAC una frontera de seguridad y el mismo programa podría pedir permiso con su propio nombre; lo que gana aquí es que el aviso es el que la persona espera.
CVSS:4.0/AV:L/AC:L/AT:P/PR:L/UI:A/VC:H/VI:H/VA:H/SC:N/SI:N/SA:N
**Evidencia:** lectura de `Timonel.csproj`, de `Directory.Build.props` y del `runtimeconfig.json` de Release; `grep` sin coincidencias de `StartupHookSupport`, `AppHostDotNetSearch` ni `DOTNET_` en el repositorio; en el SDK 11.0.101, `Microsoft.NET.Sdk.targets` solo desactiva los startup hooks si se define `StartupHookSupport`. Se buscó mitigación en el manifiesto, en `Program.cs` y en el instalador: no hay. **Reproducido sin elevar** el 2026-12-28, con variables puestas solo en el proceso hijo y `--service` con un encargo no válido: sin variables, el ejecutable sale con 10; con `DOTNET_STARTUP_HOOKS` a un archivo que no existe, falla al cargar el gancho antes de `Main`; con `DOTNET_ROOT` a una carpeta sin .NET, busca ahí el runtime y no arranca. El verificador obtuvo lo mismo con la copia instalada en Program Files. **Sin reproducir:** que el proceso elevado reciba las variables de `HKCU\Environment`, que es comportamiento conocido de Windows (MITRE T1574.012), y la carga de código propio.
**Solución propuesta:**
- a) Inmediata y barata, en `Timonel.csproj`: `<AppHostDotNetSearch>Global</AppHostDotNetSearch>` (ignora `DOTNET_ROOT`; disponible desde el SDK de .NET 9) y `<StartupHookSupport>false</StartupHookSupport>`. Comprobar que `verify.ps1` y los UI tests siguen en verde.
- Las dos existen en el SDK 11.0.101. `AppHostDotNetSearch` solo se aplica al publicar: hay que comprobarla sobre la salida de `dotnet publish`, en limpio. `StartupHookSupport` conviene limitarla a Release, porque algunas herramientas de desarrollo usan esos ganchos. **No bajan la severidad por sí solas:** con el perfilador abierto, el atacante cambia de variable.
- b) Lo anterior **no** cubre el perfilador, que no se puede desactivar desde el proyecto (tampoco, previsiblemente, `DOTNET_ADDITIONAL_DEPS`). Cierre completo: que lo elevado sea un ejecutable aparte compilado con NativeAOT (sin host, sin perfilador, sin hooks), instalado junto a `Timonel.exe`, con solo `Core` y los workers. Subtareas: pasar las interfaces `[ComImport]` de `TaskScheduler.cs` a `[GeneratedComInterface]`; generación de origen para el JSON de las tuberías; nuevo proyecto y cambio de `Environment.ProcessPath` por su ruta en `Elevation`; incluirlo en el publicado y en el instalador.

No se propone publicar autocontenido: ya se descartó por tamaño y además no cubriría hooks ni perfilador.
**Criterio de aceptación:** con el ejecutable publicado, `DOTNET_ROOT*`, `DOTNET_STARTUP_HOOKS`, `CORECLR_PROFILER*` y `DOTNET_DiagnosticPorts`, puestas solo en el proceso, no cambian nada en los modos elevados. Se comprueba sin elevar.

### P-02-02 · «Deshacer cambios» puede cambiar como administrador un servicio distinto del que enseña
**Área:** Seguridad · **Severidad:** Medio · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `src/Timonel.Core/Services/ServiceManager.cs:85` (`_changes = file.Load();`); `src/Timonel/Dialogs/ServiceChangesDialog.xaml.cs:13` (`public string Title => Change.DisplayName;`); `src/Timonel/Pages/ServicesPage.xaml.cs:156` (`SetStartModeAsync(change.Name, change.DisplayName, change.Original)`).
**Estado:** nuevo
**Problema:** `services.json` está en `%LocalAppData%\Timonel`. El diálogo enseña el `DisplayName` que trae el archivo y ejecuta sobre su `Name`; nada comprueba que sean del mismo servicio, ni que `Current` sea el arranque real. El nombre interno no se ve en ningún sitio del diálogo, y deshacer no pasa por la confirmación de `ConfirmAsync` (`ServicesPage.xaml.cs:136`), ni siquiera cuando el resultado es «Deshabilitado».
**Impacto:** un programa sin permisos añade una entrada `{ Name: <servicio que le interesa, p. ej. wuauserv>, DisplayName: "SQL Server", Original: Disabled, Current: Manual }`. La persona pulsa «Deshacer» creyendo que restaura SQL Server, aprueba el aviso y deshabilita las actualizaciones de Windows o cualquier otro servicio que `ServiceRules` no proteja. Como `original == mode`, `Remember` (`ServiceManager.cs:129-132`) borra la entrada y no queda rastro en Timonel. El proceso elevado valida bien el encargo; lo engañado es quien lo aprueba.
CVSS:4.0/AV:L/AC:L/AT:P/PR:L/UI:A/VC:N/VI:L/VA:H/SC:N/SI:N/SA:N
**Evidencia:** recorrido `JsonFile.Load` → `ServiceChangesDialog` → `ServiceManager.SetStartMode` → `ServiceCommand.Create` (solo rechaza intocables). No hay otra comprobación.
**Solución propuesta:** al abrir el diálogo, tomar el nombre visible del propio Windows (`IServiceReader.ReadAll`) a partir de `Name`, enseñar también el nombre interno, descartar las entradas cuyo servicio no exista o cuyo arranque actual no sea `Current`, y confirmar con el nombre real antes de elevar.
**Criterio de aceptación:** prueba de ViewModel con un `services.json` cuyo `DisplayName` no corresponde a `Name`: la fila enseña el nombre real del servicio, o no aparece.

### P-02-03 · El proceso elevado acepta un servicio intocable por sesión si el sufijo va en mayúsculas
**Área:** Seguridad · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `src/Timonel.Core/Services/ServiceRules.cs:27` y `:40` (`[GeneratedRegex(@"_[0-9a-f]{4,8}\z")]`, sin `IgnoreCase`).
**Estado:** nuevo
**Problema:** `IsEssential` quita el sufijo de sesión con una expresión que solo admite hexadecimal en minúsculas, y después busca en un conjunto que ignora mayúsculas. `webthreatdefusersvc_1a2b3` se reconoce; `webthreatdefusersvc_1A2B3` no, y el gestor de servicios, que no distingue mayúsculas, abre el mismo servicio. `IsPerSession` falla igual.
**Impacto:** con `--service Stop` o `--service SetStartMode … Disabled` aprobado, se puede detener o deshabilitar la instancia de usuario de la protección contra amenazas web, la única de la lista que es por sesión. Alcance pequeño: exige sufijo con alguna letra, un lanzamiento a mano del modo elevado y la aprobación; la interfaz nunca genera esa forma. Incumple la regla «se niega con los servicios de `ServiceRules`».
CVSS:4.0/AV:L/AC:L/AT:N/PR:L/UI:A/VC:N/VI:L/VA:L/SC:N/SI:N/SA:N
**Evidencia:** lectura de la expresión y de `ServiceCommand.Create` (`ServiceCommand.cs:57-60`). No se ha ejecutado.
**Solución propuesta:** `[GeneratedRegex(@"_[0-9a-f]{4,8}\z", RegexOptions.IgnoreCase)]` y un caso de prueba.
**Criterio de aceptación:** `ServiceCommand.Parse(["--service","Stop","webthreatdefusersvc_1A2B3"])` devuelve `NotAllowed`.

### P-02-04 · La comprobación del instalador descargado se puede esquivar cambiando una unión de la carpeta de datos
**Área:** Seguridad · **Severidad:** Bajo · **Confianza:** Media · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `src/Timonel.Core/Updating/AppUpdater.cs:56-67`.
**Estado:** nuevo
**Problema:** el archivo se abre y se comprueba por su descriptor, pero se lanza por su ruta de texto (`new VerifiedSetup(target, lease)`). El descriptor impide cambiar el archivo, no una unión que esté más arriba en la ruta: si `%LocalAppData%\Timonel` (o `update`) es una unión, se puede redirigir a otra carpeta después de abrir el archivo, y `Process.Start` resuelve la ruta nueva. No hace falta ganar una carrera estrecha: el hash se lee del descriptor antiguo y sigue coincidiendo.
**Impacto:** otro programa del usuario consigue que, al pulsar «Actualizar», el aviso de permisos que la persona espera sea de su ejecutable, con el mismo nombre. Incumple la regla «el archivo se queda cogido desde antes de comprobarlo hasta que está en marcha». Se deja en Bajo porque un programa con ese mismo nivel puede alterar el proceso de Timonel sin elevar por otros medios.
CVSS:4.0/AV:L/AC:L/AT:P/PR:L/UI:A/VC:H/VI:H/VA:H/SC:N/SI:N/SA:N
**Evidencia:** lectura de `AppUpdater.cs` y `GitHubReleases.cs:68-78`. Depende del comportamiento de NTFS con uniones, sin reproducir.
**Solución propuesta:** pedir a Windows la ruta final del descriptor ya abierto (`GetFinalPathNameByHandleW`) y lanzar esa, que no contiene uniones y cuyas carpetas no se pueden renombrar mientras el archivo siga cogido.
**Criterio de aceptación:** prueba que crea la carpeta de datos como unión, la redirige después de `DownloadAsync` y comprueba que `VerifiedSetup.Path` sigue apuntando al archivo verificado.

### P-02-05 · El nombre de un programa de una lista importada puede falsear la pregunta de instalación
**Área:** Seguridad · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `src/Timonel.Core/Programs/ProgramList.cs:82-83` (`name.Trim()`); `src/Timonel/Pages/Programs/CataloguePage.xaml.cs:78-82`.
**Estado:** nuevo
**Problema:** el nombre sale tal cual del archivo, con saltos de línea y caracteres de formato dentro, y la confirmación lo concatena como texto: `$"    {r.Name}, de {r.SourceText} ({r.Program.Id})"`. Un nombre como `7-Zip, de winget (7zip.7zip)` seguido de muchos saltos de línea empuja el identificador real fuera de la vista. Las filas importadas llegan ya marcadas (`:70`).
**Impacto:** una lista preparada hace instalar un paquete del catálogo distinto del que se lee, con permiso de administrador si está el permiso único. Lo acota que el identificador sí se ve en la fila de la lista y que solo valen paquetes de los dos catálogos. `CONTEXT.md` dice que una lista importada no es de fiar.
**Evidencia:** `ProgramList.Read` solo valida origen e identificador; `Trim` no toca el interior.
**Solución propuesta:** en `ProgramList.Read`, quitar del nombre los caracteres de control, de formato y separadores de línea y de párrafo, y limitar su longitud (p. ej. 120). En la confirmación, poner el identificador delante.
**Criterio de aceptación:** prueba en la que un nombre con `\n`, U+2028 y U+202E sale en una sola línea y sin ellos.

### P-02-06 · La búsqueda de restos puede ofrecer carpetas que usa otro programa, compartidas o tras una unión
**Área:** Seguridad · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `src/Timonel.Core/Programs/LeftoverFinder.cs:49-57`, `:78-79`, `:100-111`.
**Estado:** nuevo
**Problema:** tres huecos frente a la regla «no sigue enlaces, no ofrece carpetas compartidas ni lo que use otro programa»:
1. `taken` compara rutas iguales, no contenidas. Al quitar un programa llamado `Contoso` quedando `Contoso.Editor` instalado, se ofrece `%AppData%\Contoso`, que contiene `Contoso\Editor`.
2. En la ruta `editor\app` (`:79`) la segunda parte no pasa por `_shared` ni por el filtro de `Windows`: un identificador `Microsoft.Windows` daría `%LocalAppData%\Microsoft\Windows`.
3. `IsPlainFolder` mira solo la última carpeta; si la del editor es una unión, se envía a la papelera lo que hay al otro lado.

**Impacto:** la persona puede enviar a la papelera datos de un programa que sigue instalado. Lo acotan la papelera, que nada viene marcado y que la ruta se enseña entera.
**Evidencia:** lectura de `Find`, `Candidates` y `Combine`.
**Solución propuesta:** descartar un candidato si alguna ruta de `taken` o de `inUse` cuelga de él; aplicar `_shared` y el filtro de `Windows` también a `app`; comprobar el atributo de punto de reanálisis en cada tramo por debajo de la carpeta base.
**Criterio de aceptación:** una prueba por cada uno de los tres casos en la que no se ofrece la carpeta.

### P-02-07 · El Explorador se abre sin ruta completa desde Procesos
**Área:** Seguridad · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `src/Timonel/Pages/ProcessesPage.xaml.cs:307` (`new ProcessStartInfo("explorer.exe", …) { UseShellExecute = false }`).
**Estado:** nuevo
**Problema:** con ese modo, Windows busca `explorer.exe` en la carpeta de la app y en la carpeta de trabajo antes que en la de Windows. `LargeFilesPage.xaml.cs:75` ya usa la ruta completa.
**Impacto:** si Timonel se abre con la carpeta de trabajo en una carpeta donde otro dejó un `explorer.exe`, se ejecutaría ese, con los permisos de Timonel. No cruza privilegios salvo que la persona lo hubiera abierto como administrador. CWE-427.
**Evidencia:** comparación de los dos usos.
**Solución propuesta:** `Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe")`, en un solo sitio para los dos.
**Criterio de aceptación:** no queda ningún `Process.Start` de un ejecutable de Windows sin ruta completa.

### P-02-08 · La lectura de la carpeta de trabajo ajena puede escribir un byte más allá del búfer
**Área:** Seguridad · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `src/Timonel.Native/LaunchReader.cs:79-82`.
**Estado:** nuevo
**Problema:** `char[] text = new char[folder.Length / 2];` y después `ReadProcessMemory(..., target, folder.Length, ...)`. `folder.Length` viene de la memoria del otro proceso; si es impar, el búfer mide un byte menos de lo que se pide leer.
**Impacto:** un proceso llamado como uno de desarrollo (`node.exe`, …) puede provocar una escritura de un byte fuera del array en Timonel. Con la disposición actual de objetos de .NET cae en relleno y no tiene efecto observable; se corrige porque el dato lo controla otro.
**Evidencia:** aritmética de las dos líneas. Es lo único que salió de contrastar las declaraciones nativas con `dotnet-pinvoke` que toca la memoria.
**Solución propuesta:** leer `(nuint)(text.Length * sizeof(char))` bytes.
**Criterio de aceptación:** el tamaño pedido a `ReadProcessMemory` se calcula a partir del búfer.

### P-02-09 · La compilación que se publica no usa archivo de bloqueo ni orígenes NuGet fijados
**Área:** Seguridad · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `Directory.Packages.props`; `installer/common.ps1:14`. No hay `packages.lock.json` ni `nuget.config` en el repositorio.
**Estado:** nuevo
**Problema:** las versiones directas están fijadas, pero no se comprueba el contenido ni queda fijado el árbol transitivo, y los orígenes son los de la máquina de quien publica (la línea base muestra uno local además de nuget.org). El instalador publicado se compila así.
**Impacto:** A03:2025. Un origen adicional o una caché alterada podrían meter otro paquete en el binario que se distribuye sin que nada lo avise. No hay indicio de que haya ocurrido.
**Evidencia:** `git ls-files`; salida de `dotnet list package` en la línea base.
**Solución propuesta:** `RestorePackagesWithLockFile` en `Directory.Build.props`, restaurar en modo bloqueado en `verify.ps1` o `release.ps1`, y un `nuget.config` con `<clear/>` y solo nuget.org.
**Criterio de aceptación:** un cambio en el árbol de paquetes sin actualizar el archivo de bloqueo hace fallar la verificación.

## Propuestas

### P-02-10 · Comprobar quién está al otro lado de las tuberías
**Área:** Seguridad · **Tipo:** Propuesta · **Retorno:** Bajo · **Esfuerzo:** Bajo
**Ubicación:** `src/Timonel.Native/ElevatedWinget.cs:44-49`, `TrafficMeter.cs:75-80`, `MeterWorker.cs:40-43`, `WingetWorker.cs:45-48`.
**Problema:** ningún extremo compara el PID del otro (`GetNamedPipeClientProcessId` / `GetNamedPipeServerProcessId`). Los nombres de tubería se pueden listar, así que otro programa del usuario puede conectarse antes que el elevado y contar resultados falsos; y si Timonel muriera con el aviso de permisos abierto, podría crear la tubería y recibir las medidas de red.
**Impacto:** defensa en profundidad. Hoy no es un defecto con consecuencia clara frente a alguien que ya corre como el usuario.

### P-02-11 · Cargar las DLL nativas solo desde System32
**Área:** Seguridad · **Tipo:** Propuesta · **Retorno:** Bajo · **Esfuerzo:** Bajo
**Ubicación:** `src/Timonel.Native` y `src/Timonel` (sin `DefaultDllImportSearchPaths`).
**Problema:** `[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.System32)]` evita que una `wtsapi32.dll` o `iphlpapi.dll` puesta junto al ejecutable se cargue en una copia compilada o portátil. En la instalada no es explotable: la carpeta solo la escribe un administrador.

### P-02-12 · Publicar un SBOM y avisar si el .NET que descarga el instalador se queda atrás
**Área:** Seguridad · **Tipo:** Propuesta · **Retorno:** Medio · **Esfuerzo:** Bajo
**Ubicación:** `release.ps1:204-245`; `installer/installer.iss:21-23`.
**Problema:** la app se distribuye sin inventario de componentes (CycloneDX o SPDX), y la versión de .NET está escrita a mano (`11.0.1`): una instalación nueva recibiría una sin los parches posteriores. Que `release.ps1` genere el SBOM y compare la versión fijada con la última publicada.

## Hipótesis por verificar

- **H-02-1 · El proceso elevado escribe `crash.log` en una carpeta del usuario** (`src/Timonel/Shell/CrashLog.cs:20-30`, `src/Timonel/Program.cs:41`; la carpeta la decide `TIMONEL_DATA` o `%LocalAppData%\Timonel`). Con una unión y un enlace simbólico, un fallo en modo elevado añadiría texto, o recortaría, un archivo protegido. Falta encontrar una excepción que se pueda provocar desde fuera en un modo elevado (no encontré ninguna fiable) y ver cuánto del texto se controla. Aunque no se confirme, conviene que el elevado no escriba ahí (visor de eventos o una carpeta de administrador).
- **H-02-2 · Lo que ejecuta un instalador elevado desde carpetas del usuario.** a) `dotnet-runtime.exe` se comprueba y se ejecuta desde `{tmp}` (`installer/installer.iss:154-159`): hay que ver qué permisos pone la versión de Inno Setup usada en esa carpeta cuando corre elevada. b) El instalador de la actualización corre desde `%LocalAppData%\Timonel\update\<guid>`: comprobar con Process Monitor que no carga DLL de su propia carpeta.
- **H-02-3 · Instaladores que winget elevado deja en el `TEMP` del usuario** (`src/Timonel.Native/WingetWorker.cs:86-87`, permiso único): si la versión de winget no protege la descarga, otro programa podría cambiarla entre su comprobación y su ejecución. Es comportamiento de winget, no de Timonel; habría que observarlo.
- **H-02-4 · El desinstalador y una unión en `%LocalAppData%\Timonel`** (`installer/installer.iss:207-210`, `DelTree` como administrador): confirmar que `DelTree` de Inno no sigue una unión en la propia carpeta de partida. Creo que no la sigue, pero no lo he comprobado.
- **H-02-5 · Timonel abierto a mano como administrador** (no es el uso previsto): Limpieza borra por ruta en `%TEMP%` (`src/Timonel.Core/Cleanup/Cleaner.cs:127-132`) y otro programa podría cambiar una subcarpeta por una unión entre la enumeración y el borrado. Haría falta decidir si ese uso se admite; si no, desactivar Limpieza cuando el proceso está elevado.
- **H-02-6 · Filas falsas en las tablas de winget** (`src/Timonel.Core/Programs/WingetTable.cs:236-258`): si winget escribe tal cual un `DisplayName` con saltos de línea (cualquiera puede escribirlo en HKCU), se podrían inyectar filas en «Instalados». Haría falta probarlo con una clave de desinstalación de prueba.

## Pendiente de verificar en ejecución

1. P-02-01, prueba inocua: definir como variable de usuario `DOTNET_STARTUP_HOOKS` con la ruta de un ensamblado de prueba que solo escriba un archivo con el nivel de integridad del proceso; provocar una acción elevada; mirar el archivo y borrar la variable. Repetir tras la corrección y con un perfilador de prueba.
2. P-02-04: con la carpeta de datos como unión y un ejecutable inocuo, redirigirla entre la descarga y el lanzamiento.
3. P-02-03: basta una prueba unitaria; no detener ningún servicio real.
4. H-02-2, H-02-3 y H-02-4 con Process Monitor y `icacls`, en una máquina desechable.

## Para otras áreas

- `src/Timonel.Core/Cleanup/LargeFiles.cs:118`: fuera de la carpeta del usuario no se marca nada como «de un proyecto», así que en `D:\…\node_modules` o `.git` sí se puede enviar a la papelera. Contradice la regla de `CONTEXT.md` (área de funcionalidad).
- `src/Timonel.Core/Cleanup/CleanupCategory.cs:10-11`: si `TMP` y `TEMP` no estuvieran definidas, `Path.GetTempPath()` devuelve el perfil del usuario, y «Archivos temporales», que viene marcada, borraría sin papelera. Conviene una guarda (datos / fiabilidad).
- `src/Timonel/Shell/AppServices.cs:55`: un `settings.json` con `"ProtectedPrograms": null` hace fallar el arranque; `src/Timonel.Native/ElevatedWinget.cs:92` no tolera una línea mal formada (fiabilidad).
- `src/Timonel.Core/Processes/ProcessKiller.cs:75,95`: `history.json` guarda el nombre «proyecto · script», incluido el caso ya aceptado del valor que se toma por script. El README habla de enseñarlo, no de guardarlo (privacidad).
- `src/Timonel/Shell/Notifier.cs:209`: `TrackPopupMenu` devuelve `BOOL` (32 bits) y se declara como `nuint` (robustez).
- No hay CI en `.github/` (área 12).

## Puntos fuertes

- Un solo `Parse` por encargo, compartido por los dos lados, con número de argumentos exacto, enumerados solo por su nombre (se evita que `Enum.TryParse` admita números), expresiones ancladas con `\A…\z` y límites de cantidad.
- El elevado no lee ajustes ni registro HKCU en sus rutas propias, y vuelve a comprobar identidad (PID y hora de arranque con el descriptor ya abierto), proceso crítico y servicios.
- Argumentos siempre por `ArgumentList`, sin shell ni concatenación; winget elevado solo desde `Program Files\WindowsApps`; `--exact` en instalar, actualizar y desinstalar.
- Tuberías con `CurrentUserOnly`, `FirstPipeInstance`, una sola instancia, nombre aleatorio y cliente elevado en nivel anónimo (no suplantable). El protocolo no permite ampliar un lote aprobado.
- Los ganchos de prueba peligrosos (`TIMONEL_WINGET`, `_REGISTRY`, `_RELEASES`, `_TRAFFIC`) desaparecen en Release.
- Actualización propia: direcciones exigidas exactas, HTTPS, topes de tamaño, carpeta nueva por descarga, hash sobre el archivo cogido, nunca una versión anterior.
- Instalador: Program Files, sin elegir carpeta, se niega a vaciar una ajena, .NET con SHA-256 fijo, la app se relanza como el usuario original.
- `release.ps1` exige rama, árbol limpio, etiqueta nueva y comprueba lo publicado. Sin secretos en el repositorio.
- Limpieza no sigue enlaces y confirma lo irreversible; las listas importadas no aportan direcciones.
- Interop: `LibraryImport` con `SafeHandle` en procesos y servicios. Al contrastar los desplazamientos de las estructuras (`SHFILEOPSTRUCTW`, `SHQUERYRBINFO`, `NOTIFYICONDATAW`, `EVENT_TRACE_PROPERTIES`, `EVENT_TRACE_LOGFILEW`, `EVENT_RECORD`, `DISK_PERFORMANCE`) no encontré tamaños erróneos (por lectura, sin `Marshal.SizeOf`).

## Para escalar

- **H-02-2 y H-02-3**: dependen de cómo se comportan Inno Setup y winget elevados, que no se ve en este código. Necesitan observación en ejecución más que más lectura.
- **P-02-01 (b)**: la detección está cerrada, pero el diseño del ejecutable elevado aparte (NativeAOT, COM generado) merece una pasada de arquitectura antes de comprometer el esfuerzo.

## Qué se revisó y qué no

- **Entero:** los archivos `.cs` de `src/Timonel.Native`; `Program.cs`, `App.xaml.cs`, `MainWindow.xaml.cs` y `Shell/` (salvo `Heartbeat` y `MemoryKeeper`) de `src/Timonel`; en `Core`, encargos, reglas, cierre, limpieza, programas, actualización, almacenamiento, arranque y servicios; `installer/*.iss` y `*.ps1`, `release.ps1`, `verify.ps1`, `tools/run-hidden.ps1`, `tools/measure.ps1`, `Timonel.csproj`, `app.manifest`, `Directory.*.props`, `global.json`, `CONTEXT.md`, `.gitignore`.
- **Por parte o por búsqueda:** páginas y diálogos (los que confirman acciones o lanzan procesos), `ServicesViewModel`, `ProcessesViewModel`, `tools/new-icon.ps1` (principio), `README.md` (secciones de privacidad e instalación). El resto de `Core` (monitorización, gráficas, textos, ventana, navegación y demás ViewModels) se barrió buscando archivos, registro, red, portapapeles y procesos, sin lectura línea a línea.
- **No abierto:** `tests/`, XAML sin lógica, `bin/`, `obj/` (salvo `runtimeconfig.json`), `installer/Output/`, `LICENSE`. No se revisó la configuración de la cuenta o del repositorio en GitHub (verificación en dos pasos, protección de rama).
- **Sin ejecutar:** ningún hallazgo está reproducido.

## Modelo real con el que trabajaste

Sonnet 5.6 (`claude-sonnet-5-6`), según el entorno. Esfuerzo asignado: high.

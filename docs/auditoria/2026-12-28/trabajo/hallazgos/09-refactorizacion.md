# Área 09 · Refactorización y limpieza · hallazgos provisionales

Revisado: commit `bf33003` (el árbol de trabajo solo tiene `docs/` sin seguimiento). Se leyó entero el código de las páginas de Conexiones, Procesos, Programas (3) y Limpieza (2), los ViewModels de Conexiones y Procesos, `AppServices`, la parte nativa de tuberías y elevación, `ProcessGuard`, `ServiceRules`, los `.csproj`, `.editorconfig`, `CONTEXT.md`, y los scripts `release.ps1`, `verify.ps1`, `installer/common.ps1`, `installer/build.ps1`. El resto de `src/`, `tests/` y los XAML se revisó por búsqueda (detalle en «Qué se revisó y qué no»). Verificación solo estática: no se compiló ni se ejecutó nada del proyecto.

Herramientas ejecutadas:
- `git ls-tree`, `git show`, `git grep` y `git log` sobre `bf33003` (solo lectura, git 2.56.1).
- Tres scripts de Node v24.22.3 en el directorio temporal de la sesión, que no tocan el proyecto: (1) declaraciones de `src/` sin ningún uso fuera de su línea, en `.cs` y `.xaml`; (2) líneas de 60 caracteres o más repetidas en dos archivos o más; (3) declaraciones de la pareja `Native`/`Core` que comparten firma (P/Invoke). Resultado: ningún miembro de producción sin uso; la duplicación que sale está en las páginas y en los P/Invoke.
- Comprobación con `grep` de los `x:Name`, los `x:Key`, los `x:Bind`/`Click=` y los `using` de 16 namespaces concretos.
- Sin skills de apoyo (el encargo no trajo ninguna).

Modelo: Haiku 5.5 (`claude-haiku-5-5`) · esfuerzo medium.

## Resumen y cobertura

| Severidad | Nº | IDs |
|---|---|---|
| Crítico | 0 | — |
| Alto | 0 | — |
| Medio | 0 | — |
| Bajo | 18 | P-09-01 a P-09-18 |
| Propuestas (Tier 4) | 2 | P-09-P1, P-09-P2 |

En una frase: no hay código muerto en producción (todos los candidatos tienen un uso fuera de su declaración), y los restos (TODO, pragmas, código comentado) están limpios. La deuda está en la duplicación entre páginas hermanas (Conexiones y Procesos; las tres de Programas), en las firmas nativas y el protocolo de tubería copiados, y en algunas responsabilidades mezcladas en `AppServices` y en `ConnectionsViewModel`. Ninguna se ha traducido en un fallo, así que ninguna llega a Medio por la rúbrica.

Puntuación del área (solo estática): 10 − 18 × 0,1 = 8,2, redondeado a medio punto: **8,0**. Sin topes, porque no hay Crítico ni Alto abiertos. Primera auditoría de esta área: sin Δ.

## Hallazgos

### P-09-01 · Dos `using` de `System.Security.Principal` que no se usan, y ningún analizador los marca
**Área:** Refactorización y limpieza · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `src/Timonel.Native/MeterWorker.cs:3` (`using System.Security.Principal;`), `src/Timonel.Native/WingetWorker.cs:3` (ídem)
**Estado:** nuevo
**Problema:** en ninguno de los dos archivos aparece un tipo de ese espacio de nombres (`WindowsIdentity`, `SecurityIdentifier`, `IdentityReference`, `WindowsPrincipal`, `NTAccount`...). Las búsquedas de los tipos más usados dan solo la línea del `using`.
**Impacto:** ruido en la lectura, sin efecto en el binario. Lo relevante es que la verificación en verde no lo detecta (ver Hipótesis H-1).
**Evidencia:** `git grep -n "Principal\|Identity\|Security" -- src/Timonel.Native/MeterWorker.cs src/Timonel.Native/WingetWorker.cs` solo devuelve la línea 3 de cada archivo.
**Solución propuesta:** quitar las dos líneas. Si se quiere que el compilador lo avise, ver H-1.
**Criterio de aceptación:** `dotnet build` y `dotnet format style --verify-no-changes` siguen en verde, y ningún `using` de estos dos archivos queda sin uso según la búsqueda.

### P-09-02 · Seis `x:Name` en XAML que ningún código usa
**Área:** Refactorización y limpieza · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `src/Timonel/Pages/ProcessesPage.xaml:30-33`: `x:Name="AllItem"`, `"DevelopmentItem"`, `"DetailsItem"`, `"UsersItem"`. El code-behind elige la pestaña por posición (`ViewBar.Items[(int)ViewModel.View]`, `ProcessesPage.xaml.cs:31`).
- `src/Timonel/Pages/Programs/InstalledPage.xaml:25`: `x:Name="SearchBox"`.
- `src/Timonel/Pages/Programs/ProgramsPage.xaml:22`: `x:Name="UpdatesTab"`.

**Estado:** nuevo
**Problema:** el nombre no se usa en el code-behind de su página ni en ningún otro archivo de `src/` o `tests/`, y no hay búsqueda por nombre (`FindName`, `FindChildByName`). Los UI tests localizan estos elementos por `AutomationId`, que es otra propiedad y sigue vigente. Cada `x:Name` genera un campo en la clase parcial que nadie lee.
**Impacto:** campos sin uso y lectura engañosa: parece que la página depende de esos nombres. Sin efecto para el usuario.
**Evidencia:** `git grep -n -w "AllItem\|DevelopmentItem\|DetailsItem\|UsersItem\|SearchBox\|UpdatesTab"` en `src/` y `tests/`. `ServicesPage.xaml.cs:19` sí usa `AllItem` y `DevelopmentItem`, así que son nombres de otra página.
**Solución propuesta:** quitar los `x:Name` de esos seis elementos. Mantener los `AutomationProperties.AutomationId`.
**Criterio de aceptación:** la compilación sigue sin advertencias y los UI tests de Procesos, Programas y Servicios encuentran los mismos elementos por `AutomationId`.

### P-09-03 · «Las filas no se mueven mientras se usan» se implementa cuatro veces, con nombres distintos
**Área:** Refactorización y limpieza · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Medio
**Ubicación:** `src/Timonel.Core/ViewModels/ConnectionsViewModel.cs:98` (`public bool Hold { get; set; }`), `:219-234` (`Render(bool hold)`), `:422-444` (`Replace`), `:446-463` (`Update`), `:110-117` (`SetExpanded` con `_expanded`, `:37`).
- `src/Timonel.Core/ViewModels/ProcessesViewModel.cs:104` (`public bool HoldOrder { get; set; }`), `:194-243` (`Render(bool keepOrder)` con `Reuse` y `places`), `:260-268` (`Fill`, con los huecos), `:151-158` (`SetExpanded` con `_expanded`, `:36`).

**Estado:** nuevo
**Problema:** el criterio de CONTEXT.md («las filas no se mueven mientras se usan») lo cumplen dos ViewModels con código distinto y con dos nombres para la misma idea (`Hold` frente a `HoldOrder`). La expansión por programa (`_expanded` + `SetExpanded`) es idéntica en los dos. Además, `ConnectionsViewModel.Replace` no reemplaza nada: concilia la lista moviendo y añadiendo filas (`Rows.Move`, `Rows.Insert`); el nombre engaña a quien lo lee por primera vez. `Update` es la versión que no mueve, pero el nombre no lo dice.
**Impacto:** una corrección en una de las dos reglas (por ejemplo, que la selección sobreviva a un reordenado) no llega a la otra. Hoy no hay fallo observado, por lo que no sube a Medio.
**Evidencia:** lectura de los dos archivos. Los dos conservan el orden con una estructura de «fila por clave» (`Rows.Select(...).ToDictionary` en Procesos, `keys` en Conexiones) y los dos tienen un `SetExpanded` con el mismo cuerpo.
**Solución propuesta:** a corto plazo, renombrar `Replace` a `Reconcile` (o similar) y `Hold` a `KeepOrder` en los dos, y extraer el `SetExpanded` común a una pequeña clase `ExpandedKeys`. A medio plazo, ver «Para escalar», punto 1.
**Criterio de aceptación:** los dos ViewModels usan el mismo nombre para el criterio, y los tests de `ConnectionsTests` y `ProcessesViewModelTests` pasan sin cambios de expectativa.

### P-09-04 · La plomería de lista, foco y menú contextual de Conexiones y Procesos está copiada
**Área:** Refactorización y limpieza · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Medio
**Ubicación:** `src/Timonel/Pages/ConnectionsPage.xaml.cs:108-115` (`UpdateHold`), `:117-127` (puntero), `:129` (foco), `:131` (tamaño), `:134-137` (desplegar), `:147-151` (buscar), `:153-187` (menú contextual con `menu.Closed` y `FindContainer` en línea).
- `src/Timonel/Pages/ProcessesPage.xaml.cs:133-140` (`UpdateHold`), `:142-152` (puntero), `:154` (foco), `:156` (tamaño), `:196-199` (desplegar), `:224-228` (buscar), `:231-253` (menú contextual), `:293-297` (`FindContainer`).

**Estado:** nuevo
**Problema:** `UpdateHold` es idéntico en los dos archivos, con el mismo comentario sobre el foco del teclado. Los manejadores de puntero, de foco y de tamaño, el cálculo del menú cerrado y el recorrido del árbol visual hasta el `ListViewItem` (`while (element is not null and not ListViewItem)`) se escriben dos veces. Ya divergen en un detalle: `ProcessesPage.OnBeat` omite el refresco mientras hay un diálogo abierto (`if (DialogGate.IsOpen) return;`, línea 89), y `ConnectionsPage.OnBeat` no lo hace (líneas 70-74). Hoy no es visible porque Conexiones no abre diálogos, pero la regla no vive en un solo sitio.
**Impacto:** el criterio de «las filas quietas» (CONTEXT.md) se tiene que mantener en dos páginas. Un cambio en el manejo del teclado o del menú deberá repetirse en ambas, con el riesgo de que una quede atrás.
**Evidencia:** `dup.js` marca como repetidas, con dos archivos cada una, `OnListFocusChanged`, `OnListSizeChanged`, `OnListPointerEntered`, `OnListPointerExited`, `OnExpandClick`, `OnFindInvoked`, `OnContextRequested`, la línea `FocusManager.GetFocusedElement(...)` y la búsqueda del `ListViewItem`.
**Solución propuesta:** un comportamiento común (por ejemplo, `ListHoldBehavior`) que reciba la lista, el `ViewModel` y una función que diga si hay diálogo abierto, y que las dos páginas enlacen con sus eventos. No mover el criterio a `Timonel.Core`: depende de WinUI.
**Criterio de aceptación:** `UpdateHold` existe una sola vez; los UI tests de Conexiones y de Procesos pasan; el criterio de no mover filas con el teclado o con el menú abierto se comprueba en ejecución en ambas páginas (ver «Pendiente de verificar en ejecución»).

### P-09-05 · Las tres páginas de Programas repiten el flujo de acción por lotes y el cableado de eventos
**Área:** Refactorización y limpieza · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Medio
**Ubicación:** `src/Timonel/Pages/Programs/InstalledPage.xaml.cs:80-101` (`OnActionClick`): `List.SelectedItems.Clear(); _host?.ShowResult("", isFine: true); ... ShowResult(summary, rows.All(r => r.Status == ProgramStatus.Done)); UpdateButtons();`
- `src/Timonel/Pages/Programs/CataloguePage.xaml.cs:74-91` (`OnActionClick`): el mismo esquema.
- `src/Timonel/Pages/Programs/UpdatesPage.xaml.cs:98-105` (`UpdateAsync`): el mismo esquema otra vez.
- `Selected` con el mismo filtro en `CataloguePage.xaml.cs:25`, `InstalledPage.xaml.cs:27` y `UpdatesPage.xaml.cs:29`.
- El cableado `OnLoaded`/`OnUnloaded`/`OnChanged` (suscripción a `PropertyChanged` del ViewModel y de `ProgramWorker`) en `CataloguePage.xaml.cs:29-43`, `InstalledPage.xaml.cs:31-45` y `UpdatesPage.xaml.cs:37-53`.
- El texto de «quedan fuera N» se escribe en `InstalledPage.xaml.cs:63-72` y en `UpdatesPage.xaml.cs:75-84`.

**Estado:** nuevo
**Problema:** el orden de las llamadas a `ShowResult` y a `UpdateButtons`, el criterio de «todo terminado» y la frase de los que quedan fuera están escritos tres o dos veces. Si cambia el texto o el criterio de éxito, hay que tocar varios archivos.
**Impacto:** cambios de copia repetidos en un área de cambio frecuente (ProgramsPage no está entre los hotspots, pero UpdatesPage tiene 4 cambios en los últimos seis meses). No hay fallo observado.
**Evidencia:** lectura de los cuatro métodos, que comparten estructura y casi las mismas líneas. `dup.js` marca `OnLoaded`/`OnChanged` repetidos en cinco páginas, incluidas las de Limpieza (`LargeFilesPage.xaml.cs:30-38`, `TemporaryPage.xaml.cs:30-40`).
**Solución propuesta:** ver P-09-P2 (base común). Como paso previo, extraer a un método estático el criterio `rows.All(r => r.Status == ProgramStatus.Done)` y el texto de «quedan fuera».
**Criterio de aceptación:** un único lugar para el texto de «quedan fuera» y el criterio de éxito; los UI tests de Programas pasan.

### P-09-06 · Helpers de visibilidad iguales copiados en cuatro páginas
**Área:** Refactorización y limpieza · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `public static Visibility HasText(string text) => text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;` en `src/Timonel/Pages/Cleanup/TemporaryPage.xaml.cs:26`, `src/Timonel/Pages/Programs/UpdatesPage.xaml.cs:33`, `src/Timonel/Pages/ServicesPage.xaml.cs:28` y `src/Timonel/Pages/SettingsPage.xaml.cs:34`. Variantes del mismo tipo: `ToVisibility(bool)` en `src/Timonel/Controls/ProgramProgress.xaml.cs:29`, `IsIdle(string)` en `src/Timonel/Pages/ProcessesPage.xaml.cs:50`, `IsShown(bool)` en `src/Timonel/Pages/StartupPage.xaml.cs:19`, `IsRunning(ServiceState)` en `src/Timonel/Pages/ServicesPage.xaml.cs:26`.
**Estado:** nuevo
**Problema:** cuatro copias idénticas de `HasText` y al menos cinco de la misma forma. `ConnectionsPage.xaml.cs:84` tiene un `HasText` que devuelve `bool`, con el mismo nombre y distinto tipo: otro motivo para confundirlos.
**Impacto:** ninguno hoy; cada página nueva copia el helper. Relacionado con P-06-11, que trata la cabecera y las medidas, no los convertidores.
**Evidencia:** `git grep -n "Visibility.Visible : Visibility.Collapsed"` en `src/`, que da 14 líneas con ese patrón.
**Solución propuesta:** un único convertidor `BoolToVisibility` y `TextToVisibility` en `src/Timonel/Controls/` (o `x:Bind` con `Converter`), y quitar las copias.
**Criterio de aceptación:** ningún método `static Visibility` con el cuerpo `Length > 0 ? ...` queda en las páginas; las pantallas se ven igual.

### P-09-07 · La barra de resultado se muestra con el mismo truco de cerrar y reabrir, copiado en cinco páginas
**Área:** Refactorización y limpieza · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `src/Timonel/Pages/Cleanup/CleanupPage.xaml.cs:19-25` (`ShowResult`)
- `src/Timonel/Pages/Programs/ProgramsPage.xaml.cs:27-35` (`ShowResult`)
- `src/Timonel/Pages/ProcessesPage.xaml.cs:367-375` (`ShowResult`)
- `src/Timonel/Pages/ServicesPage.xaml.cs:166-173` (`Show`)
- `src/Timonel/Pages/StartupPage.xaml.cs:50-54` (en línea, dentro de su manejador)

**Estado:** nuevo
**Problema:** la secuencia `Result.IsOpen = false; Title/Message/Severity = ...; Result.IsOpen = true;` aparece cinco veces. Solo `CleanupPage` y `ProgramsPage` ocultan la barra cuando el texto está vacío; `ProcessesPage`, `ServicesPage` y `StartupPage` no. Ninguna explica por qué se cierra antes de abrir (con `IsOpen = true` tras cambiar el texto, la barra se vuelve a anunciar; esa intención no está en ningún comentario).
**Impacto:** el criterio de «se oculta con texto vacío» difiere entre páginas, y el motivo del truco se pierde en cada copia. Relacionado con P-05-01 (mensajes no anunciados), que trata otra cosa.
**Evidencia:** lectura de las cinco implementaciones.
**Solución propuesta:** un método de extensión o un control `ResultBar` con `Show(title, message, severity)` y `Hide()`, con el comentario sobre el reanuncio.
**Criterio de aceptación:** una sola implementación; las cinco páginas siguen mostrando y ocultando la barra igual.

### P-09-08 · Firmas de P/Invoke idénticas declaradas en varios archivos
**Área:** Refactorización y limpieza · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `src/Timonel/Shell/GlobalHotkey.cs:57-61` y `src/Timonel/Shell/Notifier.cs:191-195`: `SetWindowSubclass` y `DefSubclassProc`, idénticas.
- `SetForegroundWindow(nint window)`, idéntica: `src/Timonel/MainWindow.xaml.cs:266-267` y `src/Timonel/Shell/Notifier.cs:216-217`.
- `OpenProcess(uint access, [MarshalAs(UnmanagedType.Bool)] bool inherit, int id)` que devuelve `SafeProcessHandle`, idéntica: `src/Timonel.Native/LaunchReader.cs:87` y `src/Timonel.Native/ProcessCloser.cs:48`.
- Solo en pruebas: `RegisterHotKey`, `UnregisterHotKey`, `RegisterWindowMessage`, `PostMessage`, `IsWindowVisible`, repetidos en `tests/Timonel.UiTests/DevelopmentTests.cs:149,153,178,182`, `TrayTests.cs:220,224,237` y `AppSession.cs:211`.

**Estado:** nuevo
**Problema:** la misma declaración nativa en dos sitios. Si una firma cambia (por ejemplo, el tipo de retorno de `OpenProcess`), hay que acordarse de los dos. Hoy coinciden, así que no hay divergencia real.
**Impacto:** riesgo de divergencia en código de interoperación, que es donde un desajuste no da error de compilación.
**Evidencia:** `git grep -n "partial .* OpenProcess(\|SetWindowSubclass(\|SetForegroundWindow("`. Las firmas se comparan carácter a carácter.
**Solución propuesta:** una clase interna `Win32` por proyecto (o una compartida en `Timonel.Native`, que `Timonel` ya referencia) con las firmas comunes. Las variantes que difieren (`OpenProcessToken`, `GetTokenInformation` con `int` frente a `byte*`) se quedan como están.
**Criterio de aceptación:** cada firma idéntica se declara una vez; la compilación y los UI tests de Notificador y de atajo global pasan.

### P-09-09 · El protocolo de «proceso elevado con tubería» está escrito dos veces, con el mismo nombre de tubería en cuatro sitios
**Área:** Refactorización y limpieza · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Medio
**Ubicación:** `src/Timonel.Native/ElevatedWinget.cs:33-55` (`OpenAsync`) y `src/Timonel.Native/TrafficMeter.cs:33-67` (`StartAsync`): mismo `new NamedPipeServerStream(name, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly | PipeOptions.FirstPipeInstance)` (`ElevatedWinget.cs:37-38`, `TrafficMeter.cs:39-40`), mismo `Task.Run<Task>(() => launch(...))` (`:42`, `:44`), mismo `CancellationTokenSource(_patience)` (`:43`, `:45`) y misma limpieza del pipe si falla.
- Generadores del nombre `timonel-<32 hex>`: `src/Timonel.Core/Connections/MeterCommand.cs:15` (`NewPipe()`) y `src/Timonel.Native/ElevatedWinget.cs:35` (`$"timonel-{Guid.NewGuid():N}"`, sin pasar por el de Core).
- Validadores del mismo formato: `src/Timonel.Core/Connections/MeterCommand.cs:23` y `src/Timonel.Core/Programs/ProgramOrder.cs:72`, con la misma expresión `\Atimonel-[0-9a-f]{32}\z`.
- Dos formas de abrir el ejecutable elevado en `src/Timonel.Native/Elevation.cs`: `Run` (`:22-44`, siempre `UseShellExecute = true`, `:27`) y `Open` (`:49-60`, `UseShellExecute = asAdministrator`, `:51`). Solo difieren en la rama sin permiso, que se usa en los UI tests.

**Estado:** nuevo
**Problema:** el mismo esquema de «abrir un proceso con permiso y esperar a que conecte por la tubería» en dos clases, y el formato del nombre en dos generadores y dos validadores. El validador es lo que impide que un nombre con otra forma llegue al proceso elevado; si el generador cambia en un sitio, el validador del otro lo rechazará sin error visible.
**Impacto:** riesgo de divergencia en la frontera de permisos. No hay fallo observado; el código tiene además `CurrentUserOnly` y `FirstPipeInstance` en ambos sitios, que es lo correcto. La parte de seguridad de la tubería queda para el área 2 (ver «Para otras áreas»).
**Evidencia:** lectura de los archivos; `dup.js` marca la línea de `NamedPipeServerStream` repetida en dos archivos.
**Solución propuesta:** que `ElevatedWinget` use `MeterCommand.NewPipe()` (o un `PipeName` común en Core, con su validador), y un único `ElevatedPipe.Create(name)` y `ElevatedPipe.ConnectAsync(...)` compartido. Mantener `Run` y `Open` separados hasta que se revise la rama de prueba (H-3).
**Criterio de aceptación:** un solo generador y un solo validador del nombre; `TrafficTests` y `BatchTests` pasan.

### P-09-10 · El intervalo de 2 s del latido y el «hace N s» de la gráfica están puestos a mano en dos sitios
**Área:** Refactorización y limpieza · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `src/Timonel/Shell/Heartbeat.cs:10` (`private static readonly TimeSpan _interval = TimeSpan.FromSeconds(2);`) y `src/Timonel/Controls/LineChart.xaml.cs:21` (`private const int SecondsPerSample = 2;`), usado en `LineChart.xaml.cs:152`.
**Estado:** nuevo
**Problema:** la gráfica supone que cada muestra del historial es un latido de 2 s. Son dos constantes privadas sin relación en el código. Si alguien cambia el ritmo del latido, la etiqueta «Hace N s» de la gráfica miente sin ningún aviso. El `SystemMonitor` recibe las muestras desde `Heartbeat.Beat` (`AppServices.cs:50`).
**Impacto:** la etiqueta de tiempo de la gráfica deja de coincidir con la realidad al cambiar el ritmo. Medio de error sin fallo.
**Evidencia:** lectura de las dos constantes y de la línea de la gráfica que las usa.
**Solución propuesta:** exponer el intervalo en `Heartbeat` (`public static TimeSpan Interval`) y que la gráfica use `(int)Heartbeat.Interval.TotalSeconds`, o pasar el valor a `SystemMonitor` junto con la capacidad.
**Criterio de aceptación:** cambiar el intervalo del latido cambia también la etiqueta, sin tocar la gráfica; verificar en ejecución que «Hace N s» coincide con el ritmo real (ver «Pendiente de verificar en ejecución»).

### P-09-11 · La dirección del repositorio está escrita a mano en cinco sitios, en tres lenguajes
**Área:** Refactorización y limpieza · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `src/Timonel.Core/Updating/AppRelease.cs:10` (`Repository = "https://github.com/xfiberex/Timonel"`) y `:12` (`LatestRelease = "https://api.github.com/repos/xfiberex/Timonel/releases/latest"`); `release.ps1:57` (`$repository = "xfiberex/Timonel"`); `installer/installer.iss:16` (`#define Url "https://github.com/xfiberex/Timonel"`); `tests/Timonel.Tests/AppUpdateTests.cs:13`; `tests/Timonel.UiTests/AppUpdateTests.cs:14`.
**Estado:** nuevo
**Problema:** el mismo sitio en C#, PowerShell e Inno Setup. `AppRelease` ya valida que las direcciones de las descargas sean las suyas, así que un cambio de nombre del repositorio tiene que llegar a `Repository` y a `LatestRelease` a la vez; si no, la app no encuentra versiones nuevas (sin error visible) o rechaza las suyas.
**Impacto:** un cambio de nombre o de propietario deja la actualización rota sin que nada falle en la compilación. No hay fallo hoy.
**Evidencia:** `git grep -c "xfiberex"` fuera de `docs/`: 14 coincidencias en 10 archivos.
**Solución propuesta:** en C#, derivar `LatestRelease` de `Repository` con una sola constante `Owner/Name`. En `release.ps1` y en `installer.iss` leer la dirección del mismo sitio o, como mínimo, dejar un comentario que recuerde los cinco lugares.
**Criterio de aceptación:** una sola constante en C# para el propietario y el nombre; `AppUpdateTests` sigue verde.

### P-09-12 · `IsWingetFake` decide cinco cosas que no son de winget, y las costuras de prueba se leen en seis sitios
**Área:** Refactorización y limpieza · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Medio
**Ubicación:** `src/Timonel/Shell/AppServices.cs:176` (`private static bool IsWingetFake => WingetPath != WingetClient.DefaultPath;`). Usos en `:60` (cierre sin permiso), `:81` (winget sin permiso), `:137` (medidor sin permiso), `:163` (ruta del winget elevado), `:179` (`TestFolder`, la carpeta de datos de prueba), `:183` (carpeta de restos). `src/Timonel/Shell/ListFile.cs:20` y `:35` usan `TestFolder`.
Lecturas de `TIMONEL_*`: `AppServices.cs:102` (`TIMONEL_DATA`), `:115` y `:128` (`TIMONEL_REGISTRY`, dos veces), `:137` (`TIMONEL_TRAFFIC`), `:152` (`TIMONEL_RELEASES`), `:171` (`TIMONEL_WINGET`).

**Estado:** nuevo
**Problema:** (a) el nombre dice «winget falso», pero el valor decide si el cierre y la medición arrancan sin permiso, si se usa una carpeta de datos de prueba y si los restos buscan en carpetas de mentira. Quien lee `IsWingetFake` no sabe que también afecta a los cierres. (b) `TIMONEL_DATA` no está bajo `#if DEBUG` (`AppServices.cs:102-104`), a diferencia de los otros cinco: en una compilación de Release, esa variable cambia la carpeta de ajustes, historial y servicios. El comentario dice que es para los UI tests, pero el código no lo limita a ellos. Desde el punto de vista de este área es una inconsistencia; el riesgo se evalúa en el área 2 (ver «Para otras áreas»). (c) `TIMONEL_REGISTRY` se lee en dos sitios distintos del mismo archivo.
**Impacto:** cambiar una condición de prueba exige entender cinco efectos no relacionados; la costura `TIMONEL_DATA` tiene un alcance distinto del que documenta el código.
**Evidencia:** lectura del archivo y búsqueda de `IsWingetFake` y `TIMONEL_` en `src/` y `tests/`. En Release, `WingetPath` devuelve siempre `WingetClient.DefaultPath` (la lectura de `TIMONEL_WINGET` está bajo `#if DEBUG`, `:170`), así que `IsWingetFake` es falso en Release; esto se ha comprobado leyendo el código.
**Solución propuesta:** un objeto `TestMode` con un único punto de lectura de las variables, bajo `#if DEBUG`, y propiedades con nombre de intención (`PermissionFree`, `TestDataFolder`, `FakeRegistryKey`). Poner `TIMONEL_DATA` bajo el mismo `#if DEBUG` o justificar en un comentario por qué no.
**Criterio de aceptación:** las variables de prueba se leen en un solo sitio; `IsWingetFake` desaparece o se renombra por lo que decide; los UI tests siguen arrancando con las mismas variables.

### P-09-13 · Dos nombres chocan o engañan: `Texts.List` frente al control `List`, y `MinimumBytes` con dos valores
**Área:** Refactorización y limpieza · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `src/Timonel/Pages/ProcessesPage.xaml.cs:264`: `Texts.List(names)`, calificado a mano porque `List` es el `ListView` de la página (`x:Name="List"`, presente en 15 páginas y diálogos).
- `src/Timonel.Core/Cleanup/LargeFiles.cs:19` (`public const long MinimumBytes = 100 * 1024 * 1024;`) y `src/Timonel.Core/ViewModels/CleanupViewModel.cs:38` (`private const ulong MinimumBytes = 1024 * 1024;`).

**Estado:** nuevo
**Problema:** en `ProcessesPage`, la llamada `List(names)` sin calificar resolvería al campo, y por eso el autor tuvo que escribir `Texts.List`. El segundo caso son dos constantes con el mismo nombre y significados distintos (100 MB para buscar archivos grandes; 1 MB como mínimo para mostrar filas de limpieza). Quien lea `MinimumBytes` en un ViewModel no sabe a cuál se refiere.
**Impacto:** lectura engañosa; sin efecto en el comportamiento.
**Evidencia:** `git grep -n "Texts\.List(\|x:Name=\"List\""`, y lectura de las dos constantes.
**Solución propuesta:** renombrar `Texts.List` a `Texts.Join` (o `Enumerate`), y las constantes a `MinimumFileBytes` (LargeFiles) y `MinimumRowBytes` (Cleanup).
**Criterio de aceptación:** ninguna calificación manual de `Texts.List` queda; las dos constantes tienen nombres que dicen para qué son.

### P-09-14 · `ConnectionsViewModel` mezcla la lectura, la medición, la construcción de filas y los textos; los constructores de filas escriben el resumen
**Área:** Refactorización y limpieza · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Medio
**Ubicación:** `src/Timonel.Core/ViewModels/ConnectionsViewModel.cs:1-509` (509 líneas): lectura, `ReadAsync` y `Measure` (`:186-217`); máquina de estados de la medición, con sus textos de error, `StartMeasuringAsync`, `StopMeasuring`, `Leave` (`:120-177`); construcción de filas `WantConnections`, `WantPorts`, `WantSessions` (`:247-417`); reconciliación `Replace` y `Update` (`:422-463`); y textos `DescribeUsage` y `DescribeEmpty` (`:335-342`, `:497-508`).
Efectos laterales: `WantConnections` escribe `Summary` (`:325-329`), `WantPorts` también (`:387-389`), y `WantSessions` lo vacía (`:405`).

**Estado:** nuevo
**Problema:** construir la lista de filas («lo que debería estar») ya cambia el resumen de la cabecera. Quien llame a un `Want*` para probarlo también cambia `Summary`, y el orden de las llamadas importa. La medición tiene su propio estado (`_since`, `_ledger`, `IsMeasuring`, `IsStarting`, `MeterError`) que las filas consultan (`_ledger?.Of(...)`).
**Impacto:** cambiar cómo se cuenta el consumo exige tocar la misma clase que el texto de la cabecera y la reconciliación. Hoy el archivo cambia poco (2 cambios en los últimos seis meses) y sus pruebas (`ConnectionsTests`, 446 líneas) cubren el comportamiento; por eso no llega a Medio.
**Evidencia:** lectura de la clase completa. Los efectos laterales de `Want*` están en las líneas indicadas.
**Solución propuesta:** que `Want*` devuelvan `(filas, resumen)` en lugar de escribir `Summary`, y que la medición pase a una clase `MeasureSession` con su estado. No hace falta hacerlo ahora: si la medición cambia, es el momento.
**Criterio de aceptación:** los `Want*` no escriben propiedades del ViewModel; `ConnectionsTests` pasa sin cambios de expectativa.

### P-09-15 · `AppServices` mezcla la composición de la app, las costuras de prueba, la persistencia de protegidos y la búsqueda de restos
**Área:** Refactorización y limpieza · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Medio
**Ubicación:** `src/Timonel/Shell/AppServices.cs:1-263`, 263 líneas. Composición en el constructor (`:35-96`); costuras de prueba (`:98-183`); persistencia de protegidos, `SetProtectedAsync` y `SaveAsync` (`:246-262`); búsqueda de restos con una lectura de procesos dentro (`FindLeftovers`, `:254-255`); creación del estado de actualización (`CreateAppUpdate`, `:145-160`).
**Estado:** nuevo
**Problema:** la clase es la raíz de composición y, además, decide cómo se guardan los protegidos y cómo se buscan los restos. `FindLeftovers` llama a `new ProcessReader().Read()` dentro de la raíz, lo que mezcla la lectura de procesos (ver P-03-08) con el cableado. Es el cuarto archivo más cambiado de la línea base (17 cambios en 12 meses), y esos cambios son sobre todo cableado de cada fase; por eso no llega a Medio.
**Impacto:** cada función nueva toca la clase y arrastra sus costuras de prueba. Para probar la persistencia de protegidos hay que construir toda la composición.
**Evidencia:** lectura del archivo; la historia de cambios (`git log -- src/Timonel/Shell/AppServices.cs`) muestra una entrada por fase, la mayoría de cableado.
**Solución propuesta:** extraer `ProtectedStore` (guardado en fila y `SetProtectedAsync`) y `LeftoverSearch` (la función estática con su lectura de procesos como parámetro). La composición se queda como está.
**Criterio de aceptación:** `SetProtectedAsync` y `FindLeftovers` se pueden probar sin construir `AppServices`; `ProtectedProgram_CannotBeClosedUntilItIsReleased` sigue en verde.

### P-09-16 · La regla de qué protege el menú de Procesos (proyecto, script o imagen) vive en la página, y las pruebas no la alcanzan
**Área:** Refactorización y limpieza · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `src/Timonel/Pages/ProcessesPage.xaml.cs:255-291` (`BuildMenu`), con la regla en `:266-274`:
```
else if (row.Protection != Protection.Critical)
{
    if (!row.CanExpand && row.First.Dev?.Project is { } project)
        Add(T($"Proteger el proyecto {project}", ...), () => _ = SetProtectedAsync([project], true));
    if (!row.CanExpand && row.First.Dev?.Script is { } script) ...
    Add(T($"Proteger {row.ImageName}", ...), () => _ = SetProtectedAsync([row.ImageName], true));
}
```
**Estado:** nuevo
**Problema:** qué se ofrece proteger, y con qué nombre (proyecto, script o imagen), es una decisión de negocio escrita en la capa WinUI. `tests/Timonel.Tests` no referencia el proyecto de la app (solo `Core` y `Native`), así que no puede probarla. El UI test de protección solo cubre la imagen (`tests/Timonel.UiTests/ProcessesTests.cs:95`, «Proteger PING.EXE»); las opciones de proyecto y de script no tienen ninguna prueba.
**Impacto:** si se cambia la condición (por ejemplo, `CanExpand` en un programa con varios procesos de desarrollo), nada lo detecta. Es un riesgo de regresión en una función visible. No se llega a Medio porque no hay fallo observado.
**Evidencia:** `git grep -n "Proteger" -- tests` da solo la línea 95 de `ProcessesTests.cs`. El `.csproj` de `Timonel.Tests` referencia `Timonel.Core` y `Timonel.Native`.
**Solución propuesta:** mover `ProtectionOffers(row)` (qué ofrecer, con su nombre y su acción de datos) a `Timonel.Core`, como función pura que devuelva una lista de `(texto-clave, nombres)`. La página solo la pinta. Relacionado con P-08-03, que trata las decisiones de pérdida y no esta.
**Criterio de aceptación:** un test unitario en `Timonel.Tests` comprueba las opciones de un proceso de desarrollo con proyecto y script, y otro de un proceso sin ellos.

### P-09-17 · Utilidades de Windows repetidas: «mostrar en el Explorador» y «copiar al portapapeles»
**Área:** Refactorización y limpieza · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** Explorador con `/select`: `src/Timonel/Pages/Cleanup/LargeFilesPage.xaml.cs:75` (`Process.Start(new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"), $"/select,\"{row.File.Path}\""))`) y `src/Timonel/Pages/ProcessesPage.xaml.cs:306-307` (`OpenFolder`, con `explorer.exe` y `/select`). Las dos construyen el argumento con la misma comilla.
- Portapapeles: `src/Timonel/Pages/ProcessesPage.xaml.cs:299-304` (`Copy`) y `src/Timonel/Pages/ConnectionsPage.xaml.cs:181-184` (`DataPackage` y `Clipboard.SetContent` en línea).

**Estado:** nuevo
**Problema:** dos utilidades de sistema escritas dos veces. Hoy hacen lo mismo, pero la de Explorador en `LargeFilesPage` usa la ruta de `Windows` completa y en `ProcessesPage` el nombre suelto, y no está claro que sea intencionado (ambos resuelven `explorer.exe` del mismo sistema).
**Impacto:** divergencia silenciosa si cambia el manejo de rutas con espacios o comillas. Sin efecto hoy.
**Evidencia:** lectura de las cuatro líneas.
**Solución propuesta:** `ShellActions.RevealInExplorer(path)` y `ShellActions.CopyText(text)` en `src/Timonel/Shell/`.
**Criterio de aceptación:** una sola implementación de cada una; los UI tests de Limpieza y de Procesos que abren o copian siguen en verde.

### P-09-18 · Los scripts repiten sus funciones de salida y leen la versión de dos formas
**Área:** Refactorización y limpieza · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `release.ps1:68-71` (`Info`, `Ok`, `Warn`, `Die`); `verify.ps1:17-21` (`Step`, con su propio `[X]`); `installer/test.ps1:25-27` (`Check`, con su propio `[OK]`/`[X]`); `installer/build.ps1:24` (`Write-Host ("[OK] {0} ...`, en línea). Versión: `release.ps1:220-222` la reemplaza con una expresión regular sobre `Directory.Build.props`; `installer/common.ps1:5-9` la lee como XML y valida `^\d+\.\d+\.\d+$`, más laxa que `release.ps1:146` (`\d{1,5}`).
**Estado:** nuevo
**Problema:** cuatro scripts con su versión de los mismos tres mensajes (`[OK]`, `[X]`, `[!]`), y dos lectores de la versión que no validan igual.
**Impacto:** la salida de los scripts puede diferir entre sí; la versión se valida con dos criterios. Sin efecto en el release actual, porque `release.ps1` valida antes de tocar nada.
**Evidencia:** lectura de los cuatro archivos.
**Solución propuesta:** un `tools/common-output.ps1` con `Info/Ok/Warn/Die`, dot-sourced desde los cuatro; `Get-Version` de `common.ps1` como único lector de la versión, con el mismo patrón que `release.ps1`.
**Criterio de aceptación:** un único lector de la versión y un único juego de mensajes; `verify.ps1` y `release.ps1 -DryRun` dan la misma salida de formato.

## Propuestas

### P-09-P1 · Un helper para «1 X / N Xs» en lugar de escribirlo a mano en unos 20 sitios
**Tipo:** Propuesta · **Retorno:** Bajo · **Esfuerzo:** Bajo
**Ubicación:** `src/Timonel/Dialogs/HistoryDialog.xaml.cs:15`, `src/Timonel/Pages/ProcessesPage.xaml.cs:344`, `src/Timonel/Pages/Programs/CataloguePage.xaml.cs:83`, `src/Timonel/Pages/Programs/InstalledPage.xaml.cs:73,91`, `src/Timonel/Pages/Cleanup/LargeFilesPage.xaml.cs:81`, `src/Timonel.Core/ViewModels/LargeFilesViewModel.cs:165`, `src/Timonel.Core/ViewModels/ConnectionsViewModel.cs:327-328,388`, `src/Timonel.Core/ViewModels/InstalledViewModel.cs:155`, `src/Timonel.Core/ViewModels/CatalogueViewModel.cs:185`, `src/Timonel.Core/ViewModels/ProcessesViewModel.cs:253-255`, `src/Timonel.Core/ViewModels/ProgramWorker.cs:189`, `src/Timonel.Core/Processes/ProcessDetail.cs:36`, `src/Timonel.Core/Programs/UpdateWatch.cs:38`.
**Problema:** la misma decisión de singular o plural está escrita en unas veinte líneas, con las dos frases a mano. Hoy están bien (CONTEXT.md exige la concordancia y se cumple), así que es solo una forma de que no se olvide.
**Solución propuesta:** `Texts.Count(int n, string singularEs, string singularEn, string pluralEs, string pluralEn)` o una sobrecarga que genere «N programas» a partir de la raíz.

### P-09-P2 · Una base común para las páginas de Programas
**Tipo:** Propuesta · **Retorno:** Medio · **Esfuerzo:** Medio
**Ubicación:** `src/Timonel/Pages/Programs/CataloguePage.xaml.cs`, `InstalledPage.xaml.cs`, `UpdatesPage.xaml.cs` (ver P-09-05).
**Problema:** las tres páginas hacen lo mismo con distintos datos: suscribirse, elegir filas, confirmar, ejecutar por el `ProgramWorker` y mostrar el resultado. Es lo que P-09-05 describe.
**Solución propuesta:** una clase base `ProgramsTabPage<TRow, TVm>` con el flujo, y que cada página aporte solo su texto de confirmación y su acción.
**Por qué es Tier 4:** no corrige un defecto; reduce el coste de cambiar el flujo. Se decide cuando se toque el área de Programas.

## Hipótesis por verificar

- **H-1 · Por qué los `using` sin uso (P-09-01) no los detecta la compilación.** El `.editorconfig` del repositorio no fija ningún nivel para IDE0005 (`dotnet_diagnostic.IDE0005`), y `verify.ps1` usa `dotnet format style --verify-no-changes`, que sí lo aplicaría si la regla estuviera activa. Según mi lectura, IDE0005 solo se informa en la compilación cuando `GenerateDocumentationFile` está activo, pero **no lo he confirmado con la documentación** (no se consultó Context7 en esta pasada). Confirmarlo antes de añadir la regla. Qué lo confirmaría: la documentación de IDE0005 o una prueba con un `using` sin uso en una rama aparte (no se ejecutó nada del proyecto).
- **H-2 · Disponibilidad distinta de «administrador» entre `ElevatedWinget` y `TrafficMeter`.** `ElevatedWinget.AsAdministrator` calcula `IsAvailable` con `Elevation.IsLimitedAdministrator()` (`ElevatedWinget.cs:27`). Esa función devuelve `false` si el proceso ya es elevado (`Elevation.cs:13-14`, tipo de token `Full`). `TrafficMeter.AsAdministrator` acepta además `Environment.IsPrivilegedProcess` (`TrafficMeter.cs:25`). Si Timonel se abre ya como administrador, `SinglePermission` no ofrece el permiso único (`SinglePermission.cs:47`), mientras el medidor sí funciona. Puede ser deliberado (el diseño no pretende correr elevado), pero no hay ningún comentario que lo diga. Qué lo confirmaría: ejecución de Timonel con «Ejecutar como administrador» y comprobar Programas y Medir consumo. Confianza Media; no se sube a hallazgo sin esa prueba.
- **H-3 · Rama sin permiso de `Elevation.Run` y `Elevation.Open`.** Solo se usan en el modo de prueba (`WithoutPermission`, que depende de `IsWingetFake`). Con `asAdministrator: false`, `Run` sigue con `UseShellExecute = true` y `Open` no. Sin efecto fuera de los UI tests. Por eso no es hallazgo; se anota por si se unifican (P-09-09).
- **H-4 · El manejo de `OnBeat` con diálogo abierto (P-09-04).** `ProcessesPage` omite el refresco con `DialogGate.IsOpen`; `ConnectionsPage` no. Hoy no hay ningún diálogo que pueda abrirse desde Conexiones con la lista viva, así que no se produce el caso. Confirmar que Conexiones no puede quedar detrás de un diálogo abierto desde otra sección.

## Pendiente de verificar en ejecución

- **Filas quietas en Conexiones y Procesos** (P-09-03, P-09-04): con el teclado en la lista, con el ratón encima y con el menú contextual abierto, las filas no deben cambiar de sitio en ninguna de las dos páginas. Mirar que el comportamiento es el mismo.
- **«Hace N s» de la gráfica** (P-09-10): con el latido de 2 s, una muestra de hace dos periodos debe decir «Hace 4 s». Medir con el cronómetro el periodo real.
- **Timonel como administrador** (H-2): abrir Programas y Medir consumo con «Ejecutar como administrador» para ver qué ofrece el permiso único y si la medición arranca.

## Para escalar

1. **Reconciliación de filas con la selección de WinUI** (P-09-03). `ConnectionsViewModel.Replace` mueve filas con `Rows.Move` y `ProcessesViewModel.Fill` reutiliza huecos (`RowSlot`). La selección depende del orden de los eventos `RowsChanging`/`RowsChanged`, `SelectionChanged` y `Rows.Move` (`ConnectionsViewModel.cs:422-444`, `ProcessesViewModel.cs:260-268`, `ProcessesPage.xaml.cs:167-186`). Decidir si una abstracción común es segura exige razonar sobre ese orden de eventos en cada ruta. Lo debería revisar una pasada con más capacidad, con ejecución si es posible.
2. **Modelo de lanzamiento elevado** (P-09-09, H-2). El comportamiento depende de los tipos de token de UAC, y el canal de tubería es parte de la frontera de permisos. `Elevation.cs:22-60`, `TrafficMeter.cs:33-67`, `ElevatedWinget.cs:33-55`, `ElevatedCloser.cs:44-50`. Pasar al área 2 y al área 7.
3. **Costuras de prueba en `AppServices`** (P-09-12). Confirmé que `TIMONEL_WINGET`, `TIMONEL_TRAFFIC`, `TIMONEL_RELEASES` y `TIMONEL_REGISTRY` solo se leen bajo `#if DEBUG`, pero `TIMONEL_DATA` no. Una pasada con más capacidad debe decidir si esa lectura en Release es un riesgo (ver «Para otras áreas»).

## Puntos fuertes

- **Sin código muerto en producción.** Todos los candidatos tienen un uso fuera de su declaración (`ProcessRow.ParentKey`, `Winget.RefusesAdministrator`, `InstalledProgram.VersionToName`, `ZombieFinder.IdleCpu`, `AppRelease.ParseHash`, `ServiceMessages.Choices`, entre otros). Los pocos miembros sin lectura son campos de estructuras nativas (`Notifier.cs:226-236`, `ProcessReader.cs:213-243`, `SystemReader.cs:150-190`), que el marshalling necesita y no se deben borrar.
- **Ningún miembro de producción se usa solo desde pruebas.** `ServiceRules.HostsEssential` se usa desde Native y también desde `ElevatedCloseTests`.
- **Restos limpios.** No hay `TODO`, `FIXME` ni `HACK` en el alcance; el único texto es una cita intencionada (`StartupList.cs:184-185`). No hay `#pragma` ni `SuppressMessage`. La única supresión (`CsWinRT1032` en `Timonel.csproj:19`) tiene su motivo escrito encima.
- **Código de prueba fuera de Release.** `TestRecycleBin.cs` y `TestReleases.cs` están bajo `#if DEBUG`, y `WingetPath` no lee `TIMONEL_WINGET` fuera de Debug (`AppServices.cs:170`).
- **Reglas en un solo sitio, y cómo se usan.** `ProcessGuard` es «la única puerta» de cierre (`ProcessGuard.cs:16`), y `ServiceRules` se consulta desde la interfaz y desde el proceso elevado. Las comprobaciones de `ServiceRules` y de `ProcessGuard` no están copiadas.
- **Tuberías bien creadas.** Las dos crean la tubería con `CurrentUserOnly` y `FirstPipeInstance` (`ElevatedWinget.cs:38`, `TrafficMeter.cs:40`).
- **Configuración de estilo y analizadores.** El `.editorconfig` es explícito, `verify.ps1` lo hace cumplir, no hay `using` implícitos repetidos y no hay binarios versionados (`bin/`, `obj/` e `installer/Output/` están en `.gitignore`).
- **Comentarios que explican el porqué.** Los comentarios de `ConnectionsViewModel` y `ProcessesViewModel` explican por qué las filas no se mueven, y el de `AppServices.SaveAsync` explica la cola de guardados. Los de `release.ps1` dicen por qué se valida antes de publicar.

## Para otras áreas

- **Área 2 (seguridad):** `AppServices.cs:102-104` lee `TIMONEL_DATA` también en Release, y cambia la carpeta de `settings.json`, `history.json` y `services.json`. Comprobar que el proceso elevado nunca hereda ese valor ni lo usa para decidir algo (P-09-12).
- **Área 2 y área 7:** los dos validadores del nombre de tubería (`MeterCommand.cs:23`, `ProgramOrder.cs:72`) son la barrera contra la suplantación de la tubería; el generador de `ElevatedWinget.cs:35` no pasa por el de Core. Comprobar que el nombre no es predecible para otro usuario (P-09-09).
- **Área 7 (arquitectura):** la disponibilidad de «administrador» difiere entre `ElevatedWinget` y `TrafficMeter` (H-2).
- **Área 8 (QA):** la regla de protección del menú de Procesos no tiene prueba para proyecto ni script (P-09-16). Además, `verify.ps1:37` lista a mano los grupos de los UI tests, y cualquier clase nueva cae sin decisión en el grupo «resto».
- **Área 12 (DevOps):** `release.ps1:57` y `installer/installer.iss:16` escriben el repositorio a mano; un cambio de nombre rompe la actualización sin que nada falle (P-09-11).
- **Área 3 (rendimiento), ya registrado:** `FindLeftovers` lee los procesos dentro de la raíz de composición (`AppServices.cs:255`), lo que se suma a P-03-08. No se abre aquí.

## Qué se revisó y qué no

**Leído entero:**
- `src/Timonel/Pages/ProcessesPage.xaml.cs`, `ConnectionsPage.xaml.cs`, `Programs/UpdatesPage.xaml.cs`, `Programs/InstalledPage.xaml.cs`, `Programs/CataloguePage.xaml.cs`, `Cleanup/LargeFilesPage.xaml.cs`, `Cleanup/TemporaryPage.xaml.cs`.
- `src/Timonel.Core/ViewModels/ConnectionsViewModel.cs` (509 líneas) y `ProcessesViewModel.cs` (323).
- `src/Timonel/Shell/AppServices.cs` (263).
- `src/Timonel.Native/ElevatedWinget.cs`, `TrafficMeter.cs`, `ElevatedCloser.cs`, `Elevation.cs` (las líneas 1-100).
- `src/Timonel.Core/Processes/ProcessGuard.cs` (líneas 1-30), `Services/ServiceRules.cs` (1-40), `Text/Texts.cs` (1-80), `src/Timonel/Shell/Heartbeat.cs` (1-30).
- `release.ps1`, `verify.ps1`, `installer/common.ps1`, `installer/build.ps1`, `installer/test.ps1` (1-40), `tools/run-hidden.ps1` (1-25).
- `CONTEXT.md`, `Directory.Build.props`, `Directory.Packages.props`, `global.json`, `Timonel.slnx`, los cinco `.csproj`, `.editorconfig`, `.gitignore`.

**Por búsqueda (no se abrió entero):**
- El resto de `src/Timonel.Core` y `src/Timonel.Native` (declaraciones, usos, P/Invoke, `using`).
- `tests/` (solo búsquedas de nombres, de cadenas y de firmas; no se leyeron las pruebas).
- Los XAML: `x:Name`, `x:Key`, `StaticResource`, `ThemeResource`, `Click=`, `x:Bind`.
- `tools/measure.ps1`, `tools/new-icon.ps1`, el resto de `tools/run-hidden.ps1`, `installer/installer.iss` (solo la URL), `installer/test.ps1` (líneas 40-93).

**No abierto:** `bin/`, `obj/` e `installer/Output/`, excluidos por el encargo. Los archivos de `docs/` de otras áreas, salvo para no duplicar.

**Criterios de la búsqueda:**
- Código muerto: cada declaración de `src/` con sus usos en `src/`, `tests/` y XAML, quitando comentarios de una línea. Miembros con cero usos en producción: solo estructuras nativas y sobrescrituras del framework. Ningún miembro solo usado por pruebas.
- Duplicación: líneas de 60 caracteres o más repetidas en dos archivos o más (no se cuenta el parecido superficial); P/Invoke con el mismo nombre en dos archivos, con las firmas comparadas.
- `using`: se revisaron 16 namespaces concretos (`System.Diagnostics`, `System.ComponentModel`, `System.IO.Pipes`, `System.Net.Sockets`, `System.Security.Principal`, etc.). No se revisaron todos los `using` del repositorio; por eso no se afirma que no quede ninguno más.
- Restos: `TODO`, `FIXME`, `HACK`, `XXX`, `#pragma`, `SuppressMessage`, `NoWarn`, y código comentado (búsqueda heurística de líneas `//` con sintaxis de código).
- Carpetas de compilación versionadas: ninguna (`git ls-tree` sobre `bf33003`).

**No hecho:** compilar, ejecutar pruebas o analizadores, consultar la documentación de IDE0005 (H-1), revisar cada `using` del repositorio, revisar el contenido de las pruebas, y leer los archivos de `tools/` que no se citan.

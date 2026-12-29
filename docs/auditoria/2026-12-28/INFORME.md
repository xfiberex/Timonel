# Auditoría · Timonel · 2026-12-28

## 0. Alcance acordado

- **Commit auditado:** `bf3300397e91e318dcd3b081ce8db9e38ea80467` (rama `main`, árbol limpio), versión 0.3.0.
- **Alcance:** `repo`
- **Áreas incluidas:** 1 Código, 2 Seguridad, 3 Rendimiento, 5 Accesibilidad, 6 UI/UX, 7 Arquitectura, 8 QA, 9 Refactorización, 10 Redacción, 11 Documentación y 12 DevOps.
- **Áreas excluidas:** 4 SEO (no hay web), 14 IA (no integra modelos de lenguaje) y 13 Legal (opcional: no recoge datos y la licencia ya está decidida).
- **Zonas excluidas:** `bin/`, `obj/`, `installer/Output/` y el texto de la GPL.
- **Profundidad:** exhaustiva.
- **Verificación en ejecución:** 3, 5, 6 y 8. Con la app abierta se usó la compilación Debug con datos, registro y winget de mentira, en los dos temas, en español e inglés y en la ventana mínima; la memoria y los costes se midieron además en Release. Las demás áreas son solo estáticas, salvo comprobaciones sueltas que indica cada hallazgo.
- **Superficie:** 72 de 72 puntos de entrada revisados (`trabajo/superficie.md` y la matriz de `trabajo/hallazgos/02-seguridad.md`).
- **Muestreo:** no hubo en el código de producción. De las evidencias en pantalla, cada auditor miró una parte y lo dice en su archivo.
- **Modelos:** Sonnet 5.6 con esfuerzo `high` en 2 y 7; Sonnet 5.6 `medium` en 1, 3, 5, 6, 8 y 12; Haiku 5.5 `medium` en 9, 10 y 11. Haiku 5.5 `low` hizo la línea base y el inventario. La consolidación, las pruebas en pantalla y la severidad final son de la conversación principal (Opus 5.6). No hizo falta escalar ningún encargo; las dudas que escaló el área 9 las resolvió la conversación principal.
- **Muestreo de los Medio de Haiku:** 1 de 1 verificados, 0 descartados y 1 rebajado a Bajo (AUD-098). En 9 y 10 Haiku no propuso ningún Medio, así que no hubo qué muestrear. No se escaló ninguna área.
- **Supuestos:** app pública y gratuita para cualquier usuario de Windows 10 (19041) u 11. Se respetan las decisiones de `CONTEXT.md` y lo que `ROADMAP.md` deja fuera de alcance.

## 1. Resumen ejecutivo

**Veredicto de release:** con reservas

Timonel está en buen estado para llevar tres versiones. Compila sin advertencias, pasa 512 pruebas unitarias y 57 de interfaz, no tiene dependencias vulnerables ni secretos en el historial, y cumple casi todas las reglas que se ha puesto. No hay ningún hallazgo Crítico y hay un solo Alto.

La reserva es ese Alto: lo elevado es el mismo ejecutable de .NET, y .NET obedece variables que cualquier programa del usuario puede fijar. Todo lo que Timonel valida después de arrancar llega tarde. Dos líneas cierran dos de las vías, pero el hallazgo no se puede dar por resuelto hasta que lo elevado deje de depender del runtime de .NET.

El resto se reparte en tres grupos. **Pérdida de datos poco probable pero sin vuelta atrás:** un fallo de lectura que borra los ajustes, una carpeta temporal que no se comprueba y categorías que se vuelven a marcar solas. **Cosas que dejan de funcionar con el uso:** la memoria crece con cada visita, la lista de programas no se relee y winget puede dejar una página esperando para siempre. **Acceso:** los mensajes de estado no llegan al lector de pantalla y con la ventana estrecha hay botones que desaparecen.

Los 5 hallazgos más graves:

1. **AUD-001** · Un programa sin permisos puede ejecutar su código dentro del Timonel elevado.
2. **AUD-019** · Un fallo momentáneo al leer un archivo de datos acaba borrándolo.
3. **AUD-006** · «Deshacer cambios» puede cambiar un servicio distinto del que enseña.
4. **AUD-021** · «Archivos temporales» borra sin papelera lo que haya en la carpeta que diga `TEMP`.
5. **AUD-028** · Una actualización interrumpida deja sin app, y el instalador puede negarse a repararla.

## 2. Puntuación por área

| Área | Nota | Profundidad · modelo | Anterior | Δ | Verificación | Justificación |
|---|---|---|---|---|---|---|
| Código | 7,5 | exhaustiva · Sonnet medium | — | — | estática | 4 Medio y 5 Bajo, casi todos en leer la salida de winget |
| Seguridad | 7 | exhaustiva · Sonnet high | — | — | estática, con el Alto reproducido en parte | 1 Alto (tope de 7), 1 Medio y 7 Bajo |
| Rendimiento | 8,5 | exhaustiva · Sonnet medium | — | — | estática y ejecución | 2 Medio, la memoria que crece y la medición minimizada, y 5 Bajo |
| Accesibilidad | 7 | exhaustiva · Sonnet medium | — | — | estática y ejecución; sin Narrador | 5 Medio y 6 Bajo; ninguno impide completar una tarea |
| UI/UX | 6 | exhaustiva · Sonnet medium | — | — | estática y ejecución | 5 Medio y 15 Bajo, sobre todo en ventana estrecha y textos |
| Arquitectura | 7,5 | exhaustiva · Sonnet high | — | — | estática | 4 Medio de datos y esperas sin límite, y 7 Bajo |
| QA | 7 | exhaustiva · Sonnet medium | — | — | estática; suites ejecutadas | 5 Medio: reglas importantes sin prueba y falta de límites; 3 Bajo |
| Refactorización | 8 | exhaustiva · Haiku medium | — | — | estática | 18 Bajo de duplicación; sin código muerto |
| Redacción | 10 | exhaustiva · Haiku medium | — | — | estática | 2 Bajo; los dos idiomas dicen lo mismo |
| Documentación | 9 | exhaustiva · Haiku medium | — | — | estática | 9 Bajo; `CONTEXT.md` y el código casi siempre coinciden |
| DevOps | 8,5 | exhaustiva · Sonnet medium | — | — | estática | 2 Medio, en actualizar y en publicar, y 5 Bajo |

La nota resta por cada hallazgo abierto según la rúbrica; no mide la calidad percibida. En 9 y 6 pesan muchos detalles pequeños, no un problema de fondo.

## 3. Hallazgos

### Área 1 · Código

### AUD-002 · La lista de programas pierde el origen cuando nada tiene actualización, y no deja exportar
**Área:** Código · **Severidad:** Medio · **Confianza:** Alta · **Verificación:** estática, ejecución · **Esfuerzo:** Bajo  
**Ubicación:** `src/Timonel.Core/Programs/Winget.cs:144`; efecto en `src/Timonel.Core/Programs/ProgramList.cs:30` y `src/Timonel/Pages/Programs/InstalledPage.xaml.cs` (`UpdateButtons`, `ExportButton.IsEnabled`)  
**Estado:** nuevo  
**Problema:** `winget list` no escribe las columnas vacías. Si ninguno de los programas listados tiene versión disponible, la tabla es `Nombre, Id, Versión, Origen` (4 columnas) y el origen queda en `Cells[3]`, pero se lee así: `r.Cells.Length > 4 ? r.Cells[4] : ""`. Todos quedan con `Source = ""`.  
**Impacto:** en un equipo con todo al día (por ejemplo, tras «Actualizar todo»), `CanCarry` devuelve `false` para todos: `ToExport()` sale vacío y «Exportar» aparece desactivado sin explicación. Si hubiera algún programa pendiente en la lista, funciona; por eso es Medio y no Alto.  
**Evidencia:** con winget 1.30.320, la lista completa de este equipo da la cabecera `Nombre Id Versión Disponible Origen`; `winget list --id <programa sin actualización> --exact` da `Nombre Id Versión Origen`. La prueba `tests/Timonel.Tests/CatalogueTests.cs:62` (`..._AndAnEmptyAvailableColumn`) usa una cabecera que conserva «Disponible», así que no cubre el caso.  
**Solución propuesta:** no fijar la posición. El origen es la última columna cuando hay 4 o más y su valor es `winget` o `msstore` (con 4 columnas, distinguirlo así de «Disponible» cuando no hay origen):
`string source = r.Cells.Length > 3 && r.Cells[^1] is "winget" or "msstore" ? r.Cells[^1] : "";`  
**Criterio de aceptación:** una prueba con la tabla de 4 columnas devuelve `Source == "winget"` y `ToExport()` incluye el programa.

### AUD-003 · Los nombres con caracteres anchos (chino, japonés, coreano) desplazan el corte de las tablas de winget
**Área:** Código · **Severidad:** Medio · **Confianza:** Alta · **Verificación:** estática, ejecución · **Esfuerzo:** Medio  
**Ubicación:** `src/Timonel.Core/Programs/WingetTable.cs:53` (`Cut`); afectados `Winget.cs:131` (`ParseSearch`) y `Winget.cs:143-144` (`ParseInstalled`)  
**Estado:** nuevo  
**Problema:** winget rellena las columnas por ancho en pantalla (un carácter ancho ocupa 2), y `Cut` corta por índice de carácter. Cada carácter ancho adelanta un puesto todo lo que viene detrás. `ParseUpdates` tiene un segundo intento por dobles espacios (`Winget.cs:117`); `ParseSearch` y `ParseInstalled` no.  
**Impacto:** al buscar `微信`, las filas con nombre ancho dan celdas como `[企业微信        Tenc][ent.WeCom          5.0.]`: el Id lleva un espacio y `ParseSearch` descarta la fila sin avisar. Las que tienen caracteres anchos en la columna de coincidencia salen con el origen cortado: la de `Tencent.WeChat` queda con origen `nget`, se enseña así e instalarla llamaría a `--source nget`. En «Instalados», un programa con nombre ancho sale con Id y versión mezclados (se admiten espacios en el Id), así que desinstalarlo o exportarlo falla.  
**Evidencia:** `winget search --query 微信` real, cortado con las posiciones de la cabecera (0, 16, 39, 53, 69): las cinco filas de Tencent y Wondershare salen mal. No hay ninguna prueba con caracteres anchos en `tests/`.  
**Solución propuesta:** cortar por columnas de pantalla: recorrer la línea sumando 2 por cada carácter East Asian Wide/Fullwidth (y 0 por los combinantes) y usar esa posición, también para la cabecera.  
**Criterio de aceptación:** una prueba con esa salida real devuelve `Tencent.WeCom` con origen `winget` y `Tencent.WeChat` con origen `winget`.

### AUD-004 · Fuera de la carpeta del usuario, las piezas de un proyecto se pueden enviar a la papelera
**Área:** Código · **Severidad:** Medio · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `src/Timonel.Core/Cleanup/LargeFiles.cs:118`  
**Estado:** nuevo (visto por las áreas 2, 7 y 8, sin registrar)  
**Problema:** `if (!IsInside(path, userFolder)) return false;` va antes de mirar `node_modules` y las carpetas con punto. `CONTEXT.md` dice que los archivos grandes van a la papelera «y nunca los de Windows, de un programa o de un proyecto (`node_modules`, carpetas que empiezan por punto)».  
**Recorrido:** la búsqueda por defecto es la carpeta del usuario, donde la regla se cumple. Con «Elegir carpeta» (`LargeFilesPage.xaml.cs:54-57`) se puede buscar en `D:\`. Un `D:\código\web\node_modules\…\x.node` o un `D:\repo\.git\objects\pack\*.pack` de más de 100 MB sale sin nota (`LargeFilesViewModel.cs` `Note`), «Enviar a la papelera» se activa (`LargeFilesPage.xaml.cs:49`), el filtro de `RecycleAsync` lo deja pasar y la confirmación es la genérica, sin mencionar que es de un proyecto. La misma condición deja sin marca lo de otro perfil (`C:\Users\otro\AppData`) y los programas instalados en otra unidad, aunque estos no tienen una señal en la ruta tan clara.  
**Impacto:** un proyecto o un repositorio Git fuera del perfil puede quedar roto. Se recupera desde la papelera mientras no se vacíe (y Windows avisa si no cabe), y exige elegir la carpeta, seleccionar y confirmar; por eso Medio.  
**Evidencia:** lectura. La única prueba (`CleanupTests.cs`, `LargeFiles_AreFoundBySize_AndThoseOfProgramsAreMarked`) pone `node_modules` y `.venv` dentro de `usuario\`.  
**Solución propuesta:** aplicar `node_modules` y carpetas con punto a los tramos de cualquier ruta, y dejar solo `AppData` ligado a la carpeta del usuario:
`string[] folders = path.Split('\\')[..^1]; if (folders.Any(f => f.StartsWith('.') || f.Equals("node_modules", StringComparison.OrdinalIgnoreCase))) return true;`  
**Criterio de aceptación:** una prueba con `node_modules` y `.git` fuera de la carpeta del usuario los marca `IsFromProgram`.

### AUD-005 · «Actualizar todo» puede incluir los programas que winget pide nombrar uno a uno cuando son los únicos pendientes
**Área:** Código · **Severidad:** Medio · **Confianza:** Media · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `src/Timonel.Core/Programs/Winget.cs:200` (`IsPinned: table > 0`)  
**Estado:** nuevo  
**Problema:** se supone que la tabla de los que exigen nombrarlos es la segunda. Si no hay ninguna actualización normal, winget solo tiene esa tabla que escribir, que pasa a ser la 0: `IsPinned = false` e `IsForAll = true` (`Winget.cs:20`).  
**Impacto:** justo después de actualizar todo lo demás, «Actualizar todo» se activa y actualiza con `--id` (lo que winget sí obedece) un programa que el usuario ancló con `winget pin` o que su paquete pide elegir a mano. La pregunta previa da el número, no los nombres.  
**Evidencia:** lectura de `WingetTable.Parse` y `Create`. Lo que falta para confirmarlo es la salida real de `winget upgrade` con un solo programa de ese tipo y ninguno más (en este equipo no hay anclajes); basta `winget pin add` en una máquina de pruebas.  
**Solución propuesta:** decidir por lo que precede a la tabla y no por su número: la normal es lo primero que se escribe; la de «nombrar uno a uno» lleva delante una línea de texto.  
**Criterio de aceptación:** una prueba con esa salida (una sola tabla precedida del aviso) da `IsForAll == false`.

### AUD-030 · Al cerrar un programa, si el proceso más antiguo ya no estaba, se dice que «alguno sigue abierto»
**Área:** Código · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `src/Timonel.Core/Processes/ProcessKiller.cs:40-57` y `src/Timonel.Core/ViewModels/CloseMessages.cs:43`  
**Estado:** nuevo  
**Problema:** un `AlreadyGone` solo cuenta como cerrado si `closed > 0`. Los procesos van del más antiguo al más nuevo: si el primero terminó solo entre la lectura y el clic y los demás se cierran, queda `Closed = 2, Problem = AlreadyGone`.  
**Impacto:** sale «Se cerraron 2 procesos. Alguno sigue abierto. Ya se había cerrado.», que es falso, y el puerto del primero no se cuenta como libre.  
**Evidencia:** lectura. `ProcessesViewModelTests.cs:233` (`ClosingTheMainProcess_...`) solo pone `AlreadyGone` en el segundo (PID 11).  
**Solución propuesta:** contar los `AlreadyGone` al final, una vez sabido si se cerró alguno (o no guardarlos como `problem` si se cerró alguno).  
**Criterio de aceptación:** con `AlreadyGone` en el primero y `Closed` en el segundo, el informe es `(2, null)`.

### AUD-031 · Con Auto-Kill o Zombie Finder encendidos, algunas lecturas de CPU comparan intervalos de milisegundos
**Área:** Código · **Severidad:** Bajo · **Confianza:** Media · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `src/Timonel.Core/Processes/ProcessMonitor.cs:26`; `src/Timonel/Shell/DevelopmentWatch.cs:18` y `:40`; `src/Timonel.Core/Processes/ProcessUsage.cs:27`  
**Estado:** nuevo  
**Problema:** `RefreshAsync` solo une peticiones mientras hay una lectura en marcha. El latido de 2 s y el temporizador de 5 s son independientes: según su desfase, cada 10 s uno cae justo después del otro y se calcula el porcentaje sobre decenas de milisegundos. El tiempo de CPU de Windows avanza a saltos de unos 15,6 ms: en 30 ms y 16 procesadores, un salto son 3 puntos; con 4, 13.  
**Impacto:** con la página de Procesos abierta, la columna CPU y el resumen enseñan durante un latido cifras que bailan (procesos parados con varios puntos, ocupados con 0). En Zombie Finder, un solo salto en una ventana así pasa de `IdleCpu` (0,5 %) y reinicia la cuenta de inactividad de ese proceso (`ZombieFinder.cs:33-36`); poco probable en un proceso de verdad parado. No afecta a lo que cierra Auto-Kill.  
**Evidencia:** lectura. Depende de la fase entre temporizadores, que no se ha medido; se confirma anotando en depuración la diferencia entre `Timestamp` consecutivos.  
**Solución propuesta:** que `RefreshAsync` no lea de nuevo si la última lectura tiene menos de, por ejemplo, 400 ms (`RefreshAfterChangeAsync` sigue forzando), o calcular los porcentajes contra una lectura con antigüedad mínima.  
**Criterio de aceptación:** dos `RefreshAsync` seguidas con un reloj de prueba a 20 ms de distancia no producen una comparación de 20 ms.

### AUD-032 · Tres fallos distintos se cuentan como otra cosa
**Área:** Código · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `src/Timonel.Native/RecycleBin.cs:40`; `src/Timonel.Native/GitHubReleases.cs:75`; `src/Timonel.Core/Programs/Winget.cs:188` (3 casos)
1. `src/Timonel.Native/RecycleBin.cs:37-40` y `LargeFilesViewModel.cs:123-133`: se descarta el resultado de `SHFileOperationW`; si el usuario contesta «No» al aviso de Windows de borrado permanente (el archivo no cabe en la papelera), se dice «está en uso o hace falta ser administrador».
2. `src/Timonel.Native/GitHubReleases.cs:75` y `AppUpdateViewModel.cs:95`: cualquier `Win32Exception` al abrir el instalador (bloqueado por antivirus o directiva, archivo dañado) se cuenta como «No diste permiso», sin mirar `NativeErrorCode == 1223`.
3. `src/Timonel.Core/Programs/Winget.cs:188` y `:218`: con un código de winget no conocido, `\b1223\b` en cualquier parte de la salida (por ejemplo una versión `17.1223.5` o un tramo de una dirección) da «Se canceló en el instalador o en la pregunta de permisos».  
**Estado:** nuevo  
**Problema:** el mensaje no corresponde al fallo.  
**Impacto:** el usuario busca el problema donde no está.  
**Evidencia:** lectura.  
**Solución propuesta:** devolver desde `Send` si se abortó (`AnyAborted`); distinguir 1223 en `Launch`; exigir en la expresión que `1223` no vaya pegado a puntos, barras ni guiones.  
**Criterio de aceptación:** cada caso tiene su mensaje o uno neutro; una prueba con `1.1223.0` en la salida no dice que se canceló.

### AUD-033 · Tras enviar archivos grandes a la papelera, el resumen sigue contando los que ya no están
**Área:** Código · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `src/Timonel.Core/ViewModels/LargeFilesViewModel.cs:113`  
**Estado:** nuevo  
**Problema:** `RecycleAsync` quita las filas pero no vuelve a calcular `Summary` ni `EmptyText` (solo lo hace `Count`, al buscar).  
**Impacto:** la cabecera sigue diciendo «3 archivos en …: 600 MB» con 2 en la lista; si se quitan todos, queda la lista vacía sin texto y con el resumen antiguo.  
**Evidencia:** lectura; `LargeFiles_GoToTheBin_...` no comprueba el resumen después.  
**Solución propuesta:** guardar la carpeta buscada y llamar a `Count` al terminar de quitar filas (con `Summary = ""` cuando no quede ninguna).  
**Criterio de aceptación:** una prueba comprueba el resumen después de `RecycleAsync`.

### AUD-034 · `TrackPopupMenu` está declarada con un retorno de 64 bits y devuelve un `BOOL`
**Área:** Código · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `src/Timonel/Shell/Notifier.cs:209` (uso en `:139-142`)  
**Estado:** nuevo  
**Problema:** `private static partial nuint TrackPopupMenu(...)`. La función devuelve `BOOL` (32 bits), que con `TPM_RETURNCMD` es el identificador elegido. La mitad alta del registro no está definida por la convención.  
**Impacto:** hoy, previsiblemente ninguno (x64 y ARM64 suelen dejar a cero la mitad alta al escribir 32 bits). Si llegara con basura, «Abrir Timonel» y «Salir» de la bandeja no harían nada.  
**Evidencia:** firma de Win32 frente a la declaración. Sin fallo observado.  
**Solución propuesta:** `private static partial int TrackPopupMenu(...)` y comparar con `(int)OpenItem` y `(int)ExitItem`.  
**Criterio de aceptación:** la declaración coincide con la firma y `TrayTests` sigue en verde.

### AUD-112 · Guardar salidas reales de winget como casos de prueba
**Área:** Código · **Tipo:** Propuesta · **Retorno:** Alto · **Esfuerzo:** Bajo  
**Ubicación:** `tests/Timonel.Tests`  
**Problema:** las tablas de prueba se escriben a mano y suponen columnas que winget omite (AUD-002) o anchos de un puesto por carácter (AUD-003).  
**Impacto:** capturas reales redirigidas (sin columna «Disponible», con nombres anchos, con solo la tabla de anclados) detectarían cambios de formato al actualizar winget.

### Área 2 · Seguridad

### AUD-001 · Un programa sin permisos puede ejecutar su código dentro del Timonel elevado con variables de entorno de .NET
**Área:** Seguridad · **Severidad:** Alto · **Confianza:** Alta · **Verificación:** estática, ejecución · **Esfuerzo:** Alto  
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

**Verificación independiente:** confirmado, Alto. El verificador buscó mitigaciones en el manifiesto, `Program.cs`, el instalador y el propio host de .NET, y no las hay. Pesó a favor de bajarlo que UAC no es una frontera de seguridad para Microsoft y que el ejecutable no está firmado; pesó más que el resultado es ejecución como administrador, con una aprobación que la persona da a propósito, y que `CONTEXT.md` trata a los programas sin permisos como adversarios.

### AUD-006 · «Deshacer cambios» puede cambiar como administrador un servicio distinto del que enseña
**Área:** Seguridad · **Severidad:** Medio · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `src/Timonel.Core/Services/ServiceManager.cs:85` (`_changes = file.Load();`); `src/Timonel/Dialogs/ServiceChangesDialog.xaml.cs:13` (`public string Title => Change.DisplayName;`); `src/Timonel/Pages/ServicesPage.xaml.cs:156` (`SetStartModeAsync(change.Name, change.DisplayName, change.Original)`).  
**Estado:** nuevo  
**Problema:** `services.json` está en `%LocalAppData%\Timonel`. El diálogo enseña el `DisplayName` que trae el archivo y ejecuta sobre su `Name`; nada comprueba que sean del mismo servicio, ni que `Current` sea el arranque real. El nombre interno no se ve en ningún sitio del diálogo, y deshacer no pasa por la confirmación de `ConfirmAsync` (`ServicesPage.xaml.cs:136`), ni siquiera cuando el resultado es «Deshabilitado».  
**Impacto:** un programa sin permisos añade una entrada `{ Name: <servicio que le interesa, p. ej. wuauserv>, DisplayName: "SQL Server", Original: Disabled, Current: Manual }`. La persona pulsa «Deshacer» creyendo que restaura SQL Server, aprueba el aviso y deshabilita las actualizaciones de Windows o cualquier otro servicio que `ServiceRules` no proteja. Como `original == mode`, `Remember` (`ServiceManager.cs:129-132`) borra la entrada y no queda rastro en Timonel. El proceso elevado valida bien el encargo; lo engañado es quien lo aprueba.
CVSS:4.0/AV:L/AC:L/AT:P/PR:L/UI:A/VC:N/VI:L/VA:H/SC:N/SI:N/SA:N  
**Evidencia:** recorrido `JsonFile.Load` → `ServiceChangesDialog` → `ServiceManager.SetStartMode` → `ServiceCommand.Create` (solo rechaza intocables). No hay otra comprobación.  
**Solución propuesta:** al abrir el diálogo, tomar el nombre visible del propio Windows (`IServiceReader.ReadAll`) a partir de `Name`, enseñar también el nombre interno, descartar las entradas cuyo servicio no exista o cuyo arranque actual no sea `Current`, y confirmar con el nombre real antes de elevar.  
**Criterio de aceptación:** prueba de ViewModel con un `services.json` cuyo `DisplayName` no corresponde a `Name`: la fila enseña el nombre real del servicio, o no aparece.

### AUD-035 · El proceso elevado acepta un servicio intocable por sesión si el sufijo va en mayúsculas
**Área:** Seguridad · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `src/Timonel.Core/Services/ServiceRules.cs:27` y `:40` (`[GeneratedRegex(@"_[0-9a-f]{4,8}\z")]`, sin `IgnoreCase`).  
**Estado:** nuevo  
**Problema:** `IsEssential` quita el sufijo de sesión con una expresión que solo admite hexadecimal en minúsculas, y después busca en un conjunto que ignora mayúsculas. `webthreatdefusersvc_1a2b3` se reconoce; `webthreatdefusersvc_1A2B3` no, y el gestor de servicios, que no distingue mayúsculas, abre el mismo servicio. `IsPerSession` falla igual.  
**Impacto:** con `--service Stop` o `--service SetStartMode … Disabled` aprobado, se puede detener o deshabilitar la instancia de usuario de la protección contra amenazas web, la única de la lista que es por sesión. Alcance pequeño: exige sufijo con alguna letra, un lanzamiento a mano del modo elevado y la aprobación; la interfaz nunca genera esa forma. Incumple la regla «se niega con los servicios de `ServiceRules`».
CVSS:4.0/AV:L/AC:L/AT:N/PR:L/UI:A/VC:N/VI:L/VA:L/SC:N/SI:N/SA:N  
**Evidencia:** lectura de la expresión y de `ServiceCommand.Create` (`ServiceCommand.cs:57-60`). No se ha ejecutado.  
**Solución propuesta:** `[GeneratedRegex(@"_[0-9a-f]{4,8}\z", RegexOptions.IgnoreCase)]` y un caso de prueba.  
**Criterio de aceptación:** `ServiceCommand.Parse(["--service","Stop","webthreatdefusersvc_1A2B3"])` devuelve `NotAllowed`.

### AUD-036 · La comprobación del instalador descargado se puede esquivar cambiando una unión de la carpeta de datos
**Área:** Seguridad · **Severidad:** Bajo · **Confianza:** Media · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `src/Timonel.Core/Updating/AppUpdater.cs:56-67`.  
**Estado:** nuevo  
**Problema:** el archivo se abre y se comprueba por su descriptor, pero se lanza por su ruta de texto (`new VerifiedSetup(target, lease)`). El descriptor impide cambiar el archivo, no una unión que esté más arriba en la ruta: si `%LocalAppData%\Timonel` (o `update`) es una unión, se puede redirigir a otra carpeta después de abrir el archivo, y `Process.Start` resuelve la ruta nueva. No hace falta ganar una carrera estrecha: el hash se lee del descriptor antiguo y sigue coincidiendo.  
**Impacto:** otro programa del usuario consigue que, al pulsar «Actualizar», el aviso de permisos que la persona espera sea de su ejecutable, con el mismo nombre. Incumple la regla «el archivo se queda cogido desde antes de comprobarlo hasta que está en marcha». Se deja en Bajo porque un programa con ese mismo nivel puede alterar el proceso de Timonel sin elevar por otros medios.
CVSS:4.0/AV:L/AC:L/AT:P/PR:L/UI:A/VC:H/VI:H/VA:H/SC:N/SI:N/SA:N  
**Evidencia:** lectura de `AppUpdater.cs` y `GitHubReleases.cs:68-78`. Depende del comportamiento de NTFS con uniones, sin reproducir.  
**Solución propuesta:** pedir a Windows la ruta final del descriptor ya abierto (`GetFinalPathNameByHandleW`) y lanzar esa, que no contiene uniones y cuyas carpetas no se pueden renombrar mientras el archivo siga cogido.  
**Criterio de aceptación:** prueba que crea la carpeta de datos como unión, la redirige después de `DownloadAsync` y comprueba que `VerifiedSetup.Path` sigue apuntando al archivo verificado.

### AUD-037 · El nombre de un programa de una lista importada puede falsear la pregunta de instalación
**Área:** Seguridad · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `src/Timonel.Core/Programs/ProgramList.cs:82-83` (`name.Trim()`); `src/Timonel/Pages/Programs/CataloguePage.xaml.cs:78-82`.  
**Estado:** nuevo  
**Problema:** el nombre sale tal cual del archivo, con saltos de línea y caracteres de formato dentro, y la confirmación lo concatena como texto: `$"    {r.Name}, de {r.SourceText} ({r.Program.Id})"`. Un nombre como `7-Zip, de winget (7zip.7zip)` seguido de muchos saltos de línea empuja el identificador real fuera de la vista. Las filas importadas llegan ya marcadas (`:70`).  
**Impacto:** una lista preparada hace instalar un paquete del catálogo distinto del que se lee, con permiso de administrador si está el permiso único. Lo acota que el identificador sí se ve en la fila de la lista y que solo valen paquetes de los dos catálogos. `CONTEXT.md` dice que una lista importada no es de fiar.  
**Evidencia:** `ProgramList.Read` solo valida origen e identificador; `Trim` no toca el interior.  
**Solución propuesta:** en `ProgramList.Read`, quitar del nombre los caracteres de control, de formato y separadores de línea y de párrafo, y limitar su longitud (p. ej. 120). En la confirmación, poner el identificador delante.  
**Criterio de aceptación:** prueba en la que un nombre con `\n`, U+2028 y U+202E sale en una sola línea y sin ellos.

### AUD-038 · La búsqueda de restos puede ofrecer carpetas que usa otro programa, compartidas o tras una unión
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

### AUD-039 · El Explorador se abre sin ruta completa desde Procesos
**Área:** Seguridad · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `src/Timonel/Pages/ProcessesPage.xaml.cs:307` (`new ProcessStartInfo("explorer.exe", …) { UseShellExecute = false }`).  
**Estado:** nuevo  
**Problema:** con ese modo, Windows busca `explorer.exe` en la carpeta de la app y en la carpeta de trabajo antes que en la de Windows. `LargeFilesPage.xaml.cs:75` ya usa la ruta completa.  
**Impacto:** si Timonel se abre con la carpeta de trabajo en una carpeta donde otro dejó un `explorer.exe`, se ejecutaría ese, con los permisos de Timonel. No cruza privilegios salvo que la persona lo hubiera abierto como administrador. CWE-427.  
**Evidencia:** comparación de los dos usos.  
**Solución propuesta:** `Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe")`, en un solo sitio para los dos.  
**Criterio de aceptación:** no queda ningún `Process.Start` de un ejecutable de Windows sin ruta completa.

### AUD-040 · La lectura de la carpeta de trabajo ajena puede escribir un byte más allá del búfer
**Área:** Seguridad · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `src/Timonel.Native/LaunchReader.cs:79-82`.  
**Estado:** nuevo  
**Problema:** `char[] text = new char[folder.Length / 2];` y después `ReadProcessMemory(..., target, folder.Length, ...)`. `folder.Length` viene de la memoria del otro proceso; si es impar, el búfer mide un byte menos de lo que se pide leer.  
**Impacto:** un proceso llamado como uno de desarrollo (`node.exe`, …) puede provocar una escritura de un byte fuera del array en Timonel. Con la disposición actual de objetos de .NET cae en relleno y no tiene efecto observable; se corrige porque el dato lo controla otro.  
**Evidencia:** aritmética de las dos líneas. Es lo único que salió de contrastar las declaraciones nativas con `dotnet-pinvoke` que toca la memoria.  
**Solución propuesta:** leer `(nuint)(text.Length * sizeof(char))` bytes.  
**Criterio de aceptación:** el tamaño pedido a `ReadProcessMemory` se calcula a partir del búfer.

### AUD-041 · La compilación que se publica no usa archivo de bloqueo ni orígenes NuGet fijados
**Área:** Seguridad · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `Directory.Packages.props`; `installer/common.ps1:14`. No hay `packages.lock.json` ni `nuget.config` en el repositorio.  
**Estado:** nuevo  
**Problema:** las versiones directas están fijadas, pero no se comprueba el contenido ni queda fijado el árbol transitivo, y los orígenes son los de la máquina de quien publica (la línea base muestra uno local además de nuget.org). El instalador publicado se compila así.  
**Impacto:** A03:2025. Un origen adicional o una caché alterada podrían meter otro paquete en el binario que se distribuye sin que nada lo avise. No hay indicio de que haya ocurrido.  
**Evidencia:** `git ls-files`; salida de `dotnet list package` en la línea base.  
**Solución propuesta:** `RestorePackagesWithLockFile` en `Directory.Build.props`, restaurar en modo bloqueado en `verify.ps1` o `release.ps1`, y un `nuget.config` con `<clear/>` y solo nuget.org.  
**Criterio de aceptación:** un cambio en el árbol de paquetes sin actualizar el archivo de bloqueo hace fallar la verificación.

### AUD-115 · Publicar un SBOM y avisar si el .NET que descarga el instalador se queda atrás
**Área:** Seguridad · **Tipo:** Propuesta · **Retorno:** Medio · **Esfuerzo:** Bajo  
**Ubicación:** `release.ps1:204-245`; `installer/installer.iss:21-23`.  
**Problema:** la app se distribuye sin inventario de componentes (CycloneDX o SPDX), y la versión de .NET está escrita a mano (`11.0.1`): una instalación nueva recibiría una sin los parches posteriores. Que `release.ps1` genere el SBOM y compare la versión fijada con la última publicada.

### AUD-125 · Comprobar quién está al otro lado de las tuberías
**Área:** Seguridad · **Tipo:** Propuesta · **Retorno:** Bajo · **Esfuerzo:** Bajo  
**Ubicación:** `src/Timonel.Native/ElevatedWinget.cs:44-49`, `TrafficMeter.cs:75-80`, `MeterWorker.cs:40-43`, `WingetWorker.cs:45-48`.  
**Problema:** ningún extremo compara el PID del otro (`GetNamedPipeClientProcessId` / `GetNamedPipeServerProcessId`). Los nombres de tubería se pueden listar, así que otro programa del usuario puede conectarse antes que el elevado y contar resultados falsos; y si Timonel muriera con el aviso de permisos abierto, podría crear la tubería y recibir las medidas de red.  
**Impacto:** defensa en profundidad. Hoy no es un defecto con consecuencia clara frente a alguien que ya corre como el usuario.

### AUD-126 · Cargar las DLL nativas solo desde System32
**Área:** Seguridad · **Tipo:** Propuesta · **Retorno:** Bajo · **Esfuerzo:** Bajo  
**Ubicación:** `src/Timonel.Native` y `src/Timonel` (sin `DefaultDllImportSearchPaths`).  
**Problema:** `[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.System32)]` evita que una `wtsapi32.dll` o `iphlpapi.dll` puesta junto al ejecutable se cargue en una copia compilada o portátil. En la instalada no es explotable: la carpeta solo la escribe un administrador.

### Área 3 · Rendimiento

### AUD-007 · Midiendo la red con la ventana minimizada, lo medido se acumula sin recogerse hasta volver
**Área:** Rendimiento · **Severidad:** Medio · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Medio  
**Ubicación:** `src/Timonel/MainWindow.xaml.cs:123-124` (minimizar solo para el latido); `src/Timonel.Core/ViewModels/ConnectionsViewModel.cs:212` (el único `meter.Take()`), `:466` (`ProgramOf`); `src/Timonel.Native/MeterWorker.cs:87-90` (`TrafficTally.Add`).  
**Estado:** nuevo  
**Problema:** al minimizar sin salir de Conexiones la medición sigue, por decisión (`CONTEXT.md`: «el total es desde que se empezó»). Pero quien vacía el acumulador es `Measure()`, que solo se llama desde el latido, y el latido está parado:

```csharp
// MeterWorker.cs:89-90: una entrada por protocolo, PID, sentido, origen y destino
var key = (sample.Protocol, sample.ProcessId, sample.IsSent, sample.Source, sample.Destination);
lock (_lock) _bytes[key] = _bytes.GetValueOrDefault(key) + sample.Bytes;
```

Cada conexión nueva añade una entrada que no sale hasta que la ventana vuelve. La purga de 60 s del `TrafficLedger` no actúa, porque todavía no le ha llegado nada.  
**Impacto:** (1) la memoria crece sin tope mientras dure minimizada; con navegación o un cliente P2P durante horas son decenas o cientos de miles de entradas (estimado: decenas de MB). (2) Al restaurar, todo pasa de golpe por `ledger.Add` en el hilo de la interfaz. (3) `ProgramOf` usa los procesos de la lectura actual: el consumo de los programas que ya terminaron mientras tanto queda como «PID 1234», y un PID reutilizado se atribuye a otro programa. El total, que es lo que la decisión quiere conservar, se conserva; el reparto no.  
**Evidencia:** recorrido `XamlRoot.Changed` → `Heartbeat.Stop` → nadie llama a `ConnectionsViewModel.RefreshAsync`; búsqueda de `Take()` en `src/`. Intento de refutarlo: esconder en la bandeja sí para la medición (`MainWindow.xaml.cs:158`), así que solo ocurre al minimizar.  
**Solución propuesta:** mientras `IsMeasuring` y el latido esté parado, recoger a ritmo lento (por ejemplo cada 10-30 s): leer procesos y conexiones y llamar a `ledger.Add`, sin pintar filas. Encaja en la excepción ya escrita para medir.  
**Criterio de aceptación:** prueba con un medidor falso: tras muchas muestras sin latidos, lo pendiente en el acumulador está acotado y un proceso que terminó conserva su nombre.

### AUD-008 · La memoria crece con cada visita a una sección y no se recupera
**Área:** Rendimiento · **Severidad:** Medio · **Confianza:** Confirmado · **Verificación:** ejecución · **Esfuerzo:** Medio  
**Ubicación:** `src/Timonel/MainWindow.xaml.cs:238` (`ContentFrame.Navigate(_pages[section.Id], section, …)`, una página nueva en cada visita); `src/Timonel/Shell/MemoryKeeper.cs:39-49` (la recogida que debería soltarlas). Evidencia: `evidencias/memoria/`  
**Estado:** nuevo (confirma H-2)  
**Problema:** alternando Inicio y una sola sección, la memoria privada sube cerca de 1 MB por visita y no se estabiliza, aunque `MemoryKeeper` recoge después de cada cambio de sección.  
**Impacto:** Timonel está pensado para quedarse días abierto en la bandeja y presume de ligero. Tras 80 visitas ocupa minimizado 163 MB (Procesos) o 154 MB (Ajustes) de conjunto de trabajo privado, frente a los 93,9 MB que mide `measure.ps1` tras una visita a cada sección. En un equipo de 7 GB se nota; no llega a impedir el uso.  
**Evidencia:** laboratorio, Ryzen 7 5800XT, 32 GB, 2026-12-28, datos aislados con `TIMONEL_DATA`. MB privados en 5 lecturas a intervalos iguales, cada una tras 5 s de reposo:
- Release, 80 visitas: Procesos 123,8 / 183,6 / 193,6 / 205,6 / 227,2; Ajustes 124,4 / 167,9 / 195 / 215 / 220,3. Tras 20 s en reposo, 222,2 y 219,8; minimizada 15 s, 214,9 y 211,4.
- Debug, 160 visitas: Procesos 124,8 / 201,4 / 231,6 / 248,9 / 286,7; Ajustes 124,6 / 188,7 / 231,3 / 267,2 / 300,7.
- Debug, 40 visitas, las demás secciones: crecen menos (de 25 a 40 MB) y casi todas se aplanan.  
**Causa:** sin determinar. Candidatas: los `x:Bind` en `OneWay` contra objetos de `AppServices` que no mueren (ninguna página llama a `Bindings.StopTracking()`) o memoria nativa de WinUI que no se suelta al tirar la página.  
**Solución propuesta:** primero, dos volcados con `dotnet-gcdump` antes y después de 50 visitas, contando instancias de las páginas y de sus `*_Bindings`. Si quedan, llamar a `Bindings.StopTracking()` en `Unloaded` (y a `Bindings.Update()` en `Loaded`). Si no quedan, la memoria es de WinUI: guardar las páginas y reutilizarlas (`NavigationCacheMode`), midiendo antes lo que cuesta tenerlas todas.  
**Criterio de aceptación:** con `trabajo/recorrido.ps1 -Section settings -Loops 160`, las dos últimas lecturas se diferencian en menos de 5 MB.

### AUD-042 · Los mensajes del medidor de red se interpretan en el hilo de la interfaz
**Área:** Rendimiento · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `src/Timonel.Native/TrafficMeter.cs:59` (`_ = ListenAsync(pipe, reader);`) y `:92-97`.  
**Estado:** nuevo  
**Problema:** `StartAsync` se llama desde la interfaz y no hay `ConfigureAwait(false)`, así que el bucle entero continúa en ese hilo: cada segundo, `JsonSerializer.Deserialize<MeterMessage>(line)` y dos `IPEndPoint.TryParse` por flujo, también con la ventana minimizada. Contradice «Nada bloqueante en el hilo de la interfaz».  
**Impacto:** con poco tráfico es despreciable; con cientos de flujos por segundo, microcortes en la lista (estimado).  
**Evidencia:** `ConnectionsViewModel.StartMeasuringAsync` → `await meter.StartAsync()` → `await Task.WhenAny(first, exited)` → `ListenAsync`, todo sobre el contexto de la interfaz. `TrafficTally` ya está preparado para varios hilos.  
**Solución propuesta:** `_ = Task.Run(() => ListenAsync(pipe, reader));`.  
**Criterio de aceptación:** un punto de parada o una traza muestra `_tally.Add` fuera del hilo de la interfaz.

### AUD-043 · Cada gráfica se redibuja entera una vez por cada propiedad que cambia
**Área:** Rendimiento · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `src/Timonel/Controls/LineChart.xaml.cs:70` y `:94-96`; `src/Timonel.Core/ViewModels/PerformanceViewModel.cs:137-141`; `src/Timonel/Pages/PerformancePage.xaml:140-149`.  
**Estado:** nuevo  
**Problema:** `OnChanged` llama a `Draw()` de inmediato. La gráfica de red enlaza `Values`, `SecondaryValues` y `Maximum`, así que por latido se dibuja dos veces (tres si cambia el tope), y la primera con una serie nueva y otra vieja. Cada `Draw` crea tres `PathGeometry` nuevas y añade los puntos uno a uno, con una llamada a WinUI por punto.  
**Impacto:** trabajo de interfaz duplicado cada 2 s con Rendimiento abierta. Sin efecto medible esperado: la sección ya está en 0,4 % de CPU (`ROADMAP.md`, 2026-12-28).  
**Evidencia:** las series son arreglos nuevos en cada `Update`, así que cada asignación dispara el cambio.  
**Solución propuesta:** marcar «pendiente» y dibujar una vez con `DispatcherQueue.TryEnqueue`.  
**Criterio de aceptación:** un contador en `Draw` da una llamada por gráfica y latido.

### AUD-044 · Filtrar Instalados o Servicios reconstruye la lista entera en cada tecla
**Área:** Rendimiento · **Severidad:** Bajo · **Confianza:** Media · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `src/Timonel.Core/ViewModels/InstalledViewModel.cs:113` y `:145-150`; `src/Timonel.Core/ViewModels/ServicesViewModel.cs:151` y `:239-247`.  
**Estado:** nuevo  
**Problema:** `Rows.Clear()` seguido de un `Add` por fila, cada uno con su aviso a la `ListView`. En Servicios se crean además objetos `ServiceRow` nuevos (unas 300 en «Todos»).  
**Impacto:** posible retraso al escribir en la búsqueda en un equipo modesto. Falta medir; la virtualización limita los contenedores creados.  
**Evidencia:** lectura. `ConnectionsViewModel.Replace` ya resuelve lo mismo tocando solo la diferencia.  
**Solución propuesta:** reutilizar las filas y quitar o insertar solo las que cambian; o esperar 150 ms sin teclas.  
**Criterio de aceptación:** escribir en la búsqueda no crea filas nuevas para servicios que ya estaban.

### AUD-045 · Limpieza recorre dos veces las carpetas con antigüedad mínima, guarda la lista entera y no se puede cancelar
**Área:** Rendimiento · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Medio  
**Ubicación:** `src/Timonel.Core/Cleanup/Cleaner.cs:36`, `:46`, `:92` y `:98-113`; `src/Timonel.Core/ViewModels/CleanupViewModel.cs` (`AnalyzeAsync`, `CleanAsync`); `src/Timonel/Pages/Cleanup/TemporaryPage.xaml:81-84`.  
**Estado:** nuevo  
**Problema:** `IsAbandoned` hace `FilesOf(unit).All(IsOld)` y `FilesOf` materializa toda la carpeta antes de mirar el primero, así que `All` no corta. Después `Measure` o `Clean` la vuelven a recorrer. El análisis y el borrado no reciben `CancellationToken` y la página solo enseña una barra sin fin.  
**Impacto:** en «Archivos temporales» con muchos archivos, o cachés de npm y Yarn grandes, el doble de entradas leídas y una lista de `FileInfo` en memoria; si tarda, no hay forma de pararlo. Ocurre solo al analizar o limpiar.  
**Evidencia:** lectura.  
**Solución propuesta:** enumerar de forma perezosa (`EnumerateFiles` sin lista) y que `IsAbandoned` devuelva de una vez el tamaño y el recuento; añadir cancelación como en Archivos grandes.  
**Criterio de aceptación:** una carpeta antigua se enumera una vez al analizar; una carpeta con un archivo reciente al principio se descarta sin recorrerla entera; hay botón Cancelar.

### AUD-046 · `measure.ps1` no mide lo que pasa con la app días abierta, y depende de los ajustes de quien mide
**Área:** Rendimiento · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Medio  
**Ubicación:** `tools/measure.ps1:65-75` (arranque y primera medida), `:75-97` (un solo recorrido), `:49-53` (una muestra).  
**Estado:** nuevo  
**Problema:** mide lo que su descripción dice (tamaño, hasta que existe la ventana, memoria privada y CPU del proceso), pero:
- Arranque: hasta `MainWindowHandle`, no hasta que hay datos ni se puede pulsar; una sola muestra de una copia recién publicada, que `ROADMAP.md` ya señala como variable (1,5 a 3 s).
- Memoria: una visita por sección, en orden fijo, y una muestra al final. No hay muchas visitas seguidas, que es donde se vería una fuga o la acumulación de páginas.
- Bandeja: solo minimiza (`ShowWindow 6`); no mide escondida, `--background`, ni con Auto-Kill o Zombie Finder encendidos, que es lo único que trabaja durante días.
- «Inicio» se mide 3 s después de abrir, con el arranque aún reciente; puede explicar que su CPU salga más alta que la de Rendimiento, que lee lo mismo (no confirmado).
- No define `TIMONEL_DATA`: usa los ajustes reales. Con «bandeja», `CloseMainWindow` la esconde y el script acaba matándola; con el aviso de novedades, winget arranca a los 30 s en mitad de la medida; con Auto-Kill, la copia que se mide puede cerrar procesos de desarrollo de quien mide.  
**Impacto:** la promesa de ser ligera se comprueba solo en el primer par de minutos; dos personas con ajustes distintos obtienen cifras distintas.  
**Evidencia:** lectura del script, `AppServices.DataFolder` y `AppSettings`.  
**Solución propuesta:** carpeta de datos temporal con ajustes fijados; escenario de 20 vueltas por las secciones midiendo al final; escenario en bandeja con las vigilancias encendidas; arranque en varias tandas y hasta un elemento con datos vía UI Automation; anotar también el pico.  
**Criterio de aceptación:** el script da filas «tras 20 vueltas» y «bandeja con vigilancias», y su resultado no cambia con los ajustes del usuario.

### AUD-116 · No volver a enumerar todos los adaptadores de red en cada latido
**Área:** Rendimiento · **Tipo:** Propuesta · **Retorno:** Medio · **Esfuerzo:** Medio  
**Ubicación:** `src/Timonel.Native/SystemReader.cs:103-105`.  
**Problema:** `GetAllNetworkInterfaces()` más `GetIPProperties()` en cada adaptador activo, cada 2 s y en todas las secciones. Es de las API de .NET que más asignan para lo que aquí se usa (dos contadores).  
**Impacto:** menos CPU y basura en el único coste que corre siempre con la ventana abierta. Antes, medirlo (ver H-1).  
**Solución propuesta:** recordar los adaptadores con puerta de enlace y rehacer la lista con `NetworkChange.NetworkAddressChanged`, leyendo los contadores con `GetIfEntry2`.

### AUD-127 · Una sola lectura de procesos también para Limpieza y los restos
**Área:** Rendimiento · **Tipo:** Propuesta · **Retorno:** Bajo · **Esfuerzo:** Bajo  
**Ubicación:** `src/Timonel/Shell/AppServices.cs:75` y `:255`.  
**Problema:** `CleanupViewModel` tiene su propio `ProcessReader` de por vida (búfer de 1 MB o más, sus identidades y descripciones) y cada búsqueda de restos crea otro que vuelve a identificar todos los procesos.  
**Impacto:** algo menos de memoria y de aperturas de procesos; solo las rutas en marcha hacen falta.  
**Solución propuesta:** usar `ProcessMonitor.RefreshAfterChangeAsync` y sus rutas.

### Área 5 · Accesibilidad

### AUD-009 · Ningún mensaje de estado ni error fuera de los InfoBar de resultado se anuncia al lector de pantalla
**Área:** Accesibilidad · **Severidad:** Medio · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Medio  
**Ubicación:** `src/Timonel/Pages/ProcessesPage.xaml:323` (primera de 18 declaraciones de `AutomationProperties.LiveSetting` sin ninguna llamada que las dispare) y `src/Timonel/Pages/Programs/UpdatesPage.xaml:58`. Lista completa:
`Pages/ProcessesPage.xaml:323`, `Pages/ConnectionsPage.xaml:323`, `Pages/ServicesPage.xaml:90`, `Pages/StartupPage.xaml:44`, `Pages/Programs/ProgramsPage.xaml:37`, `Pages/Programs/UpdatesPage.xaml:50`, `Pages/Programs/CataloguePage.xaml:48` y `:120`, `Pages/Programs/InstalledPage.xaml:115`, `Pages/Cleanup/TemporaryPage.xaml:36` y `:89`, `Pages/Cleanup/LargeFilesPage.xaml:48`, `:60` y `:129`, `Pages/SettingsPage.xaml:12` (estilo de los tres errores de Ajustes) y `:360`, `Dialogs/LeftoversDialog.xaml:38`, `Dialogs/UpdateDialog.xaml:41` (rutas bajo `src/Timonel/`).
Además: `Pages/Programs/UpdatesPage.xaml:58`, `CataloguePage.xaml:56`, `InstalledPage.xaml:56`.  
**Estado:** nuevo  
**Problema:** dos causas del mismo síntoma.
1. En WinUI, `LiveSetting` solo marca la región: el anuncio hay que lanzarlo con `RaiseAutomationEvent(AutomationEvents.LiveRegionChanged)` desde el peer del elemento (o con `RaiseNotificationEvent`). Una búsqueda en `src/Timonel` y `src/Timonel.Core` no da ninguna llamada a `RaiseAutomationEvent` ni a `RaiseNotificationEvent`.
2. El error de winget se enseña con un `InfoBar` que ya nace abierto (`IsOpen="True"`) y solo cambia de `Visibility`. Como nunca pasa a abrirse, no cabe esperar su anuncio propio, y no tiene región viva.  
**Impacto:** quien usa Narrador no oye que se está consultando, limpiando o actualizando, ni el resumen o «no hay resultados» de una búsqueda, ni los errores al añadir un programa de desarrollo, registrar el atajo, abrir con Windows, actualizar Timonel o mover restos a la papelera, ni el fallo de winget. Tiene que explorar la ventana para saber si pasó algo (WCAG 4.1.3, AA). Los resultados finales de cerrar, limpiar, instalar y cambiar servicios van por `InfoBar` y quedan fuera de este hallazgo (ver H3).  
**Evidencia:** lectura del código. Refutación intentada: ni WinUI ni `x:Bind` lanzan el evento al cambiar `Text`; no hay ningún control propio ni comportamiento que lo haga.  
**Solución propuesta:** un solo ayudante (propiedad adjunta) que observe `TextBlock.Text` y `Visibility` en los elementos con `LiveSetting` y lance `LiveRegionChanged` cuando haya texto. No conectarlo a textos que cambian cada dos segundos (resúmenes de listas en vivo), ni a cada porcentaje de descarga: anunciar solo inicio, fase y final. Para los errores de winget, `IsOpen` enlazado a que haya texto, o anuncio explícito.  
**Criterio de aceptación:** con Narrador, buscar en el catálogo sin resultados, añadir un programa no válido en Ajustes y forzar un fallo del winget de prueba se oyen sin mover el foco. Un UI test que escuche el evento LiveRegionChanged lo comprueba.

### AUD-010 · Rendimiento, Inicio y los diálogos de texto largo no se pueden desplazar con el teclado
**Área:** Accesibilidad · **Severidad:** Medio · **Confianza:** Confirmado · **Verificación:** ejecución, estática · **Esfuerzo:** Bajo  
**Ubicación:** `src/Timonel/Pages/PerformancePage.xaml:8` (`<ScrollViewer>`), `src/Timonel/Pages/HomePage.xaml:8`, `src/Timonel/Shell/DialogGate.cs:43` (`Content = new ScrollViewer { Content = new TextBlock { ... } }`)  
**Estado:** nuevo  
**Problema:** el `ScrollViewer` de WinUI no es parada de tabulación y solo responde a flechas o AvPág si el foco está dentro. Rendimiento e Inicio no tienen ningún control enfocable, y el texto de las preguntas tampoco.  
**Impacto:** quien no usa ratón no puede ver lo que queda bajo el borde. A 1106×733 la gráfica de Red de Rendimiento queda fuera; con la ventana mínima (500×400) Inicio corta «Procesos en ejecución» y «Tiempo encendido», y Rendimiento, con una sola columna y tarjetas de 236, deja fuera la mayoría. En las preguntas de cierre o borrado en lote, la parte de la lista que no cabe se confirma sin poder leerla en pantalla (WCAG 2.1.1, A). No es Alto: maximizar con Win+Flecha arriba recupera el contenido en pantallas normales y la tarea principal de la app no depende de estas páginas. En pantallas bajas o con texto grande esa salida no basta.  
**Evidencia:** `evidencias/oscuro/06-rendimiento-tab.txt` (32 pulsaciones: solo menú y barra de título), `evidencias/oscuro/06-rendimiento.png`, `evidencias/minima/01-inicio.png`. La parte de los diálogos es estática.  
**Solución propuesta:** `IsTabStop="True"` en esos `ScrollViewer` (con `UseSystemFocusVisuals="True"` y un `AutomationProperties.Name`), solo cuando haya algo que desplazar si se quiere evitar una parada inútil.  
**Criterio de aceptación:** con la ventana mínima, Tab llega al contenido y flechas, AvPág y Fin recorren la página entera en Inicio y Rendimiento; lo mismo en una pregunta con 30 elementos.

### AUD-011 · El estado desplegado o plegado de un grupo, y la jerarquía, no se exponen en la fila
**Área:** Accesibilidad · **Severidad:** Medio · **Confianza:** Alta · **Verificación:** estática, ejecución · **Esfuerzo:** Medio  
**Ubicación:** `src/Timonel.Core/ViewModels/ProcessRow.cs:147-161` y `ConnectionRow.cs:120-124` (`ToString`, sin `IsExpanded`, `CanExpand` ni `IsChild`); `src/Timonel/Pages/ProcessesPage.xaml:235-245` y `ConnectionsPage.xaml:223-233` (botón `IsTabStop="False"`); `ProcessesPage.xaml.cs:211-216` y `ConnectionsPage.xaml.cs:139-145` (flechas)  
**Estado:** nuevo  
**Problema:** el foco cae en la fila (`ListViewItem`), que no ofrece el patrón ExpandCollapse y cuyo nombre no dice si el grupo está desplegado. El botón que sí lo dice («Desplegar»/«Plegar») no recibe foco. Al pulsar Derecha o Izquierda no se anuncia nada. Las filas hijas solo se distinguen por el sangrado (`Margin="{x:Bind local:ProcessesPage.Indent(...)}"`), y las flechas no se indican en ninguna parte.  
**Impacto:** en Procesos (Todos, Usuarios) y Conexiones, quien usa Narrador no sabe qué filas se abren, si la acción ha hecho algo ni si la fila siguiente es un hijo o el programa siguiente. Importa porque «Finalizar tarea» sobre un grupo cierra todos sus procesos y sobre un hijo solo uno (el diálogo lo dice, lo que evita que sea Alto). WCAG 4.1.2 (A) y 1.3.1 (A).  
**Evidencia:** `evidencias/oscuro/02-procesos-arbol.txt`: la fila se llama «Microsoft Edge (20), CPU…, memoria…» y el estado solo está en un botón hijo sin foco. El «(20)» sugiere un grupo, pero no su estado.  
**Solución propuesta:** como mínimo, añadir a `ToString` «plegado», «desplegado» y «dentro de {grupo}», y anunciar el cambio al usar las flechas. Mejor: un `ListViewItem` con peer que implemente `IExpandCollapseProvider` y `Level`, o `AutomationProperties.Level/ExpandCollapse` en el contenedor.  
**Criterio de aceptación:** Narrador dice el estado al enfocar la fila y al cambiarlo, y distingue un hijo.

### AUD-012 · Las gráficas solo ofrecen su título al lector de pantalla y el historial solo se consulta con el ratón
**Área:** Accesibilidad · **Severidad:** Medio · **Confianza:** Alta · **Verificación:** estática, ejecución · **Esfuerzo:** Medio  
**Ubicación:** `src/Timonel/Controls/LineChart.xaml.cs:172-179` (`ChartPeer`: tipo `Image`, `GetChildrenCore() => []`), `LineChart.xaml.cs:74` y `LineChart.xaml:27` (`PointerMoved`), `Pages/PerformancePage.xaml` (cinco gráficas)  
**Estado:** nuevo  
**Problema:** el nombre es «Gráfica de CPU, últimos dos minutos», sin mínimo, máximo ni tendencia. Los hijos se ocultan, así que tampoco se lee la escala (en Red, «100 KB/s» cambia sola). Los valores pasados solo salen en un globo al pasar el ratón: no hay forma de teclado.  
**Impacto:** quien no ve la gráfica o no usa ratón tiene el valor actual (escrito al lado, como dice el comentario de la línea 171) pero nada de los dos minutos, que es lo que la gráfica añade: saber si hubo un pico. WCAG 1.1.1 (A) y 2.1.1 (A). No bloquea una tarea de actuación.  
**Evidencia:** `evidencias/oscuro/06-rendimiento-arbol.txt`: cinco `Image` sin hijos ni texto de ayuda.  
**Solución propuesta:** un resumen en `HelpText` o en `GetNameCore` («máximo 42 %, media 8 %, ahora 1 %»; en Red, las dos series con su unidad), calculado al pedirlo, sin región viva. Opcional: gráfica enfocable con Izquierda/Derecha para recorrer los valores.  
**Criterio de aceptación:** Narrador en modo de examen dice máximo y valor actual de cada gráfica.

### AUD-013 · Alturas y anchos fijos cortan el texto con el tamaño de texto de Windows aumentado
**Área:** Accesibilidad · **Severidad:** Medio · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Medio  
**Ubicación:** `src/Timonel/Pages/ProcessesPage.xaml:218` y `ConnectionsPage.xaml:204` (`<Grid Height="36">`); `ServicesPage.xaml:148` y `StartupPage.xaml:93` (`<Grid Height="52">`, con dos líneas de texto); `PerformancePage.xaml.cs:11,19` (`CardHeight = 236`); anchos fijos en `ServicesPage.xaml:113-115,151-153`, `StartupPage.xaml:67-68,97-98` y `src/Timonel.Core/ViewModels/ProcessColumns.cs:23-47`  
**Estado:** nuevo  
**Problema:** los `TextBlock` crecen con el ajuste «Tamaño del texto» (hasta 225 %) y sus contenedores no. En las filas de 52, dos líneas suman 35 px al 100 % (19 + 16); al 200 % rondan los 70. Las columnas numéricas (62 a 104 px) tampoco crecen y no tienen globo de ayuda en casi todas.  
**Impacto:** quien usa texto grande ve recortados el nombre del servicio o del arranque y cifras de PID, memoria o estado. En Rendimiento la tarjeta se queda sin sitio para la gráfica. WCAG 1.4.4 (AA). El escalado de pantalla (DPI) no tiene este problema.  
**Evidencia:** estática. Los píxeles exactos a cada porcentaje están por comprobar en ejecución; el recorte de las filas de 52 sale de la aritmética.  
**Solución propuesta:** `MinHeight` en lugar de `Height`; anchos multiplicados por `UISettings.TextScaleFactor` en las clases de columnas (ya son un solo sitio en Procesos); tarjetas con `MinHeight`.  
**Criterio de aceptación:** con el texto al 200 %, ninguna fila, cifra o tarjeta aparece cortada en Procesos, Conexiones, Servicios, Arranque y Rendimiento.

### AUD-047 · El foco salta cuando el botón que lo tiene se desactiva
**Área:** Accesibilidad · **Severidad:** Bajo · **Confianza:** Media · **Verificación:** ejecución, estática · **Esfuerzo:** Bajo  
**Ubicación:** `src/Timonel/Pages/Programs/UpdatesPage.xaml.cs:60-63`, `ServicesPage.xaml.cs:72-73`, `StartupPage.xaml.cs:33`, `ProcessesPage.xaml.cs:191`, `Cleanup/TemporaryPage.xaml.cs:67`, `Cleanup/LargeFilesPage.xaml.cs:46`, `SettingsPage.xaml.cs:40`  
**Estado:** nuevo  
**Problema:** las acciones se desactivan durante el trabajo o al cambiar el estado (`CheckButton.IsEnabled = IsFree;`) y WinUI manda el foco a otro control. El proyecto ya resolvió este caso en `ConnectionsPage.xaml:73` (`AllowFocusWhenDisabled="True"`), pero solo ahí.  
**Impacto:** tras actualizar, desactivar un arranque o detener un servicio, quien usa teclado pierde su sitio (WCAG 2.4.3, A; sin bloquear).  
**Evidencia:** `evidencias/oscuro/10c-actualizando.png`: con «Actualizar todo» desactivado, el foco está en «Más opciones». Confirmar con teclado en las otras pantallas.  
**Solución propuesta:** `AllowFocusWhenDisabled="True"` en esos botones, como en «Medir consumo», o mover el foco a la lista.  
**Criterio de aceptación:** tras cada acción por teclado el foco queda en el mismo botón o en la fila afectada.

### AUD-048 · Los títulos de tarjeta de Rendimiento e Inicio no son encabezados
**Área:** Accesibilidad · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `src/Timonel/Pages/PerformancePage.xaml:46,69,92` (y Red y GPU), `HomePage.xaml:27,38,50`  
**Estado:** nuevo  
**Problema:** se ven como encabezados (`BodyStrongTextBlockStyle`) pero no llevan `HeadingLevel`. Ajustes sí usa `Level2` en sus secciones.  
**Impacto:** con Narrador no se puede saltar entre tarjetas por encabezados; hay que leerlo todo (WCAG 1.3.1, A; molestia, sin pérdida de información).  
**Evidencia:** lectura del XAML.  
**Solución propuesta:** `AutomationProperties.HeadingLevel="Level2"` en esos títulos.  
**Criterio de aceptación:** la tecla de encabezados de Narrador recorre las tarjetas.

### AUD-049 · Las explicaciones de Ajustes no están ligadas a su interruptor
**Área:** Accesibilidad · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática, ejecución · **Esfuerzo:** Bajo  
**Ubicación:** `src/Timonel/Pages/SettingsPage.xaml:68-73`, `:213-218`, `:253-258`, `:314-319` (y los demás interruptores); errores en `:135-138` y `:266-271`  
**Estado:** nuevo  
**Problema:** cada interruptor tiene solo el título como nombre. La explicación es un `TextBlock` suelto, sin `DescribedBy` ni `FullDescription`; los errores tampoco se asocian a su campo.  
**Impacto:** quien recorre con Tab oye «Auto-Kill, desactivado» sin «Cierra sin preguntar…», o «Pedir permiso una sola vez» sin que los instaladores corren como administrador. El texto está antes en el orden de lectura, por eso es Bajo (WCAG 1.3.1 y 3.3.2).  
**Evidencia:** `evidencias/oscuro/18-ajustes-arbol.txt`: columna de ayuda vacía en todos.  
**Solución propuesta:** `AutomationProperties.DescribedBy` hacia el texto (o `FullDescription`) en cada control; lo mismo para el campo y su error.  
**Criterio de aceptación:** al enfocar cada interruptor, Narrador ofrece su explicación.

### AUD-050 · Botones «Quitar», «Mostrar» y «Deshacer» repetidos sin decir sobre qué actúan
**Área:** Accesibilidad · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `src/Timonel/Pages/SettingsPage.xaml:148-152`, `Dialogs/ProtectedDialog.xaml:21`, `Dialogs/HiddenUpdatesDialog.xaml:29-34`, `Dialogs/ServiceChangesDialog.xaml:29-34`  
**Estado:** nuevo  
**Problema:** el nombre accesible es solo el verbo. En Ajustes, además, la fila es un `Grid` de un `ItemsRepeater`, sin elemento que agrupe nombre y botón.  
**Impacto:** con varios elementos, quien llega al botón por Tab o por la lista de botones oye «Quitar» varias veces (WCAG 2.4.6, AA; en los diálogos el elemento de lista da contexto, por eso Bajo).  
**Evidencia:** lectura del XAML.  
**Solución propuesta:** `AutomationProperties.Name` con el objeto: «Quitar {nombre}», «Mostrar {id}», «Deshacer el cambio de {servicio}».  
**Criterio de aceptación:** cada botón tiene un nombre distinto.

### AUD-051 · El nombre leído de algunas filas omite datos visibles
**Área:** Accesibilidad · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática, ejecución · **Esfuerzo:** Bajo  
**Ubicación:** `src/Timonel.Core/ViewModels/ProcessRow.cs:161` (falta E/S), `CatalogueViewModel.cs:27-32` y `UpdatesViewModel.cs:34-41` (falta el identificador de winget)  
**Estado:** nuevo  
**Problema:** la columna E/S se puede ordenar y no se oye; el identificador, que en pantalla distingue dos paquetes del mismo nombre (`CataloguePage.xaml:93`, `UpdatesPage.xaml:104`), no está en el nombre. Instalados sí lo incluye.  
**Impacto:** ordenando por E/S no se sabe por qué ese orden; en el catálogo dos resultados homónimos suenan igual. Los textos hijos siguen en el árbol, así que el modo de examen llega (WCAG 1.3.1).  
**Evidencia:** `evidencias/oscuro/02-procesos-arbol.txt`: el texto «15 KB/s» está en un hijo y no en el nombre de la fila.  
**Solución propuesta:** añadir E/S a `ProcessRow.ToString` (cuando no sea cero) y el Id en catálogo y actualizaciones.  
**Criterio de aceptación:** pruebas unitarias de `ToString` con esos campos.

### AUD-052 · El límite de Auto-Kill se lee con su máximo en notación científica
**Área:** Accesibilidad · **Severidad:** Bajo · **Confianza:** Confirmado · **Verificación:** ejecución · **Esfuerzo:** Bajo  
**Ubicación:** `src/Timonel/Pages/SettingsPage.xaml:227` (`Maximum="1048576"`)  
**Estado:** nuevo  
**Problema:** el nombre que compone `NumberBox` para su cuadro es «Límite por proceso, en MB Mínimo256 Máximo1.048576e+06».  
**Impacto:** Narrador lee una cifra ininteligible al entrar en el campo.  
**Evidencia:** `evidencias/oscuro/18-ajustes-arbol.txt`.  
**Solución propuesta:** bajar el máximo a un valor que WinUI escriba entero (por ejemplo 262144) y comprobarlo; si no basta, dar el nombre del cuadro interior a mano. Comprobar que el mínimo de los ajustes editados a mano sigue valiendo.  
**Criterio de aceptación:** el árbol UIA no contiene «e+06».

### AUD-117 · Punto de referencia principal y atajos para saltar al contenido
**Área:** Accesibilidad · **Tipo:** Propuesta · **Retorno:** Medio · **Esfuerzo:** Bajo  
**Ubicación:** `src/Timonel/MainWindow.xaml:57` (`ContentFrame`)  
**Problema:** no hay `LandmarkType` ni `AccessKey` en la interfaz. Marcar el `Frame` como `Main` y dar `AccessKey` a las acciones frecuentes.  
**Impacto:** quien usa lector de pantalla o teclado llega antes al contenido y a las acciones.

### AUD-118 · Comprobar la accesibilidad en los UI tests
**Área:** Accesibilidad · **Tipo:** Propuesta · **Retorno:** Medio · **Esfuerzo:** Medio  
**Ubicación:** `tests/Timonel.UiTests/NavigationTests.cs`  
**Problema:** con Axe.Windows, o con un recorrido propio que falle ante nombres vacíos, regiones vivas sin evento o páginas desplazables sin parada de teclado.  
**Impacto:** lo que se corrija ahora no se rompe después sin que nadie lo note.

### AUD-128 · Más margen para la segunda pulsación del atajo
**Área:** Accesibilidad · **Tipo:** Propuesta · **Retorno:** Bajo · **Esfuerzo:** Bajo  
**Ubicación:** `src/Timonel/Pages/SettingsPage.xaml:250`  
**Problema:** son 3 segundos fijos, y Narrador puede tardar más en leer el aviso (por comprobar). No reabre la decisión de pedir dos pulsaciones; solo la duración.  
**Impacto:** no es un incumplimiento: «Cerrar todos», en la app, hace lo mismo sin límite de tiempo.

### Área 6 · UI/UX

### AUD-014 · En una ventana estrecha, el resumen de Desarrollo se escribe encima de las pestañas
**Área:** UI/UX · **Severidad:** Medio · **Confianza:** Confirmado · **Verificación:** ejecución, estática · **Esfuerzo:** Bajo  
**Ubicación:** `src/Timonel/Pages/ProcessesPage.xaml:28-41`. Capturas `evidencias/minima/03-desarrollo.png` (frente a `evidencias/claro/03-desarrollo.png`).  
**Estado:** nuevo  
**Problema:** el `SelectorBar` y el resumen comparten la misma celda de un `Grid` sin columnas; el resumen se alinea a la derecha y se pinta encima: `<TextBlock HorizontalAlignment="Right" ... Text="{x:Bind ViewModel.Summary, Mode=OneWay}" />`.  
**Impacto:** en la ventana mínima no se leen ni «Desarrollo», «Detalles», «Usuarios» ni el resumen. Por el ancho de ambos textos (cálculo, no medido) se solapan por debajo de unos 700 px, que incluye una ventana acoplada a media pantalla en un portátil de 1366 px. En inglés el resumen es igual de largo.  
**Evidencia:** captura citada.  
**Solución propuesta:** dos columnas, como ya hace Conexiones (`ConnectionsPage.xaml:28-47`), con `TextTrimming` y `ToolTip`; o bajar el resumen a su propia línea.  
**Criterio de aceptación:** a 500 px, en español e inglés, las cuatro pestañas se leen enteras y no hay texto superpuesto.

### AUD-015 · Las barras de botones no se ajustan: en la ventana mínima hay acciones fuera de la vista
**Área:** UI/UX · **Severidad:** Medio · **Confianza:** Confirmado · **Verificación:** ejecución, estática · **Esfuerzo:** Bajo  
**Ubicación:** `StackPanel Orientation="Horizontal"` sin ajuste en `src/Timonel/Pages/Cleanup/LargeFilesPage.xaml:17`, `src/Timonel/Pages/Programs/UpdatesPage.xaml:17` y `src/Timonel/Pages/ServicesPage.xaml:42`. Capturas `evidencias/minima/14-grandes.png` y `evidencias/minima/10-actualizaciones.png`.  
**Estado:** nuevo  
**Problema:** un `StackPanel` horizontal no reparte ni parte línea; lo que no cabe se corta sin desplazamiento. En Archivos grandes «Enviar a la papelera» no aparece en absoluto; en Actualizaciones el botón «Más opciones» (Historial y Ocultas) queda a medias. En Servicios, «Deshacer cambios» es el quinto botón y solo sale cuando hay cambios: con los anchos de `evidencias/minima/16-servicios.png` quedaría fuera (cálculo; no hay captura con cambios).  
**Impacto:** a 500 px no se puede usar la acción principal de Archivos grandes (no tiene tecla ni menú contextual) ni deshacer un cambio de arranque. Ensanchar la ventana lo resuelve, pero nada indica que falte un botón.  
**Evidencia:** capturas citadas.  
**Solución propuesta:** `CommandBar` con desbordamiento, o un panel que parta línea.  
**Criterio de aceptación:** a 500 px, en los dos idiomas y con un número en «Actualizar N», todos los botones se ven o están en un menú de desbordamiento.

### AUD-016 · En Conexiones, con la ventana estrecha, el nombre del programa no cabe
**Área:** UI/UX · **Severidad:** Medio · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `src/Timonel.Core/ViewModels/ConnectionRow.cs:54-58` y `src/Timonel/Pages/ConnectionsPage.xaml:216-253` (plantilla de la fila). Sin captura a propósito (direcciones reales).  
**Estado:** nuevo  
**Problema:** los anchos fijos no bajan lo suficiente. En «Puertos abiertos» quedan siempre `Port` 72 + `Protocol` 90 + `Place` 176 = 338 px; en «Escritorio remoto», 220 + 120 = 340. A 500 px de ventana la fila tiene unos 408 px, así que a la celda del nombre le quedan unos 70, menos que el hueco del desplegador, el icono y las separaciones (28 + 20 + 24). En «Conexiones», la columna `Detail` (`Auto`, `MaxWidth="300"`) se mide antes que el nombre (`*`) y una dirección larga lo deja sin sitio.  
**Impacto:** la página responde «qué programa» y en ventana estrecha deja de decirlo.  
**Evidencia:** suma de los anchos del código. La misma cuenta en Procesos (228 px fijos) coincide con lo que se ve en `evidencias/minima/02-procesos.png`.  
**Solución propuesta:** en `Update()`, quitar o estrechar `Protocol` y `Place` por debajo de unos 500 px de lista y dar `MinWidth` a la columna del nombre.  
**Criterio de aceptación:** a 500 px, las tres vistas enseñan al menos 10 caracteres del nombre.

### AUD-017 · El límite del Auto-Kill solo se puede cambiar después de encenderlo, cuando ya está cerrando
**Área:** UI/UX · **Severidad:** Medio · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `src/Timonel/Pages/SettingsPage.xaml:219-231` (`IsEnabled="{x:Bind ViewModel.AutoKill, Mode=OneWay}"`); `src/Timonel.Core/Storage/AppSettings.cs:46-50` (`} = 2048;`); `src/Timonel/Shell/DevelopmentWatch.cs:36-41,62-65`.  
**Estado:** nuevo  
**Problema:** con el interruptor apagado, la caja del límite está deshabilitada. Al encenderlo se guarda y arranca el temporizador de 5 s con 2048 MB, sin confirmación. Además cada paso de las flechas (de 256 en 256) se aplica al momento, así que también actúan los valores intermedios mientras se ajusta.  
**Impacto:** quien quiera un límite mayor (una API o un compilador que ocupen 3 GB) dispone de unos 5 segundos para cambiarlo antes de que Timonel cierre ese proceso sin preguntar, con lo que no estuviera guardado.  
**Evidencia:** lectura del código; no se ha encendido en ejecución.  
**Solución propuesta:** dejar la caja habilitada con el interruptor apagado; opcionalmente, al encenderlo decir cuántos procesos superan ya el límite y pedir confirmación.  
**Criterio de aceptación:** se puede fijar el límite con el Auto-Kill apagado, y encenderlo no cierra nada que el usuario no haya podido ver antes.

### AUD-018 · Temporales vuelve a marcar lo que se había desmarcado, y eso se borra sin papelera
**Área:** UI/UX · **Severidad:** Medio · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `src/Timonel/Pages/Cleanup/TemporaryPage.xaml.cs:34` (`if (ViewModel.HasAnalyzed) SelectSuggested();`) y `:57-61`.  
**Estado:** nuevo  
**Problema:** la página se crea de nuevo en cada visita (cambiar a Archivos grandes o de sección) y `SelectSuggested` vacía la selección y marca otra vez las categorías sugeridas.  
**Impacto:** se desmarca una categoría para conservarla, se mira otra pestaña, se vuelve y «Limpiar» la incluye. La confirmación la enumera, lo que acota el riesgo, pero lo borrado no se recupera.  
**Evidencia:** lectura del código.  
**Solución propuesta:** guardar la selección en `CleanupViewModel` y aplicar las sugeridas solo tras un análisis nuevo.  
**Criterio de aceptación:** desmarcar, cambiar de pestaña o sección y volver conserva la selección.

### AUD-053 · Cada consulta de actualizaciones rehace las filas y se lleva la selección y el motivo de los fallos
**Área:** UI/UX · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `src/Timonel.Core/ViewModels/UpdatesViewModel.cs:100-101` (`Rows.Clear(); Show();`), contra el comentario de `:204` («sin tocar las que ya están: pueden estar elegidas o a medias»); `src/Timonel.Core/Programs/UpdateWatch.cs:31-35`.  
**Estado:** nuevo (anotado por el área 7)  
**Problema:** la consulta diaria (con «Avisar de las actualizaciones» encendido, apagado de fábrica) no mira si la pestaña está a la vista ni si hay un diálogo abierto. Se pierden las casillas marcadas y el texto rojo de cada fila fallida, salvo el de «otro instalador». Si ocurre con «¿Actualizar N programas?» abierto, `OnUpdateAllClick` trabaja sobre filas que ya no están en la lista (`UpdatesPage.xaml.cs:73-95`) y el progreso no se ve.  
**Impacto:** el aviso «el motivo está en su fila» puede quedar apuntando a una fila sin motivo (sigue en el historial).  
**Evidencia:** lectura del código; la coincidencia en el tiempo es rara.  
**Solución propuesta:** no vaciar `Rows`: quitar las que ya no vienen y dejar que `Show()` añada las nuevas; no consultar solo con un diálogo abierto.  
**Criterio de aceptación:** una consulta con la misma respuesta deja selección y estados como estaban.

### AUD-054 · Al cerrar procesos, Intro confirma: el criterio del botón por defecto no es el mismo que al borrar
**Área:** UI/UX · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `src/Timonel/Shell/DialogGate.cs:38,46` (`bool isActionDefault = true`); usos sin cambiarlo en `src/Timonel/Pages/ProcessesPage.xaml.cs:332` (uno) y `:346` (lote y «Cerrar todos»), y en `src/Timonel/Pages/ServicesPage.xaml.cs:107`.  
**Estado:** nuevo (anotado por el área 5)  
**Problema:** desinstalar, borrar, enviar a la papelera, deshabilitar y salir dejan «Cancelar» por defecto; finalizar procesos, también en lote, deja el botón que actúa, aunque el texto diga «Lo que no hayas guardado se perderá».  
**Impacto:** Supr seguido de Intro, o dos Intro sobre «Cerrar todos», cierran varios programas. El diálogo los nombra, pero no llega a leerse. El Administrador de tareas tampoco pide dos pasos, de ahí la severidad Baja.  
**Evidencia:** código; `evidencias/oscuro/10b-actualizar-pregunta.png` enseña el mismo patrón por defecto (ahí, inocuo).  
**Solución propuesta:** `isActionDefault: false` al menos en el cierre en lote.  
**Criterio de aceptación:** Intro nada más abrirse la pregunta de un lote no cierra nada.

### AUD-055 · «Vaciar» borra el historial al primer clic
**Área:** UI/UX · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `src/Timonel/Dialogs/HistoryDialog.xaml:10-11`, `HistoryDialog.xaml.cs:72-78`; `src/Timonel.Core/Processes/CloseHistory.cs:64-70`, `src/Timonel.Core/Programs/UpdateHistory.cs:31-35`.  
**Estado:** nuevo  
**Problema:** `OnClearClick` llama a `_clear()`, que vacía y guarda, sin confirmación ni vuelta atrás.  
**Impacto:** se pierde el registro de qué cerró el Auto-Kill o por qué falló una actualización.  
**Evidencia:** lectura del código.  
**Solución propuesta:** confirmar dentro del mismo diálogo (no se puede abrir otro): un segundo clic en «Vaciar todo» o un `Flyout`.  
**Criterio de aceptación:** un solo clic no borra nada.

### AUD-056 · En Procesos sale un globo «Ctrl+F» suelto
**Área:** UI/UX · **Severidad:** Bajo · **Confianza:** Confirmado · **Verificación:** ejecución, estática · **Esfuerzo:** Bajo  
**Ubicación:** `src/Timonel/Pages/ProcessesPage.xaml:10-12` y `ConnectionsPage.xaml:10-12`. Evidencia: `evidencias/oscuro/03-desarrollo-arbol.txt` (líneas 5 y 6) (`ToolTip | name=[Ctrl+F]`, 54x32, en pantalla), igual en los árboles 03, 04 y 05 de las cuatro series.  
**Estado:** nuevo (anotado por el área 5)  
**Problema:** el acelerador se declara en la `Page` sin `KeyboardAcceleratorPlacementMode="Hidden"`, así que WinUI le pone un globo a la página entera.  
**Impacto:** aparece un rótulo sin contexto en cualquier punto y puede tapar datos.  
**Evidencia:** árbol de UI Automation (los PNG no lo recogen). En Conexiones se infiere del mismo código.  
**Solución propuesta:** añadir el atributo en las dos páginas y, si se quiere anunciar el atajo, ponerlo en el `ToolTip` del cuadro de búsqueda.  
**Criterio de aceptación:** ningún `ToolTip` «Ctrl+F» al dejar el puntero sobre la página.

### AUD-057 · En la ventana mínima las listas quedan en dos o tres filas y la ayuda de búsqueda se corta
**Área:** UI/UX · **Severidad:** Bajo · **Confianza:** Confirmado · **Verificación:** ejecución · **Esfuerzo:** Medio  
**Ubicación:** `src/Timonel/MainWindow.xaml.cs:24-25` (500×400); cabeceras fijas en `ProcessesPage.xaml:14-96` y `ServicesPage.xaml:10-98`. Capturas `evidencias/minima/02-procesos.png`, `evidencias/minima/03-desarrollo.png`, `evidencias/minima/16-servicios.png` y `evidencias/minima/17-servicios-todos.png`.  
**Estado:** nuevo  
**Problema:** título, pestañas, búsqueda y botones ocupan casi toda la altura y nada se desplaza. Procesos enseña unas tres filas y Servicios una y media. El marcador se lee «Nombre, proyecto, PID o pu» y, en Desarrollo, «Nombre, pr».  
**Impacto:** la app es usable pero muy apretada. Con un aviso de resultado en Servicios (unos 50 px más), la lista prácticamente desaparece (cálculo).  
**Evidencia:** capturas citadas.  
**Solución propuesta:** con poca altura, compactar (título menor, menos márgenes) o subir el mínimo; marcador corto en ventana estrecha.  
**Criterio de aceptación:** a 500×400 se ven al menos tres filas completas también con un aviso abierto, y el marcador entero.

### AUD-058 · Cada página repite su cabecera y sus medidas, y ya no coinciden
**Área:** UI/UX · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** ejecución, estática · **Esfuerzo:** Medio  
**Ubicación:** `ServicesPage.xaml:17` (`Spacing="4"` entre título y pestañas; las demás, 12); `HomePage.xaml:9,16-21` (`Spacing="16"` e `InfoBar` sin `Visibility`); `MaxWidth` en `HomePage.xaml:9` y `SettingsPage.xaml:24` (1000), `PerformancePage.xaml:11` (1400), sin límite en las de lista; el estilo de fila copiado en cada `ListView`.  
**Estado:** nuevo  
**Problema:** (a) las pestañas de Servicios están 8 px más arriba (`evidencias/oscuro/16-servicios.png`, y=124, frente a `evidencias/oscuro/02-procesos.png`, y=132); (b) en Inicio el `InfoBar` cerrado sigue contando para la separación y la primera tarjeta baja unos 16 px de más (`evidencias/oscuro/01-inicio.png`, y=129; Ajustes, y=109), cosa que las demás páginas evitan enlazando `Visibility`; (c) con la ventana maximizada, Inicio, Rendimiento y Ajustes quedan centradas y el resto pegadas a la izquierda, así que el título salta de sitio al cambiar de sección (deducido de las reglas de disposición; sin captura ancha).  
**Impacto:** pulido; y cada página nueva puede desviarse otra vez.  
**Evidencia:** capturas citadas.  
**Solución propuesta:** estilos compartidos en `App.xaml` para la cabecera, la separación y las filas, y un único criterio de ancho máximo y alineación.  
**Criterio de aceptación:** título y pestañas en la misma posición en todas las secciones, también maximizada.

### AUD-059 · Los avisos de progreso y resultado empujan los botones, y el de Programas sale en pestañas donde su fila no está
**Área:** UI/UX · **Severidad:** Bajo · **Confianza:** Confirmado · **Verificación:** ejecución, estática · **Esfuerzo:** Bajo  
**Ubicación:** `src/Timonel/Pages/Programs/ProgramsPage.xaml:26-52` (progreso y resultado sobre las pestañas hijas) y `ProgramsPage.xaml.cs:37-45`; `Pages/Cleanup/CleanupPage.xaml:24-28`. Capturas `evidencias/oscuro/10c-actualizando.png`, `10d-actualizado.png`, `12-instalados.png`.  
**Estado:** nuevo  
**Problema:** en Programas y Limpieza el aviso va encima de la barra de botones (en 10d bajan unos 60 px); en Procesos, Servicios y Arranque va debajo. El resultado de Programas se conserva al cambiar de pestaña: en `12-instalados.png` se lee «No se pudo con … el motivo está en su fila» en Instalados, donde no existe esa fila.  
**Impacto:** un clic puede caer en otro control y el mensaje manda a mirar algo que no está.  
**Evidencia:** capturas citadas.  
**Solución propuesta:** mismo sitio en todas (bajo los botones) y cerrar el resultado, o decir «en Actualizaciones», al cambiar de pestaña.  
**Criterio de aceptación:** los botones no cambian de sitio entre páginas equivalentes y ningún aviso remite a una fila que no se ve.

### AUD-060 · La misma acción se llama «Finalizar» y «Cerrar»
**Área:** UI/UX · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `src/Timonel/Pages/ProcessesPage.xaml.cs:192` («Finalizar tarea», «Finalizar N»), `:328` («¿Finalizar los procesos elegidos?»), `:343-346` (botón «Cerrar N procesos»); `ProcessesPage.xaml:69` («Cerrar todos»).  
**Estado:** nuevo  
**Problema:** se pulsa «Finalizar 3», se pregunta «¿Finalizar…?», el botón dice «Cerrar 3 procesos» y el resultado «Se cerraron 3 procesos».  
**Impacto:** duda sobre si son dos acciones distintas, en una operación delicada.  
**Evidencia:** lectura del código.  
**Solución propuesta:** un solo verbo en botón, pregunta, confirmación y resultado.  
**Criterio de aceptación:** el recorrido de un cierre usa el mismo verbo de principio a fin.

### AUD-061 · Actualizaciones y Archivos grandes enseñan columnas sin decir qué son
**Área:** UI/UX · **Severidad:** Bajo · **Confianza:** Confirmado · **Verificación:** ejecución, estática · **Esfuerzo:** Bajo  
**Ubicación:** `Pages/Programs/UpdatesPage.xaml:107-117`; `src/Timonel.Core/ViewModels/UpdatesViewModel.cs:25-31`; `Pages/Cleanup/LargeFilesPage.xaml:87-116`. Captura `evidencias/oscuro/10-actualizaciones.png`.  
**Estado:** nuevo  
**Problema:** a la derecha de cada fila se lee «Mayor», «Menor» o «Parche» sin cabecera ni ayuda; en Archivos grandes, una fecha sin decir que es la de modificación. Arranque, Servicios, Procesos y Conexiones sí tienen cabeceras.  
**Impacto:** quien no es desarrollador no sabe que «Menor» habla del salto de versión.  
**Evidencia:** captura citada (Archivos grandes, solo código).  
**Solución propuesta:** cabeceras, o «Cambio mayor», «Cambio menor» y un `ToolTip`; «Modificado el» para la fecha.  
**Criterio de aceptación:** cada dato de la fila se entiende sin conocer versionado semántico.

### AUD-062 · Rendimiento no avisa cuando falla la lectura y Servicios no dice que está leyendo
**Área:** UI/UX · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `src/Timonel.Core/ViewModels/PerformanceViewModel.cs:109` (`if (_monitor.HasError || ...) return;`) y `src/Timonel/Pages/PerformancePage.xaml` (sin `InfoBar`); `src/Timonel/Pages/ServicesPage.xaml:129-203` (sin `ProgressBar`; `EmptyText` vacío hasta la primera lectura).  
**Estado:** nuevo  
**Problema:** si la lectura falla, Inicio, que usa el mismo monitor, lo dice; Rendimiento se queda con las cifras y gráficas viejas. Servicios muestra la tabla en blanco mientras lee, también al pasar a Todos.  
**Impacto:** datos parados que parecen actuales; una espera sin señal.  
**Evidencia:** lectura del código; no se ha provocado el fallo ni medido la espera.  
**Solución propuesta:** el mismo `InfoBar` de Inicio en Rendimiento y la barra de Arranque en Servicios.  
**Criterio de aceptación:** las dos páginas muestran su estado de error o carga.

### AUD-063 · Algunos fallos se cuentan sin decir qué hacer
**Área:** UI/UX · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `src/Timonel.Core/ViewModels/ServiceMessages.cs:39,53` («Windows no lo permitió.»); `StartupViewModel.cs:163,168` y `SettingsViewModel.cs` (`OpenWithWindows`, «Windows no dejó cambiarlo.»); `CleanupViewModel.cs:145` («No se pudo limpiar: …»); `src/Timonel.Core/Programs/Winget.cs:191` («winget terminó con el código 0x…»).  
**Estado:** nuevo  
**Problema:** ni causa probable ni siguiente paso, al contrario que la mayoría de los textos de la app.  
**Impacto:** el usuario solo puede repetir.  
**Evidencia:** lectura del código.  
**Solución propuesta:** añadir la salida: dónde hacerlo a mano (Servicios de Windows, Administrador de tareas) o la causa habitual (directiva, antivirus, archivo en uso).  
**Criterio de aceptación:** cada mensaje de fallo termina con algo que se pueda hacer.

### AUD-064 · Al enviar a la papelera aparece un «Cancelar» que no hace nada
**Área:** UI/UX · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `src/Timonel/Pages/Cleanup/LargeFilesPage.xaml:41-57`; `src/Timonel.Core/ViewModels/LargeFilesViewModel.cs:99,108-111`.  
**Estado:** nuevo  
**Problema:** el bloque con «Cancelar» se ve siempre que `Working` no está vacío, también con «Enviando a la papelera…», pero `Cancel()` solo conoce la búsqueda (`_cancellation` es `null`).  
**Impacto:** se pulsa creyendo que detiene el envío y todo sigue.  
**Evidencia:** lectura del código.  
**Solución propuesta:** ocultar el botón salvo durante la búsqueda.  
**Criterio de aceptación:** «Cancelar» solo se ve cuando cancela algo.

### AUD-065 · Los nombres de servicios se cortan y solo se leen enteros con el ratón
**Área:** UI/UX · **Severidad:** Bajo · **Confianza:** Confirmado · **Verificación:** ejecución, estática · **Esfuerzo:** Bajo  
**Ubicación:** `src/Timonel/Pages/ServicesPage.xaml:111-117,149-159`; `src/Timonel.Core/ViewModels/ServicesViewModel.cs:17,25-26`. Capturas `evidencias/claro/17-servicios-todos.png`, `evidencias/oscuro/16-servicios.png`, `evidencias/minima/17-servicios-todos.png`.  
**Estado:** nuevo  
**Problema:** Estado (104), Arranque (170), Puerto (88) y Memoria (88) son fijos; el nombre se queda con unos 255 px al tamaño de fábrica mientras Puerto va casi siempre vacía y Arranque sobra para «Manual». Hay `ToolTip` en el nombre (`:157`), así que se puede leer con el ratón; no con teclado, y el nombre interno (`:158`) no tiene ni eso.  
**Impacto:** varios servicios que solo difieren al final se confunden antes de detener uno (la pregunta sí enseña el nombre entero).  
**Evidencia:** capturas citadas.  
**Solución propuesta:** estrechar Puerto y Arranque, o partir el nombre en dos líneas; `ToolTip` también en el detalle.  
**Criterio de aceptación:** a 1120 px no se corta un nombre habitual mientras haya columnas con hueco.

### AUD-066 · «Última consulta» da la hora pero no el día
**Área:** UI/UX · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `src/Timonel.Core/ViewModels/UpdatesViewModel.cs:102` (`ToString("t", culture)`).  
**Estado:** nuevo  
**Problema:** Timonel puede pasar días en la bandeja y la lista no se vuelve a consultar sola salvo con el aviso diario encendido.  
**Impacto:** «5:49 p. m.» de hace dos días parece del mismo día.  
**Evidencia:** código; el formato se ve en `evidencias/oscuro/10-actualizaciones.png`.  
**Solución propuesta:** añadir la fecha cuando no sea la de hoy.  
**Criterio de aceptación:** una consulta de otro día muestra su fecha.

### AUD-067 · Desactivar una tarea que corre en otros momentos solo se explica después de hacerlo
**Área:** UI/UX · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `src/Timonel/Pages/StartupPage.xaml:25`; `StartupPage.xaml.cs:40-54`; `src/Timonel.Core/ViewModels/StartupViewModel.cs:67-69,155-157`.  
**Estado:** nuevo  
**Problema:** la cabecera promete que desactivar «únicamente deja de abrirse por su cuenta», pero en estas tareas se detienen todos sus disparadores. La fila dice «también en otros momentos» (y puede cortarse), sin decir que también se apagan; la frase completa sale tras el clic.  
**Impacto:** se puede parar sin querer, por ejemplo, el actualizador de un programa. Tiene vuelta atrás con «Activar».  
**Evidencia:** lectura del código.  
**Solución propuesta:** confirmar solo en este caso con el texto que hoy va después.  
**Criterio de aceptación:** antes de desactivar una de estas tareas se dice que dejará de ejecutarse también en los demás momentos.

### AUD-119 · Hacer visibles las acciones que solo están en el menú de botón derecho
**Área:** UI/UX · **Tipo:** Propuesta · **Retorno:** Medio · **Esfuerzo:** Medio  
**Ubicación:** `src/Timonel/Pages/ProcessesPage.xaml.cs:255-290`, `src/Timonel/Pages/Programs/UpdatesPage.xaml.cs:108-127` y `src/Timonel/Pages/ConnectionsPage.xaml.cs:153-175`  
**Problema:** proteger un proceso, ver sus detalles, copiar PID, puerto, ruta o dirección, abrir su carpeta y omitir u ocultar una actualización no tienen ningún indicio en pantalla (`ProcessesPage.xaml.cs:255-290`, `UpdatesPage.xaml.cs:108-127`, `ConnectionsPage.xaml.cs:153-175`). Solo lo explican los diálogos Protegidos y Ocultas, a los que se llega por «…». Proteger importa porque Auto-Kill y el atajo lo respetan.  
**Impacto:** un botón «…» para la fila elegida, o una línea de ayuda como la de Conexiones.

### AUD-129 · Que Inicio lleve a algún sitio
**Área:** UI/UX · **Tipo:** Propuesta · **Retorno:** Bajo · **Esfuerzo:** Medio  
**Ubicación:** `src/Timonel/Pages/HomePage.xaml:8`  
**Problema:** la primera pantalla muestra cuatro cifras y deja dos tercios en blanco (`evidencias/oscuro/01-inicio.png`).  
**Impacto:** tarjetas pulsables (Memoria a Procesos, Disco a Limpieza, actualizaciones pendientes a Programas) orientan la primera vez.

### Área 7 · Arquitectura

### AUD-019 · Un fallo momentáneo al leer un archivo de datos se toma por «no hay datos», y el siguiente guardado los borra
**Área:** Arquitectura · **Severidad:** Medio · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `src/Timonel.Core/Storage/JsonFile.cs:28-31` (lectura) y `:23-26` (dañado); quienes guardan después: `src/Timonel.Core/Processes/CloseHistory.cs:59`, `src/Timonel.Core/Programs/UpdateHistory.cs:28`, `src/Timonel.Core/Services/ServiceManager.cs:133`, `src/Timonel/Shell/AppServices.cs:261`.  
**Estado:** nuevo  
**Problema:** ante un `IOException` o `UnauthorizedAccessException` al leer, se devuelve un objeto vacío y se sigue como si el archivo no existiera:

```csharp
catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
{
    return new T();
}
```

Nada recuerda que la lectura falló, así que el primer guardado sustituye el archivo bueno por el vacío. La lectura es una sola, al arrancar, y no se reintenta. Con un archivo dañado se aparta a `.bad` (se sobrescribe el anterior) y tampoco se dice nada.  
**Impacto:** si al arrancar otro programa tiene un archivo cogido (copia de seguridad, sincronización, antivirus; `--background` abre justo al iniciar sesión), se pierden: con `services.json`, la forma de deshacer cambios de arranque de servicios hechos meses antes; con `settings.json`, los programas protegidos y los ocultos; con los historiales, todo lo anterior. En `settings.json` ni siquiera hace falta que la persona cambie nada: abrir Programas consulta winget y guarda (`UpdatesViewModel.cs:107`). El disparador es poco probable y la pérdida no se puede deshacer.  
**Evidencia:** lectura del recorrido `Load` → constructor → primer `Save`. No hay copia anterior, marca de «solo lectura» ni aviso. Las pruebas cubren el caso `.bad`, no el de lectura fallida (búsqueda en `tests/`).  
**Solución propuesta:** reintentar la lectura unas pocas veces; si sigue fallando, que ese `JsonFile` se niegue a guardar durante la sesión (`SaveText` devuelve `false`) y la app lo diga. Con un archivo apartado a `.bad`, decir una vez que los ajustes se han restablecido.  
**Criterio de aceptación:** prueba que abre el archivo con `FileShare.None`, llama a `Load`, lo suelta, llama a `Save` y comprueba que el contenido original sigue ahí.

### AUD-020 · Las consultas a winget y la descarga de la actualización no tienen tiempo máximo, y las consultas tampoco se pueden cancelar
**Área:** Arquitectura · **Severidad:** Medio · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Medio  
**Ubicación:** `src/Timonel.Native/WingetClient.cs:121-123` (`WaitForExitAsync(CancellationToken.None)`); `src/Timonel.Core/ViewModels/UpdatesViewModel.cs:97` y `InstalledViewModel.cs:121` (`CancellationToken.None`); `src/Timonel.Native/GitHubReleases.cs:42` (`client.Timeout = Timeout.InfiniteTimeSpan`) y `:53`.  
**Estado:** nuevo  
**Problema:** si winget no termina (origen que no responde, una pregunta que espera respuesta), nada lo corta. `IsChecking` se queda en `true` y `_loading` sin completar, y las dos cosas bloquean los intentos siguientes: `CheckAsync` devuelve vacío mientras `IsChecking` (`UpdatesViewModel.cs:89`) y `ReloadAsync` devuelve la misma tarea (`InstalledViewModel.cs:64`). En la descarga, con el tiempo infinito, una conexión que se queda muda deja la lectura esperando.  
**Impacto:** Actualizaciones se queda con los botones apagados, Instalados y la importación de listas esperan sin fin, y el aviso diario de novedades deja de funcionar, todo hasta que la persona cierra la app del todo (puede pasar días en la bandeja). En la descarga hay salida con Cancelar, pero sin ningún mensaje. No se ha observado ningún cuelgue.  
**Evidencia:** lectura. Ningún llamador pone límite ni hay botón de cancelar en esas consultas.  
**Solución propuesta:** en `WingetClient`, para las tres consultas, un `CancellationTokenSource` con límite (el registro que mata el proceso ya existe) y convertir ese corte en `WingetException` con su mensaje. En la descarga, un límite entre bloques, renovado en cada lectura; `TranslateAsync` ya convierte en `IOException` una cancelación que no pidió la persona.  
**Criterio de aceptación:** con el winget de pruebas durmiendo, la consulta acaba con un mensaje y se puede repetir; con un flujo que deja de entregar bytes, `DownloadAsync` lanza `IOException`.

### AUD-021 · «Archivos temporales» borra sin papelera lo que haya en la carpeta que diga `TEMP`, sin comprobar que sea temporal
**Área:** Arquitectura · **Severidad:** Medio · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `src/Timonel.Core/Cleanup/CleanupCategory.cs:11` (`Path.TrimEndingDirectorySeparator(Path.GetTempPath())`), `:48-52` (`IsSuggested = true`); `src/Timonel.Core/Cleanup/Cleaner.cs:24` y `:72-92`.  
**Estado:** nuevo  
**Problema:** la ruta se usa tal cual llega. .NET 11 la pide a Windows (`GetTempPath2W`), que para un proceso que no es del sistema prueba `TMP`, `TEMP`, `USERPROFILE` y la carpeta de Windows, en ese orden. Sin las dos primeras sale el perfil del usuario; con `TEMP` apuntando a `D:\` o a una carpeta con cosas propias, sale esa. Los filtros que quedan no lo frenan:
- `_here` solo salta los enlaces: los ocultos y los de sistema entran.
- Cada carpeta de primer nivel se borra entera si ella y todo su contenido llevan una semana sin cambios. En un perfil, eso es plausible en `Pictures`, `Videos`, `Music`, `.ssh` o una carpeta de proyectos antigua. También entran los archivos sueltos antiguos.
- Lo que hay en marcha y `.net` se salvan, y lo que está en uso no se deja borrar.
  
**Impacto:** pérdida irreversible de archivos propios, con la fila marcada de antemano. La confirmación enseña nombre y tamaño, no la ruta (`TemporaryPage.xaml.cs:76-81`). Se deja en Medio porque exige un entorno anormal: quitar `TMP` y `TEMP` del usuario no basta, porque queda la de la máquina (`%SystemRoot%\TEMP`, que sin permisos no se puede recorrer); hay que quitar las dos, lanzar Timonel con el entorno recortado o haber apuntado `TEMP` a una carpeta propia. Choca con «solo toca lo que se puede rehacer».  
**Evidencia:** `GetTempPath2W` aparece en `System.Private.CoreLib.dll` 11.0.1. En este equipo, `GetTempPath()` sin `TMP` ni `TEMP` devolvió el perfil (comprobado con Windows PowerShell 5.1, que usa `GetTempPathW`, de igual orden; no con .NET 11). No se ha ejecutado ninguna limpieza.  
**Solución propuesta:** una función pura que decida si la carpeta vale: ruta completa, que no sea raíz de unidad, que no sea ni contenga el perfil, `LocalAppData` o las carpetas de documentos, escritorio, descargas e imágenes, ni esté dentro de estas. Si no vale, usar `LocalAppData\Temp` o no ofrecer la categoría. Enseñar la ruta en la descripción de la fila y en la confirmación. La misma función debe rechazar un `LocalAppData` vacío, que daría rutas relativas.  
**Criterio de aceptación:** pruebas de la función con perfil, `D:\`, `Documents` y ruta relativa que no ofrecen la categoría; con `D:\Temp` sí.

### AUD-022 · Lo instalado se lee una sola vez y no hay forma de releerlo
**Área:** Arquitectura · **Severidad:** Medio · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `src/Timonel.Core/ViewModels/InstalledViewModel.cs:61` (`EnsureLoadedAsync() => _all is null ? ReloadAsync() : Task.CompletedTask`); el único `Invalidate` está en `CatalogueViewModel.cs:150`; `src/Timonel/Pages/Programs/InstalledPage.xaml.cs:36`.  
**Estado:** nuevo  
**Problema:** la lista vive lo que la app y solo se descarta al instalar desde la pestaña Instalar. Actualizar desde Timonel no la descarta, lo que se instale o quite por fuera tampoco, y la página no tiene botón para volver a consultar (`ReloadAsync` no lo llama nadie más).  
**Impacto:** en una app que se queda días en la bandeja, Instalados no enseña un programa recién instalado (no se puede desinstalar desde ahí), sigue enseñando los quitados por fuera y las versiones de antes de actualizar; en Instalar, uno quitado por fuera sigue como «ya instalado» y no se puede volver a instalar (`CatalogueViewModel.cs:24`). Solo se arregla saliendo de la app.  
**Evidencia:** búsqueda de `ReloadAsync` e `Invalidate` en `src/` y `tests/`.  
**Solución propuesta:** botón «Volver a consultar» en Instalados; `Invalidate` también tras `UpdateAsync` y `UninstallAsync`; y descartar la lectura al entrar en la pestaña si es vieja. Si llega un `Invalidate` con una lectura en marcha, que esa lectura no se dé por buena.  
**Criterio de aceptación:** prueba de ViewModel en la que, tras actualizar, la siguiente `EnsureLoadedAsync` vuelve a preguntar a winget; en la interfaz, el botón refleja un programa quitado por fuera.

### AUD-068 · Un `null` en un archivo de datos se acepta y tumba la app más tarde
**Área:** Arquitectura · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `src/Timonel.Core/Storage/JsonFile.cs:21`; `src/Timonel.Core/Storage/AppSettings.cs:39,42,68,71,74,86`; donde estalla: `src/Timonel/Shell/AppServices.cs:55` y `:57` (`ProcessGuard.cs:32-33`, `DevPrograms.cs:7`), `src/Timonel/Dialogs/HistoryDialog.xaml.cs:15`, `ServiceChangesDialog.xaml.cs:13`, `ServiceManager.cs:129`.  
**Estado:** nuevo  
**Problema:** `System.Text.Json` no hace cumplir las anotaciones de nulabilidad, así que `"ProtectedPrograms": null`, `"DevPrograms": [null]` o un historial `[null]` se leen sin error. Como no hay `JsonException`, el archivo no se aparta: el fallo se repite en cada arranque.  
**Impacto:** con `settings.json`, Timonel no vuelve a abrirse hasta borrar el archivo (y avisa del fallo en cada inicio de sesión si se abre con Windows); las listas de actualizaciones en `null` fallan al consultar; en los historiales, al abrir su diálogo. La app nunca escribe esos valores: hace falta editarlo a mano (caso que el propio `AppSettings` prevé para los límites) u otro programa. Por eso Bajo.  
**Evidencia:** lectura; no hay `RespectNullableAnnotations` ni saneado tras `Load`.  
**Solución propuesta:** `RespectNullableAnnotations = true` en las opciones de `JsonFile` (un `null` en una propiedad pasa a `JsonException` y entra en el camino de `.bad`) y filtrar los elementos `null` de listas y diccionarios, que esa opción no cubre. Mejor aún, que cada colección se quede vacía y no se pierda el resto del archivo.  
**Criterio de aceptación:** pruebas con los tres ejemplos: la app arranca y los diálogos se abren.

### AUD-069 · El lote elevado de winget no tiene respuesta para una línea cortada ni para un fallo inesperado del otro lado
**Área:** Arquitectura · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `src/Timonel.Native/ElevatedWinget.cs:92` (`JsonSerializer.Deserialize<WorkerMessage>(line)!`); `src/Timonel.Native/WingetWorker.cs:80-98` (`WorkAsync` solo captura `OperationCanceledException` y `WingetException`).  
**Estado:** nuevo  
**Problema:** dos caras de un protocolo sin caso de error. (1) Si el proceso elevado muere mientras escribe, la última línea llega a medias y `JsonException` no la captura nadie: `ProgramWorker` la deja pasar y `UpdatesViewModel` y `CatalogueViewModel` solo atrapan `WingetException`, desde un `async void`. El medidor sí la tolera (`TrafficMeter.cs`). (2) Si `WorkAsync` falla con otra excepción, no manda el mensaje final y sigue leyendo órdenes: Timonel espera una respuesta que no llega, y Cancelar no la trae.  
**Impacto:** (1) la app se cierra en mitad de un lote; (2) el lote se queda en «en marcha», lo que además impide cerrar la sesión de Windows. Los dos disparadores son estrechos.  
**Evidencia:** lectura de los dos lados.  
**Solución propuesta:** tratar una línea ilegible o `null` como «el proceso se cerró» (`Gone`); en `WorkAsync`, capturar el resto de excepciones y mandar un final con código de fallo.  
**Criterio de aceptación:** prueba con una tubería que manda media línea y se cierra: `RunAsync` devuelve un resultado fallido.

### AUD-070 · Ningún guardado importante se espera ni se comprueba
**Área:** Arquitectura · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `src/Timonel/Shell/AppServices.cs:82,94,153,159` (`_ = SaveAsync()`) y `:257-262`; `src/Timonel/MainWindow.xaml.cs:184-189`; `CloseHistory.cs:59,69`, `UpdateHistory.cs:28,34`, `ServiceManager.cs:133` (resultado de `Save` ignorado).  
**Estado:** nuevo  
**Problema:** `Save` devuelve si pudo, pero solo lo mira el menú de Procesos al proteger. Con disco lleno o archivo cogido, los ajustes, los historiales y el registro de «deshacer» se quedan en memoria sin aviso. Además, `_saving` es una tarea del grupo de hilos que nadie espera al salir: si el proceso termina antes, el último cambio se pierde.  
**Impacto:** la persona cree guardado lo que desaparece al reabrir. La ventana al cerrar es muy corta. La escritura por archivo temporal deja el original intacto.  
**Evidencia:** lectura; `Exit` no espera a `_saving`.  
**Solución propuesta:** esperar `_saving` al salir (bloqueo breve tras ocultar la ventana) y un aviso común cuando un guardado devuelva `false`.  
**Criterio de aceptación:** cambiar un ajuste y salir de inmediato lo conserva; con el archivo cogido sale un aviso.

### AUD-071 · Cuando el proceso elevado dice que no pudo, Timonel da por hecho que nada cambió
**Área:** Arquitectura · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `src/Timonel.Core/Services/ServiceManager.cs:106-108` y `:118-120`; `src/Timonel.Native/ServiceWorker.cs:64` (25 s al reiniciar) y `:79-84`; `src/Timonel.Native/Elevation.cs:37` (60 s).  
**Estado:** nuevo  
**Problema:** `Refused` sale también de operaciones a medias: un reinicio cuya parada pasa de 25 s; un cambio a «retrasado» en el que entra el tipo de arranque y falla la segunda llamada; un elevado que no acaba en 60 s. `ServiceManager` solo vuelve a leer cuando le dicen que fue bien.  
**Impacto:** se lee «Windows no lo permitió» y el servicio acaba detenido sin volver a arrancar (un SQL Server o PostgreSQL con mucho que cerrar), o su arranque cambia sin quedar en `services.json`, así que no se puede deshacer. La lista enseña el estado real en la siguiente lectura.  
**Evidencia:** lectura de los tres caminos.  
**Solución propuesta:** salvo con `Cancelled`, releer siempre: en el arranque, anotar si cambió respecto a `before`; en el reinicio, devolver un resultado propio para «se pidió parar y aún no ha parado» con el mensaje que corresponde.  
**Criterio de aceptación:** prueba con un elevador de mentira que cambia el arranque y devuelve `Refused`: el cambio aparece en `Changes`.

### AUD-072 · Si la sesión de seguimiento de red se para desde fuera, Timonel sigue «midiendo» ceros
**Área:** Arquitectura · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `src/Timonel.Native/TraceSession.cs:38` (`_ = ProcessTrace(&handle, 1, 0, 0);`) y `:51`; `src/Timonel.Native/MeterWorker.cs:56`; `NetworkTrace.cs:14` (nombre fijo para todo el equipo).  
**Estado:** nuevo  
**Problema:** cuando `ProcessTrace` vuelve, nadie se entera: el proceso elevado sigue enviando listas vacías por la tubería. La sesión es única en el equipo y empezar a medir para la que hubiera, así que basta con que otra cuenta con sesión abierta empiece a medir, o que una herramienta la cierre.  
**Impacto:** el botón sigue en «Parar», las velocidades en 0 y los totales quietos, sin decir que ya no se mide. Contradice «un hueco y no un cero cuando no hay dato».  
**Evidencia:** lectura; `TraceSession` no expone ni avisa del final del hilo.  
**Solución propuesta:** que `TraceSession` avise cuando acabe `ProcessTrace` y que `MeterWorker` salga entonces; la app ya muestra «La medición se ha cortado» (`ConnectionsViewModel.cs:216`).  
**Criterio de aceptación:** parar la sesión con `logman stop Timonel-Network -ets` mientras mide hace aparecer el aviso.

### AUD-073 · El resultado de un trabajo largo vive en la página que lo pidió, y se pierde al cambiar de sección
**Área:** Arquitectura · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Medio  
**Ubicación:** `src/Timonel/Pages/Programs/InstalledPage.xaml.cs:98-100` (`if (leftovers.Count > 0 && IsLoaded)`); `UpdatesPage.xaml.cs:103`; `Pages/Cleanup/TemporaryPage.xaml.cs` y `LargeFilesPage.xaml.cs` (`_host?.ShowResult`).  
**Estado:** nuevo  
**Problema:** las páginas se tiran al navegar, también al cambiar de pestaña, pero el resultado se entrega a la instancia que empezó el trabajo.  
**Impacto:** si durante una desinstalación se mira otra pestaña, no se ofrecen nunca los restos (no se pueden volver a buscar: el programa ya no está en la lista) y el resumen no sale en ningún sitio. Las filas sí conservan su estado. No se pierden datos.  
**Evidencia:** lectura; los restos y el texto no se guardan en ningún ViewModel.  
**Solución propuesta:** guardar el último resumen y los restos pendientes en el ViewModel y que la página los enseñe al cargarse.  
**Criterio de aceptación:** desinstalar, cambiar de sección y volver enseña el resumen y ofrece los restos.

### AUD-074 · El archivo nuevo sustituye al bueno sin forzar antes la escritura a disco
**Área:** Arquitectura · **Severidad:** Bajo · **Confianza:** Media · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `src/Timonel.Core/Storage/JsonFile.cs:48-49`.  
**Estado:** nuevo  
**Problema:** `File.WriteAllText` y `File.Move` dejan el contenido en la caché del sistema. Ante un apagón, NTFS puede conservar el cambio de nombre y no los datos.  
**Impacto:** el archivo aparecería vacío o con ceros, iría a `.bad` y se empezaría de cero, contra lo que promete el comentario («para que un corte a medias no deje uno roto»). Depende del momento del corte; no se ha reproducido, y eso es lo que lo confirmaría.  
**Evidencia:** lectura; no hay `Flush(flushToDisk: true)` ni copia anterior.  
**Solución propuesta:** escribir con `FileStream` y `Flush(true)` antes de mover, o `File.Replace` conservando la versión anterior (ver AUD-121).  
**Criterio de aceptación:** el guardado fuerza el volcado antes del cambio de nombre.

### AUD-113 · Para cerrar AUD-001 (b), probar antes AOT en la app entera que un segundo ejecutable
**Área:** Arquitectura · **Tipo:** Propuesta · **Retorno:** Alto · **Esfuerzo:** Alto  
**Ubicación:** `src/Timonel/Timonel.csproj`; `src/Timonel.Native/TaskScheduler.cs`; `ElevatedWinget.cs`, `TrafficMeter.cs`, `MeterWorker.cs`, `WingetWorker.cs`.  
**Problema:** el ejecutable elevado aparte es viable: los modos elevados usan `LibraryImport`, registro, tuberías y ETW. Cuesta: pasar `[ComImport]` a `[GeneratedComInterface]`; generación de origen para el JSON de las tuberías; sacar de la app `CrashLog` y la búsqueda del winget elevado; partir `StartupList` para que el ejecutable no arrastre las aplicaciones de la Store (WinRT); un proyecto, un publicado y un paso de instalador más; y que las pruebas, que lanzan `Environment.ProcessPath`, sepan dónde está el otro.  
**Alternativa más barata:** `PublishAot` en la app entera. Sigue siendo un solo ejecutable (no cambian `Elevation`, el protocolo, los ganchos de prueba ni la regla de Program Files), quita el host y el perfilador para todos los modos y haría innecesaria la descarga de .NET en el instalador. Necesita igualmente lo de COM y JSON (también el de `JsonFile`). Riesgos: la compatibilidad de WinUI y CsWinRT con AOT en estas versiones no la he comprobado; los UI tests corren en Debug y no verían un fallo propio del publicado; publicar exige las herramientas de C++; tamaño y arranque habría que medirlos.  
**Impacto:** recomendación: primero a) de AUD-001, que son dos líneas; después una prueba acotada de publicar con AOT y recorrer la app a mano; si no sale, el ejecutable aparte.

### AUD-120 · Anotar en `crash.log` lo que hoy falla en silencio
**Área:** Arquitectura · **Tipo:** Propuesta · **Retorno:** Medio · **Esfuerzo:** Bajo  
**Ubicación:** `src/Timonel/App.xaml.cs:38`; tareas sin esperar en `AppServices.cs:50`, `DevelopmentWatch.cs:36,40`, `UpdateReminder.cs:35-36`.  
**Problema:** una excepción inesperada en una tarea sin observar (Auto-Kill, lecturas, aviso de novedades) no deja rastro. Engancharse a `TaskScheduler.UnobservedTaskException`, o mejor una función común que espere esas tareas y anote el fallo.  
**Impacto:** un «el Auto-Kill dejó de actuar» se podría diagnosticar.

### AUD-121 · Versión de esquema y copia anterior de los archivos de datos
**Área:** Arquitectura · **Tipo:** Propuesta · **Retorno:** Medio · **Esfuerzo:** Bajo  
**Ubicación:** `src/Timonel.Core/Storage/JsonFile.cs`.  
**Problema:** ningún archivo dice de qué versión es. Los campos que una versión no conoce se pierden al guardar, y un valor nuevo de una enumeración manda el archivo entero a `.bad` si alguien instala una versión anterior.  
**Impacto:** `File.Replace` con una copia `.bak` y un número de esquema darían vuelta atrás a AUD-019, AUD-068 y AUD-074.

### Área 8 · QA

### AUD-023 · El aislamiento de los UI tests respecto al equipo real no se comprueba
**Área:** QA · **Severidad:** Medio · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `tests/Timonel.UiTests/AppSession.cs:116-127` (`string configuration = output.Parent!.Name;`), `src/Timonel/Shell/AppServices.cs:43-47,114-122,128-130,169-174` (`#if DEBUG`), `tests/Timonel.UiTests/DevelopmentTests.cs:43` y `:126`  
**Estado:** nuevo  
**Problema:** la causa es una sola: el aislamiento descansa en supuestos que ninguna prueba ni el fixture verifican.
1. `TIMONEL_WINGET`, `TIMONEL_REGISTRY` y la papelera de mentira solo existen en Debug. El fixture toma la configuración con la que se compilaron las pruebas y abre el `Timonel.exe` correspondiente. Con `dotnet test tests\Timonel.UiTests -c Release` abre una app que ignora esas variables: winget real, registro real, papelera real y limpieza real (`TestFolder` queda en `null`). `TIMONEL_DATA` sí se respeta.
2. La protección de los procesos del usuario es una copia a mano de la lista de fábrica (`new[] { "node", "nodejs", "dotnet", … "bunx" }`, hoy igual a `DevPrograms.cs:16`). Si se añade un ejecutable de fábrica y no se copia aquí, `Hotkey_WarnsFirst_…` cerraría los del usuario: la aserción del aviso solo mira el prefijo «…Pulsa otra vez» (`:126`), no cuántos son. `CloseAll_…` sí comprueba el número antes de confirmar.
  
**Impacto:** con `-c Release`, `Selected_AreUpdatedOneByOne_…` actualizaría dos programas de verdad si quien la lanza tiene exactamente 3 actualizaciones pendientes, y `OpenWithWindows_…` escribiría en `HKCU\…\Run` real. Requiere una orden poco habitual (`verify.ps1` usa Debug), por eso Medio. Incumple las reglas de `CONTEXT.md` sobre registro, winget y procesos de quien lanza las pruebas.  
**Evidencia:** lectura de las rutas anteriores. No se ejecutó.  
**Solución propuesta:** en el constructor de `AppSession`, lanzar si la configuración no es `Debug`. Para la lista, una unitaria que recorra los nombres protegidos por el UI test contra una colección pública `DevPrograms.BuiltIn` (usada por ambos), y en el test del atajo exigir «2 procesos» en el aviso.  
**Criterio de aceptación:** `dotnet test tests\Timonel.UiTests -c Release` falla antes de abrir la app. Añadir un nombre de fábrica no deja sin proteger ninguno.

### AUD-024 · La antigüedad mínima de los temporales y los bloqueos de Edge y Brave no están fijados
**Área:** QA · **Severidad:** Medio · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `tests/Timonel.Tests/CleanupTests.cs:32-39`; código en `src/Timonel.Core/Cleanup/CleanupCategory.cs:50` (`MinimumAge = TimeSpan.FromDays(7)`) y `:68-70`  
**Estado:** nuevo  
**Problema:** las fechas usadas son 30 días (se borra), 2 días y 1 día (se conserva). Cualquier `MinimumAge` de 2 a menos de 30 días deja la prueba en verde; el UI test usa también 30 días. Además solo Chrome prueba el `Blocker` (`OpenBrowsers_AreNotCleaned`): cambiar `"msedge.exe"` o `"brave.exe"` no rompe nada.  
**Impacto:** `CONTEXT.md` dice «solo tras una semana sin cambios» y lo borrado no vuelve. Una regresión a 2 días borraría temporales en uso de instalaciones recientes sin que ninguna prueba avise.  
**Evidencia:** cálculo sobre `Cleaner.IsAbandoned` (`Cleaner.cs:91-95`): el archivo de 2 días no es «viejo» mientras el límite sea `>= 2`.  
**Solución propuesta:** añadir un archivo de 6 días (se conserva) y otro de 8 (se borra), y un `Theory` por navegador que afirme que con su ejecutable abierto no se limpia.  
**Criterio de aceptación:** cambiar `FromDays(7)` a 3 o a 14, o cualquier `Blocker`, hace fallar una prueba.

### AUD-025 · Dos decisiones de pérdida viven en la capa WinUI y ninguna prueba las ejercita
**Área:** QA · **Severidad:** Medio · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `src/Timonel/Shell/AppServices.cs:246-252` (`_settings.ProtectedPrograms = [.. Guard.ProtectedNames]; return SaveAsync();`), `src/Timonel/Dialogs/LeftoversDialog.xaml.cs:37`; pruebas en `tests/Timonel.UiTests/ProcessesTests.cs:87` y `ProgramsTests.cs:150-154`  
**Estado:** nuevo  
**Problema:** `ProtectedProgram_CannotBeClosedUntilItIsReleased` comprueba la protección solo en la sesión en curso: no lee `settings.json` ni reabre la app (los UI tests solo leen la lista protegida que ellos escriben antes de arrancar). El diálogo de restos solo se prueba con «Dejarlo todo»: nunca se marca una carpeta y se acepta.  
**Impacto:** si se perdiera el guardado, lo protegido dejaría de estarlo al reabrir y el Auto-Kill o el atajo podrían cerrarlo. Si el diálogo enviara `_lines` en vez de `SelectedItems`, irían a la papelera carpetas que el usuario no marcó, salidas de una coincidencia de nombres.  
**Evidencia:** `grep` de `ProtectedPrograms` y `LeftoverList` en `tests/`; `Timonel.Tests` no referencia el proyecto `Timonel`.  
**Solución propuesta:** en el UI test de protección, esperar `"PING"` en `settings.json` y reabrir la app. En el de restos, crear dos carpetas, marcar una, aceptar y comprobar que solo esa está en `papelera` (la papelera de prueba usa `File.Move`, hay que admitir carpetas en `TestRecycleBin.Send`, `src/Timonel/Shell/TestRecycleBin.cs:19`).  
**Criterio de aceptación:** quitar la línea de guardado o enviar todas las filas hace fallar un UI test.

### AUD-026 · La consulta, la descarga y el lanzamiento de la actualización real no tienen ninguna prueba
**Área:** QA · **Severidad:** Medio · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Medio  
**Ubicación:** `src/Timonel.Native/GitHubReleases.cs:17-101` (en particular `:72` `"/SILENT /NORESTART /update=1"` y `:85` `UserAgent.ParseAdd("Timonel")`); `release.ps1:178-189`; `tests/Timonel.Tests/AppUpdateTests.cs:17`  
**Estado:** nuevo  
**Problema:** las unitarias usan `FakeSource` y los UI tests `TestReleases`, así que `GitHubReleases` no se ejecuta en ninguna suite: ni la dirección, ni el `User-Agent` que exige GitHub, ni 404 → `null`, ni la traducción de errores a `IOException`, ni el tope de tamaño, ni los argumentos de `Launch`. `installer/test.ps1` prueba `/update=1` con sus propios argumentos, no con los de la app. El contrato de las notas entre `release.ps1` y `AppRelease` se prueba contra un cuerpo escrito a mano en el test.  
**Impacto:** un fallo aquí deja a las copias instaladas sin actualizaciones y en silencio, porque la comprobación automática no dice nada cuando falla; el arreglo solo llegaría descargando a mano. No es Alto: el diseño es corto, falla sin ejecutar nada y «Buscar» en Ajustes sí avisa.  
**Evidencia:** `grep -w GitHubReleases tests/` sin resultados.  
**Solución propuesta:** admitir un `HttpMessageHandler` en el constructor y probar 200, 404, 500, sin red, tope y cabecera. Separar la construcción del `ProcessStartInfo` de `Launch` y afirmar sus argumentos. En una prueba, leer los dos títulos de `release.ps1` y comprobar que son los de `AppRelease`.  
**Criterio de aceptación:** cambiar los argumentos, el `User-Agent` o un título hace fallar una prueba.

### AUD-027 · La verificación no tiene tiempo máximo y puede quedarse colgada sin ver nada
**Área:** QA · **Severidad:** Medio · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `tools/run-hidden.ps1:53` (`WaitForSingleObject(info.Process, uint.MaxValue)`), `verify.ps1:47` (`$jobs | Wait-Job`), `verify.ps1:26,43` (sin `--blame-hang-timeout`), `tests/Timonel.UiTests/ProcessesTests.cs:124-125` (`do name = SelectedName(); while (name != SelectedName());`)  
**Estado:** nuevo  
**Problema:** ninguna capa pone un límite, y hay al menos un bucle sin tope en una prueba. Los UI tests corren en un escritorio invisible y su salida va a un archivo temporal que solo se lee al terminar.  
**Impacto:** un cuelgue (selección inestable, ventana modal, proceso que no sale) detiene `verify -Full` y con él `release.ps1` sin indicar qué prueba fue. Al abortar a mano no se ejecutan los `Dispose`: quedan procesos `ping` o `Timonel` ocultos, claves en `HKCU\Software\Timonel.Tests` y carpetas temporales. No se ha observado.  
**Evidencia:** lectura.  
**Solución propuesta:** `--blame-hang-timeout 5m` en los dos `dotnet test`, `Wait-Job -Timeout` con parada y error, y sustituir el bucle por `AppSession.Until`.  
**Criterio de aceptación:** una prueba con `Thread.Sleep(Timeout.Infinite)` hace que `verify.ps1` falle nombrándola.

### AUD-075 · Se puede dar verde sin haber probado lo que dice el nombre
**Área:** QA · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `tests/Timonel.UiTests/TrayTests.cs:153`, `tests/Timonel.UiTests/ServicesTests.cs:25`, `verify.ps1:26`. Lista completa:  
**Estado:** nuevo
- Retornos tempranos que cuentan como superados: `tests/Timonel.UiTests/TrayTests.cs:153` y `:195` (`if (_taskbar.IsReal) return;`), `ConnectionsTests.cs` (`MeterTests`, `if (Environment.IsPrivilegedProcess) return;`), `NavigationTests.cs:44`, `tests/Timonel.Tests/TrafficTests.cs:59` (`if (session is null)`).
- Aserciones que dependen de lo instalado: `tests/Timonel.UiTests/ServicesTests.cs:25,31`. Sin un servicio de desarrollo detenido o en marcha, «detener pregunta antes» no se comprueba.
- Aserciones que no fallan con una lectura vacía: `CleanupTests.cs:211` (`Files >= 0`), `ConnectionsTests.cs:199` y `StartupTests.cs:157` (`Assert.All`), `SystemReaderTests.cs:49` (GPU).
- `verify.ps1:26,43`: solo mira el código de salida. `dotnet test` devuelve 0 si no descubre ninguna prueba o el filtro no encuentra ninguna, y no se cuentan ni omitidas ni totales.
  
**Problema:** el informe («512 y 57, 0 omitidas») no distingue lo comprobado de lo saltado.  
**Impacto:** `README.md:93` propone lanzar los UI tests a la vista, y ahí las dos de bandeja pasan sin probar nada. En una cuenta que no está en «Usuarios del registro de rendimiento», la entrega de `TraceSession` nunca se prueba. Un fallo del adaptador (por ejemplo al migrar a xunit v3) dejaría 0 pruebas y verde. En la forma normal (`verify -Full`, escritorio oculto) las de bandeja sí se ejecutan.  
**Evidencia:** lectura. Los filtros por grupos no pierden clases al renombrar, porque el cuarto grupo es el complemento.  
**Solución propuesta:** `TreatNoTestsAsError=true` (`-- RunConfiguration.TreatNoTestsAsError=true`), un mínimo de pruebas leído del `.trx` y omisiones declaradas con motivo (ver AUD-122).  
**Criterio de aceptación:** un filtro sin coincidencias hace fallar `verify.ps1`, y las pruebas saltadas salen como omitidas.

### AUD-076 · Otras reglas sin una prueba que fallaría si se rompieran
**Área:** QA · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `src/Timonel/MainWindow.xaml.cs:62`, `src/Timonel.Core/ViewModels/ProgramWorker.cs:124`. Lista completa:  
**Estado:** nuevo
1. `src/Timonel/MainWindow.xaml.cs:62` y `Shell/Notifier.cs:164`: «con una instalación en marcha dice que no» a `WM_QUERYENDSESSION`. Ninguna prueba envía ese mensaje.
2. `src/Timonel.Core/ViewModels/ProgramWorker.cs:124` (`if (IsRunning || …) return "";`): «un trabajo de winget a la vez». Nadie llama a `RunAsync` con otro en marcha.
3. `src/Timonel.Native/CloseWorker.cs:36` (`|| ServiceRules.HostsEssential(…)`): solo se prueba la función, no que el proceso elevado la llame (los críticos sí).
4. `src/Timonel.Core/Cleanup/LargeFiles.cs:25,29`: `$Recycle.Bin`, `System Volume Information`, archivos solo en la nube y atributo de sistema.
5. `src/Timonel.Core/Services/ServiceRules.cs:27,40`: ningún caso con el sufijo de sesión en mayúsculas (`_691B0`). Todos los de `ServicesTests.cs` son en minúsculas.
  
**Problema:** se puede quitar cada una de esas condiciones con las dos suites en verde.  
**Impacto:** acotado; la 3 es casi redundante con la lista de críticos (la mayoría de esos servicios corren en procesos críticos).  
**Solución propuesta:** un caso por regla (la 1 con `SendMessage` desde el UI test que ya deja una actualización en marcha; la 2 con un `FakeWinget.During` que reentre).  
**Criterio de aceptación:** cada mutación anterior rompe una prueba.

### AUD-077 · Una unitaria usa la papelera real del usuario
**Área:** QA · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `tests/Timonel.Tests/CatalogueTests.cs:210-225` (`Directory.GetFiles(bin, "$I*")` y `File.ReadAllText` de cada uno)  
**Estado:** nuevo  
**Problema:** es la única que verifica que `RecycleBin.Send` recicla y no borra, y eso vale. Pero escribe en la papelera de quien la lanza, lee los metadatos de todo lo que tenga borrado y solo limpia si todas las aserciones pasan. Depende de que la papelera esté activada en la unidad de `%TEMP%`.  
**Impacto:** residuos en la papelera tras un fallo y un fallo dependiente del equipo.  
**Solución propuesta:** limpiar `$R`/`$I` en un `finally` y filtrar los `$I` por fecha de creación. Mantener la prueba.  
**Criterio de aceptación:** con una aserción forzada a fallar no queda nada en la papelera.

### AUD-114 · Lista de comprobación manual de lo que exige UAC
**Área:** QA · **Tipo:** Propuesta · **Retorno:** Alto · **Esfuerzo:** Bajo  
**Ubicación:** documentación del repositorio y `release.ps1`  
**Problema:** no hay lista escrita de lo que ninguna suite puede probar: cambiar y reiniciar un servicio, cerrar un proceso elevado, lote de winget elevado, medir la red, marcar arranque de todos los usuarios, decir «No» a UAC y actualizarse desde la versión anterior publicada.  
**Impacto:** son justo las rutas con permisos; hoy dependen de que se recuerde probarlas antes de publicar.

### AUD-122 · Migrar a xunit v3 para declarar omisiones y límites
**Área:** QA · **Tipo:** Propuesta · **Retorno:** Medio · **Esfuerzo:** Medio  
**Ubicación:** `Directory.Packages.props`, ambos proyectos de prueba  
**Problema:** xunit 2.9.3 está marcado como heredado y no tiene `Assert.Skip`.  
**Impacto:** resuelve los retornos silenciosos de AUD-075 con `Assert.SkipWhen(…, motivo)` y permite límites de tiempo por prueba. Hacer antes el control de «0 pruebas» para detectar un problema de adaptador.

### AUD-130 · Medir cobertura sin imponer umbral
**Área:** QA · **Tipo:** Propuesta · **Retorno:** Bajo · **Esfuerzo:** Bajo  
**Ubicación:** `tests/Timonel.Tests`  
**Problema:** no hay medición; el mapa de riesgo se ha hecho a mano.  
**Impacto:** `--collect "XPlat Code Coverage"` (paquete `coverlet.collector`) permitiría ver ramas sin recorrer en `Core` y `Native`.

### Área 9 · Refactorización

### AUD-078 · Dos `using` de `System.Security.Principal` que no se usan, y ningún analizador los marca
**Área:** Refactorización · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `src/Timonel.Native/MeterWorker.cs:3` (`using System.Security.Principal;`), `src/Timonel.Native/WingetWorker.cs:3` (ídem)  
**Estado:** nuevo  
**Problema:** en ninguno de los dos archivos aparece un tipo de ese espacio de nombres (`WindowsIdentity`, `SecurityIdentifier`, `IdentityReference`, `WindowsPrincipal`, `NTAccount`...). Las búsquedas de los tipos más usados dan solo la línea del `using`.  
**Impacto:** ruido en la lectura, sin efecto en el binario. Lo relevante es que la verificación en verde no lo detecta (ver Hipótesis H-1).  
**Evidencia:** `git grep -n "Principal\|Identity\|Security" -- src/Timonel.Native/MeterWorker.cs src/Timonel.Native/WingetWorker.cs` solo devuelve la línea 3 de cada archivo.  
**Solución propuesta:** quitar las dos líneas. Si se quiere que el compilador lo avise, ver H-1.  
**Criterio de aceptación:** `dotnet build` y `dotnet format style --verify-no-changes` siguen en verde, y ningún `using` de estos dos archivos queda sin uso según la búsqueda.

### AUD-079 · Seis `x:Name` en XAML que ningún código usa
**Área:** Refactorización · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `src/Timonel/Pages/ProcessesPage.xaml:30-33`: `x:Name="AllItem"`, `"DevelopmentItem"`, `"DetailsItem"`, `"UsersItem"`. El code-behind elige la pestaña por posición (`ViewBar.Items[(int)ViewModel.View]`, `ProcessesPage.xaml.cs:31`).
- `src/Timonel/Pages/Programs/InstalledPage.xaml:25`: `x:Name="SearchBox"`.
- `src/Timonel/Pages/Programs/ProgramsPage.xaml:22`: `x:Name="UpdatesTab"`.
  
**Estado:** nuevo  
**Problema:** el nombre no se usa en el code-behind de su página ni en ningún otro archivo de `src/` o `tests/`, y no hay búsqueda por nombre (`FindName`, `FindChildByName`). Los UI tests localizan estos elementos por `AutomationId`, que es otra propiedad y sigue vigente. Cada `x:Name` genera un campo en la clase parcial que nadie lee.  
**Impacto:** campos sin uso y lectura engañosa: parece que la página depende de esos nombres. Sin efecto para el usuario.  
**Evidencia:** `git grep -n -w "AllItem\|DevelopmentItem\|DetailsItem\|UsersItem\|SearchBox\|UpdatesTab"` en `src/` y `tests/`. `ServicesPage.xaml.cs:19` sí usa `AllItem` y `DevelopmentItem`, así que son nombres de otra página.  
**Solución propuesta:** quitar los `x:Name` de esos seis elementos. Mantener los `AutomationProperties.AutomationId`.  
**Criterio de aceptación:** la compilación sigue sin advertencias y los UI tests de Procesos, Programas y Servicios encuentran los mismos elementos por `AutomationId`.

### AUD-080 · «Las filas no se mueven mientras se usan» se implementa cuatro veces, con nombres distintos
**Área:** Refactorización · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Medio  
**Ubicación:** `src/Timonel.Core/ViewModels/ConnectionsViewModel.cs:98` (`public bool Hold { get; set; }`), `:219-234` (`Render(bool hold)`), `:422-444` (`Replace`), `:446-463` (`Update`), `:110-117` (`SetExpanded` con `_expanded`, `:37`).
- `src/Timonel.Core/ViewModels/ProcessesViewModel.cs:104` (`public bool HoldOrder { get; set; }`), `:194-243` (`Render(bool keepOrder)` con `Reuse` y `places`), `:260-268` (`Fill`, con los huecos), `:151-158` (`SetExpanded` con `_expanded`, `:36`).
  
**Estado:** nuevo  
**Problema:** el criterio de CONTEXT.md («las filas no se mueven mientras se usan») lo cumplen dos ViewModels con código distinto y con dos nombres para la misma idea (`Hold` frente a `HoldOrder`). La expansión por programa (`_expanded` + `SetExpanded`) es idéntica en los dos. Además, `ConnectionsViewModel.Replace` no reemplaza nada: concilia la lista moviendo y añadiendo filas (`Rows.Move`, `Rows.Insert`); el nombre engaña a quien lo lee por primera vez. `Update` es la versión que no mueve, pero el nombre no lo dice.  
**Impacto:** una corrección en una de las dos reglas (por ejemplo, que la selección sobreviva a un reordenado) no llega a la otra. Hoy no hay fallo observado, por lo que no sube a Medio.  
**Evidencia:** lectura de los dos archivos. Los dos conservan el orden con una estructura de «fila por clave» (`Rows.Select(...).ToDictionary` en Procesos, `keys` en Conexiones) y los dos tienen un `SetExpanded` con el mismo cuerpo.  
**Solución propuesta:** a corto plazo, renombrar `Replace` a `Reconcile` (o similar) y `Hold` a `KeepOrder` en los dos, y extraer el `SetExpanded` común a una pequeña clase `ExpandedKeys`. A medio plazo, ver «Para escalar», punto 1.  
**Criterio de aceptación:** los dos ViewModels usan el mismo nombre para el criterio, y los tests de `ConnectionsTests` y `ProcessesViewModelTests` pasan sin cambios de expectativa.

### AUD-081 · La plomería de lista, foco y menú contextual de Conexiones y Procesos está copiada
**Área:** Refactorización · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Medio  
**Ubicación:** `src/Timonel/Pages/ConnectionsPage.xaml.cs:108-115` (`UpdateHold`), `:117-127` (puntero), `:129` (foco), `:131` (tamaño), `:134-137` (desplegar), `:147-151` (buscar), `:153-187` (menú contextual con `menu.Closed` y `FindContainer` en línea).
- `src/Timonel/Pages/ProcessesPage.xaml.cs:133-140` (`UpdateHold`), `:142-152` (puntero), `:154` (foco), `:156` (tamaño), `:196-199` (desplegar), `:224-228` (buscar), `:231-253` (menú contextual), `:293-297` (`FindContainer`).
  
**Estado:** nuevo  
**Problema:** `UpdateHold` es idéntico en los dos archivos, con el mismo comentario sobre el foco del teclado. Los manejadores de puntero, de foco y de tamaño, el cálculo del menú cerrado y el recorrido del árbol visual hasta el `ListViewItem` (`while (element is not null and not ListViewItem)`) se escriben dos veces. Ya divergen en un detalle: `ProcessesPage.OnBeat` omite el refresco mientras hay un diálogo abierto (`if (DialogGate.IsOpen) return;`, línea 89), y `ConnectionsPage.OnBeat` no lo hace (líneas 70-74). Hoy no es visible porque Conexiones no abre diálogos, pero la regla no vive en un solo sitio.  
**Impacto:** el criterio de «las filas quietas» (CONTEXT.md) se tiene que mantener en dos páginas. Un cambio en el manejo del teclado o del menú deberá repetirse en ambas, con el riesgo de que una quede atrás.  
**Evidencia:** `dup.js` marca como repetidas, con dos archivos cada una, `OnListFocusChanged`, `OnListSizeChanged`, `OnListPointerEntered`, `OnListPointerExited`, `OnExpandClick`, `OnFindInvoked`, `OnContextRequested`, la línea `FocusManager.GetFocusedElement(...)` y la búsqueda del `ListViewItem`.  
**Solución propuesta:** un comportamiento común (por ejemplo, `ListHoldBehavior`) que reciba la lista, el `ViewModel` y una función que diga si hay diálogo abierto, y que las dos páginas enlacen con sus eventos. No mover el criterio a `Timonel.Core`: depende de WinUI.  
**Criterio de aceptación:** `UpdateHold` existe una sola vez; los UI tests de Conexiones y de Procesos pasan; el criterio de no mover filas con el teclado o con el menú abierto se comprueba en ejecución en ambas páginas (ver «Pendiente de verificar en ejecución»).

### AUD-082 · Las tres páginas de Programas repiten el flujo de acción por lotes y el cableado de eventos
**Área:** Refactorización · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Medio  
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
**Solución propuesta:** ver AUD-082 (base común). Como paso previo, extraer a un método estático el criterio `rows.All(r => r.Status == ProgramStatus.Done)` y el texto de «quedan fuera».  
**Criterio de aceptación:** un único lugar para el texto de «quedan fuera» y el criterio de éxito; los UI tests de Programas pasan.

### AUD-083 · Helpers de visibilidad iguales copiados en cuatro páginas
**Área:** Refactorización · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `public static Visibility HasText(string text) => text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;` en `src/Timonel/Pages/Cleanup/TemporaryPage.xaml.cs:26`, `src/Timonel/Pages/Programs/UpdatesPage.xaml.cs:33`, `src/Timonel/Pages/ServicesPage.xaml.cs:28` y `src/Timonel/Pages/SettingsPage.xaml.cs:34`. Variantes del mismo tipo: `ToVisibility(bool)` en `src/Timonel/Controls/ProgramProgress.xaml.cs:29`, `IsIdle(string)` en `src/Timonel/Pages/ProcessesPage.xaml.cs:50`, `IsShown(bool)` en `src/Timonel/Pages/StartupPage.xaml.cs:19`, `IsRunning(ServiceState)` en `src/Timonel/Pages/ServicesPage.xaml.cs:26`.  
**Estado:** nuevo  
**Problema:** cuatro copias idénticas de `HasText` y al menos cinco de la misma forma. `ConnectionsPage.xaml.cs:84` tiene un `HasText` que devuelve `bool`, con el mismo nombre y distinto tipo: otro motivo para confundirlos.  
**Impacto:** ninguno hoy; cada página nueva copia el helper. Relacionado con AUD-058, que trata la cabecera y las medidas, no los convertidores.  
**Evidencia:** `git grep -n "Visibility.Visible : Visibility.Collapsed"` en `src/`, que da 14 líneas con ese patrón.  
**Solución propuesta:** un único convertidor `BoolToVisibility` y `TextToVisibility` en `src/Timonel/Controls/` (o `x:Bind` con `Converter`), y quitar las copias.  
**Criterio de aceptación:** ningún método `static Visibility` con el cuerpo `Length > 0 ? ...` queda en las páginas; las pantallas se ven igual.

### AUD-084 · La barra de resultado se muestra con el mismo truco de cerrar y reabrir, copiado en cinco páginas
**Área:** Refactorización · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `src/Timonel/Pages/Cleanup/CleanupPage.xaml.cs:19-25` (`ShowResult`)
- `src/Timonel/Pages/Programs/ProgramsPage.xaml.cs:27-35` (`ShowResult`)
- `src/Timonel/Pages/ProcessesPage.xaml.cs:367-375` (`ShowResult`)
- `src/Timonel/Pages/ServicesPage.xaml.cs:166-173` (`Show`)
- `src/Timonel/Pages/StartupPage.xaml.cs:50-54` (en línea, dentro de su manejador)
  
**Estado:** nuevo  
**Problema:** la secuencia `Result.IsOpen = false; Title/Message/Severity = ...; Result.IsOpen = true;` aparece cinco veces. Solo `CleanupPage` y `ProgramsPage` ocultan la barra cuando el texto está vacío; `ProcessesPage`, `ServicesPage` y `StartupPage` no. Ninguna explica por qué se cierra antes de abrir (con `IsOpen = true` tras cambiar el texto, la barra se vuelve a anunciar; esa intención no está en ningún comentario).  
**Impacto:** el criterio de «se oculta con texto vacío» difiere entre páginas, y el motivo del truco se pierde en cada copia. Relacionado con AUD-009 (mensajes no anunciados), que trata otra cosa.  
**Evidencia:** lectura de las cinco implementaciones.  
**Solución propuesta:** un método de extensión o un control `ResultBar` con `Show(title, message, severity)` y `Hide()`, con el comentario sobre el reanuncio.  
**Criterio de aceptación:** una sola implementación; las cinco páginas siguen mostrando y ocultando la barra igual.

### AUD-085 · Firmas de P/Invoke idénticas declaradas en varios archivos
**Área:** Refactorización · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo  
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

### AUD-086 · El protocolo de «proceso elevado con tubería» está escrito dos veces, con el mismo nombre de tubería en cuatro sitios
**Área:** Refactorización · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Medio  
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

### AUD-087 · El intervalo de 2 s del latido y el «hace N s» de la gráfica están puestos a mano en dos sitios
**Área:** Refactorización · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `src/Timonel/Shell/Heartbeat.cs:10` (`private static readonly TimeSpan _interval = TimeSpan.FromSeconds(2);`) y `src/Timonel/Controls/LineChart.xaml.cs:21` (`private const int SecondsPerSample = 2;`), usado en `LineChart.xaml.cs:152`.  
**Estado:** nuevo  
**Problema:** la gráfica supone que cada muestra del historial es un latido de 2 s. Son dos constantes privadas sin relación en el código. Si alguien cambia el ritmo del latido, la etiqueta «Hace N s» de la gráfica miente sin ningún aviso. El `SystemMonitor` recibe las muestras desde `Heartbeat.Beat` (`AppServices.cs:50`).  
**Impacto:** la etiqueta de tiempo de la gráfica deja de coincidir con la realidad al cambiar el ritmo. Medio de error sin fallo.  
**Evidencia:** lectura de las dos constantes y de la línea de la gráfica que las usa.  
**Solución propuesta:** exponer el intervalo en `Heartbeat` (`public static TimeSpan Interval`) y que la gráfica use `(int)Heartbeat.Interval.TotalSeconds`, o pasar el valor a `SystemMonitor` junto con la capacidad.  
**Criterio de aceptación:** cambiar el intervalo del latido cambia también la etiqueta, sin tocar la gráfica; verificar en ejecución que «Hace N s» coincide con el ritmo real (ver «Pendiente de verificar en ejecución»).

### AUD-088 · La dirección del repositorio está escrita a mano en cinco sitios, en tres lenguajes
**Área:** Refactorización · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `src/Timonel.Core/Updating/AppRelease.cs:10` (`Repository = "https://github.com/xfiberex/Timonel"`) y `:12` (`LatestRelease = "https://api.github.com/repos/xfiberex/Timonel/releases/latest"`); `release.ps1:57` (`$repository = "xfiberex/Timonel"`); `installer/installer.iss:16` (`#define Url "https://github.com/xfiberex/Timonel"`); `tests/Timonel.Tests/AppUpdateTests.cs:13`; `tests/Timonel.UiTests/AppUpdateTests.cs:14`.  
**Estado:** nuevo  
**Problema:** el mismo sitio en C#, PowerShell e Inno Setup. `AppRelease` ya valida que las direcciones de las descargas sean las suyas, así que un cambio de nombre del repositorio tiene que llegar a `Repository` y a `LatestRelease` a la vez; si no, la app no encuentra versiones nuevas (sin error visible) o rechaza las suyas.  
**Impacto:** un cambio de nombre o de propietario deja la actualización rota sin que nada falle en la compilación. No hay fallo hoy.  
**Evidencia:** `git grep -c "xfiberex"` fuera de `docs/`: 14 coincidencias en 10 archivos.  
**Solución propuesta:** en C#, derivar `LatestRelease` de `Repository` con una sola constante `Owner/Name`. En `release.ps1` y en `installer.iss` leer la dirección del mismo sitio o, como mínimo, dejar un comentario que recuerde los cinco lugares.  
**Criterio de aceptación:** una sola constante en C# para el propietario y el nombre; `AppUpdateTests` sigue verde.

### AUD-089 · `IsWingetFake` decide cinco cosas que no son de winget, y las costuras de prueba se leen en seis sitios
**Área:** Refactorización · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Medio  
**Ubicación:** `src/Timonel/Shell/AppServices.cs:176` (`private static bool IsWingetFake => WingetPath != WingetClient.DefaultPath;`). Usos en `:60` (cierre sin permiso), `:81` (winget sin permiso), `:137` (medidor sin permiso), `:163` (ruta del winget elevado), `:179` (`TestFolder`, la carpeta de datos de prueba), `:183` (carpeta de restos). `src/Timonel/Shell/ListFile.cs:20` y `:35` usan `TestFolder`.
Lecturas de `TIMONEL_*`: `AppServices.cs:102` (`TIMONEL_DATA`), `:115` y `:128` (`TIMONEL_REGISTRY`, dos veces), `:137` (`TIMONEL_TRAFFIC`), `:152` (`TIMONEL_RELEASES`), `:171` (`TIMONEL_WINGET`).
  
**Estado:** nuevo  
**Problema:** (a) el nombre dice «winget falso», pero el valor decide si el cierre y la medición arrancan sin permiso, si se usa una carpeta de datos de prueba y si los restos buscan en carpetas de mentira. Quien lee `IsWingetFake` no sabe que también afecta a los cierres. (b) `TIMONEL_DATA` no está bajo `#if DEBUG` (`AppServices.cs:102-104`), a diferencia de los otros cinco: en una compilación de Release, esa variable cambia la carpeta de ajustes, historial y servicios. El comentario dice que es para los UI tests, pero el código no lo limita a ellos. Desde el punto de vista de este área es una inconsistencia; el riesgo se evalúa en el área 2 (ver «Para otras áreas»). (c) `TIMONEL_REGISTRY` se lee en dos sitios distintos del mismo archivo.  
**Impacto:** cambiar una condición de prueba exige entender cinco efectos no relacionados; la costura `TIMONEL_DATA` tiene un alcance distinto del que documenta el código.  
**Evidencia:** lectura del archivo y búsqueda de `IsWingetFake` y `TIMONEL_` en `src/` y `tests/`. En Release, `WingetPath` devuelve siempre `WingetClient.DefaultPath` (la lectura de `TIMONEL_WINGET` está bajo `#if DEBUG`, `:170`), así que `IsWingetFake` es falso en Release; esto se ha comprobado leyendo el código.  
**Solución propuesta:** un objeto `TestMode` con un único punto de lectura de las variables, bajo `#if DEBUG`, y propiedades con nombre de intención (`PermissionFree`, `TestDataFolder`, `FakeRegistryKey`). Poner `TIMONEL_DATA` bajo el mismo `#if DEBUG` o justificar en un comentario por qué no.  
**Criterio de aceptación:** las variables de prueba se leen en un solo sitio; `IsWingetFake` desaparece o se renombra por lo que decide; los UI tests siguen arrancando con las mismas variables.

### AUD-090 · Dos nombres chocan o engañan: `Texts.List` frente al control `List`, y `MinimumBytes` con dos valores
**Área:** Refactorización · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `src/Timonel/Pages/ProcessesPage.xaml.cs:264`: `Texts.List(names)`, calificado a mano porque `List` es el `ListView` de la página (`x:Name="List"`, presente en 15 páginas y diálogos).
- `src/Timonel.Core/Cleanup/LargeFiles.cs:19` (`public const long MinimumBytes = 100 * 1024 * 1024;`) y `src/Timonel.Core/ViewModels/CleanupViewModel.cs:38` (`private const ulong MinimumBytes = 1024 * 1024;`).
  
**Estado:** nuevo  
**Problema:** en `ProcessesPage`, la llamada `List(names)` sin calificar resolvería al campo, y por eso el autor tuvo que escribir `Texts.List`. El segundo caso son dos constantes con el mismo nombre y significados distintos (100 MB para buscar archivos grandes; 1 MB como mínimo para mostrar filas de limpieza). Quien lea `MinimumBytes` en un ViewModel no sabe a cuál se refiere.  
**Impacto:** lectura engañosa; sin efecto en el comportamiento.  
**Evidencia:** `git grep -n "Texts\.List(\|x:Name=\"List\""`, y lectura de las dos constantes.  
**Solución propuesta:** renombrar `Texts.List` a `Texts.Join` (o `Enumerate`), y las constantes a `MinimumFileBytes` (LargeFiles) y `MinimumRowBytes` (Cleanup).  
**Criterio de aceptación:** ninguna calificación manual de `Texts.List` queda; las dos constantes tienen nombres que dicen para qué son.

### AUD-091 · `ConnectionsViewModel` mezcla la lectura, la medición, la construcción de filas y los textos; los constructores de filas escriben el resumen
**Área:** Refactorización · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Medio  
**Ubicación:** `src/Timonel.Core/ViewModels/ConnectionsViewModel.cs:1-509` (509 líneas): lectura, `ReadAsync` y `Measure` (`:186-217`); máquina de estados de la medición, con sus textos de error, `StartMeasuringAsync`, `StopMeasuring`, `Leave` (`:120-177`); construcción de filas `WantConnections`, `WantPorts`, `WantSessions` (`:247-417`); reconciliación `Replace` y `Update` (`:422-463`); y textos `DescribeUsage` y `DescribeEmpty` (`:335-342`, `:497-508`).
Efectos laterales: `WantConnections` escribe `Summary` (`:325-329`), `WantPorts` también (`:387-389`), y `WantSessions` lo vacía (`:405`).
  
**Estado:** nuevo  
**Problema:** construir la lista de filas («lo que debería estar») ya cambia el resumen de la cabecera. Quien llame a un `Want*` para probarlo también cambia `Summary`, y el orden de las llamadas importa. La medición tiene su propio estado (`_since`, `_ledger`, `IsMeasuring`, `IsStarting`, `MeterError`) que las filas consultan (`_ledger?.Of(...)`).  
**Impacto:** cambiar cómo se cuenta el consumo exige tocar la misma clase que el texto de la cabecera y la reconciliación. Hoy el archivo cambia poco (2 cambios en los últimos seis meses) y sus pruebas (`ConnectionsTests`, 446 líneas) cubren el comportamiento; por eso no llega a Medio.  
**Evidencia:** lectura de la clase completa. Los efectos laterales de `Want*` están en las líneas indicadas.  
**Solución propuesta:** que `Want*` devuelvan `(filas, resumen)` en lugar de escribir `Summary`, y que la medición pase a una clase `MeasureSession` con su estado. No hace falta hacerlo ahora: si la medición cambia, es el momento.  
**Criterio de aceptación:** los `Want*` no escriben propiedades del ViewModel; `ConnectionsTests` pasa sin cambios de expectativa.

### AUD-092 · `AppServices` mezcla la composición de la app, las costuras de prueba, la persistencia de protegidos y la búsqueda de restos
**Área:** Refactorización · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Medio  
**Ubicación:** `src/Timonel/Shell/AppServices.cs:1-263`, 263 líneas. Composición en el constructor (`:35-96`); costuras de prueba (`:98-183`); persistencia de protegidos, `SetProtectedAsync` y `SaveAsync` (`:246-262`); búsqueda de restos con una lectura de procesos dentro (`FindLeftovers`, `:254-255`); creación del estado de actualización (`CreateAppUpdate`, `:145-160`).  
**Estado:** nuevo  
**Problema:** la clase es la raíz de composición y, además, decide cómo se guardan los protegidos y cómo se buscan los restos. `FindLeftovers` llama a `new ProcessReader().Read()` dentro de la raíz, lo que mezcla la lectura de procesos (ver AUD-127) con el cableado. Es el cuarto archivo más cambiado de la línea base (17 cambios en 12 meses), y esos cambios son sobre todo cableado de cada fase; por eso no llega a Medio.  
**Impacto:** cada función nueva toca la clase y arrastra sus costuras de prueba. Para probar la persistencia de protegidos hay que construir toda la composición.  
**Evidencia:** lectura del archivo; la historia de cambios (`git log -- src/Timonel/Shell/AppServices.cs`) muestra una entrada por fase, la mayoría de cableado.  
**Solución propuesta:** extraer `ProtectedStore` (guardado en fila y `SetProtectedAsync`) y `LeftoverSearch` (la función estática con su lectura de procesos como parámetro). La composición se queda como está.  
**Criterio de aceptación:** `SetProtectedAsync` y `FindLeftovers` se pueden probar sin construir `AppServices`; `ProtectedProgram_CannotBeClosedUntilItIsReleased` sigue en verde.

### AUD-093 · La regla de qué protege el menú de Procesos (proyecto, script o imagen) vive en la página, y las pruebas no la alcanzan
**Área:** Refactorización · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo  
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
**Solución propuesta:** mover `ProtectionOffers(row)` (qué ofrecer, con su nombre y su acción de datos) a `Timonel.Core`, como función pura que devuelva una lista de `(texto-clave, nombres)`. La página solo la pinta. Relacionado con AUD-025, que trata las decisiones de pérdida y no esta.  
**Criterio de aceptación:** un test unitario en `Timonel.Tests` comprueba las opciones de un proceso de desarrollo con proyecto y script, y otro de un proceso sin ellos.

### AUD-094 · Utilidades de Windows repetidas: «mostrar en el Explorador» y «copiar al portapapeles»
**Área:** Refactorización · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** Explorador con `/select`: `src/Timonel/Pages/Cleanup/LargeFilesPage.xaml.cs:75` (`Process.Start(new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"), $"/select,\"{row.File.Path}\""))`) y `src/Timonel/Pages/ProcessesPage.xaml.cs:306-307` (`OpenFolder`, con `explorer.exe` y `/select`). Las dos construyen el argumento con la misma comilla.
- Portapapeles: `src/Timonel/Pages/ProcessesPage.xaml.cs:299-304` (`Copy`) y `src/Timonel/Pages/ConnectionsPage.xaml.cs:181-184` (`DataPackage` y `Clipboard.SetContent` en línea).
  
**Estado:** nuevo  
**Problema:** dos utilidades de sistema escritas dos veces. Hoy hacen lo mismo, pero la de Explorador en `LargeFilesPage` usa la ruta de `Windows` completa y en `ProcessesPage` el nombre suelto, y no está claro que sea intencionado (ambos resuelven `explorer.exe` del mismo sistema).  
**Impacto:** divergencia silenciosa si cambia el manejo de rutas con espacios o comillas. Sin efecto hoy.  
**Evidencia:** lectura de las cuatro líneas.  
**Solución propuesta:** `ShellActions.RevealInExplorer(path)` y `ShellActions.CopyText(text)` en `src/Timonel/Shell/`.  
**Criterio de aceptación:** una sola implementación de cada una; los UI tests de Limpieza y de Procesos que abren o copian siguen en verde.

### AUD-095 · Los scripts repiten sus funciones de salida y leen la versión de dos formas
**Área:** Refactorización · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `release.ps1:68-71` (`Info`, `Ok`, `Warn`, `Die`); `verify.ps1:17-21` (`Step`, con su propio `[X]`); `installer/test.ps1:25-27` (`Check`, con su propio `[OK]`/`[X]`); `installer/build.ps1:24` (`Write-Host ("[OK] {0} ...`, en línea). Versión: `release.ps1:220-222` la reemplaza con una expresión regular sobre `Directory.Build.props`; `installer/common.ps1:5-9` la lee como XML y valida `^\d+\.\d+\.\d+$`, más laxa que `release.ps1:146` (`\d{1,5}`).  
**Estado:** nuevo  
**Problema:** cuatro scripts con su versión de los mismos tres mensajes (`[OK]`, `[X]`, `[!]`), y dos lectores de la versión que no validan igual.  
**Impacto:** la salida de los scripts puede diferir entre sí; la versión se valida con dos criterios. Sin efecto en el release actual, porque `release.ps1` valida antes de tocar nada.  
**Evidencia:** lectura de los cuatro archivos.  
**Solución propuesta:** un `tools/common-output.ps1` con `Info/Ok/Warn/Die`, dot-sourced desde los cuatro; `Get-Version` de `common.ps1` como único lector de la versión, con el mismo patrón que `release.ps1`.  
**Criterio de aceptación:** un único lector de la versión y un único juego de mensajes; `verify.ps1` y `release.ps1 -DryRun` dan la misma salida de formato.

### AUD-131 · Un helper para «1 X / N Xs» en lugar de escribirlo a mano en unos 20 sitios
**Área:** Refactorización · **Tipo:** Propuesta · **Retorno:** Bajo · **Esfuerzo:** Bajo  
**Ubicación:** `src/Timonel/Dialogs/HistoryDialog.xaml.cs:15`, `src/Timonel/Pages/ProcessesPage.xaml.cs:344`, `src/Timonel/Pages/Programs/CataloguePage.xaml.cs:83`, `src/Timonel/Pages/Programs/InstalledPage.xaml.cs:73,91`, `src/Timonel/Pages/Cleanup/LargeFilesPage.xaml.cs:81`, `src/Timonel.Core/ViewModels/LargeFilesViewModel.cs:165`, `src/Timonel.Core/ViewModels/ConnectionsViewModel.cs:327-328,388`, `src/Timonel.Core/ViewModels/InstalledViewModel.cs:155`, `src/Timonel.Core/ViewModels/CatalogueViewModel.cs:185`, `src/Timonel.Core/ViewModels/ProcessesViewModel.cs:253-255`, `src/Timonel.Core/ViewModels/ProgramWorker.cs:189`, `src/Timonel.Core/Processes/ProcessDetail.cs:36`, `src/Timonel.Core/Programs/UpdateWatch.cs:38`.  
**Problema:** la misma decisión de singular o plural está escrita en unas veinte líneas, con las dos frases a mano. Hoy están bien (CONTEXT.md exige la concordancia y se cumple), así que es solo una forma de que no se olvide.  
**Solución propuesta:** `Texts.Count(int n, string singularEs, string singularEn, string pluralEs, string pluralEn)` o una sobrecarga que genere «N programas» a partir de la raíz.

### Área 10 · Redacción

### AUD-096 · «Arranque» significa dos cosas en la app, y el botón de Servicios usa el mismo nombre que la sección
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

### AUD-097 · La confirmación de borrar datos al desinstalar no nombra los cambios de servicios que se pueden deshacer
**Área:** Redacción · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `installer/installer.iss:78-79` (mensaje `DeleteData`), y su uso en `installer/installer.iss:58-61`.  
**Estado:** nuevo  
**Problema:** el texto dice «¿Borrar también tus ajustes y tus historiales de Timonel?» (ES) y «Delete your Timonel settings and history too?» (EN). Borra `%LocalAppData%\Timonel` entero (`installer.iss:58-61`), que incluye `services.json`: los cambios de tipo de inicio de servicios que Timonel puede deshacer desde Servicios (`AppServices.cs:66`, `ServicesViewModel.cs:133`, `ServiceChangesDialog`). Ninguno de los dos idiomas lo menciona. Los dos idiomas coinciden entre sí; el problema es lo que callan.  
**Impacto:** quien responde «sí» pierde la lista para deshacer esos cambios. Los servicios se quedan como los dejó Timonel (por ejemplo, Deshabilitado) y ya no se pueden revertir desde la app. Se pueden revertir a mano en `services.msc`, por lo que la consecuencia es acotada.  
**Evidencia:** `installer.iss:78-79` y `:58-61`; `AppServices.cs:66` (`services.json` con `ServiceChange`); `ServicesPage.xaml.cs` (botón «Deshacer cambios»).  
**Solución propuesta:** ES: «¿Borrar también tus ajustes, tus historiales y los cambios de servicios que podías deshacer desde Timonel?». EN: «Delete your settings, your history, and the service changes you could undo from Timonel?». Mantener `%n%nEstán en:%n%1`.  
**Criterio de aceptación:** el texto menciona los cambios de servicios en los dos idiomas; `installer/test.ps1` sigue pasando (el mensaje no se muestra en modo silencioso).

### Área 11 · Documentación

### AUD-098 · El README avisa de que un valor de la línea de comandos puede enseñarse como script, pero no de que además queda en `history.json`
**Área:** Documentación · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `README.md:53-56` («Lo que Timonel lee de tus procesos»). Lo que omite: `src/Timonel.Core/Processes/ProcessKiller.cs:75` y `:95`; `src/Timonel.Core/Processes/ProcessSnapshot.cs:44`; `src/Timonel.Core/Processes/CloseHistory.cs:24`; `src/Timonel/Shell/AppServices.cs:56`; `src/Timonel/Dialogs/HistoryDialog.xaml.cs:30-31`.  
**Estado:** nuevo  
**Problema:** el README dice: «La línea entera no se enseña ni se guarda, porque puede llevar claves. Una excepción que no se puede evitar: en `node --token abc server.js`, con una opción que Timonel no conoce y su valor aparte, se enseñaría `abc` como script.» El código guarda, en `history.json` y para cada cierre, la etiqueta del proceso (`ProcessSnapshot.Label`, que es «proyecto · script»). Con el caso del README, esa etiqueta incluye `abc`. Pasa siempre en los cierres en lote, con el atajo y con Auto-Kill; al cerrar a mano, solo si es un único proceso (`ProcessKiller.cs:33`). El diálogo «Historial de cierres» la muestra después por su nombre (`HistoryDialog.xaml.cs:30-31`, `record.Name`).  
**Impacto:** el valor que el README presenta como algo que solo se enseña queda escrito en texto plano en `%LocalAppData%\Timonel\history.json`, y sigue visible en el historial aunque el proceso ya no exista. El README no se contradice, porque habla de la línea entera; le falta decir esto. El historial guarda 200 entradas como mucho, no sale del equipo y se puede vaciar.  
**Evidencia:** lectura de `ProcessKiller.cs:33` (`name = first.Label`), `:75` (`new CloseRecord(…, name, …)`), `:95` (`new CloseRecord(…, process.Label, …)`), `CloseHistory.cs:24` (el registro) y `AppServices.cs:56` (archivo `history.json`). No se ejecutó: la traza es de lectura, con alta confianza porque no hay otra lectura posible del código.  
**Solución propuesta:** en `README.md:55-56`, decir dónde queda: «…se enseñaría `abc` como script, y ese nombre se guarda en `history.json`, que muestra «Historial de cierres». Con `--token=abc` no pasa.» Si el autor prefiere que el valor no se guarde, la corrección es de código (área 2; ver «Para otras áreas»), y el README se actualiza después.  
**Criterio de aceptación:** el README dice que el valor queda en `history.json` (o deja de ser cierto tras el cambio de código). Un revisor que lea el README sabe qué queda en disco.

**Verificación independiente:** rebajado de Medio a Bajo (muestra de los Medio de Haiku). El hecho es cierto, pero es una omisión y no una contradicción, exige una opción desconocida con el valor aparte y el dato no sale del perfil del usuario.

### AUD-099 · El README dice que, fuera de Programas, winget no se consulta, y el aviso de actualizaciones sí lo hace
**Área:** Documentación · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `README.md:60-62` («Lo que Timonel pide a internet»: «Lo demás lo hace winget, cuando usas Programas.»). Lo que contradice: `src/Timonel/Pages/SettingsPage.xaml:332` (texto de «Avisar de las actualizaciones»: «Pregunta a winget una vez al día…») y `src/Timonel/Shell/UpdateReminder.cs` (el reloj que lo lanza, también minimizado).  
**Estado:** nuevo  
**Problema:** con «Avisar de las actualizaciones» encendido, winget se consulta una vez al día aunque no se haya abierto Programas, y también con la ventana minimizada o en la bandeja.  
**Impacto:** una persona que confía en que winget solo habla cuando abre Programas no se espera esa consulta de fondo. Está apagado por defecto y la opción lo dice en Ajustes, así que la consecuencia es acotada.  
**Evidencia:** `SettingsPage.xaml:332`; `UpdateReminder.cs:32-36` (el temporizador llama a `watch.CheckAsync()` y a `app.CheckAutomaticallyAsync()`); `AppSettings.cs:80` (`NotifyUpdates`, por defecto `false`).  
**Solución propuesta:** en `README.md:62`: «Lo demás lo hace winget: cuando usas Programas, y una vez al día si enciendes «Avisar de las actualizaciones» en Ajustes.»  
**Criterio de aceptación:** el README nombra las dos vías por las que se consulta winget.

### AUD-100 · Las filas de los UI tests no dicen que las ventanas aparecen en el escritorio del usuario ni que el comando es seguro solo en Debug
**Área:** Documentación · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `README.md:92` («Lo mismo, y además abrir la app y recorrerla», para `.\verify.ps1 -Full`) y `README.md:93` («Ver las ventanas mientras corren los UI tests», para `dotnet test tests\Timonel.UiTests`).  
**Estado:** nuevo  
**Problema:**
- La fila 92 dice que `-Full` «abre la app y la recorre». `verify.ps1:5-7` dice que los UI tests corren en un escritorio aparte, «no se ven, no quitan el foco y no mueven el ratón». La app se abre, pero no se ve.
- La fila 93 no avisa de que, con la ventana visible, la app ocupa el escritorio y mueve el foco mientras corre. No avisa tampoco de que las protecciones de prueba (`TIMONEL_WINGET` y `TIMONEL_REGISTRY`) solo existen en Debug (`AppServices.cs:114`, `:127`, `:170`). `dotnet test` usa Debug por defecto, así que la fila es segura tal como está escrita. Pero con `-c Release` la app ignora esas variables y usaría el winget y el registro reales. El README no propone `-c Release`, y el riesgo viene de la configuración de quien lo lance: es el hallazgo AUD-023 (área 8). Este hallazgo es la falta de la advertencia en la documentación.  
**Impacto:** quien lee la fila 92 espera ver la app, y la fila 93 no le avisa de que mientras corren los tests no debe usar el equipo. Consecuencia baja, porque la fila por defecto es segura.  
**Evidencia:** `verify.ps1:5-7`; `AppServices.cs:114`, `:127`, `:170` (guardas `#if DEBUG`); `tools/run-hidden.ps1:6-7` (el escritorio aparte y «para ver las ventanas, se ejecuta sin este script»).  
**Solución propuesta:** `README.md:92`: «Lo mismo, y además los UI tests, en un escritorio aparte (no se ven las ventanas).» `README.md:93`: añadir: «Las ventanas aparecen en tu escritorio y mueven el foco mientras corren: no uses el equipo. Lánzalo en Debug (el por defecto): solo entonces usa un winget y un registro de prueba.»  
**Criterio de aceptación:** las dos filas dicen qué se ve y qué no, y la de la ventana advierte de Debug.

### AUD-101 · CONTEXT dice que el aviso de versiones nuevas está apagado en la práctica, pero viene encendido y corre minimizado
**Área:** Documentación · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `CONTEXT.md:85-87` («Las excepciones vienen apagadas: `DevelopmentWatch` (Auto-Kill y Zombie Finder) y `UpdateReminder`, que pregunta a winget una vez al día.»). Lo que contradice: `src/Timonel.Core/Storage/AppSettings.cs:33` (`CheckForNewVersion = true`); `src/Timonel/Shell/UpdateReminder.cs:51-55`; `src/Timonel.Core/ViewModels/AppUpdateViewModel.cs:47-49`. Y lo que dice CONTEXT en otro sitio: `CONTEXT.md:162` («Avisar de versiones nuevas viene encendido»).  
**Estado:** nuevo  
**Problema:** `UpdateReminder` se para solo si están apagados los dos avisos (`NotifyUpdates` y `CheckForNewVersion`). Con los valores por defecto, `CheckForNewVersion` está encendido, y el temporizador llama a `app.CheckAutomaticallyAsync()` cada hora, también con la ventana minimizada: consulta GitHub una vez al día. CONTEXT lo presenta como una excepción apagada y, en la misma sección, dice que está encendido.  
**Impacto:** quien mantiene el código (o usa CONTEXT para revisarlo) cree que no hay ninguna consulta de fondo por defecto, y no es así. Hace que una revisión de «nada trabaja minimizado» dé una conclusión falsa.  
**Evidencia:** `AppSettings.cs:33`; `UpdateReminder.cs:32-36` (`_timer.Tick` llama a `CheckAutomaticallyAsync`) y `:51-55`; `AppUpdateViewModel.cs:49` (sale si `!settings.CheckForNewVersion`).  
**Solución propuesta:** en `CONTEXT.md:86-87`: «Las excepciones apagadas por defecto son `DevelopmentWatch` (Auto-Kill y Zombie Finder) y la consulta de winget de `UpdateReminder` (`NotifyUpdates`). La consulta a GitHub de `UpdateReminder` (`CheckForNewVersion`) viene encendida y también corre minimizada: una vez al día.»  
**Criterio de aceptación:** CONTEXT no dice que `UpdateReminder` está apagado por defecto, y coincide con `AppSettings.cs:33`.

### AUD-102 · CONTEXT enumera menos archivos de datos y menos variables de entorno de las que usa el código
**Área:** Documentación · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `CONTEXT.md:17-19` (lista de datos en `%LocalAppData%\Timonel`, y `TIMONEL_DATA`); `CONTEXT.md:58` y `:83` (`TIMONEL_REGISTRY` y `TIMONEL_WINGET`). Lo que falta: `src/Timonel/Shell/AppServices.cs:148` (carpeta `update`), `:137` (`TIMONEL_TRAFFIC`, en `#if DEBUG` línea 136) y `:152` (`TIMONEL_RELEASES`, en `#if DEBUG` línea 149).  
**Estado:** nuevo  
**Problema:**
- La lista de datos omite la carpeta `update`, donde se guarda el instalador descargado de la actualización (`AppServices.cs:148`). Su problema (el archivo se queda cogido) está en AUD-036, y no se repite aquí; esto es solo que la carpeta no aparece en la lista.
- El código usa cinco variables `TIMONEL_*`: `TIMONEL_DATA`, `TIMONEL_REGISTRY`, `TIMONEL_WINGET`, `TIMONEL_TRAFFIC` y `TIMONEL_RELEASES`. CONTEXT documenta tres. Faltan `TIMONEL_TRAFFIC` (medidor de red de mentira) y `TIMONEL_RELEASES` (carpeta que hace de GitHub). Las dos solo existen en Debug.  
**Impacto:** quien prepara los UI tests o una prueba propia no sabe que hay dos hooks más, y puede pensar que la red de la app no se puede simular. Sin consecuencia en el uso normal.  
**Evidencia:** `grep -rhoE "TIMONEL_[A-Z_]+" src tests` (las cinco variables, con su número de apariciones); `AppServices.cs:136-137`, `:148-152`.  
**Solución propuesta:** en `CONTEXT.md:17-19`, añadir «y la carpeta `update` (la descarga de una versión nueva)». En `CONTEXT.md:58` o en una línea nueva: «Los UI tests usan además `TIMONEL_TRAFFIC` (medidor de red de prueba) y `TIMONEL_RELEASES` (carpeta que hace de GitHub); las cuatro variables de prueba solo existen en Debug.»  
**Criterio de aceptación:** CONTEXT lista las cinco variables y la carpeta `update`, con la nota de Debug.

### AUD-103 · El comentario de `CrashLog` dice que nunca sobrescribe, y el código reescribe el archivo al pasar de 256 KB
**Área:** Documentación · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `src/Timonel/Shell/CrashLog.cs:6` (`/// … Añade; nunca sobrescribe.`). Lo que contradice: `CrashLog.cs:9` (`MaxBytes = 256 * 1024`), `:22-27` (si el archivo pasa de ese tamaño, lo reescribe con la mitad más reciente).  
**Estado:** nuevo  
**Problema:** el propio método, dos líneas más abajo, dice «Se conserva la mitad más reciente». Son dos comentarios que no se pueden leer a la vez.  
**Impacto:** quien revisa la política de registros de fallos cree que el archivo solo crece. Al pasar de 256 KB se pierde la mitad más antigua sin aviso. Consecuencia baja: el registro es de diagnóstico y el tamaño está limitado a propósito.  
**Evidencia:** `CrashLog.cs:6`, `:9`, `:22-27`.  
**Solución propuesta:** `CrashLog.cs:6`: «/// Registro de fallos no controlados, en <c>%LocalAppData%\Timonel\crash.log</c>. Añade; si pasa de 256 KB, conserva solo la mitad más reciente.»  
**Criterio de aceptación:** el resumen de la clase dice lo mismo que el código.

### AUD-104 · Quien tiene un fallo no sabe dónde avisar ni qué archivo mirar
**Área:** Documentación · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `README.md` (no contiene ningún enlace a incidencias ni menciona el registro de fallos). Existen: `installer/installer.iss:43` (`AppSupportURL={#Url}/issues`), `src/Timonel/Shell/CrashLog.cs:6` y `:13` (`%LocalAppData%\Timonel\crash.log`).  
**Estado:** nuevo  
**Problema:** el instalador enlaza «Soporte» a las incidencias de GitHub, y la app guarda los fallos no controlados en `crash.log`, pero el README no dice ninguna de las dos cosas. Quien llega desde el README no sabe dónde avisar de un error ni qué adjuntar.  
**Impacto:** los fallos llegan menos, o llegan sin el registro que los explica. Consecuencia de soporte, no de uso.  
**Evidencia:** `installer.iss:43`; `CrashLog.cs:6`, `:13`; búsqueda de `issues`, `crash.log` y «incidencia» en `README.md`: sin resultados.  
**Solución propuesta:** en el README, después de «Instalar» o al final de «Desarrollo», una sección corta: «**Si algo falla.** Avisa en las [incidencias de GitHub](https://github.com/xfiberex/Timonel/issues). Si Timonel se cierra solo, el detalle está en `%LocalAppData%\Timonel\crash.log`; adjúntalo a la incidencia, sin líneas que no quieras compartir. Los problemas de seguridad se tratan aparte (ver el área 12 de la auditoría).» Quitar la última frase cuando el área 12 tenga su propia pauta publicada.  
**Criterio de aceptación:** el README enlaza las incidencias y nombra `crash.log`.

### AUD-105 · El README no explica cómo desinstalar, dónde quedan los datos ni cómo actualizar desde dentro
**Área:** Documentación · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `README.md:64-74` («Instalar»), sin sección de desinstalación ni de datos. Lo que existe y no se dice: `installer/installer.iss:78-79` (el desinstalador pregunta si se borran los ajustes y los historiales), `installer.iss:58-61` (la carpeta de datos está en `%LocalAppData%\Timonel`), `src/Timonel/Pages/SettingsPage.xaml:371-376` (botones «Buscar versión nueva» y «Actualizar» en Ajustes → Acerca de).  
**Estado:** nuevo  
**Problema:** el README explica cómo instalar y no cómo quitar ni cómo actualizar. Tampoco dice que los datos (ajustes, historiales, lista de cierres, `crash.log`) quedan en `%LocalAppData%\Timonel` al desinstalar, salvo que se confirme el borrado.  
**Impacto:** quien quiere quitar Timonel no sabe si quedan rastros, y quien quiere actualizar puede volver a la página de descargas en lugar de usar el botón de la app. Consecuencia baja: el desinstalador ya pregunta, y el botón está en la app.  
**Evidencia:** `installer.iss:78-79` y `:58-61`; `SettingsPage.xaml:371-376`; el README no contiene «desinstal», «datos», «actualizar» ni «Ajustes → Acerca de» en las secciones de instalación.  
**Solución propuesta:** tres frases bajo «Instalar»: «**Actualizar.** En Ajustes, «Buscar versión nueva» y «Actualizar»: Timonel descarga la versión, la comprueba y se reabre. **Desinstalar.** Desde Aplicaciones de Windows, como cualquier programa; el desinstalador pregunta si se borran también tus ajustes e historiales, que están en `%LocalAppData%\Timonel`.»  
**Criterio de aceptación:** el README dice cómo actualizar, cómo desinstalar y dónde quedan los datos.

### AUD-106 · Dos frases del README no dicen lo que hace la app: el idioma se aplica al reabrir, y la lista guardada lleva también el nombre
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

### Área 12 · DevOps

### AUD-028 · Una actualización interrumpida deja sin app, y el instalador puede negarse a repararla
**Área:** DevOps · **Severidad:** Medio · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `installer/installer.iss:84-86` y `installer/installer.iss:179-180`  
**Estado:** nuevo (anotado sin verificar en el área 7)  
**Problema:** se vacía la carpeta antes de copiar, y lo único que identifica la carpeta como propia es que exista `Timonel.exe`:

```
[InstallDelete]
Type: filesandordirs; Name: "{app}\*"
...
if DirExists(Folder) and HasEntries(Folder) and not FileExists(AddBackslash(Folder) + '{#Exe}') then
  Result := FmtMessage(CustomMessage('ForeignFolder'), [Folder])
```

Lo que borra `[InstallDelete]` no vuelve con la marcha atrás de Inno Setup.  
**Impacto:** si la copia falla o se corta (apagado, corte de luz, disco lleno, archivo retenido por un antivirus u otro proceso y el usuario cancela), la versión anterior ya no está. Si además quedan archivos sin `Timonel.exe` (por ejemplo, tras un apagado a mitad de copia, sin marcha atrás), al volver a ejecutar el instalador responde que la carpeta «no es de Timonel» y no sigue. El desinstalador anterior también se borró con `{app}\*`, así que la persona tiene que eliminar a mano una carpeta de Program Files. Los ajustes no se pierden. La probabilidad es baja; la salida, mala para un usuario corriente.  
**Evidencia:** lectura del script. La guarda no tiene ninguna otra condición (ni registro de desinstalación ni marca). El área 2 ya anotó que es «solo por nombre de archivo» (E-58). No se ha provocado el corte.  
**Solución propuesta:** reconocer también como propia la carpeta de una instalación registrada, por ejemplo comparando `{app}` con `InstallLocation` de `HKLM\...\Uninstall\{2C9E7A64-58D1-4B7F-8E3A-91F4D0B6C573}_is1`, o la carpeta por defecto `{autopf}\Timonel`; la negativa queda para las rutas puestas con `/DIR=`. Opcional y de más trabajo: copiar primero y borrar después solo lo que sobra.  
**Criterio de aceptación:** `installer/test.ps1` borra `Timonel.exe` dejando el resto, vuelve a instalar y el instalador termina con código 0; el caso de la carpeta ajena sigue fallando.

### AUD-029 · Lo que se publica puede no corresponder al commit de la etiqueta
**Área:** DevOps · **Severidad:** Medio · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `release.ps1:158`, `release.ps1:232`, `release.ps1:237-243`  
**Estado:** nuevo  
**Problema:** dos huecos con la misma causa (no se comprueba qué entra en el commit etiquetado):
1. El árbol limpio se mira en la línea 158. Después pasan varios minutos (`verify.ps1 -Full` tarda unos 4, línea base) y el instalador se compila desde el árbol de trabajo. `git add -u` mete en `release: vX.Y.Z` cualquier cambio rastreado hecho entretanto, y un `.cs` nuevo sin rastrear se compila (el SDK lo recoge) pero no se commitea.
2. El resultado de `git add` no se mira:

```powershell
& git add -u 2>&1 | Out-Null
& git diff --cached --quiet
if ($LASTEXITCODE -ne 0) { & git commit ... }
$isCommitted = $true
```

Si `git add` falla (un `index.lock` tomado por un editor o por otra herramienta), no hay nada preparado, se da por commiteado y la etiqueta, el push y el release salen sobre el commit anterior, sin la versión nueva.  
**Impacto:** con un solo desarrollador que sigue editando, o con un agente trabajando en el repositorio mientras corre el corte, se publicaría código sin probar o un binario que no sale de la etiqueta (la GPL ofrece ese código como su fuente). El caso 2 es raro.  
**Evidencia:** lectura; no hay ningún `git status` ni comprobación de `HEAD` entre la línea 192 y la 251, ni de `$LASTEXITCODE` tras la 237.  
**Solución propuesta:** tras las pruebas y antes de tocar archivos, repetir `git status --porcelain` y comprobar que `HEAD` sigue siendo `$head`; antes del commit, exigir que `git status --porcelain` solo liste `Directory.Build.props` y los dos CHANGELOG, y añadir esos tres por su ruta comprobando `$LASTEXITCODE`. Más robusto: compilar el instalador desde un `git worktree` del commit.  
**Criterio de aceptación:** modificar o crear un `.cs` durante las pruebas detiene el corte antes del commit; con `.git/index.lock` presente no se crea etiqueta.

### AUD-107 · Si falla el push, el corte no se puede retomar con el script y el aviso no dice cómo terminarlo
**Área:** DevOps · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `release.ps1:256` (con `release.ps1:163` y `release.ps1:259-261`)  
**Estado:** nuevo  
**Problema:** `Die "... git push --atomic origin main $tag, y después el release a mano."`. Repetir el script aborta en la línea 163 («La etiqueta ya existe»), y las notas todavía no se han escrito a disco (línea 260), así que el release «a mano» obliga a recomponerlas con los dos títulos que la app espera. No hay `-ResumeRelease`.  
**Impacto:** un fallo de red o de credenciales justo en el push deja el corte a medias. Se arregla (borrando la etiqueta local y repitiendo, o a mano), pero con riesgo de publicar notas mal cortadas.  
**Evidencia:** lectura del orden de las líneas 163, 251-261.  
**Solución propuesta:** escribir `$notesFile` antes del push e imprimir el comando completo como en la línea 263; o un `-ResumeRelease` que acepte la etiqueta existente si apunta a `HEAD` y solo haga push y release.  
**Criterio de aceptación:** con el remoto inaccesible en el push, el mensaje ofrece un camino que termina el release sin editar nada a mano.

### AUD-108 · Requisitos del instalador comprobados tarde y script sin modo estricto
**Área:** DevOps · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `release.ps1:145-175`; `installer/common.ps1:34`; `installer/test.ps1:15`; `release.ps1:54`  
**Estado:** nuevo  
**Problema:** la falta de Inno Setup y un Timonel abierto (también en la bandeja, que es su uso normal) se descubren en el ensayo del instalador, después de `verify.ps1 -Full`. No hay `Set-StrictMode`, así que una variable mal escrita en este script vale `$null` en silencio.  
**Impacto:** varios minutos perdidos por corte fallido. No deja nada a medias.  
**Evidencia:** la sección «Comprobaciones» no busca `ISCC.exe` ni el proceso `Timonel`.  
**Solución propuesta:** mover la búsqueda de `ISCC.exe` a una función de `common.ps1` y llamarla junto con `Get-Process Timonel` en el paso 1; añadir `Set-StrictMode -Version Latest` y probar con `-DryRun`.  
**Criterio de aceptación:** con Timonel abierto, `-DryRun` aborta en segundos.

### AUD-109 · `crash.log` no dice la versión y no recoge los fallos de hilos secundarios
**Área:** DevOps · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `src/Timonel/Shell/CrashLog.cs:30`; `src/Timonel/App.xaml.cs:38`; `src/Timonel/Program.cs:39`; `installer/common.ps1:14` (`-p:DebugType=none`)  
**Estado:** nuevo (relacionado con AUD-120, que cubre `UnobservedTaskException`)  
**Problema:** cada entrada lleva fecha, origen y excepción, pero no la versión de Timonel ni la de Windows. El archivo es acumulativo y la app se actualiza sola, así que mezcla versiones. Solo se enganchan el manejador de XAML y el `try` de `Main`; no hay `AppDomain.CurrentDomain.UnhandledException`, que cubriría una excepción en un hilo propio o del grupo de hilos. Además se publica sin símbolos, así que la pila sale sin números de línea.  
**Impacto:** `crash.log` es lo único que un usuario puede mandar (no hay telemetría). Puede faltar el fallo, o no saberse de qué versión es. La versión sí se ve en Ajustes.  
**Evidencia:** búsqueda de `UnhandledException` en `src/` (solo `App.xaml.cs:38` y el código generado).  
**Solución propuesta:** añadir versión y `Environment.OSVersion` a la línea de cabecera; enganchar `AppDomain.CurrentDomain.UnhandledException` en `Program.Main`; valorar `DebugType=embedded` en la publicación (pone números de línea; las rutas de compilación se neutralizan con `ContinuousIntegrationBuild=true`).  
**Criterio de aceptación:** una excepción lanzada en un `new Thread` de una compilación de prueba deja una entrada en `crash.log` con la versión.

### AUD-110 · En Windows ARM64 el instalador busca .NET en la carpeta de otra arquitectura
**Área:** DevOps · **Severidad:** Bajo · **Confianza:** Media · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `installer/installer.iss:55` y `installer/installer.iss:142`  
**Estado:** nuevo  
**Problema:** `ArchitecturesAllowed=x64compatible` admite Windows 11 ARM64, donde el runtime x64 se instala en `Program Files\dotnet\x64\` y `Program Files\dotnet\` contiene el ARM64. `HasDotNet` mira `{commonpf64}\dotnet\shared\Microsoft.NETCore.App\11.*`.  
**Impacto:** con el .NET 11 ARM64 instalado, el instalador da por bueno el requisito y la app x64 no arranca (Windows ofrece descargar el runtime, así que se puede resolver). Sin él, descarga el x64 en cada actualización porque nunca lo encuentra.  
**Evidencia:** lectura y disposición documentada de .NET en ARM64. No se ha probado en un equipo ARM64; eso lo confirmaría.  
**Solución propuesta:** si `IsArm64`, mirar `{commonpf64}\dotnet\x64\shared\...`; o limitar a `x64os` si ARM64 no se quiere admitir.  
**Criterio de aceptación:** en ARM64 con solo el runtime ARM64, el instalador descarga el x64 y la app abre; una segunda instalación no lo descarga.

### AUD-111 · El formato de `.editorconfig` (finales de línea, sangrado) no lo comprueba nadie
**Área:** DevOps · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo  
**Ubicación:** `.editorconfig:1,7`; `verify.ps1:24-25`; `.gitattributes:1`  
**Estado:** nuevo  
**Problema:** la cabecera dice que `verify.ps1` hace cumplir las convenciones con `dotnet format`, pero solo ejecuta `format style` y `format analyzers`, no `format whitespace`. Con `end_of_line = crlf`, 18 archivos `.cs` están con LF en el árbol (`git ls-files --eol`, `w/lf`). `.gitattributes` solo dice `* text=auto`, así que los finales de línea dependen del `core.autocrlf` de cada equipo.  
**Impacto:** diferencias de formato entre los dos equipos sin que nada avise. Sin efecto en el binario.  
**Evidencia:** `git ls-files --eol`: 228 `w/crlf`, 18 `w/lf`.  
**Solución propuesta:** `* text=auto eol=crlf` en `.gitattributes`, renormalizar y añadir `dotnet format whitespace --verify-no-changes` a `verify.ps1`.  
**Criterio de aceptación:** un `.cs` con LF o sangrado con tabuladores hace fallar `verify.ps1`.

### AUD-123 · Publicar como borrador, comprobar y luego hacer pública; retirar sin borrar
**Área:** DevOps · **Tipo:** Propuesta · **Retorno:** Medio · **Esfuerzo:** Bajo  
**Ubicación:** `release.ps1:19-20`, `release.ps1:137`, `release.ps1:261-268`  
**Problema:** la versión es la última, y las copias la ven, antes de que se compruebe lo subido. Ante una versión mala, la instrucción es publicar X.Y.Z+1 y borrar la mala; mientras se prepara la corrección (con las pruebas completas) la mala sigue ofreciéndose.  
**Impacto:** `gh release create --draft`, comprobar los archivos y `gh release edit --draft=false` evita exponer un release mal subido. Para una mala ya publicada, el primer paso puede ser `gh release edit vX.Y.Z --prerelease`: `releases/latest` deja de ofrecerla al momento y se conservan archivos y notas. Quien ya actualizó solo se arregla con una versión mayor (regla vigente). Conviene dejar escrito también que, si la versión mala no llega a arrancar, no puede actualizarse sola y hay que descargar la corregida a mano.

### AUD-124 · Un camino visible para avisar de un problema
**Área:** DevOps · **Tipo:** Propuesta · **Retorno:** Medio · **Esfuerzo:** Bajo  
**Ubicación:** `src/Timonel/Pages/SettingsPage.xaml:376-388`; `README.md`  
**Problema:** Ajustes enlaza el código y las novedades, pero no «Informar de un problema»; el README no dice qué adjuntar ni hay plantilla de incidencia ni `SECURITY.md`. El instalador sí registra `/issues` (`installer.iss:43`).  
**Impacto:** un enlace a `/issues/new`, un botón que abra la carpeta de datos (para adjuntar `crash.log`, avisando de que puede contener rutas con el nombre de usuario) y una vía privada para fallos de seguridad.

### AUD-132 · Un flujo mínimo de GitHub Actions como segunda red
**Área:** DevOps · **Tipo:** Propuesta · **Retorno:** Bajo · **Esfuerzo:** Bajo  
**Ubicación:** `.github/` (solo `FUNDING.yml`)  
**Problema:** la falta de CI no es un defecto aquí: `release.ps1` obliga a `verify.ps1 -Full` (o a un `-DryRun` del mismo commit), así que nada sin verificar llega a los usuarios por ese camino. Lo que se escapa es un `push` a `main` sin verificar, que se descubriría en el otro equipo o en el siguiente corte, y algo que solo funcione por el estado de un equipo (SDK, paquetes en caché).  
**Solución propuesta:** `push` a `main`, `runs-on: windows-latest`, `permissions: contents: read`, dos acciones (`actions/checkout` y `actions/setup-dotnet` con `global-json-file: global.json`) fijadas por SHA completo, y `.\verify.ps1` sin `-Full`. Los SHA hay que tomarlos de las etiquetas vigentes al escribirlo; no se ponen aquí porque no se consultó la red. Antes, comprobar que las unitarias de `Native` pasan en un corredor sin GPU ni los permisos de este equipo.

### AUD-133 · Dejar igual la cadena de herramientas en los dos equipos
**Área:** DevOps · **Tipo:** Propuesta · **Retorno:** Bajo · **Esfuerzo:** Bajo  
**Ubicación:** `global.json:3-4`; `installer/common.ps1:32-36`; `Directory.Build.props`  
**Problema:** `latestFeature` permite que cada equipo compile con una banda del SDK distinta (con `-warnaserror`, una puede fallar y otra no), e Inno Setup se toma de donde esté sin mirar su versión. No hay `ContinuousIntegrationBuild`.  
**Impacto:** pasar a `latestPatch` sobre la banda que se use (o aceptar la diferencia a sabiendas), comprobar una versión mínima de `ISCC.exe` y activar `ContinuousIntegrationBuild` solo en la publicación. El archivo de bloqueo ya es AUD-041, y la versión fija de .NET en el instalador, AUD-115.

## 4. Orden de ataque recomendado

1. **AUD-001, primera mitad.** Dos líneas en el `.csproj` cierran dos de las tres vías del único Alto. La segunda mitad pide decidir antes AUD-113.
2. **Lo que pierde datos y se arregla en poco:** AUD-019, AUD-021, AUD-018, AUD-017, AUD-006 y AUD-004. Todos de esfuerzo Bajo.
3. **Antes de volver a publicar:** AUD-028, AUD-029 y AUD-027. Afectan a cómo se corta y se instala una versión.
4. **La red de pruebas:** AUD-023 primero, porque evita que una orden mal escrita actúe sobre el equipo real; después AUD-024, AUD-025 y AUD-026.
5. **Lo que falla en el uso normal de Programas:** AUD-002, AUD-022, AUD-020, AUD-003 y AUD-005.
6. **Memoria:** AUD-008, empezando por el volcado que dice cuál es la causa, y AUD-007.
7. **Acceso:** AUD-010 (de esfuerzo Bajo), AUD-009, AUD-011, AUD-012 y AUD-013.
8. **Ventana estrecha:** AUD-014, AUD-015 y AUD-016 juntos; tocan las mismas cabeceras.

Los Bajo se cierran mejor junto al archivo que toquen que en una tanda propia.

## 5. Puntos fuertes

- **Lo elevado desconfía de quien lo llama.** Un solo `Parse` por encargo, con número de argumentos exacto y expresiones ancladas; vuelve a comprobar el PID, la hora de arranque, los críticos y los servicios; el lote aprobado no se puede ampliar.
- **Las tuberías** solo aceptan al usuario actual, a una instancia y con nombre aleatorio, y el proceso elevado no se deja suplantar.
- **La actualización propia** exige la dirección exacta, comprueba el SHA-256 sobre el archivo que tiene cogido y nunca ofrece una versión anterior.
- **Core no puede depender de Windows** porque lo impide el compilador, y la lógica delicada está ahí, con pruebas.
- **Las pruebas** usan tuberías, procesos y códigos de salida reales sin pedir permisos, relojes inyectados y un escritorio aparte para no molestar.
- **Limpieza y restos** no siguen enlaces, no marcan los restos de antemano y mandan a la papelera lo que no es rehacible.
- **Sin controles sin nombre** para un lector de pantalla en ninguna de las pantallas recorridas, y sin colores fijos en la interfaz.
- **`CONTEXT.md`** cuenta el porqué de cada decisión: esta auditoría pudo descartar propuestas gracias a él.
- **`release.ps1`** exige rama, árbol limpio y etiqueta nueva, y comprueba lo publicado.
- **Sin código muerto** en producción ni `TODO` olvidados.

## 6. Descartados tras verificación

| Propuesto | Por qué se descarta | Evidencia |
|---|---|---|
| Los botones «Quitar» y «Mostrar» dentro de las listas de Protegidos y Actualizaciones ocultas podrían no alcanzarse con el teclado (habría sido Alto) | Con <kbd>Tab</kbd> se llega de la fila a su botón en los dos diálogos | `evidencias/dialogos/recorrido.log` |
| Conexiones y Procesos concilian sus filas de forma distinta y podrían perder la selección | Son dos soluciones a propósito y las dos la conservan: en Procesos se restaura por programa, en Conexiones se mueve la misma fila | `src/Timonel/Pages/ProcessesPage.xaml.cs:167`, `src/Timonel.Core/ViewModels/ConnectionsViewModel.cs:422` |
| «No se pudo con X» no sería español natural | «Poder con» es uso correcto; es cuestión de gusto | `src/Timonel.Core/ViewModels/ProgramWorker.cs:186` |
| `CONTEXT.md` diría que la app entera corre como administrador | La frase es exacta: el mismo ejecutable se vuelve a abrir como administrador para un encargo, y la línea 44 aclara que la app corre como el usuario | `CONTEXT.md:44`, `CONTEXT.md:104` |
| Al registro de cambios de la 0.1.0 le faltarían funciones | Es la primera versión y resume por secciones; no hay ningún cambio respecto a otra que falte | `CHANGELOG.md:28` |
| Auto-Kill podría cerrar procesos por una lectura de CPU falseada | Solo mira la memoria | `src/Timonel.Core/Processes/AutoKill.cs` |

## 7. Hipótesis por verificar

Sospechas razonables sin prueba suficiente. El detalle está en el archivo de cada área, en `trabajo/hallazgos/`.

| Hipótesis | Qué haría falta |
|---|---|
| El proceso elevado escribe `crash.log` en una carpeta del usuario, y un enlace podría desviar la escritura | Encontrar un fallo que se pueda provocar desde fuera en un modo elevado |
| El instalador elevado ejecuta .NET desde `{tmp}` y se ejecuta a sí mismo desde `%LocalAppData%` | Mirar permisos y carga de DLL con Process Monitor en una máquina desechable |
| winget elevado deja instaladores en el `TEMP` del usuario | Observarlo con el permiso único encendido |
| `DelTree` del desinstalador podría seguir una unión en `%LocalAppData%\Timonel` | Probarlo en una máquina desechable |
| Timonel abierto a mano como administrador: Limpieza podría borrar por una ruta cambiada, y el permiso único deja de ofrecerse | Decidir si ese uso se admite |
| Un nombre de programa con saltos de línea podría inyectar filas en Instalados | Una clave de desinstalación de prueba |
| Un proceso hijo de winget que retiene la salida dejaría a Timonel esperando | Un instalador que abra su programa al acabar |
| Una salida de winget que ya no sea una tabla se leería como «Todo está al día» | Una versión de winget que cambie el formato |
| Salir con un instalador en marcha: qué hace winget con la tubería rota | Probarlo con un programa de prueba |
| Una carpeta temporal leída a medias podría darse por abandonada | Provocarlo en una carpeta de prueba |
| Al reanudar tras suspender, Zombie Finder podría contar ese tiempo como inactividad | Suspender con la ventana a la vista |
| Una excepción en un `async void` podría no llegar a `crash.log` | Forzarla en una compilación de prueba |
| Un proceso que ya se está cerrando podría tomarse por «acceso denegado» y pedir permiso sin necesidad | Cerrar varias veces un programa con muchos hijos |
| Los `InfoBar` de resultado podrían no anunciarse, por tener `Visibility` enlazada a `IsOpen` | Probar con Narrador |
| Con el modo de examen de Narrador, las filas podrían cambiar bajo el cursor | Probar con Narrador |
| Una vista previa de .NET 11 haría creer al instalador que ya está | Una máquina con solo una vista previa |
| Al desinstalar con otra cuenta de administrador, quedarían los datos del usuario real | Probarlo con dos cuentas |
| El registro de cambios de la 0.2.0 cuenta mal qué provocaba el fallo de Conexiones | Reproducirlo con ratón y con teclado |

## 8. Re-auditoría

No aplica: es la primera. Todos los hallazgos son nuevos.

## 9. Línea base y herramientas

| Comprobación | Resultado |
|---|---|
| `verify.ps1 -Full` | Correcta en 253 s, código 0 |
| Compilación | 0 advertencias, 0 errores |
| Estilo y analizadores | Sin diferencias |
| Pruebas unitarias | 512 pasan, 0 fallan, 0 omitidas (5 s) |
| Pruebas de interfaz | 57 pasan, 0 fallan, 0 omitidas (cuatro grupos a la vez) |
| Dependencias vulnerables | Ninguna |
| Paquetes | `xunit` 2.9.3 obsoleto en favor de `xunit.v3`; `Microsoft.NET.Test.Sdk` 18.12.0 → 18.13.0 |
| Secretos en el historial | Ninguno (patrones propios sobre los 36 commits) |
| `measure.ps1 -Seconds 8` | 96,0 MB publicados; 924 ms hasta la ventana; de 71,4 a 103,7 MB según la sección; minimizada, 93,9 MB y 0,01 % de CPU |
| Cobertura | No se mide: el proyecto no tiene recolector |

Herramientas: .NET SDK 11.0.101, git 2.56.1, winget 1.30.320 (solo consultas), UI Automation de Windows. Las mediciones son de laboratorio, en el equipo de sobremesa (Ryzen 7 5800XT, 32 GB, 1920×1080 al 100 %).

## 10. Zonas no cubiertas

| Qué | Por qué | Qué haría falta |
|---|---|---|
| Todo lo que exige aceptar un permiso de administrador: servicios, cierre elevado, lote de winget y medir la red | Quedó fuera de lo acordado | La lista manual que propone AUD-114 |
| La mitad elevada de AUD-001 | Exige una variable de usuario y aceptar un permiso | La prueba inocua descrita en el hallazgo, con permiso del usuario |
| Instalar en un Windows limpio, actualizar desde la 0.3.0 publicada, cortar una actualización y ARM64 | `installer/test.ps1` quedó fuera y no hay otras máquinas | Una máquina virtual desechable |
| Conexiones en pantalla | Se recorrió y se vio en el tema oscuro, pero sus capturas se borraron porque enseñaban direcciones reales | Datos de mentira para esa sección |
| Escala del 150 y 200 %, texto grande, alto contraste, ventana maximizada y Narrador | Cambian ajustes de Windows que no se acordaron, o necesitan a una persona escuchando | Una sesión manual corta |
| El equipo portátil (Ryzen 3, 7,2 GB) | La auditoría se hizo en el de sobremesa | `measure.ps1` y `trabajo/recorrido.ps1` allí |
| La cuenta y el repositorio en GitHub: verificación en dos pasos, protección de `main` | No se consultó GitHub | Revisarlo en la web |
| Secretos con una herramienta dedicada | `gitleaks` no está instalado y se acordó no instalarlo | Instalarlo; analiza en local |
| Legal (13) | Opcional y fuera del alcance | Incluirla, indicando la jurisdicción |

De las características de ISO/IEC 25010:2023, la compatibilidad con otras versiones de Windows (19041 y ARM64) y la seguridad de las personas (*safety*, que aquí no aplica) son las que no se han comprobado en ejecución.

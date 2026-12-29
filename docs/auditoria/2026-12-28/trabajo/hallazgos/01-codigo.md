# Área 1 · Código · hallazgos provisionales

## Resumen y cobertura

Commit bf33003, `src/` entero, profundidad exhaustiva, revisión estática. 9 hallazgos: 0 críticos, 0 altos, 4 medios, 5 bajos. 1 propuesta. Ninguno repite los de las áreas 2, 3, 5, 7, 8 y 12.

Pistas pendientes:

| Pista | Veredicto |
|---|---|
| a. `LargeFiles.IsFromProgram` fuera de la carpeta del usuario | Confirmada: P-01-03 (Medio) |
| b. `TrackPopupMenu` declarado como `nuint` | Declaración errónea confirmada, sin efecto observable esperado en x64/ARM64: P-01-09 (Bajo) |
| c. Dos temporizadores sobre el mismo `ProcessMonitor` | Confirmada en parte: porcentajes de CPU imprecisos (P-01-06, Bajo). Zombie Finder, riesgo marginal, incluido ahí. Auto-Kill no se ve afectado (solo mira memoria, `AutoKill.cs:20-23`). El `Pause()` al salir de Procesos no causa fallo |

Herramientas ejecutadas:
- Skill `winui:winui-code-review`, solo como lista de comprobación (MVVM, enlaces, hilos). No salió ningún hallazgo de ella: los `x:Bind` sin `Mode` apuntan a valores que no cambian mientras la fila vive.
- `winget` v1.30.320, solo consultas (`list`, `search`, `upgrade` sin identificador, `pin list`), con la salida redirigida. No se instaló ni actualizó nada. Los archivos temporales con esas salidas se borraron.
- No se compiló ni se ejecutó la app. Línea base: compilación y analizadores en verde, 512 unitarias y 57 de interfaz.

## Hallazgos

### P-01-01 · La lista de programas pierde el origen cuando nada tiene actualización, y no deja exportar
**Área:** Código · **Severidad:** Medio · **Confianza:** Alta · **Verificación:** estática, ejecución (salida real de winget, no de la app) · **Esfuerzo:** Bajo
**Ubicación:** `src/Timonel.Core/Programs/Winget.cs:144`; efecto en `src/Timonel.Core/Programs/ProgramList.cs:30` y `src/Timonel/Pages/Programs/InstalledPage.xaml.cs` (`UpdateButtons`, `ExportButton.IsEnabled`)
**Estado:** nuevo
**Problema:** `winget list` no escribe las columnas vacías. Si ninguno de los programas listados tiene versión disponible, la tabla es `Nombre, Id, Versión, Origen` (4 columnas) y el origen queda en `Cells[3]`, pero se lee así: `r.Cells.Length > 4 ? r.Cells[4] : ""`. Todos quedan con `Source = ""`.
**Impacto:** en un equipo con todo al día (por ejemplo, tras «Actualizar todo»), `CanCarry` devuelve `false` para todos: `ToExport()` sale vacío y «Exportar» aparece desactivado sin explicación. Si hubiera algún programa pendiente en la lista, funciona; por eso es Medio y no Alto.
**Evidencia:** con winget 1.30.320, la lista completa de este equipo da la cabecera `Nombre Id Versión Disponible Origen`; `winget list --id <programa sin actualización> --exact` da `Nombre Id Versión Origen`. La prueba `tests/Timonel.Tests/CatalogueTests.cs:62` (`..._AndAnEmptyAvailableColumn`) usa una cabecera que conserva «Disponible», así que no cubre el caso.
**Solución propuesta:** no fijar la posición. El origen es la última columna cuando hay 4 o más y su valor es `winget` o `msstore` (con 4 columnas, distinguirlo así de «Disponible» cuando no hay origen):
`string source = r.Cells.Length > 3 && r.Cells[^1] is "winget" or "msstore" ? r.Cells[^1] : "";`
**Criterio de aceptación:** una prueba con la tabla de 4 columnas devuelve `Source == "winget"` y `ToExport()` incluye el programa.

### P-01-02 · Los nombres con caracteres anchos (chino, japonés, coreano) desplazan el corte de las tablas de winget
**Área:** Código · **Severidad:** Medio · **Confianza:** Alta · **Verificación:** estática, ejecución (salida real de winget) · **Esfuerzo:** Medio
**Ubicación:** `src/Timonel.Core/Programs/WingetTable.cs:53` (`Cut`); afectados `Winget.cs:131` (`ParseSearch`) y `Winget.cs:143-144` (`ParseInstalled`)
**Estado:** nuevo
**Problema:** winget rellena las columnas por ancho en pantalla (un carácter ancho ocupa 2), y `Cut` corta por índice de carácter. Cada carácter ancho adelanta un puesto todo lo que viene detrás. `ParseUpdates` tiene un segundo intento por dobles espacios (`Winget.cs:117`); `ParseSearch` y `ParseInstalled` no.
**Impacto:** al buscar `微信`, las filas con nombre ancho dan celdas como `[企业微信        Tenc][ent.WeCom          5.0.]`: el Id lleva un espacio y `ParseSearch` descarta la fila sin avisar. Las que tienen caracteres anchos en la columna de coincidencia salen con el origen cortado: la de `Tencent.WeChat` queda con origen `nget`, se enseña así e instalarla llamaría a `--source nget`. En «Instalados», un programa con nombre ancho sale con Id y versión mezclados (se admiten espacios en el Id), así que desinstalarlo o exportarlo falla.
**Evidencia:** `winget search --query 微信` real, cortado con las posiciones de la cabecera (0, 16, 39, 53, 69): las cinco filas de Tencent y Wondershare salen mal. No hay ninguna prueba con caracteres anchos en `tests/`.
**Solución propuesta:** cortar por columnas de pantalla: recorrer la línea sumando 2 por cada carácter East Asian Wide/Fullwidth (y 0 por los combinantes) y usar esa posición, también para la cabecera.
**Criterio de aceptación:** una prueba con esa salida real devuelve `Tencent.WeCom` con origen `winget` y `Tencent.WeChat` con origen `winget`.

### P-01-03 · Fuera de la carpeta del usuario, las piezas de un proyecto se pueden enviar a la papelera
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

### P-01-04 · «Actualizar todo» puede incluir los programas que winget pide nombrar uno a uno cuando son los únicos pendientes
**Área:** Código · **Severidad:** Medio · **Confianza:** Media · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `src/Timonel.Core/Programs/Winget.cs:200` (`IsPinned: table > 0`)
**Estado:** nuevo
**Problema:** se supone que la tabla de los que exigen nombrarlos es la segunda. Si no hay ninguna actualización normal, winget solo tiene esa tabla que escribir, que pasa a ser la 0: `IsPinned = false` e `IsForAll = true` (`Winget.cs:20`).
**Impacto:** justo después de actualizar todo lo demás, «Actualizar todo» se activa y actualiza con `--id` (lo que winget sí obedece) un programa que el usuario ancló con `winget pin` o que su paquete pide elegir a mano. La pregunta previa da el número, no los nombres.
**Evidencia:** lectura de `WingetTable.Parse` y `Create`. Lo que falta para confirmarlo es la salida real de `winget upgrade` con un solo programa de ese tipo y ninguno más (en este equipo no hay anclajes); basta `winget pin add` en una máquina de pruebas.
**Solución propuesta:** decidir por lo que precede a la tabla y no por su número: la normal es lo primero que se escribe; la de «nombrar uno a uno» lleva delante una línea de texto.
**Criterio de aceptación:** una prueba con esa salida (una sola tabla precedida del aviso) da `IsForAll == false`.

### P-01-05 · Al cerrar un programa, si el proceso más antiguo ya no estaba, se dice que «alguno sigue abierto»
**Área:** Código · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `src/Timonel.Core/Processes/ProcessKiller.cs:40-57` y `src/Timonel.Core/ViewModels/CloseMessages.cs:43`
**Estado:** nuevo
**Problema:** un `AlreadyGone` solo cuenta como cerrado si `closed > 0`. Los procesos van del más antiguo al más nuevo: si el primero terminó solo entre la lectura y el clic y los demás se cierran, queda `Closed = 2, Problem = AlreadyGone`.
**Impacto:** sale «Se cerraron 2 procesos. Alguno sigue abierto. Ya se había cerrado.», que es falso, y el puerto del primero no se cuenta como libre.
**Evidencia:** lectura. `ProcessesViewModelTests.cs:233` (`ClosingTheMainProcess_...`) solo pone `AlreadyGone` en el segundo (PID 11).
**Solución propuesta:** contar los `AlreadyGone` al final, una vez sabido si se cerró alguno (o no guardarlos como `problem` si se cerró alguno).
**Criterio de aceptación:** con `AlreadyGone` en el primero y `Closed` en el segundo, el informe es `(2, null)`.

### P-01-06 · Con Auto-Kill o Zombie Finder encendidos, algunas lecturas de CPU comparan intervalos de milisegundos
**Área:** Código · **Severidad:** Bajo · **Confianza:** Media · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `src/Timonel.Core/Processes/ProcessMonitor.cs:26`; `src/Timonel/Shell/DevelopmentWatch.cs:18` y `:40`; `src/Timonel.Core/Processes/ProcessUsage.cs:27`
**Estado:** nuevo
**Problema:** `RefreshAsync` solo une peticiones mientras hay una lectura en marcha. El latido de 2 s y el temporizador de 5 s son independientes: según su desfase, cada 10 s uno cae justo después del otro y se calcula el porcentaje sobre decenas de milisegundos. El tiempo de CPU de Windows avanza a saltos de unos 15,6 ms: en 30 ms y 16 procesadores, un salto son 3 puntos; con 4, 13.
**Impacto:** con la página de Procesos abierta, la columna CPU y el resumen enseñan durante un latido cifras que bailan (procesos parados con varios puntos, ocupados con 0). En Zombie Finder, un solo salto en una ventana así pasa de `IdleCpu` (0,5 %) y reinicia la cuenta de inactividad de ese proceso (`ZombieFinder.cs:33-36`); poco probable en un proceso de verdad parado. No afecta a lo que cierra Auto-Kill.
**Evidencia:** lectura. Depende de la fase entre temporizadores, que no se ha medido; se confirma anotando en depuración la diferencia entre `Timestamp` consecutivos.
**Solución propuesta:** que `RefreshAsync` no lea de nuevo si la última lectura tiene menos de, por ejemplo, 400 ms (`RefreshAfterChangeAsync` sigue forzando), o calcular los porcentajes contra una lectura con antigüedad mínima.
**Criterio de aceptación:** dos `RefreshAsync` seguidas con un reloj de prueba a 20 ms de distancia no producen una comparación de 20 ms.

### P-01-07 · Tres fallos distintos se cuentan como otra cosa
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

### P-01-08 · Tras enviar archivos grandes a la papelera, el resumen sigue contando los que ya no están
**Área:** Código · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `src/Timonel.Core/ViewModels/LargeFilesViewModel.cs:113`
**Estado:** nuevo
**Problema:** `RecycleAsync` quita las filas pero no vuelve a calcular `Summary` ni `EmptyText` (solo lo hace `Count`, al buscar).
**Impacto:** la cabecera sigue diciendo «3 archivos en …: 600 MB» con 2 en la lista; si se quitan todos, queda la lista vacía sin texto y con el resumen antiguo.
**Evidencia:** lectura; `LargeFiles_GoToTheBin_...` no comprueba el resumen después.
**Solución propuesta:** guardar la carpeta buscada y llamar a `Count` al terminar de quitar filas (con `Summary = ""` cuando no quede ninguna).
**Criterio de aceptación:** una prueba comprueba el resumen después de `RecycleAsync`.

### P-01-09 · `TrackPopupMenu` está declarada con un retorno de 64 bits y devuelve un `BOOL`
**Área:** Código · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `src/Timonel/Shell/Notifier.cs:209` (uso en `:139-142`)
**Estado:** nuevo
**Problema:** `private static partial nuint TrackPopupMenu(...)`. La función devuelve `BOOL` (32 bits), que con `TPM_RETURNCMD` es el identificador elegido. La mitad alta del registro no está definida por la convención.
**Impacto:** hoy, previsiblemente ninguno (x64 y ARM64 suelen dejar a cero la mitad alta al escribir 32 bits). Si llegara con basura, «Abrir Timonel» y «Salir» de la bandeja no harían nada.
**Evidencia:** firma de Win32 frente a la declaración. Sin fallo observado.
**Solución propuesta:** `private static partial int TrackPopupMenu(...)` y comparar con `(int)OpenItem` y `(int)ExitItem`.
**Criterio de aceptación:** la declaración coincide con la firma y `TrayTests` sigue en verde.

## Propuestas

### P-01-P1 · Guardar salidas reales de winget como casos de prueba
**Área:** Código · **Tipo:** Propuesta · **Retorno:** Alto · **Esfuerzo:** Bajo
**Ubicación:** `tests/Timonel.Tests`
**Problema:** las tablas de prueba se escriben a mano y suponen columnas que winget omite (P-01-01) o anchos de un puesto por carácter (P-01-02).
**Impacto:** capturas reales redirigidas (sin columna «Disponible», con nombres anchos, con solo la tabla de anclados) detectarían cambios de formato al actualizar winget.

## Hipótesis por verificar

- **H-1 · Un proceso que ya se está cerrando se toma por «acceso denegado».** `ProcessCloser.cs:39-40`: `TerminateProcess` sobre un proceso en plena salida devuelve error y, si aún no está señalado, se responde `AccessDenied`. Al cerrar un programa cuyos hijos caen con el principal, podría pedir permiso de administrador sin necesidad (`ProcessKiller.cs:50-53`). Probar cerrando varias veces un programa con muchos procesos.
- **H-2 · Un segundo aviso se quita antes de tiempo.** `Notifier.cs:88`: `_removal.Start()` sobre un temporizador ya en marcha; si no lo reinicia (`MemoryKeeper.ReleaseSoon` hace `Stop` y `Start` por eso), un aviso emitido 29 s después de otro pierde el icono al segundo, con la bandeja apagada.
- **H-3 · Consumo atribuido para siempre a «PID n».** `Traffic.cs:135` y `ConnectionsViewModel.cs:466-468`: el programa de un flujo se decide una vez. Si el proceso es más nuevo que la última lectura de `ProcessMonitor`, su consumo queda aparte del de su programa mientras dure el flujo. La ventana parece de milisegundos. Probar midiendo y abriendo un programa que descargue enseguida.
- **H-4 · Cancelar justo cuando arranca el instalador.** `WingetClient.cs:114-119`: la fase sale de las líneas ya leídas; si el instalador ha empezado y la línea aún no ha llegado, `Kill(entireProcessTree: true)` lo cortaría. Ventana muy corta.

## Pendiente de verificar en ejecución

- P-01-01: en un equipo con todo al día, abrir Instalados y ver si «Exportar» está activo.
- P-01-02: buscar `微信` en Instalar.
- P-01-03: en Archivos grandes, elegir una carpeta de otra unidad con un `node_modules` grande (sin llegar a enviarlo).
- P-01-04: anclar un programa en una máquina de pruebas, dejarlo como único pendiente y mirar «Actualizar todo».
- P-01-06: Procesos abierto con Zombie Finder encendido, observar la columna CPU durante un par de minutos.

## Para otras áreas

- Área 8: no hay pruebas con tablas de winget de 4 columnas en `list`, caracteres anchos, ni archivos grandes de proyecto fuera de la carpeta del usuario (ya recogido en P-01-01 a P-01-03).
- Área 9: `AppServices` crea varios `ProcessReader` aparte del de `ProcessMonitor` (`AppServices.cs:75` y `:255`; el área 3 ya lo propone en P-03-08). No visto nada más digno de anotar.

## Puntos fuertes

- La identidad PID más hora de arranque se respeta en todos los caminos de cierre, también en el proceso elevado, y el cierre comprueba los tiempos con el proceso ya abierto (`ProcessCloser.cs`).
- Las esperas de cambios se comprueban leyendo el estado después (servicios, arranque, cierres elevados, papelera).
- Los códigos de winget se interpretan por número y no por texto; los textos concuerdan en número en todos los casos revisados.
- Los `GetLastPInvokeError` van inmediatamente tras la llamada con `SetLastError`; las tablas de red y sus desplazamientos son coherentes con las estructuras de Windows.
- Los ViewModels viven en Core sin tipos de interfaz, y las páginas sueltan sus suscripciones en `Unloaded`.

## Para escalar

Nada. Lo pendiente se resuelve ejecutando, no con más análisis.

## Qué se revisó y qué no

- **Leído:** los `.cs` de `src/Timonel.Core`, `src/Timonel.Native` y `src/Timonel` (lógica, llamadas a Windows, páginas, diálogos y controles). De algunas interfaces y registros pequeños de Core, solo la parte que usan los hallazgos.
- **Por búsqueda:** los `.xaml`, solo los `x:Bind` y su `Mode`.
- **Por búsqueda o fragmento:** `tests/`, para intentar refutar cada hallazgo; los informes de otras áreas, por títulos y ubicaciones (07, 08 y 12 también sus secciones finales).
- **No abierto:** `bin/`, `obj/`, `installer/`, `tools/`.
- **Sin ejecutar:** ningún hallazgo se ha reproducido dentro de la app. P-01-01 y P-01-02 se comprobaron con la salida real de winget y la lógica de corte leída.

## Modelo real con el que trabajaste

Sonnet 5.6 (`claude-sonnet-5-6`), según el entorno. Esfuerzo asignado: medium.

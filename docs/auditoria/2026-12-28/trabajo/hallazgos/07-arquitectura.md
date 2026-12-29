# Área 07 · Arquitectura, datos y resiliencia · hallazgos provisionales

Revisado: commit `bf33003`, `src/` entero, revisión estática. El detalle está en «Qué se revisó y qué no».
Herramientas ejecutadas: solo lectura (`cat`, `grep`, `git status`, `git rev-parse`, `reg query` de la variable de máquina `TEMP`, búsqueda de texto en `System.Private.CoreLib.dll` 11.0.1 y una llamada a `[IO.Path]::GetTempPath()` en Windows PowerShell 5.1 sin `TMP` ni `TEMP` en ese proceso). Skill de apoyo `dotnet-advanced:dotnet-pinvoke` como lista de comprobación de tiempos de vida y liberación de recursos nativos: de ella no sale ningún hallazgo. No se compiló ni se ejecutó la app o sus modos.
Modelo: Sonnet 5.6 (`claude-sonnet-5-6`) · esfuerzo high. Profundidad: exhaustiva. Verificación: estática.

## Resumen y cobertura

| Severidad | Nº | IDs |
|---|---|---|
| Crítico | 0 | — |
| Alto | 0 | — |
| Medio | 4 | P-07-01 a P-07-04 |
| Bajo | 7 | P-07-05 a P-07-11 |
| Propuestas (Tier 4) | 3 | P-07-12 a P-07-14 |

En una frase: las capas están bien separadas y los fallos de permiso, tubería y red casi siempre acaban en un mensaje; los huecos están en los bordes del estado: leer y guardar archivos, esperas sin límite, datos que no se vuelven a leer y resultados que se pierden.

### Pistas de otras áreas

| Pista | Veredicto |
|---|---|
| a. `"ProtectedPrograms": null` tumba el arranque | **Confirmada**, y el patrón es más ancho (P-07-05). Solo se llega editando el archivo a mano o desde otro programa: la app nunca escribe `null`. |
| b. `ElevatedWinget.cs:92` no tolera una línea mal formada | **Confirmada** en el código, con un disparador estrecho (P-07-06). |
| c. `TMP` y `TEMP` sin definir llevan «Archivos temporales» al perfil | **Confirmada en el código**, poco alcanzable (P-07-03). También es alcanzable con `TEMP` apuntando a una carpeta normal: no hay ninguna guarda sobre la ruta. |
| d. Ejecutable elevado aparte con NativeAOT | Viable, pero antes merece probarse publicar la app entera con AOT (P-07-12). |

### Reglas de `CONTEXT.md` de esta área

| Regla | Resultado |
|---|---|
| Nada bloqueante en el hilo de la interfaz | Se cumple en las lecturas y en lo que espera a Windows (`Task.Run`). Quedan escrituras pequeñas de historial en ese hilo y el análisis de la salida de winget y del medidor, sin medir |
| Un trabajo de winget a la vez | Se cumple: `ProgramWorker.cs` es la única puerta de instalar, actualizar y desinstalar |
| Minimizada no trabaja | Se cumple, con las excepciones escritas. Una búsqueda de archivos grandes o un trabajo ya pedidos siguen, que es lo esperable |
| Un solo diálogo | Se cumple: todos los `ContentDialog` pasan por `DialogGate` |
| Nada de COM mientras WinUI coloca elementos | Se cumple en las funciones de `x:Bind` revisadas; `IconCache` saca la lectura con `Task.Run` |
| Un proceso es su PID y su hora de arranque | Se cumple al cerrar, comparar y agrupar. Conexiones asocia solo por PID, y solo para mostrar |
| La medición termina si Timonel cae | Se cumple (`MeterWorker.cs:55-59`). El caso contrario, que la sesión termine y Timonel no lo sepa, es P-07-09 |
| Un cambio de servicio se comprueba leyéndolo después | Se cumple cuando el elevado dice que fue bien; no cuando dice que no (P-07-08) |

## Mapa de arquitectura

```
Timonel (WinUI)  ──>  Timonel.Native (Windows)  ──>  Timonel.Core (net11.0, sin Windows)
   Program.cs: reparte los cinco modos sin ventana antes de tocar WinUI
   AppServices: composición a mano; ViewModels de vida de la app
   Pages: se crean y se tiran al navegar
   Heartbeat (2 s, solo visible) · DevelopmentWatch (5 s) · UpdateReminder (1 h)

Proceso de la app (usuario) ──runas──> mismo exe: --service | --startup | --close   (argumentos, código de salida; 60 s)
                            ──runas──> --programs | --measure                       (tubería con nombre, JSON por líneas)
Datos: %LocalAppData%\Timonel\{settings,history,services,updates}.json, crash.log, update\
```

Las fronteras declaradas se respetan: `Core` no referencia Windows ni WinUI, las interfaces viven en `Core` y las implementa `Native`, y no hay ciclos. No hay un problema de capas con consecuencia aquí más allá de lo que ya recogen P-08-03 y P-08-07 (decisiones en la capa WinUI sin pruebas).

## Tabla de resiliencia

| Dependencia | Tiempo máximo | Qué ve el usuario | Recuperación | Veredicto |
|---|---|---|---|---|
| winget: consultar, buscar, listar | Ninguno | «Consultando a winget…» sin fin | Reiniciar Timonel (una búsqueda nueva sí corta la anterior) | Falta (P-07-02) |
| winget: instalar, actualizar | Ninguno | Fila con su progreso; cancelar corta la descarga | No se corta un instalador, por decisión | Aceptado |
| winget: desinstalar | Ninguno, sin cancelar | «Desinstalando» | Por decisión | Aceptado |
| winget ausente o con error | No aplica | Mensaje propio según el código de salida | Reintentar | Correcto |
| Formato de la salida de winget | No aplica | Posible «Todo está al día» | Ninguna | No determinado (H-2) |
| UAC rechazado | No aplica | «No diste permiso…» en todos los caminos | Repetir | Correcto |
| Elevado de servicios | 60 s; parada al reiniciar 25 s; estado 15 s | «Windows no lo permitió» o «sigue cambiando» | La lista se vuelve a leer | Parcial (P-07-08) |
| Elevado de arranque y de cierre | 60 s | Resultado según lo releído | Se comprueba el estado real | Correcto |
| Lote elevado de winget | Conexión 20 s y 15 s; respuesta sin límite | «Se cerró antes de terminar» si muere | Los restantes se marcan | Parcial (P-07-06) |
| Medidor de red | Conexión 20 s y 15 s | «La medición se ha cortado» si muere el proceso | Volver a medir | Parcial (P-07-09) |
| GitHub: última versión | 20 s, 4 MB | «No se pudo consultar GitHub» (también si es el límite de peticiones) | Automática, cada hora hasta que conteste | Correcto |
| GitHub: descarga | Ninguno, 500 MB | Barra parada | Botón Cancelar | Parcial (P-07-02) |
| Gestor de servicios | No aplica | Aviso de error en la sección | Siguiente latido | Correcto |
| Programador de tareas | No aplica | Las tareas no salen, sin aviso | Volver a entrar | Aceptable |
| JSON en disco | No aplica | Nada | Ninguna | Falta (P-07-01, P-07-07) |
| Explorador (icono de la bandeja) | 15 intentos al iniciar sesión | La ventana, si no hay icono | `TaskbarCreated` e instancia única | Correcto |
| Cierre de sesión de Windows | No aplica | Windows avisa de que Timonel no deja cerrar si hay instalación | Por decisión | Correcto, ver ejecución |

## Hallazgos

### P-07-01 · Un fallo momentáneo al leer un archivo de datos se toma por «no hay datos», y el siguiente guardado los borra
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

### P-07-02 · Las consultas a winget y la descarga de la actualización no tienen tiempo máximo, y las consultas tampoco se pueden cancelar
**Área:** Arquitectura · **Severidad:** Medio · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Medio
**Ubicación:** `src/Timonel.Native/WingetClient.cs:121-123` (`WaitForExitAsync(CancellationToken.None)`); `src/Timonel.Core/ViewModels/UpdatesViewModel.cs:97` y `InstalledViewModel.cs:121` (`CancellationToken.None`); `src/Timonel.Native/GitHubReleases.cs:42` (`client.Timeout = Timeout.InfiniteTimeSpan`) y `:53`.
**Estado:** nuevo
**Problema:** si winget no termina (origen que no responde, una pregunta que espera respuesta), nada lo corta. `IsChecking` se queda en `true` y `_loading` sin completar, y las dos cosas bloquean los intentos siguientes: `CheckAsync` devuelve vacío mientras `IsChecking` (`UpdatesViewModel.cs:89`) y `ReloadAsync` devuelve la misma tarea (`InstalledViewModel.cs:64`). En la descarga, con el tiempo infinito, una conexión que se queda muda deja la lectura esperando.
**Impacto:** Actualizaciones se queda con los botones apagados, Instalados y la importación de listas esperan sin fin, y el aviso diario de novedades deja de funcionar, todo hasta que la persona cierra la app del todo (puede pasar días en la bandeja). En la descarga hay salida con Cancelar, pero sin ningún mensaje. No se ha observado ningún cuelgue.
**Evidencia:** lectura. Ningún llamador pone límite ni hay botón de cancelar en esas consultas.
**Solución propuesta:** en `WingetClient`, para las tres consultas, un `CancellationTokenSource` con límite (el registro que mata el proceso ya existe) y convertir ese corte en `WingetException` con su mensaje. En la descarga, un límite entre bloques, renovado en cada lectura; `TranslateAsync` ya convierte en `IOException` una cancelación que no pidió la persona.
**Criterio de aceptación:** con el winget de pruebas durmiendo, la consulta acaba con un mensaje y se puede repetir; con un flujo que deja de entregar bytes, `DownloadAsync` lanza `IOException`.

### P-07-03 · «Archivos temporales» borra sin papelera lo que haya en la carpeta que diga `TEMP`, sin comprobar que sea temporal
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

### P-07-04 · Lo instalado se lee una sola vez y no hay forma de releerlo
**Área:** Arquitectura · **Severidad:** Medio · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `src/Timonel.Core/ViewModels/InstalledViewModel.cs:61` (`EnsureLoadedAsync() => _all is null ? ReloadAsync() : Task.CompletedTask`); el único `Invalidate` está en `CatalogueViewModel.cs:150`; `src/Timonel/Pages/Programs/InstalledPage.xaml.cs:36`.
**Estado:** nuevo
**Problema:** la lista vive lo que la app y solo se descarta al instalar desde la pestaña Instalar. Actualizar desde Timonel no la descarta, lo que se instale o quite por fuera tampoco, y la página no tiene botón para volver a consultar (`ReloadAsync` no lo llama nadie más).
**Impacto:** en una app que se queda días en la bandeja, Instalados no enseña un programa recién instalado (no se puede desinstalar desde ahí), sigue enseñando los quitados por fuera y las versiones de antes de actualizar; en Instalar, uno quitado por fuera sigue como «ya instalado» y no se puede volver a instalar (`CatalogueViewModel.cs:24`). Solo se arregla saliendo de la app.
**Evidencia:** búsqueda de `ReloadAsync` e `Invalidate` en `src/` y `tests/`.
**Solución propuesta:** botón «Volver a consultar» en Instalados; `Invalidate` también tras `UpdateAsync` y `UninstallAsync`; y descartar la lectura al entrar en la pestaña si es vieja. Si llega un `Invalidate` con una lectura en marcha, que esa lectura no se dé por buena.
**Criterio de aceptación:** prueba de ViewModel en la que, tras actualizar, la siguiente `EnsureLoadedAsync` vuelve a preguntar a winget; en la interfaz, el botón refleja un programa quitado por fuera.

### P-07-05 · Un `null` en un archivo de datos se acepta y tumba la app más tarde
**Área:** Arquitectura · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `src/Timonel.Core/Storage/JsonFile.cs:21`; `src/Timonel.Core/Storage/AppSettings.cs:39,42,68,71,74,86`; donde estalla: `src/Timonel/Shell/AppServices.cs:55` y `:57` (`ProcessGuard.cs:32-33`, `DevPrograms.cs:7`), `src/Timonel/Dialogs/HistoryDialog.xaml.cs:15`, `ServiceChangesDialog.xaml.cs:13`, `ServiceManager.cs:129`.
**Estado:** nuevo
**Problema:** `System.Text.Json` no hace cumplir las anotaciones de nulabilidad, así que `"ProtectedPrograms": null`, `"DevPrograms": [null]` o un historial `[null]` se leen sin error. Como no hay `JsonException`, el archivo no se aparta: el fallo se repite en cada arranque.
**Impacto:** con `settings.json`, Timonel no vuelve a abrirse hasta borrar el archivo (y avisa del fallo en cada inicio de sesión si se abre con Windows); las listas de actualizaciones en `null` fallan al consultar; en los historiales, al abrir su diálogo. La app nunca escribe esos valores: hace falta editarlo a mano (caso que el propio `AppSettings` prevé para los límites) u otro programa. Por eso Bajo.
**Evidencia:** lectura; no hay `RespectNullableAnnotations` ni saneado tras `Load`.
**Solución propuesta:** `RespectNullableAnnotations = true` en las opciones de `JsonFile` (un `null` en una propiedad pasa a `JsonException` y entra en el camino de `.bad`) y filtrar los elementos `null` de listas y diccionarios, que esa opción no cubre. Mejor aún, que cada colección se quede vacía y no se pierda el resto del archivo.
**Criterio de aceptación:** pruebas con los tres ejemplos: la app arranca y los diálogos se abren.

### P-07-06 · El lote elevado de winget no tiene respuesta para una línea cortada ni para un fallo inesperado del otro lado
**Área:** Arquitectura · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `src/Timonel.Native/ElevatedWinget.cs:92` (`JsonSerializer.Deserialize<WorkerMessage>(line)!`); `src/Timonel.Native/WingetWorker.cs:80-98` (`WorkAsync` solo captura `OperationCanceledException` y `WingetException`).
**Estado:** nuevo
**Problema:** dos caras de un protocolo sin caso de error. (1) Si el proceso elevado muere mientras escribe, la última línea llega a medias y `JsonException` no la captura nadie: `ProgramWorker` la deja pasar y `UpdatesViewModel` y `CatalogueViewModel` solo atrapan `WingetException`, desde un `async void`. El medidor sí la tolera (`TrafficMeter.cs`). (2) Si `WorkAsync` falla con otra excepción, no manda el mensaje final y sigue leyendo órdenes: Timonel espera una respuesta que no llega, y Cancelar no la trae.
**Impacto:** (1) la app se cierra en mitad de un lote; (2) el lote se queda en «en marcha», lo que además impide cerrar la sesión de Windows. Los dos disparadores son estrechos.
**Evidencia:** lectura de los dos lados.
**Solución propuesta:** tratar una línea ilegible o `null` como «el proceso se cerró» (`Gone`); en `WorkAsync`, capturar el resto de excepciones y mandar un final con código de fallo.
**Criterio de aceptación:** prueba con una tubería que manda media línea y se cierra: `RunAsync` devuelve un resultado fallido.

### P-07-07 · Ningún guardado importante se espera ni se comprueba
**Área:** Arquitectura · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `src/Timonel/Shell/AppServices.cs:82,94,153,159` (`_ = SaveAsync()`) y `:257-262`; `src/Timonel/MainWindow.xaml.cs:184-189`; `CloseHistory.cs:59,69`, `UpdateHistory.cs:28,34`, `ServiceManager.cs:133` (resultado de `Save` ignorado).
**Estado:** nuevo
**Problema:** `Save` devuelve si pudo, pero solo lo mira el menú de Procesos al proteger. Con disco lleno o archivo cogido, los ajustes, los historiales y el registro de «deshacer» se quedan en memoria sin aviso. Además, `_saving` es una tarea del grupo de hilos que nadie espera al salir: si el proceso termina antes, el último cambio se pierde.
**Impacto:** la persona cree guardado lo que desaparece al reabrir. La ventana al cerrar es muy corta. La escritura por archivo temporal deja el original intacto.
**Evidencia:** lectura; `Exit` no espera a `_saving`.
**Solución propuesta:** esperar `_saving` al salir (bloqueo breve tras ocultar la ventana) y un aviso común cuando un guardado devuelva `false`.
**Criterio de aceptación:** cambiar un ajuste y salir de inmediato lo conserva; con el archivo cogido sale un aviso.

### P-07-08 · Cuando el proceso elevado dice que no pudo, Timonel da por hecho que nada cambió
**Área:** Arquitectura · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `src/Timonel.Core/Services/ServiceManager.cs:106-108` y `:118-120`; `src/Timonel.Native/ServiceWorker.cs:64` (25 s al reiniciar) y `:79-84`; `src/Timonel.Native/Elevation.cs:37` (60 s).
**Estado:** nuevo
**Problema:** `Refused` sale también de operaciones a medias: un reinicio cuya parada pasa de 25 s; un cambio a «retrasado» en el que entra el tipo de arranque y falla la segunda llamada; un elevado que no acaba en 60 s. `ServiceManager` solo vuelve a leer cuando le dicen que fue bien.
**Impacto:** se lee «Windows no lo permitió» y el servicio acaba detenido sin volver a arrancar (un SQL Server o PostgreSQL con mucho que cerrar), o su arranque cambia sin quedar en `services.json`, así que no se puede deshacer. La lista enseña el estado real en la siguiente lectura.
**Evidencia:** lectura de los tres caminos.
**Solución propuesta:** salvo con `Cancelled`, releer siempre: en el arranque, anotar si cambió respecto a `before`; en el reinicio, devolver un resultado propio para «se pidió parar y aún no ha parado» con el mensaje que corresponde.
**Criterio de aceptación:** prueba con un elevador de mentira que cambia el arranque y devuelve `Refused`: el cambio aparece en `Changes`.

### P-07-09 · Si la sesión de seguimiento de red se para desde fuera, Timonel sigue «midiendo» ceros
**Área:** Arquitectura · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `src/Timonel.Native/TraceSession.cs:38` (`_ = ProcessTrace(&handle, 1, 0, 0);`) y `:51`; `src/Timonel.Native/MeterWorker.cs:56`; `NetworkTrace.cs:14` (nombre fijo para todo el equipo).
**Estado:** nuevo
**Problema:** cuando `ProcessTrace` vuelve, nadie se entera: el proceso elevado sigue enviando listas vacías por la tubería. La sesión es única en el equipo y empezar a medir para la que hubiera, así que basta con que otra cuenta con sesión abierta empiece a medir, o que una herramienta la cierre.
**Impacto:** el botón sigue en «Parar», las velocidades en 0 y los totales quietos, sin decir que ya no se mide. Contradice «un hueco y no un cero cuando no hay dato».
**Evidencia:** lectura; `TraceSession` no expone ni avisa del final del hilo.
**Solución propuesta:** que `TraceSession` avise cuando acabe `ProcessTrace` y que `MeterWorker` salga entonces; la app ya muestra «La medición se ha cortado» (`ConnectionsViewModel.cs:216`).
**Criterio de aceptación:** parar la sesión con `logman stop Timonel-Network -ets` mientras mide hace aparecer el aviso.

### P-07-10 · El resultado de un trabajo largo vive en la página que lo pidió, y se pierde al cambiar de sección
**Área:** Arquitectura · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Medio
**Ubicación:** `src/Timonel/Pages/Programs/InstalledPage.xaml.cs:98-100` (`if (leftovers.Count > 0 && IsLoaded)`); `UpdatesPage.xaml.cs:103`; `Pages/Cleanup/TemporaryPage.xaml.cs` y `LargeFilesPage.xaml.cs` (`_host?.ShowResult`).
**Estado:** nuevo
**Problema:** las páginas se tiran al navegar, también al cambiar de pestaña, pero el resultado se entrega a la instancia que empezó el trabajo.
**Impacto:** si durante una desinstalación se mira otra pestaña, no se ofrecen nunca los restos (no se pueden volver a buscar: el programa ya no está en la lista) y el resumen no sale en ningún sitio. Las filas sí conservan su estado. No se pierden datos.
**Evidencia:** lectura; los restos y el texto no se guardan en ningún ViewModel.
**Solución propuesta:** guardar el último resumen y los restos pendientes en el ViewModel y que la página los enseñe al cargarse.
**Criterio de aceptación:** desinstalar, cambiar de sección y volver enseña el resumen y ofrece los restos.

### P-07-11 · El archivo nuevo sustituye al bueno sin forzar antes la escritura a disco
**Área:** Arquitectura · **Severidad:** Bajo · **Confianza:** Media · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `src/Timonel.Core/Storage/JsonFile.cs:48-49`.
**Estado:** nuevo
**Problema:** `File.WriteAllText` y `File.Move` dejan el contenido en la caché del sistema. Ante un apagón, NTFS puede conservar el cambio de nombre y no los datos.
**Impacto:** el archivo aparecería vacío o con ceros, iría a `.bad` y se empezaría de cero, contra lo que promete el comentario («para que un corte a medias no deje uno roto»). Depende del momento del corte; no se ha reproducido, y eso es lo que lo confirmaría.
**Evidencia:** lectura; no hay `Flush(flushToDisk: true)` ni copia anterior.
**Solución propuesta:** escribir con `FileStream` y `Flush(true)` antes de mover, o `File.Replace` conservando la versión anterior (ver P-07-14).
**Criterio de aceptación:** el guardado fuerza el volcado antes del cambio de nombre.

## Propuestas

### P-07-12 · Para cerrar P-02-01 (b), probar antes AOT en la app entera que un segundo ejecutable
**Área:** Arquitectura · **Tipo:** Propuesta · **Retorno:** Alto · **Esfuerzo:** Alto
**Ubicación:** `src/Timonel/Timonel.csproj`; `src/Timonel.Native/TaskScheduler.cs`; `ElevatedWinget.cs`, `TrafficMeter.cs`, `MeterWorker.cs`, `WingetWorker.cs`.
**Problema:** el ejecutable elevado aparte es viable: los modos elevados usan `LibraryImport`, registro, tuberías y ETW. Cuesta: pasar `[ComImport]` a `[GeneratedComInterface]`; generación de origen para el JSON de las tuberías; sacar de la app `CrashLog` y la búsqueda del winget elevado; partir `StartupList` para que el ejecutable no arrastre las aplicaciones de la Store (WinRT); un proyecto, un publicado y un paso de instalador más; y que las pruebas, que lanzan `Environment.ProcessPath`, sepan dónde está el otro.
**Alternativa más barata:** `PublishAot` en la app entera. Sigue siendo un solo ejecutable (no cambian `Elevation`, el protocolo, los ganchos de prueba ni la regla de Program Files), quita el host y el perfilador para todos los modos y haría innecesaria la descarga de .NET en el instalador. Necesita igualmente lo de COM y JSON (también el de `JsonFile`). Riesgos: la compatibilidad de WinUI y CsWinRT con AOT en estas versiones no la he comprobado; los UI tests corren en Debug y no verían un fallo propio del publicado; publicar exige las herramientas de C++; tamaño y arranque habría que medirlos.
**Impacto:** recomendación: primero a) de P-02-01, que son dos líneas; después una prueba acotada de publicar con AOT y recorrer la app a mano; si no sale, el ejecutable aparte.

### P-07-13 · Anotar en `crash.log` lo que hoy falla en silencio
**Área:** Arquitectura · **Tipo:** Propuesta · **Retorno:** Medio · **Esfuerzo:** Bajo
**Ubicación:** `src/Timonel/App.xaml.cs:38`; tareas sin esperar en `AppServices.cs:50`, `DevelopmentWatch.cs:36,40`, `UpdateReminder.cs:35-36`.
**Problema:** una excepción inesperada en una tarea sin observar (Auto-Kill, lecturas, aviso de novedades) no deja rastro. Engancharse a `TaskScheduler.UnobservedTaskException`, o mejor una función común que espere esas tareas y anote el fallo.
**Impacto:** un «el Auto-Kill dejó de actuar» se podría diagnosticar.

### P-07-14 · Versión de esquema y copia anterior de los archivos de datos
**Área:** Arquitectura · **Tipo:** Propuesta · **Retorno:** Medio · **Esfuerzo:** Bajo
**Ubicación:** `src/Timonel.Core/Storage/JsonFile.cs`.
**Problema:** ningún archivo dice de qué versión es. Los campos que una versión no conoce se pierden al guardar, y un valor nuevo de una enumeración manda el archivo entero a `.bad` si alguien instala una versión anterior.
**Impacto:** `File.Replace` con una copia `.bak` y un número de esquema darían vuelta atrás a P-07-01, P-07-05 y P-07-11.

## Hipótesis por verificar

- **H-1 · winget termina y Timonel sigue esperando** (`WingetClient.cs:160`): si winget o un instalador deja un proceso hijo que hereda la salida redirigida, la lectura no llega al final. Depende de cómo lance winget sus instaladores. Probar con un instalador que abra su programa al acabar.
- **H-2 · Falso «Todo está al día»** (`WingetClient.cs:26`, `Winget.cs` `ParseUpdates`): con código 0, una salida que ya no sea una tabla reconocible da cero filas. Haría falta una salida de una versión de winget que cambie el formato. Si se confirma, distinguir «sin tabla» de «tabla vacía».
- **H-3 · Salir con un instalador en marcha** (`MainWindow.xaml.cs:184-189`): el winget hijo se queda escribiendo en una tubería rota. No sé si aborta o termina. Además, esa actualización no queda en el historial.
- **H-4 · Carpeta temporal juzgada a medias** (`Cleaner.cs:24-28` y `:92`): con `IgnoreInaccessible`, o si la enumeración falla a mitad (`FilesOf` se queda con lo leído), una carpeta podría darse por abandonada sin haber visto su contenido reciente y quitarse en parte, contra «entera o no se toca». Haría falta provocarlo en una carpeta de prueba.
- **H-5 · Suspender y reanudar** (`Heartbeat.cs`, `SystemReader.cs`, `ZombieFinder.cs:39-40`): si la ventana sigue a la vista, la primera muestra promedia todo el rato suspendido (un valor cercano a cero donde debería haber un hueco) y Zombie Finder puede contar ese tiempo como inactividad.
- **H-6 · Papelera desde un hilo MTA** (`LargeFilesViewModel.cs:111`, `RecycleBin.cs`): `SHFileOperationW` y `SHEmptyRecycleBinW` se llaman desde el grupo de hilos. Funciona en las pruebas; no sé si algún proveedor del shell exige STA.

## Pendiente de verificar en ejecución

1. Que una excepción en un `async void`, después de un `await`, llegue a `Application.UnhandledException` y quede en `crash.log` con su aviso. Hay casos conocidos en WinUI 3 en los que no; si no llega, los cierres por fallo quedan sin rastro.
2. P-07-02 y H-1: winget de pruebas que no termina, y uno que deja un hijo vivo.
3. P-07-09: parar la sesión mientras mide; y medir desde dos cuentas a la vez.
4. Cierre de sesión con `WM_ENDSESSION`: la salida se encola (`Notifier.cs:165`) y Windows puede terminar el proceso antes de que corra. Ver si queda algún guardado a medias.
5. P-07-03: solo con una prueba unitaria de la función nueva. No ejecutar Limpieza con `TEMP` alterado sobre un perfil real.
6. Cuánto tarda en el hilo de la interfaz el análisis de la salida de winget y del JSON del medidor con mucho tráfico.

## Para otras áreas

- `src/Timonel.Core/Cleanup/LargeFiles.cs` (`IsFromProgram`): fuera del perfil, `node_modules` y las carpetas que empiezan por punto no se marcan y se pueden enviar a la papelera, contra la regla escrita. Lo anotaron las áreas 2 y 8 como «para otras áreas» y ninguna lo ha convertido en hallazgo; tampoco lo hago aquí. Que alguien lo recoja al consolidar.
- `installer/installer.iss` (`[InstallDelete] {app}\*`): se vacía la carpeta antes de copiar; si la copia falla a medias (disco lleno, archivo cogido), la actualización puede dejar la app sin archivos, y Timonel ya se cerró (área 12; no verificado).
- `src/Timonel.Core/ViewModels/UpdatesViewModel.cs` (`CheckAsync`): la consulta diaria rehace las filas y borra la selección y el motivo de los fallos aunque la pestaña esté a la vista (área 6).

## Puntos fuertes

- `Core` es `net11.0` puro, con interfaces propias y reloj inyectado: el compilador impide la dependencia de Windows.
- Guardado por archivo temporal y cambio de nombre; los de `settings.json` van en fila y los de historiales bajo cerrojo o en un solo hilo; historiales y `crash.log` con tope.
- Ajustes leídos desde un solo hilo para escribirlos (`Serialize` en la interfaz, escritura fuera).
- Lecturas que no se solapan (`_current`, `_isReading`, `Working`): una lenta no acumula peticiones.
- UAC rechazado, proceso elevado muerto y tubería rota tienen resultado y mensaje; tras un cierre o un cambio de arranque se lee lo que de verdad quedó.
- Los dos procesos que duran terminan solos si Timonel cae, y el de winget deja acabar el instalador.
- `volatile` con sustitución entera en `ProcessGuard` y `DevPrograms`, que se leen desde otros hilos.
- Interop: `SafeHandle` en procesos y servicios, `try/finally` en lo demás, funciones nativas estáticas con `UnmanagedCallersOnly` sin caminos que lancen a la vista, y la traza se para antes de soltar la función que la recibe.
- Las reglas de un diálogo, un trabajo de winget y bandeja solo con icono están en un único sitio cada una.

## Para escalar

Nada que necesite más capacidad de análisis. H-1, H-3 y el punto 1 de ejecución se resuelven ejecutando; P-07-12 pide una prueba de compilación con AOT antes de comprometer el esfuerzo.

## Qué se revisó y qué no

- **Leído entero:** los `.cs` de `src/Timonel.Core`, `src/Timonel.Native` y `src/Timonel` (incluidos diálogos, páginas y controles); `Timonel.csproj`, `Timonel.Core.csproj`, `Timonel.Native.csproj`, `app.manifest`, `Directory.*.props`, `global.json`, `CONTEXT.md`, `ROADMAP.md`, `installer/installer.iss` (como contexto) y los hallazgos 02 y 08.
- **Por búsqueda:** los `.xaml` (funciones de `x:Bind` y botones de `InstalledPage`); `tests/` (pruebas de persistencia y de recarga).
- **No abierto:** `bin/`, `obj/`, `installer/Output/`, `release.ps1`, `verify.ps1`, `tools/`, `README.md`, `CHANGELOG*`.
- **Sin ejecutar:** ningún hallazgo está reproducido en la app. No hay mediciones y no se dan cifras de rendimiento.

## Modelo real con el que trabajaste

Sonnet 5.6 (`claude-sonnet-5-6`), según el entorno. Esfuerzo asignado: high.

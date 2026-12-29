# Área 03 · Rendimiento · hallazgos provisionales

## Resumen y cobertura

Commit `bf33003`, revisión estática. No se compiló, no se ejecutó la app ni `measure.ps1` y no hay cifras nuevas: todo impacto es **estimado, no medido**.

| Severidad | Nº | IDs |
|---|---|---|
| Crítico | 0 | — |
| Alto | 0 | — |
| Medio | 1 | P-03-01 |
| Bajo | 5 | P-03-02 a P-03-06 |
| Propuestas (Tier 4) | 2 | P-03-07, P-03-08 |

El camino que se repite está bien resuelto: las lecturas van en `Task.Run`, las identidades de proceso se leen una vez, las listas enlazan huecos o filas que se conservan y las suscripciones de las páginas están emparejadas. Lo que queda está en un borde (medir la red con la ventana minimizada), en trabajo repetido de poco coste y en lo que la herramienta de medición no mira.

Herramientas ejecutadas: solo lectura (`cat`, `grep`, `git rev-parse`, `wc`). Skill de apoyo `dotnet-diag:analyzing-dotnet-performance` (su referencia de patrones críticos) como lista de comprobación: en `src/` sin `obj/` salen 0 `new Regex(` y 0 `RegexOptions.Compiled` (14 apariciones de `GeneratedRegex`), 0 `.Substring(`, 0 `.ToLower()`/`.ToUpper()`, y 4 `.Result`/`.Wait()`, ninguno en un camino que se repita con la tarea sin terminar. De la skill no sale ningún hallazgo propio.

## Coste por latido

«Interfaz» es el hilo de la interfaz; «fondo» es `Task.Run`.

| Sección | Qué lee | Hilo | Frecuencia | Observación |
|---|---|---|---|---|
| Todas, con la ventana a la vista | `SystemReader.Read`: CPU, memoria, disco (abre la unidad e IOCTL), adaptadores de red, GPU (una consulta por motor y segmento) y recuentos | Fondo; `HomeViewModel.Update` y `PerformanceViewModel.Update` en interfaz | 2 s | Decidido para que las gráficas tengan historia. `Update` de Rendimiento crea 8 series de 60 aunque su página no exista (barato) |
| Procesos | `NtQuerySystemInformation`, dos tablas TCP en escucha; lo que no cambia, una vez por proceso | Fondo; `Render` en interfaz | 2 s | Diccionarios, ordenación y textos nuevos en cada latido; `PropertyChanged` solo si cambia el valor |
| Rendimiento | Lo común | Interfaz (gráficas) | 2 s | Redibujado repetido (P-03-03) |
| Conexiones | Procesos, 4 tablas TCP, 2 UDP, sesiones remotas | Fondo; `Render` en interfaz | 2 s | Las sesiones se leen en todas las pestañas; las filas se actualizan por diferencia |
| Conexiones, midiendo | Además, una línea JSON por segundo del medidor | **Interfaz** (P-03-02) | 1 s | Sin latido, lo medido no se recoge (P-03-01) |
| Servicios | Procesos y `EnumServicesStatusEx`; arranque de cada uno solo la primera vez | Fondo; filas en interfaz | 2 s | Con «Todos», unas 300 filas actualizadas en interfaz |
| Inicio, Programas, Arranque, Limpieza, Ajustes | Nada propio | — | — | Leen al entrar o cuando se pide |
| Escondida o minimizada | Nada | — | — | `Heartbeat` parado; no quedan suscripciones de página activas que lean |
| `DevelopmentWatch` (Auto-Kill o Zombie) | Lectura de procesos completa | Fondo | 5 s | Apagado de fábrica. Comparte lectura en marcha con la página |
| `UpdateReminder` | winget y GitHub | Fondo y winget aparte | Despierta cada hora, pregunta una vez al día | Apagado el aviso de programas; GitHub solo en la copia instalada |

Referencia de coste ya medido: tabla «Límites de coste» de `ROADMAP.md`, columnas del 2026-12-27 y la de «Fases 7 a 9» del 2026-12-28 (CPU por sección entre 0,07 % y 0,66 %, memoria entre 71,9 y 102,5 MB en esa última).

## Hallazgos

### P-03-01 · Midiendo la red con la ventana minimizada, lo medido se acumula sin recogerse hasta volver
**Área:** Rendimiento · **Severidad:** Medio · **Confianza:** Alta (el mecanismo; la magnitud es estimada) · **Verificación:** estática · **Esfuerzo:** Medio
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

### P-03-02 · Los mensajes del medidor de red se interpretan en el hilo de la interfaz
**Área:** Rendimiento · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `src/Timonel.Native/TrafficMeter.cs:59` (`_ = ListenAsync(pipe, reader);`) y `:92-97`.
**Estado:** nuevo
**Problema:** `StartAsync` se llama desde la interfaz y no hay `ConfigureAwait(false)`, así que el bucle entero continúa en ese hilo: cada segundo, `JsonSerializer.Deserialize<MeterMessage>(line)` y dos `IPEndPoint.TryParse` por flujo, también con la ventana minimizada. Contradice «Nada bloqueante en el hilo de la interfaz».
**Impacto:** con poco tráfico es despreciable; con cientos de flujos por segundo, microcortes en la lista (estimado).
**Evidencia:** `ConnectionsViewModel.StartMeasuringAsync` → `await meter.StartAsync()` → `await Task.WhenAny(first, exited)` → `ListenAsync`, todo sobre el contexto de la interfaz. `TrafficTally` ya está preparado para varios hilos.
**Solución propuesta:** `_ = Task.Run(() => ListenAsync(pipe, reader));`.
**Criterio de aceptación:** un punto de parada o una traza muestra `_tally.Add` fuera del hilo de la interfaz.

### P-03-03 · Cada gráfica se redibuja entera una vez por cada propiedad que cambia
**Área:** Rendimiento · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `src/Timonel/Controls/LineChart.xaml.cs:70` y `:94-96`; `src/Timonel.Core/ViewModels/PerformanceViewModel.cs:137-141`; `src/Timonel/Pages/PerformancePage.xaml:140-149`.
**Estado:** nuevo
**Problema:** `OnChanged` llama a `Draw()` de inmediato. La gráfica de red enlaza `Values`, `SecondaryValues` y `Maximum`, así que por latido se dibuja dos veces (tres si cambia el tope), y la primera con una serie nueva y otra vieja. Cada `Draw` crea tres `PathGeometry` nuevas y añade los puntos uno a uno, con una llamada a WinUI por punto.
**Impacto:** trabajo de interfaz duplicado cada 2 s con Rendimiento abierta. Sin efecto medible esperado: la sección ya está en 0,4 % de CPU (`ROADMAP.md`, 2026-12-28).
**Evidencia:** las series son arreglos nuevos en cada `Update`, así que cada asignación dispara el cambio.
**Solución propuesta:** marcar «pendiente» y dibujar una vez con `DispatcherQueue.TryEnqueue`.
**Criterio de aceptación:** un contador en `Draw` da una llamada por gráfica y latido.

### P-03-04 · Filtrar Instalados o Servicios reconstruye la lista entera en cada tecla
**Área:** Rendimiento · **Severidad:** Bajo · **Confianza:** Media · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `src/Timonel.Core/ViewModels/InstalledViewModel.cs:113` y `:145-150`; `src/Timonel.Core/ViewModels/ServicesViewModel.cs:151` y `:239-247`.
**Estado:** nuevo
**Problema:** `Rows.Clear()` seguido de un `Add` por fila, cada uno con su aviso a la `ListView`. En Servicios se crean además objetos `ServiceRow` nuevos (unas 300 en «Todos»).
**Impacto:** posible retraso al escribir en la búsqueda en un equipo modesto. Falta medir; la virtualización limita los contenedores creados.
**Evidencia:** lectura. `ConnectionsViewModel.Replace` ya resuelve lo mismo tocando solo la diferencia.
**Solución propuesta:** reutilizar las filas y quitar o insertar solo las que cambian; o esperar 150 ms sin teclas.
**Criterio de aceptación:** escribir en la búsqueda no crea filas nuevas para servicios que ya estaban.

### P-03-05 · Limpieza recorre dos veces las carpetas con antigüedad mínima, guarda la lista entera y no se puede cancelar
**Área:** Rendimiento · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Medio
**Ubicación:** `src/Timonel.Core/Cleanup/Cleaner.cs:36`, `:46`, `:92` y `:98-113`; `src/Timonel.Core/ViewModels/CleanupViewModel.cs` (`AnalyzeAsync`, `CleanAsync`); `src/Timonel/Pages/Cleanup/TemporaryPage.xaml:81-84`.
**Estado:** nuevo
**Problema:** `IsAbandoned` hace `FilesOf(unit).All(IsOld)` y `FilesOf` materializa toda la carpeta antes de mirar el primero, así que `All` no corta. Después `Measure` o `Clean` la vuelven a recorrer. El análisis y el borrado no reciben `CancellationToken` y la página solo enseña una barra sin fin.
**Impacto:** en «Archivos temporales» con muchos archivos, o cachés de npm y Yarn grandes, el doble de entradas leídas y una lista de `FileInfo` en memoria; si tarda, no hay forma de pararlo. Ocurre solo al analizar o limpiar.
**Evidencia:** lectura.
**Solución propuesta:** enumerar de forma perezosa (`EnumerateFiles` sin lista) y que `IsAbandoned` devuelva de una vez el tamaño y el recuento; añadir cancelación como en Archivos grandes.
**Criterio de aceptación:** una carpeta antigua se enumera una vez al analizar; una carpeta con un archivo reciente al principio se descarta sin recorrerla entera; hay botón Cancelar.

### P-03-06 · `measure.ps1` no mide lo que pasa con la app días abierta, y depende de los ajustes de quien mide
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

## Propuestas

### P-03-07 · No volver a enumerar todos los adaptadores de red en cada latido
**Área:** Rendimiento · **Tipo:** Propuesta · **Retorno:** Medio · **Esfuerzo:** Medio
**Ubicación:** `src/Timonel.Native/SystemReader.cs:103-105`.
**Problema:** `GetAllNetworkInterfaces()` más `GetIPProperties()` en cada adaptador activo, cada 2 s y en todas las secciones. Es de las API de .NET que más asignan para lo que aquí se usa (dos contadores).
**Impacto:** menos CPU y basura en el único coste que corre siempre con la ventana abierta. Antes, medirlo (ver H-1).
**Solución propuesta:** recordar los adaptadores con puerta de enlace y rehacer la lista con `NetworkChange.NetworkAddressChanged`, leyendo los contadores con `GetIfEntry2`.

### P-03-08 · Una sola lectura de procesos también para Limpieza y los restos
**Área:** Rendimiento · **Tipo:** Propuesta · **Retorno:** Bajo · **Esfuerzo:** Bajo
**Ubicación:** `src/Timonel/Shell/AppServices.cs:75` y `:255`.
**Problema:** `CleanupViewModel` tiene su propio `ProcessReader` de por vida (búfer de 1 MB o más, sus identidades y descripciones) y cada búsqueda de restos crea otro que vuelve a identificar todos los procesos.
**Impacto:** algo menos de memoria y de aperturas de procesos; solo las rutas en marcha hacen falta.
**Solución propuesta:** usar `ProcessMonitor.RefreshAfterChangeAsync` y sus rutas.

## Hipótesis por verificar

- **H-1 · Coste real del latido común.** `ReadNetwork` y la GPU corren en todas las secciones. Confirmar con `dotnet-counters monitor` (tasa de asignación, GC) y una traza en Inicio.
- **H-2 · Los `x:Bind` en `OneWay` contra objetos que no mueren dejan rastro por cada página visitada.** Las páginas enlazan ViewModels, filas y `Columns` que viven en `AppServices`, y ninguna llama a `Bindings.StopTracking()`. Las suscripciones escritas a mano sí están emparejadas; no he podido determinar estáticamente qué hace el código generado ni WinUI con las `ListView`. Confirmar con dos volcados (`dotnet-gcdump`) antes y después de 100 visitas, contando instancias de las páginas y de sus `*_Bindings*`.
- **H-3 · `IconCache` no tiene tope** (`IconCache.cs:18`): un `BitmapImage` por ruta vista, también de programas que se actualizan a carpetas con versión o de temporales. En días deberían ser cientos, no más. Confirmar contando entradas tras un uso largo.
- **H-4 · La búsqueda de archivos grandes ocupa hasta 8 hilos del grupo** (`LargeFiles.cs:55-63`, con espera activa en los ociosos). En el Ryzen 3 (8 lógicos) las demás `Task.Run` (latido, iconos) podrían esperar mientras dura. Confirmar abriendo Procesos durante una búsqueda y mirando la cola del grupo.
- **H-5 · winget se lanza y se lee desde la interfaz** (`WingetClient.cs:122` y `:132`): `Process.Start` y el análisis de las tablas corren en ese hilo. Coincide con lo anotado en el área 7. Confirmar con una traza al entrar en Programas, con el antivirus activo.

## Pendiente de verificar en ejecución

1. **P-03-01:** Conexiones → Medir consumo → minimizar 30 min con tráfico (navegación, una descarga) → anotar la memoria privada cada 10 min → restaurar, mirar el tirón y cuántas filas salen como «PID n».
2. **H-2 y fugas:** abrir la app, anotar memoria; 50 vueltas Procesos → Servicios → Programas → Inicio; esperar 10 s y anotar. Repetir: si sube en cada tanda, hay retención.
3. **MemoryKeeper:** cambiar de sección y, a los 2 s, desplazar una lista o mirar la gráfica: ver si la doble recogida bloqueante (`MemoryKeeper.cs:42-44`) produce un tirón. Medir la pausa con `dotnet-trace` (eventos GC). Es una decisión con medida de memoria; falta la de la pausa.
4. **Bandeja con vigilancias:** activar Auto-Kill y Zombie Finder, esconder y medir CPU y memoria 1 h.
5. **P-03-04:** en Servicios → Todos, escribir rápido en la búsqueda en el portátil.
6. **P-03-05:** analizar Limpieza con una carpeta temporal grande y cronometrar.

## Para otras áreas

- **Funcional / arquitectura:** con la página abierta y una vigilancia encendida, los temporizadores de 2 s y de 5 s pueden leer con muy poco intervalo entre sí (`ProcessMonitor.cs:26`, `DevelopmentWatch.cs:40`); los porcentajes de CPU y de E/S de ese tramo salen ruidosos y el Zombie Finder (umbral 0,5 %) podría reiniciar su cuenta. Además `ProcessesPage.OnUnloaded` llama a `Monitor.Pause()` aunque la vigilancia siga leyendo (`ProcessesPage.xaml.cs:83`). No reproducido.

## Puntos fuertes

- Una sola llamada para todos los procesos y lo invariable (ruta, descripción, dueño, línea de comandos) una vez por PID y hora de arranque, con las cachés rehechas solo con los vivos.
- Lecturas compartidas y sin solaparse (`ProcessMonitor`, `SystemMonitor`, `ServicesViewModel`).
- `RowSlot`, actualización por diferencia en Conexiones y `ShortCachePanel` en las listas largas; `x:Bind` en todas, sin `{Binding}` ni convertidores.
- Arranque de servicios recordado y olvidado solo al entrar o al cambiar.
- Historiales, gráficas (60 muestras), tráfico (60 s) y resultados de archivos grandes (200) con tope.
- Las páginas sueltan en `Unloaded` todo lo que suscriben a mano; la pila de navegación se vacía.
- Reglas de `CONTEXT.md` comprobadas: el latido para minimizada y escondida, las excepciones vienen apagadas, `MemoryKeeper` se llama donde dice. La única desviación encontrada es P-03-02.

## Para escalar

Nada que exija más capacidad. H-2 y P-03-01 (magnitud) necesitan medir en ejecución, no más lectura.

## Qué se revisó y qué no

- **Leído:** caminos repetidos completos (lecturas de procesos, sistema, GPU, servicios, conexiones y tráfico, sus ViewModels y páginas), `AppServices`, `MainWindow`, `Heartbeat`, `MemoryKeeper`, `DevelopmentWatch`, `UpdateReminder`, `IconCache`, `LineChart`, limpieza y archivos grandes, winget, arranque y tareas, `tools/measure.ps1`, `CONTEXT.md` y `ROADMAP.md`.
- **Por muestra** (búsqueda de enlaces, listas, suscripciones y esperas): el XAML de las páginas y diálogos; de `SettingsPage` y los diálogos no se leyó todo.
- **No abierto:** los trabajadores elevados de un solo encargo (cierre, servicios, lote de winget), instalador, actualizador (salvo descarga y consulta) y los excluidos (`bin/`, `obj/`, `tests/`, `installer/Output/`).

## Modelo

Sonnet 5.6 (`claude-sonnet-5-6`) · esfuerzo medium.

## Añadido por la conversación principal, tras medir en ejecución

### P-03-09 · La memoria crece con cada visita a una sección y no se recupera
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

### Medición con `tools/measure.ps1 -Seconds 8`

Sobremesa, 2026-12-28, versión 0.3.0, con `TIMONEL_DATA` en una carpeta temporal. Publicado 96,0 MB; arranque hasta la ventana 924 ms.

| Inicio | Procesos | Detalles | Rendimiento | Conexiones | Servicios | Todos | Programas | Arranque | Limpieza | Minimizada |
|---|---|---|---|---|---|---|---|---|---|---|
| 71,4 MB · 0,21 % | 91,4 · 0,18 | 99,7 · 0,09 | 96,4 · 0,13 | 92,3 · 0,07 | 93,9 · 0,07 | 97,7 · 0,07 | 94,1 · 0,06 | 103,7 · 0,09 | 94,1 · 0,32 | 93,9 · 0,01 |

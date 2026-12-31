# Timonel — Contexto

## Arquitectura

```
src/Timonel.Core     Lógica y ViewModels. net11.0 a secas: el compilador impide que dependa de Windows o de WinUI.
src/Timonel.Native   Llamadas a Windows. Implementa las interfaces de Core.
src/Timonel          La app WinUI 3: ventana, páginas y arranque.
tests/Timonel.Tests    Unitarias de Core, y de Native contra el Windows real.
tests/Timonel.UiTests  Abren la app compilada y la recorren con UI Automation.
```

Una sección nueva se declara en `Sections` (Core) y se le da su página en `MainWindow`. Las piezas se montan una vez en
`AppServices`; los ViewModels viven ahí, y cada página se crea una vez y se reutiliza. `Heartbeat` marca el ritmo de las
lecturas y se para con la ventana minimizada.

Los datos están en `%LocalAppData%\Timonel`: `settings.json`, `history.json`, `services.json` (los cambios de arranque
que se pueden deshacer), `updates.json` (el historial de actualizaciones), `crash.log` y la carpeta
`update` (la descarga de una versión nueva de Timonel). La variable `TIMONEL_DATA` cambia la carpeta; la usan los UI tests y
`installer\test.ps1`.

Los UI tests ponen además sustitutos con otras cuatro variables, que solo existen en Debug: `TIMONEL_WINGET` (un winget de mentira),
`TIMONEL_REGISTRY` (una clave de prueba), `TIMONEL_TRAFFIC` (un medidor de red de mentira) y `TIMONEL_RELEASES` (una carpeta que hace de
GitHub).

## Reglas

- **Cerrar procesos.** Se puede cerrar un proceso o un programa entero, salvo los críticos de Windows y los protegidos.
  Todo pasa por `ProcessKiller`. Los cierres de varios programas y los automáticos («Cerrar todos», Auto-Kill, atajo
  global) van por `CloseDevelopment`, que deja abierto lo que no sea de desarrollo.
- **Conexiones no pregunta nada fuera del equipo.** Se enseña la dirección y no su nombre, porque averiguarlo la enviaría al
  servidor de DNS. Si es internet o la red local sale del rango de la dirección.
- **Lo que Windows no dice no se inventa.** De UDP no se sabe con quién habla sin medir, y un estado que no llega se enseña como «—».
- **Medir la red es lo único que mantiene abierto un proceso con permiso**, `MeterWorker`. Solo cuenta, no recibe nada, y termina
  cuando se suelta la tubería, también si Timonel se cae. Se para al salir de Conexiones y al esconder la ventana.
- **La sesión de seguimiento es de Windows, no del proceso.** Lleva un nombre fijo, y al empezar se para la que quedara. Si la para otro,
  `MeterWorker` termina, y no toca la que haya ahora con ese nombre.
- **Solo pide permiso para cerrar quien elige un programa a mano**: `ProcessKiller.Close`, si Windows no deja, y una vez para
  todos sus procesos. `CloseDevelopment` nunca lo pide, porque a veces no hay nadie delante. Con un programa tuyo que corre como
  administrador muchas veces no hace falta: Windows protege su memoria, pero lo deja cerrar. Con los de un servicio, sí.
- **El proceso elevado que cierra no lee los ajustes**, así que los protegidos por el usuario se comprueban antes. Él vuelve a
  comprobar la hora de arranque, los críticos y los servicios de `ServiceRules`. Con uno intocable en el encargo, no cierra
  ninguno.
- **Encender el Auto-Kill enseña antes lo que cerraría**, y si no se pueden leer los procesos, lo dice y pregunta. Hasta que se acepta no se
  guarda nada (`SettingsViewModel.SetAutoKillAsync`).
- **Lo que cierra sin preguntar viene apagado**, y sus límites tienen un mínimo que vale también para un `settings.json`
  editado a mano.
- **La línea de comandos de un proceso no se enseña ni se guarda.** Solo lo que `LaunchSummary` saca de ella.
- **Un proceso es su PID y su hora de arranque.** Windows reutiliza los PID; con solo el número se cerraría otro.
- **Las filas no se mueven mientras se usan**, con el ratón, el teclado o un menú abierto en la lista.
- **Nada de COM mientras WinUI coloca elementos.** Una función de `x:Bind` se ejecuta en ese momento, y una llamada COM ahí
  deja entrar otros mensajes a mitad del trabajo: la carga de iconos cerraba la app de vez en cuando.
- **Sin administrador por defecto.** La app corre como el usuario. Lo que necesita permisos lo hace `ServiceWorker`: el
  mismo ejecutable abierto con `--service`, sin ventana, que cumple un encargo y termina.
- **Lo que se publica es código nativo** (`PublishAot`), porque el mismo ejecutable se abre como administrador y .NET obedece a
  variables de entorno que escribe cualquier programa del usuario. `installer\common.ps1` se niega a empaquetar otra cosa. Obliga a
  tres cosas: el JSON pasa por `StoreJson` o `PipeJson`, COM va con `[GeneratedComInterface]`, y a una lista de WinUI se le da un
  `List<T>`, un `T[]` o una `ObservableCollection<T>`. Con un `IReadOnlyList<T>` hecho con `[...]`, la app nativa no abre la página.
- **Los UI tests solo corren en Debug**, y lo comprueban: en Release no existen los sustitutos y tocarían el equipo. Con `verify.ps1
  -Full` conducen la app nativa; sueltos, la compilada.
- **El proceso elevado no se fía de quien lo llama.** Vuelve a comprobar el encargo entero con `ServiceCommand.Parse`, y
  se niega con los servicios de `ServiceRules`: los que sostienen Windows y los que lo protegen. No lee ajustes ni recibe
  listas: esa lista no se puede acortar desde fuera.
- **Lo que Limpieza borra no vuelve**, así que solo toca lo que se puede rehacer, en carpetas de este usuario escritas en
  `CleanupCategory`. De los temporales, cada cosa se quita entera o no se toca, y solo tras una semana sin cambios. No
  sigue enlaces, y no limpia un navegador abierto. Lo que pide administrador se deja a la limpieza de Windows. Al cancelar, una caché se
  deja a medias, pero lo temporal que ya se empezó se acaba.
- **Una lista que se filtra cambia solo la diferencia** (`RowList.Show`), con las mismas filas. Vaciarla y rellenarla costaba el triple de
  procesador en Servicios, y perdía lo elegido.
- **La consulta diaria no toca la lista de actualizaciones con una pregunta abierta**, que puede ser sobre ella. Lo que ya se dio por
  actualizado y winget sigue ofreciendo vuelve como nuevo.
- **Las medidas de una página salen de `PageLayout`**, y no se escriben en ella: con menos de 620 de alto se aprietan todas a la vez. En la
  ventana más pequeña tienen que caber tres filas enteras, también con un aviso abierto (`NarrowWindowTests.Lists_KeepThreeRows`).
- **El título de una página es un `controls:PageTitle`, y está en el mismo sitio en todas.** Una página con ancho máximo lo pone en la columna de
  un `Grid`: con `MaxWidth` en el panel, WinUI lo centra. Las filas y las cabeceras de una lista llevan los estilos de `App.xaml`
  (`RowStyle` con `HeaderStyle`, y sus variantes `Check` y `Tree`), que van a la par.
- **El margen derecho de una cabecera no se escribe a mano: lo pone `RowEdge`**, que mide una fila. WinUI redondea el ancho de las filas y
  deja un hueco de hasta 4 que cambia con la ventana y con la escala de la pantalla. Con un margen fijo, o fallaba la laptop o el de sobremesa.
- **El resultado de algo sale debajo de los botones**, para no moverlos. En una página con pestañas lo lleva `TabHost`: se enseña en la pestaña
  que se ve, dice de cuál es si no es la suya, y se cierra al cambiar.
- **Un buscador dice qué busca con `controls:SearchHint.Says`**, no con `PlaceholderText`, que se corta si no cabe.
- **La carpeta temporal no se da por buena**: la dicen las variables de entorno. Entre los perfiles solo vale `LocalAppData\Temp`, y fuera,
  ni la raíz de una unidad ni carpetas del usuario o de Windows (`CleanupFolders.IsTemporary`).
- **Los archivos grandes van a la papelera**, y nunca los de Windows, de un programa o de un proyecto (`node_modules`,
  carpetas que empiezan por punto).
- **Desactivar algo del arranque no borra nada.** Se escribe la misma marca que el Administrador de tareas, así que los dos
  dicen siempre lo mismo. El proceso elevado solo marca nombres que ya estén en la lista de todos los usuarios.
- **De las tareas programadas, solo las que se ejecutan al iniciar sesión**, y ninguna de `\Microsoft\Windows`. Se activan y se
  desactivan, nunca se borran ni se modifican. El proceso elevado comprueba lo mismo con la ruta que le da Windows.
- **Los UI tests no tocan el registro.** `TIMONEL_REGISTRY` les da una clave de prueba, y solo existe en Debug. Con ella, la
  app tampoco ve las tareas programadas.
- **Un lote con permiso no se puede ampliar.** La lista de programas va en la línea de comandos que se aprueba, y
  `WingetWorker` la vuelve a comprobar con `ProgramOrder.Parse`. Por la tubería solo le llegan un puesto de esa lista, una
  vez cada uno, y la orden de parar. Si Timonel se cierra, acaba el instalador en marcha y termina.
- **El proceso elevado usa el winget de `Program Files\WindowsApps`**, donde solo escribe el sistema. El de la carpeta del
  usuario lo podría cambiar cualquier programa sin permisos.
- **Una lista importada no es de fiar.** Solo cuentan los identificadores y los nombres de los dos catálogos conocidos,
  nunca las direcciones que traiga, y nada se instala sin elegirlo y confirmarlo. Los nombres se limpian, y la pregunta empieza por el
  identificador.
- **La salida de winget no se lee por sus palabras**, que cambian con el idioma de Windows. Las tablas se cortan por el
  puesto de cada columna en pantalla (un carácter chino ocupa dos), los fallos salen del código y la fase, de la forma de las líneas.
  Delante de cualquier tabla puede ir «Error al intentar actualizar el origen: winget»: los anclados se reconocen porque la frase que
  los presenta acaba en dos puntos.
- **Una consulta a winget tiene tiempo máximo; una instalación, no.** Cortar un instalador dejaría el programa a medias.
- **Un instalador en marcha no se corta.** Cancelar detiene una descarga; si ya instala, termina ese programa y no empieza
  el siguiente.
- **Los restos se buscan al ir a ofrecerlos**, y no al desinstalar: si no se está en Instalados esperan a la próxima visita, y entretanto el
  programa puede haber vuelto.
- **Un trabajo de winget a la vez en toda la app**, con `ProgramWorker`. Windows no admite dos instalaciones simultáneas.
- **El nombre de un programa no es de fiar.** Lo escribe su instalador, y `LeftoverFinder` saca de él carpetas que se pueden
  borrar: no sale de sus carpetas base, no sigue enlaces, no ofrece carpetas compartidas ni lo que use o tenga dentro otro programa, y
  todo va a la papelera.
- **Un solo diálogo a la vez**, con `DialogGate`. WinUI lanza si se abre un segundo. El panel propio de un diálogo no desplaza: un texto que
  pueda ser largo va dentro de un `ScrollViewer`, o se corta.
- **Intro no hace perder nada sin leerlo.** Una pregunta que borra, desinstala o cierra varios procesos deja «Cancelar» por defecto
  (`isActionDefault: false`). Cerrar un solo programa no, como en el Administrador de tareas.
- **Una palabra para cada cosa.** Los procesos se cierran, no se finalizan. «Arranque» es la sección; en un servicio es su «tipo de inicio», como
  en la app Servicios de Windows.
- **Un fallo termina con algo que se pueda hacer**: dónde probar a mano, o qué lo suele impedir.
- **Lo que aparece en la página se anuncia** con `controls:Accessible.Announces`: el `LiveSetting` de WinUI solo lo marca, no avisa. No se
  pone en lo que cambia en cada lectura. Lo que se desplaza sin tener dentro nada que coja el foco lleva `ScrollsWithKeyboard`.
- **Un botón que se desactiva al pulsarlo conserva el foco** (`Accessible.KeepsFocus`). `FlowPanel` ya lo hace con los suyos; en otra
  fila de botones se pone a mano. No se usa `AllowFocusWhenDisabled` directamente: cada botón apagado sería una parada del tabulador.
- **Un ajuste lleva su explicación en `HelpText`**, y su error si lo tiene (`SettingsPage.Explain`). Un botón que se repite en cada fila dice
  sobre qué actúa, con `Accessible.ActsOn`.
- **Ningún ancho o alto fijo para un texto.** Las filas llevan `MinHeight`, y las columnas se multiplican por `TextScale`
  (`IScaledColumns` en las listas grandes, `{controls:Scaled}` en lo demás).
- **Una fila de botones va en un `FlowPanel`**, no en un `StackPanel` horizontal, que corta lo que no cabe sin avisar.
  `AppSession.AssertFitWhenNarrow` comprueba que todos se ven con la ventana al mínimo.
- **Los paquetes son los de `packages.lock.json`**, y solo de nuget.org. `verify.ps1` y el instalador restauran en modo bloqueado. El
  compilador nativo es uno de ellos y va con el SDK: al cambiar de SDK o de paquete, `dotnet restore --force-evaluate` y se suben.
  La versión del SDK está también en `.github\workflows\verify.yml`: si no se cambia allí, GitHub falla en ese primer paso.
- **GitHub pasa `verify.ps1` en cada `push` a `main`**, en un equipo limpio y sin permiso para escribir nada. Es una segunda red: los UI tests no
  corren allí, y `release.ps1` sigue exigiendo `verify.ps1 -Full`.
- **La ventana solo se esconde si el icono de la bandeja está puesto** (`Notifier.IsKept`). Sin él, la X cierra: no puede
  quedar un Timonel al que no se pueda llegar.
- **Si Timonel se abre con Windows lo dice el registro**, no `settings.json`: también se cambia en Arranque y en el
  Administrador de tareas. Lo abre con `--background`, que no enseña la ventana si hay icono en la bandeja.
- **Un archivo de datos que no se pudo leer no se vuelve a escribir** hasta abrir Timonel otra vez (`JsonFile`): lo leído sería un vacío,
  y guardarlo borraría lo bueno. Lo que no se consigue guardar lo cuenta `DataReport` en la ventana.
- **Los `null` puestos a mano se quitan al leer**: un ajuste vuelve a ser el de fábrica, y de una lista se va ese elemento. Un registro al
  que le falta un dato es un archivo dañado, y se aparta.
- **Un solo Timonel por carpeta de datos**, con `SingleInstance`. Dos se pisarían los ajustes.
- **Los UI tests corren en un escritorio aparte**, con `tools\run-hidden.ps1`, para no molestar a quien los lanza. Allí no
  hay barra de tareas, y `Taskbar` pone una de mentira.
- **El proceso de los UI tests conoce la escala de la pantalla** (`AppSession`). Sin eso, al 125 % Windows le daba otras medidas, y las pruebas
  de la ventana mínima miraban una mayor. El mínimo de verdad es el menor entre 500×480 y media pantalla: 500×408 en la laptop.
- **Una prueba que aquí no se puede hacer sale como omitida, nunca como superada**: `[FactWhen(...)]`, con su motivo. `verify.ps1` las
  nombra al final, y falla si un filtro no encuentra ninguna prueba.
- **Ninguna copia de la app sobrevive a los UI tests** (`Leftovers`), ni aunque falle el constructor de una clase, que es cuando xunit no llama a
  `Dispose`. En su escritorio oculto no se vería, y `release.ps1` se niega a empezar con un Timonel abierto.
- **`verify.ps1` y `release.ps1` no dejan que el equipo se suspenda** (`tools\keep-awake.ps1`): la laptop con batería se dormía a los cuatro
  minutos, y fallaban las pruebas que esperaban algo.
- **Los UI tests nunca hablan con el winget de verdad.** `TIMONEL_WINGET` les da uno de mentira, y solo existe en Debug.
- **`services.json` no es de fiar**: lo puede escribir cualquier programa del usuario. De ahí solo sale qué servicio y a qué arranque
  volver; el nombre que se enseña y el arranque actual los dice Windows (`ServiceManager.Undoable`).
- **Un cambio de servicio se comprueba leyéndolo después.** Windows contesta al aceptar la orden, no al cumplirla, y un «no» del
  proceso elevado puede llegar con el trabajo a medias.
- **Minimizada o en la bandeja no trabaja.** Ninguna página lee nada mientras la ventana no se ve. Hay dos excepciones que vienen
  apagadas: `DevelopmentWatch` (Auto-Kill y Zombie Finder) y la consulta diaria a winget de `UpdateReminder` (`NotifyUpdates`). Otra viene
  encendida: la consulta diaria a GitHub, también de `UpdateReminder` (`CheckForNewVersion`).
  Y medir la red, si se minimiza sin salir de Conexiones: el total es desde que se empezó, y se recoge cada diez segundos sin pintar nada.
- **Los UI tests no pueden tocar los procesos de quien los lanza.** Los de cierre en lote arrancan la app con todos los
  ejecutables de fábrica protegidos y usan una copia de `ping.exe` con nombre propio.
- **Las páginas no se tiran** (`NavigationCacheMode="Required"` en su XAML; puesto desde fuera, después de navegar, no hace nada). WinUI no
  devuelve entera su memoria: 160 visitas a Ajustes pasaban de 130 a 260 MB, y ahora se quedan en 129. Lo de entrar y salir va con
  `PageVisits.Track` y no con `Loaded` y `Unloaded`, que al ir y volver deprisa llegan cruzados; y al salir se quita lo elegido donde se
  cierra o se cambia algo.
- **Lo que se deja de usar se devuelve.** `MemoryKeeper` recoge al cambiar de sección, al minimizar y después de recorrer
  el disco. Las listas largas usan `ShortCachePanel`.
- **Cada texto lleva sus dos idiomas juntos**: `T("Cerrar", "Close")` en C#, y `{controls:T Es='Cerrar', En='Close'}` en
  XAML. `TextsTests` busca en el código los que falten. No se guardan en un campo estático: se quedarían en el idioma del
  primer uso. Las enumeraciones van con `Texts.List`, y lo que cuenta cosas concuerda en número.
- **Las fechas y los decimales siguen la región de Windows**, no el idioma de la app.
- **Timonel solo ejecuta su propia actualización si es exactamente la publicada.** `AppRelease.Parse` no acepta otro nombre,
  otra dirección ni un release sin `.sha256`, y el archivo se queda cogido desde antes de comprobarlo hasta que está en marcha,
  y se abre por su ruta real (`FinalPath`), sin los enlaces por los que se llegó a él.
  El hash sale del mismo sitio que el instalador: protege de una descarga alterada, no de que alguien entre en la cuenta de
  GitHub.
- **Nunca ofrece una versión anterior.** Una versión mala se arregla publicando otra mayor.
- **Las notas de una versión se cortan por sus títulos** (`## English` y `## Descarga / Download`). Los escribe `release.ps1` y los
  lee `AppRelease`: si cambian en uno, cambian en el otro.
- **La versión solo está en `Directory.Build.props`**, y la cambia `release.ps1`.
- **Un corte que falla al subirse se termina con `release.ps1 -Resume`**, no a mano: sube el instalador que ya se compiló, y comprueba que es
  ese. Todo `release.ps1` va dentro de un `try` con `catch`: con `Continue`, un error en una comprobación se la saltaría.
- **Los finales de línea los fija `.gitattributes`**, no el git de cada equipo: LF en el repositorio y CRLF en la carpeta.
- **Timonel se instala en Program Files.** Se vuelve a abrir a sí mismo como administrador, y en una carpeta del usuario
  cualquier programa podría cambiarle el ejecutable antes.
- **Cuando Windows o un instalador piden cerrar, Timonel se cierra**, también en la bandeja (`Notifier.Ending`). Con una
  instalación en marcha dice que no.
- **El instalador vacía su carpeta antes de copiar**, así que no deja elegirla y se niega con una que no sea de Timonel.
- **Nada bloqueante en el hilo de la interfaz.** Las lecturas van en `Task.Run`.

## Decisiones

| Fecha | Decisión | Motivo |
|---|---|---|
| 2026-12-27 | WinUI 3 y no Tauri | Reutiliza la lógica de WingetUSoft y evita WebView2: ProcessDevKill midió 440-480 MB contando sus procesos (en otro equipo) |
| 2026-12-27 | .NET 10 y no .NET 11 | El soporte de ambos termina el 14/11/2028, y WingetUSoft ya está probado con .NET 10. Sustituida por la de .NET 11 |
| 2026-12-27 | `Microsoft.WindowsAppSDK.WinUI` y no el metapaquete | El metapaquete arrastra AI y ML. Con el componente, la 2.7.2 publica 94,4 MB; WingetUSoft midió 150 MB con la 2.4.0 completa |
| 2026-12-27 | `CopyXamlResourcesToPublish` en el `.csproj` | Sin empaquetar, `publish` no copia los `.xbf` ni `Timonel.pri` |
| 2026-12-27 | `Timonel.Native` y no `Timonel.Windows` | Un espacio de nombres `Timonel.Windows` taparía a los `Windows.*` de WinRT |
| 2026-12-27 | Un fallo no controlado cierra la app | Tras un error desconocido no se sabe en qué estado quedó, y esta app cerrará procesos |
| 2026-12-27 | Procesos con `NtQuerySystemInformation` y no con `System.Diagnostics.Process` | Una sola llamada da todo, también de procesos ajenos, sin abrir cada uno ni ser administrador |
| 2026-12-27 | La lista enlaza huecos (`RowSlot`) y no filas | Mover elementos en un `ListView` le quita la selección, y aquí pasaría cada dos segundos |
| 2026-12-27 | Columna E/S y no Disco | El contador de Windows por proceso mezcla disco, red y dispositivos; llamarlo disco sería falso |
| 2026-12-27 | La red suma solo adaptadores con puerta de enlace | Los virtuales de Hyper-V y WSL contarían dos veces el mismo tráfico |
| 2026-12-27 | Un hueco en la gráfica y no un cero cuando no hay dato | Al minimizar o cambiar de red no se sabe qué pasó |
| 2026-12-27 | En Desarrollo, una fila por proceso y no por programa | Veinte `node.exe` agrupados no dicen cuál es cuál, que es a lo que se viene |
| 2026-12-27 | La carpeta de trabajo se lee de la memoria del proceso | Windows no la ofrece de otra forma; en procesos ajenos o elevados no se puede y se queda sin proyecto |
| 2026-12-27 | Avisos con el icono de notificación clásico, sin icono propio en el aviso | Los modernos exigen un servidor COM en una app sin empaquetar. Con icono, Windows rechaza el aviso entero si no mide lo justo |
| 2026-12-27 | El atajo pide siempre dos pulsaciones | En ProcessDevKill se podía quitar; un cierre masivo con una sola tecla mal pulsada no compensa |
| 2026-12-27 | Un proceso elevado por encargo, y no la app entera elevada ni un servicio propio | Pide permiso solo cuando hace falta, y lo que corre con él son unas pocas líneas |
| 2026-12-27 | Solo los servicios del catálogo, sin poder añadir otros | El resto de servicios de Windows llega en la fase 6, con sus propias reglas. Sustituida por la de `ServiceRules` |
| 2026-12-27 | No se detienen en cadena los servicios que dependen de otro | Se dice cuáles son: detener algo que no se ha pedido sería una sorpresa |
| 2026-12-27 | winget por su línea de comandos y no por su API COM | Es lo que ya usa WingetUSoft y está probado; la API no aporta aquí nada que falte |
| 2026-12-27 | «Actualizar todo» deja fuera las versiones desconocidas | winget las sigue ofreciendo después de instalarlas: se reinstalarían cada vez. Se pueden elegir a mano |
| 2026-12-27 | `--exact` y `--source` al actualizar | Sin ellos, el identificador es una búsqueda y podría dar con otro programa |
| 2026-12-27 | Los restos van a la papelera | WingetUSoft los borra sin vuelta atrás. Las carpetas salen de una coincidencia de nombres, que puede fallar |
| 2026-12-27 | Los componentes de Windows no salen en Instalados | Quitar VCLibs o el Windows App Runtime rompe programas que no tienen nada que ver con ese nombre |
| 2026-12-27 | El permiso único viene apagado | Con él, corren como administrador también los instaladores que no lo necesitan |
| 2026-12-27 | El permiso único no vale para desinstalar | La orden de desinstalar de un programa de usuario está en una parte del registro que cualquiera puede escribir |
| 2026-12-27 | El permiso único no se ofrece a cuentas sin administrador | El permiso lo daría otra persona, y los programas acabarían instalados para ella |
| 2026-12-27 | Listas en el formato de `winget export`, con el nombre añadido | Sirven también con `winget import`, que ignora lo que no conoce. Sin el nombre, los de Microsoft Store serían ilegibles |
| 2026-12-27 | Lo que se instaló con otro instalador sale de «Actualizar todo» | winget nunca podrá con ello (`0x8A15008E`), y su consejo de desinstalar no sirve con Edge, que no se puede quitar |
| 2026-12-27 | Arranque usa botones y no un interruptor en cada fila | Al reciclar filas, un interruptor puede avisar de un cambio que nadie hizo, y aquí cambiaría otro programa |
| 2026-12-27 | Buscar archivos grandes con varios hilos y enseñarlos según aparecen | Con uno pasaba de 45 s en este equipo; con ocho son 20 |
| 2026-12-27 | Se puede tocar cualquier servicio menos los de `ServiceRules` | Una lista de permitidos no llegaría a lo que instala cada uno. El antivirus, el firewall y las piezas de Windows quedan fuera |
| 2026-12-27 | En Todos, la memoria de un servicio es solo la de su proceso | De los `svchost` cuelgan programas que no son suyos |
| 2026-12-27 | Detalles y Usuarios son vistas de Procesos y no secciones | Son los mismos procesos y las mismas acciones, agrupados de otra forma |
| 2026-12-27 | «Windows y administrador» juntos en Usuarios | Sin permisos de administrador, Windows no siempre dice de quién es un proceso elevado. Medido el 2026-12-29 en Windows 11 (26300): de 14, dijo el dueño de 9 |
| 2026-12-27 | La fila de un usuario no se puede cerrar | Serían todos sus programas de golpe, también Timonel |
| 2026-12-27 | Licencia GPL-3.0 | La misma que ProcessDevKill. Lo que viene de WingetUSoft es MIT, que se puede incluir en un proyecto GPL |
| 2026-12-27 | Recoger la memoria a propósito | .NET no ve lo que ocupan las páginas de WinUI y no pasaba nunca: la app llegaba a 141 MB. Los ajustes del recolector y precompilar se probaron y apenas cambian nada |
| 2026-12-27 | .NET 11 | El SDK 10 ya no está en el equipo de sobremesa, y mantener dos no aporta nada. En la laptop hay que instalar el 11 antes de compilar |
| 2026-12-27 | Solo español e inglés, juntos en el código y no en `.resw` | Con dos idiomas, el compilador impide que falte uno y se revisan a la vez. `Timonel.Core` no puede leer `.resw`. Un tercero obligaría a cambiarlo |
| 2026-12-27 | El idioma se aplica al volver a abrir | Los ViewModels guardan textos ya escritos: cambiarlo en marcha dejaría la app a medias |
| 2026-12-27 | La bandeja viene apagada | Quien pulsa la X espera que el programa se cierre |
| 2026-12-27 | En Conexiones, solo la dirección, sin opción para ver nombres | Timonel no envía nada fuera del equipo |
| 2026-12-27 | El consumo, con el seguimiento de eventos y no con los contadores de cada conexión TCP | Los contadores también piden permiso, y se dejan UDP, que es buena parte de la navegación |
| 2026-12-27 | El lado de aquí se busca en la tabla de conexiones | En lo recibido, Windows no deja claro a qué llama origen y a qué destino |
| 2026-12-29 | Publicar en nativo y no un segundo ejecutable para lo elevado | Cierra de una vez `DOTNET_ROOT`, los ganchos, `DOTNET_GCPath`, el perfilador y el puerto de diagnóstico, con un solo ejecutable. Medido a la vez que la anterior: 76 MB y no 97, abre en unos 200 ms y no 400, y usa entre 6 y 10 MB menos. A cambio, .NET va dentro: sus parches de seguridad solo llegan publicando una versión, y `crash.log` no da números de línea |
| 2026-12-28 | Inno Setup, como en WingetUSoft y FormatDiskPro | Ya está probado y funciona sin empaquetar la app |
| 2026-12-28 | El instalador descarga .NET 11 si falta, con versión y SHA-256 fijos | Se ejecuta como administrador: tiene que ser justo el que se comprobó. Dentro, la instalación ocuparía unos 84 MB más. Sustituida por publicar en nativo |
| 2026-12-28 | GPL con un permiso adicional para el Windows App SDK | WinUI no es software libre. Sin ese permiso, quien redistribuyera una versión modificada no lo tendría claro |
| 2026-12-28 | Avisar de versiones nuevas viene encendido | Es lo único que Timonel pide a internet por su cuenta. Sin él, casi nadie recibiría los arreglos. No envía nada, y nada se instala sin pedirlo |
| 2026-12-28 | Solo se actualiza la copia que puso el instalador | A una compilada a mano le instalaría otra al lado |
| 2026-12-28 | `release.ps1` lo lanza el usuario | Sube a GitHub y publica, y eso no se puede deshacer del todo |
| 2026-12-28 | La GPU se lee con `D3DKMTQueryStatistics` y no con los contadores de rendimiento | Dan lo mismo, comprobado, pero los contadores tardaron 3 segundos en este equipo y esto 8 ms. La estructura está poco documentada: si Windows la cambiara, la GPU no se enseñaría o lo cazaría `Gpus_HaveSensibleFigures` |
| 2026-12-28 | Las tareas se cambian sin permiso, y solo si Windows se niega se pide | Quien la creó puede cambiarla, y de antemano no se sabe quién fue |
| 2026-12-28 | Las tareas, con la API COM del Programador y no con `schtasks` | Lo que escribe `schtasks` cambia con el idioma de Windows. Leerlas tarda un cuarto de segundo |

## Falsos positivos verificados

Lo que una auditoría propuso y no era un fallo. No hay que volver a señalarlo salvo que cambie el código.

| Fecha | Propuesto | Por qué no lo es |
|---|---|---|
| 2026-12-28 | «Quitar» y «Mostrar», en Protegidos y Actualizaciones ocultas, no se alcanzan con el teclado | Con Tab se pasa de la fila a su botón, comprobado con la app abierta |
| 2026-12-28 | Conexiones y Procesos llevan las filas a la lista de dos formas y una podría perder la selección | Las dos la conservan: Procesos la restaura por programa y Conexiones mueve la misma fila |
| 2026-12-28 | Auto-Kill puede cerrar algo por una lectura de CPU falseada | Solo mira la memoria |

## Auditorías

| Fecha | Alcance | Resultado |
|---|---|---|
| 2026-12-28 | Todo el repositorio en la 0.3.0, once áreas, sin Legal | [Informe](docs/auditoria/2026-12-28/INFORME.md): ningún Crítico y un Alto. Las tareas están en `ROADMAP.md` |
| 2026-12-28 | Primera tanda de correcciones | Cerradas AUD-006, AUD-017, AUD-018, AUD-019 y AUD-021, y la primera mitad de AUD-001. Ver `HISTORY.md` |
| 2026-12-29 | Segunda tanda: compilar, verificar y publicar | Cerradas AUD-001, AUD-023, AUD-027, AUD-028, AUD-029, AUD-110 y AUD-113 |
| 2026-12-29 | Tercera tanda: winget y Programas | Cerradas AUD-002, AUD-003, AUD-005, AUD-020, AUD-022 y AUD-026 |
| 2026-12-29 | Cuarta tanda: memoria, limpieza y pruebas | Cerradas AUD-004, AUD-007, AUD-008, AUD-024 y AUD-025 |
| 2026-12-29 | Quinta tanda: accesibilidad | Cerradas AUD-009, AUD-010, AUD-011, AUD-012 y AUD-013, ya después de la 0.4.0 |
| 2026-12-29 | Sexta tanda: ventana estrecha | Cerradas AUD-014, AUD-015 y AUD-016. No quedan abiertas de gravedad Medio ni superior |
| 2026-12-29 | Séptima tanda: seguridad y código | Cerradas AUD-030 a AUD-041 y AUD-094, todas de gravedad Bajo |
| 2026-12-29 | Octava tanda: datos y procesos elevados | Cerradas AUD-068 a AUD-074 y AUD-134, todas de gravedad Bajo |
| 2026-12-30 | Novena tanda: documentación | Cerradas AUD-098 a AUD-106. Ya no quedan abiertas de Documentación |
| 2026-12-30 | Décima tanda: acciones por error | Cerradas AUD-054, AUD-055, AUD-064 y AUD-067, todas de gravedad Bajo |
| 2026-12-30 | Undécima tanda: teclado y lector de pantalla | Cerradas AUD-047 a AUD-052, todas de gravedad Bajo |
| 2026-12-30 | GitHub Actions | Cerrada AUD-132, la segunda propuesta que se hace |
| 2026-12-30 | Duodécima tanda: publicación y diagnóstico | Cerradas AUD-107, AUD-108, AUD-109 y AUD-111, todas de gravedad Bajo |
| 2026-12-30 | Decimotercera tanda: avisos y textos | Cerradas AUD-060, AUD-061, AUD-062, AUD-063, AUD-066 y AUD-096, ya después de la 0.6.0 |
| 2026-12-30 | Decimocuarta tanda: rendimiento | Cerradas AUD-042 a AUD-045, todas de gravedad Bajo |
| 2026-12-30 | Decimoquinta tanda: ventana pequeña y actualizaciones | Cerradas AUD-053, AUD-056 y AUD-057, todas de gravedad Bajo |
| 2026-12-30 | Decimosexta tanda: lo que queda a la vista | Cerradas AUD-058, AUD-059, AUD-065 y AUD-097, ya después de la 0.7.0 |
| 2026-12-31 | Decimoséptima tanda: pruebas y medición | Cerradas AUD-046, AUD-075, AUD-076 y AUD-077, todas de gravedad Bajo |

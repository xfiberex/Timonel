# Área 05 · Accesibilidad y semántica · hallazgos provisionales

Commit auditado: bf33003. Profundidad exhaustiva. Estándar: WCAG 2.2 AA aplicado a escritorio.
Modelo: Sonnet 5.6 (claude-sonnet-5-6) · esfuerzo medium.

## Resumen y cobertura

0 Crítico, 0 Alto, 5 Medio, 6 Bajo. Una hipótesis (H1) puede subir a Alto si se confirma con la app abierta.

Lo básico está bien resuelto: no hay controles enfocables sin nombre en las evidencias, las filas de lista se leen de corrido y los colores salen de recursos de tema. Lo que falla es sobre todo lo que la app tiene que añadir por su cuenta: anunciar cambios de estado, decir si un grupo está desplegado, desplazar por teclado páginas sin controles y soportar texto grande.

Revisado y herramientas: ver «Qué se revisó y qué no», al final.

## Hallazgos

### P-05-01 · Ningún mensaje de estado ni error fuera de los InfoBar de resultado se anuncia al lector de pantalla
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

### P-05-02 · Rendimiento, Inicio y los diálogos de texto largo no se pueden desplazar con el teclado
**Área:** Accesibilidad · **Severidad:** Medio · **Confianza:** Confirmado · **Verificación:** ejecución, estática · **Esfuerzo:** Bajo
**Ubicación:** `src/Timonel/Pages/PerformancePage.xaml:8` (`<ScrollViewer>`), `src/Timonel/Pages/HomePage.xaml:8`, `src/Timonel/Shell/DialogGate.cs:43` (`Content = new ScrollViewer { Content = new TextBlock { ... } }`)
**Estado:** nuevo
**Problema:** el `ScrollViewer` de WinUI no es parada de tabulación y solo responde a flechas o AvPág si el foco está dentro. Rendimiento e Inicio no tienen ningún control enfocable, y el texto de las preguntas tampoco.
**Impacto:** quien no usa ratón no puede ver lo que queda bajo el borde. A 1106×733 la gráfica de Red de Rendimiento queda fuera; con la ventana mínima (500×400) Inicio corta «Procesos en ejecución» y «Tiempo encendido», y Rendimiento, con una sola columna y tarjetas de 236, deja fuera la mayoría. En las preguntas de cierre o borrado en lote, la parte de la lista que no cabe se confirma sin poder leerla en pantalla (WCAG 2.1.1, A). No es Alto: maximizar con Win+Flecha arriba recupera el contenido en pantallas normales y la tarea principal de la app no depende de estas páginas. En pantallas bajas o con texto grande esa salida no basta.
**Evidencia:** `evidencias/oscuro/06-rendimiento-tab.txt` (32 pulsaciones: solo menú y barra de título), `evidencias/oscuro/06-rendimiento.png`, `evidencias/minima/01-inicio.png`. La parte de los diálogos es estática.
**Solución propuesta:** `IsTabStop="True"` en esos `ScrollViewer` (con `UseSystemFocusVisuals="True"` y un `AutomationProperties.Name`), solo cuando haya algo que desplazar si se quiere evitar una parada inútil.
**Criterio de aceptación:** con la ventana mínima, Tab llega al contenido y flechas, AvPág y Fin recorren la página entera en Inicio y Rendimiento; lo mismo en una pregunta con 30 elementos.

### P-05-03 · El estado desplegado o plegado de un grupo, y la jerarquía, no se exponen en la fila
**Área:** Accesibilidad · **Severidad:** Medio · **Confianza:** Alta · **Verificación:** estática, ejecución (árbol UIA) · **Esfuerzo:** Medio
**Ubicación:** `src/Timonel.Core/ViewModels/ProcessRow.cs:147-161` y `ConnectionRow.cs:120-124` (`ToString`, sin `IsExpanded`, `CanExpand` ni `IsChild`); `src/Timonel/Pages/ProcessesPage.xaml:235-245` y `ConnectionsPage.xaml:223-233` (botón `IsTabStop="False"`); `ProcessesPage.xaml.cs:211-216` y `ConnectionsPage.xaml.cs:139-145` (flechas)
**Estado:** nuevo
**Problema:** el foco cae en la fila (`ListViewItem`), que no ofrece el patrón ExpandCollapse y cuyo nombre no dice si el grupo está desplegado. El botón que sí lo dice («Desplegar»/«Plegar») no recibe foco. Al pulsar Derecha o Izquierda no se anuncia nada. Las filas hijas solo se distinguen por el sangrado (`Margin="{x:Bind local:ProcessesPage.Indent(...)}"`), y las flechas no se indican en ninguna parte.
**Impacto:** en Procesos (Todos, Usuarios) y Conexiones, quien usa Narrador no sabe qué filas se abren, si la acción ha hecho algo ni si la fila siguiente es un hijo o el programa siguiente. Importa porque «Finalizar tarea» sobre un grupo cierra todos sus procesos y sobre un hijo solo uno (el diálogo lo dice, lo que evita que sea Alto). WCAG 4.1.2 (A) y 1.3.1 (A).
**Evidencia:** `evidencias/oscuro/02-procesos-arbol.txt`: la fila se llama «Microsoft Edge (20), CPU…, memoria…» y el estado solo está en un botón hijo sin foco. El «(20)» sugiere un grupo, pero no su estado.
**Solución propuesta:** como mínimo, añadir a `ToString` «plegado», «desplegado» y «dentro de {grupo}», y anunciar el cambio al usar las flechas. Mejor: un `ListViewItem` con peer que implemente `IExpandCollapseProvider` y `Level`, o `AutomationProperties.Level/ExpandCollapse` en el contenedor.
**Criterio de aceptación:** Narrador dice el estado al enfocar la fila y al cambiarlo, y distingue un hijo.

### P-05-04 · Las gráficas solo ofrecen su título al lector de pantalla y el historial solo se consulta con el ratón
**Área:** Accesibilidad · **Severidad:** Medio · **Confianza:** Alta · **Verificación:** estática, ejecución (árbol UIA) · **Esfuerzo:** Medio
**Ubicación:** `src/Timonel/Controls/LineChart.xaml.cs:172-179` (`ChartPeer`: tipo `Image`, `GetChildrenCore() => []`), `LineChart.xaml.cs:74` y `LineChart.xaml:27` (`PointerMoved`), `Pages/PerformancePage.xaml` (cinco gráficas)
**Estado:** nuevo
**Problema:** el nombre es «Gráfica de CPU, últimos dos minutos», sin mínimo, máximo ni tendencia. Los hijos se ocultan, así que tampoco se lee la escala (en Red, «100 KB/s» cambia sola). Los valores pasados solo salen en un globo al pasar el ratón: no hay forma de teclado.
**Impacto:** quien no ve la gráfica o no usa ratón tiene el valor actual (escrito al lado, como dice el comentario de la línea 171) pero nada de los dos minutos, que es lo que la gráfica añade: saber si hubo un pico. WCAG 1.1.1 (A) y 2.1.1 (A). No bloquea una tarea de actuación.
**Evidencia:** `evidencias/oscuro/06-rendimiento-arbol.txt`: cinco `Image` sin hijos ni texto de ayuda.
**Solución propuesta:** un resumen en `HelpText` o en `GetNameCore` («máximo 42 %, media 8 %, ahora 1 %»; en Red, las dos series con su unidad), calculado al pedirlo, sin región viva. Opcional: gráfica enfocable con Izquierda/Derecha para recorrer los valores.
**Criterio de aceptación:** Narrador en modo de examen dice máximo y valor actual de cada gráfica.

### P-05-05 · Alturas y anchos fijos cortan el texto con el tamaño de texto de Windows aumentado
**Área:** Accesibilidad · **Severidad:** Medio · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Medio
**Ubicación:** `src/Timonel/Pages/ProcessesPage.xaml:218` y `ConnectionsPage.xaml:204` (`<Grid Height="36">`); `ServicesPage.xaml:148` y `StartupPage.xaml:93` (`<Grid Height="52">`, con dos líneas de texto); `PerformancePage.xaml.cs:11,19` (`CardHeight = 236`); anchos fijos en `ServicesPage.xaml:113-115,151-153`, `StartupPage.xaml:67-68,97-98` y `src/Timonel.Core/ViewModels/ProcessColumns.cs:23-47`
**Estado:** nuevo
**Problema:** los `TextBlock` crecen con el ajuste «Tamaño del texto» (hasta 225 %) y sus contenedores no. En las filas de 52, dos líneas suman 35 px al 100 % (19 + 16); al 200 % rondan los 70. Las columnas numéricas (62 a 104 px) tampoco crecen y no tienen globo de ayuda en casi todas.
**Impacto:** quien usa texto grande ve recortados el nombre del servicio o del arranque y cifras de PID, memoria o estado. En Rendimiento la tarjeta se queda sin sitio para la gráfica. WCAG 1.4.4 (AA). El escalado de pantalla (DPI) no tiene este problema.
**Evidencia:** estática. Los píxeles exactos a cada porcentaje están por comprobar en ejecución; el recorte de las filas de 52 sale de la aritmética.
**Solución propuesta:** `MinHeight` en lugar de `Height`; anchos multiplicados por `UISettings.TextScaleFactor` en las clases de columnas (ya son un solo sitio en Procesos); tarjetas con `MinHeight`.
**Criterio de aceptación:** con el texto al 200 %, ninguna fila, cifra o tarjeta aparece cortada en Procesos, Conexiones, Servicios, Arranque y Rendimiento.

### P-05-06 · El foco salta cuando el botón que lo tiene se desactiva
**Área:** Accesibilidad · **Severidad:** Bajo · **Confianza:** Media · **Verificación:** ejecución (una captura), estática · **Esfuerzo:** Bajo
**Ubicación:** `src/Timonel/Pages/Programs/UpdatesPage.xaml.cs:60-63`, `ServicesPage.xaml.cs:72-73`, `StartupPage.xaml.cs:33`, `ProcessesPage.xaml.cs:191`, `Cleanup/TemporaryPage.xaml.cs:67`, `Cleanup/LargeFilesPage.xaml.cs:46`, `SettingsPage.xaml.cs:40`
**Estado:** nuevo
**Problema:** las acciones se desactivan durante el trabajo o al cambiar el estado (`CheckButton.IsEnabled = IsFree;`) y WinUI manda el foco a otro control. El proyecto ya resolvió este caso en `ConnectionsPage.xaml:73` (`AllowFocusWhenDisabled="True"`), pero solo ahí.
**Impacto:** tras actualizar, desactivar un arranque o detener un servicio, quien usa teclado pierde su sitio (WCAG 2.4.3, A; sin bloquear).
**Evidencia:** `evidencias/oscuro/10c-actualizando.png`: con «Actualizar todo» desactivado, el foco está en «Más opciones». Confirmar con teclado en las otras pantallas.
**Solución propuesta:** `AllowFocusWhenDisabled="True"` en esos botones, como en «Medir consumo», o mover el foco a la lista.
**Criterio de aceptación:** tras cada acción por teclado el foco queda en el mismo botón o en la fila afectada.

### P-05-07 · Los títulos de tarjeta de Rendimiento e Inicio no son encabezados
**Área:** Accesibilidad · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `src/Timonel/Pages/PerformancePage.xaml:46,69,92` (y Red y GPU), `HomePage.xaml:27,38,50`
**Estado:** nuevo
**Problema:** se ven como encabezados (`BodyStrongTextBlockStyle`) pero no llevan `HeadingLevel`. Ajustes sí usa `Level2` en sus secciones.
**Impacto:** con Narrador no se puede saltar entre tarjetas por encabezados; hay que leerlo todo (WCAG 1.3.1, A; molestia, sin pérdida de información).
**Evidencia:** lectura del XAML.
**Solución propuesta:** `AutomationProperties.HeadingLevel="Level2"` en esos títulos.
**Criterio de aceptación:** la tecla de encabezados de Narrador recorre las tarjetas.

### P-05-08 · Las explicaciones de Ajustes no están ligadas a su interruptor
**Área:** Accesibilidad · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática, ejecución (árbol UIA) · **Esfuerzo:** Bajo
**Ubicación:** `src/Timonel/Pages/SettingsPage.xaml:68-73`, `:213-218`, `:253-258`, `:314-319` (y los demás interruptores); errores en `:135-138` y `:266-271`
**Estado:** nuevo
**Problema:** cada interruptor tiene solo el título como nombre. La explicación es un `TextBlock` suelto, sin `DescribedBy` ni `FullDescription`; los errores tampoco se asocian a su campo.
**Impacto:** quien recorre con Tab oye «Auto-Kill, desactivado» sin «Cierra sin preguntar…», o «Pedir permiso una sola vez» sin que los instaladores corren como administrador. El texto está antes en el orden de lectura, por eso es Bajo (WCAG 1.3.1 y 3.3.2).
**Evidencia:** `evidencias/oscuro/18-ajustes-arbol.txt`: columna de ayuda vacía en todos.
**Solución propuesta:** `AutomationProperties.DescribedBy` hacia el texto (o `FullDescription`) en cada control; lo mismo para el campo y su error.
**Criterio de aceptación:** al enfocar cada interruptor, Narrador ofrece su explicación.

### P-05-09 · Botones «Quitar», «Mostrar» y «Deshacer» repetidos sin decir sobre qué actúan
**Área:** Accesibilidad · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `src/Timonel/Pages/SettingsPage.xaml:148-152`, `Dialogs/ProtectedDialog.xaml:21`, `Dialogs/HiddenUpdatesDialog.xaml:29-34`, `Dialogs/ServiceChangesDialog.xaml:29-34`
**Estado:** nuevo
**Problema:** el nombre accesible es solo el verbo. En Ajustes, además, la fila es un `Grid` de un `ItemsRepeater`, sin elemento que agrupe nombre y botón.
**Impacto:** con varios elementos, quien llega al botón por Tab o por la lista de botones oye «Quitar» varias veces (WCAG 2.4.6, AA; en los diálogos el elemento de lista da contexto, por eso Bajo).
**Evidencia:** lectura del XAML.
**Solución propuesta:** `AutomationProperties.Name` con el objeto: «Quitar {nombre}», «Mostrar {id}», «Deshacer el cambio de {servicio}».
**Criterio de aceptación:** cada botón tiene un nombre distinto.

### P-05-10 · El nombre leído de algunas filas omite datos visibles
**Área:** Accesibilidad · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática, ejecución (árbol UIA) · **Esfuerzo:** Bajo
**Ubicación:** `src/Timonel.Core/ViewModels/ProcessRow.cs:161` (falta E/S), `CatalogueViewModel.cs:27-32` y `UpdatesViewModel.cs:34-41` (falta el identificador de winget)
**Estado:** nuevo
**Problema:** la columna E/S se puede ordenar y no se oye; el identificador, que en pantalla distingue dos paquetes del mismo nombre (`CataloguePage.xaml:93`, `UpdatesPage.xaml:104`), no está en el nombre. Instalados sí lo incluye.
**Impacto:** ordenando por E/S no se sabe por qué ese orden; en el catálogo dos resultados homónimos suenan igual. Los textos hijos siguen en el árbol, así que el modo de examen llega (WCAG 1.3.1).
**Evidencia:** `evidencias/oscuro/02-procesos-arbol.txt`: el texto «15 KB/s» está en un hijo y no en el nombre de la fila.
**Solución propuesta:** añadir E/S a `ProcessRow.ToString` (cuando no sea cero) y el Id en catálogo y actualizaciones.
**Criterio de aceptación:** pruebas unitarias de `ToString` con esos campos.

### P-05-11 · El límite de Auto-Kill se lee con su máximo en notación científica
**Área:** Accesibilidad · **Severidad:** Bajo · **Confianza:** Confirmado · **Verificación:** ejecución (árbol UIA) · **Esfuerzo:** Bajo
**Ubicación:** `src/Timonel/Pages/SettingsPage.xaml:227` (`Maximum="1048576"`)
**Estado:** nuevo
**Problema:** el nombre que compone `NumberBox` para su cuadro es «Límite por proceso, en MB Mínimo256 Máximo1.048576e+06».
**Impacto:** Narrador lee una cifra ininteligible al entrar en el campo.
**Evidencia:** `evidencias/oscuro/18-ajustes-arbol.txt`.
**Solución propuesta:** bajar el máximo a un valor que WinUI escriba entero (por ejemplo 262144) y comprobarlo; si no basta, dar el nombre del cuadro interior a mano. Comprobar que el mínimo de los ajustes editados a mano sigue valiendo.
**Criterio de aceptación:** el árbol UIA no contiene «e+06».

## Propuestas

### P-05-P1 · Punto de referencia principal y atajos para saltar al contenido
**Área:** Accesibilidad · **Tipo:** Propuesta · **Retorno:** Medio · **Esfuerzo:** Bajo
**Ubicación:** `src/Timonel/MainWindow.xaml:57` (`ContentFrame`)
**Problema:** no hay `LandmarkType` ni `AccessKey` en la interfaz. Marcar el `Frame` como `Main` y dar `AccessKey` a las acciones frecuentes.
**Impacto:** quien usa lector de pantalla o teclado llega antes al contenido y a las acciones.

### P-05-P2 · Comprobar la accesibilidad en los UI tests
**Área:** Accesibilidad · **Tipo:** Propuesta · **Retorno:** Medio · **Esfuerzo:** Medio
**Ubicación:** `tests/Timonel.UiTests/NavigationTests.cs`
**Problema:** con Axe.Windows, o con un recorrido propio que falle ante nombres vacíos, regiones vivas sin evento o páginas desplazables sin parada de teclado.
**Impacto:** lo que se corrija ahora no se rompe después sin que nadie lo note.

### P-05-P3 · Más margen para la segunda pulsación del atajo
**Área:** Accesibilidad · **Tipo:** Propuesta · **Retorno:** Bajo · **Esfuerzo:** Bajo
**Ubicación:** `src/Timonel/Pages/SettingsPage.xaml:250`
**Problema:** son 3 segundos fijos, y Narrador puede tardar más en leer el aviso (por comprobar). No reabre la decisión de pedir dos pulsaciones; solo la duración.
**Impacto:** no es un incumplimiento: «Cerrar todos», en la app, hace lo mismo sin límite de tiempo.

## Hipótesis por verificar

- **H1 (sería Alto).** En `ProtectedDialog`, `HiddenUpdatesDialog` y `ServiceChangesDialog` la única acción es un botón dentro de un `ListViewItem` con `SelectionMode="None"`. El `ListView` es por defecto una sola parada de tabulación y puede que el botón interior no se alcance con teclado (2.1.1). Protegidos tiene alternativa (menú contextual de la fila de Procesos) y los servicios también (botón «Arranque»); actualizaciones ocultas, no. No hay captura de estos diálogos y no se encontró un UI test que lo cubra.
- **H2.** `HoldOrder` solo retiene las filas si el foco es `FocusState.Keyboard` (`ProcessesPage.xaml.cs`, `UpdateHold`; igual en Conexiones). Si el modo de examen de Narrador enfoca por programa, las filas cambiarían bajo el cursor cada dos segundos, y `OnRowsChanged` anunciaría una selección nueva en cada reordenación.
- **H3.** Los `InfoBar` de resultado tienen `Visibility` enlazada a `IsOpen`. Si al abrirse todavía están `Collapsed`, su anuncio propio podría perderse. Comprobarlo: afectaría a cerrar, limpiar, instalar, arranque y servicios, y subiría el alcance de P-05-01.
- **H4.** Contraste con el acento del usuario de este equipo (naranja), leído de las capturas claras: trazo #E37700 sobre #FDFDFE = 2,99:1 (`claro/06-rendimiento.png`, píxel 1010,283; 1.4.11 pide 3:1) y cifra blanca de la insignia sobre #E37700 = 3,04:1 (`claro/10-actualizaciones.png`; 4,5:1 para texto pequeño). Ambos salen de `AccentFillColor` y del `InfoBadge` de WinUI, no de un color elegido por la app; con el acento azul de fábrica se espera que pasen. En oscuro: trazo 7,31:1, insignia 11,99:1.
- **H5.** Idioma para el lector (3.1.1): se fija `PrimaryLanguageOverride` (`App.xaml.cs:32`), pero no se comprobó la propiedad Culture de UIA cuando la app va en un idioma distinto del de Windows. En las evidencias, los botones de la ventana se llaman «Minimize», «Maximize» y «Close» con la app en español; parecen de la plataforma, por confirmar.
- **H6.** La `TitleBar` aparece como parada de tabulación propia (`oscuro/*-tab.txt`), sin acción. Confirmar si se ve el foco en ella (2.4.7).
- **H7.** Alto contraste: no hay `ThemeDictionary` propio ni colores fijos en XAML o C#, y todos los pinceles son `ThemeResource` de WinUI. No se esperan pérdidas, pero hay que verlo (área bajo las gráficas, punto verde, candado).

## Pendiente de verificar en ejecución

1. H1: proteger un proceso, ocultar una actualización de prueba y hacer un cambio de arranque; abrir cada diálogo y, solo con teclado, intentar llegar a «Quitar», «Mostrar» y «Deshacer» (Tab, flechas).
2. Narrador (Win+Ctrl+Intro) en Procesos: enfocar un grupo, usar Derecha e Izquierda, recorrer en modo de examen durante 10 s sin tocar nada (H2).
3. Narrador o Accessibility Insights escuchando eventos: finalizar un proceso de prueba, limpiar, buscar sin resultados, añadir un ejecutable no válido (P-05-01, H3).
4. Ventana mínima, solo teclado: Inicio, Rendimiento y una pregunta de cierre en lote (P-05-02).
5. Tamaño del texto de Windows al 150, 200 y 225 %: Procesos, Conexiones, Servicios, Arranque, Rendimiento, Actualizaciones (P-05-05).
6. Los cuatro temas de contraste de Windows en Rendimiento, Procesos y Servicios (H7).
7. Actualizar, detener un servicio y desactivar un arranque con teclado; anotar dónde queda el foco (P-05-06).
8. App en inglés sobre Windows en español: voz con la que lee Narrador (H5).
9. «Efectos de animación» apagados: la transición de página no debe moverse.
10. Conexiones: faltan las capturas oscuras y claras (borradas); revisar árbol y orden de tabulación.

## Para otras áreas

- UX (6): `KeyboardAccelerator` Ctrl+F sobre la `Page` (`ProcessesPage.xaml:11`, `ConnectionsPage.xaml:11`) sin `KeyboardAcceleratorPlacementMode="Hidden"`: WinUI suele mostrar un globo «Ctrl+F» al pasar por cualquier punto de la página. Por comprobar.
- UX (6): `DialogGate.AskAsync` deja el botón que actúa como predeterminado para finalizar procesos, también en lote (`DialogGate.cs:36,46`): Supr seguido de Intro cierra. No incumple 3.3.4 porque hay confirmación.
- UX / QA: `evidencias/minima/06-rendimiento.png` muestra Inicio y no Rendimiento; revisar la captura antes de citarla.

## Puntos fuertes

- Todas las listas dan un `ToString` pensado para leerse, con estado crítico, protegido, inactivo y progreso de instalación.
- Cabeceras de ordenación con nombre que dice criterio y sentido (`ProcessesPage.xaml.cs`, `ShowSort`), además de la flecha visible.
- Las filas se quedan quietas cuando el foco es de teclado, y la selección sigue al programa y no al hueco.
- Flechas, Supr, Ctrl+F y menú contextual por teclado; el menú indica «Supr».
- La insignia de Programas tiene nombre («Programas, 3 actualizaciones»); buscadores, interruptores, barras de progreso y botones de solo icono tienen nombre.
- Red se distingue sin color (trazo discontinuo y leyenda que lo repite); los estados con punto verde llevan también texto.
- Preguntas destructivas sin vuelta atrás (borrar, papelera, desinstalar, deshabilitar) con Cancelar o Cerrar como predeterminado.
- `PageTitle` con `HeadingLevel="Level1"` en las secciones; diálogos con título.
- Colores por recursos de tema, sin valores fijos; sin animaciones propias; objetivos vistos de 24×24 o más (el expansor mide 28×28).
- Texto secundario con 6,18:1 en claro y 8,4:1 en oscuro (píxeles de `06-rendimiento.png`).

Observación 3 del encargo (el foco no va al contenido al entrar en una sección): no es un defecto. Es el comportamiento de `NavigationView`, el contenido queda a una o dos pulsaciones de Tab (`02-procesos-tab.txt`) y el orden es lógico.

## Para escalar

Nada que requiera más capacidad. H1 y H3 se resuelven con la app abierta.

## Qué se revisó y qué no

- Leídos enteros: `App.xaml(.cs)`, `MainWindow`, todas las páginas, diálogos y controles XAML con su código, `DialogGate`, `GlobalHotkey`, `Notifier`, `Heartbeat`, `DevelopmentWatch`, `CrashLog`, `UpdateReminder`, `ListFile`, `Program.cs`.
- Por muestra: ViewModels de `Timonel.Core` (solo `ToString`, textos de estado, columnas y filas); árboles UIA y órdenes de tabulación de las pantallas principales en oscuro; capturas de Procesos, Detalles, Rendimiento, Actualizaciones, Servicios, Limpieza, Ajustes e Inicio mínimo, no todas en los dos temas.
- No abiertos: `IconCache`, `TExtension`, `MemoryKeeper`, `AppServices`, `SingleInstance`, dobles de prueba de `Shell`; evidencias de Conexiones en los dos temas (no existen).
- Herramientas: búsquedas con grep, lectura de píxeles con `System.Drawing` sobre las capturas. Skill `winui:winui-code-review`, solo su lista de accesibilidad y la de colores fijos. Sin compilar, sin abrir la app, sin instalar nada.
- `references/quality-rules.md` de la skill no se abrió.

## Modelo real

Sonnet 5.6 (claude-sonnet-5-6), esfuerzo medium.

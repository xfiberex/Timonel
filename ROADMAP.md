# Timonel — Hoja de ruta

| Fase | Contenido | Estado |
|---|---|---|
| **1** | Base: solución, ventana, menú, página Inicio, pruebas y medición | ✅ Hecha |
| **2** | Procesos y Rendimiento, con puertos, procesos protegidos e historial de cierres | ✅ Hecha |
| **3a** | Desarrollo: proyecto y script de cada proceso, cierre en lote, Zombie Finder, Auto-Kill y atajo global | ✅ Hecha |
| **3b** | Servicios de desarrollo: SQL Server, PostgreSQL, MySQL, MongoDB, Redis, Docker e IIS | ✅ Hecha |
| **4a** | Programas: consultar y actualizar uno, varios o todos, con historial, versiones omitidas y programas ocultos | ✅ Hecha |
| **4b** | Programas: buscar e instalar, desinstalar y limpiar lo que deja el desinstalador | ✅ Hecha |
| **4c** | Programas: lote con un solo permiso de administrador, exportar e importar la lista, y aviso de novedades | ✅ Hecha |
| **5a** | Arranque: ver, activar y desactivar lo que se abre con Windows | ✅ Hecha |
| **5b** | Limpieza: temporales y archivos grandes | ✅ Hecha |
| **6a** | Todos los servicios de Windows, con búsqueda | ✅ Hecha |
| **6b** | Procesos: detalles y usuarios | ✅ Hecha |
| **7a** | Español e inglés | ✅ Hecha |
| **7b** | Bandeja del sistema | ✅ Hecha |
| **7c** | Abrirse con Windows, directamente en la bandeja | ✅ Hecha |
| **8** | Cerrar procesos elevados o de otros usuarios, con permiso en cada cierre | ✅ Hecha |
| **9a** | Conexiones: con qué equipos habla cada programa, y quién está conectado a este | ✅ Hecha |
| **9b** | Conexiones: cuánto consume cada una | ✅ Hecha |
| **10** | Instalador | ✅ Hecha |
| **11** | Publicación: licencia, corte de versiones y actualizarse solo | ✅ Hecha |
| **12** | GPU en Rendimiento (0.2.0) | ✅ Hecha |
| **13** | Tareas programadas en Arranque (0.3.0) | ✅ Hecha |

## Límites de coste

Se miden con `tools\measure.ps1` al cerrar cada fase, siempre en el mismo equipo: Ryzen 3 7320U con 7,2 GB de RAM.

Son del 2026-12-27, salvo la última. La CPU es del equipo entero, y el tamaño no cuenta el runtime de .NET. Desde la fase 4c, cada sección se mide 8 segundos y no 15.

El arranque es el de una copia recién publicada, y la primera vez varía mucho, de 1,5 a 3 s. Las siguientes son unos 0,75 s.

| | Fase 1 | Fase 2 | Fase 3a | Fase 3b | Fase 4a | Fase 4b | Fase 4c | Fase 5 | Fase 6 | Memoria | Fases 7 a 9 |
|---|---|---|---|---|---|---|---|---|---|---|---|
| Tamaño publicado | 94,4 MB | 94,7 MB | 94,8 MB | 94,9 MB | 95,1 MB | 95,2 MB | 95,3 MB | 95,4 MB | 95,5 MB | 95,5 MB | 95,9 MB |
| Arranque hasta que existe la ventana | 2,5 s | 1,3 y 1,7 s | 1,5 s | 1,5 s | 1,7 s | 1,7 s | 1,6 s | 1,7 s | 1,7 s | 3,1 s | 1,8 s |
| Inicio | 60,6 MB, 0,63 % | 63,3 MB, 0,48 % | 71,8 MB, 0,56 % | 72,4 MB, 0,60 % | 72,5 MB, 0,61 % | 72,4 MB, 0,62 % | 72,5 MB, 0,51 % | 74 MB, 0,56 % | 75,4 MB, 0,90 % | 72,4 MB, 0,59 % | 71,9 MB, 0,63 % |
| Procesos | — | 98,1 MB, 0,59 % | 104 MB, 0,52 % | 108,2 MB, 0,70 % | 103,8 MB, 0,89 % | 108,9 MB, 0,86 % | 103,2 MB, 0,71 % | 104,6 MB, 0,46 % | 103,8 MB, 0,44 % | 90,2 MB, 0,27 % | 89,8 MB, 0,66 % |
| Procesos, detalles | — | — | — | — | — | — | — | — | 113,3 MB, 0,46 % | 92,6 MB, 0,24 % | 91,9 MB, 0,29 % |
| Rendimiento | — | 100,4 MB, 0,18 % | 108,7 MB, 0,20 % | 107 MB, 0,25 % | 107 MB, 0,30 % | 113 MB, 0,20 % | 110,1 MB, 0,27 % | 109,9 MB, 0,24 % | 116,7 MB, 0,39 % | 96,1 MB, 0,29 % | 96,8 MB, 0,41 % |
| Conexiones | — | — | — | — | — | — | — | — | — | — | 92,7 MB, 0,24 % |
| Servicios | — | — | — | 110 MB, 0,16 % | 109,5 MB, 0,27 % | 114,5 MB, 0,25 % | 107,4 MB, 0,22 % | 107,2 MB, 0,17 % | 112,9 MB, 0,24 % | 89,8 MB, 0,12 % | 91,6 MB, 0,19 % |
| Servicios, todos | — | — | — | — | — | — | — | — | 117,1 MB, 0,15 % | 93,4 MB, 0,17 % | 95,7 MB, 0,22 % |
| Programas | — | — | — | — | 113,4 MB, 0,12 % | 118,6 MB, 0,10 % | 111,8 MB, 0,02 % | 110,6 MB, 0,07 % | 121 MB, 0,17 % | 92,4 MB, 0,10 % | 94,3 MB, 0,07 % |
| Arranque (sección) | — | — | — | — | — | — | — | 113,6 MB, 0,02 % | 125 MB, 0,05 % | 94,2 MB, 0,07 % | 102,5 MB, 0,24 % |
| Limpieza | — | — | — | — | — | — | — | 121,9 MB, 0,10 % | 141,4 MB, 0,07 % | 92,2 MB, 0,05 % | 93,1 MB, 0,07 % |
| Minimizada | 60,6 MB, 0,01 % | 96,8 MB, 0,03 % | 104,7 MB, 0,01 % | 109,9 MB, 0,00 % | 113,4 MB, 0,03 % | 118,6 MB, 0,05 % | 111,8 MB, 0,05 % | 122,1 MB, 0,05 % | 141,5 MB, 0,10 % | 91,4 MB, 0,10 % | 92,8 MB, 0,10 % |

La columna «Fases 7 a 9» es del 2026-12-28, con .NET 11, batería y poca memoria libre. La CPU de Procesos es ruido de medir solo
8 segundos: en tandas de 30, esta versión y la anterior dan lo mismo, cerca del 0,4 %, también con .NET 11. Conexiones se midió sin
el consumo en marcha, porque pide permiso.

**0.2.0, con la GPU.** 96 MB publicados. El 2026-12-28, con corriente, Inicio daba unos 82 MB en esta versión, en la 0.1.0 y en la que por
la mañana había dado 72 con batería: el equipo cambia más las cifras que las versiones. Para saber si algo ha engordado hay que
medir las dos versiones seguidas.

**Fase 13, las tareas programadas.** Medida solo en Arranque y a la vez que la 0.2.0, el 2026-12-28, en el equipo de sobremesa
(Ryzen 7 5800XT, 32 GB), así que no se compara con la tabla. Tras tres visitas, 84,1 MB frente a 87,5 MB, y la misma CPU.

## Fuera de alcance

- **«Liberar memoria».** Vaciar la memoria de los procesos baja el porcentaje un momento, pero Windows tiene que volver a
  cargarla. En su lugar, la app dirá qué consume y dejará cerrarlo o quitarlo del arranque.
- **Antivirus y recortes con OCR.** Como mucho, un acceso a los de Windows.
- **Salud de discos.** Es terreno de FormatDiskPro.
- **Cerrar la sesión de otro usuario.** Solo sirve en equipos compartidos, puede hacer perder trabajo sin guardar y ya está en el
  Administrador de tareas. La vista Usuarios se queda en enseñar lo que consume cada uno.

## Pendiente dentro de lo ya hecho

- **Red en Procesos.** Se mide en Conexiones, mientras se mira. Una columna en Procesos pediría permiso en otra sección más.
- **Cortar una conexión.** Windows lo permite con TCP y permiso de administrador, pero muchos programas la vuelven a abrir.

## Aplazado

Por ahora no se van a hacer:

- **Usar la 0.3.0 unos días** en los dos equipos, el de sobremesa y la laptop, y apuntar aquí lo que falte o moleste.
- **Medir la 0.3.0 en la laptop** con `.\tools\measure.ps1 -Seconds 8` y completar con sus cifras la tabla de costes. Hay que cerrar
  antes Timonel, también en la bandeja.

## Publicación

- **El repositorio tiene que seguir público.** La GPL pide que el código esté a la vista al dar el instalador a otros, y Timonel
  pregunta a GitHub sin identificarse: si fuera privado, las copias instaladas no verían ninguna versión nueva.
- **Firma.** Sin certificado, Windows avisa de que no conoce al editor. En ProcessDevKill se decidió no comprarlo.

<!-- auditoria:inicio -->
## Tareas de la auditoría

Las que salieron de la [auditoría del 2026-12-28](docs/auditoria/2026-12-28/INFORME.md), por gravedad. El porqué y la evidencia de cada una están
allí, con el mismo ID. Al cerrar una, pasa a `HISTORICO.md` con su fecha y su commit.

<!-- indice:inicio -->
**Última actualización:** 2026-12-28 · **Siguiente ID libre:** AUD-134 · **Último informe:** [2026-12-28](docs/auditoria/2026-12-28/INFORME.md)

| Tier | Abiertas | Cerradas | Esfuerzo de las abiertas (Bajo · Medio · Alto) |
|---|---|---|---|
| 0 · Crítico | 0 | 0 | — |
| 1 · Alto | 1 | 0 | 0 · 0 · 1 |
| 2 · Medio | 28 | 0 | 19 · 9 · 0 |
| 3 · Bajo | 82 | 0 | 70 · 12 · 0 |
| 4 · Propuestas | 22 | 0 | 16 · 5 · 1 |
| **Total** | **133** | **0** | **105 · 26 · 2** |

**Abiertas por área:** UI/UX 22 · Refactorización 19 · Accesibilidad 14 · Arquitectura 14 · Seguridad 12 · QA 11 · DevOps 11 · Código 10 · Rendimiento 9 · Documentación 9 · Redacción 2
<!-- indice:fin -->

## Tier 0 · Crítico

Sin tareas abiertas.

## Tier 1 · Alto

- [ ] **AUD-001 · Un programa sin permisos puede ejecutar su código dentro del Timonel elevado con variables de entorno de .NET**
  - **Área:** Seguridad · **Severidad:** Alto · **Esfuerzo:** Alto
  - **Ubicación:** `src/Timonel/Timonel.csproj:10`
  - **Qué hacer:** a) Inmediata y barata, en `Timonel.csproj`: `<AppHostDotNetSearch>Global</AppHostDotNetSearch>` (ignora `DOTNET_ROOT`; disponible desde el SDK de .NET 9) y `<StartupHookSupport>false</StartupHookSupport>`. Comprobar que `verify.ps1` y los UI tests siguen en verde. Las dos existen en el SDK 11.0.101.
  - **Criterio de aceptación:** con el ejecutable publicado, `DOTNET_ROOT*`, `DOTNET_STARTUP_HOOKS`, `CORECLR_PROFILER*` y `DOTNET_DiagnosticPorts`, puestas solo en el proceso, no cambian nada en los modos elevados. Se comprueba sin elevar.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
  - [x] **AUD-001.1** · Añadir `AppHostDotNetSearch=Global` y `StartupHookSupport=false` (en Release) a `Timonel.csproj`, y comprobarlo sobre la salida de `dotnet publish` (esfuerzo Bajo). Hecha el 2026-12-28
  - [ ] **AUD-001.2** · Cerrar el perfilador y el puerto de diagnóstico: decidir la vía según AUD-113 y aplicarla (esfuerzo Alto)

## Tier 2 · Medio

- [ ] **AUD-002 · La lista de programas pierde el origen cuando nada tiene actualización, y no deja exportar**
  - **Área:** Código · **Severidad:** Medio · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel.Core/Programs/Winget.cs:144`
  - **Qué hacer:** no fijar la posición. El origen es la última columna cuando hay 4 o más y su valor es `winget` o `msstore` (con 4 columnas, distinguirlo así de «Disponible» cuando no hay origen): `string source = r.Cells.Length > 3 && r.Cells[^1] is "winget" or "msstore" ? r.Cells[^1] : "";`
  - **Criterio de aceptación:** una prueba con la tabla de 4 columnas devuelve `Source == "winget"` y `ToExport()` incluye el programa.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-003 · Los nombres con caracteres anchos (chino, japonés, coreano) desplazan el corte de las tablas de winget**
  - **Área:** Código · **Severidad:** Medio · **Esfuerzo:** Medio
  - **Ubicación:** `src/Timonel.Core/Programs/WingetTable.cs:53`
  - **Qué hacer:** cortar por columnas de pantalla: recorrer la línea sumando 2 por cada carácter East Asian Wide/Fullwidth (y 0 por los combinantes) y usar esa posición, también para la cabecera.
  - **Criterio de aceptación:** una prueba con esa salida real devuelve `Tencent.WeCom` con origen `winget` y `Tencent.WeChat` con origen `winget`.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-004 · Fuera de la carpeta del usuario, las piezas de un proyecto se pueden enviar a la papelera**
  - **Área:** Código · **Severidad:** Medio · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel.Core/Cleanup/LargeFiles.cs:118`
  - **Qué hacer:** aplicar `node_modules` y carpetas con punto a los tramos de cualquier ruta, y dejar solo `AppData` ligado a la carpeta del usuario: `string[] folders = path.Split('\\')[..^1]; if (folders.Any(f => f.StartsWith('.') || f.Equals("node_modules", StringComparison.OrdinalIgnoreCase))) return true;`
  - **Criterio de aceptación:** una prueba con `node_modules` y `.git` fuera de la carpeta del usuario los marca `IsFromProgram`.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-005 · «Actualizar todo» puede incluir los programas que winget pide nombrar uno a uno cuando son los únicos pendientes**
  - **Área:** Código · **Severidad:** Medio · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel.Core/Programs/Winget.cs:200`
  - **Qué hacer:** decidir por lo que precede a la tabla y no por su número: la normal es lo primero que se escribe; la de «nombrar uno a uno» lleva delante una línea de texto.
  - **Criterio de aceptación:** una prueba con esa salida (una sola tabla precedida del aviso) da `IsForAll == false`.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-006 · «Deshacer cambios» puede cambiar como administrador un servicio distinto del que enseña**
  - **Área:** Seguridad · **Severidad:** Medio · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel.Core/Services/ServiceManager.cs:85`
  - **Qué hacer:** al abrir el diálogo, tomar el nombre visible del propio Windows (`IServiceReader.ReadAll`) a partir de `Name`, enseñar también el nombre interno, descartar las entradas cuyo servicio no exista o cuyo arranque actual no sea `Current`, y confirmar con el nombre real antes de elevar.
  - **Criterio de aceptación:** prueba de ViewModel con un `services.json` cuyo `DisplayName` no corresponde a `Name`: la fila enseña el nombre real del servicio, o no aparece.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-007 · Midiendo la red con la ventana minimizada, lo medido se acumula sin recogerse hasta volver**
  - **Área:** Rendimiento · **Severidad:** Medio · **Esfuerzo:** Medio
  - **Ubicación:** `src/Timonel/MainWindow.xaml.cs:123-124`
  - **Qué hacer:** mientras `IsMeasuring` y el latido esté parado, recoger a ritmo lento (por ejemplo cada 10-30 s): leer procesos y conexiones y llamar a `ledger.Add`, sin pintar filas. Encaja en la excepción ya escrita para medir.
  - **Criterio de aceptación:** prueba con un medidor falso: tras muchas muestras sin latidos, lo pendiente en el acumulador está acotado y un proceso que terminó conserva su nombre.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-008 · La memoria crece con cada visita a una sección y no se recupera**
  - **Área:** Rendimiento · **Severidad:** Medio · **Esfuerzo:** Medio
  - **Ubicación:** `src/Timonel/MainWindow.xaml.cs:238`
  - **Qué hacer:** primero, dos volcados con `dotnet-gcdump` antes y después de 50 visitas, contando instancias de las páginas y de sus `*_Bindings`. Si quedan, llamar a `Bindings.StopTracking()` en `Unloaded` (y a `Bindings.Update()` en `Loaded`).
  - **Criterio de aceptación:** con `trabajo/recorrido.ps1 -Section settings -Loops 160`, las dos últimas lecturas se diferencian en menos de 5 MB.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-009 · Ningún mensaje de estado ni error fuera de los InfoBar de resultado se anuncia al lector de pantalla**
  - **Área:** Accesibilidad · **Severidad:** Medio · **Esfuerzo:** Medio
  - **Ubicación:** `src/Timonel/Pages/ProcessesPage.xaml:323`
  - **Qué hacer:** un solo ayudante (propiedad adjunta) que observe `TextBlock.Text` y `Visibility` en los elementos con `LiveSetting` y lance `LiveRegionChanged` cuando haya texto. No conectarlo a textos que cambian cada dos segundos (resúmenes de listas en vivo), ni a cada porcentaje de descarga: anunciar solo inicio, fase y final.
  - **Criterio de aceptación:** con Narrador, buscar en el catálogo sin resultados, añadir un programa no válido en Ajustes y forzar un fallo del winget de prueba se oyen sin mover el foco. Un UI test que escuche el evento LiveRegionChanged lo comprueba.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-010 · Rendimiento, Inicio y los diálogos de texto largo no se pueden desplazar con el teclado**
  - **Área:** Accesibilidad · **Severidad:** Medio · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel/Pages/PerformancePage.xaml:8`
  - **Qué hacer:** `IsTabStop="True"` en esos `ScrollViewer` (con `UseSystemFocusVisuals="True"` y un `AutomationProperties.Name`), solo cuando haya algo que desplazar si se quiere evitar una parada inútil.
  - **Criterio de aceptación:** con la ventana mínima, Tab llega al contenido y flechas, AvPág y Fin recorren la página entera en Inicio y Rendimiento; lo mismo en una pregunta con 30 elementos.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-011 · El estado desplegado o plegado de un grupo, y la jerarquía, no se exponen en la fila**
  - **Área:** Accesibilidad · **Severidad:** Medio · **Esfuerzo:** Medio
  - **Ubicación:** `src/Timonel.Core/ViewModels/ProcessRow.cs:147-161`
  - **Qué hacer:** como mínimo, añadir a `ToString` «plegado», «desplegado» y «dentro de {grupo}», y anunciar el cambio al usar las flechas. Mejor: un `ListViewItem` con peer que implemente `IExpandCollapseProvider` y `Level`, o `AutomationProperties.Level/ExpandCollapse` en el contenedor.
  - **Criterio de aceptación:** Narrador dice el estado al enfocar la fila y al cambiarlo, y distingue un hijo.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-012 · Las gráficas solo ofrecen su título al lector de pantalla y el historial solo se consulta con el ratón**
  - **Área:** Accesibilidad · **Severidad:** Medio · **Esfuerzo:** Medio
  - **Ubicación:** `src/Timonel/Controls/LineChart.xaml.cs:172-179`
  - **Qué hacer:** un resumen en `HelpText` o en `GetNameCore` («máximo 42 %, media 8 %, ahora 1 %»; en Red, las dos series con su unidad), calculado al pedirlo, sin región viva. Opcional: gráfica enfocable con Izquierda/Derecha para recorrer los valores.
  - **Criterio de aceptación:** Narrador en modo de examen dice máximo y valor actual de cada gráfica.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-013 · Alturas y anchos fijos cortan el texto con el tamaño de texto de Windows aumentado**
  - **Área:** Accesibilidad · **Severidad:** Medio · **Esfuerzo:** Medio
  - **Ubicación:** `src/Timonel/Pages/ProcessesPage.xaml:218`
  - **Qué hacer:** `MinHeight` en lugar de `Height`; anchos multiplicados por `UISettings.TextScaleFactor` en las clases de columnas (ya son un solo sitio en Procesos); tarjetas con `MinHeight`.
  - **Criterio de aceptación:** con el texto al 200 %, ninguna fila, cifra o tarjeta aparece cortada en Procesos, Conexiones, Servicios, Arranque y Rendimiento.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-014 · En una ventana estrecha, el resumen de Desarrollo se escribe encima de las pestañas**
  - **Área:** UI/UX · **Severidad:** Medio · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel/Pages/ProcessesPage.xaml:28-41`
  - **Qué hacer:** dos columnas, como ya hace Conexiones (`ConnectionsPage.xaml:28-47`), con `TextTrimming` y `ToolTip`; o bajar el resumen a su propia línea.
  - **Criterio de aceptación:** a 500 px, en español e inglés, las cuatro pestañas se leen enteras y no hay texto superpuesto.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-015 · Las barras de botones no se ajustan: en la ventana mínima hay acciones fuera de la vista**
  - **Área:** UI/UX · **Severidad:** Medio · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel/Pages/Cleanup/LargeFilesPage.xaml:17`
  - **Qué hacer:** `CommandBar` con desbordamiento, o un panel que parta línea.
  - **Criterio de aceptación:** a 500 px, en los dos idiomas y con un número en «Actualizar N», todos los botones se ven o están en un menú de desbordamiento.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-016 · En Conexiones, con la ventana estrecha, el nombre del programa no cabe**
  - **Área:** UI/UX · **Severidad:** Medio · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel.Core/ViewModels/ConnectionRow.cs:54-58`
  - **Qué hacer:** en `Update()`, quitar o estrechar `Protocol` y `Place` por debajo de unos 500 px de lista y dar `MinWidth` a la columna del nombre.
  - **Criterio de aceptación:** a 500 px, las tres vistas enseñan al menos 10 caracteres del nombre.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-017 · El límite del Auto-Kill solo se puede cambiar después de encenderlo, cuando ya está cerrando**
  - **Área:** UI/UX · **Severidad:** Medio · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel/Pages/SettingsPage.xaml:219-231`
  - **Qué hacer:** dejar la caja habilitada con el interruptor apagado; opcionalmente, al encenderlo decir cuántos procesos superan ya el límite y pedir confirmación.
  - **Criterio de aceptación:** se puede fijar el límite con el Auto-Kill apagado, y encenderlo no cierra nada que el usuario no haya podido ver antes.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-018 · Temporales vuelve a marcar lo que se había desmarcado, y eso se borra sin papelera**
  - **Área:** UI/UX · **Severidad:** Medio · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel/Pages/Cleanup/TemporaryPage.xaml.cs:34`
  - **Qué hacer:** guardar la selección en `CleanupViewModel` y aplicar las sugeridas solo tras un análisis nuevo.
  - **Criterio de aceptación:** desmarcar, cambiar de pestaña o sección y volver conserva la selección.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-019 · Un fallo momentáneo al leer un archivo de datos se toma por «no hay datos», y el siguiente guardado los borra**
  - **Área:** Arquitectura · **Severidad:** Medio · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel.Core/Storage/JsonFile.cs:28-31`
  - **Qué hacer:** reintentar la lectura unas pocas veces; si sigue fallando, que ese `JsonFile` se niegue a guardar durante la sesión (`SaveText` devuelve `false`) y la app lo diga. Con un archivo apartado a `.bad`, decir una vez que los ajustes se han restablecido.
  - **Criterio de aceptación:** prueba que abre el archivo con `FileShare.None`, llama a `Load`, lo suelta, llama a `Save` y comprueba que el contenido original sigue ahí.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-020 · Las consultas a winget y la descarga de la actualización no tienen tiempo máximo, y las consultas tampoco se pueden cancelar**
  - **Área:** Arquitectura · **Severidad:** Medio · **Esfuerzo:** Medio
  - **Ubicación:** `src/Timonel.Native/WingetClient.cs:121-123`
  - **Qué hacer:** en `WingetClient`, para las tres consultas, un `CancellationTokenSource` con límite (el registro que mata el proceso ya existe) y convertir ese corte en `WingetException` con su mensaje. En la descarga, un límite entre bloques, renovado en cada lectura.
  - **Criterio de aceptación:** con el winget de pruebas durmiendo, la consulta acaba con un mensaje y se puede repetir; con un flujo que deja de entregar bytes, `DownloadAsync` lanza `IOException`.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-021 · «Archivos temporales» borra sin papelera lo que haya en la carpeta que diga `TEMP`, sin comprobar que sea temporal**
  - **Área:** Arquitectura · **Severidad:** Medio · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel.Core/Cleanup/CleanupCategory.cs:11`
  - **Qué hacer:** una función pura que decida si la carpeta vale: ruta completa, que no sea raíz de unidad, que no sea ni contenga el perfil, `LocalAppData` o las carpetas de documentos, escritorio, descargas e imágenes, ni esté dentro de estas. Si no vale, usar `LocalAppData\Temp` o no ofrecer la categoría.
  - **Criterio de aceptación:** pruebas de la función con perfil, `D:\`, `Documents` y ruta relativa que no ofrecen la categoría; con `D:\Temp` sí.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-022 · Lo instalado se lee una sola vez y no hay forma de releerlo**
  - **Área:** Arquitectura · **Severidad:** Medio · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel.Core/ViewModels/InstalledViewModel.cs:61`
  - **Qué hacer:** botón «Volver a consultar» en Instalados; `Invalidate` también tras `UpdateAsync` y `UninstallAsync`; y descartar la lectura al entrar en la pestaña si es vieja. Si llega un `Invalidate` con una lectura en marcha, que esa lectura no se dé por buena.
  - **Criterio de aceptación:** prueba de ViewModel en la que, tras actualizar, la siguiente `EnsureLoadedAsync` vuelve a preguntar a winget; en la interfaz, el botón refleja un programa quitado por fuera.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-023 · El aislamiento de los UI tests respecto al equipo real no se comprueba**
  - **Área:** QA · **Severidad:** Medio · **Esfuerzo:** Bajo
  - **Ubicación:** `tests/Timonel.UiTests/AppSession.cs:116-127`
  - **Qué hacer:** en el constructor de `AppSession`, lanzar si la configuración no es `Debug`. Para la lista, una unitaria que recorra los nombres protegidos por el UI test contra una colección pública `DevPrograms.BuiltIn` (usada por ambos), y en el test del atajo exigir «2 procesos» en el aviso.
  - **Criterio de aceptación:** `dotnet test tests\Timonel.UiTests -c Release` falla antes de abrir la app. Añadir un nombre de fábrica no deja sin proteger ninguno.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-024 · La antigüedad mínima de los temporales y los bloqueos de Edge y Brave no están fijados**
  - **Área:** QA · **Severidad:** Medio · **Esfuerzo:** Bajo
  - **Ubicación:** `tests/Timonel.Tests/CleanupTests.cs:32-39`
  - **Qué hacer:** añadir un archivo de 6 días (se conserva) y otro de 8 (se borra), y un `Theory` por navegador que afirme que con su ejecutable abierto no se limpia.
  - **Criterio de aceptación:** cambiar `FromDays(7)` a 3 o a 14, o cualquier `Blocker`, hace fallar una prueba.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-025 · Dos decisiones de pérdida viven en la capa WinUI y ninguna prueba las ejercita**
  - **Área:** QA · **Severidad:** Medio · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel/Shell/AppServices.cs:246-252`
  - **Qué hacer:** en el UI test de protección, esperar `"PING"` en `settings.json` y reabrir la app. En el de restos, crear dos carpetas, marcar una, aceptar y comprobar que solo esa está en `papelera` (la papelera de prueba usa `File.Move`, hay que admitir carpetas en `TestRecycleBin.Send`, `src/Timonel/Shell/TestRecycleBin.cs:19`).
  - **Criterio de aceptación:** quitar la línea de guardado o enviar todas las filas hace fallar un UI test.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-026 · La consulta, la descarga y el lanzamiento de la actualización real no tienen ninguna prueba**
  - **Área:** QA · **Severidad:** Medio · **Esfuerzo:** Medio
  - **Ubicación:** `src/Timonel.Native/GitHubReleases.cs:17-101`
  - **Qué hacer:** admitir un `HttpMessageHandler` en el constructor y probar 200, 404, 500, sin red, tope y cabecera. Separar la construcción del `ProcessStartInfo` de `Launch` y afirmar sus argumentos. En una prueba, leer los dos títulos de `release.ps1` y comprobar que son los de `AppRelease`.
  - **Criterio de aceptación:** cambiar los argumentos, el `User-Agent` o un título hace fallar una prueba.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-027 · La verificación no tiene tiempo máximo y puede quedarse colgada sin ver nada**
  - **Área:** QA · **Severidad:** Medio · **Esfuerzo:** Bajo
  - **Ubicación:** `tools/run-hidden.ps1:53`
  - **Qué hacer:** `--blame-hang-timeout 5m` en los dos `dotnet test`, `Wait-Job -Timeout` con parada y error, y sustituir el bucle por `AppSession.Until`.
  - **Criterio de aceptación:** una prueba con `Thread.Sleep(Timeout.Infinite)` hace que `verify.ps1` falle nombrándola.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-028 · Una actualización interrumpida deja sin app, y el instalador puede negarse a repararla**
  - **Área:** DevOps · **Severidad:** Medio · **Esfuerzo:** Bajo
  - **Ubicación:** `installer/installer.iss:84-86`
  - **Qué hacer:** reconocer también como propia la carpeta de una instalación registrada, por ejemplo comparando `{app}` con `InstallLocation` de `HKLM\...\Uninstall\{2C9E7A64-58D1-4B7F-8E3A-91F4D0B6C573}_is1`, o la carpeta por defecto `{autopf}\Timonel`; la negativa queda para las rutas puestas con `/DIR=`.
  - **Criterio de aceptación:** `installer/test.ps1` borra `Timonel.exe` dejando el resto, vuelve a instalar y el instalador termina con código 0; el caso de la carpeta ajena sigue fallando.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-029 · Lo que se publica puede no corresponder al commit de la etiqueta**
  - **Área:** DevOps · **Severidad:** Medio · **Esfuerzo:** Bajo
  - **Ubicación:** `release.ps1:158`
  - **Qué hacer:** tras las pruebas y antes de tocar archivos, repetir `git status --porcelain` y comprobar que `HEAD` sigue siendo `$head`; antes del commit, exigir que `git status --porcelain` solo liste `Directory.Build.props` y los dos CHANGELOG, y añadir esos tres por su ruta comprobando `$LASTEXITCODE`.
  - **Criterio de aceptación:** modificar o crear un `.cs` durante las pruebas detiene el corte antes del commit; con `.git/index.lock` presente no se crea etiqueta.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28

## Tier 3 · Bajo

- [ ] **AUD-030 · Al cerrar un programa, si el proceso más antiguo ya no estaba, se dice que «alguno sigue abierto»**
  - **Área:** Código · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel.Core/Processes/ProcessKiller.cs:40-57`
  - **Qué hacer:** contar los `AlreadyGone` al final, una vez sabido si se cerró alguno (o no guardarlos como `problem` si se cerró alguno).
  - **Criterio de aceptación:** con `AlreadyGone` en el primero y `Closed` en el segundo, el informe es `(2, null)`.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-031 · Con Auto-Kill o Zombie Finder encendidos, algunas lecturas de CPU comparan intervalos de milisegundos**
  - **Área:** Código · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel.Core/Processes/ProcessMonitor.cs:26`
  - **Qué hacer:** que `RefreshAsync` no lea de nuevo si la última lectura tiene menos de, por ejemplo, 400 ms (`RefreshAfterChangeAsync` sigue forzando), o calcular los porcentajes contra una lectura con antigüedad mínima.
  - **Criterio de aceptación:** dos `RefreshAsync` seguidas con un reloj de prueba a 20 ms de distancia no producen una comparación de 20 ms.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-032 · Tres fallos distintos se cuentan como otra cosa**
  - **Área:** Código · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel.Native/RecycleBin.cs:40`
  - **Qué hacer:** devolver desde `Send` si se abortó (`AnyAborted`); distinguir 1223 en `Launch`; exigir en la expresión que `1223` no vaya pegado a puntos, barras ni guiones.
  - **Criterio de aceptación:** cada caso tiene su mensaje o uno neutro; una prueba con `1.1223.0` en la salida no dice que se canceló.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-033 · Tras enviar archivos grandes a la papelera, el resumen sigue contando los que ya no están**
  - **Área:** Código · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel.Core/ViewModels/LargeFilesViewModel.cs:113`
  - **Qué hacer:** guardar la carpeta buscada y llamar a `Count` al terminar de quitar filas (con `Summary = ""` cuando no quede ninguna).
  - **Criterio de aceptación:** una prueba comprueba el resumen después de `RecycleAsync`.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-034 · `TrackPopupMenu` está declarada con un retorno de 64 bits y devuelve un `BOOL`**
  - **Área:** Código · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel/Shell/Notifier.cs:209`
  - **Qué hacer:** `private static partial int TrackPopupMenu(...)` y comparar con `(int)OpenItem` y `(int)ExitItem`.
  - **Criterio de aceptación:** la declaración coincide con la firma y `TrayTests` sigue en verde.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-035 · El proceso elevado acepta un servicio intocable por sesión si el sufijo va en mayúsculas**
  - **Área:** Seguridad · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel.Core/Services/ServiceRules.cs:27`
  - **Qué hacer:** `[GeneratedRegex(@"_[0-9a-f]{4,8}\z", RegexOptions.IgnoreCase)]` y un caso de prueba.
  - **Criterio de aceptación:** `ServiceCommand.Parse(["--service","Stop","webthreatdefusersvc_1A2B3"])` devuelve `NotAllowed`.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-036 · La comprobación del instalador descargado se puede esquivar cambiando una unión de la carpeta de datos**
  - **Área:** Seguridad · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel.Core/Updating/AppUpdater.cs:56-67`
  - **Qué hacer:** pedir a Windows la ruta final del descriptor ya abierto (`GetFinalPathNameByHandleW`) y lanzar esa, que no contiene uniones y cuyas carpetas no se pueden renombrar mientras el archivo siga cogido.
  - **Criterio de aceptación:** prueba que crea la carpeta de datos como unión, la redirige después de `DownloadAsync` y comprueba que `VerifiedSetup.Path` sigue apuntando al archivo verificado.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-037 · El nombre de un programa de una lista importada puede falsear la pregunta de instalación**
  - **Área:** Seguridad · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel.Core/Programs/ProgramList.cs:82-83`
  - **Qué hacer:** en `ProgramList.Read`, quitar del nombre los caracteres de control, de formato y separadores de línea y de párrafo, y limitar su longitud (p. ej. 120). En la confirmación, poner el identificador delante.
  - **Criterio de aceptación:** prueba en la que un nombre con `\n`, U+2028 y U+202E sale en una sola línea y sin ellos.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-038 · La búsqueda de restos puede ofrecer carpetas que usa otro programa, compartidas o tras una unión**
  - **Área:** Seguridad · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel.Core/Programs/LeftoverFinder.cs:49-57`
  - **Qué hacer:** descartar un candidato si alguna ruta de `taken` o de `inUse` cuelga de él; aplicar `_shared` y el filtro de `Windows` también a `app`; comprobar el atributo de punto de reanálisis en cada tramo por debajo de la carpeta base.
  - **Criterio de aceptación:** una prueba por cada uno de los tres casos en la que no se ofrece la carpeta.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-039 · El Explorador se abre sin ruta completa desde Procesos**
  - **Área:** Seguridad · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel/Pages/ProcessesPage.xaml.cs:307`
  - **Qué hacer:** `Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe")`, en un solo sitio para los dos.
  - **Criterio de aceptación:** no queda ningún `Process.Start` de un ejecutable de Windows sin ruta completa.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-040 · La lectura de la carpeta de trabajo ajena puede escribir un byte más allá del búfer**
  - **Área:** Seguridad · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel.Native/LaunchReader.cs:79-82`
  - **Qué hacer:** leer `(nuint)(text.Length * sizeof(char))` bytes.
  - **Criterio de aceptación:** el tamaño pedido a `ReadProcessMemory` se calcula a partir del búfer.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-041 · La compilación que se publica no usa archivo de bloqueo ni orígenes NuGet fijados**
  - **Área:** Seguridad · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `installer/common.ps1:14`
  - **Qué hacer:** `RestorePackagesWithLockFile` en `Directory.Build.props`, restaurar en modo bloqueado en `verify.ps1` o `release.ps1`, y un `nuget.config` con `<clear/>` y solo nuget.org.
  - **Criterio de aceptación:** un cambio en el árbol de paquetes sin actualizar el archivo de bloqueo hace fallar la verificación.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-042 · Los mensajes del medidor de red se interpretan en el hilo de la interfaz**
  - **Área:** Rendimiento · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel.Native/TrafficMeter.cs:59`
  - **Qué hacer:** `_ = Task.Run(() => ListenAsync(pipe, reader));`.
  - **Criterio de aceptación:** un punto de parada o una traza muestra `_tally.Add` fuera del hilo de la interfaz.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-043 · Cada gráfica se redibuja entera una vez por cada propiedad que cambia**
  - **Área:** Rendimiento · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel/Controls/LineChart.xaml.cs:70`
  - **Qué hacer:** marcar «pendiente» y dibujar una vez con `DispatcherQueue.TryEnqueue`.
  - **Criterio de aceptación:** un contador en `Draw` da una llamada por gráfica y latido.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-044 · Filtrar Instalados o Servicios reconstruye la lista entera en cada tecla**
  - **Área:** Rendimiento · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel.Core/ViewModels/InstalledViewModel.cs:113`
  - **Qué hacer:** reutilizar las filas y quitar o insertar solo las que cambian; o esperar 150 ms sin teclas.
  - **Criterio de aceptación:** escribir en la búsqueda no crea filas nuevas para servicios que ya estaban.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-045 · Limpieza recorre dos veces las carpetas con antigüedad mínima, guarda la lista entera y no se puede cancelar**
  - **Área:** Rendimiento · **Severidad:** Bajo · **Esfuerzo:** Medio
  - **Ubicación:** `src/Timonel.Core/Cleanup/Cleaner.cs:36`
  - **Qué hacer:** enumerar de forma perezosa (`EnumerateFiles` sin lista) y que `IsAbandoned` devuelva de una vez el tamaño y el recuento; añadir cancelación como en Archivos grandes.
  - **Criterio de aceptación:** una carpeta antigua se enumera una vez al analizar; una carpeta con un archivo reciente al principio se descarta sin recorrerla entera; hay botón Cancelar.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-046 · `measure.ps1` no mide lo que pasa con la app días abierta, y depende de los ajustes de quien mide**
  - **Área:** Rendimiento · **Severidad:** Bajo · **Esfuerzo:** Medio
  - **Ubicación:** `tools/measure.ps1:65-75`
  - **Qué hacer:** carpeta de datos temporal con ajustes fijados; escenario de 20 vueltas por las secciones midiendo al final; escenario en bandeja con las vigilancias encendidas; arranque en varias tandas y hasta un elemento con datos vía UI Automation; anotar también el pico.
  - **Criterio de aceptación:** el script da filas «tras 20 vueltas» y «bandeja con vigilancias», y su resultado no cambia con los ajustes del usuario.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-047 · El foco salta cuando el botón que lo tiene se desactiva**
  - **Área:** Accesibilidad · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel/Pages/Programs/UpdatesPage.xaml.cs:60-63`
  - **Qué hacer:** `AllowFocusWhenDisabled="True"` en esos botones, como en «Medir consumo», o mover el foco a la lista.
  - **Criterio de aceptación:** tras cada acción por teclado el foco queda en el mismo botón o en la fila afectada.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-048 · Los títulos de tarjeta de Rendimiento e Inicio no son encabezados**
  - **Área:** Accesibilidad · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel/Pages/PerformancePage.xaml:46,69,92`
  - **Qué hacer:** `AutomationProperties.HeadingLevel="Level2"` en esos títulos.
  - **Criterio de aceptación:** la tecla de encabezados de Narrador recorre las tarjetas.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-049 · Las explicaciones de Ajustes no están ligadas a su interruptor**
  - **Área:** Accesibilidad · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel/Pages/SettingsPage.xaml:68-73`
  - **Qué hacer:** `AutomationProperties.DescribedBy` hacia el texto (o `FullDescription`) en cada control; lo mismo para el campo y su error.
  - **Criterio de aceptación:** al enfocar cada interruptor, Narrador ofrece su explicación.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-050 · Botones «Quitar», «Mostrar» y «Deshacer» repetidos sin decir sobre qué actúan**
  - **Área:** Accesibilidad · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel/Pages/SettingsPage.xaml:148-152`
  - **Qué hacer:** `AutomationProperties.Name` con el objeto: «Quitar {nombre}», «Mostrar {id}», «Deshacer el cambio de {servicio}».
  - **Criterio de aceptación:** cada botón tiene un nombre distinto.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-051 · El nombre leído de algunas filas omite datos visibles**
  - **Área:** Accesibilidad · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel.Core/ViewModels/ProcessRow.cs:161`
  - **Qué hacer:** añadir E/S a `ProcessRow.ToString` (cuando no sea cero) y el Id en catálogo y actualizaciones.
  - **Criterio de aceptación:** pruebas unitarias de `ToString` con esos campos.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-052 · El límite de Auto-Kill se lee con su máximo en notación científica**
  - **Área:** Accesibilidad · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel/Pages/SettingsPage.xaml:227`
  - **Qué hacer:** bajar el máximo a un valor que WinUI escriba entero (por ejemplo 262144) y comprobarlo; si no basta, dar el nombre del cuadro interior a mano. Comprobar que el mínimo de los ajustes editados a mano sigue valiendo.
  - **Criterio de aceptación:** el árbol UIA no contiene «e+06».
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-053 · Cada consulta de actualizaciones rehace las filas y se lleva la selección y el motivo de los fallos**
  - **Área:** UI/UX · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel.Core/ViewModels/UpdatesViewModel.cs:100-101`
  - **Qué hacer:** no vaciar `Rows`: quitar las que ya no vienen y dejar que `Show()` añada las nuevas; no consultar solo con un diálogo abierto.
  - **Criterio de aceptación:** una consulta con la misma respuesta deja selección y estados como estaban.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-054 · Al cerrar procesos, Intro confirma: el criterio del botón por defecto no es el mismo que al borrar**
  - **Área:** UI/UX · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel/Shell/DialogGate.cs:38,46`
  - **Qué hacer:** `isActionDefault: false` al menos en el cierre en lote.
  - **Criterio de aceptación:** Intro nada más abrirse la pregunta de un lote no cierra nada.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-055 · «Vaciar» borra el historial al primer clic**
  - **Área:** UI/UX · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel/Dialogs/HistoryDialog.xaml:10-11`
  - **Qué hacer:** confirmar dentro del mismo diálogo (no se puede abrir otro): un segundo clic en «Vaciar todo» o un `Flyout`.
  - **Criterio de aceptación:** un solo clic no borra nada.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-056 · En Procesos sale un globo «Ctrl+F» suelto**
  - **Área:** UI/UX · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel/Pages/ProcessesPage.xaml:10-12`
  - **Qué hacer:** añadir el atributo en las dos páginas y, si se quiere anunciar el atajo, ponerlo en el `ToolTip` del cuadro de búsqueda.
  - **Criterio de aceptación:** ningún `ToolTip` «Ctrl+F» al dejar el puntero sobre la página.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-057 · En la ventana mínima las listas quedan en dos o tres filas y la ayuda de búsqueda se corta**
  - **Área:** UI/UX · **Severidad:** Bajo · **Esfuerzo:** Medio
  - **Ubicación:** `src/Timonel/MainWindow.xaml.cs:24-25`
  - **Qué hacer:** con poca altura, compactar (título menor, menos márgenes) o subir el mínimo; marcador corto en ventana estrecha.
  - **Criterio de aceptación:** a 500×400 se ven al menos tres filas completas también con un aviso abierto, y el marcador entero.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-058 · Cada página repite su cabecera y sus medidas, y ya no coinciden**
  - **Área:** UI/UX · **Severidad:** Bajo · **Esfuerzo:** Medio
  - **Ubicación:** `ServicesPage.xaml:17`
  - **Qué hacer:** estilos compartidos en `App.xaml` para la cabecera, la separación y las filas, y un único criterio de ancho máximo y alineación.
  - **Criterio de aceptación:** título y pestañas en la misma posición en todas las secciones, también maximizada.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-059 · Los avisos de progreso y resultado empujan los botones, y el de Programas sale en pestañas donde su fila no está**
  - **Área:** UI/UX · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel/Pages/Programs/ProgramsPage.xaml:26-52`
  - **Qué hacer:** mismo sitio en todas (bajo los botones) y cerrar el resultado, o decir «en Actualizaciones», al cambiar de pestaña.
  - **Criterio de aceptación:** los botones no cambian de sitio entre páginas equivalentes y ningún aviso remite a una fila que no se ve.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-060 · La misma acción se llama «Finalizar» y «Cerrar»**
  - **Área:** UI/UX · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel/Pages/ProcessesPage.xaml.cs:192`
  - **Qué hacer:** un solo verbo en botón, pregunta, confirmación y resultado.
  - **Criterio de aceptación:** el recorrido de un cierre usa el mismo verbo de principio a fin.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-061 · Actualizaciones y Archivos grandes enseñan columnas sin decir qué son**
  - **Área:** UI/UX · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `Pages/Programs/UpdatesPage.xaml:107-117`
  - **Qué hacer:** cabeceras, o «Cambio mayor», «Cambio menor» y un `ToolTip`; «Modificado el» para la fecha.
  - **Criterio de aceptación:** cada dato de la fila se entiende sin conocer versionado semántico.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-062 · Rendimiento no avisa cuando falla la lectura y Servicios no dice que está leyendo**
  - **Área:** UI/UX · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel.Core/ViewModels/PerformanceViewModel.cs:109`
  - **Qué hacer:** el mismo `InfoBar` de Inicio en Rendimiento y la barra de Arranque en Servicios.
  - **Criterio de aceptación:** las dos páginas muestran su estado de error o carga.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-063 · Algunos fallos se cuentan sin decir qué hacer**
  - **Área:** UI/UX · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel.Core/ViewModels/ServiceMessages.cs:39,53`
  - **Qué hacer:** añadir la salida: dónde hacerlo a mano (Servicios de Windows, Administrador de tareas) o la causa habitual (directiva, antivirus, archivo en uso).
  - **Criterio de aceptación:** cada mensaje de fallo termina con algo que se pueda hacer.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-064 · Al enviar a la papelera aparece un «Cancelar» que no hace nada**
  - **Área:** UI/UX · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel/Pages/Cleanup/LargeFilesPage.xaml:41-57`
  - **Qué hacer:** ocultar el botón salvo durante la búsqueda.
  - **Criterio de aceptación:** «Cancelar» solo se ve cuando cancela algo.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-065 · Los nombres de servicios se cortan y solo se leen enteros con el ratón**
  - **Área:** UI/UX · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel/Pages/ServicesPage.xaml:111-117,149-159`
  - **Qué hacer:** estrechar Puerto y Arranque, o partir el nombre en dos líneas; `ToolTip` también en el detalle.
  - **Criterio de aceptación:** a 1120 px no se corta un nombre habitual mientras haya columnas con hueco.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-066 · «Última consulta» da la hora pero no el día**
  - **Área:** UI/UX · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel.Core/ViewModels/UpdatesViewModel.cs:102`
  - **Qué hacer:** añadir la fecha cuando no sea la de hoy.
  - **Criterio de aceptación:** una consulta de otro día muestra su fecha.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-067 · Desactivar una tarea que corre en otros momentos solo se explica después de hacerlo**
  - **Área:** UI/UX · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel/Pages/StartupPage.xaml:25`
  - **Qué hacer:** confirmar solo en este caso con el texto que hoy va después.
  - **Criterio de aceptación:** antes de desactivar una de estas tareas se dice que dejará de ejecutarse también en los demás momentos.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-068 · Un `null` en un archivo de datos se acepta y tumba la app más tarde**
  - **Área:** Arquitectura · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel.Core/Storage/JsonFile.cs:21`
  - **Qué hacer:** `RespectNullableAnnotations = true` en las opciones de `JsonFile` (un `null` en una propiedad pasa a `JsonException` y entra en el camino de `.bad`) y filtrar los elementos `null` de listas y diccionarios, que esa opción no cubre. Mejor aún, que cada colección se quede vacía y no se pierda el resto del archivo.
  - **Criterio de aceptación:** pruebas con los tres ejemplos: la app arranca y los diálogos se abren.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-069 · El lote elevado de winget no tiene respuesta para una línea cortada ni para un fallo inesperado del otro lado**
  - **Área:** Arquitectura · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel.Native/ElevatedWinget.cs:92`
  - **Qué hacer:** tratar una línea ilegible o `null` como «el proceso se cerró» (`Gone`); en `WorkAsync`, capturar el resto de excepciones y mandar un final con código de fallo.
  - **Criterio de aceptación:** prueba con una tubería que manda media línea y se cierra: `RunAsync` devuelve un resultado fallido.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-070 · Ningún guardado importante se espera ni se comprueba**
  - **Área:** Arquitectura · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel/Shell/AppServices.cs:82,94,153,159`
  - **Qué hacer:** esperar `_saving` al salir (bloqueo breve tras ocultar la ventana) y un aviso común cuando un guardado devuelva `false`.
  - **Criterio de aceptación:** cambiar un ajuste y salir de inmediato lo conserva; con el archivo cogido sale un aviso.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-071 · Cuando el proceso elevado dice que no pudo, Timonel da por hecho que nada cambió**
  - **Área:** Arquitectura · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel.Core/Services/ServiceManager.cs:106-108`
  - **Qué hacer:** salvo con `Cancelled`, releer siempre: en el arranque, anotar si cambió respecto a `before`; en el reinicio, devolver un resultado propio para «se pidió parar y aún no ha parado» con el mensaje que corresponde.
  - **Criterio de aceptación:** prueba con un elevador de mentira que cambia el arranque y devuelve `Refused`: el cambio aparece en `Changes`.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-072 · Si la sesión de seguimiento de red se para desde fuera, Timonel sigue «midiendo» ceros**
  - **Área:** Arquitectura · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel.Native/TraceSession.cs:38`
  - **Qué hacer:** que `TraceSession` avise cuando acabe `ProcessTrace` y que `MeterWorker` salga entonces; la app ya muestra «La medición se ha cortado» (`ConnectionsViewModel.cs:216`).
  - **Criterio de aceptación:** parar la sesión con `logman stop Timonel-Network -ets` mientras mide hace aparecer el aviso.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-073 · El resultado de un trabajo largo vive en la página que lo pidió, y se pierde al cambiar de sección**
  - **Área:** Arquitectura · **Severidad:** Bajo · **Esfuerzo:** Medio
  - **Ubicación:** `src/Timonel/Pages/Programs/InstalledPage.xaml.cs:98-100`
  - **Qué hacer:** guardar el último resumen y los restos pendientes en el ViewModel y que la página los enseñe al cargarse.
  - **Criterio de aceptación:** desinstalar, cambiar de sección y volver enseña el resumen y ofrece los restos.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-074 · El archivo nuevo sustituye al bueno sin forzar antes la escritura a disco**
  - **Área:** Arquitectura · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel.Core/Storage/JsonFile.cs:48-49`
  - **Qué hacer:** escribir con `FileStream` y `Flush(true)` antes de mover, o `File.Replace` conservando la versión anterior (ver AUD-121).
  - **Criterio de aceptación:** el guardado fuerza el volcado antes del cambio de nombre.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-075 · Se puede dar verde sin haber probado lo que dice el nombre**
  - **Área:** QA · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `tests/Timonel.UiTests/TrayTests.cs:153`
  - **Qué hacer:** `TreatNoTestsAsError=true` (`-- RunConfiguration.TreatNoTestsAsError=true`), un mínimo de pruebas leído del `.trx` y omisiones declaradas con motivo (ver AUD-122).
  - **Criterio de aceptación:** un filtro sin coincidencias hace fallar `verify.ps1`, y las pruebas saltadas salen como omitidas.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-076 · Otras reglas sin una prueba que fallaría si se rompieran**
  - **Área:** QA · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel/MainWindow.xaml.cs:62`
  - **Qué hacer:** un caso por regla (la 1 con `SendMessage` desde el UI test que ya deja una actualización en marcha; la 2 con un `FakeWinget.During` que reentre).
  - **Criterio de aceptación:** cada mutación anterior rompe una prueba.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-077 · Una unitaria usa la papelera real del usuario**
  - **Área:** QA · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `tests/Timonel.Tests/CatalogueTests.cs:210-225`
  - **Qué hacer:** limpiar `$R`/`$I` en un `finally` y filtrar los `$I` por fecha de creación. Mantener la prueba.
  - **Criterio de aceptación:** con una aserción forzada a fallar no queda nada en la papelera.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-078 · Dos `using` de `System.Security.Principal` que no se usan, y ningún analizador los marca**
  - **Área:** Refactorización · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel.Native/MeterWorker.cs:3`
  - **Qué hacer:** quitar las dos líneas. Si se quiere que el compilador lo avise, ver H-1.
  - **Criterio de aceptación:** `dotnet build` y `dotnet format style --verify-no-changes` siguen en verde, y ningún `using` de estos dos archivos queda sin uso según la búsqueda.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-079 · Seis `x:Name` en XAML que ningún código usa**
  - **Área:** Refactorización · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel/Pages/ProcessesPage.xaml:30-33`
  - **Qué hacer:** quitar los `x:Name` de esos seis elementos. Mantener los `AutomationProperties.AutomationId`.
  - **Criterio de aceptación:** la compilación sigue sin advertencias y los UI tests de Procesos, Programas y Servicios encuentran los mismos elementos por `AutomationId`.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-080 · «Las filas no se mueven mientras se usan» se implementa cuatro veces, con nombres distintos**
  - **Área:** Refactorización · **Severidad:** Bajo · **Esfuerzo:** Medio
  - **Ubicación:** `src/Timonel.Core/ViewModels/ConnectionsViewModel.cs:98`
  - **Qué hacer:** a corto plazo, renombrar `Replace` a `Reconcile` (o similar) y `Hold` a `KeepOrder` en los dos, y extraer el `SetExpanded` común a una pequeña clase `ExpandedKeys`. A medio plazo, ver «Para escalar», punto 1.
  - **Criterio de aceptación:** los dos ViewModels usan el mismo nombre para el criterio, y los tests de `ConnectionsTests` y `ProcessesViewModelTests` pasan sin cambios de expectativa.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-081 · La plomería de lista, foco y menú contextual de Conexiones y Procesos está copiada**
  - **Área:** Refactorización · **Severidad:** Bajo · **Esfuerzo:** Medio
  - **Ubicación:** `src/Timonel/Pages/ConnectionsPage.xaml.cs:108-115`
  - **Qué hacer:** un comportamiento común (por ejemplo, `ListHoldBehavior`) que reciba la lista, el `ViewModel` y una función que diga si hay diálogo abierto, y que las dos páginas enlacen con sus eventos. No mover el criterio a `Timonel.Core`: depende de WinUI.
  - **Criterio de aceptación:** `UpdateHold` existe una sola vez; los UI tests de Conexiones y de Procesos pasan; el criterio de no mover filas con el teclado o con el menú abierto se comprueba en ejecución en ambas páginas (ver «Pendiente de verificar en ejecución»).
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-082 · Las tres páginas de Programas repiten el flujo de acción por lotes y el cableado de eventos**
  - **Área:** Refactorización · **Severidad:** Bajo · **Esfuerzo:** Medio
  - **Ubicación:** `src/Timonel/Pages/Programs/InstalledPage.xaml.cs:80-101`
  - **Qué hacer:** ver AUD-082 (base común). Como paso previo, extraer a un método estático el criterio `rows.All(r => r.Status == ProgramStatus.Done)` y el texto de «quedan fuera».
  - **Criterio de aceptación:** un único lugar para el texto de «quedan fuera» y el criterio de éxito; los UI tests de Programas pasan.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-083 · Helpers de visibilidad iguales copiados en cuatro páginas**
  - **Área:** Refactorización · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel/Pages/Cleanup/TemporaryPage.xaml.cs:26`
  - **Qué hacer:** un único convertidor `BoolToVisibility` y `TextToVisibility` en `src/Timonel/Controls/` (o `x:Bind` con `Converter`), y quitar las copias.
  - **Criterio de aceptación:** ningún método `static Visibility` con el cuerpo `Length > 0 ? ...` queda en las páginas; las pantallas se ven igual.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-084 · La barra de resultado se muestra con el mismo truco de cerrar y reabrir, copiado en cinco páginas**
  - **Área:** Refactorización · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel/Pages/Cleanup/CleanupPage.xaml.cs:19-25`
  - **Qué hacer:** un método de extensión o un control `ResultBar` con `Show(title, message, severity)` y `Hide()`, con el comentario sobre el reanuncio.
  - **Criterio de aceptación:** una sola implementación; las cinco páginas siguen mostrando y ocultando la barra igual.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-085 · Firmas de P/Invoke idénticas declaradas en varios archivos**
  - **Área:** Refactorización · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel/Shell/GlobalHotkey.cs:57-61`
  - **Qué hacer:** una clase interna `Win32` por proyecto (o una compartida en `Timonel.Native`, que `Timonel` ya referencia) con las firmas comunes. Las variantes que difieren (`OpenProcessToken`, `GetTokenInformation` con `int` frente a `byte*`) se quedan como están.
  - **Criterio de aceptación:** cada firma idéntica se declara una vez; la compilación y los UI tests de Notificador y de atajo global pasan.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-086 · El protocolo de «proceso elevado con tubería» está escrito dos veces, con el mismo nombre de tubería en cuatro sitios**
  - **Área:** Refactorización · **Severidad:** Bajo · **Esfuerzo:** Medio
  - **Ubicación:** `src/Timonel.Native/ElevatedWinget.cs:33-55`
  - **Qué hacer:** que `ElevatedWinget` use `MeterCommand.NewPipe()` (o un `PipeName` común en Core, con su validador), y un único `ElevatedPipe.Create(name)` y `ElevatedPipe.ConnectAsync(...)` compartido. Mantener `Run` y `Open` separados hasta que se revise la rama de prueba (H-3).
  - **Criterio de aceptación:** un solo generador y un solo validador del nombre; `TrafficTests` y `BatchTests` pasan.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-087 · El intervalo de 2 s del latido y el «hace N s» de la gráfica están puestos a mano en dos sitios**
  - **Área:** Refactorización · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel/Shell/Heartbeat.cs:10`
  - **Qué hacer:** exponer el intervalo en `Heartbeat` (`public static TimeSpan Interval`) y que la gráfica use `(int)Heartbeat.Interval.TotalSeconds`, o pasar el valor a `SystemMonitor` junto con la capacidad.
  - **Criterio de aceptación:** cambiar el intervalo del latido cambia también la etiqueta, sin tocar la gráfica; verificar en ejecución que «Hace N s» coincide con el ritmo real (ver «Pendiente de verificar en ejecución»).
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-088 · La dirección del repositorio está escrita a mano en cinco sitios, en tres lenguajes**
  - **Área:** Refactorización · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel.Core/Updating/AppRelease.cs:10`
  - **Qué hacer:** en C#, derivar `LatestRelease` de `Repository` con una sola constante `Owner/Name`. En `release.ps1` y en `installer.iss` leer la dirección del mismo sitio o, como mínimo, dejar un comentario que recuerde los cinco lugares.
  - **Criterio de aceptación:** una sola constante en C# para el propietario y el nombre; `AppUpdateTests` sigue verde.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-089 · `IsWingetFake` decide cinco cosas que no son de winget, y las costuras de prueba se leen en seis sitios**
  - **Área:** Refactorización · **Severidad:** Bajo · **Esfuerzo:** Medio
  - **Ubicación:** `src/Timonel/Shell/AppServices.cs:176`
  - **Qué hacer:** un objeto `TestMode` con un único punto de lectura de las variables, bajo `#if DEBUG`, y propiedades con nombre de intención (`PermissionFree`, `TestDataFolder`, `FakeRegistryKey`). Poner `TIMONEL_DATA` bajo el mismo `#if DEBUG` o justificar en un comentario por qué no.
  - **Criterio de aceptación:** las variables de prueba se leen en un solo sitio; `IsWingetFake` desaparece o se renombra por lo que decide; los UI tests siguen arrancando con las mismas variables.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-090 · Dos nombres chocan o engañan: `Texts.List` frente al control `List`, y `MinimumBytes` con dos valores**
  - **Área:** Refactorización · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel/Pages/ProcessesPage.xaml.cs:264`
  - **Qué hacer:** renombrar `Texts.List` a `Texts.Join` (o `Enumerate`), y las constantes a `MinimumFileBytes` (LargeFiles) y `MinimumRowBytes` (Cleanup).
  - **Criterio de aceptación:** ninguna calificación manual de `Texts.List` queda; las dos constantes tienen nombres que dicen para qué son.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-091 · `ConnectionsViewModel` mezcla la lectura, la medición, la construcción de filas y los textos; los constructores de filas escriben el resumen**
  - **Área:** Refactorización · **Severidad:** Bajo · **Esfuerzo:** Medio
  - **Ubicación:** `src/Timonel.Core/ViewModels/ConnectionsViewModel.cs:1-509`
  - **Qué hacer:** que `Want*` devuelvan `(filas, resumen)` en lugar de escribir `Summary`, y que la medición pase a una clase `MeasureSession` con su estado. No hace falta hacerlo ahora: si la medición cambia, es el momento.
  - **Criterio de aceptación:** los `Want*` no escriben propiedades del ViewModel; `ConnectionsTests` pasa sin cambios de expectativa.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-092 · `AppServices` mezcla la composición de la app, las costuras de prueba, la persistencia de protegidos y la búsqueda de restos**
  - **Área:** Refactorización · **Severidad:** Bajo · **Esfuerzo:** Medio
  - **Ubicación:** `src/Timonel/Shell/AppServices.cs:1-263`
  - **Qué hacer:** extraer `ProtectedStore` (guardado en fila y `SetProtectedAsync`) y `LeftoverSearch` (la función estática con su lectura de procesos como parámetro). La composición se queda como está.
  - **Criterio de aceptación:** `SetProtectedAsync` y `FindLeftovers` se pueden probar sin construir `AppServices`; `ProtectedProgram_CannotBeClosedUntilItIsReleased` sigue en verde.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-093 · La regla de qué protege el menú de Procesos (proyecto, script o imagen) vive en la página, y las pruebas no la alcanzan**
  - **Área:** Refactorización · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel/Pages/ProcessesPage.xaml.cs:255-291`
  - **Qué hacer:** mover `ProtectionOffers(row)` (qué ofrecer, con su nombre y su acción de datos) a `Timonel.Core`, como función pura que devuelva una lista de `(texto-clave, nombres)`. La página solo la pinta. Relacionado con AUD-025, que trata las decisiones de pérdida y no esta.
  - **Criterio de aceptación:** un test unitario en `Timonel.Tests` comprueba las opciones de un proceso de desarrollo con proyecto y script, y otro de un proceso sin ellos.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-094 · Utilidades de Windows repetidas: «mostrar en el Explorador» y «copiar al portapapeles»**
  - **Área:** Refactorización · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel/Pages/Cleanup/LargeFilesPage.xaml.cs:75`
  - **Qué hacer:** `ShellActions.RevealInExplorer(path)` y `ShellActions.CopyText(text)` en `src/Timonel/Shell/`.
  - **Criterio de aceptación:** una sola implementación de cada una; los UI tests de Limpieza y de Procesos que abren o copian siguen en verde.
  - **Depende de:** AUD-039
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-095 · Los scripts repiten sus funciones de salida y leen la versión de dos formas**
  - **Área:** Refactorización · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `release.ps1:68-71`
  - **Qué hacer:** un `tools/common-output.ps1` con `Info/Ok/Warn/Die`, dot-sourced desde los cuatro; `Get-Version` de `common.ps1` como único lector de la versión, con el mismo patrón que `release.ps1`.
  - **Criterio de aceptación:** un único lector de la versión y un único juego de mensajes; `verify.ps1` y `release.ps1 -DryRun` dan la misma salida de formato.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-096 · «Arranque» significa dos cosas en la app, y el botón de Servicios usa el mismo nombre que la sección**
  - **Área:** Redacción · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel/Pages/ServicesPage.xaml:64`
  - **Qué hacer:** en Servicios, llamar «Tipo de inicio» (EN «Startup type», el nombre que muestra `services.msc`) al botón y a la cabecera (`ServicesPage.xaml:64` y `:120`); en `ServiceMessages.cs:36` poner «cambia antes su tipo de inicio a Manual».
  - **Criterio de aceptación:** en Servicios no aparece «Arranque» como modo; la sección se sigue llamando Arranque; ES y EN dicen lo mismo en los cuatro sitios.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-097 · La confirmación de borrar datos al desinstalar no nombra los cambios de servicios que se pueden deshacer**
  - **Área:** Redacción · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `installer/installer.iss:78-79`
  - **Qué hacer:** ES: «¿Borrar también tus ajustes, tus historiales y los cambios de servicios que podías deshacer desde Timonel?». EN: «Delete your settings, your history, and the service changes you could undo from Timonel?». Mantener `%n%nEstán en:%n%1`.
  - **Criterio de aceptación:** el texto menciona los cambios de servicios en los dos idiomas; `installer/test.ps1` sigue pasando (el mensaje no se muestra en modo silencioso).
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-098 · El README avisa de que un valor de la línea de comandos puede enseñarse como script, pero no de que además queda en `history.json`**
  - **Área:** Documentación · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `README.md:53-56`
  - **Qué hacer:** en `README.md:55-56`, decir dónde queda: «…se enseñaría `abc` como script, y ese nombre se guarda en `history.json`, que muestra «Historial de cierres». Con `--token=abc` no pasa.» Si el autor prefiere que el valor no se guarde, la corrección es de código (área 2.
  - **Criterio de aceptación:** el README dice que el valor queda en `history.json` (o deja de ser cierto tras el cambio de código). Un revisor que lea el README sabe qué queda en disco.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-099 · El README dice que, fuera de Programas, winget no se consulta, y el aviso de actualizaciones sí lo hace**
  - **Área:** Documentación · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `README.md:60-62`
  - **Qué hacer:** en `README.md:62`: «Lo demás lo hace winget: cuando usas Programas, y una vez al día si enciendes «Avisar de las actualizaciones» en Ajustes.»
  - **Criterio de aceptación:** el README nombra las dos vías por las que se consulta winget.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-100 · Las filas de los UI tests no dicen que las ventanas aparecen en el escritorio del usuario ni que el comando es seguro solo en Debug**
  - **Área:** Documentación · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `README.md:92`
  - **Qué hacer:** `README.md:92`: «Lo mismo, y además los UI tests, en un escritorio aparte (no se ven las ventanas).» `README.md:93`: añadir: «Las ventanas aparecen en tu escritorio y mueven el foco mientras corren: no uses el equipo. Lánzalo en Debug (el por defecto): solo entonces usa un winget y un registro de prueba.»
  - **Criterio de aceptación:** las dos filas dicen qué se ve y qué no, y la de la ventana advierte de Debug.
  - **Depende de:** AUD-023
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-101 · CONTEXT dice que el aviso de versiones nuevas está apagado en la práctica, pero viene encendido y corre minimizado**
  - **Área:** Documentación · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `CONTEXT.md:85-87`
  - **Qué hacer:** en `CONTEXT.md:86-87`: «Las excepciones apagadas por defecto son `DevelopmentWatch` (Auto-Kill y Zombie Finder) y la consulta de winget de `UpdateReminder` (`NotifyUpdates`). La consulta a GitHub de `UpdateReminder` (`CheckForNewVersion`) viene encendida y también corre minimizada: una vez al día.»
  - **Criterio de aceptación:** CONTEXT no dice que `UpdateReminder` está apagado por defecto, y coincide con `AppSettings.cs:33`.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-102 · CONTEXT enumera menos archivos de datos y menos variables de entorno de las que usa el código**
  - **Área:** Documentación · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `CONTEXT.md:17-19`
  - **Qué hacer:** en `CONTEXT.md:17-19`, añadir «y la carpeta `update` (la descarga de una versión nueva)». En `CONTEXT.md:58` o en una línea nueva: «Los UI tests usan además `TIMONEL_TRAFFIC` (medidor de red de prueba) y `TIMONEL_RELEASES` (carpeta que hace de GitHub); las cuatro variables de prueba solo existen en Debug.»
  - **Criterio de aceptación:** CONTEXT lista las cinco variables y la carpeta `update`, con la nota de Debug.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-103 · El comentario de `CrashLog` dice que nunca sobrescribe, y el código reescribe el archivo al pasar de 256 KB**
  - **Área:** Documentación · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel/Shell/CrashLog.cs:6`
  - **Qué hacer:** `CrashLog.cs:6`: «/// Registro de fallos no controlados, en <c>%LocalAppData%\Timonel\crash.log</c>. Añade; si pasa de 256 KB, conserva solo la mitad más reciente.»
  - **Criterio de aceptación:** el resumen de la clase dice lo mismo que el código.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-104 · Quien tiene un fallo no sabe dónde avisar ni qué archivo mirar**
  - **Área:** Documentación · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `installer/installer.iss:43`
  - **Qué hacer:** en el README, después de «Instalar» o al final de «Desarrollo», una sección corta: «**Si algo falla.** Avisa en las [incidencias de GitHub](https://github.com/xfiberex/Timonel/issues). Si Timonel se cierra solo, el detalle está en `%LocalAppData%\Timonel\crash.log`.
  - **Criterio de aceptación:** el README enlaza las incidencias y nombra `crash.log`.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-105 · El README no explica cómo desinstalar, dónde quedan los datos ni cómo actualizar desde dentro**
  - **Área:** Documentación · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `README.md:64-74`
  - **Qué hacer:** tres frases bajo «Instalar»: «**Actualizar.** En Ajustes, «Buscar versión nueva» y «Actualizar»: Timonel descarga la versión, la comprueba y se reabre. **Desinstalar.** Desde Aplicaciones de Windows, como cualquier programa.
  - **Criterio de aceptación:** el README dice cómo actualizar, cómo desinstalar y dónde quedan los datos.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-106 · Dos frases del README no dicen lo que hace la app: el idioma se aplica al reabrir, y la lista guardada lleva también el nombre**
  - **Área:** Documentación · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `README.md:47`
  - **Qué hacer:** `README.md:47`: «…y se puede cambiar en Ajustes; se aplica al volver a abrir Timonel.». `README.md:34-35`: «Es el formato de `winget export`, con un campo de nombre más que `winget` ignora.»
  - **Criterio de aceptación:** el README dice cuándo se aplica el idioma y qué lleva la lista.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-107 · Si falla el push, el corte no se puede retomar con el script y el aviso no dice cómo terminarlo**
  - **Área:** DevOps · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `release.ps1:256`
  - **Qué hacer:** escribir `$notesFile` antes del push e imprimir el comando completo como en la línea 263; o un `-ResumeRelease` que acepte la etiqueta existente si apunta a `HEAD` y solo haga push y release.
  - **Criterio de aceptación:** con el remoto inaccesible en el push, el mensaje ofrece un camino que termina el release sin editar nada a mano.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-108 · Requisitos del instalador comprobados tarde y script sin modo estricto**
  - **Área:** DevOps · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `release.ps1:145-175`
  - **Qué hacer:** mover la búsqueda de `ISCC.exe` a una función de `common.ps1` y llamarla junto con `Get-Process Timonel` en el paso 1; añadir `Set-StrictMode -Version Latest` y probar con `-DryRun`.
  - **Criterio de aceptación:** con Timonel abierto, `-DryRun` aborta en segundos.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-109 · `crash.log` no dice la versión y no recoge los fallos de hilos secundarios**
  - **Área:** DevOps · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel/Shell/CrashLog.cs:30`
  - **Qué hacer:** añadir versión y `Environment.OSVersion` a la línea de cabecera; enganchar `AppDomain.CurrentDomain.UnhandledException` en `Program.Main`; valorar `DebugType=embedded` en la publicación (pone números de línea; las rutas de compilación se neutralizan con `ContinuousIntegrationBuild=true`).
  - **Criterio de aceptación:** una excepción lanzada en un `new Thread` de una compilación de prueba deja una entrada en `crash.log` con la versión.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-110 · En Windows ARM64 el instalador busca .NET en la carpeta de otra arquitectura**
  - **Área:** DevOps · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `installer/installer.iss:55`
  - **Qué hacer:** si `IsArm64`, mirar `{commonpf64}\dotnet\x64\shared\...`; o limitar a `x64os` si ARM64 no se quiere admitir.
  - **Criterio de aceptación:** en ARM64 con solo el runtime ARM64, el instalador descarga el x64 y la app abre; una segunda instalación no lo descarga.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-111 · El formato de `.editorconfig` (finales de línea, sangrado) no lo comprueba nadie**
  - **Área:** DevOps · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `.editorconfig:1,7`
  - **Qué hacer:** `* text=auto eol=crlf` en `.gitattributes`, renormalizar y añadir `dotnet format whitespace --verify-no-changes` a `verify.ps1`.
  - **Criterio de aceptación:** un `.cs` con LF o sangrado con tabuladores hace fallar `verify.ps1`.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28

## Tier 4 · Propuestas

- [ ] **AUD-112 · Guardar salidas reales de winget como casos de prueba**
  - **Área:** Código · **Tipo:** Propuesta · **Retorno:** Alto · **Esfuerzo:** Bajo
  - **Ubicación:** `tests/Timonel.Tests`
  - **Qué hacer:** las tablas de prueba se escriben a mano y suponen columnas que winget omite (AUD-002) o anchos de un puesto por carácter (AUD-003).
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-113 · Para cerrar AUD-001 (b), probar antes AOT en la app entera que un segundo ejecutable**
  - **Área:** Arquitectura · **Tipo:** Propuesta · **Retorno:** Alto · **Esfuerzo:** Alto
  - **Ubicación:** `src/Timonel/Timonel.csproj`
  - **Qué hacer:** el ejecutable elevado aparte es viable: los modos elevados usan `LibraryImport`, registro, tuberías y ETW. Cuesta: pasar `[ComImport]` a `[GeneratedComInterface]`; generación de origen para el JSON de las tuberías; sacar de la app `CrashLog` y la búsqueda del winget elevado.
  - **Depende de:** AUD-001
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-114 · Lista de comprobación manual de lo que exige UAC**
  - **Área:** QA · **Tipo:** Propuesta · **Retorno:** Alto · **Esfuerzo:** Bajo
  - **Ubicación:** `release.ps1`
  - **Qué hacer:** no hay lista escrita de lo que ninguna suite puede probar: cambiar y reiniciar un servicio, cerrar un proceso elevado, lote de winget elevado, medir la red, marcar arranque de todos los usuarios, decir «No» a UAC y actualizarse desde la versión anterior publicada.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-115 · Publicar un SBOM y avisar si el .NET que descarga el instalador se queda atrás**
  - **Área:** Seguridad · **Tipo:** Propuesta · **Retorno:** Medio · **Esfuerzo:** Bajo
  - **Ubicación:** `release.ps1:204-245`
  - **Qué hacer:** la app se distribuye sin inventario de componentes (CycloneDX o SPDX), y la versión de .NET está escrita a mano (`11.0.1`): una instalación nueva recibiría una sin los parches posteriores. Que `release.ps1` genere el SBOM y compare la versión fijada con la última publicada.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-116 · No volver a enumerar todos los adaptadores de red en cada latido**
  - **Área:** Rendimiento · **Tipo:** Propuesta · **Retorno:** Medio · **Esfuerzo:** Medio
  - **Ubicación:** `src/Timonel.Native/SystemReader.cs:103-105`
  - **Qué hacer:** recordar los adaptadores con puerta de enlace y rehacer la lista con `NetworkChange.NetworkAddressChanged`, leyendo los contadores con `GetIfEntry2`.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-117 · Punto de referencia principal y atajos para saltar al contenido**
  - **Área:** Accesibilidad · **Tipo:** Propuesta · **Retorno:** Medio · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel/MainWindow.xaml:57`
  - **Qué hacer:** no hay `LandmarkType` ni `AccessKey` en la interfaz. Marcar el `Frame` como `Main` y dar `AccessKey` a las acciones frecuentes.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-118 · Comprobar la accesibilidad en los UI tests**
  - **Área:** Accesibilidad · **Tipo:** Propuesta · **Retorno:** Medio · **Esfuerzo:** Medio
  - **Ubicación:** `tests/Timonel.UiTests/NavigationTests.cs`
  - **Qué hacer:** con Axe.Windows, o con un recorrido propio que falle ante nombres vacíos, regiones vivas sin evento o páginas desplazables sin parada de teclado.
  - **Depende de:** AUD-009, AUD-010
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-119 · Hacer visibles las acciones que solo están en el menú de botón derecho**
  - **Área:** UI/UX · **Tipo:** Propuesta · **Retorno:** Medio · **Esfuerzo:** Medio
  - **Ubicación:** `src/Timonel/Pages/ProcessesPage.xaml.cs:255-290`
  - **Qué hacer:** proteger un proceso, ver sus detalles, copiar PID, puerto, ruta o dirección, abrir su carpeta y omitir u ocultar una actualización no tienen ningún indicio en pantalla (`ProcessesPage.xaml.cs:255-290`, `UpdatesPage.xaml.cs:108-127`, `ConnectionsPage.xaml.cs:153-175`).
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-120 · Anotar en `crash.log` lo que hoy falla en silencio**
  - **Área:** Arquitectura · **Tipo:** Propuesta · **Retorno:** Medio · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel/App.xaml.cs:38`
  - **Qué hacer:** una excepción inesperada en una tarea sin observar (Auto-Kill, lecturas, aviso de novedades) no deja rastro. Engancharse a `TaskScheduler.UnobservedTaskException`, o mejor una función común que espere esas tareas y anote el fallo.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-121 · Versión de esquema y copia anterior de los archivos de datos**
  - **Área:** Arquitectura · **Tipo:** Propuesta · **Retorno:** Medio · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel.Core/Storage/JsonFile.cs`
  - **Qué hacer:** ningún archivo dice de qué versión es. Los campos que una versión no conoce se pierden al guardar, y un valor nuevo de una enumeración manda el archivo entero a `.bad` si alguien instala una versión anterior.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-122 · Migrar a xunit v3 para declarar omisiones y límites**
  - **Área:** QA · **Tipo:** Propuesta · **Retorno:** Medio · **Esfuerzo:** Medio
  - **Ubicación:** `Directory.Packages.props`
  - **Qué hacer:** xunit 2.9.3 está marcado como heredado y no tiene `Assert.Skip`.
  - **Depende de:** AUD-075
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-123 · Publicar como borrador, comprobar y luego hacer pública; retirar sin borrar**
  - **Área:** DevOps · **Tipo:** Propuesta · **Retorno:** Medio · **Esfuerzo:** Bajo
  - **Ubicación:** `release.ps1:19-20`
  - **Qué hacer:** la versión es la última, y las copias la ven, antes de que se compruebe lo subido. Ante una versión mala, la instrucción es publicar X.Y.Z+1 y borrar la mala; mientras se prepara la corrección (con las pruebas completas) la mala sigue ofreciéndose.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-124 · Un camino visible para avisar de un problema**
  - **Área:** DevOps · **Tipo:** Propuesta · **Retorno:** Medio · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel/Pages/SettingsPage.xaml:376-388`
  - **Qué hacer:** Ajustes enlaza el código y las novedades, pero no «Informar de un problema»; el README no dice qué adjuntar ni hay plantilla de incidencia ni `SECURITY.md`. El instalador sí registra `/issues` (`installer.iss:43`).
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-125 · Comprobar quién está al otro lado de las tuberías**
  - **Área:** Seguridad · **Tipo:** Propuesta · **Retorno:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel.Native/ElevatedWinget.cs:44-49`
  - **Qué hacer:** ningún extremo compara el PID del otro (`GetNamedPipeClientProcessId` / `GetNamedPipeServerProcessId`). Los nombres de tubería se pueden listar, así que otro programa del usuario puede conectarse antes que el elevado y contar resultados falsos.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-126 · Cargar las DLL nativas solo desde System32**
  - **Área:** Seguridad · **Tipo:** Propuesta · **Retorno:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel.Native`
  - **Qué hacer:** `[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.System32)]` evita que una `wtsapi32.dll` o `iphlpapi.dll` puesta junto al ejecutable se cargue en una copia compilada o portátil. En la instalada no es explotable: la carpeta solo la escribe un administrador.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-127 · Una sola lectura de procesos también para Limpieza y los restos**
  - **Área:** Rendimiento · **Tipo:** Propuesta · **Retorno:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel/Shell/AppServices.cs:75`
  - **Qué hacer:** usar `ProcessMonitor.RefreshAfterChangeAsync` y sus rutas.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-128 · Más margen para la segunda pulsación del atajo**
  - **Área:** Accesibilidad · **Tipo:** Propuesta · **Retorno:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel/Pages/SettingsPage.xaml:250`
  - **Qué hacer:** son 3 segundos fijos, y Narrador puede tardar más en leer el aviso (por comprobar). No reabre la decisión de pedir dos pulsaciones; solo la duración.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-129 · Que Inicio lleve a algún sitio**
  - **Área:** UI/UX · **Tipo:** Propuesta · **Retorno:** Bajo · **Esfuerzo:** Medio
  - **Ubicación:** `src/Timonel/Pages/HomePage.xaml:8`
  - **Qué hacer:** la primera pantalla muestra cuatro cifras y deja dos tercios en blanco (`evidencias/oscuro/01-inicio.png`).
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-130 · Medir cobertura sin imponer umbral**
  - **Área:** QA · **Tipo:** Propuesta · **Retorno:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `tests/Timonel.Tests`
  - **Qué hacer:** no hay medición; el mapa de riesgo se ha hecho a mano.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-131 · Un helper para «1 X / N Xs» en lugar de escribirlo a mano en unos 20 sitios**
  - **Área:** Refactorización · **Tipo:** Propuesta · **Retorno:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel/Dialogs/HistoryDialog.xaml.cs:15`
  - **Qué hacer:** `Texts.Count(int n, string singularEs, string singularEn, string pluralEs, string pluralEn)` o una sobrecarga que genere «N programas» a partir de la raíz.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-132 · Un flujo mínimo de GitHub Actions como segunda red**
  - **Área:** DevOps · **Tipo:** Propuesta · **Retorno:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `.github/`
  - **Qué hacer:** `push` a `main`, `runs-on: windows-latest`, `permissions: contents: read`, dos acciones (`actions/checkout` y `actions/setup-dotnet` con `global-json-file: global.json`) fijadas por SHA completo, y `.\verify.ps1` sin `-Full`. Los SHA hay que tomarlos de las etiquetas vigentes al escribirlo.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
- [ ] **AUD-133 · Dejar igual la cadena de herramientas en los dos equipos**
  - **Área:** DevOps · **Tipo:** Propuesta · **Retorno:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `global.json:3-4`
  - **Qué hacer:** `latestFeature` permite que cada equipo compile con una banda del SDK distinta (con `-warnaserror`, una puede fallar y otra no), e Inno Setup se toma de donde esté sin mirar su versión. No hay `ContinuousIntegrationBuild`.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
<!-- auditoria:fin -->

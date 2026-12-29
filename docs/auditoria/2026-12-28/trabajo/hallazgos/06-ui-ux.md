# Área 06 · Diseño responsivo y UI/UX · hallazgos provisionales

## Resumen y cobertura

5 hallazgos de severidad Media y 15 de severidad Baja, ninguno Crítico ni Alto. Lo más serio está en la ventana estrecha (textos superpuestos, botones que desaparecen, nombres que no se ven) y en dos sitios donde la interfaz decide por el usuario algo que acaba borrando o cerrando: el límite del Auto-Kill y la selección de Temporales.

Revisado en el commit bf33003, profundidad exhaustiva. Las rutas son relativas a `src/` y las capturas a `docs/auditoria/2026-12-28/evidencias/`. El detalle de la cobertura está al final.

## Tabla de estados por pantalla

| Pantalla | Carga | Vacío | Error | Sin conexión |
|---|---|---|---|---|
| Inicio | Sin indicador (dura un instante) | No aplica | InfoBar con reintento | No aplica |
| Procesos | Sin indicador (dos lecturas seguidas) | Texto según vista y búsqueda, con salida («Prueba en Todos») | InfoBar con reintento | No aplica |
| Rendimiento | Gráficas vacías | No aplica | **Ninguno** (P-06-15) | No aplica |
| Conexiones (solo código) | Sin indicador | Texto según vista y búsqueda | InfoBar de lectura y de medición | No aplica |
| Programas · Actualizaciones | Barra y «Consultando a winget…» | «Todo está al día» u «ocultas» | InfoBar con el motivo; se reintenta con el botón | El error de winget |
| Programas · Instalar | Barra | Invitación a buscar; sin resultados | InfoBar; lista no válida o ilegible en el centro | El error de winget |
| Programas · Instalados | Barra | «Nada instalado coincide» | InfoBar, sin botón de reintento (ya en P-07-04) | El error de winget |
| Limpieza · Temporales | Barra y texto | «No hay nada que merezca la pena limpiar» | Resultado parcial en InfoBar | No aplica |
| Limpieza · Archivos grandes | Barra, texto y Cancelar | Invitación; sin archivos; cancelada | «No se puede leer» | No aplica |
| Arranque | Barra | «No hay nada que se abra con Windows» | Solo al cambiar algo | No aplica |
| Servicios | **Ninguno** (P-06-15) | Texto según vista y búsqueda | InfoBar con reintento | No aplica |
| Ajustes | No aplica | No aplica | Texto rojo bajo el control | «No se pudo consultar GitHub. Comprueba la conexión.» |

## Hallazgos

### P-06-01 · En una ventana estrecha, el resumen de Desarrollo se escribe encima de las pestañas
**Área:** Diseño y UI/UX · **Severidad:** Medio · **Confianza:** Confirmado · **Verificación:** ejecución, estática · **Esfuerzo:** Bajo
**Ubicación:** `Timonel/Pages/ProcessesPage.xaml:28-41`. Capturas `minima/03-desarrollo.png` (frente a `claro/03-desarrollo.png`).
**Estado:** nuevo
**Problema:** el `SelectorBar` y el resumen comparten la misma celda de un `Grid` sin columnas; el resumen se alinea a la derecha y se pinta encima: `<TextBlock HorizontalAlignment="Right" ... Text="{x:Bind ViewModel.Summary, Mode=OneWay}" />`.
**Impacto:** en la ventana mínima no se leen ni «Desarrollo», «Detalles», «Usuarios» ni el resumen. Por el ancho de ambos textos (cálculo, no medido) se solapan por debajo de unos 700 px, que incluye una ventana acoplada a media pantalla en un portátil de 1366 px. En inglés el resumen es igual de largo.
**Evidencia:** captura citada.
**Solución propuesta:** dos columnas, como ya hace Conexiones (`ConnectionsPage.xaml:28-47`), con `TextTrimming` y `ToolTip`; o bajar el resumen a su propia línea.
**Criterio de aceptación:** a 500 px, en español e inglés, las cuatro pestañas se leen enteras y no hay texto superpuesto.

### P-06-02 · Las barras de botones no se ajustan: en la ventana mínima hay acciones fuera de la vista
**Área:** Diseño y UI/UX · **Severidad:** Medio · **Confianza:** Confirmado · **Verificación:** ejecución, estática · **Esfuerzo:** Bajo
**Ubicación:** `StackPanel Orientation="Horizontal"` sin ajuste en `Timonel/Pages/Cleanup/LargeFilesPage.xaml:17`, `Timonel/Pages/Programs/UpdatesPage.xaml:17` y `Timonel/Pages/ServicesPage.xaml:42`. Capturas `minima/14-grandes.png` y `minima/10-actualizaciones.png`.
**Estado:** nuevo
**Problema:** un `StackPanel` horizontal no reparte ni parte línea; lo que no cabe se corta sin desplazamiento. En Archivos grandes «Enviar a la papelera» no aparece en absoluto; en Actualizaciones el botón «Más opciones» (Historial y Ocultas) queda a medias. En Servicios, «Deshacer cambios» es el quinto botón y solo sale cuando hay cambios: con los anchos de `minima/16-servicios.png` quedaría fuera (cálculo; no hay captura con cambios).
**Impacto:** a 500 px no se puede usar la acción principal de Archivos grandes (no tiene tecla ni menú contextual) ni deshacer un cambio de arranque. Ensanchar la ventana lo resuelve, pero nada indica que falte un botón.
**Evidencia:** capturas citadas.
**Solución propuesta:** `CommandBar` con desbordamiento, o un panel que parta línea.
**Criterio de aceptación:** a 500 px, en los dos idiomas y con un número en «Actualizar N», todos los botones se ven o están en un menú de desbordamiento.

### P-06-03 · En Conexiones, con la ventana estrecha, el nombre del programa no cabe
**Área:** Diseño y UI/UX · **Severidad:** Medio · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `Timonel.Core/ViewModels/ConnectionRow.cs:54-58` y `Timonel/Pages/ConnectionsPage.xaml:216-253` (plantilla de la fila). Sin captura a propósito (direcciones reales).
**Estado:** nuevo
**Problema:** los anchos fijos no bajan lo suficiente. En «Puertos abiertos» quedan siempre `Port` 72 + `Protocol` 90 + `Place` 176 = 338 px; en «Escritorio remoto», 220 + 120 = 340. A 500 px de ventana la fila tiene unos 408 px, así que a la celda del nombre le quedan unos 70, menos que el hueco del desplegador, el icono y las separaciones (28 + 20 + 24). En «Conexiones», la columna `Detail` (`Auto`, `MaxWidth="300"`) se mide antes que el nombre (`*`) y una dirección larga lo deja sin sitio.
**Impacto:** la página responde «qué programa» y en ventana estrecha deja de decirlo.
**Evidencia:** suma de los anchos del código. La misma cuenta en Procesos (228 px fijos) coincide con lo que se ve en `minima/02-procesos.png`.
**Solución propuesta:** en `Update()`, quitar o estrechar `Protocol` y `Place` por debajo de unos 500 px de lista y dar `MinWidth` a la columna del nombre.
**Criterio de aceptación:** a 500 px, las tres vistas enseñan al menos 10 caracteres del nombre.

### P-06-04 · El límite del Auto-Kill solo se puede cambiar después de encenderlo, cuando ya está cerrando
**Área:** Diseño y UI/UX · **Severidad:** Medio · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `Timonel/Pages/SettingsPage.xaml:219-231` (`IsEnabled="{x:Bind ViewModel.AutoKill, Mode=OneWay}"`); `Timonel.Core/Storage/AppSettings.cs:46-50` (`} = 2048;`); `Timonel/Shell/DevelopmentWatch.cs:36-41,62-65`.
**Estado:** nuevo
**Problema:** con el interruptor apagado, la caja del límite está deshabilitada. Al encenderlo se guarda y arranca el temporizador de 5 s con 2048 MB, sin confirmación. Además cada paso de las flechas (de 256 en 256) se aplica al momento, así que también actúan los valores intermedios mientras se ajusta.
**Impacto:** quien quiera un límite mayor (una API o un compilador que ocupen 3 GB) dispone de unos 5 segundos para cambiarlo antes de que Timonel cierre ese proceso sin preguntar, con lo que no estuviera guardado.
**Evidencia:** lectura del código; no se ha encendido en ejecución.
**Solución propuesta:** dejar la caja habilitada con el interruptor apagado; opcionalmente, al encenderlo decir cuántos procesos superan ya el límite y pedir confirmación.
**Criterio de aceptación:** se puede fijar el límite con el Auto-Kill apagado, y encenderlo no cierra nada que el usuario no haya podido ver antes.

### P-06-05 · Temporales vuelve a marcar lo que se había desmarcado, y eso se borra sin papelera
**Área:** Diseño y UI/UX · **Severidad:** Medio · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `Timonel/Pages/Cleanup/TemporaryPage.xaml.cs:34` (`if (ViewModel.HasAnalyzed) SelectSuggested();`) y `:57-61`.
**Estado:** nuevo
**Problema:** la página se crea de nuevo en cada visita (cambiar a Archivos grandes o de sección) y `SelectSuggested` vacía la selección y marca otra vez las categorías sugeridas.
**Impacto:** se desmarca una categoría para conservarla, se mira otra pestaña, se vuelve y «Limpiar» la incluye. La confirmación la enumera, lo que acota el riesgo, pero lo borrado no se recupera.
**Evidencia:** lectura del código.
**Solución propuesta:** guardar la selección en `CleanupViewModel` y aplicar las sugeridas solo tras un análisis nuevo.
**Criterio de aceptación:** desmarcar, cambiar de pestaña o sección y volver conserva la selección.

### P-06-06 · Cada consulta de actualizaciones rehace las filas y se lleva la selección y el motivo de los fallos
**Área:** Diseño y UI/UX · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `Timonel.Core/ViewModels/UpdatesViewModel.cs:100-101` (`Rows.Clear(); Show();`), contra el comentario de `:204` («sin tocar las que ya están: pueden estar elegidas o a medias»); `Timonel.Core/Programs/UpdateWatch.cs:31-35`.
**Estado:** nuevo (anotado por el área 7)
**Problema:** la consulta diaria (con «Avisar de las actualizaciones» encendido, apagado de fábrica) no mira si la pestaña está a la vista ni si hay un diálogo abierto. Se pierden las casillas marcadas y el texto rojo de cada fila fallida, salvo el de «otro instalador». Si ocurre con «¿Actualizar N programas?» abierto, `OnUpdateAllClick` trabaja sobre filas que ya no están en la lista (`UpdatesPage.xaml.cs:73-95`) y el progreso no se ve.
**Impacto:** el aviso «el motivo está en su fila» puede quedar apuntando a una fila sin motivo (sigue en el historial).
**Evidencia:** lectura del código; la coincidencia en el tiempo es rara.
**Solución propuesta:** no vaciar `Rows`: quitar las que ya no vienen y dejar que `Show()` añada las nuevas; no consultar solo con un diálogo abierto.
**Criterio de aceptación:** una consulta con la misma respuesta deja selección y estados como estaban.

### P-06-07 · Al cerrar procesos, Intro confirma: el criterio del botón por defecto no es el mismo que al borrar
**Área:** Diseño y UI/UX · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `Timonel/Shell/DialogGate.cs:38,46` (`bool isActionDefault = true`); usos sin cambiarlo en `Timonel/Pages/ProcessesPage.xaml.cs:332` (uno) y `:346` (lote y «Cerrar todos»), y en `Timonel/Pages/ServicesPage.xaml.cs:107`.
**Estado:** nuevo (anotado por el área 5)
**Problema:** desinstalar, borrar, enviar a la papelera, deshabilitar y salir dejan «Cancelar» por defecto; finalizar procesos, también en lote, deja el botón que actúa, aunque el texto diga «Lo que no hayas guardado se perderá».
**Impacto:** Supr seguido de Intro, o dos Intro sobre «Cerrar todos», cierran varios programas. El diálogo los nombra, pero no llega a leerse. El Administrador de tareas tampoco pide dos pasos, de ahí la severidad Baja.
**Evidencia:** código; `oscuro/10b-actualizar-pregunta.png` enseña el mismo patrón por defecto (ahí, inocuo).
**Solución propuesta:** `isActionDefault: false` al menos en el cierre en lote.
**Criterio de aceptación:** Intro nada más abrirse la pregunta de un lote no cierra nada.

### P-06-08 · «Vaciar» borra el historial al primer clic
**Área:** Diseño y UI/UX · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `Timonel/Dialogs/HistoryDialog.xaml:10-11`, `HistoryDialog.xaml.cs:72-78`; `Timonel.Core/Processes/CloseHistory.cs:64-70`, `Timonel.Core/Programs/UpdateHistory.cs:31-35`.
**Estado:** nuevo
**Problema:** `OnClearClick` llama a `_clear()`, que vacía y guarda, sin confirmación ni vuelta atrás.
**Impacto:** se pierde el registro de qué cerró el Auto-Kill o por qué falló una actualización.
**Evidencia:** lectura del código.
**Solución propuesta:** confirmar dentro del mismo diálogo (no se puede abrir otro): un segundo clic en «Vaciar todo» o un `Flyout`.
**Criterio de aceptación:** un solo clic no borra nada.

### P-06-09 · En Procesos sale un globo «Ctrl+F» suelto
**Área:** Diseño y UI/UX · **Severidad:** Bajo · **Confianza:** Confirmado · **Verificación:** ejecución, estática · **Esfuerzo:** Bajo
**Ubicación:** `Timonel/Pages/ProcessesPage.xaml:10-12` y `ConnectionsPage.xaml:10-12`. Evidencia: `oscuro/03-desarrollo-arbol.txt` (líneas 5 y 6) (`ToolTip | name=[Ctrl+F]`, 54x32, en pantalla), igual en los árboles 03, 04 y 05 de las cuatro series.
**Estado:** nuevo (anotado por el área 5)
**Problema:** el acelerador se declara en la `Page` sin `KeyboardAcceleratorPlacementMode="Hidden"`, así que WinUI le pone un globo a la página entera.
**Impacto:** aparece un rótulo sin contexto en cualquier punto y puede tapar datos.
**Evidencia:** árbol de UI Automation (los PNG no lo recogen). En Conexiones se infiere del mismo código.
**Solución propuesta:** añadir el atributo en las dos páginas y, si se quiere anunciar el atajo, ponerlo en el `ToolTip` del cuadro de búsqueda.
**Criterio de aceptación:** ningún `ToolTip` «Ctrl+F» al dejar el puntero sobre la página.

### P-06-10 · En la ventana mínima las listas quedan en dos o tres filas y la ayuda de búsqueda se corta
**Área:** Diseño y UI/UX · **Severidad:** Bajo · **Confianza:** Confirmado · **Verificación:** ejecución · **Esfuerzo:** Medio
**Ubicación:** `Timonel/MainWindow.xaml.cs:24-25` (500×400); cabeceras fijas en `ProcessesPage.xaml:14-96` y `ServicesPage.xaml:10-98`. Capturas `minima/02-procesos.png`, `minima/03-desarrollo.png`, `minima/16-servicios.png` y `minima/17-servicios-todos.png`.
**Estado:** nuevo
**Problema:** título, pestañas, búsqueda y botones ocupan casi toda la altura y nada se desplaza. Procesos enseña unas tres filas y Servicios una y media. El marcador se lee «Nombre, proyecto, PID o pu» y, en Desarrollo, «Nombre, pr».
**Impacto:** la app es usable pero muy apretada. Con un aviso de resultado en Servicios (unos 50 px más), la lista prácticamente desaparece (cálculo).
**Evidencia:** capturas citadas.
**Solución propuesta:** con poca altura, compactar (título menor, menos márgenes) o subir el mínimo; marcador corto en ventana estrecha.
**Criterio de aceptación:** a 500×400 se ven al menos tres filas completas también con un aviso abierto, y el marcador entero.

### P-06-11 · Cada página repite su cabecera y sus medidas, y ya no coinciden
**Área:** Diseño y UI/UX · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** ejecución, estática · **Esfuerzo:** Medio
**Ubicación:** `ServicesPage.xaml:17` (`Spacing="4"` entre título y pestañas; las demás, 12); `HomePage.xaml:9,16-21` (`Spacing="16"` e `InfoBar` sin `Visibility`); `MaxWidth` en `HomePage.xaml:9` y `SettingsPage.xaml:24` (1000), `PerformancePage.xaml:11` (1400), sin límite en las de lista; el estilo de fila copiado en cada `ListView`.
**Estado:** nuevo
**Problema:** (a) las pestañas de Servicios están 8 px más arriba (`oscuro/16-servicios.png`, y=124, frente a `oscuro/02-procesos.png`, y=132); (b) en Inicio el `InfoBar` cerrado sigue contando para la separación y la primera tarjeta baja unos 16 px de más (`oscuro/01-inicio.png`, y=129; Ajustes, y=109), cosa que las demás páginas evitan enlazando `Visibility`; (c) con la ventana maximizada, Inicio, Rendimiento y Ajustes quedan centradas y el resto pegadas a la izquierda, así que el título salta de sitio al cambiar de sección (deducido de las reglas de disposición; sin captura ancha).
**Impacto:** pulido; y cada página nueva puede desviarse otra vez.
**Evidencia:** capturas citadas.
**Solución propuesta:** estilos compartidos en `App.xaml` para la cabecera, la separación y las filas, y un único criterio de ancho máximo y alineación.
**Criterio de aceptación:** título y pestañas en la misma posición en todas las secciones, también maximizada.

### P-06-12 · Los avisos de progreso y resultado empujan los botones, y el de Programas sale en pestañas donde su fila no está
**Área:** Diseño y UI/UX · **Severidad:** Bajo · **Confianza:** Confirmado · **Verificación:** ejecución, estática · **Esfuerzo:** Bajo
**Ubicación:** `Timonel/Pages/Programs/ProgramsPage.xaml:26-52` (progreso y resultado sobre las pestañas hijas) y `ProgramsPage.xaml.cs:37-45`; `Pages/Cleanup/CleanupPage.xaml:24-28`. Capturas `oscuro/10c-actualizando.png`, `10d-actualizado.png`, `12-instalados.png`.
**Estado:** nuevo
**Problema:** en Programas y Limpieza el aviso va encima de la barra de botones (en 10d bajan unos 60 px); en Procesos, Servicios y Arranque va debajo. El resultado de Programas se conserva al cambiar de pestaña: en `12-instalados.png` se lee «No se pudo con … el motivo está en su fila» en Instalados, donde no existe esa fila.
**Impacto:** un clic puede caer en otro control y el mensaje manda a mirar algo que no está.
**Evidencia:** capturas citadas.
**Solución propuesta:** mismo sitio en todas (bajo los botones) y cerrar el resultado, o decir «en Actualizaciones», al cambiar de pestaña.
**Criterio de aceptación:** los botones no cambian de sitio entre páginas equivalentes y ningún aviso remite a una fila que no se ve.

### P-06-13 · La misma acción se llama «Finalizar» y «Cerrar»
**Área:** Diseño y UI/UX · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `Timonel/Pages/ProcessesPage.xaml.cs:192` («Finalizar tarea», «Finalizar N»), `:328` («¿Finalizar los procesos elegidos?»), `:343-346` (botón «Cerrar N procesos»); `ProcessesPage.xaml:69` («Cerrar todos»).
**Estado:** nuevo
**Problema:** se pulsa «Finalizar 3», se pregunta «¿Finalizar…?», el botón dice «Cerrar 3 procesos» y el resultado «Se cerraron 3 procesos».
**Impacto:** duda sobre si son dos acciones distintas, en una operación delicada.
**Evidencia:** lectura del código.
**Solución propuesta:** un solo verbo en botón, pregunta, confirmación y resultado.
**Criterio de aceptación:** el recorrido de un cierre usa el mismo verbo de principio a fin.

### P-06-14 · Actualizaciones y Archivos grandes enseñan columnas sin decir qué son
**Área:** Diseño y UI/UX · **Severidad:** Bajo · **Confianza:** Confirmado · **Verificación:** ejecución, estática · **Esfuerzo:** Bajo
**Ubicación:** `Pages/Programs/UpdatesPage.xaml:107-117`; `Timonel.Core/ViewModels/UpdatesViewModel.cs:25-31`; `Pages/Cleanup/LargeFilesPage.xaml:87-116`. Captura `oscuro/10-actualizaciones.png`.
**Estado:** nuevo
**Problema:** a la derecha de cada fila se lee «Mayor», «Menor» o «Parche» sin cabecera ni ayuda; en Archivos grandes, una fecha sin decir que es la de modificación. Arranque, Servicios, Procesos y Conexiones sí tienen cabeceras.
**Impacto:** quien no es desarrollador no sabe que «Menor» habla del salto de versión.
**Evidencia:** captura citada (Archivos grandes, solo código).
**Solución propuesta:** cabeceras, o «Cambio mayor», «Cambio menor» y un `ToolTip`; «Modificado el» para la fecha.
**Criterio de aceptación:** cada dato de la fila se entiende sin conocer versionado semántico.

### P-06-15 · Rendimiento no avisa cuando falla la lectura y Servicios no dice que está leyendo
**Área:** Diseño y UI/UX · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `Timonel.Core/ViewModels/PerformanceViewModel.cs:109` (`if (_monitor.HasError || ...) return;`) y `Timonel/Pages/PerformancePage.xaml` (sin `InfoBar`); `Timonel/Pages/ServicesPage.xaml:129-203` (sin `ProgressBar`; `EmptyText` vacío hasta la primera lectura).
**Estado:** nuevo
**Problema:** si la lectura falla, Inicio, que usa el mismo monitor, lo dice; Rendimiento se queda con las cifras y gráficas viejas. Servicios muestra la tabla en blanco mientras lee, también al pasar a Todos.
**Impacto:** datos parados que parecen actuales; una espera sin señal.
**Evidencia:** lectura del código; no se ha provocado el fallo ni medido la espera.
**Solución propuesta:** el mismo `InfoBar` de Inicio en Rendimiento y la barra de Arranque en Servicios.
**Criterio de aceptación:** las dos páginas muestran su estado de error o carga.

### P-06-16 · Algunos fallos se cuentan sin decir qué hacer
**Área:** Diseño y UI/UX · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `Timonel.Core/ViewModels/ServiceMessages.cs:39,53` («Windows no lo permitió.»); `StartupViewModel.cs:163,168` y `SettingsViewModel.cs` (`OpenWithWindows`, «Windows no dejó cambiarlo.»); `CleanupViewModel.cs:145` («No se pudo limpiar: …»); `Timonel.Core/Programs/Winget.cs:191` («winget terminó con el código 0x…»).
**Estado:** nuevo
**Problema:** ni causa probable ni siguiente paso, al contrario que la mayoría de los textos de la app.
**Impacto:** el usuario solo puede repetir.
**Evidencia:** lectura del código.
**Solución propuesta:** añadir la salida: dónde hacerlo a mano (Servicios de Windows, Administrador de tareas) o la causa habitual (directiva, antivirus, archivo en uso).
**Criterio de aceptación:** cada mensaje de fallo termina con algo que se pueda hacer.

### P-06-17 · Al enviar a la papelera aparece un «Cancelar» que no hace nada
**Área:** Diseño y UI/UX · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `Timonel/Pages/Cleanup/LargeFilesPage.xaml:41-57`; `Timonel.Core/ViewModels/LargeFilesViewModel.cs:99,108-111`.
**Estado:** nuevo
**Problema:** el bloque con «Cancelar» se ve siempre que `Working` no está vacío, también con «Enviando a la papelera…», pero `Cancel()` solo conoce la búsqueda (`_cancellation` es `null`).
**Impacto:** se pulsa creyendo que detiene el envío y todo sigue.
**Evidencia:** lectura del código.
**Solución propuesta:** ocultar el botón salvo durante la búsqueda.
**Criterio de aceptación:** «Cancelar» solo se ve cuando cancela algo.

### P-06-18 · Los nombres de servicios se cortan y solo se leen enteros con el ratón
**Área:** Diseño y UI/UX · **Severidad:** Bajo · **Confianza:** Confirmado · **Verificación:** ejecución, estática · **Esfuerzo:** Bajo
**Ubicación:** `Timonel/Pages/ServicesPage.xaml:111-117,149-159`; `Timonel.Core/ViewModels/ServicesViewModel.cs:17,25-26`. Capturas `claro/17-servicios-todos.png`, `oscuro/16-servicios.png`, `minima/17-servicios-todos.png`.
**Estado:** nuevo
**Problema:** Estado (104), Arranque (170), Puerto (88) y Memoria (88) son fijos; el nombre se queda con unos 255 px al tamaño de fábrica mientras Puerto va casi siempre vacía y Arranque sobra para «Manual». Hay `ToolTip` en el nombre (`:157`), así que se puede leer con el ratón; no con teclado, y el nombre interno (`:158`) no tiene ni eso.
**Impacto:** varios servicios que solo difieren al final se confunden antes de detener uno (la pregunta sí enseña el nombre entero).
**Evidencia:** capturas citadas.
**Solución propuesta:** estrechar Puerto y Arranque, o partir el nombre en dos líneas; `ToolTip` también en el detalle.
**Criterio de aceptación:** a 1120 px no se corta un nombre habitual mientras haya columnas con hueco.

### P-06-19 · «Última consulta» da la hora pero no el día
**Área:** Diseño y UI/UX · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `Timonel.Core/ViewModels/UpdatesViewModel.cs:102` (`ToString("t", culture)`).
**Estado:** nuevo
**Problema:** Timonel puede pasar días en la bandeja y la lista no se vuelve a consultar sola salvo con el aviso diario encendido.
**Impacto:** «5:49 p. m.» de hace dos días parece del mismo día.
**Evidencia:** código; el formato se ve en `oscuro/10-actualizaciones.png`.
**Solución propuesta:** añadir la fecha cuando no sea la de hoy.
**Criterio de aceptación:** una consulta de otro día muestra su fecha.

### P-06-20 · Desactivar una tarea que corre en otros momentos solo se explica después de hacerlo
**Área:** Diseño y UI/UX · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `Timonel/Pages/StartupPage.xaml:25`; `StartupPage.xaml.cs:40-54`; `Timonel.Core/ViewModels/StartupViewModel.cs:67-69,155-157`.
**Estado:** nuevo
**Problema:** la cabecera promete que desactivar «únicamente deja de abrirse por su cuenta», pero en estas tareas se detienen todos sus disparadores. La fila dice «también en otros momentos» (y puede cortarse), sin decir que también se apagan; la frase completa sale tras el clic.
**Impacto:** se puede parar sin querer, por ejemplo, el actualizador de un programa. Tiene vuelta atrás con «Activar».
**Evidencia:** lectura del código.
**Solución propuesta:** confirmar solo en este caso con el texto que hoy va después.
**Criterio de aceptación:** antes de desactivar una de estas tareas se dice que dejará de ejecutarse también en los demás momentos.

## Propuestas

### P-06-P1 · Hacer visibles las acciones que solo están en el menú de botón derecho
**Área:** Diseño y UI/UX · **Tipo:** Propuesta · **Retorno:** Medio · **Esfuerzo:** Medio
**Ubicación:** `src/Timonel/Pages/ProcessesPage.xaml.cs:255-290`, `src/Timonel/Pages/Programs/UpdatesPage.xaml.cs:108-127` y `src/Timonel/Pages/ConnectionsPage.xaml.cs:153-175`
**Problema:** proteger un proceso, ver sus detalles, copiar PID, puerto, ruta o dirección, abrir su carpeta y omitir u ocultar una actualización no tienen ningún indicio en pantalla (`ProcessesPage.xaml.cs:255-290`, `UpdatesPage.xaml.cs:108-127`, `ConnectionsPage.xaml.cs:153-175`). Solo lo explican los diálogos Protegidos y Ocultas, a los que se llega por «…». Proteger importa porque Auto-Kill y el atajo lo respetan.
**Impacto:** un botón «…» para la fila elegida, o una línea de ayuda como la de Conexiones.

### P-06-P2 · Que Inicio lleve a algún sitio
**Área:** Diseño y UI/UX · **Tipo:** Propuesta · **Retorno:** Bajo · **Esfuerzo:** Medio
**Ubicación:** `src/Timonel/Pages/HomePage.xaml:8`
**Problema:** la primera pantalla muestra cuatro cifras y deja dos tercios en blanco (`oscuro/01-inicio.png`).
**Impacto:** tarjetas pulsables (Memoria a Procesos, Disco a Limpieza, actualizaciones pendientes a Programas) orientan la primera vez.

## Hipótesis por verificar

- En P-06-01, el resumen superpuesto puede además interceptar los clics sobre «Detalles» y «Usuarios» (se declara después del `SelectorBar` en la misma celda). Comprobar pulsando a 500 px.
- En Conexiones a 500 px, la fila del selector de vistas deja al resumen casi sin ancho, y la del buscador, el filtro (`MinWidth="180"`) y «Medir consumo» dejan la búsqueda en unos 100 px (`ConnectionsPage.xaml:28-80`).
- `UpdateDialog` y `LeftoversDialog` a 400 px de alto pueden obligar a desplazar el diálogo para ver el progreso o el error.

## Pendiente de verificar en ejecución

- Conexiones: las tres vistas a 500 px y a 700 px, con una dirección IPv6 (P-06-03).
- Ventana maximizada en 1920 px: salto del título (P-06-11) y ancho de las tablas.
- Escalado 150 % y 200 % y alto contraste: no hay capturas.
- Versión inglesa a 500 px (no hay capturas): P-06-01 y P-06-02.
- Servicios con cambios pendientes a 500 px («Deshacer cambios»).
- Diálogos de confirmación con listas largas, historial, detalles, cambios de servicios, restos y actualización de Timonel: no hay capturas.

## Para otras áreas

- Área 5: P-06-01 y P-06-02 empeoran con el texto de Windows ampliado (se suman a P-05-05).
- Área 10: «Arrancar» y «Arranque» van juntos en Servicios como botones distintos, y «Arranque» es además una sección.
- Áreas 1 o 7: `StartupViewModel.LoadAsync` y `CleanupViewModel.AnalyzeAsync` no capturan errores y se llaman desde `async void OnLoaded`; no he comprobado si sus lecturas pueden lanzar.

## Puntos fuertes

- Las confirmaciones dicen qué va a pasar: nombres, puertos que quedan libres, «no va a la papelera», cuántos quedan fuera y por qué, y el permiso que pedirá Windows.
- Lo que borra usa «Cancelar» por defecto; Restos no trae nada marcado y «Deshabilitar» ofrece la alternativa (Manual).
- Casi todas las pantallas tienen texto de vacío que dice qué hacer.
- Temas claro y oscuro coherentes, sin colores fijos en el XAML leído; gráficas, tarjetas y Ajustes se recolocan bien a 500 px.
- El español y el inglés caben sin cortes al tamaño de fábrica en las capturas vistas.
- Cantidades, fechas y porcentajes pasan por `Format` y la región de Windows.
- Columnas que se retiran según el ancho y filas que no se mueven mientras se usan.

## Para escalar

Nada.

## Qué se revisó y qué no

- Leído entero: XAML y código de ventana, páginas, diálogos y `ProgramProgress`; `DialogGate`, `DevelopmentWatch`, `UpdateReminder`; los ViewModels de actualizaciones, trabajos, temporales, archivos grandes, instalados, catálogo, arranque, mensajes de cierre y de servicios. `CONTEXT.md` y `ROADMAP.md`.
- Por búsqueda o por tramos: `ProcessesViewModel`, `ConnectionsViewModel`, `ServicesViewModel`, `SettingsViewModel`, `PerformanceViewModel`, `HomeViewModel`, `ConnectionRow`. `LineChart.xaml.cs`, `IconCache` y `Notifier`, solo lo que afecta a textos.
- Capturas: oscuro 01, 02, 05, 06, 10, 10b, 10c, 10d, 12, 14, 16, 18 y 19; claro 03, 04, 11, 13, 15 y 17; inglés 03, 15, 18 y 19; las 16 de `minima/`, sin abrir sus árboles; los dos diálogos. Árboles: solo búsqueda del globo «Ctrl+F».
- No revisado: Conexiones en ejecución; el resto de capturas en inglés y los temas no elegidos de cada pantalla.
- Skills de apoyo: `winui:winui-code-review` (lista leída; su pauta de `x:Uid` y `.resw` contradice una decisión registrada y no se aplica) y `ui-ux-pro-max` (`references/quick-reference.md`, solo por búsqueda de las pautas de estados, errores, confirmaciones, coherencia y truncado; sin scripts). Sin otras herramientas; no se compiló ni se abrió la app.

### Sobre los nombres «Zombie Finder» y «Auto-Kill»
Se entienden gracias a la explicación que tienen debajo en Ajustes, en los dos idiomas, y el aviso de la fila («Lleva … sin actividad y ocupa un puerto») no usa el nombre. No lo doy como defecto.

## Modelo real con el que trabajaste

Sonnet 5.6 (`claude-sonnet-5-6`) · esfuerzo medium, según el encargo.

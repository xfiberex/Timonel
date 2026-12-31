# Registro de cambios

Qué cambia en cada versión de Timonel, contado para quien lo usa. En inglés está en [CHANGELOG.en.md](CHANGELOG.en.md). El
porqué de cada decisión está en [CONTEXT.md](CONTEXT.md).

Las versiones siguen [Versionado Semántico](https://semver.org/lang/es/). Lo nuevo se escribe en «Sin publicar», en los dos
archivos, y `release.ps1` le pone el número y la fecha al publicarlo.

## [Sin publicar]

### Cambiado
- Los nombres de los servicios se leen enteros: tienen más sitio y, si hace falta, dos líneas.
- El avance y el resultado de Programas y Limpieza salen debajo de los botones, que ya no se mueven justo cuando ibas a pulsarlos.
- Con la ventana maximizada, el título de Inicio, Rendimiento y Ajustes está en el mismo sitio que en las demás secciones.
- El desinstalador dice que, con tus ajustes, se borran también los cambios de servicios que podías deshacer desde Timonel.

### Corregido
- En Programas, el resultado de una pestaña ya no se queda al pasar a otra. Si un trabajo acaba mientras miras otra pestaña, el aviso dice
  de cuál es.
- Las cabeceras de varias listas no acababan justo donde sus columnas.
- Si Windows abría Timonel directamente en la bandeja, seguía leyendo el equipo cada dos segundos hasta que enseñabas la ventana. Ahora no
  gasta nada mientras nadie lo mira.

## [0.7.0] — 2026-12-30

### Añadido
- Analizar y limpiar los temporales se puede cancelar. Al cancelar una limpieza se dice cuánto se había borrado ya.

### Cambiado
- Buscar en Servicios y en Instalados responde antes, y lo que tenías elegido sigue elegido si la búsqueda no lo esconde.
- Analizar los archivos temporales lee cada carpeta una sola vez, y deja de mirar una en cuanto ve que se está usando.
- En una ventana baja, las listas enseñan de cuatro a seis filas donde antes a veces cabía una: el título va junto a las pestañas, los
  márgenes encogen y se quitan las cabeceras que no sirven para ordenar.
- Si no cabe entero lo que se puede buscar, el cuadro dice «Buscar» en lugar de media frase. Entero sale al dejar el puntero encima.
- Los procesos se cierran, y no unas veces se cierran y otras se finalizan: el botón, la pregunta y el resultado dicen lo mismo.
- En Servicios, lo que se llamaba «Arranque» es ahora «Tipo de inicio», como en Windows, para no confundirlo con la sección Arranque.
- Actualizaciones y Archivos grandes tienen cabeceras que dicen qué es cada dato, y al dejar el puntero sobre «Mayor», «Menor» o «Parche» se
  explica qué quiere decir.
- «Última consulta» dice también el día.

### Corregido
- Si no se puede leer el estado del equipo, Rendimiento lo avisa, en lugar de dejar las últimas cifras como si fueran las de ahora.
- Servicios enseña que está leyendo la lista, en lugar de quedarse en blanco.
- Cuando Windows no deja cambiar algo, o no se puede limpiar, el mensaje dice qué probar.
- Volver a buscar actualizaciones ya no quita lo que tenías elegido ni el motivo de las que fallaron, y la consulta diaria no cambia la lista
  mientras hay una pregunta abierta.
- En Procesos y en Conexiones ya no sale un «Ctrl+F» suelto en cualquier punto: el atajo lo dice el buscador.

## [0.6.0] — 2026-12-30

### Cambiado
- Al cerrar varios procesos a la vez, Intro ya no los cierra nada más abrirse la pregunta: hay que elegir el botón.
- «Vaciar» un historial pregunta antes de borrarlo.
- En Arranque, desactivar una tarea programada que se ejecuta también en otros momentos avisa antes de que dejará de hacerlo en todos.

### Corregido
- Con «Pedir permiso una sola vez», un lote de varios programas podía pararse a la mitad diciendo que el proceso con permiso se había cerrado.
- El registro de fallos (`crash.log`) dice qué versión de Timonel y de Windows eran, y recoge fallos que antes cerraban Timonel sin dejar rastro.
- Con el teclado, el foco ya no salta a otro sitio cuando el botón que acabas de pulsar se desactiva mientras Timonel trabaja.
- Un lector de pantalla dice ahora para qué es cada ajuste, qué error tiene, y sobre qué actúa cada «Quitar», «Mostrar» o «Deshacer». También
  lo que lee y escribe un proceso y el identificador de cada programa en Instalar y Actualizaciones, y puede saltar entre las tarjetas de
  Inicio y de Rendimiento.
- En Archivos grandes ya no sale un «Cancelar» que no hacía nada mientras se envían archivos a la papelera.

## [0.5.0] — 2026-12-29

### Cambiado
- La ventana no se puede dejar tan baja como antes, para que en las listas quepan más filas. Acoplarla a un lado o a una esquina de la
  pantalla funciona igual.

### Añadido
- Las gráficas de Rendimiento se recorren con las flechas izquierda y derecha, y un lector de pantalla dice el valor de ahora, la media y
  el máximo.

### Seguridad
- Al actualizar Timonel se ejecuta siempre el instalador que se comprobó, aunque otro programa cambie la carpeta de sitio entretanto.
- Una lista de programas importada no puede esconder qué se va a instalar: la pregunta empieza por el identificador de cada programa, y
  los nombres salen en una sola línea.
- Al desinstalar un programa ya no se ofrece como resto una carpeta que tenga dentro la de otro programa instalado, ni una que esté detrás
  de un enlace.

### Corregido
- Un lector de pantalla dice ahora los errores y los avisos que aparecen en la página, sin tener que buscarlos, y si un grupo de
  Procesos o de Conexiones está plegado, desplegado, o de qué programa cuelga una fila.
- Inicio, Rendimiento y las preguntas con una lista larga se pueden desplazar con el teclado.
- Con el texto de Windows agrandado, las filas, las columnas, las tarjetas y el menú crecen con él en lugar de cortar las letras.
- En una ventana estrecha ya no queda ningún botón fuera de la vista: los que no caben bajan a otra línea. En Archivos grandes faltaba
  «Enviar a la papelera», y en Servicios, «Deshacer cambios».
- En una ventana estrecha, el resumen de Procesos ya no se escribe encima de las pestañas, y en Conexiones siempre se lee el nombre del
  programa.
- Al cerrar un programa del que algún proceso ya había terminado, ya no se dice que «alguno sigue abierto».
- Con Auto-Kill o Zombie Finder encendidos, la CPU de Procesos ya no da saltos sueltos.
- Si contestas que no cuando Windows avisa de que un archivo no cabe en la papelera, ya no se cuenta como un fallo, y el resumen de
  Archivos grandes se pone al día al quitar archivos.
- Si Windows no deja abrir el instalador de una versión nueva, se dice así, y no que no diste permiso.
- Un fallo de winget ya no se confunde con una cancelación porque aparezca «1223» dentro de una versión o de una dirección.
- Si algo no se puede guardar, porque el disco está lleno o porque otro programa tiene cogido el archivo, Timonel lo avisa. Un ajuste
  cambiado justo antes de cerrar ya no se puede perder.
- Un archivo de ajustes o de historial con valores vacíos ya no impide abrir Timonel, y un apagón a mitad de guardar no lo deja en blanco.
- Si los ajustes no se pueden leer, el aviso dice también que los programas protegidos no lo están.
- Si te vas a otra sección mientras se desinstala un programa, al volver a Instalados se te ofrecen los restos que haya dejado.
- Si un servicio se detiene y no vuelve a arrancar al reiniciarlo, o su arranque cambia solo a medias, Timonel lo dice, y ese cambio se
  puede deshacer.
- Si algo corta desde fuera la medición de la red, se avisa, en lugar de seguir enseñando ceros.
- Un lote de actualizaciones con un solo permiso ya no se queda esperando, ni cierra Timonel, si su proceso falla.

## [0.4.0] — 2026-12-29

### Cambiado
- Timonel ya no necesita .NET: se instala sin descargar nada más, se abre antes y ocupa algo menos de memoria.

### Añadido
- En Programas, Instalados tiene un botón para volver a consultar lo que hay instalado. También se consulta solo después de actualizar,
  instalar o desinstalar, y cuando la lista tiene más de diez minutos.

### Seguridad
- Un programa sin permisos ya no puede colar su código en el Timonel que se abre como administrador a través de las variables de
  entorno de .NET.

### Corregido
- La memoria ya no crece al ir cambiando de sección, y al volver a una la encuentras por donde la dejaste.
- En Limpieza, los archivos grandes de un proyecto (`node_modules`, `.git` y otras carpetas que empiezan por punto) ya no se pueden
  enviar a la papelera tampoco fuera de tu carpeta de usuario.
- Al medir la red con la ventana minimizada, el consumo de los programas que se cierran sigue saliendo con su nombre.
- En Instalados se podía quedar apagado «Guardar la lista» cuando todo estaba al día.
- Los programas con nombres en chino, japonés o coreano no salían al buscarlos, o no se podían instalar ni desinstalar.
- «Actualizar todo» podía incluir programas anclados en winget cuando eran los únicos con una versión nueva.
- Si winget no contesta en tres minutos, Timonel lo dice y se puede volver a intentar. Antes había que cerrarlo. La descarga de una
  versión nueva de Timonel también se corta si pasa medio minuto sin recibir nada.
- Si una actualización de Timonel se corta a medias, basta con volver a lanzar el instalador. Antes podía negarse a seguir.
- Si otro programa tenía cogidos los ajustes o un historial justo al abrir Timonel, se daban por vacíos y se perdían al guardar.
  Ahora se conservan y un aviso lo dice.
- Si otro programa estaba leyendo los ajustes o un historial justo cuando Timonel los guardaba, el cambio se perdía sin avisar. Ahora
  Timonel insiste un momento hasta poder guardarlo.
- En Limpieza, «Archivos temporales» comprueba que la carpeta sea de verdad temporal: si Windows señala una tuya, como tu perfil o
  tus documentos, no la toca. Además enseña qué carpeta va a limpiar.
- En Servicios, «Deshacer cambios» toma el nombre de cada servicio de Windows, enseña también el interno, y solo ofrece los que siguen
  como los dejó Timonel. Si deshacer va a dejar deshabilitado uno que no es de desarrollo, pregunta antes.
- En Limpieza, lo que desmarcas en Temporales sigue sin marcar al cambiar de pestaña o de sección, hasta que vuelvas a analizar.
- El límite del Auto-Kill se puede cambiar antes de encenderlo. Si al encenderlo algún proceso ya lo supera, dice cuáles va a cerrar y
  pregunta.

## [0.3.0] — 2026-12-28

### Añadido
- **Las tareas programadas, en Arranque**: los programas que se abren al iniciar sesión con una tarea también salen, y se
  pueden desactivar. Las de Windows no se enseñan.

### Corregido
- En Arranque, al desactivar un programa cuyo archivo ya no existe, Timonel decía que seguía instalado.

## [0.2.0] — 2026-12-28

### Añadido
- **La GPU, en Rendimiento**: cuánto trabaja, su nombre y su memoria. Con varias tarjetas, cada una con lo suyo.

### Corregido
- En Conexiones, si empezabas a medir con el teclado, la lista podía quedarse sin ordenar por consumo.

## [0.1.0] — 2026-12-28

La primera versión de Timonel.

### Añadido
- **Procesos**, por programa, uno a uno o por usuario, con sus puertos. Los de desarrollo salen con su proyecto y su script.
- **Rendimiento**, con gráficas de CPU, memoria, disco y red.
- **Conexiones** de cada programa, y cuánto consume cada una.
- **Programas**: instalar, actualizar y desinstalar con winget, y llevarte tu lista a otro equipo.
- **Limpieza** de temporales y cachés, y búsqueda de archivos grandes.
- **Arranque**: qué se abre con Windows, y desactivarlo sin desinstalar nada.
- **Servicios** de Windows, con los de desarrollo aparte.
- En español y en inglés, y puede quedarse junto al reloj.
- Timonel avisa de sus versiones nuevas y se actualiza solo si se lo pides.

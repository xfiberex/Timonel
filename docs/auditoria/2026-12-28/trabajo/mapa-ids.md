# Equivalencia de ID provisionales y definitivos

| Provisional | Definitivo | Severidad o retorno | Título |
|---|---|---|---|
| P-02-01 | AUD-001 | Alto | Un programa sin permisos puede ejecutar su código dentro del Timonel elevado con variables de entorno de .NET |
| P-01-01 | AUD-002 | Medio | La lista de programas pierde el origen cuando nada tiene actualización, y no deja exportar |
| P-01-02 | AUD-003 | Medio | Los nombres con caracteres anchos (chino, japonés, coreano) desplazan el corte de las tablas de winget |
| P-01-03 | AUD-004 | Medio | Fuera de la carpeta del usuario, las piezas de un proyecto se pueden enviar a la papelera |
| P-01-04 | AUD-005 | Medio | «Actualizar todo» puede incluir los programas que winget pide nombrar uno a uno cuando son los únicos pendientes |
| P-02-02 | AUD-006 | Medio | «Deshacer cambios» puede cambiar como administrador un servicio distinto del que enseña |
| P-03-01 | AUD-007 | Medio | Midiendo la red con la ventana minimizada, lo medido se acumula sin recogerse hasta volver |
| P-03-09 | AUD-008 | Medio | La memoria crece con cada visita a una sección y no se recupera |
| P-05-01 | AUD-009 | Medio | Ningún mensaje de estado ni error fuera de los InfoBar de resultado se anuncia al lector de pantalla |
| P-05-02 | AUD-010 | Medio | Rendimiento, Inicio y los diálogos de texto largo no se pueden desplazar con el teclado |
| P-05-03 | AUD-011 | Medio | El estado desplegado o plegado de un grupo, y la jerarquía, no se exponen en la fila |
| P-05-04 | AUD-012 | Medio | Las gráficas solo ofrecen su título al lector de pantalla y el historial solo se consulta con el ratón |
| P-05-05 | AUD-013 | Medio | Alturas y anchos fijos cortan el texto con el tamaño de texto de Windows aumentado |
| P-06-01 | AUD-014 | Medio | En una ventana estrecha, el resumen de Desarrollo se escribe encima de las pestañas |
| P-06-02 | AUD-015 | Medio | Las barras de botones no se ajustan: en la ventana mínima hay acciones fuera de la vista |
| P-06-03 | AUD-016 | Medio | En Conexiones, con la ventana estrecha, el nombre del programa no cabe |
| P-06-04 | AUD-017 | Medio | El límite del Auto-Kill solo se puede cambiar después de encenderlo, cuando ya está cerrando |
| P-06-05 | AUD-018 | Medio | Temporales vuelve a marcar lo que se había desmarcado, y eso se borra sin papelera |
| P-07-01 | AUD-019 | Medio | Un fallo momentáneo al leer un archivo de datos se toma por «no hay datos», y el siguiente guardado los borra |
| P-07-02 | AUD-020 | Medio | Las consultas a winget y la descarga de la actualización no tienen tiempo máximo, y las consultas tampoco se pueden cancelar |
| P-07-03 | AUD-021 | Medio | «Archivos temporales» borra sin papelera lo que haya en la carpeta que diga `TEMP`, sin comprobar que sea temporal |
| P-07-04 | AUD-022 | Medio | Lo instalado se lee una sola vez y no hay forma de releerlo |
| P-08-01 | AUD-023 | Medio | El aislamiento de los UI tests respecto al equipo real no se comprueba |
| P-08-02 | AUD-024 | Medio | La antigüedad mínima de los temporales y los bloqueos de Edge y Brave no están fijados |
| P-08-03 | AUD-025 | Medio | Dos decisiones de pérdida viven en la capa WinUI y ninguna prueba las ejercita |
| P-08-04 | AUD-026 | Medio | La consulta, la descarga y el lanzamiento de la actualización real no tienen ninguna prueba |
| P-08-05 | AUD-027 | Medio | La verificación no tiene tiempo máximo y puede quedarse colgada sin ver nada |
| P-12-01 | AUD-028 | Medio | Una actualización interrumpida deja sin app, y el instalador puede negarse a repararla |
| P-12-02 | AUD-029 | Medio | Lo que se publica puede no corresponder al commit de la etiqueta |
| P-01-05 | AUD-030 | Bajo | Al cerrar un programa, si el proceso más antiguo ya no estaba, se dice que «alguno sigue abierto» |
| P-01-06 | AUD-031 | Bajo | Con Auto-Kill o Zombie Finder encendidos, algunas lecturas de CPU comparan intervalos de milisegundos |
| P-01-07 | AUD-032 | Bajo | Tres fallos distintos se cuentan como otra cosa |
| P-01-08 | AUD-033 | Bajo | Tras enviar archivos grandes a la papelera, el resumen sigue contando los que ya no están |
| P-01-09 | AUD-034 | Bajo | `TrackPopupMenu` está declarada con un retorno de 64 bits y devuelve un `BOOL` |
| P-02-03 | AUD-035 | Bajo | El proceso elevado acepta un servicio intocable por sesión si el sufijo va en mayúsculas |
| P-02-04 | AUD-036 | Bajo | La comprobación del instalador descargado se puede esquivar cambiando una unión de la carpeta de datos |
| P-02-05 | AUD-037 | Bajo | El nombre de un programa de una lista importada puede falsear la pregunta de instalación |
| P-02-06 | AUD-038 | Bajo | La búsqueda de restos puede ofrecer carpetas que usa otro programa, compartidas o tras una unión |
| P-02-07 | AUD-039 | Bajo | El Explorador se abre sin ruta completa desde Procesos |
| P-02-08 | AUD-040 | Bajo | La lectura de la carpeta de trabajo ajena puede escribir un byte más allá del búfer |
| P-02-09 | AUD-041 | Bajo | La compilación que se publica no usa archivo de bloqueo ni orígenes NuGet fijados |
| P-03-02 | AUD-042 | Bajo | Los mensajes del medidor de red se interpretan en el hilo de la interfaz |
| P-03-03 | AUD-043 | Bajo | Cada gráfica se redibuja entera una vez por cada propiedad que cambia |
| P-03-04 | AUD-044 | Bajo | Filtrar Instalados o Servicios reconstruye la lista entera en cada tecla |
| P-03-05 | AUD-045 | Bajo | Limpieza recorre dos veces las carpetas con antigüedad mínima, guarda la lista entera y no se puede cancelar |
| P-03-06 | AUD-046 | Bajo | `measure.ps1` no mide lo que pasa con la app días abierta, y depende de los ajustes de quien mide |
| P-05-06 | AUD-047 | Bajo | El foco salta cuando el botón que lo tiene se desactiva |
| P-05-07 | AUD-048 | Bajo | Los títulos de tarjeta de Rendimiento e Inicio no son encabezados |
| P-05-08 | AUD-049 | Bajo | Las explicaciones de Ajustes no están ligadas a su interruptor |
| P-05-09 | AUD-050 | Bajo | Botones «Quitar», «Mostrar» y «Deshacer» repetidos sin decir sobre qué actúan |
| P-05-10 | AUD-051 | Bajo | El nombre leído de algunas filas omite datos visibles |
| P-05-11 | AUD-052 | Bajo | El límite de Auto-Kill se lee con su máximo en notación científica |
| P-06-06 | AUD-053 | Bajo | Cada consulta de actualizaciones rehace las filas y se lleva la selección y el motivo de los fallos |
| P-06-07 | AUD-054 | Bajo | Al cerrar procesos, Intro confirma: el criterio del botón por defecto no es el mismo que al borrar |
| P-06-08 | AUD-055 | Bajo | «Vaciar» borra el historial al primer clic |
| P-06-09 | AUD-056 | Bajo | En Procesos sale un globo «Ctrl+F» suelto |
| P-06-10 | AUD-057 | Bajo | En la ventana mínima las listas quedan en dos o tres filas y la ayuda de búsqueda se corta |
| P-06-11 | AUD-058 | Bajo | Cada página repite su cabecera y sus medidas, y ya no coinciden |
| P-06-12 | AUD-059 | Bajo | Los avisos de progreso y resultado empujan los botones, y el de Programas sale en pestañas donde su fila no está |
| P-06-13 | AUD-060 | Bajo | La misma acción se llama «Finalizar» y «Cerrar» |
| P-06-14 | AUD-061 | Bajo | Actualizaciones y Archivos grandes enseñan columnas sin decir qué son |
| P-06-15 | AUD-062 | Bajo | Rendimiento no avisa cuando falla la lectura y Servicios no dice que está leyendo |
| P-06-16 | AUD-063 | Bajo | Algunos fallos se cuentan sin decir qué hacer |
| P-06-17 | AUD-064 | Bajo | Al enviar a la papelera aparece un «Cancelar» que no hace nada |
| P-06-18 | AUD-065 | Bajo | Los nombres de servicios se cortan y solo se leen enteros con el ratón |
| P-06-19 | AUD-066 | Bajo | «Última consulta» da la hora pero no el día |
| P-06-20 | AUD-067 | Bajo | Desactivar una tarea que corre en otros momentos solo se explica después de hacerlo |
| P-07-05 | AUD-068 | Bajo | Un `null` en un archivo de datos se acepta y tumba la app más tarde |
| P-07-06 | AUD-069 | Bajo | El lote elevado de winget no tiene respuesta para una línea cortada ni para un fallo inesperado del otro lado |
| P-07-07 | AUD-070 | Bajo | Ningún guardado importante se espera ni se comprueba |
| P-07-08 | AUD-071 | Bajo | Cuando el proceso elevado dice que no pudo, Timonel da por hecho que nada cambió |
| P-07-09 | AUD-072 | Bajo | Si la sesión de seguimiento de red se para desde fuera, Timonel sigue «midiendo» ceros |
| P-07-10 | AUD-073 | Bajo | El resultado de un trabajo largo vive en la página que lo pidió, y se pierde al cambiar de sección |
| P-07-11 | AUD-074 | Bajo | El archivo nuevo sustituye al bueno sin forzar antes la escritura a disco |
| P-08-06 | AUD-075 | Bajo | Se puede dar verde sin haber probado lo que dice el nombre |
| P-08-07 | AUD-076 | Bajo | Otras reglas sin una prueba que fallaría si se rompieran |
| P-08-08 | AUD-077 | Bajo | Una unitaria usa la papelera real del usuario |
| P-09-01 | AUD-078 | Bajo | Dos `using` de `System.Security.Principal` que no se usan, y ningún analizador los marca |
| P-09-02 | AUD-079 | Bajo | Seis `x:Name` en XAML que ningún código usa |
| P-09-03 | AUD-080 | Bajo | «Las filas no se mueven mientras se usan» se implementa cuatro veces, con nombres distintos |
| P-09-04 | AUD-081 | Bajo | La plomería de lista, foco y menú contextual de Conexiones y Procesos está copiada |
| P-09-05 | AUD-082 | Bajo | Las tres páginas de Programas repiten el flujo de acción por lotes y el cableado de eventos |
| P-09-06 | AUD-083 | Bajo | Helpers de visibilidad iguales copiados en cuatro páginas |
| P-09-07 | AUD-084 | Bajo | La barra de resultado se muestra con el mismo truco de cerrar y reabrir, copiado en cinco páginas |
| P-09-08 | AUD-085 | Bajo | Firmas de P/Invoke idénticas declaradas en varios archivos |
| P-09-09 | AUD-086 | Bajo | El protocolo de «proceso elevado con tubería» está escrito dos veces, con el mismo nombre de tubería en cuatro sitios |
| P-09-10 | AUD-087 | Bajo | El intervalo de 2 s del latido y el «hace N s» de la gráfica están puestos a mano en dos sitios |
| P-09-11 | AUD-088 | Bajo | La dirección del repositorio está escrita a mano en cinco sitios, en tres lenguajes |
| P-09-12 | AUD-089 | Bajo | `IsWingetFake` decide cinco cosas que no son de winget, y las costuras de prueba se leen en seis sitios |
| P-09-13 | AUD-090 | Bajo | Dos nombres chocan o engañan: `Texts.List` frente al control `List`, y `MinimumBytes` con dos valores |
| P-09-14 | AUD-091 | Bajo | `ConnectionsViewModel` mezcla la lectura, la medición, la construcción de filas y los textos; los constructores de filas escriben el resumen |
| P-09-15 | AUD-092 | Bajo | `AppServices` mezcla la composición de la app, las costuras de prueba, la persistencia de protegidos y la búsqueda de restos |
| P-09-16 | AUD-093 | Bajo | La regla de qué protege el menú de Procesos (proyecto, script o imagen) vive en la página, y las pruebas no la alcanzan |
| P-09-17 | AUD-094 | Bajo | Utilidades de Windows repetidas: «mostrar en el Explorador» y «copiar al portapapeles» |
| P-09-18 | AUD-095 | Bajo | Los scripts repiten sus funciones de salida y leen la versión de dos formas |
| P-10-01 | AUD-096 | Bajo | «Arranque» significa dos cosas en la app, y el botón de Servicios usa el mismo nombre que la sección |
| P-10-02 | AUD-097 | Bajo | La confirmación de borrar datos al desinstalar no nombra los cambios de servicios que se pueden deshacer |
| P-11-01 | AUD-098 | Bajo | El README avisa de que un valor de la línea de comandos puede enseñarse como script, pero no de que además queda en `history.json` |
| P-11-02 | AUD-099 | Bajo | El README dice que, fuera de Programas, winget no se consulta, y el aviso de actualizaciones sí lo hace |
| P-11-03 | AUD-100 | Bajo | Las filas de los UI tests no dicen que las ventanas aparecen en el escritorio del usuario ni que el comando es seguro solo en Debug |
| P-11-04 | AUD-101 | Bajo | CONTEXT dice que el aviso de versiones nuevas está apagado en la práctica, pero viene encendido y corre minimizado |
| P-11-06 | AUD-102 | Bajo | CONTEXT enumera menos archivos de datos y menos variables de entorno de las que usa el código |
| P-11-07 | AUD-103 | Bajo | El comentario de `CrashLog` dice que nunca sobrescribe, y el código reescribe el archivo al pasar de 256 KB |
| P-11-09 | AUD-104 | Bajo | Quien tiene un fallo no sabe dónde avisar ni qué archivo mirar |
| P-11-10 | AUD-105 | Bajo | El README no explica cómo desinstalar, dónde quedan los datos ni cómo actualizar desde dentro |
| P-11-11 | AUD-106 | Bajo | Dos frases del README no dicen lo que hace la app: el idioma se aplica al reabrir, y la lista guardada lleva también el nombre |
| P-12-03 | AUD-107 | Bajo | Si falla el push, el corte no se puede retomar con el script y el aviso no dice cómo terminarlo |
| P-12-04 | AUD-108 | Bajo | Requisitos del instalador comprobados tarde y script sin modo estricto |
| P-12-05 | AUD-109 | Bajo | `crash.log` no dice la versión y no recoge los fallos de hilos secundarios |
| P-12-06 | AUD-110 | Bajo | En Windows ARM64 el instalador busca .NET en la carpeta de otra arquitectura |
| P-12-07 | AUD-111 | Bajo | El formato de `.editorconfig` (finales de línea, sangrado) no lo comprueba nadie |
| P-01-P1 | AUD-112 | Propuesta · Alto | Guardar salidas reales de winget como casos de prueba |
| P-07-12 | AUD-113 | Propuesta · Alto | Para cerrar P-02-01 (b), probar antes AOT en la app entera que un segundo ejecutable |
| P-08-P2 | AUD-114 | Propuesta · Alto | Lista de comprobación manual de lo que exige UAC |
| P-02-12 | AUD-115 | Propuesta · Medio | Publicar un SBOM y avisar si el .NET que descarga el instalador se queda atrás |
| P-03-07 | AUD-116 | Propuesta · Medio | No volver a enumerar todos los adaptadores de red en cada latido |
| P-05-P1 | AUD-117 | Propuesta · Medio | Punto de referencia principal y atajos para saltar al contenido |
| P-05-P2 | AUD-118 | Propuesta · Medio | Comprobar la accesibilidad en los UI tests |
| P-06-P1 | AUD-119 | Propuesta · Medio | Hacer visibles las acciones que solo están en el menú de botón derecho |
| P-07-13 | AUD-120 | Propuesta · Medio | Anotar en `crash.log` lo que hoy falla en silencio |
| P-07-14 | AUD-121 | Propuesta · Medio | Versión de esquema y copia anterior de los archivos de datos |
| P-08-P1 | AUD-122 | Propuesta · Medio | Migrar a xunit v3 para declarar omisiones y límites |
| P-12-09 | AUD-123 | Propuesta · Medio | Publicar como borrador, comprobar y luego hacer pública; retirar sin borrar |
| P-12-10 | AUD-124 | Propuesta · Medio | Un camino visible para avisar de un problema |
| P-02-10 | AUD-125 | Propuesta · Bajo | Comprobar quién está al otro lado de las tuberías |
| P-02-11 | AUD-126 | Propuesta · Bajo | Cargar las DLL nativas solo desde System32 |
| P-03-08 | AUD-127 | Propuesta · Bajo | Una sola lectura de procesos también para Limpieza y los restos |
| P-05-P3 | AUD-128 | Propuesta · Bajo | Más margen para la segunda pulsación del atajo |
| P-06-P2 | AUD-129 | Propuesta · Bajo | Que Inicio lleve a algún sitio |
| P-08-P3 | AUD-130 | Propuesta · Bajo | Medir cobertura sin imponer umbral |
| P-09-P1 | AUD-131 | Propuesta · Bajo | Un helper para «1 X / N Xs» en lugar de escribirlo a mano en unos 20 sitios |
| P-12-08 | AUD-132 | Propuesta · Bajo | Un flujo mínimo de GitHub Actions como segunda red |
| P-12-11 | AUD-133 | Propuesta · Bajo | Dejar igual la cadena de herramientas en los dos equipos |
| P-09-P2 | AUD-082 | unido | |

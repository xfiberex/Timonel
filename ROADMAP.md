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
| **9a** | Conexiones: con qué equipos habla cada programa, y quién está conectado a este | ⏳ Pendiente |
| **9b** | Conexiones: cuánto consume cada una | ⏳ Pendiente |

## Límites de coste

Se miden con `tools\measure.ps1` al cerrar cada fase, siempre en el mismo equipo: Ryzen 3 7320U con 7,2 GB de RAM.

Todas son del 2026-12-27. La CPU es del equipo entero, y el tamaño no cuenta el runtime de .NET. Desde la fase 4c, cada sección se mide 8 segundos y no 15.

El arranque es el de una copia recién publicada, y la primera vez varía mucho, de 1,5 a 3 s. Las siguientes son unos 0,75 s.

| | Fase 1 | Fase 2 | Fase 3a | Fase 3b | Fase 4a | Fase 4b | Fase 4c | Fase 5 | Fase 6 | Memoria |
|---|---|---|---|---|---|---|---|---|---|---|
| Tamaño publicado | 94,4 MB | 94,7 MB | 94,8 MB | 94,9 MB | 95,1 MB | 95,2 MB | 95,3 MB | 95,4 MB | 95,5 MB | 95,5 MB |
| Arranque hasta que existe la ventana | 2,5 s | 1,3 y 1,7 s | 1,5 s | 1,5 s | 1,7 s | 1,7 s | 1,6 s | 1,7 s | 1,7 s | 3,1 s |
| Inicio | 60,6 MB, 0,63 % | 63,3 MB, 0,48 % | 71,8 MB, 0,56 % | 72,4 MB, 0,60 % | 72,5 MB, 0,61 % | 72,4 MB, 0,62 % | 72,5 MB, 0,51 % | 74 MB, 0,56 % | 75,4 MB, 0,90 % | 72,4 MB, 0,59 % |
| Procesos | — | 98,1 MB, 0,59 % | 104 MB, 0,52 % | 108,2 MB, 0,70 % | 103,8 MB, 0,89 % | 108,9 MB, 0,86 % | 103,2 MB, 0,71 % | 104,6 MB, 0,46 % | 103,8 MB, 0,44 % | 90,2 MB, 0,27 % |
| Procesos, detalles | — | — | — | — | — | — | — | — | 113,3 MB, 0,46 % | 92,6 MB, 0,24 % |
| Rendimiento | — | 100,4 MB, 0,18 % | 108,7 MB, 0,20 % | 107 MB, 0,25 % | 107 MB, 0,30 % | 113 MB, 0,20 % | 110,1 MB, 0,27 % | 109,9 MB, 0,24 % | 116,7 MB, 0,39 % | 96,1 MB, 0,29 % |
| Servicios | — | — | — | 110 MB, 0,16 % | 109,5 MB, 0,27 % | 114,5 MB, 0,25 % | 107,4 MB, 0,22 % | 107,2 MB, 0,17 % | 112,9 MB, 0,24 % | 89,8 MB, 0,12 % |
| Servicios, todos | — | — | — | — | — | — | — | — | 117,1 MB, 0,15 % | 93,4 MB, 0,17 % |
| Programas | — | — | — | — | 113,4 MB, 0,12 % | 118,6 MB, 0,10 % | 111,8 MB, 0,02 % | 110,6 MB, 0,07 % | 121 MB, 0,17 % | 92,4 MB, 0,10 % |
| Arranque (sección) | — | — | — | — | — | — | — | 113,6 MB, 0,02 % | 125 MB, 0,05 % | 94,2 MB, 0,07 % |
| Limpieza | — | — | — | — | — | — | — | 121,9 MB, 0,10 % | 141,4 MB, 0,07 % | 92,2 MB, 0,05 % |
| Minimizada | 60,6 MB, 0,01 % | 96,8 MB, 0,03 % | 104,7 MB, 0,01 % | 109,9 MB, 0,00 % | 113,4 MB, 0,03 % | 118,6 MB, 0,05 % | 111,8 MB, 0,05 % | 122,1 MB, 0,05 % | 141,5 MB, 0,10 % | 91,4 MB, 0,10 % |

**Falta medir las fases 7 y 8, y .NET 11.** Se hicieron en otro equipo, y las cifras no se podrían comparar. La 7a se comparó allí
con la versión anterior, y no cambiaban ni el tamaño, ni el arranque, ni la memoria.

## Lo siguiente: Conexiones

Una sección para ver con quién habla el equipo y cuánto consume cada cosa. Cada programa se despliega en sus conexiones, como
en Procesos.

- **Fase 9a, sin permisos.** Por conexión: el programa, el equipo remoto y su puerto, el protocolo, el estado y si salió de
  aquí o entró de fuera. Se busca por programa, dirección o puerto, y se separan internet, la red local y el propio equipo.
  También quién está conectado a este por Escritorio remoto, y los puertos abiertos a la red. De UDP, Windows solo dice el
  puerto de aquí, no con quién habla.
- **Fase 9b, con permiso de administrador.** Lo que recibe y envía cada conexión y cada programa, por segundo y en total
  desde que se empieza a medir. Windows solo lo da con un seguimiento de eventos, que hay que mantener abierto: el proceso
  elevado de hoy cumple un encargo y termina, y este duraría mientras se mire. Apagado de fábrica. De aquí sale también la red
  por programa en Procesos.

Por decidir:

- **El nombre de cada dirección.** Averiguarlo pregunta al servidor de DNS por cada una, y hoy Timonel no envía nada fuera.
- **Cortar una conexión.** Windows lo permite con TCP y permiso de administrador, pero muchos programas la vuelven a abrir.

## Fuera de alcance

- **«Liberar memoria».** Vaciar la memoria de los procesos baja el porcentaje un momento, pero Windows tiene que volver a
  cargarla. En su lugar, la app dirá qué consume y dejará cerrarlo o quitarlo del arranque.
- **Antivirus y recortes con OCR.** Como mucho, un acceso a los de Windows.
- **Salud de discos.** Es terreno de FormatDiskPro.

## Pendiente dentro de lo ya hecho

- **Red por proceso.** Llega con la fase 9b.
- **Cerrar la sesión de otro usuario.** La vista Usuarios enseña lo que consume cada uno, pero no actúa sobre ellos.
- **GPU** en Rendimiento.
- **Tareas programadas en Arranque.** Algunos programas se abren al iniciar sesión con una tarea, y esas no salen.

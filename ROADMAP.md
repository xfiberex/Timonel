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

## Ahora toca

Antes de empezar otra función:

- [ ] **Usar la 0.3.0 unos días** en los dos equipos, el de sobremesa y la laptop, y apuntar aquí lo que falte o moleste.
- [ ] **Medir la 0.3.0 en la laptop** con `.\tools\measure.ps1 -Seconds 8` y completar con sus cifras la tabla de abajo. Hay que cerrar
  antes Timonel, también en la bandeja.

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

## Publicación

- **El repositorio tiene que seguir público.** La GPL pide que el código esté a la vista al dar el instalador a otros, y Timonel
  pregunta a GitHub sin identificarse: si fuera privado, las copias instaladas no verían ninguna versión nueva.
- **Firma.** Sin certificado, Windows avisa de que no conoce al editor. En ProcessDevKill se decidió no comprarlo.

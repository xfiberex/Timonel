# Timonel — Hoja de ruta

| Fase | Contenido | Estado |
|---|---|---|
| **1** | Base: solución, ventana, menú, página Inicio, pruebas y medición | ✅ Hecha |
| **2** | Procesos y Rendimiento, con puertos, procesos protegidos e historial de cierres | ✅ Hecha |
| **3a** | Desarrollo: proyecto y script de cada proceso, cierre en lote, Zombie Finder, Auto-Kill y atajo global | ✅ Hecha |
| **3b** | Servicios de desarrollo: SQL Server, PostgreSQL, MySQL, MongoDB, Redis, Docker e IIS | ✅ Hecha |
| **4** | Programas: todo lo de WingetUSoft | Pendiente |
| **5** | Limpieza (temporales y archivos grandes) y Arranque | Pendiente |
| **6** | Resto de servicios, usuarios y detalles | Pendiente |

## Límites de coste

Se miden con `tools\measure.ps1` al cerrar cada fase, siempre en el mismo equipo: Ryzen 3 7320U con 7,2 GB de RAM.

| Qué | Fase 1 (2026-12-27) | Fase 2 (2026-12-27) | Fase 3a (2026-12-27) | Fase 3b (2026-12-27) |
|---|---|---|---|---|
| Tamaño publicado, sin el runtime de .NET | 94,4 MB | 94,7 MB | 94,8 MB | 94,9 MB |
| Memoria en Inicio | 60,6 MB | 63,3 MB | 71,8 MB | 72,4 MB |
| Memoria en Procesos / Rendimiento / Servicios | — | 98,1 / 100,4 MB | 104 / 108,7 MB | 108,2 / 107 / 110 MB |
| CPU en Inicio / Procesos / Rendimiento / Servicios | 0,63 % / — / — | 0,48 % / 0,59 % / 0,18 % | 0,56 % / 0,52 % / 0,20 % | 0,60 % / 0,70 % / 0,25 % / 0,16 % |
| CPU minimizada | 0,01 % | 0,03 % | 0,01 % | 0,00 % |
| Arranque hasta que existe la ventana, primera vez tras publicar | 2,5 s | 1,3 y 1,7 s | 1,5 s | 1,5 s |

## Fuera de alcance

- **«Liberar memoria».** Vaciar la memoria de los procesos baja el porcentaje un momento, pero Windows tiene que volver a
  cargarla. En su lugar, la app dirá qué consume y dejará cerrarlo o quitarlo del arranque.
- **Antivirus y recortes con OCR.** Como mucho, un acceso a los de Windows.
- **Salud de discos.** Es terreno de FormatDiskPro.

## Pendiente dentro de lo ya hecho

- **Red por proceso.** Windows solo la da con un seguimiento de eventos que exige administrador. Se verá cuando exista el
  proceso elevado.
- **Cerrar procesos de otros usuarios o elevados.** Hoy se explica por qué no se puede; llegará con ese mismo proceso.
- **GPU** en Rendimiento.
- **Servicios con permisos, por probar a mano.** Las pruebas no pueden aceptar la pregunta de Windows: cubren todo menos el
  cambio en sí, que hay que hacer una vez con un servicio que no importe.
- **Bandeja del sistema.** El Auto-Kill y el atajo funcionan con la ventana minimizada, no con la app cerrada.

## Por decidir

- **Licencia.** ProcessDevKill es GPL-3.0 y WingetUSoft es MIT. Hay que elegir antes de publicar el repositorio.
- **Idiomas.** De momento solo español, con los textos en el código. WingetUSoft tiene cinco; cuanto más tarde se
  decida, más textos habrá que mover.

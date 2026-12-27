# Timonel — Hoja de ruta

| Fase | Contenido | Estado |
|---|---|---|
| **1** | Base: solución, ventana, menú, página Inicio, pruebas y medición | ✅ Hecha |
| **2** | Procesos y Rendimiento, con puertos, procesos protegidos e historial de cierres | Pendiente |
| **3** | Desarrollo: proyecto y script de cada proceso, cierre en lote, Zombie Finder, Auto-Kill, atajo global y servicios de desarrollo | Pendiente |
| **4** | Programas: todo lo de WingetUSoft | Pendiente |
| **5** | Limpieza (temporales y archivos grandes) y Arranque | Pendiente |
| **6** | Resto de servicios, usuarios y detalles | Pendiente |

## Límites de coste

Se miden con `tools\measure.ps1` al cerrar cada fase. Línea base de la fase 1, el 2026-12-27, en un Ryzen 3 7320U con
7,2 GB de RAM:

| Qué | Medido |
|---|---|
| Tamaño publicado, sin el runtime de .NET | 94,4 MB |
| Memoria, abierta en Inicio | 60,6 MB |
| CPU abierta / minimizada | 0,63 % / 0,01 % |
| Arranque hasta que existe la ventana, primera vez tras publicar | 2,5 s |

## Fuera de alcance

- **«Liberar memoria».** Vaciar la memoria de los procesos baja el porcentaje un momento, pero Windows tiene que volver a
  cargarla. En su lugar, la app dirá qué consume y dejará cerrarlo o quitarlo del arranque.
- **Antivirus y recortes con OCR.** Como mucho, un acceso a los de Windows.
- **Salud de discos.** Es terreno de FormatDiskPro.

## Por decidir

- **Licencia.** ProcessDevKill es GPL-3.0 y WingetUSoft es MIT. Hay que elegir antes de publicar el repositorio.
- **Idiomas.** De momento solo español, con los textos en el código. WingetUSoft tiene cinco; cuanto más tarde se
  decida, más textos habrá que mover.

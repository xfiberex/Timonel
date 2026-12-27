# Timonel

Un solo sitio para llevar el timón de un PC con Windows: procesos, rendimiento, programas, limpieza, arranque y
servicios. Reúne lo útil del Administrador de tareas y de PC Manager con dos proyectos propios,
[WingetUSoft](https://github.com/xfiberex/WingetUSoft) y [ProcessDevKill](https://github.com/xfiberex/ProcessDevKill).

> 🚧 **En construcción.** Funciona la página Inicio, con CPU, memoria, disco, procesos y tiempo encendido. El resto de
> secciones están en el menú, pero vacías: ver la [hoja de ruta](ROADMAP.md).

## Desarrollo

Hacen falta Windows 10 (19041) u 11 y el SDK de .NET 10.

```powershell
dotnet run --project src/Timonel
```

| Tarea | Comando |
|---|---|
| Verificar antes de dar algo por hecho | `.\verify.ps1` |
| Lo mismo, y además abrir la app y recorrerla | `.\verify.ps1 -Full` |
| Medir tamaño, arranque, memoria y CPU | `.\tools\measure.ps1` |
| Redibujar el icono | `.\tools\new-icon.ps1` |

La arquitectura y el porqué de cada decisión están en [CONTEXT.md](CONTEXT.md).

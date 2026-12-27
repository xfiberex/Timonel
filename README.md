# Timonel

Un solo sitio para llevar el timón de un PC con Windows: procesos, rendimiento, programas, limpieza, arranque y
servicios. Reúne lo útil del Administrador de tareas y de PC Manager con dos proyectos propios,
[WingetUSoft](https://github.com/xfiberex/WingetUSoft) y [ProcessDevKill](https://github.com/xfiberex/ProcessDevKill).

> 🚧 **En construcción.** Funcionan Inicio, Procesos y Rendimiento. Programas, Limpieza, Arranque y Servicios están en el
> menú, pero vacías: ver la [hoja de ruta](ROADMAP.md).

## Qué hace ya

- **Procesos.** Agrupados por programa, con PID, puertos TCP en escucha, CPU, memoria y entrada/salida. Se busca por nombre,
  PID o puerto, y se ordena por cualquier columna. Mientras el ratón o el teclado están en la lista, las filas no cambian
  de sitio.
- **Cerrar sin equivocarse.** Pregunta antes y dice qué puertos quedan libres. Los procesos críticos de Windows no se
  pueden cerrar, y se pueden proteger otros programas. Hay un historial de cierres.
- **Rendimiento.** Gráficas de CPU, memoria, disco y red con los dos últimos minutos.

En la lista: <kbd>Supr</kbd> finaliza, <kbd>←</kbd> y <kbd>→</kbd> pliegan y despliegan, <kbd>Ctrl</kbd>+<kbd>F</kbd> busca.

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

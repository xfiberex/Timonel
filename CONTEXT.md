# Timonel — Contexto

## Arquitectura

```
src/Timonel.Core     Lógica y ViewModels. net10.0 a secas: el compilador impide que dependa de Windows o de WinUI.
src/Timonel.Native   Llamadas a Windows. Implementa las interfaces de Core.
src/Timonel          La app WinUI 3: ventana, páginas y arranque.
tests/Timonel.Tests    Unitarias de Core, y de Native contra el Windows real.
tests/Timonel.UiTests  Abren la app compilada y la recorren con UI Automation.
```

Una sección nueva se declara en `Sections` (Core) y se le da su página en `MainWindow`. Las piezas se montan una vez en
`AppServices`; los ViewModels viven ahí, y las páginas se crean y se tiran al navegar. `Heartbeat` marca el ritmo de las
lecturas y se para con la ventana minimizada.

Los datos están en `%LocalAppData%\Timonel`: `settings.json`, `history.json` y `crash.log`. La variable `TIMONEL_DATA`
cambia la carpeta; la usan los UI tests.

## Reglas

- **Cerrar procesos.** Se puede cerrar un proceso o un programa entero, salvo los críticos de Windows y los protegidos.
  Todo pasa por `ProcessKiller`. Los cierres de varios programas y los automáticos (Nuke All, Auto-Kill, atajo global)
  solo actuarán sobre los procesos de desarrollo.
- **Un proceso es su PID y su hora de arranque.** Windows reutiliza los PID; con solo el número se cerraría otro.
- **Las filas no se mueven mientras se usan**, con el ratón, el teclado o un menú abierto en la lista.
- **Nada de COM mientras WinUI coloca elementos.** Una función de `x:Bind` se ejecuta en ese momento, y una llamada COM ahí
  deja entrar otros mensajes a mitad del trabajo: la carga de iconos cerraba la app de vez en cuando.
- **Sin administrador por defecto.** La app corre como el usuario; lo que necesite elevación irá en un proceso aparte.
- **Minimizada no trabaja.** Ninguna página lee nada mientras la ventana no se ve.
- **Nada bloqueante en el hilo de la interfaz.** Las lecturas van en `Task.Run`.

## Decisiones

| Fecha | Decisión | Motivo |
|---|---|---|
| 2026-12-27 | WinUI 3 y no Tauri | Reutiliza la lógica de WingetUSoft y evita WebView2: ProcessDevKill midió 440-480 MB contando sus procesos (en otro equipo) |
| 2026-12-27 | .NET 10 y no .NET 11 | El soporte de ambos termina el 14/11/2028, y WingetUSoft ya está probado con .NET 10 |
| 2026-12-27 | `Microsoft.WindowsAppSDK.WinUI` y no el metapaquete | El metapaquete arrastra AI y ML. Con el componente, la 2.7.2 publica 94,4 MB; WingetUSoft midió 150 MB con la 2.4.0 completa |
| 2026-12-27 | `CopyXamlResourcesToPublish` en el `.csproj` | Sin empaquetar, `publish` no copia los `.xbf` ni `Timonel.pri` |
| 2026-12-27 | `Timonel.Native` y no `Timonel.Windows` | Un espacio de nombres `Timonel.Windows` taparía a los `Windows.*` de WinRT |
| 2026-12-27 | Un fallo no controlado cierra la app | Tras un error desconocido no se sabe en qué estado quedó, y esta app cerrará procesos |
| 2026-12-27 | Procesos con `NtQuerySystemInformation` y no con `System.Diagnostics.Process` | Una sola llamada da todo, también de procesos ajenos, sin abrir cada uno ni ser administrador |
| 2026-12-27 | La lista enlaza huecos (`RowSlot`) y no filas | Mover elementos en un `ListView` le quita la selección, y aquí pasaría cada dos segundos |
| 2026-12-27 | Columna E/S y no Disco | El contador de Windows por proceso mezcla disco, red y dispositivos; llamarlo disco sería falso |
| 2026-12-27 | La red suma solo adaptadores con puerta de enlace | Los virtuales de Hyper-V y WSL contarían dos veces el mismo tráfico |
| 2026-12-27 | Un hueco en la gráfica y no un cero cuando no hay dato | Al minimizar o cambiar de red no se sabe qué pasó |

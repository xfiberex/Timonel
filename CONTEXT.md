# Timonel — Contexto

## Arquitectura

```
src/Timonel.Core     Lógica y ViewModels. net10.0 a secas: el compilador impide que dependa de Windows o de WinUI.
src/Timonel.Native   Llamadas a Windows. Implementa las interfaces de Core.
src/Timonel          La app WinUI 3: ventana, páginas y arranque.
tests/Timonel.Tests    Unitarias de Core, y de Native contra el Windows real.
tests/Timonel.UiTests  Abren la app compilada y la recorren con UI Automation.
```

Una sección nueva se declara en `Sections` (Core) y se le da su página en `MainWindow`.

## Reglas

- **Cerrar procesos.** Uno a uno se podrá cerrar cualquiera, salvo los críticos de Windows y los protegidos. Los cierres
  en lote y los automáticos (Nuke All, Auto-Kill, atajo global) solo actúan sobre los procesos de desarrollo.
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

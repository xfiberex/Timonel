# Timonel — Histórico

Tareas cerradas de la [hoja de ruta](ROADMAP.md) y registro de cada cierre. Solo se añade; no se reescribe.

## Registro

- 2026-12-28 · AUD-019 · **Cerrada.** La lectura se reintenta y, si no se puede, ese archivo no se vuelve a escribir hasta reabrir; un aviso lo dice en la ventana. Tres pruebas unitarias y una de interfaz con el archivo cogido; `verify.ps1 -Full` en verde.
- 2026-12-28 · AUD-021 · **Cerrada.** Dentro de los perfiles solo vale `%LocalAppData%\Temp`; fuera, ni raíces de unidad ni carpetas del usuario o de Windows. La fila y la confirmación enseñan la carpeta. 30 casos unitarios y la ruta comprobada en el diálogo; `verify.ps1 -Full` en verde.
- 2026-12-28 · AUD-006 · **Cerrada.** Los nombres y el arranque actual salen de Windows, no de `services.json`; lo que no cuadra no se ofrece; el diálogo enseña el nombre interno, y dejar deshabilitado un servicio se pregunta también al deshacer. Dos pruebas nuevas con un archivo falseado; `verify.ps1 -Full` en verde. Sin ver en pantalla: el diálogo, que necesita cambiar un servicio real.
- 2026-12-28 · AUD-018 · **Cerrada.** Lo elegido vive en `CleanupViewModel` y solo un análisis nuevo vuelve a marcar lo sugerido. Una prueba unitaria y otra de interfaz que desmarca, cambia de pestaña y de sección, vuelve y limpia; `verify.ps1 -Full` en verde.
- 2026-12-28 · AUD-017 · **Cerrada.** El límite se cambia con el interruptor apagado, y encenderlo enseña lo que ya lo supera y pregunta antes de guardar nada. Tres pruebas unitarias y dos de interfaz, una con un proceso de 300 MB; `verify.ps1 -Full` en verde y los diálogos vistos en captura.
- 2026-12-29 · AUD-001 · **Cerrada.** Se publica en nativo: sin .NET que cargar, ninguna de sus variables de entorno cambia nada. Comprobado sin elevar con el publicado y con la versión anterior como control: raíz, ganchos, perfilador, puerto de diagnóstico y `DOTNET_GCPath`, que la auditoría no vio.
- 2026-12-29 · AUD-113 · **Cerrada.** Probado en una copia y adoptado: un solo ejecutable, 61 UI tests en verde con la app nativa, más pequeña y más rápida. No hace falta el segundo ejecutable.
- 2026-12-29 · AUD-023 · **Cerrada.** `AppSession` se niega a abrir la app si no es Debug, comprobado con `-c Release`; los protegidos salen de `DevPrograms.BuiltIn`, y el atajo comprueba que el aviso diga dos procesos.
- 2026-12-29 · AUD-027 · **Cerrada.** Cinco minutos por prueba, que nombra la que se cuelga, y quince por grupo, que cierra todo lo que abrió. Comprobado con una prueba infinita y un proceso colgado.
- 2026-12-29 · AUD-028 · **Cerrada.** La carpeta que Windows tiene apuntada también vale aunque falte el ejecutable. `installer\test.ps1` repara una instalación a medias y sigue negándose con una ajena.
- 2026-12-29 · AUD-029 · **Cerrada.** Se vuelve a mirar el repositorio tras las pruebas y antes del commit, que solo lleva sus tres archivos. Comprobado en un repositorio aparte con un archivo editado, uno nuevo y `index.lock`: en los tres se para antes de la etiqueta.
- 2026-12-29 · AUD-110 · **Cerrada.** El instalador ya no busca ni descarga .NET. No comprobado en un equipo ARM64.

## Tier 2 · Medio

- [x] **AUD-019 · Un fallo momentáneo al leer un archivo de datos se toma por «no hay datos», y el siguiente guardado los borra**
  - **Área:** Arquitectura · **Severidad:** Medio · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel.Core/Storage/JsonFile.cs:28-31`
  - **Qué hacer:** reintentar la lectura unas pocas veces; si sigue fallando, que ese `JsonFile` se niegue a guardar durante la sesión (`SaveText` devuelve `false`) y la app lo diga. Con un archivo apartado a `.bad`, decir una vez que los ajustes se han restablecido.
  - **Criterio de aceptación:** prueba que abre el archivo con `FileShare.None`, llama a `Load`, lo suelta, llama a `Save` y comprueba que el contenido original sigue ahí.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
  - **Cierre:** 2026-12-28
- [x] **AUD-021 · «Archivos temporales» borra sin papelera lo que haya en la carpeta que diga `TEMP`, sin comprobar que sea temporal**
  - **Área:** Arquitectura · **Severidad:** Medio · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel.Core/Cleanup/CleanupCategory.cs:11`
  - **Qué hacer:** una función pura que decida si la carpeta vale: ruta completa, que no sea raíz de unidad, que no sea ni contenga el perfil, `LocalAppData` o las carpetas de documentos, escritorio, descargas e imágenes, ni esté dentro de estas. Si no vale, usar `LocalAppData\Temp` o no ofrecer la categoría.
  - **Criterio de aceptación:** pruebas de la función con perfil, `D:\`, `Documents` y ruta relativa que no ofrecen la categoría; con `D:\Temp` sí.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
  - **Cierre:** 2026-12-28
- [x] **AUD-006 · «Deshacer cambios» puede cambiar como administrador un servicio distinto del que enseña**
  - **Área:** Seguridad · **Severidad:** Medio · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel.Core/Services/ServiceManager.cs:85`
  - **Qué hacer:** al abrir el diálogo, tomar el nombre visible del propio Windows (`IServiceReader.ReadAll`) a partir de `Name`, enseñar también el nombre interno, descartar las entradas cuyo servicio no exista o cuyo arranque actual no sea `Current`, y confirmar con el nombre real antes de elevar.
  - **Criterio de aceptación:** prueba de ViewModel con un `services.json` cuyo `DisplayName` no corresponde a `Name`: la fila enseña el nombre real del servicio, o no aparece.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
  - **Cierre:** 2026-12-28
- [x] **AUD-018 · Temporales vuelve a marcar lo que se había desmarcado, y eso se borra sin papelera**
  - **Área:** UI/UX · **Severidad:** Medio · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel/Pages/Cleanup/TemporaryPage.xaml.cs:34`
  - **Qué hacer:** guardar la selección en `CleanupViewModel` y aplicar las sugeridas solo tras un análisis nuevo.
  - **Criterio de aceptación:** desmarcar, cambiar de pestaña o sección y volver conserva la selección.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
  - **Cierre:** 2026-12-28
- [x] **AUD-017 · El límite del Auto-Kill solo se puede cambiar después de encenderlo, cuando ya está cerrando**
  - **Área:** UI/UX · **Severidad:** Medio · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel/Pages/SettingsPage.xaml:219-231`
  - **Qué hacer:** dejar la caja habilitada con el interruptor apagado; opcionalmente, al encenderlo decir cuántos procesos superan ya el límite y pedir confirmación.
  - **Criterio de aceptación:** se puede fijar el límite con el Auto-Kill apagado, y encenderlo no cierra nada que el usuario no haya podido ver antes.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
  - **Cierre:** 2026-12-28
- [x] **AUD-023 · El aislamiento de los UI tests respecto al equipo real no se comprueba**
  - **Área:** QA · **Severidad:** Medio · **Esfuerzo:** Bajo
  - **Ubicación:** `tests/Timonel.UiTests/AppSession.cs:116-127`
  - **Qué hacer:** en el constructor de `AppSession`, lanzar si la configuración no es `Debug`. Para la lista, una unitaria que recorra los nombres protegidos por el UI test contra una colección pública `DevPrograms.BuiltIn` (usada por ambos), y en el test del atajo exigir «2 procesos» en el aviso.
  - **Criterio de aceptación:** `dotnet test tests\Timonel.UiTests -c Release` falla antes de abrir la app. Añadir un nombre de fábrica no deja sin proteger ninguno.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
  - **Cierre:** 2026-12-29
- [x] **AUD-027 · La verificación no tiene tiempo máximo y puede quedarse colgada sin ver nada**
  - **Área:** QA · **Severidad:** Medio · **Esfuerzo:** Bajo
  - **Ubicación:** `tools/run-hidden.ps1:53`
  - **Qué hacer:** `--blame-hang-timeout 5m` en los dos `dotnet test`, `Wait-Job -Timeout` con parada y error, y sustituir el bucle por `AppSession.Until`.
  - **Criterio de aceptación:** una prueba con `Thread.Sleep(Timeout.Infinite)` hace que `verify.ps1` falle nombrándola.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
  - **Cierre:** 2026-12-29
- [x] **AUD-028 · Una actualización interrumpida deja sin app, y el instalador puede negarse a repararla**
  - **Área:** DevOps · **Severidad:** Medio · **Esfuerzo:** Bajo
  - **Ubicación:** `installer/installer.iss:84-86`
  - **Qué hacer:** reconocer también como propia la carpeta de una instalación registrada, por ejemplo comparando `{app}` con `InstallLocation` de `HKLM\...\Uninstall\{2C9E7A64-58D1-4B7F-8E3A-91F4D0B6C573}_is1`, o la carpeta por defecto `{autopf}\Timonel`; la negativa queda para las rutas puestas con `/DIR=`.
  - **Criterio de aceptación:** `installer/test.ps1` borra `Timonel.exe` dejando el resto, vuelve a instalar y el instalador termina con código 0; el caso de la carpeta ajena sigue fallando.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
  - **Cierre:** 2026-12-29
- [x] **AUD-029 · Lo que se publica puede no corresponder al commit de la etiqueta**
  - **Área:** DevOps · **Severidad:** Medio · **Esfuerzo:** Bajo
  - **Ubicación:** `release.ps1:158`
  - **Qué hacer:** tras las pruebas y antes de tocar archivos, repetir `git status --porcelain` y comprobar que `HEAD` sigue siendo `$head`; antes del commit, exigir que `git status --porcelain` solo liste `Directory.Build.props` y los dos CHANGELOG, y añadir esos tres por su ruta comprobando `$LASTEXITCODE`.
  - **Criterio de aceptación:** modificar o crear un `.cs` durante las pruebas detiene el corte antes del commit; con `.git/index.lock` presente no se crea etiqueta.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
  - **Cierre:** 2026-12-29

## Tier 1 · Alto

- [x] **AUD-001 · Un programa sin permisos puede ejecutar su código dentro del Timonel elevado con variables de entorno de .NET**
  - **Área:** Seguridad · **Severidad:** Alto · **Esfuerzo:** Alto
  - **Ubicación:** `src/Timonel/Timonel.csproj:10`
  - **Qué hacer:** a) Inmediata y barata, en `Timonel.csproj`: `<AppHostDotNetSearch>Global</AppHostDotNetSearch>` (ignora `DOTNET_ROOT`; disponible desde el SDK de .NET 9) y `<StartupHookSupport>false</StartupHookSupport>`. Comprobar que `verify.ps1` y los UI tests siguen en verde. Las dos existen en el SDK 11.0.101.
  - **Criterio de aceptación:** con el ejecutable publicado, `DOTNET_ROOT*`, `DOTNET_STARTUP_HOOKS`, `CORECLR_PROFILER*` y `DOTNET_DiagnosticPorts`, puestas solo en el proceso, no cambian nada en los modos elevados. Se comprueba sin elevar.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
  - [x] **AUD-001.1** · Añadir `AppHostDotNetSearch=Global` y `StartupHookSupport=false` (en Release) a `Timonel.csproj`, y comprobarlo sobre la salida de `dotnet publish` (esfuerzo Bajo). Hecha el 2026-12-28
  - [x] **AUD-001.2** · Cerrar el perfilador y el puerto de diagnóstico: decidir la vía según AUD-113 y aplicarla (esfuerzo Alto). Hecha el 2026-12-29
  - **Cierre:** 2026-12-29

## Tier 4 · Propuestas

- [x] **AUD-113 · Para cerrar AUD-001 (b), probar antes AOT en la app entera que un segundo ejecutable**
  - **Área:** Arquitectura · **Tipo:** Propuesta · **Retorno:** Alto · **Esfuerzo:** Alto
  - **Ubicación:** `src/Timonel/Timonel.csproj`
  - **Qué hacer:** el ejecutable elevado aparte es viable: los modos elevados usan `LibraryImport`, registro, tuberías y ETW. Cuesta: pasar `[ComImport]` a `[GeneratedComInterface]`; generación de origen para el JSON de las tuberías; sacar de la app `CrashLog` y la búsqueda del winget elevado.
  - **Depende de:** AUD-001
  - **Origen:** auditoría 2026-12-28
  - **Cierre:** 2026-12-29

## Tier 3 · Bajo

- [x] **AUD-110 · En Windows ARM64 el instalador busca .NET en la carpeta de otra arquitectura**
  - **Área:** DevOps · **Severidad:** Bajo · **Esfuerzo:** Bajo
  - **Ubicación:** `installer/installer.iss:55`
  - **Qué hacer:** si `IsArm64`, mirar `{commonpf64}\dotnet\x64\shared\...`; o limitar a `x64os` si ARM64 no se quiere admitir.
  - **Criterio de aceptación:** en ARM64 con solo el runtime ARM64, el instalador descarga el x64 y la app abre; una segunda instalación no lo descarga.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
  - **Cierre:** 2026-12-29

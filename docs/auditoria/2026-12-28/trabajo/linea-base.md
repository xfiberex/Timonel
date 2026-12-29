# Línea base (paso 1.1) · datos recogidos
Encargo: línea base de la auditoría (paso 1.1): estado git, línea base del script, verify.ps1 -Full, paquetes, versiones y escaneo de secretos en el historial.
Modelo: Haiku 5.5 (claude-haiku-5-5)

## Estado de git

### ANTES (`git status --porcelain` y `git rev-parse HEAD`)
```
?? docs/
bf3300397e91e318dcd3b081ce8db9e38ea80467
```

### DESPUÉS (`git status --porcelain` y `git rev-parse HEAD`)
```
?? docs/
bf3300397e91e318dcd3b081ce8db9e38ea80467
```

Sin cambios en archivos versionados. `git diff --stat` vacío. HEAD igual antes y después.

## Inventario
Salida íntegra de `bash ".../auditoria/scripts/linea-base.sh"` (exit 0):

```
# Línea base · Timonel

- Fecha: 2026-12-28 16:53 (hora local)
- Directorio: /c/Users/User/Desktop/Cursos y Proyectos/15 - Proyectos Profesionales/Timonel

## Git
- Commit auditado: bf3300397e91e318dcd3b081ce8db9e38ea80467
- Rama: main
- Árbol de trabajo: 1 archivo(s) con cambios sin commit (la auditoría los incluye)
- Último commit: 2026-12-28 · docs: aplazar el uso de prueba y la medición de la 0.3.0
- Commits totales: 36
- Autores distintos (12 meses): 1
- Remoto origin: https://github.com/xfiberex/Timonel.git
- Últimos tags: v0.3.0 v0.2.0 v0.1.0 

## Stack detectado (por archivos presentes)
- .NET
- .NET con SDK fijado (global.json)
- XAML (WinUI, WPF o MAUI)
- Manifiesto de aplicación Windows (app.manifest)

## Documentos del proyecto
- README.md (108 líneas)
- CLAUDE.md (12 líneas)
- CONTEXT.md (167 líneas)
- ROADMAP.md (88 líneas)
- CHANGELOG.md (41 líneas)
- LICENSE (674 líneas)
- Auditorías previas en docs/auditoria/:
  - 2026-12-28

## Tamaño
- Archivos versionados: 247
- Por extensión (las 15 más frecuentes):
  - .cs: 187
  - .xaml: 25
  - .ps1: 8
  - .md: 7
  - .csproj: 5
  - .txt: 3
  - .props: 2
  - .yml: 1
  - .slnx: 1
  - .manifest: 1
  - .json: 1
  - .iss: 1
  - .ico: 1
  - .gitignore: 1
- Líneas en archivos de código, sin el código generado (usa esta cifra para el tamaño de presupuesto.md): 24343
- Archivos de código más grandes:
  - src/Timonel.Core/ViewModels/ConnectionsViewModel.cs (líneas: 509)
  - tests/Timonel.Tests/ConnectionsTests.cs (líneas: 446)
  - tests/Timonel.Tests/ProcessesViewModelTests.cs (líneas: 428)
  - src/Timonel/Pages/SettingsPage.xaml (líneas: 419)
  - src/Timonel/Pages/ProcessesPage.xaml.cs (líneas: 382)
  - tests/Timonel.Tests/BatchTests.cs (líneas: 370)
  - tests/Timonel.Tests/StartupTests.cs (líneas: 344)
  - src/Timonel/Pages/ProcessesPage.xaml (líneas: 330)
  - src/Timonel/Pages/ConnectionsPage.xaml (líneas: 330)
  - src/Timonel.Core/ViewModels/ProcessesViewModel.cs (líneas: 323)

## Hotspots (archivos más modificados en los últimos 12 meses)
- ROADMAP.md (cambios: 27)
- CONTEXT.md (cambios: 26)
- README.md (cambios: 24)
- src/Timonel/Shell/AppServices.cs (cambios: 17)
- src/Timonel/MainWindow.xaml.cs (cambios: 17)
- tests/Timonel.UiTests/AppSession.cs (cambios: 15)
- src/Timonel/Program.cs (cambios: 9)
- src/Timonel.Core/Navigation/Section.cs (cambios: 9)
- tools/measure.ps1 (cambios: 8)
- src/Timonel/Pages/SettingsPage.xaml (cambios: 8)
- src/Timonel.Core/Storage/AppSettings.cs (cambios: 8)
- CHANGELOG.md (cambios: 8)
- CHANGELOG.en.md (cambios: 8)
- src/Timonel/Pages/ProcessesPage.xaml.cs (cambios: 7)
- src/Timonel.Core/ViewModels/SettingsViewModel.cs (cambios: 7)

## Monorepo
- Paquetes o proyectos fuera de la raíz: 5
  - src/Timonel
  - src/Timonel.Core
  - src/Timonel.Native
  - tests/Timonel.Tests
  - tests/Timonel.UiTests

## Pruebas
- Proyectos de prueba .NET:
  - tests/Timonel.Tests/Timonel.Tests.csproj
  - tests/Timonel.UiTests/Timonel.UiTests.csproj
- Archivos que parecen de prueba: 39

## Herramientas disponibles en esta máquina
- git: git version 2.56.1.windows.2
- node: v24.22.3
- npm: 11.12.0
- pnpm: 11.20.0
- dotnet: 11.0.101
- python: no se encontró Python (alias de Microsoft Store; salida del script tal cual)
- java: java version "1.8.0_513"
- docker: Docker version 29.10.2, build 57d3ebd
- gh: gh version 2.108.0 (2026-12-16)
```

## Verificación
Comando: `powershell -NoProfile -ExecutionPolicy Bypass -File ./verify.ps1 -Full`, en segundo plano, salida a archivo temporal fuera del proyecto. Exit code: 0. Tiempo total: 253 s (4 min 13 s, medido con `date`). Mensaje final: `[OK] Verificación completada.`

| paso | resultado | duración |
|---|---|---|
| Compilación (advertencias = error) | Correcta. `0 Advertencia(s)`, `0 Errores` | 00:00:21.92 (tiempo de dotnet build) |
| Estilo (`dotnet format style --verify-no-changes`) | Sin `[X]`, exit 0. Solo aparece el aviso `Se encontraron advertencias al cargar el área de trabajo. Establezca la opción de nivel de detalle en "diagnóstico" para registrar las advertencias.` No hay recuento de pasos | no reportada por separado |
| Analizadores (`dotnet format analyzers --verify-no-changes`) | Sin `[X]`, exit 0. Mismo aviso de carga del área de trabajo que Estilo | no reportada por separado |
| Pruebas unitarias (`tests/Timonel.Tests`) | Correctas! Con error: 0, Superado: 512, Omitido: 0, Total: 512 | 5 s (duración que informa el runner) |
| Dependencias vulnerables (`dotnet list ... package --vulnerable --include-transitive`) | Sin salida de paquetes vulnerables ni `[X]`, exit 0 | no reportada |
| UI tests (`-Full`, 4 lotes en paralelo en escritorio oculto) | Los cuatro lotes: 0 con error. Ver tabla de pruebas | 253 s total del script (ver abajo) |

### Pruebas (tabla)

| proyecto / grupo | pasan | fallan | se omiten | total | duración |
|---|---|---|---|---|---|
| Timonel.Tests.dll (net11.0) | 512 | 0 | 0 | 512 | 5 s |
| Timonel.UiTests.dll, lote 1 | 8 | 0 | 0 | 8 | 1 m 31 s |
| Timonel.UiTests.dll, lote 2 | 15 | 0 | 0 | 15 | 2 m 34 s |
| Timonel.UiTests.dll, lote 3 | 7 | 0 | 0 | 7 | 2 m 28 s |
| Timonel.UiTests.dll, lote 4 | 27 | 0 | 0 | 27 | 3 m 13 s |
| UI tests, total | 57 | 0 | 0 | 57 | — |

Notas sobre la tabla:
- La salida del runner no indica el nombre de cada lote, así que no se asocian las líneas a los filtros (`DevelopmentTests|ServicesTests`, `ProcessesTests|StartupTests`, `ProgramsTests`, y el resto). Se numeran por orden de aparición.
- Los lotes UI corren a la vez; la suma de sus duraciones no equivale al total del script.
- Sin pruebas fallidas, por lo que no hay nombres de prueba ni mensajes de error que copiar.

## Paquetes
Comando: `dotnet list Timonel.slnx package --outdated` (exit 0)
```
Se han usado los orígenes siguientes:
   https://api.nuget.org/v3/index.json
   C:\Program Files (x86)\Microsoft SDKs\NuGetPackages\

El proyecto "Timonel.Core" especificado no tiene ninguna actualización en los orígenes actuales dados.
El proyecto "Timonel.Native" especificado no tiene ninguna actualización en los orígenes actuales dados.
El proyecto "Timonel" especificado no tiene ninguna actualización en los orígenes actuales dados.
El proyecto "Timonel.Tests" tiene las actualizaciones siguientes para sus paquetes
   [net11.0-windows10.0.22621.0]: 
   Paquete de nivel superior      Solicitado   Resuelto   Más reciente
   > Microsoft.NET.Test.Sdk       18.12.0      18.12.0    18.13.0     

El proyecto "Timonel.UiTests" tiene las actualizaciones siguientes para sus paquetes
   [net11.0-windows10.0.22621.0]: 
   Paquete de nivel superior      Solicitado   Resuelto   Más reciente
   > Microsoft.NET.Test.Sdk       18.12.0      18.12.0    18.13.0     
```

Comando: `dotnet list Timonel.slnx package --deprecated` (exit 0)
```
El proyecto "Timonel.Core" especificado no tiene paquetes en desuso en los orígenes actuales.
El proyecto "Timonel.Native" especificado no tiene paquetes en desuso en los orígenes actuales.
El proyecto "Timonel" especificado no tiene paquetes en desuso en los orígenes actuales.
El proyecto "Timonel.Tests" tiene los siguientes paquetes en desuso
   [net11.0-windows10.0.22621.0]: 
   Paquete de nivel superior      Solicitado   Resuelto   Motivos   Alternativa      
   > xunit                        2.9.3        2.9.3      Legacy    xunit.v3 >= 0.0.0

El proyecto "Timonel.UiTests" tiene los siguientes paquetes en desuso
   [net11.0-windows10.0.22621.0]: 
   Paquete de nivel superior      Solicitado   Resuelto   Motivos   Alternativa      
   > xunit                        2.9.3        2.9.3      Legacy    xunit.v3 >= 0.0.0
```

## Versiones
- `dotnet --version`: `11.0.101`
- `dotnet --list-sdks`: `11.0.101 [C:\Program Files\dotnet\sdk]`
- `git --version`: `git version 2.56.1.windows.2`

## Secretos en el historial
Comando: `git log -p --all` con los 8 patrones de la tarea, búsqueda sin distinguir mayúsculas, en local. Se recorrió el historial completo (42 683 líneas de parche). Se usó awk equivalente (mismo patrón, `tolower`); control de la tubería con el término `password`: 5 coincidencias en `git log -p --all` con grep, y 5 con awk, para confirmar que el recorrido funciona.

| patrón | coincidencias | archivo / commit |
|---|---|---|
| `sk_live` | 0 | — |
| `AKIA[0-9A-Z]{16}` | 0 | — |
| `ghp_[A-Za-z0-9]{20,}` | 0 | — |
| `github_pat_` | 0 | — |
| `BEGIN [A-Z ]*PRIVATE KEY` | 0 | — |
| `xox[baprs]-` | 0 | — |
| `AIza[0-9A-Za-z_-]{30,}` | 0 | — |
| `(password\|passwd\|pwd\|secret\|token\|api[_-]?key)\s*[:=]\s*['"][^'"]{6,}` | 0 | — |

Sin coincidencias. No hay secretos que enmascarar. No se copió ningún contenido del historial.

## Comandos ejecutados
1. `git status --porcelain` y `git rev-parse HEAD` (antes). Guardado en `/tmp/sb_antes.txt` (archivo temporal fuera del proyecto, no versionado).
2. `mkdir -p docs/auditoria/2026-12-28/trabajo` (crea el directorio de salida).
3. `bash "C:/Users/User/.claude/plugins/cache/xfiberex-skills/revision/2.12.0/skills/auditoria/scripts/linea-base.sh"` (exit 0).
4. Lectura de `./verify.ps1` y `./tools/run-hidden.ps1` antes de ejecutar (solo lectura). Se comprobó que `verify.ps1` no escribe en el código (`--verify-no-changes`, `--no-build`, sin `--fix`). Se buscaron variables de entorno con `grep` en `*.cs` (solo lectura); no se definió ninguna.
5. `powershell -NoProfile -ExecutionPolicy Bypass -File ./verify.ps1 -Full`, en segundo plano, con salida a `mktemp` (`/tmp/tmp.Wrh7woQPwf`). Exit 0. 253 s.
6. `dotnet list Timonel.slnx package --outdated` y `--deprecated`.
7. `dotnet --version`, `dotnet --list-sdks`, `git --version`.
8. `git log -p --all` con grep/awk para los 8 patrones, más un control con `password`.
9. `git status --porcelain`, `git rev-parse HEAD` y `git diff --stat` (después). Sin cambios en archivos versionados.

No se ejecutaron `release.ps1`, `installer/*.ps1`, `tools/measure.ps1`, `git push` ni instalaciones. No se cerró ningún proceso.

## No se pudo completar
- Desglose por paso de `Estilo`, `Analizadores` y `Dependencias vulnerables` (duración y recuento de pruebas): el script no los imprime. Solo se sabe que terminaron sin `[X]`.
- Asociación de cada lote UI con su filtro: la salida del runner no lo indica.
- Número de línea del archivo en las coincidencias de secretos: no se pedía, y el escaneo es sobre el parche, no sobre el archivo. No hubo coincidencias, así que no aplica.
- Archivos temporales en `/tmp` (`/tmp/sb_antes.txt`, `/tmp/tmp.Wrh7woQPwf`) quedan fuera del proyecto y del archivo de salida; no se borraron.

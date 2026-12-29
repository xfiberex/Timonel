# Área 12 · DevOps y configuración · hallazgos provisionales

## Resumen y cobertura

Commit auditado: `bf33003`. Revisión estática, profundidad exhaustiva. Herramientas: solo consultas de lectura (`git log`, `git ls-files --eol`, comprobación de BOM). No se ejecutó ningún script del proyecto ni `gh`. La guardia de la auditoría rechazó un comando que incluía `git tag` en modo listado; las etiquetas se leyeron con `git log --decorate` (v0.1.0, v0.2.0, v0.3.0).

| Severidad | Número | IDs |
|---|---|---|
| Crítico | 0 | |
| Alto | 0 | |
| Medio | 2 | P-12-01, P-12-02 |
| Bajo | 5 | P-12-03 a P-12-07 |
| Propuestas | 4 | P-12-08 a P-12-11 |

`release.ps1` es sólido en lo principal: valida antes de probar, obliga a `verify.ps1 -Full` y al ensayo del instalador, restaura los archivos si falla antes del commit y comprueba lo publicado. Los dos hallazgos Medios están en los bordes: un instalador que borra antes de copiar y luego puede negarse a reparar, y un corte que no vuelve a comprobar lo que etiqueta.

## Tabla de `release.ps1` (sección 3 del anexo y recuadro de PowerShell 5.1)

| Requisito | Cumple | archivo:línea |
|---|---|---|
| Validar todo antes de la primera prueba, también con `-DryRun` | Parcial: versión, `gh`, rama, árbol, `fetch`, atraso, etiqueta, versión mayor y notas sí; Inno Setup y Timonel abierto no | `release.ps1:146-175`; P-12-04 |
| Abortar sin sección en el CHANGELOG | Sí (la de la versión o «Sin publicar», en los dos idiomas) | `release.ps1:170-176` |
| Abortar con variables que toquen datos o hardware reales | No aplica: las unitarias no leen ninguna `TIMONEL_*` (búsqueda en `tests/Timonel.Tests`) y los UI tests fijan las suyas en Debug. El aislamiento en Release es P-08-01 | `release.ps1:198` |
| Árbol sucio | Sí al empezar, sin `-AllowDirty`; no se vuelve a comprobar | `release.ps1:158`; P-12-02 |
| Distinguir omitidas de correctas (`.trx`) | No (solo códigos de salida) | `verify.ps1:26,43`; ya es P-08-06 |
| `.sha256` corresponde al instalador antes de publicar | Parcial: antes solo se mira que exista; la correspondencia, después de publicar. Se genera del mismo archivo en la misma ejecución, así que no se abre hallazgo | `release.ps1:233`, `release.ps1:124-126`, `installer/build.ps1:22-23` |
| Retomar sin rehacer (`-ResumeRelease`) | No | P-12-03 |
| Cada error propone un camino que la validación acepte | Parcial | `release.ps1:252,256,263`; P-12-03 |
| `-DryRun` sin cambios | Sí en el repositorio y en GitHub. Sí hace `git fetch`, compila, instala la variante de prueba y toca un momento la clave `Run` (la restaura) | `release.ps1:160,206-214`; `installer/test.ps1:75,87` |
| `-UiTests` o aviso de publicar sin ejercer la app | Sí: siempre `-Full`, o el mismo commit ya probado | `release.ps1:192-204` |
| `.sha256` como asset obligatorio | Sí, y la app lo exige | `release.ps1:261`; `src/Timonel.Core/Updating/AppRelease.cs:42` |
| Firma Authenticode | No aplica (decidido: no firmar) | |
| Contraseñas como `SecureString` | No aplica | |
| Codificación al reescribir archivos | Sí: `ReadAllText`/`WriteAllText` en UTF-8 sin BOM, igual que los originales | `release.ps1:73-74` |
| `stderr` de `git` y `gh` en 5.1 | Sí: `Continue` y decisión por `$LASTEXITCODE` (salvo `git add`, ver P-12-02) | `release.ps1:54` |
| `Stop` y `Set-StrictMode` | No: `Continue` a propósito y sin `StrictMode` | `release.ps1:54`; P-12-04 |
| Lo publicado corresponde al commit de la etiqueta | Parcial | P-12-02 |
| Reglas de `CONTEXT.md`: BOM en los `.ps1` (8 de 8), versión solo en `Directory.Build.props`, notas cortadas por los mismos títulos, instalador que se niega con carpeta ajena | Sí (la última, con el efecto de P-12-01) | `release.ps1:182-186,221`; `AppRelease.cs:25`; `installer.iss:179` |

Qué queda a medias si falla cada paso:

| Falla en | Queda | ¿Se puede retomar? |
|---|---|---|
| Pruebas o ensayo | Nada | Sí |
| Versión, instalador o commit | Archivos restaurados (`release.ps1:247`) | Sí |
| Etiqueta | Commit local sin subir | Sí, repitiendo el comando tras un `-DryRun` |
| Push | Commit y etiqueta locales | Solo a mano (P-12-03) |
| `gh release create` | Etiqueta subida, sin release | A mano, con el comando que imprime |
| Comprobación final | Release publicado | `-VerifyOnly` |

## Hallazgos

### P-12-01 · Una actualización interrumpida deja sin app, y el instalador puede negarse a repararla
**Área:** DevOps y configuración · **Severidad:** Medio · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `installer/installer.iss:84-86` y `installer/installer.iss:179-180`
**Estado:** nuevo (anotado sin verificar en el área 7)
**Problema:** se vacía la carpeta antes de copiar, y lo único que identifica la carpeta como propia es que exista `Timonel.exe`:

```
[InstallDelete]
Type: filesandordirs; Name: "{app}\*"
...
if DirExists(Folder) and HasEntries(Folder) and not FileExists(AddBackslash(Folder) + '{#Exe}') then
  Result := FmtMessage(CustomMessage('ForeignFolder'), [Folder])
```

Lo que borra `[InstallDelete]` no vuelve con la marcha atrás de Inno Setup.
**Impacto:** si la copia falla o se corta (apagado, corte de luz, disco lleno, archivo retenido por un antivirus u otro proceso y el usuario cancela), la versión anterior ya no está. Si además quedan archivos sin `Timonel.exe` (por ejemplo, tras un apagado a mitad de copia, sin marcha atrás), al volver a ejecutar el instalador responde que la carpeta «no es de Timonel» y no sigue. El desinstalador anterior también se borró con `{app}\*`, así que la persona tiene que eliminar a mano una carpeta de Program Files. Los ajustes no se pierden. La probabilidad es baja; la salida, mala para un usuario corriente.
**Evidencia:** lectura del script. La guarda no tiene ninguna otra condición (ni registro de desinstalación ni marca). El área 2 ya anotó que es «solo por nombre de archivo» (E-58). No se ha provocado el corte.
**Solución propuesta:** reconocer también como propia la carpeta de una instalación registrada, por ejemplo comparando `{app}` con `InstallLocation` de `HKLM\...\Uninstall\{2C9E7A64-58D1-4B7F-8E3A-91F4D0B6C573}_is1`, o la carpeta por defecto `{autopf}\Timonel`; la negativa queda para las rutas puestas con `/DIR=`. Opcional y de más trabajo: copiar primero y borrar después solo lo que sobra.
**Criterio de aceptación:** `installer/test.ps1` borra `Timonel.exe` dejando el resto, vuelve a instalar y el instalador termina con código 0; el caso de la carpeta ajena sigue fallando.

### P-12-02 · Lo que se publica puede no corresponder al commit de la etiqueta
**Área:** DevOps y configuración · **Severidad:** Medio · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `release.ps1:158`, `release.ps1:232`, `release.ps1:237-243`
**Estado:** nuevo
**Problema:** dos huecos con la misma causa (no se comprueba qué entra en el commit etiquetado):
1. El árbol limpio se mira en la línea 158. Después pasan varios minutos (`verify.ps1 -Full` tarda unos 4, línea base) y el instalador se compila desde el árbol de trabajo. `git add -u` mete en `release: vX.Y.Z` cualquier cambio rastreado hecho entretanto, y un `.cs` nuevo sin rastrear se compila (el SDK lo recoge) pero no se commitea.
2. El resultado de `git add` no se mira:

```powershell
& git add -u 2>&1 | Out-Null
& git diff --cached --quiet
if ($LASTEXITCODE -ne 0) { & git commit ... }
$isCommitted = $true
```

Si `git add` falla (un `index.lock` tomado por un editor o por otra herramienta), no hay nada preparado, se da por commiteado y la etiqueta, el push y el release salen sobre el commit anterior, sin la versión nueva.
**Impacto:** con un solo desarrollador que sigue editando, o con un agente trabajando en el repositorio mientras corre el corte, se publicaría código sin probar o un binario que no sale de la etiqueta (la GPL ofrece ese código como su fuente). El caso 2 es raro.
**Evidencia:** lectura; no hay ningún `git status` ni comprobación de `HEAD` entre la línea 192 y la 251, ni de `$LASTEXITCODE` tras la 237.
**Solución propuesta:** tras las pruebas y antes de tocar archivos, repetir `git status --porcelain` y comprobar que `HEAD` sigue siendo `$head`; antes del commit, exigir que `git status --porcelain` solo liste `Directory.Build.props` y los dos CHANGELOG, y añadir esos tres por su ruta comprobando `$LASTEXITCODE`. Más robusto: compilar el instalador desde un `git worktree` del commit.
**Criterio de aceptación:** modificar o crear un `.cs` durante las pruebas detiene el corte antes del commit; con `.git/index.lock` presente no se crea etiqueta.

### P-12-03 · Si falla el push, el corte no se puede retomar con el script y el aviso no dice cómo terminarlo
**Área:** DevOps y configuración · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `release.ps1:256` (con `release.ps1:163` y `release.ps1:259-261`)
**Estado:** nuevo
**Problema:** `Die "... git push --atomic origin main $tag, y después el release a mano."`. Repetir el script aborta en la línea 163 («La etiqueta ya existe»), y las notas todavía no se han escrito a disco (línea 260), así que el release «a mano» obliga a recomponerlas con los dos títulos que la app espera. No hay `-ResumeRelease`.
**Impacto:** un fallo de red o de credenciales justo en el push deja el corte a medias. Se arregla (borrando la etiqueta local y repitiendo, o a mano), pero con riesgo de publicar notas mal cortadas.
**Evidencia:** lectura del orden de las líneas 163, 251-261.
**Solución propuesta:** escribir `$notesFile` antes del push e imprimir el comando completo como en la línea 263; o un `-ResumeRelease` que acepte la etiqueta existente si apunta a `HEAD` y solo haga push y release.
**Criterio de aceptación:** con el remoto inaccesible en el push, el mensaje ofrece un camino que termina el release sin editar nada a mano.

### P-12-04 · Requisitos del instalador comprobados tarde y script sin modo estricto
**Área:** DevOps y configuración · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `release.ps1:145-175`; `installer/common.ps1:34`; `installer/test.ps1:15`; `release.ps1:54`
**Estado:** nuevo
**Problema:** la falta de Inno Setup y un Timonel abierto (también en la bandeja, que es su uso normal) se descubren en el ensayo del instalador, después de `verify.ps1 -Full`. No hay `Set-StrictMode`, así que una variable mal escrita en este script vale `$null` en silencio.
**Impacto:** varios minutos perdidos por corte fallido. No deja nada a medias.
**Evidencia:** la sección «Comprobaciones» no busca `ISCC.exe` ni el proceso `Timonel`.
**Solución propuesta:** mover la búsqueda de `ISCC.exe` a una función de `common.ps1` y llamarla junto con `Get-Process Timonel` en el paso 1; añadir `Set-StrictMode -Version Latest` y probar con `-DryRun`.
**Criterio de aceptación:** con Timonel abierto, `-DryRun` aborta en segundos.

### P-12-05 · `crash.log` no dice la versión y no recoge los fallos de hilos secundarios
**Área:** DevOps y configuración · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `src/Timonel/Shell/CrashLog.cs:30`; `src/Timonel/App.xaml.cs:38`; `src/Timonel/Program.cs:39`; `installer/common.ps1:14` (`-p:DebugType=none`)
**Estado:** nuevo (relacionado con P-07-13, que cubre `UnobservedTaskException`)
**Problema:** cada entrada lleva fecha, origen y excepción, pero no la versión de Timonel ni la de Windows. El archivo es acumulativo y la app se actualiza sola, así que mezcla versiones. Solo se enganchan el manejador de XAML y el `try` de `Main`; no hay `AppDomain.CurrentDomain.UnhandledException`, que cubriría una excepción en un hilo propio o del grupo de hilos. Además se publica sin símbolos, así que la pila sale sin números de línea.
**Impacto:** `crash.log` es lo único que un usuario puede mandar (no hay telemetría). Puede faltar el fallo, o no saberse de qué versión es. La versión sí se ve en Ajustes.
**Evidencia:** búsqueda de `UnhandledException` en `src/` (solo `App.xaml.cs:38` y el código generado).
**Solución propuesta:** añadir versión y `Environment.OSVersion` a la línea de cabecera; enganchar `AppDomain.CurrentDomain.UnhandledException` en `Program.Main`; valorar `DebugType=embedded` en la publicación (pone números de línea; las rutas de compilación se neutralizan con `ContinuousIntegrationBuild=true`).
**Criterio de aceptación:** una excepción lanzada en un `new Thread` de una compilación de prueba deja una entrada en `crash.log` con la versión.

### P-12-06 · En Windows ARM64 el instalador busca .NET en la carpeta de otra arquitectura
**Área:** DevOps y configuración · **Severidad:** Bajo · **Confianza:** Media · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `installer/installer.iss:55` y `installer/installer.iss:142`
**Estado:** nuevo
**Problema:** `ArchitecturesAllowed=x64compatible` admite Windows 11 ARM64, donde el runtime x64 se instala en `Program Files\dotnet\x64\` y `Program Files\dotnet\` contiene el ARM64. `HasDotNet` mira `{commonpf64}\dotnet\shared\Microsoft.NETCore.App\11.*`.
**Impacto:** con el .NET 11 ARM64 instalado, el instalador da por bueno el requisito y la app x64 no arranca (Windows ofrece descargar el runtime, así que se puede resolver). Sin él, descarga el x64 en cada actualización porque nunca lo encuentra.
**Evidencia:** lectura y disposición documentada de .NET en ARM64. No se ha probado en un equipo ARM64; eso lo confirmaría.
**Solución propuesta:** si `IsArm64`, mirar `{commonpf64}\dotnet\x64\shared\...`; o limitar a `x64os` si ARM64 no se quiere admitir.
**Criterio de aceptación:** en ARM64 con solo el runtime ARM64, el instalador descarga el x64 y la app abre; una segunda instalación no lo descarga.

### P-12-07 · El formato de `.editorconfig` (finales de línea, sangrado) no lo comprueba nadie
**Área:** DevOps y configuración · **Severidad:** Bajo · **Confianza:** Alta · **Verificación:** estática · **Esfuerzo:** Bajo
**Ubicación:** `.editorconfig:1,7`; `verify.ps1:24-25`; `.gitattributes:1`
**Estado:** nuevo
**Problema:** la cabecera dice que `verify.ps1` hace cumplir las convenciones con `dotnet format`, pero solo ejecuta `format style` y `format analyzers`, no `format whitespace`. Con `end_of_line = crlf`, 18 archivos `.cs` están con LF en el árbol (`git ls-files --eol`, `w/lf`). `.gitattributes` solo dice `* text=auto`, así que los finales de línea dependen del `core.autocrlf` de cada equipo.
**Impacto:** diferencias de formato entre los dos equipos sin que nada avise. Sin efecto en el binario.
**Evidencia:** `git ls-files --eol`: 228 `w/crlf`, 18 `w/lf`.
**Solución propuesta:** `* text=auto eol=crlf` en `.gitattributes`, renormalizar y añadir `dotnet format whitespace --verify-no-changes` a `verify.ps1`.
**Criterio de aceptación:** un `.cs` con LF o sangrado con tabuladores hace fallar `verify.ps1`.

## Propuestas

### P-12-08 · Un flujo mínimo de GitHub Actions como segunda red
**Área:** DevOps y configuración · **Tipo:** Propuesta · **Retorno:** Bajo · **Esfuerzo:** Bajo
**Ubicación:** `.github/` (solo `FUNDING.yml`)
**Problema:** la falta de CI no es un defecto aquí: `release.ps1` obliga a `verify.ps1 -Full` (o a un `-DryRun` del mismo commit), así que nada sin verificar llega a los usuarios por ese camino. Lo que se escapa es un `push` a `main` sin verificar, que se descubriría en el otro equipo o en el siguiente corte, y algo que solo funcione por el estado de un equipo (SDK, paquetes en caché).
**Solución propuesta:** `push` a `main`, `runs-on: windows-latest`, `permissions: contents: read`, dos acciones (`actions/checkout` y `actions/setup-dotnet` con `global-json-file: global.json`) fijadas por SHA completo, y `.\verify.ps1` sin `-Full`. Los SHA hay que tomarlos de las etiquetas vigentes al escribirlo; no se ponen aquí porque no se consultó la red. Antes, comprobar que las unitarias de `Native` pasan en un corredor sin GPU ni los permisos de este equipo.

### P-12-09 · Publicar como borrador, comprobar y luego hacer pública; retirar sin borrar
**Área:** DevOps y configuración · **Tipo:** Propuesta · **Retorno:** Medio · **Esfuerzo:** Bajo
**Ubicación:** `release.ps1:19-20`, `release.ps1:137`, `release.ps1:261-268`
**Problema:** la versión es la última, y las copias la ven, antes de que se compruebe lo subido. Ante una versión mala, la instrucción es publicar X.Y.Z+1 y borrar la mala; mientras se prepara la corrección (con las pruebas completas) la mala sigue ofreciéndose.
**Impacto:** `gh release create --draft`, comprobar los archivos y `gh release edit --draft=false` evita exponer un release mal subido. Para una mala ya publicada, el primer paso puede ser `gh release edit vX.Y.Z --prerelease`: `releases/latest` deja de ofrecerla al momento y se conservan archivos y notas. Quien ya actualizó solo se arregla con una versión mayor (regla vigente). Conviene dejar escrito también que, si la versión mala no llega a arrancar, no puede actualizarse sola y hay que descargar la corregida a mano.

### P-12-10 · Un camino visible para avisar de un problema
**Área:** DevOps y configuración · **Tipo:** Propuesta · **Retorno:** Medio · **Esfuerzo:** Bajo
**Ubicación:** `src/Timonel/Pages/SettingsPage.xaml:376-388`; `README.md`
**Problema:** Ajustes enlaza el código y las novedades, pero no «Informar de un problema»; el README no dice qué adjuntar ni hay plantilla de incidencia ni `SECURITY.md`. El instalador sí registra `/issues` (`installer.iss:43`).
**Impacto:** un enlace a `/issues/new`, un botón que abra la carpeta de datos (para adjuntar `crash.log`, avisando de que puede contener rutas con el nombre de usuario) y una vía privada para fallos de seguridad.

### P-12-11 · Dejar igual la cadena de herramientas en los dos equipos
**Área:** DevOps y configuración · **Tipo:** Propuesta · **Retorno:** Bajo · **Esfuerzo:** Bajo
**Ubicación:** `global.json:3-4`; `installer/common.ps1:32-36`; `Directory.Build.props`
**Problema:** `latestFeature` permite que cada equipo compile con una banda del SDK distinta (con `-warnaserror`, una puede fallar y otra no), e Inno Setup se toma de donde esté sin mirar su versión. No hay `ContinuousIntegrationBuild`.
**Impacto:** pasar a `latestPatch` sobre la banda que se use (o aceptar la diferencia a sabiendas), comprobar una versión mínima de `ISCC.exe` y activar `ContinuousIntegrationBuild` solo en la publicación. El archivo de bloqueo ya es P-02-09, y la versión fija de .NET en el instalador, P-02-12.

## Hipótesis por verificar

- **H-12-1.** Con solo una vista previa de .NET 11 instalada (`11.0.0-rc.*`), `HasDotNet` (`installer.iss:142`) respondería que sí y el anfitrión de una app final no la usaría. Se comprueba en una máquina desechable.
- **H-12-2.** Si Timonel no se cierra durante una actualización (instalación de winget en marcha, u otra sesión de Windows con Timonel abierto), `[InstallDelete]` borraría todo menos lo retenido y aparecería el error de copia: el estado de P-12-01. Hay que ver qué hace la versión de Inno Setup usada con `/SILENT` y `CloseApplications=yes`.
- **H-12-3.** Al desinstalar desde una cuenta sin administrador que eleva con otra, `HKCU` y `{localappdata}` (`installer.iss:200-210`) serían los del administrador: quedarían la entrada de arranque y los datos del usuario real.
- **H-12-4.** La app publicada no necesitaría el redistribuible de Visual C++ (creo que Windows App SDK autocontenido enlaza el CRT de forma híbrida, pero no lo he comprobado). Se ve en un Windows limpio.
- **H-12-5.** El comando que imprime `release.ps1:263` funciona si `gh release create` no deja un release a medias con la etiqueta al fallar una subida; depende de la versión de `gh`.

## Pendiente de verificar en ejecución

1. Instalar en un Windows 10 19041 y en un 11 limpios, sin .NET 11: descarga, SHA-256, arranque. `installer/test.ps1` nunca pasa por esa rama porque en este equipo `HasDotNet` es verdadero.
2. Actualizar desde la 0.3.0 publicada, no desde dos compilaciones del mismo código como hace el ensayo.
3. P-12-01: cortar una actualización (matar el instalador a mitad) y volver a ejecutarlo, en una máquina desechable.
4. P-12-06: en ARM64.

## Para otras áreas

- Ninguna nueva. La comprobación de omitidas y «cero pruebas» (P-08-06) y la falta de tiempo máximo (P-08-05) afectan directamente al corte y conviene priorizarlas con P-12-02.

## Puntos fuertes

- `release.ps1` comprueba versión, rama, árbol, atraso, etiqueta, versión creciente y notas antes de probar (`146-175`), y restaura los tres archivos si algo falla antes del commit (`247`).
- Push atómico de rama y etiqueta (`255`).
- `-SkipTests` solo vale sobre el mismo commit que pasó las pruebas (`192-194`).
- Comprueba lo publicado como lo ve la app, sin sesión, y que el instalador descargado es el compilado (`105-131`).
- El runtime se descarga con versión y SHA-256 fijos, y antes de borrar nada (`installer.iss:154,173-182`).
- El instalador tiene un ensayo automático con actualización, bandeja, desinstalación y carpeta ajena, con identidad propia y espera acotada.
- `MinVersion` del instalador coincide con `WindowsMinVersion`; versiones de paquetes centralizadas; `global.json` sin vistas previas.
- Los ocho `.ps1` llevan BOM; las variables de prueba que cambian winget, registro o GitHub solo existen en Debug.

## Para escalar

Nada.

## Qué se revisó y qué no

- Leídos enteros: `release.ps1`, `verify.ps1`, `installer/build.ps1`, `common.ps1`, `test.ps1`, `installer.iss`, `tools/run-hidden.ps1`, los cinco `.csproj`, `app.manifest`, los `.props`, `global.json`, `Timonel.slnx`, `.editorconfig`, `.gitattributes`, `.gitignore`, `.github/FUNDING.yml`, `CONTEXT.md`, línea base; como apoyo `AppRelease.cs`, `AppUpdater.cs`, `CrashLog.cs`, `GitHubReleases.cs`, `Program.cs`, `CHANGELOG.md`, `README.md`.
- Por muestra: `tools/measure.ps1` (primeras 80 líneas) y `tools/new-icon.ps1` (primeras 30), que no intervienen en el corte; los informes de las áreas 2, 7 y 8, por búsqueda y fragmentos.
- No abierto: `bin/` y `obj/` (salvo el `runtimeconfig.json` de Release), `installer/Output/`, los textos de licencia del instalador, la configuración del repositorio en GitHub.

## Modelo real con el que trabajaste

Claude Sonnet 5.6 (`claude-sonnet-5-6`) · esfuerzo del encargo: medium.

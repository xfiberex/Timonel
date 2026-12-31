**Estado:** cerrada
**Commits:** commit local · uno por tanda
**Rama de trabajo:** main
**Entregables:** ROADMAP.md, HISTORY.md, CHANGELOG.md, CONTEXT.md

# Progreso · Auditoría de Timonel · 2026-12-28

En este proyecto se trabaja en `main`, sin otras ramas, y los push los hace el usuario.

## Alcance acordado (vinculante)

- **Alcance:** `repo` · commit `bf3300397e91e318dcd3b081ce8db9e38ea80467`, rama `main`, árbol limpio.
- **Áreas incluidas:** 1, 2, 3, 5, 6, 7, 8, 9, 10, 11 y 12.
- **Áreas excluidas:** 13 Legal (opcional; no recoge datos y la licencia ya está decidida), 4 SEO (sin web) y 14 IA (sin modelos de lenguaje).
- **Zonas excluidas:** `bin/`, `obj/`, `installer/Output/` y el texto de la GPL (`LICENSE`).
- **Profundidad:** exhaustiva.
- **Contexto:** app pública y gratuita para cualquier usuario de Windows 10 (19041) u 11. Informe en español.
- **Se respetan** las decisiones de `CONTEXT.md` y lo que `ROADMAP.md` deja fuera de alcance (entre otras, no firmar el instalador).

### Verificación en ejecución (equipo de sobremesa, Ryzen 7 5800XT, 32 GB)

- Permitido: `verify.ps1 -Full`; capturas y árbol de UI Automation con la compilación Debug y datos de prueba; cambiar un momento el tema de Windows y restaurarlo; `tools\measure.ps1`, que abre la versión Release con los ajustes reales y consulta winget.
- Fuera: aceptar permisos de administrador, cerrar programas del usuario, limpiar, instalar, cambiar servicios, `installer\test.ps1` y publicar. Lo elevado queda en revisión estática.
- En ejecución: 3, 5, 6 y 8. Solo estática: 1, 2, 7, 9, 10, 11 y 12.

### Herramientas

- `dotnet list package --vulnerable`: acordado (envía nombres y versiones a NuGet).
- `gitleaks` y otras: no se instalan. Secretos en el historial, con `git log` y patrones.

### Skills de apoyo (solo como listas de comprobación)

`dotnet-advanced:dotnet-pinvoke` (2 y 7) · `dotnet-diag:analyzing-dotnet-performance` (3) · `dotnet-test:test-anti-patterns` (8) · `winui:winui-code-review` (1, 5 y 6) · `ui-ux-pro-max:ui-ux-pro-max` (6, solo sus referencias).

### Documentos

- `ROADMAP.md`: se conservan las fases; las tareas `AUD-NNN` van en una sección nueva por gravedad. `HISTORY.md` se crea al cerrar la primera.
- Repositorio público: ningún commit en la Fase 1. El usuario decide al final qué se publica.

## Plan de uso

Pro · opción A · 1 subagente cada vez · 4 sesiones · unas 27 unidades. `/usage` no indicado: se supone la sesión a medias.

| Sesión | Contenido |
|---|---|
| 1 | Línea base, 2 y 8 |
| 2 | 7 y 12 |
| 3 | 3, 5 y 6, con la app en ejecución |
| 4 | 1, 9, 10 y 11, verificación e informe |

## Reparto de modelos y coste

| Encargo | Subagente · modelo · esfuerzo previsto | Modelo real | Unidades | Tokens | Estado |
|---|---|---|---|---|---|
| Línea base | recolector-datos · Haiku · low | Haiku 5.5 | — | 40540 | hecho: verify -Full en verde, 512 unitarias y 57 de interfaz |
| Inventario de superficie | recolector-datos · Haiku · low | Haiku 5.5 | — | 120498 | hecho: 66 puntos, más 6 añadidos en la revisión = 72 |
| 2 Seguridad | auditor-area · Sonnet · high | Sonnet 5.6 | 4,2 | 418493 | hecho: 72 de 72 puntos; 0 Crítico, 1 Alto, 1 Medio, 7 Bajo, 3 propuestas |
| 8 QA | auditor-area · Sonnet · medium | Sonnet 5.6 | 2 | 352007 | hecho: 0 Crítico, 0 Alto, 5 Medio, 3 Bajo, 3 propuestas |
| 7 Arquitectura | auditor-area · Sonnet · high | Sonnet 5.6 | 4,2 | 546542 | hecho: 0 Crítico, 0 Alto, 4 Medio, 7 Bajo, 3 propuestas |
| 12 DevOps | auditor-area · Sonnet · medium | Sonnet 5.6 | 2 | 167995 | hecho: 0 Crítico, 0 Alto, 2 Medio, 5 Bajo, 4 propuestas |
| 3 Rendimiento | auditor-area · Sonnet · medium | Sonnet 5.6 | 2 | 329493 | hecho: 0 Crítico, 0 Alto, 1 Medio, 5 Bajo, 2 propuestas |
| 5 Accesibilidad | auditor-area · Sonnet · medium | Sonnet 5.6 | 2 | 298516 | hecho: 0 Crítico, 0 Alto, 5 Medio, 6 Bajo, 3 propuestas; H1 en comprobación |
| 6 UI/UX | auditor-area · Sonnet · medium | Sonnet 5.6 | 2 | 348070 | hecho: 0 Crítico, 0 Alto, 5 Medio, 15 Bajo, 2 propuestas |
| 1 Código | auditor-area · Sonnet · medium | Sonnet 5.6 | 2 | 477539 | hecho: 0 Crítico, 0 Alto, 4 Medio, 5 Bajo, 1 propuesta |
| 9 Refactorización | auditor-area · Haiku · medium | Haiku 5.5 | 0,5 | 350805 | hecho: 18 Bajo, 2 propuestas; sin Medio, no hay muestreo |
| 10 + 11 Redacción y documentación | auditor-area · Haiku · medium | Haiku 5.5 | 1 | 328490 | hecho: 10, 3 Bajo; 11, 1 Medio y 10 Bajo |
| Verificar Crítico | — | — | — | — | no hubo ninguno |
| Verificar Alto (P-02-01) | verificador-hallazgos · Sonnet · high | Sonnet 5.6 | 1 | 90681 | hecho: confirmado, Alto |
| Muestra de Medio de Haiku (P-11-01) | verificador-hallazgos · Sonnet · medium | Sonnet 5.6 | 0,5 | 54130 | hecho: rebajado a Bajo; no obliga a escalar |

## Siguiente acción

**Fase 1 cerrada el 2026-12-28.** Informe, `ROADMAP.md` y `CONTEXT.md` entregados y validados. La Fase 2 espera a que el usuario apruebe tareas; antes de empezarla, volver a poner el estado en «fase 2» y preguntar cómo quiere los commits. En este proyecto se trabaja en `main`, sin ramas, y los push los hace el usuario.

## Notas para los encargos siguientes

- El hook de fin de área parte mal las rutas con espacios: en la entrega final, dar la ruta relativa `docs/auditoria/…`.
- Entradas de «Para otras áreas» del área 2 y su destino (a cerrar en la consolidación):
  - `LargeFiles.cs:118`, `node_modules` y `.git` fuera del perfil → área 1.
  - `CleanupCategory.cs:10-11`, `Path.GetTempPath()` sin `TMP` ni `TEMP` → áreas 7 y 1.
  - `AppServices.cs:55` (`"ProtectedPrograms": null`) y `ElevatedWinget.cs:92` (línea mal formada) → área 7.
  - `ProcessKiller.cs:75,95`, `history.json` guarda «proyecto · script» → áreas 2 y 11 (13 está fuera de alcance).
  - `Notifier.cs:209`, `TrackPopupMenu` declarado como `nuint` → área 1.
  - Sin CI → área 12.
- P-02-01 (Alto): pasa por `verificador-hallazgos` en la sesión 4.
- La prueba inocua de P-02-01 exige aceptar un permiso de administrador y crear una variable de usuario: fuera de lo acordado. Preguntar antes.
- Entradas de «Para otras áreas» del área 8 y su destino: `LargeFiles.cs:118` → área 1 (misma que la del área 2). `ServiceRules.cs:27,40`, sufijo en mayúsculas → ya es P-02-03; la prueba que falta está en P-08-07.
- Para la sesión 3 (ejecución): las pendientes de ejecución de las áreas 2 y 8 están en sus archivos. Las que piden permiso de administrador, instalar o `installer/test.ps1` quedan fuera de lo acordado y van a *Zonas no cubiertas*, salvo que el usuario las autorice.

## Verificado en ejecución

- P-08-06, confirmado: `dotnet test tests/Timonel.Tests --no-build --filter "FullyQualifiedName~NoExiste"` avisa de que ninguna prueba coincide y sale con 0.

## Calibración (tras la primera tanda)

- Sonnet medium: 352007 ÷ 2 = 176000 tokens por unidad. Sonnet high: 418493 ÷ 2 (peso) ÷ 176000 = factor 1,2, menor que el 2,1 usado para estimar.
- Con el factor real, la sesión 1 gastó unas 4,4 unidades y quedan unas 19,4. Siguen siendo 3 sesiones más. Falta el porcentaje de `/usage` para saber cuánto es del plan.
- Estos tokens salen de los avisos de cada subagente; no incluyen la conversación principal.
- `/usage` tras la sesión 1 (dato del usuario, 17:35): 25 % de la ventana de 5 horas (se reinicia a las 20:50) y 59 % de la semana (se reinicia el 2026-12-29 a las 08:00). Como máximo, 25 ÷ 4,4 = 5,7 % de sesión por unidad, porque puede incluir otro uso. A ese ritmo caben unas 17 unidades por ventana y no 8.
- Según el usuario, hay una promoción que dobla el límite hasta el 2 o 3 de enero de 2027 (no comprobado aquí). El 5,7 % por unidad está medido con ella; sin ella sería cerca del 11,4 %, unas 8 o 9 unidades por ventana, como suponía el plan. No se sabe si también dobla el límite semanal.
- Entradas de «Para otras áreas» del área 7: `LargeFiles.cs` → área 1 (tercera vez que sale; tiene que acabar en hallazgo). `[InstallDelete]` → ya es P-12-01. `UpdatesViewModel.CheckAsync` rehace filas y borra la selección → área 6.
- El script de recorrido vive en `trabajo/` porque la guardia no deja escribir fuera de `docs/auditoria/`.

## Observaciones del recorrido en pantalla (para los encargos 5 y 6)

- Recorrido «oscuro» (tema actual, 1106×733, español) completo: 20 pantallas con captura, árbol y tabulación; código de salida 0, sin `crash.log`. Ningún control enfocable sin nombre.
- Rendimiento e Inicio: el tabulador no llega al contenido, y en Rendimiento la gráfica de Red queda bajo el borde con el tamaño de fábrica (`oscuro/06-rendimiento.png`, `06-rendimiento-tab.txt`). Comprobar si se puede desplazar con el teclado.
- Servicios: los nombres largos se cortan con espacio libre en otras columnas (`oscuro/17-servicios-todos.png`). La barra de vistas queda unos 8 px más arriba que en las demás páginas.
- Capturas y árboles de Conexiones (07, 08 y 09): contienen direcciones IP reales. Se borran tras usarlas, en todas las pasadas.
- Comprobado con la app abierta (compilación Debug aislada):
  - H1 del área 5, **descartada**: con Tab se llega a «Mostrar» y a «Quitar» dentro de las listas (`evidencias/dialogos/recorrido.log`).
  - P-05-02, **confirmada** en Rendimiento: RePág, flecha, Fin y Tab no la desplazan (0 % siempre). Ajustes sí se desplaza una vez que el foco está dentro (`evidencias/memoria/recorrido.log`).
  - H-2 del área 3: 50 vueltas por cinco secciones, de 139,5 a 241,9 MB privados. Por sección, 40 visitas: casi todas se estabilizan; Procesos 121,9 → 189,1. Pendiente de la tanda de 160.
  - Ventana mínima (500×400): el menú se pliega y las listas quitan columnas; sin desbordes en Procesos y Servicios (`evidencias/minima/`).
- `measure.ps1` usaría los ajustes reales; por P-03-06 se lanza con `TIMONEL_DATA` en una carpeta temporal.
- El usuario aprobó (2026-12-28, durante la sesión 3) todos los comandos que hagan falta para continuar, solo en este proyecto. Se entiende para terminar esta auditoría: no amplía el alcance acordado ni autoriza la Fase 2, commits, push, publicar o tocar servicios, programas y archivos del usuario.
- Memoria: crece también en Release y no se recupera. Es el hallazgo P-03-09 (Medio, confirmado), en el archivo del área 3 con todas las cifras. `measure.ps1` hecho.
- P-02-01, mitad comprobable **reproducida** sin elevar y sin tocar variables de usuario: con el ejecutable Release y `--service Nada`, sin variables sale con 10; con `DOTNET_STARTUP_HOOKS` a un archivo que no existe falla en el gancho antes de `Main`; con `DOTNET_ROOT` a una carpeta vacía responde «You must install .NET».
- Lo que escaló el área 9, resuelto por la conversación principal: (1) las dos conciliaciones de filas son distintas a propósito y las dos conservan la selección, no hay defecto; (2) el lanzamiento elevado ya está cubierto por las áreas 2 y 7; (3) `TIMONEL_DATA` en Release: el proceso elevado solo la usa para `crash.log`, es H-02-1.
- Descartados al consolidar: P-10-03 (la frase es correcta; es gusto), P-11-05 (la frase de `CONTEXT.md` es exacta: el mismo ejecutable se relanza como administrador, y la línea 44 ya dice que la app no se eleva), P-11-08 (la 0.1.0 es la primera versión y resume por secciones; no hay cambio que falte).
- Unión: P-09-P2 con P-09-05 (la propuesta es la solución del hallazgo). P-12-10 se queda aparte de P-11-09: añade el botón en la app y la vía para fallos de seguridad.

## Cierre de la Fase 1

- **Validador:** 0 errores, 1 aviso dado por bueno (en `ROADMAP.md`, «por la mañana» es de una medición y ya estaba).
- **Destino de «Para otras áreas»:** `LargeFiles.cs` → P-01-03; `GetTempPath` → P-07-03; `null` en los JSON → P-07-05; línea mal formada → P-07-06; `history.json` → P-11-01; `TrackPopupMenu` → P-01-09; temporizadores de 2 y 5 s → P-01-06; `[InstallDelete]` → P-12-01; `CheckAsync` → P-06-06; Ctrl+F → P-06-09; Intro al cerrar → P-06-07; «Arrancar» y «Arranque» → P-10-01; repositorio escrito a mano → P-09-11; protección en el menú → P-09-16; `LoadAsync` y `AnalyzeAsync` sin capturar errores → a hipótesis, con los `async void`; sin CI → propuesta P-12-08.
- **Destino de «Hipótesis por verificar»:** apartado 7 del informe, salvo H1 del área 5 (descartada) y H-2 del área 3 (confirmada, P-03-09). Las de contraste con el acento del usuario (H4) y la `TitleBar` como parada de tabulación (H6) salen de WinUI y no de la app: se quedan en su archivo.
- **Destino de «Pendiente de verificar en ejecución»:** hechas, H1 y P-05-02 (área 5), P-06-01, P-06-02 y P-06-09 (área 6), H-2 (área 3), P-08-06 (área 8) y la parte sin elevar de P-02-01. No comprobadas, y por eso en el apartado 10 del informe: lo que pide permisos de administrador, instalar, otra máquina, Narrador, texto grande o alto contraste, y las mediciones de 30 minutos o más.
- **Personales:** borradas las evidencias de Conexiones. Las capturas de Procesos y Servicios enseñan qué programas y servicios tiene este equipo: no conviene publicarlas.
- **Restos:** ninguno. Tema restaurado, sin copias abiertas, sin claves en `HKCU\Software\Timonel.Tests` ni carpetas temporales. Se recompiló `bin/Release`, que git ignora.
- **Calibración final, en tokens por unidad de peso:** Sonnet medium, 164500 (seis áreas); Sonnet high, factor 1,5; Haiku, 0,7 en tokens, sin contar que cada uno cuesta menos.

## Fase 2 · Tanda 1 (aprobada por el usuario el 2026-12-28)

AUD-001.1, AUD-006, AUD-017, AUD-018, AUD-019 y AUD-021. Commit local, uno por tarea, en `main`; sin push.

`entregables.mjs` y `consolidar.mjs` no se vuelven a ejecutar: `ROADMAP.md` ya es el documento vivo y lo pisarían. Para cerrar una tarea, `cerrar.mjs`.

| Tarea | Modelo · esfuerzo | Estado |
|---|---|---|
| AUD-001.1 | Sonnet 5.6 · medium · 32507 tokens | hecha: el ejecutable publicado ignora `DOTNET_ROOT` y `DOTNET_STARTUP_HOOKS` (sale con 10 en los tres casos); con un `obj` antiguo, también. `verify.ps1` en verde |
| AUD-019 | Sonnet 5.6 · medium · 71388 tokens | hecha; `-Full` en verde. Dejó AUD-134 |
| AUD-021 | Sonnet 5.6 · medium · 60954 tokens | hecha; la conversación principal endureció la regla dentro de los perfiles; `-Full` en verde |
| AUD-006 | Sonnet 5.6 · medium · 62501 tokens | hecha; la conversación principal corrigió la pregunta al deshacer; `-Full` en verde |
| AUD-018 | Sonnet 5.6 · medium · 56161 tokens | hecha; `-Full` en verde |
| AUD-017 | Sonnet 5.6 · medium · 79707 tokens (el criterio pide preguntar antes de cerrar nada: ya no es un cambio mecánico) | hecha; `-Full` en verde |

**Tanda 1 cerrada el 2026-12-28.** AUD-001 sigue abierta por su segunda mitad (AUD-001.2). Nueva: AUD-134. Los avisos y diálogos nuevos se vieron en captura en el escritorio oculto, salvo «Deshacer cambios», que pide cambiar un servicio real. No hay más tandas aprobadas; para empezar otra, volver a «fase 2».

## Fase 2 · Tanda 2

El usuario aprobó el 2026-12-29 seguir con todas las tareas, por tandas y con un commit por tanda. Los commits, en `main` y sin push.

AUD-113 (prueba en una copia: los 61 UI tests en verde con la app nativa), AUD-001.2, AUD-023, AUD-027, AUD-028, AUD-029 y, de rebote, AUD-110. Hechas en la conversación principal, sin subagentes. `verify.ps1 -Full` (551 y 61) e `installer\test.ps1` (13 comprobaciones) en verde.

**Modos elevados, comprobados el 2026-12-29** por el usuario con la versión nativa publicada del commit `705889d`, aceptando la pregunta de Windows: iniciar y detener un servicio, cambiarle el arranque y deshacerlo (el diálogo «Deshacer cambios» se vio por fin en pantalla), desactivar y activar un programa de todos los usuarios, cerrar el proceso de un servicio, medir la red minimizando a mitad y actualizar un programa con el permiso único. Sin `crash.log`. Para el cierre no sirven el Bloc de notas ni `regedit` elevados, que se cierran sin permiso; se usó SQL Server VSS Writer.

## Fase 2 · Tanda 3

Winget y Programas: AUD-002, AUD-003, AUD-005, AUD-020, AUD-022 y AUD-026. En la conversación principal, sin subagentes. `verify.ps1 -Full` en verde (575 y 62).

AUD-005 no se hizo como proponía el informe: con el origen caído, winget escribe una línea de error justo delante de la tabla normal (visto en este equipo con winget 1.30), y «hay texto delante» habría vaciado «Actualizar todo». Se mira si esa línea acaba en dos puntos. **Sin comprobar** con un programa anclado de verdad: la prueba usa la segunda tabla de una salida real, sola.

## Fase 2 · Tanda 4

AUD-004, AUD-007, AUD-008, AUD-024 y AUD-025. En la conversación principal, sin subagentes. `verify.ps1 -Full` en verde (579 y 64), incluido el commit `16f88b7`, que pedía pasarla aquí.

AUD-008: la causa no eran los enlaces ni la animación (probados aparte, sin efecto), sino que WinUI no devuelve la memoria de una página que se tira. El criterio hablaba de `recorrido.ps1`; se midió con un programa propio que hace las mismas visitas sin la espera de dos segundos de UI Automation.

De paso, esa espera se ha quitado de los UI tests (`AutoSetFocus`), que tardan menos de la mitad, y `ScrollBars_FollowTheLanguageOfTheApp`, que acertaba por suerte, es ahora `TextsOfWinUI_FollowTheLanguageOfTheApp`.

**Sin prueba automática:** que el temporizador de AUD-007 se ponga en marcha al minimizar; lo que hace al recoger, sí.

## Fase 2 · Tanda 5

La 0.4.0 se publicó el 2026-12-29 con las tandas 1 a 4. Esta va después: AUD-009, AUD-010, AUD-011, AUD-012 y AUD-013. En la conversación principal, sin subagentes. `verify.ps1 -Full` en verde (584 y 70).

AUD-010: las teclas se comprobaron enviándolas a la ventana, en Inicio, Rendimiento y las gráficas. AUD-013: el texto grande se simuló en una copia, con todas las letras al doble, para no cambiar el ajuste de Windows del usuario.

**Sin comprobar:** oírlo con Narrador, y el ajuste «Tamaño del texto» de Windows de verdad.

## Fase 2 · Tanda 6

Ventana estrecha: AUD-014, AUD-015 y AUD-016. En la conversación principal, sin subagentes. `verify.ps1 -Full` en verde (592 y 73). Los UI tests nuevos se pasaron también contra la app de la tanda 5, y fallan.

Visto en capturas a la mínima en los dos idiomas, a tamaño normal y con todas las letras al doble en una copia. De paso: el alto mínimo pasa de 400 a 480, porque las líneas nuevas le quitaban sitio a las listas (AUD-057 sigue abierta); la palabra «Mayor» de Actualizaciones ya no se corta con el texto grande, y los títulos de Ajustes bajan de línea.

**Sin comprobar:** Escritorio remoto con una sesión de verdad: sus anchos solo están calculados, y al medir el consumo en estrecho tampoco hay captura.

## Fase 2 · Tanda 7

Las de gravedad Bajo de Seguridad (AUD-035 a AUD-041) y de Código (AUD-030 a AUD-034), y AUD-094, que dependía de AUD-039 y tocaba las mismas líneas. En la conversación principal, sin subagentes. `verify.ps1 -Full` en verde (612 y 73).

AUD-031 no se hizo como proponía el informe (saltarse una lectura si la anterior es muy reciente): se lee igual, y se compara con una de hace al menos 400 ms. Así vale también para la lectura que se fuerza después de cerrar algo.

AUD-032: lo que contesta `SHFileOperationW` se comprobó con un archivo cogido (código 0x20, sin «abortado») y con uno de 4 TB dispersos, contestando «No» a Windows en un escritorio aparte (0x4C7, «abortado»). AUD-041: en una copia, cambiar un paquete o el hash de uno hace fallar la restauración, y la publicación en Release del instalador sale bien bloqueada.

**Sin comprobar:** AUD-036 con el instalador de verdad, que necesita una versión publicada; la prueba usa un enlace y uno de mentira. En la laptop, si su SDK no es el 11.0.101, `verify.ps1` pedirá poner al día los `packages.lock.json`.

## Fase 2 · Tanda 8

Datos y procesos elevados: AUD-068 a AUD-074 y AUD-134. En la conversación principal, sin subagentes. `verify.ps1 -Full` en verde (632 y 77).

AUD-073: desde la tanda 4 las páginas se reutilizan, así que el resumen ya no se perdía; faltaban los restos. AUD-072: la prueba usa una sesión de verdad con un proveedor propio, y en este equipo corre entera (el usuario está en Usuarios del registro de rendimiento).

**Sin comprobar:** `logman stop Timonel-Network -ets` mientras mide el Timonel elevado, un reinicio de servicio que se queda a medias y un apagón: todo eso pide permiso o no se puede provocar aquí.

El usuario pidió preparar un corte después de esta tanda.

**Siguiente acción:** el corte, que lanza el usuario. Después, las 61 de gravedad Bajo que quedan. Las propuestas no se han pedido.

## Fase 2 · Tanda 9

Documentación: AUD-098 a AUD-106. En la laptop y en la conversación principal, sin subagentes. Cada frase se contrastó con el código de la 0.5.0, porque el informe es de la 0.3.0. Solo cambian `README.md`, `CONTEXT.md` y un comentario de `CrashLog.cs`.

AUD-100 no se hizo como proponía el informe: los UI tests ya se niegan a correr en Release desde AUD-023.

**Sin comprobar:** en la laptop solo se compila; no se ha pasado `verify.ps1`.

**Siguiente acción:** las 52 de gravedad Bajo que quedan. Las propuestas no se han pedido.

## Fase 2 · Tanda 10

Evitar acciones por error: AUD-054, AUD-055, AUD-064 y AUD-067. En la laptop y en la conversación principal, sin subagentes.

**Sin comprobar:** todo lo que se ejecuta. En la laptop solo se ha compilado: falta `verify.ps1 -Full` en el de sobremesa, y ver en pantalla la pregunta de «Vaciar» y la de desactivar una tarea que se ejecuta en otros momentos, que ningún UI test puede abrir.

**Siguiente acción:** esa comprobación. Después, las 48 de gravedad Bajo que quedan.

**Comprobada después, el mismo día y en la laptop:** 633 unitarias y 77 UI tests en verde con la app nativa. Los mismos pasos que `verify.ps1 -Full`, pero con los UI tests de 3 en 3 grupos, porque la memoria libre llegó a bajar a 546 MB. Falló al principio `Page_CanBeReached_OnlyWhenItDoesNotFit`: pedía 500 píxeles, y al 125 % de escala el mínimo de la ventana son 625. Corregida la prueba, que ahora sigue la escala; se repitieron ella y las de accesibilidad, no las 77. Falta ver en pantalla la pregunta de desactivar una tarea.

## Fase 2 · Tanda 11

Teclado y lector de pantalla: AUD-047 a AUD-052. En la laptop y en la conversación principal, sin subagentes. 634 unitarias y 81 UI tests en verde con la app nativa, con los UI tests de 3 en 3 grupos.

AUD-047 no se hizo como proponía el informe: con `AllowFocusWhenDisabled` fijo, cada botón apagado sería una parada del tabulador. Se pone solo mientras el botón tiene el foco. Comprobado que las pruebas fallan sin ello.

**Sin comprobar:** nada se ha oído con Narrador, solo lo que recibe por UI Automation. Los nombres de los botones de Protegidos, Actualizaciones ocultas y Deshacer cambios no tienen prueba.

**Siguiente acción:** las 42 de gravedad Bajo que quedan.

## Fase 2 · GitHub Actions

AUD-132, pedida por el usuario ahora que el repositorio es público. Probado antes en una rama temporal, ya borrada: en verde tarda 3 minutos con las 634 unitarias, y con un error de compilación a propósito sale en rojo.

No usa `global.json`, como proponía el informe: con `latestFeature` instalaría el SDK más nuevo, y los `packages.lock.json` solo valen con el que los escribió. Tiene que ver con AUD-133, que sigue abierta.

## Fase 2 · Tanda 12

Publicación y diagnóstico: AUD-107, AUD-108, AUD-109 y AUD-111. En la laptop y en la conversación principal, sin subagentes. `verify.ps1` en verde con 634 unitarias, 81 UI tests con la app nativa e `installer\test.ps1` entero.

`release.ps1` se probó en una copia que no podía publicar: un repositorio local haciendo de GitHub, un `gh` de mentira y un instalador simulado. Salió a la luz que el modo estricto a secas era peor que nada: con `Continue`, el error de una variable mal escrita se salta la comprobación entera.

**Sin comprobar:** `-Resume` contra el GitHub de verdad, y el aviso de que falta Inno Setup.

**Siguiente acción:** las 38 de gravedad Bajo que quedan. «Sin publicar» tiene ya cambios de tres tandas.

**Encontrado por GitHub al subirla:** `Worker_ReportsProgressAndResults_AndEndsWhenItIsReleased` falló allí, y era un error de la app, que la auditoría no vio. El proceso elevado contestaba antes de darse por libre, y si Timonel pedía el siguiente en ese instante, lo tomaba por indebido y se cerraba. Una prueba con 60 programas seguidos fallaba 5 de 6 veces; con el arreglo, ninguna.

## Fase 2 · Tanda 13

Avisos y textos: AUD-060, AUD-061, AUD-062, AUD-063, AUD-066 y AUD-096. En la laptop y en la conversación principal, sin subagentes. 637 unitarias y 81 UI tests en verde con la app nativa.

**Sin comprobar:** nada se ha visto en pantalla. El aviso de Rendimiento y la barra de Servicios solo tienen pruebas unitarias.

**Siguiente acción:** las 32 de gravedad Bajo que quedan; 18 son de Refactorización.

## Fase 2 · Tanda 14

Rendimiento: AUD-042 a AUD-045. En la laptop y en la conversación principal, sin subagentes. 642 unitarias y 82 UI tests en verde con la app nativa.

Medido en la laptop con la app nativa, en Servicios, «Todos», escribiendo y borrando «windows» letra a letra (14 cambios), cuatro vueltas y dos veces cada versión: de 1.080–1.280 ms de procesador a 300–530. Las gráficas, contadas con un registro temporal en `Draw`: cada una se dibuja una vez por lectura.

**Sin comprobar:** lo que tarda Limpieza antes y después en una carpeta grande, y el medidor de red con tráfico de verdad, que pide permiso de administrador.

**Siguiente acción:** las 28 de gravedad Bajo que quedan; 18 son de Refactorización.

## Fase 2 · Tanda 15

Uso diario: AUD-053, AUD-056 y AUD-057. En la laptop y en la conversación principal, sin subagentes. 643 unitarias y 85 UI tests en verde con la app nativa.

Medido con una sonda temporal a 500×408, el mínimo real de la laptop, sin avisos: Servicios, Conexiones y Actualizaciones pasan de 1 fila a 5 o 6; Arranque, de 2 a 6; Archivos grandes, de 1 a 5; Temporales, de 2 a 4. Visto en capturas a la mínima en los dos idiomas y a tamaño normal en español.

Salieron dos errores más. El proceso de los UI tests no conocía la escala de la pantalla, así que al 125 % las pruebas de ventana estrecha miraban una mayor que la mínima. Y en Archivos grandes, desde la tanda 13, el texto de «no hay nada» estaba en la fila de la cabecera y dejaba un hueco.

De AUD-058 queda hecha una parte: las pestañas de Servicios están ya a la altura de las demás, y márgenes y títulos salen de `PageLayout`. Sigue abierta.

**Sin comprobar:** que el globo «Ctrl+F» ya no sale, porque en el escritorio oculto no hay puntero y una prueba pasaba también sin el arreglo. Tampoco la ventana baja con las letras de Windows agrandadas. Tres filas con un aviso abierto está probado en Archivos grandes; en las demás es un cálculo.

**Siguiente acción:** las 25 de gravedad Bajo que quedan; 18 son de Refactorización.

## Fase 2 · Tanda 16

Lo que queda a la vista: AUD-058, AUD-059, AUD-065 y AUD-097. En el equipo de sobremesa y en la conversación principal, sin subagentes. `verify.ps1 -Full` en verde, con 643 unitarias y 90 UI tests, e `installer\test.ps1` también.

Las pruebas nuevas se pasaron antes contra la 0.7.0, y fallan. Visto en capturas: Servicios en los dos idiomas y en la ventana mínima; Inicio, Rendimiento y Arranque maximizadas; Ajustes con poca altura, y los avisos de Programas.

Salieron dos cosas de este equipo. Las cabeceras de Actualizaciones y Archivos grandes acababan 4 px antes que sus filas, y sus pruebas fallaban aquí también con la 0.7.0, aunque en la laptop habían pasado: ahora llevan el mismo margen que las filas. Y 35 archivos seguían con LF en la carpeta, de antes de `.gitattributes`, así que `verify.ps1` fallaba en «Formato»: se pasaron a CRLF, sin cambios para git.

**Sin comprobar:** las cabeceras en la laptop. No se sabe por qué allí pasaban con el margen de antes, así que hay que ejecutar `verify.ps1 -Full`. Tampoco se ha visto en pantalla la pregunta del desinstalador.

Una vez falló `Settings_RejectCriticalPrograms_AndSaveTheOthers`, al borrar su carpeta: Windows tenía aún cogido el ejecutable que acababa de cerrar. No se repitió.

**Siguiente acción:** las 21 de gravedad Bajo que quedan; 17 son de Refactorización.

**Comprobada en la laptop el 2026-12-31:** fallaron 4 de los 90 UI tests, y ahora pasan todos, con 643 unitarias.

- Las cabeceras de Actualizaciones y Archivos grandes acababan aquí 4 px más allá que sus filas, al revés que en el de sobremesa. WinUI redondea el ancho de las filas, y el hueco cambia con el ancho y la escala. Ahora la cabecera mide una fila (`RowEdge`): con 21 anchos seguidos al 125 %, 0 px de diferencia. La prueba mira cuatro anchos, para no acertar por casualidad.
- La prueba de títulos y pestañas pedía la ventana en píxeles, y al 125 % sus 740 eran una ventana baja. Ahora sigue la escala, y admite un píxel de redondeo.

**Sin comprobar:** `RowEdge` en el equipo de sobremesa, y la pregunta del desinstalador en pantalla.

## Fase 2 · Tanda 17

Pruebas y medición: AUD-046, AUD-075, AUD-076 y AUD-077. En la laptop y en la conversación principal, sin subagentes. 647 unitarias y 91 UI tests en verde con la app nativa.

Cada regla de AUD-076 se rompió a propósito, y su prueba falla. En AUD-075 no se usa la omisión en marcha, que es de xunit 3 (AUD-122): se decide al buscar las pruebas, con `FactWhen`.

El `measure.ps1` nuevo encontró un fallo de la app: abierta por Windows en la bandeja, el latido arrancaba al cargarse el contenido y no paraba. Arreglado, con una prueba que mira lo que gasta y que sin el arreglo falla.

`Page_CanBeReached_OnlyWhenItDoesNotFit` falló una vez con el equipo cargado. No se repitió en 16 intentos. Ahora comprueba también que Rendimiento se abre, para saber qué pasó si vuelve.

**Sin comprobar:** `RemoteSessions_CanBeAskedFor` sigue sin distinguir «no hay nadie» de «no se pudo preguntar», porque el lector contesta lo mismo. Y lo que Windows marca como «solo en la nube» se prueba con el atributo `Offline`, no con el que pone OneDrive.

**Siguiente acción:** las 17 de gravedad Bajo que quedan, todas de Refactorización.

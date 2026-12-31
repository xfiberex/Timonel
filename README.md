# Timonel

Un solo sitio para llevar el timón de un PC con Windows: procesos, rendimiento, programas, limpieza, arranque y
servicios. Reúne lo útil del Administrador de tareas y de PC Manager con dos proyectos propios,
[WingetUSoft](https://github.com/xfiberex/WingetUSoft) y [ProcessDevKill](https://github.com/xfiberex/ProcessDevKill).

> 🚧 **En construcción.** Funcionan todas las secciones. Lo que falta está en la [hoja de ruta](ROADMAP.md).

## Qué hace ya

- **Procesos.** Agrupados por programa, con PID, puertos TCP en escucha, CPU, memoria y entrada/salida. Se busca por nombre,
  PID o puerto, y se ordena por cualquier columna. Mientras el ratón o el teclado están en la lista, las filas no cambian
  de sitio.
- **Cerrar sin equivocarse.** Pregunta antes y dice qué puertos quedan libres. Si hace falta ser administrador, Windows pide
  permiso en ese momento. Los procesos críticos de Windows no se pueden cerrar, y se pueden proteger otros por su ejecutable,
  su script o su proyecto. Hay un historial de cierres.
- **Detalles y Usuarios**, dentro de Procesos. Cada proceso por separado, de quién es y quién lo abrió, y cuánto consume cada
  usuario.
- **Desarrollo**, dentro de Procesos. Solo Node, Python, .NET, Java, Deno, Bun y los ejecutables que añadas, cada uno con
  su proyecto y su script (`mi-web · vite`) y ordenados por puerto. Se cierran de uno en uno, varios a la vez o todos.
- **Sin mirar la lista**, y apagado de fábrica: el **Zombie Finder** señala lo que lleva un rato parado y ocupa un puerto,
  el **Auto-Kill** cierra lo que pasa de un límite de memoria y un **atajo global** cierra todo lo de desarrollo con dos
  pulsaciones. Se encienden en Ajustes y funcionan mientras Timonel esté abierto, también minimizado o en la bandeja.
- **Servicios de desarrollo.** SQL Server, PostgreSQL, MySQL, MongoDB, Redis, Docker e IIS, con su estado, puerto y
  memoria. Se arrancan, se detienen, se reinician y se les cambia el tipo de inicio; Windows pide permiso solo en ese momento, y
  los cambios de tipo de inicio se pueden deshacer. En «Todos» están también los demás de Windows; los que Windows necesita para
  funcionar o para protegerse no se pueden tocar.
- **Actualizar programas** con winget: uno, varios o todos, con el avance de cada uno y cuánto cambia la versión. Lo que
  falla dice por qué en su fila. Se puede omitir una versión u ocultar un programa, y hay un historial.
- **Instalar y desinstalar.** Busca en el catálogo de winget e instala uno o varios. La lista de instalados incluye lo que no
  se instaló con winget, sin los componentes de Windows. Al desinstalar, enseña las carpetas que quizá quedaron: nada viene
  marcado, y lo que elijas va a la papelera.
- **Un solo permiso para todo el lote,** si lo enciendes en Ajustes. Vale para instalar y actualizar, no para desinstalar.
- **Llevarte tus programas a otro equipo.** Guarda la lista de lo que tienes y ábrela allí: marca lo que falta para
  instalarlo de una vez. Es el formato de `winget export`, con el nombre de cada programa añadido, que winget ignora.
- **Aviso de actualizaciones.** Una vez al día, y solo de lo que no hayas visto. Viene apagado.
- **Limpieza.** Archivos temporales, cachés de navegadores y de paquetes (npm, pnpm, NuGet…) y la papelera, con lo que ocupa
  cada cosa. Y los archivos de más de 100 MB, que se envían a la papelera.
- **Arranque.** Qué se abre con Windows, cuánto ocupa ahora, y activarlo o desactivarlo. También las aplicaciones de Microsoft
  Store y las tareas programadas que se ejecutan al iniciar sesión. No desinstala nada.
- **Conexiones.** Con qué equipos habla cada programa, por qué puerto y si es internet o la red local. También los puertos
  abiertos, y quién usa este equipo por Escritorio remoto. Solo direcciones: averiguar sus nombres las enviaría fuera.
  Con permiso de administrador, mide además cuánto recibe y envía cada programa y cada conexión, mientras lo miras.
- **Rendimiento.** Gráficas de CPU, memoria, GPU, disco y red con los dos últimos minutos.
- **En la bandeja del sistema**, si lo enciendes en Ajustes: al cerrar la ventana, Timonel sigue junto al reloj.
  También puede abrirse con Windows, directamente allí.
- **En español y en inglés.** Sigue el idioma de Windows, y se puede cambiar en Ajustes; se aplica al volver a abrir Timonel.

En la lista: <kbd>Supr</kbd> cierra, <kbd>←</kbd> y <kbd>→</kbd> pliegan y despliegan, <kbd>Ctrl</kbd>+<kbd>F</kbd> busca.

### Lo que Timonel lee de tus procesos

De los de desarrollo, la línea de comandos y la carpeta, para sacar de ahí el nombre del script y del proyecto. La línea
entera no se enseña ni se guarda, porque puede llevar claves. Una excepción que no se puede evitar: en
`node --token abc server.js`, con una opción que Timonel no conoce y su valor aparte, se enseñaría `abc` como script. Y si
lo cierras desde Timonel, ese nombre puede quedar guardado en el historial de cierres (`history.json`), que se puede vaciar. Con
`--token=abc` no pasa. Nada sale del equipo.

### Lo que Timonel pide a internet

Al abrirse y una vez al día le pregunta a GitHub si hay una versión nueva; se apaga en Ajustes. No envía nada tuyo, y no
instala nada sin que lo pidas. Antes de ejecutar el instalador comprueba que su SHA-256 es el publicado. Lo demás lo hace
winget: cuando usas Programas, y una vez al día si enciendes «Avisar de las actualizaciones» en Ajustes.

## Instalar

Descarga `Timonel-Setup-X.Y.Z.exe` de la [última versión](https://github.com/xfiberex/Timonel/releases/latest). Hace falta
Windows 10 (19041) u 11 de 64 bits, y nada más: no necesita .NET.

El instalador no está firmado, así que Windows avisará de que no conoce al editor: *Más información → Ejecutar de todas
formas*. Para comprobar que es el auténtico, compara su SHA-256 con el del archivo `.sha256` que lo acompaña:

```powershell
Get-FileHash .\Timonel-Setup-X.Y.Z.exe
```

**Actualizar.** En Ajustes, «Buscar versión nueva» y luego «Actualizar»: Timonel descarga la versión, la comprueba, la instala con tu
permiso y se vuelve a abrir.

**Desinstalar.** Desde las aplicaciones instaladas de Windows. Tus ajustes, tus historiales y los cambios de servicios que se pueden deshacer
están en `%LocalAppData%\Timonel`, y el desinstalador pregunta si los borra también. Los servicios se quedan como estén.

**Si algo falla.** Cuéntalo en las [incidencias de GitHub](https://github.com/xfiberex/Timonel/issues). Si Timonel se cierra por un
fallo, el detalle queda en `%LocalAppData%\Timonel\crash.log`. Míralo antes de adjuntarlo: puede llevar rutas con tu nombre de usuario.

## Apoyar el proyecto

Timonel es gratis y no guarda nada para quien paga. Si te sirve y te apetece, puedes
[apoyarlo por PayPal](https://www.paypal.me/RJimenez1820).

## Desarrollo

Hacen falta Windows 10 (19041) u 11 y el SDK de .NET 11. Lo que se instala es código nativo: para publicar, crear el instalador o
pasar `.\verify.ps1 -Full` hacen falta además las herramientas de C++ de Visual Studio (carga de trabajo «Desarrollo para el
escritorio con C++»).

```powershell
dotnet run --project src/Timonel
```

| Tarea | Comando |
|---|---|
| Verificar antes de dar algo por hecho | `.\verify.ps1` |
| Lo mismo, y además los UI tests, en un escritorio aparte: no se ven | `.\verify.ps1 -Full` |
| Los UI tests a la vista. Abren ventanas y se llevan el foco: no uses el equipo mientras corren | `dotnet test tests\Timonel.UiTests` |
| Medir tamaño, arranque, memoria y CPU. Abre ventanas unos ocho minutos | `.\tools\measure.ps1` |
| Después de cambiar un paquete o el SDK | `dotnet restore --force-evaluate` |
| Redibujar el icono | `.\tools\new-icon.ps1` |
| Crear el instalador, en `installer\Output` | `.\installer\build.ps1` |
| Ensayar el instalador sin tocar el equipo | `.\installer\test.ps1` |
| Ver qué se publicaría, sin publicar nada | `.\release.ps1 -Version X.Y.Z -DryRun` |
| Publicar una versión | `.\release.ps1 -Version X.Y.Z` |
| Terminar una que falló al subirse a GitHub | `.\release.ps1 -Version X.Y.Z -Resume` |

GitHub pasa `.\verify.ps1` en cada `push` a `main` y en cada *pull request*. Al cambiar de SDK, cambia también su versión en
`.github/workflows/verify.yml`.

Los UI tests usan un winget, un registro y una papelera de mentira, que solo existen en Debug. En Release se niegan a correr.

La arquitectura y el porqué de cada decisión están en [CONTEXT.md](CONTEXT.md).

## Licencia

Software libre bajo la [GNU General Public License v3.0](LICENSE), con un [permiso adicional](LICENSE-EXCEPTION.md) para
combinarlo con WinUI: puedes usarlo, estudiarlo, modificarlo y
redistribuirlo, siempre que los derivados conserven la misma licencia y publiquen su código fuente. Se ofrece sin ninguna
garantía. El instalador lleva también WinUI, que tiene su propia licencia: ver [avisos de terceros](THIRD-PARTY-NOTICES.txt).

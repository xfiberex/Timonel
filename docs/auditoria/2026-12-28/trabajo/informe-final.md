## 4. Orden de ataque recomendado

1. **P-02-01, primera mitad.** Dos líneas en el `.csproj` cierran dos de las tres vías del único Alto. La segunda mitad pide decidir antes P-07-12.
2. **Lo que pierde datos y se arregla en poco:** P-07-01, P-07-03, P-06-05, P-06-04, P-02-02 y P-01-03. Todos de esfuerzo Bajo.
3. **Antes de volver a publicar:** P-12-01, P-12-02 y P-08-05. Afectan a cómo se corta y se instala una versión.
4. **La red de pruebas:** P-08-01 primero, porque evita que una orden mal escrita actúe sobre el equipo real; después P-08-02, P-08-03 y P-08-04.
5. **Lo que falla en el uso normal de Programas:** P-01-01, P-07-04, P-07-02, P-01-02 y P-01-04.
6. **Memoria:** P-03-09, empezando por el volcado que dice cuál es la causa, y P-03-01.
7. **Acceso:** P-05-02 (de esfuerzo Bajo), P-05-01, P-05-03, P-05-04 y P-05-05.
8. **Ventana estrecha:** P-06-01, P-06-02 y P-06-03 juntos; tocan las mismas cabeceras.

Los Bajo se cierran mejor junto al archivo que toquen que en una tanda propia.

## 5. Puntos fuertes

- **Lo elevado desconfía de quien lo llama.** Un solo `Parse` por encargo, con número de argumentos exacto y expresiones ancladas; vuelve a comprobar el PID, la hora de arranque, los críticos y los servicios; el lote aprobado no se puede ampliar.
- **Las tuberías** solo aceptan al usuario actual, a una instancia y con nombre aleatorio, y el proceso elevado no se deja suplantar.
- **La actualización propia** exige la dirección exacta, comprueba el SHA-256 sobre el archivo que tiene cogido y nunca ofrece una versión anterior.
- **Core no puede depender de Windows** porque lo impide el compilador, y la lógica delicada está ahí, con pruebas.
- **Las pruebas** usan tuberías, procesos y códigos de salida reales sin pedir permisos, relojes inyectados y un escritorio aparte para no molestar.
- **Limpieza y restos** no siguen enlaces, no marcan los restos de antemano y mandan a la papelera lo que no es rehacible.
- **Sin controles sin nombre** para un lector de pantalla en ninguna de las pantallas recorridas, y sin colores fijos en la interfaz.
- **`CONTEXT.md`** cuenta el porqué de cada decisión: esta auditoría pudo descartar propuestas gracias a él.
- **`release.ps1`** exige rama, árbol limpio y etiqueta nueva, y comprueba lo publicado.
- **Sin código muerto** en producción ni `TODO` olvidados.

## 6. Descartados tras verificación

| Propuesto | Por qué se descarta | Evidencia |
|---|---|---|
| Los botones «Quitar» y «Mostrar» dentro de las listas de Protegidos y Actualizaciones ocultas podrían no alcanzarse con el teclado (habría sido Alto) | Con <kbd>Tab</kbd> se llega de la fila a su botón en los dos diálogos | `evidencias/dialogos/recorrido.log` |
| Conexiones y Procesos concilian sus filas de forma distinta y podrían perder la selección | Son dos soluciones a propósito y las dos la conservan: en Procesos se restaura por programa, en Conexiones se mueve la misma fila | `src/Timonel/Pages/ProcessesPage.xaml.cs:167`, `src/Timonel.Core/ViewModels/ConnectionsViewModel.cs:422` |
| «No se pudo con X» no sería español natural | «Poder con» es uso correcto; es cuestión de gusto | `src/Timonel.Core/ViewModels/ProgramWorker.cs:186` |
| `CONTEXT.md` diría que la app entera corre como administrador | La frase es exacta: el mismo ejecutable se vuelve a abrir como administrador para un encargo, y la línea 44 aclara que la app corre como el usuario | `CONTEXT.md:44`, `CONTEXT.md:104` |
| Al registro de cambios de la 0.1.0 le faltarían funciones | Es la primera versión y resume por secciones; no hay ningún cambio respecto a otra que falte | `CHANGELOG.md:28` |
| Auto-Kill podría cerrar procesos por una lectura de CPU falseada | Solo mira la memoria | `src/Timonel.Core/Processes/AutoKill.cs` |

## 7. Hipótesis por verificar

Sospechas razonables sin prueba suficiente. El detalle está en el archivo de cada área, en `trabajo/hallazgos/`.

| Hipótesis | Qué haría falta |
|---|---|
| El proceso elevado escribe `crash.log` en una carpeta del usuario, y un enlace podría desviar la escritura | Encontrar un fallo que se pueda provocar desde fuera en un modo elevado |
| El instalador elevado ejecuta .NET desde `{tmp}` y se ejecuta a sí mismo desde `%LocalAppData%` | Mirar permisos y carga de DLL con Process Monitor en una máquina desechable |
| winget elevado deja instaladores en el `TEMP` del usuario | Observarlo con el permiso único encendido |
| `DelTree` del desinstalador podría seguir una unión en `%LocalAppData%\Timonel` | Probarlo en una máquina desechable |
| Timonel abierto a mano como administrador: Limpieza podría borrar por una ruta cambiada, y el permiso único deja de ofrecerse | Decidir si ese uso se admite |
| Un nombre de programa con saltos de línea podría inyectar filas en Instalados | Una clave de desinstalación de prueba |
| Un proceso hijo de winget que retiene la salida dejaría a Timonel esperando | Un instalador que abra su programa al acabar |
| Una salida de winget que ya no sea una tabla se leería como «Todo está al día» | Una versión de winget que cambie el formato |
| Salir con un instalador en marcha: qué hace winget con la tubería rota | Probarlo con un programa de prueba |
| Una carpeta temporal leída a medias podría darse por abandonada | Provocarlo en una carpeta de prueba |
| Al reanudar tras suspender, Zombie Finder podría contar ese tiempo como inactividad | Suspender con la ventana a la vista |
| Una excepción en un `async void` podría no llegar a `crash.log` | Forzarla en una compilación de prueba |
| Un proceso que ya se está cerrando podría tomarse por «acceso denegado» y pedir permiso sin necesidad | Cerrar varias veces un programa con muchos hijos |
| Los `InfoBar` de resultado podrían no anunciarse, por tener `Visibility` enlazada a `IsOpen` | Probar con Narrador |
| Con el modo de examen de Narrador, las filas podrían cambiar bajo el cursor | Probar con Narrador |
| Una vista previa de .NET 11 haría creer al instalador que ya está | Una máquina con solo una vista previa |
| Al desinstalar con otra cuenta de administrador, quedarían los datos del usuario real | Probarlo con dos cuentas |
| El registro de cambios de la 0.2.0 cuenta mal qué provocaba el fallo de Conexiones | Reproducirlo con ratón y con teclado |

## 8. Re-auditoría

No aplica: es la primera. Todos los hallazgos son nuevos.

## 9. Línea base y herramientas

| Comprobación | Resultado |
|---|---|
| `verify.ps1 -Full` | Correcta en 253 s, código 0 |
| Compilación | 0 advertencias, 0 errores |
| Estilo y analizadores | Sin diferencias |
| Pruebas unitarias | 512 pasan, 0 fallan, 0 omitidas (5 s) |
| Pruebas de interfaz | 57 pasan, 0 fallan, 0 omitidas (cuatro grupos a la vez) |
| Dependencias vulnerables | Ninguna |
| Paquetes | `xunit` 2.9.3 obsoleto en favor de `xunit.v3`; `Microsoft.NET.Test.Sdk` 18.12.0 → 18.13.0 |
| Secretos en el historial | Ninguno (patrones propios sobre los 36 commits) |
| `measure.ps1 -Seconds 8` | 96,0 MB publicados; 924 ms hasta la ventana; de 71,4 a 103,7 MB según la sección; minimizada, 93,9 MB y 0,01 % de CPU |
| Cobertura | No se mide: el proyecto no tiene recolector |

Herramientas: .NET SDK 11.0.101, git 2.56.1, winget 1.30.320 (solo consultas), UI Automation de Windows. Las mediciones son de laboratorio, en el equipo de sobremesa (Ryzen 7 5800XT, 32 GB, 1920×1080 al 100 %).

## 10. Zonas no cubiertas

| Qué | Por qué | Qué haría falta |
|---|---|---|
| Todo lo que exige aceptar un permiso de administrador: servicios, cierre elevado, lote de winget y medir la red | Quedó fuera de lo acordado | La lista manual que propone P-08-P2 |
| La mitad elevada de P-02-01 | Exige una variable de usuario y aceptar un permiso | La prueba inocua descrita en el hallazgo, con permiso del usuario |
| Instalar en un Windows limpio, actualizar desde la 0.3.0 publicada, cortar una actualización y ARM64 | `installer/test.ps1` quedó fuera y no hay otras máquinas | Una máquina virtual desechable |
| Conexiones en pantalla | Se recorrió y se vio en el tema oscuro, pero sus capturas se borraron porque enseñaban direcciones reales | Datos de mentira para esa sección |
| Escala del 150 y 200 %, texto grande, alto contraste, ventana maximizada y Narrador | Cambian ajustes de Windows que no se acordaron, o necesitan a una persona escuchando | Una sesión manual corta |
| El equipo portátil (Ryzen 3, 7,2 GB) | La auditoría se hizo en el de sobremesa | `measure.ps1` y `trabajo/recorrido.ps1` allí |
| La cuenta y el repositorio en GitHub: verificación en dos pasos, protección de `main` | No se consultó GitHub | Revisarlo en la web |
| Secretos con una herramienta dedicada | `gitleaks` no está instalado y se acordó no instalarlo | Instalarlo; analiza en local |
| Legal (13) | Opcional y fuera del alcance | Incluirla, indicando la jurisdicción |

De las características de ISO/IEC 25010:2023, la compatibilidad con otras versiones de Windows (19041 y ARM64) y la seguridad de las personas (*safety*, que aquí no aplica) son las que no se han comprobado en ejecución.

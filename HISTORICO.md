# Timonel — Histórico

Tareas cerradas de la [hoja de ruta](ROADMAP.md) y registro de cada cierre. Solo se añade; no se reescribe.

## Registro

- 2026-12-28 · AUD-019 · **Cerrada.** La lectura se reintenta y, si no se puede, ese archivo no se vuelve a escribir hasta reabrir; un aviso lo dice en la ventana. Tres pruebas unitarias y una de interfaz con el archivo cogido; `verify.ps1 -Full` en verde.
- 2026-12-28 · AUD-021 · **Cerrada.** Dentro de los perfiles solo vale `%LocalAppData%\Temp`; fuera, ni raíces de unidad ni carpetas del usuario o de Windows. La fila y la confirmación enseñan la carpeta. 30 casos unitarios y la ruta comprobada en el diálogo; `verify.ps1 -Full` en verde.
- 2026-12-28 · AUD-006 · **Cerrada.** Los nombres y el arranque actual salen de Windows, no de `services.json`; lo que no cuadra no se ofrece; el diálogo enseña el nombre interno, y dejar deshabilitado un servicio se pregunta también al deshacer. Dos pruebas nuevas con un archivo falseado; `verify.ps1 -Full` en verde. Sin ver en pantalla: el diálogo, que necesita cambiar un servicio real.
- 2026-12-28 · AUD-018 · **Cerrada.** Lo elegido vive en `CleanupViewModel` y solo un análisis nuevo vuelve a marcar lo sugerido. Una prueba unitaria y otra de interfaz que desmarca, cambia de pestaña y de sección, vuelve y limpia; `verify.ps1 -Full` en verde.
- 2026-12-28 · AUD-017 · **Cerrada.** El límite se cambia con el interruptor apagado, y encenderlo enseña lo que ya lo supera y pregunta antes de guardar nada. Tres pruebas unitarias y dos de interfaz, una con un proceso de 300 MB; `verify.ps1 -Full` en verde y los diálogos vistos en captura.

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

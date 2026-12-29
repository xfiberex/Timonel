# Timonel — Histórico

Tareas cerradas de la [hoja de ruta](ROADMAP.md) y registro de cada cierre. Solo se añade; no se reescribe.

## Registro

- 2026-12-28 · AUD-019 · **Cerrada.** La lectura se reintenta y, si no se puede, ese archivo no se vuelve a escribir hasta reabrir; un aviso lo dice en la ventana. Tres pruebas unitarias y una de interfaz con el archivo cogido; `verify.ps1 -Full` en verde.

## Tier 2 · Medio

- [x] **AUD-019 · Un fallo momentáneo al leer un archivo de datos se toma por «no hay datos», y el siguiente guardado los borra**
  - **Área:** Arquitectura · **Severidad:** Medio · **Esfuerzo:** Bajo
  - **Ubicación:** `src/Timonel.Core/Storage/JsonFile.cs:28-31`
  - **Qué hacer:** reintentar la lectura unas pocas veces; si sigue fallando, que ese `JsonFile` se niegue a guardar durante la sesión (`SaveText` devuelve `false`) y la app lo diga. Con un archivo apartado a `.bad`, decir una vez que los ajustes se han restablecido.
  - **Criterio de aceptación:** prueba que abre el archivo con `FileShare.None`, llama a `Load`, lo suelta, llama a `Save` y comprueba que el contenido original sigue ahí.
  - **Depende de:** ninguna
  - **Origen:** auditoría 2026-12-28
  - **Cierre:** 2026-12-28

# Auditoría · Timonel · 2026-12-28

## 0. Alcance acordado

- **Commit auditado:** `bf3300397e91e318dcd3b081ce8db9e38ea80467` (rama `main`, árbol limpio), versión 0.3.0.
- **Alcance:** `repo`
- **Áreas incluidas:** 1 Código, 2 Seguridad, 3 Rendimiento, 5 Accesibilidad, 6 UI/UX, 7 Arquitectura, 8 QA, 9 Refactorización, 10 Redacción, 11 Documentación y 12 DevOps.
- **Áreas excluidas:** 4 SEO (no hay web), 14 IA (no integra modelos de lenguaje) y 13 Legal (opcional: no recoge datos y la licencia ya está decidida).
- **Zonas excluidas:** `bin/`, `obj/`, `installer/Output/` y el texto de la GPL.
- **Profundidad:** exhaustiva.
- **Verificación en ejecución:** 3, 5, 6 y 8. Con la app abierta se usó la compilación Debug con datos, registro y winget de mentira, en los dos temas, en español e inglés y en la ventana mínima; la memoria y los costes se midieron además en Release. Las demás áreas son solo estáticas, salvo comprobaciones sueltas que indica cada hallazgo.
- **Superficie:** 72 de 72 puntos de entrada revisados (`trabajo/superficie.md` y la matriz de `trabajo/hallazgos/02-seguridad.md`).
- **Muestreo:** no hubo en el código de producción. De las evidencias en pantalla, cada auditor miró una parte y lo dice en su archivo.
- **Modelos:** Sonnet 5.6 con esfuerzo `high` en 2 y 7; Sonnet 5.6 `medium` en 1, 3, 5, 6, 8 y 12; Haiku 5.5 `medium` en 9, 10 y 11. Haiku 5.5 `low` hizo la línea base y el inventario. La consolidación, las pruebas en pantalla y la severidad final son de la conversación principal (Opus 5.6). No hizo falta escalar ningún encargo; las dudas que escaló el área 9 las resolvió la conversación principal.
- **Muestreo de los Medio de Haiku:** 1 de 1 verificados, 0 descartados y 1 rebajado a Bajo (P-11-01). En 9 y 10 Haiku no propuso ningún Medio, así que no hubo qué muestrear. No se escaló ninguna área.
- **Supuestos:** app pública y gratuita para cualquier usuario de Windows 10 (19041) u 11. Se respetan las decisiones de `CONTEXT.md` y lo que `ROADMAP.md` deja fuera de alcance.

## 1. Resumen ejecutivo

**Veredicto de release:** con reservas

Timonel está en buen estado para llevar tres versiones. Compila sin advertencias, pasa 512 pruebas unitarias y 57 de interfaz, no tiene dependencias vulnerables ni secretos en el historial, y cumple casi todas las reglas que se ha puesto. No hay ningún hallazgo Crítico y hay un solo Alto.

La reserva es ese Alto: lo elevado es el mismo ejecutable de .NET, y .NET obedece variables que cualquier programa del usuario puede fijar. Todo lo que Timonel valida después de arrancar llega tarde. Dos líneas cierran dos de las vías, pero el hallazgo no se puede dar por resuelto hasta que lo elevado deje de depender del runtime de .NET.

El resto se reparte en tres grupos. **Pérdida de datos poco probable pero sin vuelta atrás:** un fallo de lectura que borra los ajustes, una carpeta temporal que no se comprueba y categorías que se vuelven a marcar solas. **Cosas que dejan de funcionar con el uso:** la memoria crece con cada visita, la lista de programas no se relee y winget puede dejar una página esperando para siempre. **Acceso:** los mensajes de estado no llegan al lector de pantalla y con la ventana estrecha hay botones que desaparecen.

Los 5 hallazgos más graves:

1. **P-02-01** · Un programa sin permisos puede ejecutar su código dentro del Timonel elevado.
2. **P-07-01** · Un fallo momentáneo al leer un archivo de datos acaba borrándolo.
3. **P-02-02** · «Deshacer cambios» puede cambiar un servicio distinto del que enseña.
4. **P-07-03** · «Archivos temporales» borra sin papelera lo que haya en la carpeta que diga `TEMP`.
5. **P-12-01** · Una actualización interrumpida deja sin app, y el instalador puede negarse a repararla.

## 2. Puntuación por área

| Área | Nota | Profundidad · modelo | Anterior | Δ | Verificación | Justificación |
|---|---|---|---|---|---|---|
| Código | 7,5 | exhaustiva · Sonnet medium | — | — | estática | 4 Medio y 5 Bajo, casi todos en leer la salida de winget |
| Seguridad | 7 | exhaustiva · Sonnet high | — | — | estática, con el Alto reproducido en parte | 1 Alto (tope de 7), 1 Medio y 7 Bajo |
| Rendimiento | 8,5 | exhaustiva · Sonnet medium | — | — | estática y ejecución | 2 Medio, la memoria que crece y la medición minimizada, y 5 Bajo |
| Accesibilidad | 7 | exhaustiva · Sonnet medium | — | — | estática y ejecución; sin Narrador | 5 Medio y 6 Bajo; ninguno impide completar una tarea |
| UI/UX | 6 | exhaustiva · Sonnet medium | — | — | estática y ejecución | 5 Medio y 15 Bajo, sobre todo en ventana estrecha y textos |
| Arquitectura | 7,5 | exhaustiva · Sonnet high | — | — | estática | 4 Medio de datos y esperas sin límite, y 7 Bajo |
| QA | 7 | exhaustiva · Sonnet medium | — | — | estática; suites ejecutadas | 5 Medio: reglas importantes sin prueba y falta de límites; 3 Bajo |
| Refactorización | 8 | exhaustiva · Haiku medium | — | — | estática | 18 Bajo de duplicación; sin código muerto |
| Redacción | 10 | exhaustiva · Haiku medium | — | — | estática | 2 Bajo; los dos idiomas dicen lo mismo |
| Documentación | 9 | exhaustiva · Haiku medium | — | — | estática | 9 Bajo; `CONTEXT.md` y el código casi siempre coinciden |
| DevOps | 8,5 | exhaustiva · Sonnet medium | — | — | estática | 2 Medio, en actualizar y en publicar, y 5 Bajo |

La nota resta por cada hallazgo abierto según la rúbrica; no mide la calidad percibida. En 9 y 6 pesan muchos detalles pequeños, no un problema de fondo.

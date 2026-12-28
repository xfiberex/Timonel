# Timonel

App WinUI 3 (C#, .NET 11) para gestionar un PC con Windows. Lee `CONTEXT.md` (arquitectura, reglas y decisiones) y
`ROADMAP.md` (fases y límites de coste) antes de cambiar nada.

- Documentación y comentarios, en español. Identificadores, en inglés. Textos de la interfaz, en los dos idiomas.
- `.\verify.ps1` antes de dar algo por hecho; `-Full` si toca la interfaz.
- Al cerrar una fase, ejecuta `tools\measure.ps1` y anota las cifras en `ROADMAP.md`.
- Lo que note el usuario se escribe en «Sin publicar» de `CHANGELOG.md` y en «Unreleased» de `CHANGELOG.en.md`.
- `release.ps1` publica: solo lo lanza el usuario. Con `-DryRun` no cambia nada.
- Los commits, en `main` y sin la línea `Co-Authored-By`.
- Los `.ps1` van con BOM: PowerShell 5.1 estropea los acentos sin él.

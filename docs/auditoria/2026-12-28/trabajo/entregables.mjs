// Lleva las tareas de trabajo/tareas.md a ROADMAP.md. Se puede repetir: sustituye lo que haya entre sus marcas.
import { readFileSync, writeFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
const work = dirname(fileURLToPath(import.meta.url)), root = join(work, '..', '..', '..', '..');
const path = join(root, 'ROADMAP.md'), raw = readFileSync(path, 'utf8'), eol = raw.includes('\r\n') ? '\r\n' : '\n';
let text = raw.replace(/\r\n/g, '\n');
const tasks = readFileSync(join(work, 'tareas.md'), 'utf8').replace(/\r\n/g, '\n').trim();
const start = '<!-- auditoria:inicio -->', end = '<!-- auditoria:fin -->';
const index = text.match(/<!-- indice:inicio -->[\s\S]*?<!-- indice:fin -->/)?.[0] ?? '<!-- indice:inicio -->\n<!-- indice:fin -->';
const block = `${start}\n## Tareas de la auditoría\n\nLas que salieron de la [auditoría del 2026-12-28](docs/auditoria/2026-12-28/INFORME.md), por gravedad. El porqué y la evidencia de cada una están\nallí, con el mismo ID. Al cerrar una, pasa a \`HISTORICO.md\` con su fecha y su commit.\n\n${index}\n\n${tasks}\n${end}\n`;
text = text.includes(start) ? text.replace(new RegExp(`${start}[\\s\\S]*${end}\\n`), () => block) : `${text.trimEnd()}\n\n${block}`;
writeFileSync(path, text.replace(/\n/g, eol));

// Pasa una tarea cerrada de ROADMAP.md a HISTORICO.md.
// Uso, desde la raíz: node docs/auditoria/2026-12-28/trabajo/cerrar.mjs AUD-019 "Qué se hizo y cómo se comprobó."
import { readFileSync, writeFileSync, existsSync } from 'node:fs';
const [, , id, what] = process.argv;
const date = new Date().toLocaleDateString('sv-SE'); // AAAA-MM-DD, en hora local
const read = p => readFileSync(p, 'utf8').replace(/\r\n/g, '\n'), write = (p, t) => writeFileSync(p, t.replace(/\n/g, '\r\n'));
if (!/^AUD-\d{3}$/.test(id ?? '') || !what) throw new Error('Faltan el ID o la descripción.');
let road = read('ROADMAP.md');
const block = road.match(new RegExp(`^- \\[ \\] \\*\\*${id} · [\\s\\S]*?(?=^- \\[|^## |^<!-- auditoria:fin)`, 'm'))?.[0];
if (!block) throw new Error(`${id} no está abierta en ROADMAP.md.`);
const tier = [...road.slice(0, road.indexOf(block)).matchAll(/^## (Tier \d · .+)$/gm)].at(-1)[1];
road = road.replace(block, () => '');
road = road.replace(new RegExp(`(^## ${tier}\\n\\n)(?=\\n*(## |<!--))`, 'm'), '$1Sin tareas abiertas.\n\n');
write('ROADMAP.md', road);
let past = existsSync('HISTORICO.md') ? read('HISTORICO.md')
  : '# Timonel — Histórico\n\nTareas cerradas de la [hoja de ruta](ROADMAP.md) y registro de cada cierre. Solo se añade; no se reescribe.\n\n## Registro\n';
past = past.replace(/(## Registro\n[\s\S]*?)(?=\n## Tier|$)/, (_, r) => `${r.trimEnd()}${r.trim() === '## Registro' ? '\n' : ''}\n- ${date} · ${id} · **Cerrada.** ${what}\n`);
const done = `${block.trimEnd().replace('- [ ]', '- [x]')}\n  - **Cierre:** ${date}\n`;
if (!past.includes(`## ${tier}`)) past = `${past.trimEnd()}\n\n## ${tier}\n\n${done}`;
else past = past.replace(new RegExp(`(## ${tier}\\n[\\s\\S]*?)(?=\\n## Tier|$)`), (_, s) => `${s.trimEnd()}\n${done}`);
write('HISTORICO.md', past);
console.log(`${id} → HISTORICO.md, ${tier}`);

// Consolidación (paso 1.4): lee trabajo/hallazgos/*.md, asigna los ID definitivos y escribe
//   - trabajo/mapa-ids.md: P-NN-n → AUD-NNN
//   - INFORME.md: trabajo/informe-inicio.md + hallazgos + trabajo/informe-final.md
//   - trabajo/tareas.md: las tareas del ROADMAP, por tier
// Uso, desde la raíz del proyecto: node docs/auditoria/2026-12-28/trabajo/consolidar.mjs
import { readFileSync, writeFileSync, readdirSync, existsSync } from 'node:fs';
import { join, dirname } from 'node:path';
import { fileURLToPath } from 'node:url';

const work = dirname(fileURLToPath(import.meta.url)), audit = dirname(work);
const areas = { '01': 'Código', '02': 'Seguridad', '03': 'Rendimiento', '05': 'Accesibilidad', '06': 'UI/UX', '07': 'Arquitectura', '08': 'QA', '09': 'Refactorización', '10': 'Redacción', '11': 'Documentación', '12': 'DevOps' };
// Decisiones de la consolidación: lo que se une a otro hallazgo, y los campos que cambian tras verificar.
const decisions = existsSync(join(work, 'decisiones.json')) ? JSON.parse(readFileSync(join(work, 'decisiones.json'), 'utf8')) : { unir: {}, cambiar: {}, descartar: {}, orden: [] };

const field = (text, name) => (text.match(new RegExp(`\\*\\*${name}:\\*\\*\\s*(.*?)(?=\\s·\\s\\*\\*|$)`, 'm')) ?? [])[1]?.trim() ?? '';
const word = s => (s.match(/^(Crítico|Alto|Medio|Bajo|Confirmado|Alta|Media)/) ?? [''])[0];

const items = [];
for (const file of readdirSync(join(work, 'hallazgos')).filter(f => f.endsWith('.md')).sort()) {
  const area = file.slice(0, 2);
  const text = readFileSync(join(work, 'hallazgos', file), 'utf8').replace(/\r/g, '');
  for (const block of text.split(/^(?=#{2,3} )/m)) {
    const head = block.match(/^### (P-\d\d-P?\d+) · (.*)/);
    if (!head) continue;
    const [, pid, title] = head;
    if (decisions.unir[pid] || decisions.descartar[pid]) continue;
    const change = decisions.cambiar[pid] ?? {};
    const body = block.slice(block.indexOf('\n') + 1).trim();
    const isProposal = /\*\*Tipo:\*\*\s*Propuesta/.test(body);
    items.push({
      pid, area, title: change.titulo ?? title.trim(), isProposal,
      severity: change.severidad ?? word(field(body, 'Severidad')),
      confidence: change.confianza ?? word(field(body, 'Confianza')),
      check: change.verificacion ?? field(body, 'Verificación').replace(/\s*\(.*\)/, ''),
      effort: change.esfuerzo ?? word(field(body, 'Esfuerzo')),
      gain: word(field(body, 'Retorno')),
      note: change.nota ?? '',
      body: body.split('\n').slice(1).join('\n').trim(),
    });
  }
}

const rank = { 'Crítico': 0, Alto: 1, Medio: 2, Bajo: 3 }, gain = { Alto: 0, Medio: 1, Bajo: 2 };
const tier = i => (i.isProposal ? 4 : rank[i.severity]);
items.sort((a, b) => tier(a) - tier(b) || (a.isProposal ? gain[a.gain] - gain[b.gain] : 0) || a.area.localeCompare(b.area) || a.pid.localeCompare(b.pid, 'es', { numeric: true }));
const ids = new Map(items.map((i, n) => [i.pid, `AUD-${String(n + 1).padStart(3, '0')}`]));
for (const [from, to] of Object.entries(decisions.unir)) ids.set(from, ids.get(to));
const translate = s => s
  .replace(/P-(\d\d)-(P?)0*(\d+)/g, (m, a, p, n) => ids.get(`P-${a}-${p}${p ? n : n.padStart(2, '0')}`) ?? (decisions.descartar[m] ? 'un hallazgo descartado' : m))
  .replace(/(^|[\s`(«])(Timonel(?:\.Core|\.Native)?\/)/g, '$1src/$2')
  .replace(/(^|[\s`(])(minima|claro|oscuro|ingles|dialogos)\/(\d\d|dialogo|recorrido)/g, '$1evidencias/$2/$3');

const heading = i => i.isProposal
  ? `**Área:** ${areas[i.area]} · **Tipo:** Propuesta · **Retorno:** ${i.gain} · **Esfuerzo:** ${i.effort}`
  : `**Área:** ${areas[i.area]} · **Severidad:** ${i.severity} · **Confianza:** ${i.confidence} · **Verificación:** ${i.check} · **Esfuerzo:** ${i.effort}`;

// Informe
let report = '';
for (const area of Object.keys(areas).sort()) {
  const mine = items.filter(i => i.area === area);
  if (!mine.length) continue;
  report += `\n### Área ${Number(area)} · ${areas[area]}\n`;
  for (const i of mine) {
    let body = translate(i.body);
    if (!i.isProposal && !/\*\*Estado:\*\*/.test(body)) body = body.replace(/^(\*\*Ubicación:\*\*.*)$/m, '$1\n**Estado:** nuevo');
    // Cada campo en su párrafo: sin línea en blanco, Markdown los junta.
    body = body.replace(/\n(?=\*\*(?:Estado|Problema|Impacto|Evidencia|Solución propuesta|Criterio de aceptación|Recorrido|Causa|Alternativa más barata):)/g, '  \n');
    report += `\n### ${ids.get(i.pid)} · ${translate(i.title)}\n${heading(i)}  \n${body}\n${i.note ? `\n**Verificación independiente:** ${translate(i.note)}\n` : ''}`;
  }
}

// Tareas
const plain = s => s.replace(/```[\s\S]*?```/g, '').replace(/\s*\n\s*(?:[-*]|\d+\.)\s+/g, ' ').replace(/\s*\n\s*/g, ' ').trim();
const section = (body, name) => (body.match(new RegExp(`\\*\\*${name}:\\*\\*([\\s\\S]*?)(?=\\n\\*\\*[A-ZÁÉÍÓÚ][^*\\n]*:\\*\\*|$)`)) ?? [])[1] ?? '';
const short = (s, max) => {
  if (s.length <= max) return s;
  const cut = s.slice(0, max), end = Math.max(cut.lastIndexOf('. '), cut.lastIndexOf('; '));
  return end > max * 0.4 ? cut.slice(0, end + 1).replace(/;$/, '.') : cut.slice(0, cut.lastIndexOf(' ')) + '…';
};
const names = ['Tier 0 · Crítico', 'Tier 1 · Alto', 'Tier 2 · Medio', 'Tier 3 · Bajo', 'Tier 4 · Propuestas'];
let tasks = '';
names.forEach((name, t) => {
  tasks += `\n## ${name}\n\n`;
  const mine = items.filter(i => tier(i) === t);
  if (!mine.length) tasks += 'Sin tareas abiertas.\n';
  for (const i of mine) {
    const body = translate(i.body), place = plain(section(body, 'Ubicación')).match(/`[^`]+:\d[^`]*`/)?.[0] ?? plain(section(body, 'Ubicación')).match(/`[^`]+`/)?.[0] ?? 'ver el informe';
    const what = plain(section(body, 'Solución propuesta')) || plain(section(body, 'Problema'));
    const done = plain(section(body, 'Criterio de aceptación'));
    const fields = i.isProposal ? `**Tipo:** Propuesta · **Retorno:** ${i.gain}` : `**Severidad:** ${i.severity}`;
    tasks += `- [ ] **${ids.get(i.pid)} · ${translate(i.title)}**\n  - **Área:** ${areas[i.area]} · ${fields} · **Esfuerzo:** ${i.effort}\n  - **Ubicación:** ${place}\n  - **Qué hacer:** ${short(what, 320)}\n${done ? `  - **Criterio de aceptación:** ${short(done, 260)}\n` : ''}  - **Depende de:** ${decisions.depende?.[i.pid] ? translate(decisions.depende[i.pid]) : 'ninguna'}\n  - **Origen:** auditoría 2026-12-28\n${(decisions.subtareas?.[i.pid] ?? []).map((s, n) => `  - [ ] **${ids.get(i.pid)}.${n + 1}** · ${translate(s)}\n`).join("")}`;
  }
});

writeFileSync(join(work, 'tareas.md'), tasks.trimStart());
writeFileSync(join(work, 'mapa-ids.md'), '# Equivalencia de ID provisionales y definitivos\n\n| Provisional | Definitivo | Severidad o retorno | Título |\n|---|---|---|---|\n'
  + items.map(i => `| ${i.pid} | ${ids.get(i.pid)} | ${i.isProposal ? `Propuesta · ${i.gain}` : i.severity} | ${i.title.replace(/\|/g, '\\|')} |`).join('\n') + '\n'
  + Object.entries(decisions.unir).map(([a, b]) => `| ${a} | ${ids.get(b)} | unido | |`).join('\n') + '\n');
const part = name => (existsSync(join(work, name)) ? translate(readFileSync(join(work, name), 'utf8')) : '');
writeFileSync(join(audit, 'INFORME.md'), `${part('informe-inicio.md').trimEnd()}\n\n## 3. Hallazgos\n${report}\n${part('informe-final.md')}`);

// Recuento y notas
const count = {};
for (const i of items) { const c = (count[areas[i.area]] ??= { 'Crítico': 0, Alto: 0, Medio: 0, Bajo: 0, P: 0 }); c[i.isProposal ? 'P' : i.severity]++; }
for (const [a, c] of Object.entries(count)) {
  let x = Math.max(0, 100 - 30 * c['Crítico'] - 15 * c.Alto - 5 * c.Medio - c.Bajo);
  if (c['Crítico']) x = Math.min(x, 40); if (c.Alto) x = Math.min(x, 70);
  console.log(a.padEnd(16), JSON.stringify(c), 'nota', Math.floor((x + 2) / 5) * 5 / 10);
}
console.log('total', items.length, '· sin severidad:', items.filter(i => !i.isProposal && !i.severity).map(i => i.pid).join(', ') || 'ninguno', '· sin esfuerzo:', items.filter(i => !i.effort).map(i => i.pid).join(', ') || 'ninguno');

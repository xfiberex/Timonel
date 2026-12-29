#!/usr/bin/env bash
# Recalcula el índice de ROADMAP.md con validar.sh y lo pega. Desde la raíz del proyecto.
v="C:/Users/User/.claude/plugins/cache/xfiberex-skills/revision/2.12.0/skills/auditoria/scripts/validar.sh"
bash "$v" docs/auditoria/2026-12-28 --sin-git --sin-json --indice > "${TMPDIR:-/tmp}/indice.txt"
node -e 'const fs=require("fs"),m=fs.readFileSync(process.argv[1],"utf8").match(/```markdown\n([\s\S]*?)```/)[1].trim();let r=fs.readFileSync("ROADMAP.md","utf8").replace(/\r\n/g,"\n");r=r.replace(/<!-- indice:inicio -->[\s\S]*?<!-- indice:fin -->/,()=>`<!-- indice:inicio -->\n${m}\n<!-- indice:fin -->`);fs.writeFileSync("ROADMAP.md",r.replace(/\n/g,"\r\n"))' "${TMPDIR:-/tmp}/indice.txt"
rm -f "${TMPDIR:-/tmp}/indice.txt"
bash "$v" docs/auditoria/2026-12-28 --sin-git --sin-json | grep -E 'ERROR|Resultado'

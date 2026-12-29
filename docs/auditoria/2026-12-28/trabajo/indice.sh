#!/usr/bin/env bash
# Recalcula el índice de ROADMAP.md con validar.sh y lo pega. Desde la raíz del proyecto.
v="C:/Users/User/.claude/plugins/cache/xfiberex-skills/revision/2.12.0/skills/auditoria/scripts/validar.sh"
out="$(bash "$v" --roadmap ROADMAP.md --historico HISTORY.md --sin-git --indice)"
OUT="$out" node -e 'const fs=require("fs"),m=process.env.OUT.match(/```markdown\n([\s\S]*?)```/)[1].trim();let r=fs.readFileSync("ROADMAP.md","utf8").replace(/\r\n/g,"\n");const link=r.match(/ · \*\*Último informe:\*\*[^\n]*/)?.[0]??"";r=r.replace(/<!-- indice:inicio -->[\s\S]*?<!-- indice:fin -->/,()=>`<!-- indice:inicio -->\n${m.includes("Último informe")?m:m.replace(/\n/,`${link}\n`)}\n<!-- indice:fin -->`);fs.writeFileSync("ROADMAP.md",r.replace(/\n/g,"\r\n"))'
bash "$v" --roadmap ROADMAP.md --historico HISTORY.md --sin-git | grep -E 'ERROR|Resultado'

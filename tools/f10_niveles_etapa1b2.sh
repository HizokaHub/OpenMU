#!/bin/bash
# Etapa 1b (termina el reparto vida/ritmo de los niveles 18-30 que quedaron a medias) + etapa 2 (calibrar cruces de los 29 niveles). 2026-12-02.
cd "$(dirname "$0")/.."
python -I -X utf8 -u tools/f10_ritmo.py ajustar --niveles 18,19,20,21,22,23,24,25,26,27,29,30 --duelos 60 > logs/f10_ritmo_niveles_b_20261202.log 2>&1
echo "ritmo b fin $?"
python -I -X utf8 - <<'PY'
import json
c=json.load(open('tools/f10_calibracion.json',encoding='utf-8'))
r=json.load(open('tools/f10_ritmo.json',encoding='utf-8'))
n=0
for nivel, v in r.items():
    if nivel in c and 'vida' in v and 'ritmo' in v:
        c[nivel]['vida']=v['vida']; c[nivel]['ritmo']=v['ritmo']; n+=1
open('tools/f10_calibracion.json','w',encoding='utf-8').write(json.dumps(c, indent=1, ensure_ascii=False))
print('niveles copiados', n)
PY
python -I -X utf8 tools/generar_tablas_f10.py | tail -1
dotnet build src/Startup/MUnique.OpenMU.Startup.csproj --nologo -v q 2>&1 | grep -E " error |Compilaci" | head -2
python -I -X utf8 -u tools/calibrar_rapido_f10.py "1 2 3 4 5 6 7 8 9 10 11 12 13 14 15 16 17 18 19 20 21 22 23 24 25 26 27 29 30" --duelos 24 --comprobar 40 > logs/f10_calibrar_niveles_20261202.log 2>&1
echo "etapa2 fin $?"
python -I -X utf8 tools/generar_tablas_f10.py | tail -1

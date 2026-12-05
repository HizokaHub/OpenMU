#!/bin/bash
# 2026-12-04: bono de la Elfa y del MG sobre vida + escudo -> recalibra el nivel 28 (reparto, cruces) y lo mide; deja el servidor normal.
cd "$(dirname "$0")/.."
cp tools/f10_calibracion.json logs/f10_calibracion_antes_pasivas_20261204.json
python -I -X utf8 -u tools/f10_ritmo.py ajustar --niveles 28 --duelos 60 > logs/f10_ritmo_nv28_pasivas2_20261204.log 2>&1
echo "ritmo fin $?"
python -I -X utf8 - <<'PY'
import json
c=json.load(open('tools/f10_calibracion.json',encoding='utf-8'))
r=json.load(open('tools/f10_ritmo.json',encoding='utf-8'))
n=0
for nivel, v in r.items():
    if nivel == '28' and nivel in c and 'vida' in v and 'ritmo' in v:
        c[nivel]['vida']=v['vida']; c[nivel]['ritmo']=v['ritmo']; n+=1
open('tools/f10_calibracion.json','w',encoding='utf-8').write(json.dumps(c, indent=1, ensure_ascii=False))
print('niveles copiados', n)
PY
python -I -X utf8 tools/generar_tablas_f10.py | tail -1
dotnet build src/Startup/MUnique.OpenMU.Startup.csproj --nologo -v q 2>&1 | grep -E " error |Compilaci" | head -2
python -I -X utf8 -u tools/calibrar_rapido_f10.py "28" --duelos 24 --comprobar 40 > logs/calibrar_cruces_nv28_pasivas2_20261204.log 2>&1
echo "calibrar fin $?"
python -I -X utf8 tools/generar_tablas_f10.py | tail -1
dotnet build src/Startup/MUnique.OpenMU.Startup.csproj --nologo -v q 2>&1 | grep -E " error |Compilaci" | head -2
python -I -X utf8 -u tools/medir_30_niveles_f10.py --niveles "28" --duelos 40 --tandas 2 --rehacer > logs/medir_nv28_pasivas2_20261204.log 2>&1
echo "medir fin $?"
powershell -NoProfile -File tools/iniciar-todo.ps1 | tail -3
echo "nivel28 fin"

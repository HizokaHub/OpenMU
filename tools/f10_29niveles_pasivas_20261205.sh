#!/bin/bash
# 2026-12-05: bono de Elfa y MG sobre vida + escudo -> recalibra los 29 niveles restantes (reparto, cruces) y mide los 30; deja el servidor normal.
cd "$(dirname "$0")/.."
NIVELES=$(python -I -c "print(','.join(str(n) for n in range(1,31) if n != 28))")
cp tools/f10_calibracion.json logs/f10_calibracion_antes_29niveles_20261205.json
python -I -X utf8 -u tools/f10_ritmo.py ajustar --niveles "$NIVELES" --duelos 60 > logs/f10_ritmo_29niveles_20261205.log 2>&1
echo "ritmo fin $?"
python -I -X utf8 - <<'PY'
import json
c=json.load(open('tools/f10_calibracion.json',encoding='utf-8'))
r=json.load(open('tools/f10_ritmo.json',encoding='utf-8'))
n=0
for nivel, v in r.items():
    if nivel != '28' and nivel in c and 'vida' in v and 'ritmo' in v:
        c[nivel]['vida']=v['vida']; c[nivel]['ritmo']=v['ritmo']; n+=1
open('tools/f10_calibracion.json','w',encoding='utf-8').write(json.dumps(c, indent=1, ensure_ascii=False))
print('niveles copiados', n)
PY
python -I -X utf8 tools/generar_tablas_f10.py | tail -1
dotnet build src/Startup/MUnique.OpenMU.Startup.csproj --nologo -v q 2>&1 | grep -E " error |Compilaci" | head -2
python -I -X utf8 -u tools/calibrar_rapido_f10.py "1 2 3 4 5 6 7 8 9 10 11 12 13 14 15 16 17 18 19 20 21 22 23 24 25 26 27 29 30" --duelos 24 --comprobar 40 > logs/f10_calibrar_29niveles_20261205.log 2>&1
echo "calibrar fin $?"
python -I -X utf8 tools/generar_tablas_f10.py | tail -1
dotnet build src/Startup/MUnique.OpenMU.Startup.csproj --nologo -v q 2>&1 | grep -E " error |Compilaci" | head -2
python -I -X utf8 -u tools/medir_30_niveles_f10.py --duelos 40 --tandas 2 --rehacer > logs/f10_medir_30_20261205.log 2>&1
echo "medir fin $?"
powershell -NoProfile -File tools/iniciar-todo.ps1 | tail -3
echo "29niveles fin"

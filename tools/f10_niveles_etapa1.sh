#!/bin/bash
# Etapa 1 de la calibracion de los 29 niveles restantes (2026-12-02): reparto vida/ritmo de cada nivel, copia a la calibracion, tablas y compilacion.
cd "$(dirname "$0")/.."
NIVELES=$(python -I -c "print(','.join(str(n) for n in range(1,31) if n != 28))")
cp tools/f10_calibracion.json logs/f10_calibracion_antes_niveles_20261202.json
python -I -X utf8 -u tools/f10_ritmo.py ajustar --niveles "$NIVELES" --duelos 60 > logs/f10_ritmo_niveles_20261202.log 2>&1
echo "ritmo fin $?"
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

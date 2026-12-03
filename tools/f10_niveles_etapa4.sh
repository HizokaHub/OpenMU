#!/bin/bash
# Etapa 4 (2026-12-03): recalibra los 6 niveles que fallaron en la medicion (2 8 14 15 21 24), compila y los vuelve a medir; al final deja el servidor normal.
cd "$(dirname "$0")/.."
cp tools/f10_calibracion.json logs/f10_calibracion_antes_etapa4_20261203.json
python -I -X utf8 -u tools/calibrar_rapido_f10.py "2 8 14 15 21 24" --duelos 24 --comprobar 40 > logs/f10_calibrar_6_20261203.log 2>&1
echo "calibrar fin $?"
python -I -X utf8 tools/generar_tablas_f10.py | tail -1
dotnet build src/Startup/MUnique.OpenMU.Startup.csproj --nologo -v q 2>&1 | grep -E " error |Compilaci" | head -2
python -I -X utf8 -u tools/medir_30_niveles_f10.py --niveles "2 8 14 15 21 24" --duelos 40 --tandas 2 --rehacer > logs/f10_medir_6_20261203.log 2>&1
echo "medir fin $?"
powershell -NoProfile -File tools/iniciar-todo.ps1 | tail -3
echo "etapa4 fin"

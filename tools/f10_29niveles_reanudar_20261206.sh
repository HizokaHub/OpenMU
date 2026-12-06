#!/bin/bash
# 2026-12-06: reanuda la recalibracion de los niveles 20-27, 29 y 30 (1-19 ya hechos el 2026-12-05), mide los 30 y deja el servidor normal.
cd "$(dirname "$0")/.."
powershell -NoProfile -ExecutionPolicy Bypass -File tools/iniciar-todo.ps1 -Parar -Forzar | tail -2
python -I -X utf8 -u tools/calibrar_rapido_f10.py "20 21 22 23 24 25 26 27 29 30" --duelos 24 --comprobar 40 > logs/f10_calibrar_29niveles_20261206.log 2>&1
echo "calibrar fin $?"
python -I -X utf8 tools/generar_tablas_f10.py | tail -1
dotnet build src/Startup/MUnique.OpenMU.Startup.csproj --nologo -v q 2>&1 | grep -E " error |Compilaci" | head -2
python -I -X utf8 -u tools/medir_30_niveles_f10.py --duelos 40 --tandas 2 --rehacer > logs/f10_medir_30_20261206.log 2>&1
echo "medir fin $?"
powershell -NoProfile -ExecutionPolicy Bypass -File tools/iniciar-todo.ps1 | tail -3
echo "29niveles fin"

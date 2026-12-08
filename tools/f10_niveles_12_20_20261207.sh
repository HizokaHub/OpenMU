#!/bin/bash
# 2026-12-07: recalibra los niveles 12 y 20 (FALLA en la medicion final), compila y los vuelve a medir; al final deja el servidor normal y el portal.
# Si calibrar, generar o compilar fallan no se mide, pero igual se vuelve a encender el servidor.
cd "$(dirname "$0")/.."
cp tools/f10_calibracion.json logs/f10_calibracion_antes_12_20_20261207.json

terminar() {
  # a un archivo y no por una tuberia: el servidor la heredaria y el script no terminaria
  powershell -NoProfile -ExecutionPolicy Bypass -File tools/iniciar-todo.ps1 > logs/f10_encender_12_20_20261207.log 2>&1
  echo "fin (codigo $1)"
  exit "$1"
}

python -I -X utf8 -u tools/calibrar_rapido_f10.py "12 20" --duelos 24 --comprobar 40 > logs/f10_calibrar_12_20_20261207.log 2>&1 || { echo "fallo la calibracion"; terminar 1; }
grep -q "DETENIDA" logs/f10_calibrar_12_20_20261207.log && { echo "calibracion detenida"; terminar 1; }
echo "calibrar fin"
python -I -X utf8 tools/generar_tablas_f10.py | tail -1 || terminar 1
dotnet build src/Startup/MUnique.OpenMU.Startup.csproj --nologo -v q > logs/f10_compilar_12_20_20261207.log 2>&1 || { echo "fallo la compilacion"; terminar 1; }
echo "compilar fin"
python -I -X utf8 -u tools/medir_30_niveles_f10.py --niveles "12 20" --duelos 40 --tandas 2 --rehacer > logs/f10_medir_12_20_20261207.log 2>&1 || { echo "fallo la medicion"; terminar 1; }
echo "medir fin"
terminar 0

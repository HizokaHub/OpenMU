#!/bin/bash
# Etapa 3 (2026-12-03): espera a que termine la etapa 2, compila las tablas nuevas y verifica los 30 niveles.
cd "$(dirname "$0")/.."
until grep -q "^etapa2 fin" logs/f10_niveles_etapa1b2_20261202.log 2>/dev/null; do sleep 30; done
sleep 20
dotnet build src/Startup/MUnique.OpenMU.Startup.csproj --nologo -v q 2>&1 | grep -E " error |Compilaci" | head -2
python -I -X utf8 -u tools/medir_30_niveles_f10.py --duelos 40 --tandas 2 --rehacer > logs/f10_medir_30_20261203.log 2>&1
echo "etapa3 fin $?"

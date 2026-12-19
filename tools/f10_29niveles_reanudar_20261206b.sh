#!/bin/bash
# 2026-12-06 (noche): reanuda la recalibracion en los niveles 26, 27, 29 y 30 (1-25 y 28 hechos), mide los 30 y deja el servidor normal.
# Detener: crear tools/f10_parar.flag (termina la tanda en curso, no sigue con la etapa siguiente y deja el servidor normal).
cd "$(dirname "$0")/.."
unset MOBA_DUEL_JOBS MOBA_F10   # los pone solo f10_servidor.py; el servidor normal del final no debe heredarlos
CAL=logs/f10_calibrar_26_30_20261206b.log
MED=logs/f10_medir_30_20261206b.log

normal() {
    powershell -NoProfile -ExecutionPolicy Bypass -File tools/iniciar-todo.ps1 -Parar -Forzar | tail -2
    # El servidor normal necesita internet (IP publica): si justo hay un corte, reintenta cada 2 min (hasta 6 h).
    # La salida va a un archivo y no a una tuberia: el servidor que arranca la heredaria y el script quedaria colgado.
    for _ in $(seq 1 180); do
        if powershell -NoProfile -ExecutionPolicy Bypass -File tools/iniciar-todo.ps1 > logs/f10_normal_20261206b.log 2>&1; then
            echo "$(date +%H:%M:%S) servidor normal y portal encendidos"
            return 0
        fi
        echo "$(date +%H:%M:%S) el servidor normal no arranco (ver logs/f10_normal_20261206b.log); reintento en 2 min"
        sleep 120
    done
    echo "$(date +%H:%M:%S) NO se pudo encender el servidor normal"
}
cortar() {
    echo "$(date +%H:%M:%S) CORTADO: $1"
    normal
    echo "reanudacion fin"
    exit 1
}

cp tools/f10_calibracion.json logs/f10_calibracion_antes_26_30_20261206b.json
echo "$(date +%H:%M:%S) calibrando 26 27 29 30"
python -I -X utf8 -u tools/calibrar_rapido_f10.py "26 27 29 30" --duelos 24 --comprobar 40 > "$CAL" 2>&1 || cortar "la calibracion fallo (ver $CAL)"
grep -q "DETENIDA" "$CAL" && cortar "calibracion detenida"
python -I -X utf8 tools/generar_tablas_f10.py | tail -1
echo "$(date +%H:%M:%S) compilando"
compilar() { dotnet build src/Startup/MUnique.OpenMU.Startup.csproj --nologo -v q "$@" > logs/f10_compilar_20261206b.log 2>&1; }
# si falla (por ejemplo sin internet al buscar paquetes), se repite sin restaurar, con los paquetes que ya estan en el PC
compilar || compilar --no-restore || cortar "no compilo (ver logs/f10_compilar_20261206b.log)"
echo "$(date +%H:%M:%S) midiendo los 30 niveles"
python -I -X utf8 -u tools/medir_30_niveles_f10.py --duelos 40 --tandas 2 --rehacer > "$MED" 2>&1 || cortar "la medicion fallo (ver $MED)"
grep -q "parada pedida" "$MED" && cortar "medicion detenida"
echo "$(date +%H:%M:%S) dejando el servidor normal"
normal
echo "reanudacion fin"

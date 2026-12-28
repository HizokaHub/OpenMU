"""Ordenes para los bots del servidor, sin cliente, chat ni raton.

  python bots.py "crear a testgmDl 0 180 125" "crear b testgmDk junto a" "usar a 65 b 2"
  python bots.py < guion.txt

Ordenes: crear <bot> <personaje de testgm> <mapa x y | junto nombre>, mover, fuera <bot|todos>, grupo <bot> <bot|GM>,
salir <bot>, curar <nombre>, estado [nombres], skills <bot>, usar <bot> <habilidad> <objetivo> [veces] [ms],
pelea <botA> <hab> <botB> <hab> [s], esperar <ms>.
"""
import sys
import time
from pathlib import Path

CARPETA = Path(__file__).resolve().parents[2] / "src" / "Startup" / "bin" / "Release" / "bots"


def enviar(lineas, limite_s=180):
    CARPETA.mkdir(exist_ok=True)
    base = CARPETA / f"{time.time_ns()}"
    temporal, orden, resp = base.with_suffix(".parte"), base.with_suffix(".orden"), base.with_suffix(".resp")
    temporal.write_text("\n".join(lineas) + "\n", encoding="utf-8")
    temporal.rename(orden)
    fin = time.time() + limite_s
    while time.time() < fin:
        if resp.exists():
            try:
                texto = resp.read_text(encoding="utf-8")
            except PermissionError:
                time.sleep(0.2)  # the server is still writing it
                continue
            resp.unlink()
            return texto
        time.sleep(0.05)
    orden.unlink(missing_ok=True)
    sys.exit("El servidor no contesto (¿esta arriba y compilado con el control de bots?).")


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    print(enviar(sys.argv[1:] or [l for l in sys.stdin.read().splitlines() if l.strip()]), end="")

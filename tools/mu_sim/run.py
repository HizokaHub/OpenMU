#!/usr/bin/env python3
"""Simulador del MU normal. Un solo comando:

    python tools/mu_sim/run.py              # todas las comparaciones (unos minutos)
    python tools/mu_sim/run.py --rapido     # una prueba corta
    python tools/mu_sim/run.py --solo base --set eventos.extra.nivel=mucho

Escribe tools/mu_sim/resultados/tablas.md y resumen.json.
"""
import argparse
import json
import os
import sys
import time
from multiprocessing import Pool

AQUI = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, AQUI)

from sim.config import aplicar, cargar, leer_valor  # noqa: E402
from sim.escenarios import ESCENARIOS  # noqa: E402
from sim.informe import escribir_tablas  # noqa: E402
from sim.mundo import Mundo  # noqa: E402
from sim.resumen import promediar, resumir  # noqa: E402


def correr(tarea):
    nombre, cambios, semilla = tarea
    config = cargar(cambios)
    return nombre, resumir(Mundo(config, semilla).simular(), config)


def main():
    analizador = argparse.ArgumentParser(description="Simulador del MU normal")
    analizador.add_argument("--rapido", action="store_true", help="60 días, 1 semilla, solo el caso base")
    analizador.add_argument("--solo", nargs="*", help="nombres de escenarios a correr")
    analizador.add_argument("--set", nargs="*", default=[], metavar="clave=valor", help="cambia valores de config.toml")
    analizador.add_argument("--semillas", type=int, help="cuántas repeticiones por escenario")
    analizador.add_argument("--dias", type=int)
    analizador.add_argument("--procesos", type=int, default=max(1, (os.cpu_count() or 2) - 1))
    analizador.add_argument("--salida", default=os.path.join(AQUI, "resultados"))
    args = analizador.parse_args()

    extra = {k: leer_valor(v) for k, v in (a.split("=", 1) for a in args.set)}
    base = aplicar(cargar(), extra)
    semillas = base["simulacion"]["semillas"]
    if args.semillas:
        semillas = list(range(1, args.semillas + 1))
    elegidos = args.solo or list(ESCENARIOS)
    if args.rapido:
        semillas, elegidos = semillas[:1], args.solo or ["base"]
        extra.setdefault("simulacion.dias", 60)
    if args.dias:
        extra["simulacion.dias"] = args.dias
    desconocidos = [n for n in elegidos if n not in ESCENARIOS]
    if desconocidos:
        analizador.error(f"escenarios desconocidos: {desconocidos}. Hay: {list(ESCENARIOS)}")

    tareas = [(n, {**ESCENARIOS[n], **extra}, s) for n in elegidos for s in semillas]
    # los de 200 jugadores tardan el doble: primero los pesados
    tareas.sort(key=lambda t: -t[1].get("simulacion.jugadores", 100))
    print(f"{len(tareas)} corridas en {args.procesos} procesos…", flush=True)
    inicio = time.time()
    por_escenario = {n: [] for n in elegidos}
    with Pool(args.procesos) as grupo:
        for i, (nombre, resumen) in enumerate(grupo.imap_unordered(correr, tareas), 1):
            por_escenario[nombre].append(resumen)
            if i % 6 == 0 or i == len(tareas):
                print(f"  {i}/{len(tareas)} ({time.time() - inicio:.0f} s)", flush=True)

    datos = {n: promediar(r) for n, r in por_escenario.items()}
    os.makedirs(args.salida, exist_ok=True)
    with open(os.path.join(args.salida, "resumen.json"), "w", encoding="utf-8") as f:
        json.dump(datos, f, ensure_ascii=False, indent=1, sort_keys=True)
    ruta = os.path.join(args.salida, "tablas.md")
    escribir_tablas(ruta, datos, semillas)
    print(f"Listo en {time.time() - inicio:.0f} s. Tablas: {ruta}")


if __name__ == "__main__":
    main()

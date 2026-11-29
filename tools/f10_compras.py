"""Que compra cada raza con el oro de cada nivel, ahora y antes de la correccion del pago pasivo (2026-11-29), y cuanto cuesta tenerlo todo.
Usa los duelos sin cliente solo para que el bot compre (1 duelo espejo por raza y nivel) y lee las lineas [MOBA-BUILD] del registro. No mide balance.
El oro de "antes" es el del perfil promedio de MobaGoldEconomyReport.PassiveFix con el pasivo a 1/3 (niveles 1 a 22: con ese pago no se llegaba mas alla en 60 min).
Guarda tools/f10_compras.json y la tabla tools/f10_compras.txt. No usa mouse ni teclado; apaga el servidor normal.
Cada compra tarda unos 50 s; es reanudable y --niveles=5,10,15 mide solo esos.
Uso: python -I -X utf8 -u tools/f10_compras.py [--niveles=5,10,15] [--solo-informe]"""
import json, re, sys, time
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import f10_servidor as servidor

AQUI = Path(__file__).resolve().parent
DATOS = AQUI / "f10_compras.json"
TABLA = AQUI / "f10_compras.txt"
ORO_ANTES = [0, 1131, 2277, 3435, 4643, 5830, 7103, 8353, 9655, 10972, 12304, 13688, 15088, 16503, 17973, 19419, 20920, 22478, 24053, 25643, 27249, 28872]
ORO_SOBRADO = 10_000_000      # para ver cuanto cuesta tenerlo todo
RUNS_POR_ARRANQUE = 20
LINEA = re.compile(r'\[MOBA-BUILD\] level (\d+) class "?([^"]+?)"?: gold (\d+), unspent (\d+), maxHP \d+,(?: damage taken x[\d.]+,)? two weapons \w+, (\d+) pieces: "?(.*?)"?\s*$', re.M)
SLOTS_PET = {"8", *[str(s) for s in range(14, 30)]}


def cargar():
    return json.loads(DATOS.read_text(encoding="utf-8")) if DATOS.exists() else {}


def piezas(texto):
    """slot -> (nombre, precio)."""
    salida = {}
    for parte in texto.split(" | "):
        m = re.match(r"\s*(\d+):(.+) (\d+)\s*$", parte)
        if m:
            salida[m.group(1)] = (m.group(2), int(m.group(3)))
    return salida


def medir():
    datos = cargar()
    trabajos = [("ahora", n, None) for n in range(1, 31)] + [("antes", n, ORO_ANTES[n - 1]) for n in range(1, len(ORO_ANTES) + 1)] + [("todo", 30, ORO_SOBRADO)]
    elegidos = next((a.split("=")[1] for a in sys.argv if a.startswith("--niveles=")), None)
    if elegidos:
        trabajos = [t for t in trabajos if t[0] == "todo" or str(t[1]) in elegidos.split(",")]
    pendientes = [t for t in trabajos if f"{t[0]}:{t[1]}" not in datos]
    pendientes.sort(key=lambda t: t[0] != "todo")   # primero lo que cuesta tenerlo todo
    for i, (nombre, nivel, oro) in enumerate(pendientes):
        if i % RUNS_POR_ARRANQUE == 0:
            servidor.arrancar()
        antes = ["/mobaf10 sonda no", f"/mobaf10 oro {'no' if oro is None else oro}"]
        registro = servidor.mandar([*antes, f"/mobaduel espejo 1 real 60 {nivel}"], limite_s=600)
        clases = {}
        for m in LINEA.finditer(registro):
            if int(m.group(1)) == nivel:
                clases[m.group(2)] = {"oro": int(m.group(3)), "sobra": int(m.group(4)), "piezas": piezas(m.group(6))}
        if len(clases) < 7:
            servidor.avisar(f"AVISO {nombre} nivel {nivel}: solo {len(clases)} de 7 razas en el registro")
        if clases:
            datos[f"{nombre}:{nivel}"] = clases
            DATOS.write_text(json.dumps(datos, indent=1, ensure_ascii=False), encoding="utf-8")
        servidor.avisar(f"[{i + 1}/{len(pendientes)}] compras {nombre} nivel {nivel}: {len(clases)} razas")


def informe():
    datos = cargar()
    lineas = ["COMPRAS POR NIVEL: antes (pasivo a 1/3) contra ahora. Mascotas = montura de la ranura de mascota y mascotas de la mochila.", ""]
    for nivel in range(1, len(ORO_ANTES) + 1):
        a, n = datos.get(f"antes:{nivel}"), datos.get(f"ahora:{nivel}")
        if not a or not n:
            continue
        lineas.append(f"Nivel {nivel}: oro antes {next(iter(a.values()))['oro']:,} | ahora {next(iter(n.values()))['oro']:,}")
        for clase in sorted(n):
            if clase not in a:
                continue
            pa, pn = a[clase]["piezas"], n[clase]["piezas"]
            mascotas_a = [v[0] for k, v in pa.items() if k in SLOTS_PET]
            mascotas_n = [v[0] for k, v in pn.items() if k in SLOTS_PET]
            nombres_a, nombres_n = {v[0] for v in pa.values()}, {v[0] for v in pn.values()}
            solo_antes = sorted(nombres_a - nombres_n)
            solo_ahora = sorted(nombres_n - nombres_a)
            lineas.append(f"  {clase:16} piezas {len(pa):>2} -> {len(pn):>2} | mascotas {len(mascotas_a)} -> {len(mascotas_n)} | sobra {a[clase]['sobra']:>5} -> {n[clase]['sobra']:>5}"
                          + (f" | antes ademas: {', '.join(solo_antes)}" if solo_antes else "") + (f" | ahora ademas: {', '.join(solo_ahora)}" if solo_ahora else ""))
    lineas += ["", "AHORA, nivel por nivel: piezas y mascotas (promedio de las 7 razas) y oro sin gastar"]
    for nivel in range(1, 31):
        n = datos.get(f"ahora:{nivel}")
        if n:
            lineas.append(f"  nivel {nivel:>2}: oro {next(iter(n.values()))['oro']:>6} | piezas {sum(len(c['piezas']) for c in n.values()) / len(n):4.1f} | "
                          f"mascotas {sum(sum(k in SLOTS_PET for k in c['piezas']) for c in n.values()) / len(n):4.1f} | sin gastar {sum(c['sobra'] for c in n.values()) / len(n):6.0f}")
    todo, treinta = datos.get("todo:30"), datos.get("ahora:30")
    if todo and treinta:
        lineas += ["", "TENERLO TODO (comprando nivel de calidad por nivel, como el bot, con reventa al 70 %) y lo que se tiene al llegar al nivel 30"]
        for clase, c in sorted(todo.items()):
            costo = c["oro"] - c["sobra"]
            tiene = treinta[clase]
            lineas.append(f"  {clase:16} todo cuesta {costo:>6,} | al nivel 30 tiene {tiene['oro']:,}: faltan {costo - tiene['oro'] + tiene['sobra']:>6,} aprox. | "
                          f"piezas {len(tiene['piezas'])} de {len(c['piezas'])}")
    TABLA.write_text("\n".join(lineas) + "\n", encoding="utf-8")
    print("\n".join(lineas))


def main():
    if "--solo-informe" not in sys.argv:
        inicio = time.time()
        try:
            medir()
        finally:
            servidor.parar()
        servidor.avisar(f"FIN compras en {(time.time() - inicio) / 60:.1f} min")
    informe()


if __name__ == "__main__":
    main()

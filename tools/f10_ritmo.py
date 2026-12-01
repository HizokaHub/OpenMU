"""Reparto dano/vida por raza ("ritmo", aprobado el 2026-11-29): busca, con duelos ESPEJO, la vida de cada nivel y el ritmo de cada raza para que las
peleas duren lo que pide la meta. Cada raza pega e^-s veces y tiene e^+s veces de vida (mismo producto); en el cruce A contra B la duracion se multiplica por
e^(sA+sB). La parte comun de las 7 razas va a la vida del nivel (hpk) y el ritmo queda con promedio cero. La fuerza psi no cambia cuanto dura un espejo, asi que
el ritmo se puede fijar antes de calibrarla.

Fases:
  ajustar     itera hasta que cada espejo dure entre --aceptar segundos (o se acaben las pasadas). Guarda en tools/f10_ritmo.json.
  invarianza  corre los 21 cruces con el ritmo ajustado y sin el (misma vida de nivel): cuanto cambia quien gana por lo que no sigue la regla (pociones, curas,
              mana, danos planos).
No usa mouse ni teclado; apaga el servidor normal.
Uso: python -I -X utf8 -u tools/f10_ritmo.py ajustar|invarianza [--niveles 8,18,28] [--duelos 60] [--pasadas 6]"""
import argparse, json, math, statistics as st, sys, time
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import calibrar_rapido_f10 as base
import f10_servidor as servidor

AQUI = Path(__file__).resolve().parent
DATOS = AQUI / "f10_ritmo.json"
CLASES = base.CLASES
NOM, FAM = base.NOM, base.FAM
# las 4 skills con que pelea cada raza en los duelos (la regla: usar las 4 y repetir alguna)
SKILLS = {3: [38, 39, 3, 9], 6: [43, 41, 42, 22], 11: [24, 51, 235, 52], 12: [237, 236, 3, 14], 16: [61, 66, 65, 78], 20: [225, 224, 223, 230],
          24: [265, 264, 263, 270]}
AMORTIGUAR = 0.8            # con pociones y curas la duracion crece mas que lo que dice la cuenta lineal: el paso va corto
PASO_MAXIMO = 0.45


def cargar():
    return json.loads(DATOS.read_text(encoding="utf-8")) if DATOS.exists() else {}


def guardar(datos):
    DATOS.write_text(json.dumps(datos, indent=1, ensure_ascii=False), encoding="utf-8")


def tabla_de(nivel, previo=None):
    tabla = base.Nivel(nivel, argparse.Namespace(manos="escudo"))
    if previo:
        tabla.ritmo = {int(c): v for c, v in previo["ritmo"].items()}
        tabla.vida = previo["vida"]
    return tabla


def regla(informe):
    """Por raza en su espejo: duracion media y mediana, parte de los duelos en que usa las 4 skills y en que ademas repite alguna."""
    salida = {}
    for par in json.load(open(informe, encoding="utf-8"))["pairs"]:
        clase = par["a"]
        filas = [(d[lado]["casts"], d["seconds"]) for d in par["duels"] for lado in ("aX", "bX")]
        # el Blade Knight con Rush (638) lo usa en el lugar del Cyclone (22)
        veces = lambda c, s: c.get(str(s), 0) + (c.get("638", 0) if s == 22 else 0)
        usadas = [sum(1 for s in SKILLS[clase] if veces(c, s) > 0) for c, _ in filas]
        totales = [sum(veces(c, s) for s in SKILLS[clase]) for c, _ in filas]
        salida[clase] = {"segundos": st.mean(s for _, s in filas), "mediana": st.median(s for _, s in filas),
                         "usan4": sum(u == 4 for u in usadas) / len(filas),
                         "repiten": sum(u == 4 and t > 4 for u, t in zip(usadas, totales)) / len(filas),
                         "sin_ganador": sum(d["winner"] not in ("a", "b") for d in par["duels"])}
    return salida


def ajustar(niveles, duelos, pasadas, meta, aceptar):
    datos = cargar()
    estado = {n: tabla_de(n, datos.get(str(n))) for n in niveles}
    listos = set()
    servidor.arrancar()
    for pasada in range(1, pasadas + 1):
        for nivel in niveles:
            if nivel in listos:
                continue
            tabla = estado[nivel]
            antes = ["/mobaf10 sonda no", *tabla.comandos([])]
            informe, retraso = servidor.duelos("espejo", duelos, nivel, antes=antes, paralelo=60)
            r = regla(informe)
            datos[str(nivel)] = {"vida": round(tabla.vida, 4), "ritmo": {str(c): round(v, 4) for c, v in tabla.ritmo.items()}, "pasada": pasada,
                                 "medido": {NOM[c]: {k: round(v, 3) for k, v in r[c].items()} for c in CLASES}, "retraso_ms": retraso, "informe": Path(informe).name}
            guardar(datos)
            fuera = [c for c in CLASES if not aceptar[0] <= r[c]["segundos"] <= aceptar[1]]
            servidor.avisar(f"nivel {nivel} pasada {pasada} (vida x{tabla.vida:.2f}): " + "  ".join(
                f"{NOM[c]} {r[c]['segundos']:.1f}s s={tabla.ritmo[c]:+.2f} repite {r[c]['repiten']:.0%}" for c in CLASES) + f" | fuera: {len(fuera)} | retraso {retraso} ms")
            if retraso is None or retraso > base.RETRASO_MAX_MS:
                servidor.avisar(f"AVISO nivel {nivel}: servidor atrasado o sin dato ({retraso} ms): esta medida no es fiable y no se usa para ajustar")
                continue
            if not fuera:
                listos.add(nivel)
                continue
            if pasada == pasadas:
                continue   # lo guardado es lo que se midio: no se deja un valor sin probar
            pasos = {c: max(-PASO_MAXIMO, min(PASO_MAXIMO, AMORTIGUAR * 0.5 * math.log(meta / r[c]["segundos"]))) for c in CLASES}
            comun = st.mean(pasos.values())
            tabla.vida = max(0.15, min(8.0, tabla.vida * math.exp(2 * comun)))
            for c in CLASES:
                tabla.ritmo[c] = max(-1.5, min(1.5, tabla.ritmo[c] + pasos[c] - comun))
        if len(listos) == len(niveles):
            break
    servidor.avisar(f"ritmo: niveles dentro de {aceptar[0]}-{aceptar[1]} s: {sorted(listos)} de {niveles}")


def invarianza(niveles, duelos):
    datos = cargar()
    servidor.arrancar()
    for nivel in niveles:
        if str(nivel) not in datos:
            servidor.avisar(f"nivel {nivel}: sin ritmo ajustado, se salta")
            continue
        resultado = {}
        for nombre, con_ritmo in (("con", True), ("sin", False)):
            tabla = tabla_de(nivel, datos[str(nivel)])
            if not con_ritmo:
                tabla.ritmo = {c: 0.0 for c in CLASES}
            texto = ",".join(f"{base.ALIAS[a]}-{base.ALIAS[b]}" for a, b in base.CRUCES)
            informe, retraso = servidor.duelos(texto, duelos, nivel, antes=["/mobaf10 sonda no", *tabla.comandos(base.CRUCES)], paralelo=60)
            cruces, duracion = base.analizar(informe)
            resultado[nombre] = {"informe": Path(informe).name, "duracion": round(duracion, 1), "retraso_ms": retraso,
                                 "cruces": {f"{NOM[a]}-{NOM[b]}": [round(v, 3) for v in cruces[(a, b)]] for a, b in base.CRUCES}}
            servidor.avisar(f"invarianza nivel {nivel} {nombre} ritmo: {duracion:.1f} s | retraso {retraso} ms")
        cambios = {k: resultado["con"]["cruces"][k][1] - resultado["sin"]["cruces"][k][1] for k in resultado["con"]["cruces"]}
        margen = [resultado["con"]["cruces"][k][0] - resultado["sin"]["cruces"][k][0] for k in cambios]
        peores = sorted(cambios, key=lambda k: -abs(cambios[k]))[:5]
        servidor.avisar(f"invarianza nivel {nivel}: cambio de victorias por el ritmo, medio {st.mean(abs(v) for v in cambios.values()):.1%}, "
                        f"margen de vida RMS {math.sqrt(st.mean(m * m for m in margen)):.3f} | mayores: " + ", ".join(f"{k} {cambios[k]:+.0%}" for k in peores))
        datos[str(nivel)]["invarianza"] = resultado
        guardar(datos)


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("fase", choices=["ajustar", "invarianza"])
    ap.add_argument("--niveles", default="8,18,28")
    ap.add_argument("--duelos", type=int, default=60)
    ap.add_argument("--pasadas", type=int, default=6)
    ap.add_argument("--meta", type=float, default=21.0)
    ap.add_argument("--aceptar", default="18,25", help="segundos entre los que se da por bueno un espejo (la meta de los cruces es 15 a 30 s y suelen durar menos que los espejos)")
    args = ap.parse_args()
    niveles = [int(n) for n in args.niveles.split(",")]
    inicio = time.time()
    try:
        if args.fase == "ajustar":
            ajustar(niveles, args.duelos, args.pasadas, args.meta, tuple(float(x) for x in args.aceptar.split(",")))
        else:
            invarianza(niveles, args.duelos)
    finally:
        servidor.parar()
    servidor.avisar(f"FIN {args.fase} en {(time.time() - inicio) / 60:.1f} min")


if __name__ == "__main__":
    main()

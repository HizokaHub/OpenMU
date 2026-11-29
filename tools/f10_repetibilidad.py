"""Prueba de repetibilidad de los duelos: los mismos cruces, varias tandas con reinicio del servidor entre cada una (la ultima con la mitad de duelos a la vez,
para cambiar la carga del PC). Antes acerca cada cruce al 50 % con tandas cortas (un cruce cargado sale igual aunque haya ruido) y luego repite con ese valor
fijo. Aprueba si las victorias y el margen de vida difieren solo por azar (chi cuadrado de homogeneidad, p > 0,01) y los golpes por segundo de cada lado no se
mueven mas de 3 %. Correrla despues de tocar cualquier regla de tiempos y antes de calibrar. No usa mouse ni teclado; apaga el servidor normal.
Uso: python -I -X utf8 tools/f10_repetibilidad.py [cruce@nivel ...] [--tandas 4] [--duelos 100] [--sin-centrar]"""
import argparse, json, statistics as st, sys, time
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import f10_ritmo as ritmo
import f10_servidor as servidor

CASOS = ["bk-dl@18", "gm-bk@1", "bk-dl@8", "mg-dl@11", "bk-rf@23"]   # los que cambiaban de una tanda a otra el 2026-11-28
CORTE_CHI = {1: 6.63, 2: 9.21, 3: 11.34, 4: 13.28, 5: 15.09, 6: 16.81, 7: 18.48}   # p = 0,01
TOPE_RITMO = 0.03
NUMEROS = {"gm": 3, "bk": 6, "he": 11, "mg": 12, "dl": 16, "sum": 20, "rf": 24}


def medir(informe, cruce):
    a, b = (NUMEROS[x] for x in cruce.split("-"))
    datos = json.load(open(informe, encoding="utf-8"))
    par = next(p for p in datos["pairs"] if {p["a"], p["b"]} == {a, b})
    lado_a, lado_b = ("aX", "bX") if par["a"] == a else ("bX", "aX")
    gana_a = "a" if par["a"] == a else "b"
    filas = par["duels"]
    segundos = sum(f["seconds"] for f in filas)
    margen = [f["aLeft" if gana_a == "a" else "bLeft"] if f["winner"] == gana_a else -f["bLeft" if gana_a == "a" else "aLeft"] if f["winner"] in ("a", "b") else 0.0 for f in filas]
    m = {"n": len(filas),
         "margen": st.mean(margen), "error_margen": st.stdev(margen) / len(margen) ** 0.5 if len(margen) > 1 else 0.0,
         "gana": sum(1.0 if f["winner"] == gana_a else 0.5 if f["winner"] == "draw" else 0.0 for f in filas) / len(filas),
         "dura": segundos / len(filas)}
    for nombre, lado in (("a", lado_a), ("b", lado_b)):
        cad = [sum(f[lado]["cadence"][i] for f in filas) for i in range(5)]
        m[f"ritmo_{nombre}"] = cad[2] / segundos
        m[f"sin_skill_{nombre}"] = sum(f[lado]["hits"].get("0", [0])[0] for f in filas) / segundos
        m[f"factor_{nombre}"] = cad[0] / max(1, cad[1])
        m[f"atraso_{nombre}"] = cad[3] / max(1, cad[2])
        m[f"perdidos_{nombre}"] = cad[4] / max(1, cad[2])
    return m


def chi(tandas):
    total = sum(t["n"] for t in tandas)
    p = sum(t["gana"] * t["n"] for t in tandas) / total
    if p <= 0 or p >= 1:
        return 0.0
    return sum((t["gana"] - p) ** 2 * t["n"] / (p * (1 - p)) for t in tandas)


def chi_margen(tandas):
    pesos = [1 / max(t["error_margen"], 0.01) ** 2 for t in tandas]
    media = sum(w * t["margen"] for w, t in zip(pesos, tandas)) / sum(pesos)
    return sum(w * (t["margen"] - media) ** 2 for w, t in zip(pesos, tandas))


def ritmo_en(nivel, datos):
    """Vida del nivel y reparto por raza de f10_ritmo.json; entre dos niveles ajustados se interpola y fuera de ellos vale el mas cercano."""
    anclas = sorted(int(n) for n in datos)
    if not anclas:
        raise servidor.Detenida("tools/f10_ritmo.json no tiene niveles ajustados (correr f10_ritmo.py ajustar)")
    abajo = max((n for n in anclas if n <= nivel), default=anclas[0])
    arriba = min((n for n in anclas if n >= nivel), default=anclas[-1])
    t = 0.0 if arriba == abajo else (nivel - abajo) / (arriba - abajo)
    x, y = datos[str(abajo)], datos[str(arriba)]
    return {"vida": x["vida"] + t * (y["vida"] - x["vida"]),
            "ritmo": {c: v + t * (y["ritmo"][c] - v) for c, v in x["ritmo"].items()}}


def tabla_de(nivel):
    """Las tablas del nivel con la vida y el reparto medidos (las compiladas todavia no los traen)."""
    return ritmo.tabla_de(nivel, ritmo_en(nivel, ritmo.cargar()))


def centrar(cruce, nivel):
    """Mueve el ajuste del cruce hasta que el primero gane entre 35 y 65 % (o se acaben los intentos). Devuelve los comandos /mobaf10 que dejan ese valor."""
    a, b = (NUMEROS[x] for x in cruce.split("-"))
    tabla = tabla_de(nivel)
    bajo = alto = None   # ajustes que dejaron al primero bajo 35 % y sobre 65 %: sus victorias suben con el ajuste
    for intento in range(1, 15):
        comandos = tabla.comandos([(a, b)])
        informe, _ = servidor.duelos(cruce, 40, nivel, antes=comandos)
        gana = medir(informe, cruce)["gana"]
        x = tabla.x[(a, b)]
        servidor.avisar(f"centrando {cruce}@{nivel}: intento {intento}, ajuste {x:+.4f}, gana el 1o {gana:.0%}")
        if 0.35 <= gana <= 0.65:
            break
        if gana > 0.65:
            alto = x
        else:
            bajo = x
        tabla.x[(a, b)] = (bajo + alto) / 2 if bajo is not None and alto is not None else x - (0.08 if gana > 0.5 else -0.08)
    return tabla.comandos([(a, b)])


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("casos", nargs="*", default=CASOS)
    ap.add_argument("--tandas", type=int, default=4)
    ap.add_argument("--duelos", type=int, default=100)
    ap.add_argument("--sin-centrar", action="store_true")
    args = ap.parse_args()
    casos = args.casos or CASOS
    resultados = {c: [] for c in casos}
    salida = Path(servidor.DEBUG) / f"repetibilidad_{time.strftime('%Y%m%d_%H%M%S')}.json"
    ajustes = {c: tabla_de(int(c.split("@")[1])).comandos([]) for c in casos}
    if not args.sin_centrar:
        servidor.arrancar()
        for caso in casos:
            cruce, nivel = caso.split("@")
            ajustes[caso] = centrar(cruce, int(nivel))
    for tanda in range(1, args.tandas + 1):
        paralelo = 30 if tanda == args.tandas and args.tandas > 1 else 60
        servidor.arrancar()
        for caso in casos:
            cruce, nivel = caso.split("@")
            informe, retraso = servidor.duelos(cruce, args.duelos, int(nivel), antes=ajustes[caso], paralelo=paralelo)
            m = medir(informe, cruce)
            m.update(tanda=tanda, paralelo=paralelo, retraso=retraso, informe=Path(informe).name)
            resultados[caso].append(m)
            salida.write_text(json.dumps(resultados, indent=1), encoding="utf-8")
            servidor.avisar(f"tanda {tanda}/{args.tandas} ({paralelo} a la vez) {caso:10} gana el 1o {m['gana']:6.1%} | {m['dura']:4.1f} s | golpes del reloj/s "
                            f"{m['ritmo_a']:.2f} y {m['ritmo_b']:.2f} | atraso {m['atraso_a']:.0f} y {m['atraso_b']:.0f} ms | tarde {m['perdidos_a']:.1%} y {m['perdidos_b']:.1%}")
    print("\ncaso        victorias del 1o por tanda          dif.   chi2 victorias y margen (tope)   ritmo: variacion de cada lado   veredicto")
    aprobados = 0
    for caso, t in resultados.items():
        c = chi(t)
        corte = CORTE_CHI.get(len(t) - 1, 99)
        variacion = [(max(x[k] for x in t) - min(x[k] for x in t)) / st.mean(x[k] for x in t) for k in ("ritmo_a", "ritmo_b")]
        cm = chi_margen(t)
        bien = c <= corte and cm <= corte and max(variacion) <= TOPE_RITMO
        aprobados += bien
        gana = " ".join(f"{x['gana']:5.1%}" for x in t)
        dif = (max(x["gana"] for x in t) - min(x["gana"] for x in t)) * 100
        print(f"{caso:11} {gana:34} {dif:4.0f}   {c:5.1f} y {cm:5.1f} ({corte:.1f})   {variacion[0]:5.1%} y {variacion[1]:5.1%}                 {'APRUEBA' if bien else 'NO APRUEBA'}")
    print(f"\n{aprobados} de {len(resultados)} casos aprueban. Detalle: {salida}")
    servidor.parar()


if __name__ == "__main__":
    main()

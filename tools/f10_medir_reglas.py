"""Mide una regla de combate de F10 contra otra, sin ajuste escondido por cruce (se borra la tabla de cruces del nivel): todos los cruces con los mismos duelos en
varios niveles y con cada configuracion. Informa la duracion de las peleas, cuanto recortan el tope y el freno, y cuanto desequilibrio queda que NO se arregla
con un numero por raza (lo que tendria que tapar el ajuste por cruce). No usa mouse ni teclado; apaga el servidor normal.
Uso: python -I -X utf8 tools/f10_medir_reglas.py "nombre=/mobaf10 freno siempre;/mobaf10 exceso 0" "otro=..." [--niveles 5,15,28] [--duelos 24]"""
import argparse, json, math, statistics as st, sys, time
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import f10_servidor as servidor

NOMBRES = {3: "GM", 6: "BK", 11: "FE", 12: "MG", 16: "DL", 20: "SUM", 24: "RF"}


def ajustar_fuerzas(margenes):
    """Fuerza por raza (minimos cuadrados) que mejor explica el margen medio de cada cruce como fuerza(a) - fuerza(b)."""
    fuerza = {c: 0.0 for c in NOMBRES}
    for _ in range(500):
        for c in fuerza:
            valores = [m + fuerza[b] for (a, b), m in margenes.items() if a == c] + [fuerza[a] - m for (a, b), m in margenes.items() if b == c]
            if valores:
                fuerza[c] = st.mean(valores)
        media = st.mean(fuerza.values())
        fuerza = {c: v - media for c, v in fuerza.items()}
    return fuerza


def resumir(informe):
    datos = json.load(open(informe, encoding="utf-8"))
    margenes, ruido, victorias, duraciones, etapas = {}, [], {}, [], [0.0] * 5
    pega = {c: [0.0] * 5 for c in NOMBRES}
    for p in datos["pairs"]:
        a, b = p["a"], p["b"]
        m = [f["aLeft"] if f["winner"] == "a" else -f["bLeft"] if f["winner"] == "b" else 0.0 for f in p["duels"]]
        margenes[(a, b)] = st.mean(m)
        ruido.append(st.pvariance(m) / len(m))
        victorias[(a, b)] = st.mean(1.0 if f["winner"] == "a" else 0.5 if f["winner"] == "draw" else 0.0 for f in p["duels"])
        for f in p["duels"]:
            duraciones.append(f["seconds"])
            for defensor, atacante in (("a", b), ("b", a)):
                for i, v in enumerate(f[defensor + "X"]["stage"]):
                    etapas[i] += v
                    pega[atacante][i] += v
    fuerza = ajustar_fuerzas(margenes)
    resto = [margenes[(a, b)] - (fuerza[a] - fuerza[b]) for a, b in margenes]
    n = len(duraciones)
    return {
        "duelos": n,
        "dura_media": st.mean(duraciones),
        "fuera_de_10_17": sum(not 10 <= d <= 17 for d in duraciones) / n,
        "corte_tope": 1 - etapas[3] / max(1, etapas[2]),
        "corte_freno": 1 - etapas[4] / max(1, etapas[3]),
        "corte_freno_por_raza": {NOMBRES[c]: round(1 - v[4] / max(1, v[3]), 3) for c, v in pega.items()},
        "desequilibrio": math.sqrt(st.mean(m * m for m in margenes.values())),
        "resto_por_cruce": math.sqrt(max(0.0, st.mean(r * r for r in resto) - st.mean(ruido))),   # sin la parte que es puro azar de la muestra
        "cruces_cargados": sum(v <= 0.05 or v >= 0.95 for v in victorias.values()),
        "fuerza": {NOMBRES[c]: round(v, 3) for c, v in fuerza.items()},
    }


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("configuraciones", nargs="+", help="nombre=comando;comando")
    ap.add_argument("--niveles", default="5,15,28")
    ap.add_argument("--duelos", type=int, default=24)
    args = ap.parse_args()
    niveles = [int(x) for x in args.niveles.split(",")]
    configuraciones = [(c.split("=", 1)[0], [x for x in c.split("=", 1)[1].split(";") if x]) for c in args.configuraciones]
    salida = Path(servidor.DEBUG) / f"reglas_{time.strftime('%Y%m%d_%H%M%S')}.json"
    resultados = {}
    servidor.arrancar()
    for nivel in niveles:
        for nombre, comandos in configuraciones:
            informe, _ = servidor.duelos("all", args.duelos, nivel, antes=[f"/mobaf10 pair clear x {nivel}", *comandos])
            r = resumir(informe)
            r["informe"] = Path(informe).name
            resultados.setdefault(nombre, {})[nivel] = r
            salida.write_text(json.dumps(resultados, indent=1), encoding="utf-8")
            servidor.avisar(f"nivel {nivel:2} {nombre:14} duran {r['dura_media']:5.1f} s ({r['fuera_de_10_17']:4.0%} fuera de 10-17) | tope recorta {r['corte_tope']:5.1%}, freno {r['corte_freno']:5.1%} | "
                            f"desequilibrio {r['desequilibrio']:.3f}, sin arreglo por raza {r['resto_por_cruce']:.3f}, cruces cargados {r['cruces_cargados']}/21")
    print("\nconfiguracion   dura  fuera10-17  tope   freno  desequilibrio  resto por cruce  cargados   (promedio de los niveles)")
    for nombre, por_nivel in resultados.items():
        m = lambda k: st.mean(x[k] for x in por_nivel.values())
        print(f"{nombre:14} {m('dura_media'):5.1f}  {m('fuera_de_10_17'):8.0%}  {m('corte_tope'):5.1%} {m('corte_freno'):6.1%}  {m('desequilibrio'):11.3f}  {m('resto_por_cruce'):13.3f}  {m('cruces_cargados'):6.1f}")
    print(f"\nDetalle: {salida}")
    servidor.parar()


if __name__ == "__main__":
    main()

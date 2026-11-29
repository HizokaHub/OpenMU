"""Prueba "todo sirve" de F10 (2026-11-29): +10 % de cada elemento de la build debe mover las victorias entre 1,5 y 6 puntos.

La mejora se da a UN solo duelista (/mobaf10 sonda) en duelos ESPEJO (la misma clase contra si misma: lo justo es 50 % por simetria). Fases:
  modelo        cada duelo dice cuanto mas fuerte deja el +10 % de cada elemento a cada duelista segun el modelo (dano y vida efectiva), sin necesitar pelear.
  sensibilidad  referencias +3 % de dano y +3 % de vida: cuantos puntos de victorias y cuanto margen de vida vale cada 1 % de fuerza, por clase y nivel.
  vivos         duelos con +100 % de cada elemento que actua DURANTE la pelea (se divide por 10), que el modelo solo no puede ver.
  informe       junta todo y marca lo que no sirve (< 1,5 puntos) y lo que pesa demasiado (> 6).
No usa mouse ni teclado; apaga el servidor normal. Los resultados quedan en tools/f10_todo_sirve.json y la tabla en tools/f10_todo_sirve.txt.
Uso: python -I -X utf8 -u tools/f10_todo_sirve.py modelo|sensibilidad|vivos|informe [--niveles 8,18,28] [--duelos 200]"""
import argparse, json, math, statistics as st, sys, time
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import f10_ritmo as ritmo
import f10_servidor as servidor

AQUI = Path(__file__).resolve().parent
DATOS = AQUI / "f10_todo_sirve.json"
TABLA = AQUI / "f10_todo_sirve.txt"
CLASES = {3: "GM", 6: "BK", 11: "FE", 12: "MG", 16: "DL", 20: "SUM", 24: "RF"}
REF_PASO = 0.03
VIVOS_PASO = 1.0
VIVOS = ["velocidad", "stat:agilidad", "rasgo:Cooldown", "rasgo:HealthRegen", "rasgo:Durability",
         "arma:perforaSD", "alas:saltaSD", "pieza:guardaSD", "arma:anticura"]


def cargar():
    return json.loads(DATOS.read_text(encoding="utf-8")) if DATOS.exists() else {"modelo": {}, "sensibilidad": {}, "vivos": {}}


def guardar(datos):
    DATOS.write_text(json.dumps(datos, indent=1, ensure_ascii=False), encoding="utf-8")


def filas(informe):
    for par in json.load(open(informe, encoding="utf-8"))["pairs"]:
        yield par["a"], par["duels"]


def resumen_espejo(informe):
    """Por clase, desde el lado del PRIMERO del cruce (el que lleva la sonda): victorias, margen de vida con signo y su error, y duracion."""
    salida = {}
    for clase, duelos in filas(informe):
        margen = [d["aLeft"] if d["winner"] == "a" else -d["bLeft"] if d["winner"] == "b" else 0.0 for d in duelos]
        gana = sum(1.0 if d["winner"] == "a" else 0.5 if d["winner"] == "draw" else 0.0 for d in duelos) / len(duelos)
        salida[CLASES[clase]] = {"n": len(duelos), "gana": gana, "margen": st.mean(margen),
                                 "error_margen": st.stdev(margen) / len(margen) ** 0.5 if len(margen) > 1 else 0.0,
                                 "segundos": st.mean(d["seconds"] for d in duelos)}
    return salida


def duracion_ajustada(nivel):
    """Los comandos que dejan el nivel con la vida y el reparto por raza de f10_ritmo.json (las tablas compiladas todavia no los traen): sin ellos las peleas
    duran 3 a 8 s y no se prueban los elementos en la pelea que se quiere. Si el nivel no se ajusto, no manda nada."""
    ajustes = ritmo.cargar().get(str(nivel))
    return ritmo.tabla_de(nivel, ajustes).comandos([]) if ajustes else []


def tanda(nivel, cantidad, sonda=None, analisis=False):
    antes = [*duracion_ajustada(nivel), "/mobaf10 sonda " + (f"{sonda[0]} {sonda[1]}" if sonda else "no"), f"/mobaf10 analisis {'on' if analisis else 'off'}"]
    informe, retraso = servidor.duelos("espejo", cantidad, nivel, antes=antes, paralelo=60)
    return informe, retraso


def fase_modelo(datos, niveles):
    servidor.arrancar()
    for nivel in niveles:
        informe, _ = tanda(nivel, 4, analisis=True)
        por_clase = {}
        for clase, duelos in filas(informe):
            muestras = [d[lado]["elements"] for d in duelos for lado in ("aX", "bX") if d[lado].get("elements")]
            por_clase[CLASES[clase]] = {e: [round(st.mean(m[e][i] for m in muestras), 3) for i in (0, 1)] for e in muestras[0]}
        datos["modelo"][str(nivel)] = por_clase
        guardar(datos)
        control = por_clase["BK"]
        servidor.avisar(f"modelo nivel {nivel}: listo (control: ref:dano {control['ref:dano'][0]:.3f} % de dano, ref:vida {control['ref:vida'][1]:.3f} % de vida; deben ser 9.531)")


def fase_sensibilidad(datos, niveles, cantidad):
    servidor.arrancar()
    for nivel in niveles:
        for nombre, sonda in (("nada", None), ("dano", ("ref:dano", REF_PASO)), ("vida", ("ref:vida", REF_PASO))):
            informe, retraso = tanda(nivel, cantidad, sonda)
            r = resumen_espejo(informe)
            datos["sensibilidad"].setdefault(str(nivel), {})[nombre] = {"informe": Path(informe).name, "retraso_ms": retraso, "clases": r}
            guardar(datos)
            servidor.avisar(f"sensibilidad nivel {nivel} [{nombre}]: " + "  ".join(f"{c} {v['gana']:.0%} ({v['margen']:+.3f})" for c, v in r.items()))


def fase_vivos(datos, niveles, cantidad, elementos):
    servidor.arrancar()
    for nivel in niveles:
        modelo = datos["modelo"].get(str(nivel), {})
        for elemento in elementos:
            if elemento in datos["vivos"].get(str(nivel), {}):
                continue
            informe, retraso = tanda(nivel, cantidad, (elemento, VIVOS_PASO))
            r = resumen_espejo(informe)
            datos["vivos"].setdefault(str(nivel), {})[elemento] = {"informe": Path(informe).name, "retraso_ms": retraso, "clases": r}
            guardar(datos)
            servidor.avisar(f"vivos nivel {nivel} [{elemento} +{VIVOS_PASO:.0%}]: " + "  ".join(f"{c} {v['gana']:.0%} ({v['margen']:+.3f})" for c, v in r.items()))


def pendientes(sensibilidad):
    """Puntos de victorias y margen que vale 1 % de fuerza, por nivel y clase (promedio de las referencias de dano y de vida, contra la tanda sin sonda)."""
    salida = {}
    unidad = 100 * math.log(1 + REF_PASO)
    for nivel, tandas in sensibilidad.items():
        for clase, base in tandas["nada"]["clases"].items():
            g = [(tandas[k]["clases"][clase]["gana"] - base["gana"]) * 100 / unidad for k in ("dano", "vida") if k in tandas]
            m = [(tandas[k]["clases"][clase]["margen"] - base["margen"]) / unidad for k in ("dano", "vida") if k in tandas]
            salida.setdefault(nivel, {})[clase] = {"puntos": st.mean(g), "margen": st.mean(m), "base": base}
    return salida


def informe_final(datos):
    sens = pendientes(datos["sensibilidad"])
    lineas = ["PRUEBA 'TODO SIRVE': puntos de victorias que mueve +10 % de cada elemento (meta 1,5 a 6).", ""]
    for nivel, clases in sens.items():
        lineas.append(f"Nivel {nivel}. Sensibilidad (victorias / margen por 1 % de fuerza) y control sin sonda (lo justo es 50 %):")
        lineas.append("  " + "  ".join(f"{c} {v['puntos']:+.1f}/{v['margen']:+.4f} (control {v['base']['gana']:.0%})" for c, v in clases.items()))
    for nivel, modelo in datos["modelo"].items():
        if nivel not in sens:
            continue
        # la sensibilidad por clase es ruidosa: se usa la mediana del nivel
        puntos = st.median(v["puntos"] for v in sens[nivel].values())
        por_margen = st.median(v["margen"] for v in sens[nivel].values())
        lineas += ["", f"Nivel {nivel} SEGUN EL MODELO (+10 % -> % de fuerza -> puntos, con {puntos:.2f} puntos por 1 %). '-' = el elemento no existe o el modelo no lo ve.",
                   "  elemento".ljust(24) + "".join(c.rjust(8) for c in CLASES.values())]
        for elemento in modelo["BK"]:
            celdas = []
            for clase in CLASES.values():
                fuerza = sum(modelo[clase][elemento])
                celdas.append("-" if abs(fuerza) < 0.005 else f"{fuerza * puntos:.1f}")
            lineas.append(f"  {elemento}".ljust(24) + "".join(c.rjust(8) for c in celdas))
        vivos = datos["vivos"].get(nivel, {})
        if vivos and por_margen > 0:
            lineas += ["", f"Nivel {nivel} EN DUELOS (puntos por +10 %, medidos con +{VIVOS_PASO:.0%} y estimados desde el margen de vida; '~' = no se distingue del azar, 2 errores):",
                       "  elemento".ljust(24) + "".join(c.rjust(9) for c in CLASES.values()) + "7 clases".rjust(11)]
            for elemento, t in vivos.items():
                celdas, deltas, varianzas = [], [], []
                escala = puntos / por_margen * 0.10 / VIVOS_PASO
                for clase in CLASES.values():
                    v, base = t["clases"][clase], sens[nivel][clase]["base"]
                    delta = v["margen"] - base["margen"]
                    ruido = math.hypot(v["error_margen"], base["error_margen"])
                    deltas.append(delta)
                    varianzas.append(ruido ** 2)
                    celdas.append(f"{delta * escala:.1f}" + ("~" if abs(delta) < 2 * ruido else ""))
                media, ruido = st.mean(deltas), math.sqrt(sum(varianzas)) / len(varianzas)
                total = f"{media * escala:.1f}" + ("~" if abs(media) < 2 * ruido else "")
                lineas.append(f"  {elemento}".ljust(24) + "".join(c.rjust(9) for c in celdas) + total.rjust(11))
    TABLA.write_text("\n".join(lineas) + "\n", encoding="utf-8")
    print("\n".join(lineas))


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("fase", choices=["modelo", "sensibilidad", "vivos", "informe"])
    ap.add_argument("--niveles", default="8,18,28")
    ap.add_argument("--duelos", type=int, default=200)
    ap.add_argument("--elementos", default=",".join(VIVOS))
    args = ap.parse_args()
    niveles = [int(n) for n in args.niveles.split(",")]
    datos = cargar()
    inicio = time.time()
    if args.fase == "informe":
        informe_final(datos)
        return
    try:
        if args.fase == "modelo":
            fase_modelo(datos, niveles)
        elif args.fase == "sensibilidad":
            fase_sensibilidad(datos, niveles, args.duelos)
        else:
            fase_vivos(datos, niveles, args.duelos, args.elementos.split(","))
    finally:
        servidor.parar()
    servidor.avisar(f"fase {args.fase} terminada en {(time.time() - inicio) / 60:.1f} min")


if __name__ == "__main__":
    main()

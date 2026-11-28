"""Afina por VICTORIAS los cruces que la confirmacion dejo fuera de 30-70 % (2026-11-28, pedido del usuario). Duelos SIN CLIENTE.

calibrar_rapido_f10.py apunta a la vida del ganador (<= 10 %) y por eso deja cruces que se ganan casi siempre por muy poco. Aqui, SOLO en los cruces
que en tools/f10_medicion_100.json estan fuera de 30-70 %, se busca el valor del cruce con las victorias como meta:
  * el paso sale de la vida con signo (se apunta a 0: con 0-2 % de vida las victorias quedan en 30-70 % en 225 de 226 cruces medidos);
  * cuando hay valores a los dos lados del 50 % se busca solo entre ellos (el resultado puede saltar de 0 a 100 % en un tramo corto);
  * un candidato (38-62 % con --duelos) se da por bueno solo si una tanda aparte de --comprobar duelos queda en 30-70 %;
  * si no se logra, se deja el mejor valor comprobado, o el que habia si ninguno lo supera.
Al terminar cada nivel guarda sus cruces en tools/f10_calibracion.json (luego: generar_tablas_f10.py y compilar) y el detalle en tools/f10_afinado.json.
Es reanudable (los niveles terminados se saltan). Parar al terminar la tanda en curso: crear tools/f10_parar.flag.

Uso: python -I -X utf8 tools/afinar_victorias_f10.py [--solo "26:BK-RF 30:MG-RF"] [--remedir]
     python -I -X utf8 tools/afinar_victorias_f10.py --comprobar-compilado   (mide los cruces tocados con las tablas YA compiladas, sin mandar valores)"""
import argparse, ctypes, json, os, subprocess, sys, time
from pathlib import Path

RAIZ = Path(__file__).resolve().parent.parent
sys.path.insert(0, str(RAIZ / "tools"))
import f10_servidor as servidor
import calibrar_rapido_f10 as base

MEDICION = RAIZ / "tools/f10_medicion_100.json"
DETALLE = RAIZ / "tools/f10_afinado.json"
CLAVE = {f"{base.NOM[a]}-{base.NOM[b]}": (a, b) for a, b in base.CRUCES}
NOMBRE = {v: k for k, v in CLAVE.items()}
BANDA = 0.20                    # 30-70 %
BANDA_CANDIDATO = 0.12          # 38-62 % en la tanda corta, para que la comprobacion no falle por azar
RONDAS = 9
PENDIENTE = 1.6                 # vida con signo por unidad del valor del cruce (medido: ~1,6)
PASO_MINIMO, PASO_MAXIMO = 0.012, 0.20
ANCHO_ESCALON = 0.004           # con los dos lados a menos de esto y ambos fuera, el cruce salta de un extremo al otro
DUELOS_POR_REINICIO = 8000      # el servidor se atrasa tras muchas pasadas (medir_30_niveles_f10.py)


class Servidor:
    def __init__(self):
        self.desde_reinicio = None
        self.total = 0

    def reiniciar(self):
        servidor.avisar("reiniciando el servidor (1 min)")
        servidor.arrancar()
        self.desde_reinicio = 0

    def medir(self, nivel, cruces, cantidad, antes):
        """{cruce: (victorias del primero, vida con signo)} de una tanda valida; reinicia y repite si falla o si el servidor va atrasado."""
        if base.PARAR.exists():
            base.PARAR.unlink()
            raise base.Parada("parada pedida")
        texto = ",".join(f"{base.ALIAS[a]}-{base.ALIAS[b]}" for a, b in cruces)
        for intento in (1, 2, 3):
            try:
                if self.desde_reinicio is None or self.desde_reinicio >= DUELOS_POR_REINICIO:
                    self.reiniciar()
                informe, retraso = servidor.duelos(texto, cantidad, nivel, antes=antes)
                self.desde_reinicio += len(cruces) * cantidad
                self.total += len(cruces) * cantidad
                if retraso is None or retraso > base.RETRASO_MAX_MS:
                    raise servidor.Detenida(f"servidor atrasado o sin dato ({retraso} ms por accion de bot; lo normal es 280)")
                medido, duracion = base.analizar(informe)
                if any(c not in medido for c in cruces):
                    raise servidor.Detenida("el informe no trae todos los cruces")
                return {c: (medido[c][1], medido[c][0]) for c in cruces}, duracion, Path(informe).name
            except (servidor.Detenida, OSError, subprocess.SubprocessError) as error:
                if intento == 3:
                    raise
                servidor.avisar(f"AVISO nivel {nivel}: {error}; reinicio y repito la tanda")
                self.desde_reinicio = None


def distancia(victorias):
    return abs(victorias - 0.5)


def siguiente(puntos):
    """El proximo valor a probar a partir de [(valor, victorias, vida, duelos)], o None si el cruce salta de un extremo al otro."""
    valor, victorias, vida, _ = puntos[-1]
    abajo = [p for p in puntos if p[1] < 0.5]
    arriba = [p for p in puntos if p[1] >= 0.5]
    if abajo and arriba:
        bajo = max(abajo, key=lambda p: p[0])
        alto = min(arriba, key=lambda p: p[0])
        if bajo[0] < alto[0]:
            ancho = alto[0] - bajo[0]
            if ancho < ANCHO_ESCALON:
                return None
            parte = -bajo[2] / (alto[2] - bajo[2]) if bajo[2] < 0 < alto[2] else 0.5
            return bajo[0] + ancho * max(0.25, min(0.75, parte))
        valor = (bajo[0] + alto[0]) / 2     # mediciones cruzadas por azar: se vuelve al medio
        if all(abs(valor - p[0]) > 0.002 for p in puntos):
            return valor
    sentido = -1.0 if victorias >= 0.5 else 1.0
    pendiente = PENDIENTE
    otros = [p for p in puntos[:-1] if abs(p[0] - valor) >= 0.03]
    if otros:
        otro = max(otros, key=lambda p: abs(p[0] - valor))
        pendiente = max(0.7, min(6.0, (vida - otro[2]) / (valor - otro[0])))
    paso = abs(vida) / pendiente * 1.1 if vida * (victorias - 0.5) > 0 else PASO_MINIMO * 2
    if len(puntos) >= 2 and abs(puntos[-2][1] - victorias) < 0.05 and distancia(victorias) > 0.4:
        paso = max(paso, 2 * abs(valor - puntos[-2][0]))      # no se movio: el paso se duplica
    return max(-base.VALOR_MAXIMO, min(base.VALOR_MAXIMO, valor + sentido * max(PASO_MINIMO, min(PASO_MAXIMO, paso))))


def cargar(ruta):
    return json.load(open(ruta, encoding="utf-8")) if ruta.exists() else {}


def escribir(ruta, datos):
    temporal = ruta.with_suffix(".tmp")
    temporal.write_text(json.dumps(datos, indent=1), encoding="utf-8")
    temporal.replace(ruta)


def pendientes(medicion, solo):
    """{nivel: [cruces]} fuera de 30-70 % segun la confirmacion (o los pedidos con --solo)."""
    if solo:
        pedido = {}
        for trozo in solo.split():
            nivel, cruce = trozo.split(":")
            pedido.setdefault(int(nivel), []).append(CLAVE[cruce.upper()])
        return pedido
    todo = {}
    for nivel in sorted(medicion, key=int):
        malos = [CLAVE[k] for k, v in medicion[nivel]["cruces"].items() if distancia(v) > BANDA + 1e-9]
        if malos:
            todo[int(nivel)] = malos
    return todo


def afinar_nivel(nivel, cruces, srv, medicion, args):
    detalle = cargar(DETALLE)
    entrada = detalle.setdefault(str(nivel), {"cruces": {}})
    # un cruce ya tratado (por ejemplo en la prueba con --solo) no se repite
    cruces = [c for c in cruces if "final" not in entrada["cruces"].get(NOMBRE[c], {})]
    if not cruces:
        return entrada
    n = base.Nivel(nivel, argparse.Namespace(manos="escudo"))
    original = {c: n.x[c] for c in cruces}
    puntos = {c: [(n.x[c], medicion[str(nivel)]["cruces"][NOMBRE[c]], medicion[str(nivel)]["margenes"][NOMBRE[c]], 100)] for c in cruces}
    antes = {c: puntos[c][0] for c in cruces}
    if args.remedir:
        medido, _, _ = srv.medir(nivel, cruces, args.comprobar, n.comandos(cruces))
        for c in cruces:
            servidor.avisar(f"nivel {nivel} {NOMBRE[c]} sin cambiar nada: anoche gano {antes[c][1]:.0%} (vida {antes[c][2]:+.1%}), ahora {medido[c][0]:.0%} (vida {medido[c][1]:+.1%})")
            entrada["cruces"].setdefault(NOMBRE[c], {})["remedido"] = [round(medido[c][0], 3), round(medido[c][1], 3)]
            puntos[c].append((n.x[c], medido[c][0], medido[c][1], args.comprobar))
    comprobados = {c: [puntos[c][0]] for c in cruces}     # puntos con 100 duelos: de aqui sale el valor final
    activos, escalones = list(cruces), set()
    for ronda in range(1, RONDAS + 1):
        if not activos:
            break
        probar = []
        for c in activos:
            valor = siguiente(puntos[c])
            if valor is None:
                escalones.add(c)
                continue
            n.x[c] = valor
            probar.append(c)
        if not probar:
            break
        medido, _, _ = srv.medir(nivel, probar, args.duelos, n.comandos(probar))
        for c in probar:
            puntos[c].append((n.x[c], medido[c][0], medido[c][1], args.duelos))
        candidatos = [c for c in probar if distancia(medido[c][0]) <= BANDA_CANDIDATO + 1e-9]
        if candidatos:
            revision, _, _ = srv.medir(nivel, candidatos, args.comprobar, n.comandos(candidatos))
            for c in candidatos:
                punto = (n.x[c], revision[c][0], revision[c][1], args.comprobar)
                puntos[c].append(punto)
                comprobados[c].append(punto)
        activos = [c for c in probar if not any(distancia(p[1]) <= BANDA + 1e-9 for p in comprobados[c][1:])]
        servidor.avisar(f"nivel {nivel} ronda {ronda}: " + " | ".join(f"{NOMBRE[c]} {puntos[c][-1][1]:.0%} ({puntos[c][-1][2]:+.1%}) v={n.x[c]:+.3f}" for c in probar))
    # los que no lograron un valor comprobado: se comprueba su mejor tanda corta si parece mejor que lo que habia
    sin_logro = [c for c in cruces if not any(distancia(p[1]) <= BANDA + 1e-9 for p in comprobados[c][1:])]
    mejores = {c: min(puntos[c][1:], key=lambda p: (distancia(p[1]), abs(p[2]))) for c in sin_logro if len(puntos[c]) > 1}
    revisar = [c for c, p in mejores.items() if distancia(p[1]) < distancia(antes[c][1]) and all(abs(p[0] - q[0]) > 1e-6 for q in comprobados[c])]
    if revisar:
        for c in revisar:
            n.x[c] = mejores[c][0]
        revision, _, _ = srv.medir(nivel, revisar, args.comprobar, n.comandos(revisar))
        for c in revisar:
            punto = (n.x[c], revision[c][0], revision[c][1], args.comprobar)
            puntos[c].append(punto)
            comprobados[c].append(punto)
    arreglados = 0
    for c in cruces:
        elegido = min(comprobados[c], key=lambda p: (distancia(p[1]), abs(p[2])))
        n.x[c] = elegido[0]
        if distancia(elegido[1]) <= BANDA + 1e-9:
            estado, arreglados = "en 30-70", arreglados + 1
        elif abs(elegido[0] - original[c]) > 1e-6:
            estado = "mejorado"
        else:
            estado = "sin cambio"
        registro = entrada["cruces"].setdefault(NOMBRE[c], {})
        registro.update({"antes": [round(v, 4) for v in antes[c][:3]], "puntos": [[round(p[0], 4), round(p[1], 3), round(p[2], 3), p[3]] for p in puntos[c]],
                         "final": [round(v, 4) for v in elegido[:3]], "estado": estado, "escalon": c in escalones})
    # se guardan SOLO los cruces tratados (la parte antisimetrica de cada uno); el resto del nivel queda como estaba
    estado_cal = json.load(open(base.ESTADO))
    pares = estado_cal[str(nivel)]["pares"]
    nuevos = n.valores_pares()
    for a, b in cruces:
        for k in ((a, b), (b, a)):
            pares[f"{k[0]}-{k[1]}"] = round(nuevos[k], 4)
    escribir(base.ESTADO, estado_cal)
    escribir(DETALLE, detalle)
    resumen = " | ".join(f"{NOMBRE[c]} {antes[c][1]:.0%}->{entrada['cruces'][NOMBRE[c]]['final'][1]:.0%}" for c in cruces)
    servidor.avisar(f"NIVEL {nivel} LISTO: {arreglados}/{len(cruces)} en 30-70 | {resumen}")
    return entrada


def comprobar_compilado(srv, medicion, args):
    """Mide con las tablas compiladas (sin mandar valores) cada cruce tratado: es la medida independiente (la usada para elegir favorece al valor elegido)."""
    detalle = cargar(DETALLE)
    niveles = [(int(k), [CLAVE[c] for c, r in v["cruces"].items() if "final" in r]) for k, v in sorted(detalle.items(), key=lambda kv: int(kv[0]))]
    niveles = [(k, c) for k, c in niveles if c and (args.remedir or not all("compilado" in detalle[str(k)]["cruces"][NOMBRE[x]] for x in c))]
    for i, (nivel, cruces) in enumerate(niveles):
        medido, duracion, informe = srv.medir(nivel, cruces, args.comprobar, ())
        detalle = cargar(DETALLE)
        for c in cruces:
            detalle[str(nivel)]["cruces"][NOMBRE[c]]["compilado"] = [round(medido[c][0], 3), round(medido[c][1], 3), args.comprobar]
        escribir(DETALLE, detalle)
        dentro = sum(distancia(medido[c][0]) <= BANDA + 1e-9 for c in cruces)
        servidor.avisar(f"COMPILADO [{i + 1}/{len(niveles)}] nivel {nivel}: {dentro}/{len(cruces)} en 30-70 | {duracion:.1f} s | "
                        + " | ".join(f"{NOMBRE[c]} {medido[c][0]:.0%}" for c in cruces))


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--solo", default="", help='cruces concretos, p. ej. "26:BK-RF 30:MG-RF"')
    ap.add_argument("--duelos", type=int, default=60)
    ap.add_argument("--comprobar", type=int, default=100)
    ap.add_argument("--remedir", action="store_true", help="medir primero los cruces sin cambiar nada (o repetir la comprobacion compilada)")
    ap.add_argument("--comprobar-compilado", action="store_true")
    args = ap.parse_args()
    if os.name == "nt":
        ctypes.windll.kernel32.SetThreadExecutionState(0x80000000 | 0x00000001 | 0x00000002)
    base.PARAR.unlink(missing_ok=True)
    medicion = json.load(open(MEDICION, encoding="utf-8"))
    srv, codigo, inicio = Servidor(), 0, time.time()
    try:
        if args.comprobar_compilado:
            comprobar_compilado(srv, medicion, args)
        else:
            trabajo = pendientes(medicion, args.solo)
            hechos = cargar(DETALLE)
            trabajo = {k: v for k, v in trabajo.items() if any("final" not in hechos.get(str(k), {}).get("cruces", {}).get(NOMBRE[c], {}) for c in v)}
            total = sum(len(v) for v in trabajo.values())
            servidor.avisar(f"INICIO: {total} cruces en {len(trabajo)} niveles")
            tratados = 0
            for i, (nivel, cruces) in enumerate(trabajo.items()):
                afinar_nivel(nivel, cruces, srv, medicion, args)
                tratados += len(cruces)
                finales = [r for v in cargar(DETALLE).values() for r in v["cruces"].values() if "final" in r]
                bien = sum(r["estado"] == "en 30-70" for r in finales)
                restan = (time.time() - inicio) / tratados * (total - tratados) / 60
                servidor.avisar(f"[{i + 1}/{len(trabajo)}] acumulado: {bien}/{len(finales)} cruces en 30-70 | {srv.total} duelos | quedan ~{restan:.0f} min")
    except (base.Parada, KeyboardInterrupt) as error:
        servidor.avisar(f"DETENIDA: {error}")
        codigo = 1
    except Exception as error:
        servidor.avisar(f"DETENIDA con error: {error!r}")
        codigo = 1
    finally:
        servidor.parar()
    servidor.avisar(f"FIN ({'con error' if codigo else 'sin errores'})")
    return codigo


if __name__ == "__main__":
    sys.exit(main())

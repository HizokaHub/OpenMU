"""Relee la prueba "todo sirve" sin volver a medir (2026-11-29, correcciones de la auditoria). Cambios frente a f10_todo_sirve.py informe:
  1. La referencia es el espejo justo (margen 0 y 50 %), no la tanda sin sonda de 100 duelos: los lados se alternan en los duelos impares, asi que en promedio lo
     justo es 0 y la tanda base solo agregaba su propio azar a toda la columna.
  2. La conversion de margen de vida a victorias es PROPIA de cada raza y nivel (recta por el origen sobre todas sus tandas no saturadas), no una escala comun: en
     FE una unidad de margen vale varias veces menos victorias que en RF.
  3. Se marcan las celdas donde la raza no tiene el elemento ("no"), las de agilidad ya pegada al tope ("tope") y la fila de cooldown (solo probo el colgante).
Escribe tools/f10_todo_sirve_corregida.txt. Uso: python -I -X utf8 tools/f10_todo_sirve_corregida.py"""
import json, math, statistics as st
from pathlib import Path

AQUI = Path(__file__).resolve().parent
DATOS = json.loads((AQUI / "f10_todo_sirve.json").read_text(encoding="utf-8"))
SALIDA = AQUI / "f10_todo_sirve_corregida.txt"
CLASES = ["GM", "BK", "FE", "MG", "DL", "SUM", "RF"]
NIVELES = ["8", "18", "28"]
SIN_SATURAR = (0.15, 0.85)
# Celdas donde la raza no lleva el elemento (auditoria del 2026-11-29 sobre las compras y el codigo): sirven de control del azar.
SIN_ELEMENTO = {
    "rasgo:HealthRegen": {"8": "FE DL", "18": "FE DL", "28": "MG"},
    "rasgo:Durability": {"8": "GM FE DL SUM RF", "18": "GM DL", "28": "FE MG"},
    "alas:saltaSD": {"8": "BK FE MG DL SUM RF"},
    "rasgo:Cooldown": {"8": "GM BK FE DL RF", "28": "GM BK FE DL SUM RF"},
}
EN_EL_TOPE = {"stat:agilidad": {"18": "FE", "28": " ".join(CLASES)}}


def tandas(nivel):
    for nombre, t in DATOS["sensibilidad"].get(nivel, {}).items():
        yield nombre, t["clases"]
    for nombre, t in DATOS["vivos"].get(nivel, {}).items():
        yield nombre, t["clases"]


def escala(nivel, clase):
    """Victorias (fraccion) por unidad de margen: minimos cuadrados por el origen sobre las tandas no saturadas."""
    puntos = [(c[clase]["margen"], c[clase]["gana"] - 0.5) for _, c in tandas(nivel) if SIN_SATURAR[0] <= c[clase]["gana"] <= SIN_SATURAR[1]]
    k = sum(x * y for x, y in puntos) / sum(x * x for x, _ in puntos)
    resto = [y - k * x for x, y in puntos]
    error = math.sqrt(sum(r * r for r in resto) / max(1, len(puntos) - 1) / sum(x * x for x, _ in puntos))
    return k, error, len(puntos)


def marcada(tabla, elemento, nivel, clase):
    return clase in tabla.get(elemento, {}).get(nivel, "").split()


def main():
    lineas = ["PRUEBA 'TODO SIRVE' RELEIDA (sin volver a medir). Puntos de victorias por +10 % del elemento (meta 1,5 a 6).",
              "Referencia: espejo justo (margen 0). Escala propia de cada raza y nivel. 'no' = la raza no lleva el elemento; 'tope' = ya esta en el limite",
              "(medir +100 % y dividir por 10 no vale); '~' = no se distingue del azar (2 errores del margen; no incluye el error de la escala).", ""]
    controles = []
    for nivel in NIVELES:
        k = {c: escala(nivel, c) for c in CLASES}
        lineas.append(f"Nivel {nivel}. Escala propia (puntos de victorias por 0,01 de margen, +/- su error):")
        lineas.append("  " + "  ".join(f"{c} {v[0]:.1f}+/-{v[1]:.1f}" for c, v in k.items()))
        fuerza = {}
        for c in CLASES:
            m = [DATOS["sensibilidad"][nivel][x]["clases"][c]["margen"] for x in ("dano", "vida")]
            por_ciento = st.mean(m) / (100 * math.log(1.03))
            fuerza[c] = por_ciento * k[c][0] * 100
        lineas.append("  Puntos de victorias por 1 % de fuerza (referencia 0): " + "  ".join(f"{c} {v:.1f}" for c, v in fuerza.items()) + f" | mediana {st.median(fuerza.values()):.1f}")
        lineas.append("  elemento".ljust(22) + "".join(c.rjust(8) for c in CLASES) + "promedio*".rjust(11))
        for elemento, t in DATOS["vivos"].get(nivel, {}).items():
            celdas, validas = [], []
            for c in CLASES:
                v = t["clases"][c]
                valor = k[c][0] * v["margen"] * 10          # margen del +100 % / 10, en puntos
                ruido = abs(v["margen"]) < 2 * v["error_margen"]
                if marcada(SIN_ELEMENTO, elemento, nivel, c):
                    celdas.append("no")
                    controles.append((nivel, c, elemento, valor, v["gana"]))
                elif marcada(EN_EL_TOPE, elemento, nivel, c):
                    celdas.append("tope")
                else:
                    celdas.append(f"{valor:.1f}" + ("~" if ruido else ""))
                    validas.append(valor)
            promedio = f"{st.mean(validas):.1f}" if validas else "-"
            if elemento == "rasgo:Cooldown":
                promedio = "no vale"
            lineas.append(f"  {elemento}".ljust(22) + "".join(x.rjust(8) for x in celdas) + promedio.rjust(11))
        lineas.append("")
    valores = [x[3] for x in controles]
    lineas.append("* promedio solo de las razas que tienen el elemento y no estan en el tope.")
    lineas.append(f"Control del azar: {len(valores)} celdas sin el elemento dan entre {min(valores):.1f} y {max(valores):.1f} puntos (raiz cuadratica media "
                  f"{math.sqrt(st.mean(v * v for v in valores)):.2f}); sus victorias van de {min(x[4] for x in controles):.0%} a {max(x[4] for x in controles):.0%}.")
    SALIDA.write_text("\n".join(lineas) + "\n", encoding="utf-8")
    print("\n".join(lineas))


if __name__ == "__main__":
    main()

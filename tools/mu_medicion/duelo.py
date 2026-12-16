"""Cuanto dura un duelo con los numeros del diseno (cuenta a mano, no es el juego: las formulas nuevas aun no estan programadas).

Personaje lleno, escala B (mapa §39): golpe 50.000, vida 200.000. Defensa hasta 60 % (stats 30 + items 30), esquiva 30 %,
acierto 100 %, 1,2 golpes por segundo (supuesto). Buffs al maximo, cada clase con los suyos sobre si misma (mapa §6-§16).
Duracion = vida efectiva / (dano por segundo - curacion por segundo).

Uso: python -I -X utf8 duelo.py
"""

HIT, LIFE, DEFENSE, DODGE, HPS = 50_000, 200_000, 0.60, 0.30, 1.2

# vida: factor de vida maxima; reduccion: dano recibido que se quita ademas de la defensa; dano: factor del golpe;
# mecanica: 1,25 con mecanica bien hecha, 1,12 sin mecanica (regla R1); cura: fraccion de vida maxima por segundo.
CLASSES = {
    "BM": dict(vida=2.00, reduccion=0.00, dano=1.00, mecanica=1.25, cura=0.0),    # Swell Life +100 %
    "GM": dict(vida=1.00, reduccion=0.50, dano=1.20, mecanica=1.25, cura=0.0),    # Barrera 50 %, Expansion +20 %
    "Elf": dict(vida=1.00, reduccion=0.17, dano=1.20, mecanica=1.25, cura=0.075), # Greater Damage/Defense +20 %, Heal 15 % cada 2 s
    "DM": dict(vida=1.00, reduccion=0.00, dano=1.20, mecanica=1.12, cura=0.0),    # Arma encantada +20 %
    "LE": dict(vida=1.00, reduccion=0.00, dano=1.06, mecanica=1.12, cura=0.0),    # Critico +20 % (crit supuesto 30 %)
    "SUM": dict(vida=0.90, reduccion=0.12, dano=1.30, mecanica=1.25, cura=0.0),   # Berserker +30 % (-10 % vida), Weakness -20 %
    "RF": dict(vida=1.20, reduccion=0.08, dano=1.00, mecanica=1.12, cura=0.0),    # Vida +20 %, bloqueo
}


def seconds(attacker, defender, potion, heal_factor=1.0, buff_factor=1.0, pvp=1.0):
    """buff_factor recorta los buffs de vida y reduccion entre jugadores (1 = completos)."""
    a, d = CLASSES[attacker], CLASSES[defender]
    life = LIFE * (1 + (d["vida"] - 1) * buff_factor)
    mitigation = (1 - DEFENSE) * (1 - d["reduccion"] * buff_factor)
    damage = HIT * HPS * (1 - DODGE) * a["dano"] * a["mecanica"] * mitigation * pvp
    healing = life * (potion + d["cura"] * heal_factor)
    return life / (damage - healing) if damage > healing else float("inf")


def table(title, **rules):
    print(f"\n{title}\nataca \\ defiende " + " ".join(f"{d:>6}" for d in CLASSES))
    values = []
    for a in CLASSES:
        row = [seconds(a, d, **rules) for d in CLASSES]
        values += row
        print(f"{a:>16} " + " ".join(f"{'nunca' if v == float('inf') else f'{v:.0f}':>6}" for v in row))
    finite = sorted(v for v in values if v != float("inf"))
    print(f"nunca mueren: {len(values) - len(finite)} de {len(values)}; mediana {finite[len(finite) // 2]:.0f} s")


def best_pvp(**rules):
    """Factor de dano entre jugadores que deja la mediana de los duelos en 18 s."""
    low, high = 0.05, 5.0
    for _ in range(40):
        middle = (low + high) / 2
        values = sorted(seconds(a, d, pvp=middle, **rules) for a in CLASSES for d in CLASSES)
        low, high = (middle, high) if values[len(values) // 2] > 18 else (low, middle)
    return round(low, 2)


if __name__ == "__main__":
    table("Como esta decidido (pocion 5 %/s, Heal y buffs completos)", potion=0.05)
    proposal = dict(potion=0.025, heal_factor=1 / 3, buff_factor=0.5)
    factor = best_pvp(**proposal)
    table(f"Propuesta: pocion 2,5 %/s, Heal a 1/3, buffs de vida y reduccion a la mitad entre jugadores, dano x{factor}", pvp=factor, **proposal)

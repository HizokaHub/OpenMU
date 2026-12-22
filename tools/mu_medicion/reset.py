"""Cuanto cuesta un reset (nivel 10 a 400) con las formulas del codigo del juego.

Formulas copiadas de: GameContext.DefaultExperienceFormula y AttackableExtensions.CalculateBaseExperience.
Uso: python -I -X utf8 reset.py
"""

RATE = 500          # velocidad real (gratis): se anuncia x1000 con la tabla al doble; VIP 600, Premium 700
JAIL_BONUS = 1.25   # jaulas: +25 % de EXP


def exp_table(level: int) -> float:
    if level == 0:
        return 0
    value = 10 * (level + 8) * (level - 1) ** 2
    if level >= 256:
        value += 1000 * (level - 247) * (level - 256) ** 2
    return value


def base_exp(monster: int, killer: int) -> float:
    exp = (monster + 25) * monster / 3.0
    if killer > monster + 10:
        exp *= (monster + 10) / killer
    if monster >= 65:
        exp += (monster - 64) * (monster // 4)
    return max(exp, 0) * 1.25


def kills_for_reset(monster_at, rate=RATE, start=10, end=400):
    level, experience, kills = start, exp_table(start), 0
    while level < end:
        experience += base_exp(monster_at(level), level) * rate
        kills += 1
        while level < end and experience >= exp_table(level + 1):
            level += 1
    return kills


ROUTES = {
    "ruta por mapas (10, 50, 80, 100, 120, 130)": lambda l: 10 if l < 50 else 50 if l < 100 else 80 if l < 200 else 100 if l < 280 else 120 if l < 340 else 130,
    "todo en monstruo nivel 100": lambda l: 100,
    "todo en monstruo nivel 130": lambda l: 130,
}

if __name__ == "__main__":
    print("EXP de 10 a 400:", f"{exp_table(400) - exp_table(10):,.0f}")
    for name, route in ROUTES.items():
        print(f"{name}: {kills_for_reset(route):,} muertes por reset (VIP x1200: {kills_for_reset(route, 600):,}; Premium x1400: {kills_for_reset(route, 700):,})")

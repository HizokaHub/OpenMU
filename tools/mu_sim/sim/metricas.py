"""Lo que se mide en una corrida."""
from collections import defaultdict
from statistics import median


def grupo(resets):
    if resets <= 5:
        return "nuevo (0-5 resets)"
    if resets < 130:
        return "medio (6-129)"
    return "veterano (130+)"


class Metricas:
    def __init__(self):
        self.eventos = defaultdict(lambda: {"turnos": 0, "asistentes": 0, "turnos_vacios": 0,
                                            "cancelados": 0, "salas": 0, "salas_de_uno": 0,
                                            "por_rango": [0] * 8, "por_hora": [0] * 24})
        # (actividad, grupo) -> [utilidad, minutos, resets_exp, zen, valor_objetos, veces]
        self.valor = defaultdict(lambda: [0.0] * 6)
        self.minutos = defaultdict(lambda: defaultdict(float))   # persona -> actividad -> minutos
        self.zen_fuentes = defaultdict(float)
        self.joyas_fuentes = defaultdict(lambda: defaultdict(int))   # joya -> de dónde salió
        self.zen_sumideros = defaultdict(float)
        self.semanas = []
        self.exp_de_premios = 0.0
        self.exp_perdida = 0.0
        self.zen_perdido_por_tope = 0.0
        self.castillo_sin_batalla = 0
        self.cambios_de_dueno = 0

    def turno(self, nombre, asistentes, rangos, hora):
        e = self.eventos[nombre]
        e["turnos"] += 1
        e["asistentes"] += len(asistentes)
        e["turnos_vacios"] += not asistentes
        e["por_hora"][hora] += len(asistentes)
        for r in rangos:
            e["por_rango"][r] += 1

    def actividad(self, nombre, resets, utilidad, minutos, resets_exp, zen, objetos):
        fila = self.valor[(nombre, grupo(resets))]
        for i, v in enumerate((utilidad, minutos, resets_exp, zen, objetos, 1)):
            fila[i] += v

    def semana(self, numero, mundo):
        activos = [j for j in mundo.jugadores if j.activo]
        if not activos:
            return
        joyas = defaultdict(int)
        for j in activos:
            for clave, cantidad in j.inv.joyas.items():
                joyas[clave] += cantidad
        esc = mundo.objetos.escalon_maximo
        n = len(activos)
        self.semanas.append({
            "semana": numero,
            "activos": n,
            "zen_total": sum(j.zen for j in activos),
            "zen_mediano": median(j.zen for j in activos),
            "joyas": dict(joyas),
            "precios": {k: round(v) for k, v in mundo.mercado.precios.items()},
            "resets_mediano": median(j.resets_totales(mundo.config) for j in activos),
            "resets_maximo": max(j.resets_totales(mundo.config) for j in activos),
            "en_1000": sum(j.resets_totales(mundo.config) >= mundo.config["progresion"]["resets_maximos"] for j in activos),
            "con_grand": sum(j.grand > 0 for j in activos),
            "grand_en_rango_bajo": sum(j.grand > 0 and j.resets_de_sala(mundo.config) <= 90 for j in activos),
            "pct_llenos": 100 * sum(j.dia_stats_llenos is not None for j in activos) / n,
            "pct_set": 100 * sum(j.dia_set is not None for j in activos) / n,
            "piezas_definitivas": sum(len(j.inv.definitivas(esc)) for j in activos) / n,
            "ancient": sum(sum(j.inv.ancient) for j in activos) / n,
            "ancient_completo_pct": 100 * sum(all(j.inv.ancient) for j in activos) / n,
        })

    def resultado(self):
        return {
            "eventos": {k: v for k, v in self.eventos.items()},
            "valor": {f"{a}|{g}": v for (a, g), v in self.valor.items()},
            "minutos": {p: dict(d) for p, d in self.minutos.items()},
            "zen_fuentes": dict(self.zen_fuentes),
            "zen_sumideros": dict(self.zen_sumideros),
            "semanas": self.semanas,
            "joyas_fuentes": {k: dict(v) for k, v in self.joyas_fuentes.items()},
            "exp_de_premios": self.exp_de_premios,
            "exp_perdida": self.exp_perdida,
            "zen_perdido_por_tope": self.zen_perdido_por_tope,
            "castillo_sin_batalla": self.castillo_sin_batalla,
            "cambios_de_dueno": self.cambios_de_dueno,
        }

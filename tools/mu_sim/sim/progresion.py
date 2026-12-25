"""EXP, niveles, resets, poder del personaje y velocidad de caza."""
from bisect import bisect_right

RANGOS = ["sin reset 30-200", "sin reset 201-400", "1-5", "6-20", "21-40", "41-60", "61-90", "91+"]


def tabla_exp(nivel_maximo):
    """La misma fórmula que usa el servidor (GameContext.DefaultExperienceFormula)."""
    tabla = [0, 0]
    for nivel in range(1, nivel_maximo + 1):
        valor = 10 * (nivel + 8) * (nivel - 1) ** 2
        if nivel >= 256:
            valor += 1000 * (nivel - 247) * (nivel - 256) ** 2
        if nivel == 1:
            tabla[1] = valor
        else:
            tabla.append(valor)
    return tabla


def exp_base(nivel_monstruo, nivel_jugador):
    """CalculateBaseExperience del servidor (sin multiplicadores)."""
    valor = (nivel_monstruo + 25) * nivel_monstruo / 3.0
    if nivel_jugador > nivel_monstruo + 10:
        valor *= (nivel_monstruo + 10) / nivel_jugador
    if nivel_monstruo >= 65:
        valor += (nivel_monstruo - 64) * (nivel_monstruo / 4)
    return max(valor, 0) * 1.25


def rango(resets, nivel):
    """Sala por rango (8 rangos, §51). Con 1 o más resets manda el número de resets."""
    if resets == 0:
        return 0 if nivel <= 200 else 1
    for indice, tope in enumerate((5, 20, 40, 60, 90), start=2):
        if resets <= tope:
            return indice
    return 7


def tramo(indice_rango):
    """Tramo de premio: 1-2, 3-4, 5-6, 7-8."""
    return indice_rango // 2


class Zona:
    def __init__(self, nombre, nivel, vida, defensa, escalon, exp=1.0, objetos=1.0,
                 resets_min=0, resets_max=10 ** 9, clave=None):
        self.nombre = nombre
        self.clave = clave or nombre
        self.nivel = nivel
        self.vida = vida
        self.defensa = defensa
        self.escalon = escalon
        self.exp = exp
        self.objetos = objetos
        self.resets_min = resets_min
        self.resets_max = resets_max


class Progresion:
    """Cálculos de progresión a partir de la configuración."""

    def __init__(self, config):
        self.c = config
        p = config["progresion"]
        self.nivel_maximo = p["nivel_maximo"]
        self.tabla = tabla_exp(self.nivel_maximo)
        self.exp_inicio_reset = self.tabla[p["nivel_tras_reset"]]
        self.exp_tope = self.tabla[self.nivel_maximo]
        self.exp_de_un_reset = self.exp_tope - self.exp_inicio_reset
        # zen por muerte = factor × EXP base: así un reset gratis deja «por_reset» de zen.
        self.factor_zen = config["zen"]["por_reset"] * p["exp_normal"] / self.exp_de_un_reset
        self._acumulado = {}
        self.zonas = [Zona(z["nombre"], z["nivel"], z["vida"], z["defensa"], z["escalon"], resets_min=z.get("resets_min", 0))
                      for z in config["zonas"]]
        self.zona_alta = self.zonas[-1]
        self.jaulas = self._crear_jaulas()
        lot = config["land_of_trials"]
        self.land_of_trials = Zona("Land of Trials", lot["nivel"], lot["vida"], 0.3, 5, exp=lot["exp"])

    def _crear_jaulas(self):
        j = self.c["jaulas"]
        alta = self.zona_alta
        jaulas = []
        for indice, ((desde, hasta), fuerza) in enumerate(zip(j["rangos"], j["fuerza"])):
            jaulas.append(Zona(f"Jaula {desde}-{hasta}", alta.nivel, alta.vida * fuerza, alta.defensa, 5,
                               exp=j["exp"], objetos=j["objetos"], resets_min=desde, resets_max=hasta,
                               clave="jaula"))
        jaulas.append(Zona("Súper spot 131+", alta.nivel, alta.vida * j["fuerza_super"], alta.defensa, 5,
                           exp=j["exp"], objetos=j["objetos"], resets_min=j["rangos"][-1][1] + 1,
                           clave="jaula"))
        return jaulas

    # --- nivel y EXP ---
    def nivel(self, exp):
        return min(self.nivel_maximo, max(1, bisect_right(self.tabla, exp) - 1))

    def _muertes_acumuladas(self, nivel_monstruo):
        """K[n] = muertes (a ×1) necesarias para ir del nivel 1 al n contra ese monstruo."""
        if nivel_monstruo not in self._acumulado:
            lista = [0.0, 0.0]
            for nivel in range(1, self.nivel_maximo):
                delta = self.tabla[nivel + 1] - self.tabla[nivel]
                lista.append(lista[-1] + delta / exp_base(nivel_monstruo, nivel))
            self._acumulado[nivel_monstruo] = lista
        return self._acumulado[nivel_monstruo]

    def muertes_en(self, nivel_monstruo, exp):
        k = self._muertes_acumuladas(nivel_monstruo)
        nivel = self.nivel(exp)
        if nivel >= self.nivel_maximo:
            return k[self.nivel_maximo]
        parte = (exp - self.tabla[nivel]) / (self.tabla[nivel + 1] - self.tabla[nivel])
        return k[nivel] + parte * (k[nivel + 1] - k[nivel])

    def exp_en(self, nivel_monstruo, muertes):
        k = self._muertes_acumuladas(nivel_monstruo)
        if muertes >= k[self.nivel_maximo]:
            return self.exp_tope
        nivel = max(1, bisect_right(k, muertes) - 1)
        parte = (muertes - k[nivel]) / (k[nivel + 1] - k[nivel])
        return self.tabla[nivel] + parte * (self.tabla[nivel + 1] - self.tabla[nivel])

    def multiplicador(self, vip, happy_hour=False):
        p = self.c["progresion"]
        base = {"gratis": p["exp_normal"], "vip": p["exp_vip"], "premium": p["exp_premium"]}[vip]
        if happy_hour:
            base *= 1.5
        return min(base, p["tope_multiplicador"])

    def bono_zen(self, vip):
        z = self.c["zen"]
        return 1.0 + {"gratis": 0.0, "vip": z["bono_vip"], "premium": z["bono_premium"]}[vip]

    def costo_reset(self, numero):
        for hasta, costo in self.c["progresion"]["costo_reset"]:
            if numero <= hasta:
                return costo
        return self.c["progresion"]["costo_reset"][-1][1]

    # --- poder y caza ---
    def puntos(self, clase, resets, nivel):
        datos = self.c["clases"][clase]
        p = self.c["progresion"]
        por_nivel = p["puntos_por_nivel_rapidas"] if datos["rapida"] else p["puntos_por_nivel"]
        total = (resets * (self.nivel_maximo - 1) + nivel - 1) * por_nivel
        return min(total, datos["stats"] * p["tope_por_stat"])

    def stats_llenos(self, clase, resets, nivel):
        datos = self.c["clases"][clase]
        return self.puntos(clase, resets, nivel) >= datos["stats"] * self.c["progresion"]["tope_por_stat"]

    def golpe(self, clase, resets, nivel, equipo):
        """equipo va de 0 (nada) a 1 (set completo +15 excelente)."""
        p = self.c["progresion"]
        puntos = self.puntos(clase, resets, nivel)
        tope = p["tope_por_stat"]
        principal = min(tope, puntos * p["parte_stat_principal"])
        segundo = min(tope, puntos * (1 - p["parte_stat_principal"]))
        e = p["curva_exponente"]
        stats = p["dano_stats_base"] * (principal / tope) ** e * (1 + (segundo / tope) ** e)
        minimo = p["equipo_minimo"]
        # un piso de 120 para que un personaje nuevo pueda con Lorencia
        return max(120.0, 2 * stats * (minimo + (1 - minimo) * equipo))

    def segundos_por_monstruo(self, zona, golpe):
        return zona.vida / ((1 - zona.defensa) * golpe * self.c["caza"]["golpes_por_segundo"])

    def muertes_por_hora(self, zona, golpe):
        caza = self.c["caza"]
        t = self.segundos_por_monstruo(zona, golpe)
        if t > caza["segundos_maximos_por_monstruo"]:
            return 0.0
        return min(caza["tope_muertes_por_hora"],
                   3600 * caza["enemigos_a_la_vez"] / (t + caza["segundos_entre_muertes"]))

    def zonas_posibles(self, resets, dueno_castillo=False):
        """Mapas normales, las jaulas cuyo rango no superó y, si es del gremio dueño, Land of Trials.

        Quien tiene MÁS resets que el rango de una jaula no puede entrar (§43).
        """
        posibles = [z for z in self.zonas if resets >= z.resets_min]
        mias = [j for j in self.jaulas if resets <= j.resets_max] if self.c["jaulas"]["activas"] else []
        if mias and resets >= 1:
            posibles.append(mias[0])
        if dueno_castillo:
            posibles.append(self.land_of_trials)
        return posibles

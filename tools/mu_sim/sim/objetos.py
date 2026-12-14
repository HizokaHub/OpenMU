"""Objetos, joyas, caída y mejoras (+1 a +15, opciones, alas)."""
import math

CLAVES_JOYA = ("bless", "soul", "chaos", "life", "creation", "opcion", "talisman", "amuleto", "pluma")


def poisson(rng, media):
    if media <= 0:
        return 0
    if media > 30:
        return max(0, int(round(rng.gauss(media, math.sqrt(media)))))
    limite, k, producto = math.exp(-media), 0, rng.random()
    while producto > limite:
        k += 1
        producto *= rng.random()
    return k


class Pieza:
    __slots__ = ("escalon", "excelente", "suerte", "nivel", "opciones", "adicional")

    def __init__(self, escalon=1, excelente=False, suerte=False, nivel=0, opciones=0, adicional=0):
        self.escalon = escalon
        self.excelente = excelente
        self.suerte = suerte
        self.nivel = nivel
        self.opciones = opciones
        self.adicional = adicional

    def puntaje(self):
        """0 a 1: cuánto aporta esta pieza frente a la mejor posible."""
        valor = 0.35 * self.escalon / 5 + 0.45 * self.nivel / 15
        if self.excelente:
            valor += 0.10 + 0.10 * self.opciones / 6
        return valor

    def definitiva(self, escalon_maximo):
        return self.excelente and self.escalon >= escalon_maximo


class Inventario:
    def __init__(self, n_piezas):
        self.joyas = {clave: 0 for clave in CLAVES_JOYA}
        self.piezas = [None] * n_piezas
        self.ancient = [False] * n_piezas
        self.venta = []           # piezas excelentes de otra clase/repetidas: ("pieza", clase, ranura)
        self.venta_ancient = []   # ("ancient", clase, ranura)
        self.alas = 0
        self.mala_suerte = {}     # fallos seguidos por receta (§62)

    def puntaje_equipo(self):
        base = sum(p.puntaje() for p in self.piezas if p) / len(self.piezas)
        return base + 0.10 * sum(self.ancient) / len(self.ancient)   # §53: set ancient ≈ +10 %

    def set_completo(self, escalon_maximo, nivel=15):
        return all(p and p.definitiva(escalon_maximo) and p.nivel >= nivel for p in self.piezas)

    def definitivas(self, escalon_maximo):
        return [p for p in self.piezas if p and p.definitiva(escalon_maximo)]


class Objetos:
    """Reglas de caída y mejora según la configuración."""

    def __init__(self, config, rng):
        self.c = config
        self.rng = rng
        self.escalon_maximo = config["sets"]["escalones"]
        self.n_piezas = config["sets"]["piezas"]
        self.clases = list(config["clases"])
        self.pesos_clases = [config["clases"][c]["peso"] for c in self.clases]

    def escalon_de(self, zona):
        return self.escalon_maximo if self.c["sets"]["modo"] == "todos" else zona.escalon

    # --- recibir piezas ---
    def recibir_excelente(self, inv, clase, clase_pieza, ranura, escalon, suerte, opciones, registro=None):
        """Se la pone si le sirve; si no, queda para vender. Devuelve True si se la puso."""
        nueva = Pieza(escalon, True, suerte, 0, opciones)
        if clase_pieza == clase:
            actual = inv.piezas[ranura]
            if actual is None or nueva.puntaje() > actual.puntaje() and not actual.definitiva(self.escalon_maximo):
                inv.piezas[ranura] = nueva
                return True
            if (nueva.definitiva(self.escalon_maximo) and actual.definitiva(self.escalon_maximo)
                    and suerte and not actual.suerte and actual.nivel <= 6):
                nueva.nivel, nueva.opciones = actual.nivel, max(opciones, actual.opciones)
                inv.piezas[ranura] = nueva
                return True
        if escalon >= self.escalon_maximo:
            inv.venta.append(("pieza", clase_pieza, ranura, suerte, opciones))
        elif registro is not None:
            registro["zen_npc"] += self.c["mercado"]["precio_npc"]["pieza"]
        return False

    def recibir_ancient(self, inv, clase, ranura=None):
        """Ancient de la clase de quien la gana (§53), ranura al azar."""
        if ranura is None:
            ranura = self.rng.randrange(self.n_piezas)
        if inv.ancient[ranura]:
            inv.venta_ancient.append(("ancient", clase, ranura))
            return False
        inv.ancient[ranura] = True
        return True

    def excelente_al_azar(self, inv, clase, escalon, registro=None, de_su_clase=False):
        clase_pieza = clase if de_su_clase else self.rng.choice(self.clases)
        suerte = self.rng.random() < self.c["caida"]["excelente_suerte"]
        opciones = 2 if self.rng.random() < self.c["caida"]["excelente_dos_opciones"] else 1
        return self.recibir_excelente(inv, clase, clase_pieza, self.rng.randrange(self.n_piezas),
                                      escalon, suerte, opciones, registro)

    # --- caída al cazar ---
    def caida(self, inv, clase, muertes, zona):
        """Aplica la caída de «muertes» monstruos. Devuelve lo obtenido."""
        caida = self.c["caida"]
        rng = self.rng
        obtenido = {"joyas": {}, "excelentes": 0, "zen_npc": 0, "ancient": 0}
        efectivas = muertes * zona.objetos
        for joya, probabilidad in caida["joyas"].items():
            n = poisson(rng, efectivas * probabilidad)
            if n:
                inv.joyas[joya] += n
                obtenido["joyas"][joya] = n
        escalon = self.escalon_de(zona)
        for _ in range(poisson(rng, efectivas * caida["excelente"])):
            obtenido["excelentes"] += 1
            if rng.random() < caida["piezas_de_set"] / caida["piezas_posibles"]:
                self.excelente_al_azar(inv, clase, escalon, obtenido)
            else:
                obtenido["zen_npc"] += self.c["mercado"]["precio_npc"]["pieza"]
        normales = poisson(rng, efectivas * caida["objeto_normal"])
        obtenido["zen_npc"] += normales * self.c["mercado"]["objeto_normal_npc"]
        propias = poisson(rng, normales * self.n_piezas / caida["piezas_posibles"])
        for _ in range(min(propias, 8)):
            ranura = rng.randrange(self.n_piezas)
            nivel = rng.choices(range(5), caida["objeto_normal_niveles"])[0]
            nueva = Pieza(escalon, False, rng.random() < caida["objeto_normal_suerte"], nivel)
            actual = inv.piezas[ranura]
            if actual is None or (not actual.excelente and nueva.puntaje() > actual.puntaje()):
                inv.piezas[ranura] = nueva
        if zona.nombre == "Land of Trials":
            for _ in range(poisson(rng, muertes * self.c["land_of_trials"]["ancient_por_muerte"])):
                self.recibir_ancient(inv, clase)
                obtenido["ancient"] += 1
        if zona.escalon == 3:
            plumas = poisson(rng, efectivas * self.c["alas"]["pluma_en_icarus"])
            if plumas:
                inv.joyas["pluma"] += plumas
                obtenido["joyas"]["pluma"] = plumas
        return obtenido

    # --- mejoras ---
    def probabilidad_chaos(self, pieza, talisman=False, bono=0.0):
        m = self.c["mejoras"]
        p = m["chaos_exito"][pieza.nivel - m["soul_hasta"]] + bono
        if pieza.suerte:
            p += m["chaos_suerte"]
        if pieza.excelente:
            p -= m["chaos_castigo_excelente"]
        if talisman:
            p += m["talisman_bono"]
        return min(p, m["chaos_tope"])

    def subir(self, inv, ranura, zen, bono_chaos=0.0):
        """Un intento de subir 1 nivel. Devuelve (intentado, zen_gastado)."""
        m = self.c["mejoras"]
        pieza = inv.piezas[ranura]
        joyas = inv.joyas
        if pieza is None or pieza.nivel >= 15:
            return False, 0
        if pieza.nivel < m["bless_hasta"]:
            if joyas["bless"] < 1:
                return False, 0
            joyas["bless"] -= 1
            pieza.nivel += 1
            return True, 0
        if pieza.nivel < m["soul_hasta"]:
            if joyas["soul"] < 1:
                return False, 0
            joyas["soul"] -= 1
            if self.rng.random() < m["soul_exito"] + (m["soul_suerte"] if pieza.suerte else 0):
                pieza.nivel += 1
            else:
                pieza.nivel = m["bless_hasta"] - 1 if pieza.nivel == m["bless_hasta"] else 0
            return True, 0
        i = pieza.nivel - m["soul_hasta"]
        costo, bless, soul = m["chaos_zen"][i], m["chaos_bless"][i], m["chaos_soul"][i]
        if zen < costo or joyas["chaos"] < 1 or joyas["bless"] < bless or joyas["soul"] < soul:
            return False, 0
        joyas["chaos"] -= 1
        joyas["bless"] -= bless
        joyas["soul"] -= soul
        talisman = pieza.nivel >= 12 and joyas["talisman"] > 0
        if talisman:
            joyas["talisman"] -= 1
        receta = (pieza.nivel, bool(pieza.excelente))
        if self.combinar(inv, receta, self.probabilidad_chaos(pieza, talisman, bono_chaos)):
            pieza.nivel += 1
        elif pieza.nivel >= 12 and not talisman and joyas["amuleto"] > 0:
            joyas["amuleto"] -= 1          # §35: no se junta con el talismán
        elif pieza.excelente:
            pieza.nivel = m["excelente_vuelve_a"]
        else:
            inv.piezas[ranura] = None
        return True, costo

    def combinar(self, inv, receta, probabilidad):
        """Tira en la Chaos Machine con el contador de mala suerte: +2 puntos por fallo seguido."""
        bono = inv.mala_suerte.get(receta, 0) * self.c["mejoras"]["mala_suerte_por_fallo"]
        if self.rng.random() < probabilidad + bono:
            inv.mala_suerte.pop(receta, None)
            return True
        inv.mala_suerte[receta] = inv.mala_suerte.get(receta, 0) + 1
        return False

    def agregar_opcion(self, inv, ranura):
        pieza = inv.piezas[ranura]
        if not pieza or not pieza.excelente or pieza.opciones >= 6 or inv.joyas["opcion"] < 1:
            return False
        inv.joyas["opcion"] -= 1
        if self.rng.random() < self.c["mejoras"]["opcion_exito"][pieza.opciones - 1]:
            pieza.opciones += 1
        return True

    def trabajar_equipo(self, inv, zen, bono_chaos=0.0, reserva=0, intentos=25):
        """Lo que un jugador hace en la Chaos Machine en un día. Devuelve el zen gastado."""
        maximo = self.escalon_maximo
        gastado = 0
        for ranura, pieza in enumerate(inv.piezas):
            if pieza and pieza.definitiva(maximo):
                while self.agregar_opcion(inv, ranura):
                    pass
        for _ in range(intentos):
            finales = [(r, p) for r, p in enumerate(inv.piezas) if p and p.definitiva(maximo) and p.nivel < 15]
            if finales:
                bajas = [(r, p) for r, p in finales if p.nivel < 9]
                if bajas:
                    ranura = max(bajas, key=lambda x: x[1].nivel)[0]
                else:
                    ranura = max(finales, key=lambda x: x[1].nivel)[0]
            else:
                # piezas provisorias: solo con joyas que sobran
                provisorias = [(r, p) for r, p in enumerate(inv.piezas)
                               if p and not p.definitiva(maximo)
                               and (p.nivel < 6 and inv.joyas["bless"] > 10
                                    or p.nivel < 9 and inv.joyas["bless"] > 40 and inv.joyas["soul"] > 40)]
                if not provisorias:
                    break
                ranura = min(provisorias, key=lambda x: x[1].nivel)[0]
            hecho, costo = self.subir(inv, ranura, max(0, zen - gastado - reserva), bono_chaos)
            if not hecho:
                break
            gastado += costo
        for pieza in inv.definitivas(maximo):
            if pieza.nivel >= 15 and pieza.adicional < self.c["mejoras"]["life_niveles"] and inv.joyas["life"] > 0:
                inv.joyas["life"] -= 1
                pieza.adicional = pieza.adicional + 1 if self.rng.random() < self.c["mejoras"]["life_exito"] else 0
        gastado += self.trabajar_alas(inv, zen - gastado - reserva)
        return gastado

    def trabajar_alas(self, inv, zen):
        a = self.c["alas"]
        if inv.alas == 0 and zen >= a["zen_ala1"] and inv.joyas["chaos"] >= 1 and inv.definitivas(self.escalon_maximo):
            inv.joyas["chaos"] -= 1
            if self.combinar(inv, "ala1", a["exito_ala1"]):
                inv.alas = 1
            return a["zen_ala1"]
        if inv.alas == 1 and zen >= a["zen_ala2"] and inv.joyas["chaos"] >= 1 and inv.joyas["pluma"] >= 1:
            inv.joyas["chaos"] -= 1
            inv.joyas["pluma"] -= 1
            inv.alas = 2 if self.combinar(inv, "ala2", a["exito_ala2"]) else 0   # §46: al fallar se pierde todo
            return a["zen_ala2"]
        return 0

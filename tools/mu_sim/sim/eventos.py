"""Cómo se juega y qué paga cada evento. Cada función recibe a los que fueron."""
from collections import defaultdict

from .progresion import tramo

EVENTOS_CON_PREMIO_GRANDE = ("blood_castle", "devil_square", "illusion_temple", "doppelganger")
EVENTOS_CON_ENTRADA = EVENTOS_CON_PREMIO_GRANDE + ("chaos_castle", "kanturu", "imperial_guardian")
EVENTOS_CON_EXTRA = EVENTOS_CON_PREMIO_GRANDE + ("crywolf", "kanturu")


class Premio:
    def __init__(self):
        self.resets_exp = 0.0      # EXP en «resets»
        self.zen = 0.0
        self.joyas = defaultdict(int)
        self.pieza_propia = 0      # piezas excelentes de su clase y rango
        self.piezas_azar = 0       # excelentes de cualquier clase (cajas)
        self.ancient = 0
        self.gano = False


class Eventos:
    def __init__(self, mundo):
        self.m = mundo
        self.c = mundo.config["eventos"]
        self.rng = mundo.rng
        self.rotacion_jefe = 0

    # --- ayudas ---
    def por_rango(self, jugadores, cupo, agrupar=None, clave=None):
        """Salas por rango; se abre otra al llenarse (§51)."""
        grupos = defaultdict(list)
        for j in jugadores:
            if clave:
                grupos[clave(j)].append(j)
                continue
            r = j.rango(self.m.prog)
            grupos[agrupar(r) if agrupar else r].append(j)
        for clave, lista in sorted(grupos.items()):
            self.rng.shuffle(lista)
            for i in range(0, len(lista), cupo):
                yield clave, lista[i:i + cupo]

    def joya_al_azar(self, premio, joyas, cantidad):
        for _ in range(cantidad):
            premio.joyas[self.rng.choice(joyas)] += 1

    def premio_grande(self, jugador, premio, gano):
        """Los primeros 3 del día: ganar paga 1 reset de EXP y zen; perder, la mitad (§54)."""
        if jugador.premios_grandes_hoy >= self.c["premios_grandes_por_dia"]:
            return False
        fraccion = self.c["grande_gana_resets"] if gano else self.c["grande_pierde_resets"]
        premio.resets_exp = fraccion
        premio.zen = fraccion * self.m.config["zen"]["por_reset"]
        return True

    def extra(self, jugador, premio):
        """Premio extra al ganar (§55): pieza excelente de la clase y joya de opción."""
        datos = self.c["extra"][self.c["extra"]["nivel"]]
        if self.rng.random() < datos["pieza"]:
            premio.pieza_propia += 1
        if jugador.joyas_extra_semana < datos["joyas_por_semana"] and self.rng.random() < datos["joya"]:
            premio.joyas["opcion"] += 1
            jugador.joyas_extra_semana += 1

    def cerrar(self, nombre, jugador, premio):
        """Aplica el premio grande, el extra y las misiones, y lo entrega."""
        if nombre in EVENTOS_CON_PREMIO_GRANDE:
            primero = self.premio_grande(jugador, premio, premio.gano)
        else:
            primero = jugador.premios_grandes_hoy < self.c["premios_grandes_por_dia"]
        if premio.gano and primero and nombre in EVENTOS_CON_EXTRA:
            self.extra(jugador, premio)
        brazo = self.brazo(nombre, jugador)
        jugador.premios_grandes_hoy += 1
        jugador.eventos_semana += 1
        if jugador.eventos_semana in self.c["misiones_eventos"]:
            premio.joyas["opcion"] += 1
        self.m.entregar(jugador, premio, nombre, brazo, self.duracion(nombre))

    def brazo(self, nombre, jugador):
        """Cada jugador aprende por separado cuánto rinde un evento con y sin premio grande."""
        if nombre in EVENTOS_CON_EXTRA:
            grande = jugador.premios_grandes_hoy < self.c["premios_grandes_por_dia"]
            return f"ev:{nombre}:{'grande' if grande else 'normal'}"
        return f"ev:{nombre}"

    def duracion(self, nombre):
        return self.c[nombre]["duracion"]

    # --- eventos ---
    def jugar(self, nombre, jugadores, hora):
        if not jugadores:
            return
        getattr(self, nombre)(jugadores, hora)

    def blood_castle(self, jugadores, hora):
        d = self.c["blood_castle"]
        for r, sala in self.por_rango(jugadores, d["cupo"]):
            gano = self.rng.random() < min(0.95, d["exito_base"] + d["exito_por_jugador"] * len(sala))
            entrega = self.rng.choice(sala)
            t = tramo(r)
            for j in sala:
                premio = Premio()
                premio.gano = gano
                premio.resets_exp = d["exp_gana"] if gano else d["exp_pierde"]
                if gano:
                    premio.zen = d["zen"][t]
                    cantidad = d["joyas"][t] + (1 if j is entrega else 0)
                    self.joya_al_azar(premio, ("chaos", "bless", "soul"), cantidad)
                self.cerrar("blood_castle", j, premio)

    def devil_square(self, jugadores, hora):
        d = self.c["devil_square"]
        for r, sala in self.por_rango(jugadores, d["cupo"]):
            orden = sorted(sala, key=lambda j: -j.golpe(self.m.prog) * self.rng.uniform(0.7, 1.3))
            t = tramo(r)
            for puesto, j in enumerate(orden):
                premio = Premio()
                premio.gano = puesto < 3
                premio.joyas["chaos"] += d["chaos"][t]
                premio.zen = d["zen"][t] * (2 if puesto == 0 else 1)
                premio.resets_exp = d["exp_podio"] if premio.gano else d["exp"]
                if puesto == 0:
                    self.joya_al_azar(premio, ("bless", "soul"), d["joyas_primero"])
                elif puesto < 3:
                    self.joya_al_azar(premio, ("bless", "soul"), d["joyas_segundo_tercero"])
                self.cerrar("devil_square", j, premio)

    def chaos_castle(self, jugadores, hora):
        d = self.c["chaos_castle"]
        for r, sala in self.por_rango(jugadores, d["cupo"]):
            hay_ganador = self.rng.random() < min(0.9, d["ganador_solo"] + d["ganador_por_jugador"] * (len(sala) - 1))
            ganador = None
            if hay_ganador:
                pesos = [j.golpe(self.m.prog) for j in sala]
                ganador = self.rng.choices(sala, pesos)[0]
            t = tramo(r)
            for j in sala:
                premio = Premio()
                if self.rng.random() < d["participa_probabilidad"]:
                    premio.resets_exp = d["exp_participa"]
                if j is ganador and not j.ganador_chaos_hoy:
                    j.ganador_chaos_hoy = True
                    premio.gano = True
                    premio.resets_exp = d["exp_gana"]
                    premio.zen = d["zen"][t]
                    self.joya_al_azar(premio, ("bless", "soul"), d["joyas"][t])
                    if j.ancient_chaos_semana < d["ancient_por_semana"] and self.rng.random() < d["ancient"][t]:
                        premio.ancient += 1
                        j.ancient_chaos_semana += 1
                self.cerrar("chaos_castle", j, premio)

    def illusion_temple(self, jugadores, hora):
        d = self.c["illusion_temple"]
        for clave, sala in self.por_rango(jugadores, d["maximo"], agrupar=lambda r: r * d["salas"] // 8):
            if len(sala) < d["minimo"]:
                for j in sala:
                    self.m.cancelado("illusion_temple", j)
                continue
            self.rng.shuffle(sala)
            t = tramo(max(j.rango(self.m.prog) for j in sala))
            mitad = len(sala) // 2
            equipos = [sala[:mitad], sala[mitad:]]
            fuerzas = [sum(j.golpe(self.m.prog) for j in e) / len(e) for e in equipos]
            ganador = 0 if self.rng.random() < fuerzas[0] / sum(fuerzas) else 1
            for indice, equipo in enumerate(equipos):
                for j in equipo:
                    premio = Premio()
                    premio.gano = indice == ganador
                    premio.resets_exp = d["exp_gana"] if premio.gano else d["exp_pierde"]
                    premio.zen = d["zen"][min(t, 3)] * (1 if premio.gano else 0.5)
                    if premio.gano and not j.joya_ilusion_hoy:
                        j.joya_ilusion_hoy = True
                        self.joya_al_azar(premio, ("chaos", "bless", "soul"), 1)
                    self.cerrar("illusion_temple", j, premio)

    def doppelganger(self, jugadores, hora):
        d = self.c["doppelganger"]
        for r, grupo in self.por_rango(jugadores, d["grupo_maximo"]):
            gano = self.rng.random() < d["exito"]
            t = tramo(r)
            for j in grupo:
                premio = Premio()
                premio.gano = gano
                premio.resets_exp = d["exp"] if gano else d["exp"] / 2
                premio.zen = d["zen"][t] * (1 if gano else 0.5)
                if gano and not j.joya_doppel_hoy:
                    j.joya_doppel_hoy = True
                    self.joya_al_azar(premio, ("chaos", "bless", "soul"), 1)
                self.cerrar("doppelganger", j, premio)

    def imperial_guardian(self, jugadores, hora):
        d = self.c["imperial_guardian"]
        for r, grupo in self.por_rango(jugadores, d["grupo_maximo"]):
            gano = self.rng.random() < d["exito"]
            for j in grupo:
                premio = Premio()
                premio.gano = gano
                if gano:
                    j.guardian_semana = True         # solo se gasta al terminarla (§54)
                    premio.resets_exp = d["resets"]
                    premio.zen = d["resets"] * self.m.config["zen"]["por_reset"]
                    premio.ancient += 1
                self.cerrar("imperial_guardian", j, premio)

    def crywolf(self, jugadores, hora):
        d = self.c["crywolf"]
        gano = self.rng.random() < d["victoria"]
        self.m.bono_chaos = d["bono_chaos"] if gano else 0.0
        for j in jugadores:
            premio = Premio()
            premio.gano = gano
            if gano:
                premio.resets_exp = d["resets"]
                premio.zen = d["resets"] * self.m.config["zen"]["por_reset"]
                self.joya_al_azar(premio, ("chaos", "bless", "soul"), 1)
            self.cerrar("crywolf", j, premio)

    def kanturu(self, jugadores, hora):
        d = self.c["kanturu"]
        for r, sala in self.por_rango(jugadores, d["cupo"]):
            gano = self.rng.random() < min(0.8, d["exito_base"] + d["exito_por_jugador"] * len(sala))
            for j in sala:
                premio = Premio()
                premio.gano = gano
                self.cerrar("kanturu", j, premio)
                if gano:
                    self.m.torre(j, d["torre_minutos"], d["torre_bono"])

    def sala_de_jefe(self, j):
        """Los 8 rangos de los eventos y, solo en jefes, dos salas de veteranos (§63.3)."""
        r = j.rango(self.m.prog)
        resets = j.resets_de_sala(self.m.config)
        superadas = sum(resets >= minimo for minimo in self.c["jefe"]["salas_veteranas"])
        return r + superadas if superadas else r

    def jefe(self, jugadores, hora):
        d = self.c["jefe"]
        nombre_premio = d["premios"][self.rotacion_jefe % len(d["premios"])]
        for r, sala in self.por_rango(jugadores, d["cupo"], clave=self.sala_de_jefe):
            pesos = [j.golpe(self.m.prog) * self.rng.uniform(0.6, 1.4) for j in sala]
            premios = {j.id: Premio() for j in sala}
            for _ in range(d["joyas"][r]):
                j = self.rng.choices(sala, pesos)[0]
                self.joya_al_azar(premios[j.id], ("chaos", "bless", "soul", "life"), 1)
            ganador = premios[self.rng.choices(sala, pesos)[0].id]
            if nombre_premio in ("talisman", "amuleto", "pluma"):
                ganador.joyas[nombre_premio] += 1
            total = sum(pesos)
            for j, peso in zip(sala, pesos):
                premio = premios[j.id]
                premio.gano = True
                self.m.caza_equivalente(j, d["minutos_de_caza"], premio)
                if d["zen_es_bote"]:
                    premio.zen *= peso / total
                j.jefes_semana += 1
                if j.jefes_semana == self.c["misiones_jefes"]:
                    premio.joyas["opcion"] += 1
                self.m.entregar(j, premio, "jefe", "ev:jefe", d["duracion"])

    def invasion_dorada(self, jugadores, hora):
        d = self.c["invasion_dorada"]
        for r, grupo in self.por_rango(jugadores, 10 ** 6):
            pesos = [j.golpe(self.m.prog) * j.habilidad * self.rng.uniform(0.3, 1.7) for j in grupo]
            premios = {j.id: Premio() for j in grupo}
            cajas = defaultdict(int)
            for _ in range(d["dorados_por_mapa"]):
                libres = [(j, p) for j, p in zip(grupo, pesos) if cajas[j.id] < d["cajas_por_cuenta"]]
                if not libres:
                    break
                j = self.rng.choices([x[0] for x in libres], [x[1] for x in libres])[0]
                cajas[j.id] += 1
                premio = premios[j.id]
                azar = self.rng.random()
                if azar < d["excelente"][r]:
                    premio.piezas_azar += 1
                elif azar < d["excelente"][r] + d["joya"]:
                    self.joya_al_azar(premio, ("chaos", "bless", "soul"), 1)
                else:
                    premio.zen += d["zen"]
            for j in grupo:
                self.m.entregar(j, premios[j.id], "invasion_dorada", "ev:invasion_dorada", d["duracion"])

    def white_wizard(self, jugadores, hora):
        d = self.c["white_wizard"]
        posibles = [j for j in jugadores if not j.bless_mago_hoy]
        ganador = self.rng.choice(posibles) if posibles else None
        for j in jugadores:
            premio = Premio()
            if j is ganador:
                j.bless_mago_hoy = True
                premio.joyas["bless"] += 1
            self.m.entregar(j, premio, "white_wizard", "ev:white_wizard", d["duracion"])

    def castle_siege(self, jugadores, hora):
        d = self.c["castle_siege"]
        gremios = defaultdict(list)
        for j in jugadores:
            if j.gremio is not None:
                gremios[j.gremio].append(j)
        inscritos = {g: l for g, l in gremios.items() if len(l) >= d["gremio_minimo"]}
        if not inscritos:
            self.m.metricas.castillo_sin_batalla += 1
            return
        fuerza = {g: sum(j.golpe(self.m.prog) for j in l) * self.rng.uniform(0.8, 1.2)
                  for g, l in inscritos.items()}
        dueno = max(fuerza, key=fuerza.get)
        if dueno != self.m.gremio_dueno:
            self.m.metricas.cambios_de_dueno += 1
        self.m.gremio_dueno = dueno
        parte = self.m.mercado.pozo_castillo / len(inscritos[dueno])
        self.m.mercado.pozo_castillo = 0.0
        for g, lista in inscritos.items():
            for j in lista:
                premio = Premio()
                premio.gano = g == dueno
                premio.zen = parte if g == dueno else 0.0
                self.m.entregar(j, premio, "castle_siege", "ev:castle_siege", d["duracion"])

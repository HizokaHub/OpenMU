"""Jugadores simulados: clase, VIP, personalidad, horario, aprendizaje."""
from .objetos import Inventario, Pieza
from .progresion import rango

FRANJAS = [(9, 0.15), (14, 0.25), (18, 0.30), (21, 0.25), (1, 0.05)]   # hora de inicio preferida


class Jugador:
    def __init__(self, numero, config, rng, progresion, dia_ingreso=0, nuevo=False):
        self.id = numero
        self.dia_ingreso = dia_ingreso
        self.entro_tarde = nuevo
        clases = list(config["clases"])
        self.clase = rng.choices(clases, [config["clases"][c]["peso"] for c in clases])[0]
        personas = config["personalidades"]
        self.persona = rng.choices(personas, [p["peso"] for p in personas])[0]
        self.nombre_persona = self.persona["nombre"]
        proporcion = config["vip"]["proporcion"]
        self.vip_pagado = rng.choices(list(proporcion), list(proporcion.values()))[0]
        self.dias_regalo = config["vip"]["dias_de_regalo"]
        self.horas = rng.uniform(*self.persona["horas"])
        self.factor_horas = 1.0
        self.inicio = rng.choices([f[0] for f in FRANJAS], [f[1] for f in FRANJAS])[0]
        self.afk = self.persona.get("afk", False)
        # reparto fijo por número, para no alterar el azar del resto
        self.en_grupo = not self.afk and (numero * 37) % 100 < 100 * config["caza"]["grupo_proporcion"]
        self.comerciante = self.persona.get("comerciante", False)
        self.gremio = None
        if self.persona.get("gremio") or (not self.afk and rng.random() < 0.35):
            self.gremio = rng.randrange(4)
        self.habilidad = rng.uniform(0.75, 1.1)          # unos juegan mejor que otros
        self.exp = progresion.tabla[1]
        self.resets = 0                                  # contador (vuelve a 0 con el grand reset)
        self.grand = 0
        self.reserva_exp = 0.0                           # EXP de premios guardada (§63.2)
        self.minutos_caza_hoy = 0.0
        self.zen = 0.0
        self.inv = Inventario(config["sets"]["piezas"])
        # kit de bienvenida (§6.15): set del primer escalón puesto, con suerte, +0
        self.inv.piezas = [Pieza(1, False, True, 0) for _ in range(config["sets"]["piezas"])]
        self.valores = {}                                # aprendizaje: utilidad por minuto
        self.zona = None
        self.activo = True
        self.ocupado_hasta = 0                           # minuto absoluto en que queda libre
        self.zen_hora = 2_000_000.0                      # ingreso reciente, para saber cuánto pagar
        self.horas_jugadas = 0.0
        self.ganado_en_dia = 0.0
        # límites por día y por semana
        self.premios_grandes_hoy = 0
        self.ganador_chaos_hoy = False
        self.joya_ilusion_hoy = False
        self.joya_doppel_hoy = False
        self.bless_mago_hoy = False
        self.eventos_semana = 0
        self.jefes_semana = 0
        self.joyas_extra_semana = 0
        self.guardian_semana = False
        self.ancient_chaos_semana = 0
        # seguimiento
        self.dia_stats_llenos = None
        self.dia_set = None
        self.dia_reset_130 = None
        self.progreso_anterior = 0.0
        self.semanas_frustrado = 0
        self.dia_salida = None

    def vip(self, dia):
        if self.vip_pagado == "gratis" and dia - self.dia_ingreso < self.dias_regalo:
            return "vip"
        return self.vip_pagado

    def resets_totales(self, config):
        return self.grand * config["progresion"]["resets_maximos"] + self.resets

    def resets_de_sala(self, config):
        """Los resets que deciden la sala de rango y las jaulas."""
        if config["progresion"]["grand_reset_baja_de_sala"]:
            return self.resets
        return self.resets_totales(config)

    def poder_resets(self):
        """Resets que cuentan para los puntos: los stats se conservan con el grand reset."""
        return self.resets + self.grand * 1000

    def nivel(self, progresion):
        return progresion.nivel(self.exp)

    def rango(self, progresion):
        return rango(self.resets_de_sala(progresion.c), progresion.nivel(self.exp))

    def golpe(self, progresion):
        return progresion.golpe(self.clase, self.poder_resets(), progresion.nivel(self.exp),
                                min(1.0, self.inv.puntaje_equipo())) * self.habilidad

    def lleno(self, progresion):
        return progresion.stats_llenos(self.clase, self.poder_resets(), progresion.nivel(self.exp))

    def progreso(self, config):
        """Metas del jugador en un número: resets hasta el 130, equipo, set y resets largos."""
        meta = config["progresion"]["resets_stats_llenos"]
        total = self.resets_totales(config)
        return (min(total, meta) / meta + self.inv.puntaje_equipo()
                + max(0, total - meta) / 1000 + self.inv.alas * 0.05)

    # --- aprendizaje ---
    def valor(self, clave, inicial):
        return self.valores.get(clave, inicial)

    def aprender(self, clave, obtenido, peso, inicial):
        anterior = self.valores.get(clave, inicial)
        self.valores[clave] = anterior + peso * (obtenido - anterior)

    def reiniciar_dia(self):
        self.premios_grandes_hoy = 0
        self.ganador_chaos_hoy = False
        self.joya_ilusion_hoy = False
        self.joya_doppel_hoy = False
        self.bless_mago_hoy = False
        self.ganado_en_dia = 0.0
        self.minutos_caza_hoy = 0.0

    def reiniciar_semana(self):
        self.ancient_chaos_semana = 0
        self.eventos_semana = 0
        self.jefes_semana = 0
        self.joyas_extra_semana = 0
        self.guardian_semana = False

"""El bucle del juego: días, horas, eventos, caza, mejoras, mercado y abandono."""
import random
from statistics import median

from .calendario import eventos_de_la_hora, hay_happy_hour
from .eventos import EVENTOS_CON_ENTRADA, Eventos
from .jugador import Jugador
from .mercado import Mercado
from .metricas import Metricas, grupo
from .objetos import Objetos
from .progresion import Progresion, exp_base

SEGMENTO = 10   # minutos de caza antes de volver a mirar el poder del personaje


class Mundo:
    def __init__(self, config, semilla):
        self.config = config
        self.rng = random.Random(semilla)
        self.prog = Progresion(config)
        self.objetos = Objetos(config, self.rng)
        self.mercado = Mercado(config, self.rng, self.objetos)
        self.metricas = Metricas()
        self.eventos = Eventos(self)
        self.dia = 0
        self.hora = 0
        self.gremio_dueno = None
        self.bono_chaos = 0.0
        self._bases_tope = {}
        inicial = config["simulacion"]["jugadores"]
        self.jugadores = [Jugador(i, config, self.rng, self.prog) for i in range(inicial)]
        self.nuevos_pendientes = 0.0
        k = self.prog._muertes_acumuladas
        inicio = config["progresion"]["nivel_tras_reset"]
        # muertes (a ×1) que pide un reset completo contra cada zona
        self.muertes_por_reset = {z.nivel: k(z.nivel)[self.prog.nivel_maximo] - k(z.nivel)[inicio]
                                  for z in self.prog.zonas + self.prog.jaulas + [self.prog.land_of_trials]}

    # ------------------------------------------------------------------ valor
    def utilidad(self, j, resets_exp, zen, objetos):
        """Cuánto le sirve algo a este jugador, expresado en zen."""
        v = self.config["valoracion"]
        peso_exp = v["reset_equivale_zen"] * j.persona["gustos"]["exp"]
        if j.lleno(self.prog):
            peso_exp *= v["exp_despues_de_lleno"]
        return resets_exp * peso_exp + zen + objetos * j.persona["gustos"]["botin"]

    def valor_joya(self, j, joya, cantidad):
        precio = self.mercado.precios.get(joya, 0)
        return cantidad * precio

    def valor_por_muerte(self, j):
        """Valor esperado de la caída de un monstruo para este jugador (sin contar zen)."""
        caida = self.config["caida"]
        precios = self.mercado.precios
        joyas = sum(p * precios[k] for k, p in caida["joyas"].items())
        esc = self.objetos.escalon_maximo
        faltan = sum(not (p and p.definitiva(esc)) for p in j.inv.piezas)
        propia = faltan / (len(j.inv.piezas) * len(self.config["clases"]))
        set_drop = caida["excelente"] * caida["piezas_de_set"] / caida["piezas_posibles"]
        pieza = set_drop * (propia * 2 + (1 - propia) * 0.5) * precios["pieza"]
        return joyas, pieza

    def valor_zona(self, j, zona, muertes_hora, base_drop, puede_exp):
        """Utilidad esperada por hora en una zona."""
        joyas, pieza = base_drop
        if self.objetos.escalon_de(zona) < self.objetos.escalon_maximo:
            pieza *= 0.05 * zona.escalon
        objetos = muertes_hora * zona.objetos * (joyas + pieza)
        mult = self.prog.multiplicador(j.vip(self.dia)) * zona.exp
        resets = muertes_hora * mult / self.muertes_por_reset[zona.nivel] if puede_exp else 0.0
        zen = (muertes_hora * self.prog.factor_zen * self._base_tope(zona.nivel) * self.prog.bono_zen(j.vip(self.dia)))
        if zona.nombre == "Land of Trials":
            objetos += muertes_hora * self.config["land_of_trials"]["ancient_por_muerte"] * self.mercado.precios["ancient"]
        return self.utilidad(j, resets, zen, objetos)

    def _base_tope(self, nivel_monstruo):
        if nivel_monstruo not in self._bases_tope:
            self._bases_tope[nivel_monstruo] = exp_base(nivel_monstruo, self.prog.nivel_maximo)
        return self._bases_tope[nivel_monstruo]

    # ------------------------------------------------------------------ caza
    def muertes_hora(self, j, zona, golpe):
        muertes = self.prog.muertes_por_hora(zona, golpe)
        if j.afk:
            muertes *= self.config["caza"]["eficiencia_afk"]
        return muertes

    def costo_siguiente(self, j):
        """Zen del próximo reset; en el tope, el del grand reset."""
        prog = self.config["progresion"]
        if j.resets >= prog["resets_maximos"] and j.grand < prog["grand_reset_maximo"]:
            return prog["grand_reset_costo"]
        return self.prog.costo_reset(j.resets + 1)

    def puede_resetear(self, j):
        prog = self.config["progresion"]
        if j.resets >= prog["resets_maximos"] and j.grand >= prog["grand_reset_maximo"]:
            return False
        costo = self.costo_siguiente(j)
        if j.poder_resets() >= prog["resets_stats_llenos"]:
            # ya lleno: resetear solo da hitos; guarda zen si está armando su set
            if any(p.nivel < 15 for p in j.inv.definitivas(self.objetos.escalon_maximo)):
                costo += self.config["mejoras"]["zen_guardado_para_subir"]
        return j.zen >= costo

    def elegir_zona(self, j, explorar=False):
        golpe = j.golpe(self.prog)
        dueno = j.gremio is not None and j.gremio == self.gremio_dueno
        opciones = []
        for zona in self.prog.zonas_posibles(j.resets_de_sala(self.config), dueno):
            muertes = self.muertes_hora(j, zona, golpe)
            if muertes > 0:
                opciones.append((zona, muertes))
        if not opciones:
            zona = self.prog.zonas[0]
            return zona, max(self.muertes_hora(j, zona, golpe), 200.0), 0.0
        base_drop = self.valor_por_muerte(j)
        puede_exp = j.nivel(self.prog) < self.prog.nivel_maximo or self.puede_resetear(j)
        valorados = []
        for zona, muertes in opciones:
            valor = self.valor_zona(j, zona, muertes, base_drop, puede_exp)
            valor *= j.valor(f"zona:{zona.nombre}", 1.0)
            if j.persona.get("rutero") and (zona.escalon <= 2 or zona.clave == "jaula"):
                valor *= 2.0
            valorados.append((valor, zona, muertes))
        if explorar:
            valor, zona, muertes = self.rng.choice(valorados)
        else:
            valor, zona, muertes = max(valorados, key=lambda x: x[0])
        return zona, muertes, valor

    def resetear(self, j):
        if j.resets >= self.config["progresion"]["resets_maximos"]:
            self.grand_reset(j)
            return
        costo = self.prog.costo_reset(j.resets + 1)
        j.zen -= costo
        self.metricas.zen_sumideros["resets"] += costo
        j.resets += 1
        j.exp = self.prog.exp_inicio_reset
        self.entregar_reserva(j)
        meta = self.config["progresion"]["resets_stats_llenos"]
        if j.resets == meta and j.dia_reset_130 is None:
            j.dia_reset_130 = self.dia
        hitos = self.config["hitos"]
        if (j.resets >= hitos["desde"] and j.resets % hitos["cada"] == 0
                and (j.grand == 0 or hitos["repetir_tras_grand_reset"])):
            self.hito(j)

    def grand_reset(self, j):
        """Vuelve el contador a 0 conservando todo (§42)."""
        costo = self.config["progresion"]["grand_reset_costo"]
        j.zen -= costo
        self.metricas.zen_sumideros["grand reset"] += costo
        j.grand += 1
        j.resets = 0
        j.exp = self.prog.exp_inicio_reset
        self.entregar_reserva(j)

    def entregar_reserva(self, j):
        """La EXP guardada entra justo después del /reset (§63.2)."""
        if j.reserva_exp > 0:
            paso = min(j.reserva_exp, self.prog.exp_tope - j.exp)
            j.exp += paso
            j.reserva_exp -= paso

    def hito(self, j):
        hitos = self.config["hitos"]
        i = next(n for n, tope in enumerate(hitos["hasta"]) if j.resets <= tope)
        for joya in ("bless", "soul", "life"):
            j.inv.joyas[joya] += hitos[joya][i]
            self.metricas.joyas_fuentes[joya]["hitos"] += hitos[joya][i]
        premios = list(hitos["sorteo"])
        pesos = [hitos["sorteo"][p] for p in premios]
        sorteados = self.rng.choices(premios, pesos, k=hitos["premios"][i])
        if j.resets >= self.config["progresion"]["resets_maximos"]:
            sorteados[0] = "pluma"
        for premio in sorteados:
            if premio in ("opcion", "talisman", "amuleto", "pluma"):   # mascota y fruta no cambian nada aquí
                j.inv.joyas[premio] += 1
                self.metricas.joyas_fuentes[premio]["hitos"] += 1
        self.ganar_zen(j, hitos["zen"][i], "hitos")

    def ganar_zen(self, j, monto, fuente):
        if monto <= 0:
            return
        tope = self.config["zen"]["tope_inventario"]
        ganado = max(0.0, min(monto, tope - j.zen))
        self.metricas.zen_fuentes[fuente] += ganado
        self.metricas.zen_perdido_por_tope += monto - ganado
        j.ganado_en_dia += ganado
        j.zen += ganado

    def gastar_zen(self, j, monto, destino):
        monto = min(monto, max(0.0, j.zen))
        j.zen -= monto
        self.metricas.zen_sumideros[destino] += monto

    def cazar(self, j, minutos, happy_hour):
        if minutos <= 0:
            return
        prog = self.prog
        caza = self.config["caza"]
        explorar = self.rng.random() < caza["exploracion_zonas"]
        vip = j.vip(self.dia)
        total_minutos = minutos
        muertes_por_zona = {}
        botin_por_zona = {}                  # muertes que cuentan para joyas y objetos (§59)
        recortado = False
        limite = caza["horas_botin_completo"] * 60
        exp_ganada = 0.0
        zen = 0.0
        zona = None
        while minutos > 0:
            paso = min(SEGMENTO, minutos)
            minutos -= paso
            if zona is None or j.resets == 0:
                # sin resets el personaje cambia mucho mientras sube: vuelve a elegir
                zona, ritmo, _ = self.elegir_zona(j, explorar)
                j.zona = zona
            else:
                ritmo = self.muertes_hora(j, zona, j.golpe(prog))
            muertes = ritmo * paso / 60
            muertes_por_zona[zona] = muertes_por_zona.get(zona, 0) + muertes
            completos = max(0.0, min(paso, limite - j.minutos_caza_hoy))
            j.minutos_caza_hoy += paso
            factor = (completos + (paso - completos) * caza["botin_despues_del_tope"]) / paso
            recortado = recortado or factor < 1
            botin_por_zona[zona] = botin_por_zona.get(zona, 0) + muertes * factor
            mult = prog.multiplicador(vip, happy_hour) * zona.exp
            if j.en_grupo:
                mult *= caza["grupo_exp"]
            while muertes > 0.5:
                if j.nivel(prog) >= prog.nivel_maximo:
                    if self.puede_resetear(j):
                        self.resetear(j)
                        continue
                    zen += muertes * prog.factor_zen * self._base_tope(zona.nivel)
                    break
                hechas = prog.muertes_en(zona.nivel, j.exp)
                faltan = (prog.muertes_en(zona.nivel, prog.exp_tope) - hechas) / mult
                usar = min(muertes, faltan)
                nueva = prog.exp_tope if usar >= faltan else prog.exp_en(zona.nivel, hechas + usar * mult)
                ganado = max(0.0, nueva - j.exp)
                j.exp = nueva
                exp_ganada += ganado
                # el zen va por monstruo, no por EXP: el grupo sube más rápido pero no junta más
                zen += prog.factor_zen * ganado / mult
                muertes -= usar
                if usar <= 0:
                    break
        zen *= prog.bono_zen(vip)
        self.ganar_zen(j, zen, "caza")
        valor_objetos = 0.0
        muertes_totales = 0.0
        for zona, muertes in muertes_por_zona.items():
            muertes_totales += muertes
            botin = botin_por_zona[zona]
            obtenido = self.objetos.caida(j.inv, j.clase, botin, zona)
            for joya, cantidad in obtenido["joyas"].items():
                self.metricas.joyas_fuentes[joya]["caza"] += cantidad
            self.ganar_zen(j, obtenido["zen_npc"], "venta al NPC")
            zen += obtenido["zen_npc"]
            joyas, pieza = self.valor_por_muerte(j)
            if self.objetos.escalon_de(zona) < self.objetos.escalon_maximo:
                pieza *= 0.05 * zona.escalon
            valor_objetos += botin * zona.objetos * (joyas + pieza)
        horas = total_minutos / 60
        self.gastar_zen(j, self.config["zen"]["gastos_por_hora"] * horas, "pociones y reparaciones")
        if j.zona and j.zona.escalon >= 3 and self.rng.random() < self.config["zen"]["pk_probabilidad_por_hora"] * horas:
            self.gastar_zen(j, j.zen * self.config["zen"]["pk_perdida"], "PK")

        # aprender: cuánto rindió de verdad la zona frente a lo esperado
        resets_exp = exp_ganada / prog.exp_de_un_reset
        utilidad = self.utilidad(j, resets_exp, zen, valor_objetos)
        nombre = j.zona.nombre if j.zona else "-"
        if muertes_totales > 0 and len(muertes_por_zona) == 1 and not recortado:
            esperado = self.valor_zona(j, j.zona, muertes_totales / horas, self.valor_por_muerte(j), True) * horas
            if esperado > 0:
                razon = min(1.5, max(0.3, utilidad / esperado))
                j.aprender(f"zona:{nombre}", razon, caza["aprendizaje"], 1.0)
        clave = "cazar en jaula" if j.zona and j.zona.clave == "jaula" else "cazar en mapa"
        self.metricas.actividad(clave, j.resets, utilidad, total_minutos, resets_exp, zen, valor_objetos)
        self.metricas.minutos[j.nombre_persona][f"caza {nombre}"] += total_minutos

    def caza_equivalente(self, j, minutos, premio):
        """EXP y zen iguales a cazar «minutos» (premios de jefes y Torre de Refinería)."""
        zona, ritmo, _ = self.elegir_zona(j)
        muertes = ritmo * minutos / 60
        mult = self.prog.multiplicador(j.vip(self.dia)) * zona.exp
        premio.resets_exp += muertes * mult / self.muertes_por_reset[zona.nivel]
        premio.zen += muertes * self.prog.factor_zen * self._base_tope(zona.nivel)

    def torre(self, j, minutos, bono):
        from .eventos import Premio
        premio = Premio()
        self.caza_equivalente(j, minutos * (1 + bono), premio)
        self.entregar(j, premio, "torre de refinería", "ev:torre", minutos)
        j.ocupado_hasta += minutos

    # ------------------------------------------------------------------ premios
    def dar_exp(self, j, resets_exp):
        """Devuelve cuánta EXP (en resets) se aprovechó de verdad."""
        prog = self.prog
        if resets_exp <= 0:
            return 0.0
        self.metricas.exp_de_premios += resets_exp
        resto = resets_exp * prog.exp_de_un_reset
        usado = 0.0
        modo = self.config["eventos"]["exp_sobrante"]
        guarda = modo == "se_guarda"
        while resto > 1:
            if j.nivel(prog) >= prog.nivel_maximo:
                if not self.puede_resetear(j):
                    break
                self.resetear(j)
            paso = min(resto, prog.exp_tope - j.exp)
            j.exp += paso
            usado += paso
            resto -= paso
            if not guarda:
                break
        if modo == "reserva" and resto > 1:
            cabe = max(0.0, self.config["eventos"]["reserva_resets"] * prog.exp_de_un_reset - j.reserva_exp)
            guardado = min(resto, cabe)
            j.reserva_exp += guardado
            usado += guardado
            resto -= guardado
        if j.nivel(prog) >= prog.nivel_maximo and self.puede_resetear(j):
            self.resetear(j)
        self.metricas.exp_perdida += max(0.0, resto) / prog.exp_de_un_reset
        return usado / prog.exp_de_un_reset

    def entregar(self, j, premio, nombre, brazo, minutos):
        resets_antes = j.resets
        valor = 0.0
        if self.config["eventos"]["lleno_cobra_zen"] and premio.resets_exp and j.lleno(self.prog):
            premio.zen += premio.resets_exp * self.config["zen"]["por_reset"]
            premio.resets_exp = 0.0
        usado = self.dar_exp(j, premio.resets_exp)
        self.ganar_zen(j, premio.zen, "jefes" if nombre == "jefe" else "eventos")
        for joya, cantidad in premio.joyas.items():
            j.inv.joyas[joya] += cantidad
            self.metricas.joyas_fuentes[joya]["jefes" if nombre == "jefe" else "eventos"] += cantidad
            valor += self.valor_joya(j, joya, cantidad)
        escalon = self.config["eventos"]["escalon_por_rango"][j.rango(self.prog)]
        if self.config["sets"]["modo"] == "todos":
            escalon = self.objetos.escalon_maximo
        registro = {"zen_npc": 0}
        for _ in range(premio.pieza_propia):
            self.objetos.excelente_al_azar(j.inv, j.clase, escalon, registro, de_su_clase=True)
            valor += self.mercado.precios["pieza"] * (1 if escalon >= self.objetos.escalon_maximo else 0.05 * escalon)
        for _ in range(premio.piezas_azar):
            self.objetos.excelente_al_azar(j.inv, j.clase, escalon, registro)
            valor += self.mercado.precios["pieza"] * (0.5 if escalon >= self.objetos.escalon_maximo else 0.02)
        self.ganar_zen(j, registro["zen_npc"], "venta al NPC")
        for _ in range(premio.ancient):
            self.objetos.recibir_ancient(j.inv, j.clase)
            valor += self.mercado.precios["ancient"]
        utilidad = self.utilidad(j, usado, premio.zen, valor)
        por_minuto = utilidad / minutos
        j.aprender(brazo, por_minuto, self.config["caza"]["aprendizaje"], por_minuto)
        self.metricas.actividad(nombre, resets_antes, utilidad, minutos, usado, premio.zen, valor)

    def cancelado(self, nombre, j):
        self.ganar_zen(j, self.config["eventos"]["entrada"], "entrada devuelta")
        self.metricas.eventos[nombre]["cancelados"] += 1
        j.aprender(f"ev:{nombre}:grande", 0.0, 0.1, 0.0)

    # ------------------------------------------------------------------ decidir
    def quiere(self, j, nombre, v_caza, actividades_hoy):
        if nombre in ("jefe",):
            gusto = j.persona["gustos"]["jefe"]
        elif nombre == "castle_siege":
            gusto = j.persona["gustos"]["jefe"] if j.gremio is not None else 0
        else:
            gusto = j.persona["gustos"]["evento"]
        if gusto <= 0:
            return False
        if nombre in EVENTOS_CON_ENTRADA and j.zen < self.config["eventos"]["entrada"]:
            return False
        if j.resets == 0 and j.nivel(self.prog) < self.config["eventos"]["nivel_minimo"]:
            return False
        gusto *= self.config["eventos"]["fatiga"] ** actividades_hoy
        if nombre == "castle_siege":
            return self.rng.random() < min(0.9, 0.5 * gusto)
        if self.rng.random() < self.config["caza"]["exploracion_zonas"] * min(1.0, gusto):
            return True
        brazo = "ev:jefe" if nombre == "jefe" else self.eventos.brazo(nombre, j)
        rinde = j.valor(brazo, 1.3 * v_caza)   # lo que nunca ha probado le parece prometedor
        return rinde * gusto * self.rng.uniform(0.8, 1.2) > v_caza

    # ------------------------------------------------------------------ día
    def horario(self, j, dia_semana):
        """Las horas del día en que se conecta."""
        finde = dia_semana >= 5
        dias = j.persona["dias"] * (1.0 if j.factor_horas >= 1 else 0.8)
        if self.rng.random() > (dias / 7) * (1.1 if finde else 0.96):
            return []
        horas = j.horas * j.factor_horas * (1.2 if finde else 1.0) * self.rng.uniform(0.75, 1.25)
        horas = max(0, min(23, round(horas)))
        inicio = j.inicio + self.rng.choice((-2, -1, 0, 0, 1, 2))
        if j.afk:
            inicio = self.rng.randrange(24)
        return [(inicio + i) % 24 for i in range(horas)]

    def jugar_dia(self):
        dia_semana = (self.config["simulacion"]["dia_inicial_semana"] + self.dia) % 7
        esquema = self.config["calendario"]["esquema"]
        por_hora = [[] for _ in range(24)]
        jugaron = []
        for j in self.jugadores:
            if not j.activo:
                continue
            j.reiniciar_dia()
            horas = self.horario(j, dia_semana)
            if horas:
                jugaron.append((j, len(horas)))
                j.horas_jugadas += len(horas)
                for h in horas:
                    por_hora[h].append(j)
        actividades = {j.id: 0 for j, _ in jugaron}
        for hora in range(24):
            self.jugar_hora(hora, dia_semana, esquema, por_hora[hora], actividades)
        self.cerrar_dia(jugaron)

    def jugar_hora(self, hora, dia_semana, esquema, conectados, actividades):
        self.hora = hora
        base = self.dia * 1440 + hora * 60
        v_caza, ocupados = {}, {}
        for j in conectados:
            zona, _, valor = self.elegir_zona(j)
            j.zona = zona
            v_caza[j.id] = max(valor / 60, 1.0)
            ocupados[j.id] = max(0, min(60, j.ocupado_hasta - base))

        def asistir(j, inicio, nombre):
            duracion = self.eventos.duracion(nombre)
            fin = base + inicio + duracion
            ocupados[j.id] += min(duracion, 60 - inicio)
            j.ocupado_hasta = fin
            actividades[j.id] += 1
            self.metricas.minutos[j.nombre_persona][nombre] += duracion
            if nombre in EVENTOS_CON_ENTRADA:
                self.gastar_zen(j, self.config["eventos"]["entrada"], "entradas")

        for minuto, nombre in eventos_de_la_hora(esquema, dia_semana, hora):
            fueron = []
            for j in conectados:
                if j.ocupado_hasta > base + minuto or minuto >= 60:
                    continue
                if self.quiere(j, nombre, v_caza[j.id], actividades[j.id]):
                    asistir(j, minuto, nombre)
                    fueron.append(j)
            self.metricas.turno(nombre, fueron, [j.rango(self.prog) for j in fueron], hora)
            self.eventos.actual = nombre
            self.eventos.jugar(nombre, fueron, hora)

        # a cualquier hora: Doppelganger e Imperial Guardian
        for nombre in ("imperial_guardian", "doppelganger"):
            fueron = []
            for j in conectados:
                libre = max(0, j.ocupado_hasta - base)
                if libre >= 45:
                    continue
                if nombre == "imperial_guardian" and j.guardian_semana:
                    continue
                if self.quiere(j, nombre, v_caza[j.id], actividades[j.id]):
                    asistir(j, int(libre), nombre)
                    fueron.append(j)
            if fueron:
                self.metricas.turno(nombre, fueron, [j.rango(self.prog) for j in fueron], hora)
                self.eventos.actual = nombre
                self.eventos.jugar(nombre, fueron, hora)

        happy = hay_happy_hour(hora)
        for j in conectados:
            self.cazar(j, 60 - min(60, ocupados[j.id]), happy)

    def cerrar_dia(self, jugaron):
        for j, horas in jugaron:
            reserva = self.costo_siguiente(j) + 1_000_000
            gastado = self.objetos.trabajar_equipo(j.inv, j.zen, self.bono_chaos, reserva)
            j.zen -= gastado
            self.metricas.zen_sumideros["Chaos Machine y alas"] += gastado
            j.zen_hora += 0.3 * (j.ganado_en_dia / max(1, horas) - j.zen_hora)
            j.zen_hora = max(200_000.0, j.zen_hora)
        quemado = self.mercado.zen_quemado
        self.mercado.cerrar_dia(self.jugadores, self.reserva)
        self.metricas.zen_sumideros["comisión del mercado"] += self.mercado.zen_quemado - quemado
        if self.gremio_dueno is None:
            self.mercado.pozo_castillo = 0.0
        for j, _ in jugaron:
            if j.dia_stats_llenos is None and j.lleno(self.prog):
                j.dia_stats_llenos = self.dia - j.dia_ingreso + 1
            if j.dia_set is None and j.inv.set_completo(self.objetos.escalon_maximo):
                j.dia_set = self.dia - j.dia_ingreso + 1

    def reserva(self, j):
        return self.costo_siguiente(j) + 2_000_000

    # ------------------------------------------------------------------ semana
    def cerrar_semana(self, numero):
        self.metricas.semana(numero, self)
        activos = [j for j in self.jugadores if j.activo]
        self._imitar(activos)
        self._abandono(activos)
        for j in self.jugadores:
            j.reiniciar_semana()
        self._entradas_nuevas()

    def _imitar(self, activos):
        """Copia en parte a alguien parecido que avanzó más."""
        peso = self.config["caza"]["copia_de_pares"]
        por_persona = {}
        for j in activos:
            por_persona.setdefault(j.nombre_persona, []).append(j)
        for grupo_pares in por_persona.values():
            for j in grupo_pares:
                otro = self.rng.choice(grupo_pares)
                if otro.progreso(self.config) > j.progreso(self.config):
                    for clave, valor in otro.valores.items():
                        mio = j.valores.get(clave, valor)
                        j.valores[clave] = mio + peso * (valor - mio)

    def _abandono(self, activos):
        a = self.config["abandono"]
        if not activos:
            return
        mediana = median(j.progreso(self.config) for j in activos)
        for j in activos:
            progreso = j.progreso(self.config)
            avance = progreso - j.progreso_anterior
            j.progreso_anterior = progreso
            if avance < a["progreso_minimo_semana"]:
                j.semanas_frustrado += 1
            else:
                j.semanas_frustrado = 0
                j.factor_horas = min(1.0, j.factor_horas + 0.1)
            if j.semanas_frustrado >= a["semanas_antes_de_bajar"]:
                j.factor_horas = max(0.25, j.factor_horas * (1 - a["baja_de_horas"]))
            salida = a["salida_base_semana"]
            if progreso < 0.5 * mediana:
                salida += a["atraso_extra"]
            if j.semanas_frustrado >= a["semanas_antes_de_irse"]:
                salida += 0.25
            if self.rng.random() < salida:
                j.activo = False
                j.dia_salida = self.dia

    def _entradas_nuevas(self):
        """Llegan parejo desde la población inicial hasta la final. Se llama al cerrar cada semana."""
        sim = self.config["simulacion"]
        inicial = sim["jugadores"]
        avance = min(1.0, (self.dia + 1) / sim["dias_de_llegadas"])
        total = inicial + round((sim["jugadores_finales"] - inicial) * avance)
        while len(self.jugadores) < total:
            self.jugadores.append(Jugador(len(self.jugadores), self.config, self.rng, self.prog,
                                          dia_ingreso=self.dia + 1, nuevo=True))

    # ------------------------------------------------------------------ todo
    def simular(self):
        dias = self.config["simulacion"]["dias"]
        for dia in range(dias):
            self.dia = dia
            self.jugar_dia()
            if dia % 7 == 6:
                self.cerrar_semana(dia // 7 + 1)
        self.dia = dias - 1
        self._entradas_nuevas()  # los que faltan de la última semana incompleta
        resultado = self.metricas.resultado()
        resultado["mercado_volumen"] = dict(self.mercado.volumen)
        resultado["jugadores"] = [{
            "persona": j.nombre_persona, "vip": j.vip_pagado, "horas": j.horas, "nuevo": j.entro_tarde,
            "ingreso": j.dia_ingreso, "salida": j.dia_salida, "resets": j.resets_totales(self.config), "grand": j.grand,
            "dia_llenos": j.dia_stats_llenos, "dia_set": j.dia_set, "dia_reset_130": j.dia_reset_130,
            "zen": j.zen, "equipo": round(j.inv.puntaje_equipo(), 3),
            "definitivas": len(j.inv.definitivas(self.objetos.escalon_maximo)),
            "opciones": [p.opciones for p in j.inv.definitivas(self.objetos.escalon_maximo)],
            "ancient": sum(j.inv.ancient), "alas": j.inv.alas, "grupo": grupo(j.resets_totales(self.config)),
        } for j in self.jugadores]
        return resultado

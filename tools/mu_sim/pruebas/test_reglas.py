"""Pruebas de las reglas principales:  python -m unittest discover -s tools/mu_sim/pruebas"""
import os
import random
import sys
import unittest

sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))

from sim.calendario import eventos_de_la_hora  # noqa: E402
from sim.config import cargar  # noqa: E402
from sim.eventos import Premio  # noqa: E402
from sim.mundo import Mundo  # noqa: E402
from sim.objetos import Pieza  # noqa: E402
from sim.progresion import exp_base, rango  # noqa: E402


def mundo(**cambios):
    return Mundo(cargar({"simulacion.jugadores": 10, **cambios}), 1)


class Fijo(random.Random):
    """Generador que siempre devuelve el mismo número (0 = todo sale, 0.999 = todo falla)."""

    def __init__(self, valor):
        super().__init__(0)
        self.valor = valor

    def random(self):
        return self.valor


class Progresion(unittest.TestCase):
    def test_exp_de_un_reset(self):
        self.assertAlmostEqual(mundo().prog.exp_de_un_reset / 1e6, 3822, delta=1)

    def test_formula_de_exp_del_servidor(self):
        # monstruo 100 contra jugador 100: (125 × 100 / 3 + 36 × 25) × 1,25
        self.assertAlmostEqual(exp_base(100, 100), (125 * 100 / 3 + 900) * 1.25)
        self.assertLess(exp_base(100, 380), exp_base(100, 100))

    def test_costo_del_reset_por_tramos(self):
        prog = mundo().prog
        self.assertEqual([prog.costo_reset(n) for n in (1, 50, 51, 130, 131, 999)],
                         [1_000_000, 1_000_000, 2_000_000, 2_000_000, 3_000_000, 3_000_000])

    def test_reset_baja_a_nivel_10_y_conserva_stats_y_equipo(self):
        m = mundo()
        j = m.jugadores[0]
        j.exp, j.zen = m.prog.exp_tope, 5_000_000
        j.inv.piezas[0] = Pieza(5, True, True, 9, 1)
        antes = m.prog.puntos(j.clase, j.resets, j.nivel(m.prog))
        m.resetear(j)
        self.assertEqual((j.resets, j.nivel(m.prog), j.zen), (1, 10, 4_000_000))
        self.assertEqual(j.inv.piezas[0].nivel, 9)
        self.assertGreaterEqual(m.prog.puntos(j.clase, 1, 10), antes)

    def test_stats_llenos_cerca_del_reset_130(self):
        prog = mundo().prog
        self.assertFalse(prog.stats_llenos("DK", 129, 400))
        self.assertTrue(prog.stats_llenos("DK", 131, 400))

    def test_un_reset_gratis_deja_5_millones_de_zen(self):
        m = mundo()
        zen = m.prog.factor_zen * m.prog.exp_de_un_reset / m.prog.multiplicador("gratis")
        self.assertAlmostEqual(zen, 5_000_000, delta=1)

    def test_multiplicadores_y_tope(self):
        prog = mundo().prog
        self.assertEqual([prog.multiplicador(v) for v in ("gratis", "vip", "premium")], [500, 700, 900])
        self.assertEqual(prog.multiplicador("premium", happy_hour=True), 1350)
        self.assertEqual(mundo(**{"progresion.tope_multiplicador": 1000}).prog.multiplicador("premium", True), 1000)

    def test_rangos_de_sala(self):
        casos = {(0, 150): 0, (0, 300): 1, (1, 10): 2, (6, 400): 3, (21, 10): 4, (41, 1): 5, (61, 9): 6, (91, 10): 7}
        for (resets, nivel), esperado in casos.items():
            self.assertEqual(rango(resets, nivel), esperado)

    def test_jaulas_cierran_al_que_tiene_mas_resets(self):
        prog = mundo(**{"jaulas.activas": True}).prog
        nombres = lambda r: [z.nombre for z in prog.zonas_posibles(r)]
        self.assertIn("Jaula 11-20", nombres(15))
        self.assertNotIn("Jaula 6-10", nombres(15))
        self.assertIn("Súper spot 131+", nombres(500))
        self.assertNotIn("Land of Trials", nombres(500))
        self.assertIn("Land of Trials", [z.nombre for z in prog.zonas_posibles(500, True)])


class Mejoras(unittest.TestCase):
    def _preparar(self, pieza, azar):
        m = mundo()
        m.objetos.rng = Fijo(azar)
        j = m.jugadores[0]
        j.inv.piezas[0] = pieza
        for joya in ("bless", "soul", "chaos"):
            j.inv.joyas[joya] = 50
        return m.objetos, j.inv

    def test_bless_sube_siempre_hasta_6(self):
        objetos, inv = self._preparar(Pieza(1, False, False, 0), 0.999)
        for _ in range(6):
            objetos.subir(inv, 0, 0)
        self.assertEqual((inv.piezas[0].nivel, inv.joyas["bless"]), (6, 44))

    def test_soul_que_falla_en_6_baja_a_5_y_en_8_a_0(self):
        for nivel, final in ((6, 5), (7, 0), (8, 0)):
            objetos, inv = self._preparar(Pieza(1, False, False, nivel), 0.999)
            objetos.subir(inv, 0, 0)
            self.assertEqual(inv.piezas[0].nivel, final)

    def test_chaos_excelente_vuelve_a_6_y_normal_se_destruye(self):
        objetos, inv = self._preparar(Pieza(5, True, False, 11, 1), 0.999)
        objetos.subir(inv, 0, 100_000_000)
        self.assertEqual(inv.piezas[0].nivel, 6)
        objetos, inv = self._preparar(Pieza(5, False, False, 11), 0.999)
        objetos.subir(inv, 0, 100_000_000)
        self.assertIsNone(inv.piezas[0])

    def test_chaos_cobra_zen_y_joyas(self):
        objetos, inv = self._preparar(Pieza(5, False, False, 14), 0.0)
        hecho, costo = objetos.subir(inv, 0, 100_000_000)
        self.assertEqual((hecho, costo, inv.piezas[0].nivel), (True, 12_000_000, 15))
        self.assertEqual((inv.joyas["bless"], inv.joyas["soul"], inv.joyas["chaos"]), (44, 44, 49))

    def test_probabilidad_de_chaos(self):
        objetos = mundo().objetos
        self.assertAlmostEqual(objetos.probabilidad_chaos(Pieza(5, False, True, 9)), 0.85)
        self.assertAlmostEqual(objetos.probabilidad_chaos(Pieza(5, True, False, 14)), 0.40)
        self.assertAlmostEqual(objetos.probabilidad_chaos(Pieza(5, False, True, 9), talisman=True), 0.95)

    def test_caida_de_joyas_y_jaula_a_la_mitad(self):
        m = mundo()
        mapa = m.prog.zonas[-1]
        jaula = m.prog.jaulas[0]
        total = {"mapa": 0, "jaula": 0}
        for _ in range(200):
            for nombre, zona in (("mapa", mapa), ("jaula", jaula)):
                total[nombre] += m.objetos.caida(m.jugadores[0].inv, "DK", 10_000, zona)["joyas"].get("bless", 0)
        self.assertAlmostEqual(total["mapa"] / 200, 3.0, delta=0.4)
        self.assertAlmostEqual(total["jaula"] / total["mapa"], 0.5, delta=0.1)


class Mercado(unittest.TestCase):
    def test_comision_del_5_con_1_para_el_castillo(self):
        m = mundo()
        comprador, vendedor = m.jugadores[0], m.jugadores[1]
        comprador.zen, vendedor.zen = 10_000_000, 0
        m.mercado._pagar(comprador, vendedor, 1_000_000)
        self.assertEqual((comprador.zen, vendedor.zen), (9_000_000, 950_000))
        self.assertAlmostEqual(m.mercado.pozo_castillo, 10_000)
        self.assertAlmostEqual(m.mercado.zen_quemado, 40_000)

    def test_limite_de_publicaciones(self):
        m = mundo()
        vendedor, comprador = m.jugadores[0], m.jugadores[1]
        vendedor.comerciante = comprador.comerciante = False
        vendedor.afk = comprador.afk = False
        vendedor.inv.joyas["bless"] = 500
        comprador.inv.piezas[0] = Pieza(5, True, False, 6, 1)
        comprador.zen, comprador.zen_hora = 2_000_000_000, 100_000_000
        m.mercado._mercado_joya("bless", [vendedor, comprador], lambda j: 0)
        vendidas = m.mercado.volumen["bless"]
        self.assertGreater(vendidas, 0)
        self.assertLessEqual(vendidas, 10 * 10 // 3)


class Eventos(unittest.TestCase):
    def test_solo_los_primeros_3_del_dia_pagan_1_reset(self):
        m = mundo()
        j = m.jugadores[0]
        for veces in range(5):
            premio = Premio()
            pago = m.eventos.premio_grande(j, premio, gano=True)
            self.assertEqual(pago, veces < 3)
            j.premios_grandes_hoy += 1
        premio = Premio()
        j.premios_grandes_hoy = 0
        m.eventos.premio_grande(j, premio, gano=False)
        self.assertEqual((premio.resets_exp, premio.zen), (0.5, 2_500_000))

    def test_la_exp_que_sobra_se_pierde_salvo_que_se_guarde(self):
        for modo, esperado in (("se_pierde", 0.5), ("se_guarda", 2.0)):
            m = mundo(**{"eventos.exp_sobrante": modo})
            j = m.jugadores[0]
            j.zen = 100_000_000
            j.exp = m.prog.exp_tope - 0.5 * m.prog.exp_de_un_reset
            self.assertAlmostEqual(m.dar_exp(j, 2.0), esperado, places=2)

    def test_chaos_castle_un_premio_de_ganador_al_dia(self):
        m = mundo(**{"eventos.chaos_castle.ganador_solo": 1.0, "eventos.chaos_castle.ancient": [1, 1, 1, 1]})
        j = m.jugadores[0]
        m.eventos.chaos_castle([j], 0)
        ancient = sum(j.inv.ancient) + len(j.inv.venta_ancient)
        m.eventos.chaos_castle([j], 2)
        self.assertEqual((ancient, sum(j.inv.ancient) + len(j.inv.venta_ancient)), (1, 1))

    def test_misiones_semanales_dan_joya_en_5_y_12_eventos(self):
        m = mundo(**{"eventos.extra.medio.joya": 0.0, "eventos.extra.medio.pieza": 0.0})
        j = m.jugadores[0]
        for _ in range(12):
            m.eventos.cerrar("kanturu", j, Premio())
        self.assertEqual(j.inv.joyas["opcion"], 2)

    def test_tercer_jefe_de_la_semana_da_joya(self):
        m = mundo()
        j = m.jugadores[0]
        for _ in range(3):
            m.eventos.jefe([j], 0)
        self.assertEqual(j.jefes_semana, 3)
        self.assertGreaterEqual(j.inv.joyas["opcion"], 1)

    def test_illusion_temple_no_parte_con_menos_de_6(self):
        m = mundo()
        cinco = m.jugadores[:5]
        for j in cinco:
            j.zen = 0
        m.eventos.illusion_temple(cinco, 1)
        self.assertEqual([j.zen for j in cinco], [200_000] * 5)


class Calendario(unittest.TestCase):
    def test_esquema_a_alterna_en_bloques_de_2_horas(self):
        self.assertEqual(eventos_de_la_hora("A", 0, 2),
                         [(0, "jefe"), (5, "blood_castle"), (35, "chaos_castle")])
        self.assertIn((5, "devil_square"), eventos_de_la_hora("A", 0, 3))
        self.assertIn((35, "illusion_temple"), eventos_de_la_hora("A", 0, 3))

    def test_kanturu_reemplaza_al_blood_castle(self):
        nombres = [n for _, n in eventos_de_la_hora("A", 0, 14)]
        self.assertIn("kanturu", nombres)
        self.assertNotIn("blood_castle", nombres)

    def test_esquema_b_todo_cada_hora(self):
        nombres = [n for _, n in eventos_de_la_hora("B", 0, 3)]
        for evento in ("blood_castle", "chaos_castle", "devil_square", "illusion_temple"):
            self.assertIn(evento, nombres)

    def test_esquema_c_sin_eventos_de_madrugada(self):
        self.assertEqual({n for _, n in eventos_de_la_hora("C", 0, 3)}, {"jefe"})
        self.assertIn((5, "devil_square"), eventos_de_la_hora("C", 0, 11))

    def test_crywolf_y_castillo_solos(self):
        self.assertEqual(eventos_de_la_hora("A", 2, 20), [(0, "crywolf")])
        self.assertEqual(eventos_de_la_hora("A", 6, 20), [(0, "crywolf")])
        self.assertEqual(eventos_de_la_hora("A", 5, 20), [(0, "castle_siege")])


class ReglasNuevas(unittest.TestCase):
    def test_la_exp_de_premios_que_sobra_queda_en_reserva_de_3_resets(self):
        m = mundo()
        j = m.jugadores[0]
        j.exp, j.zen = m.prog.exp_tope, 0
        self.assertAlmostEqual(m.dar_exp(j, 5.0), 3.0, places=2)     # sin zen: entran 3 en la reserva
        j.zen = 10_000_000
        m.resetear(j)
        self.assertEqual(j.nivel(m.prog), m.prog.nivel_maximo)          # la reserva entra tras el reset
        self.assertAlmostEqual(j.reserva_exp / m.prog.exp_de_un_reset, 2.0, places=2)

    def test_jefes_tienen_salas_de_veteranos_en_300_y_600(self):
        m = mundo()
        j = m.jugadores[0]
        for resets, sala in ((5, 2), (91, 7), (299, 7), (300, 8), (600, 9), (1000, 9)):
            j.resets = resets
            self.assertEqual(m.eventos.sala_de_jefe(j), sala)
        self.assertEqual(m.config["eventos"]["jefe"]["joyas"][9], 4)

    def test_mala_suerte_suma_2_puntos_por_fallo_y_se_borra_al_acertar(self):
        m = mundo()
        inv = m.jugadores[0].inv
        m.objetos.rng = Fijo(0.55)
        self.assertFalse(m.objetos.combinar(inv, "x", 0.50))
        self.assertFalse(m.objetos.combinar(inv, "x", 0.50))
        self.assertFalse(m.objetos.combinar(inv, "x", 0.50))
        self.assertTrue(m.objetos.combinar(inv, "x", 0.50))         # 50 + 6 puntos
        self.assertNotIn("x", inv.mala_suerte)


    def _botin(self, minutos_ya_cazados):
        m = mundo()
        j = m.jugadores[0]
        j.resets, j.exp, j.afk = 200, m.prog.exp_tope, False
        j.minutos_caza_hoy = minutos_ya_cazados
        muertes = []
        m.objetos.caida = lambda inv, clase, n, zona: muertes.append(n) or {"joyas": {}, "zen_npc": 0}
        m.rng = Fijo(0.999)
        ritmo = m.elegir_zona(j)[1]
        m.cazar(j, 60, False)
        return sum(muertes) / ritmo

    def test_despues_de_10_horas_de_caza_cae_un_85_por_ciento_menos(self):
        self.assertAlmostEqual(self._botin(0), 1.0, places=2)
        self.assertAlmostEqual(self._botin(600), 0.15, places=2)
        self.assertAlmostEqual(self._botin(570), (0.5 + 0.5 * 0.15), places=2)

    def test_grand_reset_vuelve_el_contador_a_0_y_conserva_los_stats(self):
        m = mundo(**{"progresion.grand_reset_maximo": 10})
        j = m.jugadores[0]
        j.resets, j.exp, j.zen = 1000, m.prog.exp_tope, 99_000_000
        self.assertFalse(m.puede_resetear(j))
        j.zen = 150_000_000
        self.assertTrue(m.puede_resetear(j))
        j.inv.piezas[0] = Pieza(5, True, True, 15, 1)
        for ranura in range(1, len(j.inv.piezas)):
            j.inv.piezas[ranura] = Pieza(5, True, True, 15, 1)
        m.resetear(j)
        self.assertEqual((j.resets, j.grand, j.zen, j.nivel(m.prog)), (0, 1, 50_000_000, 10))
        self.assertTrue(j.lleno(m.prog))

    def test_sin_grand_reset_el_tope_es_1000(self):
        m = mundo()
        j = m.jugadores[0]
        j.resets, j.zen = 1000, 1_000_000_000
        self.assertFalse(m.puede_resetear(j))

    def test_el_grand_reset_tiene_maximo(self):
        m = mundo(**{"progresion.grand_reset_maximo": 10})
        j = m.jugadores[0]
        j.resets, j.grand, j.zen = 1000, 10, 1_000_000_000
        self.assertFalse(m.puede_resetear(j))

    def test_hitos_tras_el_grand_reset_se_repiten_salvo_que_se_apague(self):
        for repetir, esperado in ((True, 5), (False, 0)):
            m = mundo(**{"hitos.repetir_tras_grand_reset": repetir})
            j = m.jugadores[0]
            j.grand, j.resets, j.zen, j.exp = 1, 149, 100_000_000, m.prog.exp_tope
            j.inv.joyas.update(dict.fromkeys(j.inv.joyas, 0))
            m.resetear(j)
            self.assertEqual(j.inv.joyas["bless"], esperado)

    def test_la_sala_va_por_el_contador_salvo_que_se_cambie(self):
        for baja, esperado in ((True, 2), (False, 7)):
            m = mundo(**{"progresion.grand_reset_baja_de_sala": baja})
            j = m.jugadores[0]
            j.grand, j.resets = 1, 3
            self.assertEqual(j.rango(m.prog), esperado)

    def test_paquete_de_hito_segun_el_reset(self):
        m = mundo()
        for resets, bless, life, zen in ((150, 5, 0, 10e6), (750, 15, 5, 30e6), (1000, 30, 15, 100e6)):
            j = m.jugadores[0]
            j.inv.joyas.update(dict.fromkeys(j.inv.joyas, 0))
            j.resets, j.zen = resets, 0
            m.hito(j)
            self.assertEqual((j.inv.joyas["bless"], j.inv.joyas["soul"], j.inv.joyas["life"], j.zen),
                             (bless, bless, life, zen))
        self.assertGreaterEqual(j.inv.joyas["pluma"], 1)   # en el 1.000 una es siempre Pluma


class Corrida(unittest.TestCase):
    def test_la_misma_semilla_da_lo_mismo(self):
        def correr():
            r = Mundo(cargar({"simulacion.dias": 8, "simulacion.jugadores": 20}), 7).simular()
            return [(j["resets"], round(j["zen"])) for j in r["jugadores"]]

        self.assertEqual(correr(), correr())

    def test_el_zen_no_es_negativo(self):
        m = Mundo(cargar({"simulacion.dias": 10, "simulacion.jugadores": 20}), 3)
        m.simular()
        self.assertTrue(all(j.zen >= -1 for j in m.jugadores))


if __name__ == "__main__":
    unittest.main()

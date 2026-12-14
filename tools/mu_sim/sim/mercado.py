"""Mercado global en zen: cada día se juntan ofertas y pedidos y el precio se mueve.

Comisión, días de publicación y máximo por cuenta según §49.
"""
JOYAS_MERCADO = ("bless", "soul", "chaos", "life", "creation", "opcion", "talisman", "amuleto", "pluma")


class Mercado:
    def __init__(self, config, rng, objetos):
        self.c = config["mercado"]
        self.config = config
        self.rng = rng
        self.objetos = objetos
        self.precios = {k: float(v) for k, v in self.c["precio_inicial"].items()}
        self.media = dict(self.precios)
        self.volumen = {k: 0 for k in self.precios}
        self.zen_quemado = 0.0
        self.pozo_castillo = 0.0

    def piso(self, bien):
        return self.c["precio_npc"][bien] * 1.05

    # --- qué quiere y qué le sobra a cada uno ---
    def _guardar(self, jugador, joya):
        """Cuántas joyas de este tipo se guarda antes de vender."""
        if jugador.comerciante:
            base = {"bless": 5, "soul": 5, "chaos": 2}.get(joya, 0)
        else:
            base = {"bless": 40, "soul": 40, "chaos": 10, "life": 8, "creation": 4}.get(joya, 0)
        finales = jugador.inv.definitivas(self.objetos.escalon_maximo)
        pendientes = [p for p in finales if p.nivel < 15]
        if pendientes and joya in ("bless", "soul"):
            return max(base, 60)
        if joya == "opcion":
            return 12 if any(p.opciones < 6 for p in finales) or not jugador.comerciante else 0
        if joya in ("talisman", "amuleto"):
            return 3 if finales else 1
        if joya == "pluma":
            return 0 if jugador.inv.alas >= 2 else 1
        return base

    def _necesidad(self, jugador, joya):
        finales = jugador.inv.definitivas(self.objetos.escalon_maximo)
        pendientes = [p for p in finales if p.nivel < 15]
        tiene = jugador.inv.joyas[joya]
        if joya == "bless":
            quiere = 25 if pendientes else 0
        elif joya == "soul":
            quiere = 20 if pendientes else 0
        elif joya == "chaos":
            quiere = 3 if pendientes else (1 if jugador.inv.alas < 2 and finales else 0)
        elif joya == "opcion":
            quiere = 4 if any(p.opciones < 6 for p in finales) else 0
        elif joya in ("talisman", "amuleto"):
            quiere = 1 if any(p.nivel >= 12 for p in pendientes) else 0
        elif joya == "pluma":
            quiere = 1 if jugador.inv.alas == 1 else 0
        else:
            quiere = 0
        return max(0, quiere - tiene)

    def _maximo_a_pagar(self, jugador, bien):
        """Cuánto está dispuesto a pagar: lo que le costaría conseguirlo jugando."""
        horas = {"bless": 1.7, "soul": 1.7, "chaos": 3.3, "life": 2.5, "creation": 8, "talisman": 5,
                 "amuleto": 5, "pluma": 2, "opcion": self.config["valoracion"]["horas_opcion"],
                 "pieza": self.config["valoracion"]["horas_pieza"],
                 "ancient": self.config["valoracion"]["horas_pieza"] * 1.5}[bien]
        return horas * jugador.zen_hora * self.rng.uniform(0.5, 1.5)

    # --- cierre del día ---
    def cerrar_dia(self, jugadores, costo_reserva):
        activos = [j for j in jugadores if j.activo and (not j.afk or self.rng.random() < 0.5)]
        self.rng.shuffle(activos)
        for joya in JOYAS_MERCADO:
            self._mercado_joya(joya, activos, costo_reserva)
        for bien, permitido in (("pieza", self.c["vender_piezas"]), ("ancient", self.c["vender_ancient"])):
            if permitido:
                self._mercado_piezas(bien, activos, costo_reserva)
            else:
                self._vender_al_npc(bien, activos)
        for bien, precio in self.precios.items():
            self.media[bien] += 0.1 * (precio - self.media[bien])

    def _mercado_joya(self, joya, jugadores, costo_reserva):
        precio = self.precios[joya]
        limite = self.c["joyas_por_publicacion"] * self.c["publicaciones_maximas"] // self.c["publicacion_dias"]
        ofertas, pedidos = [], []
        for j in jugadores:
            sobra = j.inv.joyas[joya] - self._guardar(j, joya)
            quiere = self._necesidad(j, joya)
            if j.comerciante and joya in ("bless", "soul", "chaos", "opcion"):
                if precio < 0.85 * self.media[joya] and j.zen > 3 * costo_reserva(j):
                    quiere += 10
                    sobra = 0
                elif precio < 1.1 * self.media[joya]:
                    sobra = min(sobra, 3)
            if quiere > 0:
                disponible = j.zen - costo_reserva(j)
                if precio <= self._maximo_a_pagar(j, joya) and disponible >= precio:
                    pedidos.append([j, min(quiere, int(disponible // precio))])
                elif precio > self._maximo_a_pagar(j, joya):
                    pass
            elif sobra > 0:
                ofertas.append([j, min(sobra, limite)])
        oferta = sum(n for _, n in ofertas)
        demanda = sum(n for _, n in pedidos)
        self._intercambiar(joya, ofertas, pedidos, precio)
        self._mover_precio(joya, demanda, oferta)
        # lo que no se vende y se acumula termina en el NPC (a la décima parte)
        for j, _ in ofertas:
            exceso = j.inv.joyas[joya] - self._guardar(j, joya) - 60
            if exceso > 0:
                j.inv.joyas[joya] -= exceso
                j.zen += exceso * self.c["precio_npc"][joya]

    def _intercambiar(self, joya, ofertas, pedidos, precio):
        pendientes = [list(o) for o in ofertas]
        i = 0
        for comprador, cantidad in pedidos:
            while cantidad > 0 and i < len(pendientes):
                vendedor, disponible = pendientes[i]
                n = min(cantidad, disponible)
                self._pagar(comprador, vendedor, n * precio)
                comprador.inv.joyas[joya] += n
                vendedor.inv.joyas[joya] -= n
                self.volumen[joya] += n
                cantidad -= n
                pendientes[i][1] -= n
                if pendientes[i][1] == 0:
                    i += 1

    def _pagar(self, comprador, vendedor, monto):
        comprador.zen -= monto
        comision = monto * self.c["comision"]
        castillo = monto * self.c["comision_al_castillo"]
        vendedor.zen = min(self.config["zen"]["tope_inventario"], vendedor.zen + monto - comision)
        self.pozo_castillo += castillo
        self.zen_quemado += comision - castillo

    def _mover_precio(self, bien, demanda, oferta):
        if demanda == 0 and oferta == 0:
            return
        factor = ((demanda + 1) / (oferta + 1)) ** 0.2
        factor = min(1.15, max(0.87, factor))
        self.precios[bien] = min(2_000_000_000, max(self.piso(bien), self.precios[bien] * factor))

    def _vender_al_npc(self, bien, jugadores):
        for j in jugadores:
            lista = j.inv.venta if bien == "pieza" else j.inv.venta_ancient
            j.zen = min(self.config["zen"]["tope_inventario"], j.zen + len(lista) * self.c["precio_npc"][bien])
            lista.clear()

    def _mercado_piezas(self, bien, jugadores, costo_reserva):
        precio = self.precios[bien]
        ofertas, pedidos = {}, {}
        maximo = self.objetos.escalon_maximo
        for j in jugadores:
            lista = j.inv.venta if bien == "pieza" else j.inv.venta_ancient
            for objeto in lista[:self.c["publicaciones_maximas"]]:
                ofertas.setdefault((objeto[1], objeto[2]), []).append((j, objeto))
            disponible = j.zen - costo_reserva(j)
            if disponible < precio or precio > self._maximo_a_pagar(j, bien):
                continue
            if bien == "pieza":
                faltan = [r for r, p in enumerate(j.inv.piezas) if not (p and p.definitiva(maximo))]
            else:
                faltan = [r for r, tiene in enumerate(j.inv.ancient)
                          if not tiene and j.inv.set_completo(maximo, 9)]
            if faltan:
                ranura = self.rng.choice(faltan)
                pedidos.setdefault((j.clase, ranura), []).append(j)
        total_oferta = sum(len(v) for v in ofertas.values())
        total_demanda = sum(len(v) for v in pedidos.values())
        for clave, compradores in pedidos.items():
            vendedores = ofertas.get(clave, [])
            for comprador, (vendedor, objeto) in zip(compradores, vendedores):
                lista = vendedor.inv.venta if bien == "pieza" else vendedor.inv.venta_ancient
                lista.remove(objeto)
                self._pagar(comprador, vendedor, precio)
                if bien == "pieza":
                    self.objetos.recibir_excelente(comprador.inv, comprador.clase, objeto[1], objeto[2],
                                                   maximo, objeto[3], objeto[4])
                else:
                    self.objetos.recibir_ancient(comprador.inv, comprador.clase, objeto[2])
                self.volumen[bien] += 1
        # piezas que sobran demasiado van al NPC
        for j in jugadores:
            lista = j.inv.venta if bien == "pieza" else j.inv.venta_ancient
            while len(lista) > self.c["publicaciones_maximas"]:
                lista.pop(0)
                j.zen += self.c["precio_npc"][bien]
        # el precio se mueve según cuántas quieren frente a cuántas hay de su clase
        self._mover_precio(bien, total_demanda, total_oferta // len(self.objetos.clases))

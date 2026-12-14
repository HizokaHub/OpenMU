"""Los casos que se comparan. Cada uno son cambios sobre config.toml."""


def _caso(jugadores, premio, calendario):
    return {"simulacion.jugadores": jugadores, "eventos.extra.nivel": premio, "calendario.esquema": calendario}


# base = 100 jugadores, premio medio, calendario A
ESCENARIOS = {"base": {}}

# comparación pedida: 100/200 × poco/medio/mucho × A/B/C
MATRIZ = []
for _j in (100, 200):
    for _p in ("poco", "medio", "mucho"):
        for _c in ("A", "B", "C"):
            nombre = f"{_j} {_p} {_c}"
            MATRIZ.append(nombre)
            if (_j, _p, _c) != (100, "medio", "A"):
                ESCENARIOS[nombre] = _caso(_j, _p, _c)

# pruebas «¿qué pasa si…?» sobre el caso base, para apoyar las recomendaciones
PRUEBAS = {
    "sin tope de 10 h": {"caza.horas_botin_completo": 24},
    "con grand reset (como decía §42)": {"progresion.grand_reset_maximo": 10},
    "con grand reset, hitos una sola vez": {"progresion.grand_reset_maximo": 10, "hitos.repetir_tras_grand_reset": False},
    "con grand reset, sin bajar de sala": {"progresion.grand_reset_maximo": 10,
                                           "progresion.grand_reset_baja_de_sala": False},
    "sin contador de mala suerte": {"mejoras.mala_suerte_por_fallo": 0.0},
    "caza en grupo (la mitad, EXP x2)": {"caza.grupo_proporcion": 0.5, "caza.grupo_exp": 2.0},
    "caza en grupo (la mitad, EXP x4)": {"caza.grupo_proporcion": 0.5, "caza.grupo_exp": 4.0},
    "premios por hito al doble": {"hitos.zen": [20_000_000, 40_000_000, 60_000_000, 80_000_000, 200_000_000],
                                  "hitos.bless": [10, 20, 30, 40, 60], "hitos.soul": [10, 20, 30, 40, 60]},
    "caza rápida (6000/h)": {"caza.segundos_entre_muertes": 1.0},
    "caza lenta (1000/h)": {"caza.segundos_entre_muertes": 17.0},
    "todas las zonas dan el mejor set": {"sets.modo": "todos"},
    "EXP sobrante se pierde (como hoy)": {"eventos.exp_sobrante": "se_pierde"},
    "EXP sobrante se guarda sin límite": {"eventos.exp_sobrante": "se_guarda"},
    "excelentes 4 veces menos": {"caida.excelente": 0.0001},
    "Bless y Soul 0,015 %": {"caida.joyas.bless": 0.00015, "caida.joyas.soul": 0.00015},
    "Chaos Machine sin castigo a excelentes": {"mejoras.chaos_castigo_excelente": 0.0},
    "jefes: 10 min de caza": {"eventos.jefe.minutos_de_caza": 10},
    "premio grande de medio reset": {"eventos.grande_gana_resets": 0.5, "eventos.grande_pierde_resets": 0.25},
    "jaulas EXP x2,5 y objetos normales": {"jaulas.exp": 2.5, "jaulas.objetos": 1.0},
    "jaulas la mitad de fuertes": {"jaulas.fuerza": [1.3, 1.6, 2.0, 2.4, 2.8, 3.2, 3.6, 4.0, 4.4, 4.8]},
    "ancient 4 veces menos en Chaos Castle": {"eventos.chaos_castle.ancient": [0.10, 0.15, 0.20, 0.25]},
    "Illusion Temple desde 2 contra 2": {"eventos.illusion_temple.minimo": 4},
    "EXP x300": {"progresion.exp_normal": 300, "progresion.exp_vip": 420, "progresion.exp_premium": 540},
    "piezas excelentes no se venden": {"mercado.vender_piezas": False},
    "solo 1 ancient de Chaos Castle por semana": {"eventos.chaos_castle.ancient_por_semana": 1},
    "Soul y Chaos la mitad": {"caida.joyas.soul": 0.00015, "caida.joyas.chaos": 0.000075},
    "jaulas EXP x2,5 y la mitad de fuertes": {"jaulas.exp": 2.5,
                                              "jaulas.fuerza": [1.3, 1.6, 2.0, 2.4, 2.8, 3.2, 3.6, 4.0, 4.4, 4.8]},
    "con stats llenos los premios pagan zen": {"eventos.lleno_cobra_zen": True},
    "Illusion Temple en 2 salas": {"eventos.illusion_temple.salas": 2},
    "ancient no se vende": {"mercado.vender_ancient": False, "eventos.chaos_castle.ancient_por_semana": 1},
    "Illusion Temple en 1 sala y desde 2 contra 2": {"eventos.illusion_temple.salas": 1,
                                                     "eventos.illusion_temple.minimo": 4},
    "paquete recomendado": {
        # respeta lo decidido (EXP x500, calendario A)
        "eventos.jefe.minutos_de_caza": 10,
        "jaulas.exp": 2.5, "jaulas.fuerza": [1.3, 1.6, 2.0, 2.4, 2.8, 3.2, 3.6, 4.0, 4.4, 4.8],
        "mercado.vender_ancient": False, "eventos.chaos_castle.ancient_por_semana": 1,
        "eventos.illusion_temple.salas": 1, "eventos.illusion_temple.minimo": 4,
    },
    "paquete lento (set +15 más difícil)": {
        "progresion.exp_normal": 300, "progresion.exp_vip": 420, "progresion.exp_premium": 540,
        "eventos.jefe.minutos_de_caza": 10,
        "caida.excelente": 0.0001,
        "caida.joyas.bless": 0.00015, "caida.joyas.soul": 0.0001, "caida.joyas.chaos": 0.000075,
        "mercado.vender_piezas": False,
    },
}
ESCENARIOS.update(PRUEBAS)

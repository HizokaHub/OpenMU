"""Arma las tablas en markdown a partir de los promedios."""
from .escenarios import MATRIZ, PRUEBAS
from .progresion import RANGOS
from .resumen import formato, tabla

PRINCIPALES = [
    ("Stats llenos, gratis (día, mediana)", "llenos_mediana_gratis", 0, ""),
    ("Set +15 excelente gratis más rápido (día)", "set_dia_mas_rapido_gratis", 0, ""),
    ("Gratis con set +15 a los 90 días", "set_pct_gratis_a_90", 0, " %"),
    ("Gratis con set +15 a los 180 días", "set_pct_gratis_a_180", 0, " %"),
    ("Primer jugador en 1.000 resets (día)", "dia_primer_1000_resets", 0, ""),
    ("Con 1.000 resets al final", "en_1000_resets_final_pct", 0, " %"),
    ("Con al menos 1 grand reset al final", "con_grand_reset_pct", 0, " %"),
    ("Con el equipo ancient completo al final", "ancient_completo_pct", 0, " %"),
    ("Zen en circulación al final (miles de millones)", "zen_total_final_miles_de_millones", 0, ""),
    ("Precio Bless final (M de zen)", "precio_bless_final_M", 1, ""),
    ("Precio joya de opción final (M)", "precio_opcion_final_M", 1, ""),
    ("Precio pieza excelente final (M)", "precio_pieza_final_M", 1, ""),
    ("Tiempo en eventos y jefes", "tiempo_en_eventos_pct", 0, " %"),
    ("Caza en jaulas (todos)", "caza_en_jaulas_pct", 0, " %"),
    ("Caza en jaulas (con 6 a 129 resets)", "jaulas_pct|medio (6-129)", 0, " %"),
    ("Illusion Temple: inscritos devueltos", "ev_illusion_temple_devueltos_pct", 0, " %"),
    ("Resets medianos de los que entraron tarde", "resets_mediano_nuevos", 0, ""),
    ("Resets medianos de los del primer día", "resets_mediano_originales", 0, ""),
    ("EXP de premios que se pierde", "exp_de_premios_perdida_pct", 0, " %"),
    ("Quedan a los 30 días", "quedan_dia_30_pct", 0, " %"),
    ("Quedan a los 180 días", "quedan_dia_180_pct", 0, " %"),
    ("Jugadores activos al final", "activos_final", 0, ""),
]
EVENTOS = ("jefe", "blood_castle", "chaos_castle", "devil_square", "illusion_temple", "doppelganger",
           "imperial_guardian", "kanturu", "crywolf", "castle_siege", "invasion_dorada", "white_wizard")
ACTIVIDADES = ("cazar en mapa", "cazar en jaula", "jefe", "blood_castle", "devil_square", "chaos_castle",
               "illusion_temple", "doppelganger", "imperial_guardian", "kanturu", "crywolf", "invasion_dorada")
GRUPOS = ("nuevo (0-5 resets)", "medio (6-129)", "veterano (130+)")


def _tabla_eventos(datos, columnas):
    lineas = ["### Asistencia por evento (promedio por turno · % de turnos vacíos)", "",
              "| Evento | " + " | ".join(columnas) + " |", "|---|" + "---:|" * len(columnas)]
    for e in EVENTOS:
        celdas = []
        for c in columnas:
            a, v = datos[c].get(f"ev_{e}_asistentes"), datos[c].get(f"ev_{e}_vacios_pct")
            celdas.append("—" if a is None else f"{a:.1f} · {v:.0f} %".replace(".", ","))
        lineas.append(f"| {e} | " + " | ".join(celdas) + " |")
    return "\n".join(lineas) + "\n"


def _tabla_rango_y_hora(datos, escenario):
    d = datos[escenario]
    nombres = [e for e in EVENTOS if d.get(f"ev_{e}_asistentes") is not None]
    lineas = [f"### Asistencias por día según el rango de sala ({escenario})", "",
              "| Evento | " + " | ".join(RANGOS) + " |", "|---|" + "---:|" * len(RANGOS)]
    for e in nombres:
        lineas.append(f"| {e} | " + " | ".join(formato(d.get(f"ev_{e}_rango{i}", 0), 1) for i in range(len(RANGOS))) + " |")
    franjas = [(0, 4), (4, 8), (8, 12), (12, 16), (16, 20), (20, 24)]
    lineas += ["", f"### Asistencias por día según la hora ({escenario})", "",
               "| Evento | " + " | ".join(f"{a:02d}-{b:02d} h" for a, b in franjas) + " |",
               "|---|" + "---:|" * len(franjas)]
    for e in nombres:
        celdas = [formato(sum(d.get(f"ev_{e}_hora{h}", 0) for h in range(a, b)), 1) for a, b in franjas]
        lineas.append(f"| {e} | " + " | ".join(celdas) + " |")
    return "\n".join(lineas) + "\n"


def _tabla_rinde(datos, escenario):
    d = datos[escenario]
    lineas = [f"### Qué rinde cada actividad ({escenario}): resets por hora · zen por hora (M) · utilidad por minuto (M)", "",
              "| Actividad | " + " | ".join(GRUPOS) + " |", "|---|" + "---:|" * len(GRUPOS)]
    for a in ACTIVIDADES:
        celdas = []
        for g in GRUPOS:
            u = d.get(f"util|{a}|{g}")
            celdas.append("—" if u is None else
                          f"{d[f'resets_h|{a}|{g}']:.1f} · {d[f'zen_h|{a}|{g}']:.0f} · {u:.2f}".replace(".", ","))
        lineas.append(f"| {a} | " + " | ".join(celdas) + " |")
    return "\n".join(lineas) + "\n"


def _tabla_meses(datos, escenario):
    d = datos[escenario]
    meses = [m for m in range(1, 13) if d.get(f"mes{m}_zen") is not None]
    filas = [("Zen en circulación (miles de millones)", "zen", 0), ("Stats llenos (% de activos)", "llenos_pct", 0),
             ("Set +15 (% de activos)", "set_pct", 0), ("Precio Bless (M)", "precio_bless", 1),
             ("Precio Soul (M)", "precio_soul", 1), ("Precio Chaos (M)", "precio_chaos", 2),
             ("Precio joya de opción (M)", "precio_opcion", 1), ("Precio pieza excelente (M)", "precio_pieza", 1),
             ("Precio pieza ancient (M)", "precio_ancient", 1), ("Bless guardadas en total", "stock_bless", 0),
             ("Soul guardadas", "stock_soul", 0), ("Chaos guardadas", "stock_chaos", 0),
             ("Joyas de opción guardadas", "stock_opcion", 0)]
    lineas = [f"### Mes a mes ({escenario}, 100 jugadores)", "",
              "| Medida | " + " | ".join(f"mes {m}" for m in meses) + " |", "|---|" + "---:|" * len(meses)]
    for etiqueta, clave, decimales in filas:
        lineas.append(f"| {etiqueta} | " + " | ".join(formato(d.get(f"mes{m}_{clave}"), decimales) for m in meses) + " |")
    return "\n".join(lineas) + "\n"


def escribir_tablas(ruta, datos, semillas):
    if "base" in datos:
        datos = {**datos, "100 medio A": datos["base"]}
    partes = [f"# Tablas del simulador (promedio de {len(semillas)} semillas)",
              "", "Generado por `python tools/mu_sim/run.py`. No editar a mano.", ""]
    for jugadores in (100, 200):
        for calendario in "ABC":
            columnas = [c for c in MATRIZ if c.startswith(f"{jugadores} ") and c.endswith(f" {calendario}") and c in datos]
            if columnas:
                partes.append(tabla(f"{jugadores} jugadores, calendario {calendario}: premio poco / medio / mucho",
                                    PRINCIPALES, columnas, datos))
    medios = [c for c in MATRIZ if " medio " in c and c in datos]
    if medios:
        partes.append(_tabla_eventos(datos, medios))
    if "base" in datos:
        partes.append(_tabla_rango_y_hora(datos, "base"))
        partes.append(_tabla_rinde(datos, "base"))
        partes.append(_tabla_meses(datos, "base"))
    if "paquete recomendado" in datos:
        partes.append(_tabla_meses(datos, "paquete recomendado"))
    pruebas = [c for c in PRUEBAS if c in datos]
    if pruebas and "base" in datos:
        for i in range(0, len(pruebas), 4):
            partes.append(tabla("Pruebas «¿qué pasa si…?»", PRINCIPALES, ["base"] + pruebas[i:i + 4], datos))
    with open(ruta, "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(partes))

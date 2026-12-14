"""Resume una corrida en pocos números y arma las tablas del informe."""
from statistics import mean, median

PRECIOS = ("bless", "soul", "chaos", "opcion", "pieza", "ancient")


def _pct(parte, total):
    return 100 * parte / total if total else 0.0


def _mediana(valores):
    return median(valores) if valores else None


def resumir(resultado, config):
    """De la corrida completa a un diccionario plano de números."""
    dias = config["simulacion"]["dias"]
    jugadores = resultado["jugadores"]
    originales = [j for j in jugadores if not j["nuevo"]]
    gratis = [j for j in originales if j["vip"] == "gratis"]
    r = {}

    # 1. días a stats llenos y al set +15 excelente (jugadores gratis)
    for nombre, desde, hasta in (("poco (<3 h)", 0, 3), ("medio (3-6 h)", 3, 6), ("mucho (6 h+)", 6, 99)):
        grupo = [j for j in gratis if desde <= j["horas"] < hasta]
        llenos = [j["dia_llenos"] for j in grupo if j["dia_llenos"]]
        juegos = [j["dia_set"] for j in grupo if j["dia_set"]]
        r[f"llenos_dias {nombre}"] = _mediana(llenos)
        r[f"llenos_pct {nombre}"] = _pct(len(llenos), len(grupo))
        r[f"set_dias {nombre}"] = _mediana(juegos)
        r[f"set_pct {nombre}"] = _pct(len(juegos), len(grupo))
    primeros = [j["dia_set"] for j in gratis if j["dia_set"]]
    r["set_dia_mas_rapido_gratis"] = min(primeros) if primeros else None
    r["set_pct_gratis_a_90"] = _pct(sum(d <= 90 for d in primeros), len(gratis))
    r["set_pct_gratis_a_180"] = _pct(len(primeros), len(gratis))
    llenos = [j["dia_llenos"] for j in gratis if j["dia_llenos"]]
    r["llenos_mediana_gratis"] = _mediana(llenos)

    # 2. zen, joyas y precios
    semanas = resultado["semanas"]
    primera, ultima = semanas[min(3, len(semanas) - 1)], semanas[-1]
    r["zen_total_mes1_miles_de_millones"] = primera["zen_total"] / 1e9
    r["zen_total_final_miles_de_millones"] = ultima["zen_total"] / 1e9
    for bien in PRECIOS:
        r[f"precio_{bien}_mes1_M"] = primera["precios"][bien] / 1e6
        r[f"precio_{bien}_final_M"] = ultima["precios"][bien] / 1e6
    for joya in ("bless", "soul", "chaos", "opcion"):
        r[f"stock_{joya}_final"] = ultima["joyas"].get(joya, 0)
        fuentes = resultado["joyas_fuentes"].get(joya, {})
        total = sum(fuentes.values())
        r[f"{joya}_por_eventos_pct"] = _pct(fuentes.get("eventos", 0) + fuentes.get("jefes", 0), total)
        r[f"{joya}_total"] = total
    r["zen_de_eventos_y_jefes_pct"] = _pct(
        resultado["zen_fuentes"].get("eventos", 0) + resultado["zen_fuentes"].get("jefes", 0),
        sum(resultado["zen_fuentes"].values()))
    r["zen_quitado_por_resets_pct"] = _pct(resultado["zen_sumideros"].get("resets", 0),
                                           sum(resultado["zen_sumideros"].values()))
    r["piezas_definitivas_final"] = ultima["piezas_definitivas"]
    r["ancient_final"] = ultima["ancient"]

    for mes in range(1, dias // 30 + 1):
        s = semanas[min(len(semanas) - 1, round(mes * 30 / 7) - 1)]
        r[f"mes{mes}_zen"] = s["zen_total"] / 1e9
        for bien in PRECIOS:
            r[f"mes{mes}_precio_{bien}"] = s["precios"][bien] / 1e6
        for joya in ("bless", "soul", "chaos", "opcion"):
            r[f"mes{mes}_stock_{joya}"] = s["joyas"].get(joya, 0)
        r[f"mes{mes}_set_pct"] = s["pct_set"]
        r[f"mes{mes}_llenos_pct"] = s["pct_llenos"]
    r["dia_primer_1000_resets"] = next((7 * s["semana"] for s in semanas if s["resets_maximo"] >= 1000), None)
    r["en_1000_resets_final_pct"] = _pct(ultima["en_1000"], ultima["activos"])
    r["ancient_completo_pct"] = ultima["ancient_completo_pct"]
    r["con_grand_reset_pct"] = _pct(ultima["con_grand"], ultima["activos"])
    r["grand_en_rango_bajo_pct"] = _pct(ultima["grand_en_rango_bajo"], ultima["con_grand"])
    for grupo in ("nuevo (0-5 resets)", "medio (6-129)", "veterano (130+)"):
        mapa = resultado["valor"].get(f"cazar en mapa|{grupo}", [0] * 6)[1]
        jaula = resultado["valor"].get(f"cazar en jaula|{grupo}", [0] * 6)[1]
        r[f"jaulas_pct|{grupo}"] = _pct(jaula, mapa + jaula)

    # 3. eventos
    for nombre, e in resultado["eventos"].items():
        r[f"ev_{nombre}_asistentes"] = e["asistentes"] / e["turnos"] if e["turnos"] else 0
        r[f"ev_{nombre}_vacios_pct"] = _pct(e["turnos_vacios"], e["turnos"])
        r[f"ev_{nombre}_devueltos_pct"] = _pct(e["cancelados"], e["asistentes"])
        # por turno y por día, repartido por rango de sala y por hora
        for i, n in enumerate(e["por_rango"]):
            r[f"ev_{nombre}_rango{i}"] = n / dias
        for h, n in enumerate(e["por_hora"]):
            r[f"ev_{nombre}_hora{h}"] = n / dias

    # 4. qué rinde
    for clave, (utilidad, minutos, resets_exp, zen, objetos, veces) in resultado["valor"].items():
        actividad, grupo = clave.split("|")
        if minutos <= 0 or veces < 20:
            continue
        r[f"util|{actividad}|{grupo}"] = utilidad / minutos / 1e6
        r[f"resets_h|{actividad}|{grupo}"] = 60 * resets_exp / minutos
        r[f"zen_h|{actividad}|{grupo}"] = 60 * zen / minutos / 1e6
    caza_total = sum(m for d in resultado["minutos"].values() for a, m in d.items() if a.startswith("caza"))
    jaulas = sum(m for d in resultado["minutos"].values() for a, m in d.items()
                 if a.startswith("caza Jaula") or a.startswith("caza Súper"))
    todo = sum(m for d in resultado["minutos"].values() for m in d.values())
    r["caza_en_jaulas_pct"] = _pct(jaulas, caza_total)
    r["tiempo_en_eventos_pct"] = _pct(todo - caza_total, todo)
    r["exp_de_premios_perdida_pct"] = _pct(resultado["exp_perdida"], resultado["exp_de_premios"])

    # 5. distancia y abandono
    for corte in (30, 90, dias):
        r[f"quedan_dia_{corte}_pct"] = _pct(
            sum(j["salida"] is None or j["salida"] > corte for j in originales), len(originales))
    activos = [j for j in jugadores if j["salida"] is None]
    r["activos_final"] = len(activos)
    viejos = [j for j in activos if not j["nuevo"]]
    nuevos = [j for j in activos if j["nuevo"] and dias - j["ingreso"] >= 30]
    r["resets_mediano_originales"] = _mediana([j["resets"] for j in viejos])
    r["resets_mediano_nuevos"] = _mediana([j["resets"] for j in nuevos])
    r["equipo_medio_originales"] = mean(j["equipo"] for j in viejos) if viejos else None
    r["equipo_medio_nuevos"] = mean(j["equipo"] for j in nuevos) if nuevos else None
    r["llegan_a_1000_resets_pct"] = _pct(sum(j["resets"] >= 1000 for j in originales), len(originales))
    r["resets_max_dia"] = max((s["resets_maximo"] for s in semanas), default=0)
    r["semana_llenos_80pct"] = next((s["semana"] for s in semanas if s["pct_llenos"] >= 80), None)
    return r


def promediar(resumenes):
    """Promedia las semillas; ignora los vacíos (None)."""
    claves = {k for r in resumenes for k in r}
    salida = {}
    for clave in claves:
        valores = [r[clave] for r in resumenes if r.get(clave) is not None]
        salida[clave] = mean(valores) if valores else None
    return salida


def formato(valor, decimales=0, sufijo=""):
    if valor is None:
        return "—"
    return f"{valor:,.{decimales}f}".replace(",", " ").replace(".", ",") + sufijo


def tabla(titulo, filas, columnas, datos):
    """filas: (etiqueta, clave, decimales, sufijo); columnas: nombres de escenario."""
    lineas = [f"### {titulo}", "", "| Medida | " + " | ".join(columnas) + " |",
              "|---|" + "---:|" * len(columnas)]
    for etiqueta, clave, decimales, sufijo in filas:
        celdas = [formato(datos[c].get(clave), decimales, sufijo) for c in columnas]
        lineas.append(f"| {etiqueta} | " + " | ".join(celdas) + " |")
    return "\n".join(lineas) + "\n"

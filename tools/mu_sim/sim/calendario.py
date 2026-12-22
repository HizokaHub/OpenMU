"""Qué evento empieza en cada hora. Esquemas A, B y C de §54."""
MIERCOLES, SABADO, DOMINGO = 2, 5, 6
EVENTOS_DE_SALA = ("blood_castle", "chaos_castle", "devil_square", "illusion_temple")


def eventos_de_la_hora(esquema, dia_semana, hora):
    """Lista ordenada de (minuto, evento)."""
    if dia_semana == SABADO and hora == 20:
        return [(0, "castle_siege")]
    if dia_semana in (MIERCOLES, DOMINGO) and hora == 20:
        return [(0, "crywolf")]
    if esquema not in ("A", "B", "C"):
        raise ValueError(f"Calendario desconocido: {esquema}")
    lista = [(0, "jefe")]  # uno por hora (mapa §78)
    if esquema == "B":
        # cada evento cada hora: chocan de a dos; el que se anuncia primero se turna
        primero = [(5, "blood_castle"), (5, "chaos_castle"), (35, "devil_square"), (35, "illusion_temple")]
        if hora % 2:
            primero = [primero[1], primero[0], primero[3], primero[2]]
        lista += primero
    elif esquema == "A" or hora >= 10 or hora < 2:
        if hora % 2 == 0:
            lista += [(5, "blood_castle"), (35, "chaos_castle")]
        else:
            lista += [(5, "devil_square"), (35, "illusion_temple")]
    if hora in (14, 22):
        # Kanturu reemplaza al Blood Castle de esa hora
        lista = [(m, n) for m, n in lista if n != "blood_castle"] + [(5, "kanturu")]
    if hora % 4 == 0:
        lista.append((50, "invasion_dorada"))
    if hora in (15, 23):
        lista.append((50, "white_wizard"))
    return sorted(lista, key=lambda x: x[0])


def hay_happy_hour(hora):
    return hora in (13, 21)

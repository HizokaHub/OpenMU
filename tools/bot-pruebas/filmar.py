"""Filma escenas con bots y la camara de director del cliente (MU_CINE_FILE).

Antes: el cliente abierto en Lorencia con MU_CINE_FILE puesto, OBS grabando, y testgm2Rf/testgm2Sum prestados a testgm.
Uso: python -I filmar.py <archivo de camara> <marcas.txt> [escena ...]
"""
import sys
import time
from pathlib import Path

sys.path.insert(0, str(Path(__file__).parent))
from bots import enviar  # noqa: E402

CAMARA = Path(sys.argv[1])
MARCAS = Path(sys.argv[2])

PERSONAJES = {
    "Dk": "testgmDk", "Dw": "testgmDw", "Elf": "testgmElf", "Mg": "testgmMg",
    "Dl": "testgmDl", "Sum": "testgm2Sum", "Rf": "testgm2Rf",
}


def camara(*tomas):
    """Cada toma: (segundo, giro, inclinacion, distancia, zoom, foco)."""
    texto = "ui=0\n" + "".join(" ".join(str(v) for v in t) + "\n" for t in tomas)
    CAMARA.write_text(texto, encoding="ascii")


def ordenar(*ordenes):
    respuesta = enviar(list(ordenes))
    texto = respuesta if isinstance(respuesta, str) else "".join(respuesta)
    with MARCAS.open("a", encoding="utf-8") as f:
        f.write(texto)
    return texto


def marca(nombre):
    with MARCAS.open("a", encoding="utf-8") as f:
        f.write(f"#MARCA {time.time():.2f} {nombre}\n")


def crear(bot, clase, x, y):
    ordenar(f"crear {bot} {PERSONAJES[clase]} 0 {x} {y}", f"curar {bot}")


def curar(*bots):
    ordenar(*[f"curar {b}" for b in bots])


def intro():
    """Plano de presentacion: las siete clases en fila."""
    ordenar("fuera todos")
    for i, clase in enumerate(["Dk", "Dw", "Elf", "Mg", "Dl", "Sum", "Rf"]):
        crear(clase.lower(), clase, 186, 121 + i * 2)
    camara((0, 60, -28, 800, 1.0, "186,121"), (0.1, 60, -28, 800, 1.0, "186,121"),
           (9, 95, -22, 900, 1.0, "186,133"), (13, 40, 8, 2100, 1.0, "186,127"))
    time.sleep(1.5)
    marca("intro")
    time.sleep(13.5)
    marca("fin")


def mostrar(nombre, clase, habilidades, distancia=1150):
    """Una clase luciendo sus habilidades contra un muneco."""
    ordenar("fuera todos")
    crear("a", clase, 188, 131)
    crear("d", "Dl", 191, 131)
    # De lado: asi el muneco (Dark Lord) nunca tapa a la clase que actua.
    camara((0, 105, -16, distancia + 150, 1.0, "189.5,131"), (0.1, 105, -16, distancia + 150, 1.0, "189.5,131"),
           (5, 125, -8, distancia - 150, 1.0, "189.5,131"), (10, 150, -12, distancia - 200, 0.95, "189.5,131"),
           (15, 170, -22, distancia + 100, 1.0, "189.5,131"))
    time.sleep(2)
    marca(nombre)
    for habilidad in habilidades:
        curar("a", "d")
        ordenar(f"usar a {habilidad} d 2 900")
    time.sleep(1)
    marca("fin")


def clases():
    mostrar("Blade Knight", "Dk", [41, 42, 43, 232, 47])
    mostrar("Soul Master", "Dw", [9, 14, 39, 10, 38], 1350)
    mostrar("Muse Elf", "Elf", [235, 52, 51, 46], 1250)
    mostrar("Magic Gladiator", "Mg", [55, 236, 237, 9], 1300)
    mostrar("Dark Lord", "Dl", [61, 65, 78, 238], 1350)
    mostrar("Summoner", "Sum", [214, 215, 230], 1300)
    mostrar("Rage Fighter", "Rf", [262, 264, 265, 263], 1150)


def apoyos():
    """Los buffs de una party."""
    ordenar("fuera todos")
    for bot, clase, x, y in [("dk", "Dk", 185, 125), ("dw", "Dw", 185, 127), ("elf", "Elf", 183, 126),
                             ("dl", "Dl", 186, 126), ("rf", "Rf", 184, 124)]:
        crear(bot, clase, x, y)
    ordenar("grupo dl dk", "grupo dl dw", "grupo dl elf", "grupo dl rf")
    camara((0, -30, -10, 1500, 1.0, "184.5,125.5"), (0.1, -30, -10, 1500, 1.0, "184.5,125.5"),
           (14, 70, -24, 900, 1.0, "184.5,125.5"))
    time.sleep(2)
    marca("Buffs de party")
    ordenar("usar dk 48 dk", "usar dw 16 dk", "usar dw 16 dl", "usar elf 28 dk", "usar elf 27 dl",
            "usar dl 64 dl", "usar rf 267 rf", "usar rf 268 rf")
    time.sleep(3)
    marca("fin")


def pelea():
    """Tres contra tres."""
    ordenar("fuera todos")
    azul = [("a", "Dl", 183, 124, 65), ("b", "Rf", 184, 126, 265), ("c", "Sum", 182, 127, 230)]
    rojo = [("x", "Dl", 188, 124, 78), ("y", "Mg", 187, 126, 236), ("z", "Elf", 189, 127, 235)]
    for bot, clase, x, y, _ in azul + rojo:
        crear(bot, clase, x, y)
    ordenar("grupo a b", "grupo a c", "grupo x y", "grupo x z")
    camara((0, 0, 6, 2200, 1.0, "185.5,125.5"), (0.1, 0, 6, 2200, 1.0, "185.5,125.5"),
           (6, 45, -12, 1300, 1.0, "185,125.5"), (13, 110, -4, 1000, 0.95, "Botb"),
           (20, 200, -20, 1500, 1.0, "185.5,125.5"), (28, 270, 10, 2300, 1.0, "185.5,125.5"))
    time.sleep(2)
    marca("Pelea 3 contra 3")
    inicio = time.time()
    while time.time() - inicio < 28:
        ordenar("usar a 65 x 1 100", "usar x 78 a 1 100", "usar b 265 y 1 100", "usar y 236 b 1 100",
                "usar c 230 z 1 100", "usar z 235 c 1 100", "curar y", "curar z")
    marca("fin")


def jefe():
    """Las siete clases contra un jefe. El cliente (testgmDl) ya esta dentro de la sala y hace de camara."""
    ordenar("fuera todos")
    lista = [("a", "Dl", 65), ("b", "Rf", 265), ("c", "Sum", 230), ("x", "Dl", 78), ("y", "Mg", 236), ("z", "Elf", 235),
             ("w", "Dw", 9), ("k", "Dk", 43)]
    for i, (bot, clase, _) in enumerate(lista):
        crear(bot, clase, 186, 121 + i)
    ordenar(*[f"jefe {bot}" for bot, _, _ in lista])
    camara((0, 0, 0, 1900, 1.0, "hero"), (0.1, 0, 0, 1900, 1.0, "hero"), (8, 60, -16, 1300, 1.0, "hero"),
           (16, 150, -4, 1100, 0.95, "hero"), (26, 230, -22, 1700, 1.0, "hero"), (36, 320, 8, 2600, 1.0, "hero"))
    time.sleep(1)
    marca("Jefe: Reina de Hielo")
    inicio = time.time()
    while time.time() - inicio < 36:
        ordenar("curar testgmDl", *[orden for bot, _, hab in lista for orden in (f"curar {bot}", f"usar {bot} {hab} monstruo 1 100")])
    marca("fin")
    ordenar(*[f"estado {bot}" for bot, _, _ in lista])


ESCENAS = {"jefe": jefe, "intro": intro, "clases": clases, "apoyos": apoyos, "pelea": pelea}

if __name__ == "__main__":
    for nombre in sys.argv[3:] or ["intro", "clases", "apoyos", "pelea"]:
        ESCENAS[nombre]()
    ordenar("fuera todos")

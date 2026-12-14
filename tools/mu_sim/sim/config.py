"""Lee config.toml y permite cambiar valores al correr (--set a.b=valor)."""
import copy
import os
import tomllib

RUTA = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "config.toml")


def cargar(cambios=None, ruta=RUTA):
    with open(ruta, "rb") as archivo:
        config = tomllib.load(archivo)
    return aplicar(config, cambios or {})


def aplicar(config, cambios):
    """Devuelve una copia con los cambios {"seccion.clave": valor} aplicados."""
    nueva = copy.deepcopy(config)
    for ruta, valor in cambios.items():
        partes = ruta.split(".")
        destino = nueva
        for parte in partes[:-1]:
            destino = destino[parte]
        if partes[-1] not in destino:
            raise KeyError(f"No existe el valor de configuración «{ruta}»")
        destino[partes[-1]] = valor
    return nueva


def leer_valor(texto):
    """Convierte el texto de --set en número, lista, verdadero/falso o texto."""
    try:
        return tomllib.loads(f"v = {texto}")["v"]
    except tomllib.TOMLDecodeError:
        return texto

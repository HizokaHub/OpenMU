# Simulador del MU normal (etapa 1)

Juega 180 días con 100 o 200 jugadores inventados, sin abrir el juego y sin pagar nada.
Especificación: `docs/mu-normal-simulacion-spec.md`. Informe: `docs/mu-normal-simulacion-informe.md`.

## Correr

Desde la carpeta `openmu-aram` (solo necesita Python 3.11 o más; no instala nada):

```powershell
python tools/mu_sim/run.py
```

Corre todas las comparaciones (unos 25-30 minutos en un PC de 4 núcleos) y escribe
`tools/mu_sim/resultados/tablas.md` y `resumen.json`.

```powershell
python tools/mu_sim/run.py --rapido
```

Prueba corta del caso base (menos de un minuto).

```powershell
python tools/mu_sim/run.py --solo base --set eventos.extra.nivel=mucho caida.excelente=0.0001 --salida tools/mu_sim/resultados/prueba
```

Cambiar valores sin tocar el archivo de configuración.

```powershell
python -m unittest discover -s tools/mu_sim/pruebas
```

Pruebas de las reglas principales.

## Dónde está cada cosa

| Archivo | Qué tiene |
|---|---|
| `config.toml` | **Todos los números**, marcados como decidido, leído del código o supuesto |
| `sim/progresion.py` | EXP, niveles, resets, golpe del personaje, velocidad de caza, zonas y jaulas |
| `sim/objetos.py` | Caída, Bless, Soul, Chaos Machine, opciones y alas; el tope de 10 h está en `sim/mundo.py` |
| `sim/mercado.py` | Mercado global: precios, comisión y límites |
| `sim/eventos.py`, `sim/calendario.py` | Eventos, premios, jefes y calendarios A, B y C |
| `sim/jugador.py`, `sim/mundo.py` | Personalidades, decisiones, aprendizaje, abandono y el paso del tiempo |
| `sim/escenarios.py` | Las comparaciones y las pruebas «¿qué pasa si…?» |

## Cómo deciden los jugadores

- En cada hora eligen la zona que más les rinde para **sus** metas, y guardan cuánto les rindió de verdad.
- Para cada evento recuerdan cuánto les dio por minuto (con y sin premio grande, por separado). Van si
  le gana a seguir cazando, según sus gustos; a veces prueban igual. Lo que nunca han hecho les parece prometedor.
- Cada semana copian en parte a alguien de su misma personalidad que avanzó más.
- Si pasan semanas sin avanzar, juegan menos o se van. Entran jugadores nuevos.

## Lo que no simula

El combate en sí (quién gana una pelea es una probabilidad), el PvP (solo la pérdida de zen), el árbol
master, el ranking mensual, la carrera al reset 200, los gremios más allá del castillo, las trampas ni las
cuentas múltiples (las 10 h compartidas por IP). Para el combate está la
etapa 2: bots dentro del servidor, cuando los eventos estén programados.

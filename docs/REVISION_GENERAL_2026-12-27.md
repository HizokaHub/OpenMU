# Revisión general con bots (2026-12-27)

## Probado y correcto (juego en memoria, datos reales)
- **41 recetas** de todas las máquinas: Chaos Goblin, Pet Trainer, Elphis, Osbourne, Jerridon, Cherry Blossom Spirit, Seed Master y Seed Researcher (incluye alas 1-3, +10 a +15, sockets: crear semilla, esfera, montar y quitar; Harmony, refinar, quitar Harmony, opción Guardian, Fenrir, entradas de eventos).
- **Joyas:** Bless, Soul, Life, Harmony y piedra de refinado.
- **Tiendas:** 441 objetos se compran y se venden; no se gana zen revendiendo.

## Fallos encontrados
1. **Harmony no se podía fabricar:** Elphis solo está en el mapa del evento Kanturu, sin portal ni viaje. Arreglo: actualización «MU normal: harmony NPC» (Aida 82,13). *Falta aplicarla en la base.*

## Observaciones (no cambiadas)
- Thompson (231) y los mercaderes errantes Martin (248) y Harold (250) no están en ningún mapa; Moss (492) y Bolo (578) tienen la tienda vacía.

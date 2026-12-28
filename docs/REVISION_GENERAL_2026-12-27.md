# Revisión general con bots (2026-12-27)

## Probado y correcto (juego en memoria, datos reales)
- **41 recetas** de todas las máquinas: Chaos Goblin, Pet Trainer, Elphis, Osbourne, Jerridon, Cherry Blossom Spirit, Seed Master y Seed Researcher (incluye alas 1-3, +10 a +15, sockets: crear semilla, esfera, montar y quitar; Harmony, refinar, quitar Harmony, opción Guardian, Fenrir, entradas de eventos).
- **Joyas:** Bless, Soul, Life, Harmony y piedra de refinado.
- **Tiendas:** 441 objetos se compran y se venden; no se gana zen revendiendo.

## Fallos encontrados
1. **Harmony no se podía fabricar:** Elphis solo está en el mapa del evento Kanturu, sin portal ni viaje. Arreglo: actualización «MU normal: harmony NPC» (Aida 82,13). **Aplicada el 2026-12-27** y vista en el juego.

2. **Tienda del MOBA: el botón «comprar set completo» no se veía** (quedaba debajo del panel de detalle, con el precio encimado). Arreglado en `mu-main` `moba-camera`, compilado y comprado un set en el juego. *Publicado (2612272130).*
3. `prueba_tienda.py` hacía clic donde ya no está el herrero y decía «sin problemas» sin abrir la tienda. Corregido el clic; sus clics de compra siguen viejos (no compra): no fiarse de su «sin problemas».

## También probado
- **Todas las habilidades de las 7 clases** (bots en el juego): funcionan. La Elfa necesita flechas puestas (correcto).
- **Dark Side** se ve con el bot (ya reiniciado).
- **Viajes:** todos los warps (Icarus pide alas) y 116 puertas. **Eventos:** Devil Square 2, Blood Castle 2 y Chaos Castle 2 abren, dejan entrar con entrada, empiezan, terminan y sacan.
- **Reset** (400 → 10, cobra 1.000.000; sin zen no deja).
- **En vivo:** entrar y salir del MOBA, tienda (pestañas, comprar, deshacer, vender, set), `/baul`, `/horas`, `/rankpk`, `/bloquear`, `/sugerencia`.
- **Pruebas del proyecto:** 1561 de 1561.

## No probado
- Los 10 jefes en vivo uno por uno en esta pasada (sí en memoria; en vivo solo lo filmado el 2026-12-26).
- Los demás niveles de eventos, White Wizard e invasiones, misiones de cambio de clase, guild, comercio, duelo entre personas.
- MOBA en vivo: partida completa, reconectar, colores PK, pings, sonidos y anunciador.
- Sonido, sensación de juego y varias personas reales por internet: no se pueden probar con bots.

## Ojo al probar
- Una cuenta con 7 personajes no logra volver a entrar («Connection lost»): al prestar Rf o Summoner a `testgm`, devolverlos antes de usar `/moba`.

## Observaciones (no cambiadas)
- Thompson (231) y los mercaderes errantes Martin (248) y Harold (250) no están en ningún mapa; Moss (492) y Bolo (578) tienen la tienda vacía.

## Segunda pasada (2026-12-27, noche)

**Simulado (26 de 26):** 499 misiones; Devil Square 1-7, Blood Castle 1-8 y Chaos Castle 1-7 (entrar y salir); invasiones White Wizard, Golden y Dragón Rojo.

**Jefes en vivo con 8 bots:**
- Cayeron: Reina de Hielo, Hydra, Zaikan, Hell Maine, Fénix Oscuro y Kundun (renació una vez).
- Sin terminar (el script se rindió o se le acabó el tiempo; repetir): Balrog (quedó en 1,27 millones de 5,31), Dragón Rojo (4,25 de 5,31; se vio volar y aterrizar), Selupan (los bots solo pegaron a los huevos), Erohim (1,47 de 4,72).
- Sin ver en pantalla: Erohim y Kundun (el personaje quedó en la sala de Selupan).
- Registro del servidor sin errores.

**Cambios de dibujo (cliente):** anillo de la Reina de Hielo (publicado) y fuego del Balrog (`mu-main` `64009474`, publicado en 2612272336 junto con el resto de las marcas (`64322f7d`). Ya no hay marcas a cuadros; Hydra, Selupan (charcos), Dragón Rojo y los demás sin mirar con el dibujo nuevo.

**Falta:** repetir los cuatro jefes, guild y partida completa del MOBA en vivo.

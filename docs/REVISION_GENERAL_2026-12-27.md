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

## Tercera pasada (2026-12-28, madrugada)

**Jefes en vivo con 8 bots: los cuatro cayeron.** Balrog (unos 2 min), Selupan (huevos, arañas, charcos y aparición vistos), Dragón Rojo (vuela, aterriza, avisos y premios) y Erohim (protectores y título «Cazadragones» a la vista). El botón «Entrar» vuelve a meter en la sala al que muere.
- Para probar con bots: la habilidad solo daña de cerca; el guion debe acercar (`mover <bot> junto <otro>`) a los que pegan de lejos. Los huevos del nido de Selupan están en `MuNormalSelupanRoom.Nest`.
- Sin ver: icono de la bendición de Erohim (los bots no tienen guild).

**Guild en vivo:** crear (NPC en Devias 215,45), nombre sobre el personaje, chat `@`, ventana (Gremio y Miembros) y disolver (desde la pestaña «Gremio») funcionan. Invitar y expulsar sin probar (hacen falta dos personas).

**Fallos encontrados (sin corregir):**
1. **Nadie puede salir ni disolver un guild** si su cuenta no tiene código de seguridad (46 de 48 cuentas): sale «Wrong Security Code» siempre. `GuildKickPlayerAction.cs` compara contra un texto vacío; `DeleteCharacterAction` sí lo trata (usa la contraseña).
2. Al crear un guild sin zen o sin nivel, además del aviso correcto sale en rojo «El nombre del gremio ya existe» (`GuildCreateAction.cs`).
3. Textos: el aviso de salir del guild pide la «contraseña de WEBZEN.COM»; en la pestaña «Gremio» se cortan «Fecha de creación» y «Anuncio del gremio»; en la ventana «Disolver» de la pestaña Miembros no hace nada.

**MOBA en vivo (5 contra 5 con bots): quedó sin terminar** (se miró hasta el minuto 2). Funcionan la cola, el aviso «Partida encontrada», aceptar con Intro, elegir habilidades, la cuenta atrás, el minimapa y el aviso de inactivo. Estando solo, la partida con bots tarda 6 min en empezar. **Falta:** verla hasta que caiga un Nexo, la tabla de resultados, la vuelta a Lorencia y los colores PK.
4. Dentro de la arena del MOBA sale el aviso de jefes del MU normal («La Hydra aparece en 5 minutos. Anótate en el aviso de la derecha»).

Datos de prueba: el zen de `testgmDw` y el código de seguridad de la cuenta `testgm` se cambiaron para probar el guild y quedaron como estaban; el guild «Prueba» se disolvió. `testgmDw` recibió 2 advertencias de la cola del MOBA (mi guion no aceptó a tiempo).

## Cuarta pasada (2026-12-28, tarde)

**Arreglado, probado, servidor reiniciado y cliente publicado (2612281931; `mu-main` `6d83e0db`):**
- Salir, expulsar y disolver un guild sin código de seguridad: se pide la contraseña de la cuenta (el cliente ya deja escribir letras).
- Los jefes del MU normal ya no se anuncian a los campeones dentro del MOBA.
- Crear un guild sin zen o nivel ya no agrega «El nombre del gremio ya existe» (sin ver en pantalla).
- Textos: «Quitar rango», «Expulsar», «Asistente», «Personaje», contraseña sin WEBZEN, rótulos cortados (estos últimos sin ver en pantalla); el miembro raso muestra solo «[Guild]».
- Órdenes nuevas de bots: `gremio <bot> <maestro>` y `salirgremio <bot>`.

**Guild en vivo (personaje GM + un bot): completo.** Crear, invitar, dar rango, quitar rango, expulsar con contraseña, que el bot salga solo y disolver. «Quitar rango» no respondió al primer clic; repitiendo la selección sí.

**MOBA en vivo, partida entera (5 contra 5, 28:25, ganó el rojo).** Video: `Proyectos/videos/MOBA_partida_2026-12-28.mp4` (31 min). Funcionan cola, aceptar, habilidades, torres, niveles 1 a 30, tienda, vuelta a la base, tabla de resultados y vuelta automática. 0 errores en el registro. No vi avisos de jefes dentro de la arena en los cuadros revisados (uno cada 20 s).
Visto, sin arreglar:
1. En el final, el aviso dorado «DERROTA» se dibuja encima del botón de la tabla.
2. La tabla y el aviso dicen «Volver a Lorencia», pero vuelve donde estabas (Devias).
3. En la jungla los árboles y arbustos tapan al campeón: solo se ve la barra de vida.
4. Los mensajes largos de puntos de stats llenan la izquierda de la pantalla en cada nivel.
5. 483 avisos `MOBA-CREEP-BLOCK` y 484 `CREEP-JITTER` en la partida (minions trabados o temblando).
- El campeón terminó con 0 de daño a campeones: mi guion casi no lanzó (20 lanzamientos) y caminó solo. No prueba un fallo, pero el daño del jugador humano queda sin comprobar.
- Sin ver: colores PK de campeones (salió un aviso rojo «Forajido» de un bot, que es el PK propio del MOBA) y el final ganando.

Puntos 1 y 2 corregidos en el código (compilado, sin ver en pantalla; cliente publicado 2612282042 y servidor reiniciado el 2026-12-28).

Punto 4 corregido (mensaje de puntos corto, ayuda solo al primer nivel; falta reiniciar). Punto 5, mirado sin cambiar nada: 91 minions distintos trabados, casi siempre 8-12 s (3 casos de 31-37 s, cerca de la mitad del carril central); de 484 avisos de temblor, 185 avanzaban bien y 131 casi no avanzaban. Hace falta verlo en pantalla antes de tocar el movimiento.
Punto 3 (árboles que tapan al campeón): el usuario decidió no cambiarlo.

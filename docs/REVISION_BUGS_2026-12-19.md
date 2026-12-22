# Revisión de bugs (empezada el 2026-12-19)

Pedido del usuario: tras el bug de inventario jugando en el notebook con datos móviles, revisar **todo** el juego, archivo por archivo, y arreglar lo que aparezca. Esto es la primera pasada, por riesgo; no cubre todo.

## Estado

**En marcha desde el 2026-12-19 ~14:50:** servidor reiniciado en Release con los arreglos (respaldo previo `openmu_20261219_1449.dump`) y cliente **2612191452** publicado exigiendo actualización (cambian `Main.exe` y el número de versión; lo servido por mumobax.com coincide). Tras el reinicio, con el bot: entrada a la arena y quitar y poner el arma con clic derecho, sin errores en el registro.

## Arreglado

| Bug | Efecto | Dónde |
|---|---|---|
| Clic derecho mientras un movimiento esperaba respuesta | Objeto invisible (su hueco rechazaba cosas) o tirado al suelo | cliente |
| Respuesta de un movimiento que no llega | No se podía mover nada hasta cerrar el juego | cliente |
| El pedido de recargar el inventario no lo atendía el servidor | La autorreparación del cliente no hacía nada | servidor |
| Morir con la tienda u otra ventana abierta | Sin vida, sin morir ni reaparecer | servidor |
| Comprar algo apilable sin oro, o compra por cantidad rechazada | La tienda no dejaba comprar más | servidor |
| Compra o venta sin respuesta antes de reconectar | Tienda trabada hasta cerrar el juego | cliente |
| Recarga automática de flechas con un movimiento pendiente | Flechas desaparecidas de la pantalla | cliente |

Además queda `[ITEM-MOVE]` en el registro cuando se rechaza un movimiento.

Probado en el PC con el bot: quitar arrastrando, equipar y quitar con clic derecho, doble clic derecho. **Sin probar:** con conexión lenta real, la muerte con la tienda abierta en partida, las compras rechazadas.

### MU normal, cuarta pasada (2026-12-22): salas de jefe, baúl y caza

| Bug | Efecto |
|---|---|
| Hay 3 servidores de juego y cada uno guardaba su propio baúl en el mismo archivo | Un servidor borraba los premios, buffs y ranking guardados por otro |
| Lo mismo con las horas de caza del día, y cambiando de servidor empezaban de cero | Límite diario sin efecto |
| Cambiando de servidor se peleaba otra vez el mismo jefe | Hasta 3 premios por cuenta y hora |
| El baúl se escribía directo sobre el archivo | Un corte a media escritura lo dejaba vacío y se perdía todo |
| Tocar «Entrar» muerto o cambiando de mapa | La cuenta quedaba como «ya peleó» |
| Volver desde una copia de mapa al cerrar la sala | Usaba el número del mapa de la sala |

1505 pruebas correctas. Sin probar en juego.

Riesgos menores sin cambiar: al morir un jefe, la limpieza de la sala puede cruzarse con su turno de ese segundo (podría quedar un ayudante o una marca hasta que la sala se cierre, 30 s); la espera contra matar varias veces a la misma víctima es por servidor. Comandos de chat, combate y cliente: ver la quinta pasada.

### MU normal, quinta pasada (2026-12-22): chat, combate y cliente

| Bug | Efecto |
|---|---|
| Selupan está en Raklion, mapa «fuerte»: sus golpes usaban los valores de final de juego | 90.000 de daño por golpe incluso en la sala de principiantes |
| El Dragón Rojo en su 4.º vuelo marcaba hasta 72 casillas y el mensaje lleva 62 | Casillas que pegaban sin verse. Ahora las 6 líneas son algo más cortas |
| `/reportar` y `/sugerencia` sin freno | Se podía llenar el registro |

Cliente del MU normal (banner, baúl, marcas, iconos, vuelo, título, nombre de Kundun): revisado por lectura, sin hallazgos. 1506 pruebas correctas. Sin probar en juego.

## MOBA, pasada del 2026-12-22 (parcial)

| Bug | Efecto |
|---|---|
| La regla de zen al morir no excluía a los campeones | Cada muerte por súbdito, torre o monstruo quitaba 3 % del oro de la partida |
| Matar campeones contaba como PK | Los campeones quedaban marcados como asesinos |

Sin hallazgos: permisos de las órdenes de prueba, fin de partida, rendición, regreso a base, buffs/combo/reaparición del MU normal sobre la arena. 1506 pruebas correctas.

**Sin revisar en esta pasada:** el MOBA tiene unas 49.000 líneas. Faltan bots, habilidades una por una, IA de súbditos y torres, jungla, jefes de la arena (Golden, Selupan), tienda y oro, cola y castigos, salas, comandantes y la parte de cliente.

## Revisado sin hallazgos

- Tamaños de los 619 objetos: iguales en cliente y servidor.
- Ventas al vendedor, recoger y tirar: el servidor responde en todos los caminos.
- Órdenes de chat de prueba (oro, nivel, bots): solo GM. `/makechar` y `/learnskills` abiertas a todos, al parecer a propósito (beta).
- Errores del registro de los últimos 6 días: solo cortes de conexión y Castle Siege el 13-12 (fallo pasajero de la base).

## Segunda pasada (2026-12-19, tarde)

**Ojo:** todo lo de abajo está subido al repositorio, pero **no está en marcha**: el servidor no se reinició y el cliente no se publicó. El abuso de zen del baúl sigue abierto en el servidor en marcha hasta reiniciarlo.

### Arreglado en el servidor (`moba/f10-balance`)

| Bug | Efecto |
|---|---|
| Montos negativos en el baúl (requiere cliente modificado) | **Se creaba zen de la nada**; además se podía sacar zen con el baúl bloqueado con clave |
| Cambiar el monto de zen en un intercambio | No dejaba subirlo hasta el total que uno tenía |
| Quitar el «aceptar» de un intercambio | Al otro le seguía saliendo aceptado |
| Morir o desconectarse con un intercambio pedido o abierto | El otro quedaba con la ventana trabada |
| Tienda personal: el precio cambia mientras se compra | Se compraba al precio nuevo sin aviso; sin zen no respondía nada |
| Responder una solicitud de gremio de alguien que se fue | El maestro quedaba «ocupado» para siempre |
| Grupo: aceptar a quien ya salió, o expulsar un número que no existe | Integrante fantasma / error en el servidor |
| Campeón del MOBA sacado de la arena (`/move`, portales, tienda personal, duelos, órdenes de chat) | Podía vender a jugadores reales objetos comprados con oro de la partida |
| Poner o barrer un ojo estando muerto | Se podía |
| Cambiar de personaje estando en cola o sala | Quedaba anotado y podía romper el arranque de la partida |
| Desconectarse muerto y volver antes de reaparecer | Se saltaba la espera y quedaba **una segunda copia** del campeón en la arena; el doble reaparecía donde había muerto |
| Arma inicial del campeón en la mano del escudo (todas las clases menos la elfa) | Lo visto con `testgmDw`: báculo a la derecha del panel y en rojo. Un caballero que compraba espada quedaba con dos armas sin quererlo |

Además: los comandos de prueba `/mobaduel`, `/mobaf10`, `/mobaskillset` y `/mobaskilltest` ahora se anuncian como de GM (hacían fallar una prueba).

### Arreglado en el cliente (`moba-camera`, compilado, sin publicar)

- Al volver al pueblo o cambiar de personaje quedaban en pantalla la tabla de resultados y otras ventanas del MOBA.

### Arreglado en el MU normal (rama `mu-normal`)

| Bug | Efecto |
|---|---|
| Borrar y crear personajes daba otra vez los 100.000 zen del kit | Zen sin límite. Ahora se anota por cuenta en `kit-zen.txt` (junto al registro del juego) |
| La sala de jefe se llevaba a alguien en intercambio o duelo | Ahora le pide terminar y escribir `/jefe` |

Los arreglos de `moba/f10-balance` (baúl y MU Helper incluidos) ya están en `mu-normal` (unión `0d1fe5608`, 2026-12-19; 1458 pruebas correctas). Sin probar en juego.

### MU normal, tercera pasada (2026-12-19, noche)

Revisados por lectura de código: sala, horario y premios de jefe, baúl de premios, mascotas, buffs, combo, PK y zen, límite de caza y kit inicial. No se revisó `MuNormalCombat.cs` (fórmulas, ya cubiertas por mediciones). Nada probado en juego.

| Bug | Efecto |
|---|---|
| Matar al jefe en los 30 s posteriores a «se retira» | Daba los premios igual, pasado el tiempo |
| `/jefe` escrito dentro de Blood Castle, Devil Square o Chaos Castle | Sacaba al jugador del evento a medias |
| `/baul` con un intercambio abierto | Al cancelar el intercambio el premio desaparecía |

## Revisado sin hallazgos (segunda pasada)

- Máquina del caos y baúl en el cliente: ningún camino queda esperando para siempre.
- Paquetes `D5`: los campos tienen límite (lo único, el ojo estando muerto, arriba).
- Golpes de área que manda el cliente: ninguna habilidad de la base depende de ellos, así que no sirven para saltarse maná ni recarga.
- Control del compañero ausente, órdenes a invocaciones y mascotas del Dark Lord: comprueban equipo, dueño y estado (solo mirado el código).
- Saldos de zen de la base: ninguno negativo; los 12 grandes son exactamente 100.000.000 (valor de fábrica de las cuentas de prueba).
- MU normal: cargos de gremio y expulsiones (permisos), baúl de premios de jefe, límite diario de botín, precios de tienda (no hay reventa con ganancia).

## MU Helper (2026-12-19)

**Decidido por el usuario:** el MU Helper debe funcionar al 100 %, también en la arena, y consume zen (en la arena, el oro de la partida). Las pociones del kit del MU normal se venden y traspasan sin problema.

| Bug | Efecto | Dónde |
|---|---|---|
| Al acabarse el zen se quedaba colgado detenerlo | No se apagaba (seguía gratis en el cliente), no se podía volver a activar y podía trabar al personaje | servidor |
| El campeón no traía la configuración del Helper del personaje | Había que configurarlo en cada partida | servidor |
| No tomaba la poción compleja, la única de la arena y del MU normal | Nunca se curaba | cliente |
| En la arena podía perseguir a los súbditos del propio equipo | No peleaba | cliente |
| Con un buff o cura en recarga, o no aprendida, se quedaba quieto | No atacaba ni tomaba pociones | cliente |

Arreglos subidos (servidor `c3cc0a96a`, 1329 pruebas correctas; cliente `109dee4f`, compilado), **sin poner en marcha ni publicar**.

**Sin probar en juego.** El Helper ataca súbditos y monstruos, no campeones enemigos (decidido por el usuario el 2026-12-19). No bebe maná solo (nunca lo hizo).

## Falta revisar (y por qué)

1. **Combate y habilidades una por una**: necesita correr `/mobaskilltest` en un servidor; el que está en marcha no se podía reiniciar.
2. **Probar en juego todo lo de esta pasada**: reconexión a media partida (viva y muerta), intercambio, tienda personal, arma inicial. Necesita reiniciar el servidor.
3. **MU normal**: el combate, los duelos, las mascotas, los buffs y la sala de jefe se revisaron solo por encima o nada; nada probado en juego. La parte de cliente del MU normal no se miró.
4. **Cliente en el notebook** (resoluciones, caídas `0xc0000374`): necesita el notebook.

## Cambios de reglas por decidir

- Cambiar equipo estando muerto: hoy no se puede (ahora avisa).


## Riesgos menores anotados

- Las recargas de habilidades que dibuja el cliente no se borran entre partidas (solo cuando cambia el estado del campeón).
- Los GM pueden salir de la arena con un campeón.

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

## Revisado sin hallazgos

- Tamaños de los 619 objetos: iguales en cliente y servidor.
- Ventas al vendedor, recoger y tirar: el servidor responde en todos los caminos.
- Órdenes de chat de prueba (oro, nivel, bots): solo GM. `/makechar` y `/learnskills` abiertas a todos, al parecer a propósito (beta).
- Errores del registro de los últimos 6 días: solo cortes de conexión y Castle Siege el 13-12 (fallo pasajero de la base).

## Falta revisar

1. Ventanas con clic que esperan respuesta: baúl, intercambio, máquina del caos, tienda personal, grupo, gremio.
2. Paquetes `D5` del MOBA: límites de cada campo (hubo auditoría el 12-11; revisar lo agregado después).
3. Lo que pasa al reconectarse a media partida (el cliente conserva estado).
4. Combate, habilidades, mascotas, invocaciones, control del compañero AFK, visión, salas y colas.
5. MU normal (rama `mu-normal`): todo, sin probar en juego.
6. Cliente en el notebook (resoluciones, caídas `0xc0000374` pendientes).

## Visto y sin explicar

- El personaje de pruebas `testgmDw` entró a la arena con el báculo en la mano derecha del panel (la del escudo), con fondo rojo; al volver a equiparlo fue a la izquierda. Comprobar si ya estaba así guardado o si la arena o `MoveItemAction` permiten poner ahí un báculo.

## Cambios de reglas por decidir

- Cambiar equipo estando muerto: hoy no se puede (ahora avisa).

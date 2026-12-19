# Estado del MOBA y del MU normal (para retomar)

**Conversación nueva: lee solo este archivo.** `GAMEDESIGN.md` pesa 1 MB: no leerlo entero, buscar (Grep) la parte que haga falta. Al terminar una tarea, actualizar este archivo (dejarlo corto: quitar lo que ya no sirva).

## Repositorios
- Servidor MOBA: `openmu-aram`, rama `moba/f10-balance`.
- MU normal: `openmu-aram-medir` (árbol de trabajo), rama `mu-normal`. Recibe los cambios del MOBA con `git merge moba/f10-balance`.
- Cliente: `C:\Users\aruiz\Proyectos\mu-main`, rama `moba-camera`. Compilar solo Release con `tools\build_cliente.bat`.

## Reglas
- Español y palabras simples.
- No reiniciar el servidor ni publicar el cliente sin preguntar. Publicar siempre con `-PortalUrl https://mumobax.com`.
- Commit y push al terminar.

## Estado (2026-12-19)
- En marcha: cliente publicado 2612191452 y servidor con la primera pasada de arreglos.
- Subido pero sin poner en marcha: segunda pasada de bugs y MU Helper (servidor `c3cc0a96a`, cliente `109dee4f`).
- MU normal: arreglos unidos y tres fallos de jefes y baúl arreglados. Pruebas correctas: 1329 (MOBA) y 1458 (MU normal). Nada probado en juego.

## Pendiente, en orden
1. Programar Balrog (MU normal): copia de Lost Tower, cerca de (30,212), fuego en el suelo que quita espacio. Premio: 2 entradas de evento y daño +10 % por 1 h (falta programar; revisar si existen las entradas sin nivel). La sala hoy sirve solo para la Reina de Hielo (`MuNormalBossRoom`, `MuNormalBossPlugIn`, `MuNormalBosses.Replaced`). Diseño: `docs/mu-normal-mapa-de-temas.md` §29, §30, §78; plan §6.18.
2. A los diez jefes se entra por el **banner**, no con comando (§30). Falta en servidor y cliente; `/jefe` es provisional.
3. Con permiso: reiniciar el servidor, publicar el cliente y probar en juego (incluida la Reina de Hielo).
4. Recordar probar en el notebook, con datos móviles, que el inventario ya no se traba.
5. Revisión de bugs sin cubrir: ver `docs/REVISION_BUGS_2026-12-19.md`.

Ya decidido: el MU Helper no ataca campeones enemigos.

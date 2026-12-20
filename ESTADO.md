# Estado del MOBA y del MU normal (para retomar)

**Conversación nueva: lee solo este archivo.** `GAMEDESIGN.md` pesa 1 MB: no leerlo entero, buscar (Grep) la parte que haga falta. Al terminar una tarea, actualizar este archivo (dejarlo corto: quitar lo que ya no sirva).

## Repositorios
- Servidor MOBA: `openmu-aram`, rama `moba/f10-balance`.
- MU normal: `openmu-aram-medir` (árbol de trabajo), rama `mu-normal`. Recibe los cambios del MOBA con `git merge moba/f10-balance`.
- Cliente: `C:\Users\aruiz\Proyectos\mu-main`, rama `moba-camera`. Compilar solo Release con `tools\build_cliente.bat`.

## Reglas
- Español y palabras simples.
- Gastar poco contexto: buscar y leer solo las líneas necesarias (nada de archivos ni secciones enteras); una tarea por conversación; avisar al 50 %.
- No reiniciar el servidor ni publicar el cliente sin preguntar. Publicar siempre con `-PortalUrl https://mumobax.com`.
- Commit y push al terminar.

## Estado (2026-12-20)
- En marcha: cliente publicado 2612191452 y servidor con la primera pasada de arreglos.
- Subido pero sin poner en marcha: segunda pasada de bugs, MU Helper, **Balrog** y el **banner de jefes** (ya no existe `/jefe`; servidor `mu-normal` `845c24e26`, cliente `6ecb6bc3`, compilado en Release). Servidor y cliente van juntos: con el cliente viejo no se puede entrar.
- También subida y sin poner en marcha: la **Hydra** (ráfagas en línea, buff de defensa con icono; servidor `d0c0c2b4a`, cliente `f318ca49`, compilado en Release).
- También subido y sin poner en marcha: **Zaikan** y el talismán de la suerte (servidor `76d8b6413`, cliente `52bf9a2e`, compilado en Release). Pide aplicar en `/config-updates` «MU normal: talisman».
- También subido y sin poner en marcha: **Hell Maine**, la fruta del jefe y el Hell Maine propio de la misión de 3.ª clase (servidor `8599f3474`, cliente `9ac730e4`, compilado en Release). Detalle: plan §6.18.
- También subido y sin poner en marcha: **Fénix Oscuro** y su Fénix personal de la misión (servidor `mu-normal`, sin cambios de cliente). Detalle: plan §6.18.
- También subido y sin poner en marcha: **Selupan** (su evento completo más charcos y huevos) y el amuleto protector (cliente compilado en Release). Usa la misma actualización «MU normal: talisman». Detalle: plan §6.18.
- También subido y sin poner en marcha: **Dragón Rojo, solo el servidor** (`mu-normal` `a8e1d8b16`): sala en Lorencia, PvP libre, ciclo de vuelo, título «Cazadragones» con +10 % de zen. Detalle: plan §6.18. Cliente de vuelo hecho; falta mandar el título (ver pendiente 2).
- Pruebas correctas: 1329 (MOBA) y 1483 (MU normal). Nada probado en juego.

## Pendiente, en orden
1. Con permiso: reiniciar el servidor, publicar el cliente y probar en juego: el banner (Anotarme / Anotado / Entrar, y que no tape ventanas), Reina de Hielo (`/jefeahora`), Balrog (`/jefeahora 2`; mirar que el fuego se vea bien) Hydra (`/jefeahora 3`; sitio (20,228), líneas e icono del buff), Zaikan (`/jefeahora 4`; ayudantes, mitad de daño, talismán en `/baul` y +15 en la Chaos Machine) y Hell Maine (`/jefeahora 5`; la línea de la embestida, el salto, la fruta con clic derecho; y con un personaje en la misión de 3.ª clase, su Hell Maine en Aida: que solo él le pegue y recoja el cuerno) y Fénix Oscuro (`/jefeahora 6`; con y sin alas; que las zonas se vean en Icarus; que renazca; la Pluma de Loch en `/baul`; y el Fénix personal de la pluma), Dragón Rojo (`/jefeahora 8`; PvP, vuelo, líneas de fuego, dragones chicos, título), Selupan (`/jefeahora 7`; huevos, arañas, aparición, habilidades con su dibujo, charcos verdes, huevos a tiempo y el amuleto en la Chaos Machine).
2. **Dragón Rojo: falta mandar el título desde el servidor** (`mu-normal`). El cliente ya está (`mu-main` `4e8bcce9`, compilado en Release, sin probar): recibe `D5 3A` (despega, vuela con fuego en la boca y aterriza; sube 380 unidades y baja solo si pasan 3 s sin paquete) y `D5 3B`. Para el título el servidor debe mandar `C1 len D5 3B <cantidad> {id alto, id bajo}...` con los ids de los jugadores con título (`GetDragonSlayerSeconds` > 0), cada ~5 s a todos los del mapa, el propio incluido; el cliente lo borra a los 15 s sin noticias. Con eso se ve el aura roja y «Cazadragones» sobre el nombre. Luego probar con `/jefeahora 8`. Decidir aparte: reparto PvP 60/20/10/10 (hoy sorteo por daño).
3. Marcas en el suelo de los anillos de la Reina de Hielo (se puede usar el dibujo del fuego, `World/MuNormal/GroundFire.cpp`) y ventana del Baúl.
4. Recordar probar en el notebook, con datos móviles, que el inventario ya no se traba.
5. Revisión de bugs sin cubrir: ver `docs/REVISION_BUGS_2026-12-19.md`.
6. **Revisión general de todo lo programado** (pedida el 2026-12-20; cuando el usuario diga). Incluye una prueba automática de punta a punta de la misión de 3.ª clase (tomarla, matar el Hell Maine y el Fénix personales, recoger cuerno y pluma, entregar y cambiar de clase): ni el simulador ni los bots prueban misiones. El simulador `tools/mu_sim` además usa 0,05 % para la Pluma de Loch (decidido 0,5 %) y un jefe cada 30 min (hoy uno por hora).

Ya decidido: el MU Helper no ataca campeones enemigos. Detalle de los jefes: plan §6.18 (rama `mu-normal`).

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

## Estado (2026-12-19)
- En marcha: cliente publicado 2612191452 y servidor con la primera pasada de arreglos.
- Subido pero sin poner en marcha: segunda pasada de bugs, MU Helper y **Balrog** (servidor `mu-normal` `a5b8ee09c`, cliente `5e77a15d`; el cliente ya está compilado en Release).
- Pruebas correctas: 1329 (MOBA) y 1463 (MU normal). Nada probado en juego.

## Pendiente, en orden
1. A los diez jefes se entra por el **banner**, no con comando (mapa-de-temas §30). Falta en servidor y cliente; `/jefe` es provisional. Por dónde empezar: `MuNormalBossPlugIn.cs` (`JoinAsync`, `AnnounceAsync`); en el cliente, mirar cómo recibe el banner del MOBA (`IMobaBannerPlugIn` en el servidor).
2. Con permiso: reiniciar el servidor, publicar el cliente y probar en juego: Reina de Hielo (`/jefeahora`) y Balrog (`/jefeahora 2`; mirar que el fuego se vea bien).
3. Siguiente jefe: Hydra (mapa-de-temas §31; icono de buff en el cliente). Decir antes cómo aparece.
4. Marcas en el suelo de los anillos de la Reina de Hielo (se puede usar el dibujo del fuego, `World/MuNormal/GroundFire.cpp`) y ventana del Baúl.
5. Recordar probar en el notebook, con datos móviles, que el inventario ya no se traba.
6. Revisión de bugs sin cubrir: ver `docs/REVISION_BUGS_2026-12-19.md`.

Ya decidido: el MU Helper no ataca campeones enemigos. Detalle de los jefes: plan §6.18 (rama `mu-normal`).

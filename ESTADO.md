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

## Estado (2026-12-22)
- En marcha (2026-12-22): **servidor MOBA** compilado ese día (con la segunda pasada de bugs y MU Helper) y cliente publicado 2612221859.
- **El MU normal nunca se puso en marcha** y el reinicio del MOBA no activa nada de él. Necesita base de datos aparte (las actualizaciones «MU normal: ...» cambian el juego entero; no aplicarlas en la base `openmu`) y servidor de la carpeta `openmu-aram-medir`. Plan §5.
- MU normal subido, sin poner en marcha: **Balrog** y el **banner de jefes** (ya no existe `/jefe`; servidor `mu-normal` `845c24e26`, cliente `6ecb6bc3`, compilado en Release). Servidor y cliente van juntos: con el cliente viejo no se puede entrar.
- También subida y sin poner en marcha: la **Hydra** (ráfagas en línea, buff de defensa con icono; servidor `d0c0c2b4a`, cliente `f318ca49`, compilado en Release).
- También subido y sin poner en marcha: **Zaikan** y el talismán de la suerte (servidor `76d8b6413`, cliente `52bf9a2e`, compilado en Release). Pide aplicar en `/config-updates` «MU normal: talisman».
- También subido y sin poner en marcha: **Hell Maine**, la fruta del jefe y el Hell Maine propio de la misión de 3.ª clase (servidor `8599f3474`, cliente `9ac730e4`, compilado en Release). Detalle: plan §6.18.
- También subido y sin poner en marcha: **Fénix Oscuro** y su Fénix personal de la misión (servidor `mu-normal`, sin cambios de cliente). Detalle: plan §6.18.
- También subido y sin poner en marcha: **Selupan** (su evento completo más charcos y huevos) y el amuleto protector (cliente compilado en Release). Usa la misma actualización «MU normal: talisman». Detalle: plan §6.18.
- También subido y sin poner en marcha: **Dragón Rojo** (servidor `mu-normal` `f0e22ef5d`, cliente `4e8bcce9`): sala en Lorencia, PvP libre, ciclo de vuelo, título «Cazadragones» con +10 % de zen. Detalle: plan §6.18. Servidor y cliente hechos (ver pendiente 2).
- También subido y sin poner en marcha (2026-12-21): **marcas en el suelo del anillo de hielo** de la Reina de Hielo (solo servidor `mu-normal`, sin cambios de cliente; usa el dibujo de la Hydra: aviso amarillo 3 s y golpe azul 1 s). El anillo ahora golpea donde se marcó, aunque ella se mueva.
- También subida y sin poner en marcha: la **ventana del Baúl** (servidor `mu-normal` `ec1a0aed6`, cliente `33f7861a`, compilado en Release). `/baul` ya no saca todo: abre la lista con «Sacar» y «Sacar todo».
- También subido y sin poner en marcha: **Erohim** (servidor `mu-normal` `1faca64db`, cliente `60deb8a5`, compilado en Release): sala en Land of Trials (220,211), PvP, 4 protectores (Fire Golem, 3 monstruos de vida) y bendición +15 % EXP/drop 2 h al gremio con más daño.
- También subido y sin poner en marcha: **Kundun** (jefe 10, servidor `mu-normal` `9c4142725`, cliente `a03f47d4`: nombre «Kundun» con el paquete D5 46): sala en Kalima 7 (26,76), PvP, 4 fases, renace una vez, y bendición a todo el servidor +20 % EXP/drop. Detalle: plan §6.18.
- Pruebas correctas: 1329 (MOBA) y 1502 (MU normal). Nada probado en juego.

## Pendiente, en orden
1. Montar el servidor del MU normal (preguntar cómo) y probar en juego: el banner (Anotarme / Anotado / Entrar, y que no tape ventanas), Reina de Hielo (`/jefeahora`; que se vea el anillo azul cerca o lejos y que dañe justo donde está marcado), Balrog (`/jefeahora 2`; mirar que el fuego se vea bien) Hydra (`/jefeahora 3`; sitio (20,228), líneas e icono del buff), Zaikan (`/jefeahora 4`; ayudantes, mitad de daño, talismán en `/baul` y +15 en la Chaos Machine) y Hell Maine (`/jefeahora 5`; la línea de la embestida, el salto, la fruta con clic derecho; y con un personaje en la misión de 3.ª clase, su Hell Maine en Aida: que solo él le pegue y recoja el cuerno) y Fénix Oscuro (`/jefeahora 6`; con y sin alas; que las zonas se vean en Icarus; que renazca; la Pluma de Loch en `/baul`; y el Fénix personal de la pluma), Dragón Rojo (`/jefeahora 8`; PvP, vuelo, líneas de fuego, dragones chicos, título), Selupan (`/jefeahora 7`; huevos, arañas, aparición, habilidades con su dibujo, charcos verdes, huevos a tiempo y el amuleto en la Chaos Machine).
2. **Dragón Rojo: probar en juego** (`/jefeahora 8`). Ya está todo programado: servidor `mu-normal` `f0e22ef5d` y cliente `mu-main` `4e8bcce9`, compilados en Release. Aprobado el 2026-12-20 y hecho: PK real en la sala; el título «Cazadragones» va a quien más daño le hace al dragón y el servidor manda la lista cada 10 s (`D5 3B`); reparto 60/20/10/10; ranking de muertes por jefe con `/rankpk`. Mirar: despegue, vuelo y aterrizaje; aura roja y título sobre el nombre; que matar en la sala te ponga PK; `/rankpk`. Falta: borrar el ranking por temporada y decidir si el ranking tendrá premio (hoy ninguno).
3. Baúl: probar la ventana con `/baul` (sacar uno, sacar todo, inventario lleno, páginas con más de 10, cerrar con X). Sin iconos de los objetos, solo nombres.
4. Recordar probar en el notebook, con datos móviles, que el inventario ya no se traba.
5. Revisión de bugs sin cubrir: ver `docs/REVISION_BUGS_2026-12-19.md`.
6. **Revisión general de todo lo programado** (pedida el 2026-12-20; cuando el usuario diga). Incluye una prueba automática de punta a punta de la misión de 3.ª clase (tomarla, matar el Hell Maine y el Fénix personales, recoger cuerno y pluma, entregar y cambiar de clase): ni el simulador ni los bots prueban misiones. El simulador `tools/mu_sim` además usa 0,05 % para la Pluma de Loch (decidido 0,5 %) y un jefe cada 30 min (hoy uno por hora).

**Jefes:** los diez programados.

**Probar Kundun** (`/jefeahora 10`): que aparezca bien en Kalima 7, las 4 fases con sus marcas, los protectores, que renazca, el aviso global de la bendición (y el texto en `/baul`) y `/rankpk`. Mirar que diga «Kundun». La bendición no tiene icono.

**Probar Erohim** (`/jefeahora 9`): sitio y protectores en las esquinas, que no caminen, daño al jefe con y sin ellos, que revivan a los 40 s, icono de la bendición y `/rankpk`.

Ya decidido: el MU Helper no ataca campeones enemigos. Detalle de los jefes: plan §6.18 (rama `mu-normal`).

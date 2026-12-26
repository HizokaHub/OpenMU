# Estado del MOBA y del MU normal (para retomar)

> **25/12 — Balance por duelos en vivo (MU normal):** tabla de daño nueva (cada clase gana 40-60 %, duelos de 18-19 s), sin requisito de energía y golpe repartido en habilidades de área; ver `docs/mu-normal-duelos-en-vivo.md`. **En marcha desde el 25/12**: se encendió `UseStatCurve` en la base (todas las fórmulas nuevas del MU normal, también monstruos) y se quitó el `DuelTable` guardado para que mande el del código; servidor reiniciado; copia previa `openmu_20261225_1442.dump`. Para volver atrás: apagar «Use the new combat formulas» y reiniciar. Visto en juego: pergamino sin requisito de energía y duelo en el Coliseo funciona. **Sin probar:** monstruos y jefes con las fórmulas nuevas, aprender una habilidad con poca energía, y la duración del duelo con dos personas (el `/compa pega` mata en 8 golpes fijos: no sirve para medirla). Cliente publicado: 2612251323.

> **25/12 noche — Balance 1v1 hecho y en marcha (servidor compilado y reiniciado; probado con `mu_medicion`, no en el cliente):** tabla de duelos nueva en el código (`MuNormalDuelTable.Default`; la base ya no guarda `DuelTable`) y golpe de mapas fuertes 9.000 (la base ya no guarda `StrongMonsterDamage`). Con el equipo de `tools/mu_sim/equipo.py` cada clase gana 40-62 % en 18 niveles, duelos 17-19 s. **Full con set +15 queda desparejo** (Dk 28, Dl 72, Rf 64): la tabla solo mira reset y nivel; propuesto que también mire el equipo (sin aprobar). Medir: `mu_medicion vivo|vivo-ajustar|caza` (`EQUIPO15=1` para +15). Después: duelos por equipos 2v2 a 5v5 con todas las combinaciones y buffs compartidos; luego prueba de 300 conectados y demás simulaciones.

> **25/12 noche (2) — Hecho:** corrección de duelos para equipo +15 (`MuNormalDuelTable.TopGear`; 43-58 % por clase entre 60 y 132 resets) (activo desde el 26/12); duelos por equipos medidos (`docs/mu-normal-duelos-en-vivo.md`). Buffs a compañeros ya al 50 % (aprobado; sin reiniciar). Con eso Dw 85 % (full) y Dk 97 % (8 resets) siguen arriba y Mg/Dl abajo. **Propuesto, sin aprobar:** buff de aliado parejo ≈10 % por clase (dar uno a Mg y Sum), ajuste del Dk en equipo, Electric Spike sin costo de vida en MU normal, áreas sin fuego amigo. **Faltan** (pedidas por el usuario, «si falta algo más también»): prueba de 300 conectados, jefes y eventos con bots, armas/anillos en `mu_sim`, caza en grupo, abuso con varias cuentas y guerra de guilds; y ver en el juego lo nuevo (el piloto usa ratón y teclado: avisar antes).
>
> **26/12 — Equipos (subido; servidor compilado y reiniciado el 26/12 16:20, sin probar en el cliente):** ayuda al equipo por clase 8-12 % (aura nueva del Mg), Electric Spike sin costo de vida, áreas sin fuego amigo; 178 pruebas de MU normal pasan. El Dl usa Fire Burst (no Electric Spike): 5v5 Dk 78-84 % y Elfa 68-74 % arriba, el resto 37-43 %. Cruces del Dl reajustados en 1v1 (normal y +15): gana 45-58 %. Equipos 5v5: Dk 76-82 % arriba; Dl 47-50 %, Elfa 62-72 %. El usuario no quiso tocar el Dk en equipo. Tabla en `docs/mu-normal-duelos-en-vivo.md`.
>
> **26/12 — Control de bots por órdenes** (`tools/bot-pruebas/bots.py`, ver su README). Servidor reiniciado y comprobado: fuego amigo de áreas resuelto también al apuntar al compañero, Electric Spike sin costo de vida, Swell Life +9 %, aura del Mg +11 %. Corregido además para todo ataque (un objetivo, básicos, mascota, summons y maldiciones) en `IsMuNormalAttackAllowed`: servidor reiniciado y comprobado con bots (Fire Burst, Electric Spike, Chaotic y maldiciones no afectan a la party; a un enemigo sí).
>
> **26/12 — Buffs de Rf y Summoner:** Increase Health +11 %, Reflejo +11,6 % devuelto, Increase Block +10 % sobre la esquiva del compañero (3,70 → 4,07 %; 3,70 → 4,11 % el propio), Berserker solo para sí mismo.
>
> **26/12 — Rage Fighter sin espera** en Dragon Slasher y Phoenix Shot (solo MU normal). **Publicado** (cliente 2612261835); falta que alguien lo pruebe con un Rage Fighter.
>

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
- **Un solo servidor de juego** (decidido el 2026-12-22): se quitaron de la base los servidores 1 y 2; queda el 0 (puertos 55901 y 55902). En marcha desde el reinicio del 2026-12-22. Para volver a tenerlos: `backups/servidores_de_juego_20261222_2012.sql` (copia completa: `openmu_20261222_2012.dump`).
- En marcha (2026-12-22 noche): **un solo servidor con el MOBA y el MU normal** (carpeta `openmu-aram`, `mu-normal` unido en `032418e53`), misma base `openmu`, con 8 actualizaciones «MU normal: ...» aplicadas (todas menos «pets», que no hace falta). Cliente publicado 2612221859. 1502 pruebas correctas. **Nada del MU normal probado en juego.**
- Copia de la base antes de activar el MU normal: `backups/openmu_20261222_1937.dump` (y en `E:\Respaldos MU MOBA`). Restaurar: ver `tools/backup-db.ps1`; después habría que compilar sin `mu-normal`. Ojo: la rotación la borra a los 14 días.
- Trabajo del MU normal: se sigue haciendo en `mu-normal` y se une a `moba/f10-balance` para ponerlo en marcha.
- MU normal subido, en marcha desde el 2026-12-22, sin probar: **Balrog** y el **banner de jefes** (ya no existe `/jefe`; servidor `mu-normal` `845c24e26`, cliente `6ecb6bc3`, compilado en Release). Servidor y cliente van juntos: con el cliente viejo no se puede entrar.
- También subida y en marcha desde el 2026-12-22, sin probar: la **Hydra** (ráfagas en línea, buff de defensa con icono; servidor `d0c0c2b4a`, cliente `f318ca49`, compilado en Release).
- También subido y en marcha desde el 2026-12-22, sin probar: **Zaikan** y el talismán de la suerte (servidor `76d8b6413`, cliente `52bf9a2e`, compilado en Release).
- También subido y en marcha desde el 2026-12-22, sin probar: **Hell Maine**, la fruta del jefe y el Hell Maine propio de la misión de 3.ª clase (servidor `8599f3474`, cliente `9ac730e4`, compilado en Release). Detalle: plan §6.18.
- También subido y en marcha desde el 2026-12-22, sin probar: **Fénix Oscuro** y su Fénix personal de la misión (servidor `mu-normal`, sin cambios de cliente). Detalle: plan §6.18.
- También subido y en marcha desde el 2026-12-22, sin probar: **Selupan** (su evento completo más charcos y huevos) y el amuleto protector (cliente compilado en Release). Detalle: plan §6.18.
- También subido y en marcha desde el 2026-12-22, sin probar: **Dragón Rojo** (servidor `mu-normal` `f0e22ef5d`, cliente `4e8bcce9`): sala en Lorencia, PvP libre, ciclo de vuelo, título «Cazadragones» con +10 % de zen. Detalle: plan §6.18. Servidor y cliente hechos (ver pendiente 2).
- También subido y en marcha desde el 2026-12-22, sin probar (2026-12-21): **marcas en el suelo del anillo de hielo** de la Reina de Hielo (solo servidor `mu-normal`, sin cambios de cliente; usa el dibujo de la Hydra: aviso amarillo 3 s y golpe azul 1 s). El anillo ahora golpea donde se marcó, aunque ella se mueva.
- También subida y en marcha desde el 2026-12-22, sin probar: la **ventana del Baúl** (servidor `mu-normal` `ec1a0aed6`, cliente `33f7861a`, compilado en Release). `/baul` ya no saca todo: abre la lista con «Sacar» y «Sacar todo».
- También subido y en marcha desde el 2026-12-22, sin probar: **Erohim** (servidor `mu-normal` `1faca64db`, cliente `60deb8a5`, compilado en Release): sala en Land of Trials (220,211), PvP, 4 protectores (Fire Golem, 3 monstruos de vida) y bendición +15 % EXP/drop 2 h al gremio con más daño.
- También subido y en marcha desde el 2026-12-22, sin probar: **Kundun** (jefe 10, servidor `mu-normal` `9c4142725`, cliente `a03f47d4`: nombre «Kundun» con el paquete D5 46): sala en Kalima 7 (26,76), PvP, 4 fases, renace una vez, y bendición a todo el servidor +20 % EXP/drop. Detalle: plan §6.18.
- Pruebas correctas: 1503 (todo junto). Nada probado en juego (el usuario avisará cuándo lo hace).

## Pendiente, en orden
0. **Revisar junto al usuario** con `/compa` (segundo jugador de pruebas, `MuNormal/TestCompanion.cs`; lista en `docs/PRUEBAS_PENDIENTES.md` «Con Compa»). Orden: lo de dos personas, luego jefes.
0. Servidor compilado y reiniciado el 2026-12-23 con los arreglos de PK, zen de intercambios, PK por invocación y aviso de Kundun (arrancar con `tools\iniciar-todo.ps1`). Falta probarlos en juego. Bots de prueba en `tests/MUnique.OpenMU.Tests/Simulation`; detalle al principio de `docs/PRUEBAS_PENDIENTES.md`.
**Lista completa de pruebas en juego:** `docs/PRUEBAS_PENDIENTES.md` (marcar ahí lo que se vaya viendo).
**Revisión con el bot (2026-12-22 noche):** hecha (jefes, MU normal y partida MOBA de una persona). Detalle y lo no probado al principio de `docs/PRUEBAS_PENDIENTES.md`. Servidor reiniciado con los cambios; los cambios de cliente están compilados en `mu-main` y **sin publicar**.
1. Probar en juego (los jefes salen solos, uno por hora): el banner (Anotarme / Anotado / Entrar, y que no tape ventanas), Reina de Hielo (`/jefeahora`; que se vea el anillo azul cerca o lejos y que dañe justo donde está marcado), Balrog (`/jefeahora 2`; mirar que el fuego se vea bien) Hydra (`/jefeahora 3`; sitio (20,228), líneas e icono del buff), Zaikan (`/jefeahora 4`; ayudantes, mitad de daño, talismán en `/baul` y +15 en la Chaos Machine) y Hell Maine (`/jefeahora 5`; la línea de la embestida, el salto, la fruta con clic derecho; y con un personaje en la misión de 3.ª clase, su Hell Maine en Aida: que solo él le pegue y recoja el cuerno) y Fénix Oscuro (`/jefeahora 6`; con y sin alas; que las zonas se vean en Icarus; que renazca; la Pluma de Loch en `/baul`; y el Fénix personal de la pluma), Dragón Rojo (`/jefeahora 8`; PvP, vuelo, líneas de fuego, dragones chicos, título), Selupan (`/jefeahora 7`; huevos, arañas, aparición, habilidades con su dibujo, charcos verdes, huevos a tiempo y el amuleto en la Chaos Machine).
2. **Dragón Rojo: probar en juego** (`/jefeahora 8`). Ya está todo programado: servidor `mu-normal` `f0e22ef5d` y cliente `mu-main` `4e8bcce9`, compilados en Release. Aprobado el 2026-12-20 y hecho: PK real en la sala; el título «Cazadragones» va a quien más daño le hace al dragón y el servidor manda la lista cada 10 s (`D5 3B`); reparto 60/20/10/10; ranking de muertes por jefe con `/rankpk`. Mirar: despegue, vuelo y aterrizaje; aura roja y título sobre el nombre; que matar en la sala te ponga PK; `/rankpk`. Falta: borrar el ranking por temporada y decidir si el ranking tendrá premio (hoy ninguno).
3. Baúl: probar la ventana con `/baul` (sacar uno, sacar todo, inventario lleno, páginas con más de 10, cerrar con X). Sin iconos de los objetos, solo nombres.
4. Recordar probar en el notebook, con datos móviles, que el inventario ya no se traba.
5. **MOBA, PK por racha y arreglos (en marcha desde el 2026-12-22, probar en una partida):** (a) 3 muertes de campeones sin morir = nombre amarillo, 5 = naranja, 7 = rojo; (b) al morir vuelve a normal; (c) matar a quien lleva 3 o más da oro extra; (d) morir contra un súbdito o una torre no quita oro; (e) `/makechar` y `/learnskills` no funcionan sin ser GM.
6. Revisión de bugs sin cubrir: ver `docs/REVISION_BUGS_2026-12-19.md`.
7. **Revisión general de todo lo programado** (pedida el 2026-12-20). **MU normal ya revisado** (2026-12-22: salas, baúl, premios, caza, chat, combate y cliente; 9 fallos arreglados, 1506 pruebas; detalle en `docs/REVISION_BUGS_2026-12-19.md`). **Compilado y en marcha desde el 2026-12-22 20:47** (con un solo servidor de juego; copia previa `backups/openmu_20261222_2047.dump`). Sin cambios de cliente. MOBA revisado solo en parte (2 fallos arreglados; qué falta está en ese mismo documento). Falta también volver a generar los resultados del simulador. `/makechar` y `/learnskills` quedaron solo para GM (decidido el 2026-12-22). **PK del MOBA por racha** (aprobado y programado el 2026-12-22, `MobaPk`, sin probar en juego): 3 muertes seguidas = amarillo, 5 = naranja, 7 = rojo; se borra al morir; sin castigos. De paso se arregló que el oro por cortar una racha nunca se pagaba. Probar: colores, que se borren y el oro extra.

**Jefes:** los diez programados.

**Probar Kundun** (`/jefeahora 10`): que aparezca bien en Kalima 7, las 4 fases con sus marcas, los protectores, que renazca, el aviso global de la bendición (y el texto en `/baul`) y `/rankpk`. Mirar que diga «Kundun». La bendición no tiene icono.

**Probar Erohim** (`/jefeahora 9`): sitio y protectores en las esquinas, que no caminen, daño al jefe con y sin ellos, que revivan a los 40 s, icono de la bendición y `/rankpk`.

Ya decidido: el MU Helper no ataca campeones enemigos. Detalle de los jefes: plan §6.18 (rama `mu-normal`).

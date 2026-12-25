# MU normal: plan de programación por bloques

> Hecho el 2026-12-16. El usuario lo aprobó por adelantado («el plan que decidas lo apruebo desde ya»); lo que quiera cambiar, se cambia.
> El diseño manda: [mu-normal-mapa-de-temas.md](mu-normal-mapa-de-temas.md). Las medidas reales van en [mu-normal-revision-en-vivo.md](mu-normal-revision-en-vivo.md).

## 0. Cómo leer esto

- **Tamaño:** chico (un archivo o un ajuste de datos), mediano (una regla nueva con pruebas), grande (un sistema nuevo), muy grande (varios sistemas y ventanas nuevas en el cliente).
- **Probado:** «prueba automática» es código que corre solo; «en juego» es que alguien lo vio funcionando con el cliente. Casi nada de lo que ya trae el juego está probado en juego.
- El estado de cada bloque está en la §5.

## 1. Convivir con el MOBA (decidido)

El diseño pide una sola cuenta y entrar al MOBA desde el MU normal (nivel 400 o 1 reset), así que al final es **un solo servidor**.

| Opción | Cómo sería | |
|---|---|---|
| **A (elegida)** | Rama `mu-normal` sacada de `moba/f10-balance`, en su propia carpeta. El código del MU normal va en carpetas y complementos propios. Se trae lo nuevo del MOBA cada semana y se unen antes de abrir. | No estorba las calibraciones del MOBA |
| B | La misma rama, con un interruptor por regla | Un cambio a medias rompe lo del otro |
| C | Dos servidores y dos repositorios | Choca con la cuenta única y la entrada al MOBA |

Reglas: lo del MOBA ya se distingue por `IsMobaClone`; si se toca un archivo compartido, las pruebas del MOBA deben seguir pasando. Las pruebas se hacen en memoria o en una base aparte; **no se toca la base ni el servidor que se usan hoy**.

## 2. Qué ya existe (leído en el código)

| Cosa | Estado |
|---|---|
| Bots sin cliente que cazan, suben, resetean, forman grupo y compran (`GameLogic/Bots`) | Existe; no usado todavía para medir el MU normal |
| Reset (`GameLogic/Resets`) con tope, nivel de vuelta y costo | Existe; apagado. Falta costo por tramos |
| Blood Castle, Devil Square, Chaos Castle, invasiones dorada, roja y White Wizard, Happy Hour | Existen; sin probar en juego. Devil Square premia al revés |
| Castle Siege | Existe; sin probar. Faltan premios, marcas e impuestos |
| Illusion Temple, Doppelganger, Imperial Guardian, Crywolf, Kanturu | Mapas y ventanas del cliente; **sin lógica en el servidor** |
| Jefes por sala, Baúl de premios, mercado global, tienda X con WCoins, VIP | **No existen** |
| Sockets (máximo 3 en piezas), ancient, Chaos Machine, árbol master, mercaderes ambulantes | Existen; sin probar en juego. Kantata tiene un bono 100 veces mayor de lo debido |
| Pasar a 32 bits y velocidad de ataque nueva | Hechos y probados en juego |
| Portal web: registro, estado, ranking y perfil | Existe (del MOBA). Sin recuperar clave ni captcha |
| Respaldo diario, arranque automático, publicar cliente, instalador | Existen; sin vigilante de caídas |

## 3. Orden y dependencias

Primero lo que permite medir; después las reglas que fijan el ritmo (resets, EXP, zen, caídas); después combate y monstruos; eventos y jefes encima; web, cobro y operación al final.

```
B0 medir ─► B1 progresión ─► B3 monstruos y mapas ─► B7 eventos ─► B8 jefes
   │             │                  ▲
   │             └─► B4 objetos ─► B5 economía ─► B9 web y cobro
   └──► B2 combate y clases ────────┘
B6 social y reglas (independiente)       B10 operación (antes de abrir)
```

## 4. Bloques

### B0. Medir y base de trabajo — mediano
- **Servidor:** medidor `tools/mu_medicion` (usa el código real con datos en memoria): monstruos por hora, caza en grupo. Cálculo de reset y de duelos.
- **Depende de:** nada. **Se prueba:** corriéndolo.
- **Hecho:** ver §6.

### B1. Progresión: resets, EXP, zen y master — mediano
- **Servidor y datos:** reset en nivel 400 a nivel 10, conserva stats, costo 1 / 2 / 3 millones (1-50, 51-130, 131+), tope 1.000, sin desconectar y a la ciudad; EXP ×500; tope de bonos ×1.500; sábado y domingo ×1,5; Happy Hour 13:00 y 21:00; master cerrado hasta el reset 130, EXP master ×100 y sin reducir la EXP normal; zen que cae separado de la EXP (≈5 millones por reset); clases todas libres; grand reset programado y apagado; hitos cada 50 resets (necesita Baúl, B8); reserva de EXP de premios (3 resets).
- **Cliente:** nada obligatorio. **Web:** nada.
- **Depende de:** B0 (cuántas muertes tiene un reset). **Se prueba:** pruebas automáticas de cada regla; bots que resetean solos; en juego, un reset sin desconectar.

### B2. Combate y clases — muy grande
- **Servidor:** fórmulas de stats (§21-§22 del diseño, curva `f`), defensa en %, esquiva y acierto; tope 65.500 por stat; los 7 kits (combo del BM, cadena del GM, marcas de la elfa, filo arcano y arma encantada, dos estilos del DL y del RF, maldición de la summoner) y sus buffs; pociones (1 por segundo, 10 % / 5 %); muerte 3 % de zen; desgaste según % de vida; duelo con apuesta en zen; reglas de daño entre jugadores.
- **Cliente:** iconos de buffs y marcas, efectos, auto-pota, ventana de reto con monto, apilar y separar.
- **Depende de:** B0. **Se prueba:** pruebas de fórmulas; bots clase contra clase (meta: nadie gana más de 6 de 10 y duelo ≥17 s).

### B3. Monstruos y mapas — grande
- **Datos:** tabla de vida, daño y defensa (§39, daño ×2,5); zonas bajas y 60 zonas altas; reaparición 3 s; 10 jaulas y super spot en la Arena; Karutan, Swamp, Raklion y Vulcanus fuertes; Kalima por etapas; Swamp 340 y Vulcanus 400.
- **Servidor:** abrir jaulas por jugador y bloquear a quien ya pasó el rango.
- **Cliente:** quitar la regla de Gens de Vulcanus; lista de viaje.
- **Depende de:** B2 (la fuerza de los monstruos depende de las fórmulas). Las zonas y la reaparición se pueden poner antes.
- **Se prueba:** medidor en cada zona; recorrido en juego.

### B4. Objetos, caídas y joyas — grande
- **Servidor y datos:** normal 3 % por muerte y +0 a +4; excelente 0,04 %, 10 % con 2 opciones, suerte 50 %, sin exigir 25 niveles; sets por mapa; ancient solo en Land of Trials 0,001 %; joyas (Bless y Soul 0,03 %, Life 0,02 %, Chaos 0,015 %, Creation y Gemstone 0,035 %, Guardian 0,01 %); Pluma de Loch 0,5 %; joya de opción excelente (objeto nuevo); sockets hasta 5, reparto por mapa, esferas en Vulcanus, garantía de 9 h; excelente y ancient vuelven a +6 al fallar; +2 puntos por fallo seguido; corregir Kantata; bonos ancient en %; Guardian en %.
- **Cliente:** lista de objetos con socket; la joya nueva.
- **Depende de:** B0 (muertes por hora) y B1. **Se prueba:** pruebas del generador de caídas con miles de muertes; medidor.

### B5. Economía — grande
- **Servidor y datos:** tiendas del primer escalón con suerte y +4; habilidades en tiendas; poción grande 5.000 y pilas de 255; entradas a 200.000; comerciantes pagan la décima parte; kit de bienvenida; mercado global 5 %; registro de movimientos valiosos y guardado inmediato de ambos.
- **Cliente:** precios que muestra, apilar y separar, ventana del mercado.
- **Depende de:** B1, B4. **Se prueba:** pruebas de compra y venta; intercambio con dos bots.

### B6. Social y reglas — grande
- **Servidor:** PK libre (zen 3 / 6 / 10 %, límite del 70 %); grupo (mitad de EXP a quien va 3 o más rangos abajo, reparto ajustable); gremio 25, alianza 3, cargos y aviso; `/post` sin espera pero respetando el silencio y el freno de repetidos, `/reportar`, `/bloquear`, `/horas`; tope de 10 horas compartido por IP; apagar `/offlevel`; detector de velocidad sin expulsión para siempre; moderación etapa 1.
- **Cliente:** ventana de cargos de gremio, icono de PK.
- **Depende de:** B1. **Se prueba:** pruebas automáticas; dos cuentas en juego.

### B7. Eventos — muy grande
1. Salas por 8 rangos con copias, entradas únicas, premios de Blood Castle, Devil Square (corregir el orden) y Chaos Castle, invasión dorada por rango, apagar la roja, White Wizard 2 al día, calendario en hora de Chile.
2. Misiones semanales y premio extra (necesita Baúl).
3. Castle Siege con premios, marcas e impuestos.
4. Illusion Temple, Doppelganger, Imperial Guardian, Crywolf y Kanturu, en ese orden.
- **Depende de:** B1, B4. **Se prueba:** pruebas de cada sala; bots dentro; cada evento una vez con gente.

### B8. Jefes — muy grande
Salas por rango con inscripción y banner; Baúl de premios (ventana nueva); Reina de Hielo primero (prueba el sistema), después Fénix Oscuro y Dragón Rojo, y el resto. Buffs de jefe que duran tras desconectarse.
- **Depende de:** B3, B4, B7.1.

### B9. Cuentas, web y cobro — grande
Portal (correo obligatorio, recuperar clave, captcha, HTTPS, textos legales, rankings y perfil); tienda X en el servidor, saldo de WCoins, objetos amarrados a la cuenta, pedidos con código y panel; VIP con vencimiento y mes de regalo.
- **Depende de:** B4, B5.

### B10. Operación antes de abrir — mediano
Vigilante que reinicia y avisa; avisos en Discord; respaldo cada 15 minutos y copia cifrada cada hora; rutina de publicación; instalador y lanzador; registro para la revisión en vivo y `/sugerencia`; mensajes en español; guía en F1.

### Fuera de la apertura
Grand reset encendido · temporadas y clases nuevas · logros y títulos · tienda de apariencia y las 20 ideas de venta · premio diario e invitaciones · moderación etapas 2 y 3 · poderes especiales de Illusion Temple · pagos internacionales.

## 5. Estado

Código en la rama `mu-normal` (carpeta `openmu-aram-medir`, subida a GitHub). **Nada probado en juego** y nada aplicado a la base que se usa hoy.

| Bloque | Programado (con pruebas automáticas) | Falta |
|---|---|---|
| B0 | Medidor de caza, cálculo de reset y de duelos, mediciones de la §6 | Peleas de clases con bots (necesita B2) |
| B1 | Reset (400 → 10, costo por tramos, tope 1.000, sin desconectar, a la ciudad), EXP ×1000 con la tabla al doble, tope ×3.000, fin de semana, Happy Hour, master desde el reset 130 con ×100, zen aparte, clases libres, grupo | Grand reset (apagado), hitos (necesita Baúl), reserva de EXP de premios, VIP |
| B2 | Fórmulas de daño, defensa, esquiva, acierto y vida con la curva, buffs, combo del BM y pociones (todo apagado: opción «Use the new combat formulas») | Duelo con apuesta, daño entre jugadores, invocaciones, iconos y ventana del personaje en el cliente |
| B3 | 60 zonas altas, 9 zonas bajas, reaparición de 3 s en zonas, Dungeon 3 con el doble, Swamp 340 y Vulcanus 400 | Jaulas, mapas fuertes, Kalima, jefes (la tabla de vida y daño ya está, con las fórmulas de B2) |
| B4 | Caída normal 3 % y +0 a +4, excelente 0,04 %, suerte 50 %, joyas, Pluma de Loch 0,5 %, excelente y ancient vuelven a +6, Kantata corregido, ancient en Land of Trials de la clase de quien mata | Sets por mapa, joya de opción excelente, sockets, +2 por fallo, bonos en % |
| B5 | Comerciantes pagan la décima parte, poción grande a 5.000, tiendas del primer escalón y habilidades en tiendas (plug-in «MU normal: shops», §6.14), kit de bienvenida (§6.15) | Entradas a 200.000 (van con las salas de B7), mercado global |
| B6 | Gremio 25, alianza 3, cargos de gremio (§6.16), tope de 10 h y `/horas` (§6.17), `/post` respeta el silencio, freno de chat, `/reportar`, `/sugerencia`, `/bloquear`, muerte = 3 % del zen, sin baneo automático, sin `/offlevel`, mitad de EXP al que va muy atrás, PK libre (zen 3/6/10 %, límite del 70 %, +2 % EXP al PK, sin guardias) | Excepción de familia automática, moderación; en el cliente, ventana de cargos (ya existe, falta probarla) |
| B7 | Calendario en hora de Chile (Blood, Chaos y Devil Square cada 2 h, White Wizard 2 al día, sin dragón rojo), Devil Square premia al mejor | Salas por rango, premios, invasión dorada por rango, jefes en el calendario, el resto de eventos |
| B8 | — | Todo |
| B9 | — | Todo |
| B10 | Registro local para la revisión en vivo (`logs/mu-normal/`, un archivo por día) | Vigilante, avisos, respaldos, rutina de publicación |

**Cómo aplicarlo** (cuando quieras probarlo, en una base aparte): panel de administración → Actualizaciones → «MU normal: base rules», «drops and jewels», «social rules», «hunting zones» y «event calendar and travel», y reiniciar el servidor. Son opcionales: el servidor del MOBA no cambia si no se aplican.

**Pendiente en el cliente** (sin esto se ve distinto de lo que hace el servidor): precio de venta que muestran los comerciantes (muestra 10 veces más), niveles de la lista de viaje (Swamp y Vulcanus), regla de Gens de Vulcanus, icono de PK.

**Barra de EXP del cliente (2026-12-16): arreglada y compilada** (`mu-main`, rama `moba-camera`): toma del servidor cuántas veces pide la tabla original al entrar, así el MOBA no cambia. Sin probar en juego.

## 6. Lo medido y lo decidido con eso (2026-12-16)

Medidor: código real del servidor, personajes fuertes quietos en su zona, sin caminar ni morir. Es el **máximo** posible.

### 6.1 Monstruos por hora

«Muerte en 1 / 3 / 8 s» = lo que tarda un monstruo si lo pegas tú solo (§23 del diseño: mapa alto sin reset ≈8 s, con 10 resets ≈2 s).

| Cómo caza | Zona de 5 | Zona de 8 | Zona de 12 |
|---|---|---|---|
| DK con golpe básico | 2.650 · 1.140 · 430 | 2.800 · 1.170 · 430 | 2.740 · 1.110 · 430 |
| DK con área | 3.660 · 2.580 · 1.440 | 6.010 · 4.320 · 2.310 | 8.820 · 6.480 · 3.450 |
| DW con área | 4.450 · 2.850 · 1.570 | 7.240 · 4.570 · 2.550 | 10.540 · 7.500 · 3.720 |
| Elfa con área | 4.450 · 3.030 · 1.590 | 7.110 · 4.680 · 2.520 | 10.410 · 6.970 · 3.780 |

- **Sin reset** (8 s, zona de 8): ≈2.300 por hora. El diseño supuso 2.000: calza.
- **Veteranos** (1 a 3 s): 4.300 a 10.500 por hora, es decir 2 a 5 veces lo supuesto. Las caídas y el reset van a esa velocidad.

### 6.2 Grupo

Un grupo de 5 en una zona de 12 mata 11.000 por hora (3 s) y 8.300 (8 s). Como cada miembro recibe la EXP completa más el 5 %, subía 2,1 y 2,9 veces más rápido que uno solo.
**Decidido y programado (P11):** factor de grupo completo ×0,7 → 1,4 veces (3 s) y 2,0 veces (8 s). Se cambia en el panel.

### 6.3 Reset y zen

- Un reset (nivel 10 → 400) son 3.822 millones de EXP: ≈1.480 monstruos con ×500 siguiendo la ruta de mapas (≈40 min a 2.300 por hora).
- **Decidido y programado:** zen que cae = nivel del monstruo × 60. Da ≈5,3 millones por reset siguiendo la ruta, como decía el diseño.

### 6.4 Velocidad de caza contra el simulador (lo que tienes que mirar)

El simulador suponía una caza más lenta que la medida. Corrido de nuevo (100 jugadores, 180 días, mismo calendario):

| Caso | Stats llenos (días) | Llegan a 1.000 resets | Quedan a los 180 días | Precio Bless final |
|---|---:|---:|---:|---:|
| Lo supuesto antes (×500) | 11 | 23 % | 39 % | 4,0 M |
| Caza medida moderada (×500) | 7 | 45 % | 17 % | 2,5 M |
| Caza medida rápida (×500) | 6 | 71 % | 6 % | 0,3 M |
| Moderada con ×250 | 12 | 32 % | 35 % | 0,6 M |
| Moderada con ×125 | 22 | 18 % | 50 % | 0,3 M |
| Rápida con ×125 | 15 | 33 % | 35 % | 0,3 M |

Son supuestos de comportamiento, no jugadores reales: sirve la dirección, no el número exacto.

**Decidido:** no toco el ×500 ni las caídas (los decidiste tú y la velocidad real depende de la vida de los monstruos, que se programa en B2 y B3). La reaparición queda en 3 s.
**Propuesta de bajar a ×250: RECHAZADA por el usuario (2026-12-16).**
**DECIDIDO y programado (2026-12-16): se anuncia ×1000 y la tabla de niveles pide el doble** (sube igual de rápido que con ×500). VIP ×1200 y Premium ×1400 (interpretado: la misma ventaja de antes, +200 y +400); VIP aún sin programar. Tope total ×3000. Monstruos por reset: 1.480 gratis, 1.230 VIP, 1.060 Premium.

### 6.5 Duelos (cuenta a mano; las fórmulas nuevas no están programadas)

Con lo decidido (poción 5 % por segundo, cura y buffs completos), en 11 de 49 cruces de clases **nadie muere nunca**.
**Propuesta para B2** (cambia algo decidido, falta tu OK): entre jugadores, poción 2,5 %/s, cura a un tercio, buffs de vida y reducción a la mitad y daño ×0,85. Queda sin duelos eternos, mediana 18 s, entre 11 y 43 s; después se ajusta un factor por cada cruce.

### 6.6 Cosas que interpreté

- El tope de EXP ×3.000 no incluye el extra del mapa (jaulas).
- Gemstone cae solo en Karutan, Swamp, Raklion y Vulcanus; Guardian cae desde el nivel 30.
- La reaparición de 3 s vale para grupos de 5 o más en un cuadro de 7 × 7; el resto sigue como antes.
- El mismo atacante no vuelve a cobrar zen de la misma víctima por 30 minutos (estaba recomendado, sin aprobar).
- El límite del 70 % no corre en duelos, Chaos Castle, guerra de gremios, gremios rivales ni Valley of Loren.
- Freno de chat: 5 mensajes en 10 s y el mismo texto 2 veces en 30 s.
- `/bloquear` corta los susurros y se olvida al reiniciar el servidor.

### 6.7 Fórmulas de combate y tabla de monstruos (2026-12-17)

Programado en `MuNormalCombat`, **apagado**: se enciende en el panel (regla del MU normal, «Use the new combat formulas») y reiniciando. No cambia el MOBA. Sin probar en juego. **Encendido en la base de este servidor el 2026-12-25**; monstruos sin probar en juego.

**Lo que decidí (se puede cambiar, casi todo en el panel):**
- Daño = 12.500 × curva(stat principal) × (1 + curva(segundo)) × (1 + calidad del arma). Calidad = (nivel de caída + 4 × nivel +N, + 10 si es excelente) / 200.
- Todas las habilidades pegan igual que el golpe básico (cambia el área y el alcance) hasta hacer los kits. El combo pega ×1,25.
- DM toma el mayor entre Fuerza y Energía; Elfa y DL usan el estilo del stat con más puntos.
- **Vida:** se suma una curva de Vitalidad que no agrega nada con la Vitalidad llena. Sin ella, con la vida de hoy un personaje sin resets moriría en segundos.
- **Tope de 60 %** de reducción sumando defensa, alas, mascota y opciones (§21 ya decía 60 %). Los buffs van aparte.
- Tabla de monstruos por nivel del monstruo (ancladas en §39). Solo monstruos normales: jefes (reaparición de 1 min o más, y desde 2026-12-19 también los de `MuNormalBosses`), eventos e invocaciones quedan como están.

**Medido con el cálculo real** (`tools/mu_medicion -- combate`, `resultados_combate.csv`):

| Etapa | Segundos por monstruo (con equipo · diseño) | Segundos para morir contra 8, sin poción (sin equipo · con el mejor · diseño) |
|---|---|---|
| Lorencia, nivel 10 | 2,7 · 3 | 19 · 51 · 12 |
| Lost Tower, nivel 100 | 2,9 · 3 | 16 · 39 · 12 |
| Aida, nivel 300 | 5,5 · 5 | 11 · 28 · 9 |
| Raklion, nivel 400 | 10,8 · 8 | 7 · 17 · 6 |
| Raklion, 1 reset | 6,8 · 6 | 10 · 24 · — |
| Raklion, 10 resets | 2,2 · 2 | 27 · 65 · — |

(Caballero; las otras clases quedan casi iguales.) El «mejor equipo» es el de las cuentas de prueba de nivel 400, muy por encima de lo que tendría alguien nuevo.

**Falta:** la ventana del personaje del cliente sigue mostrando los números antiguos; las invocaciones pegan con las fórmulas antiguas (pegarán muy poco); el daño entre jugadores no está ajustado (sigue pendiente tu OK de §6.5).

### 6.8 Dark Lord con mascotas y mapas fuertes (2026-12-17)

**Dark Lord (pedido del usuario): él 75 %, caballo 10 %, cuervo 15 %.** El cuervo pega esa parte por segundo del daño de su dueño, sea cual sea su velocidad, así que sirve en todos los niveles. El 10 % del caballo se suma a los golpes del DL mientras va montado. Medido: con los dos hace lo mismo que las otras clases; el cuervo aporta 14-18 %. Vale para los dos estilos (Guerrero y Criador; falta ver si el Criador lleva otro reparto).
- **Decidido y programado (2026-12-17):** el DL nuevo parte con un cuervo nivel 0 (opción en el panel) y el caballo ya no pide nivel (el cuervo tampoco pide Mando en el cliente). El caballo se sigue consiguiendo como hoy (espíritu de monstruos de nivel 102 o más y Chaos Machine, o a otro jugador): hasta tenerlo el DL hace 90 %. El cuervo solo pega si se le ordena atacar. Los DL creados antes no reciben el cuervo. Sin probar en juego.

**Mapas fuertes (§ decidido el 2026-12-16; la primera tabla no lo respetó):** Karutan, Swamp, Raklion y Vulcanus usan sus propios números: vida 280.000 (se subió de 200.000 para que dé ≈4 s), defensa 30 %, golpe 30.000 antes de defensa (12.000 a un personaje lleno). Las filas «Raklion» de §6.7 quedan reemplazadas por estas:

| Con 132 resets (todo lleno) | Segundos por monstruo (sin equipo · con el mejor) | Segundos para morir contra 4, sin poción (sin · con) |
|---|---|---|
| Raklion | 13-15 · 3,4-3,9 | 7-11 · 12-19 |
| Vulcanus | 13-15 · 3,4-3,9 | 3-5 · 6-9 |

Los monstruos de Raklion pegan más lento que los de Vulcanus, por eso se aguanta más. En Aida un personaje lleno mata de un golpe y no muere: ahí se resetea rápido; los fuertes son para el botín. Las pociones todavía no están programadas.

**25/12:** el golpe de los mapas fuertes bajó de 30.000 a **9.000** (pedido del usuario: que un personaje lleno cace solo). Medido con `mu_medicion caza`: con 132 resets no muere nadie contra 8 monstruos (contra 12, ≈1 de cada 5); con 70 resets muere el 7 %, con 50 el 64 %.

### 6.9 Buffs y combo (2026-12-17)

Programado en `MuNormalBuffs` y `MuNormalCombo`; solo corre con «Use the new combat formulas». No toca el MOBA. Sin probar en juego.

**Buffs** (lanzados de verdad en el medidor, `mu_medicion buffs`, con los stats llenos):

| Buff | Medido |
|---|---|
| Swell Life (BM) | vida ×2 |
| Barrera del alma | recibe la mitad |
| Expansion of Wizardry, Greater Damage | +20 % de daño |
| Greater Defense | recibe 15 % menos (va fuera del tope de 60 %; si no, con el equipo al máximo no hacía nada) |
| Increase Critical Damage | críticos y excelentes +20 % (+8 % de daño promedio) |
| Berserker | +30 % de daño, −10 % de vida |
| Reflexión | 20 % (más el 5 % que ya tenía el personaje) |
| Weakness / Innovation | el objetivo pega 20 % menos / pierde 20 % de defensa |
| Rage Fighter: vida, bloqueo, ignorar defensa | +20 % de vida (se suma al del BM), +20 % de esquiva, 10 % |

Heal: 8–15 % de la vida del objetivo, una vez cada 2 s. Sleep entre jugadores: máximo 3 s y 15 s sin repetir sobre el mismo. (Estos dos, sin medir en el medidor.)

**Mecánicas (cambiado el 2026-12-17, mapa §72): solo el combo del Blade Master.** 3.er golpe ×2 (§6.10); Twisting roba vida, Rageful rompe armadura (−15 % por 4 s), Death Stab ignora defensa. Las demás clases usan la habilidad que quieran: no hay cadena del GM, marcas de la elfa, filo arcano, +25 % de la Summoner ni el ×1,12 de DL, RF y DM. Medido: las cinco clases con personaje de prueba matan en 3,4 a 4,5 s (Aida nv 400 y Raklion; la elfa a nv 10 sigue más rápida, 1,0 s).

**Falta:** en el cliente, las descripciones de las habilidades siguen con los números viejos.

### 6.10 Habilidades por escalones, Duel Master y maldiciones (2026-12-17, mapa §73)

**Daño de cada habilidad** (opción «Damage of the skills» del panel, `número:porcentaje`). Golpe sin habilidad: 90 %.

| | 100 % | 110 % | 120 % | 130 % | 140 % |
|---|---|---|---|---|---|
| Blade Knight | Slash y demás de arma, Impale | Fire Breath, Twisting | Rageful, Crescent Moon | Death Stab | Strike of Destruction |
| Dark Wizard | Energy Ball, Fire Ball, Power Wave | Lightning, Ice, Meteorite, Poison | Flame, Twister, Cometfall | Evil Spirit, Aqua Beam, Hellfire, Lance | Inferno, Ice Storm, Decay |
| Elf | Triple Shot | | Multi-Shot, Ice Arrow | Penetration | Starfall |
| Magic Gladiator (espada) | golpes de arma | Twisting | Fire Slash, Power Slash | Spiral Slash, Mana Rays | Flame Strike, Gigantic Storm |
| Dark Lord | Force | Force Wave | Fire Burst, Earthshake | Fire Scream, Fire Blast | Electric Spike, Chaotic Diseier |
| Summoner | | Drain Life | Chain Lightning, Explosion, Requiem | Pollution | Lightning Shock |
| Rage Fighter | Killing Blow | Beast Uppercut, Charge | Chain Drive, Dragon Roar, Dark Side | Dragon Slasher | Phoenix Shot |

Nova: 250 % (hay que cargarla). Las de varios golpes reparten ese porcentaje entre sus golpes, y en las de área cada lanzamiento cuenta una vez por objetivo (antes Triple Shot, Evil Spirit, Flame y Twister podían pegar 2 o 3 veces completas).

**Combo del BM:** 3.er golpe ×2. Con Rageful y Death Stab da ≈ +23 % sobre pegar solo Death Stab; el combo más flojo sigue ≈ +10 % arriba.

**Duel Master:** las habilidades de espada usan Fuerza y el arma de fuerza; los hechizos, Energía y el bastón (o espada mágica). Con el arma del tipo de la habilidad, +10 %; con la del otro tipo no suma ni el arma.

**Summoner:** Weakness (pega 10–20 % menos) e Innovation (recibe 10–20 % más, fuera del tope de 60 %) siempre aciertan y duran al menos 15 s entre jugadores. Entre jugadores, sin maldiciones pega ×0,85. Sleep: 3 s, cada 15 s.

**Para que no cambien los tiempos:** como la mejor habilidad pega 40 % más, subí la vida de los monstruos altos (nv 30: 2.100; 52: 3.500; 70: 5.900; 90: 14.000; 120: 26.600; 150: 39.000; mapas fuertes: 390.000) y entre jugadores todo daño va ×0,7.

**Medido** (`mu_medicion combate` y `duelos`): caza 2,9 s por monstruo a nv 10, 4,7–5,4 s en Aida 400, 3,4–4,1 s en los mapas fuertes. Duelos con stats llenos, sin equipo ni pociones: 30–45 s. La Summoner sin maldiciones pierde contra BK, mago, elfa, MG y RF; con las dos gana a las seis. El Dark Lord se midió sin cuervo ni caballo. Sin probar en juego.

### 6.11 Pociones (2026-12-17, mapa §74)

Con las fórmulas nuevas:

- Una poción por segundo.
- Solo dos pociones: **Large Complex** (vida y SD, la misma parte: 10 % contra monstruos) y **maná grande** (como estaba).
- **Peleando contra un jugador** (10 s desde el último golpe dado o recibido), lo que cura va a un décimo: poción 1 % de vida y 1 % de SD, y Heal de la elfa 0,8–1,5 %.
- Pila de 255, caen en montones de 5 (2 % por monstruo la de vida, 1 % la de maná, números de partida), 5.000 cada una en la tienda, que no vende otras pociones.
- **Auto-poción (cliente), decidido por el usuario el 2026-12-17:** la tecla N solo la enciende y apaga; encendida bebe una Large Complex por segundo, sin mirar la vida: el jugador decide cuándo (reemplaza el umbral 50/70/90 de §12). Si el maná baja de 30 %, ese segundo toma maná. Fuera del MOBA.
- Los datos van en la actualización opcional del panel **«MU normal: potions»** (después de «base rules»).

**Medido** (`mu_medicion duelos buffs-puestos`, stats llenos, sin equipo): sin poción los duelos duran 25–90 s; bebiendo el rival, 34–270 s, y todos terminan. Los dos cruces de 800–900 s son del Dark Lord medido sin cuervo ni caballo. La cura de la elfa al 15 % cada 2 s la habría hecho inmortal.

**Medido con las mascotas del Dark Lord** (el medidor de duelos no las ponía): con caballo y cuervo mata al BK en 55 s y muere en 42; al mago en 70 y muere en 30; a la elfa en 41 y muere en 32; con el MG gana (34 a 39) y con el RF queda parejo (40 a 38). Sigue siendo el más flojo en duelo: falta el ajuste entre clases (§64).

**Sin probar en juego:** auto-poción, pilas, tiendas y caídas.

### 6.12 Balance de duelos (2026-12-17, mapa §76)

**Qué hace:** el daño entre jugadores se multiplica por una tabla de **clase contra clase** según el avance (resets × 400 + nivel), más un largo del duelo. Los cruces salen del avance del que pega; el largo, del promedio de los dos, así el más fuerte sigue siendo más fuerte. La tabla viene por defecto en `MuNormalDuelTable.cs` (opción «Duel balance table» del panel). Entre dos puntos calibrados el valor cambia de a poco, así cada nivel tiene el suyo.

**Desde el 25/12/2026** la tabla sale de duelos en vivo entre bots (`mu_medicion vivo-ajustar`, ver `mu-normal-duelos-en-vivo.md`); lo que sigue sobre `calibrar` es el método anterior, por simulación.

**Cómo se genera:** `mu_medicion calibrar` (48 puntos, ~2 min) y `mu_medicion verificar` (30 puntos intermedios). Cada clase con los puntos de su nivel y resets (40/30/30), un equipo del escalón correspondiente, alas, sus buffs, combo del BK la mitad de las veces, maldiciones de la Summoner y el Dark Lord con caballo y cuervo; pociones al 1 % por segundo.

**Medido** (simulado, sin probar en juego): en los 30 puntos intermedios cada clase gana entre 40 y 60 % salvo dos casos (38 y 62 %); duelos de 17-20 s. Por cruce suelto, el 70 % queda entre 40 y 60, el 97 % entre 30 y 70, y el peor es 79. Summoner sin maldiciones: gana 16 % en promedio. MG de energía: 53 % en promedio, pero entre los niveles 212 y 262 llega a 86 %.

**Supuestos:** todas las clases con equipo del mismo escalón; todas con Diablillo y Ángel (§6.13); sin Fenrir; un reparto de puntos por clase; sin movimiento, distancia ni Sleep. Al cambiar fórmulas, habilidades o buffs hay que volver a correr `calibrar`.

### 6.13 Mascotas todas a la vez (2026-12-17, mapa §77)

**Qué hace:** Ángel, Diablillo, Demon, Espíritu guardián, Rudolf, Panda, Unicornio y Skeleton funcionan con solo llevarlos en la mochila, uno de cada tipo y aparte del que va en el casillero. Las monturas solo al montarlas. Con los bonos reducidos del MOBA (Diablillo +5 %, Demon +8 %, Skeleton +4 %, Dinorant +6 %, Ángel −5 %, Espíritu −8 %, Panda y Unicornio −3 %; detalle en mapa §77) suman como máximo +30 % de daño y −30 % de daño recibido (un caballo que solo ya quita más, conserva lo suyo). Las de la mochila se gastan con el daño y desaparecen como la equipada. Sin requisito de nivel, para que sigan sirviendo después de un reset. Demon y Skeleton ahora sí suben el daño (las fórmulas nuevas no leían su daño base); Fenrir dorado +5 % de daño (número mío, configurable). **Resuelto (2026-12-18):** el plug-in opcional «MU normal: mascotas» (versión 206, después de «reglas base», sin aplicar a ninguna base real) deja la mascota equipada con los mismos números reducidos que la de la mochila. Hay que aplicarlo desde el panel para que Panda y Unicornio equipados no den +50 %.

**Medido** (simulado): recalibrado con Diablillo y Ángel en todos (con los bonos reducidos); en los 30 puntos intermedios cada clase gana entre 36 y 63 % según la corrida; 97 % de los cruces entre 30 y 70. El Ángel casi no sirve a la mayoría después de las alas, porque ya llegan al tope de 60 % de reducción; lo aprovechan el Dark Lord y el Rage Fighter.

**Sin probar en juego.** El cliente muestra solo la del casillero. Resuelto (2026-12-18): el servidor del MU normal pone solo los números de las mascotas en memoria (`MuNormalPets.EnsureConfigured`, llamado al armar el inventario cuando las reglas nuevas están activas), así la equipada da lo mismo que la de la mochila sin usar el panel. El plug-in de datos «MU normal: mascotas» queda como opción para guardarlos en la base. Un servidor MU normal no corre partidas del MOBA, así que ya no se cruzan los números.


### 6.14 Tiendas del primer escalón y habilidades en tiendas (2026-12-18, mapa §63 puntos 7 y 8)

Plug-in de datos opcional «MU normal: shops» (versión 207; aplicar en el panel, en `/config-updates`, solo en el servidor del MU normal). No toca el MOBA. Probado con pruebas automáticas; sin probar en juego.

**Lo que ya tenían las tiendas:** todo con suerte y +4 de opción, con nivel +0 a +3 y al precio del juego, o sea lo decidido ya venía así. Lo que sobraba eran los sets de arriba.

**Lo que hace:**
- **Armaduras:** quedan solo los sets del primer escalón: Leather, Bronze, Scale, Brass, Plate (Caballero y Gladiador), Pad, Bone, Sphinx (Mago), Vine, Silk, Wind, Spirit (Elfa) y Mistery (Summoner). Salen Dragon, Legendary, Guardian, Red Wing y cualquier otro.
- **Armas y escudos:** quedan los de nivel de caída 52 o menos (llega hasta el Bronze Shield, el tope del primer escalón). Salen, por ejemplo, Legendary Sword, Giant Sword, Thunder Staff y todo lo de Bolo (su tienda queda vacía).
- **Habilidades:** se venden todas las de las clases (orbes y pergaminos que caen de monstruos), **menos las 7 de nivel 220** (Strike of Destruction, Multi-Shot, Recovery, Flame Strike, Chaotic Diseier, Wizardry Enhance, Gigantic Storm). Precio del juego: de 300 a 450.000. Dónde: Pasi (254) vende lo del Mago, Caballero y Gladiador; Lala (242) lo de la Elfa; Marce (417) lo de Summoner, Dark Lord y Rage Fighter (que hoy no tenían ninguna).
- No se tocan: pociones (otro plug-in), Town Portal, Ale, flechas, antídoto, Armor of Guardsman, pergaminos de eventos (las entradas van con B7).

**Ojo:** algunas tiendas originales ya se solapaban en la grilla (dato del juego); el plug-in no agrega solapes nuevos. Los comerciantes no cambian de lugar en el cliente; falta ver en juego cómo se acomoda la ventana de tienda con más objetos.

**Medidor:** `tools/mu_medicion -- tiendas` escribe `tiendas.csv` (lo que vende cada comerciante, con precio) y `habilidades.csv` (todos los objetos de habilidad con clases, nivel y precio).

### 6.15 Kit de bienvenida (2026-12-18, mapa §63 punto 6 y «detalles chicos»)

Programado en el servidor (se enciende solo con las reglas del MU normal, opción «Welcome kit for new characters», encendida por defecto) y probado con pruebas automáticas. **No necesita actualización de datos.** Sin probar en juego.

**Qué recibe un personaje nuevo:**
- **Set del primer escalón de su clase, puesto, con suerte y +4 de opción, nivel +0:** Dark Wizard Pad; Dark Knight, Magic Gladiator, Dark Lord y Rage Fighter Leather; Elfa Vine; Summoner Mistery. El Magic Gladiator queda sin casco y el Rage Fighter sin guantes, porque esos sets no tienen esas piezas para ellos.
- **Arma:** las que no tenían: Dark Wizard Skull Staff, Summoner Mistery Stick y Rage Fighter dos Sacred Glove. Las demás clases conservan la que ya reciben (hacha, arco con flechas, espada y escudo).
- **50 Large Complex y 50 Large Mana** en la mochila, y las teclas Q y W quedan en esas dos pociones.
- **100.000 zen en el primer personaje de cada cuenta** (opción en el panel; el segundo y siguientes no reciben zen).

**Reglas de las piezas del kit:** no piden fuerza ni agilidad (si no, nadie las podría usar en nivel 1: el Leather pide 80 de fuerza y un caballero nuevo tiene 28); solo piden la clase. No se pueden vender, tirar, intercambiar ni guardar en el baúl. Se marcan con un valor especial en un campo que los objetos normales no usan (experiencia de mascota), así que no hizo falta cambiar la base de datos.

**Límites:** las pociones no llevan la marca (se juntan con otras pilas), así que se podrían intercambiar; valen 250.000 zen cada pila a 5.000, pero a quien las regale le dura poco. Crear y borrar el primer personaje de una cuenta da el zen cada vez (son 100.000, unos 2 minutos de caza). **Anillos del guerrero (40 y 80):** al abrirlos dan una pieza de la clase de quien los abre (el servidor vuelve a sortear hasta que calza, hasta 200 veces; opción «Ring of Warrior gives pieces of the class»). Probado que las 7 clases base tienen piezas en ambos anillos. Siguen dando nivel +6 a +9, como hoy.

### 6.16 Cargos de gremio, aviso y crear gremio (2026-12-18, mapa §63 punto 12)

Programado en el servidor y probado con pruebas automáticas de las reglas; **sin probar en juego** (necesita el cliente con su ventana de cargos). Se enciende con las reglas del MU normal (opción «Guild roles: assistant and officers», encendida por defecto). No necesita actualización de datos.

- **Cargos:** 1 sublíder (Assistant) y 3 oficiales (Battle Master) por gremio (opciones en el panel). Solo el líder los da o los quita, con la ventana de cargos del cliente (paquete 0xE1, que el servidor no atendía). **El miembro debe estar conectado** y ser de su gremio (el servidor solo conoce el nombre de los que han entrado desde que partió). El cargo nuevo le llega al jugador al instante.
- **Invitar y aceptar solicitudes:** líder, sublíder y oficiales (antes solo el líder).
- **Expulsar:** el oficial solo a miembros normales; el sublíder también a oficiales; el líder a todos; nadie expulsa al líder. Cualquiera puede salirse él mismo. Sin traspaso de liderazgo (no existe).
- **Aviso de gremio `@>mensaje`:** lo escriben el líder y el sublíder; le llega a todo el gremio conectado como aviso dorado al centro. Los demás reciben un mensaje azul que se los impide. (El cliente original puede mostrarlo distinto; falta ver.)
- **Crear gremio:** nivel 100 (o 1 reset o más) y 5.000.000 de zen, que se cobran al crearlo. Si falta algo, mensaje azul y el cliente muestra el error de «gremio ya existe» (el único código de error que tiene la ventana).

### 6.17 Tope de 10 horas de caza y `/horas` (2026-12-19, mapa §58 y §63 puntos 7 y 8)

Programado y probado con pruebas automáticas del contador; **sin probar en juego**. Se apaga poniendo 0 horas en el panel.

- **Qué cuenta:** cada bloque de 5 minutos con al menos un monstruo muerto por el personaje. Quieto, en ciudad, comerciando o solo dando buffs no cuenta.
- **Qué es caza:** monstruos que reaparecen solos. No cuentan ni se reducen: eventos (minijuegos), invasiones y jefes. **Qué es jefe (corregido 2026-12-19, `MuNormalBosses`):** los 10 jefes diseñados en sus versiones de hoy (Reina de Hielo, Balrog, Hydra, Zaikan, Hell Maine, Fénix Oscuro y su escudo, Selupan, Dragón Rojo, Erohim, Kundun), más todo monstruo que tarde 10 minutos o más en reaparecer. Los jefes por sala (B8) todavía no están programados.
- **IP compartida:** las cuentas de la misma IP suman sus bloques (dos cazando a la vez gastan el doble). Cambiar de IP no devuelve el tiempo de la cuenta.
- **Después de las 10 h:** cada joya u objeto que iba a caer tiene un 15 % de caer (85 % menos). EXP, zen y objetos de misión, igual que antes.
- **Avisos:** al llegar a 9 h y a 10 h (mensaje azul). `/horas` muestra lo que queda.
- **Reinicio:** a las 00:00 de Chile. El contador se guarda en `hunt-today.json` (carpeta del registro) como mucho una vez por minuto, para que sobreviva a un reinicio del servidor.
- **Falta:** la excepción de familia automática (mapa §63 punto 9) y el límite de premios grandes de eventos por IP.

### 6.18 Salas de jefe, primero la Reina de Hielo (2026-12-19)

Decidido por el usuario: **un jefe por hora** (cada uno vuelve cada 10 horas), sin versiones «normales» paralelas, y **uno a uno**, diciendo cómo aparece y dónde. **Selupan sigue siendo un evento** en su sala de Raklion, con mensajes, cada 10 horas (hay que programarlo: en el servidor normal hoy es un monstruo común que renace cada 10 s; el MOBA tiene `MobaSelupanEvent` como base).

Programado para la Reina de Hielo (rama `mu-normal`, **sin probar en juego**):

- Aviso global 5 minutos antes; `/jefe` para anotarse; a la hora en punto se entra a una copia de Devias, por rango, máximo 10 por sala, hacia (60,190). Se va a los 20 minutos.
- Anillos de hielo cada 9 s avisados 3 s antes (cerca, hasta 3 casillas, o lejos, de 4 a 7): 35 % de la vida máxima.
- Premio: EXP de 1.000 monstruos del nivel de la sala, zen, joyas y una mascota de 24 h sorteadas según daño, y +50 % de EXP por 30 minutos a quien hizo al menos el 2 % del daño. Un premio por cuenta. Mascota y bonus van a `/baul`.
- Las 75 Reinas de Hielo comunes de Devias dejan de salir con las reglas del MU normal. Las demás versiones actuales se quitan cuando toque cada jefe (ojo: Hell Maine y Fénix Oscuro sueltan objetos de la misión de 3.ª clase).
- Prueba rápida para el GM: `/jefeahora`.
- Falta en el cliente: marcas en el suelo de los anillos, pancarta y ventana del Baúl.

Programado el **Balrog** (2026-12-19, rama `mu-normal` y cliente `moba-camera`, **sin probar en juego**):

- Aparece en la copia de Lost Tower, en (30,212), en la hora que le toca (la siguiente a la Reina de Hielo). Los 2 Balrog comunes ya no salen. Se entra con `/jefe` (provisional).
- Fuego: cada 8 s aparece bajo los jugadores (1 parche, y 1 más cada 3 jugadores), avisa 2 s en amarillo y después quema 8 % de la vida por segundo. No se apaga; con más de 14 parches se apaga el más viejo. Cada parche es de 3x3. Números configurables.
- El cliente dibuja el fuego (`World/MuNormal/GroundFire.cpp`, paquete `D5 39`). Sirve de base para los anillos de la Reina de Hielo.
- Premio común: EXP, zen y joyas. Premio propio: daño +10 % por 1 h a quien hizo al menos el 2 %, y 2 entradas (Devil Square y Blood Castle) sorteadas según daño a uno por sala.
- Las entradas de premio sirven para cualquier nivel: el nivel del personaje se mira recién al entrar al evento (corregido a pedido del usuario; marca `PetExperience = 1`, solo servidor).
- Prueba rápida para el GM: `/jefeahora 2`.

Programada la **Hydra** (2026-12-19, rama `mu-normal` y cliente `moba-camera`, **sin probar en juego**):

- Aparece en la copia de Atlans, en (20,228), en la hora siguiente a la de Balrog. Las 4 Hydras comunes ya no salen.
- Ráfagas: cada 7 s marca 3 líneas de 12 casillas (4 con menos de 66 % de vida, 5 con menos de 33 %), apuntadas a jugadores; 2 s después pegan 25 % de la vida máxima, una sola vez.
- Premio común: EXP, zen y joyas. Premio propio: **recibir 10 % menos de daño por 30 min** (monstruos, jugadores y mecánicas de jefe) a quien hizo al menos el 2 %.
- Cliente: icono del escudo en la fila de los buffs (`World/MuNormal/BossBuff.cpp`, paquete `D5 44`); las líneas usan `D5 39` marcadas como agua (amarillo al avisar, azul al pegar).
- Prueba rápida para el GM: `/jefeahora 3`.

Programado **Zaikan** (2026-12-20, rama `mu-normal` y cliente `moba-camera`, **sin probar en juego**):

- Copia de Tarkan, en (11,241). El Zaikan común ya no sale. Se entra con el banner.
- A 75, 50 y 25 % de vida llama 4 Beam Knight (+1 cada 3 jugadores), con vida de 10 monstruos del nivel de la sala; mientras vivan recibe la mitad del daño. El daño a los ayudantes cuenta para el premio. Números configurables.
- Premio propio: 1 talismán de la suerte (objeto 14/53) por sala, sorteado según daño, al `/baul`. +15 de éxito en una combinación de la Chaos Machine, tope 95 %, se gasta, se puede tradear.
- Antes de usarlo: aplicar en `/config-updates` «MU normal: talisman» (208) y reiniciar.
- Prueba rápida para el GM: `/jefeahora 4`.

Programado **Hell Maine** (2026-12-20, rama `mu-normal` y cliente `moba-camera`, **sin probar en juego**):

- Copia de Aida en (123,103). Los Hell Maine comunes ya no salen. `/jefeahora 5`.
- Embestida cada 8 s al más lejano que esté a 15 casillas o menos: línea de fuego marcada 2 s antes, el jefe salta al final y quita 35 % de la vida.
- Premio: 1 **fruta del jefe** por sala, sorteo por daño, al `/baul`. Es el objeto fruta (13,15) con nivel 15: clic derecho, +200 a un stat al azar de la clase, no falla, con el equipo puesto, se puede tradear, tope 10.000 por personaje (contado en `boss-vault.json`, por nombre).
- **Hell Maine personal** (`MuNormalQuestHellMaine`): sale en Aida (uno de sus tres sitios de antes) a quien tiene la misión y no tiene el cuerno; avisa las coordenadas. Solo él puede pegarle y recoger el cuerno; lo suelta seguro; no da EXP ni zen. Vida: 20 monstruos del nivel de su rango. Vuelve a salir al salir de Aida y entrar otra vez.

Programado **Fénix Oscuro** (2026-12-20, rama `mu-normal`, sin cambios de cliente, **sin probar en juego**):

- Copia de Icarus en (34,238). El Fénix común ya no sale. `/jefeahora 6`. Solo se entra pudiendo volar (alas, Dinorant o Fenrir).
- Cada 7 s marca 3 zonas de 5×5 bajo los jugadores; a los 2 s explotan y quitan 30 % de vida. Al morir renace una vez a los 3 s con la mitad de la vida y marca 6 zonas.
- Premio: 1 Pluma de Loch por sala, sorteo por daño, al `/baul`. La caída de 0,5 % en Icarus ya estaba en la actualización de drops.
- **Fénix personal** para la pluma de la misión de 3.ª clase, igual que el Hell Maine del cuerno (`MuNormalQuestBosses`).

Programado **Selupan** (2026-12-20, rama `mu-normal` y cliente `moba-camera`, **sin probar en juego**):

- Copia de su nido de Raklion (mapa 58), una sala por rango. El Selupan común y sus huevos ya no salen. `/jefeahora 7`.
- Evento: 15 huevos en sus sitios; cada huevo roto suelta 1-3 arañas (Coolutin). Al romperlos todos aparece Selupan (mensaje a todos).
- Habilidades: trueno y tormenta de hielo, congelar, caer encima, teletransporte, llamar arañas (<75 %), curarse 5 % (<50 %), enfurecer una vez (<30 %).
- Fases propias: charcos de veneno (>2/3 de vida), huevos con 12 s para romperlos (2/3 a 1/3), las dos cosas (<1/3).
- Premio: 1 **amuleto protector** por sala (talismán 14/53 con nivel 1): en +10 a +15, si falla el objeto queda igual; se gasta; no se junta con el talismán. Pide la actualización «MU normal: talisman».

**Dragón Rojo (jefe 8, 2026-12-20, servidor y cliente programados, sin probar en juego):**
- Sala = copia de Lorencia (claro abierto al norte, centro (112,28)), 20 min, máx. 10 por sala, **PvP libre** dentro (ataques sin la regla de progreso). **Aprobado el 2026-12-20: PK real** (matar a alguien que no es PK te pone en estado PK con las reglas normales; el zen se mueve según §28; el PK puede entrar a la sala y a los eventos). La invasión vieja ya estaba apagada.
- Pelea: en tierra usa su ataque normal (bolas de fuego y lluvia: ya dibujadas en el cliente). Al perder 80, 60, 40 y 20 % de vida **despega**: en el aire no recibe daño ni actúa, tira líneas de fuego marcadas 2 s antes (3 a 6 líneas, 30 % de la vida) y llama Budge Dragon (4 + 1 por cada 3 jugadores). Aterriza al morir todos o a los 20 s, en otro punto, y quita los que queden.
- Premio B: título «Cazadragones» y aura roja, +10 % de zen, 72 h, para el primero en **daño al dragón** (no al del ranking PK; `vault.SetDragonSlayer`; el zen extra está en `MoneyDistribution.TryPay`). Se puede quitar poniendo `RedDragonExtraZen` en 0 y sin dibujar el aura. El servidor manda la lista de titulados cada 10 s a todos los jugadores (`D5 3B`, `MuNormalBossPlugIn.TickPlayersAsync`); el cliente la borra a los 15 s sin noticias.
- **Reparto 60/20/10/10** (`MuNormalPvpShares`, solo en salas de PvP): 60 % por daño, 20 % al grupo (party) con más daño a partes iguales, 10 % a quien dio el último golpe y 10 % por participar; si no hay grupo o último golpe entre los premiados, esa parte se reparte entre los demás. Vale para las joyas (cada una es un sorteo con esos pesos) y para el zen (el total de la sala no cambia; cada uno recibe su parte). La EXP es igual para todos.
- **Ranking PK por jefe:** cada muerte de un jugador por otro dentro de una sala de PvP suma 1 al asesino, por jefe (`vault.AddPkKill`; usa el mismo freno de la misma víctima que el zen, para que no se pueda repetir). Se ve con `/rankpk` (10 mejores del Dragón Rojo). Es acumulado y **sin premio por ahora**; falta el borrado por temporada.
- Paquete nuevo servidor→cliente `C1 07 D5 3A <vuela 0/1> <id alto> <id bajo>` (`IShowBossFlightPlugIn`); se manda cada segundo mientras vuela. El cliente (`mu-main` `4e8bcce9`) lo recibe: despega, vuela y aterriza.
- Prueba rápida: `/jefeahora 8`.

**Kundun (jefe 10, 2026-12-22, programado, sin probar en juego; solo servidor, `MuNormalKundunRoom`):**

- Copia de Kalima 7 en (26,76), PvP libre, máximo 10 por sala. Usa el monstruo 275. La «Illusion of Kundun» del mapa normal **no** se quita (suelta cajas; decidido 2026-12-16).
- Fases por cada 25 % de vida, sin volver atrás: 1 anillos de hielo; 2 fuego y ráfagas (3 líneas, para que quepan en un paquete); 3 cuatro protectores (−20 % de daño cada uno vivo, vuelven a los 40 s) y una oleada de ayudantes que solo atacan; 4 embestidas. Al morir renace una vez con la mitad de la vida y sigue en la fase 4.
- Bendición del servidor: +20 % de EXP y drop para todos por 1 h; cada otra sala que lo mate suma 10 min (máximo 2 h). Por reloj, se guarda en el baúl y sobrevive al reinicio. Se multiplica con la de Erohim. Aviso global con el nombre del ganador; sin icono (se ve el texto al abrir `/baul`).
- `/rankpk` muestra también a Kundun. Prueba rápida: `/jefeahora 10`.

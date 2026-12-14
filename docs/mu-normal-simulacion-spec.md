# Simulador del MU normal: especificación

> Decidido por el usuario el 2026-12-13 (opción A). Fuente del diseño: [mu-normal-mapa-de-temas.md](mu-normal-mapa-de-temas.md) (las secciones posteriores mandan). **El juego no se modifica**: esto es una herramienta aparte.

## 1. Objetivo

Probar el diseño antes de programarlo, con 100 y con 200 jugadores simulados que se porten como personas, y medir joyas, mercado, zen, resets, eventos y abandono. Pedido textual: «que el bot se comporte casi como un humano y que haga todo lo que un humano podría hacer», con personalidades distintas, aprendiendo y perfeccionándose.

## 2. Etapas

1. **Ahora:** simulador rápido en `tools/mu_sim/` (Python, sin servidor, sin servicios de pago). Meses de juego en minutos.
2. **Después, cuando los eventos estén programados:** bots dentro del servidor (`src/GameLogic/Bots/`) para probar el combate (Crywolf, jefes, salas). Hoy cazan, suben, resetean, comercian con el NPC, usan joyas, forman grupo; a BC/DS/CC solo entran detrás de un humano; sin mercado.

No usar modelos de IA de pago para manejar bots.

## 3. Cómo funciona

- Paso de tiempo: la hora de juego (o el evento, cuando dura menos). Calendario real por hora y día de la semana. 180 días por corrida, varias semillas.
- Cada jugador: clase, VIP (gratis / VIP / Premium; 1 mes de VIP de regalo al entrar), horas por día y franja, personalidad, inventario, equipo, joyas, zen, resets, nivel.
- Personalidades de partida (proporciones ajustables): casual 2 h (30 %), regular 4 h (30 %), intensivo 8-16 h (10 %), AFK con helper (10 %), eventero (7 %), comerciante (5 %), gremio/PvP (5 %), rutero que se queda en mapas chicos o busca jaulas (3 %).
- Decisiones: cada jugador reparte su tiempo entre zonas, jaulas, eventos, jefes, mercado y Chaos Machine según lo que le rinde para **sus** metas. **Aprende**: estima el valor de cada actividad por lo que efectivamente obtuvo (bandido multibrazo con exploración), y copia en parte a jugadores parecidos que progresan más.
- Abandono: si pasa muchos días sin avanzar en sus metas o queda muy atrás de su grupo, baja sus horas o se va. Entran jugadores nuevos (configurable).
- Todos los números en un archivo de configuración, sin valores sueltos en el código.

## 4. Números vigentes

**Progresión** (§42): EXP ×500, VIP ×700, Premium ×900; master ×100 desde el reset 130, hasta 200. Reset en nivel 400 → nivel 10, conserva equipo y stats; máximo 1.000; cuesta 1 M (1-50), 2 M (51-130), 3 M (131+). Stats llenos cerca del reset 130 (estimado: gratis 23 días a 8 h; VIP 16; Premium 13). Duración de un reset con ×500: ≈2 h el primero, ≈50 min el 130 (estimado). La curva de EXP por nivel se lee del código del servidor.

**Grand reset:** no existe al abrir (decidido el 2026-12-13, mapa §63): tope 1.000 resets.

**Reserva de EXP** (mapa §63): la EXP de premios que pasa de 400 se guarda (máximo 3 resets) y se entrega tras el `/reset`.

**Grupo de caza** (mapa §63): máximo 5; EXP según nivel con bono 1,05 por miembro extra; quien está 3 o más rangos bajo el más fuerte recibe la mitad. Falta incluirlo en el simulador.

**Zen:** ≈5 M por reset (VIP +40 %, Premium +70 %). Los NPC pagan la décima parte. PK: pérdida de zen de §28.

**Caída** (§48): objeto normal 3 % por muerte, +0 a +4, suerte 25 %; excelente 0,04 % (10 % con 2 opciones, suerte 50 %); en jaulas la mitad. Bless 0,03 %, Soul 0,03 %, Life 0,02 %, Chaos 0,015 %, Creation 0,005 %. Ritmo de caza supuesto: 2.000 muertes/h (hasta 6.000).

**Mejoras** (§46): Bless 100 % hasta +6; Soul +6→+9 50 % (+25 con suerte), al fallar en +6 baja a +5, en +7/+8 a +0; Chaos +10→+15 60/60/55/55/50/50 % (+25 con suerte), al fallar el excelente vuelve a +6 y el normal se destruye; alas como hoy. Joya de opción excelente: hasta 6 opciones, éxito 70/60/50/40/30 %.

**Mercado** (§49): comisión 5 % (1 punto al gremio dueño del castillo), publicación 3 días, máximo 10 por cuenta, pago en zen.

**Rangos de sala** (§51): sin reset 30-200 · sin reset 201-400 · 1-5 · 6-20 · 21-40 · 41-60 · 61-90 · 91+ resets.

**Eventos** (§51-§55). Entrada 200.000; EXP ×500.
- Premio de evento (BC, DS, Illusion Temple, Doppelganger): los primeros 3 del día, ganar = EXP y zen de 1 reset, perder = la mitad; después, el premio base.
- Blood Castle: 10 por sala; ganan todos los que participan y siguen vivos; joyas 1/1/2/2; zen 300-800 mil; base EXP ≈1/4 reset (1/10 al perder).
- Devil Square: 10 por sala; Chaos 1/1/2/2, extra Bless/Soul a los 3 primeros; zen 200-500 mil.
- Chaos Castle: solo gana quien queda sin monstruos vivos; ancient 40/60/80/100 % y 1/1/2/2 Bless o Soul, zen 0,5-1,2 M, EXP ≈1/4; participación ≈1/20 con 6 puntos; 1 premio de ganador al día.
- Illusion Temple: 3v3 a 5v5, 4 salas; ganar 1 joya (máx. 1 al día).
- Doppelganger: grupo 1-5, a cualquier hora; ganar 1 joya (máx. 1 al día); monstruos que den pelea según el rango.
- Imperial Guardian: 1 vez por semana por cuenta, grupo 1-5; 1 ancient de la clase + 3 resets de EXP y zen.
- Crywolf: 2 por semana, todo el servidor; jefe proporcional a los participantes; meta 2 de 3 victorias, todas ganables; al ganar +5 puntos de Chaos Machine hasta el siguiente, 2 resets y 1 joya; las elfas dejan un clon en el altar y siguen jugando.
- Kanturu: 2 al día, hasta 15 por sala de rango; al ganar 30 min de Torre con +50 % EXP y zen.
- Joyas de opción excelente (§51): misiones semanales por cuenta: 5 eventos = 1, 12 eventos = 1, 3 jefes = 1.
- Extra al ganar (a comparar): poco 8 % pieza excelente de la clase y rango y 2 % joya de opción; medio 15 % y 5 % (máx. 2 por semana); mucho 30 % y 10 %.
- Invasión dorada: cada 4 h, un mapa por rango, caja según rango, máximo 3 por cuenta.
- White Wizard: 2 al día, 1 Bless sorteada (máx. 1 por cuenta al día).
- Happy Hour: 13:00 y 21:00, EXP ×1,5.
- Castle Siege: sábado, gremios de 10+; dueño: 1 punto de comisión, Land of Trials +10 % EXP y ancient 0,001 % por muerte.

**Jefes** (§28-§38): uno cada 30 min en rotación de 10, salas por rango de máximo 10; zen = 3 veces 10 min de caza; EXP = 30 min de caza; joyas 1/2/3 según rango; reparto por daño; premios propios en §30-§38.

**Ancient** (§53, §55): equipo completo ≈+10 % sobre el mejor set excelente; pieza de la clase de quien la gana.

## 5. Sin confirmar (dejar como opción en la configuración)

Calendario (A: bloque de 2 h con jefe en :00 y :30 y eventos en :15 y :45; B: cada evento cada hora; C: como A con eventos solo de 10 a 02 h) · sets por mapa (escalera de 5 escalones, §45) · tope de bonos de EXP ×1.500 · premio extra de evento (poco / medio / mucho) · monstruos de cada jaula.

## 6. Qué debe responder

1. Días hasta stats llenos y hasta el set +15 excelente (mínimo decidido: 3 meses gratis).
2. Joyas y zen en circulación, precios del mercado e inflación.
3. Asistencia por evento, rango y hora; salas vacías o llenas; eventos que nadie juega.
4. Si conviene más el evento que cazar, por tipo de jugador y rango (ojo: «1 reset» vale ≈2 h de caza al nuevo y ≈50 min al veterano).
5. Distancia entre nuevos y veteranos, y abandono.
6. Comparaciones: 100 contra 200 jugadores; premios poco/medio/mucho; calendario A/B/C.

## 7. Terminado cuando

`tools/mu_sim/` corre con un comando, los números vienen de la configuración, hay pruebas de las reglas principales, y deja un informe en `docs/mu-normal-simulacion-informe.md` en palabras simples con hallazgos y 3 recomendaciones por problema encontrado. Los supuestos sin medir se listan en el informe.

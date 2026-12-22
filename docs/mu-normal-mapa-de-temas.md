# MU normal: mapa de temas, prioridades y dependencias

> **Estado: borrador de diseño. Nada de esto está implementado.** Fecha: 2026-12-12.
> Objetivo: que todo calce (progresión, mapas, drops, items, joyas, zen, mercado), definiendo **un tema a la vez** en el orden correcto.
> Documentos relacionados: [diseno-progresion-resets.md](diseno-progresion-resets.md) (resets, EXP, estado del código).
> **Al abrir al público:** revisar todo con datos reales según [mu-normal-revision-en-vivo.md](mu-normal-revision-en-vivo.md) (pedido del usuario; cada tema que se cierre agrega sus medidas ahí).

---

## 0. Empezar aquí (para una conversación nueva)

**Cómo trabajamos:** un tema a la vez, en el orden de la §3. En cada tema: explicación, lo que hay hoy y **3 recomendaciones**; el usuario elige y se anota en la §7. En cada clase revisar también **sus buffs** (pedido del usuario, 2026-12-12). Todo en español y explicado con claridad. **No cambiar lógica ni configuración del juego** hasta que el usuario lo pida.

**Dónde vamos (2026-12-14):** los 13 temas están definidos y los pendientes repasados (§62). **Sigue el segundo repaso, §63:** las 10 preguntas decididas (anotadas en §63). **De las 20 cosas obligatorias (§63 B), 1 a 17 decididas; la 18 (VIP, tienda y cobro) cerrada (§64, leer 18 w); duelos con apuesta en zen decididos (18 n); la 19 (cajas) decidida: C (§64, 19); **la 20 (viajes) decidida: A. Las 20 obligatorias están completas; las 10 opcionales decididas (§68). P1-P11 del simulador decididos (§69). Lo que faltaba del juego quedó decidido (§70). Sigue: el plan de programación por bloques.** (decisiones en §64; moderación en [mu-normal-moderacion.md](mu-normal-moderacion.md)); después, las 10 opcionales y el plan de programación por bloques. **Sockets y set +15: decidido el 2026-12-14, ver §66** (§65 es el historial); las recomendaciones y respuestas, en §67 (la receta quedó decidida: ver §66). Las secciones posteriores mandan sobre las anteriores; lo decidido en §63 manda sobre todo lo anterior.

**Cabos sueltos al cortar el 2026-12-14:**

- Poción grande, kit, tiendas, Box of Luck, Fenrir dorado y packs: decididos el 2026-12-16 (§70).
- Simular: presupuesto de zen con pociones a 5.000 y reparación diaria; sockets completos (§66); Pluma de Loch a 0,5 %; armas y alas de 3.º; definir «personaje completo».
- Simulador: corrió con decisiones hasta §64 punto 5 y con el ritmo de caza supuesto; antes del plan de programación, medir monstruos por hora y volver a correr con lo decidido después.
- Antes de abrir: escribir términos y privacidad (§64, 18 f).
- Cajas (§64, 19): simular las joyas (con 18 cajas al día pasan el tope de §52).
- Packs de WCoins: ajustarlos al nuevo precio del VIP (§64, 18 y). MACH y contador los maneja el usuario: no recordárselos.
- Probar antes de abrir: carga de Castle Siege (75 por bando, varios bandos); Barracks y Refuge; objeto de misión de Hell Maine y Phoenix (§64 punto 9).

**Informe del simulador** (`mu-normal-simulacion-informe.md`; `tools/mu_sim` no se toca desde el diseño). **Sus 11 problemas (P1-P11) quedaron decididos el 2026-12-16 (§69).** Falta simular: cajas generosas, sockets de 5 huecos (Chaos y ancient), mapas de sockets fuertes, jaulas nuevas y caza en grupo. Lo que faltaba del juego quedó decidido (§70). Sigue: el plan de programación por bloques.

**Cómo va cada jefe:** ficha corta con mecánica y premio propio, 3 opciones por punto. Ya es común a todos: salas por rango (6, §28); zen = 3 veces 10 min de caza del rango; EXP = 30 min de caza; joyas por sala 1-2: 1, 3-4: 2, 5-6: 3; reparto por daño (§25); premios al Baúl por cuenta, uno por cuenta en cada aparición; PK libre (§26-§28).

**Orden y premio propio (§24-§25):** 1 Reina de Hielo ✔ · 2 Balrog ✔ · 3 Hydra (buff de defensa, §31; ráfagas en línea) · 4 Zaikan (talismán Chaos Machine) · 5 Hell Maine (frutas de stats) · 6 Fénix Oscuro (fragmentos de alas) · 7 Selupan (amuleto protector) · 8 Dragón Rojo (título y aura 3 días) · 9 Erohim (bendición de gremio) · 10 Kundun (bendición de servidor).

Pendientes, en orden:

2. Medir en juego la tabla de §39 cuando se aplique (golpes por segundo y aporte del equipo).
3. Temas 3 en adelante (§3). Para el 10: calendario de jefes (uno cada 30 min) con Chaos Castle, Blood Castle y Devil Square. Para el 12: AFK desde el reset ~10.
4. Sumar muchos puntos de golpe: el botón «+» suma de a uno y `/addagi` no hizo nada en la prueba (sin revisar por qué).
5. El cliente de 32 bits no se ha publicado a los amigos y el servidor ya lo necesita (`tools/publicar-cliente.ps1 -ExigirActualizacion`; preguntar antes).

| Clase | Versión | Buffs | Ritmo (R1) |
|---|---|---|---|
| Blade Master | Maestro del combo (§6, §8) | Swell Life +60–100 % de vida | 100 % fijo / 125 % con combo |
| Grand Master | Cadena elemental (§9) | Barrera 35–50 %; Expansion +10–20 % | 100 / 125 |
| High Elf | Marca de la cazadora (§10) | Daño y defensa +10–20 %; Heal 8–15 % cada 2 s | 100 / 125 |
| Duel Master | 3 estilos: Fuerza, Magia, Mixto (§11) | Arma encantada +10–20 % | Fuerza y Magia 112; Mixto con Filo arcano |
| Lord Emperor | Guerrero o Criador (§14) | Daño crítico +10–20 % | 112 |
| Summoner | Maldición y castigo (§15) | M1 | 100 / 125 |
| Fist Master | Puño o Dragón (§16) | F1 | 112 |

Reglas de combate (§12): sin espera entre habilidades (R1); auto-pota; poción grande 10 % contra monstruos y 5 % entre jugadores, una por segundo.

**Visión del usuario (resumen de sus mensajes):**
- Que todo calce y esté conectado: al subir de nivel se accede a más mapas y se va armando el equipo; el esfuerzo debe ser agradable, no pesado ni injusto.
- Sets por tier como en el MOBA pero con escala más amplia; un set completo puede pedir 2 mapas; los mobs de distinto nivel de un mismo mapa sueltan cosas distintas; el ritmo del drop se ata al tiempo de subir de nivel (idea inicial: ~1 pieza cada 30 muertes, con opciones que aporten la mitad de un ítem full).
- Ideas de calidad del drop (por precisar): «excelentes al 60 %, full D, de +1 a +9 como tope»; «normales al 100 % full D, de +1 a +9». Falta confirmar qué es «full D».
- Joyas (Chaos, Bless, Soul, etc.) con un rol cada una; +10 a +15 en la Chaos Machine; que todo sirva, tenga valor y se pueda tradear.
- Mercado global tipo NosTale (NosBazar), con nuestro modelo (plug-in de servidor y ventana propia).
- Spots pequeños, medianos y grandes (5, 8, 12 mobs); zen valioso y necesario.
- Entradas de eventos vendidas hechas (nadie quiere fabricarlas).
- Población optimista: 100-200 jugadores, con más al inicio; el sistema debe poder ajustarse sobre la marcha sin afectar otras cosas.
- Stats: puntos por nivel legítimos (5 y 7); 65.500 visibles; cada punto debe servir en todos los stats; efectos proporcionales en los 400 niveles. El tope de velocidad es ajustable.

---

## 1. Por qué hay un tope de stats (32.000 / 65.000) en los servidores de MU

Verificado en este proyecto (cliente `mu-main` y servidor `openmu-aram`):

| Límite | Dónde está | Qué pasa si se supera |
|---|---|---|
| **Stats base de 16 bits** (máx. 65.535) | Cliente: `CHARACTER_ATTRIBUTE` en `src/source/Core/Globals/_struct.h` (`WORD Strength/Dexterity/Vitality/Energy/Charisma`). Servidor: `CharacterInformation` y `CharacterInformationExtended` envían `Strength/Agility/Vitality/Energy` como `ShortLittleEndian` (`ServerToClientPackets.xml`, ~6152 y ~6330) | El valor "da la vuelta" (65.536 se ve como 0). Es el origen de "se bugea" |
| **Bonos aparte, también de 16 bits** | Cliente: `AddStrength/AddDexterity/AddVitality/AddEnergy/AddCharisma` (`WORD`) | La suma base + bonos de ítems, sets, buffs o frutas puede pasar de 65.535 aunque la base no. Por eso muchos servidores ponen **65.000**: deja margen para los bonos |
| **Valores con signo de 16 bits** (máx. 32.767) | Código antiguo del cliente y paquetes con `short` | Algunos servidores prefieren **32.000** por esto. En este cliente los stats son `WORD` sin signo, así que 32.767 no sería un límite duro aquí (no lo probé en juego) |
| **Daño y defensa de 16 bits en la ventana del personaje** | Cliente: `AttackDamageMin/Max`, `MagicDamage`, `Defense`, `AttackSpeed` son `WORD` | La ventana mostraría mal un daño > 65.535 |
| **Daño por golpe de 16 bits** | Paquete `ObjectHit`, campo `HealthDamage` (`ShortBigEndian`, línea ~2361). Existe un `ObjectHitExtended` (línea ~2405) | Verificado después: el cliente ya recibe el extendido con 32 bits (`PRECEIVE_ATTACK_EXTENDED`, `ReceiveAttackDamageExtended` en `WSclient.cpp:3478`) |
| Vida, maná, escudo | Cliente: `DWORD` (32 bits) | No es problema |
| Fórmulas lineales pensadas para stats de miles | Servidor: `AttributeCombinations` por clase (p. ej. `ClassDarkKnight.cs:60-78`) | Con 65.500 puntos el daño, la velocidad y la defensa se disparan (ver §2) |
| **Velocidad de ataque** | Servidor: `AttackSpeed = Agilidad / 15` (`ClassDarkKnight.cs:60`); cliente: `MaxAttackSpeed` | La animación del cliente tiene un tope; pasada cierta velocidad los puntos de Agilidad ya no hacen nada |

**Resumen:** no es una sola causa. Un tope es seguro cuando base + bonos < 65.535 y los resultados (daño, defensa) también caben en 16 bits. Quien pone 32.000 o 65.000 está dejando margen.

### Lo que implica querer ver 65.500

- 65.500 deja **solo 35 puntos** de margen para bonos de ítems/sets/buffs (65.535 − 65.500). Con bonos, la suma puede dar la vuelta.
- Opciones (a decidir):
  1. **Tope de base 65.000** y que 65.500 sea el máximo "visible" con bonos (el servidor recorta el total a 65.535 antes de enviarlo).
  2. Mantener 65.500 en base y **limitar los bonos** de stats de ítems y sets a ≤ 35.
  3. **Cambiar el cliente** (lo controlamos nosotros) a 32 bits para stats, bonos, daño y defensa. Es lo más seguro pero es el cambio más grande.
- El tope en sí se aplica con `AttributeDefinition.MaximumValue` (hoy vacío) y ya lo respeta `IncreaseStatsAction.cs:44`. Es un valor de configuración.

---

## 2. Cómo mueven hoy los stats al resto (Dark Knight, referencia)

Las fórmulas son **lineales** (`ClassDarkKnight.cs`, aprox. líneas 54-78; el resto de clases tiene sus propias versiones):

| Efecto | Fórmula actual | Con 65.500 puntos |
|---|---|---:|
| Daño físico mínimo base | Fuerza ÷ 6 | ≈ 10.900 |
| Daño físico máximo base | Fuerza ÷ 4 | ≈ 16.400 |
| Vida máxima | 3 × Vitalidad + 2 × nivel | ≈ 197.000 |
| Velocidad de ataque | Agilidad ÷ 15 | ≈ 4.370 (muy sobre el tope útil) |
| Defensa base | Agilidad ÷ 3 | ≈ 21.800 |
| Índice de defensa PvM | Agilidad ÷ 3 | ≈ 21.800 |
| Maná máxima | Energía + nivel ÷ 2 | ≈ 65.700 |
| Multiplicador de habilidades | 0,001 × Energía | ≈ +65,5 (sin verificar cómo se aplica) |
| Bono de combo | 0,5 × (Fuerza + Agilidad + Energía) | ≈ 98.000 |

Comparación con los monstruos de la BD (HP / daño):

| Mob | Nivel | HP | Daño |
|---|---:|---:|---:|
| Worm | 20 | 600 | 75-80 |
| Death Gorgon | 64 | 6.000 | 200-210 |
| Beam Knight | 84 | 25.000 | 375-425 |
| Bloody Witch Queen | 120 | 85.700 | 835-870 |
| Shadow Master | 137 | 242.000 | 1.743-2.092 |
| Dark Iron Knight | 148 | 265.000 | 2.217-2.601 |

Un DK con 65.500 de Fuerza haría ~11.000-16.000 de daño base **antes** de armas y habilidades, contra un mob de 265.000 de vida: lo mataría en pocos golpes, y el arma (que aporta cientos de daño) pesaría muy poco frente a los stats. Por eso **si todo debe servir, hay que reescalar o las fórmulas o los monstruos y los ítems juntos**, no solo poner el tope.

---

## 3. Mapa de temas ordenado por prioridad y dependencias

Se resuelven **en este orden**; un tema solo se cierra cuando los anteriores de los que depende están decididos.

| # | Tema | Depende de | Qué se decide aquí | Lo desbloquea |
|---:|---|---|---|---|
| **1** | **Escala de poder del personaje** (stats → daño, vida, defensa, velocidad; tope 65.500; límites del cliente) | — (es la base) | Curva de cada efecto por punto; tope visible; qué se hace con el límite de 16 bits; reparto de puntos por clase | 2, 3, 6 |
| **2** | **Escala de monstruos** (vida, daño y defensa por nivel hasta 400; qué hay sobre el nivel 148) | 1 | Tiempo objetivo para matar un mob según el personaje; mobs nuevos o "élite" | 4, 5, 6 |
| **3** | **Reglas de reset y puntos** (si los stats acumulan, Opción A/B, nivel tras reset, costo) | 1 | Si los stats se conservan entre resets; cuándo se llena cada stat | 11, 12 |
| **4** | **Curva de EXP y tiempos** (horas al nivel 400, multiplicador por banda de nivel y por nº de reset) | 2 y la medición de muertes por minuto | Tabla de curvas | 5, 6, 8 |
| **5** | **Mapas, acceso y spots** (nivel de entrada por mapa; spots pequeños/medianos/grandes; respawn; cantidad de mobs) | 2, 4 y población esperada | Escalera de mapas y densidad | 6, 10 |
| **6** | **Ítems y drops** (sets por tier y mapa, calidad +1…+9, excelentes, contador de mala suerte) | 1 (peso de ítems vs stats), 4, 5 | Tabla de drops | 7, 8, 9 |
| **7** | **Joyas y Chaos Machine** (+10…+15, rol de cada joya, tasas) | 6 | Recetas y costos | 8, 9 |
| **8** | **Zen** (fuentes y sumideros; desacoplar el zen de la EXP) | 4, 5, 6, 7 | Zen por hora por tramo y precios | 9, 10 |
| **9** | **Mercado y comercio** (mercado global, comisión, ítems intercambiables, entradas de evento vendidas hechas) | 6, 7, 8 | Diseño del mercado | — |
| **10** | **Eventos** (Blood Castle, Devil Square, Chaos Castle, Illusion Temple: niveles de entrada, premios, entradas) | 4, 5, 6, 8 | Premios por evento | — |
| **11** | **Fin de juego** (Grand Reset, recompensas después del reset donde se llenan los stats) | 3, 6 | Qué se gana después del reset 132 / 657 | — |
| **12** | **Anti-AFK y límites diarios** (cambio de mapa forzado, EXP reducida en AFK, tope de resets por día) | 3, 4 | Reglas y castigo | — |
| **13** | **Operación** (medir con bots, evitar duplicación de ítems, respaldos, activar el plug-in de reset) | todos | Plan de pruebas | — |

Dependencias en una línea:

```
1 Poder del personaje ─┬─> 2 Monstruos ─┬─> 4 EXP/tiempos ─┬─> 5 Mapas/spots ──┬─> 6 Ítems/drops ─┬─> 7 Joyas/Chaos ─┬─> 8 Zen ─> 9 Mercado
                       │                │                  │                   │                  │                   │
                       │                └──────────────────┘                   │                  └───────────────────┴─> 10 Eventos
                       └─> 3 Reset/puntos ──────────────────────────────────────┴─> 11 Fin de juego ; 12 Anti-AFK ; 13 Operación
```

**Por qué este orden:** los números de los temas 2-10 (vida de monstruos, EXP, drops, zen) solo tienen sentido cuando se sabe cuánto poder tiene el personaje (tema 1). Si se parte por los drops, habría que rehacerlos cuando cambien los stats.

---

## 4. Tema 1 (el siguiente): lo que falta definir

Decisiones del usuario (2026-12-12): los puntos por nivel se quedan en los **legítimos 5 y 7**; los 65.500 deben **verse** en pantalla; **cada punto, del 1 al 65.500, debe servir en todos los stats**, y los efectos deben crecer **proporcionalmente** a los puntos repartidos sobre los 400 niveles, para dar buena jugabilidad.

Preguntas abiertas para afinarlo:

1. **¿Los stats se conservan entre resets?** Con 5 puntos por nivel (1.995 por reset) y acumulando, los 4 stats se llenan en el **reset 132**; los ~870 resets restantes no darían stats (Opción de §2 de diseno-progresion-resets.md). Si los stats vuelven a la base en cada reset, un personaje nunca pasa de ~1.995 puntos y los 65.500 no se alcanzan.
2. **¿Qué significa "repartido en los 400 niveles"?** Dos lecturas: (a) el efecto de cada punto es el mismo en todo el rango 1-65.500 (lineal); (b) el poder del personaje sube en una curva elegida mientras sube de nivel. Hay que decidir cuál.
3. **Poder objetivo:** cuánto debe tardar un personaje con stats llenos en matar (a) un mob normal del mapa más alto, (b) un jefe, (c) a otro jugador. Estas tres cifras definen la curva de daño y de vida.
4. **Peso de los ítems frente a los stats:** por ejemplo 60 % stats y 40 % ítems. Hoy los stats dominan por mucho (§2).
5. **Cliente:** ¿aceptas cambiar el cliente a 32 bits (stats, bonos, daño, defensa y daño por golpe), o prefieres calibrar todo para que ningún valor pase de 65.535? Lo segundo es más fácil pero limita la curva.
6. **Velocidad de ataque:** qué tope útil usar (el cliente ya trae `MaxAttackSpeed`), y qué hacen los puntos de Agilidad pasado ese tope.
7. **PvP:** si el combate entre jugadores existe en el MU normal. Cambia cuánto se puede dejar subir el daño.
8. **Stats principal y secundarios por clase:** lista de qué stat alimenta qué efecto en cada clase (hoy hay una tabla distinta por clase; DL y MG tienen sus propias reglas).
9. **Mobs de nivel > 148:** ¿se escalan los existentes o se crean mobs nuevos? (Es el tema 2, pero condiciona el 1.)

---

## 5. Tema 1: escala de poder (opciones presentadas, sin decidir)

### Hallazgos nuevos en el código

- La velocidad de ataque y la mágica tienen tope de **200** en el servidor (`Attributes/Stats.cs`, `AttackSpeed`/`MagicSpeed`, `MaximumValue`). Con Agilidad/15 (DK, MG) se llena con ~3.000; DL con 2.000; RF con 1.800; Elf con 10.000. Armas, ítems y buffs suman aparte, así que el tope llega antes.
- El multiplicador de habilidad del DK es `2 + 0,001 × Energía` (`ClassDarkKnight.cs:74` y `:110`; se aplica en `AttackableExtensions.cs` si la habilidad no trae multiplicador propio). Con 65.500 de Energía sería ×67,5.
- El cliente **calcula por su cuenta** el daño de la ventana del personaje (`mu-main/src/source/Engine/Object/ZzzInfomation.cpp`, ~2560-2680). Cualquier cambio de fórmula hay que copiarlo ahí.
- Un stat principal se llena (65.500) en el reset 33 con 5 puntos por nivel (24 con 7) si todo va a él.

### Opciones

| Opción | Cómo funciona | Código |
|---|---|---|
| A. Lineal recalibrada | Cada punto vale lo mismo; se cambian los divisores para que 65.500 llegue justo al objetivo | Solo configuración en el servidor + fórmulas del cliente |
| B. Curva decreciente (recomendada) | `efecto = máximo × (puntos / 65.500)^0,6`: todos suman, los primeros valen más | Servidor y cliente |
| C. Lineal + hitos | 60 % lineal y 40 % en bonos cada 5.000 puntos | Servidor y cliente |

Ejemplo: velocidad de ataque aportada por Agilidad (máximo 120; el resto hasta 200 lo ponen arma, ítems y buffs):

| Agilidad | A | B | C |
|---:|---:|---:|---:|
| 1.995 | 4 | 15 | 2 |
| 5.000 | 9 | 26 | 9 |
| 16.375 | 30 | 52 | 29 |
| 32.750 | 60 | 79 | 58 |
| 65.500 | 120 | 120 | 120 |

Las tres suponen que los stats **se acumulan entre resets** (`ResetStats = false`) y que ítems y monstruos se reescalan (temas 2 y 6).

### Pasar el cliente a 32 bits (evaluado, sin decidir)

- Ya en 32 bits: vida, maná, escudo y daño por golpe (paquetes extendidos).
- Siguen en 16 bits: stats base y bonos, puntos sin repartir, daño/defensa de la ventana y velocidad (`CHARACTER_ATTRIBUTE` y los paquetes `CharacterInformationExtended` / `JoinMap` extendido).
- Quita los límites de 65.535; **no** arregla el balance (curva, tope de velocidad 200, multiplicador de habilidad, monstruos).
- Recomendación: hacerlo como tarea técnica aparte antes de calibrar las fórmulas. El cliente es el mismo del MOBA: probar ambos.

---

## 6. Tema 1: Blade Master 3.0 (propuestas, sin decidir)

Acordado: el tope de velocidad (200) es un número configurable; el límite práctico es la animación del cliente y hay que probarlo por habilidad. La fórmula del DK se puede rediseñar manteniendo la identidad del BM.

Hoy (BM): daño base `Fuerza/6..4`; multiplicador de habilidad `2 + Energía/1000`; combo suma `0,5 × (Fuerza + Agilidad + Energía)` plano (`AttackableExtensions.cs:353-358`); vida `3 × Vitalidad`.

`f(pts) = (pts / 65.500)^0,6`

| Versión | Idea | Requiere |
|---|---|---|
| A. Clásico equilibrado | Mismos roles con topes: daño = arma + 9.000×f(Fue); habilidad = 2 + 2×f(Ene); combo = golpe × (1,5 + f(Agi)) | Fórmulas en servidor y cliente |
| B. Maestro del combo (recomendada) | El combo escala paso a paso; hitos de stats desbloquean efectos | Además, efectos y lógica de combo |
| C. Tres posturas | El stat dominante define el estilo (Fuerza: golpe; Agilidad: combo; Vitalidad/Energía: resistencia y apoyo) | Además, sistema de posturas |

Los números son puntos de partida sin probar; el daño depende de la vida de los monstruos (tema 2).

---

## 7. Decisiones tomadas

- **2026-12-12: Blade Master 3.0 = versión B (maestro del combo).** Parte de la curva `f(pts) = (pts/65.500)^0,6` (la curva queda aceptada como base salvo que se diga lo contrario).
- **2026-12-12: combo del BM = B3 (3 pasos, el remate elegido cambia el efecto), sin aturdimiento.** Motivo: con un combo cada 1-2 s el rival pasaría aturdido todo el tiempo.
- **2026-12-12: remate con Rageful Blow = quiebre de armadura** (−15 % de defensa en el área por 4 s, no se acumula). Los números son de partida.
- **2026-12-12: buff de vida del BM (Swell Life) = de +60 % a +100 %**, subiendo con la curva de Energía y Vitalidad; sigue siendo de grupo.
- **2026-12-12: Grand Master 3.0 = versión B (cadena elemental)**: tres hechizos de elementos distintos seguidos potencian el tercero, sin aturdir ni frenar.
- **2026-12-12: Barrera del alma = de 35 % a 50 %** de reducción, subiendo con la curva de Energía y Agilidad.
- **2026-12-12: Expansion of Wizardry = de +10 % a +20 % de daño mágico**, con la curva de Energía, solo para el mago. Grand Master cerrado.
- **2026-12-12: High Elf 3.0 = versión B (marca de la cazadora)**: hasta 5 marcas que una habilidad consume para rematar; en la Elf de apoyo curan al grupo. Sin control.
- **2026-12-12: Greater Damage y Greater Defense = de +10 % a +20 %**, con la curva de Energía.
- **2026-12-12: Heal = de 8 % a 15 % de la vida máxima del objetivo** (curva de Energía), una vez cada 2 s por objetivo. High Elf cerrada.
- **2026-12-12: Duel Master 3.0 = 3 estilos** (pedido del usuario): Fuerza (principal + uno de apoyo), Magia (Energía + uno de apoyo) y Mixto (subiendo parejo). Fuerza y Magia usan **Arma encantada** (según el arma equipada) con buff de elemento; el Mixto usa **Filo arcano** al alternar habilidades (§11).
- **2026-12-12: no se agregan esperas (CD) a las habilidades** en el MU normal; el balance supone que lo más común es pegar con una sola (§12).
- **2026-12-12: regla R1**: pegar con una sola habilidad es la base (100 %); hacer bien la mecánica de la clase da cerca de +25 % de daño por segundo (§12).
- **2026-12-12: Arma encantada = E1** (+10 % a +20 % del daño del tipo del arma, con el elemento elegido). Duel Master cerrado.
- **2026-12-12: auto-pota como en el MOBA**: una tecla la enciende y bebe sola hasta que se vuelve a pulsar (§12).
- **2026-12-12: pociones** (§12): que sirvan en PvP y que encender o apagar la auto-pota tenga sentido (cuestan zen); caen en montones chicos y seguidos, y además hay que comprarlas. Se usa P1; los números se ajustan al probar.
- **2026-12-12: Lord Emperor 3.0 = versión C (dos estilos)**: Guerrero (Fuerza + Mando) o Criador (Mando + Vitalidad). Sin mecánica de habilidades nueva.
- **2026-12-12: Increase Critical Damage = CR1** (+10 % a +20 % de daño crítico, curva de Mando y Energía, de grupo). Lord Emperor cerrado.
- **2026-12-12: clases o estilos sin mecánica propia** (DL, DM Fuerza y Magia) se calibran en ~112 % (una clase con mecánica: 100 % pegando fijo, 125 % haciéndolo bien).
- **2026-12-12: Summoner 3.0 = versión B (maldición y castigo)**: los enemigos con una maldición suya reciben +25 % de sus golpes.
- **2026-12-12: maldiciones y buffs de la Summoner = M1** (Weakness e Innovation −10 % a −20 %; Berserker +20 % a +30 % con −10 % de vida; Reflection 10 % a 20 %; Sleep máx. 3 s en PvP, 15 s sin repetir en el mismo rival). Summoner cerrada.
- **2026-12-12: Fist Master 3.0 = versión C (dos estilos)**: Puño (Fuerza + Vitalidad) o Dragón (Fuerza + Energía), a ~112 %.
- **2026-12-12: buffs del Rage Fighter = F1** (vida máxima +10 % a +20 %, se suma al del BM; bloqueo +10 % a +20 %; Ignore Defense 5 % a 10 %). Todas las clases cerradas.
- Confirmado (2026-12-12, §18): paso a 32 bits; stats acumulados entre resets; sin tope total de 131.000.

## 8. Combo del BM (cerrado)

Hoy (`VersionSeasonSix/SkillsInitializer.cs:574-601`): 1º Slash/Cyclone/Lunge/Falling Slash/Uppercut; 2º Twisting Slash/Rageful Blow/Death Stab/Strike of Destruction; 3º (remate) Twisting/Rageful/Death Stab. Ventana de 3 s. El bono es plano.

| Opción | Idea |
|---|---|
| B1 | Los 3 pasos de siempre con daño creciente; los hitos mejoran el remate |
| B2 | El combo crece de 3 a 4 y 5 golpes según los hitos |
| **B3 (elegida)** | 3 pasos; el remate elegido cambia el efecto (Twisting: área y robo de vida; Rageful: quiebre de armadura; Death Stab: ignora defensa a un objetivo) y los hitos lo potencian |

Hitos propuestos: 16.000, 32.000 y 65.500 en cada stat (Fuerza: potencia del remate; Agilidad: ventana y velocidad; Vitalidad: robo de vida y aguante; Energía: área y duración).

### Remate con Rageful Blow (sin aturdir): elegido R1

Regla para los tres remates: como el combo puede repetirse cada ~2 s (estimación; no medido en el MU normal), los efectos **no se acumulan**, solo renuevan su duración, y el robo de vida lleva un tope por golpe.

| Opción | Efecto | A favor | En contra |
|---|---|---|---|
| **R1. Quiebre de armadura (elegida)** | Los enemigos del área quedan con −15 % de defensa por 4 s | Sirve en grupo y contra jefes | Se parece en parte a Death Stab |
| R2. Herida sangrante | Daño repartido en 4 s | Distinto de los otros dos remates | Se desperdicia en mobs que mueren rápido |
| R3. Onda sísmica | Sin efecto extra: más daño y más área | Simple y fácil de equilibrar | Se parece a Twisting |

### Buff de vida del BM (Swell Life): elegida V2

Pedido del usuario (2026-12-12): que aumente la vida «del doble hacia arriba, ojalá 60 %». Decidido: de +60 % a +100 %.

Hoy (código y BD, verificado): `12 % + 1 % por cada 20 de Energía + 1 % por cada 100 de Vitalidad + 1 % por compañero cercano`, tope **+200 %** (vida ×3). Es de grupo. El tope se alcanza con ~3.760 de Energía. El árbol maestro puede sumar algo más (no revisado). Duración 60 s + Energía/180, máx. 180 s.

| Opción | Cómo queda |
|---|---|
| V1. Fijo | +60 % siempre; los stats ya no lo mejoran |
| **V2. De 60 % a 100 % (elegida)** | Parte en +60 % y sube con la curva de Energía y Vitalidad hasta el doble |
| V3. Propio y de grupo | El BM hasta el doble; los compañeros +60 % |

Balance: la vida de los monstruos y su daño (tema 2) se calibran contando el buff; el robo de vida de Twisting lleva tope para no sumar con esto.

## 9. Grand Master 3.0 (Dark Wizard): elegida la versión B

Hoy (`ClassDarkWizard.cs`, `SoulBarrierEffectInitializer`), con 65.500 puntos en el stat:

| Stat | Qué da hoy | Problema |
|---|---|---|
| Energía | Daño mágico Ene/9 a Ene/4 (≈ 7.300 a 16.400), maná 2×Ene, escudo, barrera (+1 % cada 200) | El multiplicador de habilidad es fijo (1) |
| Agilidad | Defensa Agi/4, velocidad de ataque Agi/20 y mágica Agi/10, barrera (+1 % cada 50) | Velocidad mágica llena con 2.000, de ataque con 4.000 |
| Vitalidad | Vida 2×Vit, escudo | Lineal |
| Fuerza | Daño físico, escudo, AG, Nova (+Fue/2) | Casi no sirve fuera de Nova |

Barrera del alma: `10 % + Agi/50 % + Ene/200 %`, tope 70 %. El tope se alcanza solo con 3.000 de Agilidad; lo que se suba después no la mejora.

No hay combo del mago en el juego (solo el Blade Knight tiene definición).

| Versión | Idea | Requiere |
|---|---|---|
| A. Artillero clásico | Mismos roles con la curva `f`: daño = báculo + curva de Ene; Fuerza potencia el área y Nova; la barrera llega al 70 % solo con stats llenos | Fórmulas en servidor y cliente |
| **B. Cadena elemental (elegida)** | A + tres hechizos de elementos distintos seguidos potencian el tercero (fuego: quemadura; hielo: quiebre de resistencia; rayo: salta a más enemigos). Sin aturdir ni frenar | Además, definición de combo y efectos; revisar el cliente |
| C. Mago de batalla | A + la barrera y el maná pasan a ser el centro: parte del daño sale del maná máximo y el maná se gasta al recibir golpes | Fórmulas y ajuste de la barrera |

En las tres: la Fuerza debe servir y la barrera no debe llenarse temprano.

### Barrera del alma: elegida S1

Hoy (código y BD, verificado): reduce el daño `10 % + 1 % por cada 50 de Agilidad + 1 % por cada 200 de Energía`, tope 70 %. Cada golpe recibido gasta 2 % del maná máximo. Se puede dar a un compañero.

| Reducción | Equivale a tener de vida |
|---:|---:|
| 35 % | ×1,54 |
| 50 % | ×2,0 |
| 70 % | ×3,3 |

| Opción | Cómo queda |
|---|---|
| **S1. Pareja con el BM (elegida)** | De 35 % a 50 %, con la curva de Energía y Agilidad |
| S2. Más fuerte | De 30 % a 70 %; el tope solo con stats llenos |
| S3. Propia y de grupo | El mago hasta 60 %; el compañero 40 % |

Se multiplica con el buff de vida del BM. 

### Expansion of Wizardry: elegida E1

Hoy (código): buff propio de 30 min que suma `+1 de daño mágico mínimo por cada 45 de Energía`, tope +100 (se llena con 4.500). El árbol maestro agrega daño máximo y probabilidad de crítico. Frente a un daño base de miles, +100 no se nota.

| Opción | Cómo queda |
|---|---|
| **E1. Porcentaje (elegida)** | De +10 % a +20 % de daño mágico, con la curva de Energía; solo para el mago |
| E2. Fijo | +15 % de daño mágico siempre |
| E3. De grupo | De +8 % a +15 % para todos los que usan magia en el grupo |

## 10. High Elf 3.0: elegida la versión B

Hoy (`ClassFairyElf.cs` y BD, verificado), con 65.500 puntos en el stat:

| Stat | Qué da hoy |
|---|---|
| Agilidad | Daño de arco Agi/7 a Agi/4 (≈ 9.400 a 16.400), defensa, velocidad Agi/50 (llena con 10.000) |
| Fuerza | Daño de arco Fue/14 a Fue/8 (la mitad que Agilidad); cuerpo a cuerpo con Fue+Agi |
| Vitalidad | Vida 2×Vit |
| Energía | Maná y la fuerza de los buffs; no aporta daño al arco |

Buffs y curación (planos, sin tope; se detallan al elegir la versión):

| Habilidad | Fórmula | Con 65.500 de Energía |
|---|---|---:|
| Greater Damage | 3 + Ene/7 de daño | +9.360 |
| Greater Defense | 2 + Ene/8 de defensa | +8.190 |
| Heal | 5 + Ene/5 de vida | 13.105 por uso |

| Versión | Idea | Requiere |
|---|---|---|
| A. Clásica | Arquera o apoyo, como hoy, con la curva `f` y topes | Fórmulas en servidor y cliente |
| **B. Marca de la cazadora (elegida)** | A + los golpes marcan al objetivo (hasta 5 marcas) y una habilidad las consume para rematar; para la Elf de apoyo, las marcas curan al grupo. Sin control | Además, lógica de marcas y efecto visual |
| C. Dos posturas | Arco (daño) o bendición (apoyo), cambiables, cada una con sus bonos | Además, sistema de posturas |

En las tres: la Energía debe aportar algo a la arquera y la Agilidad algo a la de apoyo.

### Greater Damage y Greater Defense: elegida G1

Se pueden dar a cualquier jugador. Con la curva de Energía:

| Opción | Cómo queda |
|---|---|
| **G1. Porcentaje (elegida)** | Daño y defensa de +10 % a +20 % |
| G2. Porcentaje fuerte | Daño y defensa de +15 % a +30 % |
| G3. Mixto | Una parte fija (ayuda a personajes nuevos) más +5 % a +10 % |

Con porcentaje, un personaje de nivel bajo recibe muy poco; hoy una Elf fuerte lo ayuda mucho con el valor fijo.

### Heal: elegida H1

Hoy: `5 + Ene/5` de vida por uso (13.105 con 65.500), sin porcentaje.

| Opción | Cómo queda |
|---|---|
| **H1. Porcentaje con espera (elegida)** | Cura de 8 % a 15 % de la vida máxima del objetivo (curva de Energía), una vez cada 2 s por objetivo |
| H2. Fija con tope | Como hoy, con la curva y un tope en vida |
| H3. Curación en el tiempo | De 15 % a 30 % de la vida repartido en 5 s, sin acumularse |

Una cura porcentual sin espera haría casi inmortal al objetivo.

## 11. Duel Master 3.0 (Magic Gladiator): cerrado (3 estilos, arma encantada E1)

Hoy (`ClassMagicGladiator.cs`): 7 puntos por nivel, multiplicador de habilidad fijo (2), sin combo y sin buffs propios.

| Stat | Qué da hoy (con 65.500) |
|---|---|
| Fuerza | Daño físico Fue/6 a Fue/4 (≈ 10.900 a 16.400) |
| Energía | Daño mágico Ene/9 a Ene/4 (≈ 7.300 a 16.400), **y además** daño físico Ene/12 a Ene/8 (≈ 5.500 a 8.200) |
| Agilidad | Defensa Agi/5, velocidad de ataque Agi/15 (llena con 3.000) y mágica Agi/20 (4.000) |
| Vitalidad | Vida 2×Vit |

Con Fuerza y Energía llenas, el daño físico máximo llega a ≈ 24.500, más que el Blade Knight (≈ 16.400).

| Versión | Idea | Requiere |
|---|---|---|
| A. Híbrido clásico | Espada (Fuerza) o magia (Energía), con la curva `f` y topes | Fórmulas en servidor y cliente |
| B. Filo arcano (recomendada) | A + alternar golpe de espada y hechizo suma cargas (hasta 3); con 3, el siguiente ataque sale potenciado. Sin control | Además, lógica de cargas y efecto visual |
| C. Arma encantada | A + un buff propio que impregna el arma con un elemento (fuego, hielo o rayo) a elección | Además, un buff nuevo |

### Elegido (2026-12-12)

| Estilo | Stats | Mecánica propia |
|---|---|---|
| Fuerza | Fuerza principal + uno de apoyo (Agilidad o Vitalidad) | Arma encantada + elemento |
| Magia | Energía principal + uno de apoyo (Agilidad o Vitalidad) | Arma encantada + elemento |
| Mixto | Subiendo parejo | Filo arcano: al alternar habilidades |

Interpretación presentada al usuario, sin correcciones: el arma manda el tipo de daño que sube (espada = físico, báculo = mágico) y el elemento se elige en el buff; en el Mixto, alternar significa golpe de espada y hechizo.

Habilidades que se usarían pegando fijo, según el daño base del código (sin medir usos por segundo): Flame Strike (140) para Fuerza; Gigantic Storm (110) para Magia.

### Arma encantada: elegida E1

| Opción | Cómo queda |
|---|---|
| **E1 (elegida)** | +10 % a +20 % del daño del tipo del arma, con la curva del stat principal; fuego quema, hielo quiebra resistencia, rayo salta a más enemigos (los mismos elementos del GM) |
| E2 | +5 % a +10 % de daño y efecto de elemento más fuerte |
| E3 | Sin daño extra: solo el efecto del elemento |

Pendiente para Filo arcano (tema 6): con espada los hechizos quedan débiles por no llevar báculo; hay que hacer que el arma del Mixto sirva para los dos.

## 12. Reglas de combate del MU normal (2026-12-12)

### Sin espera entre habilidades: se pegará con una sola

Sin CD, la gente usa la habilidad con más daño por segundo. Afecta a lo ya cerrado que pide usar varias: combo del BM, cadena elemental del GM, marcas de la Elf y Filo arcano. **Elegida: R1.**

| Opción | Cómo queda |
|---|---|
| **R1 (elegida)** | Pegar fijo es la base (100 %). Hacer bien el combo, la cadena, las marcas o el filo da cerca de +25 % más de daño por segundo. Además, las habilidades principales de cada clase rinden parecido y se distinguen por área, alcance o elemento |
| R2 | Las mecánicas saltan solas al pegar fijo (p. ej. cada 4.º golpe sale potenciado) |
| R3 | Repetir la misma habilidad le baja el daño de a poco |

El +25 % es un punto de partida sin probar.

«Hacerlo bien», por clase:

| Clase | Qué hay que hacer para el +25 % |
|---|---|
| BM | Completar el combo de 3 pasos dentro de su ventana |
| GM | Encadenar 3 hechizos de elementos distintos |
| High Elf | Juntar 5 marcas y consumirlas con el remate |
| DM Mixto | Alternar golpe de espada y hechizo |
| DM Fuerza / Magia | Nada: con el arma encantada activa, pegar fijo ya es su 100 % |

Propuesta (sin confirmar): el DM Mixto alternando bien debe quedar parejo con los DM de Fuerza y Magia, no por encima.

### Auto-pota

Hoy solo existe en el MOBA (`MobaBarSlots.cpp`): bebe cada 700 ms si la barra está bajo el 90 %. En el MU normal hay que activarla en el cliente.

Según los valores por defecto del código (no revisé la BD), la poción grande de vida cura **30 % de la vida máxima + 1 % por nivel de la poción**, con 0,5 s de espera. Con auto-pota eso es cerca de 40 % de vida por segundo: casi imposible morir, y el Heal de la Elf deja de importar. En el MOBA pasó y se bajó a ~5 % por segundo.

| Opción | Cómo queda |
|---|---|
| **P1 (elegida, números de partida)** | 1 poción por segundo; la grande cura 10 % contra monstruos y 5 % entre jugadores |
| P2 | Igual que el MOBA: ~5 % por segundo en todo |
| P3 | Sin cambios; los monstruos tendrían que matar de golpe |

### Economía de las pociones (pedido del usuario, 2026-12-12)

Deben servir en PvP, costar algo (que dé para apagar la auto-pota y ahorrar), caer gratis en poca cantidad y con buena frecuencia, y aun así obligar a comprar a veces. Ni regaladas ni tan caras que nadie las compre.

| Punto | Propuesta (se ajusta al probar) |
|---|---|
| Curación por segundo | Grande: 10 % contra monstruos, 5 % entre jugadores (en un duelo de 20 s, beber equivale a tener el doble de vida) |
| Cuándo bebe | Con la vida bajo 70 % (elegible: 50 / 70 / 90). En el MOBA es 90 % |
| Drop | Montones de 5; cubre cerca de 2/3 de lo que se gasta farmeando |
| Precio | 100 grandes = lo que se junta en unos 5 minutos de farmeo |
| Pila | Subir el máximo (hoy 3 en `Potions.cs`) y revisar el cliente |

Hoy: precio base de la grande 1.500 de zen por unidad (`ItemPriceCalculator.cs:130`). El zen por hora se define en el tema 8, así que el precio final sale de ahí.

## 13. Aviso: con stats acumulados los estilos desaparecen

Si los stats se conservan entre resets, los 4 llegan a 65.500 (DM en el reset ~94; clases de 5 puntos en el ~132) y todos los personajes quedan iguales. Propuesta (sin decidir): **tope total de 131.000 puntos** (dos stats llenos). Calza con los estilos del MG: principal + apoyo (65.500 + 65.500) o parejo (32.750 en los cuatro). Se decide junto con «stats acumulados» (tema 3).

## 14. Lord Emperor 3.0 (Dark Lord): cerrado (versión C, CR1)

Hoy (`ClassDarkLord.cs` y código de habilidades), con 65.500 puntos en el stat; 7 puntos por nivel:

| Stat | Qué da hoy |
|---|---|
| Fuerza | Daño físico Fue/7 a Fue/5 (≈ 9.400 a 13.100) |
| Energía | Daño físico Ene/14 a Ene/10 (≈ 4.700 a 6.600), maná y **multiplicador de habilidad 2 + Ene/2000 (≈ ×35)** |
| Agilidad | Defensa Agi/7, velocidad Agi/10 (llena con 2.000) |
| Vitalidad | Vida 2×Vit |
| Mando | Daño del Dark Raven Mando/8 a Mando/4 (≈ 8.200 a 16.400) + 15 por nivel del cuervo; Fenrir, gremio |

- **Dark Horse:** reduce el daño recibido 15 % + 0,5 % por nivel del caballo; habilidad Earthshake.
- **Increase Critical Damage** (de grupo): +Ene/30 + Mando/25 de daño crítico (≈ +4.800), 60 s + Ene/10 s, máx. 180 s.
- **Summon:** trae al grupo.
- El cuervo tiene órdenes de ataque; el DL no tiene una mecánica de habilidades como el combo del BM.

### Versión (R1 pide una mecánica que dé cerca de +25 %)

| Versión | Idea | Requiere |
|---|---|---|
| A. Señor clásico | Mismos roles con la curva `f` y topes; sin mecánica nueva | Fórmulas en servidor y cliente |
| B. Orden de asalto | A + los golpes llenan una barra de mando; llena, una tecla ordena al cuervo (y al caballo) un golpe conjunto | Además, barra, tecla y efecto |
| **C. Dos estilos (elegida)** | Guerrero (Fuerza + Mando) o Criador (Mando + Vitalidad: las mascotas pegan más y él aguanta) | Además, sistema de estilos |

### Increase Critical Damage

| Opción | Cómo queda |
|---|---|
| **CR1 (elegida)** | +10 % a +20 % de daño crítico, con la curva de Mando y Energía; de grupo |
| CR2 | +5 % a +10 % de probabilidad de crítico; de grupo |
| CR3 | Como hoy (valor fijo), con la curva y un tope |

En cualquiera: el multiplicador ×35 de la Energía hay que bajarlo, o la Energía pesa más que el Mando.

Al calibrar el Criador: casi no lleva Fuerza, así que su daño tiene que venir sobre todo del cuervo y del caballo.

**Decidido:** las clases o estilos sin mecánica propia (DL, DM Fuerza y Magia) se calibran en un punto medio, cerca de 112 % (BM o GM: 100 % pegando fijo, 125 % haciéndolo bien).

## 15. Dimension Master 3.0 (Summoner): cerrado (versión B, M1)

Hoy (`ClassSummoner.cs` y efectos en `Initialization/Skills`), 5 puntos por nivel:

| Stat | Qué da hoy (con 65.500) |
|---|---|
| Energía | Daño mágico y de maldición Ene/9 a Ene/4 (≈ 7.300 a 16.400), maná; fuerza de buffs y maldiciones |
| Agilidad | Defensa Agi/3, velocidad Agi/20 |
| Vitalidad | Vida 2×Vit |
| Fuerza | Daño físico (con Agilidad); casi no sirve a una maga |

Buffs y maldiciones (todas llegan a su tope con ~4.000 de Energía o menos):

| Habilidad | Hoy, con Energía alta (PvP / PvM) |
|---|---|
| Sleep | Duerme hasta 10 / 20 s, probabilidad sobre 100 %; se despierta al recibir un golpe |
| Weakness | Daño físico −46 % / −73 % |
| Innovation | Defensa −48 % / −64 % |
| Damage Reflection | Devuelve 60 % del daño |
| Berserker (propio) | Hasta el doble de daño de sus stats, −10 % de vida y defensa |

Sin esperas, Sleep → golpe → Sleep puede dejar a un jugador sin actuar.

### Versión

| Versión | Idea | Requiere |
|---|---|---|
| A. Clásica | Curva `f` y topes, sin mecánica; se calibra en 112 % | Fórmulas en servidor y cliente |
| **B. Maldición y castigo (elegida)** | Los enemigos con una maldición suya reciben +25 % de sus golpes (R1: maldecir y después pegar fijo) | Además, la condición de daño |
| C. Dos estilos | Tormenta (Energía + Agilidad, daño) o Bruja (Energía + Vitalidad, maldiciones más fuertes y aguante) | Además, sistema de estilos |

### Buffs y maldiciones

| Opción | Cómo queda |
|---|---|
| **M1 (elegida)** | Weakness e Innovation −10 % a −20 %; Berserker +20 % a +30 % de daño con −10 % de vida; Reflection 10 % a 20 %; Sleep máx. 3 s en PvP y 15 s sin poder volver a dormir al mismo |
| M2 | Maldiciones −20 % a −30 %; Sleep igual que M1 |
| M3 | Como hoy y arreglar solo Sleep |

## 16. Fist Master 3.0 (Rage Fighter): cerrado (versión C, F1)

Hoy (`ClassRageFighter.cs`, `SkillsInitializer.cs` y efectos), 7 puntos por nivel, con 65.500 en el stat:

| Stat | Qué da hoy |
|---|---|
| Fuerza | Daño físico Fue/7 a Fue/5 (≈ 9.400 a 13.100) |
| Vitalidad | Vida 2×Vit, daño Vit/15 a Vit/12, y multiplica los golpes de puño (Killing Blow, Beast Uppercut, Chain Drive, Charge, Phoenix Shot) ≈ ×66 |
| Energía | Multiplica las habilidades de dragón (Dragon Roar, Dragon Slasher) ≈ ×66 |
| Agilidad | Defensa Agi/8, velocidad Agi/9 (llena con 1.800), algo de Dark Side |

| Buff | Hoy |
|---|---|
| Increase Health (grupo) | +Vitalidad hasta +200 (≈ 400 de vida): no se nota |
| Increase Block (grupo) | Hasta +100 de índice de defensa: casi no se nota |
| Ignore Defense (propio) | Hasta 10 % de probabilidad de ignorar la defensa |

### Versión

| Versión | Idea | Requiere |
|---|---|---|
| A. Clásica | Curva `f` y topes, sin mecánica; 112 % | Fórmulas en servidor y cliente |
| B. Furia | A + los golpes cargan furia; llena, la siguiente habilidad sale potenciada (R1) | Además, barra y efecto |
| **C. Dos estilos (elegida)** | Puño (Fuerza + Vitalidad, resistente) o Dragón (Fuerza + Energía, área); 112 % | Además, ajustar multiplicadores |

### Buffs

| Opción | Cómo queda |
|---|---|
| **F1 (elegida)** | Vida máxima +10 % a +20 % (grupo, se suma al del BM); índice de defensa +10 % a +20 % (grupo); Ignore Defense 5 % a 10 % |
| F2 | Vida +20 % a +30 %, sin sumarse con el del BM |
| F3 | Como hoy (valores fijos), con la curva y topes más altos |

En cualquiera: los multiplicadores ×66 hay que bajarlos.

## 17. Tema 1: lo general (opciones presentadas el 2026-12-12, sin decidir)

### Datos verificados en el código (sin medir en juego)

- Reset desactivado; configurado con `ResetStats = true`, 1.500 puntos × nº de reset y reemplazo de los puntos sin gastar.
- No hay tope por stat (`MaximumValue` vacío) ni código para un tope total (`IncreaseStatsAction.cs` solo recorta por stat).
- Con tope total de 131.000 y 5 puntos por nivel, los puntos se completan en el **reset 66** (7 puntos: reset 47). Quedan más de 900 resets sin puntos (afecta al tema 3).
- Cliente en 16 bits: stats, bonos, puntos sin repartir, daño y defensa de la ventana. El servidor manda stats y puntos en 16 bits en `CharacterInformationExtended` (puntos también en `CharacterLevelUpdateExtended`); `BaseStatsExtended` ya usa 32. Cerca de 180 usos en 19 archivos del cliente.
- Con tope 65.500 por stat, lo que de verdad se puede pasar de 65.535 es: puntos sin repartir y stat + bonos.
- DK con todo en 65.500: daño base 10.900-16.400, multiplicador ×67,5, ≈ 900.000 por golpe (Dark Iron Knight: 265.000 de vida, 860 de defensa; Selupan: 4.800.000). Con Fuerza y Agilidad (sin Energía): ≈ 26.000 por golpe.
- El arma más fuerte aporta cientos (Bone Blade +15 ≈ 190-200): 1-2 % del daño base.
- La defensa final es la mitad de la base (`DefenseFinal = 0,5 × DefenseBase`): el DK lleno tiene ≈ 10.900, no los 21.800 de la §2.

### Opciones

| Tema | A | B | C |
|---|---|---|---|
| 1. Stats entre resets | **Acumulan, tope 131.000 (65.500 por stat), con redistribución pagando zen (recomendada)** | Los puntos de nivel se pierden al resetear; cada reset deja 131 permanentes (131.000 en el reset 1.000) | Acumulan sin tope total (todos terminan iguales) |
| 2. Cliente | **Todo a 32 bits (recomendada)** | Solo puntos sin repartir y stat + bonos | Seguir en 16 bits, tope 65.000 y bonos limitados |
| 3a. Tiempo de muerte (mob / jefe en grupo de 5 / jugador) | 1 s / 2 min / 5 s | **2-3 s / 5 min / 10-15 s (recomendada)** | 5 s / 10 min / 25 s |
| 3b. Peso ítems vs stats | Stats 70 / ítems 30 | **50 / 50 (recomendada)** | Stats 30 / ítems 70 |
| 3c. Velocidad | **Tope 200: Agilidad hasta 120, ítems y buffs el resto (recomendada)** | Subir a 300 si las animaciones aguantan | Tope 150 |

## 18. Tema 1: lo general (decidido por el usuario el 2026-12-12)

Reemplaza lo propuesto en §13 y §17 donde difiera.

- **Cliente y servidor a 32 bits.** Los stats deben poder pasar el máximo actual.
- **No hay tope total de 131.000.** Un personaje está full cuando **todos** sus stats llegan a 65.000 o más. Todo stat cuenta y sirve.
- **Cada punto debe añadir algo real**, en cualquier stat (fuerza, agilidad, vitalidad, energía, mando) y en cualquier clase, hasta el último.
- **Hay reset y los puntos se conservan.**
- **Mobs:** cada vez más fáciles de matar al avanzar en resets (no necesitan un tiempo objetivo fijo).
- **Jefes:** la opción media (~5 min en grupo de 5).
- **Otro jugador:** 12-18 s (puede ser 10-20 s en algunos niveles o resets).
- **Peso ítems / stats: 50 / 50.** En el MU normal se venderán **sets full y VIP** para acelerar EXP y drop (tenerlo presente en el tema 6 y en PvP).
- **Velocidad de ataque:** el usuario delega el diseño. Condiciones: sirve en todos los niveles, escala con los stats hasta el último punto, sin fallos visuales, **sin bajar el tope de 200** y sin que se vea lenta (lenta se ve mal la habilidad y la animación). Consecuencia: para que los puntos cuenten hasta el último, un personaje con pocos miles de Agilidad ya no llegará a 200 como hoy. Se diseña con las fórmulas: un piso alto de base, la Agilidad sube con la curva hasta el último punto, ítems y buffs en un cupo aparte para que la suma no pase el tope; probar las animaciones habilidad por habilidad.

## 19. Paso a 32 bits: hecho el 2026-12-12

- Stats, puntos sin repartir, daño y defensa van en 32 bits en el cliente (`mu-main`, rama `moba-camera`) y en los paquetes `CharacterInformationExtended` (104 bytes) y `CharacterLevelUpdateExtended` (34 bytes).
- **Cliente y servidor cambian juntos:** un cliente anterior a este cambio no lee bien al personaje.
- `tools/gen_wire_sizes.py` (cliente) guarda el tamaño propio del paquete, porque el paquete NuGet sigue con 92 bytes.
- `/set` (GM) admite valores sobre 65.535.
- Probado en juego con un Dark Knight: Fuerza 70.000 y 100.000 puntos se ven bien y sumar un punto da 70.001. No se probaron subir de nivel, resetear ni los sets antiguos con stats altos.
- No hay todavía tope por stat (`MaximumValue` vacío): se fija junto con las fórmulas.

## 20. Velocidad de ataque (decidida por el usuario y aplicada el 2026-12-12)

Reemplaza la nota de velocidad de §18. El personaje nuevo parte en 1.

| Tramo de Agilidad | Velocidad por Agilidad |
|---|---|
| Hasta 3.000 | Sube pareja de 1 a 124 |
| De 3.000 a 65.500 | `100 + 60 × (Agilidad / 65.500)^0,3` (124 a 160) |

| Agilidad | base | 1.000 | 2.000 | 3.000 | 16.000 | 33.000 | 65.500 |
|---|---:|---:|---:|---:|---:|---:|---:|
| Nueva | 1 | 41 | 83 | 124 | 139 | 149 | 160 |
| Hoy (Agilidad / 15, DK) | 1 | 66 | 133 | 200 | 200 | 200 | 200 |

- Armas, ítems y buffs suman **hasta 40** para llegar a 200 (se ajusta en el tema de ítems).
- Bajo 3.000 de Agilidad queda más lento que hoy; revisar al probar.
- Propuesto y sin confirmar: la misma tabla para todas las clases (y para la velocidad mágica).
- El MOBA usa su propia velocidad y no cambia.

**Aplicada en el servidor** (`src/GameLogic/NormalAttackSpeed.cs`, pruebas en `NormalAttackSpeedTests.cs`): misma tabla para todas las clases, para la velocidad de ataque y la mágica; armas, ítems y buffs (`AttackSpeedAny`) suman hasta 40. Probado en juego con un Dark Knight y su arma (+20): 3.000 de Agilidad muestra 144 y 65.500 muestra 180. El usuario decidió dejarla así (2026-12-12).

## 21. Tema 1: fórmulas de stats (decidido el 2026-12-12: la opción A en los cinco puntos)

Base ya aceptada (§7): `f(pts) = (pts / 65.500)^0,6`. Con 2.000 puntos da 12 % del máximo, con 16.000 el 43 %, con 33.000 el 66 %. Los últimos puntos suman poco (≈0,001 % del máximo cada uno), pero nunca cero.

### Lo que hoy deja de sumar (leído en el código, sin medir en juego)

- **Defensa plana** (`AttackableExtensions.cs`, se resta al golpe): un DK con 16.000 de Agilidad recibe solo el daño mínimo (nivel del monstruo / 10) de un Dark Iron Knight (2.601).
- **Esquivar:** con 7.400 de Agilidad ese mismo monstruo acierta el 3 % y además pega al 30 % (`Overrates`).
- **Daño:** el multiplicador de la habilidad (Energía) multiplica al daño de la Fuerza: ≈900.000 por golpe con el DK lleno (§17).
- **Buffs con tope bajo:** Barrera del alma al máximo (70 %) con 3.000 de Agilidad; Swell Life con ≈3.800 de Energía; Innovation y Weakness con ≈4.000. Lo ya elegido por clase («con la curva») lo corrige; duración y probabilidad deben seguir la misma regla.
- **Stats casi muertos:** la Fuerza de las clases mágicas.

### Opciones

| Punto | A (recomendada) | B | C |
|---|---|---|---|
| 1. Daño | El stat principal pone el daño; el segundo lo sube hasta ×2; ambos con `f` | Todo se suma, sin multiplicar | Como hoy, con números más chicos |
| 2. Defensa | Reduce un porcentaje según `f`, hasta un máximo (partida: 60 % con stats e ítems llenos) | `defensa / (defensa + K del nivel del atacante)` | Dejar la resta y subir el daño de los monstruos (tema 2) |
| 3. Esquivar y acertar | Esquivar hasta 30 %; acertar de 85 % a 100 %; ambos con `f` | Sin esquiva por stats (solo ítems y buffs) | Como hoy, con monstruos reescalados |
| 4. Stats poco útiles | Cada stat tiene un efecto propio en cada clase (p. ej. Fuerza en magos: ignorar parte de la defensa) | Los stats ajenos a la clase dan un poco de daño extra | Los stats ajenos dan vida y escudo |
| 5. Tope por stat | 65.500 (coincide con la tabla de velocidad) | 65.000 | Sin tope: sobre 65.500 la curva sigue (la velocidad no) |

Puntos para llenar todo con ≈2.000 por reset (5 por nivel) o ≈2.800 (7): DK/DW/Elf/Summoner ≈131 resets, MG/RF ≈94, DL (5 stats) ≈117.

Los valores absolutos (daño y vida máximos) se calibran con los monstruos (tema 2) y los ítems (tema 6): jefe ≈5 min en grupo de 5, duelo 12-18 s, ítems/stats 50/50.

## 22. Tema 1: qué hace cada stat en cada clase (aprobada el 2026-12-12)

Desarrolla la §21. Los números son de partida y se prueban.

**Igual para todas las clases:**

| Stat | Qué da |
|---|---|
| Agilidad | Velocidad (§20), defensa (hasta 30 %; los ítems ponen otro 30 %), esquivar (hasta 30 %), acertar (85 % a 100 %) |
| Vitalidad | Vida |
| Energía | Maná y la fuerza de los buffs ya elegidos |

**Daño:** `daño del stat principal × f(principal) × (1 + f(segundo))`, más el arma (50/50 con los stats, tema 6).

| Clase o estilo | Principal | Segundo (hasta ×2) | Además |
|---|---|---|---|
| Blade Master | Fuerza | Energía | La Agilidad sube el combo |
| Grand Master | Energía | Agilidad | La Fuerza ignora hasta 25 % de la defensa |
| High Elf arquera | Agilidad | Fuerza | La Energía sube buffs y cura |
| High Elf de apoyo | Energía (buffs y cura) | Agilidad | La Fuerza suma daño de flecha |
| Duel Master Fuerza | Fuerza | Agilidad | La Energía sube el arma encantada |
| Duel Master Magia | Energía | Agilidad | La Fuerza sube el daño físico y el arma encantada |
| Duel Master Mixto | Fuerza y Energía, a medias | Agilidad | Filo arcano |
| Lord Emperor Guerrero | Fuerza | Mando | La Energía sube el daño crítico |
| Lord Emperor Criador | Mando (mascotas) | Vitalidad | La Fuerza sube el golpe propio |
| Dimension Master | Energía | Agilidad | La Fuerza ignora hasta 25 % de la defensa |
| Fist Master Puño | Fuerza | Vitalidad | La Energía sube los golpes de dragón |
| Fist Master Dragón | Fuerza | Energía | La Vitalidad sube los golpes de puño |

**Decidido:** el segundo stat de Grand Master y Dimension Master es la Agilidad (opción A); la Fuerza ignora defensa.

## 23. Tema 2: monstruos (opciones presentadas el 2026-12-12; decisiones al final)

### Hoy (datos de inicialización del código, sin revisar la base de datos)

- Los monstruos van del nivel 2 al **148** (Dark Iron Knight: 265.000 de vida, 860 de defensa). El personaje llega a 400 y Raklion pide nivel 280, Swamp 400.
- Jefes: Selupan 4.800.000 de vida.
- La defensa del monstruo se resta antes del multiplicador: un DK nivel 400 sin resets casi no dañaría a un Dark Iron Knight (cuenta, no probado).

### Opciones

| Punto | A (recomendada) | B | C |
|---|---|---|---|
| 1. Cuánto cuesta matar un mob (sin resets, en su mapa) | ≈3 s | 1-2 s | 6-8 s |
| 2. Peligro (quieto en un spot de 8, sin poción) | Mueres en ≈30 s (≈1 poción cada 3 s) | ≈60 s | ≈15 s |
| 3. Niveles 150 a 400 | La fuerza sale de una fórmula por tramo 1-400; cada mapa tiene su tramo, con los mismos modelos | Dejar lo de hoy hasta 148 y agregar versiones élite arriba | Ajustar monstruo por monstruo |
| 4. Resets | Mismos monstruos para todos (cada reset los hace más fáciles) + zonas élite desde 30, 70 y 110 resets | Sin zonas élite | Los monstruos suben con tus resets |
| 5. Jefes (≈5 min, grupo de 5) | 3 rangos de jefes: 0, 40 y 100 resets | Un solo rango, para personajes llenos | La vida del jefe se ajusta a quienes pegan |

El número de nivel del monstruo (EXP y drop) se decide en los temas 4 y 6. Con los puntos elegidos se calcula la tabla de vida, daño y defensa.

### Decidido por el usuario (2026-12-12)

- **Ritmo:** lento pero posible en niveles bajos; cada nivel y cada reset facilita los monstruos anteriores; desde el reset ~10 cazar es fácil y la mayoría deja al personaje AFK.
- **Niveles 150-400:** no importa que no haya monstruos de más nivel; valen las dos vías (ponerles nivel o solo cambiar stats). **Se toma la segunda** (recomendación): el número de nivel decide los objetos que caen (ventana de 12 niveles, `DefaultDropGenerator.cs`; hay objetos hasta ≈147) y la EXP.
- **Mapas altos:** con el nivel se puede entrar, pero sin reset matar no es fácil.
- **Zonas élite** para caza avanzada: hay que configurarlas. El AFK se ve en el tema 12 (ya hay código en `GameLogic/MuHelper` y `GameLogic/Offline`, sin probar).
- **Jefes:** se programan uno a uno; solo, grupo de 3 o 5 y cacería con PvP entre varios grupos; atractivos para su nivel, con buena EXP, zen e ítems según el jefe y el momento.

Tiempos objetivo para matar un monstruo (punto de partida):

| Monstruo | Sin reset | 1 reset | 2 resets | 10 resets |
|---|---|---|---|---|
| Lorencia, personaje de nivel bajo | 3 s | 1 s | <1 s | un golpe |
| Mapa medio, en su nivel | 3 s | 2 s | 1,5 s | <1 s |
| Mapa alto, nivel 400 | 8 s | 6 s | 5 s | 2 s |

**Peligro (punto 2): A**, decidido el 2026-12-12: quieto entre 8 monstruos sin poción se aguantan ≈30 s, y ≈15 s en mapas altos sin reset.

## 24. Tema 2: jefes (propuesta, sin aprobar)

Hoy no hay mecánicas de jefe: son monstruos grandes con la inteligencia básica. El MOBA tiene habilidades de jungla (`PlugIns/Moba/MobaJungleSkills.cs`) que pueden servir de base.

| # | Jefe (mapa) | Modo | Para | Mecánica |
|---|---|---|---|---|
| 1 | Reina de Hielo (Devias) | Solo | Nivel 30-80 | Anillos de hielo que hay que esquivar |
| 2 | Balrog (Lost Tower) | Solo | Nivel 80-200 | Zonas de fuego en el suelo |
| 3 | Hydra (Atlans) | Solo | Nivel 200-350 | Ráfagas en línea |
| 4 | Zaikan (Tarkan) | Grupo de 3 | Nivel 350 a 1 reset | Llama ayudantes |
| 5 | Hell Maine (Aida) | Grupo de 3 | 2-10 resets | Embiste al más lejano |
| 6 | Fénix Oscuro (Icarus) | Grupo de 5 | 10-40 resets | Bombardea zonas; 2 fases |
| 7 | Selupan (Raklion) | Grupo de 5 | 40+ resets | Veneno y huevos; 3 fases |
| 8 | Dragón Rojo (invasión en Lorencia/Noria/Devias) | PvP | 1-10 resets | Cambia de lugar |
| 9 | Erohim (Land of Trials) | PvP | 30-70 resets | Protectores que se reactivan |
| 10 | Kundun (Kalima) | PvP | 100+ resets | Todo lo anterior, por fases |

Duración: solo 2-3 min, grupo de 3 ≈4 min, grupo de 5 ≈5 min, PvP 5-8 min. Reaparición: solo cada 30 min, grupo cada 1-2 h, PvP a horas fijas con aviso.

Premio medido en minutos de caza del propio rango (así escala solo): solo 10 min de EXP y zen + 1 ítem del tramo; grupo de 3: 20 min + opción de excelente; grupo de 5: 30 min + joyas; PvP: 60 min al grupo ganador + ítem raro.

Orden de programación recomendado: Reina de Hielo (prueba del sistema), Fénix Oscuro, Dragón Rojo y después el resto.

**Dudas abiertas:** premio PvP (A: grupo con más daño, y una parte chica a quien haga ≥10 %; B: último golpe; C: según daño) y PK junto al jefe (A: pelea libre sin castigo; B: reglas normales de PK; C: solo gremios en guerra).

## 25. Tema 2: premios de jefes, reparto y Baúl (2026-12-12)

### Decidido por el usuario

- El premio se ve **jefe por jefe**; puede ser cualquier cosa (buffs, EXP x2 por tiempo, joyas, ítems, etc.). Debe dar ganas de esperar a ese jefe y convivir con los eventos (Blood Castle, Devil Square, etc.).
- Reparto en jefes PvP: **mezcla** de grupo con más daño, último golpe y daño causado. Se puede ir solo, haya o no pelea, y el solitario tiene premio.
- Los premios van a un **Baúl** que siempre tiene espacio; el jugador los adquiere al pasarlos al inventario.
- Junto al jefe: **pelea libre sin castigo** (A).

### Propuesta: un premio propio por jefe (sin aprobar)

Todos dan además la base (EXP, zen, joyas o ítems según su rango).

| Jefe | Premio propio |
|---|---|
| Reina de Hielo | Mascota por 1 día (Demonio o Espíritu guardián) |
| Balrog | Entrada lista para Blood Castle o Devil Square |
| Hydra | Mapa del tesoro: sala privada con cofres |
| Zaikan | Talismán de la suerte (más éxito en la Chaos Machine) |
| Hell Maine | Frutas de stats (puntos permanentes) |
| Fénix Oscuro | Fragmentos de alas |
| Selupan | Amuleto protector: el ítem no se rompe al fallar la mejora |
| Dragón Rojo | Título y aura visibles por 3 días |
| Erohim | Bendición de gremio: EXP y drop para todos sus miembros por 2 h |
| Kundun | Bendición del servidor: +20 % EXP y drop para todos por 1 h, anunciando al ganador |

### Propuesta: reparto del botín

60 % según daño, 20 % extra al grupo con más daño, 10 % al último golpe y 10 % de participación en partes iguales. El daño se suma por grupo y se reparte por igual dentro del grupo (para que la Elf de apoyo reciba); un solitario es un grupo de uno. Mínimo 2 % del daño para cobrar. El premio propio, que no se divide, se sortea con más opción cuanto más daño.

### Baúl: decidido B, por cuenta (2026-12-12)

Las otras opciones eran por personaje o mixto. Reparto y premios: el usuario está de acuerdo, pero se revisa jefe por jefe (zen, joyas, buffs y premio propio).

### Referencia del código (sin probar en juego)

PK normal: 1 h de marca por muerte; desde la primera etapa atacan los guardias, no se entra a eventos y se pierde más EXP al morir; no hay castigo en defensa propia, contra un PK ni entre gremios rivales (`Player.cs`, ~1455). Eventos por defecto: Chaos Castle cada 1 h, Blood Castle cada 2 h, Devil Square cada 4 h. No hay ventana de Baúl de premios: es nueva (servidor y cliente).

## 26. PK libre y jefe 1 (2026-12-12)

### Decidido: PK libre, la única consecuencia es el zen

El PK roba zen al matar y pierde zen si lo matan. Puede entrar a eventos, usar /move e ir a cualquier parte. En eventos también se aplica el zen si lo mata otro jugador. Hay que quitar lo de hoy: guardias que atacan, bloqueo de eventos, pérdida extra de EXP y bloqueo de duelos.

Falta cuánto zen: A) la víctima pierde 3 % del zen que lleva, 10 % si es PK; el del almacén está a salvo (recomendada); B) 5 % para todos; C) A más recompensa acumulada por la cabeza del PK.

### Cosméticos en el MOBA

Preguntó si el título y el aura se podrían cobrar en el MOBA. Recomendación: vender allí otros diseños (solo aspecto) y dejar el del jefe exclusivo. Ver la propuesta del 2026-11-01 en `GAMEDESIGN.md`.

### Mascotas que existen (`VersionSeasonSix/Items/Pets.cs`)

Ángel guardián (−20 % daño recibido, +50 vida), Diablillo (+30 % daño), Demon (+40 % daño, +10 velocidad), Espíritu guardián (−30 % daño recibido, +50 vida), Panda (+50 % EXP, +50 defensa), Unicornio (+50 % zen, +50 defensa), Skeleton (+20 % daño, +10 velocidad, +30 % EXP), Rudolf (sin bono). Monturas: Uniria, Dinorant, Fenrir; Dark Horse y Dark Raven (solo DL). La duración por tiempo no está revisada: habría que comprobarla o programarla.

### Jefe 1: Reina de Hielo (propuesta, sin aprobar)

Hoy «Ice Queen» es un monstruo común (nivel 52, 4.000 de vida, 75 en Devias, reaparece a los 50 s): el jefe es una versión nueva y única. Pelea ≈2 min, reaparece cada 30 min, anillos de hielo. Solo pueden herirlo y pelear en su zona los personajes de nivel 30-80 sin reset (excepción al PK libre, sin aprobar). EXP: 10 min de caza.

| Versión | Zen | Joyas | Buff 30 min | Premio propio (1 día) |
|---|---|---|---|---|
| A, subir rápido (recomendada) | 100.000 | 1 Bless o Soul | EXP +50 % | Panda |
| B, pelear | 100.000 | 1 Soul y 1 Chaos | Daño +10 % | Demon |
| C, juntar | 200.000 | 1 Chaos | Zen x2 | Unicornio |

Zen de referencia según el código: un monstruo de nivel ≈50 suelta ≈1.600 de zen la mitad de las veces, unos 100.000 en 10 min.

## 27. Reglas de PK y jefe 1 (2026-12-12)

### Decidido por el usuario

- PK activo: **+2 % de EXP** e icono arriba, como el de los buffs. Todos los números deben ser configurables.
- Zen que se lleva el que mata: **3 %** a un jugador normal; **6 %** a un PK; **10 %** si un PK mata a un PK (interpretación por confirmar).
- El PK solo puede matar **hasta cierto punto más débil** que él; hacia arriba no hay tope.
- Mascota de premio: **al azar entre todas**; todas las mascotas se podrán usar a la vez, como en el MOBA.
- Zen de premio de un jefe: **3 veces** el farmeo promedio de 10 minutos.

### Recomendado, sin aprobar

- Medida de fuerza: avance = resets × 400 + nivel. Solo se puede atacar primero a quien tenga al menos **70 %** del avance propio (no depende de la clase).
- Protecciones: (1) defensa propia contra un más débil que ataca; (2) para una víctima PK el porcentaje cuenta inventario **y** almacén; (3) el mismo atacante no vuelve a cobrar de la misma víctima en 30 min y hay 10 s de protección al revivir.
- Mascotas: (A, recomendada) todas a la vez con bonos reducidos como en el MOBA (`MobaPets.cs`); (B) de cada bono solo el mejor; (C) sumadas completas (≈ +118 % de daño y −44 % de daño recibido).
- Reina de Hielo: 300.000 de zen (estimado, falta medirlo), EXP de 30 min de caza, 1 Bless o Soul, EXP +50 % 30 min, 1 mascota con bono al azar por 1 día; solo la hieren personajes de nivel 30-80 sin reset.

## 28. Zen escondido y salas de jefe por rango (2026-12-12)

### Decidido por el usuario: zen guardado

El PK también pierde del almacén y del Baúl, a la mitad (se tomó «almacén o baúl» como los dos, por confirmar):

| Caso | Inventario | Almacén y Baúl |
|---|---|---|
| Muere un jugador normal | 3 % | nada |
| Un jugador normal mata a un PK | 6 % | 3 % |
| Un PK mata a un PK | 10 % | 5 % |

El límite del 70 % de avance y las mascotas en A (§27) no se objetaron.

### Pedido del usuario

Que quien ya subió pueda seguir cazando el jefe con premio acorde: que cada uno vea el jefe de su realidad (nivel y reset), sin romper el PvP por rango.

### Aprobado el 2026-12-12: A, con los 6 rangos

- **A, recomendada: salas por rango.** Copias de la zona del jefe; al entrar se asigna la sala según el personaje, sin elegir. Es el mecanismo de los eventos (`MiniGameMapKey`: mapa, nivel, dueño).
- B: un mismo lugar y cada uno ve solo lo de su rango (mucho más difícil: visibilidad, áreas).
- C: un solo jefe que se ajusta a quienes le pegan (el fuerte le quita el premio al débil).

Rangos de partida (configurables): nivel 30-200 sin reset; 201-400 sin reset; 1-5 resets; 6-20; 21-60; 61 o más. Cada sala ajusta la fuerza del jefe y el premio (zen = 3 veces 10 min de caza de ese rango). Un premio por cuenta por aparición (el Baúl es por cuenta). Los 10 jefes sirven para todos los rangos y se turnan: uno cada 30 min, cada jefe vuelve cada 5 h.

## 29. Jefe 2: Balrog (aprobado el 2026-12-12: A en los tres puntos)

Jefe 1 (Reina de Hielo) queda como en §27, con las salas de la §28 en lugar del límite de nivel.

Hoy el Balrog es nivel 66, 9.000 de vida, hay 2 en Lost Tower y reaparecen a los 150 s. El jefe es una versión nueva, para jugar solo en cada sala, ≈3 min. Zen (3 veces 10 min de caza) y EXP (30 min) salen solos según el rango.

1. **Joyas por sala (vale para todos los jefes), bote total:** A) salas 1-2: 1; 3-4: 2; 5-6: 3 (recomendada); B) siempre 1, de mejor tipo en las salas altas; C) 1 cada 3 participantes.
2. **Mecánica:** A) fuego que queda en el suelo y va quitando espacio (recomendada); B) llama ayudantes que explotan; C) cada cuarto de vida pega más rápido.
3. **Premio propio:** A) 1 entrada comodín, Blood Castle o Devil Square a elegir, que sirve para el nivel que se tenga al usarla, más daño +10 % 30 min (recomendada); B) 1 entrada de cada evento; C) 1 entrada comodín más EXP +50 % en ese evento.

Hoy las entradas son ítems con nivel fijo: la comodín hay que programarla.


## 30. Cómo funcionan las salas de jefe (los dos puntos decididos el 2026-12-12)

Desarrolla el «A» de la §28. Leído en el código (`MiniGames/`), sin probar en juego.

- La sala es una **copia del mapa**, el mismo mecanismo de Devil Square y Blood Castle. El cliente carga el mismo mapa: se ve igual.
- El mapa normal **no cambia**: quien está cazando sigue igual y los 2 Balrog comunes siguen. El jefe solo nace dentro de la copia.
- La copia se crea cuando entra el primero de ese rango; si nadie entra, no existe. Los jugadores de distintas salas no se ven.
- Hay que programar: que la copia salga sin los monstruos normales, con el jefe, la entrada y la asignación por rango.
- Propuesto: al morir se sale a la zona segura y se puede volver mientras el jefe viva, conservando el daño hecho.

**Punto 1, cuántos por sala: decidido A (2026-12-12), máximo 10.** Al llenarse se abre otra sala igual, con su jefe y su bote; la vida sube con cada persona (pelea ≈3 min) y el grupo entra junto. Vale para los jefes y reemplaza el «jugar solo en cada sala» de §29 y los modos solo/grupo de §24 en cuanto a número de jugadores.

**La copia es el mapa completo** (todo Lost Tower), sin monstruos y con el jefe; se aparece junto a él. Propuesta sin aprobar: cerrar el paso para dejar solo la zona del jefe (el terreno se puede bloquear, como en Blood Castle y Castle Siege; no aparecen muros dibujados).

**Punto 2, cómo se entra: decidido por el usuario (2026-12-12), la 2, inscripción con contador en un banner.**

- El banner va a la derecha, de la mitad de la pantalla hacia arriba, con el mismo estilo que las misiones del MOBA. Ese estilo aún no está programado: `GAMEDESIGN.md` solo define «recuadro transparente tipo banner arriba a la derecha». Se hace una sola pieza para los dos; si coinciden, se apilan.
- Estados (propuesto): cuenta regresiva de 5 min con «Anotarme»; «Anotado»; al llegar a cero entran los anotados, el mismo banner sirve de confirmación; mientras el jefe viva, «Entrar».
- Al terminar se vuelve donde se estaba (por programar).

Descartadas: `/jefe`, NPC, portal en el mapa, ventana emergente sola, grieta, sello del jefe y furia del mapa.

## 31. Jefe 3: Hydra (aprobado el 2026-12-12: A en la pelea y A en el buff)

Hoy (datos de inicialización): nivel 74, 19.000 de vida, ataca a 4 casillas, 4 en Atlans, reaparece a los 150 s, sin mecánica. El jefe es una versión nueva en la copia de Atlans (salas de §30). Zen, EXP y joyas, los comunes.

**Decidido por el usuario:** el premio propio es un **buff de defensa en % por un tiempo**; se descarta el mapa del tesoro (y con él los cofres). El buff tiene un **icono propio arriba, donde van los buffs** (pedido del usuario; es cambio de cliente; dibujo propuesto: escudo con tres cabezas de hydra, con el tiempo restante).

| Punto | A | B | C | Recomendada |
|---|---|---|---|---|
| Mecánica | Ráfagas en línea recta marcadas en el suelo antes; más líneas al bajar la vida | Llama serpientes que la curan si llegan a ella | Ola que barre la zona y deja un solo lugar seguro | A |
| Buff (recibir menos daño) | 10 %, 30 min, contra monstruos y jugadores | 20 %, 30 min, solo contra monstruos | 5 %, 2 h, contra monstruos y jugadores | A |

Reglas para los buffs de jefe (presentadas, sin objeción): lo reciben todos los de la sala con al menos 2 % del daño (§25); se suma aparte del tope de 60 % de defensa (§22); no se pierde al morir; el tiempo corre solo conectado; repetirlo renueva el tiempo, no se acumula. Hoy los buffs no se guardan al desconectarse (`Player.cs`, ~1395): hay que programarlo.

## 32. Jefe 4: Zaikan (aprobado el 2026-12-12: A en la pelea; talismán con +15 y tope 95 %)

Hoy (datos de inicialización): nivel 90, 34.000 de vida, ataca a 5 casillas, 1 en Tarkan, reaparece a los 150 s, sin mecánica. No existe ningún talismán (`ChaosMixes.cs` lo anota). Subir de +9 a +15 en la Chaos Machine: 60 % en +10 y +11, 55 % en +12 y +13, 50 % en +14 y +15; +25 con suerte; si falla, el objeto desaparece. Salas de §30; zen, EXP y joyas, los comunes.

| Punto | A | B | C | Recomendada |
|---|---|---|---|---|
| Mecánica | Llama ayudantes a 75, 50 y 25 % de vida; mientras vivan, recibe la mitad de daño | Llama ayudantes que explotan al acercarse | Marca a un jugador y los ayudantes lo persiguen | A |
| Premio propio (1 por sala, sorteo por daño, §25) | Talismán: +10 puntos de éxito en una combinación, se gasta, se puede tradear; máximo 1 por combinación y tope 90 % | Talismán de +25 puntos, no se puede tradear | Buff para todos los de la sala: +5 puntos de éxito por 1 h, con icono | A |

**Decidido por el usuario:** el talismán da **+15 puntos** de éxito (no +10), con **tope de 95 %** (no 90 %); se gasta, se puede tradear, uno por combinación. Ejemplos: +10 pasa de 60 a 75 % (con suerte, de 85 a 95 %); +15 pasa de 50 a 65 % (con suerte, de 75 a 90 %). La pelea, A.

## 33. Jefe 5: Hell Maine (aprobado el 2026-12-12: A en la pelea y A en la fruta)

Hoy: nivel 98, 50.000 de vida, ataca a 5 casillas, 3 en Aida, reaparece a los 150 s, sin mecánica. Las frutas ya existen (`FruitConsumeHandlerPlugIn.cs`): 1 a 3 puntos (70/25/5 %), pueden fallar, piden quitarse el equipo y a nivel 400 el tope es 127 puntos (DL 115, MG 100). Con stats de 65.500, esos puntos casi no se notan. Salas de §30; zen, EXP y joyas, los comunes.

| Punto | A | B | C | Recomendada |
|---|---|---|---|---|
| Mecánica | Embiste al más lejano, marcando antes la línea | Arrastra al más lejano hacia él y explota alrededor | Se vuelve más rápido mientras más dura la pelea | A |
| Premio propio | Fruta del jefe: +200 puntos al stat que se elija, no falla, no pide quitarse el equipo, se puede tradear; tope 10.000 puntos por personaje; 1 por sala, sorteo por daño | La fruta de hoy, varias de una vez | Buff para todos los de la sala: +5 % a todos los stats por 1 h, con icono | A |

**Detalle aprobado el 2026-12-20 (sin programar):**

- Sala: copia de Aida en (123,103), banner, rango, máximo 10, 20 minutos. Los Hell Maine comunes dejan de salir.
- Embestida cada 8 s al más lejano, línea marcada 2 s antes, quita 35 % de la vida.
- Fruta del jefe al `/baul`; se usa con **clic derecho** en el objeto y los 200 puntos van solos a un stat al azar (sin `/fruta`; decidido por el usuario). Entendido así: azar entre los stats de su clase, todos con la misma probabilidad (comando solo Dark Lord). Se mantiene: no falla, no pide quitarse el equipo, se puede tradear, tope 10.000.
- **Cuerno de Hell Maine (opción C, decidida por el usuario):** al empezar la misión de 3.ª clase sale en Aida un Hell Maine para ese personaje, que da solo el objeto de la misión (sin EXP, zen ni otras caídas). Propuesto, a confirmar al probar: solo ese personaje puede pegarle y recoger el cuerno; lo suelta seguro; vuelve a salir al entrar a Aida si la misión sigue y no tiene el cuerno; fuerza pensada para uno solo.
- Dónde mirar: caída actual del cuerno en `Persistence/Initialization/VersionSeasonSix/Quests.cs:189` (`evidenceOfStrength`, monstruo 309, 4 %); sitios actuales en `Maps/Aida.cs:205-207`; lista de reemplazados en `GameLogic/MuNormal/MuNormalBosses.cs`; base de sala y ejemplo en `MuNormalBossRoom.cs` y `MuNormalZaikanRoom.cs`; línea en el suelo en `MuNormalBurstLines.cs`.

## 34. Jefe 6: Fénix Oscuro (aprobado el 2026-12-12: B en la pelea y B en el premio)

Hoy («Dark Phoenix», `Icarus.cs`): nivel 108, 95.000 de vida, ataca a 6 casillas, 1 en Icarus, reaparece a los 15 s, sin mecánica; existe aparte «Dark Phoenix Shield» (nivel 106, 73.000). La Pluma de Loch y la Cresta caen en Icarus con 0,1 % por monstruo de nivel 82 o más; las alas nivel 2 piden ala nivel 1, Chaos y pluma (máximo 90 %, si falla se pierde todo); las de nivel 3 piden la Pluma de Cóndor. Salas de §30; zen, EXP y joyas, los comunes. Común a las opciones: fase 1, bombardea zonas marcadas en el suelo.

| Punto | A | B | C | Recomendada |
|---|---|---|---|---|
| Fase 2 (a media vida o al morir) | Aparece el Escudo del Fénix y hay que romperlo primero | Al morir renace una vez con la mitad de vida y bombardea el doble | Plumas de fuego persiguen a los jugadores | B |
| Premio propio | Fragmento de ala para todos los de la sala (≥2 % del daño), se puede tradear; 5 = Pluma de Loch o Cresta, 15 = Pluma de Cóndor | 1 Pluma de Loch por sala, sorteo por daño | Buff para todos: +10 % de vida máxima por 1 h, con icono | A |

**Decidido:** renace una vez con la mitad de vida y bombardea el doble; premio, 1 Pluma de Loch por sala, sorteada según el daño. Como cada jefe vuelve cada 5 h (§28), el Fénix sale ≈5 veces al día.

**Caída de la Pluma de Loch: decidido 0,5 %** (hoy 0,1 %), en Icarus, monstruos de nivel 82 o más; ≈1 pluma cada 10 min a 3 s por monstruo. Se descartó el 6 % (72 por hora). La Cresta de Monarca sigue en 0,1 % (no se pidió cambiarla). Sin aplicar en el juego.

## 35. Jefe 7: Selupan (aprobado el 2026-12-12: A en la pelea y A en el amuleto)

Hoy (`RaklionBoss.cs`): nivel 145, 4.800.000 de vida, ataca a 10 casillas, en la sala de Selupan de Raklion con huevos de araña alrededor. En el MOBA ya tiene habilidades programadas (`MobaJungleSkills.cs`: veneno, tormenta, congelar, invocar) que sirven de base. Hoy, si falla una subida de +10 a +15 en la Chaos Machine, el objeto desaparece. Salas de §30; zen, EXP y joyas, los comunes.

| Punto | A | B | C | Recomendada |
|---|---|---|---|---|
| Mecánica (3 fases) | 1: charcos de veneno; 2: huevos que, si no se rompen a tiempo, sueltan arañas; 3: las dos a la vez | Veneno que se contagia entre jugadores juntos | Congela a jugadores y hay que golpear el hielo para liberarlos | A |
| Premio: amuleto protector (1 por sala, sorteo por daño, se gasta, se puede tradear) | Si falla, el objeto queda igual; de +10 a +15; no se junta con el talismán | Si falla, baja 1 nivel; se puede juntar con el talismán | Si falla, queda igual, solo hasta +12 | A |

## 36. Jefe 8: Dragón Rojo (aprobado el 2026-12-12: pelea B + C con el ciclo de vuelo, premio B)

Hoy (`RedDragonInvasionPlugIn`, `InvasionConfigurationDefaults.cs`): invasión cada 6 h, dura 30 min, 5 dragones en Lorencia, Noria o Devias al azar; nivel 47, 15.000 de vida, sin mecánica. Es el primer jefe de PvP: salas de §30 (máx. 10), PK libre con la pérdida de zen de §28. Reparto del zen y las joyas en jefes PvP (propuesto en §25): 60 % por daño, 20 % al grupo con más daño, 10 % al último golpe, 10 % de participación.

| Punto | A | B | C | Recomendada |
|---|---|---|---|---|
| Mecánica | Cada 20 % de vida vuela a otro punto de la sala (se marca en el minimapa) y hay que perseguirlo | Vuela lanzando fuego en línea; solo se le puede pegar cuando aterriza | Llama dragones chicos que hay que matar para que vuelva a recibir daño | A |
| Premio propio | Título «Cazadragones» y aura roja 3 días, solo aspecto, para el grupo que hizo más daño | Título y aura 3 días solo para el primero en daño, más +10 % de zen | Buff para todos los de la sala: +20 % de zen por 1 h, con icono | A |

**Decidido: premio B** (título y aura 3 días solo para el primero en daño, más +10 % de zen; se tomó que el zen dura los mismos 3 días, por confirmar).

**Pelea: el usuario quiere B + C, si la animación de volar y tirar fuego convence.** Leído en el cliente (`mu-main`), sin ver en juego:
- El modelo `MODEL_DRAGON_` (`Monster32.bmd`) tiene animación de vuelo (`MONSTER01_DIE + 1`); es la de los dragones que sobrevuelan en la invasión dorada, también en la arena MOBA, con fuego en la boca (`GOBoid.cpp`, ~1428 y ~1579).
- El ataque del Dragón Rojo ya lanza 3 bolas de fuego en abanico y lluvia de fuego alrededor (`ZzzCharacter.cpp`, ~2000).
- Falta: que el jefe (con posición real del servidor) despegue, vuele y aterrice cuando el servidor lo diga, y marcar en el suelo dónde cae el fuego. Cambio de cliente y servidor.

**Ciclo de vuelo propuesto:** despega al perder cada 20 % de vida (4 vuelos); en el aire no se le puede pegar, tira fuego y llama dragones chicos (Budge Dragon); baja al morir todos los chicos o a los 20 s, en otro punto de la sala. Alternativas: A) ritmo fijo, 30 s en tierra y 15 s en el aire; C) 20 s y 20 s.

**Aprobado el 2026-12-12:** el ciclo de vuelo propuesto.

## 37. Jefe 9: Erohim (aprobado el 2026-12-12: A en la pelea y A en la bendición)

Hoy (`LandOfTrials.cs`): nivel 128, 3.000.000 de vida, ataca a 6 casillas, 1 en Land of Trials, reaparece a las 12 h, sin mecánica. No existe ninguna bendición de gremio. Jefe de PvP: salas de §30 y reparto de §36.

| Punto | A | B | C | Recomendada |
|---|---|---|---|---|
| Mecánica | 4 protectores fijos en las esquinas; cada uno vivo le quita 20 % del daño que recibe; reviven a los 40 s | Los protectores lo curan | Escudo total: solo cae si los 4 mueren con menos de 10 s de diferencia | A |
| Premio propio | Bendición de gremio para el gremio con más daño: +15 % de EXP y drop por 2 h a sus miembros conectados, con icono; sin gremio la recibe el grupo; no se acumula, renueva el tiempo | +10 % de EXP y drop por 1 h solo para los de la sala que sean del gremio ganador | +25 % de EXP y drop por 30 min para el gremio | A |

## 38. Jefe 10: Kundun (aprobado el 2026-12-12: A en la pelea y A en la bendición)

Hoy no existe el Kundun jefe en los datos del servidor, solo «Illusion of Kundun» 1 a 7 en Kalima (la 7: nivel 140, 140.000 de vida, reaparece a las 3 h). Jefe de PvP: salas de §30 y reparto de §36.

| Punto | A | B | C | Recomendada |
|---|---|---|---|---|
| Mecánica (≈5 min) | 4 fases de 25 % con lo ya aprendido: anillos de hielo; fuego y ráfagas; protectores y ayudantes; embiste y renace una vez | En cada aparición, 3 mecánicas al azar de los otros jefes | Marca a jugadores que deben alejarse del grupo o explotan, más ayudantes | A |
| Bendición del servidor (EXP y drop para todos, anuncia a los ganadores) | La primera sala que lo mata da +20 % por 1 h; cada otra sala que lo mate suma 10 min, máximo 2 h | Solo la primera sala: +20 % por 1 h | Cada sala que lo mate suma +5 % (máximo 30 %) por 1 h | A |

## 39. Tema 2: tabla de vida, daño y defensa de los monstruos (daño B decidido el 2026-12-12)

**Escala B, tomada como base** (no se objetó) (personaje con todo lleno; golpe sin habilidad ni excelente):

| Escala | Golpe lleno | Vida llena | La tabla se multiplica por |
|---|---:|---:|---:|
| A | 10.000 | 40.000 | 0,2 |
| **B (recomendada)** | 50.000 | 200.000 | 1 |
| C | 200.000 | 800.000 | 4 |

Tabla en escala B (sin reset; los mapas son de ejemplo, el reparto por mapa es del tema 4):

| Zona | Nivel | Tu golpe | Tu vida | Vida del monstruo | Defensa del monstruo | Te quita por golpe | Morir a él / aguantar entre 8 |
|---|---:|---:|---:|---:|---:|---:|---|
| Lorencia | 10 | 250 | 1.100 | 700 | 5 % | 26 | 3 s / 12 s |
| Devias, Dungeon | 50 | 670 | 2.800 | 1.900 | 10 % | 65 | 3 s / 12 s |
| Lost Tower, Atlans | 100 | 1.000 | 4.200 | 2.900 | 15 % | 100 | 3 s / 12 s |
| Tarkan | 200 | 1.600 | 6.400 | 4.500 | 20 % | 150 | 3 s / 12 s |
| Icarus, Aida | 300 | 2.000 | 8.200 | 10.000 | 25 % | 260 | 5 s / 9 s |
| Raklion | 400 | 2.400 | 9.800 | 19.000 | 30 % | 460 | 8 s / 6 s |

Cómo se calculó: golpe = stats + equipo, con `stats = 12.500 × f(principal) × (1 + f(segundo))` (§21-§22; 5 puntos por nivel, 60 % al principal) y el equipo del mismo valor; vida = 4 × golpe + 100; vida del monstruo = golpe × golpes por segundo (1 a 1,4) × tiempo × (1 − defensa); daño recibido = vida / golpes que dan 8 monstruos (uno cada 1,8 s, aciertan 80 %) en el tiempo de aguante. «Te quita» es después de tu defensa.

Control de resets (nivel 400, monstruo de Raklion, mismo equipo): 8 s sin reset; 6,2 s con 1; 5,2 s con 2; 2,6 s con 10 (≈2 s con mejor equipo). Coincide con las metas de §23.

Supuestos sin medir: el equipo aporta la mitad (tema 6 sin diseñar) y los golpes por segundo. Hoy, para comparar: Spider nivel 2 con 30 de vida, Yeti 30 con 900, Iron Wheel 80 con 17.000, Dark Iron Knight 148 con 265.000. La vida de los jefes sale de la sala (≈3 min de golpes de su rango por persona), no de esta tabla.

**Objeción del usuario: los monstruos quitan muy poco.** Además, con la auto-pota de §12 (10 % de vida por segundo) no se moriría nunca: 8 monstruos en 30 s son 3,3 % por segundo, y en 15 s, 6,7 %. Opciones (reemplazan el «30 s» de §23 si se elige otra):

| Opción | Daño | Un golpe quita | 8 encima sin poción | 8 encima con auto-pota |
|---|---|---|---|---|
| A (la tabla de arriba) | ×1 | 1 % (2 % en Raklion) | mueres en 30 s (15 s) | no mueres |
| **B (recomendada)** | ×2,5 | 2,5 % (5 %) | 12 s (6 s) | aguantas, gastando casi 1 poción por segundo (en Raklion mueres en ≈15 s: hay que juntar 4 o 5) |
| C | ×5 | 5 % (10 %) | 6 s (3 s) | mueres en 15 s (≈4 s en Raklion) |

**Decidido: daño B (×2,5)**, ya puesto en la tabla. Los tiempos de aguante son sin poción. Reemplaza el «30 s» de §23.

## 40. Tema 2: zonas élite (aprobado el 2026-12-12: A)

Hoy no existen. §23 planteó zonas desde 30, 70 y 110 resets. Fuerza respecto de Raklion (vida y daño del monstruo), para que se cace en ≈5 s: 30 resets ×6, 70 resets ×14, 110 resets ×20.

| Opción | Dónde están | Quién entra | Premio frente a Raklion |
|---|---|---|---|
| **A (recomendada)** | Un sector marcado dentro de 3 mapas altos | Solo con 30, 70 o 110 resets; PK libre | EXP y drop +30 %, +60 % y +100 % |
| B | Copias aparte, como las salas de jefe | Por resets, sin amontonarse | Igual que A |
| C | Un sector en 3 mapas altos | Cualquiera, a su riesgo | Igual que A |

## 41. Tema 3: reglas de reset (en curso)

Ya decidido: 5 y 7 puntos por nivel; los puntos se conservan al resetear; tope 65.500 por stat, sin tope total. Con eso el personaje queda lleno en el reset ≈131 (clases de 5 puntos), ≈117 (DL) y ≈94 (MG, RF).
Hoy (BD leída el 2026-12-11, `diseno-progresion-resets.md` §3): reset desactivado; vuelve a nivel 10; cuesta 1 zen × nº de reset; `ResetStats = true` (borra los stats: hay que cambiarlo).
La meta antigua (1.000 resets en ~6 meses, ~1.440 h) deja ~870 resets sin puntos.

| Punto | A | B | C | Recomendada |
|---|---|---|---|---|
| 1. Hasta dónde llegan los resets | Tope cuando el personaje se llena; el primer reset tarda 1 h y el último ≈21 h (total ≈1.440 h, ~6 meses a 8 h) | 1.000 resets; desde el 132 dan otras cosas (tema 11) | Sin tope: desde el lleno solo suman ranking | A |
| 2. Al resetear | Vuelve a nivel 1 y cuesta zen que sube con cada reset (cifras en el tema 8) | Vuelve a nivel 10 y es casi gratis (como hoy) | Vuelve a nivel 1 y es gratis | A |

**Decidido por el usuario (2026-12-12; descarta las opciones de arriba):**
- Cada reset se hace **más rápido** que el anterior (se descarta alargarlos).
- El reset devuelve a **nivel 10** y conserva equipo, stats y todo el avance; solo se reinicia el nivel.
- Cuesta zen: un descuento grande, que obligue a farmear sin ser un obstáculo. Quien solo sube para resetear alcanza igual y le sobra menos; los eventos dan bastante más.
- **Premio de carrera:** primero en llegar a 130 resets con set full, y premios de consuelo de mejor a peor del 2.º al 5.º.
- Máximo **1.000 resets** y después **grand reset** (máximo 1.000 según el usuario; la meta es que el servidor dure mucho). Hasta dónde llegar se resuelve en conjunto.

**Cálculo (supuesto, sin medir):** minutos por reset 60 (1.º), 40 (10.º), 25 (50.º), 15 (130 en adelante). 130 resets ≈ 56 h; 1.000 ≈ 274 h (≈34 días a 8 h). Con 8 resets por día a velocidad completa: 1.000 en ≈4 meses. 1.000 grand resets de 1.000 resets = 342 años; 10 grand resets ≈ 3,4 años.

**Propuestas sin aprobar:**
- Zen del reset ≈60 % del que se recoge cazando en esa subida, fijado por tramos (no sobre lo que se lleva encima).
- En la carrera no cuenta el set comprado (§18 prevé vender sets full y VIP).
- Duración: 8 resets diarios a velocidad completa; sobre eso se puede seguir, más lento.
- Grand reset: máximo 10.

| Resets 131-1.000 | Qué dan |
|---|---|
| **A (recomendada)** | 1 punto del árbol master cada 4 resets (≈217; el juego ya trae el árbol, máximo 200 niveles master) y título y aura cada 100 |
| B | Contenido nuevo cada 100: rango de salas y zonas élite, alas, monturas |
| C | Cada reset da una ficha para una tienda (mascotas, alas, apariencia) |

**Aclaración (pregunta del usuario):** el árbol master se sube por nivel sobre el 400. Hoy (`PlayerExperience.cs`, ~147): las clases master en nivel 400 ganan EXP master con monstruos de nivel 95 o más; máximo 200 niveles, 1 punto por nivel. El reset es manual, así que se puede elegir quedarse en 400. La propuesta A de la tabla anterior cambiaba eso; opciones corregidas (sin aprobar):

| Opción | Cómo se sube el master |
|---|---|
| A | Como hoy: en nivel 400, desde el primer reset |
| B | Igual, pero se desbloquea al llegar a 130 resets |
| **C (recomendada)** | Se desbloquea a los 130; se sube en nivel 400, y cada 4 resets sube en 1 el tope de nivel master (200 a los ≈930) |

El nivel master y sus puntos se conservan al resetear.

**Decidido (2026-12-12):** master **opción C**; **sin freno diario** de resets (se descarta «8 al día»); ser full debe tomar **al menos 1 a 1,5 meses**, para que el usuario tenga tiempo de agregar contenido; el jugador gratis debe poder llegar al set full +15.
En la C, los puntos master se ganan **cazando en nivel 400**; los resets solo suben el tope.

**Recomendaciones sobre cuánto tarda (sin aprobar):**
1. Resets que parten en 3 h y bajan a 1,5 h en el 130 (luego hasta 1 h): stats llenos en ≈290 h = 37 días a 8 h (18 a 16 h, 12 en AFK continuo); 1.000 resets ≈1.380 h.
2. Subir el tope por stat a 100.000 (lleno en el reset ≈200). Dejarlo de reserva: subirlo después es fácil, bajarlo quita puntos.
3. El set full +15 gratis como meta larga (2-3 meses; los ítems son la mitad del poder, §18). Es la que menos se salta con AFK.
4. Master 200 (≈6 meses, con el tope atado a los resets).
5. Capas nuevas por temporada (≈2 meses): carreras y ranking, jefes, alas, personajes nuevos, y un bono de cuenta por cada personaje lleno.

Paquete recomendado: 1 + 3 + 4, y 5 a medida que se desarrolla.

**Metas fijadas por el usuario (2026-12-12; descartan el paquete anterior):** llegar a **130 resets en 1 mes jugando 16 h al día** (≈480 h) y el **set full +15 gratis en 3 meses como mínimo**. Sin afectar en lo posible lo ya definido.

**Se logra sin cambiar nada de lo definido:** el tiempo por reset lo fija la EXP necesaria en cada reset (tema 4, aún sin diseñar), ajustable en vivo. El set full se calibra en los temas 6 y 7, contando talismán, amuleto, plumas y fragmentos de jefes.

| Opción (130 resets ≈480 h) | 1.er reset | 50 | 130 |
|---|---|---|---|
| A: cada reset un poco más rápido | 5 h | 4 h | 2,4 h |
| **B (recomendada):** bienvenida y luego como A | 1,5 h (resets 1-5) | 4,1 h | 2,4 h |
| C: todos tardan lo mismo | 3,7 h | 3,7 h | 3,7 h |

Con cualquiera: 130 resets en 30 días a 16 h (60 a 8 h; 20 en AFK continuo). Siguiendo de 2,4 h a 1 h, los 1.000 toman ≈4 meses a 16 h y 8 a 8 h. Sin medir en juego.

**Elegido por el usuario:** opción A, con 2,5 h el primer reset y 1 h en el 130, más **EXP ×2 en el lanzamiento hasta el reset 5** (VIP acelera después). **Por confirmar:** con esas cifras 130 resets son ≈221 h = **14 días a 16 h** (28 a 8 h), la mitad de la meta de 1 mes.

| Curva (con ×2 en los primeros 5) | Resets 1-5 | 6 | 50 | 130 | Días a 16 h |
|---|---|---|---|---|---|
| Tus cifras, base 2,5→1 h | 1,25 h | 2,4 h | 1,9 h | 1 h | 14 |
| **Recomendada:** base 5→2,4 h | 2,5 h | 4,9 h | 4 h | 2,4 h | 29 |
| Base 6,4→1 h | 3,2 h | 6,2 h | 4,3 h | 1 h | 29 |

**Referencia: Nexus MU** (fast.nexus-mu.com, Chile, Season 21; leído en su web el 2026-12-12). No publica cuánto tarda un reset.
- EXP ×5.000 (×10.000 la primera semana con VIP básico). Regala 5 resets y 2.000 puntos al crear la cuenta.
- Reset en nivel 400 (380 VIP), 1.000.000 zen; conserva stats, inventario, skills y master; da 200 Goblin Points.
- Premios de reset en 10, 25, 50, 75 y 100 (solo primer personaje de la cuenta).
- Grand reset: 500 resets (350 VIP) y 50.000.000 zen; los 15 primeros dan 100 puntos extra cada uno.
- Auto reset (VIP Premium Plus): 12 h seguidas, hasta 350 resets.
- Ranking de reset: al menos los 29 primeros en 1.000. Master hasta 1.400, con resets de premio entre master 900 y 1.300.
- Contenido largo: evoluciones de sets y armas (12 líneas), mascotas, aretes, alas S1-S5 y pentagramas.
- Existe otro «NexusMU» (nexus-mu.net, ×10, sin reset) que no cargó por su certificado.

**El usuario se inclina por un servidor fast** (2026-12-12).

**Mercado: servidores que declaran años de vida** (datos que declara cada sitio, sin verificar; muestra pequeña):

| Servidor | Años | EXP | Ritmo | Conectados |
|---|---|---|---|---|
| Nexus MU (Chile) | 8 sin reinicios | ×5.000 | fast | 2.209 |
| Mu Instinto (Venezuela) | desde 2018 | ×500 (master ×10); reset 350-400, grand reset a los 100 | fast | 65 |
| Mendoza MU (Argentina) | «más de 11» (pie de página hasta 2024) | ×6 | slow | no lo muestra |
| InfinityMU (Canadá, según listado) | «18» | ×9999 | fast | 98 |
| MuAwaY (Brasil) | foro desde 2007 | no publicada en lo leído | - | no |

MuDream (Europa, ×10, según búsqueda ≈3.000 conectados, sin antigüedad conocida) muestra que un slow también puede ser grande. No se ve una sola tendencia.

**Propuestas de ritmo (sin aprobar):** A (recomendada ahora): cifras del usuario, 2,5 h → 1 h con ×2 hasta el reset 5, 130 en ≈14 días a 16 h (9 en AFK continuo); meta larga en set +15 (≥3 meses) y master. B: 5 h → 2,4 h, 29 días. C: tipo Nexus, ≈30 → 15 min, ≈3 días. El número de EXP que se anuncie sale de medir (tema 4).

**Qué significa la EXP en nuestro juego** (cálculo con la tabla y la fórmula del código; supuesto: 1.500 monstruos de nivel 100 por hora, sin medir). De 10 a 400 hacen falta 3.822 millones de EXP, dos tercios entre el 350 y el 400. Un golpe puede dar muchos niveles (`PreventExperienceOverflow = false`).

| EXP | 10 → 400 | Desde nivel 10, un monstruo deja en |
|---|---|---|
| ×1 (hoy) | ≈920 h | 11 |
| ×100 | 9 h | 38 |
| ×500 | 1 h 50 min | 66 |
| ×1.000 | 55 min | 84 |
| ×5.000 | 11 min | 144 |

La opción A equivale a una EXP fija de ≈×400 (×800 hasta el reset 5): 2,5 h al matar 1.500 por hora y 1 h cuando, ya fuerte, se matan 3.750. Sin aprobar.

**¿Tres servidores (×100, ×500, ×1500)?** Se puede. En una sola instalación cada servidor tiene su experiencia (`GameServerDefinition.ExperienceRate`), pero comparten cuentas, personajes, economía y reglas: el personaje se subiría en el ×1500 y se usaría en el ×100. Para separarlos hay que hacer tres instalaciones (tres bases de datos), o programar que cada personaje quede amarrado a su servidor. 130 resets estimados (supuesto de la opción A): ×100 ≈880 h, ×500 ≈175 h, ×1500 ≈59 h (55, 11 y 4 días a 16 h). Riesgo principal: repartir pocos jugadores en tres mundos. Recomendado (sin aprobar): lanzar uno y abrir un segundo de otro ritmo cuando el primero tenga población.

**El usuario: ×100 es lo que tenía en mente**, justifica balance completo de 1 a 400 con resets; ser full en ≈50 días le parece razonable. Pide la EXP exacta (2026-12-12; reemplaza la opción A de ×400).

| Propuesta (sin aprobar; estimada, sin medir) | 1.er reset | 130 resets a 16 h / 8 h |
|---|---|---|
| **A (recomendada):** ×100 dinámica: resets 0-5 ×300, 6-20 ×200, 21-50 ×150, 51+ ×100 | ≈3,3 h | ≈45 / 90 días |
| B: ×100 fija, ×200 hasta el reset 5 | ≈5 h (y 10 h en el 6) | ≈55 / 111 días |
| C: ×150 fija, ×300 hasta el reset 5 | ≈3,3 h | ≈37 / 73 días |

La dinámica por resets hay que programarla (ya existe `IExperienceCalculationPlugIn`). AFK: el juego ya trae MU Helper y `/offlevel`. Recomendado: ambos gratis, `/offlevel` con tope de 12 h por activación y sin auto reset al lanzar. Referencia: Nexus da helper y off level gratis y vende el auto reset (12 h, hasta 350).

**¿Y ×500? (pregunta del usuario):** fija, 1.er reset ≈2 h, el 130 ≈50 min; 130 resets en ≈11 días a 16 h (22 a 8 h, 8 en AFK continuo). Como arranque dinámico (0-5 ×500, 6-20 ×300, 21-50 ×200, 51+ ×100): ≈41 días a 16 h, apenas 4 menos que con arranque ×300; la duración la define el último tramo.

**Deseo del usuario (2026-12-12):** server ×500, que con aumentos (VIP, VIP Premium) llegue como a ×1.000; **VIP de regalo 1 mes** a los nuevos para retenerlos; **entrada al MOBA con nivel 400**.

- ×500 fija es demasiado: stats llenos en 11 días a 8 h (6 con ×1.000).
- Propuesta (sin aprobar): ×500 de arranque con escalones (500/300/200/100). Gratis ×1; VIP ×1,5 (arranque ×750); VIP Premium ×2 (arranque ×1.000); tope total ×2 sumando mascotas, anillo, happy hour y grupo. Regalo: VIP normal, no Premium.
- Stats llenos a 8 h / 16 h: gratis 81/41 días, VIP 54/27, Premium 41/20. Con el mes de VIP regalado y luego sin VIP: 4 h diarias llega al reset 49 en el mes y llena en ≈148 días; 8 h, reset 74 y ≈67 días; 16 h llena en 28 días.
- MOBA: pedir «nivel 400 o al menos 1 reset», porque al resetear se vuelve a nivel 10.
- Hoy: solo existe la marca `IsVip` (usada por comandos), sin EXP ni vencimiento; hay bonos de mascotas, anillo y happy hour que se suman. No se encontró requisito de nivel para el MOBA.

**DECIDIDO (2026-12-12): EXP fija ×500, VIP ×700, VIP Premium ×900.** Reemplaza los escalones, el ×2 inicial y la curva de horas por reset. Consecuencia estimada (stats llenos): gratis 23 días a 8 h (11 a 16 h), VIP 16 (8), Premium 13 (6). Al aplicar: VIP se suma como `BonusExperienceRate` +0,4 / +0,8; la EXP master se fija aparte (el multiplicador del servidor también la sube).

**Qué sube la EXP hoy** (código y base local, sobre ×500):

| Fuente | Suma | Nota |
|---|---|---|
| Happy Hour (activo: 00:05, 06:05, 12:05, 18:05, 1 h) | +250 | ×1,5 sobre la base |
| Pet Panda | +250 | no cae ni se vende |
| Pet Skeleton | +150 | no cae ni se vende |
| Skeleton Transformation Ring con Pet Skeleton | +150 | sin verificar si dos anillos suman dos veces |
| Grupo de 2 / 3 / 4 / 5 | ×1,05 / 1,10 / 1,16 / 1,22 | cada miembro recibe la EXP de las muertes de todos |
| Mapas | nada | todos en ×1 |
| Azar por muerte | 0,8 a 1,2 | en promedio nada |

Máximo posible hoy con todo: gratis ≈×1.280, VIP ≈×1.520, Premium ≈×1.760. Diseñado sin programar: bendición de clan +15 % (§37), de servidor +20 % (§38), zonas élite +30/60/100 % (§40); sumados, un Premium rondaría ×2.600.

**Tope (sin aprobar):** A (recomendada) ×1.500 todo incluido; B ×1.200; C sin tope.

**EXP master ×100 (pregunta del usuario, sin aprobar).** Campo propio `GameConfiguration.MasterExperienceRate`, hoy ×1 (≈6.000 h para los 200 niveles). Con ×100: 20.200 millones de EXP, ≈41.000 muertes (monstruos 130) a 91.000 (monstruos 100): 11 a 61 h de caza según 1.500-3.750 por hora (estimado). VIP ×140 y Premium ×180 (mismo `BonusExperienceRate`). Con la opción C (tope +1 por cada 4 resets desde el 130) cada nivel toma minutos y la duración la marcan los resets: tope 200 en el reset ≈930 (≈3 meses a 8 h).
**Efecto a corregir:** el nivel master cuenta en `TotalLevel` y reduce la EXP normal tras resetear; con master 200 un reset tarda ≈27 % más (44 → 56 min). Arreglo propuesto: que la penalización use solo el nivel normal.

**Qué da el nivel master (hoy, código y base local).** Requiere la 3.ª clase. Cada nivel: 1 punto de árbol y suma al nivel total (DK, 200 niveles: +400 vida, +100 maná, +1.000 de acierto). Árbol: 36 a 45 mejoras por clase, 720 a 880 puntos posibles (se llenan ≈10 mejoras con 200). Al máximo (20): vida o maná +766, defensa +451, daño de arma +44, espada de dos manos +71, habilidad (Twisting Slash) +53, SD y acierto +3.832.
**Problema:** con la escala del §39 (golpe 50.000, vida 200.000) esas cifras son menos del 1 %. Opciones (sin aprobar): **A (recomendada)** pasarlas a porcentaje, árbol completo ≈+15 % de poder; B multiplicar los valores actuales (≈×20); C dejarlo como está (casi decorativo).

**DECIDIDO (2026-12-13):** las mejoras del árbol master pasan a **porcentaje** (árbol completo ≈+15 % de poder; valores en el balance).

**Zen del reset (presentado, sin aprobar).** Hallazgo: el zen que cae es igual a la EXP ganada (`DefaultDropGenerator`: `gainedExperience + 7`, 50 % de las muertes), así que con ×500 cada reset dejaría ≈1.900 millones de zen (tope 2.147 millones) y el zen no valdría nada. **Hay que separarlo del multiplicador** (zen como con ×1): ≈3,8 millones por reset de jugador gratis. VIP y Premium necesitan +40 % / +80 % de zen, o juntarían menos por reset. Hoy el reset cobra 1 zen × número de reset y está apagado (`ResetStats = true` aún en la base).
Costo por reset: **A (recomendada)** 2 millones fijos (≈la mitad de lo cazado); B por tramos 1 / 2 / 3 millones (1-50, 51-130, 131+); C crece con cada reset (30.000 × número), contrario a que sea cada vez más fácil.

**DECIDIDO (2026-12-13), reemplaza el tope de 1 nivel cada 4 resets:** el master queda **bloqueado hasta ser full (reset 130)** y después es libre hasta 200, con EXP ×100 y en los spawns normales del juego (sin spots nuevos). Estimado: 11 a 61 h de caza.

**Dónde se gana master** (monstruos de nivel 95 o más, nivel 400 y 3.ª clase; base local):

| Mapa | Niveles que sirven | Monstruos | Entrada |
|---|---|---|---|
| Swamp of Calmness | 95-137 | 282 | 400 |
| LaCleon (Raklion) | 102-148 | 120 | 280 |
| Vulcanus (PvP) | 100-124 | 179 | 30 |
| Karutan 1 y 2 | 99-120 | 256 | 170 |
| Kanturu | 98-129 | 107 | 160 |
| Aida | 98-120 | 98 | 150 |
| Icarus | 96-108 | 25 | 170 |

También Kalima, Crywolf, Land of Trials y los mapas de Balgass (acceso especial).

**Queda abierto de nuevo:** sin el tope, los resets 131-1.000 no dan nada. Opciones: **A (recomendada)** hitos cada 100 resets (título, aura, rango de salas); B fichas por reset para una tienda; C solo ranking.

**DECIDIDO (2026-12-13): hitos cada 50 resets** (150 a 1.000, 18 hitos; con ×500, uno cada ≈5-6 días a 8 h, estimado).

Qué da cada hito (sin aprobar): **A (recomendada)** título y caja de joyas cada 50, aura nueva cada 100, rango de salas de jefes más duro en 300 y 600; B +0,5 % de poder permanente por hito (+9 % en total); C solo apariencia (título, aura, mascota).

**20 ideas para los hitos (sin aprobar; F fácil, solo servidor; M medio; D difícil, cliente o arte).** Prestigio: 1 título (M), 2 aura (M), 3 brillo de arma o alas (D), 4 anuncio a todo el servidor (F), 5 salón de la fama (F), 6 estatua en Lorencia (M), 7 color de nombre (M). Comodidad: 8 página de baúl (F), 9 inventario extra (F), 10 vale para repartir stats (M), 11 vale para repartir master (M), 12 viajes gratis (F), 13 más horas de `/offlevel` (F, cuando exista el tope). Objetos: 14 caja de joyas (F), 15 talismán o amuleto (F, §32/§35), 16 plumas y materiales de alas (F), 17 entradas a eventos (F), 18 mascota o montura exclusiva sin bono de EXP (M), 19 anillo de transformación (M). Contenido: 20 sala de jefes para veteranos (D).

**Calendario propuesto:** 150 título y joyas · 200 aura bronce · 250 baúl · 300 sala de jefes veterana · 350 talismán y entradas · 400 aura plata · 450 vales de stats y master · 500 mascota y anuncio · 550 plumas · 600 segunda sala veterana · 650 inventario · 700 título y anillo · 750 amuletos · 800 aura oro · 850 color de nombre · 900 brillo de arma · 950 caja grande de joyas · 1.000 estatua, título «Leyenda» y paso al grand reset.
Reglas propuestas: objetos ligados a la cuenta y entregados una vez por cuenta; prestigio por personaje; sin poder permanente.

**DECIDIDO (2026-12-13):** las 20 ideas anteriores quedan como **catálogo de venta** (tienda, a definir), no como premio de hitos; reemplazan al calendario propuesto. Cada hito entrega un **paquete según el reset alcanzado**: joyas, zen y premio(s) de jefe al azar; en 300 y 600 además se abren **salas de jefes para veteranos** (rango 7: 300+ resets; rango 8: 600+).

**Cantidades (sin aprobar), se reciben en el Baúl, una vez por cuenta:**

| Hitos | Zen | Joyas | Premios de jefe al azar |
|---|---|---|---|
| 150-300 | 10 millones | 5 Bless, 5 Soul | 1 |
| 350-500 | 20 millones | 10 Bless, 10 Soul, 3 Life | 1 |
| 550-750 | 30 millones | 15 Bless, 15 Soul, 5 Life | 2 |
| 800-950 | 40 millones | 20 Bless, 20 Soul, 10 Life | 2 |
| 1.000 | 100 millones | 30 Bless, 30 Soul, 15 Life | 3, uno es Pluma de Loch |

Sorteo de cada premio de jefe: entrada comodín 25 %, mascota por 1 día 20 %, talismán 20 %, amuleto protector 15 %, fruta del jefe 15 %, Pluma de Loch 5 %. Quedan fuera las bendiciones y el título del Dragón Rojo (solo del jefe). Alternativas: el doble (B) o la mitad (C) de zen y joyas.

**DECIDIDO (2026-12-13): costo del reset por tramos:** resets 1-50, 1 millón; 51-130, 2 millones; 131 en adelante, 3 millones.
Máximo de zen en el inventario: 2.000 millones (límite del cliente, `NewUICustomMessageBox.cpp` ~4582; el servidor admite 2.147). Propuesta sin aprobar: con el zen separado de la EXP, que caigan ≈5 millones por reset (con 3,8 el tramo de 3 millones se llevaría el 80 %, sin contar pociones, helper ni reparaciones).

**En qué se gasta el zen (presupuesto estimado del primer mes, cuenta gratis, 4 h al día ≈ 70 resets, con 5 millones de caída por reset).** Entran ≈350 millones de caza (jefes y eventos aparte). Salen: resets 90 · Chaos Machine 200 · pociones 30 · ayudante, reparaciones y viajes 20. Queda ≈10.
Chaos Machine (código, `ChaosMixes.cs` ~93): +10 a +15 cuesta 2 a 12 millones por intento, éxito 60/60/55/55/50/50 % (+25 con suerte), si falla el objeto se pierde. Un objeto con suerte de +9 a +15 sale en promedio ≈90 millones de zen y 44 Bless y 44 Soul (sin suerte ≈360 millones). El sumidero grande es el set +15; 7 objetos ≈620 millones, ≈3,5 meses a ese ritmo.
Caída por reset: A 5 millones (recomendada, ≈3,5 meses) · B 4 millones (≈5 meses) · C 6 millones (≈2,5 meses, bajo el mínimo de 3). Los gastos de pociones y reparaciones son supuestos sin medir.

**DECIDIDO (2026-12-13): caen ≈5 millones de zen por reset** (opción A), separados de la EXP.

**Carrera al reset 130 (presentada, sin aprobar).** «Set full» que se exige (zen medio de 7 objetos con suerte, calculado): +11 ≈52 millones · **+13 ≈220 millones (recomendado)** · +15 ≈620 millones. El set comprado en tienda no cuenta.

| Puesto | Título y aura | VIP Premium | Zen | Joyas |
|---|---|---|---|---|
| 1.º | «Pionero», aura dorada | 3 meses | 100 millones | 30 Bless, 30 Soul |
| 2.º | aura plata | 2 meses | 60 millones | 20 y 20 |
| 3.º | aura bronce | 1 mes | 40 millones | 15 y 15 |
| 4.º | solo título | 15 días | 20 millones | 10 y 10 |
| 5.º | solo título | 7 días | 10 millones | 5 y 5 |

Alternativas: B solo apariencia (título, aura, mascota); C objetos con poder (alas u objeto +15), que agranda la ventaja de quien ya va primero.

**DECIDIDO (2026-12-13), reemplaza la carrera anterior (se había entendido mal: el set full es el premio, no un requisito):** el primero en llegar a **130 resets** gana un **set full**; premios en **VIP normal** según el puesto: 30, 25, 20, 15 y 7 días (se interpretó 1.º a 5.º, con el 1.º recibiendo además el set; por confirmar).
**Reset 200 (por confirmar):** «subiremos el set al primero en llegar a 200 rr». A) el primero en 200 recibe una subida de nivel del set (propuesta: set al 130 en +11 y al 200 en +13); B) el set pasa a entregarse en 200 en vez de 130.
Tiempo estimado al 130 para quien juega sin parar: ≈8 días gratis, ≈4 con VIP Premium (×500 fija, AFK 24 h).

**DECIDIDO (2026-12-13), reemplaza los dos bloques de carrera anteriores:** al reset 130 no se entrega nada; los premios son al **reset 200**. 1.º: **set full +15, el más fuerte de su clase, y 15 días de VIP normal**. Los sets que se vendan **no se pueden tradear: son únicos de la cuenta**.
Pendiente: días de VIP del 2.º al 5.º (antes 25, 20, 15 y 7).

**Armadura más alta por clase (base local, por nivel de drop; sin contar sets ancient):** Blade Master: Dragon Knight · Grand Master: Venom Mist · High Elf: Sylphid Ray · Duel Master: Volcano · Lord Emperor: Sunlight · Dimension Master: Aura · Fist Master: Phoenix Soul. Algunos son de sockets: definir qué incluye «full» (se supone: 5 piezas +15, excelente completo, suerte y adicional; sin armas ni alas).
**A programar:** ligar a la cuenta un objeto concreto (hoy `IsBoundToCharacter` es por tipo de objeto y liga al personaje). Propuesto ligar también el set del premio.
Tiempo estimado al reset 200 jugando sin parar: ≈10 días gratis, ≈6 con VIP Premium.

**DECIDIDO (2026-12-13), premios finales al reset 200 (sin set de premio):** VIP normal 30, 25, 20, 15 y 7 días del 1.º al 5.º. Sigue en pie: los sets que se vendan no se tradean.

**Grand reset (presentado, sin aprobar).** Hoy no existe en el código. 1.000 resets ≈880 h con ×500 (≈110 días a 8 h, 55 a 16 h), estimado. Propuestas: **A (recomendada)** al llegar a 1.000, cuesta 100 millones de zen, el contador vuelve a 0 y se conserva todo; da título y aura propios de cada grand reset y los hitos de 50 se repiten; máximo 10 (≈3 años a 8 h). B cada grand reset sube 1.000 el tope por stat (hasta +10.000). C solo ranking y título.
Con 1.000 grand resets (lo pedido antes) serían unos 300 años: se propone máximo 10.

## 42. Tema 3: resumen vigente de resets (2026-12-13)

Reemplaza todo lo que §41 diga distinto.

- **Reset:** en nivel 400 vuelve a nivel 10 y conserva equipo, stats y avance (cambiar `ResetStats` a falso). Máximo 1.000. Stats llenos cerca del reset 130.
- **Costo en zen:** 1 millón (resets 1-50), 2 millones (51-130), 3 millones (131+).
- **EXP:** fija ×500; VIP ×700; VIP Premium ×900. Master ×100.
- **VIP de regalo:** 1 mes a los nuevos.
- **MOBA:** se entra con nivel 400.
- **Zen:** separado de la EXP, ≈5 millones por reset. VIP +40 % y Premium +70 % de zen (≈5 y ≈4,7 millones por reset).
- **Master:** bloqueado hasta el reset 130; después libre hasta 200, en los spawns normales; mejoras del árbol en porcentaje (≈+15 %).
- **Hitos cada 50 resets (150-1.000):** joyas, zen y premio de jefe al azar; salas de jefes para veteranos en 300 y 600.
- **Carrera:** no habrá (2026-12-14, §64 18 s); basta el mes de VIP de regalo.
- **Tienda:** las 20 ideas son catálogo de venta; los sets vendidos no se tradean y son de la cuenta.
- **Grand reset:** no habrá al abrir; se decide con el servidor en marcha (§63, pregunta 1). El tope es 1.000 resets.

**Propuestas sin confirmar:** tope de bonos de EXP ×1.500; cantidades del paquete de hitos (§41); MOBA «nivel 400 o al menos 1 reset»; que la penalización de EXP use solo el nivel normal, sin el master.

## 43. Tema 5: mapas y zonas de caza (en curso, 2026-12-13)

**Punto 1, zonas de caza (presentado, sin aprobar).**
Hoy (base local): en los mapas altos los monstruos están puestos de a uno y dispersos (Raklion 120, Aida 246, Swamp 282; ninguno tiene 5 o más juntos en 7×7). Los tiempos calculados suponen 1.500 muertes por hora, que así difícilmente se alcanzan (sin medir). El 94 % de la EXP de un reset está entre los niveles 280 y 400, y el 65 % entre 350 y 400.
Opciones: **A (recomendada)** zonas de 5, 8 y 12 monstruos en 5 mapas altos (Aida, Kanturu, Karutan, Raklion, Swamp), unas 10-15 por mapa, el resto como hoy; B zonas en todos los mapas; C sin zonas, como el juego normal. Aclarar: para el master el usuario dijo «sin spot».

**DECIDIDO (2026-12-13):**
- Zen: VIP **+40 %**, Premium **+70 %**.
- Zonas de caza: **A** (5 mapas altos), más **un mapa intermedio con 2 zonas**.
- Master: queda como está (sin zonas propias; las de Raklion y Swamp sirven a cualquiera).

**Mapa intermedio (presentado, sin aprobar):** **A (recomendada) Tarkan** (monstruos 72-93, entrada 140, campo abierto), zonas de 5 y 8; B Atlans (43-74, entrada 70); C Lost Tower (47-66, entrada 50). Con ×500 se cruza rápido: de nivel 140 a 200 son ≈50 monstruos (calculado).

**DECIDIDO (2026-12-13): zonas de caza fijas dadas por el usuario** (coordenadas verificadas como transitables). Se entiende que Lost Tower 3 y Dungeon 3 reemplazan a Tarkan como mapa intermedio.

| Mapa | Punto | Monstruo | Cantidad |
|---|---|---|---|
| Lost Tower 3 | 101,170 | Cursed Wizard (nivel 54; «como SM con set Legendary») | 12 |
| Dungeon 3 | todo el piso | los actuales: 66 (26 Poison Bull, 16 Thunder Lich, 14 Dark Knight, 8 Gorgon, 2 Elite Skeleton) | doble: 132 |
| Lorencia | 133,183 · 187,119 · 146,74 · 78,112 | Skeleton Warrior · Budge Dragon · Bull Fighter · Hound | 8 c/u |
| Noria | 148,108 · 152,76 | Chain Scorpion · Goblin | 8 c/u |
| Elveland | 111,216 · 36,158 | Hideous Rabbit · Strange Rabbit | 8 c/u |

Ojo: en 111,216 hoy aparece Strange Rabbit, no Hideous Rabbit (están en la otra mitad del mapa); se pondrá lo pedido.

**Arena (mapa 6, hoy sin monstruos): pedido del usuario: zonas en las jaulas por tramos de reset 1-130 y luego «super spot».** El terreno tiene 11 recintos cerrados (10 jaulas de ≈10×10 y una doble de 297 casillas en x 42-52, y 69-98). No se entra caminando: hace falta teletransporte con control de reset (a programar; sin cambios de cliente si es comando).
**Propuesta (sin aprobar), A recomendada:** 5 tramos de 26 resets con 2 jaulas cada uno y 8 monstruos (niveles ≈80, 95, 105, 115, 125); la jaula doble es el super spot de 131+ (16 monstruos, nivel ≈140). B: 10 tramos de 13 resets, una jaula cada uno. C: 4 tramos.
Motivo de los niveles altos: a un personaje de nivel 400 un monstruo de nivel 50 le da ≈11 veces menos EXP que uno de nivel 100 (calculado).

**DECIDIDO (2026-12-13) sobre las jaulas, reemplaza la propuesta anterior:** monstruos editados (más fuertes) solo en las jaulas, para que den pelea al tramo recomendado y maten a quien esté muy por debajo; la primera jaula es de 1-5 resets; **sin teletransporte ni bloqueo**, solo una advertencia (cartel estilo MU o aviso al cruzar la entrada según los resets). **/reset automático en el juego, sin desconectar ni usar la web.**

**Tabla propuesta (sin aprobar):** jaulas de 1-5, 6-10, 11-20, 21-30, 31-40, 41-55, 56-70, 71-90, 91-110 y 111-130 resets (una cada una, 8 monstruos) y la jaula doble como super spot 131+ (16). Puntos aproximados del personaje (clases de 5 por nivel): 2.000-12.000, 12.000-22.000, 22.000-41.000, 41.000-61.000, 61.000-80.000, 80.000-110.000, 110.000-140.000, 140.000-180.000, 180.000-220.000, 220.000-255.000. Al abrir, casi todos estarán en el tramo 1-5: las zonas de los mapas deben absorberlos.

**Técnico (revisado, sin cambiar nada):**
- Las 11 jaulas están cerradas por los cuatro lados. Hace falta abrir una puerta en `Terrain7.att` del servidor y en `World7/EncTerrain7.att` del cliente (requiere actualizar el cliente); revisar en juego si la reja queda dibujada sobre la puerta. Cartel como objeto del mapa: más trabajo. Aviso por mensaje al cruzar: solo servidor (recomendado).
- `/reset` ya existe (`ResetChatCommandPlugIn`); la función de reset está inactiva en la base local y con `LogOut` y `MoveHome` en verdadero. Poner `LogOut=false` (propuesto también `MoveHome=false`, sin confirmar) y probar que el cliente se actualice sin reconectar.
- Con `ResetStats=false` hay que dejar `PointsPerReset=0` y `ReplacePointsPerReset=false`; hoy entregan 1.500 × resets y duplicarían los puntos.

**Corrección (2026-12-13, capturas del usuario y revisión): las jaulas ya traen su entrada dibujada; solo está bloqueada por el atributo del terreno.** El paso bloqueado de la primera captura (Arena 64,121) lleva a la cancha del evento de soccer.
- El terreno del cliente (`EncTerrain7.att`) y el del servidor coinciden en los bloqueos (0 diferencias).
- **No hace falta actualizar el cliente:** el servidor puede desbloquear casillas al entrar al mapa (`IChangeTerrainAttributesViewPlugin`, paquete 0x46, que el cliente ya maneja en `ReceiveSetAttribute`) y actualizar su `WalkMap`. A programar y probar. Reemplaza lo dicho antes sobre `Terrain7.att` y cliente actualizado.
- Visualmente son 12 jaulas (3 columnas × 4 filas); las dos últimas de la columna x 42-52 (y 69-98) comparten un mismo espacio en el terreno: son el super spot.
- Pendiente al programar: coordenadas exactas de cada puerta.
- Propuesto: abrir solo las jaulas; la cancha de soccer queda cerrada.

**DECIDIDO (2026-12-13):** aprobada la tabla de jaulas por tramos de reset (10 jaulas + super spot doble), abrir las entradas de las jaulas **y abrir también la cancha de soccer** (desde el servidor, a programar). Sugerido, sin confirmar: cerrar la cancha sola mientras haya un partido.

**Monstruo de cada jaula (presentado, sin aprobar).** A (recomendada), por tramo: Lizard King, Tantallos, Iron Wheel, Death Rider, Alpha Crust, Death Beam Knight, Phantom Knight, Genocider, Dark Phoenix, Dark Mammoth; super spot: Dark Iron Knight y Dark Coolutin. B clásicos: Hound, Elite Yeti, Hell Spider, Gorgon, Ice Queen, Death Cow, Death Knight, Death Gorgon, Balrog, Hydra. C los elige el usuario. Mismo aspecto y nombre; más fuertes solo dentro de la jaula.

**Jaulas frente a Raklion (pregunta del usuario; presentado, sin aprobar).** Raklion hoy: vida 68.000-265.000, daño 1.300-2.600, defensa 800-1.440, igual para todos. **A (recomendada):** jaulas para subir de nivel (≈25 % más EXP que Raklion, solo si tus resets están en el tramo; fuera de él, la mitad) y con la mitad de objetos; Raklion para botín (drop normal). B: misma EXP y drop, solo cambia la dificultad. C: las jaulas dan más de todo (Raklion quedaría vacío). Condicionar la EXP al tramo evita que un veterano acampe en una jaula baja sin tener que bloquear la entrada.

**¿A qué jaula se parece un monstruo de Raklion? (calculado con §21-§23 y §39; calibración presentada, sin aprobar).** Con la tabla aprobada (§39), Raklion es para un personaje sin reset (19.000 de vida; los 68.000-265.000 citados antes son los valores de hoy en la base). Se parece a la jaula 1, algo más débil. Propuesta: cada jaula da a su tramo la misma pelea que Raklion a un sin reset (≈8 s por monstruo, con equipo básico igual); fuerza respecto de Raklion, tomando el reset medio del tramo: jaula 1 (1-5) ×1.7; jaula 2 (6-10) ×2.7; jaula 3 (11-20) ×3.9; jaula 4 (21-30) ×5.4; jaula 5 (31-40) ×6.9; jaula 6 (41-55) ×8.8; jaula 7 (56-70) ×10.2; jaula 8 (71-90) ×10.8; jaula 9 (91-110) ×11.0; jaula 10 (111-130) ×11.0.

**DECIDIDO (2026-12-13):**
- Jaulas calibradas así (fuerza frente a Raklion de la tabla anterior; las jaulas 7 a 10 se diferencian sobre todo subiendo el daño del monstruo).
- **Quien tenga más resets que el rango de una jaula no puede entrar**, ni caminando ni con el teleport del Soul Master. Quien tenga menos solo recibe la advertencia (lo ya decidido).

**Para programar el bloqueo:** abrir la puerta solo en el cliente de quien puede entrar (paquete 0x46 por jugador) y validar en el servidor caminata, teleport, /move e invocación del grupo (Lord Emperor). Incluido como parte del bloqueo (a probar): el veterano tampoco puede dañar desde fuera a monstruos ni jugadores de la jaula, y si al usar /reset dentro supera el rango, sale al pasillo. Con esto ya no hace falta dar menos EXP fuera del tramo para frenar a los veteranos (parte de la opción A anterior).

**DECIDIDO (2026-12-13):** en las jaulas, **25 % más de EXP que en Raklion y la mitad de objetos**; Raklion queda para el botín (drop normal). Sin penalización de EXP fuera del tramo (el veterano ya no puede entrar). A programar: la EXP puede salir del nivel del monstruo o de `ExpMultiplier` del mapa Arena; la mitad de objetos, por revisar.

**Siguiente punto (presentado, sin decidir): dónde van las zonas de los 5 mapas altos.** A (recomendada): se proponen coordenadas desde el mapa (transitables, fuera de zona segura, donde hoy viven esos monstruos) y el usuario las corrige en el juego; B: las da el usuario, como las bajas; C: empezar solo con Raklion y Swamp, probar y seguir.

**Zonas altas propuestas (2026-12-13, sin aprobar):** 60 zonas (12 por mapa; Karutan 6 + 6), 458 monstruos sumados a los de hoy. Lista en `mu-normal-zonas-altas.md` e imagen en `mu-normal-zonas-altas.png`. Sin jefes (Hell Maine excluido). Falta que el usuario las revise en el juego.

**DECIDIDO (2026-12-13): zonas de los mapas altos aprobadas** (`mu-normal-zonas-altas.md`); se ajustan al probarlas en el juego.

**DECIDIDO (2026-12-13): reaparición de 3 segundos** (se aplica a zonas y jaulas; se entiende que los monstruos sueltos siguen en 10 s). `RespawnDelay` es por monstruo, no por zona: en mapas normales hará falta programar o usar copias de los monstruos.
Efecto calculado, sin medir: máximo por hora de 6.000 / 9.600 / 14.400 (zonas de 5 / 8 / 12), ≈3 veces más que con 10 s. Con ≈3.000 monstruos por reset, un personaje que mate al instante haría un reset en ≈20 min en una zona de 8, y 130 resets en menos de una semana a 16 h (antes ≈11 días). También ≈3 veces más joyas, objetos y zen por hora.
**Propuesto (sin aprobar):** mantener 3 s y bajar joyas y zen por monstruo para que el set +15 siga costando ≥3 meses.

**DECIDIDO (2026-12-13): se compensan los 3 segundos** bajando joyas y zen por monstruo para que el set +15 siga costando ≥3 meses; cantidades en los temas 6 (objetos y drops), 7 (joyas) y 8 (zen). El zen por reset sigue siendo la referencia (≈5 millones).

**DECIDIDO (2026-12-13):** niveles de entrada como hoy, salvo **Swamp baja de 400 a 340**; la Arena sigue en 50. A programar: `WarpInfo` del servidor y la lista de viaje del cliente (`movereq`, por comprobar).

## 44. Tema 5: resumen vigente de mapas y zonas (cerrado, 2026-12-13)

- **Zonas bajas:** Lost Tower 3 (12), Dungeon 3 (doble, 132), Lorencia (4 de 8), Noria (2 de 8), Elveland (2 de 8). Coordenadas en §43.
- **Zonas altas:** 60 en Aida, Kanturu, Karutan, Raklion y Swamp (`mu-normal-zonas-altas.md`); ajustar al probar.
- **Arena:** puertas y cancha de soccer abiertas desde el servidor; 10 jaulas por tramo (1-5, 6-10, 11-20, 21-30, 31-40, 41-55, 56-70, 71-90, 91-110, 111-130) y super spot doble 131+. Más resets que el rango: no se entra; menos: solo advertencia. Jaulas calibradas frente a Raklion, +25 % de EXP y mitad de objetos.
- **Reaparición:** 3 s en zonas y jaulas, compensado con menos joyas y zen por monstruo (temas 6-8).
- **`/reset`** en el juego, sin desconectar.
- **Entrada:** como hoy; Swamp 340.
- **Sin confirmar:** monstruo de cada jaula (opción A presentada); cerrar la cancha durante un partido; que `/reset` te deje donde estás.

## 45. Tema 6: objetos y drops (en curso, 2026-12-13)

**Hoy (base local y `DefaultDropGenerator.cs`):** por muerte, 50 % zen, 30 % un objeto cualquiera, 0,01 % excelente (monstruo ≥25 niveles sobre el objeto). Cae lo que tiene nivel de caída hasta 12 niveles bajo el monstruo; el objeto sale de +0 a +3 (una vez cada 3 niveles de diferencia), opción hasta nivel 3. Con 3 s de reaparición, 30 % por muerte son ≈2.900 objetos por hora en una zona de 8 (tope calculado).

**Punto 1, qué set cae en cada mapa (presentado, sin aprobar).** A (recomendada): 5 escalones; cada escalón se reparte entre dos mapas (un set completo pide los dos), salvo el último.

| Escalón | Mapas | Blade Knight | Soul Master | Elfa |
|---|---|---|---|---|
| 1 | Lorencia, Noria, Elveland, Devias, Dungeon | Leather a Plate | Pad a Sphinx | Vine a Spirit |
| 2 | Lost Tower, Atlans, Tarkan | Dragon a Black Dragon | Legendary, Eclipse | Guardian a Divine |
| 3 | Aida, Kanturu | Dark Phoenix, Great Dragon | Grand Soul | Red Spirit |
| 4 | Karutan, Swamp | Brave, Titan | Dark Soul, Hades | Faith, Seraphim |
| 5 | Raklion | Dragon Knight | Venom Mist | Sylphid Ray |

B: como hoy (por nivel del monstruo). C: todos los mapas sueltan cualquier set y los altos con mejor calidad. Siguiente punto: cada cuánto cae (la medida debe ser por hora o por reset, no por muerte); falta aclarar «full D».

**Nexus MU (su sitio, 2026-12-13; el usuario tiene su cliente instalado, pero las probabilidades son del servidor):** EXP ×5.000, «Drop 60 %» sin explicar; no publica la probabilidad de excelente. Joyas propias: Kondar (deja el objeto full excelente, 6 opciones) y Luck, de su tienda de Goblin Points y algunos eventos y cajas. VIP Premium: +15 con 100 % de éxito.

**Opciones hoy en nuestro servidor:** +0 a +15 con Bless, Soul y Chaos Machine; adicional hasta +16 con Jewel of Life (50 %, al fallar se pierde la opción); suerte solo al caer (25 %); excelente 0,01 % por muerte, casi siempre 1 opción (máximo 2; la segunda 0,1 %) y no se pueden agregar.
**Usuario:** quiere que el excelente caiga más, sin caer full. **Propuesto (sin aprobar):** A (recomendada) excelente ≈4 veces más (0,04 %), cae con 1-2 opciones y siempre con suerte; nueva joya que agrega una opción excelente (hasta 6, con probabilidad de fallo sin romper el objeto), de jefes, eventos y jaulas, comerciable. B: caen a veces con 4-6 opciones, muy raro. C: Chaos Machine uniendo dos excelentes iguales.
El punto 1 (sets por mapa) quedó sin respuesta.

**Detalle de porcentajes (presentado, sin aprobar).** Excelente 0,04 % por muerte (hoy 0,01 %): cada 1 h 15 a 2.000 muertes/h, cada 25 min a 6.000; en jaulas, la mitad. 10 % de los excelentes con 2 opciones (hoy 0,1 %). ≈40 objetos excelentes posibles por zona (25 a nivel 148): una pieza concreta ≈cada 50 h a 2.000/h; las 5 piezas del set ≈114 h sin comerciar. Joya de opción excelente 0,003 % (cada ≈17 h a 2.000/h, ≈5,5 h a 6.000) más jefes y eventos (≈1 cada 2-3 días, supuesto). Éxito por opción 2.ª a 6.ª: 70/60/50/40/30 %, sin romper: ≈11 joyas por pieza, ≈55 el set. Jugador a 4 h/día: set excelente de 6 opciones en ≈3 meses; a 16 h/día matando rápido, en semanas (ver tema 12).
**Hallazgo:** `ExcellentItemDropLevelDelta=25` impide que caigan excelentes de objetos con nivel de caída >123 (Dragon Knight, Venom Mist, Sylphid Ray…). Propuesto ponerlo en 0.

**DECIDIDO (2026-12-13):**
- Excelentes: salen con **suerte 50 %** (se entiende que los objetos normales siguen en 25 %). Sin objeción, se toma por aprobado el resto: 0,04 %, 10 % con 2 opciones y quitar la exigencia de 25 niveles. Juntar las 5 piezas con suerte: ≈230 h sin comerciar.
- **Joya de opción excelente: costosa; no cae de monstruos comunes**, se entrega como premio (eventos aún por configurar, tema 10). Reemplaza el 0,003 %.

**Cuántas joyas entregar (presentado, sin aprobar):** set de 6 opciones ≈55 joyas. A (recomendada): ≈3 por semana a quien participa siempre → ≈4-5 meses; B ≈1 por semana → ≈1 año; C ≈5 por semana → ≈2,5 meses. Premio también de jefes. Comerciable.

**DECIDIDO (2026-12-13): ≈3 joyas de opción excelente por semana** para quien participa siempre (p. ej. misión semanal de 5 y de 10 eventos, por cuenta, más jefes; ganar un evento puede dar una extra). Eventos y horarios: tema 10.

**Siguiente punto (presentado, sin aprobar): cada cuánto caen los objetos normales.** Hoy 30 % por muerte (≈600/h a 2.000 muertes/h; hasta ≈2.900/h). A (recomendada) 3 % (≈1 por minuto; pieza concreta ≈cada 40 min); B 1 % (≈20/h, pieza ≈cada 2 h); C dejar 30 %. Riesgo de C: venderlos al NPC rompería el diseño del zen.

**DECIDIDO (2026-12-13): objeto normal en el 3 % de las muertes** (hoy 30 %).

**Siguiente punto (presentado, sin aprobar): calidad del objeto normal.** Hoy +0 a +3 según el monstruo, suerte 25 %, adicional 25 % hasta +12. A (recomendada) +0 a +4 (Bless y Soul siguen teniendo uso); B como hoy; C +1 a +9 (idea inicial del usuario, dejaría casi sin valor a Bless y Soul). Falta aclarar qué significa «full D».

**DECIDIDO (2026-12-13): el objeto normal cae de +0 a +4** (más común bajo). Suerte 25 % y adicional como hoy.

## 46. Tema 7: joyas y Chaos Machine (en curso, 2026-12-13)

**Punto 1, cada cuánto caen las joyas (presentado, sin aprobar).** Hoy: grupo de joyas 0,1 % por muerte repartido entre 10 objetos (incluye Ale, Imp, Guardian Angel, Uniria, Town Portal) → ≈0,01 % cada joya.
A (recomendada): Bless 0,03 %, Soul 0,03 %, Life 0,02 %, Chaos 0,015 %, Creation 0,005 %, sin la basura; set +15 en ≈3-4 meses a 4 h/día (2.000 muertes/h). Se necesitan ≈270 Bless, 250 Soul y 60 Chaos para 5 piezas +15 (estimado). B: el doble (≈2 meses). C: como hoy (≈1 año).

**DECIDIDO (2026-12-13): caída de joyas A** (Bless 0,03 %, Soul 0,03 %, Life 0,02 %, Chaos 0,015 %, Creation 0,005 %; sin la basura del grupo; en jaulas la mitad).

**Punto 2, fallo en la Chaos Machine +10 a +15 (presentado, sin aprobar).** Hoy: éxito 60/60/55/55/50/50 % (+25 con suerte) y al fallar el objeto desaparece. Riesgo nuevo: una pieza excelente con opciones subidas cuesta ≈11 joyas raras. A (recomendada): normales como hoy; excelentes no desaparecen, vuelven a +9. B: como hoy. C: nada desaparece, todo vuelve a +9. Gasto de joyas y zen en la máquina: igual en los tres.

**DECIDIDO (2026-12-13): si falla la Chaos Machine, el objeto excelente no se rompe y vuelve a +6** (se entiende que el normal sigue desapareciendo).

**Corrección de cálculo (simulación de 200.000 piezas con suerte, de +0 a +15):** por pieza, si se rompe (hoy) 88 Bless, 66 Soul, 15 Chaos y 3,8 objetos; volviendo a +9: 56 / 50 / 15; volviendo a +6: 71 / 66 / 15 y 1 objeto. Lo dicho antes (270 Bless y 250 Soul el set) era corto: son ≈355 Bless y 330 Soul (excelente) o 440 y 330 (normal). Con 0,03 % el set +15 tarda ≈5 meses a 4 h/día sin eventos ni comercio. **Propuesto:** Bless y Soul a 0,04 % (≈3,7 meses).

**DECIDIDO (2026-12-13): Bless y Soul se quedan en 0,03 %** (a 16 h/día el set +15 excelente tomaría ≈5 semanas; a 4 h/día ≈5 meses).

**Bless y Soul hoy (base local):** Bless 100 % hasta +6. Soul +6→+9: 50 % por nivel (75 % con suerte); al fallar en +6 baja a +5, en +7 o +8 baja a +0. De +6 a +9 de una vez: 12 % sin suerte, 42 % con suerte; gasto medio 14 Soul y ≈22 Bless sin suerte, 5,5 Soul y ≈5 Bless con suerte. (Presentado: dejarlo así.)

**DECIDIDO (2026-12-13): Bless y Soul quedan con las probabilidades de hoy.**

**Punto 3, alas (presentado, sin aprobar).** Hoy (`ChaosMixes.cs`): ala 1 = arma del Caos (+4 con adicional) + Chaos (Bless/Soul suben el %); ala 2 = ala 1 + Pluma de Loch (0,5 % ya decidido, más Fénix) + Chaos + excelentes opcionales, 5 millones, máx. 90 %, al fallar desaparece todo; ala 3 = dos etapas, máx. 60 % y 40 %, al fallar baja el ala. A (recomendada): al fallar el ala 2 se conserva el ala 1 (vuelve a +6), se pierden pluma, joyas y zen; y las alas de +10 a +15 tampoco se rompen (vuelven a +6). B: como hoy. C: se conserva intacta.

**DECIDIDO (2026-12-13): alas B, como hoy** (en el 2.º nivel al fallar se pierde todo).

**Alas de 3.º nivel hoy (`ChaosMixes.cs`, respuesta al usuario):** Pluma de Cóndor = etapa 1 (alas 2.º +9 con adicional + objeto ancient +7 con adicional + Chaos + Creation + 10 Soul empaquetadas; máx. 60 %, 200.000 de zen por punto de %). Etapa 2 = Pluma de Cóndor + excelente +9 con adicional + Chaos + Creation + 10 Soul + 10 Bless + Flame of Condor (0,1 % en Barracks of Balgass; falta revisar cómo se entra) → máx. 40 %.

## 47. Tema 8: zen por venta a comerciantes (presentado, sin aprobar, 2026-12-13)

Precio de venta hoy (`ItemPriceCalculator`): Bless 3.000.000, Soul 2.000.000, Chaos 270.000; objeto de nivel alto ≈100.000 (estimado). Con el 3 % (60 objetos/h a 2.000 muertes/h) vender todo da ≈6-8 millones por hora, más que los 5 millones por reset presupuestados. A (recomendada): comerciantes pagan la décima parte por objetos y joyas (servidor y cliente, que calcula el precio que muestra). B: mantener precios y quitar el zen que cae por reset. C: dejar como está.

**DECIDIDO (2026-12-13): los comerciantes pagan la décima parte** por objetos y joyas (servidor y cliente). Comprar en tiendas no cambia.

## 48. Resumen vigente de objetos, joyas y zen (2026-12-13)

- **Caída:** objeto normal 3 % por muerte, de +0 a +4. Excelente 0,04 %, 10 % con 2 opciones, suerte 50 %, sin la exigencia de 25 niveles. En jaulas, la mitad.
- **Joya de opción excelente:** nueva, solo premio (≈3 por semana a quien participa siempre); hasta 6 opciones, éxito 70/60/50/40/30 %.
- **Joyas:** Bless 0,03 %, Soul 0,03 %, Life 0,02 %, Chaos 0,015 %, Creation 0,005 %. Bless y Soul con las probabilidades de hoy.
- **Chaos +10 a +15:** el excelente no se rompe, vuelve a +6; el normal como hoy. **Alas:** recetas como hoy.
- **Zen:** ≈5 millones por reset (VIP +40 %, Premium +70 %); comerciantes pagan la décima parte.
- **Sin confirmar:** sets por mapa (§45, escalera A presentada); «full D»; entradas de eventos vendidas hechas; contador de mala suerte.

## 49. Tema 9: mercado (en curso)

**Punto 1, comisión del mercado global (presentado, sin aprobar).** Hoy solo hay intercambio directo y tienda personal con el vendedor conectado. Visión del usuario: mercado global tipo NosBazar. A (recomendada) 5 % de comisión al vender, publicación de 3 días, 10 por cuenta; B 2 %; C 10 %.

**DECIDIDO (2026-12-13): mercado global con 5 % de comisión**, publicación de 3 días, máximo 10 por cuenta, pago en zen; los objetos que vendamos no se pueden publicar. A programar (servidor y ventana propia en el cliente). Con esto el tema 9 queda cerrado en lo principal; sigue el tema 10, eventos (ahí entran las joyas excelentes y las entradas vendidas hechas).

## 50. Pendientes al 2026-12-13 (para continuar)

**Sigue:** tema 10, eventos (dónde salen las ≈3 joyas excelentes por semana; entradas de evento vendidas hechas; Chaos Castle como fuente de ancient); después 11 endgame, 12 AFK (frenar a quien farmea 16 h) y 13 operación.

**Presentado y sin confirmar:**
- Sets por mapa: 5 escalones (§45, opción A). El usuario no respondió.
- Monstruo de cada jaula (opción A, §43); cerrar la cancha de soccer durante un partido; que `/reset` deje donde estás.
- Resets (§42): tope de bonos de EXP ×1.500; cantidades del paquete de hitos; MOBA «nivel 400 o al menos 1 reset»; que el master no reduzca la EXP normal.

**Por aclarar o revisar:** qué es «full D»; contador de mala suerte; cómo se entra a Barracks of Balgass (Flame of Condor); premios y horarios de eventos.

**Antes de publicar:** estructura de revisión en vivo (`mu-normal-revision-en-vivo.md`). Nada del juego se ha modificado todavía: todo es diseño.

## 51. Tema 10: eventos (en curso, 2026-12-13)

**Hoy (código y base local, sin probar en juego).** Horas del reloj del servidor.

| Evento | Cuándo | Entra por | Cupo | Entrada | Premio |
|---|---|---|---|---|---|
| Blood Castle (8 salas) | cada 2 h | nivel 15 a 400 | 10 por sala | Invisibility Cloak (se fabrica) | EXP fija, zen 20.000-250.000, arma del Arcángel |
| Devil Square (7 salas) | cada 4 h | nivel 15 a 400 | 10 por sala | Devil's Invitation (se fabrica) | EXP y zen según puesto |
| Chaos Castle (7 salas) | cada 1 h | nivel 15 a 400 | 70 | Armor of Guardsman (se vende) + 25.000 a 1 millón | ganador: 1 joya (90 %) y ancient (20 % a 70 %, salas 2-7) |
| Happy Hour | cada 6 h, 1 h | todos | — | — | EXP ×1,5 |
| Invasión dorada | cada 4 h | todos | — | — | Box of Luck y Box of Kundun +1 a +5 |
| Dragón Rojo | 02, 08, 14 y 20 h | todos | — | — | objetos |
| White Wizard | cada 2 h de 12 a 22 h | todos | — | — | Jewel of Bless |
| Castle Siege | programado y activo | gremios | — | — | castillo |

Sin lógica de evento (solo mapas o piezas sueltas): Illusion Temple, Kanturu, Crywolf, Doppelganger, Imperial Guardian.

**Choques con lo ya decidido:**
- Una sola sala por tramo y 10 cupos en Blood Castle y Devil Square; con resets casi todos quedan en el tramo alto (calculado: el 65 % de la EXP está entre los niveles 350 y 400).
- La EXP de los eventos es fija (no usa ×500): no aporta casi nada.
- Box of Kundun da excelente con 20 %: 60 cajas por invasión ≈ 12 excelentes, ≈70 al día si se matan todos (calculado). Choca con §48; falta decidir.

**Orden propuesto:** 1 salas y tramos · 2 entradas vendidas hechas · 3 premios y joyas excelentes · 4 Chaos Castle y ancient · 5 invasiones y Happy Hour · 6 calendario (con los jefes, §28).

**Punto 1, quién entra a cada sala (presentado, sin aprobar).** A (recomendada): los 6 rangos de las salas de jefe (§28), se abre otra copia al llenarse y los monstruos se ajustan al rango. B: tramos por nivel como hoy, con copias al llenarse. C: los 11 tramos de resets de las jaulas (§43).


**DECIDIDO (2026-12-13):**
- Orden: 1 salas · 2 entradas vendidas hechas · 3 premios y joyas excelentes · 4 Chaos Castle y ancient · 5 invasiones y Happy Hour · 6 calendario. Además se verifica **cada evento y su premio**.
- **Illusion Temple, Kanturu, Crywolf, Doppelganger e Imperial Guardian tienen que funcionar** (a programar; el cliente no se ha revisado). Propuesto: definirlos uno por uno después del punto 5 y antes del calendario, en ese orden: Illusion Temple, Doppelganger, Imperial Guardian, Crywolf, Kanturu.
- **La EXP de los eventos usa el multiplicador del server (×500)**, para incentivar ir a subir allí. Calculado: el premio final de Blood Castle 8 pasaría de ≈0,48 a ≈240 millones (≈6 % de un reset); Devil Square 6, 1.er puesto, ≈12 millones (≈0,3 %). Las muertes dentro ya usan el multiplicador. Las cantidades base se ven en el punto 3.
- **Salas: A, con rangos y copias.** El usuario pidió 8 rangos y cortes 61-90 y 91+. Con eso y los anteriores salen 7; **propuesto, sin confirmar**, partir 21-60: nivel 30-200 sin reset · 201-400 sin reset · 1-5 · 6-20 · 21-40 · 41-60 · 61-90 · 91+ resets (con 1 o más resets manda el número de resets, no el nivel). Se entiende que las salas de jefe (§28) usan los mismos rangos.
- **Los rangos se anuncian explicando el porqué** (pedido del usuario: decir solo «los veteranos no aplastan al nuevo» puede caer mal).

**Texto para los jugadores (propuesto):**
> **Salas por rango: compites con los de tu tamaño.** En los eventos gana quien más mata o quien queda en pie. Si en la misma sala entran un personaje con 100 resets y uno sin reset, el veterano acaba con todo antes de que el nuevo alcance a pegar: el nuevo no gana nada y deja de ir, y el evento se va quedando vacío. Si eres veterano no pierdes nada: tienes monstruos y rivales a tu altura y premios mayores, porque el premio crece con el rango. Si eres nuevo, puedes ganar desde tus primeras horas. Tu sala se asigna sola.

Compromiso que sale del texto: en el punto 3 el premio tiene que crecer con el rango.

**Invasión dorada (presentado, sin aprobar).** Corrige lo anterior: ≈70 excelentes al día en todo el servidor es ≈+20 % sobre lo que dan 100 jugadores cazando 4 h (calculado); el problema es que los acapara quien mata más rápido. A (recomendada): cada 4 h; cada tipo de monstruo dorado es de un rango (quien tiene más resets no le hace daño, como en las jaulas), el Golden Dragon para todos; la caja mejora con el rango (Box of Luck a Kundun +5), va a quien hizo más daño y máximo 3 por cuenta por invasión. B: abierta como hoy, máximo 3 por cuenta. C: como hoy con la mitad de cajas.

**DECIDIDO (2026-12-13): invasión dorada, un mapa por rango.** Se entiende aprobada la opción A completa y la división 21-40 / 41-60: cada 4 h; quien tiene más resets que el rango no daña sus dorados (quien tiene menos sí puede intentarlo); la caja mejora con el rango, va a quien hizo más daño y máximo 3 por cuenta por invasión; Golden Dragon para todos; aviso personal a cada jugador con su mapa. Los mapas no se bloquean.

| Rango | Mapa | Dorado |
|---|---|---|
| Sin reset, 30-200 | Lorencia | Golden Budge Dragon |
| Sin reset, 201-400 | Noria | Golden Goblin |
| 1-5 | Devias | Golden Soldier |
| 6-20 | Lost Tower | Golden Titan |
| 21-40 | Atlans | Golden Vepar |
| 41-60 | Tarkan | Golden Lizard King |
| 61-90 | Aida | Golden Wheel |
| 91+ | Kanturu | Golden Tantallos |

**Punto 2, entradas vendidas hechas (presentado, sin aprobar).**
Hoy (código): Invisibility Cloak = Scroll of Archangel + Blood Bone + Chaos (80 %, 50.000 a 1.050.000 de zen); Devil's Invitation = Devil's Eye + Devil's Key + Chaos (80/70 %, 100.000 a 2.000.000); Armor of Guardsman se vende hecha y la entrada cobra 25.000 a 1 millón. Piezas: caen de monstruos o se compran (Lumen). Cada entrada tiene un nivel que calza con su sala.
A (recomendada): una entrada por evento, sin nivel, hecha en la tienda, precio único 200.000; sirve para la sala propia (≈42 millones al mes a 7 entradas diarias, ≈12 % del zen de un jugador de 4 h; calculado). B: sin objeto, se paga zen al entrar. C: se mantiene la fabricación y además se vende hecha al doble. Falta revisar cómo muestra el cliente las salas y entradas (hoy por nivel).

**DECIDIDO (2026-12-13): entradas A.** Una entrada por evento, sin nivel, vendida hecha a 200.000 de zen, para la sala propia; sin fabricación (se entiende que Chaos Castle deja de cobrar aparte al entrar). Ojo: la «entrada comodín» (premio del Balrog, §29, y del sorteo de hitos, §41) ahora vale solo 200.000: revisar en premios.

**Punto 3a, cómo se entregan las ≈3 joyas de opción excelente por semana (presentado, sin aprobar).** A (recomendada): misiones semanales por cuenta: 5 eventos = 1, 12 eventos = 1, 3 jefes = 1; ganar un evento da 10 % de una extra, máximo 1 extra por semana. B: solo sorteo entre ganadores. C: puntos por evento y jefe canjeables en un NPC. En los tres, cuenta solo si se participa de verdad (como el mínimo de 2 % de daño de los jefes); al Baúl; se reinicia el lunes.

**DECIDIDO (2026-12-13): joyas excelentes A.** Misiones semanales por cuenta: 5 eventos = 1 joya, 12 eventos = 1, 3 jefes = 1; ganar un evento da 10 % de una extra (máximo 1 extra por semana). Cuenta solo la participación real; al Baúl; se reinicia el lunes. A programar.

**Premio de Blood Castle (presentado, sin aprobar).**
Hoy (código, sin probar): 10 por sala; hay que romper la puerta, la estatua, y devolver el arma del Arcángel. Gana quien la entrega y su grupo. EXP fija (puerta, estatua, éxito y segundos sobrantes), zen 20.000-250.000 al ganador y la mitad aprox. a los demás, y 1 Jewel of Chaos al grupo ganador vivo.
A (recomendada): si alguien entrega el arma, ganan todos los que participaron de verdad y siguen vivos; el que la entrega suma 1 joya. B: como hoy. C: según puntaje, los 3 primeros reciben más.
Cantidades propuestas (rangos 1-2 / 3-4 / 5-6 / 7-8): joyas 1 / 1 / 2 / 2 (Chaos, Bless o Soul al azar); zen 300.000 / 400.000 / 600.000 / 800.000; EXP final ≈1/4 de un reset al ganar y ≈1/10 al perder, ya con ×500 (las cantidades de hoy ×500 darían solo ≈2-6 %), más las muertes. Calculado: con 1 victoria al día el set +15 excelente baja de ≈4,9 meses a ≈3,8-4,3 (4 h/día; corrige el ≈3,3-4 anterior, que contaba cada joya como Bless o Soul). Lo que limita es Bless y Soul (355 y 330 joyas, ≈2,4 de cada una al día cazando); Chaos sobra (75 joyas, ≈2 meses). Todos los eventos juntos pueden dar hasta ≈1,2 Bless y ≈1,2 Soul al día sin bajar de 3 meses (mínimo decidido).

**DECIDIDO (2026-12-13): Blood Castle A con las cantidades propuestas** (ganan todos los que participaron y siguen vivos; quien entrega el arma suma 1 joya; joyas, zen y EXP según la tabla anterior).

**Premio de Devil Square (presentado, sin aprobar).**
Hoy (código, sin probar): 10 por sala, 20 min de oleadas, puntos por muerte; premian 4 puestos con EXP fija y zen; sin joyas. **Error encontrado:** `DevilSquareContext.GameEndedAsync` ordena por puntaje ascendente (`OrderBy`), así que el premio de 1.º va a quien menos puntos hizo; corregir al programar (`OrderByDescending`, como Blood Castle).
A (recomendada): quien participa de verdad recibe Chaos (1 / 1 / 2 / 2 según rango 1-2 / 3-4 / 5-6 / 7-8), zen 200.000 / 300.000 / 400.000 / 500.000 y EXP final ≈1/10 de un reset; además el 1.º suma 2 joyas Bless o Soul y 2.º-3.º suman 1, con EXP ≈1/4. El 1.º recibe el doble de zen. B: como hoy, solo 4 puestos, con joyas. C: meta de sala: si el grupo llega a un puntaje ganan todos, y el 1.º suma extra. Calculado: con 1 Devil Square al día un jugador medio suma ≈0,2 Bless y ≈0,2 Soul, dentro del tope de 1,2 junto a Blood Castle; quien gane siempre irá más rápido.

## 52. Tema 10: resumen vigente y pendientes (2026-12-13, para continuar)

**Decidido** (detalle en §51):
- Orden: salas · entradas · premios y joyas excelentes · Chaos Castle y ancient · invasiones y Happy Hour · calendario. Se verifica cada evento y su premio.
- Illusion Temple, Kanturu, Crywolf, Doppelganger e Imperial Guardian tienen que funcionar (orden propuesto sin confirmar: Illusion Temple, Doppelganger, Imperial Guardian, Crywolf, Kanturu).
- EXP de eventos con ×500.
- Salas por rango (8): sin reset 30-200 y 201-400; 1-5; 6-20; 21-40; 41-60; 61-90; 91+. Copias al llenarse. Se anuncia explicando el porqué (texto en §51).
- Invasión dorada: cada 4 h, un mapa por rango (tabla en §51), caja mejor según rango, a quien más daño hizo, máximo 3 por cuenta.
- Entradas: hechas, sin nivel, 200.000 de zen.
- Joyas excelentes: misiones semanales (5 eventos, 12 eventos, 3 jefes; +10 % extra al ganar).
- Blood Castle: ganan todos los que participan y siguen vivos; joyas 1/1/2/2, zen 300-800 mil, EXP ≈1/4 de reset (1/10 al perder).

- Devil Square: opción A (todos los que participan, extra a los 3 primeros; cantidades en §51).

**Pendiente:** Chaos Castle y ancient (siguiente); Happy Hour, Dragón Rojo, White Wizard y Castle Siege; los 5 eventos nuevos; calendario con los jefes. Revisar: premio «entrada comodín» (ahora vale poco); ventana del cliente por rangos; probar los eventos en juego; corregir el orden del puntaje de Devil Square al programar. Tope: eventos juntos ≤ ≈1,2 Bless y ≈1,2 Soul al día.

**Después del tema 10:** 11 endgame, 12 AFK, 13 operación. El juego no se ha modificado.

**DECIDIDO (2026-12-13): Devil Square A con las cantidades propuestas.**

## 53. Tema 10: Chaos Castle y ancient (en curso, 2026-12-13)

**Hoy (código, sin probar en juego).**
- Cada hora, 7 salas, hasta 70 jugadores, **mínimo 1**. 5 min para entrar, 10 de juego. La arena se completa hasta 100 con monstruos; todos contra todos, sin grupo; sin Uniria, Dino, Fenrir ni anillos de transformación. El suelo se achica al quedar 40, 30 y 20; caer es morir; un monstruo al morir puede empujar.
- Gana el último en pie (sin monstruos vivos) o, al acabar el tiempo, el superviviente con más puntos (monstruo 2, jugador 1). Quien muere no recibe nada.
- Durante la partida los monstruos sueltan Bless y Soul al suelo: de 2 (sala 1) a 5 (sala 7) por partida.
- Ganador: 1 joya al azar (90 %: Chaos, Bless, Soul, Creation o Life) y 1 ancient (salas 2-7: 20 % a 70 %).
- Ancient: 36 sets, ≈110 objetos base distintos; sale uno al azar de todos, sin importar sala ni clase, +0. Es la única fuente de ancient en el código. Una pieza concreta sale 1 de cada ≈110-220 ancient (calculado). El ancient +7 con adicional también es material de las alas de 3.º (§46).

**Problemas:** un jugador solo puede entrar, matar monstruos y ganar (con salas por rango y copias habrá salas casi vacías); las joyas del suelo, cada hora, rompen el tope de eventos (≈1,2 Bless y 1,2 Soul al día); el premio no crece con el rango salvo la probabilidad.

**Punto 4a, quién gana y qué recibe (presentado, sin aprobar).**
- A (recomendada): ancient y joyas solo con 5 o más jugadores en la sala (con menos se juega, pero solo EXP). Ganador: ancient con 40 / 60 / 80 / 100 % (rangos 1-2 / 3-4 / 5-6 / 7-8), 1 / 1 / 2 / 2 joyas Bless o Soul, zen 500 / 700 / 900 mil / 1,2 millones y EXP ≈1/4 de reset. Todo el que hizo al menos 6 puntos, aunque muera: EXP ≈1/20 de reset. Premio de ganador máximo 1 vez al día por cuenta. Los monstruos dejan de soltar joyas.
- B: como hoy (solo el ganador, mismas probabilidades), con mínimo 5 jugadores y la mitad de joyas en el suelo.
- C: por puesto: 1.º ancient 60 %, 2.º y 3.º 30 %, resto de participantes 3 % (hay que registrar el orden de muerte).

**Siguiente, 4b:** qué ancient sale y cómo se junta un set (hoy al azar entre los 36 sets). Al programar: si la sala se cancela hay que devolver la entrada (hoy solo se devuelve el zen).

**DECIDIDO (2026-12-13): Chaos Castle A sin el mínimo de 5.** Quien entra solo también puede ganar el ancient (el usuario: no es fácil porque los monstruos empujan). Se mantiene el resto de A: ancient 40/60/80/100 % por rango, 1/1/2/2 Bless o Soul, zen 500 mil a 1,2 millones, EXP ≈1/4 de reset, participación ≈1/20 con 6 puntos, máximo 1 premio de ganador al día por cuenta y sin joyas de los monstruos.

**Hallazgo (código, sin probar en juego), punto presentado sin decidir:** el empujón ocurre solo cuando muere un monstruo (50 %, a 3 casillas o menos) y el suelo se achica solo con muertes. Un jugador solo que no mata nada y sobrevive los 10 minutos gana igual. Propuesto: A (recomendada) solo hay ganador si no queda ningún monstruo vivo; B el ganador debe haber matado al menos 30; C dejarlo como está.

**DECIDIDO (2026-12-13): A, solo hay ganador si no queda ningún monstruo vivo.** La participación se paga igual. Al programar: comprobar que ningún monstruo quede fuera de alcance al achicarse el suelo (hoy, si no logra moverlo, queda sobre el vacío y nadie podría ganar).

**Punto 4b, qué ancient sale (presentado, sin aprobar).** Sets por clase en el código: Caballero 12, Elfa 10, Mago 8, Gladiador, Lord e Invocadora 2 propios cada uno (comparten algunos), Rage Fighter ninguno propio (usa Leather, Scale, Brass y Plate).
- A (recomendada): cae una pieza al azar que la clase del ganador pueda usar, y cada victoria da 1 ficha (aunque no salga ancient); con 10 fichas se elige la pieza exacta. Un set de 5 piezas: máximo ≈50 victorias (calculado).
- B: de la clase del ganador, al azar, sin fichas. Caballero: 5 piezas concretas ≈114 ancient (calculado con ≈50 piezas), ≈4 a 10 meses a 1 victoria por día según rango.
- C: como hoy (cualquier clase) y se completa comerciando.

**Siguiente, 4c:** fuerza de los bonos de set (hoy fijos: +10 fuerza, +20 defensa, +30 daño; con stats de miles casi no se notan).

**DECIDIDO (2026-12-13): ancient B, de la clase del ganador, al azar y sin fichas.** Sale cualquier pieza de set ancient que la clase del ganador pueda usar (se entiende que el Rage Fighter recibe las de Leather, Scale, Brass y Plate). Sigue el 4c.

**Punto 4c, fuerza de los bonos ancient (presentado, sin aprobar).**
Hoy (`AncientSets.cs`, sin probar en juego): tres capas. (1) La pieza trae un extra de defensa o daño (unos pocos puntos). (2) Cada pieza suma +5 o +10 a un stat. (3) Bonos de set desde 2 piezas (con N piezas, los primeros N-1 bonos; completo, todos). Los bonos planos (stat, daño, defensa, vida) casi no se notan con stats de miles; los porcentajes (daño doble hasta 20 %, crítico hasta 20 %) sí, así que hay sets fuertes y sets inútiles. Además los sets son de escalones bajos y medios (Leather a Plate y Dragon en el Caballero), con defensa base muy inferior a Dragon Knight y compañía.
**Error confirmado (código y base local):** el 6.º bono de Kantata es `ExcellentDamageChance` = 10 (1.000 %) en vez de 0,10: con el set completo todos los golpes salen excelentes. Corregir al programar.
Común a las tres opciones: bonos en porcentaje, pieza ancient con la base del escalón más alto de la clase, los sets chicos dan su parte proporcional (se pueden combinar dos) y corregir Kantata. La opción fija cuánto vale un equipo ancient completo frente al mejor set excelente de la clase (+15, 6 opciones): A (recomendada) ≈+10 % de daño y aguante; B igual de fuerte, distinto estilo; C ≈+30 %.
**Pendiente relacionado:** hoy un ancient que no es excelente se rompe si falla la Chaos Machine +10 a +15 (§46).

**DECIDIDO (2026-12-13): sets ancient A.** Un equipo ancient completo queda ≈+10 % en daño y aguante sobre el mejor set excelente de la clase (+15, 6 opciones). Bonos en porcentaje, pieza ancient con la base del escalón más alto de la clase, sets chicos con parte proporcional (se pueden combinar dos) y corregir Kantata (10 → 0,10). Los porcentajes de cada set se ajustan probando. Con esto Chaos Castle y ancient quedan cerrados, salvo la rotura en la Chaos Machine (pendiente). Sigue Happy Hour.

**Happy Hour (presentado, sin aprobar).**
Hoy (`HappyHourPlugIn.cs` y base local, sin probar en juego): activo; 00:05, 06:05, 12:05 y 18:05 (hora del servidor), 1 hora, EXP ×1,5 normal y master; no toca zen, joyas ni objetos; aviso en inglés. Con ×500 queda ×750 (VIP ×1.050, Premium ×1.350).
A (recomendada): 2 al día, 13:00 y 21:00, 1 hora, EXP ×1,5; nada más. B: como hoy. C: como A más joyas ×1,5 (quien juega 4 h/día y toma una juntaría el set +15 ≈2-3 semanas antes; calculado). Común: aviso en español y 5 minutos antes.

**DECIDIDO (2026-12-13): Happy Hour A.** 2 al día, 13:00 y 21:00 (hora del servidor), 1 hora, EXP ×1,5 normal y master, sin tocar joyas, objetos ni zen; aviso en español y 5 minutos antes. A programar. Sigue Dragón Rojo.

**Invasión Dragón Rojo (presentado, sin aprobar).**
Hoy (código y base local, sin probar en juego): activa; 02, 08, 14 y 20 h, 30 min; 5 dragones de nivel 47 y 15.000 de vida en Lorencia, Noria o Devias al azar; **cada dragón suelta siempre 1 joya** (Chaos, Bless o Soul) = hasta 20 al día, que se lleva quien llegue primero (rompe el tope de joyas). El Dragón Rojo ya es el jefe 8 (§36) y con la rotación de jefes (§28) sale cada 5 h.
A (recomendada): se apaga la invasión; queda solo el jefe 8. B: se mantiene como espectáculo, sin joyas. C: se mantiene con joyas pero como la invasión dorada (por rango, a quien hizo más daño, máximo 1 por cuenta).

**DECIDIDO (2026-12-13): Dragón Rojo A.** Se apaga la invasión de 4 al día; queda solo el jefe 8 (§36). A programar. Sigue White Wizard.

**White Wizard (presentado, sin aprobar).**
Hoy (código y base local, sin probar en juego): activo; 12, 14, 16, 18, 20 y 22 h, 30 min; en Lorencia, Noria o Devias (uno al azar); 1 White Wizard (nivel 87, 26.000 de vida) que suelta siempre 1 Jewel of Bless, más 25 ogros (nivel 70-74) que sueltan con 80 % el Wizard's Ring (+10 % de daño, +10 de velocidad, se gasta, ligado, 1 por personaje). No reaparecen. Son 6 Bless al día para quien llegue primero.
A (recomendada): 2 al día; la Bless se sortea entre los que pegaron de verdad, máximo 1 por cuenta al día; el anillo como hoy. B: apagarlo. C: como hoy (6 al día) sin la Bless, solo el anillo.

## 54. Tema 10: resumen vigente y pendientes (2026-12-13, noche; reemplaza §52)

**Decidido:** salas por rango, entradas, joyas excelentes, Blood Castle, Devil Square e invasión dorada (ver §52) · Chaos Castle A sin mínimo de jugadores y solo hay ganador si no queda ningún monstruo vivo; ancient de la clase del ganador, al azar, sin fichas (§53) · sets ancient A (≈+10 % sobre el mejor set excelente; corregir Kantata) · Happy Hour A (13:00 y 21:00, EXP ×1,5) · invasión Dragón Rojo A (se apaga; queda el jefe 8).

**Sigue:** White Wizard (presentado en §53, el usuario no ha elegido A, B o C) → Castle Siege → los 5 eventos que hay que hacer funcionar (orden propuesto sin confirmar: Illusion Temple, Doppelganger, Imperial Guardian, Crywolf, Kanturu) → calendario de eventos y jefes.

**Pendiente de revisar:** hoy un ancient no excelente se rompe si falla la Chaos Machine +10 a +15; la «entrada comodín» ahora vale poco; ventana del cliente por rangos; corregir el orden del puntaje de Devil Square; probar los eventos en juego. Tope: eventos juntos ≤ ≈1,2 Bless y ≈1,2 Soul al día.

**Después del tema 10:** 11 endgame, 12 AFK, 13 operación. El juego no se ha modificado: todo es diseño.

**DECIDIDO (2026-12-13): White Wizard A.** 2 veces al día (horas en el calendario); la Bless se sortea entre los que pelearon de verdad, máximo 1 por cuenta al día; el anillo como hoy. A programar. Sigue Castle Siege.

**Castle Siege (presentado, sin aprobar).**
Hoy (código y base local, sin probar en juego ni revisar el cliente): programado y activo; semanal: inscripción el lunes, marcas el miércoles, batalla el sábado 20:00-22:00; inscribirse pide líder con nivel 200 (nivel actual + master: recién reseteado no puede) y 20 miembros; hasta 3 gremios atacantes, elegidos por marcas×5 + miembros + nivel del líder/4; la corona se sostiene 30 s.
**Huecos:** la marca (Sign of Lord = Rena +3) no la suelta ningún monstruo ni la vende ninguna tienda, y un gremio sin marcas no entra como atacante (deducido del código). El ganador no recibe nada: sin premio configurado, sin puntos de gremio, los impuestos se guardan pero no se aplican y Land of Trials no queda reservado.
A (recomendada): sin marcas, gremio de 10, líder de cualquier nivel con 1+ reset o nivel 200; sábado, 1 hora; el gremio ganador luce título y aura la semana, cada miembro que participó recibe 1 joya de opción excelente y zen; los demás participantes, algo de zen; máximo 1 premio por cuenta por semana. B: como el MU original: impuestos (parte de la comisión del mercado), Land of Trials reservado y marcas que se cazan. C: apagarlo hasta que haya al menos 3 gremios.

**DECIDIDO (2026-12-13): Castle Siege B**, como el MU original: impuestos al dueño, Land of Trials reservado y marcas que se cazan. A programar. Faltan los detalles.

**Detalles de Castle Siege (presentado, sin aprobar).** Land of Trials hoy tiene monstruos de nivel 75 a 102 (bajos para el endgame).
Común: gremio de 10; líder con 1+ reset o nivel 200; batalla de 1 hora el sábado; marca en 1 de cada 1.000 muertes (≈8 al día jugando 4 h), no se venden ni se tradean; lo recaudado se reparte en partes iguales entre los miembros que pelearon; monstruos de Land of Trials subidos a nivel de endgame.
A (recomendada): el dueño recibe 1 de los 5 puntos de la comisión del mercado; Land of Trials +10 % de EXP. B: 2 puntos; +25 % de EXP y joyas ×1,25. C: 2 puntos, +25 % de EXP y joyas ×1,25, y además impuesto en tiendas y Chaos Machine fijado por el dueño.

**DECIDIDO (2026-12-13): detalles de Castle Siege A** (1 punto de la comisión para el gremio dueño, Land of Trials +10 % de EXP y el resto de lo común). A programar.

**Drop de ancient (idea del usuario, presentado sin aprobar).** Se entiende que es en Land of Trials; hoy la única fuente es Chaos Castle. Pieza de la clase de quien mata. Calculado a 2.000 muertes/h y 4 h/día: A (recomendada) solo Land of Trials, 0,001 % (≈2-3 al mes); B solo Land of Trials, 0,005 % (≈12 al mes, el castillo pasa a ser la fuente principal); C en todas las zonas altas para todos, 0,0005 % (≈1 al mes).

**DECIDIDO (2026-12-13): drop de ancient A.** Solo en Land of Trials, 0,001 % por muerte, de la clase de quien mata. A programar. Con esto Castle Siege queda cerrado. Sigue Illusion Temple.

**Illusion Temple (presentado, sin aprobar).**
Hoy (código y base local, sin probar): no se puede jugar. Hay 6 mapas con sus 11 estatuas, la receta de la entrada, los mensajes del protocolo y el cliente con las ventanas (entrada, marcador, resultado; `w_CursedTemple.cpp`, `NewUICursedTemple*`); falta la lógica del evento en el servidor.
MU original (de memoria general, por verificar al programar): dos equipos, robar la reliquia de la estatua y llevarla a la base, 15 min, poderes especiales del evento.
Común: entrada 200.000, EXP ×500, cuenta para las misiones semanales, morir no cuesta zen; premio: ganadores 1 joya (Chaos, Bless o Soul; máximo 1 al día), zen y EXP ≈1/4 de reset; perdedores zen y ≈1/10.
A (recomendada): modo reliquia, de 3 contra 3 a 5 contra 5 (empieza con 6), 4 salas juntando rangos (1-2, 3-4, 5-6, 7-8), equipos repartidos parejos; los poderes especiales en una segunda etapa. B: como el original, 5 contra 5 exacto y 8 rangos (cuesta llenar). C: solo dos equipos a matarse, gana el que más mata (menos trabajo, pierde la gracia).

**DECIDIDO (2026-12-13): Illusion Temple A** (modo reliquia 3v3 a 5v5, 4 salas). El premio queda en revisión.

**Premio de los eventos (objeción del usuario: nadie jugaría por 1 joya). Presentado, sin aprobar.** Comparación (estimada; reset ≈45 min de caza): 1/4 de reset = ≈11 min de caza para un evento de 10-15 min más espera; perder (1/10) rinde menos que cazar; el zen de Blood Castle (300-800 mil) es menos que cazar ese rato (≈1,2 millones); cazando 15 min cae ≈0,5 joya.
Aplica a Blood Castle, Devil Square e Illusion Temple (Chaos Castle ya da ancient). Los primeros 3 eventos del día pagan el premio grande; después, el actual.
A (recomendada): ganar = EXP y zen de 1 reset entero; perder = la mitad; joyas como hoy (jugando 3 al día, ≈+23 % de resets y zen). B: ganar 3 joyas y perder 1 (el set +15 excelente baja a ≈2,7 meses, bajo el mínimo de 3). C: fichas de evento (ganar 3, perder 1) canjeables por título, aura y otros premios a elección.

**DECIDIDO (2026-12-13): premio de eventos A.** Blood Castle, Devil Square e Illusion Temple: los primeros 3 eventos del día pagan, al ganar, EXP y zen de 1 reset entero; al perder, la mitad; después, el premio anterior. Joyas sin cambios. Sigue Doppelganger.

**Doppelganger (presentado, sin aprobar).**
Hoy (código y base local, sin probar): no se puede jugar. 4 mapas sin monstruos y sin lógica en el servidor (solo el pedido de entrada del protocolo; faltan los mensajes del servidor). El cliente tiene ventana, marcador y resultado (`NewUIDoppelGanger*`).
MU original (de memoria general, por verificar): defensa cooperativa; oleadas avanzan hacia una meta, se pierde si pasan 3, jefe al final, ≈10 min.
Común: entrada 200.000, salas por rango, ganar o perder paga el premio de eventos A (cuenta entre los 3 del día), ganar da 1 joya (máximo 1 al día), misiones semanales.
A (recomendada): grupo de 1 a 5 del mismo rango, cada grupo en su sala, la dificultad crece con la gente. B: sala abierta por rango hasta 10, sin armar grupo. C: sin camino ni meta, solo aguantar oleadas (menos trabajo).

**DECIDIDO (2026-12-13): Doppelganger A**, y los monstruos tienen que dar pelea según el rango (vida y daño calibrados por sala, probando). Sigue Imperial Guardian.

**Imperial Guardian (presentado, sin aprobar).**
Hoy (código y base local, sin probar): no se puede jugar. 4 mapas (69-72) con 92 a 110 monstruos puestos, objetos (Gaion's Order, fragmentos de Secromicon) y en el cliente la ventana de entrada, el cronómetro y el resultado; falta la lógica en el servidor.
MU original (de memoria general, por verificar): calabozo por etapas en grupo, con puertas que romper y jefes; el mapa cambia según el día.
A (recomendada): incursión semanal; a cualquier hora, 1 vez por semana por cuenta (se gasta solo al terminarla), grupo de 1 a 5 del mismo rango, las 4 zonas seguidas; premio: 1 pieza ancient de la clase y EXP y zen de 3 resets. B: como el original, evento diario con el mapa según el día y el premio de eventos A. C: apagado por ahora, para no repartir a la gente en más eventos.

**DECIDIDO (2026-12-13): Imperial Guardian A** (incursión semanal, 1 por cuenta, grupo de 1 a 5, 4 zonas, 1 ancient de la clase + 3 resets de EXP y zen). Sigue Crywolf.

**Crywolf (presentado, sin aprobar).**
Hoy (código y base local, sin probar): no se puede jugar. El mapa tiene los 5 altares, la estatua del lobo y monstruos; el cliente tiene las pantallas completas (contrato de altar, jefe, ranking, bonus de Chaos Machine); falta toda la lógica en el servidor.
MU original (de memoria general, por verificar): todo el servidor defiende la estatua; las elfas la protegen desde los altares; jefe Balgass; si se gana hay ventaja para todos y si se pierde, castigo.
A (recomendada): 2 veces por semana, 30 min, todos juntos (sin salas); si se defiende, +5 puntos de éxito en la Chaos Machine para todo el servidor hasta el siguiente y los que pelearon reciben EXP y zen de 2 resets y 1 joya; si se pierde no hay castigo. B: como el original, con castigo al perder (monstruos más fuertes, menos joyas). C: apagado.

**DECIDIDO (2026-12-13): Crywolf A**, difícil pero no imposible (propuesto: el jefe escala con los participantes; meta, que se gane ≈2 de cada 3 veces con buena asistencia). Sigue Kanturu.

**Kanturu (presentado, sin aprobar).**
Hoy (código y base local, sin probar): no se puede jugar. Mapas de Kanturu Relics y del evento (NPC Elphis y trampas, sin jefes); el cliente tiene las pantallas del evento (entrada, estado, cronómetro, resultado); falta la lógica en el servidor y los jefes.
MU original (de memoria general, por verificar): incursión contra Maya y Nightmare en etapas; al ganar se abre por un rato la Torre de Refinería, una zona especial de caza.
A (recomendada): 2 veces al día, hasta 15 por sala de rango, difícil pero no imposible; al ganar, 30 min en la Torre solo para quienes pelearon (+50 % de EXP y zen, joyas como normal). B: Maya y Nightmare como jefe 11 de la rotación, con las reglas de los jefes (menos trabajo). C: apagado.

**DECIDIDO (2026-12-13): Kanturu A** (2 veces al día, hasta 15 por sala de rango; al ganar, 30 min en la Torre de Refinería con +50 % de EXP y zen). Con esto los eventos quedan definidos. Sigue el calendario.

**Calendario (presentado, sin aprobar). Hora del servidor.**
A (recomendada), bloque de 2 horas que se repite todo el día (H = hora par): H:00 jefe · H:15 Blood Castle · H:30 jefe · H:45 Chaos Castle · H+1:00 jefe · H+1:15 Devil Square · H+1:30 jefe · H+1:45 Illusion Temple. Horas fijas: Happy Hour 13:00 y 21:00; invasión dorada 00, 04, 08, 12, 16 y 20 h; Kanturu 14:00 y 22:00; White Wizard 15:00 y 23:00; Crywolf miércoles y domingo 20:00; Castle Siege sábado 20:00 (durante Crywolf y Castle Siege no hay jefes ni eventos). Doppelganger e Imperial Guardian: a cualquier hora.
B: cada evento cada 1 hora. C: como A, con los eventos solo de 10:00 a 02:00 (de noche quedan jefes e invasiones).

## 55. Crywolf, premios de eventos y simulación con bots (2026-12-13)

**DECIDIDO (usuario): Crywolf.** El jefe y su ataque son proporcionales a los participantes. Las elfas se conectan al altar dejando un clon activado y siguen jugando el evento. Se gana ≈2 de cada 3 veces y la tercera también debe poder ganarse (nada de derrota forzada). Propuesto sin confirmar: el clon se puede atacar y, si cae, hay que reconectar el altar (el MOBA ya tiene clones que se pueden reutilizar).

**PEDIDO (usuario): faltan premios.** Posibilidad de una joya de opción excelente y de piezas de set (partes, no el set completo), según el rango. Números de partida, a comparar en la simulación (por victoria, primeros 3 eventos del día; reemplaza el 10 % de joya extra de §51): poco = 8 % pieza excelente del rango y de la clase, 2 % joya; medio (recomendado) = 15 % y 5 % (máx. 2 joyas extra por semana); mucho = 30 % y 10 %. Eventos: Blood Castle, Devil Square, Illusion Temple, Doppelganger, Crywolf y Kanturu (Chaos Castle e Imperial Guardian ya dan ancient).

**PEDIDO (usuario): simular todo antes de darlo por bueno**, con 100 y con 200 bots que se porten como jugadores normales, con personalidades (leveo, farmeo, rutas distintas, quedarse más en un mapa chico, comercio, eventos, etc.): joyas, mercado, zen, eventos, progresión. Que aprendan y se perfeccionen si se puede.

**Lo que ya existe** (`src/GameLogic/Bots/`, ≈8.000 líneas, sin probar para esto): bots sin cliente que cazan según su nivel, suben, resetean, compran y venden al NPC, usan joyas, forman grupo, ponen buffs y alas; a Blood Castle, Devil Square y Chaos Castle solo entran detrás de un humano. No tienen mercado ni van solos a eventos o jefes, y juegan en tiempo real.

**Cómo simular (presentado, sin aprobar).**
A (recomendada): 1) simulador rápido aparte (sin abrir el juego): 100/200 jugadores con personalidades y aprendizaje por prueba y resultado, meses de juego en minutos, con los números de este documento; 2) después de programar los eventos, bots en el servidor para probar el combate (Crywolf 2 de 3, jefes). B: todo con bots en el servidor (más fiel; hay que programar todo antes y 1 mes simulado = 1 mes real). C: bots manejados por un modelo de IA de pago (cuesta dinero real por decisión; no recomendado).

**Pendiente:** calendario (§54/§55, A/B/C presentado sin respuesta); el simulador puede compararlos. El juego no se ha modificado.

**DECIDIDO (2026-12-13): simulación A.** Especificación en [mu-normal-simulacion-spec.md](mu-normal-simulacion-spec.md). Corrección de una cifra dada al decidir el premio de eventos: «1 reset» son ≈50 min de caza para un veterano pero ≈2 h para uno nuevo, así que el «+23 %» vale solo para veteranos; el nuevo avanza bastante más. Lo mide el simulador.

## 56. Calendario corregido (2026-12-13, presentado sin decidir; reemplaza las opciones de §54)

**Falla de la opción A de §54:** con eventos en :15 y :45, se montan sobre el jefe siguiente. Duración máxima en el código (entrada + juego + salida): Blood Castle 1+20+1 = 22 min; Devil Square 1+20+3 = 24; Chaos Castle 5+10+1 = 16 (Illusion Temple, diseño: 15 de juego).

**A (recomendada), bloque de 2 horas, todo el día (H = hora par):** H:00 jefe · H:05 Blood Castle · H:30 jefe · H:35 Chaos Castle · H+1:00 jefe · H+1:05 Devil Square · H+1:30 jefe · H+1:35 Illusion Temple. Cada evento 12 veces al día y ninguno se monta con un jefe (la pelea dura ≈3 min).
**B:** cada evento cada 1 hora; no caben sin montarse (2 en :05 y 2 en :35): se elige uno y las salas quedan más vacías.
**C:** como A, con los eventos solo de 10:00 a 02:00; de noche quedan jefes e invasiones.

**Horas fijas (las tres):** Happy Hour 13:00 y 21:00; invasión dorada 00, 04, 08, 12, 16 y 20 h; Kanturu 14:05 y 22:05 en lugar del Blood Castle de esa hora (debe durar ≤25 min); White Wizard 15:00 y 23:00; Crywolf miércoles y domingo 20:00 (30 min); Castle Siege sábado 20:00 (1 h). Durante Crywolf y Castle Siege no hay jefes ni eventos. Doppelganger e Imperial Guardian, a cualquier hora.

**Propuesto:** las horas son de Chile. Hoy la base local no tiene zona horaria configurada y corre en UTC (13:00 del servidor = 10:00 en Chile en verano).

**Al programar:** el calendario de Blood Castle, Devil Square y Chaos Castle es configuración (lista de horas). La cuenta regresiva del evento usa siempre UTC (`MiniGameStartBasePlugIn.cs:41`) y el inicio usa la zona configurada: corregir antes de poner zona horaria.

**DECIDIDO (2026-12-13): calendario A** (bloque de 2 h: jefes en :00 y :30, eventos en :05 y :35), con las horas fijas y en hora de Chile. A programar. **Con esto el tema 10, eventos, queda cerrado.** Sigue el tema 11, endgame.

## 57. Tema 11: endgame (en curso, 2026-12-13)

**Ya decidido en otros temas:** hitos cada 50 resets (150-1.000), master 200 desde el reset 130, grand reset (máximo 10), premios al reset 200, salas de jefe veteranas en 300 y 600, sets ancient y excelentes. Calculado: con 4 h al día, 1.000 resets ≈7 meses y el set +15 excelente ≈4-5 meses.

**Puntos del tema:** 1 qué perseguir cuando ya se tiene todo · 2 cantidades de los hitos (§41, sin aprobar) · 3 alas de 3.º y cómo se entra a Barracks of Balgass.

**Punto 1 (presentado, sin decidir).** Hoy no encontré ranking de resets ni temporadas (solo puntajes dentro de eventos).
- **A (recomendada):** ranking mensual (resets hechos en el mes, eventos ganados, daño a jefes, PvP); los 3 primeros de cada uno reciben 7, 5 y 3 días de VIP y su nombre en un salón de la fama. Nadie pierde avance.
- **B:** temporada nueva cada 6 meses: todos parten de cero en un servidor nuevo y el anterior queda abierto.
- **C:** contenido nuevo cada 3-4 meses (un jefe y un set mejor).

**Cambiado el 2026-12-14 (§68, 2): el ranking no es mensual ni da VIP, y no hay salón de la fama.** **DECIDIDO (2026-12-13): punto 1, A y C.** Ranking mensual (A) y, además, contenido nuevo cada 6 meses (C): el usuario quiere traer lo de las seasons posteriores a la 6 (sets nuevos que obliguen a farmear y juntar joyas, opciones Harmony, Ruud, mapas, etc.), repartido en «seasons» propias. Pendiente: inventario y reparto (documento `mu-normal-temporadas.md`).

**DECIDIDO (2026-12-13): temporadas A, paquetes propios** ([mu-normal-temporadas.md](mu-normal-temporadas.md) §5).

**Punto 2, premios por hito (presentado de nuevo, sin decidir).** Cambio propuesto sobre la tabla de §41: la «entrada comodín» del sorteo (25 %) pasa a ser **1 joya de opción excelente**, porque la entrada ahora vale solo 200.000. A (recomendada): cantidades de §41 · B el doble de zen y joyas · C la mitad. Calculado a 4 h/día sumando caza y eventos al tope: el set +15 excelente sale en ≈3,0 meses con A, ≈2,8 con B y ≈3,2 con C (mínimo decidido: 3 meses; falta simular).

**DECIDIDO (2026-12-13): premios por hito A** (cantidades de §41, y en el sorteo la entrada comodín cambia por 1 joya de opción excelente). A programar. Sigue el punto 3, alas de 3.º y Barracks of Balgass.

**Punto 3, alas de 3.º y Barracks of Balgass (presentado, sin decidir).** La receta queda como hoy (§48). **Problema (código, sin probar):** la Flame of Condor solo cae en Barracks (0,1 %) y a Barracks solo se entra con la quest de 3.ª clase activa (`EnterQuestMapAction.cs`, NPC Werewolf, 3 millones): quien ya es 3.ª clase no puede volver. A (recomendada): con 3.ª clase se entra cuando se quiera, pagando lo mismo (revisar si el cliente muestra la entrada; si no, por la lista de viaje). B: la Flame cae también en Raklion y Swamp, muy poco. C: la Flame es premio de Crywolf y de jefes.

**DECIDIDO (2026-12-13): Barracks A.** Con la 3.ª clase se puede entrar cuando se quiera, pagando 3 millones (a programar; revisar si el cliente muestra la entrada, si no, por la lista de viaje). **Con esto el tema 11, endgame, queda cerrado.**

## 58. Estado para continuar (2026-12-13, noche)

- **Cerrados:** temas 1 a 11 en lo principal. **Sigue: 12 AFK** (frenar a quien farmea 16 h; visión del usuario: AFK desde el reset ~10) y **13 operación**.
- **Sin confirmar (no insistir salvo que calce):** sets por mapa (§45); monstruo de cada jaula (§43); «full D»; contador de mala suerte; premio extra de eventos (poco/medio/mucho, §55); reglas de cada temporada y clases por temporada o por año ([mu-normal-temporadas.md](mu-normal-temporadas.md)).
- **Aparte:** el simulador se construye en otra conversación ([mu-normal-simulacion-spec.md](mu-normal-simulacion-spec.md)).
- **El juego no se ha modificado:** todo es diseño.

## 59. Tema 12: AFK (en curso, 2026-12-13)

**Puntos:** 1 cuánto rinde cazar muchas horas · 2 reglas del helper y de `/offlevel` · 3 varias cuentas y bots externos.

**Hoy (código, sin probar en juego).** MU Helper cobra zen cada 5 min (20 a 120 × nivel, sube cada 200 min; en nivel 400 como mucho ≈580.000 por hora). `/offlevel` deja al personaje cazando con el juego cerrado, sin límite de tiempo, y termina al morir. Máximo de conexiones por IP: 3. Ya decidido: sin freno diario de resets (§41).

**Punto 1 (presentado, sin decidir).** El tope vale para todo el que caza (a mano, helper u offlevel), por cuenta y por día; eventos y jefes no cuentan; la EXP y el zen no cambian. Días hasta el set +15 excelente (Bless de caza + eventos al tope; calculado, sin medir):

| Opción | Regla | Juega 4 h | Caza 16 h |
|---|---|---|---|
| A (recomendada) | 6 h completas; después no caen joyas ni objetos | ≈3,3 meses | ≈2,5 meses |
| B | 8 h completas; después caen a la cuarta parte | ≈3,3 | ≈1,6 |
| C | sin tope | ≈3,3 | ≈1,1 |

**DECIDIDO (2026-12-13): tope de 10 horas.** Las primeras 10 horas de caza del día (por cuenta) dan el botín completo; después las joyas y los objetos caen un 85 % menos. EXP y zen sin cambio; eventos y jefes no cuentan. A programar. Calculado (set +15 excelente): 4 h/día ≈3,3 meses; 10 h ≈1,6; 16 h ≈1,5; sin tope 16 h ≈1,1.

**Punto 2, helper y `/offlevel` (presentado, sin decidir).** Sin reset automático, un personaje que queda cazando se detiene en el nivel 400: suma como mucho 1 reset por vez que se deja. A (recomendada): gratis para todos; `/offlevel` hasta 12 h por activación; sin reset automático. B: como A, con reset automático al llegar a 400 (si hay zen). C: sin `/offlevel`; solo helper con el juego abierto.

**DECIDIDO (2026-12-13): solo helper, sin modo sin conexión** (opción C). Se apaga `/offlevel`; para cazar hay que tener el juego abierto. A programar.

**Punto 3, varias cuentas y bots externos (presentado, sin decidir).** Hoy: límite de 3 conexiones por IP (`MaximumConnectionsPerIpPlugIn`, sin comprobar si está activo). Con el tope de 10 h por cuenta, una persona con 3 ventanas junta el triple. A (recomendada): 3 conexiones; las 10 h de botín completo se comparten entre las cuentas de la misma IP (quien solo da buffs no mata y no gasta horas); familias, excepción a pedido. B: 20 h compartidas por IP. C: 10 h por cuenta. Set +15 excelente de una persona con 3 cuentas (calculado): A ≈1,2 meses, B ≈0,8, C ≈0,5 (los eventos se cuentan por cuenta). Bots externos: al abrir basta con el helper y revisión a mano.

**DECIDIDO (2026-12-13): varias cuentas A** (3 conexiones por IP; las 10 h de botín completo se comparten entre las cuentas de la misma IP; excepción a pedido para familias; bots externos con revisión a mano). A programar. **Con esto el tema 12, AFK, queda cerrado.** Sigue el 13, operación: 1 respaldos · 2 duplicación de objetos · 3 pruebas antes de abrir.

## 60. Tema 13: operación (en curso, 2026-12-13)

**Punto 1, respaldos (presentado, sin decidir).** Hoy: tarea programada de Windows «Eclipse Arena - backup de la base de datos» (`tools/backup-db.ps1`), diaria, comprobada con `pg_restore --list`, guarda 14 días en `backups/` del mismo disco. No encontré copia fuera del PC ni prueba de restauración completa. A (recomendada): cada 6 h, además una copia diaria cifrada en Google Drive (gratis) y una restauración de prueba al mes. B: diaria como hoy más copia semanal fuera del PC. C: como hoy.

**DECIDIDO (2026-12-13): respaldos A, con copia local cada 15 minutos** (se guardan todas las de 2 días y una por día hasta 14), restauración de prueba al mes y copia cifrada fuera del PC. Sin costo en dinero; hoy la base ocupa 25 MB y cada copia 1,2 MB; el servidor guarda a los jugadores cada 1 minuto (`PeriodicSaveProgressPlugIn`, valor por defecto). Falta confirmar la copia a Google Drive cada hora (se había dicho diaria: ante un disco dañado eso perdería hasta un día). A programar.

**DECIDIDO (2026-12-13): copia cifrada a Google Drive cada hora.** Con esto el punto 1, respaldos, queda cerrado. Sigue el punto 2, duplicación de objetos.

**Punto 2, duplicación de objetos (presentado, sin decidir).** Hoy (leído en el código, sin probar): al intercambiar, los objetos se guardan al instante en una sola operación (`TradeButtonAction.cs`), pero el zen se guarda después, con el guardado periódico de cada jugador (hasta 1 min): una caída justo ahí puede dejar el zen descuadrado. No encontré registro de intercambios del MU normal (`IItemTradedToOtherPlayerPlugIn` sin implementación; el registro que hay es del MOBA). Común: el mercado nuevo debe mover zen y objeto en una sola operación. A (recomendada): registro de movimientos de cosas valiosas (joyas, excelentes, ancient, +10 o más, zen grande), revisión diaria automática con alerta si algo crece más de lo posible, y guardado inmediato de ambos jugadores al cerrar un trato. B: registro y guardado inmediato, revisión a mano. C: nada extra.

**DECIDIDO (2026-12-13): duplicación A** (registro de movimientos valiosos, revisión diaria con alerta y guardado inmediato de ambos al cerrar un trato; el mercado mueve zen y objeto en una sola operación). A programar.

**Punto 3, pruebas antes de abrir (presentado, sin decidir).** A (recomendada): 1) simulador; 2) programar por bloques, cada uno probado con bots; 3) beta cerrada de 2 semanas con 10-20 amigos y borrado al final (los que prueban reciben VIP); 4) abrir solo si: una semana sin errores graves, cada evento jugado al menos una vez con gente, y una restauración de respaldo probada. B: beta abierta sin borrado, corrigiendo en vivo. C: beta cerrada de 2 meses. Al abrir: [mu-normal-revision-en-vivo.md](mu-normal-revision-en-vivo.md).

**DECIDIDO (2026-12-13): pruebas A, por etapas** (simulador; programar por bloques con bots; beta cerrada de 2 semanas con borrado final y VIP a quienes prueban; abrir solo con una semana sin errores graves, cada evento jugado con gente y un respaldo restaurado). **Con esto el tema 13 queda cerrado y los 13 temas del mapa están definidos en lo principal.**

## 61. Lo que quedó sin confirmar (2026-12-13; reemplaza la lista de §58)

1. Sets normales por mapa: escalera de 5 escalones (§45, opción A).
2. Monstruo de cada jaula (§43, opción A).
3. Premio extra al ganar eventos: poco, medio o mucho (§55).
4. Temporadas: reglas de cada una y clases nuevas por temporada o por año.
5. Ancient que no es excelente: hoy se rompe si falla la Chaos Machine +10 a +15 (§53).
6. Premio de Balrog: «entrada comodín», que ahora vale 200.000 (§29).
7. Detalles menores: tope de bonos de EXP ×1.500; MOBA «nivel 400 o al menos 1 reset»; que el master no reduzca la EXP normal (§42); cerrar la cancha de soccer durante un partido; que `/reset` deje donde estás.
8. Por aclarar con el usuario: qué es «full D» y si quiere un contador de mala suerte.

Después: simulador ([mu-normal-simulacion-spec.md](mu-normal-simulacion-spec.md), en otra conversación) y plan de programación por bloques.

## 62. Repaso de pendientes (2026-12-13)

**Pendiente 1, sets por mapa (presentado con las 7 clases, sin decidir).** A (recomendada): escalera de 5 escalones con la tabla siguiente; las piezas se reparten entre los mapas del escalón. B: como hoy, según el nivel del monstruo. C: cualquier set en cualquier mapa; los altos con mejor calidad. Los sets de las temporadas van por encima del escalón 5.

| Escalón (mapas) | Caballero | Mago | Elfa | Gladiador | Lord | Summoner | Rage Fighter |
|---|---|---|---|---|---|---|---|
| 1 (Lorencia, Noria, Elveland, Devias, Dungeon) | Leather a Plate | Pad a Sphinx | Vine a Spirit | Leather a Plate, Pad a Sphinx | Leather, Bronze, Scale | Mistery | Leather, Scale, Brass, Plate |
| 2 (Lost Tower, Atlans, Tarkan) | Dragon, Ashcrow, Black Dragon | Legendary, Eclipse | Guardian, Iris, Divine | Legendary, Dragon, Storm Crow | Light Plate, Adamantine | Red Wing, Ancient | Sacred, Storm Hard |
| 3 (Aida, Kanturu) | Dark Phoenix, Great Dragon | Grand Soul | Red Spirit | Valiant, Thunder Hawk | Dark Steel, Glorious | Black Rose | Piercing |
| 4 (Karutan, Swamp) | Brave, Titan | Dark Soul, Hades | Faith, Seraphim | Phantom, Hurricane, Destroy | Dark Master, Paewang | Lilium | (no tiene) |
| 5 (Raklion) | Dragon Knight | Venom Mist | Sylphid Ray | Volcano | Sunlight | Aura | Phoenix Soul |

El Rage Fighter no tiene set de escalón 4 (propuesto: en esos mapas le cae el Piercing con mejor calidad).

**DECIDIDO (2026-12-13): sets por mapa A** (escalera de 5 escalones de la tabla anterior; Rage Fighter recibe Piercing de mejor calidad en los mapas del escalón 4). A programar.

**Pendiente 2, monstruo de cada jaula (presentado, sin decidir).** A (recomendada), por jaula 1 a 10: Lizard King, Tantallos, Iron Wheel, Death Rider, Alpha Crust, Death Beam Knight, Phantom Knight, Genocider, Dark Giant (antes Dark Phoenix, que es el jefe 6), Dark Mammoth; super spot: Dark Iron Knight y Dark Coolutin. B clásicos (incluye Ice Queen, Balrog e Hydra, que son jefes). C: los elige el usuario. Todos existen en la base local.

**DECIDIDO (2026-12-13): monstruos de jaulas A.** A programar.

**Pendiente 3, premio extra al ganar eventos (presentado de nuevo, sin decidir).** Con 3 eventos al día y ganando 2 de cada 3 (≈14 victorias por semana, supuesto): poco (8 % pieza excelente de la clase y rango, 2 % joya de opción) ≈1 pieza y 0,3 joyas por semana; medio (15 % y 5 %, máx. 2 joyas extra por semana; recomendado) ≈2 piezas y 0,7 joyas; mucho (30 % y 10 %) ≈4 piezas y 1,4 joyas. Referencia: cazando 4 h/día caen ≈22 excelentes al azar por semana y las misiones dan 3 joyas de opción.

**DECIDIDO (2026-12-13): premio extra de eventos B, medio** (por victoria en los primeros 3 eventos del día: 15 % pieza excelente de la clase y rango, 5 % joya de opción excelente, máximo 2 joyas extra por semana). Reemplaza el 10 % de joya extra de §51. A programar.

**Pendiente 4, temporadas (presentado, sin decidir).** Reglas comunes propuestas: cada 6 meses un set, 2 mapas, 1 jefe y un solo sistema nuevo; se entra por resets (nivel máximo 400); set nuevo ≈10-15 % mejor (a simular) y el anterior sirve de material; los sets ancient suben a la base del set nuevo para seguir valiendo ≈+10 %; se simula antes de publicar. Clases: A (recomendada) una al año (temporada 1 Rune Wizard, temporada 3 Grow Lancer…); B una por temporada; C sin fecha, cuando cada una esté lista.

**DECIDIDO (2026-12-13): temporadas, clases nuevas sin fecha (C)**: cada clase sale cuando esté lista. Las reglas comunes se dan por aprobadas.

**Pendiente 5, ancient no excelente en la Chaos Machine (presentado, sin decidir).** Hoy, al fallar de +10 a +15, el excelente vuelve a +6 (decidido) y el ancient que no es excelente se destruye. A (recomendada): el ancient se trata como el excelente (vuelve a +6). B: vuelve a +9. C: se destruye, como un normal.

**DECIDIDO (2026-12-13): ancient no excelente A**: al fallar de +10 a +15 vuelve a +6, igual que el excelente. A programar.

**Pendiente 6, premio propio del Balrog (§29; presentado, sin decidir).** La «entrada comodín» ahora vale 200.000. A (recomendada): 1 ficha que hace que un 4.º evento del día pague el premio grande (máx. 2 por semana), más daño +10 % 30 min. B: 2 entradas de evento gratis más daño +10 % 1 hora. C: solo daño +20 % 1 hora.

**DECIDIDO (2026-12-13): premio del Balrog B**: 2 entradas de evento gratis más daño +10 % por 1 hora. Reemplaza la «entrada comodín». A programar.

**Pendiente 7, detalles menores (presentado, sin decidir).** Recomendado: tope de bonos de EXP ×1.500 · al MOBA se entra con nivel 400 o con al menos 1 reset · el nivel master no reduce la EXP normal · la cancha de soccer se cierra sola durante un partido · `/reset` te deja donde estás. A: las cinco como se recomiendan. B: todo como hoy. C: las recomendadas salvo las que el usuario cambie.

**DECIDIDO (2026-12-13), se entiende de «solo me hace pensar la de reset»:** tope de bonos de EXP ×1.500 · al MOBA con nivel 400 o 1 reset · el master no reduce la EXP normal · la cancha se cierra durante un partido.

**`/reset`, dónde quedas (presentado, sin decidir).** Si te deja donde estás, tras el primer reset los niveles de entrada de los mapas dejan de importar (quedas en nivel 10 en Raklion). A (recomendada ahora): a la ciudad, como hoy; subir de 10 a 280 es ≈6 % de la EXP (calculado). B: donde estás. C: a la ciudad, pero con 1 reset o más se viaja a cualquier mapa sin mirar el nivel.

**DECIDIDO (2026-12-13): `/reset` A, lleva a la ciudad, como hoy** (sin desconectar). Con esto el pendiente 7 queda cerrado.

**Pendiente 8, contador de mala suerte (presentado, sin decidir).** Hoy no existe. A (recomendada): en la Chaos Machine (+10 a +15 y alas), +5 puntos de éxito por cada fallo seguido, máximo +15, se borra al acertar; simular que el set +15 no baje de 3 meses. B: además, en las caídas (si pasan muchas horas sin joya ni excelente, cae una segura). C: sin contador. «Full D» ya no afecta nada: las caídas quedaron definidas en §48.

**DECIDIDO (2026-12-13): contador de mala suerte, +2 puntos de éxito por cada fallo seguido** en la Chaos Machine (+10 a +15 y alas); se borra al acertar. Interpretado, a confirmar si molesta: sin tope propio; se suma aunque la receta tenga máximo; se cuenta por cuenta, por nivel o receta, y aparte para normales y para excelentes o ancient (para que no se junte fallando con objetos baratos). A programar. Efecto pequeño sobre el gasto de joyas; lo confirma el simulador.

**Con esto queda terminado el repaso de §61. Sigue: simulador (otra conversación) y plan de programación por bloques.** Aclarar solo si el usuario quiere: qué era «full D».

## 63. Segundo repaso (pedido del usuario, 2026-12-13; todo por decidir)

### A. Preguntas sobre lo ya configurado (ir una por una, con 3 recomendaciones)

1. **Grand reset:** el contador vuelve a 0; ¿el veterano vuelve a las salas, jaulas y dorados de novato? Sugerido: contar 1.000 por cada grand reset para los rangos.
   **DECIDIDO (2026-12-13): sin grand reset por ahora; se ve con el servidor en marcha.** Reemplaza lo de §42 y §57: al abrir, el tope es 1.000 resets y no hay grand reset.
2. **Premio de EXP al llegar a 400:** lo que sobra se pierde (el simulador preliminar dice 57 %). Sugerido: guardar el sobrante y aplicarlo tras el `/reset`.
   **DECIDIDO (2026-12-13): A, guardarla.** La EXP de premios (eventos y jefes; no la de cazar en nivel 400) que no cabe queda en una reserva de máximo 3 resets y se entrega tras el `/reset`; cada reset sigue costando zen. A programar. Medir en el simulador: acelera los resets; si van demasiado rápido, achicar los premios.
3. **Rangos de salas:** jefes con 6 (§28), eventos con 8 (§51) y salas veteranas en 300 y 600 (§41). Sugerido: los 8 de eventos para todo y dos más en 300 y 600.
   **DECIDIDO (2026-12-13): A.** Eventos y jefes usan los 8 rangos: sin reset 30-200 · sin reset 201-400 · 1-5 · 6-20 · 21-40 · 41-60 · 61-90 · 91+ (reemplaza los 6 de §28). Solo los jefes agregan dos salas de veteranos, 300-599 y 600+ (entonces 91+ de jefes es 91-299). Bote de joyas por sala de jefe: rangos 1-2: 1; 3-4: 2; 5-8: 3; veteranos: 4 (reemplaza §29). Jaulas sin cambio. A programar.
4. **Harmony, sockets, joya Guardian, refinado:** no se definió dónde caen ni si están al abrir. Sugerido: apagados al abrir y presentados en una temporada.
   **DECIDIDO (2026-12-13): B, todo abierto desde el primer día** (Harmony, sockets, joya Guardian y piedras de refinado). Falta definir antes de abrir cuánto cae cada cosa y los costos (Gemstone y Harmony no caen de monstruos comunes; Guardian solo en Land of Trials) y simularlo.
5. **Objetos sacados del grupo de joyas** (Town Portal, Imp, Guardian Angel, Uniria, Ale): ¿de dónde salen? Sugerido: tienda NPC.
   **DECIDIDO (2026-12-13): A, los tres que faltaban (Guardian Angel, Imp, Uniria) se venden en los NPC**, al precio normal del juego; Town Portal y Ale ya se venden. A programar. Consecuencia: el Dinorant (10 Uniria + Chaos) queda fácil.
6. **Desbloqueo de clases** (Rage Fighter 150, Gladiador 220, Lord 250): ¿con resets? Sugerido: se mantiene; basta con haberlo alcanzado una vez.
   **DECIDIDO (2026-12-13): C, todas las clases libres desde el inicio.** A programar (servidor: marcar todas como desbloqueadas; el juego del jugador oculta las que el servidor no le envía). Nota: hoy el servidor no comprueba el desbloqueo al crear (`CreateCharacterAction`).
7. **Grupo:** reparto de EXP y botín, grupo con distintos resets, y elfa que da buffs con el tope de 10 h.
   **DECIDIDO (2026-12-13): A.** El grupo funciona como hoy (5, EXP según nivel, zen y objetos), pero quien esté 3 o más rangos de sala por debajo del más fuerte del grupo recibe la mitad de EXP. Del tope de 10 h: lo que cae depende de las horas de quien mata; quien solo da buffs no gasta horas. A programar. El simulador no incluye grupos de caza: falta medirlo (un grupo de 5 podría subir hasta ≈6 veces más rápido, teórico).
8. **Tope de 10 h:** qué cuenta como hora de caza, a qué hora se reinicia y si el jugador ve el contador. Sugerido: bloques de 5 min con muertes, 00:00 de Chile, visible.
   **DECIDIDO (2026-12-13): A.** Cada bloque de 5 min con al menos un monstruo muerto por el personaje cuenta 5 min; quieto, en ciudad o comerciando no cuenta. Se reinicia a las 00:00 de Chile. Comando para ver lo que queda y aviso a las 9 y 10 h. Las cuentas de la misma IP suman sus bloques (dos cazando a la vez gastan el doble). Programado 2026-12-19 (plan §6.17).
9. **Premios grandes de eventos por cuenta:** 3 cuentas suman 9 al día. Sugerido: 3 por IP.
   **DECIDIDO (2026-12-13): A, límite por IP** (3 premios grandes al día; misiones semanales e incursión una vez por IP). La excepción de familia **se verifica según cómo se comportan las cuentas** (acciones y tiempos: si las maneja una persona o dos). Vale también para las 10 h compartidas.
   **DECIDIDO (2026-12-13): comprobación B, automática:** el juego da y quita la excepción solo, mirando acciones manuales a la vez en ambas cuentas (caminar, chat, NPC, comercio, inventario, pelea con el helper apagado) y horarios; no lee lo que se escribe. Propuesto (dicho al usuario): registro de cada excepción y botón para anularla; días de observación y umbral se ajustan en la beta; avisarlo en las reglas del servidor. A programar.
10. **Ranking mensual de PvP:** se puede inflar matando a cuentas propias. Sugerido: cuenta una vez por víctima al día, nunca de la misma IP.
    **DECIDIDO (2026-12-13): A con cambio.** Cada víctima cuenta una vez al día y solo si es de tu rango de sala o superior; una cuenta de la misma IP solo cuenta si el verificador automático las reconoce como familia. A programar. **Con esto quedan respondidas las 10 preguntas; siguen las 20 cosas obligatorias (B).**

### B. Veinte cosas que faltan configurar sí o sí

1 registro de cuentas y página web (descarga, recuperar clave) · 2 dónde corre el servidor y cómo entran desde internet (puede costar dinero) · 3 instalador y actualizador del cliente · 4 reglas, términos y datos personales · 5 herramientas de administrador y quién modera · 6 personaje nuevo: equipo y zen iniciales · 7 tiendas NPC: qué venden y precios · 8 habilidades: cómo se consiguen · 9 quests de 2.ª y 3.ª clase · 10 muerte, durabilidad y reparación · 11 grupos · 12 gremios y alianzas · 13 chat, anti-spam y comandos de jugador · 14 mensajes del juego en español · 15 protección contra trampas · 16 aviso de caída y reinicio automático · 17 cómo se publican cambios y mantenimientos · 18 VIP: precio, pago y entrega · 19 contenido de cajas (Box of Luck, Box of Kundun) · 20 viajes: niveles y costos.

### C. Diez opcionales

1 guía o tutorial dentro del juego · 2 ranking y perfil en la web · 3 Discord con avisos automáticos · 4 logros y títulos · 5 tienda de apariencia · 6 premio por conexión diaria · 7 invitar a un amigo · 8 fines de semana con EXP extra · 9 mercaderes ambulantes (ya existe el plug-in) · 10 mascotas y monturas propias (Dinorant, Fenrir, Dark Horse).

### Simulador (al 2026-12-13)

Lo construye la sesión «Construir el simulador del MU normal (etapa 1)». Hay código y tablas en `tools/mu_sim/` (sin subir; no tocar desde la conversación de diseño). No existe aún `mu-normal-simulacion-informe.md`. Resultados preliminares (1 semilla): set +15 excelente gratis más rápido, día 35; primer jugador en 1.000 resets, día 28; 57 % de la EXP de premios se pierde. Contradicen los tiempos calculados en el diseño: revisarlos antes de programar.

## 64. Las 20 cosas obligatorias (§63 B): decisiones

**1. Registro y web (DECIDIDO 2026-12-13: A).** Completar el portal que ya existe (`portal/`, puerto 8080, hoy del MOBA): correo obligatorio con recuperación de contraseña, cambio de contraseña, captcha, HTTPS y ranking y textos del MU normal. Misma cuenta para MU normal y MOBA. Correo y captcha con planes gratuitos; un dominio propio se paga cada año (no contratar nada sin preguntar). A programar.

**2. Dónde corre el servidor (2026-12-13).** Al abrir al público, lo más probable es arrendar un servidor en Santiago (≈US$35-80 al mes, precios publicados por confirmar) y tener página web. Se quiere usar el plan gratis de Oracle Cloud (2 núcleos ARM, 12 GB) para probar desde ya en vez de ZeroTier; falta crear la cuenta (la crea el usuario) y medir si alcanza. No contratar ni pasar a plan de pago sin preguntar.

**3. Instalador y actualizador (DECIDIDO 2026-12-13: A).** Mejorar lo que hay sin costo: descargas por HTTPS, reemplazar el script de PowerShell escondido por un lanzador propio, un solo instalador para MU normal y MOBA, explicar en la web el aviso de Windows. Sin firma de pago. El nombre del instalador (hoy «MU MOBA») queda por ver. A programar.

**4. Reglas, términos y datos personales (DECIDIDO 2026-12-13: A).** Textos propios en palabras simples (Reglas, Términos, Aviso de privacidad), se aceptan al crear la cuenta; edad mínima 14 años declarada; un abogado conviene que los revise antes de cobrar algo. La Ley 21.719 se aplazó al 15-10-2027 (hasta entonces rige la 19.628): escribirlos ya preparados. Incluir: análisis de acciones y tiempos (familias), chat público en los informes, correo e IP. A redactar antes de abrir.

**5. Administración y moderación (DECIDIDO 2026-12-13: A, automática con castigos suaves).** El usuario modera con revisión automática (sin IA, sin costo) cuando no está: solo silencia, desconecta y suspende hasta 24 h; la expulsión definitiva la decide él; todo queda registrado (también sus comandos), se puede anular, y lo grave avisa por correo o Discord. `/reportar` para jugadores. Se modera: spam, publicidad y enlaces, insultos y contenido sexual u odioso, acoso, estafas, nombres ofensivos, trampas, duplicación y zen anormal, venta por dinero real (PK libre no se modera). Moderadores humanos, más adelante si hacen falta. Hoy solo existe el silencio con tiempo, a mano, y los comandos no dejan registro. A programar.

**5 b. Qué se modera, ajustes del usuario (2026-12-13).** Teléfonos y redes sociales (grupo de WhatsApp, YouTube, etc.) **se permiten**; ciudades, provincias, pueblos y localidades también; solo se ocultan **direcciones exactas**. El filtro de publicidad no debe bloquear las redes ni el grupo oficial. Propuestas 1-20 presentadas; quedan por confirmar la 12 (varias cuentas en una sala) y la 16 (macros), y las 21-40.

**5 c. Moderación completa (2026-12-13).** Todo en [mu-normal-moderacion.md](mu-normal-moderacion.md): expediente por cuenta y personaje (pedido del usuario) y 140 reglas. **DECIDIDO: A, por etapas** (1 antes de abrir, 2 beta y primeros meses, 3 solo si aparece). Sin confirmar: plazos de guardado (chat 7 días, casos 1 año). **Siguen las obligatorias 6 a 20.**

**6. Personaje nuevo (DECIDIDO 2026-12-14: B, kit de bienvenida; programado 2026-12-18, plan §6.15, anillos del guerrero incluidos).** Cada personaje recibe arma (las 7 clases; hoy Dark Wizard, Summoner y Rage Fighter parten sin arma), pociones de vida y maná y un set básico +4 de su clase usable desde nivel 1. 100.000 zen **una sola vez por cuenta**. Los anillos del guerrero (40 y 80) se mantienen, pero entregan piezas de la clase. Nada de lo regalado se vende ni se tradea (propuesto: tampoco se puede botar al suelo). Falta: revisar qué piezas puede usar cada clase en nivel 1 y cuántas pociones. A programar.

**7. Tiendas NPC (DECIDIDO 2026-12-14: A, con suerte y opción; sets y armas programados 2026-12-18 en «MU normal: shops», plan §6.14; las entradas quedan para B7).** Las tiendas venden solo equipo del primer escalón (Leather a Plate, Pad a Sphinx, Vine a Spirit y sus equivalentes de las otras clases, con sus armas), **con suerte y +4 de opción**, nivel como hoy (+0 a +3), al precio normal del juego. Calculado con la fórmula, sets completos: Leather 3.600 · Vine +3 18.200 · Pad +3 17.000 · Plate +3 338.200 (≈7 min de caza a ≈2,9 millones por hora, supuesto sin medir). Dragon, Legendary, Guardian y lo de arriba no se venden: caen o se compran a jugadores. **Poción grande: la Large Complex, la misma del MOBA** (cura vida y SD; el maná se compra aparte), a **5.000 cada una** (cambio del usuario, 2026-12-14: 100 ≈ 10 min de caza; hoy 7.500; además caen), maná grande también a 5.000 (entendido así, sin confirmar), pociones chicas y medianas como hoy. Entradas hechas a 200.000 (se dejan de vender las piezas); Guardian Angel, Imp y Uniria a precio normal; Town Portal, Ale, flechas y antídoto como hoy; sin joyas. Pergaminos y orbes: punto 8; reparación: punto 10. **Sin confirmar:** cuánto SD cura la Complex (hoy, en el código, rellena el SD completo; recomendado: el mismo porcentaje que la vida, 10 % contra monstruos y 5 % entre jugadores). Falta la lista exacta de piezas y armas por clase. A programar.

**7 b. Agrupar y separar (DECIDIDO 2026-12-14, pedido del usuario).** Joyas, pociones y materiales se juntan en un solo icono y se puede separar la cantidad que se quiera, sin que las pilas vuelvan a juntarse solas (solo al arrastrar una sobre otra; lo que se recoge o compra llena una pila con espacio). Hoy (código): solo se apila lo que tiene durabilidad mayor que 1 (pociones hasta 3); las joyas ocupan una casilla cada una y solo se empaquetan de 10, 20 o 30 en Lahap pagando; no existe separar. A programar (servidor y cliente): tope propuesto 255 (máximo del formato actual), ventana para elegir cantidad, gastar de a una al usar una joya o en la Chaos Machine, baúl, mercado e intercambio; la tienda vende pociones por 1, 10 y 100.

**8. Habilidades (DECIDIDO 2026-12-14: A; programado 2026-12-18 en «MU normal: shops», plan §6.14).** Las tiendas venden las habilidades normales de **todas las clases** al precio del juego (300 a 450.000 zen); las 7 de nivel 220 (Strike of Destruction, Multi-Shot, Recovery, Flame Strike, Chaotic Diseier, Wizardry Enhance, Gigantic Storm) no se venden: caen o se compran a jugadores. Siguen cayendo todas; se aprenden una vez y quedan tras el reset (código, sin probar); el árbol master no cambia. Hoy las tiendas no venden nada de Dark Lord ni Rage Fighter. A programar.

**9. Misiones de 2.ª y 3.ª clase (DECIDIDO 2026-12-14: B, como hoy).** Se mantienen las misiones, objetos y zen actuales (≈30 millones en total; nivel 150, 220, 380 y 400). Falta antes de abrir: probar que Barracks y Refuge funcionen (y que con poca gente no traben la 3.ª clase) y que Hell Maine y Phoenix sigan soltando su objeto de la misión, ya que en el diseño son jefes de sala (si no, pasar el objeto a esos jefes). Sin revisar en juego.

**10. Muerte, durabilidad y reparación (DECIDIDO 2026-12-14: A con cambios del usuario).** Morir: se pierde el 3 % del zen del inventario; sin perder EXP ni zen del almacén. Desgaste según el % de vida recibido (no el daño), calibrado para **reparar 1 vez al día** (el set aguanta ≈4 h de caza; quien caza 10 h repara 2-3 veces) y **más caro**: propuesto ≈1,5 millones por reparar un set completo +15 (≈30 min de caza, ≈13 % de un día de 4 h), mucho menos con equipo de inicio; la mascota igual. Calculado, sin medir: con pociones a 5.000 y esta reparación, el presupuesto de zen del primer mes (§ del zen) ya no cierra y el set +15 tardaría más: simular. Hoy el desgaste depende del daño y en Vulcanus rompería el set en ≈1 min. A programar.

**11. Grupos (DECIDIDO 2026-12-14: C).** Sin buscador nuevo: se busca grupo por el chat. Vale lo de §63 pregunta 7 (grupo de 5, EXP según nivel, mitad de EXP si estás 3 o más rangos por debajo del más fuerte).

**12. Gremios y alianzas (DECIDIDO 2026-12-14: A con cambios del usuario; cargos, aviso y requisitos programados 2026-12-18, plan §6.16).** Tope de **25 miembros** y alianzas de **3 gremios** (75 por bando; cambio del usuario, antes 30). **1 sublíder** (Assistant) y **3 oficiales** (Battle Master) que invitan y expulsan (el oficial expulsa solo a miembros normales, el sublíder también a oficiales, nadie al líder). **Sin traspaso de liderazgo**, tampoco automático (anula el de la regla 121 de moderación). Hay aviso de gremio. Aviso con `@>mensaje` como en el MU original, escrito por líder y sublíder (`@@` es el chat de alianza). Crear con nivel 100 o 1+ reset por 5 millones de zen. Sin bonos nuevos; si el líder sale, el gremio se disuelve (como hoy). Hoy (código, sin probar en juego): sin tope de miembros; alianza 5; el cliente trae la ventana de cargos y muestra el aviso, pero el servidor no atiende ninguno de los dos; solo el líder invita y expulsa. A programar (servidor y ajustes en el cliente).

**Carga (sin demostrar):** lo medido es 50 contra 50 con bots y 1 cliente real en el mapa del MOBA; 100 contra 100 y el Castle Siege no se han probado. En Castle Siege entran las alianzas completas y puede haber 1 bando defensor y 3 atacantes, así que el límite real son los conectados.

**13. Chat, anti-spam y comandos (DECIDIDO 2026-12-14: A, con un cambio). A programar.** Cambio del usuario: **`/post` sin tiempo de espera** (se quita el «1 cada 30 s»; el freno general de repetidos y ráfagas sigue). Hoy (código, sin probar en juego): `/post` es el chat de todo el servidor, gratis y sin espera; **un silenciado igual puede usar `/post`** (el silencio no revisa los comandos); ningún canal tiene freno de repetición; se pueden bloquear todos los susurros, no a una persona; `!` anuncia solo el administrador. Comandos de jugador: `/add` (stats), `/reset`, `/move`, `/post`, `/war`, `/battlesoccer`, `/language`, `/offlevel` (decidido apagarlo), `/help`; `/addagi` no hizo nada en una prueba (sin revisar). Opciones: **A (recomendada)** `/post` gratis desde nivel 50 o 1+ reset, 1 cada 30 s; freno a repetidos y a más de 5 mensajes en 10 s; el silencio calla también `/post`; comandos nuevos `/reportar`, `/bloquear nombre` y `/horas`. **B** igual, pero `/post` cuesta 100.000 zen y es 1 cada 60 s. **C** como hoy: solo arreglar el silencio y sumar `/reportar`, `/bloquear` y `/horas`. Ya decidido y se mantiene: reglas de moderación 5, 22, 23, 41, 42, 43 y 62. Los números son de partida; revisar también por qué `/addagi` no hizo nada (§0, pendiente 4).

**14. Mensajes del juego en español (DECIDIDO 2026-12-14: A). A programar.** Hoy (código y archivos, sin probar en juego): el cliente trae los textos de interfaz en español (3.225 contra 3.251 en inglés) y una carpeta `Data/Local/Spn` con nombres y misiones, pero parte en inglés por defecto (`Locale=en`, `Language=Eng`); las habilidades en español (28-08) son más viejas que las inglesas (23-11). El servidor tiene sus 200 mensajes solo en inglés, más unos 13 escritos fijos en el código; el portal ya crea las cuentas con idioma `es`. Opciones: **A (recomendada)** todo en español (interfaz, mensajes, misiones, NPC y descripciones) pero nombres de objetos, habilidades, monstruos y mapas en inglés, como se conocen en el MU. **B** todo en español, nombres incluidos. **C** solo interfaz y mensajes del servidor; datos del juego en inglés. En las tres el instalador parte en español y los textos nuevos del diseño se escriben en español. Sin costo.

**15. Protección contra trampas (DECIDIDO 2026-12-14: A). A programar.** Hoy (código, sin probar en juego): hay un detector de velocidad al caminar y atacar que viene activo por defecto y, a la 4.ª alerta en una hora (5 s entre alertas), **expulsa la cuenta para siempre**, contra lo decidido en el punto 5 (automático hasta 24 h); no está revisado si está encendido en la base. Las habilidades comprueban el alcance; **el golpe básico no comprueba distancia** (basta ver al objetivo); no se encontró freno a quien manda mensajes del programa en exceso. Opciones: **A (recomendada)** manda el servidor: cerrar esos huecos y las reglas 111-118 y 120; el detector frena, luego desconecta y como mucho suspende 24 h, con margen amplio en la beta; control del cliente (regla 31) en la etapa 2; sin programas de terceros. **B** igual que A, más control de archivos del cliente antes de abrir. **C** el detector solo frena y anota; el castigo lo decide el administrador.

**16. Aviso de caída y reinicio automático (DECIDIDO 2026-12-14: B). A programar.** La página de estado muestra además **cuántos jugadores hay conectados**. El usuario espera que el servidor público casi no se caiga; se sigue programando en local y se aplica al público cuando haya un cambio que lo valga, avisando (base del punto 17). Hoy (scripts, sin probar): hay arranque al iniciar sesión en Windows (`tools/instalar-autoarranque.ps1`), apagado limpio con `apagar.flag` y respaldo diario a las 04:30 (tarea instalada); **nada reinicia el servidor si se cae ni avisa**, y no hay cuenta regresiva a los jugadores antes de apagar. Opciones: **A (recomendada)** un vigilante gratis revisa cada minuto, reinicia (máximo 3 veces por hora), avisa en Discord «caído / volvió», y los apagados planeados avisan en el juego a los 10, 5 y 1 min; con servidor público, sumar un monitor externo gratis. **B** A más página de estado en la web y correo al administrador. **C** solo reiniciar y avisar al administrador, sin avisos a jugadores. No contratar ni crear cuentas sin preguntar.

**17. Cómo se publican cambios y mantenimientos (DECIDIDO 2026-12-14: A). A programar.** Hoy (scripts y código, sin probar con público): `tools/publicar-cliente.ps1` publica el cliente por archivos cambiados, con versión mínima obligatoria y notas; los cambios de datos del servidor tienen actualizaciones versionadas (126 archivos) que no borran personajes; no hay copia de pruebas de la base pública ni rutina de publicación. Base del usuario (punto 16): se programa en local y se aplica cuando haya un cambio que lo valga, avisando. Opciones: **A (recomendada)** cuando haya un cambio que lo valga, en ventana fija (martes 05:00 de Chile) con aviso 24 h antes; urgencias a cualquier hora con 10 min; probar antes en local con una copia de la base pública (sin correos ni claves), respaldo, aplicar, revisar y volver atrás si falla; datos solo con actualizaciones versionadas, nunca a mano; notas de cambios en la web. **B** mantenimiento todas las semanas el mismo día, haya o no cambios grandes. **C** publicar apenas esté listo, a cualquier hora, con 10 min de aviso.

**18. VIP: precio, pago y entrega (DECIDIDO 2026-12-14: C, con otra opción que no sea PayPal).** Ya decidido (§42): VIP y VIP Premium, EXP ×700 y ×900, zen +40 % y +70 %, 1 mes de VIP de regalo a los nuevos, sets vendidos sin tradeo. Hoy el código trae solo una marca `IsVip` que nada activa; no hay vencimiento ni forma de cobrar. Opciones: **A (recomendada)** pago automático en la web con una pasarela chilena (comisión por venta, por confirmar); 30 días: VIP $4.990 y Premium $8.990 (precios de partida, sin estudio); se activa solo y vale para toda la cuenta, sin renovación automática; el cobro se abre después del lanzamiento. **B** transferencia y activación a mano. **C** A más pago internacional (PayPal). Antes de cobrar: revisar con un contador lo tributario (y el abogado del punto 4). Con un servidor de US$35-80 al mes (dólar a ≈$950, supuesto) lo cubren unos 7 a 16 VIP al mes, sin contar comisiones.

**18 b. Cobro internacional (investigado 2026-12-14, proveedor por elegir).** dLocal Go: cobra en América Latina (tarjeta, efectivo, transferencia), sin cuota de alta ni mensual, abona en 3-7 días; en Argentina publica 3,49 % con tarjeta; comisiones de Chile y requisitos para comercio chileno sin verificar. Mercado Pago Chile: su documentación dice que solo recibe pesos de clientes del mismo país (sin fecha, confirmar). Stripe: no se pudo confirmar para Chile. USDT (Binance Pay): llega a cualquier país, comisiones de comerciante sin verificar. Antes de programar, preguntar al proveedor si acepta este tipo de tienda. Opciones: **A (recomendada)** Flow en Chile + dLocal Go para el resto; **B** solo dLocal Go; **C** Flow + USDT activado a mano.

**18 c. ¿Aceptan la tienda? (investigado 2026-12-14). Resultado: según sus reglas, no.** El usuario eligió Flow + dLocal Go + Mercado Pago **solo si aceptan la tienda**. MU Online es de Webzen y las tres prohíben vender lo que infringe propiedad intelectual de terceros. **dLocal Go** (términos leídos en https://dlocalgo.com/en/terms-and-conditions): lo prohíbe, puede rechazar o suspender sin aviso, retiene depósito y fondos. **Mercado Pago** (texto oficial de Chile no leído; prensa, sobre todo de Argentina): prohíbe productos que infrinjan propiedad intelectual, hasta cierre definitivo. **Flow** (términos no leídos: la página rechaza la lectura automática). No disfrazar la tienda (donaciones, hosting). **El cobro del VIP en MU normal queda sin proveedor, por decidir.**

**18 d. Qué cobran servidores con más de 6 años (leído 2026-12-14; antigüedad según cada sitio).**

- **Nexus MU** (Chile, 8 años), precios en WCoin al mes: VIP Premium 1.800 (doble EXP, Chaos 100 % de +10 a +15, más premios por reset) · Premium Plus 2.800 (suma servidor VIP con auto reset de 12 h y más joyas) · Pack de beneficios 2.000 (+2.500 en cada stat, +50 % EXP, nick con símbolos). Catálogo: nivel 1800 1.500 · 125 resets 1.000 · cambio de nick 1.100 · Harmony completo 4.900 · stats de grand reset 9.900 · arma mastery 1.500-3.900 · pentagrama 2.000-3.400 · combo completo S21 32.900. Premios por donar acumulado al mes. **El precio del WCoin en plata no es público** (está dentro de la cuenta). Pago manual por WhatsApp o ticket (transferencia por país, Yape, Plin, Pix), PayPal, Zelle y Binance; permite 2 o 3 cuotas; lo llama donación.
- **MuAwaY** (Brasil, desde 2007): PIX, boleto, PicPay, tarjeta, transferencia, cripto y PayPal; lo llama contribución; figura una empresa (GVR Tecnologia LTDA). Precio de VIP actual no visible (en 2013: Gold 20 GoldsWay/30 días, 1 GoldsWay = R$ 0,50).
- **MuOnline Philippines** (desde 2012): suscripción Gold 30 días 2.100 eCoins (+10x EXP, +2 % excelente, +5 % Chaos, offlevel); PayPal, GCash, remesas y revendedores; precio del eCoin dentro de la cuenta.
- **InfinityMU** (desde 2008) y **Mu Instinto** (Venezuela, desde 2018): tienda y precios piden iniciar sesión.
- Referencias sin antigüedad conocida: Mu Reino Latino (packs US$ 15-90; Yape, transferencia, Binance, PayPal, Western Union), MU Perú (Mercado Pago, S/ 3,60 = 100 monedas), muonline.ai (VIP desde € 9,99/30 días; Stripe y PayPal).
- Que otros usen un medio de pago **no prueba** que la empresa lo permita (ver 18 c).

**18 e. Medios que usa Nexus (revisado 2026-12-14).** Llamarlo «donación» no cambia nada: si se entrega VIP u objetos es una venta (donación es gratuita, art. 1386 del Código Civil). **Zelle:** pide cuenta y teléfono de EE. UU. y es de uso personal. **PayPal:** prohíbe lo que infringe marcas o derechos de autor. **Binance:** términos no leídos. **Cuentas por país** (México, Perú, Argentina, etc.): hay que tener cuenta o alguien de confianza en cada uno. **SII (Ley 21.713):** el banco informa las cuentas con 50 o más abonos de RUT distintos en un mes, o 100 en un semestre. La activación del VIP no depende del medio de pago: se puede programar ya.

**18 f. Términos y privacidad: ideas para los nuestros (leído 2026-12-14; son propuestas, escribirlos antes de abrir).**

Leídos: Nexus, InfinityMU, muonline.ai, Reino Latino (términos y privacidad), Agartha (solo términos), Mu Instinto (solo reglamento). MuAwaY no se leyó.

- Lo comprado es una licencia de uso, no propiedad. Reembolso solo si no se entregó o hubo falla técnica, con plazo corto y por el mismo medio.
- Si se retira o cambia algo pagado: aviso previo y reemplazo o devolución (Nexus). **Ninguno regula el cierre del servidor ni un reinicio: hay que escribirlo.**
- Reglas claras (las de mu-normal-moderacion.md), sanciones por escalones y forma de apelar.
- Privacidad: qué datos se guardan, para qué, con quién se comparten (hosting, pagos), cuánto tiempo, y borrado en 30 días.
- Una sola edad mínima en todos los textos (ellos usan 13, 16 o 18).
- Aviso de que el servidor no es de Webzen.
- **No copiar:** baneo permanente por reclamar un cobro, «sin reembolso bajo ninguna circunstancia», pedir carnet, sanciones a criterio del GM sin apelación, borrar cuentas sin aviso.
- **Ley chilena de datos (21.719):** la Ley 21.855 (23-11-2026) la aplazó al 15-10-2027.

**18 g. Donaciones y Global66 (2026-12-14).** Planteado, **sin confirmar por el usuario**: opción A (VIP programado, abrir sin cobrar) más donaciones sin ningún premio, por transferencia en Chile; VIP solo como premio de eventos. **Global66** (términos de Global 81 SpA leídos en parte): no nombran donaciones ni propiedad intelectual; pueden bloquear sin aviso por sospecha de uso ilícito y pedir origen de fondos; no es banco y el saldo no tiene garantía estatal; el saldo sin usar puede quedar administrado por 100x Corp (Panamá). Sus páginas de ayuda: mínimo US$ 20 por envío, envíos desde Argentina, Colombia, Ecuador, México y Perú (además de Chile), y no admite organizaciones benéficas sin registro. Sirve poco para donaciones chicas.

**18 h. DECIDIDO (2026-12-14): venta abierta desde la apertura.** El usuario no quiere abrir sin cobrar: se cobra, se entregan cosas a cambio y **se presenta como venta**, no como donación. **Reemplaza** «el cobro se abre después del lanzamiento» y descarta la propuesta de donaciones (18 g). Siguen los precios de 30 días (VIP $4.990, Premium $8.990) y el contador antes de cobrar. **Por decidir:** cómo se toma y confirma cada pago (ninguna pasarela revisada lo permite según sus reglas) y qué se vende además del VIP.

**18 i. DECIDIDO A (2026-12-14): pedido en la web con código.** El jugador pide el VIP en el portal, recibe un código, hace una transferencia bancaria normal con ese código en el comentario, el usuario comprueba la plata en su cuenta y aprueba con un clic; el VIP se activa solo. Nunca activar solo por el comprobante. Al principio solo Chile. Los datos de la cuenta se muestran solo a quien tiene un pedido (incluyen nombre y RUT). Propuesta sin confirmar: el pedido vence en 48 h. Cuenta: ver 18 j.

**18 j. DECIDIDO (2026-12-14): recibe la cuenta corriente MACH, por transferencia normal, sin el producto de comercio de Bci.** La transferencia es solo el medio de pago: cada pedido sigue siendo una **venta** y el panel guarda el registro (fecha, pedido, monto, producto) exportable para declararlo; se revisa con el contador antes de cobrar. Falta preguntar a MACH si la cuenta permite recibir pagos por ventas y sus topes.

**18 k. DECIDIDO (2026-12-14): sistema como Nexus, con WCoins.** La web vende **solo packs de WCoins** (pedido con código, transferencia a MACH, aprobación, igual que 18 i-j). Todo lo demás, VIP incluido, se compra dentro del juego en la tienda X pagando con WCoins. **Reemplaza** «el jugador pide el VIP en el portal» de 18 i. **Lo que hay hoy (revisado, no probado en juego):** el cliente `mu-main` trae la tienda X compilada y lee su lista desde archivos de guion; el servidor OpenMU **solo tiene definidos los paquetes** CashShop, sin saldo, catálogo, compra ni entrega: hay que programarlo. **Por decidir:** valor del WCoin y packs; qué se vende en la tienda.

**18 l. DECIDIDO A (2026-12-14): 1 WCoin = $1.** Precio del VIP: **no más caro que Nexus, quizá menos**. Nexus (su guía, confirmado): VIP Premium 1.800 y Premium Plus 2.800 WCoins por 30 días; lo que cuesta su WCoin en plata solo se ve con cuenta. Mientras no se sepa, 5.000 y 9.000 quedan **provisionales**. **Idea del usuario, sin decidir:** duelos con apuesta de WCoins (cada uno pone, el ganador se lleva todo). Hoy el duelo pide nivel 30 y 30.000 zen a cada uno y el ganador no recibe nada. Apostar algo comprado con plata puede tener problema legal (lo ve un abogado) y abre traspaso y venta de WCoins entre cuentas.

**18 m. DECIDIDO A (2026-12-14): duelos con apuesta en zen, no en WCoins.** Ambos ponen y el ganador se lleva el pozo; el servidor puede quedarse una parte. Reglas de detalle por confirmar.

**18 n. DECIDIDO y confirmado (2026-12-14), con botón «Sin apuesta»: flujo de la apuesta. La tarifa la pone siempre el retado.** A reta a B → a B le sale el mensaje del reto con un campo para escribir el monto y enviar (o rechazar) → a A le llega la propuesta y acepta o rechaza → recién ahí se descuenta el zen a ambos y empieza. Reemplaza «lo elige quien reta». Valen las demás reglas propuestas en la conversación: 100.000 a 100.000.000 zen (de partida), 10 % del pozo desaparece, sin la cuota de 30.000, quien se desconecta pierde, empate o caída del servidor devuelve, no empieza si el ganador pasaría el tope de zen. Propuesto: botón «Sin apuesta» y 30 s para responder. **Cambia cliente y servidor** (el cliente ya tiene una caja de reto, `CDuelMsgBox`, y cajas para escribir montos, `CTradeZenMsgBoxLayout`; faltan los mensajes nuevos).

**18 o. DECIDIDO B (2026-12-14): la tienda X vende sets al máximo.** 1) **Set socket** excelente +15 con 5 huecos en todas las piezas (es la meta de §66: esta se puede comprar; el gratis la consigue jugando). 2) **Set ancient** +15 con todas las opciones. 3) **Set excelente** +15 full. Los sets 2 y 3 cuestan **40 % menos** que el socket. Hay que **marcar en el servidor lo comprado** (para amarrarlo, 18 q). Referencia: Nexus cobra 7.900 WCoins por su set socket (+15, sin opciones excelentes, con arma y escudo o 2 armas), 4,4 veces su VIP Premium. **Por decidir:** precio; si incluye armas y escudo; si lo comprado se puede tradear o vender.

**18 p. DECIDIDO A (2026-12-14): precios de los sets.** Set socket 20.000 WCoins; set ancient y set excelente 12.000 cada uno. Cada set trae arma y escudo, o 2 armas (propuesto, como Nexus; sin objeción). **Por decidir:** si lo comprado se puede tradear o vender.

**18 q. DECIDIDO A (2026-12-14): lo comprado queda amarrado a la cuenta.** No se tradea, no se vende (ni a NPC ni a jugadores) ni se tira; puede ir al baúl y a otro personaje de la misma cuenta. **A programar:** marca por objeto (hoy `IsBoundToCharacter` es por tipo de objeto, en `ItemDefinition`), y esa marca permite saber quién compró. **Por decidir:** qué más vende la tienda X además de VIP y sets.

**18 r. Corrección (2026-12-14).** La frase «el set comprado no cuenta en la carrera» era una propuesta vieja **sin aprobar** (de cuando la carrera exigía set full) y **no rige**. Carrera vigente (§42): al reset 200, VIP de 30, 25, 20, 15 y 7 días del 1.º al 5.º, sin requisito ni premio de set. **Por decidir:** como el set comprado ayuda a correr, si la carrera se separa. Además, ya existe un catálogo de venta decidido: las **20 ideas** del 2026-12-13 (prestigio, comodidad, objetos y sala de jefes veterana); las opciones A, B y C de «qué más vender» se preguntaron sin tenerlas en cuenta.

**18 s. DECIDIDO (2026-12-14): no habrá carrera de resets.** Basta con el mes de VIP de regalo a los nuevos. Quedan sin efecto los premios de la carrera (§41 y §42) y la pregunta de 18 r. Los hitos cada 50 resets no cambian.

**18 t. DECIDIDO (2026-12-14): catálogo de la tienda X al abrir.** VIP, VIP Premium, set socket, set ancient, set excelente y **alas de 3.er nivel full**. **Nada más por ahora:** ninguna de las 20 ideas entra al abrir (siguen anotadas). Las alas quedan amarradas a la cuenta como los sets (18 q). **Por decidir:** precio de las alas.

**18 u. DECIDIDO (2026-12-14): el set completo lleva anillos y alas.** Cada set (socket, ancient y excelente) se vende con arma y escudo (o 2 armas), **2 anillos y alas de 3.er nivel, todo full**. El pendiente no se nombró y no va. Las alas sueltas quedan en 9.000 WCoins (entendido del «sí» a la opción A). **Por decidir:** precio del set completo (los 20.000 y 12.000 de 18 p eran sin anillos ni alas).

**18 v. DECIDIDO C (2026-12-14): precio del set completo (con 2 anillos y alas).** Socket 20.000 WCoins; ancient o excelente 12.000. Packs de WCoins (venían en la opción A de 18 l): 5.000 · 9.000 · 20.000 (+1.000 de regalo) · 40.000 (+4.000), 1 WCoin = $1. VIP 5.000 y Premium 9.000 siguen provisionales (falta ver el precio del WCoin de Nexus). **Por revisar:** alas sueltas a 9.000 son casi el precio de un set completo de 12.000.

**18 w. RESUMEN VIGENTE DEL PUNTO 18 (2026-12-14). Cerrado; reemplaza de 18 a 18 v donde difieran.**

- **Venta** abierta desde la apertura, presentada como venta. Sin pasarelas (sus reglas no lo permiten).
- **Cobro:** la web vende solo packs de WCoins → pedido con código → transferencia a la cuenta corriente MACH → el usuario ve la plata y aprueba → saldo en la cuenta. Panel con registro exportable. Solo Chile al inicio. Sigue siendo venta y se declara; contador antes de cobrar.
- **WCoin:** 1 = $1. Packs 5.000 · 8.000 · 15.000 · 22.000 (+1.000) · 30.000 (+2.000) · 40.000 (+4.000) (confirmados el 2026-12-16).
- **Tienda X al abrir (nada más):** VIP 30 días **8.000** y VIP Premium **15.000** (decidido el 2026-12-16, 18 y) · set socket completo **30.000** · set ancient o excelente completo **22.000** (decidido el 2026-12-16; reemplaza 20.000 y 12.000 de 18 v) · alas de 3.er nivel sueltas **8.000** · **Fenrir dorado 5.000** (+7 % de daño y +7 % de vida).
- **Set completo:** set + arma y escudo (o 2 armas) + 2 anillos + alas de 3.er nivel, todo full. Socket = excelente +15 con 5 huecos.
- Lo comprado queda **amarrado a la cuenta**.
- VIP: EXP ×700 y Premium ×900, zen +40 % y +70 % (§42); 1 mes de regalo a los nuevos. **No hay carrera.**
- Las 20 ideas de venta siguen anotadas, fuera de la apertura.
- **A programar:** tienda X en el servidor (hoy solo paquetes definidos), saldo de WCoins, lista de productos del cliente, marca por objeto comprado, web de pedidos y panel.
- Precio del VIP contra Nexus: decidido (18 y). MACH y contador los maneja el usuario: no recordárselos.

**18 x. DECIDIDO (2026-12-14): la tienda X vende el Fenrir dorado.** Queda amarrado a la cuenta (18 q). Según el código (sin probar), da vida y maná + nivel total x 0,5, daño físico + nivel/12 y mágico + nivel/25 (a nivel 400: +200 vida y maná, +33 y +16 de daño), además de la velocidad. **Precio (DECIDIDO 2026-12-16): 5.000 WCoins** (antes 4.000), y debe dar un aporte que se note: el de hoy es ínfimo contra un personaje lleno (§39 escala B: vida 200.000 y golpe 50.000; +200 de vida = 0,1 % y +33 de daño = 0,07 %). **Aporte (DECIDIDO 2026-12-14: A):** +7 % de daño y +7 % de vida (reemplaza los valores por nivel; la velocidad se mantiene), y solo se usa **un Fenrir a la vez**, aunque las demás mascotas sí se suman. A programar y simular. **Falta:** si además se puede conseguir jugando (no revisado si sale de la máquina).

**18 y. Referencia de Nexus MU (fotos del usuario, 2026-12-15).** Su WCoin cuesta **$10,5** en el pack de 500 ($5.250) y baja con los packs grandes: 2.060 por $21.000 ($10,2) · 2.620 por $24.940 ($9,5) · 3.180 por $29.140 ($9,2) · 5.240 por $47.250 ($9,0) · 10.500 por $91.880 ($8,7) · 21.250 por $183.750 ($8,7) · 35.000 por $267.750 ($7,65). En pesos, entre el pack mejor y el más chico: **VIP Premium 1.800 = $13.800 a $18.900** · Premium Plus 2.800 = $21.400 a $29.400 · Pack de beneficios 2.000 = $15.300 a $21.000 · set socket 7.900 = $60.400 a $83.000 · Jewel of Luck 120 = $900 a $1.260. Su tienda dentro del juego tiene pestañas de WCoins, Goblin Points (se ganan jugando) y Pack de inicio, y categorías General, Muuns, Buffs por WC, Pets, Earrings, Evoluciones, Artefactos y Seeds. Los nuestros: VIP 5.000 y Premium 9.000 provisionales (1 WCoin = $1), set socket 20.000, ancient o excelente 12.000, alas 6.000, Fenrir dorado 4.000; es decir, entre un cuarto y dos tercios de lo de Nexus (VIP un 26-36 %, Premium un 48-65 %, set socket un 24-33 %). **DECIDIDO (2026-12-16): VIP 8.000 y VIP Premium 15.000** (30 días; el usuario subió la opción A de 7.000 y 12.000). Reemplaza los 5.000 y 9.000 provisionales. Por ver: los packs (el de 5.000 no alcanza para un VIP) y el precio de los sets.

**19. Contenido de las cajas (DECIDIDO 2026-12-14: C, cajas generosas). A programar.**

**Hoy (código de inicialización, sin probar en juego ni revisar la base).** La caja es un solo objeto con nivel (Box of Luck = 0, Kundun +1 a +5 = 8 a 12) y se abre tirándola al suelo. Box of Luck: 50 % un objeto **+6** (armas y sets bajos, rara vez Chaos, Bless o Soul), si no, 10.000 de zen. Kundun: 20 % un excelente +0, si no, 50.000 / 100.000 / 150.000 / 200.000 / 250.000 de zen. No traen sets con sockets ni ancient. Los dorados Soldier, Vepar y Wheel no sueltan caja.

**Caja por rango** (los mapas son los de §51):

| Rango | Dorado | Caja |
|---|---|---|
| Sin reset, 30-200 | Budge Dragon | Box of Luck |
| Sin reset, 201-400 | Goblin | Kundun +1 |
| 1-5 | Soldier | Kundun +2 |
| 6-20 | Titan | Kundun +3 |
| 21-40 | Vepar | Kundun +3 |
| 41-60 | Lizard King | Kundun +4 |
| 61-90 | Wheel | Kundun +4 |
| 91+ | Tantallos | Kundun +5 |
| Todos | Golden Dragon | Kundun +3 |

**Contenido:**
- **Kundun +1 a +5:** 40 % excelente, 15 % una Bless o Soul, 45 % zen (cantidades de hoy). El excelente sigue las reglas de §45 (suerte 50 %, 10 % con 2 opciones). Los sets de cada caja, como hoy.
- **Box of Luck** (entendido así al elegir C, **sin confirmar**): 50 % objeto de **+0 a +4** (lo decidido para lo normal; hoy +6), 15 % una Bless o Soul, 35 % zen (10.000).
- **Sin tope diario**: solo el ya decidido, 3 por cuenta en cada invasión (hasta 18 al día). La caja se puede guardar y tradear.

**Calculado de las cajas (punto 19), sin simular** (contra 4 h de caza: ≈3,2 excelentes, 2,4 Bless y 2,4 Soul): con 6 cajas al día, +2,4 excelentes y +0,45 Bless y Soul; con 18 (ganando todo), **+7,2 excelentes y +1,35 Bless y +1,35 Soul**. Con 18 las cajas solas pasan el tope de §52 (eventos juntos ≈1,2 Bless y ≈1,2 Soul al día) y con Blood Castle y Devil Square sería ≈2. Se dijo al presentar que las joyas iban más rápido con C; **simular antes de programar** y, si el set +15 se acorta demasiado, poner tope diario o bajar el 15 %.

**20. Viajes: niveles y costos (DECIDIDO 2026-12-14: A, costos como hoy). A programar** solo lo de Swamp y Vulcanus.

- **Costos:** los de hoy en la lista de viaje (2.000 a 18.000 de zen); Vulcanus 15.000. Con ≈10 viajes por reset (supuesto) es ≈2 % de los 5 millones que caen por reset.
- **Niveles:** como hoy (§43), salvo **Swamp 340** (antes 400). La Arena sigue en 50. **Vulcanus 400** (§66; hoy 30), con monstruos fuertes (§66). Magic Gladiator, Dark Lord y Rage Fighter mantienen el descuento de 1/3, salvo en los destinos de 400 (código).
- `/reset` lleva a la ciudad (§62). Al programar: servidor (`WarpInfo`) y lista de viaje del cliente; para Vulcanus, además, quitar la regla de Gens y revisar el índice (§66).

**Con esto quedan decididas las 20 cosas obligatorias (§63 B).**

## 65. Alargar el set +15 (2026-12-14, en evaluación, sin decidir)

Ideas del usuario: que las piezas caigan de cualquier raza; que todos los sets full aporten lo mismo; que el set con sockets sea el mejor. Probado en una copia del simulador (8 repeticiones, jugadores gratis del primer día; `tools/mu_sim` sin tocar):

| Caso | Set a los 6 meses | El más rápido (día) |
|---|---:|---:|
| Hoy: cae de cualquier raza | 36 % | 22 |
| Solo de tu raza | 72 % | 14 |
| Todos los sets iguales | 39 % | 17 |
| Hoy + material con límite semanal (piso de 91 días, aproximado) | 32 % | 91 |

- **Cualquier raza ya es así** en el juego (`DefaultDropGenerator` no filtra por clase) y en el simulador.
- **Sockets:** hay sets y recetas de semillas en el servidor (sin probar en juego); Summoner y Rage Fighter no tienen set con sockets.
- **Recomendado (sin decidir):** A, el set con sockets como etapa final, con un material por cuenta, sin tradeo y con cupo semanal; más un álbum donde entregar piezas sobrantes. B, sockets sin cupo. C, todos los sets iguales más álbum.
- **También abierto:** qué es «personaje completo» (las armas no se simulan; alas de 3.º y +15 tampoco) y corregir en el simulador la Pluma de Loch (usa 0,05 %; lo decidido es 0,5 %).

**Respuesta del usuario (2026-12-14): no quiere cupo semanal ni álbum.** Pidió saber cómo se sockea. Receta hoy en el servidor (`SocketSystem.cs`, sin probar en juego), NPC en Elveland: semilla = 1 excelente +4 **y** 1 ancient +4 + Chaos + Creation + Harmony + 1.000.000 (80 %, máx. 90 %); esfera de semilla = semilla + esfera (cae de monstruos) + Chaos + Creation + 1.000.000 (80 %, máx. 90 %); montar = esfera de semilla + pieza con socket libre + Chaos + Creation + 1.000.000 (100 %); quitar 1.000.000. Las piezas caen con 1 a 3 sockets. 5 piezas × 3 sockets, a 80 %: ≈57 M de zen, ≈57 Chaos, ≈57 Creation, ≈23 Harmony, ≈23 excelentes y ≈23 ancient (calculado, no simulado). Falta revisar si la semilla debe pedir excelente **o** ancient.

**Huecos (datos del servidor, 2026-12-14):** las 5 piezas de set, espadas, mazas, bastones y escudos tienen máximo 3; solo el Stinger Bow admite 5. Al caer salen 1 a N al azar, igual en todos los mapas.

**Simulación de la receta (2026-12-14, copia del simulador, 8 repeticiones, comercio perfecto, jugadores gratis del primer día, 6 meses):**

| Meta | La logran | El más rápido (día) |
|---|---:|---:|
| Hoy (set excelente +15, sin sockets) | 36 % | 22 |
| Con sockets llenos, sirve cualquier número de huecos | 34 % | 22 |
| Con sockets llenos y 3 huecos en cada pieza | 8 % | 35 |

- La receta casi no alarga (≈2 días): sobran Creation, Chaos, excelentes y ancient; solo el zen atrasa un poco. «Excelente o ancient» y Harmony ×4 dan lo mismo. Lo que alarga es exigir 3 huecos.
- **Supuestos sin medir:** Harmony cae como la Creation (no está definido), las esferas no faltan, todas las clases tienen set con sockets; no se cuentan las Bless para subir a +4 lo sacrificado.
- **Sin decidir:** A (recomendada) dos metas, set full con cualquier número de huecos y set perfecto de 3 huecos; B exigir 3 huecos; C una intermedia (mínimo 2 huecos, sin simular).

**Máximo de huecos, verificado (2026-12-14):** las piezas de set admiten 3 en el servidor y según una guía de fans (muonlinefanz.com/guide/items/socket), que da 5 solo a armas de dos manos. El cliente soporta hasta 5 (`MAX_SOCKETS`). Las páginas oficiales de Webzen probadas ya no existen (404), así que no hay confirmación oficial; tampoco sobre si la semilla pide excelente **y** ancient u **o**.

**Con 5 huecos (2026-12-14):** el usuario mostró capturas de piezas de set con 5 (probablemente servidores privados: mezclan elementos de arma en armadura). El servidor (`ItemSerializerHelper.MaximumSockets = 5`) y el cliente (`MAX_SOCKETS 5`) los soportan; sería cambiar `MaximumSockets` de las piezas, sin probar en juego.

| Con máximo 5 (huecos al azar 1 a 5) | Set a los 6 meses | El más rápido (día) |
|---|---:|---:|
| Cualquier número | 33 % | 22 |
| Mínimo 3 | 19 % | 23 |
| Mínimo 4 | 10 % | 42 |
| Exigir 5 | 6 % | 44 |

Sin decidir. Recomendado: subir a 5 con dos metas (set full con cualquier número, set perfecto con 5). Falta medir cuánto más fuerte deja al personaje.

**DECIDIDO (2026-12-14): máximo 5 huecos y una sola meta, el set perfecto (los 5 huecos)**; no hay dos metas, y **las esferas caen solo en los mapas grandes, con la caída vigilada**. Los frenos buscados: conseguir ancient, obtener la semilla que se quiere y montarla. A programar. Hoy en el servidor: 5 esferas (nivel = fuerza, cualquiera entra en cualquier hueco); caen la 1, 2 y 3; la 4 y la 5 no caen. Semillas de armadura posibles: agua 5 opciones, viento 6, tierra 1. Set perfecto ≈39 ancient y 39 excelentes (25 huecos, 80 % de éxito dos veces, con comercio). **DECIDIDO: una esfera por mapa: 1 Aida, 2 Kanturu, 3 Karutan, 4 Swamp, 5 Raklion.** Las 5 ya existen en servidor y cliente (datos y modelos `s30_sphere01-05`; sin probar en juego): no hay que crear objetos, solo configurar la caída por mapa y quitarlas de la caída general. Faltan los porcentajes y si el set perfecto exige algún nivel de esfera.

**Vulcanus (pedido del usuario, 2026-12-14): usarlo para esferas, para no sacar esferas y set en el mismo intento.** El mapa (63) tiene monstruos nivel 107-124; viaje 15.000 zen, nivel 30. **No deja viajar con M** porque el cliente lo trata como mapa de Gens (`IsStrifeMap`, `SetStrifeMap`, `WD_63PK_FIELD`) y el servidor no tiene Gens (leído en el código, sin probar); habrá que quitar esa regla en el cliente. **Ojo:** según la tabla de §45 (sin aprobar), los sets con sockets caen en Karutan y Swamp (no en Raklion), junto a las esferas 3 y 4. **Propuesto, sin decidir:** A, Raklion da los sets con sockets y nada de esferas; esferas 1 Aida, 2 Kanturu, 3 Karutan, 4 Swamp, 5 Vulcanus. B, las 5 esferas en Vulcanus. C, solo pasar la 5 a Vulcanus. También pendiente: nivel de esfera que exige el set perfecto, y que Summoner y Rage Fighter no tienen set con sockets.

**DECIDIDO (2026-12-14, reemplaza «una esfera por mapa» y las opciones A-C de Vulcanus): los sets y armas con sockets se reparten entre Karutan, Swamp y Raklion; las esferas caen solo en Vulcanus, los niveles 1 a 5, siendo la 5 la menos probable.** A programar (configurar la caída y abrir el viaje a Vulcanus). Falta: qué set y arma cae en cada uno de los tres mapas y los porcentajes de las esferas.

**Esferas (2026-12-14):** sin regla por hueco: cualquier esfera sirve y se espera que todos busquen la 5 para los 25 huecos. **DECIDIDO (2026-12-14): los tiempos de B divididos en 2.** Por muerte en Vulcanus, niveles 1 a 5: 0,16 · 0,08 · 0,04 · 0,02 · 0,01 % (a 2.000 muertes/h, sin medir: una cada 20 min, 40 min, 1¼ h, 2½ h y 5 h). 25 huecos con esfera 5 ≈31 esferas ≈155 h por jugador sin comprar.

**DECIDIDO (2026-12-14): A, Summoner y Rage Fighter reciben sockets en su mejor set actual y sus armas.** Summoner: set Aura (su bastón Eternal Wing Stick ya tiene sockets; sube a 5). Rage Fighter: set Phoenix Soul (casco, armadura, pantalón y botas: no usa guantes) y el arma Phoenix Soul Star (hoy no cae de monstruos; **va a caer**, confirmado con el usuario, en los mapas de sets y armas). A programar: sockets en el servidor y agregar los objetos a la lista fija del cliente (`CSocketItemMgr::IsSocketItem`), con actualización. Ojo: Magic Gladiator (sin casco) y Rage Fighter tienen 4 piezas (20 huecos, no 25).

## 66. Sockets: resumen vigente (2026-12-14; reemplaza lo de §65)

- **Meta única:** set perfecto = piezas excelentes +15 con los 5 huecos llenos. Máximo 5 huecos (hoy 3), al azar al caer. Cualquier esfera entra en cualquier hueco. Sin cupo semanal ni álbum.
- **Reparto de caída:** Karutan guantes y botas; Swamp cascos y pantalones; Raklion armaduras y armas (se entiende que los escudos van con las armas).
- **Esferas solo en Vulcanus,** por muerte, niveles 1 a 5: 0,16 · 0,08 · 0,04 · 0,02 · 0,01 %.
- **Sockets nuevos:** Summoner set Aura; Rage Fighter set Phoenix Soul y el arma Phoenix Soul Star (que pasa a caer). Magic Gladiator y Rage Fighter tienen 4 piezas.
- **A programar:** máximo de huecos, sockets nuevos en servidor y en la lista del cliente (`CSocketItemMgr::IsSocketItem`), caída por mapa (quitar esferas de la caída general), abrir el viaje a Vulcanus (quitar la regla de Gens del cliente, revisar el índice 42 contra el 37 del servidor, nivel y costo).
- **Caída de piezas excelentes con socket (DECIDIDO 2026-12-14, por horas de caza en su mapa, promedio):** de 1 a 4 huecos, una cada ≈40 min entre todas, repartidas 30·25·20·15 (1 hueco cada 2 h, 2 cada 2 h 24, 3 cada 3 h, 4 cada 4 h); de 5 huecos, una cada ≈4½ h, la menos probable. Total: una cada ≈35 min. A 2.000 muertes/h (sin medir): 0,075 % (1-4) y 0,011 % (5) por muerte. Cualquier pieza y clase del mapa. Hoy los huecos salen parejos. **Garantía (DECIDIDO 2026-12-14: B):** si en 9 h de caza en esos mapas no ha caído ninguna de 5 huecos, cae segura (**por cuenta**, decidido 2026-12-14; se guarda entre sesiones).
- **Ancient (DECIDIDO 2026-12-14: A):** sin fuentes nuevas (Chaos Castle y Land of Trials); la semilla pide excelente **y** ancient. Volver a simular.
- **Vulcanus (DECIDIDO 2026-12-14):** se entra con nivel 400; pelea para personajes full (132+ resets): ≈4 s por monstruo (no 8), monstruos en grupos de 3-4 y que peguen fuerte: sin pociones te matan. Calculado con la escala B de §39 (golpe 50.000, vida 200.000) y un golpe cada ≈2,4 s por monstruo (supuesto): ≈200.000 de vida y ≈12.000 por golpe (6 %); 4 encima matan en ≈10 s sin poción y con la poción (10 %/s) apenas se aguanta. Falta ajustar al probar; las caídas de esferas suponen 2.000 muertes/h.
- **Fuerza (DECIDIDO 2026-12-14):** set excelente +15 = 100 %, ancient = 110 %, **socket = 120 %**. Sin repetir la misma opción en una pieza y con los valores de socket recalculados.
- **Gemstone y Creation (DECIDIDO 2026-12-14):** 0,035 % por muerte ambas; la receta se mantiene como hoy (Creation en los tres pasos, ≈95 para 25 huecos ≈136 h; Harmony ≈70 h).
- **Falta definir:** que el bono de socket mire los 5 huecos (hoy 3); simular el diseño completo. El usuario acepta que Creation (≈136 h) y esferas (≈155 h) frenen tanto o más que el ancient: basta con que haya freno.

## 67. Sockets: recomendaciones sobre lo que falta (2026-12-14; historial: lo decidido quedó en §66)

**Hallazgos (código, sin probar en juego):**
- No se encontró ningún límite para repetir la misma opción de socket (`MountSeedSphereCrafting` solo mira que el hueco esté libre). Con los valores de hoy y esferas 5 en 25 huecos: vida x1,08 por hueco = x6,8; reducción de daño +8 % por hueco = 200 %. En el arma, daño excelente +14 % por hueco = 70 %.
- El bono de socket solo mira los primeros 3 huecos (`Index < 3`): ajustar al subir a 5.
- La receta pide ≈95 Creation para 25 huecos; con 0,005 % de caída son ≈950 h de caza (calculado, 2.000 muertes/h): sería el freno real, no el ancient.
- Los excelentes que caen ya salen con huecos (1 a 5).
- Vulcanus: ≈230 monstruos comunes con 20.000-60.000 de vida (más débil que el Raklion de hoy) y ≈19 de más de 500.000.

**1. Caída de piezas excelentes con socket (por muerte, en su mapa):** A (recomendada) 0,02 % (1 cada 2½ h; set ≈60 h con comercio) · B 0,04 % (≈30 h) · C 0,01 % (≈125 h). Las normales caen como cualquier objeto.

**2. Ancient:** A (recomendada) sin fuentes nuevas (Chaos Castle y Land of Trials) y semilla con excelente **y** ancient (≈39 ancient); hoy según el simulador sobran, esto les da salida; volver a simular · B sumar jefes de sala · C bajar el premio de Chaos Castle a 3 por semana.

**3. Harmony y Creation:** A (recomendada) Gemstone cae 0,02 % en Karutan, Swamp, Raklion y Vulcanus (≈120 h para ≈39 Harmony); la Creation se pide solo en el primer paso (≈39) y sube a 0,02 % (≈100 h) · B Gemstone 0,02 % sin tocar la Creation (≈950 h) · C ambas a 0,05 % (≈190 h la Creation con la receta de hoy).

**4a. Dificultad de Vulcanus:** A (recomendada) como la jaula 5 (resets 31-40, ≈x7 de Raklion, ≈130.000 de vida en la tabla de §39) · B como las jaulas 9-11 (x11, ≈210.000) · C como hoy.

**4b. Cuánto más fuerte deja el set perfecto (sobre el mejor set excelente +15):** A (recomendada) ≈+25 % en daño y aguante (el ancient quedó en ≈+10 %) · B ≈+15 % · C ≈+50 %. En las tres: no repetir la misma opción en una pieza y recalcular todos los valores.

**Respuesta del usuario (2026-12-14):** punto 1: 5 huecos cada ≈4½ h; punto 3: propone 0,035 % para Gemstone y Creation (calculado a 2.000 muertes/h: una de cada una cada ≈1 h 25 min; con la receta de hoy 25 huecos piden ≈95 Creation ≈136 h, o 39 si va solo en la semilla ≈56 h; 39 Harmony piden ≈49 Gemstone, refinado al 80 %, ≈70 h); puntos 4 y 5: ver §66; lo demás, A.

## 68. Las 10 opcionales (§63 C): decisiones

**1. Guía dentro del juego (DECIDIDO 2026-12-14: solo la guía en la ventana de F1). A programar (cliente).** Páginas cortas en español, una por tema. Sin avisos automáticos, sin comando `/guia` y sin misiones ni premios. Hoy F1 muestra las teclas (`NewUIHelpWindow.cpp`, sin revisar en pantalla). Temas propuestos, sin confirmar: reset · salas por rango · jaulas · jefes · eventos y entradas · invasión dorada y cajas · joyas, Chaos Machine y sockets · mercado y comercio · tope de 10 h y `/horas` · VIP y tienda X · comandos y reglas. Escribirlas al final, con las reglas ya programadas.

**2. Ranking y perfil en la web (DECIDIDO 2026-12-14: A). A programar.**

- **Rankings (acumulados, no por mes):** Resets, Nivel Master, PK, Duelos, Gremios, Blood Castle, Devil Square y Chaos Castle.
- **Sin rankings mensuales, sin salón de la fama y sin premios:** nadie recibe VIP por ranking. **Reemplaza** el ranking mensual con VIP (7, 5 y 3 días) y el salón de la fama decididos en §57 (punto 1, A); el contenido nuevo cada 6 meses (C) no cambia.
- **PK:** se mantiene §63 pregunta 10 (cada víctima una vez al día, de tu rango o superior; misma IP solo si el verificador las reconoce como familia).
- **Perfil:** nombre del personaje, clase, nivel y master, resets, los cuatro stats, estado PK y gremio. **No muestra** premios ganados, equipo, zen, mapa, si está conectado ni la cuenta.
- Referencia: Nexus MU (mirado el 2026-12-14) publica Nivel Master, Reset, Grand Reset, Guild, Asesinos, Duelos, Gens, Blood Castle, Devil Square, Chaos Castle, Bomb Game, Mu Rummy y Caza de Monstruos; su perfil muestra además país, grand resets y Gens.
- Falta: que el servidor guarde los datos (hoy el portal solo tiene ranking y perfil del MOBA).

**3. Discord con avisos automáticos (DECIDIDO 2026-12-14: A). A programar.**

- **Canal público (jugadores):** caídas y vuelta, mantenimientos, notas de cambios, Castle Siege, invasión dorada (cada 4 h) y Kundun.
- **Canal privado (usuario y, si los hay, moderadores):** avisos graves de moderación y reinicios.
- Avisos de un solo sentido (webhooks), sin bot. Hoy no hay nada de Discord en el código. El usuario crea el servidor de Discord; la invitación va en la web. Sin costo.

**4. Logros y títulos (APLAZADO 2026-12-14): se ve cuando el servidor esté en marcha.** Se presentó: A unos 15 títulos difíciles sin poder, B solo los ya decididos, C logros con premios. Queda por confirmar qué pasa con el título del premio del Dragón Rojo (§36) y los de los hitos: se entiende que al abrir el Dragón Rojo da solo el aura.

**5. Tienda de apariencia: no entra al abrir** (ya decidido en §64, 18 t: en la tienda X solo VIP, sets y alas). Se ve después junto con las 20 ideas de venta.

**6. Premio por conexión diaria (DECIDIDO 2026-12-14: B, no habrá).** Los eventos, las misiones semanales y las cajas ya dan motivos para volver.

**7. Invitar a un amigo (DECIDIDO 2026-12-14: B, sin sistema de invitación).** El nuevo ya recibe el kit y un mes de VIP.

**8. Fines de semana con EXP extra (DECIDIDO 2026-12-14: B, todos los fines de semana). A programar.** Sábado y domingo EXP ×1,5. Se suma con el Happy Hour y respeta el tope de ×1.500 (gratis ×750, VIP ×1.050, Premium ×1.350; en Happy Hour, VIP y Premium topan en ×1.500). Calculado: ≈14 % más EXP a la semana jugando igual todos los días. **Simular**: acelera los resets, que ya van más rápido de lo planeado.

**9. Mercaderes ambulantes (DECIDIDO 2026-12-14: A). A programar.** Los mercaderes ambulantes (NPC 248 y 250) se siguen moviendo y venden lo mismo; Marlon y Zyro quedan fijos (quitarles el modo ambulante). Hoy: plug-in `WanderingMerchants`, cambia de lugar cada 1 a 3 horas (código; sin probar ni revisar si está encendido).

**10. Mascotas y monturas (DECIDIDO 2026-12-14: A). A programar.** Dinorant, Fenrir, Dark Horse y Dark Raven desde el primer día, con las recetas de hoy. Antes de abrir, comprobar que los materiales caigan y que cada montura funcione (recetas vistas en el código, sin probar; caída de materiales sin revisar).

**Resumen de las opcionales:** 1 guía en F1 · 2 rankings acumulados y perfil básico · 3 avisos en Discord · 4 logros aplazados · 5 tienda de apariencia no al abrir · 6 sin premio diario · 7 sin invitaciones · 8 EXP ×1,5 todos los fines de semana · 9 mercaderes ambulantes, misiones fijas · 10 todas las monturas.

## 69. Problemas del simulador (P1-P11): decisiones

**P1, los resets se terminan en ≈3 semanas (DECIDIDO 2026-12-16: A). A programar.** Se abre **sin grand reset** (como ya estaba, §63 A1), pero queda **programado y apagado**, para que el usuario lo encienda cuando los primeros se acerquen a 1.000. Los premios por hito se cobran **una sola vez**. Simulado: quedan 66 de cada 100 a los 6 meses, contra 38 sin nada. No se bajó la EXP ×500. **Falta al programar:** qué da y qué cuesta cada grand reset (base: §42) y cómo cuentan los rangos de salas después (propuesto, sin confirmar: sumar 1.000 por cada grand reset).

**P2, el set +15 no dura 3 meses para todos (DECIDIDO 2026-12-16: A).** Se deja como está: quien juega 3-6 h tarda ≈99 días y el más dedicado ≈1 mes (simulado); no se bajan los excelentes. **Falta:** simular las cajas generosas (§64, 19), que lo adelantan y no estaban en el informe.

**P3, sobran Soul y Chaos (DECIDIDO 2026-12-16: C, dejarlo así).** Soul barata ayuda a los nuevos; no se cambian caídas ni costos por este motivo. La Chaos tiene gasto nuevo con los sets de 5 huecos (≈95 por set, un paso = 1 Chaos) y **puede incluso faltar** (≈300 h solo cazando, calculado, sin contar eventos): simular.

**P4, excelentes y ancient no valen nada (DECIDIDO 2026-12-16: A, dejarlo así).** Las semillas de socket (excelente + ancient) les dan gasto: ≈39 de cada una por set de 5 huecos. Sin reciclaje por ahora. **Simular con 5 huecos:** el ancient (solo Chaos Castle y Land of Trials) podría pasar de sobrar a faltar.

**P5, salas vacías (DECIDIDO 2026-12-16: A, unir solo si no alcanza). A programar.** Illusion Temple mantiene sus 4 salas por resets (sin reset · 1-20 · 21-60 · 61+); si al partir una no junta 4 jugadores, **se une solo con la de al lado**. Parte desde 2 contra 2 (antes 3 contra 3), con **6 turnos al día** (antes 12) y equipos repartidos parejos por resets. Chaos Castle no pierde turnos (de ahí sale el ancient). Sin probar ni simular.

**P6, salas bajas solas (DECIDIDO 2026-12-16: A). A programar.** Todos los eventos con salas por resets siguen la regla de P5: si al partir una sala junta menos de 3 jugadores, se une con la de al lado. En la unida, los monstruos son los de la sala más baja y cada uno cobra el premio de su rango. Sin probar ni simular.

**P7, los jefes rinden mucho más (DECIDIDO 2026-12-16: C, dejarlo así).** Cada jefe sigue pagando como 30 min de caza en EXP y zen: es lo que más gente junta. No se frena por aquí el ritmo de resets (ver P1).

**Mapas de sockets fuertes (DECIDIDO 2026-12-16, pedido del usuario). A programar.** Los monstruos de **Karutan, Swamp, Raklion y Vulcanus** dan pelea como los de Vulcanus (§66: para personajes full, 132+ resets; ≈200.000 de vida, ≈12.000 por golpe, grupos de 3-4; sin pociones matan; calculado, sin probar). Reemplaza el Raklion «para sin reset» de §23 y §39. **Consecuencias:** con menos de 132 resets no se caza ahí, y los sets de escalón 4 y 5 salen solo cazando full (o por mercado). **Al calibrar:** subir los porcentajes de caída de piezas, esferas y joyas de esos mapas para mantener las horas decididas (se calcularon a 2.000 muertes/h). Las jaulas conservan su fuerza actual de diseño (ya no se miden contra este Raklion; interpretado, a confirmar si molesta).

**P8, las jaulas casi no se usan (DECIDIDO 2026-12-16). A programar.** Jaulas con **2,5 veces más EXP**, monstruos igual de fuertes, joyas, zen y excelentes como en cualquier mapa (ya no la mitad) y **sin piezas de set**: el set se busca en los mapas. Reemplaza el «+25 % EXP y mitad de objetos». Sin simular; lo probado con objetos normales daba 17 % de la caza (6-129 resets), y sin sets será algo menos.

**P9, se pierde la mitad de la EXP de premios (DECIDIDO 2026-12-16: A).** Se deja la reserva de 3 resets (§63 A2) sin cambios; a los de 1.000 resets les da uso el grand reset (P1).

**P10, el tope de 10 h casi no cambia nada (DECIDIDO 2026-12-16: A).** Se deja el tope: protege contra varias cuentas cazando, que el simulador no mide.

**P11, la caza en grupo puede acelerar mucho todo (DECIDIDO 2026-12-16: A). A programar.** Hoy cada miembro recibe la EXP completa de cada monstruo del grupo más 5 % por miembro extra (`Party.cs`), así que 5 pueden subir ≈6 veces más rápido. Se deja el reparto **configurable**, se **mide con bots antes de abrir** y, si un grupo de 5 sube más del doble de rápido que uno solo, se baja hasta ese doble.

**Con esto P1-P11 quedan decididos.**

## 70. Lo que faltaba del juego: decisiones

**Joya Guardian (DECIDIDO 2026-12-16). A programar.** Cae **en todos los mapas, Land of Trials incluido, a 0,01 % por muerte** (3 veces más difícil que la Soul, 0,03 %; Land of Trials baja de 0,1 %, así que el castillo ya no tiene ventaja en esta joya). A 2.000 muertes/h (sin medir): una cada ≈5 h. La receta se mantiene (Guardian + 1 Harmony + 10 millones; 50/60/70 %; al fallar no se pierde el objeto). Sus opciones pasan a **porcentaje: un equipo completo da ≈+5 % entre jugadores** (hoy +200 puntos, casi nada). Interpretado, a confirmar si molesta: «en Land of Trials igual» = la misma caída que el resto, y se mantiene el +5 %. Equipo completo ≈9 intentos ≈90 millones de zen (calculado): revisar con el zen.

**Piedras de refinado:** nada que decidir; se fabrican en NPC con objetos que sobran (código, sin probar).

**Kalima (DECIDIDO 2026-12-16: A). A programar.** Se sigue entrando con 5 símbolos → mapa perdido → portal para el grupo. Los monstruos de cada Kalima (1 a 7) suben de fuerza por etapa, con **Kalima 7 como Raklion**, y cada **Illusion of Kundun suelta una caja de Kundun** (contenido de §64, 19). Tope natural: reaparece a las 3 h (≈8 cajas al día por Kalima, para todo el servidor). Interpretado, a confirmar si molesta: Kalima 1-5 sueltan la caja +1 a +5 y la 6 y 7 la +5. Calibrar la fuerza y simular las cajas. El jefe Kundun de §38 es aparte.

**Pelea entre clases (DECIDIDO 2026-12-16: A). A programar.** Antes de abrir se mide con bots cada clase contra cada clase y se ajusta **solo el daño entre jugadores**; meta: con el mismo equipo, ninguna gana más de 6 de cada 10. El duelo debe durar **≈17 s como mínimo** (reemplaza los 12-18 s de §18; interpretado, a confirmar si molesta: meta 17-20 s, con las pociones puestas). La medición con bots es aproximada; lo fino se corrige con el servidor abierto.

**Opciones de socket (DECIDIDO 2026-12-16: A). A programar.** Todas en **porcentaje y parejas**: el set completo con esferas 5 da ≈+20 % de daño y ≈+20 % de aguante sobre el mejor excelente +15, sin repetir opción en una pieza; las esferas 1 a 4, menos en proporción. Los números por opción se calculan al programar y se comprueban con bots.

**Detalles chicos (DECIDIDO 2026-12-16). A programar.**
- **Kit de bienvenida:** arma y el primer set de su clase +4, 50 pociones de vida y 50 de maná. Las pociones sí se venden y traspasan (usuario, 2026-12-19); el arma y el set no.
- **Tiendas:** todos los sets del primer escalón de cada clase, con sus armas (regla de §64, 7).
- **Poción grande:** cura SD igual que vida (10 % contra monstruos, 5 % entre jugadores); maná grande 5.000; pila 255; reparar un set completo ≈1,5 millones.
- **Box of Luck:** 50 % objeto +0 a +4, 15 % Bless o Soul, 35 % 10.000 de zen.
- **Fenrir dorado:** solo en la tienda X.
- **Packs de WCoins:** 5.000 · 8.000 · 15.000 · 22.000 (+1.000) · 30.000 (+2.000) · 40.000 (+4.000).

**Con esto queda definido el juego.** Falta medir en el juego (no es decisión todavía): ritmo de caza, zen y lo anotado para simular (§0).

## 71. Rate que se anuncia (DECIDIDO 2026-12-16)

**Se anuncia ×1000** (VIP ×1200, Premium ×1400) **y la tabla de niveles pide el doble de EXP**, así que se sube igual de rápido que con el ×500 de §42. El usuario rechazó bajar la velocidad: en la comunidad un ×500 ya se ve lento. Los VIP, con la misma ventaja de antes y no el doble (interpretado, a confirmar). Programado en el servidor; falta la barra de EXP del cliente y el VIP.

## 72. Sin mecánicas por clase (2026-12-17)

**DECIDIDO por el usuario:** «no habrá mecánica, solo usar el skill que más daño haga o los que quiera, todos sirven; solo el BM tiene su mecánica de combo».

Reemplaza en §9 a §16 y en §12 (R1): quedan fuera la cadena elemental del Grand Master, las marcas de la High Elf, el Filo arcano del Duel Master mixto, el +25 % de la Summoner contra malditos y el ~112 % de las clases sin mecánica (DL, Rage Fighter, DM). Los buffs y maldiciones de cada clase siguen como estaban decididos. El «arma encantada» del DM era su mecánica: no se hace.

## 73. Habilidades, Duel Master y maldiciones (2026-12-17)

**DECIDIDO por el usuario:** (1) el MG es de energía o de fuerza, no mixto; con arma de fuerza +10 % y con arma de energía +10 %, y cada arma sube sus poderes. (2) Las maldiciones de la Summoner tienen que servir: debe lanzarlas si quiere ganar el duelo. (3) Las habilidades no pegan todas igual, pero todas sirven; separadas por 10 %; el Death Stab pegando fijo no puede ser mejor que el combo. Cómo quedó, con las medidas, en el plan §6.10.

## 74. Pociones en duelo (2026-12-17)

**DECIDIDO por el usuario:** las pociones tienen que servir; contra jugadores, 1 % por segundo (reemplaza el 5 % de §12). Detalle en el plan §6.11.

## 75. Solo dos pociones (2026-12-17)

**DECIDIDO por el usuario:** una sola poción de vida, la Large Complex, y las de maná; nada más (reemplaza «pociones chicas y medianas como hoy» de §64, 7). Entendido como: maná solo la grande. Programado, plan §6.11.

## 76. Balance de duelos por nivel y reset (2026-12-17)

**PEDIDO del usuario:** subir al Dark Lord si es necesario, y calibrar el balance nivel por nivel y por rangos de reset. Programado con la meta de §64 (ninguna clase gana más de 6 de cada 10; duelo de 17-20 s con pociones). Plan §6.12.

## 77. Mascotas todas a la vez (2026-12-17)

**DECIDIDO por el usuario:** se usan todas a la vez (ya en §27), con un tope conjunto de +30 % de daño y −30 % de daño recibido, propuesto y aprobado hoy. Programado, plan §6.13.

**DECIDIDO por el usuario (2026-12-17):** bonos reducidos como en el MOBA (opción A de §27), con el tope de 30 %. Con los bonos completos el Diablillo solo llenaba el tope y las demás no sumaban daño. Números: Ángel −5 % daño recibido y +75 de vida; Diablillo +5 % daño; Dinorant +6 % daño y −5 % recibido; Demon +8 % daño y +5 de velocidad de ataque; Espíritu guardián −8 % y +75 de vida; Panda +8 % EXP y −3 %; Unicornio +8 % zen y −3 %; Skeleton +4 % daño y +5 % EXP; Fenrir negro +10 % daño y azul −10 % (de sus opciones); dorado +5 % de daño (número mío). Juntas llegan a ≈ +30 % de daño, así que cada una cuenta.

**Programado (2026-12-18, a pedido del usuario):** plug-in de datos «MU normal: mascotas» para que la equipada dé lo mismo que la de la mochila. Plan §6.13.

**Sin pasos manuales (2026-12-18, a pedido del usuario):** el servidor del MU normal pone solo esos números en memoria (`MuNormalPets.EnsureConfigured`) cuando arma el inventario de un jugador con las reglas nuevas activas; no toca la base de datos ni hace falta el panel. El plug-in de datos queda solo como opción para guardarlos en la base. El MOBA no se ve afectado (sus clones no usan estas reglas y sigue con su propia reescritura).

## 78. Jefes: calendario de uno por hora (2026-12-19)

Cambia lo dicho antes sobre los jefes: un jefe por hora en este orden, Reina de Hielo, Balrog, Hydra, Zaikan, Hell Maine, Fénix Oscuro, Selupan, Dragón Rojo, Erohim y Kundun. No quedan versiones comunes en los mapas (se quitan al programar cada uno). Selupan sigue como evento en su sala de Raklion. Detalle y lo programado: plan §6.18.

**Recordado por el usuario (2026-12-19):** **a los diez jefes** se entra por el banner (§30), no con comando. El `/jefe` programado para la Reina de Hielo es provisional y se reemplaza. **Balrog aprobado:** en la copia de Lost Tower, cerca de (30,212), donde están hoy los dos comunes (que se quitan).

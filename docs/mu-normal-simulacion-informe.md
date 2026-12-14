# MU normal: informe del simulador (etapa 1)

> 2026-12-13. Especificación: [mu-normal-simulacion-spec.md](mu-normal-simulacion-spec.md). Herramienta: `tools/mu_sim/`. Todas las tablas: [`tools/mu_sim/resultados/tablas.md`](../tools/mu_sim/resultados/tablas.md).
> **El juego no se modificó.** Incluye las decisiones del diseño hasta §64 punto 5 (sin grand reset, reserva de EXP, salas de veteranos, contador de mala suerte, tope de 10 h).

## 0. En corto

1. **Los resets se terminan muy rápido.** El primer jugador llega a 1.000 en ≈23 días y, sin grand reset, a los 6 meses solo sigue jugando ≈4 de cada 10 de los que empezaron.
2. **El set +15 excelente está cerca de lo que querías para el jugador normal** (≈3 meses o más), pero el más dedicado lo tiene en ≈1 mes, y a los 6 meses solo ≈4 de cada 10 jugadores gratis lo completan.
3. **Sobran cosas:** Soul, Chaos, piezas excelentes y ancient caen al precio del NPC entre el primer y el segundo mes. La Bless y la joya de opción sí conservan valor.
4. **Con 100 jugadores las salas quedan vacías:** Illusion Temple devuelve la entrada a 9 de cada 10 inscritos; Chaos Castle queda sin nadie en 2 de cada 3 turnos.
5. **Jefes y eventos rinden mucho más que cazar,** para todos. Los jefes son lo que más.
6. **Las jaulas casi no se usan.**
7. **Lo primero por hacer es medir cuántos monstruos por hora se matan de verdad.** Es el supuesto que más mueve todo (entre 1.000 y 6.000 por hora, los stats llenos pasan de 16 a 6 días).

## 1. Cómo leer estos números

- 100 o 200 jugadores inventados, 180 días, con personalidades, horarios, VIP y clases. Aprenden qué les rinde, comercian en el mercado, suben equipo, se aburren y se van.
- Cada caso se repitió 3 veces, y los principales además 8 veces. **Diferencias de menos de ≈10 puntos en los porcentajes (o ≈10 días) son ruido**, no un efecto.
- El combate no se simula: ganar un evento es una probabilidad.
- «Caso base» = lo decidido hoy: 100 jugadores, calendario A, premio extra medio.

## 2. Respuestas a las preguntas

### 2.1 ¿Cuántos días hasta los stats llenos y hasta el set +15 excelente? (jugadores gratis)

| Cuánto juega | Stats llenos (mediana) | Set +15: lo logra en 6 meses | Set +15: día mediano de quienes lo logran |
|---|---:|---:|---:|
| Menos de 3 h al día | 26 | 23 % | 126 |
| 3 a 6 h | 11 | 53 % | 99 |
| 6 h o más | 5 | 34 % | 53 |

- El más rápido tiene el set cerca del **día 28**, es decir en un mes. El mínimo que habías fijado era 3 meses.
- «6 h o más» lo logra menos que «3 a 6 h» porque ahí están los que dejan el helper solo (AFK): no van a jefes ni a eventos.
- Comparado con lo calculado en el diseño: stats llenos se esperaban en ≈23 días a 8 h (aquí ≈5-11) y 1.000 resets en ≈34 días a 8 h (aquí el primero, ≈23).

### 2.2 ¿Cuántas joyas y zen circulan, y cómo van los precios? (caso base, millones de zen)

| | mes 1 | mes 2 | mes 3 | mes 4 | mes 5 | mes 6 |
|---|---:|---:|---:|---:|---:|---:|
| Zen en total (miles de millones) | 38 | 62 | 61 | 63 | 56 | 62 |
| Bless | 7,8 | 7,2 | 5,9 | 5,5 | 4,2 | 4,0 |
| Soul | 1,8 | 0,2 | 0,2 | 0,2 | 0,2 | 0,2 |
| Chaos | 0,05 | 0,03 | 0,03 | 0,03 | 0,03 | 0,03 |
| Joya de opción | 149 | 35 | 15 | 9 | 6 | 4 |
| Pieza excelente | 3,0 | 0,1 | 0,1 | 0,1 | 0,1 | 0,1 |
| Pieza ancient | 5,3 | 0,2 | 0,2 | 0,2 | 0,2 | 0,2 |

- **No hay inflación de zen:** se estabiliza cerca de 60 mil millones (los resets se llevan 2 de cada 3 zen que salen). Lo que pasa es lo contrario: los objetos pierden valor porque sobran.
- Soul 0,2 y Chaos 0,03 es el precio del NPC: nadie paga más.

### 2.3 ¿Cuánta gente va a cada evento? ¿Salas llenas o vacías?

Asistentes por turno y porcentaje de turnos sin nadie:

| Evento | 100 jugadores | 200 jugadores |
|---|---:|---:|
| Jefes | 8,2 · 3 % | 13,9 · 0 % |
| Doppelganger | 6,8 · 0 % | 12,2 · 0 % |
| Crywolf | 18 · 0 % | 35 · 0 % |
| White Wizard | 2,5 · 9 % | 3,9 · 2 % |
| Invasión dorada | 3,3 · 19 % | 5,4 · 8 % |
| Kanturu | 1,0 · 42 % | 3,1 · 11 % |
| Devil Square | 1,8 · 42 % | 4,5 · 15 % |
| Blood Castle | 1,5 · 50 % | 5,2 · 17 % |
| Illusion Temple | 0,8 · 61 % | 1,8 · 36 % |
| Chaos Castle | 0,6 · 67 % | 1,7 · 37 % |

- **Por rango:** pasadas las primeras semanas, ≈9 de cada 10 asistencias son de la sala 91+ resets. Las salas bajas casi no tienen gente.
- **Por hora:** el máximo es de 16 a 24 h; de 4 a 8 h casi no hay nadie.

### 2.4 ¿Los eventos rinden más que cazar?

Sí, para todos los tipos de jugador. Valor por minuto (EXP, zen y objetos, expresado en millones de zen):

| Actividad | Nuevo (0-5 resets) | Medio (6-129) | Veterano (130+) |
|---|---:|---:|---:|
| Cazar en mapa | 0,3 | 0,6 | 0,25 |
| Cazar en jaula | 0,3 | 0,3 | 0,1 |
| Jefe | 2,4 | 2,5 | 0,9 |
| Blood Castle / Devil Square | 0,7-1,0 | 1,3-1,6 | 0,5-0,7 |
| Doppelganger | 1,0 | 1,9 | 0,9 |

Cazar no compite: queda como lo que se hace entre un turno y otro. Aun así ocupa ≈3/4 del tiempo, porque los turnos son limitados.

### 2.5 ¿Cuánto se distancian nuevos y veteranos? ¿Cuánta gente abandona?

- Quien entra tarde termina con ≈210 resets y los del primer día con ≈520, pero **en equipo quedan parejos**: el mercado barato los empareja.
- De los que empezaron siguen ≈94 % a los 30 días, ≈71 % a los 90 y **≈39 % a los 180**. Se van sobre todo cuando ya no tienen qué avanzar.
- **Se van sobre todo los que más juegan:** quienes se fueron jugaban ≈8 h al día y quienes siguen ≈3 h; 57 % de los que se fueron ya tenían 1.000 resets.
- El abandono es lo menos confiable del simulador: cuándo se aburre alguien es un supuesto mío. Sirve para comparar casos, no como pronóstico.

### 2.6 Comparaciones pedidas

**Premio extra al ganar eventos** (promedio de 100 y 200 jugadores y los tres calendarios):

| | poco | medio (decidido) | mucho |
|---|---:|---:|---:|
| Gratis con set +15 a los 6 meses | 31 % | 37 % | 45 % |
| Gratis con set +15 a los 3 meses | 12 % | 14 % | 19 % |
| Set +15 más rápido (día; casi igual) | 29 | 28 | 25 |
| Precio final de la joya de opción (M) | 6,4 | 4,2 | 1,7 |
| Gente que sigue a los 6 meses | 39 % | 39 % | 38 % |

**Medio está bien:** «mucho» ayuda al set pero hunde el precio de la joya de opción.

**Calendario:** A, B y C dan casi lo mismo en set (38, 39 y 36 %), zen, precios y abandono. La diferencia está en las salas (100 jugadores):

| | A (decidido) | B | C |
|---|---:|---:|---:|
| Blood Castle sin nadie | 50 % | 51 % | 32 % |
| Chaos Castle sin nadie | 67 % | 75 % | 58 % |
| Illusion Temple: entradas devueltas | 90 % | 96 % | 89 % |

B es el peor; C llena un poco más que A.

**100 contra 200 jugadores** (promedio de todos los premios y calendarios):

| | 100 | 200 |
|---|---:|---:|
| Gratis con set +15 a los 6 meses | 39 % | 37 % |
| Set +15 más rápido (día) | 30 | 25 |
| Precio final de la joya de opción (M) | 3,2 | 4,9 |
| Gente que sigue a los 6 meses | 37 % | 41 % |
| Zen total al final, premio medio y calendario A (miles de millones) | 62 | 115 |
| Blood Castle sin nadie | 50 % | 17 % |

Por persona casi nada cambia; lo que cambia es que las salas se llenan bastante más.

## 3. Problemas encontrados y 3 recomendaciones para cada uno

«Probado» = corrido en el simulador. ★ = la que yo elegiría.

### P1. Los resets se terminan en ≈3 semanas y después falta meta

Primer 1.000 el día 23; 23 % de los jugadores está en 1.000 al final; quedan 38 % a los 6 meses. Con grand reset quedan **70 %** y además más jugadores completan el set (46 % contra 36 %).

- **A ★.** Mantener «sin grand reset al abrir», pero dejarlo **programado y listo para encender** antes de la semana 3, cuando los primeros lleguen a 1.000, y con los hitos una sola vez (probado: 66 % quedan y la Bless sigue valiendo algo).
- **B.** Abrir con grand reset como decía §42 (probado: 70 % quedan, pero los hitos repetidos hunden la Bless de 4 a 0,3 millones).
- **C.** Frenar los resets: EXP ×300 (probado: primer 1.000 el día 35) o jefes con 10 min de caza (día 30). Atrasa 1 a 2 semanas, pero **no mejora cuánta gente se queda**.

### P2. El set +15 no respeta los 3 meses para todos

El jugador de 3 a 6 h tarda ≈99 días (bien), el más dedicado ≈29 días.

- **A ★.** Dejarlo así: quien juega normal cumple los 3 meses y solo los muy dedicados se adelantan.
- **B.** Cuatro veces menos excelentes (probado: el más rápido pasa a 52 días, pero solo 14 % lo completa en 6 meses).
- **C.** Frenar todo a la vez (probado, «paquete lento»: el más rápido 133 días, **solo 1 %** lo completa en 6 meses). No encontré forma de atrasar al primero sin dejar fuera a casi todos.

Dato: poder vender las piezas excelentes es indispensable. Sin venta, solo 5 % completa el set.

### P3. Soul y Chaos sobran desde el segundo mes

- **A ★.** Darles un gasto nuevo: como Harmony, sockets y refinado están abiertos desde el primer día, poner Soul y Chaos en sus costos (**sin probar**; hay que definir esos sistemas igual).
- **B.** La mitad de caída de Soul y Chaos (probado: la Soul sube de 0,2 a 0,6 millones; la Chaos sigue en el piso).
- **C.** Dejarlo así: joyas baratas ayudan a los nuevos.

### P4. Las piezas excelentes y ancient no valen nada

Caen muchas más piezas de las que se necesitan y el excelente nunca se destruye. El ancient lo completa 84 %.

- **A ★.** Un reciclaje: entregar varias piezas excelentes a cambio de una joya (**sin probar**).
- **B.** Ancient no comerciable y 1 premio de ancient por semana en Chaos Castle (probado: lo completa 71-82 % en vez de 84 %).
- **C.** Dejarlo así: es lo que permite armar el set. Bajar la caída de excelentes no sirve (probado: el precio sigue en el piso).

### P5. Salas vacías con 100 jugadores

- **A ★.** Illusion Temple desde 2 contra 2 y en una sola sala para todos los rangos (probado: devueltas de 95 % a 75 %). Y menos turnos al día de Illusion Temple y Chaos Castle para juntar gente (**sin probar**).
- **B.** Calendario C: eventos solo de 10:00 a 02:00 (probado: Blood Castle vacío 32 % en vez de 50 %). Cambia lo que ya decidiste.
- **C.** Dejarlo así y esperar más gente (probado: con 200 jugadores, Blood Castle vacío 17 % e Illusion Temple devuelve 74 %).

### P6. Las salas bajas de rango quedan solas

≈9 de cada 10 asistencias son de 91+.

- **A ★.** Pasado el primer mes, juntar en una sala los rangos bajos de cada evento (**sin probar**).
- **B.** Mantener los 8 rangos: sirven al abrir y a cada temporada.
- **C.** Partir 91+ también en los eventos (91-299, 300-599, 600+). Llena peor las salas con poca gente (**sin probar**).

### P7. Los jefes rinden mucho más que todo lo demás

- **A ★.** EXP y zen de jefe = 10 minutos de caza en vez de 30 (probado: stats llenos en 14 días en vez de 11, primer 1.000 el día 30; aun así siguen siendo lo que más rinde).
- **B.** 20 minutos (**sin probar**).
- **C.** Dejarlo así: los jefes son la actividad que más gente junta.

### P8. Las jaulas casi no se usan (1-3 % de la caza)

- **A ★.** EXP ×2,5 y monstruos con la mitad de fuerza (probado: 23 % de la caza de quienes tienen 6 a 129 resets).
- **B.** EXP ×2,5 con objetos normales, sin tocar la fuerza (probado: 17 %).
- **C.** Solo la mitad de fuerza (probado: 4 %, casi nada).

Los veteranos no las usan en ningún caso: la EXP no les importa.

### P9. La mitad de la EXP de premios sigue perdiéndose

La reserva de 3 resets sirve (sin ella se perdía 68 %; con ella 50 %). Acelera poco los resets: el primer 1.000 pasa del día 28 al 23-24 y los stats llenos del 14 al 11. No hace falta achicar los premios solo por esto. Lo que aún se pierde es de quienes ya están en 1.000 resets o sin zen para resetear: quitar el límite no lo mejora (probado: 54 %).

- **A ★.** Dejar la reserva de 3 como está.
- **B.** Con los stats llenos, pagar zen en vez de EXP (probado: se pierde solo 6 % y quedan 52 %, pero casi el doble de zen y los eventos de sala se vacían).
- **C.** Pagar zen solo a quien está en 1.000 resets (**sin probar**).

### P10. El tope de 10 h casi no cambia nada

Con y sin tope el resultado es igual dentro del ruido: pocos pasan de 10 h y la mayoría de las joyas viene de eventos, jefes e hitos.

- **A ★.** Dejarlo: es barato y protege contra quien use varias cuentas, que el simulador no mide.
- **B.** Bajarlo a 6-8 h (**sin probar**).
- **C.** Quitarlo y simplificar.

### P11. La caza en grupo puede acelerar mucho todo

No está medido cuánto rinde. Si la mitad caza en grupo y sube 4 veces más rápido, el primer 1.000 llega el día **14** y los stats llenos el día 8 (con 2 veces, días 16 y 9). El zen no sube igual, así que el costo del reset pasa a ser el freno.

- **A ★.** Medir en el juego, con bots, cuánta EXP por hora da un grupo de 5 antes de decidir nada.
- **B.** Si da mucho más que cazar solo, repartir la EXP del grupo (hoy cada uno recibe lo de cada monstruo del grupo, más un bono).
- **C.** Dejarlo como está y aceptar resets más rápidos.

## 4. Paquete probado junto

Jefes con 10 min, jaulas ×2,5 y a media fuerza, ancient no comerciable (1 por semana) e Illusion Temple en 1 sala desde 2 contra 2, sin tocar la EXP ×500 ni el calendario A:

| (promedio de 8 repeticiones) | hoy | con el paquete |
|---|---:|---:|
| Stats llenos (día) | 12 | 14 |
| Primer 1.000 resets (día) | 24 | 29 |
| Set +15 a los 6 meses | 37 % | 37 % |
| Caza en jaulas (6 a 129 resets) | 2 % | 27 % |
| Illusion Temple: devueltas | 95 % | 54 % |
| Ancient completo | 84 % | 72 % |
| Quedan a los 6 meses | 38 % | 43 % |

Arregla jaulas, salas y ancient sin perjudicar el set. No arregla el abandono (eso es P1).

## 5. Cosas del diseño que hay que definir

- **La Chaos Machine del servidor resta 10 puntos** a excelentes y ancient (`ChaosMixes.cs`); la tabla de §46 no lo dice. Su efecto quedó dentro del ruido.
- Devil Square: qué es «ganar» para el premio grande (supuse los 3 primeros).
- Jefes: el zen ¿es un bote por sala o a cada uno? (supuse bote).
- Si las piezas excelentes y ancient se pueden vender (supuse que sí).
- Harmony, sockets y refinado: faltan caídas y costos; no están simulados.

## 6. Supuestos sin medir

- **Ritmo de caza:** ≈2.000 monstruos por hora para un veterano (tope 6.000). El más importante.
- Nivel y vida de algunas zonas; cuántos monstruos dorados hay.
- Probabilidad de ganar cada evento.
- Proporción de personalidades, horas por día y VIP (75 % gratis, 18 % VIP, 7 % Premium).
- Cuándo se aburre y se va alguien, y cuántos entran por semana (3 % de la población inicial).
- Cuánto paga la gente en el mercado y cómo decide qué subir.
- Gasto en pociones (400.000 de zen por hora) y muertes en PK.
- Grupo: ni su proporción ni cuánto acelera.

No se simula: el combate, el PvP (salvo la pérdida de zen), el árbol master, las cuentas múltiples (tampoco las 10 h compartidas ni el límite de premios por IP), el ranking mensual, la carrera al reset 200, los gremios más allá del castillo ni las temporadas.

## 7. Cómo repetirlo

Desde la carpeta `openmu-aram`:

```powershell
python tools/mu_sim/run.py
```

Tarda ≈30 minutos. Para probar un cambio sin tocar la configuración:

```powershell
python tools/mu_sim/run.py --solo base --set eventos.jefe.minutos_de_caza=20 --salida tools/mu_sim/resultados/prueba
```

Todos los números están en `tools/mu_sim/config.toml`, marcados como decidido, leído del código o supuesto.

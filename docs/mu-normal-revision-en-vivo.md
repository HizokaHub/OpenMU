# MU normal: revisión con jugadores reales

> **Pedido del usuario (2026-12-12):** cuando todo esté definido, hecho y público, revisar en detalle cómo se comporta cada cosa mientras juegan: qué eventos usan o no, quejas repetidas (zen u otras), opiniones del chat. Claude arma la estructura. Sin gastar datos de Claude mientras se recoge.
> **Estado: método A aprobado (2026-12-12), nada programado.**

## Método (aprobado: A)

1. **El servidor anota solo** los datos en una base local (sin IA, sin costo).
2. **Un programa local arma el reporte** (diario y semanal): números, alertas y quejas del chat agrupadas por tema y repetición.
3. **Alertas inmediatas locales** (sin IA) para lo urgente: posible duplicación de ítems, zen disparado, caídas, errores.
4. **Claude lee el reporte semanal** cuando el usuario lo pide, investiga la causa en el código y los datos, y da 3 recomendaciones. Antes de la apertura y la primera semana, revisión diaria.

Condición: el registro debe estar listo y probado **antes de abrir**; lo que no se anota desde el primer día no se puede recuperar.

Chat: no leer susurros (chat privado), reemplazar nombres en los reportes, avisar en los términos que el chat público puede revisarse para mejorar el juego. Revisar la ley chilena de datos personales antes de abrir. Sumar un comando `/sugerencia` para que las opiniones no se pierdan en el chat.

Hoy el servidor solo cuenta datos técnicos (jugadores, mapas, eventos creados, grupos, intercambios, conexiones); no guarda zen, jefes ni chat.

## Qué medir y cuándo preocuparse

Cada tema nuevo que se cierre agrega sus filas aquí. Los límites son de partida.

| Tema | Qué se anota | Alerta si |
|---|---|---|
| Progresión (§23, §41) | Tiempo por nivel y por reset; dónde se quedan; en qué nivel o reset dejan de jugar | Un tramo tarda el doble de lo previsto o muchos se van ahí |
| Monstruos (§39) | Segundos por muerte, muertes del jugador y pociones usadas por zona | Fuera de ±30 % de la tabla; una zona que nadie usa |
| Zonas élite (§40) | Cuántos cazan en cada una, PK, premio real | Vacías, o siempre los mismos |
| Clases y stats (§7-§22) | Reparto de clases y builds, daño real | Una clase bajo 5 % o sobre 30 %; un stat que nadie sube |
| Jefes (§26-§38) | Inscritos, salas, victorias y derrotas, duración, quién gana, premios usados | Pocos inscritos; duración fuera de 2-5 min (Kundun 5); siempre fracasan o ganan los mismos |
| Eventos (BC, DS, CC) | Entradas, participantes, completados | Uso menor a la mitad del mes anterior |
| PvP y PK (§27-§28) | Muertes, zen quitado, víctimas repetidas | Un jugador persigue siempre al mismo |
| Zen y economía | Zen creado y gastado por día, precios, joyas e ítems creados | El zen total sube sin parar; quejas de falta de zen; ítems repetidos |
| Ítems, mejoras y drops | Intentos y éxitos en la Chaos Machine, caídas de plumas y joyas | Se aleja de las probabilidades definidas |
| Comunidad | Quejas y pedidos repetidos, `/sugerencia` | El mismo tema de 5 jugadores distintos en una semana |
| Permanencia | Jugadores por día, duración de sesión, quiénes no vuelven | Caída de más de 20 % en una semana |
| Fallos | Errores, desconexiones, retrasos | Cualquier repetición |
| Grand reset (§63; aplazado) | Cuántos llegan cerca de 1.000 resets y en cuántos días | El primero pasa de 800: encender el grand reset (programado y apagado, §69 P1) |
| Harmony, sockets y Guardian (§63) | Cuántos los usan, materiales creados y gastados, poder que agregan | Casi nadie los usa, o son obligatorios para competir |
| Cajas de la invasión dorada (§64, 19) | Cajas abiertas por cuenta al día; excelentes, Bless y Soul que salen de ellas; quién las gana; precio en el mercado | Más de 1,2 Bless o Soul al día sumando eventos; las ganan siempre los mismos; un rango sin participantes |
| Viajes (§64, 20) | Zen gastado en viajes por día; destinos que se usan; quejas por el nivel de Vulcanus | Un destino que nadie usa; los viajes pasan de 5 % del zen que entra |
| Logros y títulos, tienda de apariencia (§68, 4 y 5; aplazados) | Si los jugadores piden reconocimiento o apariencias | Pedido repetido: volver a presentar las opciones |
| Límites por IP y familias (§63) | Excepciones pedidas, aprobadas y quitadas; acciones a la vez entre cuentas de la misma IP | Excepciones que dejan de parecer de dos personas; quejas de familias |
| Velocidad de caza (plan §6.1) | Monstruos por hora por zona, separando sin reset y con 10 o más resets | Sin reset fuera de 1.500-3.000; veteranos sobre 6.000 |
| Zen por reset (plan §6.3) | Zen recogido entre un reset y el siguiente | Fuera de 4 a 7 millones |
| Grupo (plan §6.2) | EXP por hora en grupo contra solo, del mismo rango | Más del doble, o nadie usa grupo |
| Pociones (plan §6.11) | Cuántas se beben y cuántas caen por hora | El drop cubre mucho menos o mucho más de 2/3 del gasto |
| Balance de duelos (plan §6.12) | Ganador por cruce y tramo de reset, con duelos reales | Una clase gana más de 6 de cada 10 en un tramo |
| Duelos (plan §6.5 y §6.11) | Duración y ganador por cruce de clases, con pociones | Nadie muere en 4 minutos; una clase gana más de 6 de 10 |
| Aguante con las fórmulas nuevas (plan §6.7) | Muertes por hora de caza y gasto de pociones por mapa, con el equipo que de verdad lleva la gente | Nadie muere nunca (subir daño de monstruos) o mueren más de 3 veces por hora (bajarlo) |
| Combo del BM (plan §6.9) | Daño por segundo del BM con y sin combo, y las otras clases | El combo da menos de +15 % o más de +35 %, o casi nadie lo usa |
| Mascotas (plan §6.13) | Cuántas lleva cada jugador y cuánto pesan en duelos | Sin Diablillo se pierde casi siempre, o las mascotas de premio no le importan a nadie |

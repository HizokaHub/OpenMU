# F10: todo lo que se puede mover antes de la calibracion final (2026-11-29)

Generado desde el informe de 4 agentes (3 investigadores y 1 juez). Es lectura de codigo y de datos guardados; **nada de esto se probo cambiando el juego**.
Claude comprobo por su cuenta: capas T2 de DL y RF contadas como T1; Cuervo sin su factor 0,37; Dinorant x1,3 en golpes basicos; cruces ocultos grandes en f10_calibracion.json; tabla corregida (tools/f10_todo_sirve_corregida.txt).
El resto lleva solo la revision del juez. **Donde un investigador y el juez se contradigan, vale el juez** (los investigadores tuvieron errores, listados abajo).

## Mejor idea del juez (TEORIA, sin probar)

Tratar cada cruce como una balanza que mide en % de fuerza, no en victorias: «a la raza A le falta h % contra B». Cómo: usar /mobaf10 pair solo como pesa temporal, sin compilar. Se corren rondas de 21 cruces x 20 duelos (420, unos 2,4 min). Tras cada ronda, cada pesa se mueve en contra del margen corregido por dados, con pasos cada vez menores, hasta que el cruce queda parejo; luego se confirma el 50 % por victorias. La pesa que se necesitó es la medida. Se resuelve h(A,B) = psi(A) - psi(B) + sobrante, por mínimos cuadrados. psi absorbe la fuerza de cada raza y el sobrante es el counter, en una unidad que puedes leer y comparar. Al final se borran las pesas. Para ti, el control queda así: psi (cuánto pega y aguanta una raza), ritmo (reparto y duración), hpk (duración del nivel) y, solo al final, el cruce. Ventajas: sigue informando en cruces 95/5 y deja de importar si 1 % son 4 o 7 puntos para saber cuánto falta. Las victorias siguen siendo el juez, y la curva del juego no se vuelve más plana. Es TEORÍA no probada. Límites: pair no mueve % vida, combustión ni reflejo, así que en BK, RF y GM la unidad no equivale exactamente a psi y hay que medir su pendiente (o programar una sonda de daño por cruce, que pide compilar); pair entra después del tope; y la pendiente de margen conocida (cerca de 0,012 por 1 %) es de espejos, no de cruces. Respuesta corta a tu pregunta: ni más vida ni daño x2. El mando fino ya existe; falta quitar los canales que se le escapan y medir mejor.

## Plan ordenado del juez

### 1. Cambiar la regla de medición antes de tocar el juego: margen contra 50 % justo, conversión propia, corrección por suerte de dados y, como control, 39,9 x margen por 1 % / desviación del margen.
- Por que: Es lo más barato. COMPROBADO: quita gran parte de la falsa variación por raza (desv. 2,73 a 1,25). La corrección por dados reduce la varianza unas 1,7 veces según SENSIBILIDAD (no replicado por mí). Las victorias quedan para confirmar. En cruces, margen 0 puede no ser 50 %: ajustar el desfase de cada uno.
- Costo: 0 duelos. Cambio en las herramientas Python, hecho por quien tenga permiso. Sin dinero.
- Decide el usuario: Si acepta el margen como señal para ajustar y las victorias solo para el veredicto.

### 2. Cerrar los canales que F10 no controla: Cuervo, Dinorant x1,3, excellent (incluido su plano), factor de invocaciones, y qué canales debe seguir un ajuste total (% vida, combustión, reflejo). Revisar de paso que los nodos Strengthener no dan daño con F10 (MobaSkillDamage.cs:166-173).
- Por que: Son diferencias por raza y por nivel que la fuerza psi taparía a ciegas. Si se corrigen después, hay que recalibrar. Igualar el excellent como al crítico (valor esperado en el factor y probabilidad fija) quita la ventaja por raza sin quitar el azar. Eliminarlo quita azar y, en TEORÍA, vuelve las peleas algo más sensibles.
- Costo: La lectura ya está hecha. Cambios pequeños, compilar, pruebas y una tanda espejo de 700 duelos (unos 4 min a 175 por minuto), cuando nadie use el servidor. Antes, un duelo con registro para confirmar Dinorant.
- Decide el usuario: Cuervo a 37 % o 100 %; Dinorant con o sin x1,3; excellent igual que hoy, igualado o eliminado.

### 3. Fijar el criterio y congelar reglas. La calibración parte con la tabla de cruces vacía (/mobaf10 pair clear).
- Por que: CÁLCULO (modelo normal con 4,1 puntos por 1 %): 45-55 pide fuerzas a ±1,2 % y 30-70 a ±5,1 %. Con la pendiente de RF (cerca de 6,7), ±0,75 % y ±3,1 %. Según las tablas viejas es probable que no todos los cruces entren en 45-55.
- Costo: 0 duelos.
- Decide el usuario: 45-55 en cada cruce, o 45-55 en el promedio de cada raza y 30-70 en cada cruce (pendiente en GAMEDESIGN:3794).

### 4. Fijar la duración en las 7 anclas con ritmo y hpk, y comprobar también los 21 cruces, no solo los espejos.
- Por que: La vida sirve para la duración, no para equilibrar ni para suavizar. hpk cambia el peso del daño especial y el ritmo cambia ganadores, así que va ANTES de las fuerzas. No subir vida más de lo necesario para cumplir 13-17 s y las 4 skills más una repetición.
- Costo: Medido: 31 min para 3 niveles; extrapolando, algo más de 70 min para 7. Más 2.100 duelos por ancla a 100 por cruce para revisar cruces (unos 12 min cada una).
- Decide el usuario: Si 13 s es mínimo de cada cruce o del promedio.

### 5. Repetir la prueba de repetibilidad con las reglas finales, aplicando la vida y el reparto, siempre 60 duelos a la vez.
- Por que: La última prueba aprobada es anterior al cambio de rotación. Sin ella no se distingue un ajuste de una variación entre reinicios.
- Costo: Duración no estimada. La herramienta aún no aplica vida ni reparto (GAMEDESIGN:3981).
- Decide el usuario: Nada, salvo cuándo se apaga el servidor.

### 6. Medir cada cruce como balanza en % de fuerza (ver mejor idea) y resolver juntos 7 psi por ancla (49 números).
- Por que: Hoy el punto de partida tiene 0, 1 y 0 de 21 cruces en 45-55; con cruces saturados las victorias casi no informan. psi pasa por DamageFactor, así que también mueve el daño especial (no la quemadura ni el plano del excellent). Pasos amortiguados.
- Costo: Por pasada, a 100 duelos por cruce: 2.100 por ancla (unos 12 min), 14.700 en 7 anclas (unos 84 min). El número de pasadas no se conoce. Requiere crear la herramienta.
- Decide el usuario: Nada técnico; ver el avance antes de seguir.

### 7. Mostrar la matriz de counters: lo que le falta a cada raza contra cada rival después de psi, en % de fuerza y victorias, repetida en dos tandas y con anclas vecinas.
- Por que: Solo se trata como counter lo que repite signo y supera 2 errores. Cumple tu regla de no forzar counters sin mostrarlos. Rehace los candidatos de hoy sin pares viejos ni canales sin resolver.
- Costo: Una pasada más: unos 84 min en 7 anclas.
- Decide el usuario: Por cada cruce: respetar, corregir en el kit, rasgo visible, ajuste limitado o pasivo con nombre.

### 8. Tratar solo los cruces que queden fuera: primero la causa en el kit o una skill; luego pocos rasgos visibles según una propiedad del rival; al final pair con |x| <= 0,048 impuesto por la herramienta.
- Por que: Mi juicio: que el mismo equipo rinda distinto contra RF que contra DL ES legítimo si se declara, vale igual para bot y jugador, tiene tope y dice qué canales cubre. No es una forma de depender menos del 1 %: sirve para apuntar a un cruce sin mover los otros. Los números ocultos de hasta 2,3 veces no cumplen eso.
- Costo: pair no pide compilar para probar; guardarlo, un rasgo o cubrir más canales sí. Medir al menos los 6 cruces de la raza tocada; un rasgo nuevo, los 21.
- Decide el usuario: Si habrá ajuste escondido, si se publica la tabla y qué cruces merecen un rasgo con nombre.

### 9. Confirmar con semillas de azar nuevas: 400 duelos, en tanda y reinicio distintos de los usados para elegir.
- Por que: Separa el acierto real del ajuste al ruido.
- Costo: 7 anclas: 58.800 duelos, unas 5,6 h. Los otros 23 niveles a 100: unas 4,5 h (estimación de GAMEDESIGN:3985).
- Decide el usuario: 400 solo en las anclas o en los 30 niveles (esto último, unas 24 h).

### 10. Opcional: si aún quieres usar la vida o más azar para aplanar la curva, hacer una prueba controlada de vida en FE, MG, DL y SUM, cuyos kits de duelo no tienen skills de % vida, con el Cuervo ya decidido.
- Por que: Convertiría mi evidencia observacional en causal. No hace falta para calibrar.
- Costo: 3 vidas x 2 sondas x 4 razas x 200 = 4.800 duelos, unos 28 min más el ajuste.
- Decide el usuario: Si vale la pena. Mi recomendación es no añadir suerte.

### 11. Después: medir variación humana y especificar y medir peleas de grupo y duelos con movimiento y control.
- Por que: Hasta entonces el balance debe presentarse como válido para 1v1 quieto entre bots, no para una partida.
- Costo: Lo más caro. Humano: 20-30 duelos iguales (usa mouse y teclado, avisar antes) y registrar al jugador, que pide compilar. Grupo y movimiento: especificación y herramienta nuevas, sin estimación.
- Decide el usuario: Si lo hace antes o después de publicar la calibración y quién juega la prueba.

## Afirmaciones revisadas por el juez

- **refutada**: 1 % de fuerza vale unos 5 puntos y varía por raza de -0,2 a 10,7. — COMPROBADO (recalculé f10_todo_sirve.json): ese rango sale de restar una sola tanda de control de 100 duelos. Contra esa tanda: -0,2 a 10,7 (desv. 2,73). Contra 50 % fijo: 2,7 a 10,1 (1,68). Con margen y conversión propia: 3,3 a 7,4, mediana 4,1, media 4,5 (desv. 1,25; error típico por celda ±0,9). Coincide con tools/f10_todo_sirve_corregida.txt, que ningún informe usó. Quedan diferencias reales (chi2 37,9 con 20 gl), sobre todo RF: 7,4, 6,1 y 6,6. Aparte, 39,9 x (margen por 1 %) / (desv. del margen) da de media 4,86, frente a 4,51 corregido.
- **refutada**: Alargar las peleas (más vida) no cambió la sensibilidad: 4,2 en cortas y 4,7 en largas no se distinguen. Más vida serviría para depender menos del 1 %. — COMPROBADO, mismo estimador corregido en ambos juegos de datos: cortas (9,3 s) 3,26 de media; largas (15,3 s) 4,51. Cambio = -0,02 + 1,94 (error 0,51) x ln(razón de duración); sin RF la pendiente es 2,52 (0,82). Las 14 celdas que se alargaron 1,4 veces o más subieron 1,87; las otras 7, 0,02. Entre celdas, más golpes va con más sensibilidad (r 0,63; pendiente log-log 0,36 ± 0,10; sin RF r 0,29). Reserva: es observacional, también cambiaron rotación, oro y reparto. La evidencia va hacia MÁS sensible; la magnitud causal no está probada.
- **refutada**: Daño x2 con vida x2 es neutro (también como experimento con dmgk y hpk al doble). — COMPROBADO en MobaVampAndSpecial.cs:67-69: daño especial = % x vida de referencia (incluye hpk) x DamageFactor (incluye dmgk) / escala global. Con dmgk x2 y hpk x2 el especial sube x4 y la vida x2 (BK, RF, GM). Con dmg y hp GLOBALES es casi neutro; no escalan la quemadura (12 fijo, MobaCombustionPassive.cs:24), la parte plana de la poción ni la del golpe excellent físico. Tampoco da ajuste más fino: psi ya es continuo. Subir solo hpk también cambia el peso del especial frente al golpe normal.
- **confirmada**: En espejos deciden los dados: gana quien tuvo mejores dados en 80,9 % (R2 0,52). — COMPROBADO, 6.720 duelos de 14 tandas espejo sin sonda. Solo contando críticos, gana quien tuvo más proporción en 73,1 % (n 6.125), 84 % si la diferencia pasa 5 puntos y 90 % si pasa 10; R2 medio 0,37. Rehecha su fórmula completa: 80,9 % y R2 0,51. Es válido para dos bots iguales y quietos, no para cruces ni personas.
- **refutada**: El golpe excellent es x1,2 y ronda el 10 %; el crítico es casi todo el azar. — COMPROBADO en código (AttackableExtensions.cs:100-103 y 153-157, 207-211) y en básicos de nivel 18 y 28 de logs/servidor_prev.log (excellent identificado por tamaño, más de 1,2 veces la mediana). GM, MG, SUM y DL: 20-25 %; casters x1,28-1,32; DL x1,62-1,65; FE x1,35-1,37 (23 %); RF x1,35-1,37 (11-16 %); BK 30 % a x1,56, que puede mezclar otra cosa. F10 no lo apaga ni lo iguala como al crítico, así que su valor esperado difiere por raza. En el físico suma además un plano que psi no escala: en un DL nv28, unos 1.260 de 6.680.
- **confirmada**: El Cuervo del DL parece ignorar su factor 0,37. — COMPROBADO: RavenCommandManager.cs:52-54 y 133 manda skill=null; AttackableExtensions.cs:283-305 solo usa damageFactor si hay skill. Datos nv28: 37,5 básicos por DL contra 27,7 del reloj (en nv 8 y 18 la razón es 1,00). En 64.812 básicos de DL nv28 del registro, 0,0 % bajo 0,6 de la mediana: no existe el golpe al 37 %. Cálculo mío: sobran cerca de 8,4 % del daño por golpes del DL frente a lo previsto. El factor de las invocaciones también se pierde (MobaSummonSkills.cs:347 y 378; solo código).
- **confirmada**: El ajuste por cruce (pair) actúa golpe a golpe por pareja, también en equipos, y no cubre todos los canales. — COMPROBADO: MobaDefense.cs:279-282, después del tope y del freno, con el nivel del atacante; la ventana del freno guarda el daño sin pair (línea 189). No pasa por PenetratingShare (Player.cs:912-933): quedan fuera daño especial % vida, combustión y reflejo; las invocaciones atacan como monstruo. Que un x medido en 1v1 sirva en 3v3 o 5v5 es TEORÍA sin medir.
- **refutada**: Un efecto solo contra la raza rival es una idea nueva. — COMPROBADO: ya existe y está en las tablas compiladas, grande y sin aviso encontrado en servidor. MobaF10Calibration.g.cs: nv8, 18 de 21 parejas con |x| > 0,048 (máx. 0,415, razón 2,30); nv18, 16 de 21 (1,90); nv28, 19 de 21 (2,33). El plan permite 1,10. Solo actúa con F10 encendido; según GAMEDESIGN:3987 el servidor normal arranca sin MOBA_F10 (no lo comprobé en el servidor). No revisé el cliente. En espejos no influye.
- **confirmada**: Las palancas citadas existen. — COMPROBADO en MobaF10ChatCommandPlugIn.cs:56-197: psi, ritmo, pair, dmg, hp, dmgk, hpk, psit, doblebono, pocion, caps, freno, exceso, horizonte, canales, rush y las de medición. No hay comando para daño o enfriamiento por skill (salvo Rush), dados ni pasivas. generar_tablas_f10.py escribe psi, pares, ritmo, daño y vida, no psit, doblebono ni poción. La tabla compilada de hoy aún no trae ritmo.
- **refutada**: Las alas Sustain y Bulwark prefieren recuperar toda la vida. — COMPROBADO MobaShop.cs:820-826: prefieren MaximumHealth primero; recuperar toda la vida es la segunda opción. No comprobé qué ala lleva cada bot.
- **dudosa**: La sensibilidad medida con bots representa (o no) a una persona. — Sin ninguna medida humana, no se puede afirmar ni negar. COMPROBADO que las condiciones difieren: en duelo se bebe bajo 95 % y en partida el bot bebe bajo 40 % (MobaBotEconomy.cs:41-44); van quietos a 2 casillas y sin skills de control (MobaDuel.cs:85, 163, 169). Que una persona aplane la curva es TEORÍA; los valores 'humanos' del juguete son inventados.
- **dudosa**: El juguete cuantifica cuánto aplanan los cambios de azar (±30 %, críticos raros, 'forma' sorteada, bots humanos). — TEORÍA: sirve a lo sumo para la dirección. Usó excellent 10 % x1,32, distinto de lo medido, no tiene SD ni reflejo, y se ajustó solo para durar 15 s. Más suerte además va contra 'que gane quien juegue mejor'.
- **refutada**: SUM nivel 28 es casi insensible (0,3 puntos por 1 %). — COMPROBADO: su control salió 64 % (margen +0,085). Corregido da 6,0 y la fórmula por desviación 4,6. Sigue siendo una celda rara: desviación de margen 0,28, la mayor.
- **confirmada**: El reparto daño/vida cambia ganadores: 8,5, 5,6 y 4,2 puntos de media; MG-RF nv8 pasa de 71 % a 4 %. — COMPROBADO en logs/f10_invarianza.log. Con 24 duelos por cruce solo los cambios grandes son fiables, y se midió con los cruces ocultos viejos puestos.
- **dudosa**: GM-DL, DL-SUM, DL-RF, FE-RF, GM-BK y SUM-RF son candidatos a counter de kit. — TEORÍA: salen de reglas mezcladas, 24 duelos y cruces viejos puestos. Los del DL además llevan el Cuervo entero en nivel alto, y en nv18 casi todos menos el DL llevan Dinorant. No usarlos para decidir hasta repetirlos limpios. No recalculé esos residuos.
- **confirmada**: Con 100 duelos un cruce perfecto cae en 45-55 solo el 73 % de las veces. — COMPROBADO por binomial: 0,73 con 100 y cerca de 0,96 con 400. De 21 cruces perfectos, con 100 saldrían 5 o 6 falsos 'fuera'.

## Errores y huecos senalados por el juez

- Error de partida: se dio por bueno el -0,2 a 10,7. La relectura corregida (tools/f10_todo_sirve_corregida.txt, 19:30) no aparece en ninguno de los tres informes.
- SENSIBILIDAD: erró en cortas contra largas, en daño y vida x2, en el excellent, en SUM 28 y en las alas. Su prueba de neutralidad con dmgk y hpk al doble fallaría por diseño (especial x4). Su prueba de vida con hpk mezcla el efecto del daño especial en BK, RF y GM.
- Hueco que ninguno vio, Dinorant. COMPROBADO en código: el objeto trae IsDinorantEquipped (VersionSeasonSix/Items/Pets.cs:58-59), MobaPets.cs:206-210 no lo quita y AttackableExtensions.cs:307-309 da x1,3 a los básicos, también con F10. En los informes de duelo nv18 lo llevan todos menos el DL; en nv 8 y 28, nadie. NO aislé su efecto en datos (mi cruce de cifras salió sucio).
- CRUCES: citó los pares ocultos de nv 28 y 30, pero también los hay en niveles bajos (nv8 hasta 2,30 veces) y solo actúan con F10 encendido.
- PALANCAS y CRUCES vieron el Cuervo pero lo dejaron en 'parece'. Hoy está confirmado. Calibrar sin decidirlo haría que el psi del DL compense un fallo y crearía un salto cuando se compra el Cuervo.
- 'Pegar solo contra una raza' con pair no es total: no mueve % vida, combustión, reflejo ni invocaciones. Pesa menos en BK, RF y GM.
- La duración se ajustó en espejos (cerca de 15 s). Los cruces con reparto promediaron 13,1, 13,2 y 12,2 s (GAMEDESIGN:3968): en nv28 no llegan a 13 s, y el promedio esconde cruces más cortos.
- El freno de ráfaga en 1v1 no actúa (solo contra grupo). Una calibración 1v1 no certifica 3v3 ni 5v5. Con la regla vieja, siempre activo, recortaba de 8 % (BK) a 57 % (RF).
- La sensibilidad solo está medida en espejos. En cruces no se conoce ni la pendiente ni la dispersión del margen cerca de 50 %.
- Utilidad de los agentes, para tu reporte. SENSIBILIDAD: el análisis de dados es valioso y lo repliqué, pero varias conclusiones están mal. PALANCAS: el inventario de comandos es correcto y halló el Cuervo; no verifiqué una por una sus 23 palancas. CRUCES: el mecanismo pair es correcto y el protocolo útil; sus counters no son utilizables todavía. Sí sirvieron, pero ninguno debía usarse sin esta revisión.
- Nota de mi proceso: además de Read, Grep y Python usé Bash para listar tools/ y logs/, filtrar logs/servidor_prev.log con head y grep, y un sed sobre un script mío. No compilé, no usé git, no toqué el servidor ni ejecuté scripts de tools/, y no edité el proyecto. Mis scripts j1.py a j15.py y un extracto del registro están en C:\Users\aruiz\AppData\Local\Temp\claude\b14a213d8dc1e730\5036af5a-e4bc-42a8-9c99-a8de3839a13e\scratchpad

## Lo que sigue sin saberse

- Cuánto vale 1 % de fuerza en cruces entre razas: solo hay espejos.
- Si más vida CAUSA más sensibilidad y cuánto: mi evidencia mezcla rotación, oro y reparto.
- Cuánto pesa Dinorant x1,3 en las victorias, medido por separado.
- Probabilidad y peso real del excellent por raza y nivel contando las skills (solo medí básicos), y qué compone el 30 % del BK.
- Si el diseño quería de verdad el Cuervo a 37 %, y cuánto cambian las victorias del DL al corregirlo (el 8,4 % es de daño, no de victorias).
- Si algún bot lleva recuperar toda la vida, reflejo total o daño doble, y su frecuencia.
- Si los bots representan a una persona: no hay ningún dato humano.
- Cómo queda el balance en 3v3 y 5v5, con freno de grupo, movimiento, control, farmeo y torretas (psi y ritmo también los cambian).
- Si el balance aguanta repartos de puntos y compras distintos de la única build del bot.
- Cuántos cruces quedarán fuera de 45-55 y de 30-70 con las reglas nuevas: las estimaciones actuales usan tablas viejas.
- Cuántas rondas necesita la balanza para converger y cuánto ruido hay entre reinicios con las reglas finales.
- Por qué SUM nivel 28 tiene un margen tan disperso y un control de 64 % en un espejo.

## Inventario de palancas (investigador)

### 1. 1. psi + ritmo combinados: daño y vida por separado, por raza y nivel (control principal)
- Existe: si · Pide compilar: no
- Donde: /mobaf10 psi raza v [nivel] y /mobaf10 ritmo raza s [nivel]; MobaF10.cs:448 y :468, :299-333. COMPROBADO: ln daño = -s + psi/2; ln vida = +s + psi/2. De ahí sale: solo daño +d => psi=+d, s=-d/2; solo vida +h => psi=+h, s=+h/2; los dos +k => psi=2k.
- Alcance: Raza x nivel. Los 30 niveles son nudos en el servidor (MobaF10.cs:50): el comando con nivel cambia SOLO ese nivel y sin nivel cambia todos. Un tramo exige mandar cada nivel; las anclas las interpola el generador. Afecta a todos los rivales.
- Cambia quien gana: Sí. Es continuo: psi admite ±3, ritmo ±2, y las herramientas mandan 4 decimales (0,01 %). El problema no es la resolución del mando sino que cerca del 50 % cada 1 % de fuerza vale unos 5 puntos. DATO calculado sobre f10_todo_sirve.txt (21 valores): media 4,7, dispersión 2,7; solo por azar se esperan ~2,1 (supuesto binomial, 100 duelos y control compartido). O sea, buena parte de la diferencia entre razas (-0,2 a 10,7) es ruido. Los valores bajos coinciden con controles altos (SUM nv28 control 64 % y +0,3; DL nv8 58 % y -0,2).
- Cambia la duracion: psi solo: casi no cambia el espejo (daño y vida suben igual). ritmo: alarga o acorta sin cambiar el producto. MEDIDO (GAMEDESIGN L3968): el ritmo sí cambia ganadores, en promedio 8,5/5,6/4,2 puntos (nv 8/18/28, 24 duelos); MG-RF nv8 pasó de 71 % a 4 %.
- En equipo: COMPROBADO: DamageFactor entra en el daño base contra cualquier objetivo (MobaSkillDamage.cs:169, :203, :222), así que también cambia el farmeo y el daño a estructuras (NormalizeChampionDamage no lo anula, MobaStructures.cs:79-80). La vida fijada vale contra todo. CALCULADO: con el s medido del RF en nv18 (+0,68), su daño por ritmo es x0,51 y su vida x1,97; con BK s=-0,35, daño x1,42 y vida x0,70. Efecto grande en torretas, súbditos y foco en equipo; sin medir.
- Visible: Solo como cifras de vida y daño; el jugador no ve la causa.
- Riesgos: Las tablas finales sí exigen compilar (MobaF10Calibration.g.cs vía tools/generar_tablas_f10.py, que ya escribe psi, pares, ritmo, dano y vida). 100 duelos tienen ±5 puntos de error (~±1 % de fuerza). El ritmo no es neutro: curas, maná, pasivas de una vez por pelea y daño plano no siguen la regla.

### 2. 2. pair: factor de daño por cruce atacante>defensor (ya es el 'algo contra esa raza', pero escondido)
- Existe: si · Pide compilar: no
- Donde: /mobaf10 pair A-B v [nivel] | pair clear x nivel; MobaF10.cs:173-216; se aplica en MobaDefense.cs:279-282, después del tope y del freno.
- Alcance: Cruce dirigido x nivel. Mismo equipo y skills pegan distinto contra RF que contra DL. Rango del comando ±2; el plan lo limita a |x|<=0,048 con tabla antisimétrica (razón de daño e^(2x), 10 %). Un comando fija solo una dirección.
- Cambia quien gana: Sí y SOLO en ese cruce: es la palanca más aislada. Antisimétrico x=0,005 equivale a ~1 % de razón de daño. TEORÍA (linealizando 5 puntos por 1 %, no vale lejos del 50 %): 0,048 alcanza de sobra para corregir 10-20 puntos, pero no un cruce 95/5.
- Cambia la duracion: Antisimétrico: poco. En una sola dirección acorta o alarga ese cruce.
- En equipo: COMPROBADO: actúa golpe a golpe según las dos razas, funciona igual en 5v5. Solo entre campeones (AttackableExtensions.cs:369). NO escala el daño especial por %vida (MobaVampAndSpecial.cs:62-74) ni la quemadura del GM (MobaCombustionPassive.cs:94), que van por PenetratingShare (Player.cs:925-933). Los rayos extra de SUM, MG y la marca de la Elfa sí lo heredan porque son fracción del golpe. Un cruce a favor puede pasar el tope por golpe.
- Visible: No (hoy no se muestra). Se podría mostrar como rasgo de rivalidad.
- Riesgos: Pesa menos en RF (264/265/260), BK (43/232) y GM (9 y quemadura), que tienen daño fuera del factor. 21 pares x niveles: sobreajuste al bot quieto. Persistirlo exige compilar.

### 3. 3. dmgk / hpk (vida y daño del nivel) y dmg / hp globales; incluye 'repartir más vida' y 'daño x2'
- Existe: si · Pide compilar: no
- Donde: /mobaf10 dmgk nivel v, hpk nivel v, dmg v, hp v; MobaF10.cs:71-126, :137, :168. Daño especial: MobaVampAndSpecial.cs:67-69.
- Alcance: Nivel o global; todas las razas.
- Cambia quien gana: No sirve para regular UNA raza, pero NO es neutro. COMPROBADO por fórmula: daño especial = %vidaRef x (DamageFactor / DamageScale global). Subir hp o hpk lo sube junto con la vida, así que su peso se mantiene mientras los golpes normales pesan menos: favorece a BK, RF y GM. Hacer dmg x2 y hp x2 GLOBALES deja casi todo igual; hacer dmgk x2 y hpk x2 DUPLICA además el peso relativo del daño especial (x4 contra vida x2). Excepciones planas: quemadura 12 por carga, truncados a int y la parte additionalRecover de la poción (RecoverConsumeHandlerPlugIn.cs:70-72). TEORÍA calculada: daño x2 y vida x2 no da ajuste más fino; el control es logarítmico.
- Cambia la duracion: Es la palanca de duración. Más vida = más larga.
- En equipo: Más vida alarga las peleas grupales y cambia el asedio y la supervivencia ante torretas y súbditos. La poción es % de vida máxima, así que escala; en peleas más largas actúan más pociones (una por segundo), más maná seco y más pasivas con recarga.
- Visible: Sí (números de vida y daño).
- Riesgos: TEORÍA calculada: más golpes por pelea = menos azar relativo = MÁS puntos de victorias por cada 1 % (crece como raíz del número de golpes; vida x2 daría ~x1,4 de sensibilidad si lo demás no cambiara). Alargar peleas empeora el problema de 'depender del 1 %'.

### 4. 4. Azar del golpe: reparto ±10 %, crítico de referencia 20 % y multiplicador 1,75 (regula cuánto vale cada 1 %)
- Existe: si · Pide compilar: si
- Donde: MobaSkillDamage.cs:56 (Spread=0,10); MobaF10.cs:165 (CritReference); MobaCombatStats.cs:21; MobaF10.cs:454-458 (CritRatio). Constantes, sin comando.
- Alcance: Global.
- Cambia quien gana: No elige ganador; cambia la pendiente. TEORÍA calculada (golpes independientes, N=37, parecido a los ~1,8 golpes/s x 20 s medidos): variación por golpe 0,268 y ~6,4 puntos por 1 %, coherente con los ~5 medidos. Spread ±30 % daría ~0,85 veces la sensibilidad; ±50 % ~0,68 veces; crítico 20 % x2,5 ~0,58 veces (normalizando el daño medio). No modela rotación, pasivas ni curas; sin probar.
- Cambia la duracion: Poco si se normaliza el daño medio. Cambiar el multiplicador sin compensar sube el daño y más a quien tiene más crítico.
- En equipo: Igual en todas las peleas; el tope por golpe recortaría más picos.
- Visible: Sí (críticos y dispersión de números).
- Riesgos: Más azar acerca a 50 % sin arreglar el desequilibrio y premia menos jugar mejor, contra el ideal del usuario. Debe decidirlo el usuario. El crítico propio de cada raza entra como valor esperado, no en el dado.

### 5. 5. Multiplicador de dos armas (BK y MG)
- Existe: si · Pide compilar: no
- Donde: /mobaf10 doblebono bk|mg v [tierArma]; MobaDualWield.cs:20-67; MobaDefense.cs:257.
- Alcance: Solo BK y MG, por tier del arma más débil (tramo según equipo), y solo con dos armas. Parte en 0.
- Cambia quien gana: Sí, lineal en el daño, antes del tope.
- Cambia la duracion: Acorta en proporción.
- En equipo: Solo contra campeones.
- Visible: No como cifra.
- Riesgos: Sirve para igualar arma+escudo contra dos armas, no como mando general. Las tablas generadas no lo guardan según lo que muestra generar_tablas_f10.py.

### 6. 6. psit: fuerza que crece con el equipo puesto
- Existe: si · Pide compilar: no
- Donde: /mobaf10 psit raza v [nivel]; MobaF10.cs:58-64, :276-293.
- Alcance: Raza x nivel x fracción de objetos.
- Cambia quien gana: Sí: corrige 'sin objetos está bien, con T3 no'. Continua con la fracción (escalones al comprar cada pieza).
- Cambia la duracion: Casi nada en espejo (mitad daño, mitad vida).
- En equipo: Como psi (también contra súbditos y estructuras).
- Visible: No.
- Riesgos: COMPROBADO: generar_tablas_f10.py no escribe SetPsiTier; hoy no se persiste. Se solapa con psi si el equipo es fijo por nivel.

### 7. 7. Daño por skill (base y por rango), golpes por skill y combo
- Existe: si · Pide compilar: si
- Donde: MobaSkillDamage.cs:59-131 (tabla), :46 (x1,5), :51 y :232 (básico 45 + 4 por nivel), :195-204 (combo 175); NumberOfHitsPerAttack en Persistence/Initialization/Skills.
- Alcance: Por skill y tramo (la base pesa en todos los rangos; PerRank, en los altos). Skills compartidas: 19/22/41 y otras entre BK, MG y DL; varias mágicas entre GM, MG, SUM y DL (MobaLoadouts.cs:64-88).
- Cambia quien gana: Sí, diluido según cuánto se use esa skill: control fino de verdad (x % en una skill del 25 % del daño es ~x/4 del total; TEORÍA aritmética). COMPROBADO: bajo F10 el tercer número de la tabla (MaxStatBonus) NO se usa (rama :166-170).
- Cambia la duracion: En proporción a su peso.
- En equipo: En área multiplica por objetivos: pesa mucho más en equipo y para limpiar súbditos.
- Visible: Sí (números por skill).
- Riesgos: Cambia combos y últimos golpes (saltos). Una skill compartida mueve varias razas. Depende de la rotación del bot. Cambiar el número de golpes es escalonado y afecta a lo que cuenta por golpe (Eco cada 4, Frenesí, crítico, tope); además es dato de configuración.

### 8. 8. Enfriamientos, ventana de 3 s y bloqueo post-skill
- Existe: si · Pide compilar: si
- Donde: MobaCooldowns.cs:27 (gracia), :49-105 (por skill y rango); MobaCastEffects.cs:21-29 (bloqueo 350-550 ms en 40/42/232/43/65/237); /mobaf10 rushcd.
- Alcance: Skill x rango. Solo el Rush tiene comando.
- Cambia quien gana: Sí, pero poco predecible. TEORÍA: con reloj de golpes (MobaAttackRhythm: acción y básico alternados) y ventana de 3 s, un cambio pequeño puede no añadir ningún lanzamiento o añadir uno entero (escalón).
- Cambia la duracion: Cambia el daño por segundo y cuántas veces se repite (meta de las 4 skills + 1).
- En equipo: Mayor peso en peleas largas y control; también limpieza de súbditos.
- Visible: Sí.
- Riesgos: Escalones y cambios de la mezcla de skills; las repeticiones de skill interactúan con maná. El bot puede no reflejar a una persona. No usar para ajuste fino.

### 9. 9. Velocidad de ataque y sus fuentes (Frenesí RF, estandarte DL, piezas, mascotas)
- Existe: si · Pide compilar: si
- Donde: MobaAttackSpeed.cs:37-69; MobaAttackRhythm.cs:24 (ciclo 1330 ms); MobaF10Ledger.cs:200-209; MobaItemCaps.cs:27 (tope de bono 70); MobaFrenzyPassive.cs:23-26 (5 cargas x 8); MobaCommandBannerPassive.cs:28 (x1,05).
- Alcance: Frenesí solo RF; estandarte DL y aliados a 6 casillas; curva y ciclo globales.
- Cambia quien gana: Sí. COMPROBADO en código: el reloj agenda de forma continua (1 % más rápido = 1 % más golpes); no afecta a los enfriamientos. MEDIDO (todo_sirve, +10 %): ~3,3 / 7,7 / 6,3 puntos de media en nv 8/18/28.
- Cambia la duracion: Sí.
- En equipo: El estandarte da valor de equipo que el 1v1 casi no ve (y +12 % de daño a súbditos aliados). El Frenesí al máximo arma un aturdimiento de 600 ms.
- Visible: Sí.
- Riesgos: El Frenesí se acumula por golpe (arranque no lineal) y cae a los 3 s sin pegar. Tocar la velocidad también cambia cargas por golpe y animación del jugador. Regla del usuario: avisar antes de tocar otro atributo parecido.

### 10. 10. Daño especial por %vida (verdadero a medias)
- Existe: si · Pide compilar: si
- Donde: MobaCombatStats.cs:102-111; MobaVampAndSpecial.cs:52-84; Player.cs:925-933 (ignora la mitad de la defensa).
- Alcance: Skills 43 y 232 (BK), 264/265/260 (RF), 9 (GM y MG según kit).
- Cambia quien gana: Sí, solo para esas razas. COMPROBADO: bajo F10 usa la vida de REFERENCIA del nivel (por la fracción de vida actual en los de vida actual), no la vida real del rival: ya no castiga más a los tanques por tener más vida.
- Cambia la duracion: Acorta; el de vida actual pega más al principio (no lineal).
- En equipo: Solo contra campeones; por golpe, así que depende del número de golpes.
- Visible: Se ve como daño extra.
- Riesgos: No lo toca pair; sí psi, ritmo y dmgk. Interactúa con hpk (ver palanca 3).

### 11. 11. Pasivas de raza
- Existe: si · Pide compilar: si
- Donde: SecondWind (BK) MobaSecondWindPassive.cs:20-30: <40 % vida, -20 % 4 s, 15 % de robo, recarga 14 s. Quemadura (GM) MobaCombustionPassive.cs:21-28: 12 por carga, máx 3, 4 s. Marca (Elfa) MobaHuntersMarkPassive.cs:21: +8 %. Impulso (MG) MobaHybridSurgePassive.cs:19-22: +40 % al básico, -30 % maná. Eco (SUM) MobaSpiritEchoPassive.cs:20-23: cada 4.º golpe, 60 %.
- Alcance: Una raza cada una; niveles todos (sin curva propia).
- Cambia quien gana: Sí. Los porcentajes son bastante lineales. COMPROBADO: la quemadura es daño plano que no crece con nivel, psi ni pair (máx 36 por tic antes de defensa), así que pesa muy distinto según el nivel.
- Cambia la duracion: Second Wind alarga; las demás acortan.
- En equipo: Marca: beneficia a todo el equipo (en 1v1 se infravalora). Quemadura: puede estar en varios objetivos.
- Visible: Sí o parcialmente.
- Riesgos: Escalones: umbral del 40 % y una activación (o dos si la pelea pasa de 14 s); Eco cada 4.º golpe (el contador no se ve que se reinicie por pelea: inferencia).

### 12. 12. Penetración por skill (pega más contra quien tiene más mitigación)
- Existe: si · Pide compilar: si
- Donde: MobaDefense.cs:80-89 y :245-248.
- Alcance: Skills 52 (.55), 43 (.40), 232 (.35), 263 (.35), 65 (.30), 270 (.30), 42 (.20).
- Cambia quien gana: Sí, y depende del rival de forma legítima. TEORÍA aritmética: factor extra = (1 - m(1-p)) / (1 - m).
- Cambia la duracion: Poco.
- En equipo: Premia apuntar al tanque.
- Visible: Solo si se describe en la skill.
- Riesgos: Solo actúa sobre la mitigación %, no sobre el factor 'daño recibido'. El margen entre mitigaciones de las razas puede ser chico: medir antes.

### 13. 13. Rasgos por pieza y raza, accesorios y equipo contra el rival (anticura, SD, control, recarga)
- Existe: si · Pide compilar: si
- Donde: MobaArchetype.cs:57-131 (tablas por familia; BK=RF y GM=SUM comparten), :188-209; MobaItemTraits.cs:30-43; pesos en MobaF10.cs:376-395 y MobaF10Ledger.cs:109-137. Doble bono y tiers según tienda.
- Alcance: Raza (o par de razas), pieza y tier (tramo según compras).
- Cambia quien gana: Poco en general. MODELO y duelos (todo_sirve, +10 %): anticura 1,3/3,6/5,6 puntos de media medidos; perforar SD hasta 1,5; saltar y guardar SD casi 0; SpellPower y Durability dependen de la raza. Anticura y SD dependen del rival.
- Cambia la duracion: Los defensivos alargan.
- En equipo: Anticura sirve a todo el equipo contra curas; resistencia a control pesa más en equipo (no medida: duelos sin control).
- Visible: Sí (tooltips): lo más legítimo.
- Riesgos: Depende de qué compre cada quien; el balance del bot supone una build fija. Escalones por tier.

### 14. 14. Pesos del modelo F10 (cuánto vale cada elemento)
- Existe: si · Pide compilar: si
- Donde: MobaF10.cs:33-45 (KO, KD, curvas, WeaponPool 1,2, ArmourPool 3,3), :389-395 (buffs y pools), :413-429 (referencia); MobaF10Ledger.cs:80-92, :223-246; /mobaf10 horizonte v, canales on|off.
- Alcance: Global; algunos por raza (ManaDependence, mascotas).
- Cambia quien gana: Sí, pero indirecto: mueve distinto a cada raza según su build y por nivel. KO/KD cambian cuánto pesa invertir.
- Cambia la duracion: Sí.
- En equipo: horizonte es un supuesto de duración (maná y sostén); con otro valor cambia el valor de regeneración y maná.
- Visible: No.
- Riesgos: horizonte y canales sí son en caliente; canales off además cambia la defensa plana y la velocidad (AttackableExtensions.cs:121, MobaAttackSpeed.cs:55). Usar para 'todo sirve', no para cuadrar una raza.

### 15. 15. Lean / RoleTilt (inclinación fija daño-vida)
- Existe: si · Pide compilar: si
- Donde: MobaProgression.cs:74-81; MobaF10.cs:434-438.
- Alcance: Raza (BK=RF, GM=SUM).
- Cambia quien gana: Casi lo mismo que ritmo.
- Cambia la duracion: Sí.
- En equipo: RoleTilt también divide el daño a estructuras (MobaStructures.cs:80).
- Visible: No.
- Riesgos: Redundante con ritmo y con efectos fuera de F10: no tocar.

### 16. 16. Defensa: mitigación base, reparto mitigación/daño recibido, tenacidad y control
- Existe: si · Pide compilar: si
- Donde: MobaF10.cs:37-39, :475-482; MobaCc.cs:23-40 (BK/RF 0,70, DL 0,85), :75-111 (cada control la mitad, inmunidad 1,5 s); MobaF10Ledger.cs:224-246.
- Alcance: Global salvo tenacidad por raza.
- Cambia quien gana: La tenacidad importa solo si hay control. COMPROBADO: los duelos van con Utility=false (MobaDuel.cs:169, :216), sin skills de control, así que no se calibra hoy.
- Cambia la duracion: La mitigación alarga.
- En equipo: Control y tenacidad son decisivos en equipo.
- Visible: Parcial.
- Riesgos: Se calibraría a ciegas hasta tener duelos con control y movimiento.

### 17. 17. Sostén: pociones, robo de vida, curas, regeneración, escudos
- Existe: si · Pide compilar: si
- Donde: /mobaf10 pocion v (0,14; 1 s, RecoverConsumeHandlerPlugIn.cs:44-51); MobaCombatStats.cs:69-80 (robo por raza 8-14 %, skills x0,35); MobaBuffPower.cs:199-204 (curas); MobaCastEffects.cs:32-37 y :135-141 (escudos y Égida).
- Alcance: Poción global; robo por raza; curas por skill y rango; Égida por tier.
- Cambia quien gana: Sí. La poción es global pero no neutra: interactúa con duración y ritmo. El robo por raza escala con el daño hecho.
- Cambia la duracion: Alarga mucho (poción: +1,2 a +3,7 s medidos el 11-25 según el comentario, :48, con tablas viejas).
- En equipo: Curas y escudos suben en equipo; el foco los reduce. Anticura los recorta.
- Visible: Sí.
- Riesgos: Solo la poción es en caliente. El bot de duelo bebe bajo 95 %, en partida bajo 40 % (GAMEDESIGN L3946). Más sostén desiguala según raza.

### 18. 18. Buffs y reflejo
- Existe: si · Pide compilar: si
- Donde: MobaBuffPower.cs:159-204; MobaF10.cs:158 (MaxReflect 0,25), :384-391; Player.cs:911-922, :1714-1728; duraciones en MobaBuffs.cs:46.
- Alcance: Por skill, rango y raza que lanza; algunos de equipo.
- Cambia quien gana: Poco en el modelo (+10 %: 0,3 a 2,7 puntos según todo_sirve). Reflejo (SUM) depende del daño del rival y pasa por su mitigación. Defense 18 sigue vivo (:211).
- Cambia la duracion: Leve.
- En equipo: Los de equipo valen mucho más en grupo que en 1v1.
- Visible: Sí.
- Riesgos: Bajo F10 Soul Barrier, Greater Damage, Berserker, etc. solo actúan vía pesos del pool (:214, :226), no por sus cifras.

### 19. 19. Tope por golpe, exceso y freno de ráfaga
- Existe: si · Pide compilar: no
- Donde: /mobaf10 caps on|off, freno grupo|siempre, exceso v; MobaDefense.cs:31-46, :145-199, :259-273.
- Alcance: Global; el efecto real varía por raza según el tamaño del golpe.
- Cambia quien gana: En 1v1 con 'grupo' el freno no actúa y el tope recortó 0,0 % en lo medido. Con 'siempre' recortaba 8 % (BK) a 57 % (RF) (GAMEDESIGN L3786): no lineal.
- Cambia la duracion: 'siempre' alarga, más en niveles altos.
- En equipo: Es su función: tramos 30/50 % de la vida de referencia en 2 s, contando 100/50/20 %.
- Visible: No.
- Riesgos: No usarlo para cuadrar razas: hace que invertir en daño se pierda y mete saltos.

### 20. 20. Mascotas, Cuervo y Terremoto del DL (hallazgo)
- Existe: si · Pide compilar: si
- Donde: MobaPets.cs:37-40, :367; MobaF10Ledger.cs:226-246; tabla 62 en MobaSkillDamage.cs:95; RavenCommandManager.cs:54 y :133; AttackableExtensions.cs:283-314; /mobaf10 mascotas (solo duelos).
- Alcance: DL (Cuervo, Terremoto); utilidad para todas.
- Cambia quien gana: HALLAZGO leído en código, sin probar en juego: RavenDamageFactor 0,37 se pasa como damageFactor, pero CalculateDamageAsync solo lo aplica si skill != null (línea 305; es el único uso aparte de los dorados) y el Cuervo ataca con skill null. Parece pegar el 100 % de un básico del DL, no el 37 %. Verificar ANTES de recalibrar.
- Cambia la duracion: Sí para el DL.
- En equipo: El Cuervo añade daño propio; el Terremoto es de área.
- Visible: Sí.
- Riesgos: Si se corrige, el DL baja y cambia sus cruces. Lo mismo ocurriría con cualquier otro daño sin skill que confíe en damageFactor.

### 21. 21. Árbol maestro, reparto de puntos y objetos
- Existe: si · Pide compilar: si
- Donde: MobaF10.cs:369-395; MobaItemPower.cs:38-113; MobaStatEconomy; MobaSkillDamage.cs:166-173; MobaF10Ledger.cs:281.
- Alcance: Raza, nivel y build.
- Cambia quien gana: Objetos y stats mueven mucho por tramos (según modelo, armadura +10 % vale hasta 50 puntos en nv28). HALLAZGO COMPROBADO: bajo F10 los nodos Strengthener no dan daño (StrengthenerBonusOf solo se llama en la rama sin F10, :173), aunque el libro los declara como Offense. Ramas de vida, durabilidad y maná salen '-' en la tabla del modelo.
- Cambia la duracion: Sí.
- En equipo: Valen en todo.
- Visible: Sí.
- Riesgos: Escalones por compra o tier. No sirve para regular una raza sin cambiar la elección del jugador; la calibración supone una sola build.

### 22. 22. Rush y movilidad (Rush, Teleport/AG, alcance, velocidad de movimiento)
- Existe: si · Pide compilar: no
- Donde: /mobaf10 rush on|off, rushblow, rushcd; MobaRush.cs:34-48; MobaBlink.cs:30-42; MobaCombatStats.cs:88-95.
- Alcance: BK (Rush), GM (Teleport), alcance por raza.
- Cambia quien gana: En duelos quietos casi no actúa (sin kiting, saltos ni Rush); en partida sí.
- Cambia la duracion: Con movimiento, sí.
- En equipo: Muy relevante (posición).
- Visible: Sí.
- Riesgos: No calibrable hasta especificar duelos con movimiento. Alcance y AG exigen compilar.

### 23. 23. Mandos de MEDICIÓN (no regulan la partida)
- Existe: si · Pide compilar: no
- Donde: /mobaf10 sonda, analisis, beber, mascotas, manos, kit, estatico, utilidad, oro, audit, status, on/off; MobaF10ChatCommandPlugIn.cs; MobaF10Probe.cs.
- Alcance: Solo duelos de prueba (sonda: un solo duelista).
- Cambia quien gana: No son balance; cambian lo que se mide. La sonda ref:dano / ref:vida sirve para medir la sensibilidad de cada cruce.
- Cambia la duracion: beber, kit, estatico y manos cambian la duración medida.
- En equipo: Ninguno en partidas normales según su uso previsto.
- Visible: No.
- Riesgos: pocion, caps, freno, exceso, horizonte y canales, en cambio, sí son globales del juego. Un estado olvidado contamina la medición.

## Palancas que faltan

- RASGO VISIBLE CONTRA UNA RAZA (recomendado como forma legítima de pair). Hacer que el mismo pair se muestre en selección, marcador y tooltip, por ejemplo 'Rivalidad vs RF: +4 % de daño', con tope (el plan ya fija 10 %) y simétrico. Es legítimo si es público, igual para todos los jugadores de esa raza y se respeta el counter. TEORÍA de diseño. Coste bajo en servidor (la tabla ya existe); medio en cliente (texto o paquete). Funciona en equipo porque se aplica por golpe.
- Variantes de rivalidad con lectura propia (penetración, anticuración, daño al SD, reducción del daño de una familia, tenacidad contra el control de una familia) como tabla [raza][raza rival]. Penetración y anticura ya existen globales (MobaDefense.cs:80; MobaItemTraits.cs:266), así que son pocas líneas en MobaDefense.Apply y ScaleHealing. ShapeHardCc no recibe al lanzador, habría que pasarlo (MobaCc.cs:75). Cada una cambia menos de forma lineal que un factor de daño: medir en los 21 cruces antes de adoptarla.
- pair no cubre el daño especial %vida ni la quemadura. Si debe ser total, hay que aplicar PairFactorOf también en esas rutas (Player.cs:925-933), cuidando no duplicarlo en los rayos que ya lo heredan. Cambio pequeño, requiere compilar y pruebas.
- Multiplicador y enfriamiento por skill x raza x nivel en caliente (p. ej. /mobaf10 skill n factor [nivel] y /mobaf10 cd n factor). Hoy la tabla de daño y la de enfriamientos exigen compilar; solo existen rushblow y rushcd. Coste medio-bajo (tabla de factores en MobaSkillDamage/MobaCooldowns, comando, generador). Un factor por raza evita arrastrar las skills compartidas.
- Comandos para azar (spread, CritReference, multiplicador de crítico) con CritRatio normalizado, para MEDIR la pendiente puntos-por-1 % con el mismo cruce. Coste bajo (const pasa a propiedad). Es la única palanca hallada que ataca la sensibilidad en sí; debe aprobarla el usuario porque añade suerte. Las cifras dadas son cálculo teórico, no duelos.
- Parámetros de pasivas, daño especial, robo de vida, tenacidad y penetración en caliente. Hoy son const o switch. Coste bajo por cada uno; solo conviene para las 2-3 que resulten ser la causa de un cruce que psi, ritmo y pair no cierren.
- Atajo 'solo daño' o 'solo vida' en un comando (hoy se logra con psi y ritmo: daño +d => psi=d, ritmo=-d/2; vida +h => psi=h, ritmo=h/2). Basta hacerlo en las herramientas Python, sin tocar el servidor.
- Perillas que actúen solo entre campeones. psi y ritmo cambian también farmeo, torretas y supervivencia ante monstruos. Separar un factor 'solo PvP' (en MobaDefense.Apply y en la vida) o compensar contra criaturas y estructuras exigiría código; la vida es un único valor, así que lo limpio es dividir el factor de ritmo/psi en el daño no PvP. Coste medio.
- Persistir psit en tools/generar_tablas_f10.py (hoy no lo escribe) y revisar que doblebono, pocion y demás ajustes elegidos queden en las tablas o en el código. Coste muy bajo.
- Corregir o confirmar antes de calibrar: (a) damageFactor ignorado cuando skill es null (Cuervo a 100 % en vez de 37 %); (b) nodos Strengthener sin efecto bajo F10; (c) columna MaxStatBonus sin uso bajo F10. Los tres salen de lectura de código, sin compilar ni probar. Coste bajo; cambiar (a) o (b) altera el balance y lo decide el usuario.
- Medición más fina que las victorias: ajustar sobre margen de vida restante (todo_sirve ya lo registra, con su error) y confirmar con victorias en 4 tandas. CALCULADO: con 100 duelos el error es ±5 puntos y con 400, ±2,5; con ~5 puntos por 1 % eso es ~±1 % y ~±0,5 % de fuerza, mientras 45-55 pide estar a ~±1 %. El cuello de botella es medir, no el tamaño del mando.
- Medición de peleas de equipo (3v3/5v5), asedio y duelos con control y movimiento. Sin eso no se pueden calibrar el reparto daño/vida en equipo, el freno de grupo, la Marca, el estandarte, los buffs de equipo, la tenacidad, el Rush ni el Teleport. Coste alto (especificación y herramienta nuevas).

## Efecto contra una sola raza

**Como funciona hoy:** COMPROBADO (código):
- Tabla [atacante, defensor] por nivel (MobaF10.cs:173-216). El factor es exp(x) según la familia de cada uno y el nivel del ATACANTE (:215-216). Si x_AB=+x y x_BA=-x, la razón relativa es exp(2x).
- Se aplica solo en MobaDefense.Apply, después de mitigación, tope por golpe y freno (MobaDefense.cs:277-282). A Apply se llega solo con dmg>0 y con atacante y defensor campeones (AttackableExtensions.cs:369-380). Un cruce a favor puede pasar el tope.
- Se cambia sin compilar con /mobaf10 pair a-b v [nivel] o pair clear (MobaF10ChatCommandPlugIn.cs:169-184). El código acepta ±2; el límite |x|<=0,048 existe solo en GAMEDESIGN.md:3810. calibrar_rapido_f10.py:31 permite 1,8.
- Manda la tabla generada: MobaF10Calibration.Apply, llamada en MobaF10.cs:128-131, borra la tabla escrita a mano y carga la de .g.cs. Con F10 activo hoy hay cruces ocultos grandes: nivel 30 MG>SUM +0,4091 (.g.cs:1563) y SUM>MG -0,4091 (:1573), razón 2,27 veces; nivel 28 hasta 0,4227. GAMEDESIGN ya las declara obsoletas.
- No encontré mensaje ni tooltip que muestre el cruce al jugador (búsqueda por nombres en los .cs; no revisé el cliente).
CÁLCULO MÍO: en las tablas viejas, una fuerza por raza (mínimos cuadrados sobre los 21 x) explica ~92-94 % de la suma de x al cuadrado en los niveles 8 y 28. Lo que sobra tiene RMS de ~0,05-0,06 en x, es decir ~10-12 % de ventaja relativa.

**En equipo:** COMPROBADO por lectura (nada probado en juego):
- Va por pareja atacante-objetivo en cada golpe. En 3v3/5v5 un golpe de área aplica un factor distinto a cada enemigo, con el nivel del atacante. Con niveles distintos, A>B y B>A pueden salir de nudos distintos y dejar de ser opuestos.
- El freno de grupo guarda y recorta el daño ANTES del factor (MobaDefense.cs:188-195, 269-282), así que el cruce no pasa por el freno.
- Bots, fantasmas y humanos campeones usan la misma ruta, porque depende de IsMobaClone (Player.cs:193; MobaBotPlayer.cs:224; MobaGhostPlayer.cs:155). La embestida también (MobaRush.cs:145).
- Cuervo del DL: en MOBA el atacante es el dueño (RavenCommandManager.cs:52,133), así que recibe el factor.
- Invocaciones: atacan como Monster (MobaSummonSkills.cs:347,378). No reciben factor de cruce, factor de daño F10 ni MobaDefense.
- Reflejo: es un % del daño recibido, que ya trae el x del atacante. Vuelve por PenetratingShare sin el cruce reflector>atacante (Player.cs:911-922, 1714-1729). Un bonus ofensivo contra el rival también agranda lo que este le devuelve.
- Pasivas Marca, Hybrid Surge y Eco: son una fracción de hit.HealthDamage, así que heredan x (MobaHuntersMarkPassive.cs:64, MobaHybridSurgePassive.cs:60, MobaSpiritEchoPassive.cs:46). Luego pasan otra vez por media defensa (Player.cs:930).
- Combustión: 12 fijo por carga, SIN x (MobaCombustionPassive.cs:24,94).
- Daño especial %vida (43, 232, 264, 265, 260, 9): usa la vida de referencia y DamageFactor, SIN x (MobaVampAndSpecial.cs:56-74; MobaCombatStats.cs:102-111). En los duelos usan 43 (BK), 264/265 (RF) y 9 (GM), así que x pesa menos en esas razas. No medí cuánto. Además, la parte de %vida máxima ya no crece con la vida real del rival.
- Robo de vida: sale del daño ya multiplicado, así que escala con x (MobaVampAndSpecial.cs:25-41).
- ApplyBleedingDamageAsync no mitiga ni aplica x (Player.cs:937-940). Súbditos, estructuras y monstruos quedan fuera.
HALLAZGO LATERAL, verificar con una prueba: CalculateDamageAsync usa damageFactor solo si skill != null (AttackableExtensions.cs:283-305; lo demás visto es el caso de los dorados, :412). El Cuervo (0,37) y los ataques de las invocaciones (2,0; 1,1; etc.) pasan skill=null, así que esos factores parecen ignorarse. El Cuervo pegaría como un básico entero, y la cuenta de mascotas del DL (MobaPets.cs:123-129) supone 0,37.
TEORÍA: un x medido en 1v1 quieto no está validado en equipo, donde pesan el foco, el área, el alcance y a quién conviene atacar.

**Legitimidad:** Mi opinión: SÍ es legítimo que el mismo equipo y las mismas skills rindan distinto contra un RF que contra un DL. El juego ya lo hace hoy con mitigación, penetración (MobaDefense.cs:80-89), anticura y SD. Lo discutible no es que dependa del rival, sino que sea oculto, grande y arbitrario.

CONDICIONES:
(1) Se declara. Un efecto visible lleva nombre, tooltip con a quién afecta y %, y aparece en el desglose. Un ajuste fino oculto solo vale si es chico (|x|<=0,048, razón <=1,10) y se explica en la ayuda y en las notas de parche como 'ajuste por emparejamiento', con la tabla consultable.
(2) Mismo código para bot y humano (hoy se cumple).
(3) El mismo alcance en todos los canales, o decir cuáles quedan fuera. Hoy %vida, combustión, invocaciones y reflejo propio no siguen x.
(4) Tope aplicado por la herramienta y por el código.
(5) Se aprueba con la lista de counters naturales a la vista; ninguno se anula sin mostrártelo.

RIESGOS PARA EL JUGADOR:
- El mismo golpe muestra números distintos según el rival y parece un bug.
- No puede aprender ni contrarrestar lo que no ve, y 'gana quien juega mejor' se debilita.
- En el draft crea counters artificiales invisibles. En equipo cambia a quién conviene atacar, y las parejas no suman como en 1v1 (teoría).
- Cada cambio de kit, objeto o regla deja los números viejos.

CUÁNTOS NÚMEROS: 21 cruces por ancla, 147 en 7 anclas, además de las fuerzas. Una fuerza por raza ya cubre 6 diferencias, así que quedan como máximo 15 grados de libertad propios del cruce por ancla (105). Un 'pasivo contra raza X' con nombre serían hasta 21 textos con valores por nivel: se entiende con 2-4, no con 21.

RIESGO DE PERSEGUIR RUIDO: según GAMEDESIGN:3786, un cruce perfecto cae en 45-55 solo el 73 % de las veces con 100 duelos. Salen ~5-6 falsos 'fuera' de 21 por ancla; con 400 duelos, ~1.

RASGOS VISIBLES SEGÚN UNA PROPIEDAD DEL RIVAL (anticura, penetración contra mitigación, daño al SD): son mejores porque se explican solos, el rival puede responder con su build y siguen valiendo si cambia una raza. Límite: solo corrigen patrones ligados a esa propiedad, no cualquier cruce, y mueven varios cruces a la vez. Datos: +10 % de anticura mueve 1,3 / 3,6 / 5,6 puntos en espejos (niveles 8/18/28, media de 7 clases). Perforar SD mueve 0,3 / 0,7 / 1,5, casi todo indistinguible del azar (f10_todo_sirve.txt:54,100,146 y 49,97,143). No está medido su efecto en los 21 cruces. El 'daño a mucha vida' no existe hoy como tal, porque el %vida máxima usa la vida de referencia.

COUNTERS: la fuerza por raza no los borra. Se miden como lo que sobra después de ella. Primero se muestran; después tú decides en cada uno si se respeta (si cae en 30-70), se suaviza o se corrige en el kit.

## Metodo para medir con menos ruido

- COMPROBADO: hoy NO se pueden fijar semillas. Rand es [ThreadStatic] con new Random() sin semilla (Rand.cs:14-17). Corren hasta 60 duelos a la vez en tareas (MobaDuel.cs:613-633), con tiempo real (Task.Delay, Stopwatch :809-846; TickCount64 en MobaDefense.cs:173; reflejo diferido 0,5 s en Player.cs:1752-1754). No vi comando de semilla y no encontré Rand/Random en MobaBotPlayer*.cs.
- CON COMPILACIÓN: sembrar por hilo, o una secuencia por duelo, no basta porque el orden de tiradas se desincroniza. Usar tiradas por hash (opción 8). Validar corriendo dos veces la misma configuración y contando cuántos ganadores coinciden y cuánto baja la varianza de la diferencia. Un reloj virtual sería el siguiente paso, mucho mayor. Confirmar siempre con semillas nuevas.
- CONDICIONES FIJAS: reglas, rotación, vida y reparto congelados; 60 a la vez; retraso ~280 ms; lados alternados (ya, MobaDuel.cs:694-702). Antes de calibrar, repetir la prueba de repetibilidad con las reglas y la rotación finales. Quitar los cruces viejos antes de medir counters.
- MARGEN COMO SEÑAL (vida con signo del ganador) para pendientes y pasos. En mi cálculo del afinado, la diferencia entre repeticiones fue 0,019 en margen contra 8,2 puntos en victorias; con ~2 puntos por 0,01 de margen es cerca de la mitad de ruido, o sea ~4 veces menos duelos. La conversión varía mucho por cruce.
- CUIDADO: margen 0 NO es 50 %. MG-RF nv30 dio 64,5 % con margen -0,004 y 75 % con +0,004; GM-MG nv30, 41,5 % con -0,035 y 51,5 % con +0,001. Estimar un desfase y una pendiente por cruce, o usar un modelo probit/logístico con victorias y margen juntos. Confirmar siempre por victorias.
- BASE MÁS GRANDE SIN MEJORA (todo sirve y sensibilidad): hoy cada elemento se resta contra una sola tanda 'nada' (f10_todo_sirve.py:82, 105-112, 144-146), y su error contamina todo. Con base de 400 y sonda de 100, el error de la diferencia baja ~21 % (de sigma·0,141 a sigma·0,112). En los 21 controles espejo actuales el RMS contra 50 % es 6,0 puntos (azar esperado 5,0), con extremos SUM 39 % en nv18 y 64 % en nv28. Promediar además dos tamaños de paso y suavizar entre clases; no usar la pendiente de una sola clase (-0,2 a 10,7).
- MÍNIMOS CUADRADOS CONJUNTOS por ancla: respuesta = k_cruce·(psi_A - psi_B + 2·x_AB) + desfase. Ajustar primero solo psi, con suma cero porque la parte común no decide quién gana. Después x con penalización fuerte (ridge) y límite 0,048. Bajar el peso de los cruces saturados (95/5 o |margen|>0,35) y no extrapolar linealmente desde ellos. Pasos amortiguados.
- FILTRO ANTI-RUIDO para tocar un cruce: residuo >2 errores, mismo signo en dos tandas con arranques distintos y coherente con el ancla vecina, salvo que haya un desbloqueo identificado en ese nivel. Si no, queda en 0.
- CUÁNTOS DUELOS: el error de victorias cerca de 50 % es 5 / 3,5 / 2,5 / 1,6 puntos con 100/200/400/1000. Pasos: 100 por cruce en margen (2.100 por ancla, ~12 min a ~175 duelos/min; 7 anclas ~84 min por pasada). Confirmar 400 en tanda y arranque distintos de los que eligieron el valor (7 anclas ~5,6 h). Con 24 duelos solo se criba. Cálculo grueso: fijar x a ±0,005 con k~2 y sd de margen por duelo ~0,14 (derivada del afinado) pide ~200 duelos; a ±0,0025, ~750.
- PRECISIÓN QUE IMPLICA LA PENDIENTE: en espejos nuevos la mediana es ~5 puntos por 1 % (muy ruidosa); en el afinado viejo, varios cruces dieron ~3-4. Con 5, 45-55 pide ±1 % de razón (x ±0,005) y 30-70 pide ±4 % (x ±0,02).
- VARIABILIDAD HUMANA: medirla como un modo aparte (jitter de reacción y orden), nunca mezclada con el modo base. Fijar sus parámetros ANTES de calibrar. Informar la matriz en los dos modos y, cuando haya, contrastar con partidas reales. Doblar vida o daño no la reemplaza. TEORÍA: ambos x2 no cambia la razón, y peleas con más golpes promedian el azar y vuelven la curva aún más empinada.
- EQUIPOS: ningún x ni rasgo se da por bueno para 3v3/5v5 sin una medición aparte con movimiento y composiciones.

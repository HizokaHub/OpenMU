# Lista de pruebas en juego (al 2026-12-22)

Marca con `x` lo que ya viste bien. Si algo falla, anota al lado qué pasó. En todo mirar tres cosas: **que funcione, que se vea bien y que se oiga bien**.

Comandos con «(GM)» necesitan un personaje administrador.

---

## Revisado por Claude con el bot (2026-12-22, noche)

Las casillas de abajo siguen sin marcar a propósito: **las marcas las pones tú** después de jugarlo. Esto es lo que ya se vio en el juego.

**Jefes (los 10 grabados).** Falta lo que solo sale al bajarles vida: ayudantes de Zaikan, dragones chicos y líneas del Dragón Rojo, protectores al revivir, fases 2-4 de Kundun, y Selupan (sale más tarde).
- Arreglado: entrar a la sala te dejaba en el mapa normal; viajar desde una sala te dejaba atrapado; la embestida de Hell Maine no se veía; las marcas del suelo no se veían en nieve ni en agua; la sala de la Reina de Hielo estaba en el borde del mapa.

**MU normal.** Vistos funcionando: `/baul` (vacío), `/horas`, `/rankpk`, `/sugerencia`, `/reportar`, `/bloquear`, lista de viaje y ficha del personaje.
- Arreglado: Esc no cerraba el baúl; textos mal traducidos (Cerca, CV, Restablecimientos encimado).

**MOBA (partida de una sola persona).** Vistos funcionando: entrar y salir, tienda y compra, súbditos, fuego del Soul Master, subir de nivel, ward, volver a base, marcador (mantener Tab).
- Arreglado: cartel «Crywolf» en la arena; el oro pasivo llenaba el chat; nombres cortados en la tienda; tildes; avisos en inglés.

**No se pudo probar solo:** todo lo que necesita dos personas (PK por racha y sus colores, intercambio, gremios, grupo, duelos), el sonido, las otras clases, jugar contra bots y el final de una partida.

**Visto y no cambiado:** el arma comprada queda en la mochila, no se equipa sola; los avisos del chat pasan por encima del marcador; el aviso de puntos de stats es muy largo; el golem del medio mata a un campeón de nivel bajo en unos 2 segundos (revisar si es lo que quieres); el cuadro negro «28» arriba es el icono de GM (solo lo ves tú).

## Simulado con bots de prueba (2026-12-23)

`tests/MUnique.OpenMU.Tests/Simulation`: un juego en memoria con los datos reales, donde los bots pelean sin tocar el servidor. **No mira la pantalla ni el sonido**, ni si la dificultad se siente bien. Para repetirlo: `dotnet test tests/MUnique.OpenMU.Tests -c Release --filter "FullyQualifiedName~Simulation."`

**Funciona (35 casos):** los 10 jefes (entrar, bajarles vida, ayudantes, fases, renacer, caer, premios, zen y volver); huevos, arañas y llegada de Selupan; morir y volver a la sala; sin premio con menos del 2 % de daño; se acaba el tiempo; inscripción y entrada por reloj; PK (colores, defensa propia, matar a un PK, zen, protegidos, duelo, sala PvP, guerra y enemistad de gremios, racha del MOBA y oro por cortarla); intercambio; grupo; gremio.

**Fallos encontrados y arreglados** (hace falta compilar y reiniciar el servidor):
- El color de PK no se borraba nunca con el tiempo (el contador subía en vez de bajar). Los personajes que ya tienen color pueden tener un tiempo inflado.
- Al cancelar un intercambio (o morir o desconectarse en él) el zen ofrecido se perdía.
- Matar con una invocación no daba PK.
- Kundun: «Fulano derrotaron a Kundun» cuando gana uno solo.

**Visto y no cambiado:** en Selupan las arañas de los huevos se acumulan sin tope si nadie las mata (51 en la prueba); al caer Selupan salen dos avisos casi iguales.

## Con Compa (el segundo jugador)

Con un personaje GM, fuera del MOBA: `/compa` lo crea igual a ti (clase, nivel, stats y equipo). `/compa ven` lo trae; `pega` te ataca hasta matarte; `quieto` para; `grupo`, `trato` y `duelo` te lo piden a ti; `fuera` lo saca. Acepta solo lo que tú le pidas (grupo, intercambio, duelo, gremio).

- [x] Intercambio (dar y recibir objetos y zen; cancelar) — visto bien el 23/12 (zen y cancelar)
- [x] Grupo (invitar, lista, experiencia, salir) — visto bien el 23/12
- [ ] PK: matarlo tú, color de tu nombre y que se borre con el tiempo
- [x] PK: que Compa te mate (visto con el bot el 23/12: nombre de Compa naranja, zen perdido exacto 3 %)
- [x] Duelo (visto con el bot el 23/12: invitación, Coliseo, marcador, se cancela si el rival sale). Falta una partida completa
- [x] Gremio (crear, invitarlo, expulsarlo) — 2026-12-28, con un bot

Visto y sin cambiar (23/12): en inglés «You got killed by…», «Self defense is initiated…», «entered the game», «The battle begins in N seconds», «You already reached maximum Level.» (se repite mucho); «Self defense of X against  diminishes» sale sin nombre si el otro ya se fue; «El duelo ha sido cancelado» sale dos veces.

## 1. Lo de hoy (empezar por aquí)

- [ ] PK del MOBA: 3 muertes de campeones sin morir = nombre amarillo, 5 = naranja, 7 = rojo
- [ ] Al morir, el nombre vuelve a normal
- [ ] Los colores los ven también los demás jugadores
- [ ] Matar a alguien con 3 o más seguidas da oro extra y suena el anuncio
- [ ] Morir contra un súbdito o una torre no quita oro
- [ ] `/makechar` y `/learnskills` no funcionan sin ser GM
- [ ] Se puede entrar y jugar con un solo servidor en la lista

## 2. MU normal: jefes

### En todos los jefes
- [ ] Aparece solo, uno por hora
- [ ] Banner: Anotarme / Anotado / Entrar, sin tapar ventanas
- [ ] Se entra a la sala y se vuelve bien al terminar o al morir
- [ ] Los ataques en el suelo se ven y dañan donde están marcados
- [ ] Premios: llegan a `/baul` y el reparto es correcto
- [ ] `/rankpk` anota las muertes por jefe
- [ ] La dificultad y la duración se sienten bien

### Uno por uno (`/jefeahora N`, GM)
- [ ] 1. Reina de Hielo: anillo azul visible de cerca y de lejos; las marcas quedan aunque ella se mueva
- [ ] 2. Balrog: el fuego se ve bien
- [ ] 3. Hydra: sitio (20,228), líneas de ataque e icono de la defensa
- [ ] 4. Zaikan: ayudantes, mitad de daño, talismán en `/baul` y +15 en la Chaos Machine
- [ ] 5. Hell Maine: línea de la embestida, salto, fruta con clic derecho
- [ ] 5b. Hell Maine de la misión de 3.ª clase (Aida): solo su dueño le pega y recoge el cuerno
- [ ] 6. Fénix Oscuro: con y sin alas, zonas visibles en Icarus, renace, Pluma de Loch en `/baul`
- [ ] 6b. Fénix personal de la pluma (misión)
- [ ] 7. Selupan: huevos, arañas, aparición, dibujo de sus habilidades, charcos verdes, amuleto en la Chaos Machine
- [ ] 8. Dragón Rojo: despegue, vuelo y aterrizaje; líneas de fuego; dragones chicos; matar en la sala pone PK; título «Cazadragones» sobre el nombre, aura roja y +10 % de zen
- [ ] 9. Erohim: 4 protectores en las esquinas y quietos; daño con y sin ellos; reviven a los 40 s; icono de la bendición
- [ ] 10. Kundun: aparece en Kalima 7 con su nombre; 4 fases con marcas; protectores; renace; aviso global y texto de la bendición en `/baul`

## 3. MU normal: lo demás

### Baúl
- [ ] `/baul`: sacar uno, sacar todo, inventario lleno, más de 10 objetos (páginas), cerrar con la X

### Personaje y progreso
- [ ] Kit de bienvenida: set puesto, arma, pociones en Q y W, zen solo en el primer personaje
- [ ] Las piezas del kit no se pueden vender, tirar, intercambiar ni guardar
- [ ] Anillos del guerrero dan piezas de tu clase
- [ ] Barra de experiencia se llena bien
- [ ] Reset (nivel 400 → 10) sin desconectar y con su costo
- [ ] Master desde el reset 130

### Cazar
- [ ] Zonas nuevas (altas y bajas): monstruos, reaparición rápida, velocidad de caza
- [ ] Drops: joyas, excelentes, suerte; ancient en Land of Trials
- [ ] Tope de 10 horas y `/horas` (avisos a las 9 y 10 horas)
- [ ] Grupo: experiencia compartida

### Combate
- [ ] Habilidades de cada clase: daño, alcance y dibujo
- [ ] Buffs e iconos; combo del Blade Master
- [ ] Pociones
- [ ] Mascotas (varias a la vez) y cuervo y caballo del Dark Lord
- [ ] PK libre: zen que se pierde y se gana, sin guardias
- [ ] Duelos

### Economía y tiendas
- [ ] Comerciantes: precio de venta mostrado contra lo que pagan
- [ ] Tiendas del primer escalón y habilidades en tiendas
- [ ] Morir quita 3 % del zen
- [ ] Intercambio y tienda personal

### Gremios y chat
- [ ] Crear gremio (nivel 100 y 5.000.000 de zen)
- [ ] Cargos: sublíder y oficiales; invitar y expulsar
- [ ] Aviso de gremio `@>mensaje`
- [ ] `/reportar`, `/sugerencia`, `/bloquear`, freno de chat

### Eventos y viajes
- [ ] Blood Castle, Chaos Castle, Devil Square y White Wizard aparecen a su hora (Chile)
- [ ] Devil Square premia al mejor
- [ ] Lista de viaje: niveles correctos (Swamp y Vulcanus)

## 4. MOBA: la partida

### Entrar, salir y reconectar
- [ ] Cola y sala; entrar a la partida
- [ ] Reconectar a media partida, vivo y muerto
- [ ] Controlar a un compañero desconectado (Ctrl, tarjetas, teclas 1-9, B)
- [ ] `/rendirse` (75 % de los jugadores, después de 15 min)
- [ ] Fin de partida: tabla de resultados, voces y vuelta a Lorencia
- [ ] La partida queda en `/ranking.html`
- [ ] Arma inicial correcta

### Héroe y habilidades
- [ ] Habilidades una por una, incluidas las de área sin el cursor encima
- [ ] Barrera y buffs: una vez por enfriamiento; buffs compartidos con el equipo
- [ ] Heal y buffs en grupo
- [ ] Blade Master: 5 usos por ataque y combo
- [ ] Rush: aprenderlo, icono, salto suave, sonidos, contra un rival que huye
- [ ] Pasivas nuevas de la Elfa (marca) y el Magic Gladiator
- [ ] Teleport del Soul Master
- [ ] Velocidad de ataque con agilidad y piezas (también sobre 200)
- [ ] Invocaciones de la Elfa y del Summoner: habilidades, nivel y movimiento
- [ ] Dark Lord: cuervo, caballo, Terremoto y Fenrir
- [ ] Mascotas desde el inventario e insignias sobre la barra

### Mapa y objetivos
- [ ] Súbditos, torres, nexo, inhibidores y súper súbditos
- [ ] Jungla y jefes de la arena (Golden, Selupan)
- [ ] Aura verde de la base y velocidad extra al salir de la base
- [ ] Regreso a base (B) y que se corte al recibir daño
- [ ] Wards y barredor (duran 60 s; se recargan en la base)
- [ ] Monstruos que corren o aparecen y desaparecen (fallo conocido, causa sin resolver)
- [ ] MU Helper en la arena: ataca súbditos y monstruos, no campeones; gasta zen

### Oro y tienda
- [ ] Ganancia de oro y experiencia a lo largo de una partida real
- [ ] Tienda nueva: pestañas, build recomendada, sets, detalle
- [ ] Comprar por cantidad (x10/x20/x30 o número)
- [ ] Joya de perfección sobre un objeto
- [ ] Pociones automáticas (que de verdad beba con poca vida)
- [ ] Arrastrar en la barra (teclas T, Y, D, pociones)

### Pantalla y sonido
- [ ] Anunciador, lista de muertes arriba a la derecha, voces
- [ ] Música: volumen contra voces, cambio a los 10 min, que no suene fuera
- [ ] Pings (G, V, rueda de 9) y cuña roja hacia el atacante
- [ ] Sonidos propios al mirar lejos, silencio en la niebla, tecla Y
- [ ] Habilidades, barras y daño visibles con la cámara lejos y con zoom

### Bots
- [ ] Juegan el carril, usan habilidades y pociones y cierran la partida
- [ ] Barredor contra un ward enemigo

## 5. Otras cosas

- [ ] Notebook con datos móviles: el inventario ya no se traba y va fluido
- [ ] Instalador desde mumobax.com en un PC limpio, con un amigo real
- [ ] Varios jugadores reales a la vez por internet (fluidez)
- [ ] Puertas de Lorencia abiertas (Dungeon y Noria)
- [ ] «Efectos reducidos» en Opciones

---

Los puntos del MOBA anteriores a diciembre pueden haber cambiado o estar ya vistos; si algo no existe, se tacha. Fuera de esta lista quedan cosas que **aún no están programadas** (no hay nada que probar).

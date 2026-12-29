# Mapa nuevo del MOBA («Mapa 100»): 10 diseños y plan

2026-12-28. Bocetos en esta carpeta (`comparacion.jpg`, `mapa_01.jpg` … `mapa_10.jpg`), dibujados con texturas reales del cliente
por `tools/mapa100/bocetos.py`. Son planos vistos desde arriba, **no** capturas del juego. El mapa actual no se toca.

Leyenda: rombo grande = Nexo; cuadrado = torreta; punto amarillo, naranja y fucsia = campamento de nivel 1, 2 y 3;
rombo morado = jefe; círculo blanco = objetivo especial; rombo celeste = puerta que abre y cierra; mancha verde = arbusto.

## Reglas de construcción (valen para cualquiera)

1. **Nada alto tapa al campeón.** La cámara es fija: árboles, muros y montañas altas solo en el borde de arriba de cada paso;
   en el borde de abajo, solo piedra baja, raíces o agua.
2. **Cada zona se reconoce sola:** un piso, un color de luz y un objeto grande propios. Carril = piedra clara; jungla = oscuro; río = azul.
3. **Espejo azul/rojo:** mismas distancias para los dos equipos.
4. **Mismo tamaño que hoy** (256×256, 3 carriles en 9 de los 10), para que bots, oleadas y torretas se ajusten sin rehacerse.
5. **Caminos de jungla de 5 a 6 casillas,** carriles de 12 a 15: los minions trabados de la última partida piden pasos sin cuellos.

## Los 10 diseños

Nota de 1 a 10 puesta por mí, a criterio; no está medida.

| # | Nombre | Idea | Lo propio | A favor | En contra | Trabajo | Nota |
|---|--------|------|-----------|---------|-----------|---------|------|
| 01 | Arena del Eclipse | Lado del Sol y lado de la Luna, anillo central y río | El eclipse (ver abajo) | Es la identidad de «Eclipse Arena»; muchas rotaciones | El más exigente en luz y puertas | Alto | 9,5 |
| 02 | Los Cuatro Reinos | Cuatro junglas redondas: Lorencia, Devias, Atlans, Tarkan | Cada reino da un don distinto | Se aprende en una partida | Poca sorpresa; mucho arte | Alto | 7,5 |
| 03 | Anillos de Lost Tower | Fortaleza en círculos con puertas | Puertas que rotan | Emboscadas y defensa | Laberinto para nuevos; difícil para bots | Medio | 7 |
| 04 | Puentes de Atlans | Un lago parte el mapa; se cruza por 5 puentes | Marea que hunde dos puentes | Muy claro; buenas peleas | Los puentes se atascan y favorecen las áreas | Medio | 7 |
| 05 | El Reloj de Kanturu | Carriles exteriores en arco, anillo y radios | El anillo «gira»: abre radios distintos | Rotaciones rápidas | Carriles laterales muy largos o muy cortos según el ajuste | Medio | 7,5 |
| 06 | Dos Sendas de Devias | 2 carriles anchos y jungla grande | Santuarios laterales | Partidas de unos 18 min | Cambia oleadas, bots y roles | Alto | 6,5 |
| 07 | Islas de Icarus | Campamentos en islas unidas por puentes | Puentes que caen y vuelven | El más vistoso | Caídas y atascos; alas y monturas confunden | Alto | 7 |
| 08 | El Asedio | Jungla en cuadrícula, bases amuralladas | Portones que se rompen | Legible; épico al final | Cuadrícula monótona | Medio | 7 |
| 09 | Cañones de Tarkan | Carriles en S y cañones | Tormenta de arena que tapa la vista | Muchas emboscadas | Cañones angostos: atascos | Medio | 7,5 |
| 10 | La Telaraña de Raklion | Radios y anillos desde el jefe central | Telarañas que frenan | Objetivo central fuerte | Demasiados caminos: nadie se encuentra | Medio | 6,5 |

## Mi recomendación: 01, Arena del Eclipse

Con dos préstamos: los portones del 08 en las bases y los arbustos en las bocas de jungla del 09.

### El extra: **el Eclipse**

Cada 6 minutos (primero en el 6:00), con aviso 30 segundos antes:

- El cielo se oscurece 75 segundos. Se ve menos lejos; brillan los ojos de los monstruos y las runas del piso.
- **El mapa cambia:** se abren las puertas selladas (atajos nuevos por la jungla) y se hunde el paso central del río.
- En el altar central despierta el **Devorador del Sol**, un jefe que cambia según quién lo pelea.
- El equipo que lo mata gana la **Corona del Eclipse** hasta el próximo: sus minions salen de sombra (más fuertes)
  y una vez puede cerrar las puertas al rival durante 10 segundos.
- El que va perdiendo tiene una ocasión real de remontar, sin regalar la partida: hay que pelear en el centro.
- A partir del minuto 24 el eclipse no termina hasta que alguien tome la Corona: obliga a cerrar la partida.

Es posible con lo que hay: el servidor ya sabe abrir y cerrar paredes en plena partida (lo usan Blood Castle y Castle Siege).

## Fases

| Fase | Qué se hace | Qué ves al terminar |
|------|-------------|---------------------|
| 0 | Elegir diseño y ajustar el plano contigo | Plano final |
| 1 | Copia del mapa (mapa nuevo aparte): paredes, carriles, torretas, campamentos | Se juega «en gris»; medimos distancias y bots |
| 2 | Terreno propio: alturas, pisos, mezcla de texturas, luz | El mapa ya se ve como el diseño |
| 3 | Objetos: muros de Lost Tower, ruinas, braseros, estatuas; modificar texturas | Acabado y capturas por zona |
| 4 | Jungla: monstruos, niveles, premios y tiempos | Jungla completa |
| 5 | El Eclipse y el Devorador del Sol | El extra funcionando |
| 6 | Partidas con bots, grabadas, y ajustes; minimapa | Publicar cuando lo apruebes |

Costo en dinero: ninguno. Nada se publica ni se reinicia sin tu permiso.

## Lo que no prometo
Superar el arte de League of Legends con un motor de 2003 no es realista. Lo que sí puedo apuntar a hacer mejor para este juego
es la claridad y un evento de mapa que cambia la partida. La nota «100» la pones tú al verlo jugando.

## Avance (2026-12-28): elegido el 01

Copia en `docs/mapa100/eclipse/` (`plano.png`, `MobaWalkMask.att`, `MobaLayout.json`, `medidas.txt`), generada con
`python tools/mapa100/eclipse.py`. El juego no lee estos archivos todavía.

**Jugable en gris (programado, sin probar en el juego).** Interruptor: la variable `MOBA_MAPA=eclipse` al arrancar el
servidor **y** el cliente (`MobaMapVariant.cs` / `.h`); sin ella todo sigue como antes. Datos del cliente en
`Data\World200\Eclipse` (`python tools/mapa100/eclipse.py docs/mapa100/eclipse ../mu-main/src/bin/Data`).
Pruebas: `MobaEclipseMapTest` con la variable puesta (2 correctas); las 529 del MOBA actual siguen correctas.
Ojo: con el servidor en `eclipse`, los clientes publicados verían el mapa viejo con muros nuevos: probar solo sin gente.
En gris quedan sin poner: objetos, árboles, jefes de jungla, Selupan, arbustos y puertas.

## Siguiente: MOBA 2.0 como mapa 201, a la vez que el 200 (decidido por el usuario el 2026-12-28)

El 200 (actual) no debe cambiar; el 201 (Eclipse) convive con él y por ahora solo entran los GM. Reemplaza al
interruptor `MOBA_MAPA` (quitarlo al terminar).

**Guardado antes de empezar:** marca git `moba-mapa200-antes-del-201` en `openmu-aram` y `mu-main`; base en
`openmu_20261228_2249.dump` (también en `E:\Respaldos MU MOBA`). Para volver: compilar desde la marca.

Pasos:
1. Antes de tocar código, prueba que guarde la geometría del 200 (torretas, inhibidores, carriles, Nexos, tiendas,
   campamentos, fuentes, tótems) para compararla al final: debe quedar idéntica.
2. Geometría por mapa: `MobaLayout` pasa a instancia (`MobaLayout.Of(map)`); así el compilador marca cada uso (unos 126).
   Igual para `MobaJungle.Spots`, `MobaFountains` y `MobaMapVariant` (16 usos).
3. Reconocer 200 y 201 como arena (unos 35 sitios con `ArenaMapNumber`) y `GameMapTerrain` según el número.
4. Crear el 201. Sin decidir: definición en memoria (copia de la del 200, sin tocar la base) o fila nueva en la base.
   Revisar antes `MobaCloneFactory.cs` ~l.183 y que nunca se guarde un personaje con un mapa que no esté en la base.
5. Comando de GM para entrar y armar partida en el 201.
6. Cliente: al recibir el mapa 201, usar `WorldActive` 200 con la bandera Eclipse (un solo sitio); las tablas de
   fuentes, tótems y aura pasan a leerse al cargar el mapa, no al arrancar.
7. Comparar con la prueba del paso 1, correr las 529 del MOBA, subir y preguntar antes de reiniciar.

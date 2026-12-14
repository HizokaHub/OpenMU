# MU normal: temporadas (contenido nuevo cada 6 meses)

> **Estado: diseño. Nada implementado.** Decidido el 2026-12-13 (endgame, punto 1: A y C, en [mu-normal-mapa-de-temas.md](mu-normal-mapa-de-temas.md) §57): traer lo de las seasons posteriores a la 6, repartido en «temporadas» propias cada 6 meses, cada una con un objetivo nuevo (set nuevo que farmear, joyas, mapas, sistemas).

## 1. Lo que el servidor ya tiene (base local, sin probar en juego)

- 7 clases (con Summoner y Rage Fighter).
- Opciones: excelente, suerte, adicional, ancient, **Harmony** (joya de Harmony, opciones amarillas), **sockets** (semillas y esferas), **opción 380** (joya Guardian, en PvP), alas.
- Mapas hasta Karutan (Season 6 Episodio 3).

Por lo tanto Harmony, sockets y la opción 380 no son contenido nuevo del código. **DECIDIDO (2026-12-13):** están abiertos desde el primer día, así que no sirven como novedad de temporada.

## 2. Qué trajo cada season después de la 6

Fuentes: muguides.pages.dev (páginas por season, S12 a S21, solo títulos de parches) y muonline.webzen.com. **S7 a S11 sin verificar en detalle.**

| Season | Clase | Mapas o zonas | Equipo | Sistemas |
|---|---|---|---|---|
| 7-8 (sin verificar) | — | Acheron | — | Elementos y Pentagrama; guerra de Arca; Muun |
| 9 (parcial) | — | Urk Mountain | — | mejoras de Muun; jefe Lord Silvester |
| 10 (parcial) | Grow Lancer | Nars | Bloodangel | **Ruud** y su tienda |
| 11 (parcial) | — | — | — | Pentagramas rehechos; registro de caza |
| 12 | — | Nixies Lake, Deep Dungeon | 3.ª armadura «mastery» | **4.ª clase**, Jewel Bingo, Maze of Dimensions |
| 13 | — | Swamp of Darkness | 4.ª armadura, **alas 4** | aretes |
| 14 | Rune Wizard | Cubera Mine, Atlans Abyss | 5.ª armadura | sistema Guardian |
| 15 | Slayer | Scorched Canyon, Crimson Icarus | 6.ª armadura | alas 4 ampliadas; collar de sockets |
| 16 | Gun Crusher | Temple of Arnil, Gray Aida | 7.ª armadura | Elementos y Harmony renovados; monturas |
| 17 | Kundun Mephis, Lemuria | Kethotum (2), Kanturu subterráneo | 8.ª armadura | — |
| 18 | Illusion Knight | Ignis Volcano, Bloody Tarkan | 9.ª armadura | artefactos, 4.ª capa |
| 19 | — | Tormenta Island, Twisted Karutan | 10.ª armadura, **alas 5** | **5.ª clase**, árbol de habilidad |
| 20 | Alchemist | Kardamahal, Swamp of Doom | equipo Legendario | gremios mejorados |
| 21 | Crusader | Aquila's Temple, Forgotten Raklion | 2.º Legendario | ajustes de stats y sockets |

## 3. De dónde salen los modelos

Cliente S21 local (`OneDrive\Desktop\RadicaL\Nexus MU Online`, ≈3,2 GB de datos). `tools/bmd_convert.py` ya convierte sus modelos (BMD v15) y hay contenido importado (monstruos, Rush; Rune Wizard a medias en las ramas `rw/*`). **Sin probar:** importar un mapa completo y un set completo con todas sus clases.

## 4. Reglas propuestas para toda temporada (sin aprobar)

- Una temporada = 1 set nuevo por clase, 2 mapas, 1 jefe y **un solo sistema nuevo**.
- Se entra por **resets**, no por nivel 800 o más como en las seasons oficiales: el nivel máximo sigue en 400.
- El set nuevo es ≈10-15 % mejor que el anterior (número por simular); el anterior sirve como material para fabricarlo.
- Antes de publicar cada una: simular (`tools/mu_sim`).

## 5. Cómo repartirlo

**DECIDIDO (2026-12-13): A, paquetes propios.** La tabla de temporadas es el punto de partida; se ajusta al probar la importación. **DECIDIDO (2026-12-13):** reglas del §4 aprobadas (incluida: los sets ancient suben a la base del set nuevo para seguir valiendo ≈+10 %). **Las clases nuevas no tienen fecha**: cada una sale cuando esté lista; la columna «Clase» de la tabla es solo orientativa.

- **A (recomendada), por paquetes propios:** cada temporada toma de cualquier season lo que mejor calce con la regla de arriba.

| Temporada | Mes | Set | Mapas | Sistema nuevo | Clase |
|---|---|---|---|---|---|
| 1 | 6 | Bloodangel | Nars, Swamp of Darkness | Ruud y su tienda | Rune Wizard |
| 2 | 12 | 3.ª mastery | Acheron, Deep Dungeon | Elementos y Pentagrama | Grow Lancer |
| 3 | 18 | 4.ª mastery y alas 4 | Scorched Canyon, Crimson Icarus | aretes y Guardian | Slayer |
| 4 | 24 | 5.ª mastery | Gray Aida, Kethotum | artefactos | Gun Crusher |

- **B, en el orden oficial:** temporada 1 = seasons 7-8, temporada 2 = 9-10, etc. Menos que diseñar, pero algunas temporadas quedan sin set o sin mapa.
- **C, temporadas chicas:** solo set y mapas cada 6 meses, y un sistema nuevo una vez al año. La mitad del trabajo.

## 6. Pendiente

- Verificar S7 a S11.
- Probar la importación de **un** set y **un** mapa antes de comprometer fechas: de eso depende cuánto cabe en 6 meses.
- Cuándo llegan las clases nuevas (cada una es la pieza más cara: skills, efectos, balance).

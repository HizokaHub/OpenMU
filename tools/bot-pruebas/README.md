# Bot de pruebas del MOBA (piloto)

Maneja el cliente `Main.exe` como una persona (lanzar, capturar, clic, teclas, chat) y lee el log del servidor. Todo local y gratis.
Sirve para repetir pruebas de la interfaz (tienda, HUD, menus) despues de cada cambio y para dejarle capturas a quien revisa.

## Primero: bots del servidor (sin ratón, sin chat, sin cliente)
Para probar combate, buffs, grupo y daño usar `bots.py`, no el piloto: el servidor crea bots copiando personajes de `testgm` y los maneja por órdenes (`MuNormal/TestBotControl.cs`). El usuario puede usar el PC y mirar en el MU mientras tanto.

```
python -I bots.py "crear a testgmDl 0 180 125" "crear b testgmDk junto a" "grupo a b" "usar a 65 b 3 6000" "salir a" "usar a 65 b" "fuera todos"
```
Órdenes (un bot se llama con 1 a 6 letras; el objetivo es otro bot o un GM conectado):

| Orden | Qué hace |
|---|---|
| `crear <bot> <personaje de testgm> <mapa x y \| junto nombre>` | entra el bot |
| `mover <bot> …`, `caminar <bot> x y` | teletransporte o caminata corta |
| `grupo <bot> <otro>`, `salir <bot>`, `fuera <bot\|todos>` | party y salida |
| `skills <bot>`, `estado [nombres]`, `curar <nombre>`, `esperar ms` | consulta y preparación |
| `usar <bot> <habilidad> <objetivo> [veces] [ms]` | lanza como el cliente (incluye Dark Side y áreas) |
| `golpe <bot> <objetivo> [veces] [ms]` | golpe básico |
| `secuencia <bot> <objetivo> <ms> <hab> <hab> …` | varias seguidas (combo) |
| `cuervo <bot> <objetivo> [segundos]` | manda el Dark Raven a atacar |
| `gremio <bot> <maestro>`, `salirgremio <bot>` | pide entrar al gremio (un GM contesta en su ventana) y lo deja |
| `jefe <bot>` | entra a la sala de jefe abierta; con objetivo `monstruo` en `usar`/`golpe` se le pega |
| `invocacion <bot>` | dónde está y cuánta vida tiene la invocación |
| `pelea <botA> <hab> <botB> <hab> [s]` | duelo entre dos bots |

Para Rage Fighter y Summoner hay que prestar `testgm2Rf`/`testgm2Sum` a la cuenta `testgm` en la base y devolverlos al terminar. El mapa 0 (185-188,125) es un lugar libre; en una casilla bloqueada el bot aparece lejos (revisar su posición con `estado`).

El piloto (ratón y teclado) queda solo para mirar la interfaz.

## Entrar al juego (piloto)
1. `python -I piloto.py entrar 880 ""` (Dk 320, Dw 515, Elf 700, Dl 880, Mg 1070).
2. Si la clave ya viene escrita («Remember Password»), solo Enter: escribir encima la rechaza (el piloto ya lo detecta).
3. Si la caja de chat está abierta, no usar `chat` (el Enter la cierra): `escribir` y `tecla enter`.

## Antes de usarlo
- El servidor debe estar arriba (`tools\iniciar-todo.ps1 -Estado`).
- **No toques el raton ni el teclado mientras corre**: el bot los controla. Mover el raton a una esquina de la pantalla lo aborta.
- Solo un `Main.exe` a la vez; el bot nunca mata procesos (`cerrar` pide el cierre a la ventana).
- Cuenta de prueba: copia `cuenta.local.json.ejemplo` a `cuenta.local.json` (no se sube a git) con una cuenta GM de prueba.
- En Git Bash exporta `MSYS_NO_PATHCONV=1` antes de enviar comandos con `/` (si no, `/moba` se convierte en una ruta de Windows).

## Comandos (`python -I piloto.py ...`)
`lanzar`, `foto <nombre>`, `clic X Y [derecho]`, `mover X Y`, `escribir "texto"`, `tecla enter`, `chat "/moba"`, `login`, `log [N]`, `estado`, `cerrar`.
Las órdenes de chat que empiezan con `/` se mandan desde PowerShell: Git Bash las convierte en rutas (`C:/Program Files/Git/...`) y salen como chat (o usar `MSYS_NO_PATHCONV=1`).
Las coordenadas son las de la captura (ventana de 1366x768). Las capturas quedan en `capturas/` (ignoradas por git).

## Recorrido conocido (ventana de 1366x768, cuenta GM `testgmDw`)
1. `lanzar` -> clic (503,301) "Valhalla" -> clic (680,301) "Valhalla-1" -> `login` -> clic OK (693,563).
2. Personaje: clic (515,520) y "Connect" (1262,697) -> a Lorencia.
3. `chat "/moba"` -> arena. Herrero: clic (625,262). Pestañas: PARA TI (84,78), CONSUM (214,78), ARMAS (349,78), SETS T1 (482,78), SETS T2 (615,78), SETS T3 (745,78), MASCOTAS (878,78).
4. `chat "/mobaoro 50000"`; seleccionar un item de la rejilla; COMPRAR (830,541), Vender (830,585), Deshacer (830,626).

## Limites
- Depende de coordenadas: si cambia el diseno del panel hay que reajustarlas.
- Las pulsaciones y los clics necesitan una pausa (el juego no ve las instantaneas); ya esta en `piloto.py`.
- No oye la musica ni juzga el sonido.

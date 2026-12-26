# MU normal: duelos en vivo entre bots (25/12/2026)

Bots de cada clase, con el mismo equipo por nivel, se pelean en tiempo real con la lógica del juego. La tabla de daño entre jugadores (`MuNormalDuelTable.Default`) sale de estos duelos. No toca el servidor encendido.

```powershell
cd C:\Users\aruiz\Proyectos\openmu-aram\tools\mu_medicion; dotnet run -c Release -- vivo 32
```

Se pueden pedir niveles sueltos (`vivo 32 0:300 10:400`). Deja cada duelo en `duelos_vivo.csv`.

## Resultado actual: victorias por clase (%)

Meta: ninguna gana más de 60 y el duelo dura 17 s o más. 672 duelos por nivel. Los niveles con * no se usaron para ajustar.

| Resets | Nivel | Dw | Dk | Elf | Mg | Dl | Sum | Rf | Duelo |
|---|---|---|---|---|---|---|---|---|---|
| 0 | 50 | 46 | 56 | 51 | 56 | 52 | 46 | 43 | 19 s |
| 0 | 100 * | 52 | 59 | 51 | 49 | 51 | 45 | 43 | 19 s |
| 0 | 150 | 50 | 51 | 41 | 47 | 56 | 48 | 56 | 19 s |
| 0 | 200 | 47 | 53 | 50 | 41 | 55 | 53 | 51 | 19 s |
| 0 | 250 * | 48 | 54 | 40 | 51 | 58 | 49 | 49 | 19 s |
| 0 | 300 | 58 | 49 | 53 | 49 | 44 | 47 | 49 | 19 s |
| 0 | 350 * | 52 | 45 | 51 | 52 | 44 | 56 | 52 | 19 s |
| 0 | 400 | 50 | 60 | 48 | 43 | 49 | 49 | 49 | 19 s |
| 1 | 400 * | 54 | 54 | 48 | 47 | 50 | 51 | 46 | 19 s |
| 2 | 400 | 51 | 55 | 45 | 47 | 55 | 51 | 46 | 19 s |
| 5 | 400 * | 49 | 52 | 47 | 51 | 53 | 45 | 52 | 18 s |
| 10 | 400 | 53 | 50 | 47 | 47 | 50 | 52 | 51 | 19 s |
| 25 | 400 * | 50 | 56 | 46 | 51 | 45 | 51 | 52 | 19 s |
| 50 | 400 | 46 | 52 | 55 | 54 | 51 | 41 | 50 | 19 s |
| 90 | 400 * | 54 | 49 | 47 | 48 | 50 | 50 | 53 | 18 s |
| 132 | 400 | 53 | 57 | 51 | 48 | 46 | 45 | 51 | 18 s |

Es el total de cada clase contra las otras seis. En un cruce suelto puede haber más diferencia.

## Actualización del 25/12 (noche): equipo de la simulación y un solo golpe

La tabla de arriba es la anterior. La actual se ajustó con el equipo que consigue un jugador (`tools/mu_sim/equipo.py`), todos los buffs propios en todo nivel, DK con combo y Summoner con maldiciones. 18 niveles, 128 duelos por cruce: cada clase gana entre 40 y 62 %, duelos de 17 a 19 s, 6 cruces de 378 pasan de 70 %. Con el set +15 (`EQUIPO15=1`) en 132 resets no queda parejo: Dk 28 %, Dl 72 %, Rf 64 %.

## Corrección para equipo +15 (25/12)

Además de la tabla, `MuNormalDuelTable.TopGear` corrige cada cruce según cuánto sube el equipo de los dos entre +4 y +15 (promedio de armadura y arma). Vale desde 70 resets, con una fila por 70, 80, 90 y 132. Con todo +15 cada clase gana 43-58 % entre 60 y 132 resets (110 resets: 45-55 %). Ajustar: `EQUIPO15=1 mu_medicion vivo-ajustar-equipo 64 6 <reset:nivel>` por cada fila.

## Duelos por equipos (25/12)

`mu_medicion equipos <duelos> [reset:nivel] [--sin-compartir] [--tamanos 2,3,4,5]`: todos los cruces de equipos de razas distintas, en party, pegando al enemigo con menos vida. % de victorias de los equipos que tienen la clase:

La primera medición estaba sesgada (a igual vida todos pegaban primero al Dw, o al Dk si no había); corregido: el primer objetivo va al azar. % de victorias con la clase en el equipo, 5v5:

| Buffs al compañero | Dw | Dk | Elf | Mg | Dl | Sum | Rf |
|---|---|---|---|---|---|---|---|
| full, completos | 98 | 63 | 58 | 31 | 18 | 39 | 44 |
| full, a la mitad | 85 | 67 | 58 | 33 | 25 | 39 | 44 |
| full, sin compartir | 61 | 69 | 43 | 51 | 41 | 41 | 44 |
| 8 resets, completos | 67 | 98 | 53 | 27 | 22 | 47 | 36 |
| 8 resets, a la mitad | 62 | 97 | 46 | 28 | 33 | 44 | 40 |
| 8 resets, sin compartir | 57 | 79 | 42 | 43 | 46 | 34 | 49 |

### 26/12: ayuda propia de cada clase al equipo

Cada clase da a sus compañeros un valor fijo (el que lanza conserva el suyo completo): Soul Barrier 8 % (Dw), Swell Life 9 % (Dk), daño y defensa de la Elfa 10 %, vida 11 % y bloqueo 10 % (Rf), daño crítico 12 % (Dl), Reflection 12 % (Sum) y el aura del Mg (+11 % de daño a la party a 15 casillas, sin habilidad ni icono). `AllyBuffFactor` (1,0) multiplica todos. Valen también contra monstruos. Además, en MU normal: Electric Spike ya no quita vida a la party, y las áreas no golpean a la party ni al propio bando en guerra de guilds (en un duelo entre dos de la party sí).

El Dl juega con Fire Burst (decisión del usuario: Electric Spike es lento y no lo usarían; la herramienta se lo daba también en el 1v1).

| 26/12, Dl con Fire Burst | Dw | Dk | Elf | Mg | Dl | Sum | Rf |
|---|---|---|---|---|---|---|---|
| full, 5v5 | 43 | 78 | 68 | 40 | 40 | 39 | 42 |
| full, 3v3 | 47 | 75 | 61 | 39 | 44 | 45 | 39 |
| 8 resets, 5v5 | 38 | 84 | 74 | 38 | 40 | 39 | 37 |
| 8 resets, 3v3 | 35 | 84 | 64 | 39 | 47 | 41 | 39 |

- Muertes causadas por un compañero: 0 %.
- **1v1 reajustado (26/12):** solo los factores del Dl como atacante, filas desde 301 y las cuatro filas +15, con `mu_medicion vivo-ajustar-clase Dl <duelos> <vueltas> reset:nivel ...` (con `EQUIPO15=1` ajusta `TopGear`). Ahora el Dl gana 45-58 % en 18 niveles (todas las clases 39-61 %, duelos de 17-19 s). Con +15: 70-90 resets 47-56 %, 132:400 39-51 % y 60:400 38-42 % (esa fila queda bajo la primera de `TopGear`).
- Equipos 5v5 tras el reajuste: full Dw 46, Dk 76, Elf 62, Mg 37, Dl 47, Sum 43, Rf 39; 8 resets Dw 26, Dk 82, Elf 72, Mg 36, Dl 50, Sum 42, Rf 41.
- No se ajustó el Dk en equipo (decisión del usuario).
- Algunos duelos se pierden por «Collection was modified» (0-0,2 % en esta corrida; sin investigar).

## Cómo ajustar de nuevo

```powershell
cd C:\Users\aruiz\Proyectos\openmu-aram\tools\mu_medicion; dotnet run -c Release -- vivo-ajustar 24 4
```

Parte de `duel_table_vivo.txt` (si no existe, de la tabla del juego) y deja la tabla medida en cada vuelta en `duel_table_vivo_medida{vuelta}.txt`. La mejor se copia a `MuNormalDuelTable.Default` y se comprueba con `vivo`.

**Usar 4 a 6 vueltas por proceso.** En las dos corridas largas (10 y 12 vueltas) la medición se descontroló desde la vuelta 9: la memoria del proceso crece con cada vuelta (llegó a 20 GB) y los duelos pasan de 17 s a 8-14 s. No se investigó la causa.

## Cambios que acompañan a la tabla

- MU normal no pide energía para aprender ni usar habilidades (`MuNormalSkillEnergy`, y en el cliente `World/MuNormal/SkillEnergy`).
- Las habilidades de área que pegaban varias veces (Evil Spirit, Flame, Twister, Triple Shot) reparten el mismo daño total entre sus golpes.
- Chain Lightning queda como estaba (tres golpes); la diferencia se corrige con la tabla.
- El bot Dark Knight hace combo desde progreso 220, en la mitad de las rondas.

## Supuestos

1,2 ataques por segundo, sin moverse, maná y AG siempre llenos, poción del 1 % por segundo, y los buffs puestos sin revisar sus requisitos.

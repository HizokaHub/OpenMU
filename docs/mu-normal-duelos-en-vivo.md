# MU normal: duelos en vivo entre bots (24/12/2026)

Bots de cada clase, con el mismo equipo por nivel, se pelean en tiempo real con la lógica del juego: 21 cruces × 9 niveles × 60 duelos = 11.340 duelos en 1,6 minutos (4.000 a la vez, procesador 30 %, 3,2 GB, 1,21 ataques por segundo de una meta de 1,2). No toca el servidor encendido.

```powershell
cd C:\Users\aruiz\Proyectos\openmu-aram\tools\mu_medicion; dotnet run -c Release -- vivo 60 --a-la-vez 4000
```

Se pueden pedir niveles sueltos (`vivo 60 0:300 10:400`). Deja cada duelo en `duelos_vivo.csv`.

## Victorias por clase (%) con la tabla de ajuste actual

Meta: ninguna gana más de 60.

| Resets | Nivel | Dw | Dk | Elf | Mg | Dl | Sum | Rf |
|---|---|---|---|---|---|---|---|---|
| 0 | 50 | 38 | 32 | 33 | 27 | 57 | 93 | 70 |
| 0 | 150 | 38 | 34 | 39 | 43 | 75 | 42 | 79 |
| 0 | 200 | 37 | 35 | 39 | 39 | 62 | 100 | 38 |
| 0 | 300 | 41 | 12 | 40 | 44 | 66 | 100 | 47 |
| 0 | 400 | 54 | 13 | 60 | 59 | 79 | 26 | 60 |
| 2 | 400 | 58 | 19 | 53 | 57 | 76 | 34 | 54 |
| 10 | 400 | 58 | 18 | 50 | 53 | 66 | 41 | 64 |
| 50 | 400 | 53 | 26 | 57 | 60 | 70 | 36 | 48 |
| 132 | 400 | 54 | 33 | 51 | 45 | 70 | 40 | 57 |

Los duelos duran 16-17 s de mediana (meta: 17 o más) y ninguno quedó sin ganador.

## Lo que difiere de la simulación

- **Summoner, niveles 200-300:** gana 100 % y mata en 8 s. Con un solo rival, los tres golpes de Chain Lightning le caen a él (100 + 70 + 50 %); la simulación contaba uno.
- **Summoner, nivel 50:** gana 93 %.
- **Dark Lord:** gana 57-79 %.
- **Dark Knight:** gana 12-35 %. Los bots no hacen combo, y la simulación lo contaba (+12 % desde progreso 300).
- Los duelos casi no tienen azar: una diferencia de 5-10 % en daño ya da vuelta un cruce.

## Requisitos de habilidades

La simulación no los revisaba. El Dark Lord necesita poner energía (150) para usar Electric Spike, y la Summoner no puede usar Weakness ni Innovation en varios niveles (piden 663 y 912 de energía).

## Supuestos que quedan

1,2 ataques por segundo, sin moverse, sin combo, maná y AG siempre llenos, poción del 1 % por segundo, y los buffs puestos sin revisar sus requisitos.

# Diseño de la progresión de resets (MuMoba, MU normal)

> **Estado: borrador de diseño. NADA de esto está implementado.** No se ha cambiado ni la lógica ni la configuración del juego. Los puntos por reset todavía no están decididos.
> Fecha: 2026-12-11. Servidor: OpenMU S6 (fork `openmu-aram`, rama `moba/f10-balance`).
> Los números marcados como *estimación* salen de fórmulas del servidor y de una simulación propia, no de una medición en el juego.

---

## 1. Reglas definidas

| Regla | Valor |
|---|---|
| Nivel máximo | 400 |
| Qué pasa al llegar a 400 | Se hace reset y se vuelve a nivel 1 |
| Máximo de resets | 1.000 |
| Después de 1.000 | Grand Resets (todavía no se implementan; ver §3.5) |
| Meta | 1.000 resets en ~6 meses jugando 8 h diarias (~1.440 h) |
| AFK | Se permite subir de nivel en AFK, pero hay que cambiar de mapa cada cierto tiempo (no puede ser 100 % AFK) |

### 1.1 Tiempo por reset

El primer reset tarda ~1 h y cada reset tarda un poco más, porque el personaje es cada vez más fuerte:

```
tiempo(r) = 1 h + 0,00088 h × (r − 1)
```

| Reset nº | Tiempo por reset |
|---:|---:|
| 1 | 1 h 00 min |
| 100 | 1 h 05 min |
| 250 | 1 h 13 min |
| 500 | 1 h 26 min |
| 750 | 1 h 40 min |
| 1.000 | 1 h 53 min |
| **Total (1.000 resets)** | **≈ 1.440 h = 180 días a 8 h/día** |

Si todos los resets tardaran 1 h fija, el total sería ~1.000 h ≈ 4 meses.

Comprobación: 1.000 h + 0,00088 × (0 + 1 + … + 999) = 1.000 + 0,00088 × 499.500 ≈ 1.439,6 h. ✔

### 1.2 Riesgo AFK

Un jugador que deja el personaje en AFK 16 h al día llegaría a los 1.000 resets en ~3 meses (1.440 h ÷ 16 h = 90 días) en vez de 6.
Medidas posibles: reducir la EXP mientras está AFK y/o limitar los resets por día. Ver §3.5 para lo que existe hoy en el código.

---

## 2. Cálculo de stats

### 2.1 Puntos por reset con las reglas actuales (5 puntos por nivel)

- Clase normal: 5 puntos por nivel × 399 subidas = **1.995 puntos por reset**.
- Tope por stat: 65.500 (Fuerza, Agilidad, Vitalidad, Energía; Comando en el DL).
- Full con 4 stats: 4 × 65.500 = **262.000 puntos** → full en el reset **132** (262.000 ÷ 1.995 = 131,3).
- Build útil de 3 stats: 196.500 puntos → reset ~**99**.
- MG y DL con 7 puntos por nivel (como en el MU original): 7 × 399 = **2.793 por reset**.
  - MG (4 stats, 262.000): full en el reset **94**.
  - DL (5 stats, 327.500): full en el reset **118**.
- **Problema:** con 5 puntos por nivel el personaje queda full al ~13 % del camino. Los ~870 resets restantes no dan stats.

### 2.2 Opciones en evaluación (sin decidir)

| Opción | Puntos por reset | Puntos por nivel | Full (4 stats) en el reset |
|---|---:|---:|---:|
| Actual | 1.995 | 5 | 132 |
| 2 por nivel | 798 | 2 | 329 |
| **A: 1 por nivel** | 399 | 1 | **657** (build de 3 stats: 493) |
| Proporcional | 262 | ~0,66 | 1.000 |
| **B: 0 por nivel + 262 por reset** | 262 | 0 | **1.000** exacto |

- **Opción A:** 1 punto por nivel. Full cerca del reset 657; los últimos ~340 resets se premian con otras cosas (ítems, alas, % de daño, etc.).
- **Opción B:** 0 puntos por nivel y 262 puntos entregados de una vez en cada reset. Full justo en el reset 1.000.

Puntos de partida por clase con cada opción (4 stats = 262.000; DL con 5 stats = 327.500):

| Clase | Stats a llenar | Total | Opción A (399/reset) full en | Opción B full en 1.000 resets requiere |
|---|---:|---:|---:|---:|
| DW, DK, Elf, Summoner, RF, MG | 4 | 262.000 | reset 657 | 262 por reset |
| Dark Lord | 5 | 327.500 | reset 821 | 328 por reset (necesita valor propio de la clase) |

> Nota: con la Opción A los puntos de nivel sirven mientras se sube; con la Opción B el jugador no recibe puntos al subir de nivel, solo al resetear. Eso cambia la sensación de "subir de nivel" y hay que decidirlo.

---

## 3. Estado actual en el código

Todas las rutas son relativas a `openmu-aram/`. Los valores de la base de datos se leyeron de la BD `openmu` el 2026-12-11.

### 3.1 Cómo funciona hoy el reset

El sistema **existe**, pero está **desactivado**: el plug-in `ResetFeaturePlugIn` (GUID `6A9D585D-79D7-4674-B6EA-7E87392FA501`) es `IDisabledByDefault` y está con `IsActive = false` en la BD. El reset por stats (`StatResetFeaturePlugIn`) también está desactivado. Mientras `ResetFeaturePlugIn` esté desactivado, `/reset` y el NPC responden "reset no habilitado".

| Pieza | Archivo |
|---|---|
| Acción del reset (validaciones, costos, aplica el reset) | `src/GameLogic/Resets/ResetCharacterAction.cs` |
| Configuración (parámetros) | `src/GameLogic/Resets/ResetConfiguration.cs` |
| Plug-in de la función (activar/desactivar, config) | `src/GameLogic/Resets/ResetFeaturePlugIn.cs:16` |
| Cálculo de costo y puntos | `src/GameLogic/Resets/ResetProgressionCalculator.cs` |
| Resultado del cálculo | `src/GameLogic/Resets/ResetProgression.cs` |
| Comando de chat `/reset` | `src/GameLogic/Resets/ResetChatCommandPlugIn.cs:21` |
| Comando de chat `/resetinfo` | `src/GameLogic/Resets/ResetInfoChatCommandPlugIn.cs:21` |
| Comando de chat `/resetstats` | `src/GameLogic/Resets/ResetStatsChatCommandPlugIn.cs:20` |
| NPC de reset (número 371) | `src/GameLogic/Resets/ResetCharacterNpcPlugin.cs:23` |
| Contador de resets del personaje | atributo `Stats.Resets` — `src/GameLogic/Attributes/Stats.cs:148` |
| Puntos por reset por clase (sobrescribe la config) | atributo `Stats.PointsPerReset` — `src/GameLogic/Attributes/Stats.cs:1556` |

Flujo de `ResetCharacterAction.ResetCharacterAsync` (`ResetCharacterAction.cs`):

1. Comprueba que el plug-in esté activo y que el personaje esté en el mundo.
2. `ResetProgressionCalculator.Calculate(...)` (línea 65) calcula zen, ítems y puntos.
3. Exige `Level >= RequiredLevel` (línea 67).
4. Exige `NextResetCount <= ResetLimit` si `ResetLimit > 0` (línea 73).
5. Cobra zen e ítems (`TryConsumeResetCostsAsync`).
6. Aplica el reset (líneas 84-87): `Stats.Resets` +1, `Stats.Level = LevelAfterReset`, `Experience = 0`, y `UpdateStats` (línea 180).
7. Teletransporta al mapa de inicio (`MoveHome`) y/o saca a la selección de personaje (`LogOut`).

Parámetros (`ResetConfiguration.cs`) y valor guardado hoy (son los valores por defecto):

| Parámetro | Línea | Valor hoy | Qué hace |
|---|---:|---|---|
| `ResetLimit` | 19 | `null` (sin límite) | Máximo de resets. Es un tope total; **no hay tope diario** |
| `RequiredLevel` | 25 | 400 | Nivel mínimo para resetear |
| `LevelAfterReset` | 31 | **10** | Nivel después del reset (el diseño pide **1**) |
| `RequiredMoney` | 37 | 1 | Zen base del reset |
| `MultiplyRequiredMoneyByResetCount` | 44 | true | Zen × nº de reset (el reset N cuesta N zen: casi gratis) |
| `RequiredResetItem` | 50 | `null` | Ítem requerido |
| `ItemCostTiers` | 58 | vacío | Cantidad de ítems por tramo de resets |
| `ResetStats` | 64 | true | Si es `true`, **los stats vuelven al valor base** (no conserva los stats) |
| `PointsPerReset` | 72 | 1.500 | Puntos por reset (la clase puede sobrescribirlo con `Stats.PointsPerReset`) |
| `MultiplyPointsByResetCount` | 80 | true | Puntos × nº de reset (1.500 × N) |
| `ReplacePointsPerReset` | 86 | true | Si es `true`, **reemplaza** los puntos sin gastar por el total del reset |
| `PointsTiers` | 94 | vacío | Puntos por tramo de resets (`MinimumResetCount` → `PointsGranted`) |
| `MoveHome` | 100 | true | Teletransporta al mapa de inicio |
| `LogOut` | 106 | true | Saca a la selección de personaje |

Cómo se combinan los puntos (`ResetProgressionCalculator.cs`, `GetPointsForReset` / `GetTotalPointsAfterReset`) y `UpdateStats` (`ResetCharacterAction.cs:180-198`):

- `ResetStats = true`: los atributos que el jugador puede aumentar vuelven a su `BaseValue` de la clase (los stats ganados se pierden).
- `ReplacePointsPerReset = true`: `LevelUpPoints = TotalPointsAfterReset`. Con `PointsTiers` vacío, ese total es solo los puntos de este reset; con tramos, es la **suma acumulada** de todos los resets hasta el actual.
- `ReplacePointsPerReset = false`: `LevelUpPoints += PointsForReset` (conserva los puntos sin gastar y suma).
- Si hay un tramo en `PointsTiers` que aplica, se usa su `PointsGranted` y se ignoran `PointsPerReset` y `MultiplyPointsByResetCount`.
- `Stats.PointsPerReset` por clase vale 0 si no está configurado (entonces se usa `PointsPerReset` de la config). Ninguna clase lo tiene hoy.

### 3.2 Puntos por nivel de cada clase

Se definen al crear las clases en `src/Persistence/Initialization/CharacterClasses/` con `CreateStatAttributeDefinition(Stats.PointsPerLevelUp, N, false)`, y se leen al subir de nivel en `src/GameLogic/PlayerExperience.cs:229` (`LevelUpPoints += Attributes[Stats.PointsPerLevelUp]`). El valor real se lee de la BD (`config."StatAttributeDefinition"`), no de estos archivos, así que cambiarlo en la BD aplica a todos los personajes de inmediato.

| Puntos por nivel | Clases (valor en BD) | Archivo y línea |
|---:|---|---|
| 5 | Dark Wizard / Soul Master / Grand Master | `ClassDarkWizard.cs:37` |
| 5 | Dark Knight / Blade Knight / Blade Master | `ClassDarkKnight.cs:37` |
| 5 | Fairy Elf / Muse Elf / High Elf | `ClassFairyElf.cs:40` |
| 5 | Summoner / Bloody Summoner / Dimension Master | `ClassSummoner.cs:40` |
| 7 | Magic Gladiator / Duel Master | `ClassMagicGladiator.cs:40` |
| 7 | Dark Lord / Lord Emperor | `ClassDarkLord.cs:34` |
| 7 | Rage Fighter / Fist Master | `ClassRageFighter.cs:31` |

Además: árbol Master (`MasterPointsPerLevelUp`, 1 punto por nivel maestro, `CharacterClassInitialization.cs:181`), que no se usa mientras el personaje resetee al llegar a 400. Las quests también pueden dar `PointsPerLevelUp` (`QuestCompletionAction.cs:111`).

### 3.3 Tope de stats

- **No hay tope configurado.** `AttributeDefinition.MaximumValue` está vacío en la BD para `Base Strength`, `Base Agility`, `Base Vitality`, `Base Energy` y `Base Leadership`.
- El código que lo respetaría ya existe: `src/GameLogic/PlayerActions/Character/IncreaseStatsAction.cs:44-56` recorta el aumento si el atributo tiene `MaximumValue`. Hoy no actúa porque el valor es nulo.
- **Verificar antes de fijar 65.500:** hay que comprobar con qué ancho el cliente muestra y recibe cada stat (el protocolo clásico de MU usa 16 bits, es decir 65.535). No lo verifiqué en esta revisión.

### 3.4 Dónde está la EXP

| Qué | Dónde |
|---|---|
| Tabla de EXP acumulada por nivel (fórmula por defecto) | `src/GameLogic/GameContext.cs:27` (`DefaultExperienceFormula`); se construye en `GameContext.cs:91` y `:535` con `Configuration.ExperienceFormula` (campo `src/DataModel/Configuration/GameConfiguration.cs:96`) |
| Fórmula | nivel < 256: `10 × (L+8) × (L−1)²`; desde 256 se suma `1000 × (L−247) × (L−256)²` |
| EXP base de un monstruo | `src/GameLogic/AttackableExtensions.cs:746-770` (`CalculateBaseExperience`) |
| Aplicación de multiplicadores | `src/GameLogic/PlayerExperience.cs:79-92` |
| Subir de nivel / tope de nivel | `src/GameLogic/PlayerExperience.cs:197-240` |
| Multiplicador global | `GameConfiguration.ExperienceRate` (`GameConfiguration.cs:34`) × `GameServerDefinition.ExperienceRate` (`GameServerDefinition.cs:31`). Hoy ambos valen 1 |
| Multiplicador por mapa | `GameMapDefinition.ExpMultiplier` (`src/DataModel/Configuration/GameMapDefinition.cs:65`). Hoy 1 en todos los mapas |
| Multiplicadores del jugador | atributos `Stats.ExperienceRate` y `Stats.BonusExperienceRate` (`Stats.cs:112`, `:128`) |
| Gancho para modificar la EXP de cada kill | `IExperienceCalculationPlugIn` (`src/GameLogic/PlugIns/IExperienceCalculationPlugIn.cs`), llamado en `PlayerExperience.cs:87-92` |

Fórmula de EXP por kill (`AttackableExtensions.cs:746`):

```
base = (mlvl + 25) × mlvl / 3
si nivelDelJugador > mlvl + 10:  base × (mlvl + 10) / nivelDelJugador
si mlvl >= 65:                   base + (mlvl − 64) × (mlvl / 4)
EXP final = base × 1,25 × ExperienceRate(global × servidor) × (Experience + Bonus del jugador) × ExpMultiplier del mapa
```

Hay un plug-in activo de Happy Hour (×1,5 durante 1 h a las 00:05, 06:05, 12:05 y 18:05) y el mismo gancho `IExperienceCalculationPlugIn` es el sitio natural para una curva por nivel y para el recorte AFK (ver §5).

### 3.5 Lo que NO existe hoy

- **Grand reset:** no hay nada en el código.
- **Tope diario de resets:** `ResetLimit` es solo un tope total.
- **Detección de AFK:** no hay un estado "AFK" del servidor para el MU normal. Lo más cercano es el Mu Helper (`src/GameLogic/MUHelper/MuHelper.cs`), el asistente de caza del cliente, cuyo estado sí conoce el servidor. Hay que decidir si "AFK" significa "Mu Helper activo" o "sin entrada del jugador por X minutos".
- **Registro de resets:** no hay historial (fecha/hora de cada reset). El contador es solo el atributo `Resets`.
- **Zen por kill:** `DefaultDropGenerator.cs:517` calcula el zen como `gainedExperience + 7`. Si `gainedExperience` incluye los multiplicadores, subir la EXP por 500 multiplica también el zen por 500. **Hay que verificarlo antes de subir la EXP**.

### 3.6 Datos existentes en la BD

- 78 personajes en `data."Character"`, **todos con 0 resets** (el atributo `Resets` máximo es 0).
- Por eso no hay resets reales que migrar. Sí hay stats ya repartidos (ver §4).

---

## 4. Qué cambiar para implementar cada opción

**Cambios comunes** (ambas opciones):

| Qué | Dónde | Valor |
|---|---|---|
| Activar el reset | Panel de administración (puerto 8080) → plug-ins → "Reset", o `config."PlugInConfiguration"` con GUID `6A9D585D-79D7-4674-B6EA-7E87392FA501` | `IsActive = true` |
| Límite de resets | `ResetConfiguration.ResetLimit` | 1000 |
| Nivel requerido | `RequiredLevel` | 400 (ya está) |
| Nivel tras el reset | `LevelAfterReset` | **1** (hoy 10) |
| Conservar los stats | `ResetStats` | **false** (con `true` los stats vuelven a la base) |
| Zen del reset | `RequiredMoney` / `MultiplyRequiredMoneyByResetCount` | a decidir (hoy N zen, casi gratis) |
| Tope por stat | `AttributeDefinition.MaximumValue` de `Base Strength/Agility/Vitality/Energy/Leadership` | 65.500 (tras verificar el ancho del cliente, §3.3). Puede ir en la BD o en la inicialización (`GameConfigurationInitializerBase.cs:265` copia `MaximumValue`) |
| Contador de resets | ya existe (`Stats.Resets`) | — |

Ninguno de estos cambios necesita recompilar el servidor: son valores de configuración en la BD / panel de administración. Para que una BD nueva nazca igual, hay que repetirlos en la inicialización (`src/Persistence/Initialization/`).

### 4.1 Opción A: 1 punto por nivel (full ~ reset 657)

| Qué | Dónde | Valor |
|---|---|---|
| Puntos por nivel | `config."StatAttributeDefinition"` de `Points per Level up` en las 18 clases (BD); y para BD nuevas `ClassDarkWizard.cs:37`, `ClassDarkKnight.cs:37`, `ClassFairyElf.cs:40`, `ClassSummoner.cs:40`, `ClassMagicGladiator.cs:40`, `ClassDarkLord.cs:34`, `ClassRageFighter.cs:31` | 1 en todas (hoy 5 y 7) |
| Puntos extra por reset | `PointsPerReset` | 0 (los 399 puntos del ciclo ya vienen de subir de nivel) |
| `ReplacePointsPerReset` | config del reset | **false** (con `true` se borran los puntos sin gastar al resetear) |
| `MultiplyPointsByResetCount` | config del reset | false |

- **Código:** ninguno. `PlayerExperience.cs:229` ya lee el valor de la clase.
- **Efecto:** 399 puntos por ciclo → full (4 stats) en el reset 657; Dark Lord (5 stats) en el 821.
- **Migración de personajes existentes:** no es obligatoria. Cambiar `PointsPerLevelUp` solo afecta a las subidas futuras; los stats y los puntos que ya tienen los 78 personajes quedan como están. Si quieres que todos partan iguales, hay que re-normalizarlos con un script: reiniciar los stats a la base y dejar los puntos en `(nivel − 1) × 1`.
- **Decisión pendiente:** la Opción A deja 343 resets sin stats (del 657 al 1.000). Ahí entran las otras recompensas (§6).

### 4.2 Opción B: 0 por nivel + 262 por reset (full exacto en el reset 1.000)

| Qué | Dónde | Valor |
|---|---|---|
| Puntos por nivel | igual que en la Opción A | **0** en todas las clases |
| Puntos por reset | `PointsPerReset` de la config | 262 |
| `MultiplyPointsByResetCount` | config del reset | **false** (si no, 262 × N) |
| `ReplacePointsPerReset` | config del reset | **false** |
| Dark Lord | atributo `Stats.PointsPerReset` en la clase (ya existe, `Stats.cs:1556`; falta añadirlo a `StatAttributes` de DL/Lord Emperor en la BD y en `ClassDarkLord.cs`, como hace `AddPointsPerResetAttributePlugIn.cs`) | 328 |
| Curva no lineal | `PointsTiers` (`MinimumResetCount` → `PointsGranted`), p. ej. más puntos al inicio | opcional; la suma de los 1.000 resets debe dar 262.000 |

- **Código:** ninguno para el reparto. Solo la configuración, salvo que quieras que el reparto salga de una tabla propia (entonces sí habría que tocar `ResetProgressionCalculator.cs`).
- **Cuidado:** con 0 puntos por nivel, durante el primer ciclo (antes del primer reset) el personaje **no tiene stats que repartir**. Hay que decidir qué se le da al crear el personaje (p. ej. un lote inicial) o si el primer ciclo se juega con los stats base de la clase.
- **Migración de personajes existentes:** como los 78 personajes ya recibieron puntos al 5/7 por nivel, hay dos caminos: dejarlos (tendrán más de lo que pide el diseño) o normalizarlos con un script (stats a la base y `LevelUpPoints = 0`).

### 4.3 Qué NO se puede hacer solo con configuración

- Tope **diario** de resets y reducción de EXP en AFK: hacen falta cambios de código (ver §5).
- Grand reset: no existe, hay que programarlo.
- Recompensas más allá del reset 657 (Opción A): ítems, alas, % de daño; requieren sistema nuevo (no son parte de la reset actual).

---

## 5. Mecanismo de curvas (propuesta, nada implementado)

La EXP necesaria para llegar a 400 con las reglas de arriba obliga a que **el multiplicador de EXP varíe según el nivel**. Si fuera un solo multiplicador global, los niveles bajos se saltarían en segundos y los altos seguirían siendo un muro.

Qué hay hoy para tocar la EXP sin tocar otras cosas:

1. **Multiplicador por mapa** (`GameMapDefinition.ExpMultiplier`): ya existe y es solo configuración.
2. **`IExperienceCalculationPlugIn`**: un plug-in nuevo recibe jugador, monstruo y EXP calculada, y puede multiplicarla. Es el sitio donde meter una **tabla de curva** (por banda de nivel, y más adelante por nº de reset) y el recorte por AFK. La tabla se guardaría en la configuración del plug-in, editable en el panel sin recompilar.
3. **Alcance:** un solo archivo nuevo de plug-in y una tabla de configuración. No cambia la fórmula de EXP ni los mapas.

Limitación: los plug-ins que modifican la EXP se llaman sin orden definido (`IExperienceCalculationPlugIn.cs`), así que el de curva y el de Happy Hour solo deben **multiplicar** (no sumar).

---

## 6. Recompensas de reset más allá de los stats (ideas, sin decidir)

Para los resets en los que los stats ya están llenos (desde el 657 en la Opción A): ítems, alas, % de daño, títulos. Hay que definirlo antes de cerrar la opción A.

---

## 7. EXP por mob y mobs por minuto

### 7.1 ¿Se puede estimar desde los logs/datos?

| Dato | ¿Hay registro? | Detalle |
|---|---|---|
| EXP por mob | **Sí, por fórmula** (no por registro) | `CalculateBaseExperience`, tabla en §7.2 |
| Mobs por minuto | **No** | Los logs del servidor (`server_run.log`, `logs/*.log`) no guardan kills ni EXP. La subida de nivel se registra solo en nivel *Debug* (`PlayerExperience.cs:231`) |
| Historial de kills | **No** | No hay tabla de estadísticas de caza en la BD |
| Población de caza | **No** | Los 78 personajes están en nivel bajo y con 0 resets |

### 7.2 EXP por kill a ×1 (fórmula del servidor, con ×1,25 incluido)

| Nivel del mob | Jugador del mismo nivel | Jugador nivel 400 |
|---:|---:|---:|
| 20 | 375 | 28 |
| 50 | 1.562 | 234 |
| 80 | 3.900 | 1.188 |
| 100 | 6.333 | 2.557 |
| 120 | 9.350 | 4.456 |
| 148 (el más alto del juego) | 14.553 | 8.099 |

Los monstruos del servidor llegan solo hasta el nivel **148**, pero el jugador llega a 400. Pasado el nivel de mob + 10 la EXP cae con la fórmula `(mob + 10) / jugador`. Por eso el tramo 300→400 es un muro.

### 7.3 Muertes necesarias a ×1 (*estimación*, simulación con el mejor mob de cada nivel)

EXP acumulada para el nivel 400: **3.822.148.080**.

| Tramo | Muertes del tramo | Muertes acumuladas |
|---|---:|---:|
| 1 → 50 | 785 | 785 |
| 50 → 100 | 3.559 | 4.344 |
| 100 → 150 | 11.373 | 15.717 |
| 150 → 200 | 5.342 | 21.059 |
| 200 → 250 | 10.063 | 31.122 |
| 250 → 300 | 24.039 | 55.161 |
| 300 → 350 | 107.496 | 162.657 |
| 350 → 400 | 296.490 | **459.147** |

Promedio: ≈ 8.300 EXP por muerte en todo el recorrido.

### 7.4 Multiplicador medio necesario para llegar a 400 en un tiempo dado

`multiplicador medio ≈ 459.147 muertes ÷ (horas × muertes por hora)`

| Tiempo del reset | A 600 muertes/h (10/min) | A 900 muertes/h (15/min) |
|---|---:|---:|
| 1 h 00 min (reset 1) | ×765 | ×510 |
| 1 h 26 min (reset 500) | ×534 | ×356 |
| 1 h 53 min (reset 1.000) | ×407 | ×271 |

Esto es un **promedio**; el multiplicador real por tramo tiene que ser muy distinto. Ejemplo ilustrativo (reparto del reset 1 en 60 min a 15 muertes/min):

| Tramo | Minutos | Multiplicador necesario |
|---|---:|---:|
| 1 → 50 | 3 | ×17 |
| 50 → 100 | 5 | ×47 |
| 100 → 150 | 7 | ×108 |
| 150 → 200 | 5 | ×71 |
| 200 → 250 | 7 | ×96 |
| 250 → 300 | 8 | ×200 |
| 300 → 350 | 12 | ×597 |
| 350 → 400 | 13 | ×1.520 |

(Los minutos son un ejemplo para mostrar la forma de la curva, no una propuesta.) Con estos multiplicadores hay que desacoplar el zen del drop (§3.5), y revisar el drop de ítems, porque a 900 muertes/h cada tramo dura muy pocas muertes.

Como el tiempo por reset sube con el nº de reset (§1.1) pero el personaje mata más rápido, el multiplicador por nivel tendrá que **bajar** al aumentar los resets (es la segunda dimensión de la tabla de curvas).

### 7.5 Cómo medir las muertes por minuto

No se puede sacar de los datos existentes. Opciones, de la más barata a la más cara:

1. **Medición en juego con el bot de pruebas** (`tools/bot-pruebas/piloto.py`): dejar un personaje de nivel adecuado 10 min en un spot (pequeño, mediano, grande) y contar las subidas de EXP con la barra o `/resetinfo`. No cambia código.
2. **Medición con un contador temporal:** un plug-in que solo **registre** (no modifica la EXP) en `IExperienceCalculationPlugIn` el momento y la EXP de cada kill, y se calcule después muertes/min y EXP/muerte reales por mapa. Necesita escribir ese plug-in y reiniciar el servidor, por eso no lo hice.
3. **Cálculo teórico:** muertes/min ≈ mobs del spot ÷ tiempo de reaparición, limitado por la velocidad de ataque del personaje. Los valores de partida del plan de spots (5/8/12 mobs, 20-25 s) dan 12/24/36 muertes por minuto de capacidad por spot, a afinar.

---

## 8. Pendientes

1. Decidir la opción de puntos (A o B, o una intermedia).
2. Verificar el ancho de 16 bits del cliente para los stats y fijar el tope.
3. Decidir qué es "AFK" para el servidor (Mu Helper activo, o sin entrada) y el castigo (menos EXP, tope diario de resets).
4. Tabla de EXP por nivel (1-400) que calce con los tiempos: falta la medición de §7.5.
5. Desacoplar el zen del drop de la EXP (verificar `DefaultDropGenerator.cs:517`).
6. Diseñar el Grand Reset (después de 1.000 resets).
7. Definir las recompensas después del reset 657 (Opción A).
8. Activar el sistema de reset en la BD (hoy desactivado) cuando se decida.

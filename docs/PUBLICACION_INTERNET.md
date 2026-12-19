# MU MOBA en internet: mumobax.com, servidor en el PC del usuario

Estado al **2026-12-19**. Documento operativo: cómo está publicado, cómo se levanta, qué claves faltan y qué se midió. El diseño del juego sigue en `GAMEDESIGN.md`.

## 1. Decisiones

- **Hasta el lanzamiento el servidor es el PC del usuario** (aceptó el riesgo; no volver a discutirlo). Al lanzar se arrienda un servidor.
- **ZeroTier se eliminó del proyecto (2026-12-17, decisión del usuario).** Ya no existe en scripts, instalador, arranque ni en este PC. No proponerlo de nuevo.
- Dominio **mumobax.com** (Dynadot, vence 2027-12-17). La DNS la lleva Cloudflare (cuenta del usuario).

## 2. Cómo está armado

| Qué | Dirección | Camino |
|---|---|---|
| Web | https://mumobax.com y www | Túnel de Cloudflare `mumobax` → `127.0.0.1:8081` (entrada pública del portal) |
| Juego | `juego.mumobax.com` (registro A «solo DNS», sin proxy) | IP pública de la casa → router Movistar → este PC |
| Web en la casa | http://localhost:8080 | Portal completo, solo red local |

- **Puertos reenviados en el router (TCP) hacia 192.168.1.84:** 44406 (connect server), 55901-55906 (game servers), 55980 (chat). Regla de Windows «MU MOBA (internet)» (`tools/open-firewall-internet.ps1`).
- **Nunca abrir** el 5000 (panel de administración), el 5432 (PostgreSQL) ni el 8080.
- El túnel se configura en `%USERPROFILE%\.cloudflared\config.yml` y lo arranca y detiene `tools/iniciar-todo.ps1`.
- El servidor corre con `-resolveIp:public`. El router **no** permite entrar por la IP pública desde la propia casa (sin NAT loopback): el connect server entrega a los clientes de la red local la dirección por la que se conectaron. Un equipo de la casa (p. ej. el notebook) debe apuntar el cliente a **192.168.1.84**, no a `juego.mumobax.com`.

## 3. IP fija del PC (2026-12-18)

La parte básica del router Movistar (`192.168.1.1`, `te_red_local.asp`) no reserva direcciones por equipo; la avanzada (https://192.168.1.1:8000) usa un certificado propio. Se resolvió así:

- Rango DHCP del router: de 192.168.1.81-219 a **192.168.1.90-219**.
- PC con IP estática **192.168.1.84** (máscara /24, puerta 192.168.1.1, DNS 1.1.1.1 y 8.8.8.8).
- Para deshacerlo: adaptador Ethernet en «obtener IP automáticamente» y volver el inicio del rango a .81.

## 4. Si la IP pública cambia

- El **servidor** vuelve a consultar su IP pública cada 5 minutos y se registra de nuevo en el connect server si cambió (`DefaultTcpGameServerListener`, prueba `GameServerAddressCheckTests`). No hay que reiniciarlo.
- El **portal** (`portal/Cloudflare.cs`, servicio `GameDnsUpdater`) cambia el registro `juego` en Cloudflare. Revisa cada 5 minutos y solo escribe si la IP es distinta. Consulta su IP en `https://1.1.1.1/cdn-cgi/trace`. Usa el token de DNS (§6); sin él no hace nada.

## 5. CAPTCHA del registro

- Turnstile de Cloudflare, **solo por la entrada pública** (8081); en la red local no se pide.
- Con claves (activas desde el 2026-12-18), el formulario muestra la verificación y el servidor la valida contra Cloudflare; si Cloudflare no responde, **no se crea la cuenta**. Sin claves quedaría apagado y el registro funcionaría como antes.
- Límites previos que siguen: 3 registros por hora por IP y 30 por hora en total por la entrada pública.
- Probado en una copia del portal con las claves de prueba públicas de Cloudflare: rechaza sin respuesta o con respuesta falsa y crea la cuenta con una válida.

## 6. Claves de Cloudflare (hechas el 2026-12-18)

Guardadas en `%USERPROFILE%\.mumobax\cloudflare.json` (fuera de git, permisos solo del usuario). El portal las lee en cada uso: no hay que reiniciarlo. `tools/guardar-claves-cloudflare.ps1` sirve para cambiarlas.

- **Turnstile:** widget «MU MOBA registro», modo Managed, hostname `mumobax.com` (dash.cloudflare.com → Turnstile). Verificado: el formulario público muestra la verificación y el registro sin ella da 400.
- **Token de DNS:** «MU MOBA actualizar IP de juego» (My Profile → API Tokens), **solo la zona `mumobax.com`**, permisos «DNS: Edit» y «Zone: Read» (Zone Read lo necesita el portal para buscar el id de la zona), sin vencimiento. Verificado: ve `mumobax.com`, no ve `fixkai.com`, y el registro `juego` coincide con la IP pública.
- **Si hay que revocarlo:** My Profile → API Tokens → «MU MOBA actualizar IP de juego» → Roll o Delete, y volver a correr `tools/guardar-claves-cloudflare.ps1`.

## 7. Levantar y parar

- `tools\iniciar-todo.ps1` arranca todo (servidor, portal, túnel); lo ya corriendo no se reinicia. `-Estado` solo informa; `-Parar` apaga con limpieza y se niega si hay jugadores (salvo `-Forzar`); `-SinPortal` solo el servidor.
- Arranca solo **al iniciar sesión** con la tarea programada «Eclipse Arena - iniciar todo» (`tools/instalar-autoarranque.ps1`). Tras un reinicio o un corte de luz **no arranca hasta que alguien inicie sesión**.
- **No usar tareas en modo S4U («aunque no haya iniciado sesión»)**: probado el 2026-12-19 y revertido. En este PC corren con el token de administrador completo aunque se pida `RunLevel Limited` (servidor, portal y túnel quedaban elevados, y la tarea ejecuta un script que cualquier programa del usuario puede modificar). Además `-Parar` no podía cerrarlos.
- **Decidido (2026-12-19): se deja así** (casi no se corta la luz). Si algún día hace falta, las opciones son: (a) inicio de sesión automático de Windows + bloqueo inmediato (lo activa el usuario; la contraseña queda guardada en el PC); (b) una cuenta de Windows sin privilegios dedicada al servidor. En ambos casos hace falta además la BIOS («Restore on AC Power Loss» → Power On) para volver tras un corte de luz.
- Para recompilar el servidor hay que pararlo antes (los archivos quedan en uso).

## 7.1 Copias de la base de datos

- Tarea «Eclipse Arena - backup de la base de datos», cada día a las 04:30 (con la sesión iniciada; si el PC estaba apagado, en cuanto pueda), `tools/backup-db.ps1`.
- Se guarda en `openmu-aram\backups\` (disco C:) **y una segunda copia idéntica en `E:\Respaldos MU MOBA\`** (otro disco físico), comprobada con huella. Rotan a los 14 días (mínimo 5 copias).
- Restaurar: servidor parado y `pg_restore -h localhost -U postgres -d openmu --clean --if-exists <archivo.dump>`.

## 8. Instalador y actualizaciones

- `tools\build-installer.ps1` genera `portal\downloads\MuMoba-Setup.exe` con `juego.mumobax.com` y `https://mumobax.com` por defecto. El juego se actualiza solo desde la web (`portal-url.txt`).
- Quien instaló antes con el instalador antiguo (apuntaba a la red privada) **debe instalar de nuevo** desde mumobax.com.

## 9. Seguridad

- Las 20 cuentas de prueba tenían la clave igual al usuario (3 de ellas GM). Se cambió el 2026-12-17; la nueva está en `tools/bot-pruebas/cuenta.local.json` (fuera de git).
- **No hay ninguna defensa contra ataques de saturación** (el PC está en una casa).

## 10. Capacidad medida (2026-12-17): partidas 5v5 de bots a la vez

`/mobacarga <n> | stop` (GM, o por pedido con `MOBA_DUEL_JOBS`) abre n instancias de la arena con 5 bots contra 5 y registra `[MOBA-CARGA]` cada 10 s. PC: i5-6600K, servidor Release, sin clientes, ~100 s por escalón, partidas en fase temprana.

| Partidas | Bots | CPU del servidor (promedio / máximo) | RAM | Retraso medio de las criaturas |
|---|---|---|---|---|
| 1-10 | 10-100 | 1-2 % / 8 % | 0,7-0,9 GB | 4-6 ms |
| 16 | 160 | 12 % / 17 % | 1,0 GB | 4 ms |
| 24 | 240 | 17 % / 22 % | 0,8 GB | 4 ms |
| 32 | 320 | 21 % / 26 % | 0,9 GB | 6 ms |
| 40 | 400 | 23 % / 27 % | 1,0 GB | 7 ms |

Sin descartes de turnos en ningún escalón. **No se llegó al límite** (40 es el máximo del comando). No está medido: el tráfico hacia jugadores reales (lo que gasta cada cliente y la subida de internet de la casa), las partidas avanzadas ni muchas horas seguidas. La diferencia entre la tanda de 1-10 y la de 16-40 (salto de 1 % a 12 %) no tiene explicación medida.

## 11. Prueba con un amigo en un PC limpio

Mensaje para enviarle:

> Entra a https://mumobax.com, pulsa «Descargar» e instala MuMoba-Setup.exe. Si Windows dice «Windows protegió tu PC», pulsa «Más información» → «Ejecutar de todas formas» (no está firmado). Crea tu cuenta en «Crear cuenta», abre el juego (la primera vez se actualiza solo) y avísame cuando estés dentro.

Antes de que entre: su personaje nuevo no puede entrar a la arena (pide nivel 400 y clase Master), así que hay que prepararlo como se hizo con `ADMIN`. Mientras juegan, correr `tools\medir-trafico.ps1` (deja `logs\trafico_*.csv` y muestra promedio y máximo de subida y de CPU). Anotar: si instaló sin errores (DLL de Visual C++), si conectó, si hubo cortes y la subida máxima con dos humanos.

## 12. Pendientes

1. ~~Prueba del juego desde una conexión externa~~ **Hecha (2026-12-18):** el usuario entró con datos móviles desde su notebook, vio que se movía bien y jugó un 1v1 completo sin cortes. Para entrar se le dio a su personaje `ADMIN` cuenta GM, Blade Master nivel 400 y set Leather +15 (la arena pide nivel 400 y clase Master). Sigue sin medir el tráfico de varios jugadores reales.
2. Probar de verdad el cambio automático de IP: solo se verá cuando la IP pública cambie (el portal revisa cada 5 min y hoy coincide).
3. Medir con jugadores reales el tráfico por cliente y la subida de internet.
4. Borrar a mano la carpeta vacía `C:\Program Files (x86)\ZeroTier` (dos archivos `.bat` inofensivos que dejó el desinstalador) y, si quiere, la red «Eclipse Arena» en my.zerotier.com.

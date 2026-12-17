<#
.SYNOPSIS
    Levanta (o detiene) todo Eclipse Arena en este PC: comprueba firewall y PostgreSQL, y arranca el servidor y el portal.

.DESCRIPTION
    Sin parametros: arranca todo.
      1. Firewall: existe y esta activa la regla "MU MOBA (internet)" (se crea con tools\open-firewall-internet.ps1).
      2. PostgreSQL escuchando en 5432.
      3. Servidor del juego: MUnique.OpenMU.Startup.exe -autostart -resolveIp:public (espera al puerto 44406).
      4. Portal web en los puertos 8080 (local) y 8081 (publico, por el tunel de Cloudflare).
    Lo que ya este corriendo se deja como esta (no se reinicia).

    -Estado   Solo informa: no arranca ni detiene nada.
    -Parar    Detiene el portal y apaga el servidor con limpieza (Ctrl+C + confirmacion, como a mano). Se niega si hay
              jugadores conectados, salvo con -Forzar. Los procesos se identifican por su PUERTO (nunca por nombre).

    No necesita administrador. Los registros quedan en logs\ (el anterior se guarda como *_prev.log).

.EXAMPLE
    .\tools\iniciar-todo.ps1             # arrancar todo
    .\tools\iniciar-todo.ps1 -Estado     # ver como esta todo
    .\tools\iniciar-todo.ps1 -Parar      # parada limpia
    .\tools\iniciar-todo.ps1 -SinPortal  # solo el servidor del juego
#>
param(
    [switch]$Parar,
    [switch]$Estado,
    [switch]$Forzar,
    [switch]$SinPortal
)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$serverExe = Join-Path $root 'src\Startup\bin\Release\MUnique.OpenMU.Startup.exe'
$portalDir = Join-Path $root 'portal'
$portalExe = Join-Path $portalDir 'bin\Debug\net10.0\MuMobaPortal.exe'
$logDir = Join-Path $root 'logs'
$gamePort = 44406
$portalPort = 8080
$firewallRule = 'MU MOBA (internet)'

function Ok($t)    { Write-Host "  [OK]    $t" -ForegroundColor Green }
function Aviso($t) { Write-Host "  [AVISO] $t" -ForegroundColor Yellow }
function Mal($t)   { Write-Host "  [FALLO] $t" -ForegroundColor Red }
function Paso($t)  { Write-Host "`n$t" -ForegroundColor Cyan }

# Proceso (PID) que escucha en un puerto TCP, o $null.
function Get-PidDelPuerto([int]$port) {
    $c = Get-NetTCPConnection -State Listen -LocalPort $port -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($c) { return [int]$c.OwningProcess }
    return $null
}

function Esperar-Puerto([int]$port, [int]$segundos) {
    $fin = (Get-Date).AddSeconds($segundos)
    while ((Get-Date) -lt $fin) {
        if (Get-PidDelPuerto $port) { return $true }
        Start-Sleep -Milliseconds 500
    }
    return $false
}

function Rotar-Log([string]$nombre) {
    New-Item -ItemType Directory -Force $logDir | Out-Null
    $actual = Join-Path $logDir "$nombre.log"
    if ((Test-Path $actual) -and (Get-Item $actual).Length -gt 0) {
        Move-Item $actual (Join-Path $logDir "${nombre}_prev.log") -Force
    }
    Remove-Item (Join-Path $logDir "$nombre.err.log") -Force -ErrorAction SilentlyContinue
}

# Los logs del servidor rotan solos a los 4 MB pero nunca se borran: se eliminan los de mas de 30 dias (se dejan siempre los 10 mas recientes).
function Limpiar-LogsAntiguos {
    $carpeta = Join-Path $root 'src\Startup\bin\Release\logs'
    if (-not (Test-Path $carpeta)) { return }
    $viejos = Get-ChildItem $carpeta -Filter 'log*.txt' | Sort-Object LastWriteTime -Descending | Select-Object -Skip 10 |
        Where-Object { $_.LastWriteTime -lt (Get-Date).AddDays(-30) }
    foreach ($archivo in $viejos) { Remove-Item $archivo.FullName -Force -ErrorAction SilentlyContinue }
    if ($viejos) { Ok "Logs antiguos borrados: $(@($viejos).Count)" }
}

# --- Comprobaciones ---------------------------------------------------------------------------

function Test-Firewall {
    # netsh funciona sin administrador (Get-NetFirewallRule no ve las reglas sin permisos elevados).
    # El texto de salida depende del idioma de Windows, asi que se leen los campos por su posicion en vez de por etiqueta.
    $salida = @(& netsh advfirewall firewall show rule name="$firewallRule" 2>&1 | ForEach-Object { "$_" })
    $lineas = @($salida | Where-Object { $_ -match '^\S[^:]*:\s+\S' })
    if ($LASTEXITCODE -ne 0 -or $lineas.Count -lt 3) {
        Aviso "Falta la regla de firewall '$firewallRule': los jugadores no podran conectar. Crearla (pide UAC): .\tools\open-firewall-internet.ps1"
        return $false
    }
    $habilitada = ($lineas[1] -split ':', 2)[1].Trim()
    if ($habilitada -notmatch '^(S|Y)') { Aviso "La regla '$firewallRule' existe pero esta desactivada."; return $false }
    $puertos = ($salida | Where-Object { $_ -match '\d{4,5}(-\d{4,5})?(,\d{4,5}(-\d{4,5})?)+' } | Select-Object -First 1)
    $puertos = if ($puertos) { ($puertos -split ':', 2)[1].Trim() } else { '?' }
    Ok "Firewall: regla '$firewallRule' activa (puertos: $puertos)"
    return $true
}

function Test-Postgres {
    if (Get-PidDelPuerto 5432) { Ok 'PostgreSQL escuchando en 5432'; return $true }
    Mal 'PostgreSQL no escucha en 5432 (servicio postgresql-x64-17). Iniciarlo exige administrador.'
    return $false
}

function Get-EstadoPortal {
    try { return Invoke-RestMethod -Uri "http://127.0.0.1:$portalPort/api/status" -TimeoutSec 5 } catch { return $null }
}

function Show-Estado {
    $pidJuego = Get-PidDelPuerto $gamePort
    $pidPortal = Get-PidDelPuerto $portalPort
    if ($pidJuego) { Ok "Servidor del juego corriendo (PID $pidJuego, puerto $gamePort)" } else { Mal "Servidor del juego parado (nadie escucha en $gamePort)" }
    if ($pidPortal) { Ok "Portal corriendo (PID $pidPortal, puerto $portalPort)" } else { Mal "Portal parado (nadie escucha en $portalPort)" }
    $st = if ($pidPortal) { Get-EstadoPortal } else { $null }
    if (Get-Process cloudflared -ErrorAction SilentlyContinue) { Ok 'Tunel de Cloudflare activo (https://mumobax.com)' } else { Write-Host '  [--]    Tunel de Cloudflare parado (mumobax.com no responde)' }
    if ($st) { Write-Host ("  Jugadores: {0}   En partida: {1}   Servidor visible desde el portal: {2}" -f $st.players, $st.inMatch, $st.online) }
}

# --- Estado -----------------------------------------------------------------------------------

if ($Estado) {
    Paso 'Comprobaciones'
    [void](Test-Firewall); [void](Test-Postgres)
    Paso 'Procesos'
    Show-Estado
    return
}

# --- Parar ------------------------------------------------------------------------------------

if ($Parar) {
    Paso 'Parada limpia'
    $pidJuego = Get-PidDelPuerto $gamePort
    $pidPortal = Get-PidDelPuerto $portalPort

    if ($pidJuego -and -not $Forzar) {
        $st = if ($pidPortal) { Get-EstadoPortal } else { $null }
        if ($st -and $st.players -gt 0) {
            Mal ("Hay {0} jugador(es) conectado(s) ({1} en partida). No apago nada. Avisales o usa -Forzar." -f $st.players, $st.inMatch)
            return
        }
        if (-not $st) { Aviso 'No pude consultar cuantos jugadores hay (portal parado o sin esquema moba); sigo con la parada.' }
    }

    if ($pidPortal) {
        Stop-Process -Id $pidPortal -ErrorAction SilentlyContinue
        Start-Sleep -Seconds 1
        if (Get-PidDelPuerto $portalPort) { Stop-Process -Id $pidPortal -Force -ErrorAction SilentlyContinue }
        Ok "Portal detenido (PID $pidPortal)"
    } else { Ok 'Portal ya estaba parado' }

    $tunel = Get-Process cloudflared -ErrorAction SilentlyContinue
    if ($tunel) { $tunel | Stop-Process -Force; Ok 'Tunel de Cloudflare detenido' }

    if ($pidJuego) {
        # 1) archivo-senal (funciona aunque el servidor no tenga consola o ignore Ctrl+C); 2) Ctrl+C + confirmacion; 3) a la fuerza.
        Write-Host "  Apagando el servidor (PID $pidJuego) con el archivo-senal apagar.flag..."
        Set-Content -Path (Join-Path (Split-Path $serverExe) 'apagar.flag') -Value 'apagar'
        $fin = (Get-Date).AddSeconds(20)
        while ((Get-Process -Id $pidJuego -ErrorAction SilentlyContinue) -and (Get-Date) -lt $fin) { Start-Sleep -Milliseconds 500 }
        if (Get-Process -Id $pidJuego -ErrorAction SilentlyContinue) {
            Write-Host '  Sin respuesta: pruebo con Ctrl+C + confirmacion...'
            Remove-Item (Join-Path (Split-Path $serverExe) 'apagar.flag') -Force -ErrorAction SilentlyContinue
            $ctrlc = Join-Path $PSScriptRoot 'enviar-ctrlc.ps1'
            & powershell.exe -NoProfile -ExecutionPolicy Bypass -File $ctrlc -ProcessId $pidJuego | Out-Null
        }
        $fin = (Get-Date).AddSeconds(45)
        while ((Get-Process -Id $pidJuego -ErrorAction SilentlyContinue) -and (Get-Date) -lt $fin) { Start-Sleep -Milliseconds 500 }
        if (Get-Process -Id $pidJuego -ErrorAction SilentlyContinue) {
            Aviso 'El servidor no se cerro solo en 45 s: lo cierro a la fuerza.'
            Stop-Process -Id $pidJuego -Force
            Ok "Servidor detenido a la fuerza (PID $pidJuego)"
        } else { Ok "Servidor apagado con limpieza (PID $pidJuego)" }
    } else { Ok 'Servidor ya estaba parado' }
    return
}

# --- Arrancar ---------------------------------------------------------------------------------

Paso '1/3  Comprobaciones'
# El servidor anuncia la IP publica (jugadores de internet). A los de este PC o de la casa el connect server les
# devuelve la direccion por la que se conectaron. En modo de pedidos (calibracion y mediciones, sin cliente) se queda
# solo en este PC: asi un corte de internet no las frena.
$resolverIp = if ($env:MOBA_DUEL_JOBS) { 'loopback' } else { 'public' }
if (-not (Test-Postgres)) { exit 1 }
[void](Test-Firewall)
if (-not (Test-Path $serverExe)) { Mal "No existe $serverExe. Compila la solucion primero (dotnet build)."; exit 1 }
if (-not $SinPortal -and -not (Test-Path $portalExe)) { Mal "No existe $portalExe. Compila el portal primero (dotnet build portal)."; exit 1 }

Paso '2/3  Servidor del juego'
if (Get-PidDelPuerto $gamePort) {
    Ok "Ya estaba corriendo (PID $(Get-PidDelPuerto $gamePort)); no lo toco."
} else {
    Limpiar-LogsAntiguos
    Rotar-Log 'servidor'
    $p = Start-Process -FilePath $serverExe -ArgumentList '-autostart', "-resolveIp:$resolverIp" `
        -WorkingDirectory (Split-Path $serverExe) -WindowStyle Minimized `
        -RedirectStandardOutput (Join-Path $logDir 'servidor.log') -RedirectStandardError (Join-Path $logDir 'servidor.err.log') -PassThru
    Write-Host "  Arrancando (PID $($p.Id)); esperando al puerto $gamePort (hasta 120 s)..."
    if (Esperar-Puerto $gamePort 120) { Ok "Servidor listo (PID $(Get-PidDelPuerto $gamePort)). Registro: logs\servidor.log" }
    else { Mal "El servidor no abrio el puerto $gamePort en 120 s. Revisa logs\servidor.log y logs\servidor.err.log"; exit 1 }
}

Paso '3/3  Portal web'
if ($SinPortal) { Write-Host '  (omitido por -SinPortal)' }
elseif (Get-PidDelPuerto $portalPort) {
    Ok "Ya estaba corriendo (PID $(Get-PidDelPuerto $portalPort)); no lo toco."
} else {
    Rotar-Log 'portal'
    $p = Start-Process -FilePath $portalExe -WorkingDirectory $portalDir -WindowStyle Minimized `
        -RedirectStandardOutput (Join-Path $logDir 'portal.log') -RedirectStandardError (Join-Path $logDir 'portal.err.log') -PassThru
    if (Esperar-Puerto $portalPort 30) { Ok "Portal listo (PID $(Get-PidDelPuerto $portalPort)). Registro: logs\portal.log" }
    else { Mal "El portal no abrio el puerto $portalPort en 30 s. Revisa logs\portal.log y logs\portal.err.log"; exit 1 }
}

# Web publica (https://mumobax.com): tunel de Cloudflare hacia el puerto publico del portal. Se configura en %USERPROFILE%\.cloudflared\config.yml.
$cloudflared = 'C:\Program Files (x86)\cloudflared\cloudflared.exe'
if (-not $SinPortal -and (Test-Path $cloudflared) -and (Test-Path (Join-Path $env:USERPROFILE '.cloudflared\config.yml'))) {
    if (Get-Process cloudflared -ErrorAction SilentlyContinue) { Ok 'Tunel de Cloudflare ya activo' }
    else {
        Rotar-Log 'tunel'
        Start-Process -FilePath $cloudflared -ArgumentList 'tunnel', 'run' -WindowStyle Minimized `
            -RedirectStandardOutput (Join-Path $logDir 'tunel.log') -RedirectStandardError (Join-Path $logDir 'tunel.err.log')
        Ok 'Tunel de Cloudflare arrancado (https://mumobax.com)'
    }
}

Paso 'Resumen'
Show-Estado
Write-Host "`n  Web publica: https://mumobax.com   |   Web en este PC: http://localhost:$portalPort" -ForegroundColor Green
Write-Host '  Parar todo: .\tools\iniciar-todo.ps1 -Parar'

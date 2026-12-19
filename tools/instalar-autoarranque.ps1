<#
.SYNOPSIS
    Crea (o quita) la tarea programada que ejecuta tools\iniciar-todo.ps1 al encender el PC (y al iniciar sesion).

.DESCRIPTION
    - Tarea "Eclipse Arena - iniciar todo", con tu usuario y sin privilegios elevados, en modo S4U: corre aunque nadie haya
      iniciado sesion (tras un corte de luz o un reinicio de Windows) y Windows no guarda tu contrasena ni abre sesion solo.
      Crear una tarea S4U necesita permiso de administrador: el script lo pide (UAC).
    - Se dispara al encender (90 s de espera para la red y PostgreSQL) y al iniciar sesion (60 s).
    - Si el script falla (p. ej. PostgreSQL aun sin arrancar), Windows lo reintenta hasta 5 veces, una por minuto.
    - Lo que ya este corriendo no se reinicia, asi que ejecutarla de mas es inofensivo.
    - Quitarla: .\tools\instalar-autoarranque.ps1 -Quitar
#>
param([switch]$Quitar)

$nombre = 'Eclipse Arena - iniciar todo'
$script = Join-Path $PSScriptRoot 'iniciar-todo.ps1'

$admin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $admin) {
    $argumentos = @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', "`"$PSCommandPath`"")
    if ($Quitar) { $argumentos += '-Quitar' }
    Start-Process powershell.exe -Verb RunAs -Wait -ArgumentList $argumentos
    return
}

Unregister-ScheduledTask -TaskName $nombre -Confirm:$false -ErrorAction SilentlyContinue
if ($Quitar) { Write-Host "Tarea '$nombre' eliminada."; return }

$usuario = "$env:USERDOMAIN\$env:USERNAME"
$accion = New-ScheduledTaskAction -Execute 'powershell.exe' `
    -Argument "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File `"$script`""
$alEncender = New-ScheduledTaskTrigger -AtStartup
$alEncender.Delay = 'PT90S'
$alEntrar = New-ScheduledTaskTrigger -AtLogOn -User $usuario
$alEntrar.Delay = 'PT60S'
$ajustes = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries `
    -RestartCount 5 -RestartInterval (New-TimeSpan -Minutes 1) -ExecutionTimeLimit (New-TimeSpan -Minutes 10)
$principal = New-ScheduledTaskPrincipal -UserId $usuario -LogonType S4U -RunLevel Limited

Register-ScheduledTask -TaskName $nombre -Action $accion -Trigger $alEncender, $alEntrar -Settings $ajustes -Principal $principal `
    -Description 'Levanta el servidor de Eclipse Arena y el portal al encender el PC (tools\iniciar-todo.ps1).' -ErrorAction Stop | Out-Null
Write-Host "Tarea '$nombre' creada para $usuario (al encender +90 s y al iniciar sesion +60 s)."

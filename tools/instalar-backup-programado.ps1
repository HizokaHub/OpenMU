<#
.SYNOPSIS
    Crea (o quita) la tarea programada que ejecuta tools\backup-db.ps1 todos los dias.

.DESCRIPTION
    - Tarea "Eclipse Arena - backup de la base de datos", con tu usuario y sin privilegios elevados, en modo S4U (corre aunque
      nadie haya iniciado sesion). Crearla necesita permiso de administrador: el script lo pide (UAC).
    - Se ejecuta cada dia a las 04:30; si el PC estaba apagado, se ejecuta en cuanto se pueda (StartWhenAvailable).
    - Quitarla: .\tools\instalar-backup-programado.ps1 -Quitar
#>
param([switch]$Quitar, [string]$Hora = '04:30')

$nombre = 'Eclipse Arena - backup de la base de datos'
$script = Join-Path $PSScriptRoot 'backup-db.ps1'

$admin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $admin) {
    $argumentos = @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', "`"$PSCommandPath`"", '-Hora', $Hora)
    if ($Quitar) { $argumentos += '-Quitar' }
    Start-Process powershell.exe -Verb RunAs -Wait -ArgumentList $argumentos
    return
}

Unregister-ScheduledTask -TaskName $nombre -Confirm:$false -ErrorAction SilentlyContinue
if ($Quitar) { Write-Host "Tarea '$nombre' eliminada."; return }

$usuario = "$env:USERDOMAIN\$env:USERNAME"
$accion = New-ScheduledTaskAction -Execute 'powershell.exe' `
    -Argument "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File `"$script`""
$disparador = New-ScheduledTaskTrigger -Daily -At $Hora
$ajustes = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -StartWhenAvailable `
    -ExecutionTimeLimit (New-TimeSpan -Minutes 30)
$principal = New-ScheduledTaskPrincipal -UserId $usuario -LogonType S4U -RunLevel Limited

Register-ScheduledTask -TaskName $nombre -Action $accion -Trigger $disparador -Settings $ajustes -Principal $principal `
    -Description 'Copia diaria de la base de datos del juego con rotacion (tools\backup-db.ps1).' -ErrorAction Stop | Out-Null
Write-Host "Tarea '$nombre' creada para $usuario (cada dia a las $Hora)."

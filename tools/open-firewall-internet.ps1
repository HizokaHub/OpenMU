<#
.SYNOPSIS
    Abre en el firewall de Windows SOLO los puertos del juego para internet.

.DESCRIPTION
    Puertos: 44406 (connect server), 55901-55906 (game servers) y 55980 (chat), desde cualquier direccion.
    NO abre la web del portal (sale por el tunel de Cloudflare), ni el 5000 (panel de administracion), ni PostgreSQL (5432).
    El router debe reenviar esos mismos puertos a este PC.
    Se eleva solo (pide permiso de administrador). Para quitarlo: .\tools\open-firewall-internet.ps1 -Remove
#>
param([switch]$Remove)

$admin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $admin) {
    $arguments = @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', $MyInvocation.MyCommand.Path)
    if ($Remove) { $arguments += '-Remove' }
    Start-Process powershell -Verb RunAs -ArgumentList $arguments -Wait
    return
}

$name = 'MU MOBA (internet)'
Get-NetFirewallRule -DisplayName $name -ErrorAction SilentlyContinue | Remove-NetFirewallRule
if ($Remove) { Write-Host 'Regla eliminada.'; Start-Sleep 3; return }

New-NetFirewallRule -DisplayName $name -Direction Inbound -Action Allow -Protocol TCP `
    -LocalPort 44406, 55901-55906, 55980 -Profile Any | Out-Null
Write-Host 'Listo: puertos del juego abiertos para internet.'
Start-Sleep 3

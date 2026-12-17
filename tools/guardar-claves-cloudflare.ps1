<#
.SYNOPSIS
    Guarda en este PC las claves de Cloudflare que usa la web publica (CAPTCHA del registro y DNS del juego).

.DESCRIPTION
    Las pide una por una y las escribe en %USERPROFILE%\.mumobax\cloudflare.json, fuera del repositorio.
    Deja vacia una respuesta (Enter) para conservar la que ya estaba. El portal las lee sin reiniciar.
    - Turnstile (CAPTCHA): dash.cloudflare.com -> Turnstile -> Add widget, dominio mumobax.com. Da "Site Key" y "Secret Key".
    - Token de DNS: dash.cloudflare.com -> My Profile -> API Tokens -> plantilla "Edit zone DNS", solo la zona mumobax.com.
#>
$ErrorActionPreference = 'Stop'
$folder = Join-Path $env:USERPROFILE '.mumobax'
$file = Join-Path $folder 'cloudflare.json'
$keys = [ordered]@{ turnstileSiteKey = ''; turnstileSecret = ''; dnsToken = '' }
if (Test-Path $file) {
    $old = Get-Content $file -Raw | ConvertFrom-Json
    foreach ($name in @($keys.Keys)) { if ($old.$name) { $keys[$name] = $old.$name } }
}

function Pedir([string]$texto, [string]$name, [switch]$Oculto) {
    if ($Oculto) {
        $secure = Read-Host "$texto (no se ve al pegar)" -AsSecureString
        $value = [Runtime.InteropServices.Marshal]::PtrToStringBSTR([Runtime.InteropServices.Marshal]::SecureStringToBSTR($secure))
    } else { $value = Read-Host $texto }
    if ($value.Trim()) { $keys[$name] = $value.Trim() }
}

Pedir 'Turnstile - Site Key' 'turnstileSiteKey'
Pedir 'Turnstile - Secret Key' 'turnstileSecret' -Oculto
Pedir 'Token de la API para el DNS' 'dnsToken' -Oculto

New-Item -ItemType Directory -Force $folder | Out-Null
[System.IO.File]::WriteAllText($file, ($keys | ConvertTo-Json), (New-Object System.Text.UTF8Encoding($false)))
Write-Host "Guardado en $file"
Write-Host ("  CAPTCHA del registro: {0}" -f $(if ($keys.turnstileSiteKey -and $keys.turnstileSecret) { 'activado' } else { 'sin claves' }))
Write-Host ("  DNS del juego:        {0}" -f $(if ($keys.dnsToken) { 'activado (se revisa cada 5 min)' } else { 'sin token' }))

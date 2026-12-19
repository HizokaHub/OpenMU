<#
.SYNOPSIS
    Anota cada 10 segundos lo que gasta el servidor mientras juegan personas de verdad: subida y bajada de internet, jugadores de
    fuera conectados, CPU y memoria. Para la prueba con un amigo.

.DESCRIPTION
    Se deja corriendo mientras se juega y se corta con Ctrl+C (o solo, al pasar -Minutos). Escribe logs\trafico_AAAAMMDD_HHmm.csv
    y al terminar muestra el promedio y el maximo. La subida incluye todo lo que envie este PC, asi que conviene no estar
    descargando ni viendo video mientras se mide.
#>
param([double]$Minutos = 30, [string]$Adaptador = 'Ethernet')

$ErrorActionPreference = 'Stop'
$logDir = Join-Path $PSScriptRoot '..\logs'
New-Item -ItemType Directory -Force -Path $logDir | Out-Null
$csv = Join-Path $logDir ('trafico_{0:yyyyMMdd_HHmm}.csv' -f (Get-Date))
'hora;subida_kbit_s;bajada_kbit_s;conexiones_de_fuera;cpu_servidor_pct;ram_mb' | Set-Content $csv

$puertos = 44406, 55901, 55902, 55903, 55904, 55905, 55906, 55980
$nucleos = [Environment]::ProcessorCount
$muestras = New-Object System.Collections.Generic.List[object]
$antes = Get-NetAdapterStatistics -Name $Adaptador
$servidor = Get-Process MUnique.OpenMU.Startup -ErrorAction SilentlyContinue | Select-Object -First 1
$cpuAntes = if ($servidor) { $servidor.CPU } else { 0 }
$reloj = [Diagnostics.Stopwatch]::StartNew()
$fin = (Get-Date).AddMinutes($Minutos)

Write-Host "Midiendo en '$csv'. Ctrl+C para cortar."
try {
    while ((Get-Date) -lt $fin) {
        Start-Sleep -Seconds 10
        $segundos = $reloj.Elapsed.TotalSeconds
        $reloj.Restart()
        $ahora = Get-NetAdapterStatistics -Name $Adaptador
        $servidor = Get-Process MUnique.OpenMU.Startup -ErrorAction SilentlyContinue | Select-Object -First 1
        $fuera = @(Get-NetTCPConnection -State Established -ErrorAction SilentlyContinue |
            Where-Object { $_.LocalPort -in $puertos -and $_.RemoteAddress -notmatch '^(127\.|192\.168\.|10\.|::1)' }).Count
        $muestra = [pscustomobject]@{
            Subida = [math]::Round(($ahora.SentBytes - $antes.SentBytes) * 8 / $segundos / 1000)
            Bajada = [math]::Round(($ahora.ReceivedBytes - $antes.ReceivedBytes) * 8 / $segundos / 1000)
            Fuera  = $fuera
            Cpu    = if ($servidor) { [math]::Round(($servidor.CPU - $cpuAntes) / $segundos / $nucleos * 100, 1) } else { 0 }
            Ram    = if ($servidor) { [math]::Round($servidor.WorkingSet64 / 1MB) } else { 0 }
        }
        $antes = $ahora
        $cpuAntes = if ($servidor) { $servidor.CPU } else { 0 }
        $muestras.Add($muestra)
        $linea = '{0:HH:mm:ss};{1};{2};{3};{4};{5}' -f (Get-Date), $muestra.Subida, $muestra.Bajada, $muestra.Fuera, $muestra.Cpu, $muestra.Ram
        Add-Content $csv $linea
        Write-Host ('{0:HH:mm:ss}  subida {1,6} kbit/s  bajada {2,6} kbit/s  de fuera {3}  cpu {4}%' -f (Get-Date), $muestra.Subida, $muestra.Bajada, $muestra.Fuera, $muestra.Cpu)
    }
}
finally {
    if ($muestras.Count -gt 0) {
        $s = $muestras | Measure-Object Subida -Average -Maximum
        $c = $muestras | Measure-Object Cpu -Average -Maximum
        Write-Host ("`nSubida: promedio {0:N0} kbit/s, maximo {1:N0} kbit/s. CPU del servidor: promedio {2:N1} %, maximo {3:N1} %." -f $s.Average, $s.Maximum, $c.Average, $c.Maximum)
    }
}

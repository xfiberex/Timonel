<#
.SYNOPSIS
    Ensaya el instalador de principio a fin: instalar, actualizar con Timonel en la bandeja, desinstalar y negarse a vaciar
    una carpeta ajena.

.DESCRIPTION
    Usa la variante de prueba: no pide permisos, tiene otra identidad, no crea accesos directos y trabaja en una carpeta
    temporal. No toca un Timonel instalado, pero sí hay que cerrarlo antes. Pone un momento un icono en la bandeja.
#>
[CmdletBinding()]
param()

$ErrorActionPreference = "Stop"
. (Join-Path $PSScriptRoot "common.ps1")
if (Get-Process Timonel -ErrorAction SilentlyContinue) { Write-Host "[X] Cierra Timonel antes; mira también en la bandeja." -ForegroundColor Red; exit 1 }

$runKey = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Run"
$previous = (Get-ItemProperty $runKey -ErrorAction SilentlyContinue).Timonel
$work = Join-Path ([IO.Path]::GetTempPath()) "Timonel-setup-test"
if (Test-Path $work) { Remove-Item $work -Recurse -Force }
$app = Join-Path $work "app"
$exe = Join-Path $app "Timonel.exe"
$failures = 0

function Check([string]$what, [bool]$isTrue) {
    if ($isTrue) { Write-Host "[OK] $what" -ForegroundColor Green } else { Write-Host "[X] $what" -ForegroundColor Red; $script:failures++ }
}

# No con -Wait: espera también a los programas que abra el instalador, y uno de ellos es Timonel, que no se cierra solo.
function Wait-Program([Diagnostics.Process]$process, [int]$seconds = 120) {
    # Hay que tocarlo antes de que termine, o PowerShell pierde el código de salida.
    $null = $process.Handle
    if ($process.WaitForExit($seconds * 1000)) { return $process.ExitCode }
    $process.Kill()
    throw "El instalador no ha terminado en $seconds segundos."
}

function Invoke-Setup([string]$file, [string]$folder, [string]$log, [string]$extra = "/update=0") {
    Wait-Program (Start-Process $file $extra, "/VERYSILENT", "/SUPPRESSMSGBOXES", "/NORESTART", "/DIR=`"$folder`"", "/LOG=`"$work\$log.log`"" -PassThru)
}

$publish = New-Publish
try {
    $first = New-Setup $publish "0.0.1" $work -Test
    $second = New-Setup $publish "0.0.2" $work -Test

    Check "Se instala" ((Invoke-Setup $first $app "instalar") -eq 0 -and (Test-Path $exe))
    Check "Lleva las licencias" ((Test-Path "$app\LICENSE") -and (Test-Path "$app\licenses\Microsoft.WindowsAppSDK.WinUI-license.txt") -and (Test-Path "$app\licenses\dotnet-runtime-license.txt"))

    # En la bandeja y sin ventana, que es como más cuesta cerrarlo.
    $env:TIMONEL_DATA = Join-Path $work "datos"
    New-Item -ItemType Directory $env:TIMONEL_DATA | Out-Null
    '{ "KeepInTray": true }' | Set-Content (Join-Path $env:TIMONEL_DATA "settings.json") -Encoding ascii
    $running = Start-Process $exe "--background" -PassThru
    Start-Sleep -Seconds 6
    Check "La copia instalada se abre" (-not $running.HasExited)
    Set-Content (Join-Path $app "sobra.dll") "de una versión anterior"
    Check "Se actualiza encima" ((Invoke-Setup $second $app "actualizar") -eq 0 -and (Test-Path $exe))
    Check "Al actualizar cierra Timonel, también en la bandeja" ($running.HasExited)
    Check "No quedan archivos de la versión anterior" (-not (Test-Path (Join-Path $app "sobra.dll")))
    Check "Los datos siguen ahí" (Test-Path (Join-Path $env:TIMONEL_DATA "settings.json"))

    # Como si se hubiera cortado a mitad de copia: quedan archivos, pero no el ejecutable.
    Remove-Item $exe
    Check "Repara una instalación a medias" ((Invoke-Setup $second $app "reparar") -eq 0 -and (Test-Path $exe))

    # Como cuando se actualiza a sí mismo: al terminar tiene que volver a abrirse.
    $code = Invoke-Setup $second $app "sola" "/update=1"
    Start-Sleep -Seconds 6
    $running = Get-Process Timonel -ErrorAction SilentlyContinue | Where-Object Path -eq $exe | Select-Object -First 1
    Check "Tras actualizarse a sí mismo vuelve a abrirse" ($code -eq 0 -and $null -ne $running)

    # Desinstalar con la app abierta no puede dejarla a medias.
    $uninstaller = Join-Path $app "unins000.exe"
    $null = Wait-Program (Start-Process $uninstaller "/VERYSILENT", "/SUPPRESSMSGBOXES" -PassThru)
    Check "No se desinstala con Timonel abierto" ((Test-Path $exe) -and -not $running.HasExited)
    if (-not $running.HasExited) { $running.Kill(); $running.WaitForExit() }

    Set-ItemProperty $runKey Timonel "`"$exe`" --background"
    $null = Wait-Program (Start-Process $uninstaller "/VERYSILENT", "/SUPPRESSMSGBOXES" -PassThru)
    for ($i = 0; $i -lt 20 -and (Test-Path $app); $i++) { Start-Sleep -Milliseconds 500 }
    Check "Se desinstala entero" (-not (Test-Path $app))
    Check "Deja de abrirse con Windows" ($null -eq (Get-ItemProperty $runKey).Timonel)

    $foreign = New-Item -ItemType Directory (Join-Path $work "ajena")
    Set-Content (Join-Path $foreign "mis cosas.txt") "x"
    Check "No vacía una carpeta ajena" ((Invoke-Setup $first $foreign.FullName "ajena") -ne 0 -and (Test-Path (Join-Path $foreign "mis cosas.txt")))
} finally {
    if ($running -and -not $running.HasExited) { $running.Kill() }
    Remove-Item Env:TIMONEL_DATA -ErrorAction SilentlyContinue
    if ($previous) { Set-ItemProperty $runKey Timonel $previous } else { Remove-ItemProperty $runKey Timonel -ErrorAction SilentlyContinue }
    Remove-Item $publish -Recurse -Force -ErrorAction SilentlyContinue
}

if ($failures -gt 0) { Write-Host "[X] $failures comprobaciones han fallado. Los registros están en $work" -ForegroundColor Red; exit 1 }
Remove-Item $work -Recurse -Force -ErrorAction SilentlyContinue
Write-Host "[OK] El instalador funciona." -ForegroundColor Green

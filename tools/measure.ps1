<#
.SYNOPSIS
    Mide lo que cuesta Timonel: tamaño publicado, arranque, memoria y CPU, abierta, tras muchas vueltas y en la bandeja.

.DESCRIPTION
    Publica en Release en una carpeta temporal y la abre tres veces, cada una con una carpeta de datos nueva y los mismos ajustes, para que
    las cifras no dependan de los de quien mide ni se toquen sus datos:

      1. El arranque, varias veces: hasta que existe la ventana y hasta que enseña el primer dato.
      2. Una visita a cada sección, midiéndolas; después, muchas vueltas seguidas; y minimizada.
      3. En la bandeja, sola y con el Auto-Kill y el Zombie Finder encendidos, que es lo que trabaja durante días. Con unos límites que nadie
         alcanza: no cierran ni avisan de nada.

    MemoriaMB es el conjunto de trabajo privado, la misma cifra que enseña el Administrador de tareas. ReservadaMB es toda la que ha pedido el
    proceso, esté o no en uso: es donde se ve una fuga. PicoMB es lo más que ha llegado a pedir desde que se abrió. La CPU es del equipo
    entero.

    Sus ventanas se ven: tarda unos ocho minutos, y mientras tanto es mejor no usar el equipo. Lo que haya instalado sí cuenta, porque
    Programas y Limpieza lo leen de verdad.

.PARAMETER Seconds
    Lo que dura cada medida.

.PARAMETER Laps
    Las vueltas seguidas a todas las secciones.

.PARAMETER Starts
    Los arranques. El primero se da aparte: es el de una copia recién publicada, que Windows todavía no ha leído, y varía mucho.
#>
[CmdletBinding()]
param([int]$Seconds = 15, [int]$Laps = 20, [int]$Starts = 6)

$ErrorActionPreference = "Stop"
$root = Split-Path $PSScriptRoot -Parent
$work = Join-Path ([IO.Path]::GetTempPath()) "Timonel-measure-$PID"
$out = Join-Path $work "app"
$sections = "processes", "performance", "connections", "programs", "cleanup", "startup", "services", "settings", "home"

Add-Type -Namespace Win -Name Api -MemberDefinition @'
[DllImport("user32.dll")] public static extern bool ShowWindow(System.IntPtr h, int c);
[DllImport("user32.dll")] public static extern bool PostMessage(System.IntPtr h, uint m, System.IntPtr w, System.IntPtr l);
[DllImport("user32.dll")] public static extern bool IsWindowVisible(System.IntPtr h);
[DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern System.IntPtr FindWindowEx(System.IntPtr p, System.IntPtr a, string c, System.IntPtr t);
[DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(System.IntPtr h, out int p);
'@
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
$element = [Windows.Automation.AutomationElement]

# Escrito entero: si cambia lo que viene de fábrica, no cambia lo que se mide.
function New-Data([switch]$Tray, [switch]$Watches) {
    $folder = Join-Path $work ([guid]::NewGuid().ToString("N"))
    New-Item -ItemType Directory $folder | Out-Null
    $settings = [ordered]@{
        Language = "Spanish"; KeepInTray = [bool]$Tray; CheckForNewVersion = $false; NotifyUpdates = $false; Hotkey = $false
        AutoKill = [bool]$Watches; AutoKillMegabytes = 100000000; ZombieFinder = [bool]$Watches; ZombieMinutes = 10000000
    }
    [IO.File]::WriteAllText((Join-Path $folder "settings.json"), (ConvertTo-Json $settings))
    $folder
}

function Start-Timonel([string]$data, [string]$arguments = "") {
    $start = New-Object Diagnostics.ProcessStartInfo((Join-Path $out "Timonel.exe"), $arguments)
    $start.UseShellExecute = $false
    $start.EnvironmentVariables["TIMONEL_DATA"] = $data
    [Diagnostics.Process]::Start($start)
}

# Por su clase, y también escondida: la que Windows llama principal puede no ser la de la app.
function Get-Window($process, [int]$patience = 30) {
    $clock = [Diagnostics.Stopwatch]::StartNew()
    while ($clock.Elapsed.TotalSeconds -lt $patience) {
        if ($process.HasExited) { throw "Timonel se cerró solo, con el código $($process.ExitCode)." }
        $window = [IntPtr]::Zero
        while (($window = [Win.Api]::FindWindowEx([IntPtr]::Zero, $window, "WinUIDesktopWin32WindowClass", [IntPtr]::Zero)) -ne [IntPtr]::Zero) {
            $owner = 0
            [void][Win.Api]::GetWindowThreadProcessId($window, [ref]$owner)
            if ($owner -eq $process.Id) { return $window }
        }
        Start-Sleep -Milliseconds 5
    }
    throw "La ventana no se abrió."
}

# Como cuando se apaga Windows: con la X, si está en la bandeja, solo se escondería, y matarla deja su icono puesto.
function Stop-Timonel($process) {
    if ($process.HasExited) { return }
    try { [void][Win.Api]::PostMessage((Get-Window $process 2), 0x16, [IntPtr]1, [IntPtr]::Zero) } catch { }
    if (-not $process.WaitForExit(5000)) { $process.Kill(); $process.WaitForExit() }
}

function Find-Element($window, [string]$id, [int]$patience = 10) {
    $condition = New-Object Windows.Automation.PropertyCondition($element::AutomationIdProperty, $id)
    $clock = [Diagnostics.Stopwatch]::StartNew()
    do {
        # Mientras la página cambia, UI Automation puede lanzar.
        try { $found = $element::FromHandle($window).FindFirst("Descendants", $condition) } catch { $found = $null }
        if ($found) { return $found }
        Start-Sleep -Milliseconds 20
    } while ($clock.Elapsed.TotalSeconds -lt $patience)
    throw "No se encontró $id."
}

function Open-Section($window, [string]$id, [int]$milliseconds = 3000) {
    (Find-Element $window $id).GetCurrentPattern([Windows.Automation.SelectionItemPattern]::Pattern).Select()
    Start-Sleep -Milliseconds $milliseconds
}

function Measure-Stretch($process, [string]$name) {
    $process.Refresh()
    $cpu = $process.TotalProcessorTime
    $clock = [Diagnostics.Stopwatch]::StartNew()
    Start-Sleep -Seconds $Seconds
    $process.Refresh()
    $percent = ($process.TotalProcessorTime - $cpu).TotalSeconds / $clock.Elapsed.TotalSeconds / [Environment]::ProcessorCount * 100
    $private = (Get-CimInstance Win32_PerfRawData_PerfProc_Process -Filter "IDProcess = $($process.Id)").WorkingSetPrivate
    [pscustomobject]@{
        Estado = $name
        MemoriaMB = [Math]::Round($private / 1MB, 1)
        ReservadaMB = [Math]::Round($process.PrivateMemorySize64 / 1MB, 1)
        PicoMB = [Math]::Round($process.PeakPagedMemorySize64 / 1MB, 1)
        CpuPorciento = [Math]::Round($percent, 2)
    }
}

function Measure-Start {
    $clock = [Diagnostics.Stopwatch]::StartNew()
    $script:app = Start-Timonel (New-Data)
    $window = Get-Window $app
    $shown = $clock.ElapsedMilliseconds

    # El porcentaje de CPU sale con la segunda lectura: cuando está, la página ya sirve.
    $text = Find-Element $window "CpuText" 30
    while (-not $text.Current.Name.EndsWith("%")) {
        if ($clock.Elapsed.TotalSeconds -gt 30) { throw "Inicio no enseña ningún dato." }
        Start-Sleep -Milliseconds 20
    }
    [pscustomobject]@{ Ventana = $shown; Datos = $clock.ElapsedMilliseconds }
    Stop-Timonel $app
}

function Get-Median($values) { $sorted = @($values | Sort-Object); $sorted[[Math]::Floor(($sorted.Count - 1) / 2)] }

$app = $null
$rows = @()
try {
    New-Item -ItemType Directory $work | Out-Null
    & dotnet publish (Join-Path $root "src\Timonel\Timonel.csproj") -c Release --nologo -v q -o $out
    if ($LASTEXITCODE -ne 0) { throw "No se pudo publicar." }
    $size = (Get-ChildItem $out -Recurse -File | Measure-Object Length -Sum).Sum / 1MB

    Write-Host "==> Arranque, $Starts veces" -ForegroundColor Cyan
    $times = @(1..$Starts | ForEach-Object { Measure-Start })

    Write-Host "==> Una visita a cada sección" -ForegroundColor Cyan
    $app = Start-Timonel (New-Data)
    $window = Get-Window $app
    [void](Find-Element $window "CpuText" 30)
    Start-Sleep -Seconds 15   # que el arranque no cuente en Inicio
    $rows += Measure-Stretch $app "Inicio"
    foreach ($visit in @(
            @("Nav_processes", "Procesos", 0), @("ViewDetails", "Detalles", 0), @("Nav_performance", "Rendimiento", 0),
            @("Nav_connections", "Conexiones", 0), @("Nav_services", "Servicios", 0), @("ServicesAll", "Servicios, todos", 0),
            @("Nav_programs", "Programas", 20), @("Nav_startup", "Arranque", 0), @("Nav_cleanup", "Limpieza", 10))) {
        Open-Section $window $visit[0]
        Start-Sleep -Seconds $visit[2]   # la primera visita consulta a winget, o mide las carpetas
        $rows += Measure-Stretch $app $visit[1]
    }

    Write-Host "==> $Laps vueltas a las $($sections.Count) secciones" -ForegroundColor Cyan
    for ($lap = 1; $lap -le $Laps; $lap++) {
        foreach ($section in $sections) { Open-Section $window "Nav_$section" 500 }
    }
    Start-Sleep -Seconds 10   # al cambiar de sección, la app recoge un poco después
    $rows += Measure-Stretch $app "Inicio, tras $Laps vueltas"
    [void][Win.Api]::ShowWindow($window, 6)
    $rows += Measure-Stretch $app "Minimizada"
    Stop-Timonel $app

    Write-Host "==> En la bandeja" -ForegroundColor Cyan
    foreach ($watches in $false, $true) {
        $app = Start-Timonel (New-Data -Tray -Watches:$watches) "--background"
        $window = Get-Window $app
        Start-Sleep -Seconds 15
        if ([Win.Api]::IsWindowVisible($window)) { throw "Timonel no se quedó en la bandeja: sin barra de tareas no se puede medir." }
        $rows += Measure-Stretch $app $(if ($watches) { "Bandeja, con vigilancias" } else { "Bandeja" })
        Stop-Timonel $app
    }
} catch {
    Write-Host "[X] $($_.Exception.Message)" -ForegroundColor Red
    exit 1
} finally {
    if ($app) { Stop-Timonel $app }

    # Solo lo suyo: la carpeta lleva el número de este proceso.
    if (Test-Path $work) { Remove-Item $work -Recurse -Force -ErrorAction SilentlyContinue }
}

"Publicado: {0:N1} MB" -f $size
"Arranque, el primero: ventana en $($times[0].Ventana) ms, datos en $($times[0].Datos) ms"
if ($Starts -gt 1) {
    $next = $times[1..($Starts - 1)]
    "Arranque, mediana de los $($next.Count) siguientes: ventana en $(Get-Median $next.Ventana) ms, datos en $(Get-Median $next.Datos) ms"
}
$rows | Format-Table -AutoSize

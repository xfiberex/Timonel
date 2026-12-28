<#
.SYNOPSIS
    Mide lo que cuesta Timonel: tamaño publicado, arranque, memoria y CPU, abierta y minimizada.

.DESCRIPTION
    Publica en Release en una carpeta temporal, abre la app, recorre sus secciones y la cierra: unos dos minutos. La memoria es el conjunto de
    trabajo privado, la misma cifra que enseña el Administrador de tareas. El arranque es hasta que existe la ventana,
    no hasta que está pintada.
#>
[CmdletBinding()]
param([int]$Seconds = 15)

$ErrorActionPreference = "Stop"
$root = Split-Path $PSScriptRoot -Parent
$out = Join-Path ([IO.Path]::GetTempPath()) "Timonel-measure"

Add-Type -Namespace Win -Name Api -MemberDefinition '[DllImport("user32.dll")] public static extern bool ShowWindow(System.IntPtr h, int c);'

Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes

# Por su clase: la que Windows llama principal puede no ser la de la app.
function Get-AppWindow($process) {
    $type = [Windows.Automation.AutomationElement]
    $condition = New-Object Windows.Automation.AndCondition(
        (New-Object Windows.Automation.PropertyCondition($type::ProcessIdProperty, $process.Id)),
        (New-Object Windows.Automation.PropertyCondition($type::ClassNameProperty, "WinUIDesktopWin32WindowClass")))
    $window = $type::RootElement.FindFirst("Children", $condition)
    if (-not $window) { throw "No se encontró la ventana." }
    $window
}

function Open-Section($process, [string]$id) {
    $root = Get-AppWindow $process
    $condition = New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::AutomationIdProperty, $id)
    $item = $root.FindFirst("Descendants", $condition)
    if (-not $item) { throw "No se encontró la sección $id." }
    $item.GetCurrentPattern([Windows.Automation.SelectionItemPattern]::Pattern).Select()
    Start-Sleep -Seconds 3
}

function Get-PrivateMB([int]$id) {
    $row = Get-CimInstance Win32_PerfRawData_PerfProc_Process -Filter "IDProcess = $id"
    [Math]::Round($row.WorkingSetPrivate / 1MB, 1)
}

function Measure-Stretch($process, [string]$name) {
    $process.Refresh()
    $cpu = $process.TotalProcessorTime
    $clock = [Diagnostics.Stopwatch]::StartNew()
    Start-Sleep -Seconds $Seconds
    $process.Refresh()
    $percent = ($process.TotalProcessorTime - $cpu).TotalSeconds / $clock.Elapsed.TotalSeconds / [Environment]::ProcessorCount * 100
    [pscustomobject]@{ Estado = $name; MemoriaMB = Get-PrivateMB $process.Id; CpuPorciento = [Math]::Round($percent, 2) }
}

# Con otro abierto, el que se mide le cedería el sitio y terminaría al momento.
if (Get-Process Timonel -ErrorAction SilentlyContinue) { Write-Host "[X] Cierra Timonel antes de medir; mira también en la bandeja." -ForegroundColor Red; exit 1 }

if (Test-Path $out) { Remove-Item $out -Recurse -Force }
& dotnet publish (Join-Path $root "src\Timonel\Timonel.csproj") -c Release --nologo -v q -o $out
if ($LASTEXITCODE -ne 0) { Write-Host "[X] No se pudo publicar." -ForegroundColor Red; exit 1 }

$size = (Get-ChildItem $out -Recurse -File | Measure-Object Length -Sum).Sum / 1MB
$clock = [Diagnostics.Stopwatch]::StartNew()
$app = Start-Process (Join-Path $out "Timonel.exe") -PassThru
try {
    while ($app.MainWindowHandle -eq 0) {
        if ($app.HasExited -or $clock.Elapsed.TotalSeconds -gt 30) { Write-Host "[X] La ventana no se abrió." -ForegroundColor Red; exit 1 }
        Start-Sleep -Milliseconds 10
        $app.Refresh()
    }
    $startup = $clock.ElapsedMilliseconds
    Start-Sleep -Seconds 3

    $rows = @(Measure-Stretch $app "Inicio")
    Open-Section $app "Nav_processes"
    $rows += Measure-Stretch $app "Procesos"
    Open-Section $app "ViewDetails"
    $rows += Measure-Stretch $app "Detalles"
    Open-Section $app "Nav_performance"
    $rows += Measure-Stretch $app "Rendimiento"
    Open-Section $app "Nav_connections"
    $rows += Measure-Stretch $app "Conexiones"
    Open-Section $app "Nav_services"
    $rows += Measure-Stretch $app "Servicios"
    Open-Section $app "ServicesAll"
    $rows += Measure-Stretch $app "Servicios, todos"
    Open-Section $app "Nav_programs"
    Start-Sleep -Seconds 20   # la primera visita consulta a winget
    $rows += Measure-Stretch $app "Programas"
    Open-Section $app "Nav_startup"
    $rows += Measure-Stretch $app "Arranque"
    Open-Section $app "Nav_cleanup"
    Start-Sleep -Seconds 10   # la primera visita mide las carpetas
    $rows += Measure-Stretch $app "Limpieza"
    [void][Win.Api]::ShowWindow([IntPtr](Get-AppWindow $app).Current.NativeWindowHandle, 6)
    $rows += Measure-Stretch $app "Minimizada"
} finally {
    if (-not $app.HasExited) {
        [void]$app.CloseMainWindow()
        if (-not $app.WaitForExit(5000)) { $app.Kill() }
    }
    if (Test-Path $out) { Remove-Item $out -Recurse -Force -ErrorAction SilentlyContinue }
}

"Publicado: {0:N1} MB" -f $size
"Arranque hasta la ventana: $startup ms"
$rows | Format-Table -AutoSize

# Recorrido de auditoria: abre la compilacion Debug de Timonel aislada (datos, registro y winget de mentira) y guarda,
# por pantalla, captura, arbol de UI Automation y orden de tabulacion. Solo pulsa pestanas y el winget de mentira.
param(
    [Parameter(Mandatory)][string]$Exe,
    [Parameter(Mandatory)][string]$OutDir,
    [ValidateSet('Spanish', 'English')][string]$Language = 'Spanish',
    [ValidateSet('actual', 'contrario')][string]$Theme = 'actual',
    [int]$Width = 0, [int]$Height = 0,
    [switch]$Tabs, [switch]$Actions, [int]$Loops = 0, [switch]$Dialogs, [string]$Section = ""
)
$ErrorActionPreference = 'Stop'
try { [Console]::OutputEncoding = New-Object System.Text.UTF8Encoding($false) } catch { }
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes, System.Windows.Forms, System.Drawing
Add-Type @'
using System; using System.Runtime.InteropServices;
public static class W {
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr h, IntPtr hdc, uint flags);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr a, int x, int y, int cx, int cy, uint f);
    [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr h, int attr, out RECT r, int size);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr SendMessageTimeout(IntPtr h, uint msg, UIntPtr w, string l, uint flags, uint timeout, out UIntPtr result);
}
'@
[void][W]::SetProcessDPIAware()
$AE = [Windows.Automation.AutomationElement]; $TS = [Windows.Automation.TreeScope]
New-Item -ItemType Directory -Force $OutDir | Out-Null
$utf = New-Object System.Text.UTF8Encoding($true)
$log = New-Object 'System.Collections.Generic.List[string]'
function Say([string]$t) { $log.Add($t); Write-Host $t }

# --- Entorno de mentira, en la carpeta temporal ---
$id = [guid]::NewGuid().ToString('N')
$data = Join-Path ([IO.Path]::GetTempPath()) "timonel-auditoria-$id"
$key = "Software\Timonel.Tests\$id"
New-Item -ItemType Directory -Force $data, "$data\temp\viejo", "$data\local" | Out-Null
$extra = if ($Dialogs) { ", ""ExcludedUpdates"": [""Prueba.Uno"", ""Prueba.Dos""], ""ProtectedPrograms"": [""PING"", ""PRUEBA""]" } else { "" }
[IO.File]::WriteAllText("$data\settings.json", "{ ""Language"": ""$Language"", ""CheckForNewVersion"": false$extra }")
[IO.File]::WriteAllBytes("$data\temp\viejo\a.tmp", (New-Object byte[] 5000000))
(Get-Item "$data\temp\viejo\a.tmp").LastWriteTime = (Get-Date).AddDays(-30); (Get-Item "$data\temp\viejo").LastWriteTime = (Get-Date).AddDays(-30)
[IO.File]::WriteAllText("$data\winget.ps1", @'
[Console]::OutputEncoding = [Text.Encoding]::UTF8
if ($args[0] -eq 'search') {
    Write-Host 'Nombre  Id             Version Coincidencia Origen'
    Write-Host '--------------------------------------------------'
    Write-Host 'Bruma   Prueba.Bruma   1.0.0   Tag: bruma   winget'
    Write-Host 'Darsena Prueba.Darsena 2.0.0                winget'
    exit 0
}
if ($args[0] -eq 'list') {
    Write-Host 'Nombre      Id                                    Version Disponible Origen'
    Write-Host '---------------------------------------------------------------------------'
    Write-Host 'Bruma       Prueba.Bruma                          1.0.0              winget'
    exit 0
}
if ($args -notcontains '--id') {
    Write-Host 'Nombre     Id           Version Disponible Origen'
    Write-Host '--------------------------------------------------'
    Write-Host 'Aldaba     Prueba.Uno   1.0.0   2.0.0      winget'
    Write-Host 'Brujula    Prueba.Dos   1.0.0   1.1.0      winget'
    Write-Host 'Cabrestante Prueba.Tres Unknown 3.0.0      winget'
    exit 0
}
Write-Host 'Descargando https://example.test/instalador.exe'
1..40 | ForEach-Object { [Console]::Write("`r  $_.0 MB / 40.0 MB"); Start-Sleep -Milliseconds 125 }
Write-Host ''
Write-Host 'Iniciando la instalacion...'
Start-Sleep -Milliseconds 800
if ($args -contains 'Prueba.Dos') { exit -1978334975 }
exit 0
'@, $utf)
[IO.File]::WriteAllText("$data\winget.cmd", "@powershell -NoProfile -ExecutionPolicy Bypass -File ""%~dp0winget.ps1"" %*`r`n@exit /b %ERRORLEVEL%`r`n")
$run = [Microsoft.Win32.Registry]::CurrentUser.CreateSubKey("$key\user\Software\Microsoft\Windows\CurrentVersion\Run")
$run.SetValue('Prueba', "$env:SystemRoot\System32\notepad.exe"); $run.Close()

$themeKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize'
$original = [int](Get-ItemProperty $themeKey).AppsUseLightTheme
function Set-AppTheme([int]$light) {
    Set-ItemProperty $themeKey -Name AppsUseLightTheme -Value $light -Type DWord
    $r = [UIntPtr]::Zero
    [void][W]::SendMessageTimeout([IntPtr]0xffff, 0x001A, [UIntPtr]::Zero, 'ImmersiveColorSet', 2, 3000, [ref]$r)
}

function Find([string]$name, [int]$seconds = 12) {
    $c = New-Object Windows.Automation.PropertyCondition($AE::AutomationIdProperty, $name)
    $end = (Get-Date).AddSeconds($seconds)
    do { try { $e = $script:root.FindFirst($TS::Descendants, $c); if ($e) { return $e } } catch { }; Start-Sleep -Milliseconds 200 } while ((Get-Date) -lt $end)
    $null
}
function Pick([string]$name) {
    $e = Find $name $(if ($name -like "Nav_*") { 1 } else { 12 })
    if (-not $e -and $name -like "Nav_*") {
        # Ventana estrecha: el menu esta plegado.
        $b = Find "PART_PaneToggleButton" 3
        if ($b) { $b.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke(); Start-Sleep 1; $e = Find $name 5 }
    }
    if (-not $e) { Say "NO ENCONTRADO: $name"; return }
    $p = $null
    if ($e.TryGetCurrentPattern([Windows.Automation.SelectionItemPattern]::Pattern, [ref]$p)) { $p.Select() }
    elseif ($e.TryGetCurrentPattern([Windows.Automation.InvokePattern]::Pattern, [ref]$p)) { $p.Invoke() }
    else { Say "SIN PATRON: $name" }
}
function Shot([string]$name) {
    $w = New-Object W+RECT; $v = New-Object W+RECT
    [void][W]::GetWindowRect($script:hwnd, [ref]$w)
    if ([W]::DwmGetWindowAttribute($script:hwnd, 9, [ref]$v, 16) -ne 0) { $v = $w }
    $bmp = New-Object System.Drawing.Bitmap(($w.Right - $w.Left), ($w.Bottom - $w.Top))
    $g = [System.Drawing.Graphics]::FromImage($bmp); $hdc = $g.GetHdc(); $ok = [W]::PrintWindow($script:hwnd, $hdc, 2); $g.ReleaseHdc($hdc); $g.Dispose()
    $crop = New-Object System.Drawing.Rectangle(($v.Left - $w.Left), ($v.Top - $w.Top), ($v.Right - $v.Left), ($v.Bottom - $v.Top))
    $img = $bmp.Clone($crop, $bmp.PixelFormat); $bmp.Dispose()
    $img.Save((Join-Path $OutDir "$name.png"), [System.Drawing.Imaging.ImageFormat]::Png); $img.Dispose()
    if (-not $ok) { Say "PrintWindow fallo en $name" }
}
function Tree($e, [int]$depth, $out) {
    if ($depth -gt 22) { return }
    try { $c = $e.Current } catch { return }
    $type = $c.ControlType.ProgrammaticName.Replace('ControlType.', '')
    $b = $c.BoundingRectangle
    $size = if ($b.IsEmpty) { '-' } else { '{0}x{1}' -f [int]$b.Width, [int]$b.Height }
    $out.Add(('  ' * $depth) + "$type | name=[$($c.Name)] | id=[$($c.AutomationId)] | foco=$($c.IsKeyboardFocusable) | activo=$($c.IsEnabled) | $size | fuera=$($c.IsOffscreen) | ayuda=[$($c.HelpText)] | tecla=[$($c.AcceleratorKey)$($c.AccessKey)]")
    $walker = [Windows.Automation.TreeWalker]::ControlViewWalker
    $child = $walker.GetFirstChild($e); $rows = 0
    while ($child) {
        $isRow = $false; try { $isRow = $child.Current.ControlType -eq [Windows.Automation.ControlType]::ListItem -and $type -eq 'List' } catch { }
        if ($isRow) { $rows++ }
        if ($rows -gt 3) { $out.Add(('  ' * ($depth + 1)) + '... mas filas'); break }
        Tree $child ($depth + 1) $out
        $child = $walker.GetNextSibling($child)
    }
}
function TabWalk([string]$name) {
    [void][W]::SetForegroundWindow($script:hwnd); Start-Sleep -Milliseconds 400
    $order = New-Object 'System.Collections.Generic.List[string]'
    for ($i = 1; $i -le 32; $i++) {
        # Solo si Timonel esta delante: si no, la tecla iria a otro programa.
        if ([W]::GetForegroundWindow() -ne $script:hwnd) { $order.Add('Timonel no esta delante: no se envian teclas'); break }
        [System.Windows.Forms.SendKeys]::SendWait('{TAB}'); Start-Sleep -Milliseconds 120
        try {
            $f = $AE::FocusedElement.Current
            $order.Add(('{0,2}. {1} | [{2}] | id=[{3}]' -f $i, $f.ControlType.ProgrammaticName.Replace('ControlType.', ''), $f.Name, $f.AutomationId))
        } catch { $order.Add("$i. (sin foco legible)") }
        if ($i -eq 9) { Shot "$name-foco" }
    }
    [IO.File]::WriteAllLines((Join-Path $OutDir "$name-tab.txt"), $order, $utf)
}
function Screen([string]$name, [int]$wait = 2) {
    Start-Sleep -Seconds $wait
    Shot $name
    $t = New-Object 'System.Collections.Generic.List[string]'
    Tree $script:root 0 $t
    [IO.File]::WriteAllLines((Join-Path $OutDir "$name-arbol.txt"), $t, $utf)
    if ($Tabs) { TabWalk $name }
    Say "ok $name ($($t.Count) elementos)"
}

$proc = $null
try {
    if ($Theme -eq 'contrario') { Set-AppTheme (1 - $original); Start-Sleep 1 }
    $start = New-Object Diagnostics.ProcessStartInfo($Exe); $start.UseShellExecute = $false
    $start.EnvironmentVariables['TIMONEL_DATA'] = $data
    $start.EnvironmentVariables['TIMONEL_WINGET'] = "$data\winget.cmd"
    $start.EnvironmentVariables['TIMONEL_REGISTRY'] = $key
    $proc = [Diagnostics.Process]::Start($start)
    $c = New-Object Windows.Automation.AndCondition((New-Object Windows.Automation.PropertyCondition($AE::ProcessIdProperty, $proc.Id)), (New-Object Windows.Automation.PropertyCondition($AE::ClassNameProperty, 'WinUIDesktopWin32WindowClass')))
    $end = (Get-Date).AddSeconds(30); $script:root = $null
    while (-not $script:root -and (Get-Date) -lt $end) { Start-Sleep -Milliseconds 200; $script:root = $AE::RootElement.FindFirst($TS::Children, $c) }
    if (-not $script:root) { throw 'La ventana no se abrio.' }
    $script:hwnd = [IntPtr]$script:root.Current.NativeWindowHandle
    if ($Width) { [void][W]::SetWindowPos($script:hwnd, [IntPtr]::Zero, 40, 40, $Width, $Height, 0x14) }
    Start-Sleep 3

    if ($Dialogs) {
        # Se alcanzan con el teclado los botones de las filas de estos dialogos?
        foreach ($case in @('Nav_programs', 'Actualizaciones ocultas'), @('Nav_processes', 'Protegidos')) {
            Pick $case[0]; Start-Sleep 4; Pick 'More'; Start-Sleep 1
            $q = New-Object Windows.Automation.PropertyCondition($AE::NameProperty, $case[1])
            $item = $script:root.FindFirst($TS::Descendants, $q)
            if (-not $item) { Say "sin menu: $($case[1])"; continue }
            $item.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke(); Start-Sleep 2
            Shot "dialogo-$($case[0])"; [void][W]::SetForegroundWindow($script:hwnd); Start-Sleep -Milliseconds 400
            foreach ($k in '', '{TAB}', '{TAB}', '{TAB}', '{TAB}', '+{TAB}', '+{TAB}', '{DOWN}', '{TAB}', '{RIGHT}') {
                if ([W]::GetForegroundWindow() -ne $script:hwnd) { Say 'no esta delante'; break }
                if ($k) { [System.Windows.Forms.SendKeys]::SendWait($k); Start-Sleep -Milliseconds 300 }
                $f = $AE::FocusedElement.Current
                Say "$($case[1]) | tecla [$k] -> $($f.ControlType.ProgrammaticName) [$($f.Name)] id=[$($f.AutomationId)]"
            }
            Shot "dialogo-$($case[0])-foco"
            $b = Find 'CloseButton' 3; if ($b) { $b.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke() }; Start-Sleep 1
        }
        return
    }
    if ($Section) {
        # Memoria privada alternando Inicio y una sola seccion. Al cambiar de seccion la app ya recoge por su cuenta.
        function Mem { $proc.Refresh(); [math]::Round($proc.PrivateMemorySize64 / 1MB, 1) }
        $values = @()
        $total = if ($Loops) { $Loops } else { 40 }
        for ($n = 0; $n -le $total; $n++) {
            if ($n) { Pick "Nav_$Section"; Start-Sleep -Milliseconds 500; Pick 'Nav_home'; Start-Sleep -Milliseconds 500 }
            if ($n % ($total / 4) -eq 0) { Start-Sleep 5; $values += Mem }
        }
        Start-Sleep 20; $rest = Mem
        $script:root.GetCurrentPattern([Windows.Automation.WindowPattern]::Pattern).SetWindowVisualState("Minimized"); Start-Sleep 15; $min = Mem
        $ws = [math]::Round((Get-CimInstance Win32_PerfRawData_PerfProc_Process -Filter "IDProcess = $($proc.Id)").WorkingSetPrivate / 1MB, 1)
        Say "$Section, 20 s en reposo: $rest; minimizada 15 s: $min (conjunto de trabajo privado: $ws)"
        Say "$Section, MB en 5 lecturas hasta $total visitas: $($values -join ' / ')"
        return
    }
    if ($Loops) {
        # 1. Desplazar con el teclado las paginas sin controles enfocables.
        function ScrollOf { $q = New-Object Windows.Automation.PropertyCondition($AE::IsScrollPatternAvailableProperty, $true)
            foreach ($s in $script:root.FindAll($TS::Descendants, $q)) { $p = $s.GetCurrentPattern([Windows.Automation.ScrollPattern]::Pattern); if ($p.Current.VerticallyScrollable) { return [math]::Round($p.Current.VerticalScrollPercent) } }; 'sin desplazamiento' }
        foreach ($sec in 'Nav_performance', 'Nav_settings') {
            Pick $sec; Start-Sleep 3; [void][W]::SetForegroundWindow($script:hwnd); Start-Sleep -Milliseconds 400
            $r = "$sec antes=$(ScrollOf)"
            foreach ($k in '{PGDN}', '{DOWN}', '{END}', '{TAB}{PGDN}', '{TAB}{PGDN}', '{TAB}{PGDN}') {
                if ([W]::GetForegroundWindow() -ne $script:hwnd) { $r += ' (no esta delante)'; break }
                [System.Windows.Forms.SendKeys]::SendWait($k); Start-Sleep -Milliseconds 500; $r += " | $k -> $(ScrollOf)"
            }
            Say $r
        }
        # 2. Memoria tras muchas visitas.
        function Mem { $proc.Refresh(); '{0:N1} MB privados, {1} identificadores' -f ($proc.PrivateMemorySize64 / 1MB), $proc.HandleCount }
        Pick 'Nav_home'; Start-Sleep 10; Say "vuelta 0: $(Mem)"
        for ($n = 1; $n -le $Loops; $n++) {
            foreach ($sec in 'Nav_processes', 'Nav_services', 'Nav_programs', 'Nav_startup', 'Nav_home') { Pick $sec; Start-Sleep -Milliseconds 700 }
            if ($n % 10 -eq 0) { Start-Sleep 10; Say "vuelta ${n}: $(Mem)" }
        }
        return
    }
    Screen '01-inicio' 2
    Pick 'Nav_processes'; Screen '02-procesos' 4
    Pick 'ViewDevelopment'; Screen '03-desarrollo'
    Pick 'ViewDetails'; Screen '04-detalles'
    Pick 'ViewUsers'; Screen '05-usuarios'
    Pick 'Nav_performance'; Screen '06-rendimiento' 10
    Pick 'Nav_connections'; Screen '07-conexiones' 3
    Pick 'ViewPorts'; Screen '08-puertos'
    Pick 'ViewRemote'; Screen '09-remotas'
    Pick 'Nav_programs'; Screen '10-actualizaciones' 5
    if ($Actions) {
        Pick 'UpdateAll'; Start-Sleep 1; Shot '10b-actualizar-pregunta'
        $b = Find 'PrimaryButton' 2; if ($b) { $b.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke() }
        Screen '10c-actualizando' 3
        Start-Sleep 14; Screen '10d-actualizado' 1
    }
    Pick 'TabCatalogue'; Screen '11-catalogo'
    Pick 'TabInstalled'; Screen '12-instalados' 4
    Pick 'Nav_cleanup'; Screen '13-temporales' 4
    Pick 'TabLarge'; Screen '14-grandes'
    Pick 'Nav_startup'; Screen '15-arranque' 3
    Pick 'Nav_services'; Screen '16-servicios' 3
    Pick 'ServicesAll'; Screen '17-servicios-todos'
    Pick 'Nav_settings'; Screen '18-ajustes'
    $sc = New-Object Windows.Automation.PropertyCondition($AE::IsScrollPatternAvailableProperty, $true)
    foreach ($s in $script:root.FindAll($TS::Descendants, $sc)) {
        $p = $s.GetCurrentPattern([Windows.Automation.ScrollPattern]::Pattern)
        if ($p.Current.VerticallyScrollable) { $p.SetScrollPercent(-1, 100) }
    }
    Start-Sleep 1; Shot '19-ajustes-final'
}
catch { Say "ERROR: $($_.Exception.Message) en $($_.InvocationInfo.ScriptLineNumber)" }
finally {
    if ($Theme -eq 'contrario') { Set-AppTheme $original }
    if ($proc -and -not $proc.HasExited) {
        try { $script:root.GetCurrentPattern([Windows.Automation.WindowPattern]::Pattern).Close() } catch { }
        if (-not $proc.WaitForExit(6000)) { $proc.Kill(); Say 'La app se tuvo que matar' }
    }
    if ($proc) { Say "codigo de salida: $($proc.ExitCode)" }
    if (Test-Path "$data\crash.log") { Copy-Item "$data\crash.log" $OutDir; Say 'HAY crash.log' }
    Start-Sleep 1
    Remove-Item $data -Recurse -Force -ErrorAction SilentlyContinue
    [Microsoft.Win32.Registry]::CurrentUser.DeleteSubKeyTree($key, $false)
    Say "tema ahora: $([int](Get-ItemProperty $themeKey).AppsUseLightTheme) (original $original)"
    [IO.File]::WriteAllLines((Join-Path $OutDir 'recorrido.log'), $log, $utf)
}

<#
.SYNOPSIS
    Verificación del repositorio: compilación sin advertencias, estilo, pruebas y dependencias vulnerables.

.PARAMETER Full
    Añade los UI tests, que abren la app publicada en nativo, como la que se instala. Necesitan las herramientas de C++ de Visual
    Studio y una sesión de escritorio, pero corren en uno aparte: no se ven, no
    quitan el foco y no mueven el ratón.
#>
[CmdletBinding()]
param([switch]$Full)

# Los programas nativos se comprueban por su código de salida. En PowerShell 5.1, con Stop, uno que escriba en stderr
# aborta el script aunque termine bien.
$ErrorActionPreference = "Continue"
$solution = Join-Path $PSScriptRoot "Timonel.slnx"

function Step([string]$name, [scriptblock]$command) {
    Write-Host "==> $name" -ForegroundColor Cyan
    & $command
    if ($LASTEXITCODE -ne 0) { Write-Host "[X] $name" -ForegroundColor Red; exit 1 }
}

# Sin esto, un filtro que no encuentra nada, o un adaptador que no carga, acaba en verde.
$orFail = "RunConfiguration.TreatNoTestsAsError=true"

# Lo que no se ha podido probar aquí, para decirlo al final: en medio de la salida no se ve.
$skipped = New-Object Collections.Generic.List[string]
function Add-Skipped($output) {
    $output | Select-String '(\S+) \[SKIP\]' | ForEach-Object { $skipped.Add($_.Matches[0].Groups[1].Value) }
}

. (Join-Path $PSScriptRoot "tools\keep-awake.ps1")
$awake = Set-KeepAwake
try {
    Step "Paquetes (los de packages.lock.json)" {
        dotnet restore $solution --locked-mode -v q
        if ($LASTEXITCODE -ne 0) {
            Write-Host "Si has cambiado un paquete o el SDK de .NET, ejecuta «dotnet restore --force-evaluate», mira qué cambia en los packages.lock.json y súbelos." -ForegroundColor Yellow
            $global:LASTEXITCODE = 1
        }
    }
    Step "Compilación (advertencias = error)" { dotnet build $solution --no-restore --nologo -v q -warnaserror }
    Step "Formato" { dotnet format whitespace $solution --verify-no-changes --no-restore }
    Step "Estilo" { dotnet format style $solution --verify-no-changes --no-restore }
    Step "Analizadores" { dotnet format analyzers $solution --verify-no-changes --no-restore }
    Step "Pruebas unitarias" {
        dotnet test (Join-Path $PSScriptRoot "tests\Timonel.Tests") --nologo --no-build --blame-hang-timeout 5m --blame-hang-dump-type none "--" $orFail |
            Tee-Object -Variable output
        Add-Skipped $output
    }

    # Este comando devuelve 0 aunque encuentre algo: hay que mirar su salida.
    Step "Dependencias vulnerables" {
        $script:report = dotnet list $solution package --vulnerable --include-transitive
    }
    if ($report -match '^\s*>\s') { $report; Write-Host "[X] Hay dependencias vulnerables." -ForegroundColor Red; exit 1 }

    if ($Full) {
        # Compilada en Debug, que es donde están el winget, el registro y la papelera de mentira.
        $native = Join-Path $PSScriptRoot "src\Timonel\bin\Debug\nativa"
        Step "App nativa" { dotnet publish (Join-Path $PSScriptRoot "src\Timonel\Timonel.csproj") -c Debug --nologo -v q -o $native }

        # Por grupos y a la vez, cada uno en su escritorio: así no se quitan el foco. El último es todo lo que no está en los demás.
        Step "UI tests" {
            $groups = @(@("DevelopmentTests", "HotkeyConflictTests", "ServicesTests"), @("ProcessesTests"), @("ProgramsTests", "StartupTests"), @("ConnectionsTests", "MeterTests"), @("TrayTests"))
            $filters = @($groups | ForEach-Object { ($_ | ForEach-Object { "FullyQualifiedName~UiTests.$_" }) -join "|" })
            $filters += ($groups | ForEach-Object { $_ } | ForEach-Object { "FullyQualifiedName!~UiTests.$_" }) -join "&"
            $jobs = $filters | ForEach-Object {
                Start-Job -ArgumentList $PSScriptRoot, $_, (Join-Path $native "Timonel.exe"), $orFail -ScriptBlock {
                    param($root, $filter, $app, $orFail)
                    $env:TIMONEL_APP = $app
                    & "$root\tools\run-hidden.ps1" "dotnet test `"$root\tests\Timonel.UiTests`" --nologo --no-build --blame-hang-timeout 5m --blame-hang-dump-type none --filter `"$filter`" -- $orFail"
                    if ($LASTEXITCODE -ne 0) { throw "UI tests: $filter" }
                }
            }
            $jobs | Wait-Job | Receive-Job -ErrorAction SilentlyContinue | Tee-Object -Variable output
            $failed = @($jobs | Where-Object State -ne "Completed").Count
            $jobs | Remove-Job
            Add-Skipped $output

            # Al final y por su nombre: con tantos grupos, lo que falló queda muy arriba.
            if ($failed) {
                Write-Host "Han fallado:" -ForegroundColor Red
                $output | Select-String '(\S+) \[FAIL\]' | ForEach-Object { $_.Matches[0].Groups[1].Value } | Sort-Object -Unique |
                    ForEach-Object { Write-Host "    $_" -ForegroundColor Red }
            }
            $global:LASTEXITCODE = $failed
        }
    } else {
        Write-Host "[!] UI tests no ejecutados (usa -Full)." -ForegroundColor Yellow
    }

    if ($skipped.Count) {
        Write-Host "[!] Sin probar en este equipo:" -ForegroundColor Yellow
        $skipped | Sort-Object -Unique | ForEach-Object { Write-Host "    $_" -ForegroundColor Yellow }
    }
    Write-Host "[OK] Verificación completada." -ForegroundColor Green
} finally {
    $null = Set-KeepAwake $awake
}

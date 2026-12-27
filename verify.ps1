<#
.SYNOPSIS
    Verificación del repositorio: compilación sin advertencias, estilo, pruebas y dependencias vulnerables.

.PARAMETER Full
    Añade los UI tests, que abren la app real. Necesitan una sesión de escritorio, pero corren en uno aparte: no se ven, no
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

Step "Compilación (advertencias = error)" { dotnet build $solution --nologo -v q -warnaserror }
Step "Estilo" { dotnet format style $solution --verify-no-changes --no-restore }
Step "Analizadores" { dotnet format analyzers $solution --verify-no-changes --no-restore }
Step "Pruebas unitarias" { dotnet test (Join-Path $PSScriptRoot "tests\Timonel.Tests") --nologo --no-build }

# Este comando devuelve 0 aunque encuentre algo: hay que mirar su salida.
Step "Dependencias vulnerables" {
    $script:report = dotnet list $solution package --vulnerable --include-transitive
}
if ($report -match '^\s*>\s') { $report; Write-Host "[X] Hay dependencias vulnerables." -ForegroundColor Red; exit 1 }

if ($Full) {
    Step "UI tests" {
        & (Join-Path $PSScriptRoot "tools\run-hidden.ps1") "dotnet test `"$PSScriptRoot\tests\Timonel.UiTests`" --nologo --no-build"
    }
} else {
    Write-Host "[!] UI tests no ejecutados (usa -Full)." -ForegroundColor Yellow
}

Write-Host "[OK] Verificación completada." -ForegroundColor Green

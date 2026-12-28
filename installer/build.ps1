<#
.SYNOPSIS
    Publica Timonel y compila su instalador, en installer\Output, con su SHA-256 al lado.

.DESCRIPTION
    Necesita Inno Setup 6 (winget install JRSoftware.InnoSetup). La versión es la de Directory.Build.props. Sin certificado, el
    instalador sale sin firmar, y Windows avisará de que no conoce al editor.
#>
[CmdletBinding()]
param()

$ErrorActionPreference = "Stop"
. (Join-Path $PSScriptRoot "common.ps1")

$publish = New-Publish
try {
    $setup = New-Setup $publish (Get-Version) (Join-Path $PSScriptRoot "Output")
} finally {
    Remove-Item $publish -Recurse -Force -ErrorAction SilentlyContinue
}

$hash = (Get-FileHash $setup -Algorithm SHA256).Hash
"$hash *$(Split-Path $setup -Leaf)" | Out-File "$setup.sha256" -Encoding ascii
Write-Host ("[OK] {0} ({1:N1} MB)" -f $setup, ((Get-Item $setup).Length / 1MB)) -ForegroundColor Green
Write-Host "     SHA-256 $hash"

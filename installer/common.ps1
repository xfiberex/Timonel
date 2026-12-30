# Lo que comparten build.ps1, test.ps1 y release.ps1.

$root = Split-Path $PSScriptRoot -Parent

function Get-Version {
    $version = ([xml](Get-Content (Join-Path $root "Directory.Build.props") -Raw -Encoding UTF8)).Project.PropertyGroup.Version | Where-Object { $_ }
    if ($version -notmatch '^\d+\.\d+\.\d+$') { throw "La versión de Directory.Build.props no es X.Y.Z." }
    $version
}

# Publica en una carpeta temporal y añade las licencias de lo que viaja dentro. Devuelve la carpeta.
function New-Publish {
    $out = Join-Path ([IO.Path]::GetTempPath()) "Timonel-installer-$([guid]::NewGuid().ToString('N').Substring(0, 8))"
    & dotnet publish (Join-Path $root "src\Timonel\Timonel.csproj") -c Release --nologo -v q -p:DebugType=none -p:RestoreLockedMode=true -o $out | Out-Host
    if ($LASTEXITCODE -ne 0) { throw "No se pudo publicar. Hacen falta las herramientas de C++ de Visual Studio." }

    # Con .NET dentro o al lado, cualquier programa del usuario podría meter su código en el proceso elevado. Ver Timonel.csproj.
    if (Test-Path (Join-Path $out "Timonel.dll")) { throw "Lo publicado no es nativo." }

    Copy-Item (Join-Path $root "LICENSE"), (Join-Path $root "LICENSE-EXCEPTION.md"), (Join-Path $root "THIRD-PARTY-NOTICES.txt") $out
    $licenses = New-Item -ItemType Directory (Join-Path $out "licenses")
    Copy-Item (Join-Path $PSScriptRoot "license.dotnet.txt") (Join-Path $licenses "dotnet-runtime-license.txt")
    $assets = Get-Content (Join-Path $root "src\Timonel\obj\project.assets.json") -Raw | ConvertFrom-Json
    $packages = @($assets.packageFolders.PSObject.Properties.Name)[0]
    foreach ($library in $assets.libraries.PSObject.Properties) {
        $id = $library.Name.Split("/")[0]
        if ($id -notmatch '^(Microsoft\.WindowsAppSDK|Microsoft\.Web\.WebView2|CommunityToolkit|Microsoft\.DotNet\.ILCompiler)') { continue }
        Get-ChildItem (Join-Path $packages $library.Value.path) -File | Where-Object Name -match '^(license|notice|third-?party-?notices)' |
            ForEach-Object { Copy-Item $_.FullName (Join-Path $licenses "$id-$($_.BaseName).txt") }
    }
    $out
}

# El compilador de Inno Setup, o nada si no está.
function Get-InnoSetup {
    "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe", "$env:ProgramFiles\Inno Setup 6\ISCC.exe", "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe" |
        Where-Object { Test-Path $_ } | Select-Object -First 1
}

# Compila el instalador y devuelve su ruta.
function New-Setup([string]$publish, [string]$version, [string]$output, [switch]$Test) {
    $iscc = Get-InnoSetup
    if (-not $iscc) { throw "Falta Inno Setup 6: winget install JRSoftware.InnoSetup" }

    $arguments = @("/Qp", "/DVersion=$version", "/DPublishDir=$publish", "/O$output")
    if ($Test) { $arguments += "/DTest" }
    & $iscc $arguments (Join-Path $PSScriptRoot "installer.iss") | Out-Host
    if ($LASTEXITCODE -ne 0) { throw "Inno Setup no pudo compilar el instalador." }
    Join-Path $output "Timonel-Setup-$version.exe"
}

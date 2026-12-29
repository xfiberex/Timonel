<#
.SYNOPSIS
    Publica una versión de Timonel de principio a fin.

.DESCRIPTION
      1. Comprueba la versión, la rama, que no haya nada sin commitear y que esté al día con GitHub.
      2. Saca las notas de CHANGELOG.md y CHANGELOG.en.md: la sección de esa versión o, si no existe, lo que haya en «Sin
         publicar». Sin notas en los dos idiomas no se publica.
      3. Pasa verify.ps1 -Full y ensaya el instalador con installer\test.ps1.
      4. Pone la versión en Directory.Build.props y en los dos registros de cambios, y compila el instalador.
      5. Commit, etiqueta y push. A partir de aquí ya está en GitHub.
      6. Crea el release con el instalador y su .sha256.
      7. Comprueba lo publicado: lo que contesta GitHub, los archivos y que el instalador descargado es el compilado.

    El .sha256 no es un adorno: Timonel lo compara antes de ejecutar su propia actualización, y sin él no se actualiza.

    Si algo falla antes del commit, deja los archivos como estaban.

    SI UNA VERSIÓN SALE MAL no sirve volver a publicar la anterior: Timonel solo ofrece las que son más nuevas que la suya.
    Hay que publicar X.Y.Z+1 con el arreglo y quitar la mala con «gh release delete vX.Y.Z».

.PARAMETER Version
    La versión, X.Y.Z. Tiene que ser mayor que la última publicada.

.PARAMETER DryRun
    Hace los pasos 1 a 3, enseña las notas y no cambia nada. Deja apuntado qué código se probó.

.PARAMETER SkipTests
    Se salta el paso 3. Solo vale justo después de un -DryRun sobre este mismo commit.

.PARAMETER VerifyOnly
    Solo el paso 7, sobre una versión ya publicada.

.EXAMPLE
    .\release.ps1 -Version 0.2.0

    Lo normal: prueba y, solo si todo pasa, publica.

.EXAMPLE
    .\release.ps1 -Version 0.2.0 -DryRun
    .\release.ps1 -Version 0.2.0 -SkipTests
    .\release.ps1 -Version 0.2.0 -VerifyOnly
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Version,
    [switch]$DryRun,
    [switch]$SkipTests,
    [switch]$VerifyOnly
)

# Los programas nativos se comprueban por su código de salida. En PowerShell 5.1, con Stop, uno que escriba en stderr aborta
# el script aunque termine bien, y git siempre escribe ahí: moriría a mitad de publicar.
$ErrorActionPreference = "Continue"

$root = $PSScriptRoot
$repository = "xfiberex/Timonel"
$tag = "v$Version"
$props = Join-Path $root "Directory.Build.props"
$changelogs = [ordered]@{
    es = @{ Path = Join-Path $root "CHANGELOG.md"; Pending = "Sin publicar" }
    en = @{ Path = Join-Path $root "CHANGELOG.en.md"; Pending = "Unreleased" }
}
$setupName = "Timonel-Setup-$Version.exe"
$setup = Join-Path $root "installer\Output\$setupName"
$tested = Join-Path ([IO.Path]::GetTempPath()) "timonel-dry-run.txt"

function Info([string]$text) { Write-Host "==> $text" -ForegroundColor Cyan }
function Ok([string]$text) { Write-Host "[OK] $text" -ForegroundColor Green }
function Warn([string]$text) { Write-Host "[!] $text" -ForegroundColor Yellow }
function Die([string]$text) { Write-Host "[X] $text" -ForegroundColor Red; exit 1 }

function Read-Text([string]$path) { [IO.File]::ReadAllText($path) }
function Write-Text([string]$path, [string]$text) { [IO.File]::WriteAllText($path, $text, (New-Object Text.UTF8Encoding $false)) }

# La sección de una versión, sin su título. Une las líneas que partió el editor: GitHub pinta cada salto de línea.
function Get-Notes([string]$path, [string]$title) {
    $lines = New-Object Collections.Generic.List[string]
    $isInside = $false
    $canJoin = $false
    foreach ($line in (Read-Text $path) -split "`r?`n") {
        if ($line -match '^## ') {
            if ($isInside) { break }
            $isInside = $line -match "^## \[$([regex]::Escape($title))\]"
            continue
        }
        if (-not $isInside) { continue }

        $startsSomething = $line -match '^\s*$|^#|^\s*[-*] |^\||^>'
        if ($canJoin -and -not $startsSomething) { $lines[$lines.Count - 1] += " " + $line.Trim() } else { $lines.Add($line.TrimEnd()) }
        $canJoin = $line -notmatch '^\s*$|^#|^\|'
    }
    ($lines -join "`n").Trim()
}

function Get-Gh {
    $gh = (Get-Command gh -ErrorAction SilentlyContinue).Source
    if (-not $gh) { Die "Falta GitHub CLI: winget install GitHub.cli" }
    & $gh auth status 2>&1 | Out-Null
    if ($LASTEXITCODE -ne 0) { Die "GitHub CLI no tiene sesión: gh auth login" }
    $gh
}

# Lo publicado, visto como lo ve Timonel. Devuelve los problemas.
function Test-Release([string]$gh, [bool]$isPrivate, [string]$localHash) {
    $problems = @()
    try {
        # Sin sesión, igual que la app. Con el repositorio privado eso no contesta, y se mira con la de gh.
        $latest = if ($isPrivate) { & $gh api "repos/$repository/releases/latest" | ConvertFrom-Json }
            else { Invoke-RestMethod "https://api.github.com/repos/$repository/releases/latest" -UserAgent Timonel -ErrorAction Stop }
        if ($latest.tag_name -ne $tag) { $problems += "GitHub dice que la última es $($latest.tag_name), y no $tag." }
        foreach ($name in $setupName, "$setupName.sha256") {
            if ($latest.assets.name -notcontains $name) { $problems += "Falta $name en el release." }
        }
    } catch {
        $problems += "GitHub no contesta: $($_.Exception.Message)"
    }

    $folder = Join-Path ([IO.Path]::GetTempPath()) "timonel-release-$Version"
    Remove-Item $folder -Recurse -Force -ErrorAction SilentlyContinue
    & $gh release download $tag --repo $repository --dir $folder 2>&1 | Out-Null
    $file = Join-Path $folder $setupName
    if ((Test-Path $file) -and (Test-Path "$file.sha256")) {
        $hash = (Get-FileHash $file -Algorithm SHA256).Hash
        if ((Read-Text "$file.sha256") -notmatch "^$hash\b") { $problems += "El instalador descargado no coincide con su .sha256: Timonel se negaría a actualizarse." }
        if ($localHash -and $hash -ne $localHash) { $problems += "El instalador descargado no es el que se compiló aquí." }
    } else {
        $problems += "No se pudieron descargar los archivos del release."
    }
    Remove-Item $folder -Recurse -Force -ErrorAction SilentlyContinue
    $problems
}

function Show-Result([string[]]$problems, [bool]$isPrivate) {
    if ($problems) {
        $problems | ForEach-Object { Warn $_ }
        Die "$tag está publicada, pero no cuadra. Arréglalo en GitHub o quítala: gh release delete $tag"
    }
    Ok "$tag está publicada y su instalador es el bueno: https://github.com/$repository/releases/tag/$tag"
    if ($isPrivate) { Warn "El repositorio es privado: los Timonel instalados no verán esta versión hasta que lo hagas público." }
}

Push-Location $root
try {
    # ── 1. Comprobaciones ─────────────────────────────────────────────────
    if ($Version -notmatch '^\d{1,5}\.\d{1,5}\.\d{1,5}$') { Die "La versión tiene que ser X.Y.Z." }
    $gh = Get-Gh
    $isPrivate = (& $gh repo view $repository --json isPrivate --jq .isPrivate) -eq "true"
    if ($LASTEXITCODE -ne 0) { Die "No se pudo consultar $repository en GitHub." }

    if ($VerifyOnly) {
        Show-Result (Test-Release $gh $isPrivate "") $isPrivate
        exit 0
    }

    $branch = & git rev-parse --abbrev-ref HEAD
    if ($branch -ne "main") { Die "Se publica desde main, y estás en $branch." }
    if (& git status --porcelain) { Die "Hay cambios sin commitear. Haz commit o descártalos antes." }

    & git fetch --quiet --tags origin 2>&1 | Out-Null
    if ($LASTEXITCODE -ne 0) { Die "No se pudo consultar GitHub con git." }
    if ([int](& git rev-list --count "HEAD..origin/main") -gt 0) { Die "GitHub tiene commits que aquí faltan: git pull" }
    if (& git tag --list $tag) { Die "La etiqueta $tag ya existe." }

    $last = & git tag --list "v*" | Where-Object { $_ -match '^v\d+\.\d+\.\d+$' } | ForEach-Object { [version]$_.Substring(1) } | Sort-Object | Select-Object -Last 1
    if ($last -and [version]$Version -le $last) { Die "$Version no es más nueva que la última, $last, y Timonel no la ofrecería." }

    # ── 2. Notas ──────────────────────────────────────────────────────────
    $notes = @{}
    foreach ($language in $changelogs.Keys) {
        $log = $changelogs[$language]
        $notes[$language] = Get-Notes $log.Path $Version
        $log.IsPending = -not $notes[$language]
        if ($log.IsPending) { $notes[$language] = Get-Notes $log.Path $log.Pending }
        if (-not $notes[$language]) { Die "$(Split-Path $log.Path -Leaf) no dice qué cambia: escríbelo en «$($log.Pending)»." }
    }

    # Timonel enseña solo su idioma, y corta por estos dos títulos: ver AppRelease.
    $body = @"
$($notes.es)

## English

$($notes.en)

## Descarga / Download

``$setupName`` — Windows 10 (19041) u 11, 64 bits. No está firmado, así que Windows avisará de que no conoce al editor. / Not signed, so Windows will warn about an unknown publisher.
"@ -replace "`r`n", "`n"

    # ── 3. Pruebas ────────────────────────────────────────────────────────
    $head = & git rev-parse HEAD
    if ($SkipTests) {
        if (-not (Test-Path $tested) -or (Read-Text $tested).Trim() -ne $head) { Die "Este commit no ha pasado las pruebas: lanza antes un -DryRun." }
        Warn "Pruebas omitidas: ya pasaron en un -DryRun sobre $($head.Substring(0, 7))."
    } else {
        Info "Verificando el repositorio, con los UI tests"
        & (Join-Path $root "verify.ps1") -Full
        if ($LASTEXITCODE -ne 0) { Die "La verificación ha fallado. No se ha publicado nada." }
        Info "Ensayando el instalador"
        & (Join-Path $root "installer\test.ps1")
        if ($LASTEXITCODE -ne 0) { Die "El ensayo del instalador ha fallado. No se ha publicado nada." }
        Write-Text $tested $head
    }

    # Las pruebas tardan minutos: lo que se editara mientras tanto no está probado.
    if ((& git status --porcelain) -or (& git rev-parse HEAD) -ne $head) { Die "El repositorio ha cambiado durante las pruebas. No se ha publicado nada." }

    if ($DryRun) {
        Write-Host ""
        Info "Notas que se publicarían en $tag"
        $body -split "`n" | ForEach-Object { Write-Host "    $_" -ForegroundColor DarkGray }
        Write-Host ""
        if ($isPrivate) { Warn "El repositorio es privado: los Timonel instalados no verían esta versión." }
        Ok "Ensayo terminado, sin cambiar nada. Para publicar: .\release.ps1 -Version $Version -SkipTests"
        exit 0
    }

    # ── 4. Versión e instalador ───────────────────────────────────────────
    $isCommitted = $false
    try {
        Info "Poniendo la versión $Version"
        $text = Read-Text $props
        $changed = [regex]::Replace($text, '<Version>[^<]+</Version>', "<Version>$Version</Version>")
        if ($changed -notmatch "<Version>$([regex]::Escape($Version))</Version>") { throw "Directory.Build.props no tiene <Version>." }
        Write-Text $props $changed
        $date = Get-Date -Format "yyyy-MM-dd"
        foreach ($log in $changelogs.Values | Where-Object { $_.IsPending }) {
            $text = Read-Text $log.Path
            $newline = if ($text.Contains("`r`n")) { "`r`n" } else { "`n" }
            Write-Text $log.Path $text.Replace("## [$($log.Pending)]", "## [$($log.Pending)]$newline$newline## [$Version] — $date")
        }

        Info "Compilando el instalador"
        & (Join-Path $root "installer\build.ps1")
        if (-not (Test-Path $setup) -or -not (Test-Path "$setup.sha256")) { throw "No se ha creado $setupName." }
        $localHash = (Get-FileHash $setup -Algorithm SHA256).Hash

        # ── 5. Commit, etiqueta y push ────────────────────────────────────
        # Solo estos tres: el instalador se compila de lo que hay en la carpeta, y tiene que ser lo que lleva la etiqueta.
        $own = @($props, $changelogs.es.Path, $changelogs.en.Path)
        $foreign = & git status --porcelain | Where-Object { $_.Substring(3) -notin ($own | Split-Path -Leaf) }
        if ($foreign -or (& git rev-parse HEAD) -ne $head) { throw "Algo ha cambiado mientras se compilaba el instalador: $($foreign -join ', ')" }
        & git add -- $own 2>&1 | Out-Null
        if ($LASTEXITCODE -ne 0) { throw "git no pudo preparar el commit." }
        & git diff --cached --quiet
        if ($LASTEXITCODE -ne 0) {
            & git commit --quiet -m "release: $tag"
            if ($LASTEXITCODE -ne 0) { throw "git no pudo hacer el commit." }
        }
        $isCommitted = $true
    } catch {
        Warn "$_"
    } finally {
        if (-not $isCommitted) { & git restore --staged --worktree -- $props $changelogs.es.Path $changelogs.en.Path 2>&1 | Out-Null }
    }
    if (-not $isCommitted) { Die "No se ha publicado nada, y los archivos están como antes." }

    & git tag -a $tag -m "Timonel $tag"
    if ($LASTEXITCODE -ne 0) { Die "No se pudo crear la etiqueta. El commit está hecho, sin subir." }

    Info "Subiendo a GitHub"
    & git push --atomic origin main $tag 2>&1 | ForEach-Object { Write-Host "    $_" -ForegroundColor DarkGray }
    if ($LASTEXITCODE -ne 0) { Die "No se subió nada. Cuando se arregle: git push --atomic origin main $tag, y después el release a mano." }

    # ── 6. Release ────────────────────────────────────────────────────────
    $notesFile = Join-Path ([IO.Path]::GetTempPath()) "timonel-notes-$Version.md"
    Write-Text $notesFile $body
    & $gh release create $tag --repo $repository --title "Timonel $Version" --notes-file $notesFile $setup "$setup.sha256"
    $isCreated = $LASTEXITCODE -eq 0
    if (-not $isCreated) { Die "La etiqueta está subida, pero falta el release. Repite: gh release create $tag --title `"Timonel $Version`" --notes-file `"$notesFile`" `"$setup`" `"$setup.sha256`"" }
    Remove-Item $notesFile -ErrorAction SilentlyContinue

    # ── 7. Comprobar lo publicado ─────────────────────────────────────────
    Info "Comprobando lo publicado"
    Show-Result (Test-Release $gh $isPrivate $localHash) $isPrivate
} finally {
    Pop-Location
}

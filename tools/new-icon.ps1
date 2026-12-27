<#
.SYNOPSIS
    Dibuja el icono de la app (un timón) y lo guarda en src\Timonel\Assets\app.ico, de 16 a 256 px.
#>
$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing

function New-Frame([int]$size) {
    $bmp = New-Object Drawing.Bitmap $size, $size
    $g = [Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = "AntiAlias"
    $g.PixelOffsetMode = "HighQuality"
    $s = $size / 256.0

    # Fondo redondeado
    $d = 112 * $s
    $w = 256 * $s
    $path = New-Object Drawing.Drawing2D.GraphicsPath
    $path.AddArc(0, 0, $d, $d, 180, 90)
    $path.AddArc($w - $d, 0, $d, $d, 270, 90)
    $path.AddArc($w - $d, $w - $d, $d, $d, 0, 90)
    $path.AddArc(0, $w - $d, $d, $d, 90, 90)
    $path.CloseFigure()
    $g.FillPath((New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(255, 11, 83, 102))), $path)

    # A tamaños pequeños, los radios solo asoman por fuera del aro: cruzando por dentro lo rellenan.
    $small = $size -le 32
    $inner = if ($small) { 62 } else { 0 }
    $spokeWidth = if ($small) { 22 } else { 15 }
    $rimWidth = if ($small) { 24 } else { 20 }

    $white = [Drawing.Color]::White
    $g.TranslateTransform(128 * $s, 128 * $s)
    $pen = New-Object Drawing.Pen $white, ($spokeWidth * $s)
    $pen.StartCap = "Round"
    $pen.EndCap = "Round"
    for ($i = 0; $i -lt 8; $i++) {
        $a = 2 * [Math]::PI * $i / 8
        $r = 98 * $s
        $g.DrawLine($pen, [single]($inner * $s * [Math]::Cos($a)), [single]($inner * $s * [Math]::Sin($a)), [single]($r * [Math]::Cos($a)), [single]($r * [Math]::Sin($a)))
    }
    $rim = 62 * $s
    $g.DrawEllipse((New-Object Drawing.Pen $white, ($rimWidth * $s)), -$rim, -$rim, 2 * $rim, 2 * $rim)
    $hub = 24 * $s
    $g.FillEllipse((New-Object Drawing.SolidBrush $white), -$hub, -$hub, 2 * $hub, 2 * $hub)
    $g.Dispose()

    $ms = New-Object IO.MemoryStream
    $bmp.Save($ms, [Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
    return , $ms.ToArray()
}

$sizes = 16, 20, 24, 32, 40, 48, 64, 256
$frames = foreach ($size in $sizes) { , (New-Frame $size) }

$out = New-Object IO.MemoryStream
$writer = New-Object IO.BinaryWriter $out
$writer.Write([uint16]0); $writer.Write([uint16]1); $writer.Write([uint16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $dim = [byte]($sizes[$i] % 256)
    $writer.Write($dim); $writer.Write($dim); $writer.Write([byte]0); $writer.Write([byte]0)
    $writer.Write([uint16]1); $writer.Write([uint16]32)
    $writer.Write([uint32]$frames[$i].Length); $writer.Write([uint32]$offset)
    $offset += $frames[$i].Length
}
foreach ($frame in $frames) { $writer.Write([byte[]]$frame) }

$target = Join-Path $PSScriptRoot "..\src\Timonel\Assets\app.ico"
[IO.File]::WriteAllBytes([IO.Path]::GetFullPath($target), $out.ToArray())
Write-Host "[OK] Icono guardado." -ForegroundColor Green

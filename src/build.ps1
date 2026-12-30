param([switch]$Setup)
$ErrorActionPreference = 'Stop'
$src = $PSScriptRoot
$fw = "$env:windir\Microsoft.NET\Framework64\v4.0.30319"
$out = Join-Path (Split-Path $src) 'DiskTemizle.exe'

# Ikon: icon.jpg-den yuvarlaq kvadrat kesilir, bir nece olcude .ico yigilir
Add-Type -AssemblyName System.Drawing
$photo = [Drawing.Image]::FromFile("$src\icon.jpg")
$k = $photo.Width / 1024.0
$crop = New-Object Drawing.RectangleF (101 * $k), (101 * $k), (822 * $k), (822 * $k)
function Render($size) {
    $big = New-Object Drawing.Bitmap 822, 822
    $g = [Drawing.Graphics]::FromImage($big); $g.SmoothingMode = 'AntiAlias'; $g.InterpolationMode = 'HighQualityBicubic'
    $path = New-Object Drawing.Drawing2D.GraphicsPath
    $d = 360
    $path.AddArc(0, 0, $d, $d, 180, 90); $path.AddArc(822 - $d, 0, $d, $d, 270, 90)
    $path.AddArc(822 - $d, 822 - $d, $d, $d, 0, 90); $path.AddArc(0, 822 - $d, $d, $d, 90, 90); $path.CloseFigure()
    $brush = New-Object Drawing.TextureBrush ($photo.Clone($crop, $photo.PixelFormat))
    $brush.ScaleTransform(1 / $k, 1 / $k)
    $g.FillPath($brush, $path); $g.Dispose()
    $out = New-Object Drawing.Bitmap $size, $size
    $g = [Drawing.Graphics]::FromImage($out); $g.InterpolationMode = 'HighQualityBicubic'; $g.PixelOffsetMode = 'HighQuality'
    $g.DrawImage($big, 0, 0, $size, $size); $g.Dispose(); $big.Dispose()
    $ms = New-Object IO.MemoryStream; $out.Save($ms, [Drawing.Imaging.ImageFormat]::Png); $out.Dispose()
    return , $ms.ToArray()
}
$sizes = 256, 128, 64, 48, 32, 24, 16
$images = @(foreach ($s in $sizes) { , (Render $s) })
[IO.File]::WriteAllBytes("$src\icon.png", $images[0])
$w = New-Object IO.BinaryWriter ([IO.File]::Create("$src\app.ico"))
$w.Write([int16]0); $w.Write([int16]1); $w.Write([int16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $dim = [byte]($sizes[$i] % 256)
    $w.Write($dim); $w.Write($dim); $w.Write([byte]0); $w.Write([byte]0)
    $w.Write([int16]1); $w.Write([int16]32); $w.Write([int]$images[$i].Length); $w.Write([int]$offset)
    $offset += $images[$i].Length
}
foreach ($img in $images) { $w.Write([byte[]]$img) }
$w.Close(); $photo.Dispose()

& "$fw\csc.exe" /nologo /codepage:65001 /target:winexe /optimize+ "/out:$out" "/win32icon:$src\app.ico" "/resource:$src\icon.png,icon.png" `
    "/r:$fw\WPF\PresentationFramework.dll" "/r:$fw\WPF\PresentationCore.dll" "/r:$fw\WPF\WindowsBase.dll" `
    "/r:$fw\System.Xaml.dll" "/r:Microsoft.VisualBasic.dll" /r:System.Drawing.dll "$src\App.cs" "$src\Core.cs" "$src\Pages.cs" "$src\Programs.cs" "$src\Update.cs" "$src\Leftovers.cs" "$src\Lang.cs" "$src\Folders.cs"
if ($LASTEXITCODE) { throw 'Yigilmadi' }
Copy-Item $out ([Environment]::GetFolderPath('Desktop')) -Force
Get-Item $out | Select-Object FullName, Length
if ($Setup) {
    $iscc = "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe"
    & $iscc /Q "$src\installer.iss"
    if ($LASTEXITCODE) { throw 'Qurasdirici yigilmadi' }
}
Remove-Item "$src\app.ico", "$src\icon.png"

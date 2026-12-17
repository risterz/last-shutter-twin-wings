# Bake the same SI-scale geometry and 1024-square print atlas consumed by Unity.
# This has no pip dependencies. Run from PowerShell with a Python 3 installation.
$ErrorActionPreference = 'Stop'
$source = $PSScriptRoot
$root = [IO.Path]::GetFullPath((Join-Path $source '..\..\..'))
$dir = Join-Path $root 'Assets\Resources\ShopStock\CentralEast'
python (Join-Path $source 'stock.py')
if ($LASTEXITCODE) { throw 'Geometry bake failed' }
$print = Get-Content -Raw -Encoding UTF8 (Join-Path $source 'stock.json') | ConvertFrom-Json
Add-Type -AssemblyName System.Drawing
$bitmap = [Drawing.Bitmap]::new(1024,1024,[Drawing.Imaging.PixelFormat]::Format24bppRgb)
$g = [Drawing.Graphics]::FromImage($bitmap)
$g.TextRenderingHint = [Drawing.Text.TextRenderingHint]::AntiAliasGridFit
$g.SmoothingMode = [Drawing.Drawing2D.SmoothingMode]::AntiAlias
$g.Clear([Drawing.Color]::FromArgb(37,32,46))
$centre=[Drawing.StringFormat]::new()
$centre.Alignment=[Drawing.StringAlignment]::Center
$centre.LineAlignment=[Drawing.StringAlignment]::Center
$centre.FormatFlags=[Drawing.StringFormatFlags]::NoWrap
function Ink($hex) {
    return [Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml('#'+$hex))
}
function Letter([string]$word,$brush,[int]$px,[int]$py,[int]$height,[int]$size,[string]$name) {
    $font = [Drawing.Font]::new($name,$size,[Drawing.FontStyle]::Bold,[Drawing.GraphicsUnit]::Pixel)
    while($g.MeasureString($word,$font).Width -gt 224 -and $size -gt 8) {
        $font.Dispose()
        $size -= 1
        $font = [Drawing.Font]::new($name,$size,[Drawing.FontStyle]::Bold,[Drawing.GraphicsUnit]::Pixel)
    }
    $g.DrawString($word,$font,$brush,[Drawing.RectangleF]::new($px+14,$py,228,$height),$centre)
    $font.Dispose()
}
for ($i=0;$i -lt $print.colours.Count;$i++) {
    $x=($i%16)*64; $y=[int][Math]::Floor($i/16)*32
    $br = Ink $print.colours[$i]
    $g.FillRectangle($br,$x,$y,64,32)
    $br.Dispose()
}
for ($i=0;$i -lt $print.art.Count;$i++) {
    $x=($i%4)*256; $y=256+[int][Math]::Floor($i/4)*64
    $a = $print.art[$i]
    $base=Ink $a[1]; $fg=Ink $a[2]; $trim=Ink $a[3]
    $g.FillRectangle($base,$x,$y,256,64)
    $typ='Arial'
    if($a[0] -eq 'tealive') { $typ='Trebuchet MS' }
    if($a[0] -like 'P A D*') { $typ='Georgia' }
    if($i -in 0,14,17,26) {
        $g.FillRectangle($trim,$x,$y,256,10)
        $g.FillRectangle($fg,$x,($y+54),256,10)
    } elseif($i -gt 18 -and $i -lt 26) {
        for($j=0;$j -lt 4;$j++) {
            $g.FillRectangle($trim,($x+12),($y+10+$j*12),8,6)
            $g.FillRectangle($trim,($x+236),($y+10+$j*12),8,6)
        }
    } else {
        $g.FillRectangle($trim,$x,($y+2),256,8)
        $g.FillRectangle($trim,$x,($y+54),256,8)
    }
    if($a[4]) {
        Letter $a[0] $fg $x ($y+6) 32 29 $typ
        Letter $a[4] $fg $x ($y+35) 18 15 'Arial'
    } else {
        Letter $a[0] $fg $x ($y+8) 46 38 $typ
    }
    $base.Dispose(); $fg.Dispose(); $trim.Dispose()
}
$g.Dispose()
$centre.Dispose()
$bitmap.Save((Join-Path $dir 'Finish.png'),[Drawing.Imaging.ImageFormat]::Png)
$bitmap.Dispose()
$utf = [Text.UTF8Encoding]::new($false)
$meta = [IO.File]::ReadAllText((Join-Path $root 'Assets\Resources\StorefrontBrands\Tealive.png.meta'))
$meta = $meta -replace 'guid: [0-9a-f]+','guid: 7b7e1bdba4f34ffcbb6bb3dd52873ef2'
[IO.File]::WriteAllText((Join-Path $dir 'Finish.png.meta'),$meta,$utf)
if (!(Test-Path "$dir.meta")) {
    [IO.File]::WriteAllText("$dir.meta", ("fileFormatVersion: 2","guid: fb6473b97b854826835210920236272b","folderAsset: yes","DefaultImporter:","  externalObjects: {}","  userData:","  assetBundleName:","  assetBundleVariant:","" -join [Environment]::NewLine),$utf)
}
Get-ChildItem -LiteralPath $dir | Select-Object Name,Length

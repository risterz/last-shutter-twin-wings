# Bake the same SI-scale geometry and 1024-square print atlas consumed by Unity.
# This has no pip dependencies. Run from PowerShell with a Python 3 installation.
$ErrorActionPreference = 'Stop'
$source = $PSScriptRoot
$root = [IO.Path]::GetFullPath((Join-Path $source '..\..\..'))
$dir = Join-Path $root 'Assets\Resources\ShopStock\Pharmacy'
python (Join-Path $source 'pharmacy.py')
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
function PrintLine($str,$brush,$x,$y,$w,$h,$size,$fontName='Arial') {
    $font=[Drawing.Font]::new($fontName,$size,[Drawing.FontStyle]::Bold,[Drawing.GraphicsUnit]::Pixel)
    while($g.MeasureString($str,$font).Width -gt $w -and $size -gt 10) {
        $font.Dispose()
        $size -= 1
        $font = [Drawing.Font]::new($fontName,$size,[Drawing.FontStyle]::Bold,[Drawing.GraphicsUnit]::Pixel)
    }
    $g.DrawString($str,$font,$brush,[Drawing.RectangleF]::new($x,$y,$w,$h),$centre)
    $font.Dispose()
}
for ($i=0;$i -lt $print.colours.Count;$i++) {
    $x=($i%32)*32; $y=[int][Math]::Floor($i/32)*32
    $br=Ink $print.colours[$i]
    $g.FillRectangle($br,$x,$y,32,32)
    $br.Dispose()
}
$title=@('GAUZE','PLASTER','COTTON','DRESSING','DROPS','SYRUP','SWABS','CREPE')
$sub=@('KAIN KASA','PLASTER LUKA','KAPAS','PAD BALUTAN','TITISAN','SIRAP','PUTIK KAPAS','PEMBALUT')
$kind=@('FOLDED  PADS','ASSORTED  STRIPS','SOFT  WOOL','PAD  PACK','DROPPER','AMBER  BOTTLE','COTTON  TIPS','ROLL')
$white=Ink 'fffdf2';$ivory=Ink 'ebe9dc';$ink=Ink '223438';$tint=Ink 'b1bcb5'
for($i=0;$i -lt 8;$i++) {
    $x=($i%2)*512; $y=128+[int][Math]::Floor($i/2)*224
    $br=Ink $print.style[$i]
    $g.FillRectangle($ivory,$x,$y,512,224)
    $g.FillRectangle($br,$x,$y,512,115)
    $g.FillRectangle($white,($x+58),($y+30),25,67)
    $g.FillRectangle($white,($x+37),($y+51),67,25)
    $g.FillRectangle($white,($x+130),($y+32),3,61)
    PrintLine $title[$i] $white ($x+139) ($y+17) 355 91 71 'Arial'
    PrintLine $sub[$i] $ink ($x+21) ($y+120) 286 42 35
    PrintLine $kind[$i] $br ($x+22) ($y+161) 286 38 23
    $g.FillRectangle($tint,($x+310),($y+129),2,69)
    $g.FillRectangle($white,($x+325),($y+128),153,46)
    $bar=$x+332
    for($j=0;$j -lt 39;$j++){
        $n=1+(($j*7+$i*2+($j%7)*5)%4)
        if($bar+$n -gt ($x+471)){break}
        $g.FillRectangle($ink,$bar,($y+130),$n,41)
        $bar+=($n+2)
    }
    PrintLine ('SERI   /   A0'+($i+1)) $ink ($x+322) ($y+175) 164 22 16
    $g.FillRectangle($br,$x,($y+203),512,21)
    $br.Dispose()
}
$white.Dispose(); $ivory.Dispose();$ink.Dispose();$tint.Dispose()
$g.Dispose()
$centre.Dispose()
$bitmap.Save((Join-Path $dir 'Finish.png'),[Drawing.Imaging.ImageFormat]::Png)
$bitmap.Dispose()
$utf = [Text.UTF8Encoding]::new($false)
$meta = [IO.File]::ReadAllText((Join-Path $root 'Assets\Resources\StorefrontBrands\Tealive.png.meta'))
$meta = $meta -replace 'guid: [0-9a-f]+','guid: 095a80d645d04ef281367dce842cf30b'
[IO.File]::WriteAllText((Join-Path $dir 'Finish.png.meta'),$meta,$utf)
if (!(Test-Path "$dir.meta")) {
    [IO.File]::WriteAllText("$dir.meta", ("fileFormatVersion: 2","guid: 09754289dae14a91a765f046788d81f8","folderAsset: yes","DefaultImporter:","  externalObjects: {}","  userData:","  assetBundleName:","  assetBundleVariant:","" -join [Environment]::NewLine),$utf)
}
Get-ChildItem -LiteralPath $dir | Select-Object Name,Length

# Re-run Author.py first; uses only System.Drawing and the project's shop marquees.
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path -LiteralPath "$PSScriptRoot\..\..\..").Path
$out = Join-Path $root 'Assets\Resources\ShopStock\WestNorth'
$signs = Join-Path $root 'Assets\Resources\WingStores'
$palette = [IO.File]::ReadAllText("$PSScriptRoot\palette.json") | ConvertFrom-Json
Add-Type -AssemblyName System.Drawing
$art = [Drawing.Bitmap]::new(2048,1024,[Drawing.Imaging.PixelFormat]::Format24bppRgb)
$g=[Drawing.Graphics]::FromImage($art)
$g.SmoothingMode='AntiAlias'
$g.TextRenderingHint='AntiAliasGridFit'
$g.InterpolationMode='HighQualityBicubic'
function color([string]$v){[Drawing.ColorTranslator]::FromHtml('#'+$v)}
function fill([string]$col,[int]$x,[int]$y,[int]$w,[int]$h){
    $br=[Drawing.SolidBrush]::new((color $col));$g.FillRectangle($br,$x,$y,$w,$h);$br.Dispose()
}
function caption([string]$word,[string]$col,[string]$family,[int]$pt,[int]$mid){
    $br=[Drawing.SolidBrush]::new((color $col))
    $fmt=[Drawing.StringFormat]::new()
    $fmt.Alignment='Center';$fmt.LineAlignment='Center';$fmt.FormatFlags='NoWrap'
    while ($true){
        $font=[Drawing.Font]::new($family,$pt,[Drawing.FontStyle]::Bold,[Drawing.GraphicsUnit]::Pixel)
        if($g.MeasureString($word,$font).Width -le 226 -or $pt -lt 10){break}
        $font.Dispose();$pt--
    }
    $g.DrawString($word,$font,$br,[Drawing.RectangleF]::new(9,($mid-27),238,54),$fmt)
    $font.Dispose();$fmt.Dispose();$br.Dispose()
}
$labels=@{
 '@dahong'='Chagee/862226/fff1cd/d3ab6f/DA HONG PAO/ROASTED ROCK TEA'
 '@jasmine'='Chagee/f4ecdc/8c2323/c79861/JASMINE/MILK TEA'
 '@oolong'='Chagee/195c4b/fff2d1/c59c54/OOLONG/HIGH MOUNTAIN LEAF'
 '@berry'='InsideScoop/f7bec1/6b2237/b03c54/Strawberry/REAL BERRIES'
 '@pistachio'='InsideScoop/b7d493/2b452e/527539/Pistachio/ROASTED NUTS'
 '@chocolate'='InsideScoop/54241c/fff2ce/f9ae52/Chocolate/DARK COCOA'
 '@gigi'='GigiCoffee/193d8a/fff8e9/a6c1f1/ESPRESSO/HOUSE BLEND'
 '@latte'='GigiCoffee/f1ede6/153d91/ba945a/LATTE/DOUBLE SHOT'
 '@brew'='GigiCoffee/132637/fff1dd/ce9158/COLD BREW/BLACK COFFEE'
 '@roast'='GigiCoffee/cda26d/222930/fbe8c8/DARK ROAST/WHOLE BEAN'
 '@apples'='JayaGrocer/fff1cf/892426/ca9c4f/GALA APPLES/FRESH PRODUCE'
 '@citrus'='JayaGrocer/fff1cf/914621/ca9c4f/MANDARINS/FRESH PRODUCE'
 '@pears'='JayaGrocer/fff1cf/1c5938/ca9c4f/PEARS/FRESH PRODUCE'
 '@olives'='JayaGrocer/283c25/fff3bd/ca9c4f/OLIVE OIL/EXTRA VIRGIN'
 '@juice'='JayaGrocer/eda63a/542d13/fada8c/ORANGE/FRESH JUICE'
 '@jam'='JayaGrocer/fce5c0/802936/c19254/BERRY JAM/PRESERVES'
 '@honey'='JayaGrocer/ffc647/542a14/b46c2e/HONEY/WILDFLOWER'
 '@chilli'='ChickenRiceShop/bc291a/fff2d5/f3ad3b/CHILLI/SOS CILI'
 '@soy'='ChickenRiceShop/332018/ffe8ae/f5b345/SOY SAUCE/KICAP'
 '@rice'='ChickenRiceShop/fff1cd/8a2d17/d98b2c/NASI AYAM/H A I N A N E S E'
}
$g.Clear((color '78645b'))
$i=0
$rnd=[Random]::new(773)
foreach($c in $palette.colours) {
    $x=($i%32)*64;$y=[int][math]::Floor($i/32)*64
    fill $c $x $y 64 64
    $cc=color $c
    for($j=0;$j -lt 120;$j++) {
        $grain=$rnd.Next(-10,11)
        $ink=[Drawing.Color]::FromArgb([math]::Max(0,[math]::Min(($cc.R+$grain),255)),[math]::Max(0,[math]::Min(($cc.G+$grain),255)),[math]::Max(0,[math]::Min(($cc.B+$grain),255)))
        $art.SetPixel(($x+$rnd.Next(0,64)),($y+$rnd.Next(0,64)),$ink)
    }
    $i++
}
$i=0
foreach($k in $palette.labels) {
    $brand,$bg,$fg,$trim,$hero,$sub=$labels[$k] -split '/'
    if(!$sub){throw "Unexpected label: $k"}
    $g.ResetTransform()
    $g.TranslateTransform((($i%8)*256),(256+[math]::Floor($i/8)*192))
    fill $bg 0 0 256 192
    fill $trim 11 10 234 172
    fill $bg 14 13 228 166
    $logo=[Drawing.Image]::FromFile((Join-Path $signs "$brand.png"))
    $g.DrawImage($logo,[Drawing.Rectangle]::new(32,23,192,42))
    $logo.Dispose()
    fill $trim 32 74 192 2
    $family=if($brand -eq 'Chagee' -or $brand -eq 'InsideScoop'){'Georgia'}else{'Arial'}
    caption $hero $fg $family 37 101
    caption $sub $fg 'Arial' 16 138
    fill $trim 38 159 74 2
    fill $trim 144 159 74 2
    $brush=[Drawing.SolidBrush]::new((color $trim))
    $g.FillEllipse($brush,123,155,10,10)
    $brush.Dispose()
    $i++
}
$g.Dispose()
$art.Save((Join-Path $out 'CounterAtlas.png'),[Drawing.Imaging.ImageFormat]::Png)
$art.Dispose()
$meta=[IO.File]::ReadAllText((Join-Path $signs 'Chagee.png.meta')) -replace 'guid: [0-9a-f]{32}', 'guid: 49c2031ea3a74089b240c312dc6cee4a'
$meta=$meta -replace 'textureCompression: 0','textureCompression: 1'
[IO.File]::WriteAllText((Join-Path $out 'CounterAtlas.png.meta'),$meta,[Text.UTF8Encoding]::new($false))
Get-Item "$out\CounterAtlas.png"|Select-Object FullName,Length

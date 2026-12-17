# Run after build.py on Windows to rasterize the shared sRGB label atlas.
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$data=Get-Content -LiteralPath (Join-Path $PSScriptRoot 'paint.json') -Raw | ConvertFrom-Json
$out=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..\Assets\Resources\ShopStock\EastNorth'))
$tex=Join-Path $out 'Palette.png'
$img=[Drawing.Bitmap]::new(1024,1024,[Drawing.Imaging.PixelFormat]::Format24bppRgb)
$g=[Drawing.Graphics]::FromImage($img)
$g.Clear([Drawing.Color]::FromArgb(23,25,28))
$g.TextRenderingHint=[Drawing.Text.TextRenderingHint]::AntiAliasGridFit
$sf=[Drawing.StringFormat]::new()
$sf.Alignment=[Drawing.StringAlignment]::Center
$sf.LineAlignment=[Drawing.StringAlignment]::Center
$sf.FormatFlags=[Drawing.StringFormatFlags]::NoWrap
function Ink([string]$col) {
    [Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml('#'+$col))
}
for($i=0;$i -lt $data.colors.Count;$i++){
    $ink=Ink $data.colors[$i]
    $x=64*($i%16); $y=32*[Math]::Floor($i/16)
    $g.FillRectangle($ink,$x,$y,64,32)
    $ink.Dispose()
}
for($i=0;$i -lt $data.labels.Count;$i++){
    $tile=$data.labels[$i]
    $x=256*($i%4); $y=256+64*[Math]::Floor($i/4)
    $back=Ink $tile[2];$front=Ink $tile[1]
    $g.FillRectangle($back,$x,$y,256,64)
    $size=47
    do{
        $font=[Drawing.Font]::new('Segoe UI',$size,[Drawing.FontStyle]::Bold,[Drawing.GraphicsUnit]::Pixel)
        $measure=$g.MeasureString($tile[0],$font)
        if($measure.Width -le 238 -and $measure.Height -le 54){break}
        $font.Dispose();$size--
    }while($size -gt 9)
    $rect=[Drawing.RectangleF]::new($x,$y-1,256,64)
    $g.DrawString($tile[0],$font,$front,$rect,$sf)
    $font.Dispose();$front.Dispose();$back.Dispose()
}
$g.Dispose();$sf.Dispose()
$img.Save($tex,[Drawing.Imaging.ImageFormat]::Png)
$img.Dispose()
if(!(Test-Path -LiteralPath "$tex.meta")){
    $meta=Get-Content -LiteralPath (Join-Path $out '..\..\WingStores\Daiso.png.meta') -Raw
    $meta=$meta -replace '(?m)^guid: [0-9a-f]+','guid: 87490f27b9ac4d2b9abe77c40b1a1019'
    [IO.File]::WriteAllText("$tex.meta",$meta,[Text.UTF8Encoding]::new($false))
}
Get-Item -LiteralPath $tex | Format-List Name,Length

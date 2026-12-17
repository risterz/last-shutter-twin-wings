# Portable Windows build-time pack artwork; no runtime text generation.
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$plan=Get-Content "$PSScriptRoot\PrintPlan.json" -Raw | ConvertFrom-Json
$root=(Get-Item -LiteralPath $PSScriptRoot).Parent.Parent.Parent.FullName
$out=Join-Path $root "Assets\Resources\ShopStock\CentralWest"
$bmp=[Drawing.Bitmap]::new(2048,2048,[Drawing.Imaging.PixelFormat]::Format24bppRgb)
$g=[Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode=[Drawing.Drawing2D.SmoothingMode]::AntiAlias
$g.TextRenderingHint=[Drawing.Text.TextRenderingHint]::AntiAliasGridFit
$g.Clear([Drawing.Color]::FromArgb(28,29,33))
function Brush([string]$color) { return [Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml('#'+$color)) }
function Word([string]$s, [int]$y,[float]$h, [Drawing.Brush]$brush, [string]$family='Arial', [float]$width=211,[switch]$serif){
 if(!$s){return}
 $f=[Drawing.Font]::new($family,64.0,[Drawing.FontStyle]::Bold,[Drawing.GraphicsUnit]::Pixel)
 try {
 $dim=$g.MeasureString($s,$f,1000,[Drawing.StringFormat]::GenericTypographic)
 $state=$g.Save()
 $g.TranslateTransform((256-$width)/2,$y)
 $g.ScaleTransform($width/$dim.Width,$h/$dim.Height)
 $g.DrawString($s,$f,$brush,[Drawing.PointF]::new(0,0),[Drawing.StringFormat]::GenericTypographic)
 $g.Restore($state)
 }finally{$f.Dispose()}
}
for($i=0;$i -lt $plan.prints.Length;$i++){
 $job=$plan.prints[$i];$g.ResetTransform()
 $g.TranslateTransform(256*($i%8),256*[math]::Floor($i/8))
 $base=Brush $job[0];$ink=Brush $job[1];$accent=Brush $job[5]
 $title=$job[2];$name=$job[3];$sub=$job[4];$style=[int]$job[6]
 $g.FillRectangle($base,0,0,256,256)
 switch ($style){
   0 {
    $g.FillRectangle($accent,27,28,202,4)
    Word $title 41 28 $ink 'Arial' 148
    $g.FillEllipse($accent,114,76,28,28)
    $g.FillEllipse($base,121,80,18,19)
    Word $name 107 61 $ink 'Georgia' 183
    Word $sub 182 24 $ink 'Arial' 177
    $g.FillRectangle($accent,27,221,202,5)
   }
   1 {
     if($title){
       $g.FillRectangle($accent,25,33,206,5)
       Word $title 51 87 $ink 'Arial' 178
       Word $name 148 48 $ink 'Arial' 151
       $g.FillRectangle($accent,25,215,206,5)
     } else { Word $name 51 134 $ink 'Arial' 182 }
   }
   2 {
     if($name -eq 'Secret Recipe'){Word $name 68 76 $ink 'Segoe Script' 211}
     else {Word $name 47 99 $ink 'Arial' 178}
     $g.FillRectangle($accent,44,146,168,3)
     Word $sub 159 38 $ink 'Arial' 161
   }
   3 {
     $g.FillRectangle($accent,22,19,4,218)
     Word $title 24 15 $ink 'Arial' 132
     Word $name 48 47 $ink 'Georgia' 188
     $g.FillEllipse($accent,62,103,134,88)
     $g.FillEllipse($base,91,111,116,70)
     $g.FillEllipse($ink,89,142,18,13)
     $g.FillRectangle($ink,57,192,144,2)
     Word $sub 206 17 $ink 'Arial' 127
   }
 }
 $base.Dispose();$ink.Dispose();$accent.Dispose()
}
$g.ResetTransform()
for($i=0;$i -lt $plan.palette.Length;$i++){
 $b=Brush $plan.palette[$i]
 $g.FillRectangle($b,[int](64*($i%32)),[int](2048-64*([math]::Floor($i/32)+1)),64,64)
 $b.Dispose()
}
$g.Dispose()
$bmp.Save("$out\Prints.png",[Drawing.Imaging.ImageFormat]::Png);$bmp.Dispose()
if(-not(Test-Path "$out\Prints.png.meta")) {
 $ref=Get-Content -LiteralPath "$root\Assets\Resources\StorefrontBrands\Popular.png.meta" -Raw
 [IO.File]::WriteAllText("$out\Prints.png.meta",($ref -replace 'guid: [a-f0-9]+',('guid: '+[guid]::NewGuid().ToString('N'))),[Text.UTF8Encoding]::new($false))
}
Write-Output "Atlas written: $($plan.prints.Count) printed packs, $($plan.palette.Count) colour patches."

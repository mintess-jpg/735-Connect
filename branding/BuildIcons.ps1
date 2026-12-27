# Compile 735 Connect's stepped emblem and the shared 735 vector into desktop resources.
Add-Type -AssemblyName System.Drawing
$root=Split-Path $PSScriptRoot
[xml]$mark=Get-Content "$root/android/res/drawable/mark.xml" -Raw
$digits=$mark.SelectSingleNode('//path').GetAttribute('android:pathData')
$symbol='M0,60H10V48H20V38H34V174H20V164H10V152H0Z M266,38H280V48H290V60H300V152H290V164H280V174H266Z M92,24H208V32H222V44H234V58H242V154H234V168H222V180H208V188H92V180H78V168H66V154H58V58H66V44H78V32H92Z M118,66H182V74H194V138H182V146H118V138H106V74H118Z'
function New-StepPath([string]$data){
 $path=New-Object Drawing.Drawing2D.GraphicsPath
 foreach($m in [regex]::Matches($data,'M(\d+),(\d+)|H(\d+)|V(\d+)|Z')){
  $g=$m.Groups
  switch($m.Value[0]){
   'M' {$x=[int]$g[1].Value;$y=[int]$g[2].Value;$path.StartFigure()}
   'H' {$n=[int]$g[3].Value;$path.AddLine($x,$y,$n,$y);$x=$n}
   'V' {$n=[int]$g[4].Value;$path.AddLine($x,$y,$x,$n);$y=$n}
   'Z' {$path.CloseFigure()}
  }
 }
 return $path
}
$emblem=New-StepPath $symbol
$word=New-StepPath $digits
$mint=[Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(83,241,213))
$ink=[Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(21,38,49))
function New-BrandBytes([int]$size,[bool]$wordOnly){
 $height=if($wordOnly){$size/3}else{$size}
 $bmp=[Drawing.Bitmap]::new($size,$height)
 $g=[Drawing.Graphics]::FromImage($bmp)
 $g.SmoothingMode='None'
 if($wordOnly){$g.ScaleTransform($size/300,$size/300)}
 else{
  $g.ScaleTransform($size/384,$size/384)
  $bg=New-StepPath 'M38,0H346V8H366V18H376V38H384V346H376V366H366V376H346V384H38V376H18V366H8V346H0V38H8V18H18V8H38Z'
  $g.FillPath($ink,$bg);$bg.Dispose()
  $g.TranslateTransform(42,24);$g.FillPath($mint,$emblem)
  $g.TranslateTransform(0,212)
 }
 $g.TranslateTransform(7,16);$g.FillPath($mint,$word)
 $g.TranslateTransform(-6,-10);$g.FillPath($ink,$word)
 $g.TranslateTransform(-1,-6);$g.FillPath([Drawing.Brushes]::White,$word)
 $s=[IO.MemoryStream]::new()
 $bmp.Save($s,[Drawing.Imaging.ImageFormat]::Png);$g.Dispose();$bmp.Dispose()
 return ,$s.ToArray()
}
$logo=New-BrandBytes 384 $false
foreach($f in 'logo.png','src/logo.png','assets/logo.png'){[IO.File]::WriteAllBytes("$root/$f",$logo)}
[IO.File]::WriteAllBytes("$root/linux/assets/mark.png",(New-BrandBytes 600 $true))
$sizes=256,128,64,48,32,16
$stream=[IO.MemoryStream]::new();$writer=[IO.BinaryWriter]::new($stream)
$writer.Write([int16]0);$writer.Write([int16]1);$writer.Write([int16]6)
$offset=102;$icons=@{}
foreach($n in $sizes){
 $icons[$n]=New-BrandBytes $n $false
 $writer.Write([byte]($n%256));$writer.Write([byte]($n%256));$writer.Write([int16]0)
 $writer.Write([int16]1);$writer.Write([int16]32);$writer.Write([int]$icons[$n].Length);$writer.Write([int]$offset)
 $offset+=$icons[$n].Length
}
foreach($n in $sizes){$writer.Write([byte[]]$icons[$n])}
foreach($f in 'app.ico','src/app.ico'){[IO.File]::WriteAllBytes("$root/$f",$stream.ToArray())}
$writer.Dispose()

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
function New-SmallIcon([int]$size){
 # Snap every edge to full device pixels. Leave a dark gutter between digits.
 $bmp=[Drawing.Bitmap]::new($size,$size)
 $g=[Drawing.Graphics]::FromImage($bmp)
 $rim=[int][math]::Round($size/8)
 $g.FillRectangle($ink,0,$rim,$size,($size-2*$rim))
 $g.FillRectangle($ink,$rim,0,($size-2*$rim),$size)
 $c=[int][math]::Ceiling($rim/3)
 $g.FillRectangle($ink,$c,$c,($size-2*$c),($size-2*$c))
 if($size -le 20){
  $digits=@('11101110111','00100010100','01001110111','01000010001','01001110111')
 }else{
  $digits=@('11111011111011111','00001000001010000','00010000001010000','00100001111011111','00100000001000001','01000000001000001','01000011111011111')
 }
 $w=$digits[0].Length
 $dw=[Math]::Max($w,[int][Math]::Floor($size*0.80))
 if(($dw%2) -ne ($size%2)){$dw++}
 $dh=[Math]::Max($digits.Length,[int][Math]::Round($size*0.295))
 $dx=[int](($size-$dw)/2)
 $dy=$size-$dh-[int][math]::Round($size*0.095)
 $top=[int][math]::Round($size*0.105)
 $h=$dy-$top-[int][math]::Max(1,[math]::Round($size*0.09))
 $edge=[int][math]::Round($size*0.09)
 $bar=[int][math]::Max(2,[math]::Round($size*0.115))
 $left=$edge+$bar+[int][math]::Max(1,[math]::Round($size*0.055))
 $stroke=[int][math]::Ceiling($h*0.235)
 for($y=0;$y -lt $h;$y++){
  $d=[math]::Min($y,$h-1-$y)
  $corner=[int][math]::Max(0,[math]::Round($h*0.215)-$d)
  if($d -ge 1){
   $cut=[int][math]::Min($bar-1,$corner)
   $g.FillRectangle($mint,($edge+$cut),($top+$y),($bar-$cut),1)
   $g.FillRectangle($mint,($size-$edge-$bar),($top+$y),($bar-$cut),1)
  }
  $g.FillRectangle($mint,($left+$corner),($top+$y),($size-2*($left+$corner)),1)
  if($d -ge $stroke){$g.FillRectangle($ink,($left+$stroke),($top+$y),($size-2*($left+$stroke)),1)}
 }
 for($y=0;$y -lt $dh;$y++){
  $row=$digits[[int][Math]::Floor($y*$digits.Length/$dh)]
  for($x=0;$x -lt $dw;$x++){
   if($row[[int][Math]::Floor($x*$w/$dw)] -eq '1'){
    $g.FillRectangle([Drawing.Brushes]::White,($dx+$x),($dy+$y),1,1)
   }
  }
 }
 $s=[IO.MemoryStream]::new()
 $bmp.Save($s,[Drawing.Imaging.ImageFormat]::Png);$g.Dispose();$bmp.Dispose()
 return ,$s.ToArray()
}
$sizes=256,128,96,80,64,48,40,32,24,20,16
$stream=[IO.MemoryStream]::new();$writer=[IO.BinaryWriter]::new($stream)
$writer.Write([int16]0);$writer.Write([int16]1);$writer.Write([int16]$sizes.Length)
$offset=6+16*$sizes.Length;$icons=@{}
foreach($n in $sizes){
 if($n -le 40){$icons[$n]=New-SmallIcon $n}else{$icons[$n]=New-BrandBytes $n $false}
 $writer.Write([byte]($n%256));$writer.Write([byte]($n%256));$writer.Write([int16]0)
 $writer.Write([int16]1);$writer.Write([int16]32);$writer.Write([int]$icons[$n].Length);$writer.Write([int]$offset)
 $offset+=$icons[$n].Length
}
foreach($n in $sizes){$writer.Write([byte[]]$icons[$n])}
foreach($f in 'app.ico','src/app.ico'){[IO.File]::WriteAllBytes("$root/$f",$stream.ToArray())}
$writer.Dispose()

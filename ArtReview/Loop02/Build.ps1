Add-Type -AssemblyName System.Drawing
$ref=[Drawing.Bitmap]::new("$PSScriptRoot/../HeroReference/Compare.png")
$pal=@{}
foreach($row in @("x 11 6","c 12 8","g 13 7","y 12 6","h 13 6","b 14 16","n 17 17")){
 $k,$x,$y=$row.Split(' ')
 $pal[$k]=$ref.GetPixel(10*[int]$x+5,10*[int]$y+5)
 Write-Output ($k+' '+$pal[$k].Name)
}
$rows=@(
'....xxxx....'
'..xxhyggxx..'
'.xhgxxxxggx.'
'.xyx....xcx.'
'xyx......xgx'
'xgx......xyx'
'xcx......xgx'
'xgx......xcx'
'.xyx....xgx.'
'.xcgxxxxgcx.'
'..xxgbbnxx..'
'....xxxx....')
$b=[Drawing.Bitmap]::new(12,12)
$sheet=[Drawing.Bitmap]::new(480,300)
$g=[Drawing.Graphics]::FromImage($sheet)
$g.Clear($ref.GetPixel(0,0))
$g.DrawImageUnscaledAndClipped($ref,[Drawing.Rectangle]::new(0,0,300,300))
for($j=0;$j -lt 12;$j++){for($i=0;$i -lt 12;$i++){
 $k=[string]$rows[$j][$i]
 if($k -eq '.'){continue}
 $b.SetPixel($i,$j,$pal[$k])
 $brush=[Drawing.SolidBrush]::new($pal[$k])
 $g.FillRectangle($brush,290+10*$i,90+10*$j,10,10)
 $brush.Dispose()
}}
$b.Save("$PSScriptRoot/Loop.png")
$sheet.Save("$PSScriptRoot/Compare.png")
$g.Dispose();$b.Dispose();$sheet.Dispose();$ref.Dispose()


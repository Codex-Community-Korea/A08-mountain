Add-Type -AssemblyName System.Drawing
$root=Resolve-Path "$PSScriptRoot/../.."
$hero=[Drawing.Bitmap]::new("$root/Assets/MoleHero.png")
$old=[Drawing.Bitmap]::new("$root/Assets/Resources/MoleLoop.png")
$colors=@{}
@('x 672 159','s 504 321','c 517 296','g 611 284','y 655 247','h 569 230','d 689 713','b 706 786','l 752 642')|ForEach-Object {
 $k,$x,$y=$_.Split(' ')
 $colors[$k]=[Drawing.Color]::FromArgb(255,$hero.GetPixel([int]$x,[int]$y))
 Write-Output ($k+' '+$colors[$k].Name)
}
# Hand-authored indexed pixel rows. Bottom ferrule sits on the local -Y axis.
$rows=@(
'........xxxxxxxx........'
'......xxhhyyggggxx......'
'....xxhhyycgcyyyggxx....'
'...xhyggcsxxxxgcggccx...'
'..xhygsxxx....xxxcggcx..'
'..xycxx..........xxccx..'
'.xyggx............xsgcx.'
'.xhgcx............xgycx.'
'xhgcx..............xggcx'
'xycxx..............xcgcx'
'xyggx..............xsgcx'
'xgycx..............xggcx'
'xggcx..............xygcx'
'xcgcx..............xgcsx'
'xgycx..............xccsx'
'xggsx..............xygcx'
'.xcgcx............xggsx.'
'.xyggx............xcsxx.'
'..xggcx..........xggsx..'
'..xxccgxxx....xxxygsxx..'
'....xggygxxxxxxggcsx....'
'.....xxccllllbccsxx.....'
'.......xxbbdbbxxx.......'
'.........xxxxxx.........')
$b=[Drawing.Bitmap]::new(24,24)
for($y=0;$y -lt 24;$y++){
 if($rows[$y].Length -ne 24){throw $y}
 for($x=0;$x -lt 24;$x++){$k=[string]$rows[$y][$x];if($k -ne '.'){$b.SetPixel($x,$y,$colors[$k])}}
}
$b.Save("$root/Assets/Resources/MoleLoopStudy.png")
$sheet=[Drawing.Bitmap]::new(832,416)
$g=[Drawing.Graphics]::FromImage($sheet)
$g.Clear([Drawing.Color]::FromArgb(32,25,39))
$g.InterpolationMode='NearestNeighbor'
$g.PixelOffsetMode='Half'
foreach($pair in @(@($old,0),@($b,208))){
 $a,$y=$pair
 $g.DrawImage($hero,-6,$y,208,208)
 $g.DrawImage($a,204,($y+20),168,168)
 $g.DrawImage($hero,408,($y+10),104,104)
 $g.DrawImage($a,520,($y+34),56,56)
 foreach($i in 0..3){
  $state=$g.Save()
  $g.TranslateTransform((611+56*$i),($y+62));$g.RotateTransform(45*$i)
  $g.DrawImage($a,-18,-18,36,36)
  $g.Restore($state)
 }
 $g.FillRectangle([Drawing.Brushes]::Gray,425,($y+130),390,58)
 foreach($i in 0..5){$size=16+6*$i;$g.DrawImage($a,(439+64*$i),($y+159-$size/2),$size,$size)}
}
$sheet.Save("$PSScriptRoot/Review.png")
$g.Dispose();$sheet.Dispose();$hero.Dispose();$old.Dispose();$b.Dispose()


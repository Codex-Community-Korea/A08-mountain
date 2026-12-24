Add-Type -AssemblyName System.Drawing
$folder="$pwd/Assets/Descent/Art"
$sheet=[Drawing.Bitmap]::new(224,136)
$g=[Drawing.Graphics]::FromImage($sheet)
function DrawSprite([string]$name,[int]$x,[int]$y){
 $p=if($name -eq 'Hero'){"$pwd/ArtReview/HeroReference/Hero26.png"}else{"$folder/$name.png"}
 $i=[Drawing.Image]::FromFile($p)
 $g.DrawImageUnscaled($i,$x,$y)
 $i.Dispose()
}
foreach($x in 0,64,128,192){foreach($y in 0,64,128){DrawSprite Floor $x $y};DrawSprite Wall $x -10}
DrawSprite Hero 5 39
foreach($x in 26,34,42,50,58){DrawSprite Cord $x 52}
DrawSprite Hook 62 45
DrawSprite Burrower 85 38
DrawSprite Wasp 122 34
DrawSprite Guardian 166 28
DrawSprite Trader 8 85
DrawSprite Ore 47 94
DrawSprite Drill 81 96
DrawSprite Rod 119 97
DrawSprite Tonic 167 90
DrawSprite Rock 193 95
$big=[Drawing.Bitmap]::new(1120,680);$u=[Drawing.Graphics]::FromImage($big)
$u.InterpolationMode='NearestNeighbor';$u.PixelOffsetMode='Half';$u.DrawImage($sheet,0,0,1120,680)
$big.Save("$pwd/ArtReview/Descent/Lineup.png")
$sheet.Save("$pwd/ArtReview/Descent/Native.png")

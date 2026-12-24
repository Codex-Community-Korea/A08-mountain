Add-Type -AssemblyName System.Drawing
$tex=[Drawing.Bitmap]::new("$pwd/Assets/MoleHero.png")
$native=[Drawing.Bitmap]::new(26,26)
$web=Get-Content RopeLab/index.html -Encoding utf8 -Raw
$art=($web.Split("const art=hero?['")[1].Split("']:")[0]).Split("','")
$pal=@{}
foreach($m in [regex]::Matches($web,"([a-z]):'(#......)'")){$pal[$m.Groups[1].Value]=[Drawing.ColorTranslator]::FromHtml($m.Groups[2].Value)}
$out=[Drawing.Bitmap]::new(600,300)
$g=[Drawing.Graphics]::FromImage($out)
$g.Clear([Drawing.Color]::FromArgb(40,34,50))
foreach($name in 'Body','Head'){
 $hex=[regex]::Match([IO.File]::ReadAllText("$pwd/Assets/Mole$name.asset"),'_typelessdata: ([0-9a-f]+)').Groups[1].Value
 $buf=[Convert]::FromHexString($hex)
 for($i=0;$i -lt $buf.Length;$i+=96){
 $x=[BitConverter]::ToSingle($buf,$i);$y=[BitConverter]::ToSingle($buf,$i+4)
 $u=[BitConverter]::ToSingle($buf,$i+16);$v=[BitConverter]::ToSingle($buf,$i+20)
 $c=$tex.GetPixel([Math]::Floor($u*$tex.Width),[Math]::Floor((1-$v)*$tex.Height))
 $native.SetPixel([int](13+16*$x),[int](13-16*$y),$c)
 $br=[Drawing.SolidBrush]::new($c)
 $g.FillRectangle($br,[int](150+160*$x),[int](150-160*$y),10,10)
 $br.Dispose()
 }}
for($j=0;$j -lt 11;$j++){for($i=0;$i -lt 11;$i++){
 $c=$pal[[string]$art[$j][$i]]
 if($c){$br=[Drawing.SolidBrush]::new($c);$g.FillRectangle($br,(318+24*$i),(18+24*$j),24,24);$br.Dispose()}
}}
$native.Save("$pwd/ArtReview/HeroReference/Hero26.png")
$out.Save("$pwd/ArtReview/HeroReference/Compare.png")

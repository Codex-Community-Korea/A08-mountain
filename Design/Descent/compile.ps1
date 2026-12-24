$ErrorActionPreference="Stop"
[xml]$proj=Get-Content Assembly-CSharp.csproj -Raw
$refs=$proj.Project.ItemGroup.Reference |Where-Object {$_.HintPath -and (Test-Path -LiteralPath $_.HintPath)}|ForEach-Object {'-r:"'+$_.HintPath+'"'}
$files=@('Assets/DungeonInput.cs','Assets/CreatureArt.cs','Assets/PixelStyle.cs','Assets/MoleSteps.cs')+(Get-ChildItem Assets/Descent/*.cs).FullName
$opts=@('-target:library','-langversion:9','-nostdlib','-nologo','-out:obj/DescentCheck.dll')+$refs+$files
[void][IO.Directory]::CreateDirectory("$pwd/obj")
$opts|Set-Content obj/Descent.rsp -Encoding utf8NoBOM
$sdk=dotnet --version
dotnet "$env:ProgramFiles/dotnet/sdk/$sdk/Roslyn/bincore/csc.dll" '@obj/Descent.rsp'
exit $LASTEXITCODE

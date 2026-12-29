param([Parameter(Mandatory)][ValidatePattern('^[a-z0-9-]+$')][string]$Name)
$ErrorActionPreference='Stop'
Set-Location (Resolve-Path "$PSScriptRoot/../..")
$b="$PWD\build\IVR2"
$base="$b\baseline\Ridas.OreMonitor\1"
$dir="$b\stage\$Name\Ridas.OreMonitor\1"
if(Test-Path $dir){throw 'Use a fresh stage'}
foreach($proj in 'src/OreMonitor.csproj','tests/IVR2/Harness/Harness.csproj','tests/IVR2/Native/Native.csproj','tests/IVR2/Core/Core.csproj'){
    if(!(Test-Path $proj)){continue}
    dotnet build $proj -c Release -v q --no-incremental -nologo
    if($LASTEXITCODE){throw $proj}
}
New-Item -ItemType Directory "$dir\OreMonitor","$dir\Xml" | Out-Null
Copy-Item "$base\BlockPreview" $dir -Recurse
Copy-Item "$base\OreMonitor\Menu_256.png","$b\bundle\oremonitor_assets","$b\transition\oremonitor_fade","$b\display\Face.png","$b\display\Marks.bin" "$dir\OreMonitor"

Copy-Item "$b\plugin\Ridas.OreMonitor.dll" "$dir\plugin_Ridas.OreMonitor.dll"
Copy-Item src/mod.config $dir
Copy-Item src/Xml/TerrainData.xml,src/Xml/Items.xml,src/Development/ManufacturerRecipes.xml "$dir\Xml"
"Staged $dir"

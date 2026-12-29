param([Parameter(Mandatory)][ValidatePattern('^[a-z0-9-]+$')][string]$Name)
$ErrorActionPreference='Stop'
Set-Location (Resolve-Path "$PSScriptRoot/../..")
$b="$PWD\build\IVR4"
$base="$b\baseline\Ridas.OreMonitor\1"
$dir="$b\stage\$Name\Ridas.OreMonitor\1"
if(Test-Path $dir){throw 'Use a fresh stage'}
foreach($proj in 'src/OreMonitor.csproj','tests/IVR4/Harness/Harness.csproj','tests/IVR4/Native/Native.csproj','tests/IVR4/Core/Core.csproj'){
    if(!(Test-Path $proj)){continue}
    dotnet build $proj -c Release -v q --no-incremental -nologo
    if($LASTEXITCODE){throw $proj}
}
New-Item -ItemType Directory "$dir\OreMonitor","$dir\Xml" | Out-Null
Copy-Item "$base\BlockPreview" $dir -Recurse
# The bundle is the one of 0.4.0-dev.4, unchanged: model, lamps, sounds, icons. Menu icon, numeric fade shader and face picture are those of 0.4.0-dev.3.
# New is only Marks.bin, the glyphs of dev.4 with the status word RESUMING added (scripts/IVR4/marks.py).
$dev4="$PWD\build\IVR3\unpacked\Ridas.OreMonitor\1\OreMonitor"
if((Get-FileHash "$dev4\oremonitor_assets").Hash -ne 'D9C544DC67AEB710DB82550F93CACAAF394170E202278E17687F750D5D36B9F2'){throw 'not the dev.4 bundle'}
Copy-Item "$dev4\oremonitor_assets" "$dir\OreMonitor"
Copy-Item "$base\OreMonitor\Menu_256.png","$base\OreMonitor\oremonitor_fade","$base\OreMonitor\Face.png","$b\display\Marks.bin" "$dir\OreMonitor"
Copy-Item "$b\plugin\Ridas.OreMonitor.dll" "$dir\plugin_Ridas.OreMonitor.dll"
Copy-Item src/mod.config $dir
Copy-Item src/Xml/TerrainData.xml,src/Xml/Items.xml,src/Development/ManufacturerRecipes.xml "$dir\Xml"
"Staged $dir"

param([Parameter(Mandatory)][ValidatePattern('^[a-z0-9-]+$')][string]$Name)
$ErrorActionPreference='Stop'
Set-Location (Resolve-Path "$PSScriptRoot/../..")
$b="$PWD\build\IVR3"
$base="$b\baseline\Ridas.OreMonitor\1"
$dir="$b\stage\$Name\Ridas.OreMonitor\1"
if(Test-Path $dir){throw 'Use a fresh stage'}
foreach($proj in 'src/OreMonitor.csproj','tests/IVR3/Harness/Harness.csproj','tests/IVR3/Native/Native.csproj','tests/IVR3/Core/Core.csproj'){
    if(!(Test-Path $proj)){continue}
    dotnet build $proj -c Release -v q --no-incremental -nologo
    if($LASTEXITCODE){throw $proj}
}
New-Item -ItemType Directory "$dir\OreMonitor","$dir\Xml" | Out-Null
Copy-Item "$base\BlockPreview" $dir -Recurse
# Menu icon, numeric fade shader, face picture and glyphs are the unchanged files of 0.4.0-dev.3.
Copy-Item "$b\bundle\oremonitor_assets" "$dir\OreMonitor"
Copy-Item "$base\OreMonitor\Menu_256.png","$base\OreMonitor\oremonitor_fade","$base\OreMonitor\Face.png","$base\OreMonitor\Marks.bin" "$dir\OreMonitor"
Copy-Item "$b\plugin\Ridas.OreMonitor.dll" "$dir\plugin_Ridas.OreMonitor.dll"
Copy-Item src/mod.config $dir
Copy-Item src/Xml/TerrainData.xml,src/Xml/Items.xml,src/Development/ManufacturerRecipes.xml "$dir\Xml"
"Staged $dir"

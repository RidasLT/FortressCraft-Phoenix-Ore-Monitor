param([Parameter(Mandatory)][ValidatePattern('^[a-z0-9-]+$')][string]$Name)
$ErrorActionPreference="Stop"
Set-Location (Resolve-Path "$PSScriptRoot/../..")
$dir="build/V/stage/$Name/Ridas.OreMonitor/1"
if(Test-Path $dir){throw 'Use a fresh candidate name'}
$env:DOTNET_CLI_TELEMETRY_OPTOUT='1'
foreach($proj in 'src/OreMonitor.csproj','tests/V/Harness/Harness.csproj','tests/V/Native/Native.csproj','tests/V/Core/Core.csproj'){
    dotnet build $proj -c Release -v q -nologo --configfile "$PSScriptRoot/offline.config" -p:NuGetAudit=false
    if($LASTEXITCODE){throw $proj}
}
New-Item -ItemType Directory "$dir/OreMonitor","$dir/Xml" | Out-Null
$base='build/V/baseline/Ridas.OreMonitor/1'
Copy-Item "$base/BlockPreview" $dir -Recurse
# 0.5.0: the face without the static octagon and pickaxe (scripts/V/face.py), and the LCD bundle with the D3 ring and G1 drill (StageVBuild -stageOut lcd2: the panel material derived without the unrendered 4096x2048 emission map).
Copy-Item "$base/OreMonitor/Menu_256.png","build/V/display/Face.png","$base/OreMonitor/Marks.bin","$base/OreMonitor/oremonitor_assets","build/V/lcd2/oremonitor_fade" "$dir/OreMonitor"
Copy-Item build/V/plugin/Ridas.OreMonitor.dll "$dir/plugin_Ridas.OreMonitor.dll"
Copy-Item src/mod.config $dir
Copy-Item src/Xml/TerrainData.xml,src/Xml/Items.xml,src/Development/ManufacturerRecipes.xml "$dir/Xml"
Get-FileHash "$dir/plugin_Ridas.OreMonitor.dll"
Copy-Item build/V/harness "build/V/harness-$Name" -Recurse

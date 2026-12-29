param([switch]$IncludeDevelopmentRecipe, [Parameter(Mandatory)][string]$StageName)
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/../..").Path
if($root -ne (Get-Location).Path -or $StageName -notmatch '^[a-zA-Z0-9_-]+$'){throw 'Run from the project root with a new directory name.'}
$b="$root\build\R1"
$stage="$b\$StageName"
if(Test-Path -LiteralPath $stage){throw "Stage already exists $stage"}
if(!(Get-Content src/BundleIdentity.cs -Raw).Contains((Get-FileHash "$b/bundle/oremonitor_assets").Hash)){throw 'Bundle not pinned'}
foreach($src in 'OreMonitorAssets.cs','OreMonitorPlacement.cs'){
    if((Get-FileHash "src/$src").Hash -ne (Get-FileHash "unity/OreMonitorAssetProject/Assets/Editor/$src").Hash){throw "Review Unity test copy $src"}
}
dotnet build src/OreMonitor.csproj --configuration Release --no-incremental | Tee-Object logs/R1/compile.log
if($LASTEXITCODE){throw 'Build failed'}
$target="$stage\Ridas.OreMonitor\1"
New-Item -ItemType Directory "$target\OreMonitor","$target\BlockPreview" | Out-Null
Copy-Item src/mod.config,src/Xml $target -Recurse
if($IncludeDevelopmentRecipe){ Copy-Item src/Development/ManufacturerRecipes.xml "$target\Xml" }
Copy-Item "$b/plugin/Ridas.OreMonitor.dll" "$target/plugin_Ridas.OreMonitor.dll"
Copy-Item "$b/bundle/oremonitor_assets" "$target/OreMonitor"
Copy-Item assets/icons/Inventory_64.png "$target/BlockPreview/Ridas.OreMonitor.png"
# The current game has no slot for a local mod-list image. No Steam upload image.
Copy-Item assets/icons/Menu_256.png "$target/OreMonitor/Menu_256.png"
if($IncludeDevelopmentRecipe){
    $game='X:\Steam\steamapps\common\FortressCraft  Phoenix'
    dotnet run --project tests/R1 -c Release -- "$game" "$target" | Tee-Object "logs/R1/$StageName-native.log"
    if($LASTEXITCODE){throw 'Native contract failed'}
}
Write-Output "Staged $target"

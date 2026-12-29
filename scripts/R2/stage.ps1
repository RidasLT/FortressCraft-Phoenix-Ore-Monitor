# Pins the current asset bundle, builds the plugin and the test harness, assembles build\R2\stage\<Name> and runs the native contracts on it.
param([Parameter(Mandatory)][ValidatePattern('^[a-zA-Z0-9_-]+$')][string]$Name)
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/../..").Path; Set-Location $root
$game='X:\Steam\steamapps\common\FortressCraft  Phoenix'; $b="$root\build\R2"; $stage="$b\stage\$Name"; $target="$stage\Ridas.OreMonitor\1"
if(Test-Path -LiteralPath $stage){throw "Stage already exists: $stage"}
$sha=(Get-FileHash "$b\bundle\oremonitor_assets").Hash
[IO.File]::WriteAllText("$root\src\BundleIdentity.cs","namespace Ridas.OreMonitor { internal static class BundleIdentity { internal const string Sha256 = `"$sha`"; } }`n")
foreach($p in 'src\OreMonitor.csproj','tests\R2\Harness\Harness.csproj','tests\R2\Native\Native.csproj'){
    $out=dotnet build $p -c Release -v q -nologo --no-incremental 2>&1; if($LASTEXITCODE){$out|Select-Object -Last 15; throw "Build failed: $p"}
    "built $p, $(@($out|Select-String 'warning [A-Z]+\d').Count) warnings"
}
New-Item -ItemType Directory "$target\OreMonitor","$target\BlockPreview","$target\Xml" | Out-Null
Copy-Item src\mod.config $target
Copy-Item src\Xml\Items.xml,src\Xml\TerrainData.xml,src\Development\ManufacturerRecipes.xml "$target\Xml"
Copy-Item "$b\plugin\Ridas.OreMonitor.dll" "$target\plugin_Ridas.OreMonitor.dll"
Copy-Item "$b\bundle\oremonitor_assets" "$target\OreMonitor"
$icons=if(Test-Path assets\icons\dev.5\Inventory_64.png){'assets\icons\dev.5'}else{Write-Warning 'dev.5 icon not drawn yet, using the old one'; 'assets\icons'}
Copy-Item "$icons\Inventory_64.png" "$target\BlockPreview\Ridas.OreMonitor.png"
Copy-Item "$icons\Menu_256.png" "$target\OreMonitor\Menu_256.png"
& "$b\native\Release\net10.0\Native.exe" $game $target "$b\dev4\Ridas.OreMonitor\1" | Tee-Object "logs\R2\native-$Name.log" | Select-String 'FAIL|RESULT'
"bundle $sha"; "staged $target"
exit $LASTEXITCODE

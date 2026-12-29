param([string]$Name,[string[]]$Suites=@('core','native','audio','range','field','fade','mount','leak','perf'))
$ErrorActionPreference='Stop'
Set-Location (Resolve-Path "$PSScriptRoot/../..")
$b="$PWD\build\IVR2"
$g='X:\Steam\steamapps\common\FortressCraft  Phoenix'
$pkg=if($Name -eq 'zip'){"$b\unpacked"}else{"$b\stage\$Name"}
$dir="$pkg\Ridas.OreMonitor\1"
$dll="$dir\plugin_Ridas.OreMonitor.dll"
$bundle="$dir\OreMonitor\oremonitor_assets"
foreach($suite in $Suites){
 $id="$suite-$Name"
 $log="logs/IVR2/$id.log"
 if(Test-Path $log){throw "Preserve previous $log"}
 if($suite -eq 'core'){ & "$b\core\Release\net10.0\Core.exe" $dll "$g\FortressCraftPhoenix_Data\Managed" *> $log }
 elseif($suite -eq 'native'){ & "$b\native\Release\net10.0\Native.exe" $g $dir "$b\dev5\Ridas.OreMonitor\1" *> $log }
 else { & "$PSScriptRoot/lab.ps1" -Test $suite -Log $id -TimeoutSec 300 -Extra @('-labPlugin',"`"$dll`"",'-labBundle',"`"$bundle`"") | Out-Null }
 Write-Output "$id exit $LASTEXITCODE"
 Select-String -Path $log -Pattern 'FAIL|RESULT|Exception|RESPONSE|LAB COMPLETE' | ForEach-Object Line | Select-Object -First 10
}

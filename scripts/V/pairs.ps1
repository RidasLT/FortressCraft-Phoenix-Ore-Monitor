# 0.4.0-dev.5 against 0.5.0 with the same MatrixTest (1/10/50/100 monitors, 4K, the game's grading), alternately: dev5, new, new, dev5.
# Each run is its own player process. Run alone, nothing else on the GPU. Logs: logs/V/matrix-pair-<label>-<version>-<n>.log
param([Parameter(Mandatory)][ValidatePattern('^[a-z0-9-]+$')][string]$Label,[Parameter(Mandatory)][ValidatePattern('^[a-z0-9-]+$')][string]$Stage)
$ErrorActionPreference='Stop'
Set-Location (Resolve-Path "$PSScriptRoot/../..")
$b="$PWD\build\V"
$runs=@{
 dev5=@{dir="$b\baseline\Ridas.OreMonitor\1";harness='build\V\harness-dev5'}
 v050=@{dir="$b\stage\$Stage\Ridas.OreMonitor\1";harness="build\V\harness-$Stage"}
}
foreach($k in $runs.Keys){
 $r=$runs[$k]
 if((Get-FileHash "$($r.dir)\plugin_Ridas.OreMonitor.dll").Hash -ne (Get-FileHash "$($r.harness)\Ridas.OreMonitor.dll").Hash){throw "Harness copy differs for $k"}
}
$i=0
foreach($k in 'dev5','v050','v050','dev5'){
 $i++
 $r=$runs[$k]
 $id="matrix-pair-$Label-$k-$i"
 if(Test-Path "logs/V/$id.log"){throw "Preserve previous $id"}
 $extra=@('-labPlugin',"`"$($r.dir)\plugin_Ridas.OreMonitor.dll`"",'-labBundle',"`"$($r.dir)\OreMonitor\oremonitor_assets`"")
 & "$PSScriptRoot/lab.ps1" -Test matrix -Log $id -TimeoutSec 400 -Extra $extra -Player 'build\R2\player' -Harness $r.harness | Out-Null
 $sum=Select-String -Path "logs/V/$id.log" -Pattern 'RESULT \d+ passed, \d+ failed' | Select-Object -Last 1 | ForEach-Object { $_.Matches[0].Value }
 "$id exit $LASTEXITCODE $sum"
}

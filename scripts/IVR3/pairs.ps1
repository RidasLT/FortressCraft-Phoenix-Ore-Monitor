# Frame time of dev.3 and dev.4 measured in turns, so that both meet the same state of the computer. Has to run alone.
# dev.3 is the released plugin and bundle with the lab code of IV.R2. The measuring part (LoadTest.Run) is the same in both.
# Every run counts, also one whose control without monitors is off by more than the .2 ms of the suite. More pairs: -From 4 -To 4.
param([int]$From=1,[int]$To=3)
$ErrorActionPreference='Stop'
Set-Location (Resolve-Path "$PSScriptRoot/../..")
$b="$PWD\build"
$sides=@(
 @{Name='dev3';Harness='build\IVR2\harness';Dir="$b\IVR2\unpacked\Ridas.OreMonitor\1";Sha='732DB242DBADE78F19E9F16BDF3F9368E9844162EF0934349A298FB16439D96E'},
 @{Name='dev4';Harness='build\IVR3\harness';Dir="$b\IVR3\unpacked\Ridas.OreMonitor\1";Sha=(Get-FileHash "$b\IVR3\unpacked\Ridas.OreMonitor\1\plugin_Ridas.OreMonitor.dll").Hash}
)
$bad=0
foreach($i in $From..$To){
 $order=if($i%2){$sides}else{$sides[1],$sides[0]}
 foreach($side in $order){
  $id="pair-$($side.Name)-$i"; $log="logs/IVR3/$id.log"
  if(Test-Path $log){throw "Preserve previous $log"}
  & "$PSScriptRoot/lab.ps1" -Test perf -Log $id -TimeoutSec 170 -Harness $side.Harness -Extra @('-labPlugin',"`"$($side.Dir)\plugin_Ridas.OreMonitor.dll`"",'-labBundle',"`"$($side.Dir)\OreMonitor\oremonitor_assets`"") | Out-Null
  $code=$LASTEXITCODE; $text=Get-Content -Raw $log
  $same=$text -match "plugin sha256=$($side.Sha)"
  if($code -ne 0 -or !$same){$bad++}
  "$id exit $code, right plugin $same"
  Select-String -Path $log -Pattern 'control without|, 100 monitors: added|n=100 (synchronized|changes)|RESULT|FAIL ' | ForEach-Object { '  '+$_.Line.Trim().Substring(0,[Math]::Min(150,$_.Line.Trim().Length)) }
 }
}
"PAIRS: $bad runs with an unsteady control or a wrong plugin"
exit $bad

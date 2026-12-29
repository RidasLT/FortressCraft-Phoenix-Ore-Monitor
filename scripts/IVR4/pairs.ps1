# Frame time of dev.4 and dev.5 measured in turns, so that both meet the same state of the computer. Has to run alone.
# dev.4 is the released ZIP as extracted in IV.R3, with the IV.R3 lab. dev.5 is the staged candidate with the IV.R4 lab. The measuring part (LoadTest.cs) is the same in both.
# Every run counts, also one whose control without monitors is off by more than the .2 ms of the suite. More pairs: -From 4 -To 4.
param([int]$From=1,[int]$To=3,[string]$Name='candidate')
$ErrorActionPreference='Stop'
Set-Location (Resolve-Path "$PSScriptRoot/../..")
$b="$PWD\build"
$sides=@(
 @{Name='dev4';Harness='build\IVR3\harness';Dir="$b\IVR3\unpacked\Ridas.OreMonitor\1";Sha='75B8A11658A6EEFFBA9AB00EE90CC13F164EF83773874986C498EF3ED856DCC6'},
 @{Name='dev5';Harness='build\IVR4\harness';Dir="$b\IVR4\stage\$Name\Ridas.OreMonitor\1";Sha=(Get-FileHash "$b\IVR4\stage\$Name\Ridas.OreMonitor\1\plugin_Ridas.OreMonitor.dll").Hash}
)
$bad=0
foreach($i in $From..$To){
 $order=if($i%2){$sides}else{$sides[1],$sides[0]}
 foreach($side in $order){
  $id="pair-$($side.Name)-$i"; $log="logs/IVR4/$id.log"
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

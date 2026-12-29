# Runs the suites against one staged package (-Name candidate) or against the files extracted from the release ZIP (-Name zip).
# Groups a, b and c may run side by side. Group perf measures time and has to run alone. Group post reads the recordings and pictures of a and c.
param([Parameter(Mandatory)][string]$Name,[Parameter(Mandatory)][ValidateSet('new','a','b','c','perf','post')][string]$Group,[string]$Only='.*')
$ErrorActionPreference='Stop'
Set-Location (Resolve-Path "$PSScriptRoot/../..")
$b="$PWD\build\V"
$g='X:\Steam\steamapps\common\FortressCraft  Phoenix'
$pkg=if($Name -eq 'zip'){"$b\unpacked"}else{"$b\stage\$Name"}
$dir="$pkg\Ridas.OreMonitor\1"
$dll="$dir\plugin_Ridas.OreMonitor.dll"
$bundle="$dir\OreMonitor\oremonitor_assets"
$old="$PWD\build\IVR4\baseline\Ridas.OreMonitor\1\OreMonitor\oremonitor_assets"
# Project-local Pillow and NumPy (build/R2/pylib) with the system Python, as in IV.R4. No interpreter outside the project.
$py='python'; $env:PYTHONPATH="$PWD\build\R2\pylib"; $env:PYTHONIOENCODING='utf-8'
$bad=0
foreach($suite in (Import-PowerShellDataFile "$PSScriptRoot/suites.psd1")[$Group]){
 if($suite -notmatch $Only){continue}
 $test,$part=$suite -split ':'
 $id=(@($test,$part.Replace('+','-'),$Name)|Where-Object {$_}) -join '-'
 $log="logs/V/$id.log"
 if(Test-Path $log){throw "Preserve previous $log"}
 if($test -eq 'core'){ & "$b\core\Release\net10.0\Core.exe" $dll "$g\FortressCraftPhoenix_Data\Managed" *> $log }
 elseif($test -eq 'native'){ & "$b\native\Release\net10.0\Native.exe" $g $dir "$PWD\build\IVR4\dev5\Ridas.OreMonitor\1" *> $log }
 elseif($test -eq 'identity'){ & $py scripts/IVR4/audio_identity.py "logs/V/audio-scene-$Name" "logs/V/$id.json" *> $log }
 elseif($test -eq 'pingpong'){ & $py scripts/IVR4/pingpong.py "logs/V/audio-loop-$Name" "logs/V/$id.json" *> $log }
 elseif($test -eq 'pixels'){ & $py scripts/V/measure.py $Name *> $log }
 else {
  $extra=@('-labPlugin',"`"$dll`"",'-labBundle',"`"$bundle`"")
  if($part){$extra+=@('-labPart',$part)}
  if($test -eq 'same'){$extra+=@('-labOther',"`"$old`"")}
  if($test -eq 'memory'){throw 'memory needs the development player, which asks for a firewall exception. Not allowed in IV.R4.'}
  $player='build\R2\player' # the release player: no player connection, no network port
  & "$PSScriptRoot/lab.ps1" -Test $test -Log $id -TimeoutSec 320 -Extra $extra -Player $player -Harness "build\V\harness-$Name" | Out-Null
 }
 $code=$LASTEXITCODE
 $sum=Select-String -Path $log -Pattern 'RESULT \d+ passed, \d+ failed' | Select-Object -Last 1 | ForEach-Object { $_.Matches[0].Value }
 $ok=$code -eq 0 -and ($Group -eq 'post' -or $sum -match ', 0 failed')
 if(!$ok){$bad++}
 "$id exit $code $sum"
 Select-String -CaseSensitive -Path $log -Pattern '(^| )FAIL |Exception|^Traceback|AssertionError' | ForEach-Object Line | Select-Object -First 6
}
"GROUP $Group ${Name}: $bad suites not passed"
exit $bad

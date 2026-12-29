# Runs lab tests in parallel with the current dev.5 plugin and bundle, or with those of an unpacked package (-Package <folder>\1). Example: test.ps1 audio,look
param([Parameter(Mandatory)][string[]]$Tests,[string]$Suffix='',[string[]]$Extra=@(),[string]$Package='',[int]$TimeoutSec=150,[int]$Lines=120)
$root=Split-Path (Split-Path $PSScriptRoot); $lab=Join-Path $PSScriptRoot 'lab.ps1'
$files=if($Package){$p=(Resolve-Path $Package).Path; "$p\plugin_Ridas.OreMonitor.dll","$p\OreMonitor\oremonitor_assets"}else{"$root\build\R2\plugin\Ridas.OreMonitor.dll","$root\build\R2\bundle\oremonitor_assets"}
$common=@('-labPlugin',$files[0],'-labBundle',$files[1])+$Extra
$jobs=foreach($t in $Tests){ Start-ThreadJob -ThrottleLimit 6 { & $using:lab -Test $using:t -Log "dev5-$($using:t)$($using:Suffix)" -Out "logs\R2\dev5-$($using:t)" -Extra $using:common -TimeoutSec $using:TimeoutSec -Lines $using:Lines } }
$jobs | ForEach-Object { Receive-Job $_ -Wait; '----' }

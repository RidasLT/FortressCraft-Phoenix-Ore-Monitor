# Runs the standalone lab player (off-screen GPU rendering, no window) with the external test DLL.
# -Player build\IVR4\player-dev is the same player with the development engine of the same Unity version. Only that one can count allocations.
param([Parameter(Mandatory)][string]$Test,[Parameter(Mandatory)][string]$Log,[string[]]$Extra=@(),[string]$Out="logs\IVR4\$Log",[int]$TimeoutSec=100,[int]$Lines=80,[string]$Harness="build\IVR4\harness",[string]$Player="build\R2\player",[switch]$Window)
$root=Split-Path (Split-Path $PSScriptRoot); $file=Join-Path $root "logs\IVR4\$Log.log"
$a=@('-force-d3d12','-logFile',"`"$file`"",'-labTest',$Test,'-labDll',"`"$root\$Harness\OreMonitorHarness.dll`"",'-labOut',"`"$(Join-Path $root $Out)`"")
if(-not $Window){$a=@('-batchmode')+$a}
$a+=$Extra
if($Player -match 'player-dev'){throw 'The development player opens a network port. Not allowed in IV.R4.'}
$t=Get-Date; $p=Start-Process "$root\$Player\OreMonitorLab.exe" -ArgumentList $a -PassThru -WindowStyle Hidden
if($Test -eq 'perf'){
 $metrics=Join-Path $root "logs/IVR4/resources-$Log.csv"
 "elapsedMs,workingSetBytes,privateBytes,systemGpuMiB" | Set-Content $metrics
 while(-not $p.WaitForExit(400) -and ((Get-Date)-$t).TotalSeconds -lt $TimeoutSec){
   $p.Refresh()
   $vram=(& nvidia-smi --query-gpu=memory.used --format=csv,noheader,nounits | Select-Object -First 1)
   "$([int]((Get-Date)-$t).TotalMilliseconds),$($p.WorkingSet64),$($p.PrivateMemorySize64),$vram" | Add-Content $metrics
 }
}
if(-not $p.WaitForExit([Math]::Max(0,$TimeoutSec*1000-[int]((Get-Date)-$t).TotalMilliseconds))){ Stop-Process -Id $p.Id -Force; "TIMEOUT, stopped own lab player $($p.Id)" }
"player exit $($p.ExitCode) in $([int]((Get-Date)-$t).TotalSeconds) s, log logs\IVR4\$Log.log"
Select-String -Path $file -Pattern 'LAB |\[OreMonitor\]|Exception|DOTS_INSTANCING|BatchDrawCommand|BatchRendererGroup|NullGfx' | Select-Object -First $Lines | ForEach-Object { $_.Line.Trim() }
exit $p.ExitCode

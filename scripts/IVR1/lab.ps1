# Runs the standalone lab player (off-screen GPU rendering, no window) with the external test DLL.
param([Parameter(Mandatory)][string]$Test,[Parameter(Mandatory)][string]$Log,[string[]]$Extra=@(),[string]$Out="logs\IVR1\$Log",[int]$TimeoutSec=100,[int]$Lines=80,[switch]$Window)
$root=Split-Path (Split-Path $PSScriptRoot); $file=Join-Path $root "logs\IVR1\$Log.log"
$a=@('-force-d3d12','-logFile',"`"$file`"",'-labTest',$Test,'-labDll',"`"$root\build\IVR1\harness\OreMonitorHarness.dll`"",'-labOut',"`"$(Join-Path $root $Out)`"")
if(-not $Window){$a=@('-batchmode')+$a}
$a+=$Extra
$t=Get-Date; $p=Start-Process "$root\build\R2\player\OreMonitorLab.exe" -ArgumentList $a -PassThru -WindowStyle Hidden
if(-not $p.WaitForExit($TimeoutSec*1000)){ Stop-Process -Id $p.Id -Force; "TIMEOUT, stopped own lab player $($p.Id)" }
"player exit $($p.ExitCode) in $([int]((Get-Date)-$t).TotalSeconds) s, log logs\IVR1\$Log.log"
Select-String -Path $file -Pattern 'LAB |\[OreMonitor\]|Exception|DOTS_INSTANCING|BatchDrawCommand|BatchRendererGroup|NullGfx' | Select-Object -First $Lines | ForEach-Object { $_.Line.Trim() }
exit $p.ExitCode
